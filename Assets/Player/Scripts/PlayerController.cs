using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using PowerPulse.Audio;
using PowerPulse.Core;

namespace PowerPulse.Player
{
    /// <summary>
    /// Single owner of the player position. Reads the input (keyboard and touch)
    /// and combines the lane dash with the jump in one calculation per frame.
    /// Holds the Rigidbody and the TrailRenderer
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        #region STATIC

        private const float c_LaneWidth = 1f;
        private const int c_MinLane = -2;
        private const int c_MaxLane = 2;

        /// <summary>World Z the player is locked to, so the camera framing stays constant.</summary>
        private const float c_LockedZ = 0f;

        #endregion


        #region SERIALIZED FIELDS

        [Header("Config")]
        [SerializeField, Tooltip("Input settings asset.")]
        private Config_InputSettings m_InputSettings;

        [SerializeField, Tooltip("Input actions asset (keyboard).")]
        private InputActionAsset m_InputActions;

        [Header("Ground Check")]
        [SerializeField, Tooltip("Layer mask used to detect the ground.")]
        private LayerMask m_GroundMask;

        [SerializeField, Tooltip("Distance from the player origin to the ground.")]
        private float m_GroundCheckDistance = 0.5f;

        [Header("Axis Lock")]

        [SerializeField, Tooltip("Locks the player on the Z axis so the camera framing never drifts.")]
        private bool m_LockZAxis = true;

        [SerializeField, Tooltip("World Z the player stays on when the axis is locked.")]
        private float m_LockedZ = c_LockedZ;

        [Header("Touch")]
        [SerializeField, Tooltip("Minimum vertical swipe distance (in pixels) to jump.")]
        private float m_SwipeThreshold = 50f;

        [SerializeField, Tooltip("Minimum horizontal swipe distance (in pixels) to dash.")]
        private float m_DashSwipeThreshold = 40f;

        [SerializeField, Tooltip("Ratio to determine dominant direction. Vertical must exceed horizontal * this ratio to jump (and vice versa for dash).")]
        private float m_DirectionDominanceRatio = 1.5f;

        [Header("Air Movement")]
        [SerializeField, Tooltip("If true, dash completes instantly while airborne (snappy lane change mid-jump).")]
        private bool m_InstantDashInAir = true;

        [SerializeField, Tooltip("Speed multiplier for lane movement while airborne (ignored if Instant Dash In Air is true).")]
        private float m_AirDashSpeedMultiplier = 3f;

        #endregion


        #region FIELDS

        private Rigidbody m_Rb;
        private TrailRenderer m_Trail;
        private InputAction m_DashLeftAction;
        private InputAction m_DashRightAction;
        private InputAction m_JumpAction;
        private int m_TargetLane;
        private bool m_IsGrounded;
        private IGameManager m_GameManager;

        // Touch gesture tracking
        private Vector2 m_TouchStartPos;
        private bool m_TouchTracking = false;

        // Audio
        private IAudioService m_AudioService;

        #endregion


        #region PROPERTIES

        /// <summary>Whether the player is touching the ground.</summary>
        public bool IsGrounded => m_IsGrounded;

        /// <summary>Current target lane (-2 to +2).</summary>
        public int CurrentLane => m_TargetLane;

        #endregion


        #region EVENTS

        /// <summary>Raised when the player dashes to another lane, with the direction (-1 or +1).</summary>
        public event Action<int> OnDashed;

        #endregion


        #region UNITY CALLBACKS

        private void Awake()
        {
            m_Rb = GetComponent<Rigidbody>();
            m_Trail = GetComponent<TrailRenderer>();

            m_DashLeftAction = m_InputActions.FindAction("DashLeft");
            m_DashRightAction = m_InputActions.FindAction("DashRight");
            m_JumpAction = m_InputActions.FindAction("Jump");

            m_DashLeftAction.Enable();
            m_DashRightAction.Enable();
            m_JumpAction.Enable();

            m_GameManager = ServiceLocator.Current != null ? ServiceLocator.Current.Get<IGameManager>() : null;

            m_AudioService = ServiceLocator.Current != null ? ServiceLocator.Current.Get<IAudioService>() : null;

            m_TargetLane = 0;
        }

        private void OnEnable()
        {
            ResetMovement();
        }

        private void Update()
        {
            ReadInput();
            CheckGround();
        }

        private void FixedUpdate()
        {
            ApplyLaneMovement();
            ApplyZAxisLock();
        }

        #endregion


        #region PUBLIC METHODS

        /// <summary>
        /// Resets the player position and lane for a new run.
        /// </summary>
        public void ResetMovement()
        {
            m_TargetLane = 0;

            if (m_Rb != null)
            {
                m_Rb.linearVelocity = Vector3.zero;
                m_Rb.angularVelocity = Vector3.zero;

                // Locking the Z axis on the rigidbody itself stops any residual
                // drift from physics, so the camera framing never changes.
                m_Rb.constraints = m_LockZAxis
                    ? RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ
                    : RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }

            transform.position = new Vector3(0f, transform.position.y, m_LockZAxis ? m_LockedZ : transform.position.z);

            if (m_Trail != null)
            {
                m_Trail.Clear();
            }
        }

        /// <summary>
        /// Moves the player exactly one lane in the given direction.
        /// </summary>
        /// <param name="direction">-1 for left, +1 for right.</param>
        public void Dash(int direction)
        {
            int newLane = Mathf.Clamp(m_TargetLane + direction, c_MinLane, c_MaxLane);
            if (newLane == m_TargetLane)
            {
                return;
            }

            m_TargetLane = newLane;
            OnDashed?.Invoke(direction);
            StartCoroutine(DashTrailRoutine());

            // Play dash SFX
            m_AudioService?.PlaySfx(SfxId.Dash);
        }

        /// <summary>
        /// Applies the jump if the player is grounded.
        /// </summary>
        public void Jump()
        {
            if (!m_IsGrounded)
            {
                return;
            }

            m_Rb.linearVelocity = new Vector3(m_Rb.linearVelocity.x, m_InputSettings.JumpForce, m_Rb.linearVelocity.z);
            m_IsGrounded = false;

            // Play jump SFX
            m_AudioService?.PlaySfx(SfxId.Jump);
        }

        #endregion


        #region PRIVATE METHODS

        private void ReadInput()
        {
            // Clicking a UI button must never move the sphere: the player only
            // reacts while the run is actually playing.
            if (m_GameManager == null || m_GameManager.CurrentState != GameState.Playing)
            {
                return;
            }

            if (m_DashLeftAction != null && m_DashLeftAction.WasPressedThisFrame())
            {
                Dash(-1);
            }

            if (m_DashRightAction != null && m_DashRightAction.WasPressedThisFrame())
            {
                Dash(1);
            }

            // Jump via Input Action (Space) OR direct key check (W / UpArrow)
            bool jumpPressed = false;
            if (m_JumpAction != null && m_JumpAction.WasPressedThisFrame())
            {
                jumpPressed = true;
            }
            // Fallback for W and UpArrow keys (not bound in Input Actions asset)
            if (!jumpPressed && (Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame))
            {
                jumpPressed = true;
            }
            if (jumpPressed)
            {
                Jump();
            }

            ReadTouchInput();
        }

        private void ReadTouchInput()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                return;
            }

            TouchControl touch = touchscreen.primaryTouch;

            // Touch began - record start position
            if (touch.press.wasPressedThisFrame)
            {
                m_TouchStartPos = touch.position.ReadValue();
                m_TouchTracking = true;
                return;
            }

            // Touch ended or cancelled - evaluate gesture
            if (m_TouchTracking && (touch.press.wasReleasedThisFrame || !touch.press.isPressed))
            {
                m_TouchTracking = false;

                Vector2 endPos = touch.position.ReadValue();
                Vector2 delta = endPos - m_TouchStartPos;
                float absDeltaX = Mathf.Abs(delta.x);
                float absDeltaY = Mathf.Abs(delta.y);

                // Check for dominant vertical swipe (jump)
                if (absDeltaY > m_SwipeThreshold && absDeltaY > absDeltaX * m_DirectionDominanceRatio)
                {
                    Jump();
                    return;
                }

                // Check for dominant horizontal swipe (dash)
                if (absDeltaX > m_DashSwipeThreshold && absDeltaX > absDeltaY * m_DirectionDominanceRatio)
                {
                    Dash(delta.x > 0 ? 1 : -1);
                    return;
                }

                // Tap (too short for swipe) - dash based on tap position (left/right screen)
                if (absDeltaX < m_DashSwipeThreshold && absDeltaY < m_SwipeThreshold)
                {
                    Dash(m_TouchStartPos.x < Screen.width * 0.5f ? -1 : 1);
                }
            }
        }

        private void CheckGround()
        {
            Vector3 origin = transform.position;
            m_IsGrounded = Physics.Raycast(origin, Vector3.down, m_GroundCheckDistance, m_GroundMask);
        }

        private void ApplyLaneMovement()
        {
            float targetX = m_TargetLane * c_LaneWidth;
            float currentX = transform.position.x;

            if (Mathf.Approximately(currentX, targetX))
            {
                return;
            }

            float speed = c_LaneWidth / Mathf.Max(m_InputSettings.DashDuration, 0.01f);

            // Instant dash while airborne for responsive mid-air lane changes
            if (m_InstantDashInAir && !m_IsGrounded)
            {
                m_Rb.MovePosition(new Vector3(targetX, m_Rb.position.y, m_Rb.position.z));
                return;
            }

            // Faster dash while airborne (if not instant)
            if (!m_IsGrounded)
            {
                speed *= m_AirDashSpeedMultiplier;
            }

            float maxStep = speed * Time.fixedDeltaTime;
            float newX = Mathf.MoveTowards(currentX, targetX, maxStep);

            m_Rb.MovePosition(new Vector3(newX, m_Rb.position.y, m_Rb.position.z));
        }

        /// <summary>
        /// Keeps the player on the locked Z line, cancelling any residual forward
        /// or backward velocity. Without this the sphere slowly drifts away from
        /// the camera because nothing owns the Z axis.
        /// </summary>
        private void ApplyZAxisLock()
        {
            if (!m_LockZAxis)
            {
                return;
            }

            Vector3 position = transform.position;

            if (Mathf.Approximately(position.z, m_LockedZ))
            {
                if (Mathf.Abs(m_Rb.linearVelocity.z) < 0.001f)
                {
                    return;
                }
            }

            m_Rb.MovePosition(new Vector3(position.x, position.y, m_LockedZ));

            if (Mathf.Abs(m_Rb.linearVelocity.z) > 0.001f)
            {
                m_Rb.linearVelocity = new Vector3(m_Rb.linearVelocity.x, m_Rb.linearVelocity.y, 0f);
            }
        }

        /// <summary>Enables the trail during the dash and disables it afterwards.</summary>
        private IEnumerator DashTrailRoutine()
        {
            if (m_Trail == null)
            {
                yield break;
            }

            m_Trail.enabled = true;
            yield return new WaitForSeconds(m_InputSettings.DashDuration);
            m_Trail.Clear();
            m_Trail.enabled = false;
        }

        #endregion
    }
}
