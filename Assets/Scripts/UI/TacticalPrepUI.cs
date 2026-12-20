using System;
using System.Collections.Generic;
using Aurelia.Core;
using Aurelia.UnityClient;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Antigravity.UI
{
    public class TacticalPrepUI : MonoBehaviour
    {
        [Serializable]
        public class AlliedGridSlotUI
        {
            public int Row;
            public int Column;
            public Button SlotButton;
            public Button RemoveButton;
            public Image Background;
            public Image PortraitImage;
            public Text CoordText;
            public Text HeroNameText;
            public Text APBadgeText;
            public PrepDraggableHero DragHandler;
        }

        [Serializable]
        public class EnemyGridSlotUI
        {
            public int Row;
            public int Column;
            public Image Background;
            public Image PortraitImage;
            public Text CoordText;
            public Text EnemyNameText;
            public Text StatsText;
            public Text BossBadgeText;
            [SerializeField] public GameObject BossBadgeRoot;
        }

        [Serializable]
        public class RosterHeroItemUI
        {
            public Button CardButton;
            public Image Background;
            public Image PortraitImage;
            public Text NameText;
            public Text StatsText;
            public Text PassiveText;
            public Text StatusBadgeText;
            public PrepDraggableHero DragHandler;
        }

        [Serializable]
        public class TacticalCardItemUI
        {
            public Button CardButton;
            public Image Background;
            public Text NameText;
            public Text CostCooldownText;
            public Text DescText;
            public Text SelectedBadgeText;
            [NonSerialized] public GameObject ArtworkThumbFrame;
            [NonSerialized] public Image ArtworkThumbImage;
            [NonSerialized] public bool HasInitializedArtworkLayout;
        }

        [Header("Data Assets")]
        public List<CharacterStats> AvailableHeroes = new List<CharacterStats>();
        public List<CardData> AvailableTacticalCards = new List<CardData>();
        public EnemyStats GoblinStats;
        public EnemyStats GoblinKingStats;

        [Header("Top Bar (Stage & Environment)")]
        public Button BackToLobbyButton;
        public Button Stage1Button;
        public Button Stage2Button;
        public Image Stage1ButtonBackground;
        public Image Stage2ButtonBackground;
        public Text EnvironmentNameText;
        public Text EnvironmentDescText;

        [Header("Grids (2x3 Allied & Enemy)")]
        public List<AlliedGridSlotUI> AlliedSlots = new List<AlliedGridSlotUI>();
        public List<EnemyGridSlotUI> EnemySlots = new List<EnemyGridSlotUI>();

        [Header("Bottom Panels (Roster, Tactical Deck & Summary)")]
        public List<RosterHeroItemUI> RosterItems = new List<RosterHeroItemUI>();
        public List<TacticalCardItemUI> TacticalItems = new List<TacticalCardItemUI>();
        public Text HeroCountText;
        public Text TotalAPText;
        public Text TacticalCountText;
        public Text HintText;
        public Button StartBattleButton;
        public Text StartBattleButtonLabel;

        [Header("Scene Navigation")]
        public string MainMenuSceneName = "MainMenuScene";
        public string CombatSceneName = "CombatScene";

        private readonly CharacterStats[,] playerGrid = new CharacterStats[BattleSessionData.Rows, BattleSessionData.Cols];
        private readonly List<CardData> selectedTacticalCards = new List<CardData>();
        private readonly List<EnemySpawnData> currentEnemySpawns = new List<EnemySpawnData>();
        private readonly List<StageEnemySpawnDto> currentTowerPreviewDefs = new List<StageEnemySpawnDto>();

        private int currentStageIndex = 0;
        private string currentStageName = "Ải 1: Tiền Đồn Goblin";
        private string currentEnvName = "Bình nguyên quang đãng";
        private string currentEnvDesc = "Không có hiệu ứng môi trường đặc biệt.";

        private CharacterStats selectedRosterHero = null;
        private int selectedGridRow = -1;
        private int selectedGridCol = -1;

        private readonly Color slotEmptyColor = new Color(0.09f, 0.13f, 0.20f, 0.92f);
        private readonly Color slotOccupiedColor = new Color(0.12f, 0.25f, 0.32f, 0.96f);
        private readonly Color slotSelectedColor = new Color(0.12f, 0.45f, 0.58f, 1.0f);
        private readonly Color enemyEmptyColor = new Color(0.12f, 0.08f, 0.11f, 0.72f);
        private readonly Color enemyOccupiedColor = new Color(0.28f, 0.10f, 0.14f, 0.95f);
        private readonly Color enemyBossColor = new Color(0.40f, 0.11f, 0.16f, 0.98f);
        private readonly Color rosterNormalColor = new Color(0.11f, 0.16f, 0.24f, 0.95f);
        private readonly Color rosterSelectedColor = new Color(0.14f, 0.40f, 0.54f, 1.0f);
        private readonly Color rosterDeployedColor = new Color(0.08f, 0.10f, 0.14f, 0.65f);
        private readonly Color tacticalNormalColor = new Color(0.106f, 0.141f, 0.204f, 0.96f);   // #1B2434
        private readonly Color tacticalSelectedColor = new Color(0.137f, 0.369f, 0.318f, 1.0f);  // Muted emerald tint

        private ArenaAtmosphereController prepAtmosphere;
        private Image prepBackdropImg;
        private CharacterStats runtimeGoblinKingAlly;
        private int rosterPageOffset = 0;
        private Button rosterPageToggleButton;
        private Text rosterPageToggleLabel;

        private void Start()
        {
            ProceduralAudioManager.EnsureExists();
            AssetLookupBridge.RegisterHeroes(AvailableHeroes);
            AssetLookupBridge.RegisterEnemies(new[] { GoblinStats, GoblinKingStats });
            AssetLookupBridge.RegisterCards(AvailableTacticalCards);
            FilterAvailableHeroesBySave();
            InjectUnlockedGoblinKingAllyIfEligible();
            EnsureRosterPagerIfNeeded();
            BindListeners();
            InitializeFormationState();
            SyncStageFromSession();
            UpgradePrepGraphics();
            EnsureTacticalCardThumbnails();
            RefreshAllUI();
        }

        private void OnDestroy()
        {
            if (runtimeGoblinKingAlly != null)
            {
                Destroy(runtimeGoblinKingAlly);
                runtimeGoblinKingAlly = null;
            }
        }

        private void FilterAvailableHeroesBySave()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            if (save == null || save.UnlockedHeroIds == null || save.UnlockedHeroIds.Count == 0) return;

            List<CharacterStats> unlockedOnly = new List<CharacterStats>();
            for (int i = 0; i < AvailableHeroes.Count; i++)
            {
                CharacterStats h = AvailableHeroes[i];
                if (h == null) continue;
                string key = !string.IsNullOrEmpty(h.CharacterID) ? h.CharacterID : h.name;
                if (save.UnlockedHeroIds.Contains(key))
                {
                    unlockedOnly.Add(h);
                }
            }

            if (unlockedOnly.Count > 0)
            {
                AvailableHeroes.Clear();
                AvailableHeroes.AddRange(unlockedOnly);
            }
        }

        private void EnsureRosterPagerIfNeeded()
        {
            if (AvailableHeroes.Count <= RosterItems.Count)
            {
                rosterPageOffset = 0;
                if (rosterPageToggleButton != null) rosterPageToggleButton.gameObject.SetActive(false);
                return;
            }

            if (rosterPageToggleButton == null)
            {
                Transform safeRoot = transform.Find("SafeAreaContainer") ?? transform.Find("SafeAreaRoot") ?? transform;
                Transform rosterPanel = safeRoot.Find("BottomSection/HeroRosterPanel") ?? safeRoot.Find("HeroRosterPanel");
                if (rosterPanel == null) return;

                Font f = ResolvePrepFont();

                GameObject btnGo = new GameObject("RosterPageToggleButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(rosterPanel, false);
                RectTransform rt = btnGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.68f, 0.845f);
                rt.anchorMax = new Vector2(0.985f, 0.975f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                AureliaGraphicsUpgrader.ApplyBeveledFrame(btnGo.GetComponent<Image>(), DarkFantasyFrameStyle.ArcaneBlueButton, false);

                GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                lblGo.transform.SetParent(btnGo.transform, false);
                RectTransform lrt = lblGo.GetComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;

                Text lbl = lblGo.GetComponent<Text>();
                lbl.font = f;
                lbl.color = Color.white;
                AureliaGraphicsUpgrader.ApplyTypographyRange(lbl, 13, 16, FontStyle.Bold, false);
                lbl.alignment = TextAnchor.MiddleCenter;
                lbl.raycastTarget = false;

                rosterPageToggleButton = btnGo.GetComponent<Button>();
                rosterPageToggleLabel = lbl;
                AureliaGraphicsUpgrader.ApplyButtonTheme(rosterPageToggleButton, ButtonTone.Secondary);
                rosterPageToggleButton.onClick.AddListener(ToggleRosterPage);
            }

            rosterPageToggleButton.gameObject.SetActive(true);
            UpdateRosterPagerLabel();
        }

        private void ToggleRosterPage()
        {
            int maxOffset = Mathf.Max(0, AvailableHeroes.Count - RosterItems.Count);
            rosterPageOffset = rosterPageOffset == 0 ? maxOffset : 0;
            UpdateRosterPagerLabel();
            RefreshRosterUI();
        }

        private void UpdateRosterPagerLabel()
        {
            if (rosterPageToggleLabel == null) return;
            rosterPageToggleLabel.text = rosterPageOffset == 0
                ? $"XEM THÊM ({AvailableHeroes.Count}) >"
                : "< TRANG ĐẦU";
        }

        private void UpgradePrepGraphics()
        {
            Transform safeRoot = transform.Find("SafeAreaContainer") ?? transform.Find("SafeAreaRoot") ?? transform;
            Transform bgTr = transform.Find("DarkBackground") ?? safeRoot.Find("DarkBackground");
            if (bgTr != null) prepBackdropImg = bgTr.GetComponent<Image>();

            foreach (string panelPath in new[] { "EnvironmentPanel", "BattlefieldSection", "BottomSection/HeroRosterPanel", "BottomSection/TacticalDeckPanel", "HeroRosterPanel", "TacticalDeckPanel", "TopBar" })
            {
                Transform pt = safeRoot.Find(panelPath);
                if (pt != null)
                {
                    Image pImg = pt.GetComponent<Image>();
                    if (pImg != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(pImg, DarkFantasyFrameStyle.ObsidianPanel, false);
                }
            }

            AureliaGraphicsUpgrader.ApplyButtonTheme(StartBattleButton, ButtonTone.Primary, true);
            AureliaGraphicsUpgrader.ApplyButtonTheme(BackToLobbyButton, ButtonTone.Secondary);

            // Chỉnh dịu các nhãn chữ trên màn Chuẩn Bị (giảm neon cyan/xanh lá gắt) & áp thang 5 cấp cỡ chữ
            if (EnvironmentNameText != null)
            {
                EnvironmentNameText.color = AureliaGraphicsUpgrader.ColorTextAccentBlue;
                AureliaGraphicsUpgrader.ApplyTypographyRange(EnvironmentNameText, 15, 18, FontStyle.Bold, false);
            }
            if (EnvironmentDescText != null)
            {
                EnvironmentDescText.color = AureliaGraphicsUpgrader.ColorTextSecondary;
                AureliaGraphicsUpgrader.ApplyTypographyRange(EnvironmentDescText, 13, 15, FontStyle.Normal, false);
            }
            if (HeroCountText != null)
            {
                HeroCountText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
                AureliaGraphicsUpgrader.ApplyTypographyRange(HeroCountText, 15, 18, FontStyle.Bold, false);
            }
            if (TotalAPText != null)
            {
                TotalAPText.color = AureliaGraphicsUpgrader.ColorTextAccentBlue;
                AureliaGraphicsUpgrader.ApplyTypographyRange(TotalAPText, 17, 20, FontStyle.Bold, false);
            }
            if (TacticalCountText != null)
            {
                TacticalCountText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
                AureliaGraphicsUpgrader.ApplyTypographyRange(TacticalCountText, 15, 18, FontStyle.Bold, false);
            }
            if (HintText != null)
            {
                HintText.color = AureliaGraphicsUpgrader.ColorTextSecondary;
                AureliaGraphicsUpgrader.ApplyTypographyRange(HintText, 13, 15, FontStyle.Normal, false);
            }
            if (StartBattleButtonLabel != null)
            {
                AureliaGraphicsUpgrader.ApplyTypographyRange(StartBattleButtonLabel, 18, 22, FontStyle.Bold, false);
            }

            for (int i = 0; i < AlliedSlots.Count; i++)
            {
                AlliedGridSlotUI slot = AlliedSlots[i];
                if (slot == null) continue;
                if (slot.Background != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(slot.Background, DarkFantasyFrameStyle.GridSlotFrame, true);
                }
                AureliaGraphicsUpgrader.ApplyTypographyTier(slot.CoordText, TypographyTier.Tier5_CellMicroLabel, true);
                AureliaGraphicsUpgrader.ApplyTypographyRange(slot.HeroNameText, 13, 16, FontStyle.Bold, true, 1.1f);
                AureliaGraphicsUpgrader.ApplyTypographyTier(slot.APBadgeText, TypographyTier.Tier5_CellMicroLabel, true);
            }
            for (int i = 0; i < EnemySlots.Count; i++)
            {
                EnemyGridSlotUI slot = EnemySlots[i];
                if (slot == null) continue;
                if (slot.Background != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(slot.Background, DarkFantasyFrameStyle.GridSlotFrame, true);
                }
                AureliaGraphicsUpgrader.ApplyTypographyTier(slot.CoordText, TypographyTier.Tier5_CellMicroLabel, true);
                AureliaGraphicsUpgrader.ApplyTypographyRange(slot.EnemyNameText, 13, 16, FontStyle.Bold, true, 1.1f);
                AureliaGraphicsUpgrader.ApplyTypographyRange(slot.StatsText, 13, 15, FontStyle.Normal, true, 1.0f);
                AureliaGraphicsUpgrader.ApplyTypographyTier(slot.BossBadgeText, TypographyTier.Tier5_CellMicroLabel, true);
            }
            for (int i = 0; i < RosterItems.Count; i++)
            {
                RosterHeroItemUI item = RosterItems[i];
                if (item == null) continue;
                if (item.Background != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(item.Background, DarkFantasyFrameStyle.HeroCardFrame, true);
                }
                AureliaGraphicsUpgrader.ApplyTypographyRange(item.NameText, 13, 16, FontStyle.Bold, false);
                AureliaGraphicsUpgrader.ApplyTypographyTier(item.StatsText, TypographyTier.Tier5_CellMicroLabel, false);
                AureliaGraphicsUpgrader.ApplyTypographyRange(item.PassiveText, 11, 14, FontStyle.Normal, false);
                AureliaGraphicsUpgrader.ApplyTypographyTier(item.StatusBadgeText, TypographyTier.Tier5_CellMicroLabel, true);
            }
            for (int i = 0; i < TacticalItems.Count; i++)
            {
                if (TacticalItems[i]?.Background != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(TacticalItems[i].Background, DarkFantasyFrameStyle.TacticalCardFrame, true);
                }
            }

            ApplyPrepBackdropTheme();
        }

        private Font ResolvePrepFont()
        {
            if (HeroCountText != null && HeroCountText.font != null) return HeroCountText.font;
            if (HintText != null && HintText.font != null) return HintText.font;
            if (EnvironmentNameText != null && EnvironmentNameText.font != null) return EnvironmentNameText.font;
            Font loaded = Resources.Load<Font>("Fonts/LiberationSans") ?? Resources.Load<Font>("LiberationSans");
            if (loaded != null) return loaded;
            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 16);
        }

        private void ApplyPrepBackdropTheme()
        {
            if (prepBackdropImg == null) return;
            if (BattleSessionData.IsTowerRunActive && BattleSessionData.CurrentGameMode == GameModeKind.Tower)
            {
                TowerFloorDefinitionDto floor = TowerAndRelicCatalog.GetTowerFloor(BattleSessionData.CurrentTowerFloor);
                ArenaTheme towerTheme = (floor != null && floor.FloorNumber >= 5)
                    ? ArenaTheme.EclipseSanctum
                    : ((floor != null && (floor.IsBossFloor || floor.InitialEnemyLavaCells.Count > 0)) ? ArenaTheme.MagmaCitadel : ArenaTheme.AshPlains);
                AureliaGraphicsUpgrader.ApplyArenaBackdrop(prepBackdropImg, towerTheme);
                prepAtmosphere = AureliaGraphicsUpgrader.AttachAtmosphere(prepBackdropImg.transform, towerTheme, 24, false);
                return;
            }
            StageDefinitionDto stage = StoryCatalog.GetStage(BattleSessionData.CurrentStageId);
            bool isEclipse = stage != null && stage.ActNumber >= 3;
            bool isFire = currentStageIndex == 1 || (stage != null && stage.HasFireEnvironment);
            ArenaTheme theme = isEclipse ? ArenaTheme.EclipseSanctum : (isFire ? ArenaTheme.MagmaCitadel : ArenaTheme.AshPlains);
            AureliaGraphicsUpgrader.ApplyArenaBackdrop(prepBackdropImg, theme);
            prepAtmosphere = AureliaGraphicsUpgrader.AttachAtmosphere(prepBackdropImg.transform, theme, 24, false);
        }

        private void InjectUnlockedGoblinKingAllyIfEligible()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            if (save == null || !save.UnlockedGoblinKingAlly) return;
            if (save.UnlockedHeroIds != null && !save.UnlockedHeroIds.Contains("GoblinKingAlly")) return;
            foreach (CharacterStats h in AvailableHeroes)
            {
                if (h != null && h.CharacterID == "GoblinKingAlly") return;
            }
            if (GoblinKingStats == null) return;

            runtimeGoblinKingAlly = ScriptableObject.CreateInstance<CharacterStats>();
            runtimeGoblinKingAlly.name = "GoblinKingAlly_Runtime";
            runtimeGoblinKingAlly.CharacterID = "GoblinKingAlly";
            runtimeGoblinKingAlly.CharacterName = "Vua Krag'thar (Liên Minh)";
            runtimeGoblinKingAlly.Portrait = GoblinKingStats.Portrait;
            runtimeGoblinKingAlly.FullBody = GoblinKingStats.FullBody;
            runtimeGoblinKingAlly.BaseHP = 1600;
            runtimeGoblinKingAlly.BaseATK = 85;
            runtimeGoblinKingAlly.BaseDEF = 45;
            runtimeGoblinKingAlly.APContribution = 4;
            runtimeGoblinKingAlly.PassiveID = "PASSIVE_GOBLIN_ROYAL_VOW";
            runtimeGoblinKingAlly.PassiveName = "Lời Thề Tro Tàn";
            runtimeGoblinKingAlly.PassiveDescription = "Khi Đột kích hoặc đứng Tiền tuyến, hồi 40 HP đầu lượt.";
            AvailableHeroes.Add(runtimeGoblinKingAlly);
            AssetLookupBridge.RegisterHeroes(new[] { runtimeGoblinKingAlly });
        }

        private void SyncStageFromSession()
        {
            currentTowerPreviewDefs.Clear();
            if (BattleSessionData.IsTowerRunActive && BattleSessionData.CurrentGameMode == GameModeKind.Tower)
            {
                TowerFloorDefinitionDto floor = TowerAndRelicCatalog.GetTowerFloor(BattleSessionData.CurrentTowerFloor);
                if (floor != null)
                {
                    currentStageIndex = (floor.IsBossFloor || floor.InitialEnemyLavaCells.Count > 0) ? 1 : 0;
                    currentStageName = $"LEO THÁP - TẦNG {floor.FloorNumber}/{TowerAndRelicCatalog.MaxFloors}: {floor.Title}";
                    currentEnvName = currentStageName;
                    string relicSummary = BuildOwnedRelicsSummaryLine();
                    string baseDesc = $"{floor.Subtitle} (Thưởng: +{floor.RewardGold}V, +{floor.RewardDiamonds}KC)";
                    currentEnvDesc = string.IsNullOrEmpty(relicSummary) ? baseDesc : $"{baseDesc} | {relicSummary}";

                    currentEnemySpawns.Clear();
                    if (floor.EnemySpawns != null)
                    {
                        for (int i = 0; i < floor.EnemySpawns.Count; i++)
                        {
                            StageEnemySpawnDto e = floor.EnemySpawns[i];
                            if (e == null) continue;
                            currentTowerPreviewDefs.Add(e);
                            EnemyDefinition edef = GameCatalog.GetEnemy(e.EnemyId);
                            bool isBoss = edef != null && edef.IsBoss;
                            EnemyStats stats = AssetLookupBridge.GetEnemy(e.EnemyId) ?? (isBoss ? GoblinKingStats : GoblinStats);
                            if (stats != null) currentEnemySpawns.Add(new EnemySpawnData(stats, e.Row, e.Col));
                        }
                    }
                    return;
                }
            }

            if (BattleSessionData.CurrentGameMode == GameModeKind.Campaign && !string.IsNullOrEmpty(BattleSessionData.CurrentStageId))
            {
                StageDefinitionDto stage = StoryCatalog.GetStage(BattleSessionData.CurrentStageId);
                if (stage != null)
                {
                    currentStageIndex = stage.HasFireEnvironment ? 1 : 0;
                    currentStageName = stage.StageTitle;
                    currentEnvName = stage.EnvironmentName;
                    currentEnvDesc = stage.EnvironmentDescription;
                    currentEnemySpawns.Clear();
                    for (int i = 0; i < stage.Enemies.Count; i++)
                    {
                        StageEnemySpawnDto e = stage.Enemies[i];
                        EnemyStats stats = e.EnemyId == "BOSS_GOBLIN_KING" ? GoblinKingStats : GoblinStats;
                        if (stats != null) currentEnemySpawns.Add(new EnemySpawnData(stats, e.Row, e.Col));
                    }
                    return;
                }
            }
            SelectStage(BattleSessionData.HasValidSetup() ? BattleSessionData.StageIndex : 0);
        }

        private static string BuildOwnedRelicsSummaryLine()
        {
            List<string> ids = BattleSessionData.ActiveTowerRelicIds;
            if (ids == null || ids.Count == 0) return string.Empty;
            List<string> names = new List<string>(ids.Count);
            for (int i = 0; i < ids.Count; i++)
            {
                RelicDefinitionDto def = TowerAndRelicCatalog.GetRelic(ids[i]);
                names.Add(def != null ? def.Name : ids[i]);
            }
            return $"Di Vật ({names.Count}): {string.Join(", ", names)}";
        }

        private void BindListeners()
        {
            if (BackToLobbyButton != null)
            {
                BackToLobbyButton.onClick.AddListener(OnBackToLobbyClicked);
            }

            if (Stage1Button != null)
            {
                Stage1Button.onClick.AddListener(() => SelectStage(0));
            }

            if (Stage2Button != null)
            {
                Stage2Button.onClick.AddListener(() => SelectStage(1));
            }

            if (StartBattleButton != null)
            {
                StartBattleButton.onClick.AddListener(OnStartBattleClicked);
            }

            for (int i = 0; i < AlliedSlots.Count; i++)
            {
                AlliedGridSlotUI slot = AlliedSlots[i];
                if (slot == null) continue;
                int r = slot.Row;
                int c = slot.Column;

                if (slot.SlotButton != null)
                {
                    slot.SlotButton.onClick.AddListener(() => OnAlliedSlotClicked(r, c));
                }

                if (slot.RemoveButton != null)
                {
                    slot.RemoveButton.onClick.AddListener(() => OnRemoveSlotClicked(r, c));
                }

                if (slot.DragHandler != null)
                {
                    slot.DragHandler.Kind = PrepDragSourceKind.GridSlot;
                    slot.DragHandler.Row = r;
                    slot.DragHandler.Column = c;
                    slot.DragHandler.OwnerUI = this;
                }
            }

            for (int i = 0; i < RosterItems.Count; i++)
            {
                RosterHeroItemUI item = RosterItems[i];
                if (item == null) continue;
                int idx = i;

                if (item.CardButton != null)
                {
                    item.CardButton.onClick.AddListener(() => OnRosterCardClicked(idx));
                }

                if (item.DragHandler != null)
                {
                    item.DragHandler.Kind = PrepDragSourceKind.RosterCard;
                    item.DragHandler.OwnerUI = this;
                }
            }

            for (int i = 0; i < TacticalItems.Count; i++)
            {
                TacticalCardItemUI item = TacticalItems[i];
                if (item == null) continue;
                int idx = i;

                if (item.CardButton != null)
                {
                    item.CardButton.onClick.AddListener(() => OnTacticalCardClicked(idx));
                }
            }
        }

        private void InitializeFormationState()
        {
            if (BattleSessionData.HasValidSetup())
            {
                int restoredCount = 0;
                for (int r = 0; r < BattleSessionData.Rows; r++)
                {
                    for (int c = 0; c < BattleSessionData.Cols; c++)
                    {
                        CharacterStats savedHero = BattleSessionData.PlayerGridStats[r, c];
                        if (savedHero != null && IsHeroInAvailableRoster(savedHero))
                        {
                            playerGrid[r, c] = savedHero;
                            restoredCount++;
                        }
                        else
                        {
                            playerGrid[r, c] = null;
                        }
                    }
                }

                if (restoredCount > 0)
                {
                    selectedTacticalCards.Clear();
                    foreach (CardData card in BattleSessionData.SelectedTacticalCards)
                    {
                        if (card != null && !selectedTacticalCards.Contains(card))
                        {
                            selectedTacticalCards.Add(card);
                        }
                    }
                    TrimExcessTacticalCards();
                    SetHint("Đã tải đội hình chuẩn bị. Kéo thả hoặc chạm để chỉnh sửa.");
                    return;
                }
            }

            // Mặc định xếp sẵn Paladin ở Tiền tuyến giữa (0,1) và Xạ thủ ở Hậu phương giữa (1,1) -> 6 AP
            CharacterStats paladin = FindHeroByKeyword("Paladin");
            CharacterStats sniper = FindHeroByKeyword("Sniper");

            if (paladin == null && AvailableHeroes.Count > 0) paladin = AvailableHeroes[0];
            if (sniper == null && AvailableHeroes.Count > 1) sniper = AvailableHeroes[1];

            if (paladin != null) playerGrid[0, 1] = paladin;
            if (sniper != null && sniper != paladin) playerGrid[1, 1] = sniper;

            SetHint("Đã xếp sẵn đội hình mẫu (6 AP). Kéo thả hoặc chạm để thay đổi đội hình tối đa 4 tướng.");
        }

        private bool IsHeroInAvailableRoster(CharacterStats hero)
        {
            if (hero == null) return false;
            string key = !string.IsNullOrEmpty(hero.CharacterID) ? hero.CharacterID : hero.name;
            for (int i = 0; i < AvailableHeroes.Count; i++)
            {
                CharacterStats h = AvailableHeroes[i];
                if (h == null) continue;
                if (h == hero) return true;
                string hk = !string.IsNullOrEmpty(h.CharacterID) ? h.CharacterID : h.name;
                if (string.Equals(hk, key, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private CharacterStats FindHeroByKeyword(string keyword)
        {
            foreach (CharacterStats hero in AvailableHeroes)
            {
                if (hero == null) continue;
                if ((!string.IsNullOrEmpty(hero.CharacterID) && hero.CharacterID.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (!string.IsNullOrEmpty(hero.CharacterName) && hero.CharacterName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return hero;
                }
            }
            return null;
        }

        public void SelectStage(int stageIndex)
        {
            BattleSessionData.ResetTowerRun();
            BattleSessionData.CurrentGameMode = GameModeKind.Campaign;
            currentStageIndex = Mathf.Clamp(stageIndex, 0, 1);
            BattleSessionData.CurrentStageId = currentStageIndex == 0 ? "STAGE_1" : "STAGE_4";
            currentEnemySpawns.Clear();

            if (currentStageIndex == 0)
            {
                currentStageName = "Ải 1: Tiền Đồn Goblin";
                currentEnvName = "Bình nguyên quang đãng";
                currentEnvDesc = "Không có hiệu ứng môi trường đặc biệt.";

                if (GoblinStats != null)
                {
                    currentEnemySpawns.Add(new EnemySpawnData(GoblinStats, 0, 0));
                    currentEnemySpawns.Add(new EnemySpawnData(GoblinStats, 0, 1));
                    currentEnemySpawns.Add(new EnemySpawnData(GoblinStats, 0, 2));
                }
            }
            else
            {
                currentStageName = "Ải 2: Điện Vua Goblin";
                currentEnvName = "Hầm lửa Rực cháy";
                currentEnvDesc = "Cuối lượt gắn 1 tầng Thiêu đốt (Burn) ngẫu nhiên lên đơn vị trên sân.";

                if (GoblinStats != null)
                {
                    currentEnemySpawns.Add(new EnemySpawnData(GoblinStats, 0, 0));
                    currentEnemySpawns.Add(new EnemySpawnData(GoblinStats, 0, 1));
                    currentEnemySpawns.Add(new EnemySpawnData(GoblinStats, 0, 2));
                }

                if (GoblinKingStats != null)
                {
                    currentEnemySpawns.Add(new EnemySpawnData(GoblinKingStats, 1, 1));
                }
            }

            RefreshStageUI();
            RefreshEnemyGridUI();
        }

        public bool IsHeroDeployed(CharacterStats hero)
        {
            if (hero == null) return false;
            for (int r = 0; r < BattleSessionData.Rows; r++)
            {
                for (int c = 0; c < BattleSessionData.Cols; c++)
                {
                    if (playerGrid[r, c] == hero) return true;
                }
            }
            return false;
        }

        public int GetDeployedHeroCount()
        {
            int count = 0;
            for (int r = 0; r < BattleSessionData.Rows; r++)
            {
                for (int c = 0; c < BattleSessionData.Cols; c++)
                {
                    if (playerGrid[r, c] != null) count++;
                }
            }
            return count;
        }

        public int CalculateTotalAP()
        {
            int total = 0;
            for (int r = 0; r < BattleSessionData.Rows; r++)
            {
                for (int c = 0; c < BattleSessionData.Cols; c++)
                {
                    if (playerGrid[r, c] != null)
                    {
                        total += playerGrid[r, c].APContribution;
                    }
                }
            }
            return total;
        }

        public int GetMaxTacticalSlots()
        {
            return Mathf.Min(BattleSessionData.MaxTacticalCards, GetDeployedHeroCount());
        }

        public void HandleDropRosterOntoSlot(CharacterStats hero, int targetRow, int targetCol)
        {
            PlaceHeroFromRoster(hero, targetRow, targetCol);
        }

        public void HandleDropSlotOntoSlot(int fromRow, int fromCol, int toRow, int toCol)
        {
            MoveOrSwapGridSlots(fromRow, fromCol, toRow, toCol);
        }

        private void OnRosterCardClicked(int slotIndex)
        {
            if (WasJustDragged()) return;
            int heroIndex = rosterPageOffset + slotIndex;
            if (heroIndex < 0 || heroIndex >= AvailableHeroes.Count) return;

            CharacterStats hero = AvailableHeroes[heroIndex];
            if (hero == null) return;

            if (IsHeroDeployed(hero))
            {
                SetHint($"'{hero.CharacterName}' đã ra sân. Hãy bấm ô trên bàn cờ hoặc nút × để gỡ.");
                return;
            }

            ClearGridSelection();
            selectedRosterHero = (selectedRosterHero == hero) ? null : hero;

            SetHint(selectedRosterHero != null
                ? $"Đã chọn '{selectedRosterHero.CharacterName}'. Chạm vào 1 ô lưới 2×3 để đặt tướng."
                : "Kéo thả hoặc chạm để xếp tối đa 4 tướng lên bàn cờ 2×3.");

            RefreshAllUI();
        }

        private void OnAlliedSlotClicked(int row, int col)
        {
            if (WasJustDragged()) return;
            if (!IsValidCell(row, col)) return;

            // Trường hợp 1: Đang chọn 1 tướng từ Kho Tướng -> đặt vào ô này
            if (selectedRosterHero != null)
            {
                PlaceHeroFromRoster(selectedRosterHero, row, col);
                return;
            }

            // Trường hợp 2: Đã chọn 1 ô trên lưới từ trước
            if (selectedGridRow != -1 && selectedGridCol != -1)
            {
                if (selectedGridRow == row && selectedGridCol == col)
                {
                    // Chạm lại chính ô đang chọn -> gỡ tướng về kho
                    RemoveHeroFromSlot(row, col);
                }
                else
                {
                    // Chạm ô thứ hai -> di chuyển hoặc hoán đổi
                    MoveOrSwapGridSlots(selectedGridRow, selectedGridCol, row, col);
                }
                return;
            }

            // Trường hợp 3: Chưa chọn gì -> nếu ô có tướng thì đánh dấu chọn ô đó
            CharacterStats occupant = playerGrid[row, col];
            if (occupant != null)
            {
                selectedGridRow = row;
                selectedGridCol = col;
                string lineName = row == 0 ? "Tiền tuyến" : "Hậu phương";
                SetHint($"Đang chọn {occupant.CharacterName} ({lineName} · Cột {col + 1}). Chạm ô khác để đổi chỗ hoặc chạm lại để gỡ.");
                RefreshAllUI();
            }
            else
            {
                SetHint("Hãy chạm hoặc kéo 1 tướng từ Kho Tướng vào ô này.");
            }
        }

        private void OnRemoveSlotClicked(int row, int col)
        {
            if (!IsValidCell(row, col)) return;
            RemoveHeroFromSlot(row, col);
        }

        private void PlaceHeroFromRoster(CharacterStats hero, int targetRow, int targetCol)
        {
            if (hero == null || !IsValidCell(targetRow, targetCol)) return;

            if (IsHeroDeployed(hero))
            {
                SetHint($"'{hero.CharacterName}' đã có mặt trên bàn cờ.");
                ClearSelections();
                RefreshAllUI();
                return;
            }

            bool replacingExisting = playerGrid[targetRow, targetCol] != null;
            if (!replacingExisting && GetDeployedHeroCount() >= BattleSessionData.MaxDeployedHeroes)
            {
                SetHint($"Đội hình đã đạt tối đa {BattleSessionData.MaxDeployedHeroes} tướng! Hãy gỡ bớt trước khi thêm.");
                ClearSelections();
                RefreshAllUI();
                return;
            }

            playerGrid[targetRow, targetCol] = hero;
            ClearSelections();
            string lineName = targetRow == 0 ? "Tiền tuyến" : "Hậu phương";
            SetHint($"Đã xếp '{hero.CharacterName}' vào {lineName} (Cột {targetCol + 1}).");
            RefreshAllUI();
        }

        private void MoveOrSwapGridSlots(int fromRow, int fromCol, int toRow, int toCol)
        {
            if (!IsValidCell(fromRow, fromCol) || !IsValidCell(toRow, toCol)) return;
            if (fromRow == toRow && fromCol == toCol) return;

            CharacterStats movingHero = playerGrid[fromRow, fromCol];
            if (movingHero == null)
            {
                ClearSelections();
                RefreshAllUI();
                return;
            }

            CharacterStats targetHero = playerGrid[toRow, toCol];
            playerGrid[toRow, toCol] = movingHero;
            playerGrid[fromRow, fromCol] = targetHero;

            ClearSelections();
            SetHint(targetHero != null
                ? $"Đã hoán đổi '{movingHero.CharacterName}' ↔ '{targetHero.CharacterName}'."
                : $"Đã chuyển '{movingHero.CharacterName}' sang {(toRow == 0 ? "Tiền tuyến" : "Hậu phương")} · Cột {toCol + 1}.");
            RefreshAllUI();
        }

        private void RemoveHeroFromSlot(int row, int col)
        {
            if (!IsValidCell(row, col)) return;
            CharacterStats removed = playerGrid[row, col];
            if (removed == null)
            {
                ClearSelections();
                RefreshAllUI();
                return;
            }

            playerGrid[row, col] = null;
            TrimExcessTacticalCards();
            ClearSelections();
            SetHint($"Đã gỡ '{removed.CharacterName}' về Kho Tướng.");
            RefreshAllUI();
        }

        private void OnTacticalCardClicked(int index)
        {
            if (index < 0 || index >= AvailableTacticalCards.Count) return;
            CardData card = AvailableTacticalCards[index];
            if (card == null) return;

            if (selectedTacticalCards.Contains(card))
            {
                selectedTacticalCards.Remove(card);
                SetHint($"Đã bỏ thẻ phụ trợ '{card.CardName}'.");
            }
            else
            {
                int maxSlots = GetMaxTacticalSlots();
                if (maxSlots <= 0)
                {
                    SetHint("Hãy xếp ít nhất 1 tướng lên lưới để mở slot Thẻ phụ trợ.");
                    return;
                }

                if (selectedTacticalCards.Count >= maxSlots)
                {
                    SetHint($"Chỉ được mang tối đa {maxSlots} thẻ phụ trợ ({GetDeployedHeroCount()} tướng mở {maxSlots} slot).");
                    return;
                }

                selectedTacticalCards.Add(card);
                SetHint($"Đã chọn thẻ phụ trợ '{card.CardName}' ({selectedTacticalCards.Count}/{maxSlots}).");
            }

            RefreshAllUI();
        }

        private void TrimExcessTacticalCards()
        {
            int maxSlots = GetMaxTacticalSlots();
            while (selectedTacticalCards.Count > maxSlots && selectedTacticalCards.Count > 0)
            {
                selectedTacticalCards.RemoveAt(selectedTacticalCards.Count - 1);
            }
        }

        private void OnBackToLobbyClicked()
        {
            if (BattleSessionData.IsTowerRunActive)
            {
                BattleSessionData.ResetTowerRun();
            }
            if (Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
            {
                SceneManager.LoadScene(MainMenuSceneName);
            }
        }

        public void OnStartBattleClicked()
        {
            int deployed = GetDeployedHeroCount();
            if (deployed <= 0)
            {
                SetHint("Hãy xếp ít nhất 1 tướng lên bàn cờ!");
                RefreshSummaryUI();
                return;
            }

            BattleSessionData.StageIndex = currentStageIndex;
            BattleSessionData.StageName = currentStageName;
            BattleSessionData.EnvironmentEffectName = currentEnvName;
            BattleSessionData.EnvironmentEffectDescription = currentEnvDesc;

            for (int r = 0; r < BattleSessionData.Rows; r++)
            {
                for (int c = 0; c < BattleSessionData.Cols; c++)
                {
                    BattleSessionData.PlayerGridStats[r, c] = playerGrid[r, c];
                }
            }

            BattleSessionData.SelectedTacticalCards.Clear();
            BattleSessionData.SelectedTacticalCards.AddRange(selectedTacticalCards);

            BattleSessionData.EnemySpawns.Clear();
            BattleSessionData.EnemySpawns.AddRange(currentEnemySpawns);

            Debug.Log($"[TacticalPrepUI] Vào trận '{currentStageName}': {deployed} tướng, {CalculateTotalAP()} AP/lượt, {selectedTacticalCards.Count} thẻ phụ trợ.");

            if (Application.CanStreamedLevelBeLoaded(CombatSceneName))
            {
                SceneManager.LoadScene(CombatSceneName);
            }
            else
            {
                Debug.LogWarning($"[TacticalPrepUI] Không tìm thấy Scene '{CombatSceneName}' trong Build Settings!");
            }
        }

        private void RefreshAllUI()
        {
            RefreshStageUI();
            RefreshAlliedGridUI();
            RefreshEnemyGridUI();
            RefreshRosterUI();
            RefreshTacticalDeckUI();
            RefreshSummaryUI();
        }

        private void RefreshStageUI()
        {
            bool isTower = BattleSessionData.IsTowerRunActive && BattleSessionData.CurrentGameMode == GameModeKind.Tower;
            if (Stage1Button != null)
            {
                Stage1Button.gameObject.SetActive(!isTower);
                AureliaGraphicsUpgrader.ApplyButtonTheme(Stage1Button, currentStageIndex == 0 ? ButtonTone.Primary : ButtonTone.Secondary);
            }
            if (Stage2Button != null)
            {
                Stage2Button.gameObject.SetActive(!isTower);
                AureliaGraphicsUpgrader.ApplyButtonTheme(Stage2Button, currentStageIndex == 1 ? ButtonTone.Primary : ButtonTone.Secondary);
            }
            if (EnvironmentNameText != null) EnvironmentNameText.text = isTower ? currentStageName : $"Môi trường: {currentEnvName}";
            if (EnvironmentDescText != null) EnvironmentDescText.text = currentEnvDesc;
            ApplyPrepBackdropTheme();
        }

        private void RefreshAlliedGridUI()
        {
            foreach (AlliedGridSlotUI slot in AlliedSlots)
            {
                if (slot == null || !IsValidCell(slot.Row, slot.Column)) continue;

                CharacterStats hero = playerGrid[slot.Row, slot.Column];
                bool hasHero = hero != null;
                bool isSelected = slot.Row == selectedGridRow && slot.Column == selectedGridCol;

                if (slot.DragHandler != null)
                {
                    slot.DragHandler.CharacterData = hero;
                }

                if (slot.Background != null)
                {
                    slot.Background.color = isSelected ? slotSelectedColor : (hasHero ? slotOccupiedColor : slotEmptyColor);
                }

                if (slot.CoordText != null)
                {
                    string rowLabel = slot.Row == 0 ? "Tiền tuyến" : "Hậu phương";
                    slot.CoordText.text = $"{rowLabel} · Cột {slot.Column + 1}";
                }

                if (slot.PortraitImage != null)
                {
                    slot.PortraitImage.gameObject.SetActive(hasHero && hero.Portrait != null);
                    if (hasHero && hero.Portrait != null)
                    {
                        slot.PortraitImage.color = Color.white;
                        slot.PortraitImage.sprite = hero.Portrait;
                        slot.PortraitImage.preserveAspect = true;
                    }
                }

                if (slot.HeroNameText != null)
                {
                    slot.HeroNameText.text = hasHero ? hero.CharacterName : "+ Trống";
                    slot.HeroNameText.color = hasHero ? Color.white : new Color(0.45f, 0.55f, 0.68f);
                }

                if (slot.APBadgeText != null)
                {
                    slot.APBadgeText.gameObject.SetActive(hasHero);
                    if (hasHero)
                    {
                        slot.APBadgeText.text = $"+{hero.APContribution} AP";
                    }
                }

                if (slot.RemoveButton != null)
                {
                    slot.RemoveButton.gameObject.SetActive(hasHero);
                }
            }
        }

        private void RefreshEnemyGridUI()
        {
            foreach (EnemyGridSlotUI slot in EnemySlots)
            {
                if (slot == null || !IsValidCell(slot.Row, slot.Column)) continue;

                EnemySpawnData? foundSpawn = null;
                foreach (EnemySpawnData spawn in currentEnemySpawns)
                {
                    if (spawn.Row == slot.Row && spawn.Column == slot.Column && spawn.Stats != null)
                    {
                        foundSpawn = spawn;
                        break;
                    }
                }

                bool isTower = BattleSessionData.IsTowerRunActive && BattleSessionData.CurrentGameMode == GameModeKind.Tower;
                StageEnemySpawnDto towerDef = null;
                if (isTower)
                {
                    for (int t = 0; t < currentTowerPreviewDefs.Count; t++)
                    {
                        if (currentTowerPreviewDefs[t].Row == slot.Row && currentTowerPreviewDefs[t].Col == slot.Column)
                        {
                            towerDef = currentTowerPreviewDefs[t];
                            break;
                        }
                    }
                }
                EnemyDefinition towerEnemyMeta = towerDef != null ? GameCatalog.GetEnemy(towerDef.EnemyId) : null;

                bool hasEnemy = foundSpawn.HasValue || towerEnemyMeta != null;
                EnemyStats enemy = foundSpawn.HasValue ? foundSpawn.Value.Stats : null;
                bool isBoss = towerEnemyMeta != null ? towerEnemyMeta.IsBoss : (enemy != null && enemy.IsBoss);

                if (slot.Background != null)
                {
                    slot.Background.color = isBoss ? enemyBossColor : (hasEnemy ? enemyOccupiedColor : enemyEmptyColor);
                }

                if (slot.CoordText != null)
                {
                    string rowLabel = slot.Row == 0 ? "Tiền tuyến" : "Hậu phương";
                    slot.CoordText.text = $"{rowLabel} · Cột {slot.Column + 1}";
                }

                if (slot.PortraitImage != null)
                {
                    Sprite enemySprite = null;
                    if (towerEnemyMeta != null)
                    {
                        enemySprite = AssetLookupBridge.ResolveUnitSprite(towerEnemyMeta.EnemyId, towerEnemyMeta.IsBoss);
                    }
                    if (enemySprite == null && enemy != null)
                    {
                        enemySprite = enemy.Portrait != null ? enemy.Portrait : enemy.FullBody;
                    }
                    bool showPortrait = hasEnemy && enemySprite != null;
                    slot.PortraitImage.gameObject.SetActive(showPortrait);
                    if (showPortrait)
                    {
                        slot.PortraitImage.sprite = enemySprite;
                        slot.PortraitImage.color = Color.white;
                        slot.PortraitImage.preserveAspect = true;
                        slot.PortraitImage.rectTransform.localScale = isBoss
                            ? Vector3.one
                            : new Vector3(-1f, 1f, 1f);
                    }
                    else
                    {
                        slot.PortraitImage.sprite = null;
                        slot.PortraitImage.rectTransform.localScale = Vector3.one;
                    }
                }

                if (slot.EnemyNameText != null)
                {
                    string displayEnemyName = towerEnemyMeta != null ? towerEnemyMeta.EnemyName : (enemy != null ? enemy.EnemyName : "Trống");
                    slot.EnemyNameText.text = hasEnemy ? displayEnemyName : "Trống";
                    slot.EnemyNameText.color = hasEnemy ? Color.white : new Color(0.50f, 0.40f, 0.44f);
                }

                if (slot.StatsText != null)
                {
                    if (towerEnemyMeta != null)
                    {
                        string hpText = towerEnemyMeta.MaxHealthBars > 1
                            ? $"{towerEnemyMeta.BaseHP}×{towerEnemyMeta.MaxHealthBars}"
                            : $"{towerEnemyMeta.BaseHP}";
                        slot.StatsText.text = $"HP {hpText} | ATK {towerEnemyMeta.BaseATK} | DEF {towerEnemyMeta.BaseDEF}";
                    }
                    else if (hasEnemy && enemy != null)
                    {
                        string hpText = enemy.MaxHealthBars > 1
                            ? $"{enemy.BaseHP}×{enemy.MaxHealthBars}"
                            : $"{enemy.BaseHP}";
                        slot.StatsText.text = $"HP {hpText} | ATK {enemy.BaseATK} | DEF {enemy.BaseDEF}";
                    }
                    else
                    {
                        slot.StatsText.text = "";
                    }
                }

                bool showBossBadge = hasEnemy && isBoss;
                if (slot.BossBadgeRoot != null)
                {
                    slot.BossBadgeRoot.SetActive(showBossBadge);
                }
                else if (slot.BossBadgeText != null
                         && slot.BossBadgeText.transform.parent != null
                         && slot.BossBadgeText.transform.parent.name == "BossBadgeBg")
                {
                    slot.BossBadgeText.transform.parent.gameObject.SetActive(showBossBadge);
                }

                if (slot.BossBadgeText != null)
                {
                    slot.BossBadgeText.gameObject.SetActive(showBossBadge);
                    if (showBossBadge)
                    {
                        int bars = towerEnemyMeta != null ? towerEnemyMeta.MaxHealthBars : (enemy != null ? enemy.MaxHealthBars : 2);
                        slot.BossBadgeText.text = $"BOSS · {bars} PHASE";
                    }
                }
            }
        }

        private void RefreshRosterUI()
        {
            int maxOffset = Mathf.Max(0, AvailableHeroes.Count - RosterItems.Count);
            rosterPageOffset = Mathf.Clamp(rosterPageOffset, 0, maxOffset);

            for (int i = 0; i < RosterItems.Count; i++)
            {
                RosterHeroItemUI item = RosterItems[i];
                if (item == null) continue;

                int heroIndex = rosterPageOffset + i;
                CharacterStats hero = heroIndex < AvailableHeroes.Count ? AvailableHeroes[heroIndex] : null;
                bool hasData = hero != null;
                bool isDeployed = hasData && IsHeroDeployed(hero);
                bool isSelected = hasData && selectedRosterHero == hero;

                if (item.CardButton != null)
                {
                    item.CardButton.interactable = hasData;
                }

                if (item.DragHandler != null)
                {
                    item.DragHandler.CharacterData = hero;
                }

                if (item.Background != null)
                {
                    item.Background.color = isSelected ? rosterSelectedColor : (isDeployed ? rosterDeployedColor : rosterNormalColor);
                }

                if (item.PortraitImage != null)
                {
                    item.PortraitImage.gameObject.SetActive(hasData && hero.Portrait != null);
                    if (hasData && hero.Portrait != null)
                    {
                        item.PortraitImage.color = Color.white;
                        item.PortraitImage.sprite = hero.Portrait;
                        item.PortraitImage.preserveAspect = true;
                    }
                }

                if (item.NameText != null)
                {
                    item.NameText.text = hasData ? hero.CharacterName : "Trống";
                }

                if (item.StatsText != null)
                {
                    item.StatsText.text = hasData
                        ? $"HP {hero.BaseHP} | ATK {hero.BaseATK} | DEF {hero.BaseDEF} | +{hero.APContribution} AP"
                        : "";
                }

                if (item.PassiveText != null)
                {
                    item.PassiveText.text = hasData
                        ? (string.IsNullOrEmpty(hero.PassiveName) ? "Bị động: Đang cập nhật" : $"Bị động: {hero.PassiveName}")
                        : "";
                }

                if (item.StatusBadgeText != null)
                {
                    item.StatusBadgeText.text = isDeployed ? "ĐÃ RA SÂN" : (isSelected ? "ĐANG CHỌN" : "CHỌN / KÉO");
                    item.StatusBadgeText.color = isDeployed
                        ? new Color(0.55f, 0.65f, 0.72f)
                        : (isSelected ? new Color(0.25f, 0.95f, 1f) : new Color(0.96f, 0.75f, 0.25f));
                }
            }
        }

        private void EnsureTacticalCardThumbnails()
        {
            if (TacticalItems == null) return;
            for (int i = 0; i < TacticalItems.Count; i++)
            {
                EnsureSingleTacticalCardThumbnail(TacticalItems[i]);
            }
        }

        private static void EnsureSingleTacticalCardThumbnail(TacticalCardItemUI item)
        {
            if (item == null || item.HasInitializedArtworkLayout) return;
            Transform root = item.CardButton != null
                ? item.CardButton.transform
                : (item.Background != null ? item.Background.transform : null);
            if (root == null) return;
            item.HasInitializedArtworkLayout = true;

            Transform existing = root.Find("ArtworkThumbFrame");
            GameObject frameObj;
            Image thumbImg = null;
            if (existing != null)
            {
                frameObj = existing.gameObject;
                RectTransform frt = frameObj.GetComponent<RectTransform>();
                if (frt != null)
                {
                    frt.anchorMin = new Vector2(0.030f, 0.10f);
                    frt.anchorMax = new Vector2(0.280f, 0.90f);
                    frt.offsetMin = Vector2.zero;
                    frt.offsetMax = Vector2.zero;
                }
                Transform imgTr = existing.Find("ArtworkThumbImage");
                thumbImg = imgTr != null ? imgTr.GetComponent<Image>() : null;
            }
            else
            {
                frameObj = new GameObject("ArtworkThumbFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
                frameObj.transform.SetParent(root, false);
                RectTransform frt = frameObj.GetComponent<RectTransform>();
                frt.anchorMin = new Vector2(0.030f, 0.10f);
                frt.anchorMax = new Vector2(0.280f, 0.90f);
                frt.offsetMin = Vector2.zero;
                frt.offsetMax = Vector2.zero;

                Image frameBg = frameObj.GetComponent<Image>();
                frameBg.color = new Color(0.04f, 0.06f, 0.11f, 0.96f);
                frameBg.raycastTarget = false;

                Outline border = frameObj.GetComponent<Outline>();
                border.effectColor = new Color(0.76f, 0.64f, 0.34f, 0.55f);
                border.effectDistance = new Vector2(1.2f, -1.2f);
            }

            if (thumbImg == null)
            {
                GameObject imgObj = new GameObject("ArtworkThumbImage", typeof(RectTransform), typeof(Image));
                imgObj.transform.SetParent(frameObj.transform, false);
                RectTransform irt = imgObj.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0.05f, 0.05f);
                irt.anchorMax = new Vector2(0.95f, 0.95f);
                irt.offsetMin = Vector2.zero;
                irt.offsetMax = Vector2.zero;

                thumbImg = imgObj.GetComponent<Image>();
                thumbImg.color = Color.white;
                thumbImg.preserveAspect = true;
                thumbImg.raycastTarget = false;
            }

            item.ArtworkThumbFrame = frameObj;
            item.ArtworkThumbImage = thumbImg;

            SetTacticalTextRect(item.NameText, new Vector2(0.305f, 0.65f), new Vector2(0.715f, 0.95f), 13, 16, FontStyle.Bold);
            SetTacticalTextRect(item.SelectedBadgeText, new Vector2(0.720f, 0.65f), new Vector2(0.965f, 0.95f), 11, 14, FontStyle.Bold);
            SetTacticalTextRect(item.CostCooldownText, new Vector2(0.305f, 0.43f), new Vector2(0.965f, 0.64f), 12, 14, FontStyle.Bold);
            SetTacticalTextRect(item.DescText, new Vector2(0.305f, 0.05f), new Vector2(0.965f, 0.42f), 12, 14, FontStyle.Normal);
        }

        private static void SetTacticalTextRect(Text txt, Vector2 aMin, Vector2 aMax, int minSize, int maxSize, FontStyle style)
        {
            if (txt == null) return;
            RectTransform rt = txt.rectTransform;
            if (rt != null)
            {
                rt.anchorMin = aMin;
                rt.anchorMax = aMax;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            AureliaGraphicsUpgrader.ApplyTypographyRange(txt, minSize, maxSize, style, false);
        }

        private void RefreshTacticalDeckUI()
        {
            for (int i = 0; i < TacticalItems.Count; i++)
            {
                TacticalCardItemUI item = TacticalItems[i];
                if (item == null) continue;
                EnsureSingleTacticalCardThumbnail(item);

                CardData card = i < AvailableTacticalCards.Count ? AvailableTacticalCards[i] : null;
                bool hasCard = card != null;
                bool isSelected = hasCard && selectedTacticalCards.Contains(card);

                Sprite art = hasCard
                    ? (card.CardArtwork != null ? card.CardArtwork : AssetLookupBridge.ResolveCardArtwork(card.CardID))
                    : null;
                if (item.ArtworkThumbFrame != null)
                {
                    item.ArtworkThumbFrame.SetActive(art != null);
                }
                if (item.ArtworkThumbImage != null)
                {
                    item.ArtworkThumbImage.sprite = art;
                    item.ArtworkThumbImage.color = Color.white;
                    item.ArtworkThumbImage.preserveAspect = true;
                }

                if (item.Background != null)
                {
                    item.Background.color = isSelected ? tacticalSelectedColor : tacticalNormalColor;
                }

                if (item.NameText != null)
                {
                    item.NameText.text = hasCard ? card.CardName : "Chưa có thẻ";
                }

                if (item.CostCooldownText != null)
                {
                    item.CostCooldownText.text = hasCard ? $"Cost {card.CardCost} AP · CD {card.Cooldown}" : "";
                }

                if (item.DescText != null)
                {
                    item.DescText.text = hasCard ? card.Description : "";
                }

                if (item.SelectedBadgeText != null)
                {
                    item.SelectedBadgeText.text = isSelected ? "ĐÃ CHỌN" : "CHỌN";
                    item.SelectedBadgeText.color = isSelected ? new Color(0.35f, 0.95f, 0.55f) : new Color(0.75f, 0.82f, 0.90f);
                }
            }
        }

        private void RefreshSummaryUI()
        {
            int deployed = GetDeployedHeroCount();
            int totalAP = CalculateTotalAP();
            int maxTactical = GetMaxTacticalSlots();

            if (HeroCountText != null)
            {
                HeroCountText.text = $"Đội hình: {deployed} / {BattleSessionData.MaxDeployedHeroes} Tướng";
            }

            if (TotalAPText != null)
            {
                TotalAPText.text = $"AP / Lượt (Total Turn Cost): {totalAP}";
            }

            if (TacticalCountText != null)
            {
                TacticalCountText.text = $"Thẻ phụ trợ: {selectedTacticalCards.Count} / {maxTactical}";
            }

            if (StartBattleButton != null)
            {
                bool canStart = deployed > 0;
                StartBattleButton.interactable = canStart;
                AureliaGraphicsUpgrader.ApplyButtonTheme(StartBattleButton, canStart ? ButtonTone.Primary : ButtonTone.Disabled, canStart);
            }

            if (StartBattleButtonLabel != null)
            {
                StartBattleButtonLabel.text = deployed > 0 ? "VÀO TRẬN" : "CHỌN TƯỚNG TRƯỚC";
            }

            if (deployed <= 0 && HintText != null)
            {
                HintText.text = "Hãy xếp ít nhất 1 tướng lên bàn cờ";
            }
        }

        private void ClearGridSelection()
        {
            selectedGridRow = -1;
            selectedGridCol = -1;
        }

        private void ClearSelections()
        {
            selectedRosterHero = null;
            selectedGridRow = -1;
            selectedGridCol = -1;
        }

        private bool WasJustDragged()
        {
            return (Time.unscaledTime - PrepDraggableHero.LastDragEndTime) < 0.1f;
        }

        private bool IsValidCell(int row, int col)
        {
            return row >= 0 && row < BattleSessionData.Rows && col >= 0 && col < BattleSessionData.Cols;
        }

        private void SetHint(string message)
        {
            if (HintText != null)
            {
                HintText.text = message;
            }
        }
    }
}
