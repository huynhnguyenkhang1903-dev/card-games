using System;
using System.Collections.Generic;
using System.Text;
using Aurelia.Core;
using Aurelia.UnityClient;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Kho Đồ 3 Tab ở Sảnh chính (0% nạp tiền thật):
    /// - Tab 1 (KHO RƯƠNG): Mở 4 loại Rương & Vật phẩm Tiếp tế, nhận Rương Tiếp Tế miễn phí 60 giây.
    /// - Tab 2 (ĐỔI KIM CƯƠNG): Tiêu Kim Cương nhận Rương Bạc (20 KC), Rương Hoàng Kim (50 KC), +2 Vé Gợi Ý (15 KC), Chiêu mộ lại Tướng cơ bản đã bán (80 KC).
    /// - Tab 3 (THÀNH TỰU & DANH HIỆU): 6 mốc Thành tựu nhận Vàng/KC/Danh hiệu/Vé Quay & trang bị Danh hiệu lên Sảnh chính.
    /// </summary>
    public class LobbyInventoryUI : MonoBehaviour
    {
        private enum InventoryTab
        {
            Chests = 0,
            DiamondShop = 1,
            Achievements = 2
        }

        private struct AchievementDef
        {
            public string Id;
            public string Title;
            public string RequirementText;
            public int RewardGold;
            public int RewardDiamonds;
            public string RewardTitle;
            public int RewardSpins;
            public int TargetCount;
        }

        private static readonly AchievementDef[] Achievements =
        {
            new AchievementDef
            {
                Id = "ACH_FIRST_VICTORY",
                Title = "Chiến Thắng Đầu Tiên",
                RequirementText = "Vượt Ải 1 Chiến dịch (Tiền Đồn Tro Tàn)",
                RewardGold = 200,
                RewardDiamonds = 10,
                RewardTitle = "Tân Binh Nhật Thề",
                RewardSpins = 0,
                TargetCount = 1
            },
            new AchievementDef
            {
                Id = "ACH_GOBLIN_SLAYER",
                Title = "Kẻ Phá Ngai Vàng",
                RequirementText = "Đánh bại Boss Vua Goblin (Ch.2-2: Điện Vua Goblin)",
                RewardGold = 350,
                RewardDiamonds = 25,
                RewardTitle = "Kẻ Phá Ngai Vàng",
                RewardSpins = 0,
                TargetCount = 1
            },
            new AchievementDef
            {
                Id = "ACH_PUZZLE_MASTER",
                Title = "Kỳ Thủ Aurelia",
                RequirementText = "Giải ít nhất 3 màn Cờ Thế 1 Lượt",
                RewardGold = 300,
                RewardDiamonds = 25,
                RewardTitle = "Kỳ Thủ Aurelia",
                RewardSpins = 0,
                TargetCount = 3
            },
            new AchievementDef
            {
                Id = "ACH_TOWER_CLIMBER",
                Title = "Chinh Phục Leo Tháp",
                RequirementText = "Chinh phục Tầng 3 Leo Tháp",
                RewardGold = 350,
                RewardDiamonds = 30,
                RewardTitle = "Kẻ Chinh Phục Tháp",
                RewardSpins = 0,
                TargetCount = 3
            },
            new AchievementDef
            {
                Id = "ACH_TOWER_CHAMPION",
                Title = "Chủ Nhân Đỉnh Tháp",
                RequirementText = "Phá đảo Tầng 5 Đỉnh Tháp Nhật Thực",
                RewardGold = 600,
                RewardDiamonds = 60,
                RewardTitle = "Chủ Nhân Nhật Thực",
                RewardSpins = 0,
                TargetCount = 5
            },
            new AchievementDef
            {
                Id = "ACH_AD_SUPPORTER",
                Title = "Người Ủng Hộ Aurelia",
                RequirementText = "Xem 3 lượt quảng cáo ủng hộ game (0% nạp tiền)",
                RewardGold = 250,
                RewardDiamonds = 20,
                RewardTitle = string.Empty,
                RewardSpins = 1,
                TargetCount = 3
            }
        };

        private static readonly string[] RuneRareTitles =
        {
            "Chiến Binh Nhật Thực",
            "Thủ Lĩnh Đội Hình 2x3",
            "Người Giữ Ngọn Lửa",
            "Hộ Vệ Tro Tàn"
        };

        private TacticalMainMenuUI ownerMenu;
        private Font uiFont;

        private GameObject modalRoot;
        private Text headerStatsText;
        private InventoryTab activeTab = InventoryTab.Chests;

        private Button tabChestsBtn;
        private Text tabChestsBtnText;
        private Image tabChestsBtnBg;

        private Button tabShopBtn;
        private Text tabShopBtnText;
        private Image tabShopBtnBg;

        private Button tabAchBtn;
        private Text tabAchBtnText;
        private Image tabAchBtnBg;

        private GameObject chestsScrollRoot;
        private Text emptyStateText;
        private RectTransform cardsGridRoot;
        private readonly List<GameObject> spawnedCards = new List<GameObject>();

        private GameObject shopScrollRoot;
        private RectTransform shopGridRoot;
        private readonly List<GameObject> spawnedShopCards = new List<GameObject>();

        private GameObject achScrollRoot;
        private RectTransform achListRoot;
        private readonly List<GameObject> spawnedAchRows = new List<GameObject>();

        private Button freeSupplyBtn;
        private Text freeSupplyBtnText;

        private GameObject lootResultPopup;
        private Text lootResultTitleText;
        private Text lootResultBodyText;

        private GameObject chestHeroesPopup;
        private Text chestHeroesTitleText;
        private Text chestHeroesSubtitleText;
        private RectTransform chestHeroesGridRoot;
        private readonly List<GameObject> spawnedChestHeroCards = new List<GameObject>();

        private float supplyCooldownRemaining;
        private const float SupplyCooldownSeconds = 60f;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        public void Initialize(TacticalMainMenuUI menu)
        {
            ownerMenu = menu;
            uiFont = (menu != null && menu.GameTitleText != null && menu.GameTitleText.font != null)
                ? menu.GameTitleText.font
                : ResolveFallbackLiberationFont();
        }

        public static int CountClaimableAchievements(PlayerSaveDataDto save)
        {
            if (save == null) return 0;
            int count = 0;
            for (int i = 0; i < Achievements.Length; i++)
            {
                AchievementDef def = Achievements[i];
                bool claimed = save.ClaimedAchievementIds != null && save.ClaimedAchievementIds.Contains(def.Id);
                if (!claimed && GetAchievementProgress(def.Id, save) >= def.TargetCount)
                {
                    count++;
                }
            }
            return count;
        }

        private static int GetAchievementProgress(string achievementId, PlayerSaveDataDto save)
        {
            if (save == null || string.IsNullOrEmpty(achievementId)) return 0;
            switch (achievementId)
            {
                case "ACH_FIRST_VICTORY":
                    return (save.ClearedStageIds != null && save.ClearedStageIds.Contains("STAGE_1")) ? 1 : 0;
                case "ACH_GOBLIN_SLAYER":
                    return (save.ClearedStageIds != null && save.ClearedStageIds.Contains("STAGE_4")) ? 1 : 0;
                case "ACH_PUZZLE_MASTER":
                    return save.SolvedPuzzleIds != null ? save.SolvedPuzzleIds.Count : 0;
                case "ACH_TOWER_CLIMBER":
                    return save.BestTowerFloorCleared;
                case "ACH_TOWER_CHAMPION":
                    return save.TotalTowerClears > 0 ? 5 : save.BestTowerFloorCleared;
                case "ACH_AD_SUPPORTER":
                    return save.TotalAdsWatched;
                default:
                    return 0;
            }
        }

        private static Font ResolveFallbackLiberationFont()
        {
            Font[] loaded = Resources.FindObjectsOfTypeAll<Font>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].name.IndexOf("LiberationSans", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return loaded[i];
                }
            }
            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 16);
        }

        private void Update()
        {
            if (supplyCooldownRemaining > 0f)
            {
                supplyCooldownRemaining = Mathf.Max(0f, supplyCooldownRemaining - Time.unscaledDeltaTime);
                if (IsOpen)
                {
                    RefreshFreeSupplyButtonText();
                }
            }
        }

        public void OpenInventory()
        {
            if (ownerMenu != null)
            {
                ownerMenu.CloseAllModals();
            }
            EnsureModalBuilt();
            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
            if (lootResultPopup != null) lootResultPopup.SetActive(false);
            SwitchTab(activeTab);
            ownerMenu?.RefreshModeBarVisibility();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
        }

        public void CloseInventory()
        {
            if (lootResultPopup != null) lootResultPopup.SetActive(false);
            if (modalRoot != null) modalRoot.SetActive(false);
            ownerMenu?.RefreshModeBarVisibility();
        }

        private void SwitchTab(InventoryTab tab)
        {
            activeTab = tab;
            if (chestsScrollRoot != null) chestsScrollRoot.SetActive(tab == InventoryTab.Chests);
            if (shopScrollRoot != null) shopScrollRoot.SetActive(tab == InventoryTab.DiamondShop);
            if (achScrollRoot != null) achScrollRoot.SetActive(tab == InventoryTab.Achievements);

            RefreshInventoryUI();
        }

        private void EnsureModalBuilt()
        {
            if (modalRoot != null) return;

            Transform safeParent = ResolveSafeContainer();
            modalRoot = new GameObject("InventoryModal", typeof(RectTransform), typeof(Image));
            modalRoot.transform.SetParent(safeParent, false);
            RectTransform rootRt = modalRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            Image dim = modalRoot.GetComponent<Image>();
            dim.color = AureliaGraphicsUpgrader.ColorBackdropModal;
            dim.raycastTarget = true;

            GameObject win = new GameObject("InventoryWindow", typeof(RectTransform), typeof(Image));
            win.transform.SetParent(modalRoot.transform, false);
            RectTransform wrt = win.GetComponent<RectTransform>();
            wrt.anchorMin = new Vector2(0.05f, 0.06f);
            wrt.anchorMax = new Vector2(0.95f, 0.94f);
            wrt.offsetMin = Vector2.zero;
            wrt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(win.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);

            // Header bar (y: 0.87..0.98)
            GameObject headerBar = new GameObject("Header", typeof(RectTransform));
            headerBar.transform.SetParent(win.transform, false);
            RectTransform hrt = headerBar.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.02f, 0.875f);
            hrt.anchorMax = new Vector2(0.98f, 0.985f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;

            Text titleTxt = CreateText("Title", headerBar.transform, 22, new Color(1f, 0.84f, 0.28f),
                new Vector2(0.01f, 0.42f), new Vector2(0.82f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            titleTxt.text = "KHO ĐỒ • ĐỔI KIM CƯƠNG • THÀNH TỰU & DANH HIỆU";

            headerStatsText = CreateText("Stats", headerBar.transform, 14, new Color(0.76f, 0.88f, 1f),
                new Vector2(0.01f, 0f), new Vector2(0.84f, 0.44f), TextAnchor.MiddleLeft, FontStyle.Normal);

            Button closeBtn = CreateBtn("CloseInventoryBtn", headerBar.transform, "ĐÓNG X",
                DarkFantasyFrameStyle.CrimsonButton, new Vector2(0.86f, 0.14f), new Vector2(1f, 0.88f));
            closeBtn.onClick.AddListener(CloseInventory);

            // 3-Tab Bar (y: 0.79..0.865)
            GameObject tabBar = new GameObject("TabBar", typeof(RectTransform));
            tabBar.transform.SetParent(win.transform, false);
            RectTransform tbrt = tabBar.GetComponent<RectTransform>();
            tbrt.anchorMin = new Vector2(0.02f, 0.795f);
            tbrt.anchorMax = new Vector2(0.98f, 0.865f);
            tbrt.offsetMin = Vector2.zero;
            tbrt.offsetMax = Vector2.zero;

            tabChestsBtn = CreateBtn("TabChestsBtn", tabBar.transform, "1. KHO RƯƠNG",
                DarkFantasyFrameStyle.NeutralTintableFrame, new Vector2(0.00f, 0.04f), new Vector2(0.325f, 0.96f));
            tabChestsBtnBg = tabChestsBtn.GetComponent<Image>();
            tabChestsBtnText = tabChestsBtn.GetComponentInChildren<Text>();
            tabChestsBtn.onClick.AddListener(() => { ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick); SwitchTab(InventoryTab.Chests); });

            tabShopBtn = CreateBtn("TabShopBtn", tabBar.transform, "2. ĐỔI KIM CƯƠNG",
                DarkFantasyFrameStyle.NeutralTintableFrame, new Vector2(0.3375f, 0.04f), new Vector2(0.6625f, 0.96f));
            tabShopBtnBg = tabShopBtn.GetComponent<Image>();
            tabShopBtnText = tabShopBtn.GetComponentInChildren<Text>();
            tabShopBtn.onClick.AddListener(() => { ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick); SwitchTab(InventoryTab.DiamondShop); });

            tabAchBtn = CreateBtn("TabAchBtn", tabBar.transform, "3. THÀNH TỰU & DANH HIỆU",
                DarkFantasyFrameStyle.NeutralTintableFrame, new Vector2(0.675f, 0.04f), new Vector2(1.00f, 0.96f));
            tabAchBtnBg = tabAchBtn.GetComponent<Image>();
            tabAchBtnText = tabAchBtn.GetComponentInChildren<Text>();
            tabAchBtn.onClick.AddListener(() => { ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick); SwitchTab(InventoryTab.Achievements); });

            // TAB 1: Chests Grid Scroll (y: 0.13..0.78)
            chestsScrollRoot = CreateGridScrollContainer("ChestsScroll", win.transform, new Vector2(360f, 200f), out cardsGridRoot);
            emptyStateText = CreateText("EmptyText", chestsScrollRoot.transform, 18, new Color(0.75f, 0.82f, 0.92f),
                new Vector2(0.08f, 0.25f), new Vector2(0.92f, 0.75f), TextAnchor.MiddleCenter, FontStyle.Normal);
            emptyStateText.text = "Kho rương hiện đang trống.\nHãy quay Vòng Quay May Mắn, Đổi Kim Cương, nhận Tiếp Tế hoặc vượt ải Phó Bản để nhận Rương về mở!";

            // TAB 2: Diamond Shop Grid Scroll (y: 0.13..0.78)
            shopScrollRoot = CreateGridScrollContainer("DiamondShopScroll", win.transform, new Vector2(430f, 215f), out shopGridRoot);
            shopScrollRoot.SetActive(false);

            // TAB 3: Achievements & Titles Vertical Scroll (y: 0.13..0.78)
            achScrollRoot = CreateVerticalScrollContainer("AchievementsScroll", win.transform, out achListRoot);
            achScrollRoot.SetActive(false);

            // Footer Actions (y: 0.02..0.115)
            GameObject footer = new GameObject("Footer", typeof(RectTransform));
            footer.transform.SetParent(win.transform, false);
            RectTransform frt = footer.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0.02f, 0.02f);
            frt.anchorMax = new Vector2(0.98f, 0.115f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            freeSupplyBtn = CreateBtn("FreeSupplyBtn", footer.transform, "NHẬN RƯƠNG TIẾP TẾ MIỄN PHÍ",
                DarkFantasyFrameStyle.EmeraldButton, new Vector2(0.01f, 0.08f), new Vector2(0.56f, 0.92f));
            freeSupplyBtnText = freeSupplyBtn.GetComponentInChildren<Text>();
            freeSupplyBtn.onClick.AddListener(OnClaimFreeSupplyChestClicked);

            Button goWheelBtn = CreateBtn("GoToWheelBtn", footer.transform, "MỞ VÒNG QUAY MAY MẮN",
                DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.59f, 0.08f), new Vector2(0.99f, 0.92f));
            goWheelBtn.onClick.AddListener(() =>
            {
                CloseInventory();
                if (ownerMenu != null && ownerMenu.LuckyWheel != null)
                {
                    ownerMenu.LuckyWheel.OpenWheel();
                }
            });

            BuildLootResultSubPopup(modalRoot.transform);
            BuildChestHeroesSubPopup(modalRoot.transform);
            modalRoot.SetActive(false);
        }

        private GameObject CreateGridScrollContainer(string name, Transform parent, Vector2 cellSize, out RectTransform contentRt)
        {
            GameObject scrollGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            RectTransform srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.02f, 0.13f);
            srt.anchorMax = new Vector2(0.98f, 0.78f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            Image scrollBg = scrollGo.GetComponent<Image>();
            scrollBg.sprite = AureliaGraphicsUpgrader.GetFullRectWhiteSprite();
            scrollBg.color = new Color(0.03f, 0.05f, 0.09f, 0.74f);
            Mask mask = scrollGo.GetComponent<Mask>();
            mask.showMaskGraphic = true;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            GridLayoutGroup glg = contentGo.GetComponent<GridLayoutGroup>();
            glg.padding = new RectOffset(14, 14, 14, 14);
            glg.spacing = new Vector2(14f, 14f);
            glg.cellSize = cellSize;
            glg.constraint = GridLayoutGroup.Constraint.Flexible;
            glg.childAlignment = TextAnchor.UpperLeft;

            ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = contentRt;
            sr.viewport = srt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;
            return scrollGo;
        }

        private GameObject CreateVerticalScrollContainer(string name, Transform parent, out RectTransform contentRt)
        {
            GameObject scrollGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            RectTransform srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.02f, 0.13f);
            srt.anchorMax = new Vector2(0.98f, 0.78f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            Image scrollBg = scrollGo.GetComponent<Image>();
            scrollBg.sprite = AureliaGraphicsUpgrader.GetFullRectWhiteSprite();
            scrollBg.color = new Color(0.03f, 0.05f, 0.09f, 0.74f);
            Mask mask = scrollGo.GetComponent<Mask>();
            mask.showMaskGraphic = true;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 12, 14);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = contentRt;
            sr.viewport = srt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 30f;
            return scrollGo;
        }

        private void BuildLootResultSubPopup(Transform parent)
        {
            lootResultPopup = new GameObject("LootResultPopup", typeof(RectTransform), typeof(Image));
            lootResultPopup.transform.SetParent(parent, false);
            RectTransform rrt = lootResultPopup.GetComponent<RectTransform>();
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            Image bg = lootResultPopup.GetComponent<Image>();
            bg.color = AureliaGraphicsUpgrader.ColorBackdropModal;
            bg.raycastTarget = true;

            GameObject card = new GameObject("LootCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(lootResultPopup.transform, false);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.24f, 0.22f);
            crt.anchorMax = new Vector2(0.76f, 0.78f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(card.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);

            GameObject glow = new GameObject("LootGlow", typeof(RectTransform), typeof(Image));
            glow.transform.SetParent(card.transform, false);
            RectTransform grt = glow.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.15f, 0.55f);
            grt.anchorMax = new Vector2(0.85f, 1.05f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;
            Image gImg = glow.GetComponent<Image>();
            gImg.sprite = AureliaGraphicsUpgrader.GetSoftGlowSprite();
            gImg.color = new Color(1f, 0.78f, 0.24f, 0.35f);
            gImg.raycastTarget = false;

            lootResultTitleText = CreateText("LootTitle", card.transform, 23, new Color(1f, 0.85f, 0.26f),
                new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f), TextAnchor.MiddleCenter, FontStyle.Bold);

            lootResultBodyText = CreateText("LootBody", card.transform, 17, new Color(0.92f, 0.95f, 1f),
                new Vector2(0.07f, 0.24f), new Vector2(0.93f, 0.76f), TextAnchor.MiddleCenter, FontStyle.Normal);

            Button okBtn = CreateBtn("LootClaimOk", card.transform, "XÁC NHẬN",
                DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.26f, 0.06f), new Vector2(0.74f, 0.20f), true);
            okBtn.onClick.AddListener(() => lootResultPopup.SetActive(false));

            lootResultPopup.SetActive(false);
        }

        private void BuildChestHeroesSubPopup(Transform parent)
        {
            chestHeroesPopup = new GameObject("ChestHeroesPopup", typeof(RectTransform), typeof(Image));
            chestHeroesPopup.transform.SetParent(parent, false);
            RectTransform prt = chestHeroesPopup.GetComponent<RectTransform>();
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            Image bg = chestHeroesPopup.GetComponent<Image>();
            bg.color = AureliaGraphicsUpgrader.ColorBackdropModal;
            bg.raycastTarget = true;

            GameObject panel = new GameObject("ChestHeroesPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(chestHeroesPopup.transform, false);
            RectTransform panelRt = panel.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.06f, 0.14f);
            panelRt.anchorMax = new Vector2(0.94f, 0.86f);
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(panel.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);

            chestHeroesTitleText = CreateText("ChestHeroesTitle", panel.transform, 24, new Color(1f, 0.85f, 0.28f),
                new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.96f), TextAnchor.MiddleCenter, FontStyle.Bold);
            chestHeroesTitleText.text = "DANH SÁCH NHÂN VẬT TRONG RƯƠNG";

            chestHeroesSubtitleText = CreateText("ChestHeroesSub", panel.transform, 14, new Color(0.80f, 0.86f, 0.94f),
                new Vector2(0.04f, 0.77f), new Vector2(0.96f, 0.84f), TextAnchor.MiddleCenter, FontStyle.Normal);
            chestHeroesSubtitleText.text = "Nhân vật đã sở hữu sẽ được bôi đen.";

            GameObject gridGo = new GameObject("ChestHeroesGrid", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            gridGo.transform.SetParent(panel.transform, false);
            chestHeroesGridRoot = gridGo.GetComponent<RectTransform>();
            chestHeroesGridRoot.anchorMin = new Vector2(0.03f, 0.18f);
            chestHeroesGridRoot.anchorMax = new Vector2(0.97f, 0.75f);
            chestHeroesGridRoot.offsetMin = Vector2.zero;
            chestHeroesGridRoot.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = gridGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 8, 8);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Button closeBtn = CreateBtn("ChestHeroesCloseBtn", panel.transform, "ĐÓNG",
                DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.36f, 0.04f), new Vector2(0.64f, 0.14f), true);
            closeBtn.onClick.AddListener(() =>
            {
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
                chestHeroesPopup.SetActive(false);
            });

            chestHeroesPopup.SetActive(false);
        }

        private void ShowChestHeroesDetail(string chestDisplayName)
        {
            if (chestHeroesPopup == null || chestHeroesGridRoot == null) return;

            ClearList(spawnedChestHeroCards);

            if (chestHeroesTitleText != null)
            {
                chestHeroesTitleText.text = string.IsNullOrEmpty(chestDisplayName)
                    ? "NHÂN VẬT TRONG RƯƠNG"
                    : $"NHÂN VẬT TRONG {chestDisplayName.ToUpperInvariant()}";
            }

            PlayerSaveDataDto save = JsonSaveService.Load();
            List<CharacterStats> heroes = ownerMenu != null
                ? ownerMenu.GetBaseTemplateHeroes()
                : new List<CharacterStats>();

            int ownedCount = 0;
            for (int i = 0; i < heroes.Count; i++)
            {
                CharacterStats hero = heroes[i];
                if (hero == null) continue;
                string heroId = !string.IsNullOrEmpty(hero.CharacterID) ? hero.CharacterID : hero.name;
                bool isOwned = save != null && save.UnlockedHeroIds != null && save.UnlockedHeroIds.Contains(heroId);
                if (isOwned) ownedCount++;

                spawnedChestHeroCards.Add(CreateChestHeroDetailCard(hero, isOwned));
            }

            if (chestHeroesSubtitleText != null)
            {
                chestHeroesSubtitleText.text = $"Hiện có {heroes.Count} nhân vật trong rương • Đã sở hữu: {ownedCount}/{heroes.Count}";
            }

            chestHeroesPopup.SetActive(true);
            chestHeroesPopup.transform.SetAsLastSibling();
        }

        private GameObject CreateChestHeroDetailCard(CharacterStats hero, bool isOwned)
        {
            GameObject card = new GameObject($"HeroDetail_{hero.name}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(chestHeroesGridRoot, false);

            Image cardBg = card.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(cardBg, DarkFantasyFrameStyle.NeutralTintableFrame, true);
            cardBg.color = isOwned
                ? new Color(0.06f, 0.07f, 0.09f, 0.96f)
                : new Color(0.11f, 0.15f, 0.24f, 0.96f);

            // Khung ảnh nhân vật
            GameObject artFrame = new GameObject("ArtFrame", typeof(RectTransform), typeof(Image));
            artFrame.transform.SetParent(card.transform, false);
            RectTransform afRt = artFrame.GetComponent<RectTransform>();
            afRt.anchorMin = new Vector2(0.06f, 0.18f);
            afRt.anchorMax = new Vector2(0.94f, 0.94f);
            afRt.offsetMin = Vector2.zero;
            afRt.offsetMax = Vector2.zero;
            Image afBg = artFrame.GetComponent<Image>();
            afBg.color = new Color(0.04f, 0.06f, 0.10f, 0.95f);
            afBg.raycastTarget = false;

            GameObject imgGo = new GameObject("HeroImage", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(artFrame.transform, false);
            RectTransform imgRt = imgGo.GetComponent<RectTransform>();
            imgRt.anchorMin = new Vector2(0.04f, 0.04f);
            imgRt.anchorMax = new Vector2(0.96f, 0.96f);
            imgRt.offsetMin = Vector2.zero;
            imgRt.offsetMax = Vector2.zero;
            Image heroImg = imgGo.GetComponent<Image>();
            heroImg.sprite = hero.FullBody != null ? hero.FullBody : hero.Portrait;
            heroImg.preserveAspect = true;
            heroImg.raycastTarget = false;
            // Bôi đen nếu đã sở hữu
            heroImg.color = isOwned ? new Color(0.07f, 0.07f, 0.09f, 1f) : Color.white;

            if (isOwned)
            {
                GameObject darkOverlay = new GameObject("OwnedOverlay", typeof(RectTransform), typeof(Image));
                darkOverlay.transform.SetParent(artFrame.transform, false);
                RectTransform doRt = darkOverlay.GetComponent<RectTransform>();
                doRt.anchorMin = Vector2.zero;
                doRt.anchorMax = Vector2.one;
                doRt.offsetMin = Vector2.zero;
                doRt.offsetMax = Vector2.zero;
                Image doImg = darkOverlay.GetComponent<Image>();
                doImg.color = new Color(0f, 0f, 0f, 0.52f);
                doImg.raycastTarget = false;

                GameObject badgeGo = new GameObject("OwnedBadge", typeof(RectTransform), typeof(Image));
                badgeGo.transform.SetParent(artFrame.transform, false);
                RectTransform bRt = badgeGo.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.06f, 0.39f);
                bRt.anchorMax = new Vector2(0.94f, 0.61f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;
                Image bImg = badgeGo.GetComponent<Image>();
                bImg.color = new Color(0.05f, 0.06f, 0.09f, 0.92f);
                bImg.raycastTarget = false;

                Text ownedTxt = CreateText("OwnedText", badgeGo.transform, 16, new Color(1f, 0.85f, 0.30f),
                    Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
                ownedTxt.text = "Đã sở hữu";
            }

            // Tên nhân vật
            Text nameTxt = CreateText("HeroName", card.transform, 15,
                isOwned ? new Color(0.62f, 0.66f, 0.72f) : Color.white,
                new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.16f), TextAnchor.MiddleCenter, FontStyle.Bold);
            nameTxt.text = !string.IsNullOrEmpty(hero.CharacterName) ? hero.CharacterName : hero.name;

            return card;
        }

        private Transform ResolveSafeContainer()
        {
            if (ownerMenu == null) return transform;
            return ownerMenu.transform.Find("SafeAreaContainer")
                ?? ownerMenu.transform.Find("SafeAreaRoot")
                ?? ownerMenu.transform;
        }

        public void RefreshInventoryUI()
        {
            if (modalRoot == null) return;

            PlayerSaveDataDto save = JsonSaveService.Load();
            int totalQty = JsonSaveService.GetTotalInventoryCount(save);
            int claimableAch = CountClaimableAchievements(save);
            int curGold = PlayerCurrencyStore.LoadGold();
            int curDiamonds = PlayerCurrencyStore.LoadDiamonds();

            if (headerStatsText != null)
            {
                string titleStr = string.IsNullOrEmpty(save.EquippedTitle) ? "Chưa trang bị" : $"[{save.EquippedTitle}]";
                headerStatsText.text =
                    $"Vàng: {curGold:N0}  •  KC: {curDiamonds:N0}  •  Rương: {totalQty}  •  Vé Gợi Ý: {save.HintTokens}  •  Lượt Quay: {save.WheelFreeSpins}  •  Danh hiệu: {titleStr}";
            }

            RefreshTabButtonsVisual(totalQty, claimableAch);

            if (activeTab == InventoryTab.Chests)
            {
                RebuildChestsTab(save);
            }
            else if (activeTab == InventoryTab.DiamondShop)
            {
                RebuildDiamondShopTab(save, curDiamonds);
            }
            else
            {
                RebuildAchievementsTab(save);
            }

            RefreshFreeSupplyButtonText();
            Canvas.ForceUpdateCanvases();
        }

        private void RefreshTabButtonsVisual(int chestCount, int claimableAch)
        {
            Color activeBg = new Color(0.831f, 0.635f, 0.298f, 0.98f);    // #D4A24C
            Color inactiveBg = new Color(0.141f, 0.196f, 0.278f, 0.96f);  // #243247
            Color activeTxt = AureliaGraphicsUpgrader.ColorTextOnPrimary;
            Color inactiveTxt = AureliaGraphicsUpgrader.ColorTextOnSecondary;

            if (tabChestsBtnBg != null) tabChestsBtnBg.color = activeTab == InventoryTab.Chests ? activeBg : inactiveBg;
            if (tabChestsBtnText != null)
            {
                tabChestsBtnText.color = activeTab == InventoryTab.Chests ? activeTxt : inactiveTxt;
                tabChestsBtnText.text = chestCount > 0 ? $"KHO RƯƠNG ({chestCount})" : "KHO RƯƠNG";
            }

            if (tabShopBtnBg != null) tabShopBtnBg.color = activeTab == InventoryTab.DiamondShop ? activeBg : inactiveBg;
            if (tabShopBtnText != null)
            {
                tabShopBtnText.color = activeTab == InventoryTab.DiamondShop ? activeTxt : inactiveTxt;
                tabShopBtnText.text = "ĐỔI KIM CƯƠNG";
            }

            if (tabAchBtnBg != null) tabAchBtnBg.color = activeTab == InventoryTab.Achievements ? activeBg : inactiveBg;
            if (tabAchBtnText != null)
            {
                tabAchBtnText.color = activeTab == InventoryTab.Achievements ? activeTxt : inactiveTxt;
                tabAchBtnText.text = claimableAch > 0 ? $"THÀNH TỰU & DANH HIỆU (+{claimableAch})" : "THÀNH TỰU & DANH HIỆU";
            }
        }

        // ==================== TAB 1: KHO RƯƠNG ====================

        private void RebuildChestsTab(PlayerSaveDataDto save)
        {
            ClearList(spawnedCards);

            bool hasItems = save.InventoryItems != null && save.InventoryItems.Count > 0;
            if (emptyStateText != null)
            {
                emptyStateText.gameObject.SetActive(!hasItems);
            }

            if (hasItems)
            {
                for (int i = 0; i < save.InventoryItems.Count; i++)
                {
                    InventoryItemEntryDto item = save.InventoryItems[i];
                    if (item == null || item.Quantity <= 0) continue;
                    spawnedCards.Add(CreateItemCard(item));
                }
            }
        }

        private GameObject CreateItemCard(InventoryItemEntryDto entry)
        {
            GameObject card = new GameObject($"InvCard_{entry.ItemId}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(cardsGridRoot, false);

            Image cardBg = card.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(cardBg, DarkFantasyFrameStyle.NeutralTintableFrame, true);
            cardBg.color = GetRarityCardTint(entry.Kind);

            GameObject accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(card.transform, false);
            RectTransform art = accent.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0.02f, 0.94f);
            art.anchorMax = new Vector2(0.98f, 0.985f);
            art.offsetMin = Vector2.zero;
            art.offsetMax = Vector2.zero;
            Image accImg = accent.GetComponent<Image>();
            accImg.color = GetRarityAccentColor(entry.Kind);
            accImg.raycastTarget = false;

            GameObject iconBg = new GameObject("IconBg", typeof(RectTransform), typeof(Image));
            iconBg.transform.SetParent(card.transform, false);
            RectTransform ibRt = iconBg.GetComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.04f, 0.34f);
            ibRt.anchorMax = new Vector2(0.30f, 0.88f);
            ibRt.offsetMin = Vector2.zero;
            ibRt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(iconBg.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel, false);

            GameObject iconImgGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconImgGo.transform.SetParent(iconBg.transform, false);
            RectTransform iiRt = iconImgGo.GetComponent<RectTransform>();
            iiRt.anchorMin = new Vector2(0.08f, 0.08f);
            iiRt.anchorMax = new Vector2(0.92f, 0.92f);
            iiRt.offsetMin = Vector2.zero;
            iiRt.offsetMax = Vector2.zero;
            Image iconImg = iconImgGo.GetComponent<Image>();
            iconImg.sprite = AureliaGraphicsUpgrader.GetInventoryItemSprite(entry.Kind);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            GameObject qtyBadge = new GameObject("QtyBadge", typeof(RectTransform), typeof(Image));
            qtyBadge.transform.SetParent(iconBg.transform, false);
            RectTransform qrt = qtyBadge.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(0.55f, 0.02f);
            qrt.anchorMax = new Vector2(0.98f, 0.34f);
            qrt.offsetMin = Vector2.zero;
            qrt.offsetMax = Vector2.zero;
            Image qImg = qtyBadge.GetComponent<Image>();
            qImg.color = new Color(0.06f, 0.08f, 0.14f, 0.94f);
            qImg.raycastTarget = false;

            Text qtyTxt = CreateText("QtyTxt", qtyBadge.transform, 14, new Color(1f, 0.86f, 0.32f),
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
            qtyTxt.text = $"x{entry.Quantity}";

            Text nameTxt = CreateText("ItemName", card.transform, 18, GetRarityAccentColor(entry.Kind),
                new Vector2(0.33f, 0.68f), new Vector2(0.96f, 0.90f), TextAnchor.MiddleLeft, FontStyle.Bold);
            nameTxt.text = string.IsNullOrEmpty(entry.DisplayName) ? entry.ItemId : entry.DisplayName;

            Text descTxt = CreateText("ItemDesc", card.transform, 13, new Color(0.84f, 0.88f, 0.95f),
                new Vector2(0.33f, 0.32f), new Vector2(0.96f, 0.68f), TextAnchor.UpperLeft, FontStyle.Normal);
            descTxt.text = entry.Description;

            bool isConsumableTicket = entry.Kind == InventoryItemKind.HintPack || entry.Kind == InventoryItemKind.SpinTicket;
            string singleVerb = isConsumableTicket ? "DÙNG x1" : "MỞ x1";

            string capturedId = entry.ItemId;
            string capturedName = string.IsNullOrEmpty(entry.DisplayName) ? entry.ItemId : entry.DisplayName;
            int capturedQty = entry.Quantity;

            if (!isConsumableTicket)
            {
                if (capturedQty > 1)
                {
                    Button openOneBtn = CreateBtn("OpenOneBtn", card.transform, singleVerb,
                        DarkFantasyFrameStyle.ArcaneBlueButton, new Vector2(0.04f, 0.06f), new Vector2(0.34f, 0.26f));
                    openOneBtn.onClick.AddListener(() => OpenOrUseItem(capturedId, 1));

                    Button openAllBtn = CreateBtn("OpenAllBtn", card.transform, $"MỞ HẾT ({capturedQty})",
                        DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.355f, 0.06f), new Vector2(0.695f, 0.26f), true);
                    openAllBtn.onClick.AddListener(() => OpenOrUseItem(capturedId, capturedQty));

                    Button detailBtn = CreateBtn("DetailBtn", card.transform, "CHI TIẾT",
                        DarkFantasyFrameStyle.ArcaneBlueButton, new Vector2(0.71f, 0.06f), new Vector2(0.96f, 0.26f));
                    detailBtn.onClick.AddListener(() =>
                    {
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
                        ShowChestHeroesDetail(capturedName);
                    });
                }
                else
                {
                    Button openOneBtn = CreateBtn("OpenOneBtn", card.transform, "MỞ RƯƠNG NGAY",
                        DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.04f, 0.06f), new Vector2(0.66f, 0.26f), true);
                    openOneBtn.onClick.AddListener(() => OpenOrUseItem(capturedId, 1));

                    Button detailBtn = CreateBtn("DetailBtn", card.transform, "CHI TIẾT",
                        DarkFantasyFrameStyle.ArcaneBlueButton, new Vector2(0.68f, 0.06f), new Vector2(0.96f, 0.26f));
                    detailBtn.onClick.AddListener(() =>
                    {
                        ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
                        ShowChestHeroesDetail(capturedName);
                    });
                }
            }
            else if (capturedQty > 1)
            {
                Button openOneBtn = CreateBtn("OpenOneBtn", card.transform, singleVerb,
                    DarkFantasyFrameStyle.ArcaneBlueButton, new Vector2(0.04f, 0.06f), new Vector2(0.49f, 0.26f));
                openOneBtn.onClick.AddListener(() => OpenOrUseItem(capturedId, 1));

                Button openAllBtn = CreateBtn("OpenAllBtn", card.transform, $"DÙNG HẾT ({capturedQty})",
                    DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.51f, 0.06f), new Vector2(0.96f, 0.26f), true);
                openAllBtn.onClick.AddListener(() => OpenOrUseItem(capturedId, capturedQty));
            }
            else
            {
                Button openOneBtn = CreateBtn("OpenOneBtn", card.transform, "SỬ DỤNG NGAY",
                    DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.26f), true);
                openOneBtn.onClick.AddListener(() => OpenOrUseItem(capturedId, 1));
            }

            return card;
        }

        // ==================== TAB 2: ĐỔI KIM CƯƠNG ====================

        private void RebuildDiamondShopTab(PlayerSaveDataDto save, int curDiamonds)
        {
            ClearList(spawnedShopCards);

            spawnedShopCards.Add(CreateDiamondShopCard(
                "Shop_SilverChest",
                InventoryItemKind.SilverChest,
                "RƯƠNG BẠC SUNSWORN",
                "Đổi 20 Kim Cương lấy 1 Rương Bạc gửi vào Kho Rương.\nChứa 200-320 Vàng, 12-25 KC, +1 Vé Gợi Ý & cơ hội +1 Vé Quay.",
                20,
                curDiamonds >= 20,
                "ĐỔI 20 KC",
                OnBuySilverChestClicked));

            spawnedShopCards.Add(CreateDiamondShopCard(
                "Shop_GoldChest",
                InventoryItemKind.GoldChest,
                "RƯƠNG HOÀNG KIM",
                "Đổi 50 Kim Cương lấy 1 Rương Hoàng Kim gửi vào Kho Rương.\nTỷ lệ cao rơi Danh hiệu hiếm, Vé Quay & Chiêu mộ Tướng cơ bản.",
                50,
                curDiamonds >= 50,
                "ĐỔI 50 KC",
                OnBuyGoldChestClicked));

            spawnedShopCards.Add(CreateDiamondShopCard(
                "Shop_Hints",
                InventoryItemKind.HintPack,
                "+2 VÉ GỢI Ý CỜ THẾ",
                "Đổi 15 Kim Cương nhận trực tiếp +2 Vé Gợi Ý dùng cho 5 màn Cờ Thế 1 Lượt.\nHiện đang có: " + save.HintTokens + " Vé Gợi Ý.",
                15,
                curDiamonds >= 15,
                "ĐỔI 15 KC",
                OnBuyHintPackClicked));

            List<CharacterStats> missingBase = ownerMenu != null
                ? ownerMenu.GetMissingBaseTemplateHeroes(save)
                : new List<CharacterStats>();
            bool hasMissingBase = missingBase.Count > 0;
            string recruitDesc = hasMissingBase
                ? $"Đổi 80 Kim Cương chiêu mộ lại 1 trong {missingBase.Count} Tướng cơ bản đã bán (Paladin/Sniper/Assassin/Mage/Golem).\nLưu ý: Vua Krag'thar mở khóa qua nhánh 3B Chiến dịch."
                : "Bạn đã sở hữu đủ cả 5 Tướng cơ bản của Đội Sunsworn!\n(Tướng thứ 6 Vua Krag'thar mở khóa qua nhánh Liên Minh 3B).";
            string recruitBtnLabel = hasMissingBase ? "CHIÊU MỘ (80 KC)" : "ĐÃ ĐỦ 5 TƯỚNG CƠ BẢN";

            spawnedShopCards.Add(CreateDiamondShopCard(
                "Shop_RecruitHero",
                InventoryItemKind.RuneChest,
                "CHIÊU MỘ LẠI TƯỚNG CƠ BẢN",
                recruitDesc,
                80,
                hasMissingBase && curDiamonds >= 80,
                recruitBtnLabel,
                OnRecruitBaseHeroClicked));
        }

        private GameObject CreateDiamondShopCard(
            string cardName,
            InventoryItemKind iconKind,
            string title,
            string description,
            int diamondCost,
            bool interactable,
            string buttonLabel,
            Action onClick)
        {
            GameObject card = new GameObject(cardName, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(shopGridRoot, false);

            Image cardBg = card.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(cardBg, DarkFantasyFrameStyle.NeutralTintableFrame, true);
            cardBg.color = GetRarityCardTint(iconKind);

            GameObject accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(card.transform, false);
            RectTransform art = accent.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0.02f, 0.94f);
            art.anchorMax = new Vector2(0.98f, 0.985f);
            art.offsetMin = Vector2.zero;
            art.offsetMax = Vector2.zero;
            Image accImg = accent.GetComponent<Image>();
            accImg.color = new Color(0.28f, 0.86f, 1.0f, 1f);
            accImg.raycastTarget = false;

            GameObject iconBg = new GameObject("IconBg", typeof(RectTransform), typeof(Image));
            iconBg.transform.SetParent(card.transform, false);
            RectTransform ibRt = iconBg.GetComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.04f, 0.34f);
            ibRt.anchorMax = new Vector2(0.27f, 0.88f);
            ibRt.offsetMin = Vector2.zero;
            ibRt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(iconBg.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel, false);

            GameObject iconImgGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconImgGo.transform.SetParent(iconBg.transform, false);
            RectTransform iiRt = iconImgGo.GetComponent<RectTransform>();
            iiRt.anchorMin = new Vector2(0.10f, 0.10f);
            iiRt.anchorMax = new Vector2(0.90f, 0.90f);
            iiRt.offsetMin = Vector2.zero;
            iiRt.offsetMax = Vector2.zero;
            Image iconImg = iconImgGo.GetComponent<Image>();
            iconImg.sprite = AureliaGraphicsUpgrader.GetInventoryItemSprite(iconKind);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            Text priceTag = CreateText("PriceTag", card.transform, 14, new Color(0.32f, 0.90f, 1f),
                new Vector2(0.72f, 0.72f), new Vector2(0.96f, 0.90f), TextAnchor.MiddleRight, FontStyle.Bold);
            priceTag.text = $"{diamondCost} KC";

            Text nameTxt = CreateText("Title", card.transform, 16, GetRarityAccentColor(iconKind),
                new Vector2(0.30f, 0.70f), new Vector2(0.74f, 0.90f), TextAnchor.MiddleLeft, FontStyle.Bold);
            AureliaGraphicsUpgrader.ApplyTypographyRange(nameTxt, 14, 17, FontStyle.Bold, false);
            nameTxt.text = title;

            Text descTxt = CreateText("Desc", card.transform, 14, new Color(0.86f, 0.90f, 0.97f),
                new Vector2(0.30f, 0.30f), new Vector2(0.96f, 0.70f), TextAnchor.UpperLeft, FontStyle.Normal);
            AureliaGraphicsUpgrader.ApplyTypographyRange(descTxt, 13, 15, FontStyle.Normal, false);
            descTxt.text = description;

            Button buyBtn = CreateBtn("BuyBtn", card.transform, buttonLabel,
                interactable ? DarkFantasyFrameStyle.GoldActionButton : DarkFantasyFrameStyle.DisabledButton,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.25f), interactable);
            buyBtn.interactable = interactable;
            buyBtn.onClick.AddListener(() => onClick?.Invoke());
            return card;
        }

        private bool SpendDiamondsOrWarn(int cost)
        {
            bool ok = ownerMenu != null
                ? ownerMenu.TrySpendDiamonds(cost)
                : PlayerCurrencyStore.TrySpendDiamonds(cost);
            if (!ok)
            {
                ShowLootPopup("KHÔNG ĐỦ KIM CƯƠNG", $"Bạn cần {cost} Kim Cương để đổi vật phẩm này.\nHãy xem Quảng Cáo (+20 KC), vượt ải Chiến dịch, Leo Tháp hoặc nhận thưởng Thành tựu!");
                return false;
            }
            return true;
        }

        private void OnBuySilverChestClicked()
        {
            if (!SpendDiamondsOrWarn(20)) return;
            JsonSaveService.AddInventoryItem(
                "CHEST_SILVER",
                InventoryItemKind.SilverChest,
                "Rương Bạc Sunsworn",
                "Chứa 200-320 Vàng, 12-25 Kim Cương, +1 Vé Gợi Ý & cơ hội +1 Vé Quay.",
                1);
            ownerMenu?.OnInventoryUpdated();
            RefreshInventoryUI();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);
            ShowLootPopup("ĐỔI RƯƠNG BẠC THÀNH CÔNG!", "Đã trừ 20 Kim Cương và gửi +1 [Rương Bạc Sunsworn] vào Tab KHO RƯƠNG!");
        }

        private void OnBuyGoldChestClicked()
        {
            if (!SpendDiamondsOrWarn(50)) return;
            JsonSaveService.AddInventoryItem(
                "CHEST_GOLD",
                InventoryItemKind.GoldChest,
                "Rương Hoàng Kim",
                "Chứa 350-560 Vàng, 30-60 KC, +2 Vé Gợi Ý & tỷ lệ cao rơi Danh hiệu hiếm / Vé Quay / Chiêu mộ Tướng.",
                1);
            ownerMenu?.OnInventoryUpdated();
            RefreshInventoryUI();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);
            ShowLootPopup("ĐỔI RƯƠNG HOÀNG KIM THÀNH CÔNG!", "Đã trừ 50 Kim Cương và gửi +1 [Rương Hoàng Kim] vào Tab KHO RƯƠNG!");
        }

        private void OnBuyHintPackClicked()
        {
            if (!SpendDiamondsOrWarn(15)) return;
            PlayerSaveDataDto save = JsonSaveService.Load();
            save.HintTokens += 2;
            JsonSaveService.Save(save);
            ownerMenu?.OnInventoryUpdated();
            RefreshInventoryUI();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);
            ShowLootPopup("NHẬN +2 VÉ GỢI Ý CỜ THẾ!", $"Đã trừ 15 Kim Cương và cộng trực tiếp +2 Vé Gợi Ý.\nTổng Vé Gợi Ý hiện có: {save.HintTokens}.");
        }

        private void OnRecruitBaseHeroClicked()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            List<CharacterStats> missingBase = ownerMenu != null
                ? ownerMenu.GetMissingBaseTemplateHeroes(save)
                : new List<CharacterStats>();
            if (missingBase.Count == 0)
            {
                ShowLootPopup("ĐÃ ĐỦ 5 TƯỚNG CƠ BẢN", "Bạn đã sở hữu đầy đủ 5 Tướng cơ bản của Đội Sunsworn.");
                return;
            }
            if (!SpendDiamondsOrWarn(80)) return;

            save = JsonSaveService.Load();
            CharacterStats picked = missingBase[0];
            string heroId = !string.IsNullOrEmpty(picked.CharacterID) ? picked.CharacterID : picked.name;
            if (!save.UnlockedHeroIds.Contains(heroId))
            {
                save.UnlockedHeroIds.Add(heroId);
            }
            save.ShowcaseHeroId = heroId;
            JsonSaveService.Save(save);

            ownerMenu?.SyncUnlockedHeroesAfterChest();
            ownerMenu?.OnInventoryUpdated();
            RefreshInventoryUI();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);
            ShowLootPopup("CHIÊU MỘ TƯỚNG THÀNH CÔNG!", $"Đã trừ 80 Kim Cương và chiêu mộ lại [{picked.CharacterName}] vào đội hình Sunsworn!");
        }

        // ==================== TAB 3: THÀNH TỰU & DANH HIỆU ====================

        private void RebuildAchievementsTab(PlayerSaveDataDto save)
        {
            ClearList(spawnedAchRows);

            spawnedAchRows.Add(CreateSectionHeaderRow("MỐC THÀNH TỰU CHIẾN THUẬT (6 MỐC)", new Color(1f, 0.84f, 0.30f)));

            for (int i = 0; i < Achievements.Length; i++)
            {
                spawnedAchRows.Add(CreateAchievementRow(Achievements[i], save));
            }

            string equippedLabel = string.IsNullOrEmpty(save.EquippedTitle)
                ? "DANH HIỆU ĐÃ MỞ KHÓA (Đang dùng: Chưa trang bị)"
                : $"DANH HIỆU ĐÃ MỞ KHÓA (Đang dùng: [{save.EquippedTitle}])";
            spawnedAchRows.Add(CreateSectionHeaderRow(equippedLabel, new Color(0.38f, 0.90f, 1.0f)));

            if (save.UnlockedTitles != null)
            {
                for (int i = 0; i < save.UnlockedTitles.Count; i++)
                {
                    string title = save.UnlockedTitles[i];
                    if (string.IsNullOrWhiteSpace(title)) continue;
                    bool isEquipped = string.Equals(save.EquippedTitle, title, StringComparison.OrdinalIgnoreCase);
                    spawnedAchRows.Add(CreateTitleRow(title, isEquipped));
                }
            }
        }

        private GameObject CreateSectionHeaderRow(string headerText, Color color)
        {
            GameObject row = new GameObject("SectionHeader", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(achListRoot, false);
            LayoutElement le = row.GetComponent<LayoutElement>();
            le.preferredHeight = 36f;
            le.minHeight = 36f;
            row.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.22f, 0.95f);

            Text t = CreateText("HeaderTxt", row.transform, 15, color,
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f), TextAnchor.MiddleLeft, FontStyle.Bold);
            t.text = headerText;
            return row;
        }

        private GameObject CreateAchievementRow(AchievementDef def, PlayerSaveDataDto save)
        {
            int rawProg = GetAchievementProgress(def.Id, save);
            int clampedProg = Mathf.Min(rawProg, def.TargetCount);
            bool reached = rawProg >= def.TargetCount;
            bool claimed = save.ClaimedAchievementIds != null && save.ClaimedAchievementIds.Contains(def.Id);

            GameObject row = new GameObject($"Ach_{def.Id}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(achListRoot, false);
            LayoutElement le = row.GetComponent<LayoutElement>();
            le.preferredHeight = 76f;
            le.minHeight = 76f;

            Image bg = row.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(bg, DarkFantasyFrameStyle.NeutralTintableFrame, true);
            bg.color = claimed
                ? new Color(0.09f, 0.16f, 0.14f, 0.92f)
                : (reached ? new Color(0.22f, 0.17f, 0.08f, 0.98f) : new Color(0.10f, 0.13f, 0.20f, 0.95f));

            StringBuilder rewardSb = new StringBuilder();
            rewardSb.Append($"Thưởng: +{def.RewardGold} Vàng, +{def.RewardDiamonds} KC");
            if (!string.IsNullOrEmpty(def.RewardTitle)) rewardSb.Append($", Danh hiệu [{def.RewardTitle}]");
            if (def.RewardSpins > 0) rewardSb.Append($", +{def.RewardSpins} Vé Quay");

            string statusPrefix = claimed ? "[ĐÃ NHẬN] " : (reached ? "[ĐÃ ĐẠT] " : "[CHƯA ĐẠT] ");
            Color titleColor = claimed
                ? new Color(0.55f, 0.92f, 0.68f)
                : (reached ? new Color(1f, 0.86f, 0.28f) : Color.white);

            Text titleTxt = CreateText("Title", row.transform, 16, titleColor,
                new Vector2(0.02f, 0.56f), new Vector2(0.75f, 0.94f), TextAnchor.MiddleLeft, FontStyle.Bold);
            AureliaGraphicsUpgrader.ApplyTypographyRange(titleTxt, 14, 17, FontStyle.Bold, false);
            titleTxt.text = $"{statusPrefix}{def.Title}  ({clampedProg}/{def.TargetCount})";

            Text detailTxt = CreateText("Detail", row.transform, 14, new Color(0.84f, 0.89f, 0.96f),
                new Vector2(0.02f, 0.06f), new Vector2(0.75f, 0.56f), TextAnchor.MiddleLeft, FontStyle.Normal);
            AureliaGraphicsUpgrader.ApplyTypographyRange(detailTxt, 13, 15, FontStyle.Normal, false);
            detailTxt.text = $"{def.RequirementText}\n{rewardSb}";

            string btnLabel = claimed ? "ĐÃ NHẬN" : (reached ? "NHẬN THƯỞNG" : "CHƯA ĐẠT");
            DarkFantasyFrameStyle btnStyle = claimed
                ? DarkFantasyFrameStyle.DisabledButton
                : (reached ? DarkFantasyFrameStyle.GoldActionButton : DarkFantasyFrameStyle.DisabledButton);

            Button claimBtn = CreateBtn("ClaimAchBtn", row.transform, btnLabel, btnStyle,
                new Vector2(0.77f, 0.16f), new Vector2(0.98f, 0.84f), reached && !claimed);
            claimBtn.interactable = reached && !claimed;

            AchievementDef captured = def;
            claimBtn.onClick.AddListener(() => OnClaimAchievementClicked(captured));
            return row;
        }

        private void OnClaimAchievementClicked(AchievementDef def)
        {
            if (!JsonSaveService.TryClaimAchievement(def.Id, def.RewardGold, def.RewardDiamonds, def.RewardTitle, def.RewardSpins))
            {
                return;
            }

            ownerMenu?.SyncCurrencyFromStore();
            ownerMenu?.OnInventoryUpdated();
            ownerMenu?.RefreshEquippedTitleDisplay();
            RefreshInventoryUI();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Hoàn thành Thành Tựu: [{def.Title}]");
            sb.AppendLine();
            if (def.RewardGold > 0) sb.AppendLine($"• +{def.RewardGold:N0} Vàng");
            if (def.RewardDiamonds > 0) sb.AppendLine($"• +{def.RewardDiamonds:N0} Kim Cương");
            if (def.RewardSpins > 0) sb.AppendLine($"• +{def.RewardSpins} Lượt Quay May Mắn");
            if (!string.IsNullOrEmpty(def.RewardTitle)) sb.AppendLine($"• Mở khóa Danh Hiệu: [{def.RewardTitle}]");

            ShowLootPopup("NHẬN THƯỞNG THÀNH TỰU!", sb.ToString().TrimEnd());
        }

        private GameObject CreateTitleRow(string title, bool isEquipped)
        {
            GameObject row = new GameObject($"TitleRow_{title}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(achListRoot, false);
            LayoutElement le = row.GetComponent<LayoutElement>();
            le.preferredHeight = 48f;
            le.minHeight = 48f;

            Image bg = row.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(bg, DarkFantasyFrameStyle.NeutralTintableFrame, true);
            bg.color = isEquipped ? new Color(0.24f, 0.18f, 0.08f, 0.96f) : new Color(0.09f, 0.12f, 0.19f, 0.94f);

            Text titleTxt = CreateText("TitleName", row.transform, 15,
                isEquipped ? new Color(1f, 0.86f, 0.28f) : new Color(0.90f, 0.94f, 1f),
                new Vector2(0.03f, 0.08f), new Vector2(0.75f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Bold);
            titleTxt.text = isEquipped ? $"[{title}]  —  Đang hiển thị trên Sảnh chính" : $"[{title}]";

            string btnText = isEquipped ? "ĐANG DÙNG" : "TRANG BỊ";
            Button equipBtn = CreateBtn("EquipTitleBtn", row.transform, btnText,
                isEquipped ? DarkFantasyFrameStyle.DisabledButton : DarkFantasyFrameStyle.EmeraldButton,
                new Vector2(0.77f, 0.12f), new Vector2(0.98f, 0.88f));
            equipBtn.interactable = !isEquipped;
            string capturedTitle = title;
            equipBtn.onClick.AddListener(() =>
            {
                JsonSaveService.SetEquippedTitle(capturedTitle);
                ownerMenu?.RefreshEquippedTitleDisplay();
                ownerMenu?.OnInventoryUpdated();
                RefreshInventoryUI();
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            });
            return row;
        }

        // ==================== CHEST OPENING & FREE SUPPLY ====================

        private void OnClaimFreeSupplyChestClicked()
        {
            if (supplyCooldownRemaining > 0f) return;
            supplyCooldownRemaining = SupplyCooldownSeconds;
            JsonSaveService.AddInventoryItem(
                "CHEST_BRONZE",
                InventoryItemKind.BronzeChest,
                "Rương Đồng Chiến Thuật",
                "Rương Tiếp Tế: Chứa 100-180 Vàng, +1 Vé Gợi Ý & cơ hội Kim Cương.",
                1);
            ownerMenu?.OnInventoryUpdated();
            RefreshInventoryUI();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);

            ShowLootPopup("NHẬN RƯƠNG TIẾP TẾ!", "Bạn đã nhận +1 [Rương Đồng Chiến Thuật] vào Kho Rương.\nHãy bấm [MỞ RƯƠNG NGAY] để lấy phần thưởng!");
        }

        private void OpenOrUseItem(string itemId, int count)
        {
            if (count <= 0) return;

            PlayerSaveDataDto save = JsonSaveService.Load();
            InventoryItemEntryDto target = null;
            if (save.InventoryItems != null)
            {
                for (int i = 0; i < save.InventoryItems.Count; i++)
                {
                    if (save.InventoryItems[i] != null && string.Equals(save.InventoryItems[i].ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                    {
                        target = save.InventoryItems[i];
                        break;
                    }
                }
            }
            if (target == null || target.Quantity <= 0) return;

            int actualCount = Mathf.Min(count, target.Quantity);
            InventoryItemKind kind = target.Kind;
            string itemTitle = target.DisplayName;

            if (!JsonSaveService.TryConsumeInventoryItem(itemId, actualCount))
            {
                return;
            }

            save = JsonSaveService.Load();
            int totalGold = 0;
            int totalGems = 0;
            int totalHints = 0;
            int totalSpins = 0;
            List<string> unlockedTitles = new List<string>();
            List<string> unlockedHeroes = new List<string>();

            for (int i = 0; i < actualCount; i++)
            {
                RollSingleItemReward(kind, save, ref totalGold, ref totalGems, ref totalHints, ref totalSpins, unlockedTitles, unlockedHeroes);
            }

            save.HintTokens += totalHints;
            save.WheelFreeSpins += totalSpins;
            JsonSaveService.Save(save);

            if (totalGold > 0 || totalGems > 0)
            {
                if (ownerMenu != null)
                {
                    ownerMenu.AddCurrency(totalGold, totalGems);
                }
                else
                {
                    PlayerCurrencyStore.AddCurrency(totalGold, totalGems);
                }
            }

            if (unlockedHeroes.Count > 0)
            {
                ownerMenu?.SyncUnlockedHeroesAfterChest();
            }

            ownerMenu?.OnInventoryUpdated();
            RefreshInventoryUI();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Đã mở {actualCount}x {itemTitle}:");
            sb.AppendLine();
            if (totalGold > 0) sb.AppendLine($"• +{totalGold:N0} Vàng");
            if (totalGems > 0) sb.AppendLine($"• +{totalGems:N0} Kim Cương");
            if (totalHints > 0) sb.AppendLine($"• +{totalHints} Vé Gợi Ý Cờ Thế");
            if (totalSpins > 0) sb.AppendLine($"• +{totalSpins} Vé Quay May Mắn");
            for (int i = 0; i < unlockedTitles.Count; i++)
            {
                sb.AppendLine($"• Mở khóa Danh Hiệu mới: [{unlockedTitles[i]}]");
            }
            for (int i = 0; i < unlockedHeroes.Count; i++)
            {
                sb.AppendLine($"• CHIÊU MỘ TƯỚNG MỚI: [{unlockedHeroes[i]}] (Đã đặt vào Sảnh & Kho Tướng!)");
            }

            ShowLootPopup(actualCount > 1 ? $"MỞ {actualCount} RƯƠNG THÀNH CÔNG!" : "MỞ RƯƠNG THÀNH CÔNG!", sb.ToString().TrimEnd());
        }

        private void RollSingleItemReward(
            InventoryItemKind kind,
            PlayerSaveDataDto save,
            ref int totalGold,
            ref int totalGems,
            ref int totalHints,
            ref int totalSpins,
            List<string> unlockedTitles,
            List<string> unlockedHeroes)
        {
            switch (kind)
            {
                case InventoryItemKind.HintPack:
                    totalHints += 2;
                    return;

                case InventoryItemKind.SpinTicket:
                    totalSpins += 1;
                    return;

                case InventoryItemKind.BronzeChest:
                    totalGold += UnityEngine.Random.Range(100, 181);
                    if (UnityEngine.Random.value < 0.45f) totalGems += UnityEngine.Random.Range(3, 9);
                    if (UnityEngine.Random.value < 0.65f) totalHints += 1;
                    return;

                case InventoryItemKind.SilverChest:
                    totalGold += UnityEngine.Random.Range(200, 321);
                    totalGems += UnityEngine.Random.Range(12, 26);
                    totalHints += 1;
                    if (UnityEngine.Random.value < 0.45f) totalSpins += 1;
                    TryUnlockBonusHero(save, 0.15f, unlockedHeroes);
                    return;

                case InventoryItemKind.GoldChest:
                    totalGold += UnityEngine.Random.Range(350, 561);
                    totalGems += UnityEngine.Random.Range(30, 61);
                    totalHints += 2;
                    if (UnityEngine.Random.value < 0.80f) totalSpins += 1;
                    TryGrantRandomTitle(save, unlockedTitles);
                    TryUnlockBonusHero(save, 0.38f, unlockedHeroes);
                    return;

                case InventoryItemKind.RuneChest:
                    totalGold += UnityEngine.Random.Range(160, 261);
                    totalGems += UnityEngine.Random.Range(25, 46);
                    totalHints += 2;
                    if (!TryGrantRandomTitle(save, unlockedTitles))
                    {
                        totalGems += 35;
                    }
                    TryUnlockBonusHero(save, 0.55f, unlockedHeroes);
                    return;
            }
        }

        private static bool TryGrantRandomTitle(PlayerSaveDataDto save, List<string> outUnlocked)
        {
            if (save == null) return false;
            if (save.UnlockedTitles == null) save.UnlockedTitles = new List<string>();
            List<string> candidates = new List<string>();
            for (int i = 0; i < RuneRareTitles.Length; i++)
            {
                if (!save.UnlockedTitles.Contains(RuneRareTitles[i]))
                {
                    candidates.Add(RuneRareTitles[i]);
                }
            }
            if (candidates.Count == 0) return false;
            string picked = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            save.UnlockedTitles.Add(picked);
            save.ActiveTitle = picked;
            outUnlocked.Add(picked);
            return true;
        }

        private void TryUnlockBonusHero(PlayerSaveDataDto save, float chance, List<string> outUnlockedHeroes)
        {
            if (ownerMenu == null || save == null || UnityEngine.Random.value > chance) return;
            List<CharacterStats> missing = ownerMenu.GetMissingBaseTemplateHeroes(save);
            if (missing.Count == 0) return;

            CharacterStats picked = missing[UnityEngine.Random.Range(0, missing.Count)];
            if (picked == null) return;
            string heroId = !string.IsNullOrEmpty(picked.CharacterID) ? picked.CharacterID : picked.name;
            if (!save.UnlockedHeroIds.Contains(heroId))
            {
                save.UnlockedHeroIds.Add(heroId);
                save.ShowcaseHeroId = heroId;
                outUnlockedHeroes.Add(picked.CharacterName);
            }
        }

        private void ShowLootPopup(string title, string body)
        {
            if (lootResultPopup == null) return;
            lootResultPopup.SetActive(true);
            lootResultPopup.transform.SetAsLastSibling();
            if (lootResultTitleText != null) lootResultTitleText.text = title;
            if (lootResultBodyText != null) lootResultBodyText.text = body;
        }

        private void RefreshFreeSupplyButtonText()
        {
            if (freeSupplyBtn == null || freeSupplyBtnText == null) return;
            if (supplyCooldownRemaining > 0.1f)
            {
                freeSupplyBtn.interactable = false;
                AureliaGraphicsUpgrader.ApplyButtonTheme(freeSupplyBtn, ButtonTone.Disabled);
                freeSupplyBtnText.text = $"TIẾP TẾ SAU {Mathf.CeilToInt(supplyCooldownRemaining)}s";
            }
            else
            {
                freeSupplyBtn.interactable = true;
                AureliaGraphicsUpgrader.ApplyButtonTheme(freeSupplyBtn, ButtonTone.Positive);
                freeSupplyBtnText.text = "NHẬN RƯƠNG TIẾP TẾ MIỄN PHÍ (+1 Rương Đồng)";
            }
        }

        private static void ClearList(List<GameObject> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) Destroy(list[i]);
            }
            list.Clear();
        }

        private static Color GetRarityCardTint(InventoryItemKind kind)
        {
            return kind switch
            {
                InventoryItemKind.SilverChest => new Color(0.11f, 0.16f, 0.25f, 0.96f),
                InventoryItemKind.GoldChest => new Color(0.22f, 0.16f, 0.08f, 0.96f),
                InventoryItemKind.RuneChest => new Color(0.16f, 0.11f, 0.26f, 0.96f),
                InventoryItemKind.HintPack => new Color(0.08f, 0.17f, 0.24f, 0.96f),
                InventoryItemKind.SpinTicket => new Color(0.21f, 0.11f, 0.16f, 0.96f),
                _ => new Color(0.16f, 0.12f, 0.09f, 0.96f)
            };
        }

        private static Color GetRarityAccentColor(InventoryItemKind kind)
        {
            return kind switch
            {
                InventoryItemKind.SilverChest => new Color(0.76f, 0.90f, 1.00f, 1f),
                InventoryItemKind.GoldChest => new Color(1.00f, 0.80f, 0.24f, 1f),
                InventoryItemKind.RuneChest => new Color(0.78f, 0.56f, 1.00f, 1f),
                InventoryItemKind.HintPack => new Color(0.36f, 0.88f, 1.00f, 1f),
                InventoryItemKind.SpinTicket => new Color(1.00f, 0.58f, 0.42f, 1f),
                _ => new Color(0.88f, 0.62f, 0.34f, 1f)
            };
        }

        private Text CreateText(string name, Transform parent, int size, Color color, Vector2 aMin, Vector2 aMax, TextAnchor align, FontStyle style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Text t = go.GetComponent<Text>();
            t.font = uiFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            return t;
        }

        private Button CreateBtn(string name, Transform parent, string label, DarkFantasyFrameStyle style, Vector2 aMin, Vector2 aMax, bool withSheen = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text t = CreateText("Label", go.transform, 15, AureliaGraphicsUpgrader.ColorTextPrimary, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f), TextAnchor.MiddleCenter, FontStyle.Bold);
            AureliaGraphicsUpgrader.ApplyTypographyRange(t, 13, 16, FontStyle.Bold, false);
            t.text = label;

            Button btn = go.GetComponent<Button>();
            if (style == DarkFantasyFrameStyle.NeutralTintableFrame)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(go.GetComponent<Image>(), style, true, withSheen);
            }
            else
            {
                ButtonTone tone = style switch
                {
                    DarkFantasyFrameStyle.GoldActionButton => ButtonTone.Primary,
                    DarkFantasyFrameStyle.EmeraldButton => ButtonTone.Positive,
                    DarkFantasyFrameStyle.CrimsonButton => ButtonTone.Danger,
                    DarkFantasyFrameStyle.DisabledButton => ButtonTone.Disabled,
                    DarkFantasyFrameStyle.ObsidianPanel => ButtonTone.Disabled,
                    _ => ButtonTone.Secondary
                };
                AureliaGraphicsUpgrader.ApplyButtonTheme(btn, tone, withSheen);
            }
            return btn;
        }
    }
}
