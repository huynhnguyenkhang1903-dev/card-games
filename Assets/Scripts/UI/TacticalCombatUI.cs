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
        private const float ResultModalDelaySeconds = 0.55f;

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
        private static readonly Color ColorUltReadyFill = new Color(0.95f, 0.76f, 0.20f, 1.00f);
        private static readonly Color ColorUltChargingFill = new Color(0.18f, 0.48f, 0.86f, 1.00f);
        private static readonly Color ColorHitFlashDamage = new Color(1.00f, 0.30f, 0.30f, 1.00f);
        private static readonly Color ColorHitFlashShield = new Color(0.28f, 0.85f, 1.00f, 1.00f);
        private static readonly Color ColorCardReadyHero = new Color(0.14f, 0.20f, 0.32f, 0.96f);
        private static readonly Color ColorCardReadyTactical = new Color(0.22f, 0.16f, 0.32f, 0.96f);
        private static readonly Color ColorCardDisabled = new Color(0.14f, 0.14f, 0.16f, 0.72f);
        private static readonly Color ColorCardSelected = new Color(0.22f, 0.35f, 0.52f, 1.00f);

        private ICombatCommandDispatcher dispatcher;
        private CombatVfxController vfxController;
        private ArenaAtmosphereController atmosphereController;
        private DungeonDialogueOverlay dialogueOverlay;
        private readonly List<string> combatLogLines = new List<string>(5);
        private readonly HashSet<string> validTargetUnitIds = new HashSet<string>();

        private InteractionMode currentMode = InteractionMode.Idle;
        private string selectedHeroUnitId = string.Empty;
        private CombatCardSlot pendingCardSlot;
        private string selectedMoveUnitId = string.Empty;
        private bool isPaused = false;
        private bool isBattleEnding = false;
        private bool rewardGrantedThisBattle = false;
        private Coroutine delayedResultCoroutine;
        private float audioMasterVolume = 1.0f;
        private bool isAudioMuted = false;

        // Runtime Branch / Puzzle Hint overlays
        private GameObject branchOverlayRoot;
        private Button puzzleHintButton;

        private BattleEngine Engine => dispatcher != null ? dispatcher.Engine : null;
        private TeamSide LocalSide => dispatcher != null ? dispatcher.LocalActorSide : TeamSide.Player;
        private TeamSide OpponentSide => LocalSide == TeamSide.Player ? TeamSide.Enemy : TeamSide.Player;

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
            UpgradeCombatGraphics();
            InitializeDialogueOverlay();
            InitializeBattleDispatcher();
            EnsurePuzzleHintButtonIfNeeded();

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
        }

        private void Update()
        {
            if (!isPaused && !isBattleEnding && Time.timeScale > 0f && vfxController != null)
            {
                vfxController.UpdateIdleBreathing(PlayerCells);
                vfxController.UpdateIdleBreathing(EnemyCells);
                RotateActiveSelectionRings();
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
            if (delayedResultCoroutine != null)
            {
                StopCoroutine(delayedResultCoroutine);
                delayedResultCoroutine = null;
            }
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
            Time.timeScale = 1f;
        }

        private void RegisterFallbackCatalogAssets()
        {
            if (FallbackPaladinStats != null) AssetLookupBridge.RegisterHeroes(new[] { FallbackPaladinStats });
            if (FallbackSniperStats != null) AssetLookupBridge.RegisterHeroes(new[] { FallbackSniperStats });
            if (FallbackGoblinStats != null) AssetLookupBridge.RegisterEnemies(new[] { FallbackGoblinStats });
            if (FallbackGoblinKingStats != null) AssetLookupBridge.RegisterEnemies(new[] { FallbackGoblinKingStats });
            if (FallbackTacticalCards != null) AssetLookupBridge.RegisterCards(FallbackTacticalCards);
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
            if (BattleSessionData.CurrentGameMode == GameModeKind.LivePvP &&
                BattleSessionData.ActivePvpRoom != null &&
                BattleSessionData.ActivePvpRoom.Snapshot != null &&
                SignalRPvpClient.Instance != null)
            {
                PlayerSaveDataDto save = JsonSaveService.Load();
                OnlinePvpDispatcher pvp = new OnlinePvpDispatcher(
                    SignalRPvpClient.Instance,
                    BattleSessionData.ActivePvpRoom.RoomCode,
                    save.PlayerId,
                    BattleSessionData.LocalPvpSide,
                    BattleSessionData.ActivePvpRoom.Snapshot);
                dispatcher = pvp;
                dispatcher.OnMatchStateUpdated += HandleMatchStateUpdated;
                dispatcher.OnCommandRejected += HandleCommandRejected;
                pvp.RaiseInitialState(BattleSessionData.ActivePvpRoom.Snapshot);

                if (StageTitleText != null) StageTitleText.text = $"PvP Trực Tuyến (Phòng {BattleSessionData.ActivePvpRoom.RoomCode})";
                if (EnvironmentText != null) EnvironmentText.text = "Môi trường: Đấu Trường Lưới 2×3 & Đột Kích Sân Địch";
                AppendCombatLog("Trận PvP trực tuyến bắt đầu! Đột kích sân đối phương khi hàng tiền tuyến trống!");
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

        private BattleStartConfigDto BuildLocalStartConfig()
        {
            BattleStartConfigDto cfg = new BattleStartConfigDto
            {
                MatchId = Guid.NewGuid().ToString("N"),
                MatchSeed = Environment.TickCount,
                GameMode = BattleSessionData.CurrentGameMode,
                StageId = BattleSessionData.CurrentStageId
            };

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

            if (BattleSessionData.CurrentGameMode == GameModeKind.AsyncArena && BattleSessionData.ActiveArenaOpponent != null)
            {
                cfg.StageName = $"Đấu Đội Hình: {BattleSessionData.ActiveArenaOpponent.Username}";
                cfg.EnvironmentName = "Đấu Trường Bất Đồng Bộ";
                AddPlayerUnitsToConfig(cfg, hasSession);
                if (BattleSessionData.ActiveArenaOpponent.Units != null)
                {
                    for (int i = 0; i < BattleSessionData.ActiveArenaOpponent.Units.Count; i++)
                    {
                        UnitSetupSlotDto src = BattleSessionData.ActiveArenaOpponent.Units[i];
                        cfg.Units.Add(new UnitSetupSlotDto
                        {
                            UnitId = $"ARENA_E_{i}",
                            TemplateId = src.TemplateId,
                            UnitName = src.UnitName,
                            OwnerSide = TeamSide.Enemy,
                            BoardSide = TeamSide.Enemy,
                            Row = src.Row,
                            Col = src.Col,
                            MaxHP = src.MaxHP > 0 ? src.MaxHP : 800,
                            CurrentHP = src.MaxHP > 0 ? src.MaxHP : 800,
                            ATK = src.ATK > 0 ? src.ATK : 55,
                            DEF = src.DEF,
                            APContribution = 0,
                            PassiveId = src.PassiveId,
                            CardIds = src.CardIds != null ? new List<string>(src.CardIds) : new List<string>()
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
            ProcessCombatEventsVisualsAndAudio(events);

            if (Engine != null && Engine.IsBattleEnded && !isBattleEnding)
            {
                bool localWon = Engine.HasWinner && Engine.WinnerSide == LocalSide;
                HandleBattleEnded(localWon);
            }
            RefreshAllUI();
        }

        private void HandleCommandRejected(string err)
        {
            if (!string.IsNullOrEmpty(err))
            {
                SetBannerText(err);
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            }
        }

        private void ProcessCombatEventsVisualsAndAudio(List<CombatEventDto> events)
        {
            if (events == null) return;
            for (int i = 0; i < events.Count; i++)
            {
                CombatEventDto ev = events[i];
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
                    case CombatEventKind.TrueDamage:
                    case CombatEventKind.DamageShield:
                        PlayDamageVfxOnEvent(ev);
                        break;

                    case CombatEventKind.Heal:
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Heal);
                        ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, ev.Text, new Color(0.26f, 0.94f, 0.45f));
                        vfxController?.PlaySupportAura(FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col), ColorHighlightAlly);
                        break;

                    case CombatEventKind.ShieldGain:
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Shield);
                        ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, ev.Text, ColorHitFlashShield);
                        vfxController?.PlaySupportAura(FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col), ColorHitFlashShield);
                        break;

                    case CombatEventKind.StatusText:
                    case CombatEventKind.Miss:
                        ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, ev.Text, new Color(1f, 0.86f, 0.25f));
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
                }
            }
        }

        private void PlayDamageVfxOnEvent(CombatEventDto ev)
        {
            CombatCellSlot targetCell = FindCellForDomainCoord(ev.BoardSide, ev.Row, ev.Col);
            CombatCellSlot sourceCell = null;
            if (!string.IsNullOrEmpty(ev.SourceUnitId) && Engine != null)
            {
                UnitState srcUnit = Engine.Grid.FindUnitById(ev.SourceUnitId);
                if (srcUnit != null)
                {
                    sourceCell = FindCellForDomainCoord(srcUnit.BoardSide, srcUnit.Row, srcUnit.Col);
                    if (srcUnit.TemplateId == "Sniper")
                    {
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Arrow);
                        vfxController?.PlayRangedProjectile(srcUnit.UnitId, sourceCell, targetCell, new Color(0.35f, 1f, 0.68f), true);
                    }
                    else if (srcUnit.TemplateId == "Mage")
                    {
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.FireImpact);
                        vfxController?.PlayRangedProjectile(srcUnit.UnitId, sourceCell, targetCell, new Color(1f, 0.45f, 0.14f), false);
                    }
                    else
                    {
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Slash);
                        vfxController?.PlayMeleeAttack(srcUnit.UnitId, sourceCell, targetCell,
                            srcUnit.OwnerSide == LocalSide ? new Color(1f, 0.85f, 0.25f) : ColorHighlightAttack,
                            srcUnit.IsBoss, srcUnit.TemplateId == "MagmaGolem" || srcUnit.IsBoss);
                    }
                }
            }

            Color flashCol = ev.Kind == CombatEventKind.DamageShield ? ColorHitFlashShield : ColorHitFlashDamage;
            ShowPopupAtCell(ev.BoardSide, ev.Row, ev.Col, ev.Text, flashCol);
            if (targetCell != null && vfxController != null)
            {
                vfxController.PlayHitReaction(targetCell, flashCol, c => ColorCellEmpty, c => Color.white);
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
                }
            }
        }

        private bool IsLocalTurnActive()
        {
            return !isPaused && !isBattleEnding && Engine != null && !Engine.IsBattleEnded && Engine.ActiveSide == LocalSide;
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
            SetBannerText($"[{card.CardName}] ({card.Cost} AP) — Chọn mục tiêu tô sáng (hoặc bấm lại thẻ AoE). {card.Description}");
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
        }

        private void OnGridCellClicked(CombatCellSlot cell)
        {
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
                int cost = (cellUnit.PassiveId == "PASSIVE_SNIPER_LIGHT_STEP" && !cellUnit.HasUsedFreeMoveThisTurn) ? 0 : 1;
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

                dispatcher.SubmitCommand(new CombatCommandDto
                {
                    CommandType = CombatCommandType.MoveOrInvade,
                    ActorSide = LocalSide,
                    CasterUnitId = selectedMoveUnitId,
                    TargetBoardSide = clickedBoard,
                    TargetRow = cell.Row,
                    TargetCol = cell.Column
                });
                ResetPendingInteractionOnly();
                RefreshAllUI();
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
            RefreshAllUI();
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
            bool isMyTurn = Engine.ActiveSide == LocalSide && !Engine.IsBattleEnded;
            if (TurnPhaseText != null)
            {
                if (Engine.IsBattleEnded) TurnPhaseText.text = $"LƯỢT {Engine.TurnNumber} | TRẬN ĐẤU KẾT THÚC";
                else if (isMyTurn) TurnPhaseText.text = $"LƯỢT {Engine.TurnNumber} | PHE TA HÀNH ĐỘNG";
                else TurnPhaseText.text = $"LƯỢT {Engine.TurnNumber} | CHỜ ĐỐI THỦ...";
            }
            if (ApValueText != null)
            {
                float buff = LocalSide == TeamSide.Player ? Engine.PlayerTurnDamageBuff : Engine.EnemyTurnDamageBuff;
                string buffTag = buff > 0f ? $" (+{Mathf.RoundToInt(buff * 100f)}% ATK)" : string.Empty;
                ApValueText.text = isMyTurn ? $"AP: {Engine.CurrentAP} / {Engine.MaxAP}{buffTag}" : "AP: ĐỐI THỦ";
            }
            if (EndTurnButton != null) EndTurnButton.interactable = isMyTurn;
            if (EndTurnButtonText != null) EndTurnButtonText.text = isMyTurn ? "KẾT THÚC LƯỢT" : "CHỜ ĐỐI THỦ...";
            if (TacticalMoveButton != null) TacticalMoveButton.interactable = isMyTurn;
            if (TacticalMoveButtonText != null)
            {
                TacticalMoveButtonText.text = (currentMode == InteractionMode.SelectingMoveUnit || currentMode == InteractionMode.SelectingMoveDestination)
                    ? "HỦY DI CHUYỂN"
                    : "DI CHUYỂN / ĐỘT KÍCH";
            }
            if (PauseButton != null) PauseButton.interactable = !Engine.IsBattleEnded;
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
                    HeroCardsHintText.text = Engine.IsBattleEnded
                        ? "Trận đấu đã kết thúc."
                        : (Engine.ActiveSide == LocalSide ? "Chạm vào 1 tướng phe ta (hoặc tướng đang Đột kích) để mở 3 thẻ" : "Đang diễn ra lượt đối thủ...");
                }
                return;
            }

            if (HeroCardsHintText != null) HeroCardsHintText.gameObject.SetActive(false);
            for (int i = 0; i < HeroCardSlots.Length; i++)
            {
                if (i < hero.CardIds.Count)
                {
                    BindCardSlot(HeroCardSlots[i], hero.CardIds[i], hero.UnitId, false);
                }
                else
                {
                    ClearCardSlot(HeroCardSlots[i]);
                }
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
            slot.Card = null;
            slot.DomainCardId = string.Empty;
            slot.DomainOwnerUnitId = string.Empty;
            slot.IsTactical = false;
            if (slot.CardButton != null) slot.CardButton.gameObject.SetActive(false);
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
                    string invTag = unit.IsInvading ? " ★" : string.Empty;
                    cell.NameText.text = GetShortName(unit.UnitName) + phaseTag + invTag;
                }

                // Reuse PassiveBadgeText for Cross-Grid Invasion Badge OR Enemy Intent Prediction!
                if (cell.PassiveBadgeText != null)
                {
                    if (unit.IsInvading)
                    {
                        cell.PassiveBadgeText.gameObject.SetActive(true);
                        cell.PassiveBadgeText.color = ColorHighlightInvade;
                        cell.PassiveBadgeText.text = "ĐỘT KÍCH +25%";
                    }
                    else if (unit.OwnerSide != LocalSide && !Engine.IsPvpMode)
                    {
                        EnemyIntentDto intent = FindIntentForUnit(unit.UnitId);
                        if (intent != null)
                        {
                            cell.PassiveBadgeText.gameObject.SetActive(true);
                            cell.PassiveBadgeText.color = intent.IsBlast ? new Color(1f, 0.52f, 0.20f) : new Color(1f, 0.85f, 0.35f);
                            cell.PassiveBadgeText.text = intent.SummaryText;
                        }
                        else
                        {
                            cell.PassiveBadgeText.gameObject.SetActive(false);
                        }
                    }
                    else
                    {
                        cell.PassiveBadgeText.gameObject.SetActive(false);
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

            if (currentMode == InteractionMode.SelectingCardTarget && hasLiving && validTargetUnitIds.Contains(unit.UnitId))
            {
                highlight = true;
                hColor = unit.OwnerSide == LocalSide ? ColorHighlightAlly : ColorHighlightAttack;
            }
            else if (currentMode == InteractionMode.SelectingMoveUnit && hasLiving && unit.OwnerSide == LocalSide && !unit.Statuses.IsStunned() && !Engine.Grid.IsUnitRooted(unit))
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
                string actedPrefix = unit.HasActedSkillThisTurn ? "ĐÃ ĐÁNH ✓ | " : string.Empty;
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
                cell.SpawnedStatusIcons.Add(Instantiate(StatusIconPrefab, cell.StatusIconsContainer));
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

        private void RefreshCardSlots(CombatCardSlot[] slots)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                CombatCardSlot slot = slots[i];
                if (slot == null || string.IsNullOrEmpty(slot.DomainCardId)) continue;
                CardDefinition def = GameCatalog.GetCard(slot.DomainCardId);
                if (def == null) continue;

                bool isSelected = currentMode == InteractionMode.SelectingCardTarget && pendingCardSlot == slot;
                bool playable = IsCardCurrentlyPlayable(slot, out string lockReason);

                if (slot.CardButton != null) slot.CardButton.interactable = !Engine.IsBattleEnded;
                if (slot.BackgroundImage != null)
                {
                    slot.BackgroundImage.color = isSelected ? ColorCardSelected : (!playable ? ColorCardDisabled : (slot.IsTactical ? ColorCardReadyTactical : ColorCardReadyHero));
                }
                if (slot.BorderHighlightImage != null) slot.BorderHighlightImage.gameObject.SetActive(isSelected);

                UnitState owner = Engine.Grid.FindUnitById(slot.DomainOwnerUnitId);
                if (slot.HeaderTagText != null) slot.HeaderTagText.text = slot.IsTactical ? "CHIẾN THUẬT • BỔ TRỢ" : $"{GetShortName(owner?.UnitName)} • {def.CardType}";
                if (slot.CostText != null)
                {
                    slot.CostText.text = $"{def.Cost} AP";
                    slot.CostText.color = Engine.CurrentAP >= def.Cost ? new Color(1f, 0.9f, 0.25f) : new Color(1f, 0.35f, 0.35f);
                }

                int curCd = slot.IsTactical ? Engine.GetTacticalCooldown(def.CardId) : (owner != null ? owner.GetCooldown(def.CardId) : 0);
                if (slot.CooldownText != null) slot.CooldownText.text = curCd > 0 ? $"HỒI {curCd}L" : $"CD {def.Cooldown}L";
                if (slot.TitleText != null) slot.TitleText.text = def.CardName;
                if (slot.StatsLineText != null) slot.StatsLineText.text = $"{def.TargetRange} | {(def.DamageMultiplier > 0 ? $"{Mathf.RoundToInt(def.DamageMultiplier * 100f)}% ATK" : "Hỗ Trợ")}";
                if (slot.DescriptionText != null) slot.DescriptionText.text = def.Description;
                if (slot.ArtworkImage != null && slot.Card != null && slot.Card.CardArtwork != null)
                {
                    slot.ArtworkImage.gameObject.SetActive(true);
                    slot.ArtworkImage.sprite = slot.Card.CardArtwork;
                    slot.ArtworkImage.preserveAspect = true;
                }
                if (slot.OverlayObject != null) slot.OverlayObject.SetActive(!playable);
                if (slot.OverlayText != null) slot.OverlayText.text = playable ? string.Empty : lockReason;
            }
        }

        private bool IsCardCurrentlyPlayable(CombatCardSlot slot, out string reason)
        {
            reason = string.Empty;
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
                int cd = Engine.GetTacticalCooldown(def.CardId);
                if (cd > 0) { reason = $"HỒI {cd}L"; return false; }
            }

            if (Engine.CurrentAP < def.Cost) { reason = $"THIẾU AP ({def.Cost})"; return false; }
            return true;
        }

        private void HandleBattleEnded(bool localWon)
        {
            if (isBattleEnding) return;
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

                    if ((BattleSessionData.CurrentStageId == "STAGE_4" || BattleSessionData.CurrentStageId == "STAGE_6B") && AureliaApiClient.Instance != null)
                    {
                        AureliaApiClient.Instance.SubmitLeaderboardScore("LOW_TURNS", Engine.TurnNumber, $"{BattleSessionData.CurrentStageId} ({Engine.TurnNumber} lượt)");
                    }
                }
                else if (BattleSessionData.CurrentGameMode == GameModeKind.Puzzle)
                {
                    gold = 150;
                    diamonds = 20;
                    JsonSaveService.RecordPuzzleSolved(BattleSessionData.CurrentPuzzleId);
                    PlayerCurrencyStore.AddCurrency(gold, diamonds);
                }
                else if (BattleSessionData.CurrentGameMode == GameModeKind.AsyncArena || BattleSessionData.CurrentGameMode == GameModeKind.LivePvP)
                {
                    gold = 350;
                    diamonds = 30;
                    PlayerSaveDataDto save = JsonSaveService.Load();
                    save.PvpWins++;
                    save.PvpMatches++;
                    JsonSaveService.Save(save);
                    PlayerCurrencyStore.AddCurrency(gold, diamonds);
                    AureliaApiClient.Instance?.SubmitLeaderboardScore("PVP_WINS", save.PvpWins, save.ActiveTitle);
                }
            }
            else if (!localWon && (BattleSessionData.CurrentGameMode == GameModeKind.AsyncArena || BattleSessionData.CurrentGameMode == GameModeKind.LivePvP))
            {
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

            StageDefinitionDto nextStage = ResolveNextCampaignStage();
            if (NextStageButton != null)
            {
                NextStageButton.gameObject.SetActive(localWon && BattleSessionData.CurrentGameMode == GameModeKind.Campaign && nextStage != null);
            }

            if (ResultTitleText != null)
            {
                ResultTitleText.text = localWon ? "CHIẾN THẮNG!" : "THẤT BẠI...";
                ResultTitleText.color = localWon ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.38f, 0.38f);
            }

            if (ResultDescText != null)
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
            for (int i = 0; i < all.Count; i++)
            {
                StageDefinitionDto s = all[i];
                if (s.StageId != BattleSessionData.CurrentStageId &&
                    !save.ClearedStageIds.Contains(s.StageId) &&
                    StoryCatalog.IsStageUnlocked(s, save))
                {
                    return s;
                }
            }
            return null;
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
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                branchOverlayRoot = new GameObject("Act3BranchModal", typeof(RectTransform), typeof(Image));
                branchOverlayRoot.transform.SetParent(transform, false);
                RectTransform rt = branchOverlayRoot.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                branchOverlayRoot.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.90f);

                GameObject card = new GameObject("Panel", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(branchOverlayRoot.transform, false);
                RectTransform crt = card.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.12f, 0.20f); crt.anchorMax = new Vector2(0.88f, 0.80f);
                crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
                card.GetComponent<Image>().color = new Color(0.10f, 0.14f, 0.22f, 0.98f);

                CreateSimpleText("Title", card.transform, font, 30, new Color(1f, 0.82f, 0.25f), new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.94f))
                    .text = "NGÃ RẼ ĐỊNH MỆNH — CHỌN NHÁNH CHƯƠNG 3";
                CreateSimpleText("Desc", card.transform, font, 21, Color.white, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.76f))
                    .text = "Sự thật về Lò Thái Dương đã phơi bày! Bạn sẽ nghe lệnh Tổng Giám Mục Solarius để giữ ánh sáng cho thủ đô, hay liên minh với Vua Krag'thar (mở khóa Vua Goblin vào đội hình!) để lật đổ Giáo Hội?";

                Button btnA = CreateSimpleButton("BranchA", card.transform, font, "NHÁNH 3A: PHỤC TÙNG GIÁO HỘI", new Color(0.60f, 0.24f, 0.24f), new Vector2(0.06f, 0.10f), new Vector2(0.48f, 0.34f));
                btnA.onClick.AddListener(() =>
                {
                    JsonSaveService.ChooseAct3Branch(Act3BranchKind.SubmitToChurch);
                    branchOverlayRoot.SetActive(false);
                    onChosen?.Invoke();
                });

                Button btnB = CreateSimpleButton("BranchB", card.transform, font, "NHÁNH 3B: LIÊN MINH ASH-KIN (+VUA GOBLIN)", new Color(0.18f, 0.56f, 0.36f), new Vector2(0.52f, 0.10f), new Vector2(0.94f, 0.34f));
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
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            puzzleHintButton = CreateSimpleButton("PuzzleHintBtn", transform, font, "GỢI Ý (-1 VÉ)", new Color(0.70f, 0.48f, 0.14f), new Vector2(0.38f, 0.84f), new Vector2(0.56f, 0.90f));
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
            bool isEclipse = BattleSessionData.CurrentGameMode == GameModeKind.LivePvP ||
                             BattleSessionData.CurrentGameMode == GameModeKind.AsyncArena ||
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

            if (TacticalMoveButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(TacticalMoveButton.GetComponent<Image>(), DarkFantasyFrameStyle.ArcaneBlueButton);
            }
            if (EndTurnButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(EndTurnButton.GetComponent<Image>(), DarkFantasyFrameStyle.GoldActionButton, false, true);
            }
            if (PauseButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(PauseButton.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);
            }
            if (ResultModal != null)
            {
                Transform rc = ResultModal.transform.Find("ResultCard");
                if (rc != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(rc.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);
            }
            if (PauseModal != null)
            {
                Transform pc = PauseModal.transform.Find("PauseCard");
                if (pc != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(pc.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);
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
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                if (slots[i].BackgroundImage != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(slots[i].BackgroundImage, style, true);
                }
                if (slots[i].BorderHighlightImage != null)
                {
                    AureliaGraphicsUpgrader.ApplyGoldSheenMaterial(slots[i].BorderHighlightImage, 0.35f);
                }
            }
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
            }
        }

        private void RotateActiveSelectionRings()
        {
            if (PlayerCells == null) return;
            float deltaRot = 36f * Time.deltaTime;
            for (int i = 0; i < PlayerCells.Length; i++)
            {
                CombatCellSlot cell = PlayerCells[i];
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

        private void ShowPopupAtCell(TeamSide boardSide, int row, int col, string text, Color color)
        {
            CombatCellSlot cell = FindCellForDomainCoord(boardSide, row, col);
            if (cell == null || string.IsNullOrEmpty(text)) return;
            if (FloatingTextManager.Instance != null && cell.UnitVisualRoot != null)
            {
                FloatingTextManager.Instance.ShowText(text, cell.UnitVisualRoot.position, FloatingTextManager.TextColorType.StatusInfo);
            }
            else if (cell.FloatingPopupText != null)
            {
                if (cell.PopupCoroutine != null) StopCoroutine(cell.PopupCoroutine);
                cell.PopupCoroutine = StartCoroutine(AnimatePopup(cell, text, color));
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
            if (unit.TemplateId == "ENEMY_GOBLIN_SHAMAN") return new Color(0.85f, 0.55f, 1f, 1f);
            if (unit.TemplateId == "ENEMY_GOBLIN_GUARD") return new Color(0.65f, 0.85f, 1f, 1f);
            return Color.white;
        }

        private float ResolveFacingScaleX(UnitState unit)
        {
            if (unit.OwnerSide == LocalSide)
            {
                bool flip = unit.TemplateId == "Sniper" || unit.TemplateId == "Mage" || unit.TemplateId == "Assassin";
                return flip ? -1f : 1f;
            }
            return unit.IsBoss ? 1f : -1f;
        }

        private static string GetShortName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return "Đơn vị";
            int idx = fullName.IndexOf('(');
            if (idx > 0) return fullName.Substring(0, idx).Trim();
            return fullName.Length > 14 ? fullName.Substring(0, 14) : fullName;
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
            combatLogLines.Add("• " + line);
            while (combatLogLines.Count > 3) combatLogLines.RemoveAt(0);
            if (CombatLogHistoryText != null) CombatLogHistoryText.text = string.Join("\n", combatLogLines);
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
            isPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (paused) { CancelPendingSelection(false); UpdatePauseMuteButtonUI(); }
            if (PauseModal != null)
            {
                PauseModal.SetActive(paused);
                if (paused) PauseModal.transform.SetAsLastSibling();
            }
        }

        private void LoadTargetSceneUnpaused(string sceneName)
        {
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
