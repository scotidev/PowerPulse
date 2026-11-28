using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PowerPulse.Audio;
using PowerPulse.Core;

namespace PowerPulse.UI
{
    /// <summary>
    /// Plays a hover SFX when the mouse pointer enters a UI Button.
    /// Uses the centralized SO_AudioCatalog (SfxId.UI_Hover).
    /// Add this component to any Button GameObject.
    /// Requires an AudioManager in the scene (persistent service).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class UIHoverSound : MonoBehaviour, IPointerEnterHandler
    {
        #region UNITY CALLBACKS

        private void Awake()
        {
            // Ensure we have a Button component
            var button = GetComponent<Button>();
            if (button == null)
            {
                Debug.LogError("[UIHoverSound] No Button component found on this GameObject.", this);
            }
        }

        #endregion

        #region IPointerEnterHandler

        /// <summary>
        /// Called when the pointer enters the button's rect.
        /// </summary>
        /// <param name="eventData">Pointer event data.</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            var audioService = ServiceLocator.Current != null ? ServiceLocator.Current.Get<IAudioService>() : null;

            if (audioService == null)
            {
                Debug.LogWarning("[UIHoverSound] AudioService not found!");
                return;
            }

            Debug.Log($"[UIHoverSound] OnPointerEnter triggered on {gameObject.name}");

            // Always use catalog - centralized audio (SRP)
            audioService.PlaySfx(SfxId.UI_Hover);
        }

        #endregion
    }
}