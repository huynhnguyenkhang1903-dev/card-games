using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Antigravity.UI
{
    public class TacticalCombatUI : MonoBehaviour
    {
        [Serializable]
        public class CombatCellSlot
        {
            public bool IsPlayerSide;
            public int Row;
            public int Column;

            public Button CellButton;
            public Image BackgroundImage;
            [SerializeField] public Image PedestalDisc = null;
            public Image HighlightFrame;
            public GameObject SelectedHeroBorder;
            public RectTransform UnitVisualRoot;
            public Image PortraitImage;
            public Text NameText;
            public Text StatsText;
            public Slider HpSlider;
            public Text HpText;
            public Slider ShieldSlider;
            public Text ShieldText;
            public Text StatusBadgesText;
            public Text EmptyLabelText;
            public Text FloatingPopupText;

            [Header("Đợt 4: Status Icons, Passive & Boss Phase 2 UI")]
            public Transform StatusIconsContainer;
            public Text PassiveBadgeText;
            public GameObject BossPhaseBarRoot;
            public Text BossPhaseBadgeText;
            public Text RoyalAuthorityBadgeText;
            public Slider BossSecondHpBarSlider;

            [Header("Đứng trên bệ & Thanh Năng lượng / Tuyệt kỹ")]
            [SerializeField] public Image GroundShadow = null;
            [SerializeField] public Slider ResourceSlider = null;
            [SerializeField] public Image ResourceFillImage = null;
            [SerializeField] public Text ResourceText = null;

            [HideInInspector] public Vector2 InitialVisualAnchoredPos;
            [HideInInspector] public bool HasInitialVisualPos;
            [HideInInspector] public Vector2 DefaultVisualAnchoredPos;
            [HideInInspector] public bool HasCachedVisualPos;
            [HideInInspector] public RectTransform StandRectTransform;
            [HideInInspector] public Vector3 BaseStandScale = Vector3.one;
            [HideInInspector] public Vector2 BaseStandAnchoredPos;
            [HideInInspector] public bool HasCachedStandTransform;
            [HideInInspector] public float IdleBreathPhase;
            [HideInInspector] public BattleUnit LastBoundUnit;
            [HideInInspector] public Coroutine PopupCoroutine;
            [HideInInspector] public Coroutine LungeCoroutine;
            [HideInInspector] public Coroutine HitReactionCoroutine;
            [NonSerialized] public Color HitFlashColor;
            [HideInInspector] public List<StatusIconUI> SpawnedStatusIcons = new List<StatusIconUI>();
        }

        [Serializable]
        public class CombatCardSlot
        {
            public Button CardButton;
            public Image BackgroundImage;
            public Image ArtworkImage;
            public Image BorderHighlightImage;
            public Text HeaderTagText;
            public Text CostText;
            public Text CooldownText;
            public Text TitleText;
            public Text StatsLineText;
            public Text DescriptionText;
            public GameObject OverlayObject;
            public Text OverlayText;

            [HideInInspector] public CardData Card;
            [HideInInspector] public BattleUnit OwnerUnit;
            [HideInInspector] public bool IsTactical;
        }

        private enum InteractionMode
        {
            Idle,
            SelectingCardTarget,
            SelectingMoveUnit,
            SelectingMoveDestination
        }

        [Header("Top HUD Bar")]
        public Text StageTitleText;
        public Text EnvironmentText;
        public Text TurnPhaseText;
        public Text ApValueText;
        public Button TacticalMoveButton;
        public Text TacticalMoveButtonText;
        public Button EndTurnButton;
        public Text EndTurnButtonText;
        public Button PauseButton;

        [Header("Combat Banner & Log")]
        public Text ActionBannerText;
        public Text CombatLogHistoryText;

        [Header("2x3 Battlefield Grids (Index = Row * 3 + Col)")]
        public CombatCellSlot[] PlayerCells = new CombatCellSlot[6];
        public CombatCellSlot[] EnemyCells = new CombatCellSlot[6];

        [Header("Cards Hand (3 Selected Hero Slots + 4 Tactical Slots)")]
        public CombatCardSlot[] HeroCardSlots = new CombatCardSlot[3];
        public CombatCardSlot[] TacticalCardSlots = new CombatCardSlot[4];
        public Text HeroCardsHintText;

        [Header("Result Modal")]
        public GameObject ResultModal;
        public Text ResultTitleText;
        public Text ResultDescText;
        [SerializeField] private Button NextStageButton = null;
        public Button RetryButton;
        public Button ReturnPrepButton;
        public Button ReturnLobbyButton;

        [Header("Pause Modal")]
        public GameObject PauseModal;
        public Button PauseResumeButton;
        public Button PauseRetryButton;
        public Button PauseReturnPrepButton;
        public Button PauseReturnLobbyButton;
        public Button PauseMuteButton;
        public Text PauseMuteButtonText;

        [Header("Direct-Play Fallback Assets")]
        public CharacterStats FallbackPaladinStats;
        public CharacterStats FallbackSniperStats;
        public EnemyStats FallbackGoblinStats;
        public EnemyStats FallbackGoblinKingStats;
        public List<CardData> FallbackTacticalCards = new List<CardData>();

        [Header("VFX & Status Icon Prefab (Đợt 4)")]
        public StatusIconUI StatusIconPrefab;

        [Header("Arena Backdrop & Animation Layer")]
        [SerializeField] public Image ArenaBackgroundImage = null;
        [SerializeField] private Sprite Stage1ArenaSprite = null;
        [SerializeField] private Sprite Stage2ArenaSprite = null;
        [SerializeField] public RectTransform CombatAnimationLayer = null;

        [Header("Scene Navigation")]
        public string CombatSceneName = "CombatScene";
        public string PrepSceneName = "PrepScene";
        public string LobbySceneName = "MainMenuScene";

        private Transform unitsRoot;
        private readonly List<CardData> runtimeClonedCards = new List<CardData>();
        private readonly Dictionary<BattleUnit, List<CardData>> heroCardDecks = new Dictionary<BattleUnit, List<CardData>>();
        private readonly List<string> combatLogLines = new List<string>(5);
        private readonly HashSet<BattleUnit> validTargetUnits = new HashSet<BattleUnit>();

        private const string PrefMasterVolumeKey = "Antigravity_MasterVolume";
        private const string PrefMutedKey = "Antigravity_Muted";

        private InteractionMode currentMode = InteractionMode.Idle;
        private BattleUnit selectedHero;
        private BattleUnit activeActingEnemy;
        private CombatCardSlot pendingCardSlot;
        private BattleUnit selectedMoveUnit;
        private bool eventsBound = false;
        private bool turnEventsBound = false;
        private bool isPaused = false;
        private bool isBattleEnding = false;
        private bool rewardGrantedThisBattle = false;
        private Coroutine delayedResultCoroutine;
        private float audioMasterVolume = 1.0f;
        private bool isAudioMuted = false;
        private Texture2D groundShadowTexture;
        private Sprite groundShadowSprite;
        private Sprite pedestalDiscSprite;
        private Sprite pedestalRingSprite;
        private Sprite slashArcSprite;
        private Sprite impactSparkSprite;
        private Sprite projectileSprite;
        private Sprite orbSprite;
        private readonly List<Texture2D> runtimeProceduralTextures = new List<Texture2D>();
        private readonly List<Sprite> runtimeProceduralSprites = new List<Sprite>();
        private readonly List<ActiveAttackAnim> activeAttackAnims = new List<ActiveAttackAnim>();
        private readonly List<Coroutine> activeStandaloneVfxCoroutines = new List<Coroutine>();
        private readonly List<GameObject> activeStandaloneVfxObjects = new List<GameObject>();

        private enum CombatAttackVisualKind
        {
            None,
            MeleeSlash,
            RangedProjectile,
            MageMeteor
        }

        private class ActiveAttackAnim
        {
            public BattleUnit Attacker;
            public CombatCellSlot AttackerCell;
            public RectTransform StandRt;
            public Transform OriginalParent;
            public int OriginalSiblingIndex;
            public Vector2 OriginalAnchorMin;
            public Vector2 OriginalAnchorMax;
            public Vector2 OriginalOffsetMin;
            public Vector2 OriginalOffsetMax;
            public Vector2 OriginalAnchoredPos;
            public Vector2 OriginalPivot;
            public Vector3 OriginalLocalScale;
            public Coroutine Coroutine;
            public readonly List<GameObject> SpawnedVfxObjects = new List<GameObject>();
        }

        private const float ResultModalDelaySeconds = 0.65f;

        private static readonly Color ColorPlayerCellOccupied = new Color(1f, 1f, 1f, 0f);
        private static readonly Color ColorEnemyCellOccupied = new Color(1f, 1f, 1f, 0f);
        private static readonly Color ColorCellEmpty = new Color(1f, 1f, 1f, 0f);
        private static readonly Color ColorPedestalPlayerOccupied = new Color(0.16f, 0.44f, 0.72f, 0.78f);
        private static readonly Color ColorPedestalPlayerEmpty = new Color(0.12f, 0.25f, 0.42f, 0.42f);
        private static readonly Color ColorPedestalEnemyOccupied = new Color(0.66f, 0.18f, 0.24f, 0.78f);
        private static readonly Color ColorPedestalEnemyEmpty = new Color(0.36f, 0.14f, 0.18f, 0.42f);
        private static readonly Color ColorHighlightAttack = new Color(1.00f, 0.34f, 0.28f, 0.92f);
        private static readonly Color ColorHighlightAlly = new Color(0.24f, 0.90f, 0.56f, 0.92f);
        private static readonly Color ColorHighlightMove = new Color(0.28f, 0.78f, 1.00f, 0.92f);
        private static readonly Color ColorHighlightEnemyActing = new Color(1.00f, 0.50f, 0.15f, 0.95f);
        private static readonly Color ColorUltReadyFill = new Color(0.95f, 0.76f, 0.20f, 1.00f);
        private static readonly Color ColorUltChargingFill = new Color(0.18f, 0.48f, 0.86f, 1.00f);
        private static readonly Color ColorHitFlashDamage = new Color(1.00f, 0.30f, 0.30f, 1.00f);
        private static readonly Color ColorHitFlashShield = new Color(0.28f, 0.85f, 1.00f, 1.00f);
        private static readonly Color ColorCardReadyHero = new Color(0.14f, 0.20f, 0.32f, 0.96f);
        private static readonly Color ColorCardReadyTactical = new Color(0.22f, 0.16f, 0.32f, 0.96f);
        private static readonly Color ColorCardDisabled = new Color(0.14f, 0.14f, 0.16f, 0.72f);
        private static readonly Color ColorCardSelected = new Color(0.22f, 0.35f, 0.52f, 1.00f);

        private void Awake()
        {
            isPaused = false;
            isBattleEnding = false;
            rewardGrantedThisBattle = false;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            if (delayedResultCoroutine != null)
            {
                StopCoroutine(delayedResultCoroutine);
                delayedResultCoroutine = null;
            }
            isPaused = false;
            isBattleEnding = false;
            rewardGrantedThisBattle = false;
            Time.timeScale = 1f;
            LoadAndApplyAudioPreferences();
            InitializeSlotListeners();

            if (ResultModal != null)
            {
                ResultModal.SetActive(false);
            }
            if (NextStageButton != null)
            {
                NextStageButton.gameObject.SetActive(false);
            }

            if (PauseModal != null)
            {
                PauseModal.SetActive(false);
            }

            BindStaticAndTurnEvents();
            EnsureManagersExist();
            EnsureGroundShadowSprite();
            EnsureArenaAndCombatVfxAssets();
            ApplyArenaBackdropForStage(BattleSessionData.StageIndex);
            SetupBattlefieldFromSessionOrFallback();

            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.TargetRectResolver = ResolveUnitRect;
            }

            RefreshAllUI();

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.BeginBattleLoop();
            }

            RefreshAllUI();
        }

        private void Update()
        {
            if (!isPaused && !isBattleEnding && Time.timeScale > 0f)
            {
                UpdateIdleBreathing(PlayerCells);
                UpdateIdleBreathing(EnemyCells);
            }

            if (!IsEscapePressedThisFrame()) return;
            if (isBattleEnding) return;
            if (TurnManager.Instance != null && TurnManager.Instance.IsBattleEnded) return;
            if (ResultModal != null && ResultModal.activeSelf) return;
            if (PauseModal == null) return;

            TogglePause();
        }

        private void OnDestroy()
        {
            if (delayedResultCoroutine != null)
            {
                StopCoroutine(delayedResultCoroutine);
                delayedResultCoroutine = null;
            }
            CleanupAllActiveCombatAnimations();
            ClearCellCoroutines(PlayerCells);
            ClearCellCoroutines(EnemyCells);
            isPaused = false;
            isBattleEnding = false;
            rewardGrantedThisBattle = false;
            Time.timeScale = 1f;
            activeActingEnemy = null;

            DestroyAllProceduralAssets();

            if (eventsBound)
            {
                eventsBound = false;
                DamagePipeline.OnDamageCalculated -= HandleDamageCalculated;
                DamagePipeline.OnFloatingTextRequested -= HandleFloatingTextForHitColor;
                DamagePipeline.OnUnitDeath -= HandleUnitDeath;
                DamagePipeline.OnCardGrayOutRequired -= HandleCardGrayOutRequired;
            }

            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.TargetRectResolver = null;
            }

            if (turnEventsBound && TurnManager.Instance != null)
            {
                TurnManager.Instance.OnTurnStateUpdated -= HandleTurnStateUpdated;
                TurnManager.Instance.OnCombatLog -= HandleCombatLog;
                TurnManager.Instance.OnBattleEnded -= HandleBattleEnded;
                TurnManager.Instance.OnEnemyActionPreparing -= HandleEnemyActionPreparing;
                TurnManager.Instance.OnEnemyActionExecuted -= HandleEnemyActionExecuted;
                TurnManager.Instance.OnEnemyAttackTargeted -= HandleEnemyAttackTargeted;
                TurnManager.Instance.OnEnemyActionCompleted -= HandleEnemyActionCompleted;
            }
            turnEventsBound = false;

            ClearRuntimeClonedCards();
        }

        private void ClearRuntimeClonedCards()
        {
            for (int i = 0; i < runtimeClonedCards.Count; i++)
            {
                if (runtimeClonedCards[i] != null)
                {
                    Destroy(runtimeClonedCards[i]);
                }
            }
            runtimeClonedCards.Clear();
            heroCardDecks.Clear();
        }

        private void BindStaticAndTurnEvents()
        {
            if (!eventsBound)
            {
                eventsBound = true;
                DamagePipeline.OnDamageCalculated += HandleDamageCalculated;
                DamagePipeline.OnFloatingTextRequested += HandleFloatingTextForHitColor;
                DamagePipeline.OnUnitDeath += HandleUnitDeath;
                DamagePipeline.OnCardGrayOutRequired += HandleCardGrayOutRequired;
            }

            if (!turnEventsBound && TurnManager.Instance != null)
            {
                turnEventsBound = true;
                TurnManager.Instance.OnTurnStateUpdated += HandleTurnStateUpdated;
                TurnManager.Instance.OnCombatLog += HandleCombatLog;
                TurnManager.Instance.OnBattleEnded += HandleBattleEnded;
                TurnManager.Instance.OnEnemyActionPreparing += HandleEnemyActionPreparing;
                TurnManager.Instance.OnEnemyActionExecuted += HandleEnemyActionExecuted;
                TurnManager.Instance.OnEnemyAttackTargeted += HandleEnemyAttackTargeted;
                TurnManager.Instance.OnEnemyActionCompleted += HandleEnemyActionCompleted;
            }
        }

        private void EnsureManagersExist()
        {
            if (GridManager.Instance == null || TurnManager.Instance == null)
            {
                GameObject mgrObj = GameObject.Find("GameManagers");
                if (mgrObj == null) mgrObj = new GameObject("GameManagers");
                if (GridManager.Instance == null) mgrObj.AddComponent<GridManager>();
                if (TurnManager.Instance == null) mgrObj.AddComponent<TurnManager>();
                BindStaticAndTurnEvents();
            }

            GameObject rootObj = GameObject.Find("CombatBattleUnits");
            if (rootObj == null) rootObj = new GameObject("CombatBattleUnits");
            unitsRoot = rootObj.transform;
        }

        private void InitializeSlotListeners()
        {
            BindGridSlotArray(PlayerCells, true);
            BindGridSlotArray(EnemyCells, false);

            for (int i = 0; i < HeroCardSlots.Length; i++)
            {
                int idx = i;
                CombatCardSlot slot = HeroCardSlots[i];
                if (slot != null && slot.CardButton != null)
                {
                    slot.CardButton.onClick.RemoveAllListeners();
                    slot.CardButton.onClick.AddListener(() => OnCardSlotClicked(slot));
                }
            }

            for (int i = 0; i < TacticalCardSlots.Length; i++)
            {
                CombatCardSlot slot = TacticalCardSlots[i];
                if (slot != null && slot.CardButton != null)
                {
                    slot.CardButton.onClick.RemoveAllListeners();
                    slot.CardButton.onClick.AddListener(() => OnCardSlotClicked(slot));
                }
            }

            if (TacticalMoveButton != null)
            {
                TacticalMoveButton.onClick.RemoveAllListeners();
                TacticalMoveButton.onClick.AddListener(OnTacticalMoveButtonClicked);
            }

            if (EndTurnButton != null)
            {
                EndTurnButton.onClick.RemoveAllListeners();
                EndTurnButton.onClick.AddListener(OnEndTurnButtonClicked);
            }

            if (NextStageButton != null)
            {
                NextStageButton.onClick.RemoveAllListeners();
                NextStageButton.onClick.AddListener(OnNextStageClicked);
            }

            if (RetryButton != null)
            {
                RetryButton.onClick.RemoveAllListeners();
                RetryButton.onClick.AddListener(() => LoadTargetSceneUnpaused(CombatSceneName));
            }

            if (ReturnPrepButton != null)
            {
                ReturnPrepButton.onClick.RemoveAllListeners();
                ReturnPrepButton.onClick.AddListener(() => LoadTargetSceneUnpaused(PrepSceneName));
            }

            if (ReturnLobbyButton != null)
            {
                ReturnLobbyButton.onClick.RemoveAllListeners();
                ReturnLobbyButton.onClick.AddListener(() => LoadTargetSceneUnpaused(LobbySceneName));
            }

            if (PauseButton != null)
            {
                PauseButton.onClick.RemoveAllListeners();
                PauseButton.onClick.AddListener(TogglePause);
            }

            if (PauseResumeButton != null)
            {
                PauseResumeButton.onClick.RemoveAllListeners();
                PauseResumeButton.onClick.AddListener(() => SetPaused(false));
            }

            if (PauseRetryButton != null)
            {
                PauseRetryButton.onClick.RemoveAllListeners();
                PauseRetryButton.onClick.AddListener(() => LoadTargetSceneUnpaused(CombatSceneName));
            }

            if (PauseReturnPrepButton != null)
            {
                PauseReturnPrepButton.onClick.RemoveAllListeners();
                PauseReturnPrepButton.onClick.AddListener(() => LoadTargetSceneUnpaused(PrepSceneName));
            }

            if (PauseReturnLobbyButton != null)
            {
                PauseReturnLobbyButton.onClick.RemoveAllListeners();
                PauseReturnLobbyButton.onClick.AddListener(() => LoadTargetSceneUnpaused(LobbySceneName));
            }

            if (PauseMuteButton != null)
            {
                PauseMuteButton.onClick.RemoveAllListeners();
                PauseMuteButton.onClick.AddListener(OnPauseMuteButtonClicked);
            }
        }

        private static bool IsEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                return true;
            }
#endif
            return false;
        }

        public void TogglePause()
        {
            SetPaused(!isPaused);
        }

        public void SetPaused(bool paused)
        {
            if (paused)
            {
                if (isBattleEnding) return;
                if (TurnManager.Instance != null && TurnManager.Instance.IsBattleEnded) return;
                if (ResultModal != null && ResultModal.activeSelf) return;
            }

            isPaused = paused;
            Time.timeScale = paused ? 0f : 1f;

            if (paused)
            {
                CancelPendingSelection(false);
                UpdatePauseMuteButtonUI();
            }

            if (PauseModal != null)
            {
                PauseModal.SetActive(paused);
                if (paused)
                {
                    PauseModal.transform.SetAsLastSibling();
                }
            }
        }

        private void LoadTargetSceneUnpaused(string sceneName)
        {
            if (delayedResultCoroutine != null)
            {
                StopCoroutine(delayedResultCoroutine);
                delayedResultCoroutine = null;
            }
            CleanupAllActiveCombatAnimations();
            isPaused = false;
            isBattleEnding = false;
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
        }

        public void OnNextStageClicked()
        {
            if (!BattleSessionData.HasValidSetup())
            {
                BattleSessionData.ClearPlayerGrid();
                if (FallbackPaladinStats != null)
                {
                    BattleSessionData.PlayerGridStats[(int)GridRow.Frontline, 1] = FallbackPaladinStats;
                }
                if (FallbackSniperStats != null)
                {
                    BattleSessionData.PlayerGridStats[(int)GridRow.Backline, 1] = FallbackSniperStats;
                }

                BattleSessionData.SelectedTacticalCards.Clear();
                if (FallbackTacticalCards != null)
                {
                    for (int i = 0; i < FallbackTacticalCards.Count && BattleSessionData.SelectedTacticalCards.Count < BattleSessionData.MaxTacticalCards; i++)
                    {
                        if (FallbackTacticalCards[i] != null)
                        {
                            BattleSessionData.SelectedTacticalCards.Add(FallbackTacticalCards[i]);
                        }
                    }
                }
            }

            BattleSessionData.ConfigureStage2ForNextBattle(FallbackGoblinStats, FallbackGoblinKingStats);
            LoadTargetSceneUnpaused(CombatSceneName);
        }

        private void LoadAndApplyAudioPreferences()
        {
            audioMasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolumeKey, 1.0f));
            isAudioMuted = PlayerPrefs.GetInt(PrefMutedKey, 0) == 1;
            AudioListener.volume = isAudioMuted ? 0f : audioMasterVolume;
            UpdatePauseMuteButtonUI();
        }

        private void OnPauseMuteButtonClicked()
        {
            isAudioMuted = !isAudioMuted;
            PlayerPrefs.SetInt(PrefMutedKey, isAudioMuted ? 1 : 0);
            PlayerPrefs.Save();
            AudioListener.volume = isAudioMuted ? 0f : audioMasterVolume;
            UpdatePauseMuteButtonUI();
        }

        private void UpdatePauseMuteButtonUI()
        {
            if (PauseMuteButtonText != null)
            {
                PauseMuteButtonText.text = isAudioMuted
                    ? "ÂM THANH: ĐANG TẮT (Bấm để bật)"
                    : "ÂM THANH: ĐANG BẬT (Bấm để tắt)";
            }
        }

        private void BindGridSlotArray(CombatCellSlot[] cells, bool isPlayerSide)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null) continue;
                cell.IsPlayerSide = isPlayerSide;
                cell.Row = i / GridManager.COLS;
                cell.Column = i % GridManager.COLS;

                if (cell.UnitVisualRoot != null)
                {
                    GetOrCacheVisualOrigin(cell);
                }

                if (cell.FloatingPopupText != null)
                {
                    cell.FloatingPopupText.gameObject.SetActive(false);
                }

                if (cell.CellButton != null)
                {
                    cell.CellButton.onClick.RemoveAllListeners();
                    cell.CellButton.onClick.AddListener(() => OnGridCellClicked(cell));
                }
            }
        }

        private void SetupBattlefieldFromSessionOrFallback()
        {
            if (GridManager.Instance == null) return;
            GridManager.Instance.InitializeGrids();

            foreach (Transform child in unitsRoot)
            {
                Destroy(child.gameObject);
            }

            ClearRuntimeClonedCards();
            selectedHero = null;
            ResetPendingInteractionOnly();

            bool hasSession = BattleSessionData.HasValidSetup();

            string stageTitle = hasSession && !string.IsNullOrEmpty(BattleSessionData.StageName)
                ? BattleSessionData.StageName
                : "Ải 1: Tiền Đồn Goblin";
            string rawEnv = hasSession && !string.IsNullOrEmpty(BattleSessionData.EnvironmentEffectName)
                ? BattleSessionData.EnvironmentEffectName.Trim()
                : "Bình nguyên quang đãng";
            string envTitle = rawEnv.StartsWith("Môi trường:", StringComparison.OrdinalIgnoreCase)
                ? rawEnv
                : $"Môi trường: {rawEnv}";

            if (StageTitleText != null) StageTitleText.text = stageTitle;
            if (EnvironmentText != null) EnvironmentText.text = envTitle;

            List<CardData> allRegisteredCards = new List<CardData>();

            if (hasSession)
            {
                for (int r = 0; r < GridManager.ROWS; r++)
                {
                    for (int c = 0; c < GridManager.COLS; c++)
                    {
                        CharacterStats stats = BattleSessionData.PlayerGridStats[r, c];
                        if (stats != null)
                        {
                            BattleUnit unit = SpawnPlayerUnit(stats, r, c);
                            CreateHeroDeckForUnit(unit, stats, allRegisteredCards);
                        }
                    }
                }
            }
            else
            {
                if (FallbackPaladinStats != null)
                {
                    BattleUnit paladin = SpawnPlayerUnit(FallbackPaladinStats, (int)GridRow.Frontline, 1);
                    CreateHeroDeckForUnit(paladin, FallbackPaladinStats, allRegisteredCards);
                }
                if (FallbackSniperStats != null)
                {
                    BattleUnit sniper = SpawnPlayerUnit(FallbackSniperStats, (int)GridRow.Backline, 1);
                    CreateHeroDeckForUnit(sniper, FallbackSniperStats, allRegisteredCards);
                }
            }

            for (int i = 0; i < HeroCardSlots.Length; i++)
            {
                ClearCardSlot(HeroCardSlots[i]);
            }

            // Spawn Enemies
            if (hasSession && BattleSessionData.EnemySpawns != null && BattleSessionData.EnemySpawns.Count > 0)
            {
                for (int i = 0; i < BattleSessionData.EnemySpawns.Count; i++)
                {
                    EnemySpawnData spawn = BattleSessionData.EnemySpawns[i];
                    if (spawn.Stats != null)
                    {
                        SpawnEnemyUnit(spawn.Stats, spawn.Row, spawn.Column, i + 1);
                    }
                }
            }
            else
            {
                if (FallbackGoblinStats != null)
                {
                    SpawnEnemyUnit(FallbackGoblinStats, (int)GridRow.Frontline, 0, 1);
                    SpawnEnemyUnit(FallbackGoblinStats, (int)GridRow.Frontline, 2, 2);
                }
                if (FallbackGoblinKingStats != null)
                {
                    SpawnEnemyUnit(FallbackGoblinKingStats, (int)GridRow.Backline, 1, 3);
                }
            }

            // Populate Boss minions reference if Boss exists on enemy grid
            foreach (BattleUnit enemy in GridManager.Instance.GetAllLivingUnits(false))
            {
                GoblinKingBossAI boss = enemy.GetComponent<GoblinKingBossAI>();
                if (boss != null)
                {
                    boss.RegisterExistingMinionsFromGrid();
                }
            }

            // Populate Tactical Cards
            List<CardData> tacticalSource = hasSession && BattleSessionData.SelectedTacticalCards != null && BattleSessionData.SelectedTacticalCards.Count > 0
                ? BattleSessionData.SelectedTacticalCards
                : FallbackTacticalCards;

            int tacIdx = 0;
            if (tacticalSource != null)
            {
                for (int i = 0; i < tacticalSource.Count && tacIdx < TacticalCardSlots.Length; i++)
                {
                    CardData src = tacticalSource[i];
                    if (src == null) continue;
                    CardData clone = CloneCardForRuntime(src);
                    allRegisteredCards.Add(clone);
                    BindCardSlot(TacticalCardSlots[tacIdx], clone, null, true);
                    tacIdx++;
                }
            }
            for (int i = tacIdx; i < TacticalCardSlots.Length; i++)
            {
                ClearCardSlot(TacticalCardSlots[i]);
            }

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.RegisterCombatCards(allRegisteredCards);
            }

            AppendCombatLog("Trận chiến bắt đầu! Chạm vào 1 tướng phe ta trên bàn cờ để mở 3 thẻ, hoặc dùng Thẻ Chiến Thuật / [DI CHUYỂN].");
        }

        private BattleUnit SpawnPlayerUnit(CharacterStats stats, int row, int col)
        {
            GameObject go = stats.CharacterPrefab != null
                ? Instantiate(stats.CharacterPrefab, unitsRoot)
                : new GameObject($"Hero_{stats.CharacterName}_{row}_{col}");
            go.transform.SetParent(unitsRoot, false);
            go.name = $"Hero_{stats.CharacterName}_{row}_{col}";

            DisableWorldSpriteRenderers(go);

            BattleUnit unit = go.GetComponent<BattleUnit>();
            if (unit == null) unit = go.AddComponent<BattleUnit>();
            unit.Initialize(stats, true);

            StatusEffectController status = go.GetComponent<StatusEffectController>();
            if (status == null) status = go.AddComponent<StatusEffectController>();

            bool isPaladin = (stats.CharacterID != null && stats.CharacterID.IndexOf("PALADIN", StringComparison.OrdinalIgnoreCase) >= 0)
                             || (stats.CharacterName != null && stats.CharacterName.IndexOf("Paladin", StringComparison.OrdinalIgnoreCase) >= 0);
            bool isSniper = (stats.CharacterID != null && stats.CharacterID.IndexOf("SNIPER", StringComparison.OrdinalIgnoreCase) >= 0)
                            || (stats.CharacterName != null && stats.CharacterName.IndexOf("Sniper", StringComparison.OrdinalIgnoreCase) >= 0)
                            || (stats.CharacterName != null && stats.CharacterName.IndexOf("Xạ Thủ", StringComparison.OrdinalIgnoreCase) >= 0);

            if (isPaladin)
            {
                HeroPaladin paladin = go.GetComponent<HeroPaladin>();
                if (paladin == null) paladin = go.AddComponent<HeroPaladin>();
                paladin.Unit = unit;
                paladin.StatusController = status;
            }
            else if (isSniper)
            {
                HeroSniper sniper = go.GetComponent<HeroSniper>();
                if (sniper == null) sniper = go.AddComponent<HeroSniper>();
                sniper.Unit = unit;
                sniper.StatusController = status;
            }

            GridManager.Instance.PlaceUnit(unit, true, row, col);
            return unit;
        }

        private BattleUnit SpawnEnemyUnit(EnemyStats stats, int row, int col, int index)
        {
            GameObject go = stats.EnemyPrefab != null
                ? Instantiate(stats.EnemyPrefab, unitsRoot)
                : new GameObject($"Enemy_{stats.EnemyName}_{index}");
            go.transform.SetParent(unitsRoot, false);
            go.name = $"Enemy_{stats.EnemyName}_{index}";

            DisableWorldSpriteRenderers(go);

            BattleUnit unit = go.GetComponent<BattleUnit>();
            if (unit == null) unit = go.AddComponent<BattleUnit>();
            unit.Initialize(stats, false);
            if (!stats.IsBoss && index > 1)
            {
                unit.UnitName = $"{stats.EnemyName} #{index}";
            }

            StatusEffectController status = go.GetComponent<StatusEffectController>();
            if (status == null) status = go.AddComponent<StatusEffectController>();

            if (stats.IsBoss)
            {
                GoblinKingBossAI boss = go.GetComponent<GoblinKingBossAI>();
                if (boss == null) boss = go.AddComponent<GoblinKingBossAI>();
                boss.Unit = unit;
                boss.StatusController = status;
                boss.Phase = 1;
                boss.MaxHealthBars = Mathf.Max(2, stats.MaxHealthBars);
                boss.Phase1MaxHP = stats.BaseHP;
                boss.Phase2MaxHP = stats.BaseHP;
                boss.CurrentBossHP = stats.BaseHP;
                boss.DefaultRow = row;
                boss.DefaultColumn = col;
                boss.HasRoyalAuthority = false;

                EnemyStats minionStats = ResolveMinionGoblinStats();
                if (minionStats != null)
                {
                    boss.GoblinMinionStats = minionStats;
                    if (boss.GoblinMinionPrefab == null && minionStats.EnemyPrefab != null)
                    {
                        boss.GoblinMinionPrefab = minionStats.EnemyPrefab;
                    }
                }
            }
            else
            {
                GoblinEnemyAI goblin = go.GetComponent<GoblinEnemyAI>();
                if (goblin == null) goblin = go.AddComponent<GoblinEnemyAI>();
                goblin.Unit = unit;
                goblin.StatusController = status;
            }

            GridManager.Instance.PlaceUnit(unit, false, row, col);
            return unit;
        }

        private EnemyStats ResolveMinionGoblinStats()
        {
            if (FallbackGoblinStats != null) return FallbackGoblinStats;
            if (BattleSessionData.EnemySpawns != null)
            {
                for (int i = 0; i < BattleSessionData.EnemySpawns.Count; i++)
                {
                    EnemyStats candidate = BattleSessionData.EnemySpawns[i].Stats;
                    if (candidate != null && !candidate.IsBoss)
                    {
                        return candidate;
                    }
                }
            }
            return null;
        }

        private static void DisableWorldSpriteRenderers(GameObject root)
        {
            if (root == null) return;
            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = false;
            }
        }

        private void CreateHeroDeckForUnit(BattleUnit unit, CharacterStats stats, List<CardData> registry)
        {
            if (unit == null || stats == null) return;

            List<CardData> deck = new List<CardData>(3);
            if (stats.Cards != null && stats.Cards.Count > 0)
            {
                for (int i = 0; i < stats.Cards.Count; i++)
                {
                    if (stats.Cards[i] == null) continue;
                    CardData clone = CloneCardForRuntime(stats.Cards[i]);
                    registry.Add(clone);
                    deck.Add(clone);
                }
            }

            if (deck.Count == 0)
            {
                CardData fallbackCard = ScriptableObject.CreateInstance<CardData>();
                fallbackCard.CardID = $"CARD_{stats.CharacterID}_BASIC";
                fallbackCard.CardName = $"Công Kích ({GetShortName(stats.CharacterName)})";
                fallbackCard.CardType = CardType.BasicAttack;
                fallbackCard.TargetRange = TargetRange.SingleFrontline;
                fallbackCard.CardCost = 2;
                fallbackCard.Cooldown = 0;
                fallbackCard.CurrentCooldown = 0;
                fallbackCard.DamageMultiplier = 1.0f;
                fallbackCard.Description = $"Đòn đánh cơ bản gây 100% ATK ({stats.BaseATK}) lên 1 mục tiêu Hàng trước.";
                runtimeClonedCards.Add(fallbackCard);
                registry.Add(fallbackCard);
                deck.Add(fallbackCard);
            }

            heroCardDecks[unit] = deck;
        }

        private CardData CloneCardForRuntime(CardData asset)
        {
            CardData clone = Instantiate(asset);
            clone.CurrentCooldown = 0;
            runtimeClonedCards.Add(clone);
            return clone;
        }

        private void BindCardSlot(CombatCardSlot slot, CardData card, BattleUnit owner, bool isTactical)
        {
            if (slot == null) return;
            slot.Card = card;
            slot.OwnerUnit = owner;
            slot.IsTactical = isTactical;
            if (slot.CardButton != null)
            {
                slot.CardButton.gameObject.SetActive(true);
            }
        }

        private void ClearCardSlot(CombatCardSlot slot)
        {
            if (slot == null) return;
            slot.Card = null;
            slot.OwnerUnit = null;
            slot.IsTactical = false;
            if (slot.CardButton != null)
            {
                slot.CardButton.gameObject.SetActive(false);
            }
        }

        private void OnCardSlotClicked(CombatCardSlot slot)
        {
            if (isPaused || isBattleEnding) return;
            if (slot == null || slot.Card == null) return;
            if (TurnManager.Instance == null || !TurnManager.Instance.IsPlayerTurn || TurnManager.Instance.IsEnemyTurnExecuting || TurnManager.Instance.IsBattleEnded)
            {
                return;
            }

            if (currentMode == InteractionMode.SelectingMoveUnit || currentMode == InteractionMode.SelectingMoveDestination)
            {
                ResetPendingInteractionOnly();
                RefreshAllUI();
            }

            if (currentMode == InteractionMode.SelectingCardTarget && pendingCardSlot == slot)
            {
                // Cho phép bấm lần 2 lên thẻ Self / AllAllies / AllEnemies để kích hoạt nhanh, còn lại thì hủy chọn
                if (slot.Card.TargetRange == TargetRange.Self || slot.Card.TargetRange == TargetRange.AllAllies)
                {
                    BattleUnit autoTarget = slot.OwnerUnit != null && !slot.OwnerUnit.IsDead
                        ? slot.OwnerUnit
                        : GetAnyLivingPlayerUnit();
                    if (autoTarget != null)
                    {
                        ExecuteCardOnTarget(slot, autoTarget);
                        return;
                    }
                }
                else if (slot.Card.TargetRange == TargetRange.AllEnemies && GridManager.Instance != null)
                {
                    List<BattleUnit> livingEnemies = GridManager.Instance.GetAllLivingUnits(false);
                    if (livingEnemies.Count > 0)
                    {
                        ExecuteCardOnTarget(slot, livingEnemies[0]);
                        return;
                    }
                }
                CancelPendingSelection();
                return;
            }

            if (!IsCardCurrentlyPlayable(slot, out string blockedReason))
            {
                if (currentMode == InteractionMode.SelectingCardTarget)
                {
                    ResetPendingInteractionOnly();
                    RefreshAllUI();
                }
                if (!string.IsNullOrEmpty(blockedReason))
                {
                    SetBannerText(blockedReason);
                }
                return;
            }

            BattleUnit effectiveCaster = slot.OwnerUnit != null ? slot.OwnerUnit : GetAnyLivingPlayerUnit();
            List<BattleUnit> targets = GridManager.Instance != null
                ? GridManager.Instance.GetValidTargetsForCard(effectiveCaster, slot.Card)
                : new List<BattleUnit>();

            validTargetUnits.Clear();
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null && !targets[i].IsDead)
                {
                    validTargetUnits.Add(targets[i]);
                }
            }

            if (validTargetUnits.Count == 0)
            {
                SetBannerText("Không có mục tiêu hợp lệ trên sân cho lá bài này!");
                return;
            }

            pendingCardSlot = slot;
            selectedMoveUnit = null;
            currentMode = InteractionMode.SelectingCardTarget;

            string rangeHint = GetTargetHint(slot.Card);
            SetBannerText($"[{slot.Card.CardName}] (Tốn {slot.Card.CardCost} AP) — {rangeHint}. {slot.Card.Description}");
            RefreshAllUI();
        }

        private void OnTacticalMoveButtonClicked()
        {
            if (isPaused || isBattleEnding) return;
            if (TurnManager.Instance == null || !TurnManager.Instance.IsPlayerTurn || TurnManager.Instance.IsEnemyTurnExecuting || TurnManager.Instance.IsBattleEnded)
            {
                return;
            }

            if (currentMode == InteractionMode.SelectingMoveUnit || currentMode == InteractionMode.SelectingMoveDestination)
            {
                CancelPendingSelection();
                return;
            }

            pendingCardSlot = null;
            selectedMoveUnit = null;
            validTargetUnits.Clear();
            currentMode = InteractionMode.SelectingMoveUnit;

            SetBannerText("CHẾ ĐỘ DI CHUYỂN: Chọn 1 Tướng phe ta bên trái để đổi vị trí (1 AP — riêng Xạ thủ miễn phí 1 lần/lượt).");
            RefreshAllUI();
        }

        private void OnEndTurnButtonClicked()
        {
            if (isPaused || isBattleEnding) return;
            if (TurnManager.Instance == null || !TurnManager.Instance.IsPlayerTurn || TurnManager.Instance.IsEnemyTurnExecuting || TurnManager.Instance.IsBattleEnded)
            {
                return;
            }

            CancelPendingSelection();
            TurnManager.Instance.EndPlayerTurn();
        }

        private void OnGridCellClicked(CombatCellSlot cell)
        {
            if (isPaused || isBattleEnding) return;
            if (cell == null || TurnManager.Instance == null || !TurnManager.Instance.IsPlayerTurn || TurnManager.Instance.IsEnemyTurnExecuting || TurnManager.Instance.IsBattleEnded)
            {
                return;
            }

            BattleUnit cellUnit = GridManager.Instance != null
                ? GridManager.Instance.GetUnitAt(cell.IsPlayerSide, cell.Row, cell.Column)
                : null;

            if (currentMode == InteractionMode.SelectingCardTarget && pendingCardSlot != null)
            {
                if (cellUnit != null && !cellUnit.IsDead && validTargetUnits.Contains(cellUnit))
                {
                    ExecuteCardOnTarget(pendingCardSlot, cellUnit);
                }
                else
                {
                    string canceledName = pendingCardSlot.Card != null ? pendingCardSlot.Card.CardName : "thẻ";
                    CancelPendingSelection(false);
                    SetBannerText($"Đã hủy chọn [{canceledName}]. Chạm thẻ hoặc Tướng để thao tác tiếp.");
                }
                return;
            }

            if (currentMode == InteractionMode.SelectingMoveUnit)
            {
                if (!cell.IsPlayerSide || cellUnit == null || cellUnit.IsDead)
                {
                    SetBannerText("Vui lòng chọn một Tướng phe ta còn sống để di chuyển!");
                    return;
                }

                StatusEffectController status = cellUnit.GetComponent<StatusEffectController>();
                if (cellUnit.IsRooted || (status != null && status.IsRooted()))
                {
                    SetBannerText($"{cellUnit.UnitName} đang bị Trói chân (Root), không thể di chuyển!");
                    return;
                }

                HeroSniper sniper = cellUnit.GetComponent<HeroSniper>();
                int projectedCost = (sniper != null && !sniper.HasUsedFreeMoveThisTurn) ? 0 : 1;
                if (TurnManager.Instance.CurrentAP < projectedCost)
                {
                    SetBannerText($"Không đủ AP để di chuyển {cellUnit.UnitName} (cần {projectedCost} AP)!");
                    return;
                }

                selectedMoveUnit = cellUnit;
                currentMode = InteractionMode.SelectingMoveDestination;
                string costNote = projectedCost == 0 ? "MIỄN PHÍ 0 AP (Bước Chân Khinh Linh)" : "tốn 1 AP";
                SetBannerText($"Đang di chuyển {cellUnit.UnitName} ({costNote}) — Chọn 1 ô trên lưới phe ta để nhảy hoặc hoán đổi!");
                RefreshAllUI();
                return;
            }

            if (currentMode == InteractionMode.SelectingMoveDestination && selectedMoveUnit != null)
            {
                if (!cell.IsPlayerSide)
                {
                    SetBannerText("Chỉ có thể di chuyển trong lưới 2×3 phe ta!");
                    return;
                }

                if (selectedMoveUnit.Row == cell.Row && selectedMoveUnit.Column == cell.Column)
                {
                    CancelPendingSelection();
                    return;
                }

                HeroSniper sniper = selectedMoveUnit.GetComponent<HeroSniper>();
                int moveCost = (sniper != null && !sniper.HasUsedFreeMoveThisTurn) ? 0 : 1;
                CombatCellSlot sourceCell = FindCellForUnit(selectedMoveUnit);

                CleanupAllActiveCombatAnimations();

                bool moved = GridManager.Instance != null &&
                             GridManager.Instance.TryTacticalMove(selectedMoveUnit, cell.Row, cell.Column, TurnManager.Instance, moveCost);

                if (moved)
                {
                    if (sniper != null && moveCost == 0)
                    {
                        sniper.GetTacticalMoveCost();
                    }
                    ResetCellMotionAndFlash(sourceCell, false);
                    ResetCellMotionAndFlash(cell, true);
                    string msg = moveCost == 0
                        ? $"{selectedMoveUnit.UnitName} dùng Bước Chân Khinh Linh dịch chuyển sang ({GetCellCoordLabel(cell.Row, cell.Column)}) tốn 0 AP!"
                        : $"{selectedMoveUnit.UnitName} di chuyển chiến thuật sang ({GetCellCoordLabel(cell.Row, cell.Column)}) (-1 AP).";
                    AppendCombatLog(msg);
                    SetBannerText(msg);
                    CancelPendingSelection(false);
                    TurnManager.Instance.NotifyTurnStateUpdated();
                }
                else
                {
                    SetBannerText("Không thể di chuyển tới ô đó (đồng minh đang bị Trói hoặc không đủ AP)!");
                }
                return;
            }

            // Ưu tiên 3 (Idle): chạm phe ta để mở/đóng khay 3 thẻ; chạm phe địch để xem chỉ số
            if (cell.IsPlayerSide)
            {
                if (cellUnit == null || cellUnit.IsDead)
                {
                    if (selectedHero != null)
                    {
                        selectedHero = null;
                        SetBannerText("Đã đóng khay thẻ Tướng. Chạm vào 1 tướng phe ta để mở 3 thẻ kỹ năng.");
                        RefreshAllUI();
                    }
                    else
                    {
                        SetBannerText("Ô trống. Chạm vào 1 tướng phe ta đang đứng trên bàn cờ để mở 3 thẻ kỹ năng.");
                    }
                    return;
                }

                if (selectedHero == cellUnit)
                {
                    selectedHero = null;
                    SetBannerText($"Đã bỏ chọn {cellUnit.UnitName}. Chạm vào 1 tướng phe ta bất kỳ để xem thẻ.");
                }
                else
                {
                    selectedHero = cellUnit;
                    string statusSummary = BuildStatusSummary(cellUnit);
                    string statusPart = string.IsNullOrEmpty(statusSummary) ? string.Empty : $" | {statusSummary}";
                    SetBannerText($"Đang chọn {cellUnit.UnitName} — HP: {cellUnit.CurrentHP}/{cellUnit.MaxHP} | Khiên: {cellUnit.CurrentShield} | ATK: {cellUnit.CurrentATK} | DEF: {cellUnit.CurrentDEF}{statusPart}");
                }

                RefreshAllUI();
                return;
            }

            if (cellUnit != null && !cellUnit.IsDead)
            {
                string statusSummary = BuildStatusSummary(cellUnit);
                string statusPart = string.IsNullOrEmpty(statusSummary) ? string.Empty : $" | {statusSummary}";
                SetBannerText($"{cellUnit.UnitName} — HP: {cellUnit.CurrentHP}/{cellUnit.MaxHP} | Khiên: {cellUnit.CurrentShield} | ATK: {cellUnit.CurrentATK} | DEF: {cellUnit.CurrentDEF}{statusPart}");
            }
        }

        private void ExecuteCardOnTarget(CombatCardSlot slot, BattleUnit target)
        {
            if (slot == null || slot.Card == null || TurnManager.Instance == null || GridManager.Instance == null) return;
            if (!IsCardCurrentlyPlayable(slot, out string reason))
            {
                SetBannerText(reason);
                CancelPendingSelection(false);
                return;
            }

            CardData card = slot.Card;
            BattleUnit caster = slot.OwnerUnit != null ? slot.OwnerUnit : GetAnyLivingPlayerUnit();
            if (caster == null) return;

            TurnManager.Instance.CurrentAP -= card.CardCost;
            card.CurrentCooldown = card.Cooldown;

            if (!slot.IsTactical && slot.OwnerUnit != null)
            {
                slot.OwnerUnit.GetComponent<StatusEffectController>()?.TriggerBleedOnAction();
                if (slot.OwnerUnit.IsDead)
                {
                    AppendCombatLog($"{slot.OwnerUnit.UnitName} gục ngã do sát thương Chảy Máu!");
                    CancelPendingSelection(false);
                    TurnManager.Instance.CheckBattleEnd();
                    RefreshAllUI();
                    return;
                }
            }

            float turnBuff = TurnManager.Instance.PlayerTurnDamageBuffPercent;
            bool isAttackCard = false;
            StatusEffectController casterStatus = caster.GetComponent<StatusEffectController>();
            CombatCellSlot preActionTargetCell = FindCellForUnit(target);

            switch (card.CardID)
            {
                case "CARD_PALADIN_BASIC":
                    isAttackCard = true;
                    caster.GetComponent<HeroPaladin>()?.CastNormalAttack(target, turnBuff);
                    AppendCombatLog($"{caster.UnitName} dùng [{card.CardName}] (Blast) đánh vào {target.UnitName}!");
                    break;

                case "CARD_PALADIN_SKILL":
                    caster.GetComponent<HeroPaladin>()?.CastLightWall(target);
                    TriggerPopupOnUnit(target, "+KHIÊN & TẨY", new Color(0.35f, 0.85f, 1f));
                    AppendCombatLog($"{caster.UnitName} dựng [Tường Ánh Sáng] bảo vệ {target.UnitName}!");
                    break;

                case "CARD_PALADIN_ULT":
                    caster.GetComponent<HeroPaladin>()?.CastImmortalVanguard(GridManager.Instance.GetAllLivingUnits(true).ToArray());
                    TriggerPopupOnUnit(caster, "KHIÊU KHÍCH!", new Color(1f, 0.85f, 0.2f));
                    AppendCombatLog($"{caster.UnitName} bật [Tiên Phong Bất Tử]: Khiêu khích + Miễn CC 2L & Hồi máu toàn đội!");
                    break;

                case "CARD_SNIPER_BASIC":
                    isAttackCard = true;
                    caster.GetComponent<HeroSniper>()?.CastWindArrow(target, turnBuff);
                    AppendCombatLog($"{caster.UnitName} bắn [Mũi Tên Gió] trúng {target.UnitName}!");
                    break;

                case "CARD_SNIPER_SKILL":
                    isAttackCard = true;
                    caster.GetComponent<HeroSniper>()?.CastConcussiveArrow(target, turnBuff);
                    AppendCombatLog($"{caster.UnitName} bắn [Mũi Tên Chấn Động] vào {target.UnitName}!");
                    break;

                case "CARD_SNIPER_ULT":
                    isAttackCard = true;
                    caster.GetComponent<HeroSniper>()?.CastPiercingArrow(target.Column, turnBuff);
                    AppendCombatLog($"{caster.UnitName} khai hỏa [Xuyên Tâm Tiễn] xuyên dọc hàng {target.Column + 1}!");
                    break;

                // ===== ASSASSIN (BLEED / POISON + VULNERABILITY / DETONATE DOTS) =====
                case "CARD_ASSASSIN_BASIC":
                    isAttackCard = true;
                    if (!CheckCasterBlindMiss(caster, casterStatus, card))
                    {
                        int dmg = DamagePipeline.CalculateRawDamage(card.FlatDamage, Mathf.RoundToInt(caster.CurrentATK * card.DamageMultiplier), turnBuff, 0f);
                        DamagePipeline.ApplyDamage(target, dmg, false, 1.0f, card.ArmorPenetration);
                        if (!target.IsDead)
                        {
                            target.GetComponent<StatusEffectController>()?.AddStatus(StatusEffectType.Bleed, duration: 2, stack: 1);
                            DamagePipeline.NotifyStatusText(target, "+CHẢY MÁU!");
                        }
                        AppendCombatLog($"{caster.UnitName} tung [{card.CardName}] gây sát thương & gắn Chảy Máu lên {target.UnitName}!");
                    }
                    break;

                case "CARD_ASSASSIN_SKILL":
                    isAttackCard = true;
                    if (!CheckCasterBlindMiss(caster, casterStatus, card))
                    {
                        int dmg = DamagePipeline.CalculateRawDamage(card.FlatDamage, Mathf.RoundToInt(caster.CurrentATK * card.DamageMultiplier), turnBuff, 0f);
                        DamagePipeline.ApplyDamage(target, dmg, false, 1.0f, card.ArmorPenetration);
                        if (!target.IsDead)
                        {
                            StatusEffectController ts = target.GetComponent<StatusEffectController>();
                            ts?.AddStatus(StatusEffectType.Poison, duration: 3, stack: 2);
                            ts?.AddStatus(StatusEffectType.Vulnerability, duration: 2, stack: 1, value: 0.5f);
                            DamagePipeline.NotifyStatusText(target, "+ĐỘC x2 & DỄ THƯƠNG!");
                        }
                        AppendCombatLog($"{caster.UnitName} phóng [{card.CardName}] gắn 2 Độc & Dễ Tổn Thương lên {target.UnitName}!");
                    }
                    break;

                case "CARD_ASSASSIN_ULT":
                    isAttackCard = true;
                    if (!CheckCasterBlindMiss(caster, casterStatus, card))
                    {
                        int dmg = DamagePipeline.CalculateRawDamage(card.FlatDamage, Mathf.RoundToInt(caster.CurrentATK * card.DamageMultiplier), turnBuff, 0f);
                        DamagePipeline.ApplyDamage(target, dmg, false, 1.0f, card.ArmorPenetration);
                        int detonated = 0;
                        if (!target.IsDead)
                        {
                            detonated = target.GetComponent<StatusEffectController>()?.DetonateAllDoTs() ?? 0;
                        }
                        AppendCombatLog(detonated > 0
                            ? $"{caster.UnitName} dùng [{card.CardName}] KÍCH NỔ DoT gây thêm {detonated} sát thương chuẩn!"
                            : $"{caster.UnitName} tung [{card.CardName}] kết liễu {target.UnitName}!");
                    }
                    break;

                // ===== MAGE (BURN / BLIND + SILENCE / AOE BURN) =====
                case "CARD_MAGE_BASIC":
                    isAttackCard = true;
                    if (!CheckCasterBlindMiss(caster, casterStatus, card))
                    {
                        int dmg = DamagePipeline.CalculateRawDamage(card.FlatDamage, Mathf.RoundToInt(caster.CurrentATK * card.DamageMultiplier), turnBuff, 0f);
                        DamagePipeline.ApplyDamage(target, dmg, false, 1.0f, card.ArmorPenetration);
                        if (!target.IsDead)
                        {
                            target.GetComponent<StatusEffectController>()?.AddStatus(StatusEffectType.Burn, duration: 2, stack: 1);
                            DamagePipeline.NotifyStatusText(target, "+THIÊU ĐỐT!");
                        }
                        AppendCombatLog($"{caster.UnitName} bắn [{card.CardName}] thiêu đốt {target.UnitName}!");
                    }
                    break;

                case "CARD_MAGE_SKILL":
                    isAttackCard = true;
                    if (!CheckCasterBlindMiss(caster, casterStatus, card))
                    {
                        int dmg = DamagePipeline.CalculateRawDamage(card.FlatDamage, Mathf.RoundToInt(caster.CurrentATK * card.DamageMultiplier), turnBuff, 0f);
                        List<BattleUnit> blastTargets = GridManager.Instance.GetBlastTargets(false, target.Row, target.Column);
                        GridManager.Instance.ApplyBlastDamage(target.Row, target.Column, dmg, targetPlayerSide: false, secondaryRatio: 0.5f, armorPenetration: card.ArmorPenetration);
                        foreach (BattleUnit bt in blastTargets)
                        {
                            if (bt != null && !bt.IsDead)
                            {
                                StatusEffectController bStatus = bt.GetComponent<StatusEffectController>();
                                bStatus?.AddStatus(StatusEffectType.Blind, duration: 2);
                                bStatus?.AddStatus(StatusEffectType.Silence, duration: 2);
                                DamagePipeline.NotifyStatusText(bt, "+MÙ & CÂM LẶNG!");
                            }
                        }
                        AppendCombatLog($"{caster.UnitName} tung [{card.CardName}] gây Mù (50% trượt) & Câm Lặng!");
                    }
                    break;

                case "CARD_MAGE_ULT":
                    isAttackCard = true;
                    if (!CheckCasterBlindMiss(caster, casterStatus, card))
                    {
                        int dmg = DamagePipeline.CalculateRawDamage(card.FlatDamage, Mathf.RoundToInt(caster.CurrentATK * card.DamageMultiplier), turnBuff, 0f);
                        List<BattleUnit> allEnemies = GridManager.Instance.GetAllLivingUnits(false);
                        foreach (BattleUnit enemy in allEnemies)
                        {
                            if (enemy == null || enemy.IsDead) continue;
                            DamagePipeline.ApplyDamage(enemy, dmg, false, 1.0f, card.ArmorPenetration);
                            if (!enemy.IsDead)
                            {
                                enemy.GetComponent<StatusEffectController>()?.AddStatus(StatusEffectType.Burn, duration: 2, stack: 2);
                            }
                        }
                        AppendCombatLog($"{caster.UnitName} giáng [Bão Lửa Thiên Thạch] thiêu đốt toàn bộ đội hình địch (+2 Burn)!");
                    }
                    break;

                // ===== MAGMA GOLEM (FORCEPUSH / ROOT + SHIELD / FORCEPULL + BLAST) =====
                case "CARD_GOLEM_BASIC":
                    isAttackCard = true;
                    if (!CheckCasterBlindMiss(caster, casterStatus, card))
                    {
                        int dmg = DamagePipeline.CalculateRawDamage(card.FlatDamage, Mathf.RoundToInt(caster.CurrentATK * card.DamageMultiplier), turnBuff, 0f);
                        DamagePipeline.ApplyDamage(target, dmg, false, 1.0f, card.ArmorPenetration);
                        bool pushed = !target.IsDead && GridManager.Instance.ForcePush(target);
                        AppendCombatLog(pushed
                            ? $"{caster.UnitName} đấm văng {target.UnitName} từ Tiền Tuyến ra Hậu Tuyến!"
                            : $"{caster.UnitName} tung [{card.CardName}] giáng mạnh vào {target.UnitName}!");
                    }
                    break;

                case "CARD_GOLEM_SKILL":
                    isAttackCard = true;
                    if (!CheckCasterBlindMiss(caster, casterStatus, card))
                    {
                        int dmg = DamagePipeline.CalculateRawDamage(card.FlatDamage, Mathf.RoundToInt(caster.CurrentATK * card.DamageMultiplier), turnBuff, 0f);
                        DamagePipeline.ApplyDamage(target, dmg, false, 1.0f, card.ArmorPenetration);
                        if (!target.IsDead)
                        {
                            target.GetComponent<StatusEffectController>()?.AddStatus(StatusEffectType.Root, duration: 2);
                            DamagePipeline.NotifyStatusText(target, "+TRÓI CHÂN!");
                        }
                        int shieldAmt = Mathf.RoundToInt(caster.CurrentDEF * Mathf.Max(1.0f, card.ShieldMultiplier));
                        caster.AddShield(shieldAmt);
                        AppendCombatLog($"{caster.UnitName} dùng [{card.CardName}] Trói chân {target.UnitName} & tạo {shieldAmt} Khiên!");
                    }
                    break;

                case "CARD_GOLEM_ULT":
                    isAttackCard = true;
                    if (!CheckCasterBlindMiss(caster, casterStatus, card))
                    {
                        bool pulled = GridManager.Instance.ForcePull(target);
                        int dmg = DamagePipeline.CalculateRawDamage(card.FlatDamage, Mathf.RoundToInt(caster.CurrentATK * card.DamageMultiplier), turnBuff, 0f);
                        GridManager.Instance.ApplyBlastDamage(target.Row, target.Column, dmg, targetPlayerSide: false, secondaryRatio: 0.5f, armorPenetration: card.ArmorPenetration);
                        AppendCombatLog(pulled
                            ? $"{caster.UnitName} Kéo {target.UnitName} lên Tiền Tuyến và kích nổ Blast!"
                            : $"{caster.UnitName} kích hoạt [Hấp Dẫn Nham Thạch] nổ lan hàng ngang!");
                    }
                    break;

                case "CARD_TACTICAL_SHIELD":
                    target.AddShield(120);
                    TriggerPopupOnUnit(target, "+120 KHIÊN", new Color(0.35f, 0.85f, 1f));
                    AppendCombatLog($"Dùng [{card.CardName}]: {target.UnitName} nhận 120 Khiên!");
                    break;

                case "CARD_TACTICAL_ATTACK_UP":
                    TurnManager.Instance.PlayerTurnDamageBuffPercent += 0.25f;
                    foreach (BattleUnit ally in GridManager.Instance.GetAllLivingUnits(true))
                    {
                        DamagePipeline.NotifyStatusText(ally, "+25% CÔNG!");
                        TriggerPopupOnUnit(ally, "+25% CÔNG!", new Color(1f, 0.55f, 0.2f));
                    }
                    AppendCombatLog($"Dùng [{card.CardName}]: Toàn đội tăng +25% Sát thương trong lượt này!");
                    break;

                case "CARD_TACTICAL_CLEANSE":
                    int cleaned = target.GetComponent<StatusEffectController>()?.CleanseDebuffs(-1) ?? 0;
                    DamagePipeline.NotifyStatusText(target, cleaned > 0 ? $"TẨY {cleaned} HIỆU ỨNG" : "SẠCH SẼ");
                    TriggerPopupOnUnit(target, cleaned > 0 ? $"TẨY {cleaned} HIỆU ỨNG" : "SẠCH SẼ", new Color(0.55f, 1f, 0.7f));
                    AppendCombatLog($"Dùng [{card.CardName}]: Thanh tẩy toàn bộ hiệu ứng bất lợi cho {target.UnitName}!");
                    break;

                case "CARD_TACTICAL_HEAL":
                    target.Heal(250);
                    TriggerPopupOnUnit(target, "+250 HP", new Color(0.35f, 1f, 0.45f));
                    AppendCombatLog($"Dùng [{card.CardName}]: Hồi 250 HP cho {target.UnitName}!");
                    break;

                default:
                    isAttackCard = ExecuteGenericCard(card, caster, target, turnBuff);
                    break;
            }

            if (isAttackCard)
            {
                CombatCellSlot resolvedTargetCell = card.CardID == "CARD_GOLEM_BASIC"
                    ? (preActionTargetCell ?? FindCellForUnit(target))
                    : (FindCellForUnit(target) ?? preActionTargetCell);
                TriggerCardAttackAnimation(caster, target, card, resolvedTargetCell);
            }
            else if (card != null)
            {
                Color supportColor = card.CardID == "CARD_PALADIN_ULT" || card.CardID == "CARD_TACTICAL_ATTACK_UP"
                    ? ColorUltReadyFill
                    : (card.CardID == "CARD_PALADIN_SKILL" || card.CardID == "CARD_TACTICAL_SHIELD"
                        ? ColorHitFlashShield
                        : ColorHighlightAlly);
                TriggerSupportPulseVfx(target != null ? target : caster, supportColor);
            }

            CancelPendingSelection(false);
            TurnManager.Instance.NotifyTurnStateUpdated();
            TurnManager.Instance.CheckBattleEnd();
            RefreshAllUI();
        }

        private bool CheckCasterBlindMiss(BattleUnit caster, StatusEffectController casterStatus, CardData card)
        {
            if (casterStatus != null && casterStatus.CheckBlindMiss())
            {
                AppendCombatLog($"{caster.UnitName} đang bị Mù → [{card.CardName}] ĐÁNH TRƯỢT!");
                return true;
            }
            return false;
        }

        private bool ExecuteGenericCard(CardData card, BattleUnit caster, BattleUnit target, float turnBuff)
        {
            StatusEffectController casterStatus = caster.GetComponent<StatusEffectController>();
            int scaledAtk = Mathf.RoundToInt(caster.CurrentATK * Mathf.Max(0.1f, card.DamageMultiplier));
            int rawDamage = DamagePipeline.CalculateRawDamage(card.FlatDamage, scaledAtk, turnBuff, 0f);

            switch (card.TargetRange)
            {
                case TargetRange.BlastRow:
                    if (CheckCasterBlindMiss(caster, casterStatus, card)) return true;
                    GridManager.Instance.ApplyBlastDamage(target.Row, target.Column, rawDamage, targetPlayerSide: false, secondaryRatio: 0.5f, armorPenetration: card.ArmorPenetration);
                    AppendCombatLog($"{caster.UnitName} dùng [{card.CardName}] tấn công lan tại {target.UnitName}!");
                    return true;

                case TargetRange.PierceColumn:
                    if (CheckCasterBlindMiss(caster, casterStatus, card)) return true;
                    GridManager.Instance.ApplyPierceDamage(target.Column, rawDamage, targetPlayerSide: false, frontRatio: 1.0f, backRatio: 0.5f, armorPenetration: card.ArmorPenetration);
                    AppendCombatLog($"{caster.UnitName} dùng [{card.CardName}] xuyên dọc hàng {target.Column + 1}!");
                    return true;

                case TargetRange.AllEnemies:
                    if (CheckCasterBlindMiss(caster, casterStatus, card)) return true;
                    foreach (BattleUnit enemy in GridManager.Instance.GetAllLivingUnits(false))
                    {
                        if (enemy != null && !enemy.IsDead)
                        {
                            DamagePipeline.ApplyDamage(enemy, rawDamage, false, 1.0f, card.ArmorPenetration);
                        }
                    }
                    AppendCombatLog($"{caster.UnitName} dùng [{card.CardName}] tấn công toàn bộ phe địch!");
                    return true;

                case TargetRange.SingleFrontline:
                    if (CheckCasterBlindMiss(caster, casterStatus, card)) return true;
                    DamagePipeline.ApplyDamage(target, rawDamage, false, 1.0f, card.ArmorPenetration);
                    AppendCombatLog($"{caster.UnitName} dùng [{card.CardName}] đánh trúng {target.UnitName}!");
                    return true;

                default:
                    int shield = Mathf.RoundToInt(caster.CurrentDEF * card.ShieldMultiplier);
                    if (shield > 0) target.AddShield(shield);
                    AppendCombatLog($"{caster.UnitName} kích hoạt [{card.CardName}] lên {target.UnitName}!");
                    return false;
            }
        }

        private void ResetPendingInteractionOnly()
        {
            currentMode = InteractionMode.Idle;
            pendingCardSlot = null;
            selectedMoveUnit = null;
            validTargetUnits.Clear();
        }

        private void CancelPendingSelection(bool updateBanner = true)
        {
            ResetPendingInteractionOnly();
            if (updateBanner)
            {
                SetBannerText(selectedHero != null && !selectedHero.IsDead
                    ? $"Đang mở bài của {selectedHero.UnitName}. Chọn thẻ hoặc chạm lại tướng để đóng."
                    : "Chạm vào 1 tướng phe ta trên bàn cờ để mở 3 thẻ, hoặc dùng Thẻ Chiến Thuật / [DI CHUYỂN].");
            }
            RefreshAllUI();
        }

        private bool IsCardCurrentlyPlayable(CombatCardSlot slot, out string blockedReason)
        {
            blockedReason = string.Empty;
            if (slot == null || slot.Card == null)
            {
                return false;
            }

            if (TurnManager.Instance == null || !TurnManager.Instance.IsPlayerTurn || TurnManager.Instance.IsEnemyTurnExecuting || TurnManager.Instance.IsBattleEnded)
            {
                blockedReason = "Chưa đến lượt hành động của phe ta!";
                return false;
            }

            if (!slot.IsTactical)
            {
                if (slot.OwnerUnit == null || slot.OwnerUnit.IsDead)
                {
                    blockedReason = "Tướng sở hữu lá bài này đã tử trận!";
                    return false;
                }

                StatusEffectController status = slot.OwnerUnit.GetComponent<StatusEffectController>();
                if (status != null)
                {
                    if (status.IsStunned())
                    {
                        blockedReason = $"{slot.OwnerUnit.UnitName} đang bị Choáng (Stun), không thể dùng bài!";
                        return false;
                    }
                    if (status.IsSilenced() && slot.Card.CardType != CardType.BasicAttack)
                    {
                        blockedReason = $"{slot.OwnerUnit.UnitName} đang bị Câm Lặng (Silence), chỉ có thể đánh Cơ bản!";
                        return false;
                    }
                }
            }

            if (slot.Card.CurrentCooldown > 0)
            {
                blockedReason = $"[{slot.Card.CardName}] đang hồi chiêu (còn {slot.Card.CurrentCooldown} lượt)!";
                return false;
            }

            if (TurnManager.Instance.CurrentAP < slot.Card.CardCost)
            {
                blockedReason = $"Không đủ AP! Cần {slot.Card.CardCost} AP, hiện chỉ còn {TurnManager.Instance.CurrentAP} AP.";
                return false;
            }

            return true;
        }

        private void HandleTurnStateUpdated()
        {
            TurnManager tm = TurnManager.Instance;
            if (tm == null || tm.IsPlayerTurn || !tm.IsEnemyTurnExecuting || tm.IsBattleEnded)
            {
                activeActingEnemy = null;
            }

            if (tm != null && !tm.IsPlayerTurn)
            {
                selectedHero = null;
                ResetPendingInteractionOnly();
            }
            RefreshAllUI();
        }

        private void HandleEnemyActionPreparing(BattleUnit enemy)
        {
            activeActingEnemy = enemy;
            RefreshGridSlots(EnemyCells, false);
        }

        private void HandleEnemyActionExecuted(BattleUnit enemy)
        {
            // Giữ tương thích chữ ký event cũ; hiệu ứng lao chém chuẩn mục tiêu chạy qua HandleEnemyAttackTargeted
        }

        private void HandleEnemyAttackTargeted(BattleUnit attacker, BattleUnit primaryTarget)
        {
            if (attacker == null || attacker.IsDead) return;
            TriggerEnemyAttackAnimation(attacker, primaryTarget);
        }

        private void HandleEnemyActionCompleted()
        {
            activeActingEnemy = null;
            RefreshGridSlots(EnemyCells, false);
        }

        private void HandleCombatLog(string message)
        {
            AppendCombatLog(message);
            SetBannerText(message);
            RefreshAllUI();
        }

        private void HandleFloatingTextForHitColor(BattleUnit target, string content, DamagePipeline.FloatingTextKind kind)
        {
            if (target == null) return;
            if (kind != DamagePipeline.FloatingTextKind.ShieldLoss
                && kind != DamagePipeline.FloatingTextKind.HPLoss
                && kind != DamagePipeline.FloatingTextKind.TrueDamage)
            {
                return;
            }

            CombatCellSlot cell = FindCellForUnit(target);
            if (cell == null) return;

            cell.HitFlashColor = kind == DamagePipeline.FloatingTextKind.ShieldLoss
                ? ColorHitFlashShield
                : ColorHitFlashDamage;
        }

        private void HandleDamageCalculated(BattleUnit target, int amount, DamagePipeline.DamageType dmgType)
        {
            if (target == null || amount <= 0) return;
            Color popupColor = dmgType == DamagePipeline.DamageType.TrueDamage
                ? new Color(0.85f, 0.45f, 1.0f)
                : new Color(1.0f, 0.35f, 0.30f);
            TriggerPopupOnUnit(target, $"-{amount}", popupColor);
            TriggerHitReactionOnUnit(target);
            RefreshAllUI();
        }

        private void HandleUnitDeath(BattleUnit unit)
        {
            if (unit != null)
            {
                CleanupActiveAttackForAttacker(unit);
                AppendCombatLog($"{unit.UnitName} đã bị hạ gục khỏi sân!");
                if (activeActingEnemy == unit)
                {
                    activeActingEnemy = null;
                }
                if (validTargetUnits.Contains(unit))
                {
                    validTargetUnits.Remove(unit);
                }
                if (selectedMoveUnit == unit)
                {
                    ResetPendingInteractionOnly();
                }
            }

            if (selectedHero == null || selectedHero == unit || selectedHero.IsDead)
            {
                selectedHero = null;
                if (pendingCardSlot != null && !pendingCardSlot.IsTactical &&
                    (pendingCardSlot.OwnerUnit == unit || pendingCardSlot.OwnerUnit == null || pendingCardSlot.OwnerUnit.IsDead))
                {
                    ResetPendingInteractionOnly();
                }
            }

            RefreshAllUI();
        }

        private void HandleCardGrayOutRequired(BattleUnit unit)
        {
            RefreshAllUI();
        }

        private void HandleBattleEnded(bool playerWon)
        {
            if (isBattleEnding)
            {
                return;
            }

            isBattleEnding = true;
            activeActingEnemy = null;

            if (isPaused || (PauseModal != null && PauseModal.activeSelf))
            {
                SetPaused(false);
            }
            else
            {
                isPaused = false;
                Time.timeScale = 1f;
            }

            selectedHero = null;
            CancelPendingSelection(false);

            int stageIndex = BattleSessionData.StageIndex;
            int rewardGold = 0;
            int rewardDiamonds = 0;

            if (playerWon && !rewardGrantedThisBattle)
            {
                rewardGrantedThisBattle = true;
                if (stageIndex == 0)
                {
                    rewardGold = 250;
                    rewardDiamonds = 10;
                }
                else
                {
                    rewardGold = 600;
                    rewardDiamonds = 30;
                }

                PlayerCurrencyStore.AddCurrency(rewardGold, rewardDiamonds);
                string stageLabel = !string.IsNullOrEmpty(BattleSessionData.StageName)
                    ? BattleSessionData.StageName
                    : (stageIndex == 0 ? BattleSessionData.Stage1Name : BattleSessionData.Stage2Name);
                AppendCombatLog($"Phần thưởng {stageLabel}: +{rewardGold} Vàng, +{rewardDiamonds} Kim Cương!");
            }

            SetBannerText(playerWon
                ? "CHIẾN THẮNG! Toàn bộ kẻ địch đã bị tiêu diệt!"
                : "THẤT BẠI! Toàn bộ đội hình phe ta đã gục ngã...");
            RefreshAllUI();

            if (ResultModal == null)
            {
                CleanupAllActiveCombatAnimations();
                return;
            }

            if (delayedResultCoroutine != null)
            {
                StopCoroutine(delayedResultCoroutine);
            }
            delayedResultCoroutine = StartCoroutine(ShowResultModalAfterDelayCoroutine(playerWon, stageIndex, rewardGold, rewardDiamonds));
        }

        private IEnumerator ShowResultModalAfterDelayCoroutine(bool playerWon, int stageIndex, int rewardGold, int rewardDiamonds)
        {
            yield return new WaitForSecondsRealtime(ResultModalDelaySeconds);
            delayedResultCoroutine = null;

            CleanupAllActiveCombatAnimations();

            if (ResultModal == null) yield break;

            if (PauseModal != null && PauseModal.activeSelf)
            {
                PauseModal.SetActive(false);
            }

            ResultModal.SetActive(true);
            ResultModal.transform.SetAsLastSibling();

            if (NextStageButton != null)
            {
                NextStageButton.gameObject.SetActive(playerWon && stageIndex == 0);
            }

            int turns = TurnManager.Instance != null ? TurnManager.Instance.TurnCount : 1;
            int aliveHeroes = GridManager.Instance != null ? GridManager.Instance.GetAllLivingUnits(true).Count : 0;
            string stageName = !string.IsNullOrEmpty(BattleSessionData.StageName)
                ? BattleSessionData.StageName
                : (stageIndex == 0 ? BattleSessionData.Stage1Name : BattleSessionData.Stage2Name);

            if (ResultTitleText != null)
            {
                if (playerWon)
                {
                    ResultTitleText.text = stageIndex == 0 ? "CHIẾN THẮNG ẢI 1!" : "CHIẾN THẮNG HOÀN TẤT!";
                    ResultTitleText.color = new Color(1.0f, 0.85f, 0.25f);
                }
                else
                {
                    ResultTitleText.text = "THẤT BẠI...";
                    ResultTitleText.color = new Color(1.0f, 0.38f, 0.38f);
                }
            }

            if (ResultDescText != null)
            {
                if (playerWon)
                {
                    if (stageIndex == 0)
                    {
                        ResultDescText.text =
                            $"Đã quét sạch {stageName} sau {turns} lượt | Tướng còn sống: {aliveHeroes}\n" +
                            $"Phần thưởng: +{rewardGold} Vàng | +{rewardDiamonds} Kim Cương (Hiện có: {PlayerCurrencyStore.LoadGold():N0} Vàng, {PlayerCurrencyStore.LoadDiamonds():N0} KC)\n" +
                            "Bấm [SANG ẢI 2] để tiếp tục khiêu chiến Điện Vua Goblin!";
                    }
                    else
                    {
                        ResultDescText.text =
                            $"Đã hạ gục Vua Goblin tại {stageName} sau {turns} lượt | Tướng còn sống: {aliveHeroes}\n" +
                            $"Phần thưởng: +{rewardGold} Vàng | +{rewardDiamonds} Kim Cương (Hiện có: {PlayerCurrencyStore.LoadGold():N0} Vàng, {PlayerCurrencyStore.LoadDiamonds():N0} KC)\n" +
                            "Toàn bộ chiến dịch đã được chinh phục!";
                    }
                }
                else
                {
                    ResultDescText.text =
                        $"Đội hình phe ta đã gục ngã tại {stageName} ở lượt {turns}.\n" +
                        "Phần thưởng: 0 Vàng | 0 Kim Cương.\n" +
                        "Hãy quay về màn Đội Hình để điều chỉnh đội ngũ và thử lại!";
                }
            }
        }

        private void SanitizeSelectionState()
        {
            TurnManager tm = TurnManager.Instance;
            bool ended = isBattleEnding || (tm != null && tm.IsBattleEnded);
            bool isPlayerTurn = tm != null && tm.IsPlayerTurn && !tm.IsEnemyTurnExecuting && !ended;

            if (!isPlayerTurn)
            {
                selectedHero = null;
                if (currentMode != InteractionMode.Idle || pendingCardSlot != null || selectedMoveUnit != null)
                {
                    ResetPendingInteractionOnly();
                }
                return;
            }

            if (selectedHero == null || selectedHero.IsDead)
            {
                if (pendingCardSlot != null && !pendingCardSlot.IsTactical &&
                    (pendingCardSlot.OwnerUnit == null || pendingCardSlot.OwnerUnit.IsDead || pendingCardSlot.OwnerUnit == selectedHero))
                {
                    ResetPendingInteractionOnly();
                }
                selectedHero = null;
            }

            if (pendingCardSlot != null)
            {
                if (pendingCardSlot.Card == null || (!pendingCardSlot.IsTactical && (pendingCardSlot.OwnerUnit == null || pendingCardSlot.OwnerUnit.IsDead)))
                {
                    ResetPendingInteractionOnly();
                }
            }

            if (selectedMoveUnit != null && selectedMoveUnit.IsDead)
            {
                ResetPendingInteractionOnly();
            }
        }

        private void SyncHeroCardsTrayToSelection()
        {
            TurnManager tm = TurnManager.Instance;
            bool isPlayerTurn = tm != null && tm.IsPlayerTurn && !tm.IsEnemyTurnExecuting;
            bool ended = isBattleEnding || (tm != null && tm.IsBattleEnded);

            if (!isPlayerTurn || ended || selectedHero == null || selectedHero.IsDead)
            {
                selectedHero = null;
                if (HeroCardSlots != null)
                {
                    for (int i = 0; i < HeroCardSlots.Length; i++)
                    {
                        ClearCardSlot(HeroCardSlots[i]);
                    }
                }

                if (HeroCardsHintText != null)
                {
                    HeroCardsHintText.gameObject.SetActive(true);
                    if (ended)
                    {
                        HeroCardsHintText.text = "Trận đấu đã kết thúc.";
                    }
                    else if (!isPlayerTurn)
                    {
                        HeroCardsHintText.text = "Đang diễn ra lượt phe địch...";
                    }
                    else
                    {
                        HeroCardsHintText.text = "Chạm vào 1 tướng phe ta trên bàn cờ để mở 3 thẻ kỹ năng";
                    }
                }
                return;
            }

            if (HeroCardsHintText != null)
            {
                HeroCardsHintText.gameObject.SetActive(false);
            }

            heroCardDecks.TryGetValue(selectedHero, out List<CardData> deck);
            if (HeroCardSlots == null) return;

            for (int i = 0; i < HeroCardSlots.Length; i++)
            {
                if (deck != null && i < deck.Count && deck[i] != null)
                {
                    BindCardSlot(HeroCardSlots[i], deck[i], selectedHero, false);
                }
                else
                {
                    ClearCardSlot(HeroCardSlots[i]);
                }
            }
        }

        private void RefreshAllUI()
        {
            SanitizeSelectionState();
            RefreshHeaderHUD();
            SyncHeroCardsTrayToSelection();
            RefreshGridSlots(PlayerCells, true);
            RefreshGridSlots(EnemyCells, false);
            RefreshCardSlots(HeroCardSlots);
            RefreshCardSlots(TacticalCardSlots);
        }

        private void RefreshHeaderHUD()
        {
            TurnManager tm = TurnManager.Instance;
            int turn = tm != null ? tm.TurnCount : 1;
            int ap = tm != null ? tm.CurrentAP : 0;
            int maxAp = tm != null ? tm.MaxTurnCost : 0;
            bool isPlayerTurn = tm != null && tm.IsPlayerTurn && !tm.IsEnemyTurnExecuting;
            bool ended = isBattleEnding || (tm != null && tm.IsBattleEnded);

            if (TurnPhaseText != null)
            {
                if (ended)
                    TurnPhaseText.text = $"LƯỢT {turn} | TRẬN ĐẤU ĐÃ KẾT THÚC";
                else if (isPlayerTurn)
                    TurnPhaseText.text = $"LƯỢT {turn} | PHE TA HÀNH ĐỘNG";
                else
                    TurnPhaseText.text = $"LƯỢT {turn} | PHE ĐỊCH HÀNH ĐỘNG...";
            }

            if (ApValueText != null)
            {
                string buffTag = (tm != null && tm.PlayerTurnDamageBuffPercent > 0f)
                    ? $" (+{Mathf.RoundToInt(tm.PlayerTurnDamageBuffPercent * 100f)}% ATK)"
                    : string.Empty;
                ApValueText.text = $"AP: {ap} / {maxAp}{buffTag}";
            }

            if (EndTurnButton != null)
            {
                EndTurnButton.interactable = isPlayerTurn && !ended;
            }
            if (EndTurnButtonText != null)
            {
                EndTurnButtonText.text = isPlayerTurn ? "KẾT THÚC LƯỢT" : "CHỜ PHE ĐỊCH...";
            }

            if (TacticalMoveButton != null)
            {
                TacticalMoveButton.interactable = isPlayerTurn && !ended;
            }
            if (TacticalMoveButtonText != null)
            {
                if (currentMode == InteractionMode.SelectingMoveUnit || currentMode == InteractionMode.SelectingMoveDestination)
                    TacticalMoveButtonText.text = "HỦY DI CHUYỂN";
                else
                    TacticalMoveButtonText.text = "DI CHUYỂN (1 AP)";
            }

            if (PauseButton != null)
            {
                PauseButton.interactable = !ended;
            }
        }

        private void RefreshGridSlots(CombatCellSlot[] cells, bool isPlayerSide)
        {
            if (cells == null || GridManager.Instance == null) return;
            bool battleLocked = isBattleEnding || (TurnManager.Instance != null && TurnManager.Instance.IsBattleEnded);

            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null) continue;

                if (cell.CellButton != null)
                {
                    cell.CellButton.interactable = !battleLocked;
                }

                BattleUnit unit = GridManager.Instance.GetUnitAt(isPlayerSide, cell.Row, cell.Column);
                bool hasLivingUnit = unit != null && !unit.IsDead;
                bool isAttackingCell = HasActiveAttackForCell(cell);

                if (cell.LastBoundUnit != unit || !hasLivingUnit)
                {
                    if (isAttackingCell || cell.LungeCoroutine != null || cell.HitReactionCoroutine != null || cell.LastBoundUnit != null)
                    {
                        CleanupActiveAttackForCell(cell);
                        ResetCellMotionAndFlash(cell, hasLivingUnit);
                    }
                    cell.LastBoundUnit = hasLivingUnit ? unit : null;
                    isAttackingCell = false;
                }

                if (cell.UnitVisualRoot != null)
                {
                    cell.UnitVisualRoot.gameObject.SetActive(hasLivingUnit);
                }

                if (cell.PedestalDisc != null)
                {
                    EnsureArenaAndCombatVfxAssets();
                    if (pedestalDiscSprite != null && cell.PedestalDisc.sprite != pedestalDiscSprite)
                    {
                        cell.PedestalDisc.sprite = pedestalDiscSprite;
                        cell.PedestalDisc.preserveAspect = false;
                    }
                    cell.PedestalDisc.color = isPlayerSide
                        ? (hasLivingUnit ? ColorPedestalPlayerOccupied : ColorPedestalPlayerEmpty)
                        : (hasLivingUnit ? ColorPedestalEnemyOccupied : ColorPedestalEnemyEmpty);
                    cell.PedestalDisc.gameObject.SetActive(true);
                }

                if (cell.GroundShadow != null)
                {
                    EnsureGroundShadowSprite();
                    if (groundShadowSprite != null && cell.GroundShadow.sprite != groundShadowSprite)
                    {
                        cell.GroundShadow.sprite = groundShadowSprite;
                        cell.GroundShadow.color = new Color(0f, 0f, 0f, 0.72f);
                        cell.GroundShadow.preserveAspect = false;
                    }
                    cell.GroundShadow.gameObject.SetActive(hasLivingUnit);
                }

                if (cell.EmptyLabelText != null)
                {
                    cell.EmptyLabelText.gameObject.SetActive(!hasLivingUnit);
                    if (!hasLivingUnit)
                    {
                        cell.EmptyLabelText.text = GetCompactCellCoordLabel(cell.Row, cell.Column);
                    }
                }

                if (cell.BackgroundImage != null && cell.HitReactionCoroutine == null)
                {
                    cell.BackgroundImage.color = ResolveBaseBackgroundColor(cell, hasLivingUnit);
                }

                if (cell.SelectedHeroBorder != null)
                {
                    EnsureArenaAndCombatVfxAssets();
                    Image borderImg = cell.SelectedHeroBorder.GetComponent<Image>();
                    if (borderImg != null && pedestalRingSprite != null && borderImg.sprite != pedestalRingSprite)
                    {
                        borderImg.sprite = pedestalRingSprite;
                        borderImg.preserveAspect = false;
                    }
                    bool showSelectedHero = isPlayerSide && hasLivingUnit && selectedHero != null && unit == selectedHero;
                    cell.SelectedHeroBorder.SetActive(showSelectedHero);
                }

                if (cell.HighlightFrame != null)
                {
                    EnsureArenaAndCombatVfxAssets();
                    if (pedestalRingSprite != null && cell.HighlightFrame.sprite != pedestalRingSprite)
                    {
                        cell.HighlightFrame.sprite = pedestalRingSprite;
                        cell.HighlightFrame.preserveAspect = false;
                    }

                    bool highlight = false;
                    Color hColor = Color.clear;
                    bool isPlayerTurn = TurnManager.Instance == null || TurnManager.Instance.IsPlayerTurn;

                    if (currentMode == InteractionMode.SelectingCardTarget && hasLivingUnit && validTargetUnits.Contains(unit))
                    {
                        highlight = true;
                        hColor = isPlayerSide ? ColorHighlightAlly : ColorHighlightAttack;
                    }
                    else if (currentMode == InteractionMode.SelectingMoveUnit && isPlayerSide && hasLivingUnit)
                    {
                        StatusEffectController st = unit.GetComponent<StatusEffectController>();
                        if (!unit.IsRooted && (st == null || !st.IsRooted()))
                        {
                            highlight = true;
                            hColor = ColorHighlightMove;
                        }
                    }
                    else if (currentMode == InteractionMode.SelectingMoveDestination && isPlayerSide)
                    {
                        if (unit == selectedMoveUnit)
                        {
                            highlight = true;
                            hColor = new Color(1f, 0.85f, 0.2f, 0.92f);
                        }
                        else if (!hasLivingUnit || (!unit.IsRooted && (unit.GetComponent<StatusEffectController>()?.IsRooted() != true)))
                        {
                            highlight = true;
                            hColor = ColorHighlightMove;
                        }
                    }
                    else if (!isPlayerSide && !isPlayerTurn && hasLivingUnit && activeActingEnemy != null && unit == activeActingEnemy)
                    {
                        highlight = true;
                        hColor = ColorHighlightEnemyActing;
                    }

                    cell.HighlightFrame.gameObject.SetActive(highlight);
                    if (highlight) cell.HighlightFrame.color = hColor;
                }

                if (!hasLivingUnit)
                {
                    if (cell.StandRectTransform != null && !isAttackingCell)
                    {
                        cell.StandRectTransform.localScale = Vector3.one;
                    }
                    continue;
                }

                if (cell.PortraitImage != null)
                {
                    Sprite standSprite = ResolveStandSprite(unit);
                    cell.PortraitImage.sprite = standSprite;
                    cell.PortraitImage.preserveAspect = true;
                    if (cell.HitReactionCoroutine == null)
                    {
                        cell.PortraitImage.color = ResolveBasePortraitColor(cell, unit);
                    }

                    RectTransform standRt = cell.StandRectTransform != null
                        ? cell.StandRectTransform
                        : cell.PortraitImage.rectTransform;
                    cell.StandRectTransform = standRt;
                    if (standRt != null)
                    {
                        if (!cell.HasCachedStandTransform && !isAttackingCell)
                        {
                            cell.BaseStandAnchoredPos = standRt.anchoredPosition;
                            cell.HasCachedStandTransform = true;
                            cell.IdleBreathPhase = ((cell.Row * GridManager.COLS + cell.Column) * 1.15f) + (isPlayerSide ? 0f : 0.65f);
                        }

                        float facingX = ResolveStandFacingScaleX(unit);
                        cell.BaseStandScale = new Vector3(facingX, 1f, 1f);
                        if (cell.LungeCoroutine == null && cell.HitReactionCoroutine == null && !isAttackingCell)
                        {
                            standRt.localScale = cell.BaseStandScale;
                        }
                    }
                }

                GoblinKingBossAI boss = unit.GetComponent<GoblinKingBossAI>();
                if (cell.NameText != null)
                {
                    string shortName = GetShortName(unit.UnitName);
                    string roleTag = boss != null ? $" [P{boss.CurrentPhase}]" : string.Empty;
                    cell.NameText.text = $"{shortName}{roleTag}";
                }

                if (cell.PassiveBadgeText != null)
                {
                    cell.PassiveBadgeText.gameObject.SetActive(false);
                }

                if (cell.BossPhaseBarRoot != null)
                {
                    cell.BossPhaseBarRoot.SetActive(boss != null);
                    if (boss != null)
                    {
                        if (cell.BossPhaseBadgeText != null)
                        {
                            cell.BossPhaseBadgeText.text = $"PHASE {boss.CurrentPhase}/{Mathf.Max(2, boss.MaxHealthBars)}";
                        }
                        if (cell.BossSecondHpBarSlider != null)
                        {
                            cell.BossSecondHpBarSlider.maxValue = 1f;
                            cell.BossSecondHpBarSlider.value = boss.CurrentPhase == 1 ? 1f : 0f;
                        }
                        if (cell.RoyalAuthorityBadgeText != null)
                        {
                            bool showRoyal = boss.CurrentPhase >= 2;
                            cell.RoyalAuthorityBadgeText.gameObject.SetActive(showRoyal);
                            if (showRoyal)
                            {
                                cell.RoyalAuthorityBadgeText.text = boss.HasRoyalAuthority
                                    ? "UY QUYỀN (150 DEF + MIỄN CC)"
                                    : "PHÁ GIÁP (30 DEF)";
                                cell.RoyalAuthorityBadgeText.color = boss.HasRoyalAuthority
                                    ? new Color(1.0f, 0.84f, 0.22f)
                                    : new Color(0.70f, 0.85f, 0.95f);
                            }
                        }
                    }
                }

                if (cell.StatsText != null)
                {
                    cell.StatsText.text = $"ATK {unit.CurrentATK} | DEF {unit.CurrentDEF}";
                }

                if (cell.HpSlider != null)
                {
                    cell.HpSlider.maxValue = Mathf.Max(1, unit.MaxHP);
                    cell.HpSlider.value = Mathf.Clamp(unit.CurrentHP, 0, cell.HpSlider.maxValue);
                }

                if (cell.HpText != null)
                {
                    string barPrefix = boss != null ? $"Thanh {boss.CurrentPhase}/{Mathf.Max(2, boss.MaxHealthBars)} | " : string.Empty;
                    cell.HpText.text = $"{barPrefix}{unit.CurrentHP}/{unit.MaxHP}";
                }

                if (cell.ShieldSlider != null)
                {
                    cell.ShieldSlider.gameObject.SetActive(unit.CurrentShield > 0);
                    if (unit.CurrentShield > 0)
                    {
                        cell.ShieldSlider.maxValue = Mathf.Max(100, unit.MaxHP);
                        cell.ShieldSlider.value = Mathf.Clamp(unit.CurrentShield, 0, cell.ShieldSlider.maxValue);
                    }
                }

                if (cell.ShieldText != null)
                {
                    cell.ShieldText.text = unit.CurrentShield > 0 ? $"Khiên +{unit.CurrentShield}" : string.Empty;
                }

                RefreshCellResourceBar(cell, unit, isPlayerSide);
                RefreshCellStatusIcons(cell, unit);
            }
        }

        private void RefreshCellStatusIcons(CombatCellSlot cell, BattleUnit unit)
        {
            if (cell == null || unit == null) return;
            StatusEffectController st = unit.GetComponent<StatusEffectController>();
            List<ActiveStatus> activeList = st != null ? st.ActiveStatuses : null;

            bool useIconUI = cell.StatusIconsContainer != null && StatusIconPrefab != null;
            if (cell.StatusIconsContainer != null)
            {
                cell.StatusIconsContainer.gameObject.SetActive(useIconUI);
            }
            if (cell.StatusBadgesText != null)
            {
                cell.StatusBadgesText.gameObject.SetActive(!useIconUI);
                if (!useIconUI)
                {
                    cell.StatusBadgesText.text = BuildStatusSummary(unit);
                }
            }

            if (!useIconUI) return;

            int neededCount = activeList != null ? activeList.Count : 0;
            while (cell.SpawnedStatusIcons.Count < neededCount)
            {
                StatusIconUI icon = Instantiate(StatusIconPrefab, cell.StatusIconsContainer);
                cell.SpawnedStatusIcons.Add(icon);
            }

            for (int i = 0; i < cell.SpawnedStatusIcons.Count; i++)
            {
                StatusIconUI icon = cell.SpawnedStatusIcons[i];
                if (icon == null) continue;

                bool active = activeList != null && i < neededCount &&
                    (StatusEffectController.IsDoTEffect(activeList[i].Type) ? activeList[i].Stack > 0 : activeList[i].Duration > 0);

                icon.gameObject.SetActive(active);
                if (active)
                {
                    ActiveStatus s = activeList[i];
                    icon.SetStatus(s.Type, Mathf.Max(1, s.Stack), Mathf.Max(1, s.Duration));
                }
            }
        }

        private void RefreshCardSlots(CombatCardSlot[] slots)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                CombatCardSlot slot = slots[i];
                if (slot == null || slot.Card == null) continue;

                CardData card = slot.Card;
                bool isSelected = currentMode == InteractionMode.SelectingCardTarget && pendingCardSlot == slot;
                bool playable = IsCardCurrentlyPlayable(slot, out _);

                if (slot.CardButton != null)
                {
                    bool battleLocked = isBattleEnding || (TurnManager.Instance != null && TurnManager.Instance.IsBattleEnded);
                    slot.CardButton.interactable = !battleLocked;
                }

                if (slot.BackgroundImage != null)
                {
                    if (isSelected)
                        slot.BackgroundImage.color = ColorCardSelected;
                    else if (!playable)
                        slot.BackgroundImage.color = ColorCardDisabled;
                    else
                        slot.BackgroundImage.color = slot.IsTactical ? ColorCardReadyTactical : ColorCardReadyHero;
                }

                if (slot.BorderHighlightImage != null)
                {
                    slot.BorderHighlightImage.gameObject.SetActive(isSelected);
                }

                if (slot.HeaderTagText != null)
                {
                    string ownerLabel = slot.IsTactical
                        ? "CHIẾN THUẬT • BỔ TRỢ"
                        : (slot.OwnerUnit != null ? slot.OwnerUnit.UnitName : "Tướng");
                    slot.HeaderTagText.text = slot.IsTactical
                        ? ownerLabel
                        : $"{ownerLabel} • {GetCardTypeLabel(card.CardType)}";
                }

                if (slot.CostText != null)
                {
                    slot.CostText.text = slot.IsTactical ? $"{card.CardCost}" : $"{card.CardCost} AP";
                    bool enoughAp = TurnManager.Instance == null || TurnManager.Instance.CurrentAP >= card.CardCost;
                    slot.CostText.color = enoughAp ? new Color(1.0f, 0.90f, 0.25f) : new Color(1.0f, 0.35f, 0.35f);
                }

                if (slot.CooldownText != null)
                {
                    if (card.CurrentCooldown > 0)
                    {
                        slot.CooldownText.text = $"HỒI {card.CurrentCooldown}L";
                        slot.CooldownText.color = new Color(1.0f, 0.45f, 0.45f);
                    }
                    else
                    {
                        slot.CooldownText.text = card.Cooldown > 0 ? $"CD {card.Cooldown}L" : "CD 0";
                        slot.CooldownText.color = new Color(0.75f, 0.88f, 1.0f);
                    }
                }

                if (slot.TitleText != null)
                {
                    slot.TitleText.text = card.CardName;
                }

                if (slot.StatsLineText != null)
                {
                    slot.StatsLineText.text = BuildCardShortStatLine(card);
                }

                if (slot.DescriptionText != null)
                {
                    slot.DescriptionText.text = !string.IsNullOrEmpty(card.Description)
                        ? card.Description
                        : BuildCardShortStatLine(card);
                }

                if (slot.ArtworkImage != null)
                {
                    bool hasArt = card != null && card.CardArtwork != null;
                    slot.ArtworkImage.gameObject.SetActive(hasArt);
                    if (hasArt)
                    {
                        slot.ArtworkImage.sprite = card.CardArtwork;
                        slot.ArtworkImage.preserveAspect = true;
                    }
                }

                string overlayReason = GetCardLockOverlayReason(slot);
                if (slot.OverlayObject != null)
                {
                    slot.OverlayObject.SetActive(!string.IsNullOrEmpty(overlayReason));
                }
                if (slot.OverlayText != null)
                {
                    slot.OverlayText.text = overlayReason;
                }
            }
        }

        private string GetCardLockOverlayReason(CombatCardSlot slot)
        {
            if (slot == null || slot.Card == null) return string.Empty;

            if (!slot.IsTactical)
            {
                if (slot.OwnerUnit == null || slot.OwnerUnit.IsDead)
                    return "TỬ TRẬN";

                StatusEffectController st = slot.OwnerUnit.GetComponent<StatusEffectController>();
                if (st != null)
                {
                    if (st.IsStunned()) return "BỊ CHOÁNG";
                    if (st.IsSilenced() && slot.Card.CardType != CardType.BasicAttack) return "CÂM LẶNG";
                }
            }

            if (slot.Card.CurrentCooldown > 0)
            {
                return $"HỒI: {slot.Card.CurrentCooldown}L";
            }

            return string.Empty;
        }

        private string BuildStatusSummary(BattleUnit unit)
        {
            StatusEffectController st = unit.GetComponent<StatusEffectController>();
            List<string> tags = new List<string>();

            if (unit.HasTaunt) tags.Add("[Khiêu khích]");
            if (unit.IsRooted) tags.Add("[Trói]");

            if (st != null && st.ActiveStatuses != null)
            {
                for (int i = 0; i < st.ActiveStatuses.Count; i++)
                {
                    ActiveStatus s = st.ActiveStatuses[i];
                    if (s.Duration <= 0) continue;
                    switch (s.Type)
                    {
                        case StatusEffectType.Stun: tags.Add($"[Choáng {s.Duration}L]"); break;
                        case StatusEffectType.Silence: tags.Add($"[Câm {s.Duration}L]"); break;
                        case StatusEffectType.CCImmunity: tags.Add($"[Miễn CC {s.Duration}L]"); break;
                        case StatusEffectType.Vulnerability: tags.Add($"[Dễ thương {s.Duration}L]"); break;
                        case StatusEffectType.Poison: tags.Add($"[Độc x{s.Stack}]"); break;
                        case StatusEffectType.Bleed: tags.Add($"[Chảy máu x{s.Stack}]"); break;
                        case StatusEffectType.Blind: tags.Add($"[Mù {s.Duration}L]"); break;
                        case StatusEffectType.Burn: tags.Add($"[Thiêu đốt x{s.Stack}]"); break;
                    }
                }
            }

            return string.Join(" ", tags);
        }

        private static string BuildCardShortStatLine(CardData card)
        {
            if (card == null) return string.Empty;
            string range = card.TargetRange switch
            {
                TargetRange.SingleFrontline => "1 Địch R0",
                TargetRange.BlastRow => "Nổ Lan Hàng",
                TargetRange.PierceColumn => "Xuyên Dọc Cột",
                TargetRange.AnyAlly => "1 Đồng Minh",
                TargetRange.AllAllies => "Toàn Đội",
                TargetRange.Self => "Bản Thân",
                TargetRange.AllEnemies => "Toàn Bộ Địch",
                _ => "Mục Tiêu"
            };

            if (card.DamageMultiplier > 0f)
            {
                return $"{range} | {Mathf.RoundToInt(card.DamageMultiplier * 100f)}% ATK";
            }
            if (card.ShieldMultiplier > 0f)
            {
                return $"{range} | Khiên";
            }
            return $"{range} | CD {card.Cooldown}L";
        }

        private static string GetTargetHint(CardData card)
        {
            return card.TargetRange switch
            {
                TargetRange.SingleFrontline => "Chọn 1 Kẻ Địch ở Tiền Tuyến (trừ khi đã trống)",
                TargetRange.BlastRow => "Chọn tâm 1 Kẻ Địch Hàng trước để gây Nổ Lan",
                TargetRange.PierceColumn => "Chọn 1 Kẻ Địch bất kỳ để thi triển dọc làn đó",
                TargetRange.AnyAlly => "Chọn 1 Đồng Minh bên trái",
                TargetRange.AllAllies => "Chọn Đồng Minh hoặc bấm lại thẻ để áp dụng Toàn Đội",
                TargetRange.Self => "Chọn Bản Thân hoặc bấm lại thẻ để kích hoạt",
                TargetRange.AllEnemies => "Chọn 1 Kẻ Địch hoặc bấm lại thẻ để tấn công Toàn Bộ Địch",
                _ => "Chọn mục tiêu tô sáng"
            };
        }

        private static string GetCardTypeLabel(CardType type)
        {
            return type switch
            {
                CardType.BasicAttack => "Cơ Bản",
                CardType.Skill => "Kỹ Năng",
                CardType.Ultimate => "Tuyệt Kỹ",
                CardType.Tactical => "Chiến Thuật",
                _ => "Thẻ"
            };
        }

        private static string GetCellCoordLabel(int row, int col)
        {
            string rowPrefix = row == (int)GridRow.Frontline ? "Tiền Tuyến" : "Hậu Tuyến";
            return $"{rowPrefix} {col + 1}";
        }

        private static string GetCompactCellCoordLabel(int row, int col)
        {
            string rowPrefix = row == (int)GridRow.Frontline ? "TT" : "HT";
            return $"{rowPrefix} {col + 1}";
        }

        private CombatCellSlot FindCellByCoord(bool isPlayerSide, int row, int col)
        {
            CombatCellSlot[] pool = isPlayerSide ? PlayerCells : EnemyCells;
            int idx = row * GridManager.COLS + col;
            if (pool != null && idx >= 0 && idx < pool.Length)
            {
                return pool[idx];
            }
            return null;
        }

        private static string GetShortName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return "Đơn vị";
            int parenIdx = fullName.IndexOf('(');
            if (parenIdx > 0) return fullName.Substring(0, parenIdx).Trim();
            return fullName.Length > 14 ? fullName.Substring(0, 14) : fullName;
        }

        private BattleUnit GetAnyLivingPlayerUnit()
        {
            if (GridManager.Instance == null) return null;
            List<BattleUnit> living = GridManager.Instance.GetAllLivingUnits(true);
            return living.Count > 0 ? living[0] : null;
        }

        private void SetBannerText(string text)
        {
            if (ActionBannerText != null)
            {
                ActionBannerText.text = text;
            }
        }

        private void AppendCombatLog(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            combatLogLines.Add("• " + line);
            while (combatLogLines.Count > 3)
            {
                combatLogLines.RemoveAt(0);
            }
            if (CombatLogHistoryText != null)
            {
                CombatLogHistoryText.text = string.Join("\n", combatLogLines);
            }
        }

        private CombatCellSlot FindCellForUnit(BattleUnit unit)
        {
            if (unit == null) return null;
            CombatCellSlot[] pool = unit.IsPlayerSide ? PlayerCells : EnemyCells;
            int idx = unit.Row * GridManager.COLS + unit.Column;
            if (pool != null && idx >= 0 && idx < pool.Length)
            {
                return pool[idx];
            }
            return null;
        }

        private RectTransform ResolveUnitRect(BattleUnit unit)
        {
            CombatCellSlot cell = FindCellForUnit(unit);
            if (cell == null) return null;
            if (cell.UnitVisualRoot != null) return cell.UnitVisualRoot;
            return cell.BackgroundImage != null ? cell.BackgroundImage.rectTransform : null;
        }

        private void TriggerPopupOnUnit(BattleUnit unit, string text, Color color)
        {
            // Khi đã có FloatingTextManager + ObjectPool trên Scene, toàn bộ popup đi qua hệ thống pool thống nhất
            if (FloatingTextManager.Instance != null) return;

            CombatCellSlot cell = FindCellForUnit(unit);
            if (cell == null || cell.FloatingPopupText == null) return;

            if (cell.PopupCoroutine != null)
            {
                StopCoroutine(cell.PopupCoroutine);
            }
            cell.PopupCoroutine = StartCoroutine(AnimateFloatingPopup(cell, text, color));
        }

        private IEnumerator AnimateFloatingPopup(CombatCellSlot cell, string message, Color color)
        {
            Text txt = cell.FloatingPopupText;
            txt.gameObject.SetActive(true);
            txt.text = message;
            txt.color = color;

            RectTransform rt = txt.rectTransform;
            Vector2 startPos = new Vector2(0f, 10f);
            float duration = 0.75f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                rt.anchoredPosition = startPos + new Vector2(0f, t * 44f);
                Color c = color;
                c.a = 1f - t * t;
                txt.color = c;
                yield return null;
            }

            txt.gameObject.SetActive(false);
            rt.anchoredPosition = startPos;
            cell.PopupCoroutine = null;
        }

        private static Vector2 GetOrCacheVisualOrigin(CombatCellSlot cell)
        {
            if (cell == null || cell.UnitVisualRoot == null) return Vector2.zero;
            if (!cell.HasCachedVisualPos)
            {
                cell.DefaultVisualAnchoredPos = cell.HasInitialVisualPos
                    ? cell.InitialVisualAnchoredPos
                    : cell.UnitVisualRoot.anchoredPosition;
                cell.InitialVisualAnchoredPos = cell.DefaultVisualAnchoredPos;
                cell.HasInitialVisualPos = true;
                cell.HasCachedVisualPos = true;
            }
            return cell.DefaultVisualAnchoredPos;
        }

        private static Color ResolveBaseBackgroundColor(CombatCellSlot cell, bool hasLivingUnit)
        {
            if (cell == null) return ColorCellEmpty;
            return hasLivingUnit
                ? (cell.IsPlayerSide ? ColorPlayerCellOccupied : ColorEnemyCellOccupied)
                : ColorCellEmpty;
        }

        private static Color ResolveBasePortraitColor(CombatCellSlot cell, BattleUnit unit)
        {
            bool hasVisual = ResolveStandSprite(unit) != null
                || (cell != null && cell.PortraitImage != null && cell.PortraitImage.sprite != null);
            if (hasVisual) return Color.white;
            bool playerSide = cell != null && cell.IsPlayerSide;
            return playerSide ? new Color(0.24f, 0.54f, 0.88f) : new Color(0.82f, 0.25f, 0.28f);
        }

        private void EnsureGroundShadowSprite()
        {
            if (groundShadowSprite != null) return;

            const int width = 128;
            const int height = 64;
            groundShadowTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            groundShadowTexture.wrapMode = TextureWrapMode.Clamp;
            groundShadowTexture.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.8f) * 0.72f;
                    pixels[y * width + x] = new Color(0f, 0f, 0f, alpha);
                }
            }

            groundShadowTexture.SetPixels(pixels);
            groundShadowTexture.Apply();
            groundShadowSprite = Sprite.Create(
                groundShadowTexture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        private static Sprite ResolveStandSprite(BattleUnit unit)
        {
            if (unit == null) return null;
            if (unit.CharacterData != null)
            {
                return unit.CharacterData.FullBody != null ? unit.CharacterData.FullBody : unit.CharacterData.Portrait;
            }
            if (unit.EnemyData != null)
            {
                return unit.EnemyData.FullBody != null ? unit.EnemyData.FullBody : unit.EnemyData.Portrait;
            }
            return null;
        }

        private static float ResolveStandFacingScaleX(BattleUnit unit)
        {
            if (unit == null) return 1f;
            if (unit.IsPlayerSide)
            {
                string id = unit.CharacterData != null ? unit.CharacterData.CharacterID : string.Empty;
                string unitName = unit.UnitName ?? string.Empty;
                bool flipToRight =
                    ContainsIgnoreCase(id, "Sniper") || ContainsIgnoreCase(unitName, "Sniper") || ContainsIgnoreCase(unitName, "Xạ Thủ") ||
                    ContainsIgnoreCase(id, "Mage") || ContainsIgnoreCase(unitName, "Mage") || ContainsIgnoreCase(unitName, "Phù Thủy") ||
                    ContainsIgnoreCase(id, "Assassin") || ContainsIgnoreCase(unitName, "Assassin") || ContainsIgnoreCase(unitName, "Sát Thủ");
                return flipToRight ? -1f : 1f;
            }

            bool isBoss = (unit.EnemyData != null && unit.EnemyData.IsBoss) || unit.GetComponent<GoblinKingBossAI>() != null;
            return isBoss ? 1f : -1f;
        }

        private static bool ContainsIgnoreCase(string source, string token)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(token)) return false;
            return source.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void RefreshCellResourceBar(CombatCellSlot cell, BattleUnit unit, bool isPlayerSide)
        {
            if (cell == null || cell.ResourceSlider == null) return;

            if (!isPlayerSide)
            {
                cell.ResourceSlider.gameObject.SetActive(false);
                return;
            }

            cell.ResourceSlider.gameObject.SetActive(true);
            heroCardDecks.TryGetValue(unit, out List<CardData> deck);
            CardData ultCard = ResolveUltimateCard(deck);

            float readyRatio;
            string label;
            if (ultCard != null && ultCard.Cooldown > 0 && ultCard.CurrentCooldown > 0)
            {
                readyRatio = Mathf.Clamp01((float)(ultCard.Cooldown - ultCard.CurrentCooldown) / ultCard.Cooldown);
                label = $"ULT:{ultCard.CurrentCooldown}L | +{unit.APContribution}AP";
            }
            else
            {
                readyRatio = 1f;
                label = $"ULT SẴN | +{unit.APContribution}AP";
            }

            cell.ResourceSlider.maxValue = 1f;
            cell.ResourceSlider.value = readyRatio;

            if (cell.ResourceFillImage != null)
            {
                cell.ResourceFillImage.color = readyRatio >= 0.999f ? ColorUltReadyFill : ColorUltChargingFill;
            }
            else if (cell.ResourceSlider.fillRect != null)
            {
                Image fillImg = cell.ResourceSlider.fillRect.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.color = readyRatio >= 0.999f ? ColorUltReadyFill : ColorUltChargingFill;
                }
            }

            if (cell.ResourceText != null)
            {
                cell.ResourceText.text = label;
            }
        }

        private static CardData ResolveUltimateCard(List<CardData> deck)
        {
            if (deck == null || deck.Count == 0) return null;
            CardData maxCdCard = null;
            int maxCd = -1;
            for (int i = 0; i < deck.Count; i++)
            {
                CardData card = deck[i];
                if (card == null) continue;
                if (card.CardType == CardType.Ultimate) return card;
                if (card.Cooldown >= maxCd)
                {
                    maxCd = card.Cooldown;
                    maxCdCard = card;
                }
            }
            return deck.Count >= 3 && deck[2] != null ? deck[2] : maxCdCard;
        }

        private void UpdateIdleBreathing(CombatCellSlot[] cells)
        {
            if (cells == null) return;
            float now = Time.time;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null || cell.StandRectTransform == null) continue;
                if (cell.LastBoundUnit == null || cell.LastBoundUnit.IsDead) continue;
                if (cell.UnitVisualRoot == null || !cell.UnitVisualRoot.gameObject.activeInHierarchy) continue;
                if (cell.StandRectTransform.parent != cell.UnitVisualRoot) continue;
                if (cell.LungeCoroutine != null || cell.HitReactionCoroutine != null || HasActiveAttackForCell(cell)) continue;

                float scaleYOffset = Mathf.Sin(now * 2.4f + cell.IdleBreathPhase) * 0.025f;
                Vector3 baseScale = cell.BaseStandScale.sqrMagnitude > 0.001f ? cell.BaseStandScale : Vector3.one;
                cell.StandRectTransform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + scaleYOffset), baseScale.z);

                if (Mathf.Abs(cell.StandRectTransform.pivot.y) > 0.01f && cell.HasCachedStandTransform)
                {
                    float compY = cell.StandRectTransform.rect.height * scaleYOffset * cell.StandRectTransform.pivot.y;
                    cell.StandRectTransform.anchoredPosition = cell.BaseStandAnchoredPos + new Vector2(0f, compY);
                }
            }
        }

        private void ClearCellCoroutines(CombatCellSlot[] cells)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null) continue;
                if (cell.PopupCoroutine != null)
                {
                    StopCoroutine(cell.PopupCoroutine);
                    cell.PopupCoroutine = null;
                }
                if (cell.LungeCoroutine != null)
                {
                    StopCoroutine(cell.LungeCoroutine);
                    cell.LungeCoroutine = null;
                }
                if (cell.HitReactionCoroutine != null)
                {
                    StopCoroutine(cell.HitReactionCoroutine);
                    cell.HitReactionCoroutine = null;
                }
            }
        }

        private void ResetCellMotionAndFlash(CombatCellSlot cell, bool hasLivingUnit)
        {
            if (cell == null) return;
            CleanupActiveAttackForCell(cell);
            if (cell.LungeCoroutine != null)
            {
                StopCoroutine(cell.LungeCoroutine);
                cell.LungeCoroutine = null;
            }
            if (cell.HitReactionCoroutine != null)
            {
                StopCoroutine(cell.HitReactionCoroutine);
                cell.HitReactionCoroutine = null;
            }
            if (cell.UnitVisualRoot != null)
            {
                cell.UnitVisualRoot.anchoredPosition = GetOrCacheVisualOrigin(cell);
            }
            if (cell.StandRectTransform != null)
            {
                cell.StandRectTransform.localRotation = Quaternion.identity;
            }
            if (cell.BackgroundImage != null)
            {
                cell.BackgroundImage.color = ResolveBaseBackgroundColor(cell, hasLivingUnit);
            }
            if (cell.PortraitImage != null)
            {
                cell.PortraitImage.color = Color.white;
            }
        }

        private RectTransform EnsureCombatAnimationLayer()
        {
            if (CombatAnimationLayer == null)
            {
                Transform found = transform.Find("SafeAreaRoot/CombatAnimationLayer");
                if (found != null) CombatAnimationLayer = found as RectTransform;
            }
            return CombatAnimationLayer;
        }

        private void EnsureArenaAndCombatVfxAssets()
        {
            if (pedestalDiscSprite == null)
            {
                pedestalDiscSprite = CreatePedestalDiscSprite(128, 64);
            }
            if (pedestalRingSprite == null)
            {
                pedestalRingSprite = CreatePedestalRingSprite(128, 64);
            }
            if (slashArcSprite == null)
            {
                slashArcSprite = CreateSlashArcSprite(128, 128);
            }
            if (impactSparkSprite == null)
            {
                impactSparkSprite = CreateImpactSparkSprite(64, 64);
            }
            if (projectileSprite == null)
            {
                projectileSprite = CreateProjectileBoltSprite(96, 32);
            }
            if (orbSprite == null)
            {
                orbSprite = CreateGlowingOrbSprite(64, 64);
            }
        }

        private void ApplyArenaBackdropForStage(int stageIndex)
        {
            if (ArenaBackgroundImage == null)
            {
                Transform foundBg = transform.Find("CombatBackdrop");
                if (foundBg != null) ArenaBackgroundImage = foundBg.GetComponent<Image>();
            }
            if (ArenaBackgroundImage == null) return;

            bool isStage2 = stageIndex == 1;
            Sprite stageSprite = isStage2 ? Stage2ArenaSprite : Stage1ArenaSprite;
            if (stageSprite == null)
            {
                stageSprite = CreateArenaGradientSprite(isStage2);
            }

            ArenaBackgroundImage.sprite = stageSprite;
            ArenaBackgroundImage.preserveAspect = false;
            ArenaBackgroundImage.color = Color.white;
        }

        private Sprite RegisterRuntimeSprite(Texture2D tex, float pixelsPerUnit = 100f)
        {
            if (tex == null) return null;
            runtimeProceduralTextures.Add(tex);
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
            if (sp != null) runtimeProceduralSprites.Add(sp);
            return sp;
        }

        private void DestroyAllProceduralAssets()
        {
            for (int i = 0; i < runtimeProceduralSprites.Count; i++)
            {
                if (runtimeProceduralSprites[i] != null) Destroy(runtimeProceduralSprites[i]);
            }
            runtimeProceduralSprites.Clear();

            for (int i = 0; i < runtimeProceduralTextures.Count; i++)
            {
                if (runtimeProceduralTextures[i] != null) Destroy(runtimeProceduralTextures[i]);
            }
            runtimeProceduralTextures.Clear();

            pedestalDiscSprite = null;
            pedestalRingSprite = null;
            slashArcSprite = null;
            impactSparkSprite = null;
            projectileSprite = null;
            orbSprite = null;

            if (groundShadowSprite != null)
            {
                Destroy(groundShadowSprite);
                groundShadowSprite = null;
            }
            if (groundShadowTexture != null)
            {
                Destroy(groundShadowTexture);
                groundShadowTexture = null;
            }
        }

        private Sprite CreatePedestalDiscSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float fillAlpha = d < 0.85f ? 0.34f * (1f - d * 0.35f) : 0f;
                    float rimDelta = Mathf.Abs(d - 0.89f);
                    float rimAlpha = d <= 1.0f ? Mathf.Clamp01(1f - rimDelta / 0.11f) * 0.92f : 0f;
                    float alpha = Mathf.Max(fillAlpha, rimAlpha);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreatePedestalRingSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float ringDelta = Mathf.Abs(d - 0.86f);
                    float alpha = (d >= 0.70f && d <= 1.0f) ? Mathf.Pow(Mathf.Clamp01(1f - ringDelta / 0.15f), 1.2f) : 0f;
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateSlashArcSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float dOuter = Mathf.Sqrt(nx * nx + ny * ny);
                    float dxInner = nx + 0.28f;
                    float dyInner = ny - 0.28f;
                    float dInner = Mathf.Sqrt(dxInner * dxInner + dyInner * dyInner);

                    float diagFocus = Mathf.Clamp01(((nx - ny) * 0.5f + 0.55f));
                    float arcMask = 0f;
                    if (dOuter <= 0.96f && dInner >= 0.72f)
                    {
                        float edgeOuter = Mathf.Clamp01((0.96f - dOuter) / 0.16f);
                        float edgeInner = Mathf.Clamp01((dInner - 0.72f) / 0.22f);
                        float tipTaper = Mathf.Clamp01((nx - ny + 0.85f) * 0.75f);
                        arcMask = Mathf.Pow(edgeOuter * edgeInner, 0.75f) * tipTaper * diagFocus;
                    }

                    float alpha = Mathf.Clamp01(arcMask * 1.35f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateImpactSparkSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float core = Mathf.Exp(-d * 4.2f);
                    float rayH = Mathf.Exp(-Mathf.Abs(ny) * 14f) * Mathf.Clamp01(1f - Mathf.Abs(nx));
                    float rayV = Mathf.Exp(-Mathf.Abs(nx) * 14f) * Mathf.Clamp01(1f - Mathf.Abs(ny));
                    float diagA = Mathf.Exp(-Mathf.Abs(nx - ny) * 16f) * Mathf.Clamp01(1f - d) * 0.7f;
                    float diagB = Mathf.Exp(-Mathf.Abs(nx + ny) * 16f) * Mathf.Clamp01(1f - d) * 0.7f;
                    float alpha = Mathf.Clamp01(Mathf.Max(core, Mathf.Max(Mathf.Max(rayH, rayV), Mathf.Max(diagA, diagB))));
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateProjectileBoltSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW; // -1 đuôi .. +1 mũi nhọn
                    float headTaper = nx > 0.30f ? Mathf.Clamp01((1f - nx) / 0.70f) : Mathf.Clamp01((nx + 1f) / 1.30f);
                    float thickness = Mathf.Max(0.06f, headTaper * 0.68f);
                    float radialY = Mathf.Abs(ny) / thickness;
                    float alpha = radialY < 1f ? Mathf.Pow(1f - radialY, 1.3f) * headTaper : 0f;
                    if (nx > 0.45f)
                    {
                        float tipBoost = Mathf.Clamp01(1f - Mathf.Abs(ny) / Mathf.Max(0.05f, (1f - nx) * 1.4f));
                        alpha = Mathf.Max(alpha, tipBoost);
                    }
                    pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateGlowingOrbSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[width * height];
            float halfW = (width - 1) * 0.5f;
            float halfH = (height - 1) * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (y - halfH) / halfH;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - halfW) / halfW;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - d), 1.35f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private Sprite CreateArenaGradientSprite(bool isStage2)
        {
            const int width = 256;
            const int height = 144;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[width * height];

            Color skyTop = isStage2 ? new Color(0.08f, 0.03f, 0.05f, 1f) : new Color(0.04f, 0.07f, 0.14f, 1f);
            Color horizon = isStage2 ? new Color(0.32f, 0.10f, 0.08f, 1f) : new Color(0.11f, 0.24f, 0.30f, 1f);
            Color floorColor = isStage2 ? new Color(0.14f, 0.05f, 0.06f, 1f) : new Color(0.07f, 0.14f, 0.19f, 1f);
            Color centerGlow = isStage2 ? new Color(0.55f, 0.20f, 0.07f, 1f) : new Color(0.14f, 0.36f, 0.44f, 1f);

            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)(width - 1);
                    Color baseCol = v > 0.64f
                        ? Color.Lerp(horizon, skyTop, Mathf.Clamp01((v - 0.64f) / 0.36f))
                        : Color.Lerp(floorColor, horizon, Mathf.Clamp01(v / 0.64f));

                    float dx = (u - 0.5f) * 1.4f;
                    float dy = (v - 0.52f) * 2.1f;
                    float arenaDist = Mathf.Sqrt(dx * dx + dy * dy);
                    float glowMask = Mathf.Exp(-arenaDist * arenaDist * 2.4f) * 0.35f;
                    baseCol = Color.Lerp(baseCol, centerGlow, glowMask);

                    // Đường tròn đấu trường mờ giữa sân (0.50, 0.52)
                    float ringDelta = Mathf.Abs(arenaDist - 0.56f);
                    if (ringDelta < 0.04f)
                    {
                        float ringStrength = (1f - ringDelta / 0.04f) * 0.22f;
                        baseCol = Color.Lerp(baseCol, centerGlow * 1.5f, ringStrength);
                    }

                    // Vignette tối bốn góc để tôn nổi nhân vật & thanh máu
                    float edgeDist = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 2f;
                    float vignette = Mathf.Lerp(1f, 0.55f, Mathf.Pow(Mathf.Clamp01(edgeDist), 2.2f));
                    pixels[y * width + x] = new Color(baseCol.r * vignette, baseCol.g * vignette, baseCol.b * vignette, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeSprite(tex);
        }

        private bool HasActiveAttackForCell(CombatCellSlot cell)
        {
            if (cell == null) return false;
            for (int i = 0; i < activeAttackAnims.Count; i++)
            {
                if (activeAttackAnims[i].AttackerCell == cell) return true;
            }
            return false;
        }

        private void CleanupActiveAttackForCell(CombatCellSlot cell)
        {
            if (cell == null) return;
            for (int i = activeAttackAnims.Count - 1; i >= 0; i--)
            {
                if (activeAttackAnims[i].AttackerCell == cell)
                {
                    StopAndRestoreAttackAnimAt(i);
                }
            }
        }

        private void CleanupActiveAttackForAttacker(BattleUnit attacker)
        {
            if (attacker == null) return;
            for (int i = activeAttackAnims.Count - 1; i >= 0; i--)
            {
                if (activeAttackAnims[i].Attacker == attacker)
                {
                    StopAndRestoreAttackAnimAt(i);
                }
            }
        }

        private void CleanupAllActiveCombatAnimations()
        {
            for (int i = activeAttackAnims.Count - 1; i >= 0; i--)
            {
                StopAndRestoreAttackAnimAt(i);
            }
            activeAttackAnims.Clear();

            for (int i = 0; i < activeStandaloneVfxCoroutines.Count; i++)
            {
                if (activeStandaloneVfxCoroutines[i] != null)
                {
                    StopCoroutine(activeStandaloneVfxCoroutines[i]);
                }
            }
            activeStandaloneVfxCoroutines.Clear();

            for (int i = 0; i < activeStandaloneVfxObjects.Count; i++)
            {
                if (activeStandaloneVfxObjects[i] != null)
                {
                    Destroy(activeStandaloneVfxObjects[i]);
                }
            }
            activeStandaloneVfxObjects.Clear();
        }

        private void StopAndRestoreAttackAnimAt(int index)
        {
            if (index < 0 || index >= activeAttackAnims.Count) return;
            ActiveAttackAnim anim = activeAttackAnims[index];
            activeAttackAnims.RemoveAt(index);
            if (anim == null) return;

            if (anim.Coroutine != null)
            {
                StopCoroutine(anim.Coroutine);
                anim.Coroutine = null;
            }

            RestoreActiveAttackAnim(anim);
        }

        private void RestoreActiveAttackAnim(ActiveAttackAnim anim)
        {
            if (anim == null) return;

            for (int i = 0; i < anim.SpawnedVfxObjects.Count; i++)
            {
                if (anim.SpawnedVfxObjects[i] != null)
                {
                    Destroy(anim.SpawnedVfxObjects[i]);
                }
            }
            anim.SpawnedVfxObjects.Clear();

            if (anim.StandRt != null && anim.OriginalParent != null)
            {
                anim.StandRt.SetParent(anim.OriginalParent, false);
                anim.StandRt.SetSiblingIndex(anim.OriginalSiblingIndex);
                anim.StandRt.pivot = anim.OriginalPivot;
                anim.StandRt.anchorMin = anim.OriginalAnchorMin;
                anim.StandRt.anchorMax = anim.OriginalAnchorMax;
                anim.StandRt.offsetMin = anim.OriginalOffsetMin;
                anim.StandRt.offsetMax = anim.OriginalOffsetMax;
                anim.StandRt.anchoredPosition = anim.OriginalAnchoredPos;
                anim.StandRt.localRotation = Quaternion.identity;
                anim.StandRt.localScale = anim.OriginalLocalScale;
            }
        }

        private void TriggerCardAttackAnimation(BattleUnit caster, BattleUnit primaryTarget, CardData card, CombatCellSlot resolvedTargetCell)
        {
            if (caster == null || card == null) return;
            EnsureArenaAndCombatVfxAssets();
            RectTransform animLayer = EnsureCombatAnimationLayer();
            CombatCellSlot casterCell = FindCellForUnit(caster);
            if (casterCell == null || animLayer == null)
            {
                TriggerLungeOnUnit(caster);
                return;
            }

            ClassifyCardAttackVisual(
                caster,
                card,
                out CombatAttackVisualKind kind,
                out Color vfxColor,
                out bool doubleSlash,
                out bool isHeavySlam);

            if (kind == CombatAttackVisualKind.None)
            {
                TriggerLungeOnUnit(caster);
                return;
            }

            if (resolvedTargetCell == null && primaryTarget != null)
            {
                resolvedTargetCell = FindCellForUnit(primaryTarget);
            }

            List<CombatCellSlot> extraHitCells = new List<CombatCellSlot>();
            if (GridManager.Instance != null)
            {
                if (card.TargetRange == TargetRange.BlastRow && resolvedTargetCell != null)
                {
                    List<BattleUnit> blastUnits = GridManager.Instance.GetBlastTargets(false, resolvedTargetCell.Row, resolvedTargetCell.Column);
                    for (int i = 0; i < blastUnits.Count; i++)
                    {
                        CombatCellSlot c = FindCellForUnit(blastUnits[i]);
                        if (c != null && c != resolvedTargetCell && !extraHitCells.Contains(c))
                        {
                            extraHitCells.Add(c);
                        }
                    }
                }
                else if (card.TargetRange == TargetRange.PierceColumn && resolvedTargetCell != null)
                {
                    CombatCellSlot backCell = FindCellByCoord(false, (int)GridRow.Backline, resolvedTargetCell.Column);
                    if (backCell != null && backCell != resolvedTargetCell)
                    {
                        extraHitCells.Add(backCell);
                    }
                }
                else if (card.TargetRange == TargetRange.AllEnemies)
                {
                    List<BattleUnit> allEnemies = GridManager.Instance.GetAllLivingUnits(false);
                    for (int i = 0; i < allEnemies.Count; i++)
                    {
                        CombatCellSlot c = FindCellForUnit(allEnemies[i]);
                        if (c != null && !extraHitCells.Contains(c))
                        {
                            extraHitCells.Add(c);
                        }
                    }
                    if (resolvedTargetCell != null && !extraHitCells.Contains(resolvedTargetCell))
                    {
                        extraHitCells.Add(resolvedTargetCell);
                    }
                }
            }

            if (kind == CombatAttackVisualKind.MeleeSlash)
            {
                if (resolvedTargetCell == null)
                {
                    TriggerLungeOnUnit(caster);
                    return;
                }
                LaunchMeleeSlashAnim(caster, casterCell, resolvedTargetCell, extraHitCells, vfxColor, doubleSlash, isHeavySlam, 0.14f, 0.14f, 0.16f);
            }
            else if (kind == CombatAttackVisualKind.RangedProjectile)
            {
                if (resolvedTargetCell == null)
                {
                    TriggerLungeOnUnit(caster);
                    return;
                }
                bool isEnergyArrow = card.CardID.StartsWith("CARD_SNIPER_", StringComparison.OrdinalIgnoreCase)
                    || card.CardID == "CARD_ASSASSIN_SKILL";
                LaunchRangedProjectileAnim(caster, casterCell, resolvedTargetCell, extraHitCells, vfxColor, isEnergyArrow);
            }
            else if (kind == CombatAttackVisualKind.MageMeteor)
            {
                LaunchMageMeteorAnim(caster, casterCell, extraHitCells.Count > 0 ? extraHitCells : new List<CombatCellSlot> { resolvedTargetCell }, vfxColor);
            }
        }

        private void TriggerEnemyAttackAnimation(BattleUnit attacker, BattleUnit primaryTarget)
        {
            if (attacker == null || attacker.IsDead) return;
            EnsureArenaAndCombatVfxAssets();
            RectTransform animLayer = EnsureCombatAnimationLayer();
            CombatCellSlot attackerCell = FindCellForUnit(attacker);
            if (attackerCell == null || animLayer == null)
            {
                TriggerLungeOnUnit(attacker);
                return;
            }

            GoblinKingBossAI boss = attacker.GetComponent<GoblinKingBossAI>();
            bool isBoss = boss != null || (attacker.EnemyData != null && attacker.EnemyData.IsBoss);

            CombatCellSlot primaryCell = FindCellForUnit(primaryTarget);
            if (primaryCell == null && boss != null && boss.LastTargetRow >= 0 && boss.LastTargetCol >= 0)
            {
                primaryCell = FindCellByCoord(true, boss.LastTargetRow, boss.LastTargetCol);
            }
            if (primaryCell == null)
            {
                BattleUnit fallbackHero = GetAnyLivingPlayerUnit();
                primaryCell = FindCellForUnit(fallbackHero);
            }
            if (primaryCell == null)
            {
                TriggerLungeOnUnit(attacker);
                return;
            }

            List<CombatCellSlot> secondaryCells = new List<CombatCellSlot>();
            if (isBoss && GridManager.Instance != null && boss != null && boss.LastTargetRow >= 0 && boss.LastTargetCol >= 0)
            {
                List<BattleUnit> blastHits = GridManager.Instance.GetBlastTargets(true, boss.LastTargetRow, boss.LastTargetCol);
                for (int i = 0; i < blastHits.Count; i++)
                {
                    CombatCellSlot c = FindCellForUnit(blastHits[i]);
                    if (c != null && c != primaryCell && !secondaryCells.Contains(c))
                    {
                        secondaryCells.Add(c);
                    }
                }
            }

            Color slashColor = isBoss
                ? new Color(1.0f, 0.38f, 0.16f, 1f)
                : new Color(1.0f, 0.28f, 0.28f, 1f);

            if (isBoss)
            {
                LaunchMeleeSlashAnim(attacker, attackerCell, primaryCell, secondaryCells, slashColor, doubleSlash: true, isHeavySlam: true, 0.15f, 0.15f, 0.17f);
            }
            else
            {
                LaunchMeleeSlashAnim(attacker, attackerCell, primaryCell, secondaryCells, slashColor, doubleSlash: false, isHeavySlam: false, 0.13f, 0.13f, 0.15f);
            }
        }

        private static void ClassifyCardAttackVisual(
            BattleUnit caster,
            CardData card,
            out CombatAttackVisualKind kind,
            out Color vfxColor,
            out bool doubleSlash,
            out bool isHeavySlam)
        {
            doubleSlash = false;
            isHeavySlam = false;
            string id = card != null ? (card.CardID ?? string.Empty) : string.Empty;

            switch (id)
            {
                case "CARD_PALADIN_BASIC":
                    kind = CombatAttackVisualKind.MeleeSlash;
                    vfxColor = new Color(1.0f, 0.86f, 0.25f, 1f);
                    return;

                case "CARD_ASSASSIN_BASIC":
                    kind = CombatAttackVisualKind.MeleeSlash;
                    vfxColor = new Color(0.76f, 0.28f, 1.0f, 1f);
                    return;

                case "CARD_ASSASSIN_ULT":
                    kind = CombatAttackVisualKind.MeleeSlash;
                    vfxColor = new Color(0.84f, 0.22f, 1.0f, 1f);
                    doubleSlash = true;
                    return;

                case "CARD_ASSASSIN_SKILL":
                    kind = CombatAttackVisualKind.RangedProjectile;
                    vfxColor = new Color(0.32f, 0.94f, 0.48f, 1f);
                    return;

                case "CARD_GOLEM_BASIC":
                case "CARD_GOLEM_SKILL":
                case "CARD_GOLEM_ULT":
                    kind = CombatAttackVisualKind.MeleeSlash;
                    vfxColor = new Color(1.0f, 0.42f, 0.14f, 1f);
                    isHeavySlam = true;
                    return;

                case "CARD_SNIPER_BASIC":
                case "CARD_SNIPER_SKILL":
                case "CARD_SNIPER_ULT":
                    kind = CombatAttackVisualKind.RangedProjectile;
                    vfxColor = new Color(0.35f, 1.0f, 0.68f, 1f);
                    return;

                case "CARD_MAGE_BASIC":
                    kind = CombatAttackVisualKind.RangedProjectile;
                    vfxColor = new Color(1.0f, 0.52f, 0.16f, 1f);
                    return;

                case "CARD_MAGE_SKILL":
                    kind = CombatAttackVisualKind.RangedProjectile;
                    vfxColor = new Color(0.76f, 0.36f, 1.0f, 1f);
                    return;

                case "CARD_MAGE_ULT":
                    kind = CombatAttackVisualKind.MageMeteor;
                    vfxColor = new Color(1.0f, 0.42f, 0.12f, 1f);
                    return;
            }

            if (caster != null && caster.GetComponent<HeroSniper>() != null)
            {
                kind = CombatAttackVisualKind.RangedProjectile;
                vfxColor = new Color(0.35f, 1.0f, 0.68f, 1f);
            }
            else if (caster != null && caster.CharacterData != null && ContainsIgnoreCase(caster.CharacterData.CharacterID, "Mage"))
            {
                kind = card != null && card.TargetRange == TargetRange.AllEnemies ? CombatAttackVisualKind.MageMeteor : CombatAttackVisualKind.RangedProjectile;
                vfxColor = new Color(1.0f, 0.50f, 0.18f, 1f);
            }
            else
            {
                kind = CombatAttackVisualKind.MeleeSlash;
                vfxColor = new Color(1.0f, 0.85f, 0.28f, 1f);
            }
        }

        private void LaunchMeleeSlashAnim(
            BattleUnit attacker,
            CombatCellSlot attackerCell,
            CombatCellSlot targetCell,
            List<CombatCellSlot> secondaryCells,
            Color slashColor,
            bool doubleSlash,
            bool isHeavySlam,
            float dashDur,
            float slashDur,
            float returnDur)
        {
            if (attackerCell == null || targetCell == null || CombatAnimationLayer == null) return;
            RectTransform standRt = attackerCell.StandRectTransform != null
                ? attackerCell.StandRectTransform
                : (attackerCell.PortraitImage != null ? attackerCell.PortraitImage.rectTransform : null);
            if (standRt == null) return;

            CleanupActiveAttackForAttacker(attacker);
            CleanupActiveAttackForCell(attackerCell);

            ActiveAttackAnim anim = new ActiveAttackAnim
            {
                Attacker = attacker,
                AttackerCell = attackerCell,
                StandRt = standRt,
                OriginalParent = standRt.parent,
                OriginalSiblingIndex = standRt.GetSiblingIndex(),
                OriginalAnchorMin = standRt.anchorMin,
                OriginalAnchorMax = standRt.anchorMax,
                OriginalOffsetMin = standRt.offsetMin,
                OriginalOffsetMax = standRt.offsetMax,
                OriginalAnchoredPos = standRt.anchoredPosition,
                OriginalPivot = standRt.pivot,
                OriginalLocalScale = attackerCell.BaseStandScale.sqrMagnitude > 0.001f ? attackerCell.BaseStandScale : standRt.localScale
            };

            activeAttackAnims.Add(anim);
            anim.Coroutine = StartCoroutine(PlayMeleeSlashCoroutine(anim, targetCell, secondaryCells, slashColor, doubleSlash, isHeavySlam, dashDur, slashDur, returnDur));
        }

        private IEnumerator PlayMeleeSlashCoroutine(
            ActiveAttackAnim anim,
            CombatCellSlot targetCell,
            List<CombatCellSlot> secondaryCells,
            Color slashColor,
            bool doubleSlash,
            bool isHeavySlam,
            float dashDur,
            float slashDur,
            float returnDur)
        {
            RectTransform standRt = anim.StandRt;
            RectTransform layer = CombatAnimationLayer;
            if (standRt == null || layer == null || targetCell == null)
            {
                activeAttackAnims.Remove(anim);
                RestoreActiveAttackAnim(anim);
                yield break;
            }

            Vector2 cachedSize = standRt.rect.size;
            if (cachedSize.x < 40f || cachedSize.y < 40f)
            {
                cachedSize = new Vector2(160f, 120f);
            }
            Vector3 startWorldPos = standRt.position;
            Vector3 startFootWorld = standRt.TransformPoint(new Vector3(standRt.rect.center.x, standRt.rect.yMin, 0f));

            RectTransform targetRefRt = targetCell.PortraitImage != null
                ? targetCell.PortraitImage.rectTransform
                : targetCell.CellButton.GetComponent<RectTransform>();
            Vector3 targetFootWorld = targetRefRt.TransformPoint(new Vector3(targetRefRt.rect.center.x, targetRefRt.rect.yMin, 0f));
            Vector3 targetTorsoWorld = targetRefRt.TransformPoint(targetRefRt.rect.center);

            standRt.SetParent(layer, false);
            standRt.anchorMin = new Vector2(0.5f, 0.5f);
            standRt.anchorMax = new Vector2(0.5f, 0.5f);
            standRt.sizeDelta = cachedSize;
            standRt.SetAsLastSibling();
            standRt.position = startWorldPos;
            standRt.localScale = anim.OriginalLocalScale;

            Vector2 startLocal = standRt.anchoredPosition;
            Vector2 startFootLocal = WorldToLayerAnchoredPos(layer, startFootWorld);
            Vector2 pivotOffsetFromFoot = startLocal - startFootLocal;

            Vector2 targetFootLocal = WorldToLayerAnchoredPos(layer, targetFootWorld);
            Vector2 targetTorsoLocal = WorldToLayerAnchoredPos(layer, targetTorsoWorld);

            float dir = anim.AttackerCell.IsPlayerSide ? 1f : -1f;
            float stopOffset = isHeavySlam ? 84f : 72f;
            Vector2 strikeSpotLocal = new Vector2(targetFootLocal.x - dir * stopOffset, targetFootLocal.y) + pivotOffsetFromFoot;

            // Pha 1: Lao áp sát tới ngay trước mặt mục tiêu (~0.13-0.15s)
            float leanForwardDeg = anim.AttackerCell.IsPlayerSide ? -12f : 12f;
            float elapsed = 0f;
            while (elapsed < dashDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dashDur));
                standRt.anchoredPosition = Vector2.Lerp(startLocal, strikeSpotLocal, u);
                standRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, leanForwardDeg, u));
                yield return null;
            }

            // Pha 2: Vung vũ khí + Vệt chém kiếm + Tia va chạm + Lan nổ (~0.13-0.15s)
            Image primarySlash = CreateLayerVfxImage("SlashVfx", layer, slashArcSprite, slashColor, targetTorsoLocal,
                isHeavySlam ? new Vector2(205f, 205f) : new Vector2(165f, 165f));
            primarySlash.rectTransform.localScale = new Vector3(dir, 1f, 1f);
            anim.SpawnedVfxObjects.Add(primarySlash.gameObject);

            Image secondSlash = null;
            if (doubleSlash)
            {
                secondSlash = CreateLayerVfxImage("CrossSlashVfx", layer, slashArcSprite, new Color(slashColor.r, slashColor.g, slashColor.b, 0.9f),
                    targetTorsoLocal + new Vector2(0f, 10f), new Vector2(150f, 150f));
                secondSlash.rectTransform.localScale = new Vector3(-dir, 1f, 1f);
                anim.SpawnedVfxObjects.Add(secondSlash.gameObject);
            }

            Image impactSpark = CreateLayerVfxImage("ImpactSpark", layer, impactSparkSprite, Color.Lerp(slashColor, Color.white, 0.45f),
                targetTorsoLocal, isHeavySlam ? new Vector2(150f, 150f) : new Vector2(118f, 118f));
            anim.SpawnedVfxObjects.Add(impactSpark.gameObject);

            List<Image> extraSparks = new List<Image>();
            if (secondaryCells != null)
            {
                for (int i = 0; i < secondaryCells.Count; i++)
                {
                    CombatCellSlot sc = secondaryCells[i];
                    if (sc == null) continue;
                    RectTransform scRt = sc.PortraitImage != null ? sc.PortraitImage.rectTransform : sc.CellButton.GetComponent<RectTransform>();
                    Vector2 scLocal = WorldToLayerAnchoredPos(layer, scRt.TransformPoint(scRt.rect.center));
                    Image exSlash = CreateLayerVfxImage("BlastWave", layer, impactSparkSprite, slashColor, scLocal, new Vector2(110f, 110f));
                    anim.SpawnedVfxObjects.Add(exSlash.gameObject);
                    extraSparks.Add(exSlash);
                }
            }

            float chopDeg = anim.AttackerCell.IsPlayerSide ? -18f : 18f;
            float slashStartAngle = anim.AttackerCell.IsPlayerSide ? 42f : -42f;
            float slashEndAngle = anim.AttackerCell.IsPlayerSide ? -48f : 48f;

            elapsed = 0f;
            while (elapsed < slashDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / slashDur);
                float bodySwing = Mathf.Sin(t * Mathf.PI);
                standRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(leanForwardDeg, chopDeg, bodySwing));

                float angle = Mathf.Lerp(slashStartAngle, slashEndAngle, t);
                primarySlash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                Color sc = slashColor;
                sc.a = 1f - Mathf.Pow(t, 1.5f);
                primarySlash.color = sc;

                if (secondSlash != null)
                {
                    float t2 = Mathf.Clamp01((t - 0.15f) / 0.85f);
                    secondSlash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-slashStartAngle, -slashEndAngle, t2));
                    Color c2 = slashColor;
                    c2.a = (1f - t2) * 0.92f;
                    secondSlash.color = c2;
                }

                float sparkScale = Mathf.Lerp(0.45f, 1.35f, t);
                impactSpark.rectTransform.localScale = new Vector3(sparkScale, sparkScale, 1f);
                Color ic = impactSpark.color;
                ic.a = 1f - t;
                impactSpark.color = ic;

                for (int i = 0; i < extraSparks.Count; i++)
                {
                    if (extraSparks[i] == null) continue;
                    extraSparks[i].rectTransform.localScale = new Vector3(sparkScale * 0.9f, sparkScale * 0.9f, 1f);
                    Color ec = slashColor;
                    ec.a = (1f - t) * 0.9f;
                    extraSparks[i].color = ec;
                }

                yield return null;
            }

            for (int i = anim.SpawnedVfxObjects.Count - 1; i >= 0; i--)
            {
                if (anim.SpawnedVfxObjects[i] != null) Destroy(anim.SpawnedVfxObjects[i]);
            }
            anim.SpawnedVfxObjects.Clear();

            // Pha 3: Lướt lùi gọn về bệ đứng cũ (~0.15-0.17s)
            elapsed = 0f;
            while (elapsed < returnDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / returnDur));
                standRt.anchoredPosition = Vector2.Lerp(strikeSpotLocal, startLocal, u);
                standRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(leanForwardDeg, 0f, u));
                yield return null;
            }

            activeAttackAnims.Remove(anim);
            RestoreActiveAttackAnim(anim);
        }

        private void LaunchRangedProjectileAnim(
            BattleUnit attacker,
            CombatCellSlot attackerCell,
            CombatCellSlot targetCell,
            List<CombatCellSlot> pierceExtraCells,
            Color projColor,
            bool useEnergyArrow)
        {
            RectTransform layer = CombatAnimationLayer;
            if (attackerCell == null || targetCell == null || layer == null) return;
            RectTransform standRt = attackerCell.StandRectTransform != null
                ? attackerCell.StandRectTransform
                : (attackerCell.PortraitImage != null ? attackerCell.PortraitImage.rectTransform : null);
            if (standRt == null) return;

            CleanupActiveAttackForAttacker(attacker);
            CleanupActiveAttackForCell(attackerCell);

            ActiveAttackAnim anim = new ActiveAttackAnim
            {
                Attacker = attacker,
                AttackerCell = attackerCell,
                StandRt = standRt,
                OriginalParent = standRt.parent,
                OriginalSiblingIndex = standRt.GetSiblingIndex(),
                OriginalAnchorMin = standRt.anchorMin,
                OriginalAnchorMax = standRt.anchorMax,
                OriginalOffsetMin = standRt.offsetMin,
                OriginalOffsetMax = standRt.offsetMax,
                OriginalAnchoredPos = standRt.anchoredPosition,
                OriginalPivot = standRt.pivot,
                OriginalLocalScale = attackerCell.BaseStandScale.sqrMagnitude > 0.001f ? attackerCell.BaseStandScale : standRt.localScale
            };

            activeAttackAnims.Add(anim);
            anim.Coroutine = StartCoroutine(PlayRangedProjectileCoroutine(anim, targetCell, pierceExtraCells, projColor, useEnergyArrow));
        }

        private IEnumerator PlayRangedProjectileCoroutine(
            ActiveAttackAnim anim,
            CombatCellSlot targetCell,
            List<CombatCellSlot> pierceExtraCells,
            Color projColor,
            bool useEnergyArrow)
        {
            RectTransform standRt = anim.StandRt;
            RectTransform layer = CombatAnimationLayer;
            if (standRt == null || layer == null || targetCell == null)
            {
                activeAttackAnims.Remove(anim);
                RestoreActiveAttackAnim(anim);
                yield break;
            }

            Vector3 startCenterWorld = standRt.TransformPoint(standRt.rect.center);
            RectTransform targetRefRt = targetCell.PortraitImage != null ? targetCell.PortraitImage.rectTransform : targetCell.CellButton.GetComponent<RectTransform>();
            Vector3 targetCenterWorld = targetRefRt.TransformPoint(targetRefRt.rect.center);

            Vector2 originLocal = WorldToLayerAnchoredPos(layer, startCenterWorld);
            Vector2 destLocal = WorldToLayerAnchoredPos(layer, targetCenterWorld);
            Vector2 flightDelta = destLocal - originLocal;
            float angleDeg = Mathf.Atan2(flightDelta.y, flightDelta.x) * Mathf.Rad2Deg;

            // Nâng nhẹ giật lùi khi bắn
            float dir = anim.AttackerCell.IsPlayerSide ? 1f : -1f;
            Vector2 recoilStart = anim.OriginalAnchoredPos;
            Vector2 recoilPeak = recoilStart + new Vector2(-dir * 12f, 0f);

            Sprite boltSp = useEnergyArrow ? projectileSprite : orbSprite;
            Vector2 boltSize = useEnergyArrow ? new Vector2(106f, 34f) : new Vector2(56f, 56f);
            Image boltImg = CreateLayerVfxImage("ProjectileVfx", layer, boltSp, projColor, originLocal, boltSize);
            boltImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            anim.SpawnedVfxObjects.Add(boltImg.gameObject);

            const float flightDur = 0.16f;
            float elapsed = 0f;
            while (elapsed < flightDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flightDur);
                boltImg.rectTransform.anchoredPosition = Vector2.Lerp(originLocal, destLocal, t);
                float recoilCurve = Mathf.Sin(t * Mathf.PI);
                standRt.anchoredPosition = Vector2.Lerp(recoilStart, recoilPeak, recoilCurve);
                yield return null;
            }

            standRt.anchoredPosition = recoilStart;

            if (boltImg != null) Destroy(boltImg.gameObject);
            anim.SpawnedVfxObjects.Clear();

            // Tia va chạm tại mục tiêu + mục tiêu xuyên/lan phụ
            List<Image> bursts = new List<Image>();
            Image mainBurst = CreateLayerVfxImage("RangedImpact", layer, impactSparkSprite, Color.Lerp(projColor, Color.white, 0.35f), destLocal, new Vector2(128f, 128f));
            anim.SpawnedVfxObjects.Add(mainBurst.gameObject);
            bursts.Add(mainBurst);

            if (pierceExtraCells != null)
            {
                for (int i = 0; i < pierceExtraCells.Count; i++)
                {
                    CombatCellSlot sc = pierceExtraCells[i];
                    if (sc == null) continue;
                    RectTransform scRt = sc.PortraitImage != null ? sc.PortraitImage.rectTransform : sc.CellButton.GetComponent<RectTransform>();
                    Vector2 scLocal = WorldToLayerAnchoredPos(layer, scRt.TransformPoint(scRt.rect.center));
                    Image exBurst = CreateLayerVfxImage("RangedSplash", layer, impactSparkSprite, projColor, scLocal, new Vector2(110f, 110f));
                    anim.SpawnedVfxObjects.Add(exBurst.gameObject);
                    bursts.Add(exBurst);
                }
            }

            const float burstDur = 0.15f;
            elapsed = 0f;
            while (elapsed < burstDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / burstDur);
                float scale = Mathf.Lerp(0.4f, 1.35f, t);
                for (int i = 0; i < bursts.Count; i++)
                {
                    if (bursts[i] == null) continue;
                    bursts[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
                    Color c = bursts[i].color;
                    c.a = 1f - t;
                    bursts[i].color = c;
                }
                yield return null;
            }

            activeAttackAnims.Remove(anim);
            RestoreActiveAttackAnim(anim);
        }

        private void LaunchMageMeteorAnim(BattleUnit attacker, CombatCellSlot attackerCell, List<CombatCellSlot> hitCells, Color meteorColor)
        {
            RectTransform layer = CombatAnimationLayer;
            if (attackerCell == null || layer == null || hitCells == null || hitCells.Count == 0) return;

            CleanupActiveAttackForAttacker(attacker);
            CleanupActiveAttackForCell(attackerCell);

            RectTransform standRt = attackerCell.StandRectTransform != null
                ? attackerCell.StandRectTransform
                : (attackerCell.PortraitImage != null ? attackerCell.PortraitImage.rectTransform : null);
            if (standRt == null) return;

            ActiveAttackAnim anim = new ActiveAttackAnim
            {
                Attacker = attacker,
                AttackerCell = attackerCell,
                StandRt = standRt,
                OriginalParent = standRt.parent,
                OriginalSiblingIndex = standRt.GetSiblingIndex(),
                OriginalAnchorMin = standRt.anchorMin,
                OriginalAnchorMax = standRt.anchorMax,
                OriginalOffsetMin = standRt.offsetMin,
                OriginalOffsetMax = standRt.offsetMax,
                OriginalAnchoredPos = standRt.anchoredPosition,
                OriginalPivot = standRt.pivot,
                OriginalLocalScale = attackerCell.BaseStandScale.sqrMagnitude > 0.001f ? attackerCell.BaseStandScale : standRt.localScale
            };

            activeAttackAnims.Add(anim);
            anim.Coroutine = StartCoroutine(PlayMageMeteorCoroutine(anim, hitCells, meteorColor));
        }

        private IEnumerator PlayMageMeteorCoroutine(ActiveAttackAnim anim, List<CombatCellSlot> hitCells, Color meteorColor)
        {
            RectTransform layer = CombatAnimationLayer;
            if (layer == null)
            {
                activeAttackAnims.Remove(anim);
                RestoreActiveAttackAnim(anim);
                yield break;
            }

            List<Vector2> targetLocals = new List<Vector2>();
            List<Image> meteors = new List<Image>();

            for (int i = 0; i < hitCells.Count; i++)
            {
                CombatCellSlot cell = hitCells[i];
                if (cell == null) continue;
                RectTransform cellRefRt = cell.PortraitImage != null ? cell.PortraitImage.rectTransform : cell.CellButton.GetComponent<RectTransform>();
                Vector2 dst = WorldToLayerAnchoredPos(layer, cellRefRt.TransformPoint(cellRefRt.rect.center));
                Vector2 src = dst + new Vector2(-130f, 240f);
                targetLocals.Add(dst);

                Image m = CreateLayerVfxImage("MeteorOrb", layer, orbSprite, meteorColor, src, new Vector2(68f, 68f));
                anim.SpawnedVfxObjects.Add(m.gameObject);
                meteors.Add(m);
            }

            Vector2 originPos = anim.OriginalAnchoredPos;
            const float dropDur = 0.22f;
            float elapsed = 0f;
            while (elapsed < dropDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dropDur);
                float lift = Mathf.Sin(t * Mathf.PI) * 10f;
                if (anim.StandRt != null) anim.StandRt.anchoredPosition = originPos + new Vector2(0f, lift);

                for (int i = 0; i < meteors.Count; i++)
                {
                    if (meteors[i] == null) continue;
                    Vector2 dst = targetLocals[i];
                    Vector2 src = dst + new Vector2(-130f, 240f);
                    meteors[i].rectTransform.anchoredPosition = Vector2.Lerp(src, dst, t * t);
                }
                yield return null;
            }

            if (anim.StandRt != null) anim.StandRt.anchoredPosition = originPos;

            for (int i = 0; i < meteors.Count; i++)
            {
                if (meteors[i] != null) Destroy(meteors[i].gameObject);
            }
            anim.SpawnedVfxObjects.Clear();

            List<Image> blasts = new List<Image>();
            for (int i = 0; i < targetLocals.Count; i++)
            {
                Image b = CreateLayerVfxImage("MeteorBlast", layer, impactSparkSprite, Color.Lerp(meteorColor, Color.yellow, 0.3f), targetLocals[i], new Vector2(138f, 138f));
                anim.SpawnedVfxObjects.Add(b.gameObject);
                blasts.Add(b);
            }

            const float blastDur = 0.16f;
            elapsed = 0f;
            while (elapsed < blastDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / blastDur);
                float sc = Mathf.Lerp(0.4f, 1.4f, t);
                for (int i = 0; i < blasts.Count; i++)
                {
                    if (blasts[i] == null) continue;
                    blasts[i].rectTransform.localScale = new Vector3(sc, sc, 1f);
                    Color c = blasts[i].color;
                    c.a = 1f - t;
                    blasts[i].color = c;
                }
                yield return null;
            }

            activeAttackAnims.Remove(anim);
            RestoreActiveAttackAnim(anim);
        }

        private void TriggerSupportPulseVfx(BattleUnit recipient, Color pulseColor)
        {
            if (recipient == null) return;
            EnsureArenaAndCombatVfxAssets();
            RectTransform layer = EnsureCombatAnimationLayer();
            CombatCellSlot cell = FindCellForUnit(recipient);
            if (cell == null || layer == null || pedestalRingSprite == null) return;

            RectTransform refRt = cell.PedestalDisc != null
                ? cell.PedestalDisc.rectTransform
                : (cell.PortraitImage != null ? cell.PortraitImage.rectTransform : cell.CellButton.GetComponent<RectTransform>());
            Vector2 centerLocal = WorldToLayerAnchoredPos(layer, refRt.TransformPoint(refRt.rect.center));

            Image ringImg = CreateLayerVfxImage("SupportAuraVfx", layer, pedestalRingSprite, pulseColor, centerLocal, new Vector2(175f, 50f));
            activeStandaloneVfxObjects.Add(ringImg.gameObject);
            Coroutine co = StartCoroutine(PlaySupportAuraCoroutine(ringImg));
            activeStandaloneVfxCoroutines.Add(co);
        }

        private IEnumerator PlaySupportAuraCoroutine(Image ringImg)
        {
            const float dur = 0.30f;
            float elapsed = 0f;
            while (elapsed < dur && ringImg != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float sx = Mathf.Lerp(0.85f, 1.28f, t);
                float sy = Mathf.Lerp(0.85f, 1.40f, t);
                ringImg.rectTransform.localScale = new Vector3(sx, sy, 1f);
                Color c = ringImg.color;
                c.a = 1f - t;
                ringImg.color = c;
                yield return null;
            }

            if (ringImg != null)
            {
                activeStandaloneVfxObjects.Remove(ringImg.gameObject);
                Destroy(ringImg.gameObject);
            }
        }

        private static Image CreateLayerVfxImage(string name, RectTransform layer, Sprite sprite, Color color, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(layer, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchoredPos;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = false;
            img.raycastTarget = false;
            return img;
        }

        private static Vector2 WorldToLayerAnchoredPos(RectTransform layer, Vector3 worldPos)
        {
            if (layer == null) return Vector2.zero;
            Vector3 local = layer.InverseTransformPoint(worldPos);
            return new Vector2(local.x, local.y);
        }

        private void TriggerLungeOnUnit(BattleUnit unit)
        {
            CombatCellSlot cell = FindCellForUnit(unit);
            if (cell == null || cell.UnitVisualRoot == null) return;

            if (cell.LungeCoroutine != null)
            {
                StopCoroutine(cell.LungeCoroutine);
                cell.LungeCoroutine = null;
            }

            Vector2 origin = GetOrCacheVisualOrigin(cell);
            cell.UnitVisualRoot.anchoredPosition = origin;

            bool isBoss = unit != null && unit.GetComponent<GoblinKingBossAI>() != null;
            cell.LungeCoroutine = StartCoroutine(PlayLungeCoroutine(cell, isBoss));
        }

        private IEnumerator PlayLungeCoroutine(CombatCellSlot cell, bool isBoss)
        {
            RectTransform rt = cell.UnitVisualRoot;
            if (rt == null)
            {
                cell.LungeCoroutine = null;
                yield break;
            }

            Vector2 origin = GetOrCacheVisualOrigin(cell);
            float dir = cell.IsPlayerSide ? 1f : -1f;
            float distance = isBoss ? 36f : 26f;
            float forwardDur = isBoss ? 0.10f : 0.08f;
            float returnDur = isBoss ? 0.14f : 0.08f;
            Vector2 peak = origin + new Vector2(dir * distance, 0f);

            float elapsed = 0f;
            while (elapsed < forwardDur)
            {
                elapsed += Time.deltaTime;
                rt.anchoredPosition = Vector2.Lerp(origin, peak, Mathf.Clamp01(elapsed / forwardDur));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < returnDur)
            {
                elapsed += Time.deltaTime;
                rt.anchoredPosition = Vector2.Lerp(peak, origin, Mathf.Clamp01(elapsed / returnDur));
                yield return null;
            }

            rt.anchoredPosition = origin;
            cell.LungeCoroutine = null;
        }

        private void TriggerHitReactionOnUnit(BattleUnit target)
        {
            CombatCellSlot cell = FindCellForUnit(target);
            if (cell == null) return;

            cell.HitFlashColor = ColorHitFlashDamage;

            if (cell.HitReactionCoroutine != null)
            {
                StopCoroutine(cell.HitReactionCoroutine);
                cell.HitReactionCoroutine = null;
            }

            Vector2 origin = GetOrCacheVisualOrigin(cell);
            if (cell.UnitVisualRoot != null && cell.LungeCoroutine == null)
            {
                cell.UnitVisualRoot.anchoredPosition = origin;
            }

            cell.HitReactionCoroutine = StartCoroutine(PlayHitReactionCoroutine(cell));
        }

        private IEnumerator PlayHitReactionCoroutine(CombatCellSlot cell)
        {
            const float duration = 0.20f;
            float elapsed = 0f;
            Vector2 origin = GetOrCacheVisualOrigin(cell);

            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float falloff = 1f - t;
                Color flash = cell.HitFlashColor.a > 0f ? cell.HitFlashColor : ColorHitFlashDamage;

                if (cell.UnitVisualRoot != null && cell.LungeCoroutine == null)
                {
                    float shakeX = Mathf.Sin(t * Mathf.PI * 6f) * 10f * falloff;
                    cell.UnitVisualRoot.anchoredPosition = origin + new Vector2(shakeX, 0f);
                }

                BattleUnit currentUnit = GridManager.Instance != null
                    ? GridManager.Instance.GetUnitAt(cell.IsPlayerSide, cell.Row, cell.Column)
                    : null;
                bool hasLiving = currentUnit != null && !currentUnit.IsDead;

                if (cell.BackgroundImage != null)
                {
                    Color baseBg = ResolveBaseBackgroundColor(cell, hasLiving);
                    cell.BackgroundImage.color = Color.Lerp(baseBg, flash, 0.55f * falloff);
                }

                if (cell.PortraitImage != null)
                {
                    Color basePortrait = ResolveBasePortraitColor(cell, currentUnit);
                    cell.PortraitImage.color = Color.Lerp(basePortrait, flash, 0.85f * falloff);
                }

                yield return null;
                elapsed += Time.deltaTime;
            }

            if (cell.UnitVisualRoot != null && cell.LungeCoroutine == null)
            {
                cell.UnitVisualRoot.anchoredPosition = origin;
            }

            BattleUnit finalUnit = GridManager.Instance != null
                ? GridManager.Instance.GetUnitAt(cell.IsPlayerSide, cell.Row, cell.Column)
                : null;
            bool finalLiving = finalUnit != null && !finalUnit.IsDead;

            if (cell.BackgroundImage != null)
            {
                cell.BackgroundImage.color = ResolveBaseBackgroundColor(cell, finalLiving);
            }
            if (cell.PortraitImage != null)
            {
                cell.PortraitImage.color = ResolveBasePortraitColor(cell, finalUnit);
            }

            cell.HitReactionCoroutine = null;
        }
    }
}
