# PowerPulse

> Criado originalmente em 6 de outubro de 2026, 10:16 AM.  
> Esta versão em Markdown é o documento de design vivo do projeto. O `GDD.pdf` permanece como registro original do formato exportado do Notion.  
> Fonte de verdade: estado atual implementado no working tree (código, assets, prefabs, cenas e configurações).

---

## 1. Visão Geral do Jogo

### 1.1 Conceito Principal

PowerPulse é um jogo hyper-casual do gênero endless runner. O jogador controla uma esfera de luz neon em uma pista reta dividida em cinco lanes. O jogador permanece praticamente parado no eixo Z; a pista e os objetos se deslocam em direção à câmera.

Ao longo da pista surgem obstáculos geométricos em cores distintas. Coletar obstáculos com a mesma cor da esfera soma pontos, enquanto colidir com uma cor diferente encerra a partida. A esfera troca de cor ao atravessar portais e pode combinar temporariamente todas as cores com um power-up.

### 1.2 Gênero, Plataforma e Controles

- **Gênero:** Hyper-casual / Endless Runner.
- **Orientação:** Retrato (vertical).
- **Resolução-base:** 1080x1920.
- **Plataformas:** WebGL para desktop e mobile.
- **Controles Mobile:** toque na metade direita/esquerda da tela para dash de 1 lane; arrastar o dedo para cima para pular.
- **Controles Teclado:** A/D ou setas ←/→ para dash lateral; Espaço (com W/seta ↑ como alternativa) para pular.

---

## 2. Experiência do Jogador

### 2.1 Loop Principal

1. A esfera corre automaticamente; a câmera mantém o enquadramento da pista com Y, Z e rotação fixos, acompanhando suavemente apenas o eixo X do jogador.
2. O jogador vê a cor dos obstáculos que se aproximam e compara com a cor ativa da esfera.
3. Ele dá um dash lateral ou pula para se posicionar na lane/altura corretas.
4. Coletar obstáculo da mesma cor = +pontos; tocar cor diferente = fim da run.
5. Portais e power-ups alteram momentaneamente o estado da esfera.
6. A dificuldade cresce com a distância: mais velocidade, mais cores liberadas e padrões de spawn mais densos até o limite de um obstáculo por fileira.
7. Ao morrer, roda uma sequência de morte em várias fases e a tela de Game Over mostra pontuação e recorde local, com reinício em um toque.

### 2.2 Tom e Pilares de Design

- **Fluxo:** controles de um toque, resposta imediata, leitura de cor em frações de segundo.
- **Brilho neon:** materiais emissivos + Bloom do URP; a grade da pista e a esfera reagem à cor ativa.
- **Leitura à primeira vista:** a cor é a informação central; o grid e o trail acompanham a cor do jogador.
- **Sessões curtas:** runs contínuas, reinício imediato e recorde local persistido.
- **Juice:** cada ação tem retorno visual/sonoro forte: trail no dash, partículas de coleta, flash, shake, punch de FOV, portais e a sequência de morte com expansão, estouro e burst.

---

## 3. Game Design

### 3.1 Regras do Jogo

- A pista é reta e dividida em **5 lanes**, com posições X de −2 a +2.
- A cor ativa da esfera pertence ao conjunto de **5 cores**: vermelho, rosa, azul, ciano e roxo.
- **Dash:** 1 input = deslocamento de exatamente 1 lane, rápido, com `TrailRenderer`.
- **Pulo:** vertical, com detecção de chão por raycast; durante o pulo a esfera mantém a lane. Não há pulo duplo.
- O jogador tem o eixo Z travado; a pista, os obstáculos, os portais e os power-ups é que se movem em direção à câmera.
- Colisão com obstáculo da **mesma cor ativa** → +pontos e coleta, com explosão de partículas.
- Colisão com obstáculo de **cor diferente** → fim da run, salvo shield ativo ou `CollectAllColors`.
- Uma cor desbloqueada, mas inativa, continua sendo letal; só a cor ativa e as cores cobertas pelo boost são coletáveis.
- Pontuação por obstáculo = área em unidades: `1x1 = 1`, `1x2 = 2`, `2x1 = 2`, `2x2 = 4`, `3x1 = 3`.
- Portal de cor: cortina translúcida que atravessa as 5 lanes, impossibilitando desvio; aparece a cada **500 m** e libera progressivamente novas cores até o máximo de 5.
- A velocidade da pista aumenta por uma curva configurável conforme a distância percorrida.

### 3.2 Objetivo, Desafio e Recompensa

#### 3.2.1 Objetivo

Sobreviver o máximo possível e acumular a maior pontuação em uma run, coletando os obstáculos da cor correta e desviando os de cor errada.

#### 3.2.2 Desafio

- **Leitura e reação rápidas:** identificar a cor ativa da esfera e a cor dos obstáculos em alta velocidade.
- **Gerenciamento de posição:** escolher lane e altura corretas entre 5 lanes.
- **Pressão crescente:** velocidade, número de cores ativas e densidade de obstáculos aumentam com a distância.

#### 3.2.3 Recompensa

- Feedback imediato e satisfatório: explosão de partículas, som, shake e pontuação subindo.
- Sensação de maestria ao encadear coletas e atravessar portais com a cor correta.

### 3.3 3Cs

#### 3.3.1 Personagem

O personagem jogável é uma esfera de luz neon sem nome próprio, construída com material emissivo que reage ao Bloom do URP. Ela pulsa constantemente e assume, ao longo da run, uma das 5 cores do jogo. A esfera deixa um `TrailRenderer` neon durante o dash, ganha um anel visual quando o shield está ativo e pisca entre as cores durante o `CollectAllColors`.

A cor do material do jogador e do trail é controlada por um multiplicador de emissão global específico do player no `SO_ColorPalette`, separado da emissão usada por VFX, grid e obstáculos. Todos os estados são comunicados por cor, brilho e partículas, garantindo leitura clara mesmo sem áudio.

#### 3.3.2 Controles

- **Mobile:** toque na metade direita da tela → dash de 1 lane para a direita; toque na metade esquerda → dash de 1 lane para a esquerda; arrastar para cima → pulo.
- **Teclado:** A / seta ← (esquerda), D / seta → (direita), Espaço (também W/seta ↑) para pulo.
- **Regra do dash:** 1 input = troca de exatamente 1 lane, com resposta imediata e limite nas lanes −2 e +2.
- **Leitura do input:** via Input System Package, com ações `DashLeft`, `DashRight` e `Jump` no asset `PowerPulseInputActions` e leitura direta de toque no `PlayerController`. O input do jogador só é aceito quando o estado global é `Playing`.

#### 3.3.3 Câmera

A câmera é fixa na perspectiva vertical em Y, Z e rotação, posicionada atrás e acima da esfera, com enquadramento constante da pista. O `CameraFollow` acompanha suavemente apenas o eixo X do jogador para manter a leitura das lanes; ele para de seguir quando o estado é `GameOver`.

Os efeitos são aplicados por um script `CameraFX` em conjunto com o Volume de Pós-processamento do URP: shake de posição na coleta e na morte, punch de FOV no boost, flash de tela e ajustes temporários de Bloom e Chromatic Aberration. Não há uso de Cinemachine.

### 3.4 Mecânicas Principais

#### 3.4.1 Progressão

A dificuldade cresce de forma gradual com a distância percorrida:

- **Velocidade:** curva de `15` para `30` unidades por segundo, com referência de `3000 m`.
- **Cores ativas:** começa com 2 cores e chega a 5; novas cores são liberadas ao atravessar os portais.
- **Obstáculos:** o catálogo reúne formatos de `1x1`, `1x2`, `2x1`, `2x2` e `3x1`, sorteados no spawn com no máximo 1 obstáculo por fileira.
- **Densidade:** limitada por `MaxObstaclesPerRow`, atualmente em 1, com pelo menos uma lane livre por fileira.

#### 3.4.2 Recursos

O único recurso é a pontuação (score), obtida ao coletar obstáculos da cor correta. O valor de cada obstáculo é igual à sua área em unidades: `1x1 = 1`, `1x2 = 2`, `2x1 = 2`, `2x2 = 4`, `3x1 = 3`.

O recorde local é persistido pelo `SaveManager` em `PlayerPrefs` com o JSON `ScoreData` sob a chave `PowerPulse.Score`.

#### 3.4.3 Itens

Os itens são power-ups que aparecem na pista, nunca sobrepostos a obstáculos, nunca entre lanes e respeitando o clearance de portal:

- **Shield:** permite colidir uma vez com uma cor diferente sem morrer; exibe um anel ao redor da esfera e é consumido no uso.
- **CollectAllColors:** permite coletar qualquer cor por **10 segundos**; a esfera pisca com as cores da paleta e o grid acompanha a transição.

O `SO_PowerUpCatalog` guarda tipo, duração, prefab, SFX e VFX de cada item. Um novo boost substitui o anterior; o shield é independente.

#### 3.4.4 Portal de Cor

- **O que é:** uma cortina translúcida que atravessa toda a largura da pista (5 lanes), na cor que a esfera assumirá ao atravessá-la.
- **Frequência:** aparece a cada **500 m**, com `500 m` de distância segura inicial.
- **Obrigatório:** é preciso atravessá-lo; a troca de cor não ocorre se o jogador desviar — o que não é possível, pois o portal cobre as 5 lanes.
- **Função de progressão:** além de trocar a cor, libera a próxima cor da paleta até o máximo de 5. Depois que todas estão desbloqueadas, os portais continuam trocando a cor ativa aleatoriamente entre as cores desbloqueadas.
- **Cor:** definida pela ordem de desbloqueio (`Red → Pink → Blue → Cyan → Purple`) até a quinta cor; aleatória entre as desbloqueadas depois disso.
- **Segurança:** clearance de `40 m` antes do portal e `80 m` depois, além de cooldown de `25 m` sem obstáculos após a travessia.

### 3.6 Obstáculos

#### 3.6.1 Tipos de Obstáculos

- **Formas:** cubos e retângulos em diferentes tamanhos.
- **Prefabs do catálogo:** `Obstacle1x1`, `Obstacle1x2`, `Obstacle2x1`, `Obstacle2x2` e `Obstacle3x1`.
- **Cores:** vermelho, rosa, azul, ciano e roxo, aplicadas no spawn via `MaterialPropertyBlock`.
- **Tamanho = valor:** quanto maior a área, mais pontos vale ao ser coletado.
- Cada obstáculo carrega um `ColorId`; o tamanho é usado para calcular `ScoreValue`.

#### 3.6.2 Comportamento

- Os obstáculos spawnam estáticos e alinhados às lanes.
- Podem ser evitados por troca de lane ou por pulo.
- A largura real do prefab é respeitada no cálculo de lanes válidas: um obstáculo de 2 unidades de largura só spawna onde caibam 2 lanes consecutivas, mantendo pelo menos uma lane livre.

#### 3.6.3 Geração e Spawn

- A pista é gerada em tiles reciclados por um `ObjectPool`, com **20 tiles** de 10 unidades de comprimento na cena `Game`.
- O `TrackManager` move e recicla os tiles; o `SpawnManager` move obstáculos, portais e power-ups com o mesmo delta, usando `Spawn Distance Ahead` de **50 m**.
- Novos obstáculos só aparecem após **50 m** de run segura.
- A cada fileira é sorteado no máximo **1 obstáculo**, com no mínimo uma lane livre.
- `PickFreeLanes` garante que uma fileira nunca bloqueie a pista inteira.
- Power-ups respeitam clearance de obstáculo (`50 m`) e de portal (`30 m`), além de intervalo mínimo de `100 m`.
- O intervalo de power-ups é de **350 m**; o de portais é de **500 m**.

---

## 4. Engenharia

### 4.1 Stack e Pipelines

- **Engine:** Unity 6000.6.4f1.
- **Linguagem:** C#.
- **Versionamento:** Git + GitHub + Git LFS.
- **Render Pipeline:** Universal Render Pipeline (URP), com perfis `PC_RPAsset` e `Mobile_RPAsset`.
- **Plugins/SDKs:**
  - Input System Package.
  - URP Volume / Post Processing.
  - TextMeshPro (UI).
- **Pipelines de conteúdo:** arte e VFX são importados como `.png`/`.fbx`/prefabs; UI usa fontes TextMeshPro; áudio é importado como clipes organizados em `SO_AudioCatalog`.

### 4.2 Metas de Performance

- **Resolução alvo:** 1080x1920 nos perfis mobile; perfis desktop WebGL usam 960x600.
- **FPS alvo:** 60 FPS, com VSync habilitado.
- **Compressão de texturas:** ASTC nos perfis mobile.
- **Otimização:** URP com SRP Batcher, perfis separados para PC e mobile, Profiler integrado.
- **Pós-processamento:** Bloom via URP Volume, Chromatic Aberration e Tonemapping.
- **Atenção ao custo de overdraw**, com partículas e VFX poolados pelo `ObjectPool`.
- **Formatos de tela:** UI e enquadramento responsivos via CanvasScaler (`ScaleWithScreenSize`, 1080x1920, match 0.5).

### 4.4 Detalhes Arquiteturais

#### 4.4.1 Design Pattern

**Composition Root + Service Locator.**

`Bootstraper` é uma classe static com `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]`, executada antes de qualquer cena. Ela possui a guarda `s_Initialized` para não re-executar em domain reload.

O `Bootstraper`:

1. Chama `ServiceLocator.Initialize()`.
2. Carrega o `BootstrapConfig` de `Resources`.
3. Cria e registra os serviços persistentes:
   - `GameManager` como `IGameManager`;
   - `SceneLoader` como `ISceneLoader`, em GameObject persistente;
   - `SaveManager` como `ISaveService`, chamando `Load()`;
   - `AudioManager` como `IAudioService`, em GameObject persistente, com catálogo, mixer e volumes salvos;
   - `UIManager` como `IUIManager`, instanciado do prefab definido no `BootstrapConfig` e marcado com `DontDestroyOnLoad`.

`ServiceLocator` é uma classe com `static ServiceLocator Current` e `Dictionary<Type, IGameService>`, acessível por `ServiceLocator.Current.Get<T>()`. O registro usa `Current.Register<T>()`, com `typeof(T)` como chave.

Serviços persistentes guardam lógica e estado; referências de conteúdo vivem em `BootstrapConfig`, prefabs e objetos de cena (`[SerializeField]`). A comunicação usa:

- **Cena → persistente:** `ServiceLocator.Current.Get<T>()`.
- **Objetos da mesma cena:** referência direta via `[SerializeField]`.
- **Persistente → cena:** eventos C# (`event Action`) expostos pelos serviços.
- **ScriptableObjects:** apenas para conteúdo data-driven e configuração, nunca para substituir managers.

#### 4.4.2 Estrutura de Pastas (Feature-Based)

```text
Assets/
├── Audio/
│   └── AudioCatalog.asset
├── Core/
│   ├── Resources/
│   │   ├── BootstrapConfig.asset
│   │   └── VFXSettings.asset
│   ├── ScriptableObjects/
│   │   ├── ColorPalette.asset
│   │   ├── GameBalance.asset
│   │   ├── InputSettings.asset
│   │   ├── ObstacleCatalog.asset
│   │   └── PowerUpCatalog.asset
│   └── Scripts/
│       ├── Audio/
│       ├── Bootstrap/
│       ├── Camera/
│       ├── Enums/
│       ├── Managers/
│       ├── Pooling/
│       ├── ScriptableObjects/
│       ├── UI/
│       └── VFX/
├── Environment/
│   ├── Obstacles/
│   ├── Portals/
│   ├── PowerUps/
│   ├── Tracks/
│   └── VFX/
├── Player/
│   ├── Prefabs/
│   └── Scripts/
├── Scenes/
│   ├── Menu.unity
│   └── Game.unity
├── Settings/
│   ├── Build Profiles/
│   └── URP assets
├── TextMesh Pro/
└── UI/
    ├── Canvas/
    └── Fonts/
```

#### 4.4.3 Player Architecture

1. **PlayerController:** dono único da posição. Lê o input diretamente pelo Input System e aplica lane + pulo em um único cálculo por frame. Tem o `Rigidbody` e o `TrailRenderer`, trava o eixo Z e usa detecção contínua de colisão.
2. **PlayerColor:** espelho visual do `ScoreManager`. Aplica cor ativa, anel de shield e piscar do boost no material da esfera, no trail e no grid. Não toma decisões de regra.
3. **PlayerCollision:** detecta os triggers e delega a decisão ao `PlayerColor`, que pergunta ao `ScoreManager` se a cor é coletável.
4. **PlayerDeath:** conduz a sequência de morte em fases e, ao final, chama `ScoreManager.CloseRun()` para mudar o estado global para `GameOver`.

### 4.5 Features e Sistemas

| System / Feature | Approach | Notes |
| --- | --- | --- |
| Bootstraper | Composition Root | `static class` com `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` e guarda `s_Initialized`. Cria e registra os serviços persistentes antes de qualquer cena. |
| Service Locator | C# Class | `static ServiceLocator Current` com `Dictionary<Type, IGameService>`; registro via `Register<T>()`, acesso via `Get<T>()`. |
| IGameService | Interface Base | Interface vazia que marca um serviço e aplica a restrição genérica `where T : IGameService`. |
| SceneLoader | Manager Persistente | `LoadScene(sceneName)` com `SceneManager.LoadSceneAsync`, fade in/out em canvas runtime e tempo não escalado. |
| GameManager | Game State Machine | `IGameManager` com `GameState` (`MainMenu`, `Playing`, `Paused`, `GameOver`), `SetState()`, `StateChanged` e controle de `Time.timeScale`. |
| Event System | Locator + C# Events | `event Action` expostos pelos serviços; `StateChanged`, `OnScoreChanged`, `OnCollected`, `OnPlayerDied` etc. notificam 1 ou N listeners. |
| Detecção Trigger | Collider + ColorId | Cada obstáculo carrega um `ColorId`. O `PlayerCollision` pergunta ao `PlayerColor`, que delega ao `ScoreManager`: cor ativa/boost → coleta; caso contrário, shield ou morte. Layers `Player`, `Obstacle`, `PowerUp`, `Portal` e `Track` evitam colisões indevidas. |
| Audio System | Manager Persistente | `AudioManager` com `SO_AudioCatalog` e `MusicId`/`SfxId`, crossfade de música em tempo não escalado, pool de 8 `AudioSource` para SFX e roteamento por `AudioMixer` (`Master`, `Music`, `SFX`). |
| Save System | Manager Persistente | `PlayerPrefs.SetString` com JSON de `ScoreData` e `SettingsData` (`PowerPulse.Score` e `PowerPulse.Settings`), com sanitização de valores inválidos. |
| Input System | Input System Package | Ações `DashLeft`, `DashRight`, `Jump` e mapa `UI` (`Pause`, `Confirm`, `Cancel`) no mesmo `PowerPulseInputActions`; toque lido diretamente no `PlayerController`. |
| Object Pool | MonoBehaviour | Pool genérico por prefab para obstáculos, power-ups, portais, tiles e VFX, com proteção contra double release. |
| Player | MonoBehaviour | `PlayerController` dono da posição; `PlayerColor` espelho visual; `PlayerCollision` delega a regra; `PlayerDeath` conduz a animação de morte. |
| Camera FX | Script + PP | `CameraFollow` fixo em Y/Z/rotação com follow suave no X; `CameraFX` aplica shake, punch de FOV, flash, Bloom/CA e VFX. Sem Cinemachine. |
| Run Manager | Manager da cena `Game` | Dono de velocidade, distância e dificuldade; reage ao estado global e aplica eventos de milestone. |
| SpawnManager | Manager da cena `Game` | Spawna obstáculos, portais e power-ups, move os objetos com o delta do `TrackManager` e aplica clearances e cooldowns. |
| Portal System | Prefab + Pool | Cortina que atravessa as 5 lanes, a cada 500 m; o `SpawnManager` escolhe a cor e aplica a troca ao atravessar. |
| Obstacle System | Prefabs + Catálogo | `SO_ObstacleCatalog` lista os prefabs; o componente `Obstacle` guarda tamanho, cor aplicada no spawn e `ScoreValue`. |
| Power-Up System | Pickups + Pool | `Shield` e `CollectAllColors`, com spawn em lane livre e distância segura de obstáculos e portais. |
| Score System | Manager da cena `Game` | Autoridade de score, recorde, cor ativa, cores desbloqueadas, shield e boost; decide coleta/morte e publica os eventos da run. |
| UI / HUD | Canvas persistente | `UIManager` controla `MainMenu`, `HUD`, `Pause`, `GameOver`, `Options`, `Controls` e `Credits`, com overlays e atalhos `Esc`/`Enter`/`E`. |
| Geração Procedural | Manager + Pool | `TrackManager` recicla os tiles à frente do jogador; `SpawnManager` posiciona os objetos com o mesmo delta e distância configurável. |

### 4.6 Convenções de Código

#### 4.6.1 Naming Conventions

| Tipo | Padrão | Exemplo |
| --- | --- | --- |
| MonoBehaviour (Componente) | PascalCase, sem prefixo | `PlayerController`, `Obstacle`, `TrackManager` |
| Classe C# (Manager) | PascalCase + sufixo `Manager` | `GameManager`, `AudioManager`, `SaveManager` |
| Service (registrado) | PascalCase + sufixo `Service` | `IAudioService`, `ISaveService` |
| Interface | `I` • PascalCase | `IAudioService`, `IGameManager`, `IUIManager` |
| ScriptableObject (Data) | `SO_` • PascalCase + contexto | `SO_ColorPalette`, `SO_ObstacleCatalog`, `SO_PowerUpCatalog` |
| ScriptableObject (Config) | `Config_` • PascalCase | `Config_GameBalance`, `Config_InputSettings`, `Config_VFX` |
| Enum | PascalCase | `ColorId`, `GameState`, `ObstacleBehaviour`, `PowerUpType`, `UIPanel` |
| Constants | `c_` • PascalCase | `c_LaneWidth`, `c_MaxColors` |
| Private serialized | `m_` • PascalCase | `m_DashDuration`, `m_JumpForce` |
| Public | PascalCase, sem prefixo | `CurrentState`, `IsRunning` |
| Private (não serializado) | camelCase | `targetLane`, `isGrounded` |
| Local Variable | camelCase | `inputDirection`, `elapsed` |
| Static | `s_` • PascalCase | `s_Initialized`, `s_PlayerCount` |
| Property | PascalCase, `{ get; private set; }` | `IsGrounded { get; private set; }` |
| Method (event Unity) | PascalCase | `Awake`, `Start`, `OnEnable`, `Update`, `LateUpdate`, `FixedUpdate` |
| Method (custom) | PascalCase | `SetActiveColor()`, `HandleIncompatibleHit()` |
| File (`.cs`) | Igual à classe pública | `PlayerController.cs` |
| File (`.inputactions`) | PascalCase | `PowerPulseInputActions.inputactions` |
| Scene | Name or Name_00 | `Menu`, `Game` |
| Prefab | PascalCase, sem prefixo | `Player`, `Obstacle1x1`, `TrackTile` |
| Folder (feature) | PascalCase | `Core/`, `Player/`, `Environment/` |
| Folder (sub) | PascalCase | `Scripts/`, `Prefabs/`, `Materials/` |

#### 4.6.2 Código Limpo

```csharp
// ==========================================================
// ALL CODE MUST BE WRITTEN IN ENGLISH
// This is an example for all C# code on the project
// ==========================================================

using UnityEngine;
using UnityEngine.InputSystem;
using PowerPulse.Core;
using PowerPulse.Enums;

namespace PowerPulse.Player
{
    /// <summary>Owns the player position: lane dash and jump are resolved together.</summary>
    public class PlayerController : MonoBehaviour
    {
        // ===== SPACING RULES =====
        // 1 blank line between different serialized fields
        // 1 blank line between methods
        // 1 blank line at the start and at the end of every region
        // Tooltip directly above field — NO blank line between them
        // 2 blank lines between regions

        #region STATIC

        private const float c_LaneWidth = 1f;
        private const int c_MinLane = -2;
        private const int c_MaxLane = 2;
        private static int s_PlayerCount = 0;

        #endregion


        #region SERIALIZED FIELDS

        [Header("Movement")]
        [SerializeField, Tooltip("Grounded lane dash duration in seconds")]
        private float m_DashDuration = 0.2f;

        [SerializeField, Tooltip("Upward velocity applied on jump")]
        private float m_JumpForce = 12f;

        [SerializeField, Tooltip("Distance used by the ground raycast")]
        private float m_GroundCheckDistance = 0.6f;

        [SerializeField, Tooltip("Input Actions asset used by the player")]
        private PowerPulseInputActions m_Actions;

        [SerializeField, Tooltip("Trail renderer enabled while dashing")]
        private TrailRenderer m_Trail;

        #endregion


        #region FIELDS

        private Rigidbody m_Rb;
        private InputAction m_DashLeft;
        private InputAction m_DashRight;
        private InputAction m_Jump;
        private int m_TargetLane;
        private bool m_IsGrounded;

        #endregion


        #region PROPERTIES

        public bool IsGrounded => m_IsGrounded;
        public int TargetLane => m_TargetLane;

        #endregion


        #region EVENTS

        public event System.Action OnDashed;
        public event System.Action OnJumped;

        #endregion


        #region UNITY CALLBACKS

        // Self-setup only: cache components and actions.
        private void Awake()
        {
            CacheComponents();
            CacheActions();
        }

        // Register to events and services.
        private void OnEnable()
        {
            s_PlayerCount++;
        }

        // Cross-object setup: read the current state from the service.
        private void Start()
        {
            m_TargetLane = 0;
        }

        // Gather input only — NEVER put logic directly here.
        private void Update()
        {
            GatherInput();
            CheckGround();
        }

        // Physics calls only — use Time.fixedDeltaTime.
        private void FixedUpdate()
        {
            ApplyLaneMovement();
        }

        // Unregister events (mirror of OnEnable).
        private void OnDisable()
        {
            s_PlayerCount--;
        }

        #endregion


        #region PUBLIC METHODS

        /// <summary>Restores movement state when a new run starts.</summary>
        public void ResetMovement(int targetLane = 0)
        {
            m_TargetLane = Mathf.Clamp(targetLane, c_MinLane, c_MaxLane);
            m_Rb.linearVelocity = Vector3.zero;
        }

        #endregion


        #region PRIVATE METHODS

        private void CacheComponents()
        {
            m_Rb = GetComponent<Rigidbody>();
        }

        private void CacheActions()
        {
            m_DashLeft = m_Actions.Player.DashLeft;
            m_DashRight = m_Actions.Player.DashRight;
            m_Jump = m_Actions.Player.Jump;
        }

        private void GatherInput()
        {
            var game = ServiceLocator.Current.Get<IGameManager>();
            if (game.CurrentState != GameState.Playing)
            {
                return;
            }

            if (m_DashLeft.WasPressedThisFrame()) Dash(-1);
            if (m_DashRight.WasPressedThisFrame()) Dash(1);
            if (m_Jump.WasPressedThisFrame() || Keyboard.current.spaceKey.wasPressedThisFrame) Jump();
        }

        private void CheckGround()
        {
            m_IsGrounded = Physics.Raycast(transform.position, Vector3.down, m_GroundCheckDistance);
        }

        private void Dash(int direction)
        {
            int next = Mathf.Clamp(m_TargetLane + direction, c_MinLane, c_MaxLane);
            if (next == m_TargetLane) return;

            m_TargetLane = next;
            StartCoroutine(DashRoutine());
            OnDashed?.Invoke();
        }

        private void Jump()
        {
            if (!m_IsGrounded) return;
            m_Rb.linearVelocity = new Vector3(m_Rb.linearVelocity.x, m_JumpForce, 0f);
            OnJumped?.Invoke();
        }

        private void ApplyLaneMovement()
        {
            float targetX = m_TargetLane * c_LaneWidth;
            float step = 1f / Mathf.Max(m_DashDuration, 0.01f);
            Vector3 velocity = m_Rb.linearVelocity;
            velocity.x = Mathf.MoveTowards(velocity.x, (targetX - transform.position.x) * step, step);
            velocity.z = 0f;
            m_Rb.linearVelocity = velocity;
        }

        /// <summary>Always use coroutines for async flow — NEVER async/await (WebGL + lifecycle compatibility).</summary>
        private System.Collections.IEnumerator DashRoutine()
        {
            if (m_Trail != null) m_Trail.emitting = true;
            float elapsed = 0f;
            while (elapsed < m_DashDuration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (m_Trail != null) m_Trail.emitting = false;
        }

        #endregion
    }
}
```

---

## 5. Level Design

### 5.1 Estrutura Geral do Jogo

O PowerPulse não possui níveis. Toda a experiência acontece em uma run contínua e infinita gerada proceduralmente:

- **Menu:** menu principal, opções, controles e créditos.
- **Game:** a run em si. A pista é reta, dividida em 5 lanes, com câmera de enquadramento fixo em Y/Z/rotação e jogador praticamente parado no eixo Z.
- **Segmentos de pista:** a pista é montada por tiles reciclados pelo `ObjectPool`, reposicionados à frente do jogador pelo `TrackManager`.
- **Fim da run:** a run termina quando o jogador colide com um obstáculo de cor diferente, sem shield e sem `CollectAllColors`.

### 5.3 Balanceamento de Dificuldade

A dificuldade cresce gradualmente com a distância, por múltiplos eixos:

- **Velocidade:** curva de `15` para `30`, com referência de `3000 m`.
- **Cores:** começa com 2 cores; os portais liberam até 5, aumentando a chance de erro.
- **Obstáculos:** spawn estático, com formatos variados no catálogo e no máximo 1 por fileira.
- **Densidade:** controlada por `MaxObstaclesPerRow`, com pelo menos uma lane livre por fileira.
- **Power-ups:** aparecem a cada 350 m, com intervalo mínimo de 100 m e clearances de obstáculo e portal.

O objetivo é manter a run no limite do “quase lá”, premiando leitura e reflexo.

### 5.4 Ritmo de Jogo

- **0–500 m:** aprendizado, poucas cores, obstáculos estáticos e espaço para o jogador se acostumar.
- **A cada 500 m:** um portal de cor marca a transição, troca a cor e libera uma nova cor até o máximo de 5.
- **Depois disso:** aumento de velocidade e manutenção da pressão por leitura de cor; os portais funcionam como marcos visuais do progresso da run.
- **Alto score:** velocidade máxima da curva, 5 cores desbloqueadas e spawn constante de 1 obstáculo por fileira.

### 5.5 Estrutura da Run

- **Geração procedural:** tiles de pista + spawn de obstáculos, portais e power-ups definidos em tempo real.
- **Regras de spawn:** obstáculos alinhados às lanes; power-ups nunca sobrepostos a obstáculos nem entre lanes.
- **Portal:** a cada 500 m, sempre obrigatório.
- **Duração:** ilimitada; a run acaba apenas na colisão fatal.
- **Reinício:** a partir da tela de Game Over, com reset de distância, velocidade, score, cores e spawn.

---

## 6. Arte

### 6.1 Direção de Arte

- **Tema:** neon/TRON, com fundo sólido roxo-escuro e uma grade neon que corta a pista, remetendo a um mundo digital.
- **Materiais:** tudo usa emissão ligada + Bloom do URP, criando o brilho característico. As cores são vivas e saturadas: vermelho, rosa, azul, ciano e roxo.
- **Formas:** geometria pura para a esfera (jogador), cubos/retângulos (obstáculos) e a cortina translúcida (portal). VFX e shields usam assets importados de pacotes de efeitos.
- **Feedback visual:** partículas de explosão ao coletar, anel do shield, flash e shake de câmera, punch de FOV no boost, grid sincronizado com a cor ativa e sequência de morte com expansão/estouro.
- **Legibilidade:** contraste máximo entre a cor ativa da esfera e as cores dos obstáculos, para leitura instantânea em alta velocidade.

---

## 7. Narrativa

Não há narrativa.

---

## 8. Áudio

### 8.1 Trilha Sonora

Trilha eletrônica/synthwave em loop contínuo, alinhada à estética neon. O `AudioManager` usa duas fontes para crossfade e opera em tempo não escalado, funcionando também durante a pausa.

### 8.1.1 Trilhas

- **Menu:** trilha do menu principal.
- **Gameplay_1 / Gameplay_2 / Gameplay_3:** deck de músicas de gameplay, sorteado com Fisher-Yates e reshuffle automático, sem repetição imediata.
- **Death:** trilha de morte, com fade in quando a tela de Game Over aparece.

As músicas são referenciadas por `MusicId` no `SO_AudioCatalog` e roteadas pelo `AudioMixer`.

### 8.2 SFX

Efeitos sonoros curtos e satisfatórios, um para cada ação, referenciados por `SfxId` no catálogo e tocados pelo pool de `AudioSource`:

- `UI_Click`: botões de menu e HUD.
- `UI_Pause` / `UI_Unpause`: botão e tecla Esc.
- `UI_Hover`: passagem do cursor nos botões.
- `Dash`: deslocamento de lane.
- `Jump`: pulo.
- `Collect_Correct`: coleta de obstáculo da cor correta.
- `Portal`: passagem pelo portal de cor.
- `PowerUp_Shield_Collect` / `PowerUp_Shield_Break`: coleta e consumo do shield.
- `PowerUp_CollectAllColors_Collect`, `CollectAllColors_Tick` e `CollectAllColors_End`: início, duração com pitch modulado e fim do boost.
- `Death_Hit`, `Death_Inflate` e `Death_Explode`: sequência sonora da morte, sincronizada com o VFX.

---

## 9. UI/UX

### 9.1 HUD

- Score.
- Distância em metros.
- Botão de Pause.

### 9.2 Menus

#### 9.2.1 Menu Principal

- Jogar.
- Opções.
- Créditos.
- Sair.

#### 9.2.2 Menu de Pausa

- Continuar.
- Opções.
- Voltar ao Menu Principal.

#### 9.2.3 Tela de Game Over

Exibida após a sequência de morte, quando o progresso da animação atinge pelo menos 80%:

- Score final.
- Recorde local.
- Jogar de Novo.
- Menu Principal.

#### 9.2.4 Menu de Opções

- Volumes: master, música e SFX (sliders de 0 a 100, padrão 50).
- Controles.
- Voltar.

O `UIManager` aplica os valores ao `AudioMixer` e salva as configurações no `SaveManager`.

#### 9.2.5 Menu de Controles

- Lista de controles de teclado e toque.
- Botão de Voltar.

#### 9.2.6 Tela de Créditos

- Botão de Skip.

---

## 10. Links e Referências

### 10.1 Links Úteis

- Unity 6.6 Documentation.

### 10.2 Notas Importantes

Este documento é um living document e será atualizado conforme o desenvolvimento avança. O `GDD.pdf` permanece como registro do formato original exportado do Notion; o `GDD.md` é a fonte de verdade legível e versionada do design implementado.

### 10.3 Referências

- Subway Surfers.
- Sled Surfers.
- TRON.
- Geometry Dash.
