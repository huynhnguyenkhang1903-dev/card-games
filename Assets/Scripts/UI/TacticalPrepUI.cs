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
        private readonly Color tacticalNormalColor = new Color(0.11f, 0.15f, 0.23f, 0.95f);
        private readonly Color tacticalSelectedColor = new Color(0.14f, 0.38f, 0.28f, 1.0f);
        private readonly Color stageActiveColor = new Color(0.92f, 0.65f, 0.18f, 1.0f);
        private readonly Color stageInactiveColor = new Color(0.13f, 0.18f, 0.27f, 0.95f);

        private ArenaAtmosphereController prepAtmosphere;
        private Image prepBackdropImg;

        private void Start()
        {
            ProceduralAudioManager.EnsureExists();
            AssetLookupBridge.RegisterHeroes(AvailableHeroes);
            AssetLookupBridge.RegisterEnemies(new[] { GoblinStats, GoblinKingStats });
            AssetLookupBridge.RegisterCards(AvailableTacticalCards);
            InjectUnlockedGoblinKingAllyIfEligible();
            BindListeners();
            InitializeFormationState();
            SyncStageFromSession();
            UpgradePrepGraphics();
            RefreshAllUI();
        }

        private void UpgradePrepGraphics()
        {
            Transform safeRoot = transform.Find("SafeAreaContainer") ?? transform.Find("SafeAreaRoot") ?? transform;
            Transform bgTr = transform.Find("DarkBackground") ?? safeRoot.Find("DarkBackground");
            if (bgTr != null) prepBackdropImg = bgTr.GetComponent<Image>();

            foreach (string panelName in new[] { "EnvironmentPanel", "BattlefieldSection", "HeroRosterPanel", "TacticalDeckPanel", "TopBar" })
            {
                Transform pt = safeRoot.Find(panelName);
                if (pt != null)
                {
                    Image pImg = pt.GetComponent<Image>();
                    if (pImg != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(pImg, DarkFantasyFrameStyle.ObsidianPanel, false);
                }
            }

            if (StartBattleButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(StartBattleButton.GetComponent<Image>(), DarkFantasyFrameStyle.GoldActionButton, false, true);
            }
            if (BackToLobbyButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(BackToLobbyButton.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel, false);
            }
            if (Stage1Button != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(Stage1Button.GetComponent<Image>(), DarkFantasyFrameStyle.ArcaneBlueButton, true);
            }
            if (Stage2Button != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(Stage2Button.GetComponent<Image>(), DarkFantasyFrameStyle.CrimsonButton, true);
            }

            for (int i = 0; i < AlliedSlots.Count; i++)
            {
                if (AlliedSlots[i]?.Background != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(AlliedSlots[i].Background, DarkFantasyFrameStyle.GridSlotFrame, true);
                }
            }
            for (int i = 0; i < EnemySlots.Count; i++)
            {
                if (EnemySlots[i]?.Background != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(EnemySlots[i].Background, DarkFantasyFrameStyle.GridSlotFrame, true);
                }
            }
            for (int i = 0; i < RosterItems.Count; i++)
            {
                if (RosterItems[i]?.Background != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(RosterItems[i].Background, DarkFantasyFrameStyle.HeroCardFrame, true);
                }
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

        private void ApplyPrepBackdropTheme()
        {
            if (prepBackdropImg == null) return;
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
            if (!save.UnlockedGoblinKingAlly) return;
            foreach (CharacterStats h in AvailableHeroes)
            {
                if (h != null && h.CharacterID == "GoblinKingAlly") return;
            }
            if (GoblinKingStats == null) return;

            CharacterStats allyKing = ScriptableObject.CreateInstance<CharacterStats>();
            allyKing.CharacterID = "GoblinKingAlly";
            allyKing.CharacterName = "Vua Krag'thar (Liên Minh)";
            allyKing.Portrait = GoblinKingStats.Portrait;
            allyKing.FullBody = GoblinKingStats.FullBody;
            allyKing.BaseHP = 1600;
            allyKing.BaseATK = 85;
            allyKing.BaseDEF = 45;
            allyKing.APContribution = 4;
            allyKing.PassiveID = "PASSIVE_GOBLIN_ROYAL_VOW";
            allyKing.PassiveName = "Lời Thề Tro Tàn";
            allyKing.PassiveDescription = "Khi Đột kích hoặc đứng Tiền tuyến, hồi 40 HP đầu lượt.";
            AvailableHeroes.Add(allyKing);
            AssetLookupBridge.RegisterHeroes(new[] { allyKing });
        }

        private void SyncStageFromSession()
        {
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
                for (int r = 0; r < BattleSessionData.Rows; r++)
                {
                    for (int c = 0; c < BattleSessionData.Cols; c++)
                    {
                        playerGrid[r, c] = BattleSessionData.PlayerGridStats[r, c];
                    }
                }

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

            // Mặc định xếp sẵn Paladin ở Tiền tuyến giữa (0,1) và Xạ thủ ở Hậu phương giữa (1,1) -> 6 AP
            CharacterStats paladin = FindHeroByKeyword("Paladin");
            CharacterStats sniper = FindHeroByKeyword("Sniper");

            if (paladin == null && AvailableHeroes.Count > 0) paladin = AvailableHeroes[0];
            if (sniper == null && AvailableHeroes.Count > 1) sniper = AvailableHeroes[1];

            if (paladin != null) playerGrid[0, 1] = paladin;
            if (sniper != null && sniper != paladin) playerGrid[1, 1] = sniper;

            SetHint("Đã xếp sẵn đội hình mẫu (6 AP). Kéo thả hoặc chạm để thay đổi đội hình tối đa 4 tướng.");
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

        private void OnRosterCardClicked(int index)
        {
            if (WasJustDragged()) return;
            if (index < 0 || index >= AvailableHeroes.Count) return;

            CharacterStats hero = AvailableHeroes[index];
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
            if (Stage1ButtonBackground != null) Stage1ButtonBackground.color = currentStageIndex == 0 ? stageActiveColor : stageInactiveColor;
            if (Stage2ButtonBackground != null) Stage2ButtonBackground.color = currentStageIndex == 1 ? stageActiveColor : stageInactiveColor;
            if (EnvironmentNameText != null) EnvironmentNameText.text = $"Môi trường: {currentEnvName}";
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

                bool hasEnemy = foundSpawn.HasValue;
                EnemyStats enemy = hasEnemy ? foundSpawn.Value.Stats : null;
                bool isBoss = enemy != null && enemy.IsBoss;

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
                    Sprite enemySprite = hasEnemy ? (enemy.Portrait != null ? enemy.Portrait : enemy.FullBody) : null;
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
                    slot.EnemyNameText.text = hasEnemy ? enemy.EnemyName : "Trống";
                    slot.EnemyNameText.color = hasEnemy ? Color.white : new Color(0.50f, 0.40f, 0.44f);
                }

                if (slot.StatsText != null)
                {
                    if (hasEnemy)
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
                        slot.BossBadgeText.text = $"BOSS · {enemy.MaxHealthBars} PHASE";
                    }
                }
            }
        }

        private void RefreshRosterUI()
        {
            for (int i = 0; i < RosterItems.Count; i++)
            {
                RosterHeroItemUI item = RosterItems[i];
                if (item == null) continue;

                CharacterStats hero = i < AvailableHeroes.Count ? AvailableHeroes[i] : null;
                bool hasData = hero != null;
                bool isDeployed = hasData && IsHeroDeployed(hero);
                bool isSelected = hasData && selectedRosterHero == hero;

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

        private void RefreshTacticalDeckUI()
        {
            for (int i = 0; i < TacticalItems.Count; i++)
            {
                TacticalCardItemUI item = TacticalItems[i];
                if (item == null) continue;

                CardData card = i < AvailableTacticalCards.Count ? AvailableTacticalCards[i] : null;
                bool hasCard = card != null;
                bool isSelected = hasCard && selectedTacticalCards.Contains(card);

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
                StartBattleButton.interactable = deployed > 0;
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
