using System;
using System.Collections;
using System.Collections.Generic;
using Aurelia.Core;
using Aurelia.UnityClient;
using Aurelia.UnityClient.Combat;
using Aurelia.UnityClient.Online;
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
            [HideInInspector] public bool HasBoundLivingUnit;
            [HideInInspector] public string LastBoundUnitId;
            [HideInInspector] public Coroutine PopupCoroutine;
            [HideInInspector] public Coroutine LungeCoroutine;
            [HideInInspector] public Coroutine HitReactionCoroutine;
            [NonSerialized] public Color HitFlashColor;
            [HideInInspector] public List<StatusIconUI> SpawnedStatusIcons = new List<StatusIconUI>();

            // Bước 2: Lớp phủ Địa hình (Lava / HolyGround) & Cảnh báo Tụ lực (Telegraph)
            [HideInInspector] public Image TerrainOverlayImage;
            [HideInInspector] public GameObject TerrainBadgeBg;
            [HideInInspector] public Text TerrainBadgeText;
            [HideInInspector] public Image TelegraphOverlayImage;
            [HideInInspector] public GameObject TelegraphBadgeBg;
            [HideInInspector] public Text TelegraphBadgeText;
            [HideInInspector] public bool IsTelegraphActive;
            [NonSerialized] public GameObject PassiveBadgeBg;
            [NonSerialized] public bool HasAppliedCompactCellLayout;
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
            [HideInInspector] public string DomainCardId;
            [HideInInspector] public string DomainOwnerUnitId;

            [NonSerialized] public bool HasInitializedMinimalLayout;
            [NonSerialized] public GameObject TitleBarBg;
            [NonSerialized] public GameObject CdBadgeObject;
            [NonSerialized] public Outline TitleBarOutline;
            [NonSerialized] public bool HasCapturedBasePos;
            [NonSerialized] public bool IsVisuallyElevated;
            [NonSerialized] public Vector2 BaseAnchoredPos;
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

        private const string PrefMasterVolumeKey = "Antigravity_MasterVolume";
        private const string PrefMutedKey = "Antigravity_Muted";
        private const float ResultModalDelaySeconds = 0.65f;
        private const float EnemyTelegraphSeconds = 0.18f;
        private const float EnemyActionRestSeconds = 0.32f;

        private static readonly Color ColorCellEmpty = new Color(1f, 1f, 1f, 0f);
        private static readonly Color ColorPedestalPlayerOccupied = new Color(0.16f, 0.44f, 0.72f, 0.78f);
        private static readonly Color ColorPedestalPlayerEmpty = new Color(0.12f, 0.25f, 0.42f, 0.42f);
        private static readonly Color ColorPedestalEnemyOccupied = new Color(0.66f, 0.18f, 0.24f, 0.78f);
        private static readonly Color ColorPedestalEnemyEmpty = new Color(0.36f, 0.14f, 0.18f, 0.42f);
        private static readonly Color ColorPedestalInvading = new Color(0.95f, 0.74f, 0.18f, 0.90f);
        private static readonly Color ColorHighlightAttack = new Color(1.00f, 0.34f, 0.28f, 0.92f);
        private static readonly Color ColorHighlightAlly = new Color(0.24f, 0.90f, 0.56f, 0.92f);
        private static readonly Color ColorHighlightMove = new Color(0.28f, 0.78f, 1.00f, 0.92f);
        private static readonly Color ColorHighlightInvade = new Color(1.00f, 0.78f, 0.18f, 0.96f);
        private static readonly Color ColorHighlightEnemyActing = new Color(1.00f, 0.50f, 0.15f, 0.95f);
        private static readonly Color ColorUltReadyFill = new Color(0.95f, 0.76f, 0.20f, 1.00f);
        private static readonly Color ColorUltChargingFill = new Color(0.18f, 0.48f, 0.86f, 1.00f);
        private static readonly Color ColorHitFlashDamage = new Color(1.00f, 0.30f, 0.30f, 1.00f);
        private static readonly Color ColorHitFlashShield = new Color(0.28f, 0.85f, 1.00f, 1.00f);
        private static readonly Color ColorCardReadyHero = new Color(0.14f, 0.20f, 0.32f, 0.96f);
        private static readonly Color ColorCardReadyTactical = new Color(0.22f, 0.16f, 0.32f, 0.96f);
        private static readonly Color ColorCardDisabled = new Color(0.14f, 0.14f, 0.16f, 0.72f);
        private static readonly Color ColorCardSelected = new Color(0.22f, 0.35f, 0.52f, 1.00f);
        private static readonly Color ColorTerrainLava = new Color(0.96f, 0.30f, 0.08f, 0.44f);
        private static readonly Color ColorTerrainHoly = new Color(1.00f, 0.86f, 0.34f, 0.38f);
        private static readonly Color ColorTelegraphBase = new Color(0.95f, 0.14f, 0.14f, 0.85f);
        private static readonly Color ColorStanceFrontline = new Color(0.878f, 0.639f, 0.329f, 1.00f);  // #E0A354
        private static readonly Color ColorStanceBackline = new Color(0.435f, 0.722f, 0.910f, 1.00f);   // #6FB8E8
        private static readonly Color ColorStanceInvade = new Color(0.902f, 0.608f, 0.290f, 1.00f);     // #E69B4A
        private static readonly Color ColorCardHeaderDefault = new Color(0.722f, 0.780f, 0.863f, 1.00f);

        private ICombatCommandDispatcher dispatcher;
        private CombatVfxController vfxController;
        private ArenaAtmosphereController atmosphereController;
        private DungeonDialogueOverlay dialogueOverlay;
        private BattleSnapshotDto currentSnapshot;
        private readonly List<TelegraphZoneDto> displayedTelegraphs = new List<TelegraphZoneDto>();
        private readonly List<Texture2D> runtimeOverlayTextures = new List<Texture2D>();
        private readonly List<Sprite> runtimeOverlaySprites = new List<Sprite>();
        private Sprite terrainAuraSprite;
        private Sprite telegraphFrameSprite;
        private bool hasInitializedTileOverlays = false;
        private bool hasAppliedCompactArenaLayout = false;
        private readonly List<string> combatLogLines = new List<string>(5);
        private readonly HashSet<string> validTargetUnitIds = new HashSet<string>();

        private InteractionMode currentMode = InteractionMode.Idle;
        private string selectedHeroUnitId = string.Empty;
        private CombatCardSlot pendingCardSlot;
        private string selectedMoveUnitId = string.Empty;
        private bool isPaused = false;
        private bool isBattleEnding = false;
        private bool rewardGrantedThisBattle = false;
        private bool isPlayingEventSequence = false;
        private string activeActingEnemyUnitId = string.Empty;
        private string lastSubmittedCardId = string.Empty;
        private Coroutine eventPlaybackCoroutine;
        private Coroutine delayedResultCoroutine;
        private float audioMasterVolume = 1.0f;
        private bool isAudioMuted = false;

        private struct PendingMatchStateUpdate
        {
            public BattleSnapshotDto Snapshot;
            public List<CombatEventDto> Events;
            public string CastCardId;
        }

        private readonly Queue<PendingMatchStateUpdate> pendingMatchUpdates = new Queue<PendingMatchStateUpdate>();

        // Runtime Branch / Puzzle Hint / Tower Relic / Photon PvP overlays
        private GameObject branchOverlayRoot;
        private Button puzzleHintButton;
        private GameObject towerRelicStripRoot;
        private Text towerRelicStripText;
        private GameObject towerRelicModalRoot;
        private int towerFloorAtBattleStart = 1;
        private string pvpEndOverrideMessage = string.Empty;
        private bool isSubscribedToPhotonPvp = false;
        private bool lastAwaitingRemoteState = false;
        private bool isExitingToLobby = false;
        private Coroutine pvpExitCoroutine;

        private BattleEngine Engine => dispatcher != null ? dispatcher.Engine : null;
        private TeamSide LocalSide => dispatcher != null ? dispatcher.LocalActorSide : TeamSide.Player;
        private TeamSide OpponentSide => LocalSide == TeamSide.Player ? TeamSide.Enemy : TeamSide.Player;

        private void Awake()
        {
            isPaused = false;
            isBattleEnding = false;
            rewardGrantedThisBattle = false;
            isPlayingEventSequence = false;
            activeActingEnemyUnitId = string.Empty;
            lastSubmittedCardId = string.Empty;
            pvpEndOverrideMessage = string.Empty;
            isSubscribedToPhotonPvp = false;
            lastAwaitingRemoteState = false;
            isExitingToLobby = false;
            pvpExitCoroutine = null;
            pendingMatchUpdates.Clear();
            Time.timeScale = 1f;
        }

        private void Start()
        {
            if (delayedResultCoroutine != null)
            {
                StopCoroutine(delayedResultCoroutine);
                delayedResultCoroutine = null;
            }
            ProceduralAudioManager.EnsureExists();
            RegisterFallbackCatalogAssets();
            LoadAndApplyAudioPreferences();
            InitializeSlotListeners();

            if (ResultModal != null) ResultModal.SetActive(false);
            if (NextStageButton != null) NextStageButton.gameObject.SetActive(false);
            if (PauseModal != null) PauseModal.SetActive(false);

            vfxController = gameObject.GetComponent<CombatVfxController>();
            if (vfxController == null) vfxController = gameObject.AddComponent<CombatVfxController>();
            vfxController.Initialize(EnsureCombatAnimationLayer());

            EnsureManagersExist();
            ApplyArenaBackdrop();
            EnsureCompactArenaAndCardDockLayout();
            UpgradeCombatGraphics();
            EnsureMinimalCombatCardLayouts();
            EnsureInteractiveTileOverlays();
            InitializeDialogueOverlay();
            InitializeBattleDispatcher();
            EnsurePuzzleHintButtonIfNeeded();
            EnsureTowerRelicStrip();
            ApplyCombatTypographyScale();

            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.TargetRectResolver = ResolveUnitRectProxy;
            }

            RefreshAllUI();

            // Hội thoại cốt truyện CHỈ xuất hiện trong Phó Bản (GameModeKind.Campaign)
            if (BattleSessionData.CurrentGameMode == GameModeKind.Campaign)
            {
                StageDefinitionDto stage = StoryCatalog.GetStage(BattleSessionData.CurrentStageId);
                if (stage != null && stage.PreBattleDialogue != null && stage.PreBattleDialogue.Count > 0)
                {
                    string phaseTag = (stage.StageId == "STAGE_6A" || stage.StageId == "STAGE_6B")
                        ? "Hồi kết • Mở đầu"
                        : $"Chương {stage.ActNumber}/3 • Mở đầu";
                    ShowDialogueSequence(stage.PreBattleDialogue, stage.StageTitle, phaseTag, () =>
                    {
                        SetBannerText($"{stage.StageTitle} — Mỗi tướng chỉ dùng tối đa 1 skill/lượt. Chọn tướng để ra đòn!");
                    });
                }
            }
            else if (BattleSessionData.CurrentGameMode == GameModeKind.Puzzle && BattleSessionData.ActivePuzzle != null)
            {
                SetBannerText($"[CỜ THẾ 1 LƯỢT] {BattleSessionData.ActivePuzzle.Title} — Hạ toàn bộ địch trong 1 lượt!");
            }
            else if (BattleSessionData.CurrentGameMode == GameModeKind.Tower)
            {
                TowerFloorDefinitionDto floor = TowerAndRelicCatalog.GetTowerFloor(towerFloorAtBattleStart);
                string floorTitle = floor != null ? floor.Title : $"Tầng {towerFloorAtBattleStart}";
                SetBannerText($"[LEO THÁP TẦNG {towerFloorAtBattleStart}/{TowerAndRelicCatalog.MaxFloors}] {floorTitle} — Thắng để chọn 1 trong 3 Di Vật Phá Luật!");
            }
            else if (BattleSessionData.IsPvpBotMatch)
            {
                string myFaction = GameCatalog.GetFactionDisplayName(BattleSessionData.LocalPvpFaction);
                string botFaction = GameCatalog.GetFactionDisplayName(BattleSessionData.OpponentPvpFaction);
                string passiveName = GameCatalog.GetFactionPassiveName(BattleSessionData.LocalPvpFaction);
                SetBannerText($"[ĐẤU VỚI MÁY] {myFaction} vs {botFaction} — Bị động [{passiveName}]. Chọn tướng để tung chiêu!");
            }
            else if (BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp)
            {
                string oppName = string.IsNullOrWhiteSpace(BattleSessionData.PvpOpponentName) ? "Đối thủ" : BattleSessionData.PvpOpponentName;
                bool myTurn = Engine != null && Engine.ActiveSide == LocalSide;
                SetBannerText(myTurn
                    ? $"[PvP PHOTON] LƯỢT CỦA BẠN — Đấu với {oppName}. Chọn tướng tung chiêu hoặc Đột kích sân địch!"
                    : $"[PvP PHOTON] ĐANG CHỜ ĐỐI THỦ ({oppName}) hành động...");
            }
        }

        private void Update()
        {
            dispatcher?.Tick(Time.realtimeSinceStartup);
            bool awaitingNow = dispatcher != null && dispatcher.IsAwaitingRemoteResponse;
            if (awaitingNow != lastAwaitingRemoteState)
            {
                lastAwaitingRemoteState = awaitingNow;
                if (Engine != null && !isPlayingEventSequence)
                {
                    RefreshHeaderHUD();
                    RefreshCardSlots(HeroCardSlots);
                    RefreshCardSlots(TacticalCardSlots);
                }
            }

            if (!isPaused && !isBattleEnding && Time.timeScale > 0f)
            {
                if (vfxController != null)
                {
                    vfxController.UpdateIdleBreathing(PlayerCells);
                    vfxController.UpdateIdleBreathing(EnemyCells);
                    RotateActiveSelectionRings();
                }
                UpdateTelegraphPulseAnimation();
            }

            if (IsEscapePressedThisFrame() && !isBattleEnding && PauseModal != null &&
                (ResultModal == null || !ResultModal.activeSelf) &&
                (dialogueOverlay == null || !dialogueOverlay.IsOpen))
            {
                TogglePause();
            }
        }

        private void OnDestroy()
        {
            StopEventPlaybackSafely();
            if (delayedResultCoroutine != null)
            {
                StopCoroutine(delayedResultCoroutine);
                delayedResultCoroutine = null;
            }
            if (pvpExitCoroutine != null)
            {
                StopCoroutine(pvpExitCoroutine);
                pvpExitCoroutine = null;
            }
            pendingMatchUpdates.Clear();
            vfxController?.CleanupAllAnimations();
            if (isSubscribedToPhotonPvp && PhotonPvpClient.Instance != null)
            {
                PhotonPvpClient.Instance.OnOpponentLeftOrForfeited -= HandlePvpOpponentForfeitedOrLeft;
                PhotonPvpClient.Instance.OnDisconnectedMidMatch -= HandlePvpDisconnectedMidMatch;
            }
            isSubscribedToPhotonPvp = false;
            if (dispatcher != null)
            {
                dispatcher.OnMatchStateUpdated -= HandleMatchStateUpdated;
                dispatcher.OnCommandRejected -= HandleCommandRejected;
                dispatcher.Dispose();
                dispatcher = null;
            }
            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.TargetRectResolver = null;
            }
            CleanupRuntimeOverlayAssets();
            Time.timeScale = 1f;
        }

        private void CleanupRuntimeOverlayAssets()
        {
            for (int i = 0; i < runtimeOverlaySprites.Count; i++)
            {
                if (runtimeOverlaySprites[i] != null) Destroy(runtimeOverlaySprites[i]);
            }
            runtimeOverlaySprites.Clear();
            for (int i = 0; i < runtimeOverlayTextures.Count; i++)
            {
                if (runtimeOverlayTextures[i] != null) Destroy(runtimeOverlayTextures[i]);
            }
            runtimeOverlayTextures.Clear();
            terrainAuraSprite = null;
            telegraphFrameSprite = null;
        }

        private void EnsureInteractiveTileOverlays()
        {
            if (hasInitializedTileOverlays) return;
            hasInitializedTileOverlays = true;

            if (terrainAuraSprite == null) terrainAuraSprite = CreateProceduralTerrainAuraSprite(256, 144);
            if (telegraphFrameSprite == null) telegraphFrameSprite = CreateProceduralTelegraphFrameSprite(160, 160);

            Font uiFont = ResolvePreferredFont();
            CreateInteractiveOverlaysForArray(PlayerCells, uiFont);
            CreateInteractiveOverlaysForArray(EnemyCells, uiFont);
        }

        private void CreateInteractiveOverlaysForArray(CombatCellSlot[] cells, Font uiFont)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null) continue;
                Transform cellRoot = cell.CellButton != null
                    ? cell.CellButton.transform
                    : (cell.BackgroundImage != null ? cell.BackgroundImage.transform : null);
                if (cellRoot == null) continue;

                int visualSiblingIdx = cell.UnitVisualRoot != null ? cell.UnitVisualRoot.GetSiblingIndex() : cellRoot.childCount;

                // 1. Lớp Địa hình (nằm trên nền bệ và dưới chân dung nhân vật)
                if (cell.TerrainOverlayImage == null)
                {
                    GameObject terrainObj = new GameObject("TerrainOverlayImage", typeof(RectTransform), typeof(Image));
                    terrainObj.transform.SetParent(cellRoot, false);
                    terrainObj.transform.SetSiblingIndex(Mathf.Max(0, visualSiblingIdx));
                    RectTransform trt = terrainObj.GetComponent<RectTransform>();
                    trt.anchorMin = new Vector2(0.08f, 0.16f);
                    trt.anchorMax = new Vector2(0.92f, 0.52f);
                    trt.offsetMin = Vector2.zero;
                    trt.offsetMax = Vector2.zero;
                    Image tImg = terrainObj.GetComponent<Image>();
                    tImg.sprite = terrainAuraSprite;
                    tImg.color = ColorTerrainLava;
                    tImg.raycastTarget = false;
                    terrainObj.SetActive(false);
                    cell.TerrainOverlayImage = tImg;
                    visualSiblingIdx++;
                }

                // 2. Lớp Khung viền đỏ Tụ lực (phía trên nền ô, dưới nhân vật/HUD để không che thanh HP)
                if (cell.TelegraphOverlayImage == null)
                {
                    GameObject teleObj = new GameObject("TelegraphOverlayImage", typeof(RectTransform), typeof(Image));
                    teleObj.transform.SetParent(cellRoot, false);
                    teleObj.transform.SetSiblingIndex(Mathf.Max(0, visualSiblingIdx));
                    RectTransform frt = teleObj.GetComponent<RectTransform>();
                    frt.anchorMin = new Vector2(0.03f, 0.06f);
                    frt.anchorMax = new Vector2(0.97f, 0.94f);
                    frt.offsetMin = Vector2.zero;
                    frt.offsetMax = Vector2.zero;
                    Image fImg = teleObj.GetComponent<Image>();
                    fImg.sprite = telegraphFrameSprite;
                    fImg.color = ColorTelegraphBase;
                    fImg.raycastTarget = false;
                    teleObj.SetActive(false);
                    cell.TelegraphOverlayImage = fImg;
                }

                int badgeInsertIdx = cell.FloatingPopupText != null
                    ? cell.FloatingPopupText.transform.GetSiblingIndex()
                    : cellRoot.childCount;

                // 3. Nhãn Địa hình gọn ở cạnh dưới ô (chữ sáng + viền đen dễ đọc)
                if (cell.TerrainBadgeText == null)
                {
                    GameObject badgeBgObj = new GameObject("TerrainBadgeBg", typeof(RectTransform), typeof(Image));
                    badgeBgObj.transform.SetParent(cellRoot, false);
                    badgeBgObj.transform.SetSiblingIndex(Mathf.Max(0, badgeInsertIdx));
                    RectTransform brt = badgeBgObj.GetComponent<RectTransform>();
                    brt.anchorMin = new Vector2(0.10f, -0.04f);
                    brt.anchorMax = new Vector2(0.90f, 0.065f);
                    brt.offsetMin = Vector2.zero;
                    brt.offsetMax = Vector2.zero;
                    Image bgImg = badgeBgObj.GetComponent<Image>();
                    bgImg.color = new Color(0.08f, 0.04f, 0.03f, 0.80f);
                    bgImg.raycastTarget = false;

                    GameObject txtObj = new GameObject("TerrainBadgeText", typeof(RectTransform), typeof(Text), typeof(Outline));
                    txtObj.transform.SetParent(badgeBgObj.transform, false);
                    RectTransform txRt = txtObj.GetComponent<RectTransform>();
                    txRt.anchorMin = Vector2.zero;
                    txRt.anchorMax = Vector2.one;
                    txRt.offsetMin = new Vector2(4f, 0f);
                    txRt.offsetMax = new Vector2(-4f, 0f);
                    Text txt = txtObj.GetComponent<Text>();
                    txt.font = uiFont;
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.color = new Color(1.0f, 0.96f, 0.84f, 1f);
                    AureliaGraphicsUpgrader.ApplyTypographyRange(txt, 11, 13, FontStyle.Bold, true, 1.1f);
                    txt.raycastTarget = false;

                    badgeBgObj.SetActive(false);
                    cell.TerrainBadgeBg = badgeBgObj;
                    cell.TerrainBadgeText = txt;
                    badgeInsertIdx++;
                }

                // 4. Nhãn Cảnh báo Tụ lực góc trên ("NGUY HIỂM!")
                if (cell.TelegraphBadgeBg == null)
                {
                    GameObject teleBadgeObj = new GameObject("TelegraphBadgeBg", typeof(RectTransform), typeof(Image));
                    teleBadgeObj.transform.SetParent(cellRoot, false);
                    teleBadgeObj.transform.SetSiblingIndex(Mathf.Max(0, badgeInsertIdx));
                    RectTransform tbrt = teleBadgeObj.GetComponent<RectTransform>();
                    tbrt.anchorMin = new Vector2(0.16f, 0.97f);
                    tbrt.anchorMax = new Vector2(0.84f, 1.11f);
                    tbrt.offsetMin = Vector2.zero;
                    tbrt.offsetMax = Vector2.zero;
                    Image tbImg = teleBadgeObj.GetComponent<Image>();
                    tbImg.color = new Color(0.76f, 0.06f, 0.06f, 0.94f);
                    tbImg.raycastTarget = false;

                    GameObject txtObj = new GameObject("TelegraphBadgeText", typeof(RectTransform), typeof(Text), typeof(Outline));
                    txtObj.transform.SetParent(teleBadgeObj.transform, false);
                    RectTransform txRt = txtObj.GetComponent<RectTransform>();
                    txRt.anchorMin = Vector2.zero;
                    txRt.anchorMax = Vector2.one;
                    txRt.offsetMin = new Vector2(4f, 0f);
                    txRt.offsetMax = new Vector2(-4f, 0f);
                    Text txt = txtObj.GetComponent<Text>();
                    txt.font = uiFont;
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.color = Color.white;
                    txt.text = "NGUY HIỂM!";
                    AureliaGraphicsUpgrader.ApplyTypographyTier(txt, TypographyTier.Tier5_CellMicroLabel, true);
                    txt.raycastTarget = false;

                    teleBadgeObj.SetActive(false);
                    cell.TelegraphBadgeBg = teleBadgeObj;
                    cell.TelegraphBadgeText = txt;
                }
            }
        }

        private Sprite RegisterRuntimeOverlaySprite(Texture2D tex)
        {
            if (tex == null) return null;
            runtimeOverlayTextures.Add(tex);
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            if (sp != null) runtimeOverlaySprites.Add(sp);
            return sp;
        }

        private Sprite CreateProceduralTerrainAuraSprite(int width, int height)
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
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    if (dist >= 1.0f)
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                    else
                    {
                        float innerGlow = Mathf.Pow(1f - dist, 0.72f) * 0.78f;
                        float brightRim = Mathf.Clamp01(1f - Mathf.Abs(dist - 0.84f) / 0.14f) * 1.0f;
                        float alpha = Mathf.Clamp01(Mathf.Max(innerGlow, brightRim));
                        pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeOverlaySprite(tex);
        }

        private Sprite CreateProceduralTelegraphFrameSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[width * height];
            const float borderThick = 0.085f;
            const float innerFeather = 0.045f;
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                float edgeV = Mathf.Min(v, 1f - v);
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)(width - 1);
                    float edgeU = Mathf.Min(u, 1f - u);
                    float edge = Mathf.Min(edgeU, edgeV);

                    float alpha;
                    if (edge <= borderThick)
                    {
                        alpha = 1.0f;
                    }
                    else if (edge <= borderThick + innerFeather)
                    {
                        float t = (edge - borderThick) / innerFeather;
                        alpha = Mathf.Lerp(0.85f, 0.22f, t);
                    }
                    else
                    {
                        // Subtle hazard stripe fill inside the red telegraph frame
                        float stripe = Mathf.Sin((u + v) * 34f) * 0.5f + 0.5f;
                        alpha = Mathf.Lerp(0.14f, 0.26f, stripe);
                    }

                    // Corner reinforcement brackets for instant readability
                    bool inCorner = (edgeU < 0.22f && edgeV < 0.13f) || (edgeV < 0.22f && edgeU < 0.13f);
                    if (inCorner && edge <= borderThick * 1.45f)
                    {
                        alpha = 1.0f;
                    }

                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return RegisterRuntimeOverlaySprite(tex);
        }

        private void UpdateTelegraphPulseAnimation()
        {
            float pulseAlpha = Mathf.Lerp(0.42f, 0.94f, 0.5f + 0.5f * Mathf.Sin(Time.time * 5.0f));
            PulseTelegraphOverlayArray(PlayerCells, pulseAlpha);
            PulseTelegraphOverlayArray(EnemyCells, pulseAlpha);
        }

        private static void PulseTelegraphOverlayArray(CombatCellSlot[] cells, float pulseAlpha)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null || !cell.IsTelegraphActive || cell.TelegraphOverlayImage == null || !cell.TelegraphOverlayImage.gameObject.activeSelf)
                {
                    continue;
                }
                Color c = ColorTelegraphBase;
                c.a = pulseAlpha;
                cell.TelegraphOverlayImage.color = c;
            }
        }

        private void StopEventPlaybackSafely(bool clearQueue = true)
        {
            if (eventPlaybackCoroutine != null)
            {
                StopCoroutine(eventPlaybackCoroutine);
                eventPlaybackCoroutine = null;
            }
            isPlayingEventSequence = false;
            activeActingEnemyUnitId = string.Empty;
            if (clearQueue)
            {
                pendingMatchUpdates.Clear();
            }
        }

        private void RegisterFallbackCatalogAssets()
        {
            if (FallbackPaladinStats != null) AssetLookupBridge.RegisterHeroes(new[] { FallbackPaladinStats });
            if (FallbackSniperStats != null) AssetLookupBridge.RegisterHeroes(new[] { FallbackSniperStats });
            if (FallbackGoblinStats != null) AssetLookupBridge.RegisterEnemies(new[] { FallbackGoblinStats });
            if (FallbackGoblinKingStats != null) AssetLookupBridge.RegisterEnemies(new[] { FallbackGoblinKingStats });
            if (FallbackTacticalCards != null) AssetLookupBridge.RegisterCards(FallbackTacticalCards);

            List<CharacterStats> sessionHeroes = new List<CharacterStats>();
            for (int r = 0; r < BattleSessionData.Rows; r++)
            {
                for (int c = 0; c < BattleSessionData.Cols; c++)
                {
                    if (BattleSessionData.PlayerGridStats[r, c] != null)
                    {
                        sessionHeroes.Add(BattleSessionData.PlayerGridStats[r, c]);
                    }
                }
            }
            if (sessionHeroes.Count > 0) AssetLookupBridge.RegisterHeroes(sessionHeroes);

            if (BattleSessionData.SelectedTacticalCards != null && BattleSessionData.SelectedTacticalCards.Count > 0)
            {
                AssetLookupBridge.RegisterCards(BattleSessionData.SelectedTacticalCards);
            }

            if (BattleSessionData.EnemySpawns != null && BattleSessionData.EnemySpawns.Count > 0)
            {
                List<EnemyStats> sessionEnemies = new List<EnemyStats>();
                for (int i = 0; i < BattleSessionData.EnemySpawns.Count; i++)
                {
                    if (BattleSessionData.EnemySpawns[i].Stats != null)
                    {
                        sessionEnemies.Add(BattleSessionData.EnemySpawns[i].Stats);
                    }
                }
                if (sessionEnemies.Count > 0) AssetLookupBridge.RegisterEnemies(sessionEnemies);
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
            }
        }

        private void InitializeBattleDispatcher()
        {
            if (BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp &&
                PhotonPvpClient.Instance != null)
            {
                PhotonPvpClient pvpClient = PhotonPvpClient.Instance;
                PhotonPvpDispatcher pvp = new PhotonPvpDispatcher(
                    pvpClient,
                    BattleSessionData.LocalPvpSide,
                    BattleSessionData.PvpStartConfig,
                    BattleSessionData.PvpInitialSnapshot);
                dispatcher = pvp;
                dispatcher.OnMatchStateUpdated += HandleMatchStateUpdated;
                dispatcher.OnCommandRejected += HandleCommandRejected;

                pvpClient.OnOpponentLeftOrForfeited += HandlePvpOpponentForfeitedOrLeft;
                pvpClient.OnDisconnectedMidMatch += HandlePvpDisconnectedMidMatch;
                isSubscribedToPhotonPvp = true;

                pvp.RaiseInitialState(BattleSessionData.PvpInitialSnapshot);

                string oppName = string.IsNullOrWhiteSpace(BattleSessionData.PvpOpponentName)
                    ? "Đối thủ"
                    : BattleSessionData.PvpOpponentName;
                string roomTag = string.IsNullOrWhiteSpace(BattleSessionData.PvpRoomCode)
                    ? "Photon"
                    : $"Phòng {BattleSessionData.PvpRoomCode}";
                if (StageTitleText != null) StageTitleText.text = $"PvP 1v1 ({roomTag}) vs {oppName}";
                if (EnvironmentText != null) EnvironmentText.text = "Môi trường: Đấu Trường Photon Cloud — Bàn Cờ Tương Tác & Đột Kích";
                AppendCombatLog($"Trận PvP 1v1 với {oppName} bắt đầu! Phe của bạn: {(LocalSide == TeamSide.Player ? "Chủ phòng (Đi trước)" : "Khách (Đi sau)")}.");

                // Kiểm tra ngay các sự kiện đối thủ thoát / rớt mạng xảy ra trong lúc máy này đang nạp CombatScene
                if (pvpClient.ConsumePendingCombatTerminalState(out bool isOppForfeitWin, out string pendingReason))
                {
                    if (isOppForfeitWin) HandlePvpOpponentForfeitedOrLeft(pendingReason);
                    else HandlePvpDisconnectedMidMatch(pendingReason);
                }
                else if (!isBattleEnding && (Engine == null || !Engine.IsBattleEnded))
                {
                    if (!pvpClient.IsInRoom)
                    {
                        HandlePvpDisconnectedMidMatch("Mất kết nối tới phòng PvP Photon Cloud. Trận đấu đã kết thúc.");
                    }
                    else if (pvpClient.CurrentRoomPlayerCount < 2)
                    {
                        HandlePvpOpponentForfeitedOrLeft("Đối thủ đã rời phòng trước khi trận đấu bắt đầu! Bạn giành chiến thắng kỹ thuật.");
                    }
                }
                return;
            }

            if (BattleSessionData.IsPvpBotMatch && BattleSessionData.PvpStartConfig != null)
            {
                BattleStartConfigDto botCfg = CloneBotStartConfigWithFreshSeed(BattleSessionData.PvpStartConfig);
                LocalCombatDispatcher botLocal = new LocalCombatDispatcher(botCfg);
                dispatcher = botLocal;
                dispatcher.OnMatchStateUpdated += HandleMatchStateUpdated;
                dispatcher.OnCommandRejected += HandleCommandRejected;
                botLocal.RaiseInitialState();

                if (StageTitleText != null) StageTitleText.text = botCfg.StageName;
                if (EnvironmentText != null)
                {
                    EnvironmentText.text = $"Bị động phe: {GameCatalog.GetFactionPassiveName(botCfg.PlayerFaction)} — {GameCatalog.GetFactionPassiveDescription(botCfg.PlayerFaction)}";
                }
                AppendCombatLog($"Trận Đấu với Máy ({GameCatalog.GetFactionDisplayName(botCfg.PlayerFaction)} vs {GameCatalog.GetFactionDisplayName(botCfg.EnemyFaction)}) bắt đầu!");
                return;
            }

            BattleStartConfigDto cfg = BuildLocalStartConfig();
            LocalCombatDispatcher local = new LocalCombatDispatcher(cfg);
            dispatcher = local;
            dispatcher.OnMatchStateUpdated += HandleMatchStateUpdated;
            dispatcher.OnCommandRejected += HandleCommandRejected;
            local.RaiseInitialState();

            if (StageTitleText != null) StageTitleText.text = cfg.StageName;
            if (EnvironmentText != null) EnvironmentText.text = $"Môi trường: {cfg.EnvironmentName}";
            AppendCombatLog("Trận đấu bắt đầu! Chọn Tướng để tung chiêu, dùng [DI CHUYỂN] để đổi ô hoặc Đột kích sân địch!");
        }

        private void HandlePvpOpponentForfeitedOrLeft(string reason)
        {
            PhotonPvpClient.Instance?.ClearPendingCombatTerminalState();
            if (isBattleEnding) return;
            pvpEndOverrideMessage = string.IsNullOrWhiteSpace(reason)
                ? "Đối thủ đã rời trận hoặc đầu hàng! Bạn giành chiến thắng kỹ thuật."
                : reason;
            if (Engine != null)
            {
                Engine.IsBattleEnded = true;
                Engine.HasWinner = true;
                Engine.WinnerSide = LocalSide;
            }
            AppendCombatLog(pvpEndOverrideMessage);
            HandleBattleEnded(true);
        }

        private void HandlePvpDisconnectedMidMatch(string reason)
        {
            PhotonPvpClient.Instance?.ClearPendingCombatTerminalState();
            if (isBattleEnding) return;
            pvpEndOverrideMessage = string.IsNullOrWhiteSpace(reason)
                ? "Mất kết nối tới Photon Cloud. Trận PvP đã kết thúc."
                : reason;
            if (Engine != null)
            {
                Engine.IsBattleEnded = true;
                Engine.HasWinner = true;
                Engine.WinnerSide = OpponentSide;
            }
            AppendCombatLog(pvpEndOverrideMessage);
            HandleBattleEnded(false);
        }

        private void BeginExitToLobby(bool sendForfeitIfActive)
        {
            if (isExitingToLobby) return;

            bool shouldDelayForfeitFlush = BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp
                && sendForfeitIfActive
                && !isBattleEnding
                && (Engine == null || !Engine.IsBattleEnded)
                && PhotonPvpClient.Instance != null
                && PhotonPvpClient.Instance.IsInRoom;

            if (shouldDelayForfeitFlush)
            {
                isExitingToLobby = true;
                PhotonPvpClient.Instance.SendForfeit();
                if (pvpExitCoroutine != null) StopCoroutine(pvpExitCoroutine);
                pvpExitCoroutine = StartCoroutine(FinishPvpForfeitExitCoroutine());
                return;
            }

            isExitingToLobby = true;
            LeavePhotonPvpIfNeeded(sendForfeitIfActive: false);
            if (BattleSessionData.IsPvpBotMatch)
            {
                BattleSessionData.ClearPhotonPvpSession();
                BattleSessionData.CurrentGameMode = GameModeKind.Campaign;
            }
            BattleSessionData.ResetTowerRun();
            LoadTargetSceneUnpaused(LobbySceneName);
        }

        private static BattleStartConfigDto CloneBotStartConfigWithFreshSeed(BattleStartConfigDto src)
        {
            BattleStartConfigDto copy = new BattleStartConfigDto
            {
                MatchId = $"BOT_{Guid.NewGuid().ToString("N").Substring(0, 8)}",
                MatchSeed = Environment.TickCount ^ Guid.NewGuid().GetHashCode(),
                GameMode = src.GameMode,
                StageId = src.StageId,
                StageName = src.StageName,
                EnvironmentName = src.EnvironmentName,
                IsPvpMode = false,
                HasFireEnvironment = src.HasFireEnvironment,
                MaxTurnsLimit = src.MaxTurnsLimit,
                OverrideStartingAP = src.OverrideStartingAP,
                PlayerFaction = src.PlayerFaction,
                EnemyFaction = src.EnemyFaction,
                EnableFactionPassives = src.EnableFactionPassives,
                EnableCardAiForEnemy = src.EnableCardAiForEnemy,
                Rules = src.Rules != null ? src.Rules.Clone() : BattleRulesConfig.CreateEnhanced()
            };
            if (src.ActiveRelicIds != null) copy.ActiveRelicIds.AddRange(src.ActiveRelicIds);
            if (src.PlayerTacticalCardIds != null) copy.PlayerTacticalCardIds.AddRange(src.PlayerTacticalCardIds);
            if (src.EnemyTacticalCardIds != null) copy.EnemyTacticalCardIds.AddRange(src.EnemyTacticalCardIds);
            if (src.Units != null)
            {
                for (int i = 0; i < src.Units.Count; i++)
                {
                    UnitSetupSlotDto u = src.Units[i];
                    if (u == null) continue;
                    copy.Units.Add(new UnitSetupSlotDto
                    {
                        UnitId = u.UnitId,
                        TemplateId = u.TemplateId,
                        UnitName = u.UnitName,
                        OwnerSide = u.OwnerSide,
                        BoardSide = u.BoardSide,
                        Row = u.Row,
                        Col = u.Col,
                        IsBoss = u.IsBoss,
                        MaxHP = u.MaxHP,
                        CurrentHP = u.MaxHP,
                        ATK = u.ATK,
                        DEF = u.DEF,
                        APContribution = u.APContribution,
                        IgnoreFrontlineLock = u.IgnoreFrontlineLock,
                        PassiveId = u.PassiveId,
                        CardIds = u.CardIds != null ? new List<string>(u.CardIds) : new List<string>()
                    });
                }
            }
            return copy;
        }

        private IEnumerator FinishPvpForfeitExitCoroutine()
        {
            yield return new WaitForSecondsRealtime(0.1f);
            pvpExitCoroutine = null;
            LeavePhotonPvpIfNeeded(sendForfeitIfActive: false);
            BattleSessionData.ResetTowerRun();
            LoadTargetSceneUnpaused(LobbySceneName);
        }

        private void LeavePhotonPvpIfNeeded(bool sendForfeitIfActive)
        {
            if (BattleSessionData.CurrentGameMode != GameModeKind.OnlinePvp) return;
            if (PhotonPvpClient.Instance != null)
            {
                if (sendForfeitIfActive && !isBattleEnding && (Engine == null || !Engine.IsBattleEnded))
                {
                    PhotonPvpClient.Instance.SendForfeit();
                }
                PhotonPvpClient.Instance.LeavePvpRoom();
            }
            BattleSessionData.ClearPhotonPvpSession();
            BattleSessionData.CurrentGameMode = GameModeKind.Campaign;
        }

        private BattleStartConfigDto BuildLocalStartConfig()
        {
            BattleStartConfigDto cfg = BattleSessionData.CreateBattleStartConfig(
                Guid.NewGuid().ToString("N"),
                Environment.TickCount,
                BattleSessionData.CurrentGameMode,
                BattleSessionData.CurrentStageId);

            if (BattleSessionData.CurrentGameMode == GameModeKind.Puzzle && BattleSessionData.ActivePuzzle != null)
            {
                PuzzleDefinitionDto p = BattleSessionData.ActivePuzzle;
                cfg.StageId = p.PuzzleId;
                cfg.StageName = p.Title;
                cfg.EnvironmentName = "Cờ Thế 1 Lượt";
                cfg.MaxTurnsLimit = p.MaxTurns;
                cfg.OverrideStartingAP = p.OverrideStartingAP;
                cfg.Units.AddRange(p.Units);
                cfg.PlayerTacticalCardIds.AddRange(p.TacticalCardIds);
                return cfg;
            }

            StageDefinitionDto stage = StoryCatalog.GetStage(BattleSessionData.CurrentStageId);
            bool hasSession = BattleSessionData.HasValidSetup();

            if (BattleSessionData.CurrentGameMode == GameModeKind.Tower)
            {
                towerFloorAtBattleStart = Mathf.Clamp(BattleSessionData.CurrentTowerFloor, 1, TowerAndRelicCatalog.MaxFloors);
                TowerFloorDefinitionDto floor = TowerAndRelicCatalog.GetTowerFloor(towerFloorAtBattleStart);
                cfg.StageId = floor != null ? floor.StageId : $"TOWER_FLOOR_{towerFloorAtBattleStart}";
                cfg.StageName = floor != null
                    ? $"LEO THÁP - TẦNG {floor.FloorNumber}/{TowerAndRelicCatalog.MaxFloors}: {floor.Title}"
                    : $"LEO THÁP - TẦNG {towerFloorAtBattleStart}/{TowerAndRelicCatalog.MaxFloors}";
                cfg.EnvironmentName = floor != null ? floor.Subtitle : "Thử thách Leo Tháp 5 Tầng";
                cfg.HasFireEnvironment = false;

                AddPlayerUnitsToConfig(cfg, hasSession);

                if (floor != null && floor.EnemySpawns != null)
                {
                    for (int i = 0; i < floor.EnemySpawns.Count; i++)
                    {
                        StageEnemySpawnDto spawn = floor.EnemySpawns[i];
                        EnemyDefinition edef = GameCatalog.GetEnemy(spawn.EnemyId);
                        if (edef == null) continue;
                        cfg.Units.Add(new UnitSetupSlotDto
                        {
                            UnitId = $"E_TWR_{floor.FloorNumber}_{spawn.EnemyId}_{i}",
                            TemplateId = edef.EnemyId,
                            UnitName = edef.EnemyName,
                            OwnerSide = TeamSide.Enemy,
                            BoardSide = TeamSide.Enemy,
                            Row = spawn.Row,
                            Col = spawn.Col,
                            IsBoss = edef.IsBoss,
                            MaxHP = edef.BaseHP,
                            CurrentHP = edef.BaseHP,
                            ATK = edef.BaseATK,
                            DEF = edef.BaseDEF,
                            IgnoreFrontlineLock = edef.IgnoreFrontlineLock
                        });
                    }
                }

                AddPlayerTacticalCards(cfg, hasSession);
                return cfg;
            }

            // Campaign stage
            cfg.StageName = !string.IsNullOrEmpty(BattleSessionData.StageName)
                ? BattleSessionData.StageName
                : (stage != null ? stage.StageTitle : BattleSessionData.Stage1Name);
            cfg.EnvironmentName = !string.IsNullOrEmpty(BattleSessionData.EnvironmentEffectName)
                ? BattleSessionData.EnvironmentEffectName
                : (stage != null ? stage.EnvironmentName : BattleSessionData.Stage1EnvName);
            cfg.HasFireEnvironment = (stage != null && stage.HasFireEnvironment) || BattleSessionData.StageIndex == 1;

            AddPlayerUnitsToConfig(cfg, hasSession);

            // Enemies from StageDefinitionDto or BattleSessionData fallback
            if (stage != null && stage.Enemies != null && stage.Enemies.Count > 0)
            {
                for (int i = 0; i < stage.Enemies.Count; i++)
                {
                    StageEnemySpawnDto spawn = stage.Enemies[i];
                    EnemyDefinition edef = GameCatalog.GetEnemy(spawn.EnemyId);
                    if (edef == null) continue;
                    cfg.Units.Add(new UnitSetupSlotDto
                    {
                        UnitId = $"E_{spawn.EnemyId}_{i}",
                        TemplateId = edef.EnemyId,
                        UnitName = edef.EnemyName,
                        OwnerSide = TeamSide.Enemy,
                        BoardSide = TeamSide.Enemy,
                        Row = spawn.Row,
                        Col = spawn.Col,
                        IsBoss = edef.IsBoss,
                        MaxHP = edef.BaseHP,
                        CurrentHP = edef.BaseHP,
                        ATK = edef.BaseATK,
                        DEF = edef.BaseDEF,
                        IgnoreFrontlineLock = edef.IgnoreFrontlineLock
                    });
                }
            }
            else if (hasSession && BattleSessionData.EnemySpawns != null && BattleSessionData.EnemySpawns.Count > 0)
            {
                for (int i = 0; i < BattleSessionData.EnemySpawns.Count; i++)
                {
                    EnemySpawnData sp = BattleSessionData.EnemySpawns[i];
                    if (sp.Stats == null) continue;
                    cfg.Units.Add(new UnitSetupSlotDto
                    {
                        UnitId = $"E_SES_{i}",
                        TemplateId = sp.Stats.EnemyID,
                        UnitName = sp.Stats.EnemyName,
                        OwnerSide = TeamSide.Enemy,
                        BoardSide = TeamSide.Enemy,
                        Row = sp.Row,
                        Col = sp.Column,
                        IsBoss = sp.Stats.IsBoss,
                        MaxHP = sp.Stats.BaseHP,
                        CurrentHP = sp.Stats.BaseHP,
                        ATK = sp.Stats.BaseATK,
                        DEF = sp.Stats.BaseDEF,
                        IgnoreFrontlineLock = sp.Stats.IgnoreFrontlineLock
                    });
                }
            }

            AddPlayerTacticalCards(cfg, hasSession);
            return cfg;
        }

        private void AddPlayerUnitsToConfig(BattleStartConfigDto cfg, bool hasSession)
        {
            if (hasSession)
            {
                for (int r = 0; r < BattleSessionData.Rows; r++)
                {
                    for (int c = 0; c < BattleSessionData.Cols; c++)
                    {
                        CharacterStats st = BattleSessionData.PlayerGridStats[r, c];
                        if (st == null) continue;
                        string heroId = string.IsNullOrEmpty(st.CharacterID) ? st.name : st.CharacterID;
                        UnitSetupSlotDto slot = StoryCatalog.CreateHeroSlot($"P_{heroId}_{r}_{c}", heroId, TeamSide.Player, TeamSide.Player, r, c);
                        slot.UnitName = st.CharacterName;
                        slot.MaxHP = st.BaseHP;
                        slot.CurrentHP = st.BaseHP;
                        slot.ATK = st.BaseATK;
                        slot.DEF = st.BaseDEF;
                        slot.APContribution = st.APContribution;
                        cfg.Units.Add(slot);
                    }
                }
            }
            else
            {
                cfg.Units.Add(StoryCatalog.CreateHeroSlot("P_PALADIN", "Paladin", TeamSide.Player, TeamSide.Player, 0, 1));
                cfg.Units.Add(StoryCatalog.CreateHeroSlot("P_SNIPER", "Sniper", TeamSide.Player, TeamSide.Player, 1, 1));
            }

            // If Act 3B unlocked Goblin King Ally and fewer than 4 heroes deployed, deploy Vua Krag'thar as 4th ally automatically if not already placed!
            PlayerSaveDataDto save = JsonSaveService.Load();
            if (save.UnlockedGoblinKingAlly &&
                (BattleSessionData.CurrentStageId == "STAGE_5B" || BattleSessionData.CurrentStageId == "STAGE_6B") &&
                cfg.Units.Count < 4)
            {
                bool alreadyHasKing = cfg.Units.Exists(u => u.TemplateId == "GoblinKingAlly");
                if (!alreadyHasKing)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        if (!cfg.Units.Exists(u => u.BoardSide == TeamSide.Player && u.Row == 0 && u.Col == c))
                        {
                            cfg.Units.Add(StoryCatalog.CreateHeroSlot("P_GOBLINKING_ALLY", "GoblinKingAlly", TeamSide.Player, TeamSide.Player, 0, c));
                            break;
                        }
                    }
                }
            }
        }

        private void AddPlayerTacticalCards(BattleStartConfigDto cfg, bool hasSession)
        {
            List<CardData> src = hasSession && BattleSessionData.SelectedTacticalCards != null && BattleSessionData.SelectedTacticalCards.Count > 0
                ? BattleSessionData.SelectedTacticalCards
                : FallbackTacticalCards;

            if (src != null)
            {
                for (int i = 0; i < src.Count && cfg.PlayerTacticalCardIds.Count < 4; i++)
                {
                    if (src[i] != null && !string.IsNullOrEmpty(src[i].CardID))
                    {
                        cfg.PlayerTacticalCardIds.Add(src[i].CardID);
                    }
                }
            }
            if (cfg.PlayerTacticalCardIds.Count == 0)
            {
                cfg.PlayerTacticalCardIds.Add("CARD_TACTICAL_SHIELD");
                cfg.PlayerTacticalCardIds.Add("CARD_TACTICAL_ATTACK_UP");
                cfg.PlayerTacticalCardIds.Add("CARD_TACTICAL_CLEANSE");
                cfg.PlayerTacticalCardIds.Add("CARD_TACTICAL_HEAL");
            }
        }

        private void HandleMatchStateUpdated(BattleSnapshotDto snap, List<CombatEventDto> events)
        {
            string castCardId = lastSubmittedCardId;
            lastSubmittedCardId = string.Empty;

            BattleSnapshotDto resolvedSnap = snap ?? (Engine != null ? Engine.ExportSnapshot() : null);

            if (isPlayingEventSequence)
            {
                // Xếp hàng tuần tự nếu chuỗi hoạt ảnh đòn trước chưa chạy xong (chống ẩn tướng sớm / cắt hoạt ảnh khi đối thủ bấm EndTurn liền tay)
                pendingMatchUpdates.Enqueue(new PendingMatchStateUpdate
                {
                    Snapshot = resolvedSnap,
                    Events = events != null ? new List<CombatEventDto>(events) : new List<CombatEventDto>(),
                    CastCardId = castCardId
                });
                return;
            }

            ProcessMatchStateUpdate(resolvedSnap, events, castCardId);
        }

        private void ProcessMatchStateUpdate(BattleSnapshotDto resolvedSnap, List<CombatEventDto> events, string castCardId)
        {
            if (events != null && events.Count > 0 && HasEnemyTurnSequence(events))
            {
                StopEventPlaybackSafely(clearQueue: false);
                // Giữ lại vùng đỏ của lượt trước để hiển thị đúng vụ nổ / phá chiêu trong chuỗi Coroutine
                currentSnapshot = resolvedSnap;
                isPlayingEventSequence = true;
                selectedHeroUnitId = string.Empty;
                ResetPendingInteractionOnly();
                RefreshHeaderHUD();
                SyncHeroCardsTrayToSelection();
                RefreshCardSlots(HeroCardSlots);
                RefreshCardSlots(TacticalCardSlots);
                eventPlaybackCoroutine = StartCoroutine(PlayTurnEventsSequenceCoroutine(new List<CombatEventDto>(events)));
                return;
            }

            currentSnapshot = resolvedSnap;
            SyncDisplayedTelegraphsFromSnapshot(currentSnapshot);
            PlayGroupedEventsImmediate(events, castCardId);

            if (Engine != null && Engine.IsBattleEnded && !isBattleEnding)
            {
                bool localWon = Engine.HasWinner && Engine.WinnerSide == LocalSide;
                HandleBattleEnded(localWon);
            }
            RefreshAllUI();
        }

        private void SyncDisplayedTelegraphsFromSnapshot(BattleSnapshotDto snap)
        {
            displayedTelegraphs.Clear();
            if (snap == null || snap.Rules == null || !snap.Rules.EnableInteractiveBoard || snap.Telegraphs == null) return;
            for (int i = 0; i < snap.Telegraphs.Count; i++)
            {
                if (snap.Telegraphs[i] != null)
                {
                    displayedTelegraphs.Add(snap.Telegraphs[i].Clone());
                }
            }
        }

        private void RemoveDisplayedTelegraphsForCaster(string casterUnitId)
        {
            if (string.IsNullOrEmpty(casterUnitId)) return;
            for (int i = displayedTelegraphs.Count - 1; i >= 0; i--)
            {
                if (displayedTelegraphs[i] == null || displayedTelegraphs[i].CasterUnitId == casterUnitId)
                {
                    displayedTelegraphs.RemoveAt(i);
                }
            }
        }

        private List<RectTransform> CollectDetonationCellRects(CombatEventDto ev)
        {
            List<RectTransform> rects = new List<RectTransform>();
            for (int i = 0; i < displayedTelegraphs.Count; i++)
            {
                TelegraphZoneDto zone = displayedTelegraphs[i];
                if (zone == null) continue;
                if (!string.IsNullOrEmpty(ev.SourceUnitId) && zone.CasterUnitId != ev.SourceUnitId) continue;
                if (zone.TargetCells != null)
                {
                    for (int c = 0; c < zone.TargetCells.Count; c++)
                    {
                        GridCoordDto coord = zone.TargetCells[c];
                        if (coord == null) continue;
                        CombatCellSlot slot = FindCellForDomainCoord(zone.TargetBoardSide, coord.Row, coord.Col);
                        RectTransform rt = GetCellCenterRect(slot);
                        if (rt != null && !rects.Contains(rt))
                        {
                            rects.Add(rt);
                        }
                    }
                }
            }

            if (rects.Count == 0)
            {
                CombatCellSlot fallbackSlot = FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col);
                RectTransform fallbackRt = GetCellCenterRect(fallbackSlot);
                if (fallbackRt != null) rects.Add(fallbackRt);
            }
            return rects;
        }

        private bool HasEnemyTurnSequence(List<CombatEventDto> events)
        {
            if (events == null || events.Count == 0) return false;
            bool isPvp = Engine != null && Engine.IsPvpMode;
            for (int i = 0; i < events.Count; i++)
            {
                CombatEventDto ev = events[i];
                if (!isPvp && ev.Kind == CombatEventKind.TurnChanged) return true;
                if (!string.IsNullOrEmpty(ev.SourceUnitId) && IsOpponentUnitId(ev.SourceUnitId) && IsDamageEvent(ev.Kind))
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsOpponentUnitId(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return false;
            if (Engine != null)
            {
                UnitState u = Engine.Grid.FindUnitById(unitId);
                if (u != null) return u.OwnerSide != LocalSide;
            }
            if (LocalSide == TeamSide.Enemy)
            {
                return unitId.StartsWith("P_", StringComparison.OrdinalIgnoreCase);
            }
            return unitId.StartsWith("E_", StringComparison.OrdinalIgnoreCase)
                || unitId.StartsWith("SUMMON_", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsDamageEvent(CombatEventKind kind)
        {
            return kind == CombatEventKind.DamageHP
                || kind == CombatEventKind.DamageShield
                || kind == CombatEventKind.TrueDamage;
        }

        private static bool IsActorGroupableEvent(CombatEventKind kind)
        {
            return IsDamageEvent(kind)
                || kind == CombatEventKind.StatusApplied
                || kind == CombatEventKind.StatusText
                || kind == CombatEventKind.Heal
                || kind == CombatEventKind.ShieldGain
                || kind == CombatEventKind.Miss
                || kind == CombatEventKind.Banter
                || kind == CombatEventKind.TerrainChanged
                || kind == CombatEventKind.CollisionDamage
                || kind == CombatEventKind.TelegraphPlaced
                || kind == CombatEventKind.TelegraphTriggered
                || kind == CombatEventKind.TelegraphInterrupted
                || kind == CombatEventKind.ElementalReaction
                || kind == CombatEventKind.RelicTriggered;
        }

        private IEnumerator PlayTurnEventsSequenceCoroutine(List<CombatEventDto> events)
        {
            int idx = 0;
            while (idx < events.Count)
            {
                CombatEventDto ev = events[idx];

                // Group consecutive combat events by the same opponent actor so each enemy acts sequentially with pacing
                if (!string.IsNullOrEmpty(ev.SourceUnitId) && IsOpponentUnitId(ev.SourceUnitId) && IsActorGroupableEvent(ev.Kind))
                {
                    string actorId = ev.SourceUnitId;
                    List<CombatEventDto> group = new List<CombatEventDto>();
                    bool hasAttackDamage = false;
                    bool hasTelegraphDetonation = false;

                    while (idx < events.Count)
                    {
                        CombatEventDto cur = events[idx];
                        if (cur.SourceUnitId == actorId && IsActorGroupableEvent(cur.Kind))
                        {
                            group.Add(cur);
                            if (IsDamageEvent(cur.Kind)) hasAttackDamage = true;
                            if (cur.Kind == CombatEventKind.TelegraphTriggered) hasTelegraphDetonation = true;
                            idx++;
                        }
                        else if (cur.Kind == CombatEventKind.UnitDied && group.Count > 0)
                        {
                            // Keep death log closely attached to the lethal blow
                            group.Add(cur);
                            idx++;
                        }
                        else
                        {
                            break;
                        }
                    }

                    // Step 1: Brief telegraph highlight on the acting enemy / Boss
                    activeActingEnemyUnitId = actorId;
                    RefreshGridHighlightsOnly();
                    yield return new WaitForSeconds(EnemyTelegraphSeconds);

                    // Step 2: Single grouped VFX for all hit cells of this attack (bỏ qua lao chém thường nếu đây là vụ nổ Vùng Đỏ Tụ Lực)
                    if (hasAttackDamage && !hasTelegraphDetonation)
                    {
                        List<CombatCellSlot> hitCells = CollectUniqueHitCells(group);
                        PlayAttackVfxForGroup(actorId, hitCells, string.Empty);
                    }

                    // Step 3: Trigger hit-flash, color-coded floating text, audio, specialized VFX and logs for the group
                    for (int g = 0; g < group.Count; g++)
                    {
                        ApplySingleEventFeedback(group[g], playHitReactionForDamage: true);
                    }

                    // Step 4: Rest beat so player clearly reads slash/detonation/popup before next enemy acts
                    activeActingEnemyUnitId = string.Empty;
                    RefreshGridHighlightsOnly();
                    yield return new WaitForSeconds(hasTelegraphDetonation ? 0.34f : EnemyActionRestSeconds);
                    continue;
                }

                // Non-enemy-attack events (logs, Boss Phase 2, fire environment, turn changes, player start ticks)
                ApplySingleEventFeedback(ev, playHitReactionForDamage: true);
                if (ev.Kind == CombatEventKind.BossPhase2 || ev.Kind == CombatEventKind.BossArmorBroken)
                {
                    RefreshAllUI();
                    yield return new WaitForSeconds(0.32f);
                }
                else if (ev.Kind == CombatEventKind.TelegraphTriggered)
                {
                    yield return new WaitForSeconds(0.30f);
                }
                else if (ev.Kind == CombatEventKind.StatusText && !string.IsNullOrEmpty(ev.Text) && ev.Text.IndexOf("THIÊU ĐỐT", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    yield return new WaitForSeconds(0.24f);
                }
                idx++;
            }

            activeActingEnemyUnitId = string.Empty;
            isPlayingEventSequence = false;
            eventPlaybackCoroutine = null;
            SyncDisplayedTelegraphsFromSnapshot(currentSnapshot);

            RefreshAllUI();

            if (!isBattleEnding && pendingMatchUpdates.Count > 0)
            {
                PendingMatchStateUpdate next = pendingMatchUpdates.Dequeue();
                ProcessMatchStateUpdate(next.Snapshot, next.Events, next.CastCardId);
                yield break;
            }

            if (Engine != null && Engine.IsBattleEnded && !isBattleEnding)
            {
                bool localWon = Engine.HasWinner && Engine.WinnerSide == LocalSide;
                HandleBattleEnded(localWon);
            }
        }

        private void PlayGroupedEventsImmediate(List<CombatEventDto> events, string castCardId)
        {
            if (events == null || events.Count == 0) return;

            // Group damage hits by attacker so multi-target cards (Mage Meteor, Sniper Pierce, Blast) launch ONE combined VFX
            Dictionary<string, List<CombatCellSlot>> hitsByAttacker = new Dictionary<string, List<CombatCellSlot>>(StringComparer.OrdinalIgnoreCase);
            List<string> attackerOrder = new List<string>();

            for (int i = 0; i < events.Count; i++)
            {
                CombatEventDto ev = events[i];
                if (IsDamageEvent(ev.Kind) && !string.IsNullOrEmpty(ev.SourceUnitId))
                {
                    CombatCellSlot targetCell = FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col);
                    if (targetCell == null) continue;
                    if (!hitsByAttacker.TryGetValue(ev.SourceUnitId, out List<CombatCellSlot> list))
                    {
                        list = new List<CombatCellSlot>();
                        hitsByAttacker[ev.SourceUnitId] = list;
                        attackerOrder.Add(ev.SourceUnitId);
                    }
                    if (!list.Contains(targetCell)) list.Add(targetCell);
                }
            }

            for (int i = 0; i < attackerOrder.Count; i++)
            {
                string atkId = attackerOrder[i];
                PlayAttackVfxForGroup(atkId, hitsByAttacker[atkId], castCardId);
            }

            for (int i = 0; i < events.Count; i++)
            {
                ApplySingleEventFeedback(events[i], playHitReactionForDamage: true);
            }
        }

        private List<CombatCellSlot> CollectUniqueHitCells(List<CombatEventDto> group)
        {
            List<CombatCellSlot> cells = new List<CombatCellSlot>();
            for (int i = 0; i < group.Count; i++)
            {
                if (!IsDamageEvent(group[i].Kind)) continue;
                CombatCellSlot cell = FindCellForDomainCoord(group[i].BoardSide, group[i].Row, group[i].Col);
                if (cell != null && !cells.Contains(cell))
                {
                    cells.Add(cell);
                }
            }
            return cells;
        }

        private void PlayAttackVfxForGroup(string sourceUnitId, List<CombatCellSlot> hitCells, string castCardId)
        {
            if (vfxController == null || string.IsNullOrEmpty(sourceUnitId) || hitCells == null || hitCells.Count == 0) return;

            CombatCellSlot sourceCell = FindCellForUnitId(sourceUnitId);
            UnitState srcUnit = Engine != null ? Engine.Grid.FindUnitById(sourceUnitId) : null;
            if (sourceCell == null || srcUnit == null) return;

            CombatCellSlot primaryCell = hitCells[0];
            List<CombatCellSlot> secondaryCells = hitCells.Count > 1 ? hitCells.GetRange(1, hitCells.Count - 1) : null;

            bool isMageUlt = string.Equals(castCardId, "CARD_MAGE_ULT", StringComparison.OrdinalIgnoreCase)
                || (srcUnit.TemplateId == "Mage" && hitCells.Count > 1);

            if (isMageUlt)
            {
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.FireImpact);
                vfxController.PlayMageMeteor(srcUnit.UnitId, sourceCell, hitCells, new Color(1.0f, 0.42f, 0.12f, 1f));
                return;
            }

            if (srcUnit.TemplateId == "Sniper" ||
                string.Equals(castCardId, "CARD_ASSASSIN_SKILL", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(castCardId, "CARD_SHADOW_SCOUT_SKILL", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(castCardId, "CARD_SHADOW_ECLIPSE_SKILL", StringComparison.OrdinalIgnoreCase))
            {
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Arrow);
                Color arrowCol = (string.Equals(castCardId, "CARD_ASSASSIN_SKILL", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(castCardId, "CARD_SHADOW_SCOUT_SKILL", StringComparison.OrdinalIgnoreCase))
                    ? new Color(0.32f, 0.94f, 0.48f, 1f)
                    : (string.Equals(castCardId, "CARD_SHADOW_ECLIPSE_SKILL", StringComparison.OrdinalIgnoreCase)
                        ? new Color(0.86f, 0.34f, 0.62f, 1f)
                        : new Color(0.35f, 1.0f, 0.68f, 1f));
                vfxController.PlayRangedProjectile(srcUnit.UnitId, sourceCell, primaryCell, arrowCol, useEnergyArrow: true, extraTargetCells: secondaryCells);
                return;
            }

            if (srcUnit.TemplateId == "Mage" ||
                srcUnit.TemplateId == "ENEMY_GOBLIN_SHAMAN" ||
                srcUnit.TemplateId == "BOSS_HUNGRY_SUN" ||
                srcUnit.TemplateId == "ShadowAshShaman" ||
                srcUnit.TemplateId == "ShadowEclipseLord")
            {
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.FireImpact);
                Color orbCol = (string.Equals(castCardId, "CARD_MAGE_SKILL", StringComparison.OrdinalIgnoreCase) ||
                                srcUnit.TemplateId == "ShadowAshShaman")
                    ? new Color(0.76f, 0.36f, 1.0f, 1f)
                    : (srcUnit.TemplateId == "ShadowEclipseLord"
                        ? new Color(0.92f, 0.28f, 0.42f, 1f)
                        : new Color(1.0f, 0.48f, 0.16f, 1f));
                vfxController.PlayRangedProjectile(srcUnit.UnitId, sourceCell, primaryCell, orbCol, useEnergyArrow: false, extraTargetCells: secondaryCells);
                return;
            }

            bool doubleSlash = srcUnit.IsBoss ||
                string.Equals(castCardId, "CARD_ASSASSIN_ULT", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(castCardId, "CARD_SHADOW_SCOUT_ULT", StringComparison.OrdinalIgnoreCase);
            bool heavySlam = srcUnit.TemplateId == "MagmaGolem" ||
                srcUnit.IsBoss ||
                srcUnit.TemplateId == "GoblinKingAlly" ||
                srcUnit.TemplateId == "ShadowKragthar" ||
                srcUnit.TemplateId == "ShadowAshGuard";
            Color slashColor = srcUnit.OwnerSide == LocalSide
                ? (srcUnit.TemplateId == "Assassin"
                    ? new Color(0.80f, 0.28f, 1.0f, 1f)
                    : (srcUnit.TemplateId == "MagmaGolem" ? new Color(1.0f, 0.44f, 0.14f, 1f) : new Color(1.0f, 0.85f, 0.25f, 1f)))
                : (srcUnit.IsBoss ? new Color(1.0f, 0.38f, 0.16f, 1f) : ColorHighlightAttack);

            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Slash);
            vfxController.PlayMeleeAttack(srcUnit.UnitId, sourceCell, primaryCell, slashColor, doubleSlash, heavySlam, secondaryCells);
        }

        private void ApplySingleEventFeedback(CombatEventDto ev, bool playHitReactionForDamage)
        {
            if (ev == null) return;
            switch (ev.Kind)
            {
                case CombatEventKind.Log:
                    AppendCombatLog(ev.Text);
                    break;

                case CombatEventKind.Banter:
                    AppendCombatLog(ev.Text);
                    SetBannerText(ev.Text);
                    break;

                case CombatEventKind.DamageHP:
                    ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, ev.Text, FloatingTextManager.TextColorType.DamageHP);
                    if (playHitReactionForDamage) TriggerHitFlashAt(ev.BoardSide, ev.Row, ev.Col, ColorHitFlashDamage);
                    break;

                case CombatEventKind.TrueDamage:
                    ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, ev.Text, FloatingTextManager.TextColorType.TrueDamage);
                    if (playHitReactionForDamage) TriggerHitFlashAt(ev.BoardSide, ev.Row, ev.Col, new Color(1.0f, 0.45f, 0.20f, 1f));
                    break;

                case CombatEventKind.DamageShield:
                    ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, ev.Text, FloatingTextManager.TextColorType.DamageShield);
                    if (playHitReactionForDamage) TriggerHitFlashAt(ev.BoardSide, ev.Row, ev.Col, ColorHitFlashShield);
                    break;

                case CombatEventKind.Heal:
                    ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Heal);
                    ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, ev.Text, FloatingTextManager.TextColorType.HealHP);
                    vfxController?.PlaySupportAura(FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col), ColorHighlightAlly);
                    break;

                case CombatEventKind.ShieldGain:
                    ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Shield);
                    ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, ev.Text, FloatingTextManager.TextColorType.DamageShield);
                    vfxController?.PlaySupportAura(FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col), ColorHitFlashShield);
                    break;

                case CombatEventKind.StatusText:
                case CombatEventKind.Miss:
                    {
                        string displayStatus = ev.Text;
                        FloatingTextManager.TextColorType statusColor = FloatingTextManager.TextColorType.StatusInfo;
                        if (!string.IsNullOrEmpty(ev.Text) && ev.Text.IndexOf("NE DON THANH CONG", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            displayStatus = "NÉ ĐÒN THÀNH CÔNG!";
                            statusColor = FloatingTextManager.TextColorType.HealHP;
                            AppendCombatLog("Đội hình NÉ ĐÒN THÀNH CÔNG khỏi vùng đỏ tụ lực!");
                            SetBannerText("NÉ ĐÒN THÀNH CÔNG! Toàn đội tránh khỏi Chùy Hủy Diệt!");
                        }
                        else if (!string.IsNullOrEmpty(ev.Text) && ev.Text.IndexOf("DUNG NHAM", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            statusColor = FloatingTextManager.TextColorType.TrueDamage;
                        }
                        ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, displayStatus, statusColor);
                    }
                    break;

                case CombatEventKind.UnitInvaded:
                    ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Invade);
                    AppendCombatLog(ev.Text);
                    SetBannerText(ev.Text);
                    vfxController?.PlaySupportAura(FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col), ColorHighlightInvade);
                    atmosphereController?.PlayScreenShake(6f, 0.16f);
                    break;

                case CombatEventKind.UnitMoved:
                case CombatEventKind.UnitRetreated:
                    ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.CardSelect);
                    AppendCombatLog(ev.Text);
                    break;

                case CombatEventKind.BossPhase2:
                case CombatEventKind.BossArmorBroken:
                    ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.FireImpact);
                    AppendCombatLog(ev.Text);
                    SetBannerText(ev.Text);
                    atmosphereController?.PlayScreenShake(14f, 0.30f);
                    atmosphereController?.PlayImpactFlash(ev.Kind == CombatEventKind.BossPhase2 ? new Color(1f, 0.32f, 0.14f) : new Color(1f, 0.85f, 0.25f), 0.42f, 0.28f);
                    break;

                case CombatEventKind.UnitDied:
                    AppendCombatLog(ev.Text);
                    vfxController?.CleanupActiveAttackForUnit(ev.TargetUnitId);
                    break;

                case CombatEventKind.TurnChanged:
                    AppendCombatLog(ev.Text);
                    break;

                case CombatEventKind.CollisionDamage:
                    {
                        CombatCellSlot hitCell = FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col);
                        RectTransform cellRt = GetCellCenterRect(hitCell);
                        if (cellRt != null) vfxController?.PlayCollisionImpactVfx(cellRt);

                        bool isWall = !string.IsNullOrEmpty(ev.Text) && ev.Text.IndexOf("TUONG", StringComparison.OrdinalIgnoreCase) >= 0;
                        int dmgAmt = ev.Amount > 0 ? ev.Amount : 60;
                        string colLabel = isWall ? $"VA CHẠM TƯỜNG -{dmgAmt}" : $"VA CHẠM -{dmgAmt}";
                        ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, colLabel, FloatingTextManager.TextColorType.TrueDamage);
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.FireImpact);
                        AppendCombatLog(colLabel);
                        if (playHitReactionForDamage) TriggerHitFlashAt(ev.BoardSide, ev.Row, ev.Col, new Color(1.0f, 0.50f, 0.16f, 1f));
                    }
                    break;

                case CombatEventKind.ElementalReaction:
                    {
                        bool isPoisonBurn = !string.IsNullOrEmpty(ev.Text) && ev.Text.IndexOf("NO KHI DOC", StringComparison.OrdinalIgnoreCase) >= 0;
                        CombatCellSlot reactCell = FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col);
                        RectTransform reactRt = GetCellCenterRect(reactCell);
                        if (reactRt != null) vfxController?.PlayElementalReactionVfx(reactRt, isPoisonBurn);

                        string reactLabel = isPoisonBurn ? "NỔ KHÍ ĐỘC!" : "ĐÓNG ĐINH! XUYÊN GIÁP";
                        FloatingTextManager.TextColorType reactColor = isPoisonBurn
                            ? FloatingTextManager.TextColorType.TrueDamage
                            : FloatingTextManager.TextColorType.StatusInfo;
                        ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, reactLabel, reactColor);
                        ProceduralAudioManager.EnsureExists().PlaySfx(isPoisonBurn ? GameSfxKind.FireImpact : GameSfxKind.Arrow);
                        AppendCombatLog($"PHẢN ỨNG NGUYÊN TỐ: {reactLabel}");
                        SetBannerText($"PHẢN ỨNG NGUYÊN TỐ: {reactLabel}");
                    }
                    break;

                case CombatEventKind.TelegraphPlaced:
                    {
                        SyncDisplayedTelegraphsFromSnapshot(currentSnapshot);
                        RefreshInteractiveTileOverlays();
                        CombatCellSlot casterCell = FindCellForUnitId(ev.SourceUnitId);
                        if (casterCell != null)
                        {
                            ShowPopupAtCell(casterCell.IsPlayerSide ? LocalSide : OpponentSide, casterCell.Row, casterCell.Column,
                                "GỒNG CHÙY HỦY DIỆT!", FloatingTextManager.TextColorType.StatusInfo);
                        }
                        else
                        {
                            ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, "GỒNG CHÙY HỦY DIỆT!", FloatingTextManager.TextColorType.StatusInfo);
                        }
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Invade);
                        AppendCombatLog("Boss gồng Chùy Hủy Diệt — Di chuyển né vùng đỏ hoặc gây Choáng để phá chiêu!");
                        SetBannerText("CẢNH BÁO: Boss gồng Chùy Hủy Diệt! Né vùng đỏ hoặc làm Choáng Boss!");
                    }
                    break;

                case CombatEventKind.TelegraphTriggered:
                    {
                        List<RectTransform> detonationRects = CollectDetonationCellRects(ev);
                        if (detonationRects.Count > 0)
                        {
                            vfxController?.PlayTelegraphDetonationVfx(detonationRects);
                        }
                        RemoveDisplayedTelegraphsForCaster(ev.SourceUnitId);
                        RefreshInteractiveTileOverlays();
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.FireImpact);
                        AppendCombatLog("Chùy Hủy Diệt KÍCH NỔ trên vùng đỏ!");
                        SetBannerText("CHÙY HỦY DIỆT KÍCH NỔ!");
                    }
                    break;

                case CombatEventKind.TelegraphInterrupted:
                    {
                        RemoveDisplayedTelegraphsForCaster(ev.SourceUnitId);
                        RefreshInteractiveTileOverlays();
                        CombatCellSlot casterCell = FindCellForUnitId(ev.SourceUnitId);
                        if (casterCell != null)
                        {
                            ShowPopupAtCell(casterCell.IsPlayerSide ? LocalSide : OpponentSide, casterCell.Row, casterCell.Column,
                                "PHÁ CHIÊU TỤ LỰC!", FloatingTextManager.TextColorType.StatusInfo);
                        }
                        else
                        {
                            ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, "PHÁ CHIÊU TỤ LỰC!", FloatingTextManager.TextColorType.StatusInfo);
                        }
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Shield);
                        AppendCombatLog("PHÁ CHIÊU TỤ LỰC! Boss bị Choáng nên hủy Chùy Hủy Diệt!");
                        SetBannerText("PHÁ CHIÊU TỤ LỰC! Vùng đỏ tụ lực đã bị hóa giải!");
                    }
                    break;

                case CombatEventKind.TerrainChanged:
                    {
                        RefreshInteractiveTileOverlays();
                        if (ev.Amount > 0 && !string.IsNullOrEmpty(ev.Text))
                        {
                            bool isLava = ev.Text.IndexOf("DUNG NHAM", StringComparison.OrdinalIgnoreCase) >= 0;
                            bool isHoly = ev.Text.IndexOf("THANH QUANG", StringComparison.OrdinalIgnoreCase) >= 0;
                            if (isLava)
                            {
                                ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, "DUNG NHAM", FloatingTextManager.TextColorType.TrueDamage);
                                AppendCombatLog($"Tạo ô Dung Nham ({ev.Amount}L) tại ({ev.Row + 1},{ev.Col + 1}).");
                            }
                            else if (isHoly)
                            {
                                ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, "THÁNH QUANG", FloatingTextManager.TextColorType.StatusInfo);
                                AppendCombatLog($"Tạo ô Thánh Quang ({ev.Amount}L) tại ({ev.Row + 1},{ev.Col + 1}).");
                            }
                        }
                    }
                    break;

                case CombatEventKind.RelicTriggered:
                    {
                        string relicText = !string.IsNullOrEmpty(ev.Text) ? ev.Text : "KÍCH HOẠT DI VẬT!";
                        ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, relicText, FloatingTextManager.TextColorType.StatusInfo);
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.CardSelect);
                        AppendCombatLog($"[DI VẬT] {relicText}");
                    }
                    break;
            }
        }

        private void TriggerHitFlashAt(TeamSide boardSide, int row, int col, Color flashColor)
        {
            CombatCellSlot targetCell = FindCellForDomainCoord(boardSide, row, col);
            if (targetCell != null && vfxController != null)
            {
                vfxController.PlayHitReaction(targetCell, flashColor, c => ColorCellEmpty, ResolveCellPortraitTint);
            }
        }

        private Color ResolveCellPortraitTint(CombatCellSlot cell)
        {
            if (cell == null || Engine == null) return Color.white;
            TeamSide side = cell.IsPlayerSide ? LocalSide : OpponentSide;
            UnitState unit = Engine.Grid.GetUnitAt(side, cell.Row, cell.Column);
            return unit != null ? ResolveTemplateTint(unit) : Color.white;
        }

        private CombatCellSlot FindCellForUnitId(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            if (PlayerCells != null)
            {
                for (int i = 0; i < PlayerCells.Length; i++)
                {
                    if (PlayerCells[i] != null && PlayerCells[i].LastBoundUnitId == unitId) return PlayerCells[i];
                }
            }
            if (EnemyCells != null)
            {
                for (int i = 0; i < EnemyCells.Length; i++)
                {
                    if (EnemyCells[i] != null && EnemyCells[i].LastBoundUnitId == unitId) return EnemyCells[i];
                }
            }
            if (Engine != null)
            {
                UnitState u = Engine.Grid.FindUnitById(unitId);
                if (u != null) return FindCellForDomainCoord(u.BoardSide, u.Row, u.Col);
            }
            return null;
        }

        private void RefreshGridHighlightsOnly()
        {
            RefreshSideHighlightsOnly(PlayerCells, LocalSide);
            RefreshSideHighlightsOnly(EnemyCells, OpponentSide);
        }

        private void RefreshSideHighlightsOnly(CombatCellSlot[] cells, TeamSide boardSide)
        {
            if (cells == null || Engine == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null) continue;
                UnitState unit = Engine.Grid.GetUnitAt(boardSide, cell.Row, cell.Column);
                bool hasLiving = (unit != null && !unit.IsDead) || cell.HasBoundLivingUnit;
                RefreshCellHighlight(cell, boardSide, unit, hasLiving);
            }
        }

        private void HandleCommandRejected(string err)
        {
            if (!string.IsNullOrEmpty(err))
            {
                SetBannerText(err);
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            }
        }

        private void InitializeSlotListeners()
        {
            BindGridSlotArray(PlayerCells, true);
            BindGridSlotArray(EnemyCells, false);

            for (int i = 0; i < HeroCardSlots.Length; i++)
            {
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
                RetryButton.onClick.AddListener(() =>
                {
                    if (BattleSessionData.CurrentGameMode == GameModeKind.Tower && !BattleSessionData.IsTowerRunActive)
                    {
                        BattleSessionData.RestartTowerRunKeepingFormation();
                    }
                    LoadTargetSceneUnpaused(CombatSceneName);
                });
            }
            if (ReturnPrepButton != null)
            {
                ReturnPrepButton.onClick.RemoveAllListeners();
                ReturnPrepButton.onClick.AddListener(() => LoadTargetSceneUnpaused(PrepSceneName));
            }
            if (ReturnLobbyButton != null)
            {
                ReturnLobbyButton.onClick.RemoveAllListeners();
                ReturnLobbyButton.onClick.AddListener(() => BeginExitToLobby(sendForfeitIfActive: false));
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
                PauseReturnLobbyButton.onClick.AddListener(() => BeginExitToLobby(sendForfeitIfActive: true));
            }
            if (PauseMuteButton != null)
            {
                PauseMuteButton.onClick.RemoveAllListeners();
                PauseMuteButton.onClick.AddListener(OnPauseMuteButtonClicked);
            }
        }

        private void BindGridSlotArray(CombatCellSlot[] cells, bool isLeftPlayerGrid)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null) continue;
                cell.IsPlayerSide = isLeftPlayerGrid;
                cell.Row = i / GridBoardState.Cols;
                cell.Column = i % GridBoardState.Cols;
                if (cell.UnitVisualRoot != null && !cell.HasCachedVisualPos)
                {
                    cell.DefaultVisualAnchoredPos = cell.UnitVisualRoot.anchoredPosition;
                    cell.HasCachedVisualPos = true;
                }
                if (cell.FloatingPopupText != null) cell.FloatingPopupText.gameObject.SetActive(false);
                if (cell.CellButton != null)
                {
                    cell.CellButton.onClick.RemoveAllListeners();
                    cell.CellButton.onClick.AddListener(() => OnGridCellClicked(cell));
                    CombatCellDragHandler dragHandler = cell.CellButton.GetComponent<CombatCellDragHandler>();
                    if (dragHandler == null) dragHandler = cell.CellButton.gameObject.AddComponent<CombatCellDragHandler>();
                    dragHandler.OwnerUI = this;
                    dragHandler.Cell = cell;
                }
            }
        }

        private bool IsLocalTurnActive()
        {
            TeamSide activeSide = currentSnapshot != null ? currentSnapshot.ActiveSide : (Engine != null ? Engine.ActiveSide : TeamSide.Player);
            bool awaitingRemote = dispatcher != null && dispatcher.IsAwaitingRemoteResponse;
            return !isPaused && !isBattleEnding && !isExitingToLobby && !isPlayingEventSequence && !awaitingRemote && Engine != null && !Engine.IsBattleEnded && activeSide == LocalSide;
        }

        private void OnCardSlotClicked(CombatCardSlot slot)
        {
            if (!IsLocalTurnActive() || slot == null || string.IsNullOrEmpty(slot.DomainCardId)) return;

            if (currentMode == InteractionMode.SelectingMoveUnit || currentMode == InteractionMode.SelectingMoveDestination)
            {
                ResetPendingInteractionOnly();
            }

            CardDefinition card = GameCatalog.GetCard(slot.DomainCardId);
            if (card == null) return;

            if (currentMode == InteractionMode.SelectingCardTarget && pendingCardSlot == slot)
            {
                if (card.TargetRange == DomainTargetRange.Self ||
                    card.TargetRange == DomainTargetRange.AllAllies ||
                    card.TargetRange == DomainTargetRange.AllEnemies)
                {
                    UnitState caster = Engine.Grid.FindUnitById(slot.DomainOwnerUnitId);
                    List<UnitState> valid = Engine.Grid.GetValidTargetsForCard(caster ?? GetFirstLivingLocalUnit(), card);
                    if (valid.Count > 0)
                    {
                        DispatchPlayCard(slot, valid[0]);
                        return;
                    }
                }
                CancelPendingSelection();
                return;
            }

            if (!IsCardCurrentlyPlayable(slot, out string blockedReason))
            {
                SetBannerText(blockedReason);
                RefreshAllUI();
                return;
            }

            UnitState effectiveCaster = Engine.Grid.FindUnitById(slot.DomainOwnerUnitId) ?? GetFirstLivingLocalUnit();
            List<UnitState> targets = Engine.Grid.GetValidTargetsForCard(effectiveCaster, card);
            validTargetUnitIds.Clear();
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null && !targets[i].IsDead)
                {
                    validTargetUnitIds.Add(targets[i].UnitId);
                }
            }

            if (validTargetUnitIds.Count == 0)
            {
                SetBannerText("Không có mục tiêu hợp lệ trên sân cho thẻ này!");
                return;
            }

            pendingCardSlot = slot;
            currentMode = InteractionMode.SelectingCardTarget;
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.CardSelect);
            string bannerCardName = card.CardName;
            string bannerCardDesc = card.Description;
            BattleRulesConfig activeRules = currentSnapshot != null ? currentSnapshot.Rules : Engine?.Rules;
            if (!slot.IsTactical && activeRules != null && activeRules.EnableStanceAndReactions && effectiveCaster != null)
            {
                var dyn = CardDefinitions.GetDynamicCardDisplay(card.CardId, effectiveCaster, activeRules);
                bannerCardName = string.IsNullOrEmpty(dyn.StanceTag) ? dyn.DisplayName : $"{dyn.DisplayName} {dyn.StanceTag}";
                bannerCardDesc = dyn.DisplayDescription;
            }
            SetBannerText($"[{bannerCardName}] ({card.Cost} AP) — Chọn mục tiêu tô sáng (hoặc bấm lại thẻ AoE). {bannerCardDesc}");
            RefreshAllUI();
        }

        private void OnTacticalMoveButtonClicked()
        {
            if (!IsLocalTurnActive()) return;
            if (currentMode == InteractionMode.SelectingMoveUnit || currentMode == InteractionMode.SelectingMoveDestination)
            {
                CancelPendingSelection();
                return;
            }

            pendingCardSlot = null;
            selectedMoveUnitId = string.Empty;
            validTargetUnitIds.Clear();
            currentMode = InteractionMode.SelectingMoveUnit;
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            SetBannerText("CHẾ ĐỘ DI CHUYỂN / ĐỘT KÍCH: Chọn 1 tướng phe ta để đổi ô hoặc nhảy Đột kích sang sân địch trống!");
            RefreshAllUI();
        }

        private void OnEndTurnButtonClicked()
        {
            if (!IsLocalTurnActive()) return;
            CancelPendingSelection(false);
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            dispatcher.SubmitCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.EndTurn,
                ActorSide = LocalSide
            });
            if (!isPlayingEventSequence && dispatcher != null && dispatcher.IsAwaitingRemoteResponse)
            {
                RefreshHeaderHUD();
                RefreshCardSlots(HeroCardSlots);
                RefreshCardSlots(TacticalCardSlots);
            }
        }

        public bool TryBeginCellDrag(CombatCellSlot sourceCell, out string unitName, out Sprite portraitSprite, out int moveCost)
        {
            unitName = string.Empty;
            portraitSprite = null;
            moveCost = 1;

            if (!IsLocalTurnActive() || sourceCell == null || Engine == null) return false;

            TeamSide sourceBoard = sourceCell.IsPlayerSide ? LocalSide : OpponentSide;
            UnitState cellUnit = Engine.Grid.GetUnitAt(sourceBoard, sourceCell.Row, sourceCell.Column);
            if (cellUnit == null || cellUnit.IsDead || cellUnit.OwnerSide != LocalSide) return false;

            if (cellUnit.Statuses.IsStunned() || Engine.Grid.IsUnitRooted(cellUnit))
            {
                SetBannerText($"{cellUnit.UnitName} đang bị Choáng hoặc Trói chân!");
                return false;
            }

            bool freeByPassive = cellUnit.PassiveId == "PASSIVE_SNIPER_LIGHT_STEP" && !cellUnit.HasUsedFreeMoveThisTurn;
            bool freeByRelic = cellUnit.OwnerSide == LocalSide && !cellUnit.HasUsedFreeMoveThisTurn && Engine.HasRelic(TowerAndRelicCatalog.RelicFreeFootwork);
            moveCost = (freeByPassive || freeByRelic) ? 0 : 1;

            if (Engine.CurrentAP < moveCost)
            {
                SetBannerText($"Không đủ AP để di chuyển (cần {moveCost} AP)!");
                return false;
            }

            pendingCardSlot = null;
            validTargetUnitIds.Clear();
            selectedMoveUnitId = cellUnit.UnitId;
            currentMode = InteractionMode.SelectingMoveDestination;
            unitName = cellUnit.UnitName;
            portraitSprite = sourceCell.PortraitImage != null ? sourceCell.PortraitImage.sprite : null;
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.CardSelect);
            SetBannerText($"Kéo {cellUnit.UnitName} sang ô trống sân nhà hoặc ô Vàng sân địch để di chuyển ({moveCost} AP).");
            RefreshAllUI();
            return true;
        }

        public void CompleteCellDragDrop(CombatCellSlot targetCell)
        {
            if (!IsLocalTurnActive() || targetCell == null || Engine == null || string.IsNullOrEmpty(selectedMoveUnitId))
            {
                CancelCellDragDrop();
                return;
            }

            TeamSide targetBoard = targetCell.IsPlayerSide ? LocalSide : OpponentSide;
            UnitState targetUnit = Engine.Grid.GetUnitAt(targetBoard, targetCell.Row, targetCell.Column);
            if (targetUnit != null && targetUnit.UnitId == selectedMoveUnitId)
            {
                CancelCellDragDrop();
                return;
            }

            string movedUnitId = selectedMoveUnitId;
            dispatcher.SubmitCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = LocalSide,
                CasterUnitId = movedUnitId,
                TargetBoardSide = targetBoard,
                TargetRow = targetCell.Row,
                TargetCol = targetCell.Column
            });

            if (IsLocalTurnActive())
            {
                UnitState movedUnit = Engine.Grid.FindUnitById(movedUnitId);
                if (movedUnit != null && !movedUnit.IsDead && movedUnit.OwnerSide == LocalSide)
                {
                    selectedHeroUnitId = movedUnitId;
                }
            }
            ResetPendingInteractionOnly();
            if (!isPlayingEventSequence) RefreshAllUI();
        }

        public void CancelCellDragDrop()
        {
            if (currentMode == InteractionMode.SelectingMoveDestination)
            {
                CancelPendingSelection(false);
                SetBannerText("Đã hủy di chuyển. Chạm Tướng hoặc kéo thả để thao tác.");
                RefreshAllUI();
            }
        }

        private void OnGridCellClicked(CombatCellSlot cell)
        {
            if (Time.unscaledTime - CombatCellDragHandler.LastDragEndTime < 0.12f) return;
            if (!IsLocalTurnActive() || cell == null || Engine == null) return;

            TeamSide clickedBoard = cell.IsPlayerSide ? LocalSide : OpponentSide;
            UnitState cellUnit = Engine.Grid.GetUnitAt(clickedBoard, cell.Row, cell.Column);

            if (currentMode == InteractionMode.SelectingCardTarget && pendingCardSlot != null)
            {
                if (cellUnit != null && !cellUnit.IsDead && validTargetUnitIds.Contains(cellUnit.UnitId))
                {
                    DispatchPlayCard(pendingCardSlot, cellUnit);
                }
                else
                {
                    CancelPendingSelection(false);
                    SetBannerText("Đã hủy chọn thẻ. Chạm Tướng hoặc thẻ để thao tác.");
                    RefreshAllUI();
                }
                return;
            }

            if (currentMode == InteractionMode.SelectingMoveUnit)
            {
                if (cellUnit == null || cellUnit.OwnerSide != LocalSide)
                {
                    SetBannerText("Hãy chọn 1 Tướng phe ta (bên trái hoặc đang Đột kích) để di chuyển!");
                    return;
                }
                if (cellUnit.Statuses.IsStunned() || Engine.Grid.IsUnitRooted(cellUnit))
                {
                    SetBannerText($"{cellUnit.UnitName} đang bị Choáng hoặc Trói chân!");
                    return;
                }
                bool freeByPassive = cellUnit.PassiveId == "PASSIVE_SNIPER_LIGHT_STEP" && !cellUnit.HasUsedFreeMoveThisTurn;
                bool freeByRelic = cellUnit.OwnerSide == LocalSide && !cellUnit.HasUsedFreeMoveThisTurn && Engine.HasRelic(TowerAndRelicCatalog.RelicFreeFootwork);
                int cost = (freeByPassive || freeByRelic) ? 0 : 1;
                if (Engine.CurrentAP < cost)
                {
                    SetBannerText($"Không đủ AP để di chuyển (cần {cost} AP)!");
                    return;
                }

                selectedMoveUnitId = cellUnit.UnitId;
                currentMode = InteractionMode.SelectingMoveDestination;
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.CardSelect);
                SetBannerText($"Đang di chuyển {cellUnit.UnitName} — Chạm ô trống sân nhà để đổi chỗ hoặc ô Vàng bên sân địch để ĐỘT KÍCH!");
                RefreshAllUI();
                return;
            }

            if (currentMode == InteractionMode.SelectingMoveDestination && !string.IsNullOrEmpty(selectedMoveUnitId))
            {
                if (cellUnit != null && cellUnit.UnitId == selectedMoveUnitId)
                {
                    CancelPendingSelection();
                    return;
                }

                string movedUnitId = selectedMoveUnitId;
                dispatcher.SubmitCommand(new CombatCommandDto
                {
                    CommandType = CombatCommandType.MoveOrInvade,
                    ActorSide = LocalSide,
                    CasterUnitId = movedUnitId,
                    TargetBoardSide = clickedBoard,
                    TargetRow = cell.Row,
                    TargetCol = cell.Column
                });
                if (IsLocalTurnActive())
                {
                    UnitState movedUnit = Engine.Grid.FindUnitById(movedUnitId);
                    if (movedUnit != null && !movedUnit.IsDead && movedUnit.OwnerSide == LocalSide)
                    {
                        selectedHeroUnitId = movedUnitId;
                    }
                }
                ResetPendingInteractionOnly();
                if (!isPlayingEventSequence) RefreshAllUI();
                return;
            }

            // Idle: click local hero (even if invading on enemy grid!) to open 3 cards; click enemy to inspect
            if (cellUnit != null && cellUnit.OwnerSide == LocalSide)
            {
                selectedHeroUnitId = (selectedHeroUnitId == cellUnit.UnitId) ? string.Empty : cellUnit.UnitId;
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
                if (string.IsNullOrEmpty(selectedHeroUnitId))
                {
                    SetBannerText("Đã đóng khay thẻ Tướng.");
                }
                else
                {
                    string invNote = cellUnit.IsInvading ? " [ĐANG ĐỘT KÍCH +25% DMG]" : string.Empty;
                    SetBannerText($"{cellUnit.UnitName}{invNote} — HP {cellUnit.CurrentHP}/{cellUnit.MaxHP} | Khiên {cellUnit.CurrentShield} | ATK {cellUnit.CurrentATK} | DEF {cellUnit.CurrentDEF}");
                }
                RefreshAllUI();
            }
            else if (cellUnit != null)
            {
                SetBannerText($"{cellUnit.UnitName} — HP {cellUnit.CurrentHP}/{cellUnit.MaxHP} | ATK {cellUnit.CurrentATK} | DEF {cellUnit.CurrentDEF}");
            }
        }

        private void DispatchPlayCard(CombatCardSlot slot, UnitState target)
        {
            string casterId = !string.IsNullOrEmpty(slot.DomainOwnerUnitId)
                ? slot.DomainOwnerUnitId
                : (GetFirstLivingLocalUnit()?.UnitId ?? string.Empty);

            lastSubmittedCardId = slot.DomainCardId;
            dispatcher.SubmitCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = LocalSide,
                CasterUnitId = casterId,
                CardId = slot.DomainCardId,
                TargetBoardSide = target.BoardSide,
                TargetRow = target.Row,
                TargetCol = target.Col,
                TargetUnitId = target.UnitId
            });
            ResetPendingInteractionOnly();
            if (!isPlayingEventSequence) RefreshAllUI();
        }

        private void RefreshAllUI()
        {
            if (Engine == null) return;
            SanitizeSelectionState();
            RefreshHeaderHUD();
            SyncHeroCardsTrayToSelection();
            SyncTacticalCardsTray();
            RefreshGridSlots(PlayerCells, LocalSide);
            RefreshGridSlots(EnemyCells, OpponentSide);
            RefreshCardSlots(HeroCardSlots);
            RefreshCardSlots(TacticalCardSlots);
        }

        private void SanitizeSelectionState()
        {
            if (!IsLocalTurnActive())
            {
                selectedHeroUnitId = string.Empty;
                ResetPendingInteractionOnly();
                return;
            }
            if (!string.IsNullOrEmpty(selectedHeroUnitId))
            {
                UnitState u = Engine.Grid.FindUnitById(selectedHeroUnitId);
                if (u == null || u.IsDead || u.OwnerSide != LocalSide)
                {
                    selectedHeroUnitId = string.Empty;
                }
            }
            if (!string.IsNullOrEmpty(selectedMoveUnitId))
            {
                UnitState mu = Engine.Grid.FindUnitById(selectedMoveUnitId);
                if (mu == null || mu.IsDead) ResetPendingInteractionOnly();
            }
        }

        private void RefreshHeaderHUD()
        {
            TeamSide activeSide = currentSnapshot != null ? currentSnapshot.ActiveSide : Engine.ActiveSide;
            bool isPvp = BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp;
            bool awaitingRemote = dispatcher != null && dispatcher.IsAwaitingRemoteResponse;
            bool isMyTurn = activeSide == LocalSide && !Engine.IsBattleEnded && !isPlayingEventSequence && !awaitingRemote && !isExitingToLobby;
            if (TurnPhaseText != null)
            {
                if (Engine.IsBattleEnded && !isPlayingEventSequence) TurnPhaseText.text = $"LƯỢT {Engine.TurnNumber} | TRẬN ĐẤU KẾT THÚC";
                else if (awaitingRemote) TurnPhaseText.text = $"LƯỢT {Engine.TurnNumber} | ĐANG ĐỒNG BỘ...";
                else if (isPlayingEventSequence) TurnPhaseText.text = isPvp ? $"LƯỢT {Engine.TurnNumber} | ĐANG CHỜ ĐỐI THỦ..." : $"LƯỢT {Engine.TurnNumber} | PHE ĐỊCH HÀNH ĐỘNG...";
                else if (isMyTurn) TurnPhaseText.text = isPvp ? $"LƯỢT {Engine.TurnNumber} | LƯỢT CỦA BẠN" : $"LƯỢT {Engine.TurnNumber} | PHE TA HÀNH ĐỘNG";
                else TurnPhaseText.text = isPvp ? $"LƯỢT {Engine.TurnNumber} | ĐANG CHỜ ĐỐI THỦ..." : $"LƯỢT {Engine.TurnNumber} | CHỜ ĐỐI THỦ...";
            }
            if (ApValueText != null)
            {
                float buff = LocalSide == TeamSide.Player ? Engine.PlayerTurnDamageBuff : Engine.EnemyTurnDamageBuff;
                string buffTag = buff > 0f ? $" (+{Mathf.RoundToInt(buff * 100f)}% ATK)" : string.Empty;
                ApValueText.text = (activeSide == LocalSide && !Engine.IsBattleEnded) ? $"AP: {Engine.CurrentAP} / {Engine.MaxAP}{buffTag}" : "AP: ĐỐI THỦ";
            }
            if (EndTurnButton != null) EndTurnButton.interactable = isMyTurn;
            if (EndTurnButtonText != null)
            {
                EndTurnButtonText.text = awaitingRemote
                    ? "ĐANG ĐỒNG BỘ..."
                    : (isMyTurn
                        ? "KẾT THÚC LƯỢT"
                        : (isPvp ? "ĐANG CHỜ ĐỐI THỦ..." : (isPlayingEventSequence ? "PHE ĐỊCH ĐÁNH..." : "CHỜ ĐỐI THỦ...")));
            }
            if (TacticalMoveButton != null) TacticalMoveButton.interactable = isMyTurn;
            if (TacticalMoveButtonText != null)
            {
                TacticalMoveButtonText.text = (currentMode == InteractionMode.SelectingMoveUnit || currentMode == InteractionMode.SelectingMoveDestination)
                    ? "HỦY DI CHUYỂN"
                    : "DI CHUYỂN / ĐỘT KÍCH";
            }
            if (PauseButton != null) PauseButton.interactable = !Engine.IsBattleEnded;
            RefreshTowerRelicStrip();
        }

        private void EnsureTowerRelicStrip()
        {
            if (towerRelicStripRoot != null) return;
            Transform safeRoot = ResolveSafeAreaRoot();
            if (safeRoot == null) return;

            GameObject strip = new GameObject("TowerRelicsStrip", typeof(RectTransform), typeof(Image));
            strip.transform.SetParent(safeRoot, false);
            RectTransform rt = strip.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.365f, 1f);
            rt.anchorMax = new Vector2(0.635f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0f, -142f);
            rt.offsetMax = new Vector2(0f, -110f);

            Image bg = strip.GetComponent<Image>();
            bg.color = new Color(0.14f, 0.10f, 0.22f, 0.88f);
            bg.raycastTarget = false;

            GameObject txtObj = new GameObject("TowerRelicsText", typeof(RectTransform), typeof(Text), typeof(Outline));
            txtObj.transform.SetParent(strip.transform, false);
            RectTransform trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 2f);
            trt.offsetMax = new Vector2(-8f, -2f);

            Text txt = txtObj.GetComponent<Text>();
            txt.font = ResolvePreferredFont();
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(1.0f, 0.88f, 0.42f, 1f);
            AureliaGraphicsUpgrader.ApplyTypographyRange(txt, 13, 15, FontStyle.Bold, true, 1.1f);
            txt.raycastTarget = false;

            strip.SetActive(false);
            towerRelicStripRoot = strip;
            towerRelicStripText = txt;
        }

        private void RefreshTowerRelicStrip()
        {
            if (towerRelicStripRoot == null || towerRelicStripText == null) return;
            bool show = BattleSessionData.CurrentGameMode == GameModeKind.Tower
                && Engine != null
                && Engine.ActiveRelicIds != null
                && Engine.ActiveRelicIds.Count > 0;
            towerRelicStripRoot.SetActive(show);
            if (!show) return;

            List<string> names = new List<string>(Engine.ActiveRelicIds.Count);
            for (int i = 0; i < Engine.ActiveRelicIds.Count; i++)
            {
                RelicDefinitionDto def = TowerAndRelicCatalog.GetRelic(Engine.ActiveRelicIds[i]);
                names.Add(def != null ? def.Name : Engine.ActiveRelicIds[i]);
            }
            towerRelicStripText.text = $"DI VẬT ({names.Count}): {string.Join(" | ", names)}";
        }

        private void SyncHeroCardsTrayToSelection()
        {
            UnitState hero = !string.IsNullOrEmpty(selectedHeroUnitId) ? Engine.Grid.FindUnitById(selectedHeroUnitId) : null;
            if (!IsLocalTurnActive() || hero == null || hero.IsDead)
            {
                for (int i = 0; i < HeroCardSlots.Length; i++) ClearCardSlot(HeroCardSlots[i]);
                if (HeroCardsHintText != null)
                {
                    HeroCardsHintText.gameObject.SetActive(true);
                    TeamSide activeSide = currentSnapshot != null ? currentSnapshot.ActiveSide : Engine.ActiveSide;
                    bool isPvp = BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp;
                    HeroCardsHintText.text = Engine.IsBattleEnded
                        ? "Trận đấu đã kết thúc."
                        : (activeSide == LocalSide
                            ? (isPvp ? "LƯỢT CỦA BẠN — Chạm 1 tướng phe ta để mở 3 thẻ" : "Chạm vào 1 tướng phe ta (hoặc tướng đang Đột kích) để mở 3 thẻ")
                            : (isPvp ? "ĐANG CHỜ ĐỐI THỦ..." : "Đang diễn ra lượt đối thủ..."));
                }
                return;
            }

            if (HeroCardsHintText != null) HeroCardsHintText.gameObject.SetActive(false);
            bool heroGridChanged = false;
            for (int i = 0; i < HeroCardSlots.Length; i++)
            {
                if (i < hero.CardIds.Count)
                {
                    bool wasInactive = HeroCardSlots[i] != null && HeroCardSlots[i].CardButton != null && !HeroCardSlots[i].CardButton.gameObject.activeSelf;
                    BindCardSlot(HeroCardSlots[i], hero.CardIds[i], hero.UnitId, false);
                    if (wasInactive) heroGridChanged = true;
                }
                else
                {
                    ClearCardSlot(HeroCardSlots[i]);
                }
            }
            if (heroGridChanged)
            {
                RebuildCardDockLayoutAndResetBasePos(HeroCardSlots);
            }
        }

        private void SyncTacticalCardsTray()
        {
            List<string> list = LocalSide == TeamSide.Player ? Engine.PlayerTacticalCardIds : Engine.EnemyTacticalCardIds;
            for (int i = 0; i < TacticalCardSlots.Length; i++)
            {
                if (list != null && i < list.Count)
                {
                    BindCardSlot(TacticalCardSlots[i], list[i], string.Empty, true);
                }
                else
                {
                    ClearCardSlot(TacticalCardSlots[i]);
                }
            }
        }

        private void BindCardSlot(CombatCardSlot slot, string cardId, string ownerUnitId, bool isTactical)
        {
            if (slot == null) return;
            slot.DomainCardId = cardId;
            slot.DomainOwnerUnitId = ownerUnitId;
            slot.IsTactical = isTactical;
            slot.Card = AssetLookupBridge.GetCardAsset(cardId);
            if (slot.CardButton != null) slot.CardButton.gameObject.SetActive(true);
        }

        private void ClearCardSlot(CombatCardSlot slot)
        {
            if (slot == null) return;
            ResetCardSlotElevation(slot);
            slot.HasCapturedBasePos = false;
            slot.Card = null;
            slot.DomainCardId = string.Empty;
            slot.DomainOwnerUnitId = string.Empty;
            slot.IsTactical = false;
            if (slot.CardButton != null) slot.CardButton.gameObject.SetActive(false);
        }

        private static void ResetCardSlotElevation(CombatCardSlot slot)
        {
            if (slot == null) return;
            RectTransform cardRt = slot.CardButton != null
                ? slot.CardButton.GetComponent<RectTransform>()
                : (slot.BackgroundImage != null ? slot.BackgroundImage.rectTransform : null);
            if (cardRt != null)
            {
                if (slot.IsVisuallyElevated && slot.HasCapturedBasePos)
                {
                    cardRt.anchoredPosition = slot.BaseAnchoredPos;
                }
                cardRt.localScale = Vector3.one;
            }
            slot.IsVisuallyElevated = false;
        }

        private static void ApplyCardSlotSelectionElevation(CombatCardSlot slot, bool isSelected)
        {
            if (slot == null) return;
            RectTransform cardRt = slot.CardButton != null
                ? slot.CardButton.GetComponent<RectTransform>()
                : (slot.BackgroundImage != null ? slot.BackgroundImage.rectTransform : null);
            if (cardRt == null) return;

            if (isSelected)
            {
                if (!slot.IsVisuallyElevated)
                {
                    slot.BaseAnchoredPos = cardRt.anchoredPosition;
                    slot.HasCapturedBasePos = true;
                    slot.IsVisuallyElevated = true;
                }
                cardRt.anchoredPosition = slot.BaseAnchoredPos + new Vector2(0f, 10f);
                cardRt.localScale = new Vector3(1.03f, 1.03f, 1f);
            }
            else if (slot.IsVisuallyElevated)
            {
                if (slot.HasCapturedBasePos)
                {
                    cardRt.anchoredPosition = slot.BaseAnchoredPos;
                }
                cardRt.localScale = Vector3.one;
                slot.IsVisuallyElevated = false;
            }
            else if (cardRt.localScale != Vector3.one)
            {
                cardRt.localScale = Vector3.one;
            }
        }

        private void RefreshGridSlots(CombatCellSlot[] cells, TeamSide boardSide)
        {
            if (cells == null || Engine == null) return;
            bool locked = isBattleEnding || Engine.IsBattleEnded;

            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null) continue;
                if (cell.CellButton != null) cell.CellButton.interactable = !locked;

                UnitState unit = Engine.Grid.GetUnitAt(boardSide, cell.Row, cell.Column);
                bool hasLiving = unit != null && !unit.IsDead;

                if (cell.LastBoundUnitId != (hasLiving ? unit.UnitId : string.Empty))
                {
                    vfxController?.ResetCellMotionAndFlash(cell, ColorCellEmpty);
                    cell.LastBoundUnitId = hasLiving ? unit.UnitId : string.Empty;
                }
                cell.HasBoundLivingUnit = hasLiving;

                if (cell.UnitVisualRoot != null) cell.UnitVisualRoot.gameObject.SetActive(hasLiving);

                if (cell.PedestalDisc != null && vfxController != null)
                {
                    if (vfxController.PedestalDiscSprite != null) cell.PedestalDisc.sprite = vfxController.PedestalDiscSprite;
                    bool isInvadingSlot = hasLiving && unit.IsInvading;
                    cell.PedestalDisc.color = isInvadingSlot
                        ? ColorPedestalInvading
                        : (boardSide == LocalSide
                            ? (hasLiving ? ColorPedestalPlayerOccupied : ColorPedestalPlayerEmpty)
                            : (hasLiving ? ColorPedestalEnemyOccupied : ColorPedestalEnemyEmpty));
                    cell.PedestalDisc.gameObject.SetActive(true);
                }

                if (cell.GroundShadow != null && vfxController != null)
                {
                    if (vfxController.GroundShadowSprite != null) cell.GroundShadow.sprite = vfxController.GroundShadowSprite;
                    cell.GroundShadow.gameObject.SetActive(hasLiving);
                }

                if (cell.EmptyLabelText != null)
                {
                    cell.EmptyLabelText.gameObject.SetActive(!hasLiving);
                    if (!hasLiving) cell.EmptyLabelText.text = (cell.Row == 0 ? "TT " : "HT ") + (cell.Column + 1);
                }

                if (cell.SelectedHeroBorder != null)
                {
                    if (vfxController != null && vfxController.PedestalRingSprite != null)
                    {
                        Image bi = cell.SelectedHeroBorder.GetComponent<Image>();
                        if (bi != null) bi.sprite = vfxController.PedestalRingSprite;
                    }
                    cell.SelectedHeroBorder.SetActive(hasLiving && unit.UnitId == selectedHeroUnitId);
                }

                RefreshCellHighlight(cell, boardSide, unit, hasLiving);
                RefreshCellInteractiveOverlay(cell, boardSide);
                if (!hasLiving) continue;

                if (cell.PortraitImage != null)
                {
                    cell.PortraitImage.sprite = AssetLookupBridge.ResolveUnitSprite(unit.TemplateId, unit.IsBoss);
                    cell.PortraitImage.preserveAspect = true;
                    if (cell.HitReactionCoroutine == null)
                    {
                        cell.PortraitImage.color = ResolveTemplateTint(unit);
                    }
                    RectTransform rt = cell.StandRectTransform != null ? cell.StandRectTransform : cell.PortraitImage.rectTransform;
                    cell.StandRectTransform = rt;

                    // Cộng bù nhẹ chiều cao hiển thị cho Sniper (ảnh gốc có ~12% khoảng trống đỉnh)
                    if (!vfxController.HasActiveAttackForCell(cell) && cell.HitReactionCoroutine == null)
                    {
                        bool isSniper = string.Equals(unit.TemplateId, "Sniper", StringComparison.OrdinalIgnoreCase);
                        RectTransform prt = cell.PortraitImage.rectTransform;
                        Vector2 targetMin = new Vector2(0.08f, 0.265f);
                        Vector2 targetMax = new Vector2(0.92f, isSniper ? 0.96f : 0.915f);
                        if (prt.anchorMin != targetMin || prt.anchorMax != targetMax)
                        {
                            prt.anchorMin = targetMin;
                            prt.anchorMax = targetMax;
                            prt.offsetMin = Vector2.zero;
                            prt.offsetMax = Vector2.zero;
                        }
                    }

                    if (!cell.HasCachedStandTransform)
                    {
                        cell.BaseStandAnchoredPos = rt.anchoredPosition;
                        cell.HasCachedStandTransform = true;
                        cell.IdleBreathPhase = (cell.Row * 3 + cell.Column) * 1.1f;
                    }
                    float facing = ResolveFacingScaleX(unit);
                    cell.BaseStandScale = new Vector3(facing, 1f, 1f);
                    if (!vfxController.HasActiveAttackForCell(cell) && cell.HitReactionCoroutine == null)
                    {
                        rt.localScale = cell.BaseStandScale;
                    }
                }

                if (cell.NameText != null)
                {
                    string phaseTag = unit.IsBoss ? $" [P{unit.BossPhase}]" : string.Empty;
                    string invTag = unit.IsInvading ? " *" : string.Empty;
                    cell.NameText.text = GetShortName(unit.UnitName) + phaseTag + invTag;
                }

                // Reuse PassiveBadgeText for Cross-Grid Invasion Badge OR Enemy Intent Prediction!
                if (cell.PassiveBadgeText != null)
                {
                    bool showBadge = false;
                    if (unit.IsInvading)
                    {
                        showBadge = true;
                        cell.PassiveBadgeText.color = ColorHighlightInvade;
                        cell.PassiveBadgeText.text = "ĐỘT KÍCH +25%";
                    }
                    else if (unit.OwnerSide != LocalSide && !Engine.IsPvpMode)
                    {
                        EnemyIntentDto intent = FindIntentForUnit(unit.UnitId);
                        if (intent != null)
                        {
                            showBadge = true;
                            cell.PassiveBadgeText.color = intent.IsBlast ? new Color(1f, 0.56f, 0.24f) : new Color(0.98f, 0.86f, 0.42f);
                            cell.PassiveBadgeText.text = intent.SummaryText;
                        }
                    }

                    if (cell.PassiveBadgeBg != null)
                    {
                        cell.PassiveBadgeBg.SetActive(showBadge);
                        cell.PassiveBadgeText.gameObject.SetActive(showBadge);
                    }
                    else
                    {
                        cell.PassiveBadgeText.gameObject.SetActive(showBadge);
                    }
                }

                if (cell.BossPhaseBarRoot != null)
                {
                    cell.BossPhaseBarRoot.SetActive(unit.IsBoss);
                    if (unit.IsBoss)
                    {
                        if (cell.BossPhaseBadgeText != null) cell.BossPhaseBadgeText.text = $"PHASE {unit.BossPhase}/2";
                        if (cell.BossSecondHpBarSlider != null)
                        {
                            cell.BossSecondHpBarSlider.maxValue = 1f;
                            cell.BossSecondHpBarSlider.value = unit.BossPhase == 1 ? 1f : 0f;
                        }
                        if (cell.RoyalAuthorityBadgeText != null)
                        {
                            bool showRoyal = unit.BossPhase >= 2;
                            cell.RoyalAuthorityBadgeText.gameObject.SetActive(showRoyal);
                            if (showRoyal)
                            {
                                cell.RoyalAuthorityBadgeText.text = unit.HasRoyalAuthority ? $"UY QUYỀN ({unit.CurrentDEF} DEF)" : $"PHÁ GIÁP ({unit.CurrentDEF} DEF)";
                            }
                        }
                    }
                }

                if (cell.StatsText != null) cell.StatsText.text = $"ATK {unit.CurrentATK} | DEF {unit.CurrentDEF}";
                if (cell.HpSlider != null) { cell.HpSlider.maxValue = Mathf.Max(1, unit.MaxHP); cell.HpSlider.value = unit.CurrentHP; }
                if (cell.HpText != null) cell.HpText.text = $"{unit.CurrentHP}/{unit.MaxHP}";
                if (cell.ShieldSlider != null)
                {
                    cell.ShieldSlider.gameObject.SetActive(unit.CurrentShield > 0);
                    if (unit.CurrentShield > 0) { cell.ShieldSlider.maxValue = Mathf.Max(100, unit.MaxHP); cell.ShieldSlider.value = unit.CurrentShield; }
                }
                if (cell.ShieldText != null) cell.ShieldText.text = unit.CurrentShield > 0 ? $"Khiên +{unit.CurrentShield}" : string.Empty;

                RefreshCellResourceBar(cell, unit);
                RefreshCellStatusIcons(cell, unit);
            }
        }

        private void RefreshCellHighlight(CombatCellSlot cell, TeamSide boardSide, UnitState unit, bool hasLiving)
        {
            if (cell.HighlightFrame == null) return;
            if (vfxController != null && vfxController.PedestalRingSprite != null) cell.HighlightFrame.sprite = vfxController.PedestalRingSprite;

            bool highlight = false;
            Color hColor = Color.clear;

            string boundId = unit != null ? unit.UnitId : cell.LastBoundUnitId;
            if (!string.IsNullOrEmpty(activeActingEnemyUnitId) && string.Equals(boundId, activeActingEnemyUnitId, StringComparison.OrdinalIgnoreCase))
            {
                highlight = true;
                hColor = ColorHighlightEnemyActing;
            }
            else if (currentMode == InteractionMode.SelectingCardTarget && hasLiving && unit != null && validTargetUnitIds.Contains(unit.UnitId))
            {
                highlight = true;
                hColor = unit.OwnerSide == LocalSide ? ColorHighlightAlly : ColorHighlightAttack;
            }
            else if (currentMode == InteractionMode.SelectingMoveUnit && hasLiving && unit != null && unit.OwnerSide == LocalSide && !unit.Statuses.IsStunned() && !Engine.Grid.IsUnitRooted(unit))
            {
                highlight = true;
                hColor = ColorHighlightMove;
            }
            else if (currentMode == InteractionMode.SelectingMoveDestination && !string.IsNullOrEmpty(selectedMoveUnitId))
            {
                UnitState mover = Engine.Grid.FindUnitById(selectedMoveUnitId);
                if (mover != null && mover.UnitId == (unit != null ? unit.UnitId : string.Empty))
                {
                    highlight = true;
                    hColor = ColorHighlightInvade;
                }
                else if (mover != null && Engine.Grid.CanMoveOrInvade(mover, boardSide, cell.Row, cell.Column, out bool isInvade, out _, out _))
                {
                    highlight = true;
                    hColor = isInvade ? ColorHighlightInvade : ColorHighlightMove;
                }
            }

            cell.HighlightFrame.gameObject.SetActive(highlight);
            if (highlight) cell.HighlightFrame.color = hColor;
        }

        private void RefreshCellResourceBar(CombatCellSlot cell, UnitState unit)
        {
            if (cell.ResourceSlider == null) return;
            if (unit.OwnerSide != LocalSide)
            {
                cell.ResourceSlider.gameObject.SetActive(false);
                return;
            }
            cell.ResourceSlider.gameObject.SetActive(true);
            string ultId = unit.CardIds.Count >= 3 ? unit.CardIds[2] : string.Empty;
            CardDefinition ultDef = GameCatalog.GetCard(ultId);
            int curCd = unit.GetCooldown(ultId);
            float ratio = (ultDef != null && ultDef.Cooldown > 0 && curCd > 0)
                ? Mathf.Clamp01((float)(ultDef.Cooldown - curCd) / ultDef.Cooldown)
                : 1f;
            cell.ResourceSlider.maxValue = 1f;
            cell.ResourceSlider.value = ratio;
            if (cell.ResourceFillImage != null) cell.ResourceFillImage.color = ratio >= 0.999f ? ColorUltReadyFill : ColorUltChargingFill;
            if (cell.ResourceText != null)
            {
                string actedPrefix = unit.HasActedSkillThisTurn ? "ĐÃ ĐÁNH [OK] | " : string.Empty;
                cell.ResourceText.text = actedPrefix + (curCd > 0 ? $"ULT:{curCd}L | +{unit.APContribution}AP" : $"ULT SẴN | +{unit.APContribution}AP");
            }
        }

        private void RefreshCellStatusIcons(CombatCellSlot cell, UnitState unit)
        {
            List<ActiveStatusState> list = unit.Statuses.Items;
            bool useIconUI = cell.StatusIconsContainer != null && StatusIconPrefab != null;
            if (cell.StatusIconsContainer != null) cell.StatusIconsContainer.gameObject.SetActive(useIconUI);
            if (cell.StatusBadgesText != null) cell.StatusBadgesText.gameObject.SetActive(!useIconUI);
            if (!useIconUI) return;

            while (cell.SpawnedStatusIcons.Count < list.Count)
            {
                StatusIconUI spawned = Instantiate(StatusIconPrefab, cell.StatusIconsContainer);
                ApplyStatusIconTypography(spawned);
                cell.SpawnedStatusIcons.Add(spawned);
            }
            for (int i = 0; i < cell.SpawnedStatusIcons.Count; i++)
            {
                StatusIconUI icon = cell.SpawnedStatusIcons[i];
                if (icon == null) continue;
                bool active = i < list.Count && (ActiveStatusState.IsDoT(list[i].Type) ? list[i].Stack > 0 : list[i].Duration > 0);
                icon.gameObject.SetActive(active);
                if (active)
                {
                    ActiveStatusState s = list[i];
                    icon.SetStatus((StatusEffectType)(int)s.Type, Mathf.Max(1, s.Stack), Mathf.Max(1, s.Duration));
                }
            }
        }

        private void RefreshInteractiveTileOverlays()
        {
            RefreshInteractiveTileOverlaysForSide(PlayerCells, LocalSide);
            RefreshInteractiveTileOverlaysForSide(EnemyCells, OpponentSide);
        }

        private void RefreshInteractiveTileOverlaysForSide(CombatCellSlot[] cells, TeamSide boardSide)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != null)
                {
                    RefreshCellInteractiveOverlay(cells[i], boardSide);
                }
            }
        }

        private void RefreshCellInteractiveOverlay(CombatCellSlot cell, TeamSide boardSide)
        {
            if (cell == null) return;
            BattleSnapshotDto snap = currentSnapshot;
            bool interactiveEnabled = snap != null && snap.Rules != null && snap.Rules.EnableInteractiveBoard;

            if (!interactiveEnabled)
            {
                if (cell.TerrainOverlayImage != null) cell.TerrainOverlayImage.gameObject.SetActive(false);
                if (cell.TerrainBadgeBg != null) cell.TerrainBadgeBg.SetActive(false);
                if (cell.TelegraphOverlayImage != null) cell.TelegraphOverlayImage.gameObject.SetActive(false);
                if (cell.TelegraphBadgeBg != null) cell.TelegraphBadgeBg.SetActive(false);
                cell.IsTelegraphActive = false;
                return;
            }

            // 1. Đọc trạng thái Địa hình 2x3 từ currentSnapshot.Tiles (fallback Engine.Grid khi đang phát chuỗi sự kiện)
            TileTerrainKind terrainKind = TileTerrainKind.None;
            int remainingTurns = 0;
            if (snap.Tiles != null)
            {
                for (int t = 0; t < snap.Tiles.Count; t++)
                {
                    TileTerrainDto tile = snap.Tiles[t];
                    if (tile != null && tile.BoardSide == boardSide && tile.Row == cell.Row && tile.Col == cell.Column && tile.Terrain != TileTerrainKind.None && tile.RemainingTurns > 0)
                    {
                        terrainKind = tile.Terrain;
                        remainingTurns = tile.RemainingTurns;
                        break;
                    }
                }
            }

            bool hasTerrain = terrainKind != TileTerrainKind.None && remainingTurns > 0;
            if (cell.TerrainOverlayImage != null)
            {
                cell.TerrainOverlayImage.gameObject.SetActive(hasTerrain);
                if (hasTerrain)
                {
                    cell.TerrainOverlayImage.color = terrainKind == TileTerrainKind.Lava ? ColorTerrainLava : ColorTerrainHoly;
                }
            }
            if (cell.TerrainBadgeBg != null)
            {
                cell.TerrainBadgeBg.SetActive(hasTerrain);
                if (hasTerrain)
                {
                    Image bg = cell.TerrainBadgeBg.GetComponent<Image>();
                    if (bg != null)
                    {
                        bg.color = terrainKind == TileTerrainKind.Lava
                            ? new Color(0.26f, 0.06f, 0.02f, 0.86f)
                            : new Color(0.24f, 0.20f, 0.04f, 0.86f);
                    }
                }
            }
            if (cell.TerrainBadgeText != null && hasTerrain)
            {
                cell.TerrainBadgeText.text = terrainKind == TileTerrainKind.Lava
                    ? $"DUNG NHAM ({remainingTurns}L)"
                    : $"THÁNH QUANG ({remainingTurns}L)";
                cell.TerrainBadgeText.color = terrainKind == TileTerrainKind.Lava
                    ? new Color(1.0f, 0.90f, 0.72f, 1f)
                    : new Color(1.0f, 0.98f, 0.78f, 1f);
            }

            // 2. Đọc vùng đỏ Tụ lực đang hoạt động từ displayedTelegraphs (đồng bộ từ currentSnapshot.Telegraphs)
            bool inTelegraph = false;
            List<TelegraphZoneDto> activeZones = isPlayingEventSequence ? displayedTelegraphs : snap.Telegraphs;
            if (activeZones != null)
            {
                for (int z = 0; z < activeZones.Count && !inTelegraph; z++)
                {
                    TelegraphZoneDto zone = activeZones[z];
                    if (zone == null || zone.TargetBoardSide != boardSide || zone.TargetCells == null) continue;
                    for (int c = 0; c < zone.TargetCells.Count; c++)
                    {
                        GridCoordDto coord = zone.TargetCells[c];
                        if (coord != null && coord.Row == cell.Row && coord.Col == cell.Column)
                        {
                            inTelegraph = true;
                            break;
                        }
                    }
                }
            }

            cell.IsTelegraphActive = inTelegraph;
            if (cell.TelegraphOverlayImage != null)
            {
                cell.TelegraphOverlayImage.gameObject.SetActive(inTelegraph);
                if (inTelegraph)
                {
                    cell.TelegraphOverlayImage.color = ColorTelegraphBase;
                }
            }
            if (cell.TelegraphBadgeBg != null)
            {
                cell.TelegraphBadgeBg.SetActive(inTelegraph);
            }
            if (cell.TelegraphBadgeText != null && inTelegraph)
            {
                cell.TelegraphBadgeText.text = "NGUY HIỂM!";
            }
        }

        private void RefreshCardSlots(CombatCardSlot[] slots)
        {
            if (slots == null) return;
            BattleRulesConfig activeRules = currentSnapshot != null ? currentSnapshot.Rules : Engine?.Rules;

            for (int i = 0; i < slots.Length; i++)
            {
                CombatCardSlot slot = slots[i];
                if (slot == null || string.IsNullOrEmpty(slot.DomainCardId)) continue;
                if (!slot.HasInitializedMinimalLayout) EnsureSingleMinimalCombatCardLayout(slot, slot.IsTactical);
                CardDefinition def = GameCatalog.GetCard(slot.DomainCardId);
                if (def == null) continue;

                bool isSelected = currentMode == InteractionMode.SelectingCardTarget && pendingCardSlot == slot;
                bool playable = IsCardCurrentlyPlayable(slot, out string lockReason);

                UnitState owner = Engine.Grid.FindUnitById(slot.DomainOwnerUnitId);
                string displayName = def.CardName;
                string stanceTag = string.Empty;
                bool hasStanceAccent = false;
                Color stanceAccentColor = ColorCardHeaderDefault;

                if (!slot.IsTactical && owner != null && activeRules != null && activeRules.EnableStanceAndReactions)
                {
                    var dyn = CardDefinitions.GetDynamicCardDisplay(def.CardId, owner, activeRules);
                    if (!string.IsNullOrEmpty(dyn.DisplayName)) displayName = dyn.DisplayName;
                    stanceTag = dyn.StanceTag ?? string.Empty;
                    if (!string.IsNullOrEmpty(stanceTag))
                    {
                        if (stanceTag.IndexOf("ĐỘT KÍCH", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            stanceAccentColor = ColorStanceInvade;
                            hasStanceAccent = true;
                        }
                        else if (stanceTag.IndexOf("HẬU PHƯƠNG", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            stanceAccentColor = ColorStanceBackline;
                            hasStanceAccent = true;
                        }
                        else if (stanceTag.IndexOf("TIỀN TUYẾN", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            stanceAccentColor = ColorStanceFrontline;
                            hasStanceAccent = true;
                        }
                        else if (stanceTag.IndexOf("VA CHẠM", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            stanceAccentColor = ColorStanceInvade;
                            hasStanceAccent = true;
                        }
                    }
                }

                bool isFactionMode = Engine != null && Engine.EnableFactionPassives;
                bool isLocalShadowTactical = slot.IsTactical && isFactionMode && Engine.GetFactionForSide(LocalSide) == PvpFaction.Shadow;
                bool isLocalLightTactical = slot.IsTactical && isFactionMode && Engine.GetFactionForSide(LocalSide) == PvpFaction.Light;
                Color tacticalReadyBg = isLocalShadowTactical
                    ? new Color(0.24f, 0.11f, 0.18f, 0.96f)
                    : (isLocalLightTactical ? new Color(0.22f, 0.19f, 0.12f, 0.96f) : ColorCardReadyTactical);
                Color tacticalFactionAccent = isLocalShadowTactical
                    ? new Color(0.680f, 0.290f, 0.440f, 0.88f)
                    : new Color(0.831f, 0.635f, 0.298f, 0.88f);

                if (slot.CardButton != null) slot.CardButton.interactable = !Engine.IsBattleEnded;
                if (slot.BackgroundImage != null)
                {
                    slot.BackgroundImage.color = isSelected ? ColorCardSelected : (!playable ? ColorCardDisabled : (slot.IsTactical ? tacticalReadyBg : ColorCardReadyHero));
                }
                if (slot.BorderHighlightImage != null)
                {
                    bool showBorder = isSelected || (playable && (hasStanceAccent || (slot.IsTactical && isFactionMode)));
                    slot.BorderHighlightImage.gameObject.SetActive(showBorder);
                    if (showBorder)
                    {
                        slot.BorderHighlightImage.color = isSelected
                            ? AureliaGraphicsUpgrader.ColorTextAccentGold
                            : (slot.IsTactical && isFactionMode
                                ? tacticalFactionAccent
                                : new Color(stanceAccentColor.r, stanceAccentColor.g, stanceAccentColor.b, 0.88f));
                    }
                }
                if (slot.TitleBarOutline != null)
                {
                    slot.TitleBarOutline.effectColor = isSelected
                        ? new Color(0.949f, 0.816f, 0.478f, 0.90f)
                        : (slot.IsTactical && isFactionMode
                            ? tacticalFactionAccent
                            : (hasStanceAccent
                                ? new Color(stanceAccentColor.r, stanceAccentColor.g, stanceAccentColor.b, 0.82f)
                                : new Color(0.290f, 0.384f, 0.522f, 0.55f)));
                }
                ApplyCardSlotSelectionElevation(slot, isSelected);

                if (slot.CostText != null)
                {
                    slot.CostText.text = $"{def.Cost} AP";
                    slot.CostText.color = Engine.CurrentAP >= def.Cost
                        ? AureliaGraphicsUpgrader.ColorTextAccentGold
                        : AureliaGraphicsUpgrader.ColorTextWarningRed;
                }

                int curCd = slot.IsTactical ? Engine.GetTacticalCooldown(LocalSide, def.CardId) : (owner != null ? owner.GetCooldown(def.CardId) : 0);
                if (slot.CdBadgeObject != null)
                {
                    slot.CdBadgeObject.SetActive(curCd > 0);
                }
                if (slot.CooldownText != null)
                {
                    slot.CooldownText.text = curCd > 0 ? $"HỒI {curCd}L" : string.Empty;
                }
                if (slot.TitleText != null)
                {
                    slot.TitleText.text = displayName;
                    slot.TitleText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
                }
                if (slot.ArtworkImage != null)
                {
                    Sprite art = (slot.Card != null && slot.Card.CardArtwork != null)
                        ? slot.Card.CardArtwork
                        : AssetLookupBridge.ResolveCardArtwork(def.CardId);
                    slot.ArtworkImage.gameObject.SetActive(art != null);
                    if (art != null)
                    {
                        slot.ArtworkImage.sprite = art;
                        slot.ArtworkImage.color = Color.white;
                        slot.ArtworkImage.preserveAspect = true;
                    }
                    else
                    {
                        slot.ArtworkImage.sprite = null;
                    }
                }
                if (slot.OverlayObject != null) slot.OverlayObject.SetActive(!playable);
                if (slot.OverlayText != null) slot.OverlayText.text = playable ? string.Empty : lockReason;
            }
        }

        private bool IsCardCurrentlyPlayable(CombatCardSlot slot, out string reason)
        {
            reason = string.Empty;
            if (dispatcher != null && dispatcher.IsAwaitingRemoteResponse) { reason = "ĐANG ĐỒNG BỘ..."; return false; }
            if (!IsLocalTurnActive()) { reason = "Chưa tới lượt!"; return false; }
            CardDefinition def = GameCatalog.GetCard(slot.DomainCardId);
            if (def == null) { reason = "Lỗi thẻ"; return false; }

            if (!slot.IsTactical)
            {
                UnitState owner = Engine.Grid.FindUnitById(slot.DomainOwnerUnitId);
                if (owner == null || owner.IsDead) { reason = "TỬ TRẬN"; return false; }
                if (owner.Statuses.IsStunned()) { reason = "BỊ CHOÁNG"; return false; }
                if (owner.HasActedSkillThisTurn) { reason = "ĐÃ DÙNG LƯỢT NÀY"; return false; }
                if (owner.Statuses.IsSilenced() && def.CardType != DomainCardType.BasicAttack) { reason = "CÂM LẶNG"; return false; }
                int cd = owner.GetCooldown(def.CardId);
                if (cd > 0) { reason = $"HỒI {cd}L"; return false; }
            }
            else
            {
                int cd = Engine.GetTacticalCooldown(LocalSide, def.CardId);
                if (cd > 0) { reason = $"HỒI {cd}L"; return false; }
            }

            if (Engine.CurrentAP < def.Cost) { reason = $"THIẾU AP ({def.Cost})"; return false; }
            return true;
        }

        private void HandleBattleEnded(bool localWon)
        {
            if (isBattleEnding) return;
            StopEventPlaybackSafely();
            isBattleEnding = true;
            SetPaused(false);
            ResetPendingInteractionOnly();

            ProceduralAudioManager.EnsureExists().PlaySfx(localWon ? GameSfxKind.Victory : GameSfxKind.Defeat);

            int gold = 0, diamonds = 0;
            if (localWon && !rewardGrantedThisBattle)
            {
                rewardGrantedThisBattle = true;
                if (BattleSessionData.CurrentGameMode == GameModeKind.Campaign)
                {
                    StageDefinitionDto st = StoryCatalog.GetStage(BattleSessionData.CurrentStageId);
                    gold = st != null ? st.RewardGold : 250;
                    diamonds = st != null ? st.RewardDiamonds : 15;
                    JsonSaveService.RecordStageCleared(BattleSessionData.CurrentStageId, gold, diamonds, Engine.TurnNumber);
                    PlayerSaveDataDto save = JsonSaveService.Load();
                    save.WheelFreeSpins += 1;
                    JsonSaveService.Save(save);
                }
                else if (BattleSessionData.CurrentGameMode == GameModeKind.Puzzle)
                {
                    gold = 150;
                    diamonds = 20;
                    JsonSaveService.RecordPuzzleSolved(BattleSessionData.CurrentPuzzleId);
                    PlayerCurrencyStore.AddCurrency(gold, diamonds);
                }
                else if (BattleSessionData.CurrentGameMode == GameModeKind.Tower)
                {
                    TowerFloorDefinitionDto floor = TowerAndRelicCatalog.GetTowerFloor(towerFloorAtBattleStart);
                    gold = floor != null ? floor.RewardGold : 200;
                    diamonds = floor != null ? floor.RewardDiamonds : 15;
                    bool completedAll = towerFloorAtBattleStart >= TowerAndRelicCatalog.MaxFloors;
                    JsonSaveService.RecordTowerFloorCleared(towerFloorAtBattleStart, gold, diamonds, completedAll);
                    if (completedAll)
                    {
                        BattleSessionData.ResetTowerRun();
                    }
                }
                else if (BattleSessionData.IsPvpBotMatch)
                {
                    gold = 120;
                    diamonds = 5;
                    PlayerCurrencyStore.AddCurrency(gold, diamonds);
                }
                else if (BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp)
                {
                    PhotonPvpClient.Instance?.NotifyLocalMatchFinished();
                    gold = 200;
                    diamonds = 10;
                    PlayerSaveDataDto save = JsonSaveService.Load();
                    save.PvpWins++;
                    save.PvpMatches++;
                    JsonSaveService.Save(save);
                    PlayerCurrencyStore.AddCurrency(gold, diamonds);
                }
            }
            else if (!localWon && BattleSessionData.CurrentGameMode == GameModeKind.Tower)
            {
                BattleSessionData.ResetTowerRun();
            }
            else if (!localWon && BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp)
            {
                PhotonPvpClient.Instance?.NotifyLocalMatchFinished();
                PlayerSaveDataDto save = JsonSaveService.Load();
                save.PvpMatches++;
                JsonSaveService.Save(save);
            }

            if (delayedResultCoroutine != null) StopCoroutine(delayedResultCoroutine);
            delayedResultCoroutine = StartCoroutine(ShowEndSequenceCoroutine(localWon, gold, diamonds));
        }

        private IEnumerator ShowEndSequenceCoroutine(bool localWon, int gold, int diamonds)
        {
            yield return new WaitForSecondsRealtime(ResultModalDelaySeconds);
            vfxController?.CleanupAllAnimations();

            if (localWon &&
                BattleSessionData.CurrentGameMode == GameModeKind.Tower &&
                BattleSessionData.IsTowerRunActive &&
                towerFloorAtBattleStart < TowerAndRelicCatalog.MaxFloors)
            {
                ShowTowerRelicChoiceModal(towerFloorAtBattleStart, gold, diamonds);
                yield break;
            }

            if (localWon && BattleSessionData.CurrentGameMode == GameModeKind.Campaign)
            {
                StageDefinitionDto st = StoryCatalog.GetStage(BattleSessionData.CurrentStageId);
                if (st != null && st.PostBattleDialogue != null && st.PostBattleDialogue.Count > 0)
                {
                    string endTag = (st.StageId == "STAGE_6A" || st.StageId == "STAGE_6B")
                        ? "Kết cục cốt truyện"
                        : $"Chương {st.ActNumber}/3 • Hậu chiến";
                    ShowDialogueSequence(st.PostBattleDialogue, st.StageTitle, endTag, () =>
                    {
                        if (BattleSessionData.CurrentStageId == "STAGE_4" && JsonSaveService.Load().Act3BranchChoice == Act3BranchKind.None)
                        {
                            ShowAct3BranchChoiceModal(() => ShowStandardResultModal(true, gold, diamonds));
                        }
                        else
                        {
                            ShowStandardResultModal(true, gold, diamonds);
                        }
                    });
                    yield break;
                }
            }

            ShowStandardResultModal(localWon, gold, diamonds);
        }

        private void ShowStandardResultModal(bool localWon, int gold, int diamonds)
        {
            if (ResultModal == null) return;
            ResultModal.SetActive(true);
            ResultModal.transform.SetAsLastSibling();

            bool isPvp = BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp;
            bool isBotPvp = BattleSessionData.IsPvpBotMatch;
            StageDefinitionDto nextStage = ResolveNextCampaignStage();
            if (NextStageButton != null)
            {
                NextStageButton.gameObject.SetActive(localWon && BattleSessionData.CurrentGameMode == GameModeKind.Campaign && nextStage != null);
            }
            if (RetryButton != null)
            {
                RetryButton.gameObject.SetActive(!isPvp);
            }
            if (ReturnPrepButton != null)
            {
                ReturnPrepButton.gameObject.SetActive(!isPvp && !isBotPvp);
            }

            if (ResultTitleText != null)
            {
                if (localWon && BattleSessionData.CurrentGameMode == GameModeKind.Tower)
                {
                    ResultTitleText.text = "CHINH PHỤC ĐỈNH THÁP NHẬT THỰC!";
                }
                else if (isBotPvp)
                {
                    ResultTitleText.text = localWon ? "CHIẾN THẮNG ĐẤU VỚI MÁY!" : "THẤT BẠI TRƯỚC MÁY...";
                }
                else if (isPvp)
                {
                    ResultTitleText.text = localWon ? "CHIẾN THẮNG PvP!" : "THẤT BẠI PvP...";
                }
                else
                {
                    ResultTitleText.text = localWon ? "CHIẾN THẮNG!" : "THẤT BẠI...";
                }
                ResultTitleText.color = localWon ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.38f, 0.38f);
            }

            if (ResultDescText != null)
            {
                if (isBotPvp)
                {
                    string myFac = GameCatalog.GetFactionDisplayName(BattleSessionData.LocalPvpFaction);
                    string botFac = GameCatalog.GetFactionDisplayName(BattleSessionData.OpponentPvpFaction);
                    ResultDescText.text = localWon
                        ? $"Bạn ({myFac}) đã đánh bại Máy ({botFac}) sau {Engine.TurnNumber} lượt!\nPhần thưởng luyện tập: +{gold} Vàng | +{diamonds} Kim Cương.\nBấm Chơi lại để tái đấu hoặc Về Sảnh để quay phe mới!"
                        : $"Đội hình {myFac} của bạn đã gục ngã trước Máy ({botFac}) ở lượt {Engine.TurnNumber}.\nBấm Chơi lại để tái đấu hoặc Về Sảnh để quay vòng quay chọn phe mới!";
                }
                else if (isPvp)
                {
                    string oppName = string.IsNullOrWhiteSpace(BattleSessionData.PvpOpponentName) ? "Đối thủ" : BattleSessionData.PvpOpponentName;
                    string extraNote = !string.IsNullOrEmpty(pvpEndOverrideMessage) ? $"\n{pvpEndOverrideMessage}" : string.Empty;
                    ResultDescText.text = localWon
                        ? $"Bạn đã đánh bại {oppName} sau {Engine.TurnNumber} lượt trên Photon Cloud!{extraNote}\nPhần thưởng PvP: +{gold} Vàng | +{diamonds} Kim Cương.\nThành tích PvP đã được lưu vào hồ sơ."
                        : $"Trận PvP với {oppName} kết thúc ở lượt {Engine.TurnNumber}.{extraNote}\nBấm Về Sảnh để rời phòng và ghép trận mới!";
                }
                else if (BattleSessionData.CurrentGameMode == GameModeKind.Tower)
                {
                    ResultDescText.text = localWon
                        ? $"Chúc mừng! Bạn đã chinh phục trọn vẹn 5 Tầng Leo Tháp sau {Engine.TurnNumber} lượt!\nPhần thưởng Đỉnh Tháp: +{gold} Vàng | +{diamonds} Kim Cương.\nKỷ lục Tầng 5/5 đã được lưu vào hồ sơ!"
                        : $"Hành trình Leo Tháp dừng lại tại Tầng {towerFloorAtBattleStart}/{TowerAndRelicCatalog.MaxFloors} (lượt {Engine.TurnNumber}).\nKỷ lục tầng cao nhất đã được lưu — hãy thử kết hợp Di Vật Phá Luật mới!";
                }
                else
                {
                    string chestLine = string.Empty;
                    if (localWon && BattleSessionData.CurrentGameMode == GameModeKind.Campaign)
                    {
                        string sid = BattleSessionData.CurrentStageId;
                        string chestName = (sid == "STAGE_4" || sid == "STAGE_6A" || sid == "STAGE_6B")
                            ? "Rương Hoàng Kim"
                            : (sid == "STAGE_3" ? "Rương Bạc Sunsworn" : "Rương Đồng Chiến Thuật");
                        chestLine = $"\nKho Đồ: +1 [{chestName}] (về sảnh vào Kho Đồ để mở)!";
                    }
                    ResultDescText.text = localWon
                        ? $"Hoàn tất sau {Engine.TurnNumber} lượt!\nPhần thưởng: +{gold} Vàng | +{diamonds} Kim Cương (+1 Vé Quay).{chestLine}\n{(nextStage != null ? $"Sẵn sàng tiến tới: {nextStage.StageTitle}" : "Bạn đã hoàn thành chặng chiến dịch hiện tại!")}"
                        : $"Đội hình đã gục ngã ở lượt {Engine.TurnNumber}.\nHãy điều chỉnh đội hình hoặc thử chiến thuật Đột kích sân địch!";
                }
            }
        }

        private void ShowTowerRelicChoiceModal(int clearedFloor, int rewardGold, int rewardDiamonds)
        {
            if (towerRelicModalRoot != null)
            {
                Destroy(towerRelicModalRoot);
                towerRelicModalRoot = null;
            }

            Font font = ResolvePreferredFont();
            Transform safeRoot = ResolveSafeAreaRoot();
            List<RelicDefinitionDto> choices = TowerAndRelicCatalog.RollRelicChoices(
                clearedFloor,
                BattleSessionData.ActiveTowerRelicIds,
                BattleSessionData.TowerRunSeed,
                3);

            towerRelicModalRoot = new GameObject("TowerRelicChoiceModal", typeof(RectTransform), typeof(Image));
            towerRelicModalRoot.transform.SetParent(safeRoot, false);
            RectTransform rootRt = towerRelicModalRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            Image dimImg = towerRelicModalRoot.GetComponent<Image>();
            dimImg.color = AureliaGraphicsUpgrader.ColorBackdropModal;
            dimImg.raycastTarget = true;

            GameObject window = new GameObject("RelicWindow", typeof(RectTransform), typeof(Image));
            window.transform.SetParent(towerRelicModalRoot.transform, false);
            RectTransform wrt = window.GetComponent<RectTransform>();
            wrt.anchorMin = new Vector2(0.07f, 0.12f);
            wrt.anchorMax = new Vector2(0.93f, 0.88f);
            wrt.offsetMin = Vector2.zero;
            wrt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(window.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);

            Text titleTxt = CreateSimpleText("Title", window.transform, font, 28, new Color(1.0f, 0.85f, 0.28f), new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.95f));
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.resizeTextForBestFit = true;
            titleTxt.resizeTextMinSize = 18;
            titleTxt.resizeTextMaxSize = 28;
            titleTxt.text = $"VƯỢT TẦNG {clearedFloor}/{TowerAndRelicCatalog.MaxFloors} - CHỌN 1 DI VẬT PHÁ LUẬT";

            Text subTxt = CreateSimpleText("Subtitle", window.transform, font, 17, new Color(0.76f, 0.90f, 1.0f), new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.82f));
            subTxt.alignment = TextAnchor.MiddleCenter;
            subTxt.resizeTextForBestFit = true;
            subTxt.resizeTextMinSize = 12;
            subTxt.resizeTextMaxSize = 17;
            subTxt.text = $"Phần thưởng Tầng {clearedFloor}: +{rewardGold} Vàng | +{rewardDiamonds} Kim Cương — Di Vật được giữ xuyên suốt đến Đỉnh Tháp!";

            GameObject cardsContainer = new GameObject("RelicCardsRow", typeof(RectTransform));
            cardsContainer.transform.SetParent(window.transform, false);
            RectTransform crt = cardsContainer.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.04f, 0.08f);
            crt.anchorMax = new Vector2(0.96f, 0.69f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = cardsContainer.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            int nextFloor = Mathf.Min(TowerAndRelicCatalog.MaxFloors, clearedFloor + 1);
            for (int i = 0; i < choices.Count; i++)
            {
                RelicDefinitionDto relic = choices[i];
                GameObject card = new GameObject($"RelicCard_{relic.Id}", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(cardsContainer.transform, false);
                Image cardImg = card.GetComponent<Image>();
                AureliaGraphicsUpgrader.ApplyBeveledFrame(cardImg, DarkFantasyFrameStyle.HeroCardFrame, true);
                cardImg.color = new Color(0.14f, 0.19f, 0.30f, 0.98f);

                Text tagTxt = CreateSimpleText("CategoryTag", card.transform, font, 14, new Color(1.0f, 0.72f, 0.24f), new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.94f));
                tagTxt.alignment = TextAnchor.MiddleCenter;
                tagTxt.fontStyle = FontStyle.Bold;
                tagTxt.text = relic.CategoryTag;

                Text nameTxt = CreateSimpleText("RelicName", card.transform, font, 21, Color.white, new Vector2(0.06f, 0.64f), new Vector2(0.94f, 0.82f));
                nameTxt.alignment = TextAnchor.MiddleCenter;
                nameTxt.fontStyle = FontStyle.Bold;
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 14;
                nameTxt.resizeTextMaxSize = 21;
                nameTxt.text = relic.Name;

                GameObject descBox = new GameObject("DescBg", typeof(RectTransform), typeof(Image));
                descBox.transform.SetParent(card.transform, false);
                RectTransform dbrt = descBox.GetComponent<RectTransform>();
                dbrt.anchorMin = new Vector2(0.06f, 0.24f);
                dbrt.anchorMax = new Vector2(0.94f, 0.62f);
                dbrt.offsetMin = Vector2.zero;
                dbrt.offsetMax = Vector2.zero;
                descBox.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 0.82f);

                Text descTxt = CreateSimpleText("RelicDesc", descBox.transform, font, 15, new Color(0.90f, 0.94f, 1.0f), new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f));
                descTxt.alignment = TextAnchor.MiddleCenter;
                descTxt.resizeTextForBestFit = true;
                descTxt.resizeTextMinSize = 11;
                descTxt.resizeTextMaxSize = 16;
                descTxt.text = relic.Description;

                Button pickBtn = CreateSimpleButton($"Pick_{relic.Id}", card.transform, font, $"CHỌN & LÊN TẦNG {nextFloor}",
                    new Color(0.76f, 0.50f, 0.14f), new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.20f));
                AureliaGraphicsUpgrader.ApplyButtonTheme(pickBtn, ButtonTone.Primary, true);
                Text btnLbl = pickBtn.GetComponentInChildren<Text>();
                if (btnLbl != null)
                {
                    btnLbl.fontStyle = FontStyle.Bold;
                    btnLbl.resizeTextForBestFit = true;
                    btnLbl.resizeTextMinSize = 11;
                    btnLbl.resizeTextMaxSize = 16;
                }

                string chosenRelicId = relic.Id;
                pickBtn.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);
                    BattleSessionData.AddTowerRelicAndAdvanceToNextFloor(chosenRelicId);
                    LoadTargetSceneUnpaused(CombatSceneName);
                });
            }

            towerRelicModalRoot.SetActive(true);
            towerRelicModalRoot.transform.SetAsLastSibling();
        }

        public void OnNextStageClicked()
        {
            StageDefinitionDto next = ResolveNextCampaignStage();
            if (next != null)
            {
                BattleSessionData.ConfigureCampaignStage(next, FallbackGoblinStats, FallbackGoblinKingStats);
                LoadTargetSceneUnpaused(CombatSceneName);
            }
        }

        private StageDefinitionDto ResolveNextCampaignStage()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            List<StageDefinitionDto> all = StoryCatalog.GetAllStages();
            string curId = BattleSessionData.CurrentStageId;

            // 1. Prefer the direct successor stage whose prerequisite is CurrentStageId (works even on replay!)
            for (int i = 0; i < all.Count; i++)
            {
                StageDefinitionDto s = all[i];
                if (s != null &&
                    string.Equals(s.PrerequisiteStageId, curId, StringComparison.OrdinalIgnoreCase) &&
                    StoryCatalog.IsStageUnlocked(s, save))
                {
                    return s;
                }
            }

            // 2. Otherwise pick the next unlocked stage after CurrentStageId in catalog order
            int curIdx = -1;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && string.Equals(all[i].StageId, curId, StringComparison.OrdinalIgnoreCase))
                {
                    curIdx = i;
                    break;
                }
            }
            for (int i = curIdx + 1; i < all.Count; i++)
            {
                StageDefinitionDto s = all[i];
                if (s != null && StoryCatalog.IsStageUnlocked(s, save))
                {
                    return s;
                }
            }

            return null;
        }

        private Transform ResolveSafeAreaRoot()
        {
            return transform.Find("SafeAreaRoot") ?? transform.Find("SafeAreaContainer") ?? transform;
        }

        private Font ResolvePreferredFont()
        {
            if (StageTitleText != null && StageTitleText.font != null) return StageTitleText.font;
            if (ActionBannerText != null && ActionBannerText.font != null) return ActionBannerText.font;
            if (ResultTitleText != null && ResultTitleText.font != null) return ResultTitleText.font;
            if (TurnPhaseText != null && TurnPhaseText.font != null) return TurnPhaseText.font;
            if (ApValueText != null && ApValueText.font != null) return ApValueText.font;
            Font loaded = Resources.Load<Font>("Fonts/LiberationSans") ?? Resources.Load<Font>("LiberationSans");
            if (loaded != null) return loaded;
            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 20);
        }

        private void InitializeDialogueOverlay()
        {
            if (dialogueOverlay == null)
            {
                dialogueOverlay = gameObject.GetComponent<DungeonDialogueOverlay>() ?? gameObject.AddComponent<DungeonDialogueOverlay>();
            }
            Font preferredFont = StageTitleText != null && StageTitleText.font != null ? StageTitleText.font : null;
            dialogueOverlay.Initialize(preferredFont);
        }

        private void ShowDialogueSequence(List<DialogueLineDto> lines, string stageTitle, string phaseLabel, Action onDone)
        {
            // Bảo đảm hội thoại cốt truyện chỉ xuất hiện trong Phó Bản (Campaign)
            if (BattleSessionData.CurrentGameMode != GameModeKind.Campaign || lines == null || lines.Count == 0)
            {
                onDone?.Invoke();
                return;
            }
            InitializeDialogueOverlay();
            dialogueOverlay.ShowSequence(lines, stageTitle, phaseLabel, onDone);
        }

        private void ShowAct3BranchChoiceModal(Action onChosen)
        {
            if (branchOverlayRoot == null)
            {
                Font font = ResolvePreferredFont();
                Transform safeRoot = ResolveSafeAreaRoot();
                branchOverlayRoot = new GameObject("Act3BranchModal", typeof(RectTransform), typeof(Image));
                branchOverlayRoot.transform.SetParent(safeRoot, false);
                RectTransform rt = branchOverlayRoot.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                branchOverlayRoot.GetComponent<Image>().color = AureliaGraphicsUpgrader.ColorBackdropModal;

                GameObject card = new GameObject("Panel", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(branchOverlayRoot.transform, false);
                RectTransform crt = card.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.12f, 0.20f); crt.anchorMax = new Vector2(0.88f, 0.80f);
                crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
                AureliaGraphicsUpgrader.ApplyBeveledFrame(card.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);

                CreateSimpleText("Title", card.transform, font, 30, AureliaGraphicsUpgrader.ColorTextAccentGold, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.94f))
                    .text = "NGÃ RẼ ĐỊNH MỆNH — CHỌN NHÁNH CHƯƠNG 3";
                CreateSimpleText("Desc", card.transform, font, 21, AureliaGraphicsUpgrader.ColorTextPrimary, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.76f))
                    .text = "Sự thật về Lò Thái Dương đã phơi bày! Bạn sẽ nghe lệnh Tổng Giám Mục Solarius để giữ ánh sáng cho thủ đô, hay liên minh với Vua Krag'thar (mở khóa Vua Goblin vào đội hình!) để lật đổ Giáo Hội?";

                Button btnA = CreateSimpleButton("BranchA", card.transform, font, "NHÁNH 3A: PHỤC TÙNG GIÁO HỘI", new Color(0.56f, 0.18f, 0.21f), new Vector2(0.06f, 0.10f), new Vector2(0.48f, 0.34f));
                AureliaGraphicsUpgrader.ApplyButtonTheme(btnA, ButtonTone.Danger);
                btnA.onClick.AddListener(() =>
                {
                    JsonSaveService.ChooseAct3Branch(Act3BranchKind.SubmitToChurch);
                    branchOverlayRoot.SetActive(false);
                    onChosen?.Invoke();
                });

                Button btnB = CreateSimpleButton("BranchB", card.transform, font, "NHÁNH 3B: LIÊN MINH ASH-KIN (+VUA GOBLIN)", new Color(0.14f, 0.42f, 0.37f), new Vector2(0.52f, 0.10f), new Vector2(0.94f, 0.34f));
                AureliaGraphicsUpgrader.ApplyButtonTheme(btnB, ButtonTone.Positive);
                btnB.onClick.AddListener(() =>
                {
                    JsonSaveService.ChooseAct3Branch(Act3BranchKind.AllyWithAshKin);
                    branchOverlayRoot.SetActive(false);
                    onChosen?.Invoke();
                });
            }
            branchOverlayRoot.SetActive(true);
            branchOverlayRoot.transform.SetAsLastSibling();
        }

        private void EnsurePuzzleHintButtonIfNeeded()
        {
            if (BattleSessionData.CurrentGameMode != GameModeKind.Puzzle || BattleSessionData.ActivePuzzle == null || puzzleHintButton != null) return;
            Font font = ResolvePreferredFont();
            Transform safeRoot = ResolveSafeAreaRoot();
            puzzleHintButton = CreateSimpleButton("PuzzleHintBtn", safeRoot, font, "GỢI Ý (-1 VÉ)", new Color(0.83f, 0.64f, 0.30f), new Vector2(0.38f, 0.84f), new Vector2(0.56f, 0.90f));
            AureliaGraphicsUpgrader.ApplyButtonTheme(puzzleHintButton, ButtonTone.Primary);
            puzzleHintButton.onClick.AddListener(() =>
            {
                PlayerSaveDataDto save = JsonSaveService.Load();
                if (save.HintTokens <= 0)
                {
                    SetBannerText("Hết Vé Gợi Ý! Thắng màn Cờ Thế hoặc quay Vòng Quay để nhận thêm.");
                    return;
                }
                save.HintTokens--;
                JsonSaveService.Save(save);
                SetBannerText($"[GỢI Ý CỜ THẾ (Còn {save.HintTokens} vé)]: {BattleSessionData.ActivePuzzle.ObjectiveHint}");
            });
        }

        private static Text CreateSimpleText(string name, Transform parent, Font font, int size, Color color, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Text t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = TextAnchor.MiddleLeft;
            return t;
        }

        private static Button CreateSimpleButton(string name, Transform parent, Font font, string label, Color bg, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = bg;
            Text txt = CreateSimpleText("Label", go.transform, font, 20, Color.white, Vector2.zero, Vector2.one);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;
            return go.GetComponent<Button>();
        }

        private void ApplyArenaBackdrop()
        {
            if (ArenaBackgroundImage == null)
            {
                Transform bg = transform.Find("CombatBackdrop");
                if (bg != null) ArenaBackgroundImage = bg.GetComponent<Image>();
            }
            if (ArenaBackgroundImage == null || vfxController == null) return;

            StageDefinitionDto stage = BattleSessionData.CurrentGameMode == GameModeKind.Campaign
                ? StoryCatalog.GetStage(BattleSessionData.CurrentStageId)
                : null;
            bool isFire = BattleSessionData.StageIndex == 1 || (stage != null && stage.HasFireEnvironment);
            bool isTowerFloor5 = BattleSessionData.CurrentGameMode == GameModeKind.Tower &&
                                 (towerFloorAtBattleStart >= TowerAndRelicCatalog.MaxFloors ||
                                  BattleSessionData.CurrentTowerFloor >= TowerAndRelicCatalog.MaxFloors);
            bool isEclipse = BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp ||
                             BattleSessionData.IsPvpBotMatch ||
                             isTowerFloor5 ||
                             (stage != null && stage.ActNumber >= 3);

            ArenaTheme theme = isEclipse ? ArenaTheme.EclipseSanctum : (isFire ? ArenaTheme.MagmaCitadel : ArenaTheme.AshPlains);
            if (!AureliaGraphicsUpgrader.ApplyArenaBackdrop(ArenaBackgroundImage, theme))
            {
                Sprite sp = isFire ? Stage2ArenaSprite : Stage1ArenaSprite;
                if (sp == null) sp = vfxController.CreateArenaGradientSprite(isFire);
                ArenaBackgroundImage.sprite = sp;
                ArenaBackgroundImage.color = Color.white;
            }

            RectTransform shakeRoot = transform.Find("SafeAreaRoot") as RectTransform ?? transform as RectTransform;
            atmosphereController = AureliaGraphicsUpgrader.AttachAtmosphere(ArenaBackgroundImage.transform, theme, 30, true, shakeRoot);
            vfxController.SetAtmosphere(atmosphereController);
        }

        private void UpgradeCombatGraphics()
        {
            StylePanelByPath("SafeAreaRoot/TopHudBar", DarkFantasyFrameStyle.ObsidianPanel, false);
            StylePanelByPath("SafeAreaRoot/BottomCardsPanel", DarkFantasyFrameStyle.ObsidianPanel, false);
            StylePanelByPath("SafeAreaRoot/BottomCardsPanel/HeroCardsPanel", DarkFantasyFrameStyle.ObsidianPanel, false);
            StylePanelByPath("SafeAreaRoot/BottomCardsPanel/TacticalCardsPanel", DarkFantasyFrameStyle.ObsidianPanel, false);
            StylePanelByPath("SafeAreaRoot/CombatBannerStrip", DarkFantasyFrameStyle.ObsidianPanel, false);

            AureliaGraphicsUpgrader.ApplyButtonTheme(TacticalMoveButton, ButtonTone.Secondary);
            AureliaGraphicsUpgrader.ApplyButtonTheme(EndTurnButton, ButtonTone.Primary, true);
            AureliaGraphicsUpgrader.ApplyButtonTheme(PauseButton, ButtonTone.Secondary);

            // Chữ HUD dịu mắt trên TopHudBar & CombatBannerStrip
            if (StageTitleText != null) StageTitleText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
            if (EnvironmentText != null) EnvironmentText.color = AureliaGraphicsUpgrader.ColorTextSecondary;
            if (TurnPhaseText != null) TurnPhaseText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
            if (ApValueText != null) ApValueText.color = AureliaGraphicsUpgrader.ColorTextAccentBlue;
            if (ActionBannerText != null) ActionBannerText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
            if (CombatLogHistoryText != null) CombatLogHistoryText.color = AureliaGraphicsUpgrader.ColorTextSecondary;
            if (HeroCardsHintText != null) HeroCardsHintText.color = AureliaGraphicsUpgrader.ColorTextSecondary;

            // Tăng độ rõ & thêm viền tối mỏng cho FrontlineLockHint / VsText trên nền sàn đấu
            Transform lockHintTr = transform.Find("SafeAreaRoot/BattlefieldPanel/CenterVsDivider/FrontlineLockHint");
            if (lockHintTr != null)
            {
                Text hintTxt = lockHintTr.GetComponent<Text>();
                if (hintTxt != null)
                {
                    hintTxt.color = new Color(0.84f, 0.90f, 0.96f, 0.84f);
                    AureliaGraphicsUpgrader.EnsureSubtleOutline(hintTxt.gameObject, new Color(0f, 0f, 0f, 0.90f), 1.2f);
                }
            }
            Transform vsTr = transform.Find("SafeAreaRoot/BattlefieldPanel/CenterVsDivider/VsText");
            if (vsTr != null)
            {
                Text vsTxt = vsTr.GetComponent<Text>();
                if (vsTxt != null)
                {
                    vsTxt.color = new Color(0.949f, 0.816f, 0.478f, 0.72f);
                    AureliaGraphicsUpgrader.EnsureSubtleOutline(vsTxt.gameObject, new Color(0f, 0f, 0f, 0.90f), 1.2f);
                }
            }

            if (ResultModal != null)
            {
                Image modalDim = ResultModal.GetComponent<Image>();
                if (modalDim != null) modalDim.color = AureliaGraphicsUpgrader.ColorBackdropModal;
                Transform rc = ResultModal.transform.Find("ResultCard");
                if (rc != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(rc.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);
                if (ResultTitleText != null) ResultTitleText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
                if (ResultDescText != null) ResultDescText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
                AureliaGraphicsUpgrader.ApplyButtonTheme(NextStageButton, ButtonTone.Primary, true);
                AureliaGraphicsUpgrader.ApplyButtonTheme(RetryButton, ButtonTone.Positive);
                AureliaGraphicsUpgrader.ApplyButtonTheme(ReturnPrepButton, ButtonTone.Secondary);
                AureliaGraphicsUpgrader.ApplyButtonTheme(ReturnLobbyButton, ButtonTone.Secondary);
            }
            if (PauseModal != null)
            {
                Image modalDim = PauseModal.GetComponent<Image>();
                if (modalDim != null) modalDim.color = AureliaGraphicsUpgrader.ColorBackdropModal;
                Transform pc = PauseModal.transform.Find("PauseCard");
                if (pc != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(pc.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);
                    Transform pt = pc.Find("PauseTitleText");
                    if (pt != null && pt.GetComponent<Text>() != null) pt.GetComponent<Text>().color = AureliaGraphicsUpgrader.ColorTextAccentGold;
                    Transform ps = pc.Find("PauseSubtitleText");
                    if (ps != null && ps.GetComponent<Text>() != null) ps.GetComponent<Text>().color = AureliaGraphicsUpgrader.ColorTextSecondary;
                }
                AureliaGraphicsUpgrader.ApplyButtonTheme(PauseResumeButton, ButtonTone.Positive);
                AureliaGraphicsUpgrader.ApplyButtonTheme(PauseMuteButton, ButtonTone.Secondary);
                AureliaGraphicsUpgrader.ApplyButtonTheme(PauseRetryButton, ButtonTone.Secondary);
                AureliaGraphicsUpgrader.ApplyButtonTheme(PauseReturnPrepButton, ButtonTone.Secondary);
                AureliaGraphicsUpgrader.ApplyButtonTheme(PauseReturnLobbyButton, ButtonTone.Danger);
            }

            UpgradeCardSlotFrames(HeroCardSlots, DarkFantasyFrameStyle.HeroCardFrame);
            UpgradeCardSlotFrames(TacticalCardSlots, DarkFantasyFrameStyle.TacticalCardFrame);
            UpgradeCellBarVisuals(PlayerCells);
            UpgradeCellBarVisuals(EnemyCells);
        }

        private void StylePanelByPath(string relativePath, DarkFantasyFrameStyle style, bool preserveTint)
        {
            Transform tr = transform.Find(relativePath);
            if (tr == null) return;
            Image img = tr.GetComponent<Image>();
            if (img != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(img, style, preserveTint);
        }

        private static void UpgradeCardSlotFrames(CombatCardSlot[] slots, DarkFantasyFrameStyle style)
        {
            if (slots == null) return;
            Sprite hollowBorder = AureliaGraphicsUpgrader.GetHollowSelectionBorderSprite();
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                if (slots[i].BackgroundImage != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(slots[i].BackgroundImage, style, true);
                }
                if (slots[i].BorderHighlightImage != null)
                {
                    // Dùng khung viền rỗng ruột 9-slice (fillCenter = false) và gỡ GoldSheen để KHÔNG BAO GIỜ che hình Artwork
                    slots[i].BorderHighlightImage.sprite = hollowBorder;
                    slots[i].BorderHighlightImage.type = Image.Type.Sliced;
                    slots[i].BorderHighlightImage.fillCenter = false;
                    slots[i].BorderHighlightImage.material = null;
                    slots[i].BorderHighlightImage.raycastTarget = false;
                }
                if (slots[i].CardButton != null)
                {
                    ColorBlock cb = slots[i].CardButton.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = Color.white;
                    cb.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
                    cb.selectedColor = Color.white;
                    cb.disabledColor = new Color(0.75f, 0.77f, 0.82f, 0.90f);
                    cb.colorMultiplier = 1f;
                    slots[i].CardButton.colors = cb;
                }
            }
        }

        private void EnsureMinimalCombatCardLayouts()
        {
            if (HeroCardSlots != null)
            {
                for (int i = 0; i < HeroCardSlots.Length; i++)
                {
                    EnsureSingleMinimalCombatCardLayout(HeroCardSlots[i], false);
                }
            }
            if (TacticalCardSlots != null)
            {
                for (int i = 0; i < TacticalCardSlots.Length; i++)
                {
                    EnsureSingleMinimalCombatCardLayout(TacticalCardSlots[i], true);
                }
            }
        }

        private static void EnsureSingleMinimalCombatCardLayout(CombatCardSlot slot, bool isTactical)
        {
            if (slot == null || slot.HasInitializedMinimalLayout) return;

            Transform cardRoot = slot.CardButton != null
                ? slot.CardButton.transform
                : (slot.BackgroundImage != null ? slot.BackgroundImage.transform : null);
            if (cardRoot == null) return;

            slot.HasInitializedMinimalLayout = true;

            // 1. Ẩn hoàn toàn các thành phần mô tả / thông số dài dòng trên mặt thẻ (Phương án A)
            if (slot.HeaderTagText != null) slot.HeaderTagText.gameObject.SetActive(false);
            Transform headerTagTr = cardRoot.Find("HeaderTag");
            if (headerTagTr != null) headerTagTr.gameObject.SetActive(false);

            if (slot.StatsLineText != null) slot.StatsLineText.gameObject.SetActive(false);
            if (slot.DescriptionText != null)
            {
                slot.DescriptionText.gameObject.SetActive(false);
                if (slot.DescriptionText.transform.parent != null && slot.DescriptionText.transform.parent != cardRoot)
                {
                    slot.DescriptionText.transform.parent.gameObject.SetActive(false);
                }
            }
            Transform descBgTr = cardRoot.Find("DescriptionBg");
            if (descBgTr != null) descBgTr.gameObject.SetActive(false);

            // 2. Phóng rộng khung ArtworkImage sắc nét (khớp cả HeroCard 224x168 và TacticalCard 182x168)
            if (slot.ArtworkImage != null)
            {
                RectTransform artRt = slot.ArtworkImage.rectTransform;
                artRt.anchorMin = new Vector2(0.03f, 0.25f);
                artRt.anchorMax = new Vector2(0.97f, 0.96f);
                artRt.offsetMin = Vector2.zero;
                artRt.offsetMax = Vector2.zero;
                slot.ArtworkImage.preserveAspect = true;
                slot.ArtworkImage.color = Color.white;
                slot.ArtworkImage.raycastTarget = false;
            }

            // 3. Tạo (hoặc tái sử dụng idempotent) dải nền tối TitleBarBg ở cạnh dưới
            Transform existingBar = cardRoot.Find("TitleBarBg");
            GameObject titleBarObj;
            if (existingBar != null)
            {
                titleBarObj = existingBar.gameObject;
            }
            else
            {
                titleBarObj = new GameObject("TitleBarBg", typeof(RectTransform), typeof(Image), typeof(Outline));
                titleBarObj.transform.SetParent(cardRoot, false);
            }

            RectTransform barRt = titleBarObj.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.02f, 0.02f);
            barRt.anchorMax = new Vector2(0.98f, 0.24f);
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;

            Image barImg = titleBarObj.GetComponent<Image>() ?? titleBarObj.AddComponent<Image>();
            barImg.color = new Color(0.03f, 0.05f, 0.10f, 0.92f);
            barImg.raycastTarget = false;

            Outline barOutline = titleBarObj.GetComponent<Outline>() ?? titleBarObj.AddComponent<Outline>();
            barOutline.effectColor = new Color(0.86f, 0.72f, 0.34f, 0.45f);
            barOutline.effectDistance = new Vector2(1f, -1f);

            slot.TitleBarBg = titleBarObj;
            slot.TitleBarOutline = barOutline;
            titleBarObj.SetActive(true);

            // 4. Đưa TitleText căn giữa gọn bên trong TitleBarBg (Tier 3, trắng dịu + Outline đen)
            if (slot.TitleText != null)
            {
                slot.TitleText.transform.SetParent(titleBarObj.transform, false);
                RectTransform titleRt = slot.TitleText.rectTransform;
                titleRt.anchorMin = new Vector2(0.04f, 0.04f);
                titleRt.anchorMax = new Vector2(0.96f, 0.96f);
                titleRt.offsetMin = Vector2.zero;
                titleRt.offsetMax = Vector2.zero;

                slot.TitleText.alignment = TextAnchor.MiddleCenter;
                slot.TitleText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
                AureliaGraphicsUpgrader.ApplyTypographyRange(
                    slot.TitleText,
                    isTactical ? 13 : 14,
                    isTactical ? 17 : 18,
                    FontStyle.Bold,
                    true,
                    1.3f);
                slot.TitleText.raycastTarget = false;
            }

            // 5. Tinh chỉnh 2 huy hiệu góc trên (CostBadge & CdBadge) rõ nét trên nền Artwork
            Transform costBadgeTr = null;
            if (slot.CostText != null)
            {
                slot.CostText.alignment = TextAnchor.MiddleCenter;
                AureliaGraphicsUpgrader.ApplyTypographyRange(slot.CostText, 13, 17, FontStyle.Bold, true, 1.1f);
                slot.CostText.raycastTarget = false;

                if (slot.CostText.transform.parent != null && slot.CostText.transform.parent != cardRoot)
                {
                    costBadgeTr = slot.CostText.transform.parent;
                    RectTransform cbRt = costBadgeTr.GetComponent<RectTransform>();
                    if (cbRt != null)
                    {
                        cbRt.anchorMin = isTactical ? new Vector2(0.71f, 0.78f) : new Vector2(0.74f, 0.78f);
                        cbRt.anchorMax = new Vector2(0.97f, 0.96f);
                        cbRt.offsetMin = Vector2.zero;
                        cbRt.offsetMax = Vector2.zero;
                    }
                    Outline cbOutline = costBadgeTr.GetComponent<Outline>() ?? costBadgeTr.gameObject.AddComponent<Outline>();
                    cbOutline.effectColor = new Color(0.95f, 0.80f, 0.28f, 0.60f);
                    cbOutline.effectDistance = new Vector2(1f, -1f);
                }
            }

            Transform cdBadgeTr = null;
            if (slot.CooldownText != null)
            {
                slot.CooldownText.alignment = TextAnchor.MiddleCenter;
                slot.CooldownText.color = new Color(0.86f, 0.95f, 1.0f, 1f);
                AureliaGraphicsUpgrader.ApplyTypographyRange(slot.CooldownText, 12, 16, FontStyle.Bold, true, 1.1f);
                slot.CooldownText.raycastTarget = false;

                if (slot.CooldownText.transform.parent != null && slot.CooldownText.transform.parent != cardRoot)
                {
                    cdBadgeTr = slot.CooldownText.transform.parent;
                    slot.CdBadgeObject = cdBadgeTr.gameObject;
                    RectTransform cdRt = cdBadgeTr.GetComponent<RectTransform>();
                    if (cdRt != null)
                    {
                        cdRt.anchorMin = new Vector2(0.03f, 0.78f);
                        cdRt.anchorMax = new Vector2(0.32f, 0.96f);
                        cdRt.offsetMin = Vector2.zero;
                        cdRt.offsetMax = Vector2.zero;
                    }
                    Outline cdOutline = cdBadgeTr.GetComponent<Outline>() ?? cdBadgeTr.gameObject.AddComponent<Outline>();
                    cdOutline.effectColor = new Color(0.42f, 0.78f, 1.0f, 0.60f);
                    cdOutline.effectDistance = new Vector2(1f, -1f);
                    slot.CdBadgeObject.SetActive(false);
                }
                else
                {
                    slot.CdBadgeObject = slot.CooldownText.gameObject;
                    slot.CdBadgeObject.SetActive(false);
                }
            }

            if (slot.OverlayText != null)
            {
                AureliaGraphicsUpgrader.ApplyTypographyRange(slot.OverlayText, 13, 18, FontStyle.Bold, true, 1.2f);
            }

            // 6. Thứ tự lớp hiển thị: Artwork dưới cùng -> TitleBarBg -> Cost/CD -> Viền rỗng BorderHighlight -> LockOverlay trên cùng
            titleBarObj.transform.SetAsLastSibling();
            if (costBadgeTr != null) costBadgeTr.SetAsLastSibling();
            if (cdBadgeTr != null) cdBadgeTr.SetAsLastSibling();
            if (slot.BorderHighlightImage != null)
            {
                slot.BorderHighlightImage.sprite = AureliaGraphicsUpgrader.GetHollowSelectionBorderSprite();
                slot.BorderHighlightImage.type = Image.Type.Sliced;
                slot.BorderHighlightImage.fillCenter = false;
                slot.BorderHighlightImage.material = null;
                slot.BorderHighlightImage.raycastTarget = false;
                slot.BorderHighlightImage.transform.SetAsLastSibling();
            }
            if (slot.OverlayObject != null) slot.OverlayObject.transform.SetAsLastSibling();
        }

        private void EnsureCompactArenaAndCardDockLayout()
        {
            if (hasAppliedCompactArenaLayout) return;
            hasAppliedCompactArenaLayout = true;

            Transform safeRoot = transform.Find("SafeAreaRoot") ?? transform;

            // 1. Tái phân bổ chiều cao 4 tầng màn hình (thu gọn khay thẻ + mở rộng sân đấu +92px)
            SetOffsetYIfPresent(safeRoot.Find("TopHudBar"), -64f, -4f);
            SetOffsetYIfPresent(safeRoot.Find("CombatBannerStrip"), -106f, -68f);
            SetOffsetYIfPresent(safeRoot.Find("BottomCardsPanel"), 6f, 214f);
            SetOffsetYIfPresent(safeRoot.Find("BattlefieldPanel"), 220f, -114f);

            // 2. Gom gọn Khay 3 Thẻ Tướng (47.5%) & 4 Thẻ Chiến Thuật 1 hàng x 4 (49.5%)
            Transform bottomDock = safeRoot.Find("BottomCardsPanel");
            if (bottomDock != null)
            {
                Transform heroPanel = bottomDock.Find("HeroCardsPanel");
                if (heroPanel != null)
                {
                    SetAnchorsZeroOffset(heroPanel as RectTransform, new Vector2(0.01f, 0f), new Vector2(0.485f, 1f));
                    Transform heroHdr = heroPanel.Find("HeroCardsHeader");
                    if (heroHdr != null)
                    {
                        SetAnchorsZeroOffset(heroHdr as RectTransform, new Vector2(0.015f, 0.855f), new Vector2(0.985f, 0.99f));
                    }
                    Transform heroGridTr = heroPanel.Find("HeroCardsGrid");
                    if (heroGridTr != null)
                    {
                        RectTransform hgRt = heroGridTr as RectTransform;
                        if (hgRt != null)
                        {
                            hgRt.offsetMin = new Vector2(8f, 4f);
                            hgRt.offsetMax = new Vector2(-8f, -30f);
                        }
                        GridLayoutGroup hGrid = heroGridTr.GetComponent<GridLayoutGroup>();
                        if (hGrid != null)
                        {
                            hGrid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
                            hGrid.constraintCount = 1;
                            hGrid.childAlignment = TextAnchor.MiddleCenter;
                            hGrid.cellSize = new Vector2(224f, 168f);
                            hGrid.spacing = new Vector2(14f, 0f);
                        }
                    }
                }

                Transform tacPanel = bottomDock.Find("TacticalCardsPanel");
                if (tacPanel != null)
                {
                    SetAnchorsZeroOffset(tacPanel as RectTransform, new Vector2(0.495f, 0f), new Vector2(0.99f, 1f));
                    Transform tacHdr = tacPanel.Find("TacticalCardsHeader");
                    if (tacHdr != null)
                    {
                        SetAnchorsZeroOffset(tacHdr as RectTransform, new Vector2(0.02f, 0.855f), new Vector2(0.98f, 0.99f));
                    }
                    Transform tacGridTr = tacPanel.Find("TacticalCardsGrid");
                    if (tacGridTr != null)
                    {
                        RectTransform tgRt = tacGridTr as RectTransform;
                        if (tgRt != null)
                        {
                            tgRt.offsetMin = new Vector2(8f, 4f);
                            tgRt.offsetMax = new Vector2(-8f, -30f);
                        }
                        GridLayoutGroup tGrid = tacGridTr.GetComponent<GridLayoutGroup>();
                        if (tGrid != null)
                        {
                            tGrid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
                            tGrid.constraintCount = 1;
                            tGrid.childAlignment = TextAnchor.MiddleCenter;
                            tGrid.cellSize = new Vector2(182f, 168f);
                            tGrid.spacing = new Vector2(12f, 0f);
                        }
                    }
                }
            }

            // 3. Mở rộng lưới 2x3 hai bên (36.5% mỗi bên, giữ 27% sân giữa thoáng cho đường lao chém & VS)
            Transform arena = safeRoot.Find("BattlefieldPanel");
            if (arena != null)
            {
                SetAnchorsZeroOffset(arena.Find("PlayerGridSide") as RectTransform, new Vector2(0.00f, 0f), new Vector2(0.365f, 1f));
                SetAnchorsZeroOffset(arena.Find("EnemyGridSide") as RectTransform, new Vector2(0.635f, 0f), new Vector2(1.00f, 1f));
                SetAnchorsZeroOffset(arena.Find("CenterVsDivider") as RectTransform, new Vector2(0.365f, 0f), new Vector2(0.635f, 1f));
            }

            // 4. Nới rộng Sprite nhân vật & gom gọn thanh chỉ số trong 12 ô lưới
            ApplyCompactCellLayout(PlayerCells);
            ApplyCompactCellLayout(EnemyCells);

            RebuildCardDockLayoutAndResetBasePos(HeroCardSlots);
            RebuildCardDockLayoutAndResetBasePos(TacticalCardSlots);
        }

        private static void ApplyCompactCellLayout(CombatCellSlot[] cells)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null || cell.HasAppliedCompactCellLayout) continue;
                cell.HasAppliedCompactCellLayout = true;

                // Cụm chỉ số đáy gom gọn trong y: 0.005..0.265 để không đè chân nhân vật
                if (cell.StatusIconsContainer != null)
                {
                    SetAnchorsZeroOffset(cell.StatusIconsContainer as RectTransform, new Vector2(0.04f, 0.005f), new Vector2(0.96f, 0.088f));
                }
                if (cell.StatusBadgesText != null)
                {
                    SetAnchorsZeroOffset(cell.StatusBadgesText.rectTransform, new Vector2(0.04f, 0.005f), new Vector2(0.96f, 0.088f));
                }
                if (cell.ResourceSlider != null)
                {
                    SetAnchorsZeroOffset(cell.ResourceSlider.GetComponent<RectTransform>(), new Vector2(0.10f, 0.090f), new Vector2(0.90f, 0.146f));
                }
                if (cell.BossPhaseBarRoot != null)
                {
                    SetAnchorsZeroOffset(cell.BossPhaseBarRoot.GetComponent<RectTransform>(), new Vector2(0.06f, 0.090f), new Vector2(0.94f, 0.150f));
                }
                if (cell.ShieldSlider != null)
                {
                    SetAnchorsZeroOffset(cell.ShieldSlider.GetComponent<RectTransform>(), new Vector2(0.10f, 0.148f), new Vector2(0.90f, 0.198f));
                }
                if (cell.HpSlider != null)
                {
                    SetAnchorsZeroOffset(cell.HpSlider.GetComponent<RectTransform>(), new Vector2(0.10f, 0.200f), new Vector2(0.90f, 0.265f));
                }

                // Phóng rộng nhân vật & căn hài hòa bệ đứng / vòng chọn / bóng đổ dưới chân
                if (cell.PortraitImage != null)
                {
                    SetAnchorsZeroOffset(cell.PortraitImage.rectTransform, new Vector2(0.08f, 0.265f), new Vector2(0.92f, 0.915f));
                    cell.PortraitImage.preserveAspect = true;
                }
                if (cell.PedestalDisc != null)
                {
                    SetAnchorsZeroOffset(cell.PedestalDisc.rectTransform, new Vector2(0.08f, 0.19f), new Vector2(0.92f, 0.36f));
                }
                if (cell.GroundShadow != null)
                {
                    SetAnchorsZeroOffset(cell.GroundShadow.rectTransform, new Vector2(0.16f, 0.23f), new Vector2(0.84f, 0.34f));
                }
                if (cell.SelectedHeroBorder != null)
                {
                    SetAnchorsZeroOffset(cell.SelectedHeroBorder.GetComponent<RectTransform>(), new Vector2(0.12f, 0.18f), new Vector2(0.88f, 0.44f));
                }

                // Mở rộng khung Tên (0.02..0.62) & Chỉ số (0.62..0.98) để chấm dứt cắt cụt tên tướng/quái
                if (cell.NameText != null)
                {
                    SetAnchorsZeroOffset(cell.NameText.rectTransform, new Vector2(0.02f, 0.910f), new Vector2(0.62f, 1.025f));
                    cell.NameText.alignment = TextAnchor.MiddleLeft;
                }
                if (cell.StatsText != null)
                {
                    SetAnchorsZeroOffset(cell.StatsText.rectTransform, new Vector2(0.62f, 0.910f), new Vector2(0.98f, 1.025f));
                    cell.StatsText.alignment = TextAnchor.MiddleRight;
                }

                // Bọc PassiveBadgeText (Ý định địch / Đột kích) trong dải nền tối bán trong suốt gọn 1 dòng ngay dưới tên
                if (cell.PassiveBadgeText != null)
                {
                    Transform badgeParent = cell.UnitVisualRoot != null ? cell.UnitVisualRoot : cell.PassiveBadgeText.transform.parent;
                    if (badgeParent != null)
                    {
                        Transform existingPill = badgeParent.Find("PassiveBadgeBg");
                        GameObject pillObj;
                        if (existingPill != null)
                        {
                            pillObj = existingPill.gameObject;
                        }
                        else
                        {
                            pillObj = new GameObject("PassiveBadgeBg", typeof(RectTransform), typeof(Image));
                            pillObj.transform.SetParent(badgeParent, false);
                        }

                        SetAnchorsZeroOffset(pillObj.GetComponent<RectTransform>(), new Vector2(0.04f, 0.79f), new Vector2(0.96f, 0.895f));
                        Image pillImg = pillObj.GetComponent<Image>() ?? pillObj.AddComponent<Image>();
                        pillImg.color = new Color(0.05f, 0.08f, 0.14f, 0.80f);
                        pillImg.raycastTarget = false;

                        cell.PassiveBadgeText.transform.SetParent(pillObj.transform, false);
                        SetAnchorsZeroOffset(cell.PassiveBadgeText.rectTransform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f));
                        cell.PassiveBadgeText.alignment = TextAnchor.MiddleCenter;
                        cell.PassiveBadgeText.raycastTarget = false;

                        pillObj.transform.SetAsLastSibling();
                        pillObj.SetActive(false);
                        cell.PassiveBadgeBg = pillObj;
                    }
                }
            }
        }

        private void RebuildCardDockLayoutAndResetBasePos(CombatCardSlot[] slots)
        {
            if (slots == null) return;
            RectTransform gridRt = null;
            for (int i = 0; i < slots.Length; i++)
            {
                CombatCardSlot slot = slots[i];
                if (slot == null) continue;
                ResetCardSlotElevation(slot);
                slot.HasCapturedBasePos = false;
                if (gridRt == null && slot.CardButton != null && slot.CardButton.transform.parent != null)
                {
                    gridRt = slot.CardButton.transform.parent as RectTransform;
                }
            }
            if (gridRt != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(gridRt);
            }
            Canvas.ForceUpdateCanvases();
        }

        private void ApplyCombatTypographyScale()
        {
            Transform safeRoot = transform.Find("SafeAreaRoot") ?? transform;

            // Top HUD Bar
            AureliaGraphicsUpgrader.ApplyTypographyTier(StageTitleText, TypographyTier.Tier2_SubHeaderMetric, true);
            AureliaGraphicsUpgrader.ApplyTypographyTier(TurnPhaseText, TypographyTier.Tier2_SubHeaderMetric, true);
            AureliaGraphicsUpgrader.ApplyTypographyTier(ApValueText, TypographyTier.Tier2_SubHeaderMetric, true);
            AureliaGraphicsUpgrader.ApplyTypographyRange(EnvironmentText, 13, 15, FontStyle.Normal, false);
            AureliaGraphicsUpgrader.ApplyTypographyRange(TacticalMoveButtonText, 14, 17, FontStyle.Bold, false);
            AureliaGraphicsUpgrader.ApplyTypographyRange(EndTurnButtonText, 14, 17, FontStyle.Bold, false);
            if (PauseButton != null)
            {
                Text pauseLbl = PauseButton.GetComponentInChildren<Text>(true);
                AureliaGraphicsUpgrader.ApplyTypographyRange(pauseLbl, 14, 17, FontStyle.Bold, false);
            }

            // Banner, Log & Headers khay thẻ
            AureliaGraphicsUpgrader.ApplyTypographyRange(ActionBannerText, 14, 17, FontStyle.Bold, false);
            AureliaGraphicsUpgrader.ApplyTypographyRange(CombatLogHistoryText, 13, 15, FontStyle.Normal, false);
            AureliaGraphicsUpgrader.ApplyTypographyRange(HeroCardsHintText, 16, 20, FontStyle.Bold, false);

            Text heroHdrTxt = FindTextByPath(safeRoot, "BottomCardsPanel/HeroCardsPanel/HeroCardsHeader");
            AureliaGraphicsUpgrader.ApplyTypographyRange(heroHdrTxt, 14, 17, FontStyle.Bold, false);
            Text tacHdrTxt = FindTextByPath(safeRoot, "BottomCardsPanel/TacticalCardsPanel/TacticalCardsHeader");
            AureliaGraphicsUpgrader.ApplyTypographyRange(tacHdrTxt, 14, 17, FontStyle.Bold, false);

            // Nhãn trên sân đấu (có Outline đen chống chìm)
            string[] arenaMicroPaths =
            {
                "BattlefieldPanel/PlayerGridSide/LeftColumnLabel",
                "BattlefieldPanel/PlayerGridSide/RightColumnLabel",
                "BattlefieldPanel/EnemyGridSide/LeftColumnLabel",
                "BattlefieldPanel/EnemyGridSide/RightColumnLabel",
                "BattlefieldPanel/CenterVsDivider/FrontlineLockHint"
            };
            for (int i = 0; i < arenaMicroPaths.Length; i++)
            {
                Text t = FindTextByPath(safeRoot, arenaMicroPaths[i]);
                AureliaGraphicsUpgrader.ApplyTypographyTier(t, TypographyTier.Tier5_CellMicroLabel, true);
            }
            Text vsTxt = FindTextByPath(safeRoot, "BattlefieldPanel/CenterVsDivider/VsText");
            AureliaGraphicsUpgrader.ApplyTypographyTier(vsTxt, TypographyTier.Tier2_SubHeaderMetric, true);

            // 12 ô Tướng / Quái
            ApplyCellTypography(PlayerCells);
            ApplyCellTypography(EnemyCells);

            // ResultModal & PauseModal (hạ ResultTitleText từ 38pt xuống [24..30])
            if (ResultTitleText != null)
            {
                AureliaGraphicsUpgrader.ApplyTypographyRange(ResultTitleText, 24, 30, FontStyle.Bold, true, 1.4f);
            }
            if (ResultDescText != null)
            {
                AureliaGraphicsUpgrader.ApplyTypographyRange(ResultDescText, 15, 20, FontStyle.Normal, false);
            }
            if (PauseModal != null)
            {
                Text pauseTitle = FindTextByPath(PauseModal.transform, "PauseCard/PauseTitleText");
                AureliaGraphicsUpgrader.ApplyTypographyTier(pauseTitle, TypographyTier.Tier1_ModalHeader, true);
                Text pauseSub = FindTextByPath(PauseModal.transform, "PauseCard/PauseSubtitleText");
                AureliaGraphicsUpgrader.ApplyTypographyTier(pauseSub, TypographyTier.Tier4_BodyAndLog, false);
            }
        }

        private static void ApplyCellTypography(CombatCellSlot[] cells)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null) continue;

                AureliaGraphicsUpgrader.ApplyTypographyRange(cell.NameText, 12, 14, FontStyle.Bold, true, 1.1f);
                AureliaGraphicsUpgrader.ApplyTypographyRange(cell.StatsText, 11, 13, FontStyle.Bold, true, 1.1f);
                AureliaGraphicsUpgrader.ApplyTypographyRange(cell.PassiveBadgeText, 11, 13, FontStyle.Bold, true, 1.1f);
                AureliaGraphicsUpgrader.ApplyTypographyTier(cell.HpText, TypographyTier.Tier5_CellMicroLabel, true);
                AureliaGraphicsUpgrader.ApplyTypographyTier(cell.ShieldText, TypographyTier.Tier5_CellMicroLabel, true);
                AureliaGraphicsUpgrader.ApplyTypographyTier(cell.ResourceText, TypographyTier.Tier5_CellMicroLabel, true);
                AureliaGraphicsUpgrader.ApplyTypographyTier(cell.StatusBadgesText, TypographyTier.Tier5_CellMicroLabel, true);
                AureliaGraphicsUpgrader.ApplyTypographyTier(cell.BossPhaseBadgeText, TypographyTier.Tier5_CellMicroLabel, true);
                AureliaGraphicsUpgrader.ApplyTypographyTier(cell.RoyalAuthorityBadgeText, TypographyTier.Tier5_CellMicroLabel, true);
                AureliaGraphicsUpgrader.ApplyTypographyTier(cell.EmptyLabelText, TypographyTier.Tier5_CellMicroLabel, true);

                for (int s = 0; s < cell.SpawnedStatusIcons.Count; s++)
                {
                    ApplyStatusIconTypography(cell.SpawnedStatusIcons[s]);
                }
            }
        }

        private static void ApplyStatusIconTypography(StatusIconUI icon)
        {
            if (icon == null) return;
            LayoutElement le = icon.GetComponent<LayoutElement>();
            if (le != null)
            {
                le.minWidth = 74f;
                le.preferredWidth = 84f;
                le.minHeight = 18f;
                le.preferredHeight = 19f;
            }
            AureliaGraphicsUpgrader.ApplyTypographyRange(icon.CodeText, 11, 12, FontStyle.Bold, true, 1.0f);
            AureliaGraphicsUpgrader.ApplyTypographyRange(icon.StackText, 11, 12, FontStyle.Bold, true, 1.0f);
            AureliaGraphicsUpgrader.ApplyTypographyRange(icon.DurationText, 11, 12, FontStyle.Bold, true, 1.0f);
        }

        private static void SetOffsetYIfPresent(Transform tr, float offsetMinY, float offsetMaxY)
        {
            if (tr == null) return;
            RectTransform rt = tr as RectTransform;
            if (rt == null) return;
            rt.offsetMin = new Vector2(rt.offsetMin.x, offsetMinY);
            rt.offsetMax = new Vector2(rt.offsetMax.x, offsetMaxY);
        }

        private static void SetAnchorsZeroOffset(RectTransform rt, Vector2 aMin, Vector2 aMax)
        {
            if (rt == null) return;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Text FindTextByPath(Transform root, string path)
        {
            if (root == null || string.IsNullOrEmpty(path)) return null;
            Transform tr = root.Find(path);
            return tr != null ? tr.GetComponent<Text>() : null;
        }

        private static void UpgradeCellBarVisuals(CombatCellSlot[] cells)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell == null) continue;
                AureliaGraphicsUpgrader.EnhanceSliderVisuals(cell.HpSlider);
                AureliaGraphicsUpgrader.EnhanceSliderVisuals(cell.ShieldSlider);
                AureliaGraphicsUpgrader.EnhanceSliderVisuals(cell.ResourceSlider);
                AureliaGraphicsUpgrader.EnhanceSliderVisuals(cell.BossSecondHpBarSlider);
                if (cell.EmptyLabelText != null)
                {
                    cell.EmptyLabelText.color = new Color(0.84f, 0.90f, 0.96f, 0.85f);
                    AureliaGraphicsUpgrader.EnsureSubtleOutline(cell.EmptyLabelText.gameObject, new Color(0f, 0f, 0f, 0.90f), 1.2f);
                }
            }
        }

        private void RotateActiveSelectionRings()
        {
            float deltaRot = 36f * Time.deltaTime;
            RotateSelectionRingsInArray(PlayerCells, deltaRot);
            RotateSelectionRingsInArray(EnemyCells, deltaRot);
        }

        private static void RotateSelectionRingsInArray(CombatCellSlot[] cells, float deltaRot)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                CombatCellSlot cell = cells[i];
                if (cell != null && cell.SelectedHeroBorder != null && cell.SelectedHeroBorder.activeInHierarchy)
                {
                    cell.SelectedHeroBorder.transform.Rotate(0f, 0f, deltaRot);
                }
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

        private RectTransform ResolveUnitRectProxy(BattleUnit unit) => null;

        private CombatCellSlot FindCellForDomainCoord(TeamSide boardSide, int row, int col)
        {
            CombatCellSlot[] pool = boardSide == LocalSide ? PlayerCells : EnemyCells;
            int idx = row * GridBoardState.Cols + col;
            return (pool != null && idx >= 0 && idx < pool.Length) ? pool[idx] : null;
        }

        private static RectTransform GetCellCenterRect(CombatCellSlot cell)
        {
            if (cell == null) return null;
            if (cell.UnitVisualRoot != null && cell.UnitVisualRoot.gameObject.activeInHierarchy)
            {
                return cell.UnitVisualRoot;
            }
            if (cell.CellButton != null)
            {
                RectTransform btnRt = cell.CellButton.GetComponent<RectTransform>();
                if (btnRt != null) return btnRt;
            }
            return cell.UnitVisualRoot;
        }

        private void ShowPopupAtCell(TeamSide boardSide, int row, int col, string text, FloatingTextManager.TextColorType colorType)
        {
            CombatCellSlot cell = FindCellForDomainCoord(boardSide, row, col);
            if (cell == null || string.IsNullOrEmpty(text)) return;
            RectTransform targetRect = GetCellCenterRect(cell);
            if (FloatingTextManager.Instance != null && targetRect != null)
            {
                FloatingTextManager.Instance.ShowAtRect(targetRect, text, colorType);
            }
            else if (cell.FloatingPopupText != null)
            {
                if (cell.PopupCoroutine != null) StopCoroutine(cell.PopupCoroutine);
                cell.PopupCoroutine = StartCoroutine(AnimatePopup(cell, text, FloatingTextManager.ResolveTextColor(colorType)));
            }
        }

        private IEnumerator AnimatePopup(CombatCellSlot cell, string message, Color color)
        {
            Text txt = cell.FloatingPopupText;
            txt.gameObject.SetActive(true);
            txt.text = message;
            txt.color = color;
            RectTransform rt = txt.rectTransform;
            Vector2 startPos = new Vector2(0f, 10f);
            float elapsed = 0f;
            while (elapsed < 0.7f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / 0.7f);
                rt.anchoredPosition = startPos + new Vector2(0f, t * 44f);
                yield return null;
            }
            txt.gameObject.SetActive(false);
            rt.anchoredPosition = startPos;
            cell.PopupCoroutine = null;
        }

        private EnemyIntentDto FindIntentForUnit(string unitId)
        {
            if (Engine == null) return null;
            for (int i = 0; i < Engine.CurrentIntents.Count; i++)
            {
                if (Engine.CurrentIntents[i].EnemyUnitId == unitId) return Engine.CurrentIntents[i];
            }
            return null;
        }

        private UnitState GetFirstLivingLocalUnit()
        {
            if (Engine == null) return null;
            List<UnitState> list = Engine.Grid.GetLivingUnitsByOwner(LocalSide);
            return list.Count > 0 ? list[0] : null;
        }

        private Color ResolveTemplateTint(UnitState unit)
        {
            if (unit.TemplateId == "ENEMY_SUN_KNIGHT" || unit.TemplateId == "BOSS_SOLARIUS") return new Color(1f, 0.85f, 0.45f, 1f);
            if (unit.TemplateId == "BOSS_HUNGRY_SUN") return new Color(1f, 0.45f, 0.25f, 1f);
            if (unit.TemplateId == "ENEMY_GOBLIN_SHAMAN" || unit.TemplateId == "ShadowAshShaman") return new Color(0.85f, 0.55f, 1f, 1f);
            if (unit.TemplateId == "ENEMY_GOBLIN_GUARD" || unit.TemplateId == "ShadowAshGuard") return new Color(0.60f, 0.82f, 1f, 1f);
            if (unit.TemplateId == "ShadowAshScout") return new Color(1f, 0.56f, 0.58f, 1f);
            if (unit.TemplateId == "ShadowEclipseLord") return new Color(0.96f, 0.40f, 0.34f, 1f);
            return Color.white;
        }

        private float ResolveFacingScaleX(UnitState unit)
        {
            bool spriteNaturallyFacesLeft = unit.TemplateId == "Sniper"
                || unit.TemplateId == "Mage"
                || unit.TemplateId == "Assassin"
                || unit.TemplateId == "ShadowEclipseLord";
            bool isPlayableHeroTemplate = spriteNaturallyFacesLeft
                || unit.TemplateId == "Paladin"
                || unit.TemplateId == "MagmaGolem"
                || unit.TemplateId == "GoblinKingAlly"
                || unit.TemplateId == "ShadowKragthar"
                || unit.TemplateId == "ShadowAshGuard"
                || unit.TemplateId == "ShadowAshScout"
                || unit.TemplateId == "ShadowAshShaman";

            if (unit.OwnerSide == LocalSide)
            {
                return spriteNaturallyFacesLeft ? -1f : 1f;
            }
            if (isPlayableHeroTemplate)
            {
                return spriteNaturallyFacesLeft ? 1f : -1f;
            }
            return unit.IsBoss ? 1f : -1f;
        }

        private static string GetShortName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return "Đơn vị";
            int idx = fullName.IndexOf('(');
            string trimmed = idx > 0 ? fullName.Substring(0, idx).Trim() : fullName.Trim();
            if (trimmed.Length <= 20) return trimmed;
            int lastSpace = trimmed.LastIndexOf(' ', 20);
            if (lastSpace >= 10) return trimmed.Substring(0, lastSpace).TrimEnd();
            return trimmed.Substring(0, 20).TrimEnd();
        }

        private void ResetPendingInteractionOnly()
        {
            currentMode = InteractionMode.Idle;
            pendingCardSlot = null;
            selectedMoveUnitId = string.Empty;
            validTargetUnitIds.Clear();
        }

        private void CancelPendingSelection(bool updateBanner = true)
        {
            ResetPendingInteractionOnly();
            if (updateBanner) SetBannerText("Chạm vào 1 tướng để mở thẻ, hoặc [DI CHUYỂN / ĐỘT KÍCH]!");
            RefreshAllUI();
        }

        private void SetBannerText(string text)
        {
            if (ActionBannerText != null) ActionBannerText.text = text;
        }

        private void AppendCombatLog(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            string formatted = FormatCombatLogForLocalPerspective(line);
            combatLogLines.Add("• " + formatted);
            while (combatLogLines.Count > 3) combatLogLines.RemoveAt(0);
            if (CombatLogHistoryText != null) CombatLogHistoryText.text = string.Join("\n", combatLogLines);
        }

        private static string FormatCombatLogForLocalPerspective(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;
            if (BattleSessionData.CurrentGameMode != GameModeKind.OnlinePvp ||
                BattleSessionData.LocalPvpSide != TeamSide.Enemy)
            {
                return line;
            }

            const string tokenA = "\u0001";
            string s = line
                .Replace("PHE TA", tokenA).Replace("PHE ĐỊCH", "PHE TA").Replace(tokenA, "PHE ĐỊCH")
                .Replace("phe ta", tokenA).Replace("phe địch", "phe ta").Replace(tokenA, "phe địch")
                .Replace("CHIẾN THẮNG", tokenA).Replace("THẤT BẠI", "CHIẾN THẮNG").Replace(tokenA, "THẤT BẠI");
            return s;
        }

        private static bool IsEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
            return false;
        }

        public void TogglePause() => SetPaused(!isPaused);

        public void SetPaused(bool paused)
        {
            if (paused && (isBattleEnding || (Engine != null && Engine.IsBattleEnded))) return;
            bool isPvp = BattleSessionData.CurrentGameMode == GameModeKind.OnlinePvp;
            isPaused = paused;
            Time.timeScale = (paused && !isPvp) ? 0f : 1f;
            if (paused)
            {
                CancelPendingSelection(false);
                UpdatePauseMuteButtonUI();
                if (PauseRetryButton != null) PauseRetryButton.gameObject.SetActive(!isPvp);
                if (PauseReturnPrepButton != null) PauseReturnPrepButton.gameObject.SetActive(!isPvp && !BattleSessionData.IsPvpBotMatch);
            }
            if (PauseModal != null)
            {
                PauseModal.SetActive(paused);
                if (paused) PauseModal.transform.SetAsLastSibling();
            }
        }

        private void LoadTargetSceneUnpaused(string sceneName)
        {
            StopEventPlaybackSafely();
            vfxController?.CleanupAllAnimations();
            isPaused = false;
            isBattleEnding = false;
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(sceneName)) SceneManager.LoadScene(sceneName);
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
                PauseMuteButtonText.text = isAudioMuted ? "ÂM THANH: ĐANG TẮT (Bấm để bật)" : "ÂM THANH: ĐANG BẬT (Bấm để tắt)";
            }
        }
    }
}
