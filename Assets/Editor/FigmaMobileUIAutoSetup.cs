using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Antigravity.UI;

namespace Antigravity.Editor
{
    public static class FigmaMobileUIAutoSetup
    {
        private const string BootScenePath = "Assets/Scenes/BootScene.unity";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenuScene.unity";
        private const string PrepScenePath = "Assets/Scenes/PrepScene.unity";
        private const string CombatScenePath = "Assets/Scenes/CombatScene.unity";

        private const int RefWidth = 1920;
        private const int RefHeight = 1080;

        // Asset Paths
        private const string AvatarKaizenPath = "Assets/Sprites/UI_Figma/Avatar_Kaizen.png";
        private const string AvatarVaruPath = "Assets/Sprites/UI_Figma/Avatar_Varu.png";
        private const string BannerThienLongPath = "Assets/Sprites/UI_Figma/Banner_ThienLong.png";
        private const string PackDiSanPath = "Assets/Sprites/UI_Figma/Pack_DiSanThienLong.png";
        private const string CardThienLongPath = "Assets/Sprites/UI_Figma/Card_ThienLong.png";
        private const string CardKiemSiPath = "Assets/Sprites/UI_Figma/Card_KiemSi.png";
        private const string CardNguyetSuPath = "Assets/Sprites/UI_Figma/Card_NguyetSu.png";
        private const string CardCoThuPath = "Assets/Sprites/UI_Figma/Card_CoThu.png";
        private const string SpellLoiKichPath = "Assets/Sprites/UI_Figma/Spell_LoiKich.png";
        private const string SpellKetGioiPath = "Assets/Sprites/UI_Figma/Spell_KetGioi.png";
        private const string SpellHoiPhucPath = "Assets/Sprites/UI_Figma/Spell_HoiPhuc.png";

        [MenuItem("Tools/Antigravity/📱 CÀI ĐẶT TOÀN BỘ GIAO DIỆN FIGMA (5 MÀN HÌNH)")]
        public static void SetupAllFigmaMobileScreens()
        {
            RegisterBuildSettings();

            Debug.Log("[FigmaSetup] ===== BẮT ĐẦU CÀI ĐẶT GIAO DIỆN FIGMA LANDSCAPE 1920x1080 =====");

            SetupMainMenuScene();
            SetupPrepScene();
            SetupCombatScene();

            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Cài đặt thành công 100%!",
                    "ĐÃ CẬP NHẬT TOÀN BỘ GIAO DIỆN FIGMA SANG MÀN HÌNH NGANG (1920x1080):\n\n" +
                    "• MainMenuScene (Sảnh, Bộ bài, Cửa hàng + Thanh điều hướng bên trái)\n" +
                    "• PrepScene (Bàn cờ Trái–Phải 2x3, Hàng chờ, Shop chiêu mộ, Nút Sẵn sàng)\n" +
                    "• CombatScene (Sân đấu Trái–Phải, Tia sét ngang, 3 Ấn chú tách lượt dùng)\n" +
                    "• Tích hợp SafeAreaFitter & giữ nguyên BootScene (1920x1080)\n\n" +
                    "Hãy bấm PLAY (▶) trong Unity để kiểm tra!",
                    "Tuyệt vời");
            }
        }

        private static void RegisterBuildSettings()
        {
            EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(PrepScenePath, true),
                new EditorBuildSettingsScene(CombatScenePath, true)
            };
            EditorBuildSettings.scenes = scenes;
        }

        // ==========================================
        // SCREEN 01, 02, 03: MAIN MENU (LOBBY / DECK / SHOP) - 1920x1080 LANDSCAPE
        // ==========================================
        [MenuItem("Tools/Antigravity/📱 Setup Screen 01, 02, 03 (Sảnh, Bộ bài, Cửa hàng)")]
        public static void SetupMainMenuScene()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            EnsureEventSystem();

            CleanOldObject("FigmaLobbyCanvas");
            CleanOldObject("HeroLobbyCanvas");
            CleanOldObject("MainMenu");
            CleanOldObject("Settings");

            GameObject canvasObj = CreateCanvas("FigmaLobbyCanvas", RefWidth, RefHeight);
            FigmaMobileLobbyUI lobbyUI = canvasObj.AddComponent<FigmaMobileLobbyUI>();

            Transform safeRoot = CreateDarkBackgroundAndSafeArea(canvasObj.transform);

            SetupLobbyHeader(safeRoot, lobbyUI);
            SetupLeftNavBar(safeRoot, lobbyUI);

            GameObject contentArea = CreateAnchoredPanel("ContentArea", safeRoot, new Vector2(0.12f, 0.00f), new Vector2(1.00f, 0.90f));

            GameObject panelSanh = SetupScreen01Sanh(contentArea.transform, lobbyUI);
            lobbyUI.PanelSanh = panelSanh;

            GameObject panelBoBai = SetupScreen02BoBai(contentArea.transform, lobbyUI);
            lobbyUI.PanelBoBai = panelBoBai;

            GameObject panelCuaHang = SetupScreen03CuaHang(contentArea.transform, lobbyUI);
            lobbyUI.PanelCuaHang = panelCuaHang;

            SetupLobbyModals(safeRoot, lobbyUI);

            // Trạng thái mặc định sạch trong Edit Mode
            if (lobbyUI.MatchmakingModal != null) lobbyUI.MatchmakingModal.SetActive(false);
            if (lobbyUI.DialogModal != null) lobbyUI.DialogModal.SetActive(false);
            if (lobbyUI.PanelBoBai != null) lobbyUI.PanelBoBai.SetActive(false);
            if (lobbyUI.PanelCuaHang != null) lobbyUI.PanelCuaHang.SetActive(false);
            if (lobbyUI.PanelSanh != null) lobbyUI.PanelSanh.SetActive(true);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[FigmaSetup] -> Đã lưu MainMenuScene (Landscape 1920x1080)!");
        }

        private static void SetupLobbyHeader(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject header = CreateAnchoredPanel("TopHeaderBar", parent, new Vector2(0f, 0.90f), new Vector2(1f, 1f), new Color(0.06f, 0.09f, 0.14f, 0.96f));

            // Profile (Left)
            GameObject profile = CreateAnchoredPanel("ProfileGroup", header.transform, new Vector2(0.02f, 0.10f), new Vector2(0.42f, 0.90f));

            Image avImg = CreateSpriteImage("Avatar", profile.transform, AvatarKaizenPath, new Vector2(0f, 0.05f), new Vector2(0.14f, 0.95f), new Color(0.2f, 0.6f, 0.9f));
            ui.PlayerAvatarImage = avImg;

            Text nameTxt = CreateText("Name", profile.transform, "Kaizen", 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(nameTxt.rectTransform, new Vector2(0.16f, 0.48f), new Vector2(0.98f, 0.98f));
            ui.PlayerNameText = nameTxt;

            Text rankTxt = CreateText("Rank", profile.transform, "Cấp 24 · Huyền Thoại IV", 15, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(rankTxt.rectTransform, new Vector2(0.16f, 0.04f), new Vector2(0.98f, 0.48f));
            rankTxt.color = new Color(0.6f, 0.7f, 0.8f);
            ui.PlayerRankText = rankTxt;

            // Currencies (Right)
            GameObject curGroup = CreateAnchoredPanel("Currencies", header.transform, new Vector2(0.66f, 0.15f), new Vector2(0.98f, 0.85f));

            GameObject goldObj = CreateBadge(curGroup.transform, "🪙 2.480", new Color(1f, 0.82f, 0.2f), new Vector2(0f, 0.06f), new Vector2(0.48f, 0.94f), 18);
            ui.GoldText = goldObj.GetComponentInChildren<Text>();

            GameObject diaObj = CreateBadge(curGroup.transform, "💎 360", new Color(0.2f, 0.85f, 1f), new Vector2(0.52f, 0.06f), new Vector2(1f, 0.94f), 18);
            ui.DiamondText = diaObj.GetComponentInChildren<Text>();
        }

        private static void SetupLeftNavBar(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject nav = CreateAnchoredPanel("BottomNavBar", parent, new Vector2(0f, 0f), new Vector2(0.12f, 0.90f), new Color(0.05f, 0.08f, 0.12f, 0.98f));

            ui.NavBtnSanh = CreateSideNavTab(nav.transform, "🏠", "Sảnh", 0, out ui.NavIconSanh, out ui.NavLabelSanh);
            ui.NavBtnBoBai = CreateSideNavTab(nav.transform, "🃏", "Bộ bài", 1, out ui.NavIconBoBai, out ui.NavLabelBoBai);
            ui.NavBtnChienDau = CreateSideNavTab(nav.transform, "⚔", "Chiến đấu", 2, out ui.NavIconChienDau, out ui.NavLabelChienDau);
            ui.NavBtnCuaHang = CreateSideNavTab(nav.transform, "🛒", "Cửa hàng", 3, out ui.NavIconCuaHang, out ui.NavLabelCuaHang);
            ui.NavBtnDoi = CreateSideNavTab(nav.transform, "🛡", "Đội", 4, out ui.NavIconDoi, out ui.NavLabelDoi);
        }

        private static Button CreateSideNavTab(Transform parent, string icon, string label, int index, out Text outIcon, out Text outLabel)
        {
            float step = 0.19f;
            float yMax = 0.97f - index * step;
            float yMin = yMax - 0.17f;

            GameObject tab = CreateAnchoredPanel($"NavTab_{index}", parent, new Vector2(0.08f, yMin), new Vector2(0.92f, yMax), new Color(0.08f, 0.12f, 0.18f, 0.7f));
            Button btn = tab.AddComponent<Button>();

            Text ic = CreateText("Icon", tab.transform, icon, 26, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(ic.rectTransform, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.92f));
            outIcon = ic;

            Text lb = CreateText("Label", tab.transform, label, 15, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetAnchors(lb.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.42f));
            outLabel = lb;

            return btn;
        }

        private static GameObject SetupScreen01Sanh(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject screen = CreateAnchoredPanel("Screen01_Sanh", parent, Vector2.zero, Vector2.one);

            // Cột Trái: DragonBanner
            GameObject banner = CreateAnchoredPanel("DragonBanner", screen.transform, new Vector2(0.02f, 0.04f), new Vector2(0.54f, 0.96f), new Color(0.08f, 0.12f, 0.22f, 0.95f));

            CreateSpriteImage("BannerArt", banner.transform, BannerThienLongPath, new Vector2(0.03f, 0.34f), new Vector2(0.97f, 0.94f), new Color(0.10f, 0.15f, 0.28f));

            Text seasonTag = CreateText("SeasonTag", banner.transform, "MÙA 04 / LONG TỘC", 15, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(seasonTag.rectTransform, new Vector2(0.04f, 0.88f), new Vector2(0.60f, 0.96f));
            seasonTag.color = new Color(0.2f, 0.9f, 1f);

            Text titleTxt = CreateText("Title", banner.transform, "CHIẾN GIỚI\nThức tỉnh Thiên Long", 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(titleTxt.rectTransform, new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.33f));

            Text descTxt = CreateText("Desc", banner.transform, "Triệu hồi linh thú, Làm chủ trận đấu", 15, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(descTxt.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.56f, 0.17f));
            descTxt.color = new Color(0.7f, 0.8f, 0.9f);

            Button summonBtn = CreateStyledButton("SummonBtn", banner.transform, "TỰ HIỆN · 10 NHỊP  >", new Color(0.1f, 0.7f, 0.8f, 0.95f), new Vector2(0.58f, 0.05f), new Vector2(0.96f, 0.17f), 16);
            ui.SummonBannerButton = summonBtn;

            // Cột Phải Trên: RankedCard
            GameObject rankCard = CreateAnchoredPanel("RankedCard", screen.transform, new Vector2(0.56f, 0.50f), new Vector2(0.98f, 0.96f), new Color(0.08f, 0.11f, 0.18f, 0.95f));

            Text rcTitle = CreateText("RankTitle", rankCard.transform, "Đấu xếp hạng", 18, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(rcTitle.rectTransform, new Vector2(0.05f, 0.76f), new Vector2(0.50f, 0.94f));
            rcTitle.color = new Color(0.6f, 0.7f, 0.8f);

            Text tierTxt = CreateText("Tier", rankCard.transform, "BẠCH KIM III", 20, FontStyle.Bold, TextAnchor.MiddleRight);
            SetAnchors(tierTxt.rectTransform, new Vector2(0.50f, 0.76f), new Vector2(0.95f, 0.94f));
            tierTxt.color = new Color(0.96f, 0.72f, 0.2f);

            Button findMatchBtn = CreateStyledButton("FindMatchBtn", rankCard.transform, "⚔ TÌM TRẬN", new Color(0.95f, 0.68f, 0.18f, 1f), new Vector2(0.05f, 0.25f), new Vector2(0.95f, 0.70f), 26);
            findMatchBtn.GetComponentInChildren<Text>().color = new Color(0.1f, 0.08f, 0.02f);
            ui.FindMatchButton = findMatchBtn;

            Text hintTxt = CreateText("Hint", rankCard.transform, "Chiến thuật mùa hè: Huyền Thoại mùa hạ", 14, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetAnchors(hintTxt.rectTransform, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.22f));
            hintTxt.color = new Color(0.5f, 0.6f, 0.7f);

            // Cột Phải Dưới: DailyQuests
            GameObject questSec = CreateAnchoredPanel("DailyQuests", screen.transform, new Vector2(0.56f, 0.04f), new Vector2(0.98f, 0.46f), new Color(0.07f, 0.10f, 0.16f, 0.95f));

            Text qsTitle = CreateText("Title", questSec.transform, "Hành trình hôm nay", 20, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(qsTitle.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.60f, 0.96f));

            Text viewAll = CreateText("ViewAll", questSec.transform, "Xem tất cả >", 15, FontStyle.Normal, TextAnchor.MiddleRight);
            SetAnchors(viewAll.rectTransform, new Vector2(0.60f, 0.78f), new Vector2(0.95f, 0.96f));
            viewAll.color = new Color(0.4f, 0.7f, 0.9f);

            GameObject q1 = CreateQuestRow(questSec.transform, "🎁", "Quà đăng nhập", "Ngày 3 - 100 Vàng đang chờ bạn", "Nhận quà", new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.74f));
            ui.ClaimDailyRewardButton = q1.GetComponentInChildren<Button>();
            ui.ClaimDailyButtonText = ui.ClaimDailyRewardButton.GetComponentInChildren<Text>();

            GameObject q2 = CreateQuestRow(questSec.transform, "⚔", "Bậc thầy triệu hồi", "Thắng 7/10 trận trong ngày", "7/10", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.38f));
            ui.QuestDetailButton = q2.GetComponentInChildren<Button>();
            ui.QuestProgressText = ui.QuestDetailButton.GetComponentInChildren<Text>();

            return screen;
        }

        private static GameObject SetupScreen02BoBai(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject screen = CreateAnchoredPanel("Screen02_BoBai", parent, Vector2.zero, Vector2.one);

            // Cột Trái: Tiêu đề + Bộ bài kích hoạt + Bộ lọc
            Text sub = CreateText("Sub", screen.transform, "BỘ SƯU TẬP CỦA BẠN", 14, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(sub.rectTransform, new Vector2(0.02f, 0.90f), new Vector2(0.36f, 0.96f));
            sub.color = new Color(0.5f, 0.6f, 0.7f);

            Text title = CreateText("Title", screen.transform, "Bộ bài", 28, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(title.rectTransform, new Vector2(0.02f, 0.81f), new Vector2(0.36f, 0.90f));

            GameObject deckCard = CreateAnchoredPanel("ActiveDeckCard", screen.transform, new Vector2(0.02f, 0.44f), new Vector2(0.36f, 0.79f), new Color(0.08f, 0.12f, 0.19f, 0.95f));

            Text dName = CreateText("DeckName", deckCard.transform, "Thiên Long thức tỉnh", 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(dName.rectTransform, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.92f));

            Text dSyn = CreateText("DeckSynergy", deckCard.transform, "3 Long tộc · 2 Pháp sư", 16, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(dSyn.rectTransform, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.66f));
            dSyn.color = new Color(0.3f, 0.85f, 1f);

            Text dCount = CreateText("DeckCount", deckCard.transform, "🃏 20 / 20 lá", 15, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(dCount.rectTransform, new Vector2(0.06f, 0.24f), new Vector2(0.52f, 0.44f));
            dCount.color = new Color(0.6f, 0.7f, 0.8f);

            Button editBtn = CreateStyledButton("EditBtn", deckCard.transform, "Chỉnh sửa", new Color(0.12f, 0.22f, 0.34f), new Vector2(0.54f, 0.14f), new Vector2(0.94f, 0.40f), 16);
            ui.EditDeckButton = editBtn;

            GameObject filters = CreateAnchoredPanel("FilterTabs", screen.transform, new Vector2(0.02f, 0.04f), new Vector2(0.36f, 0.40f), new Color(0.07f, 0.10f, 0.16f, 0.85f));
            Text fLabel = CreateText("FilterLabel", filters.transform, "Lọc theo hệ", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(fLabel.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.96f));
            fLabel.color = new Color(0.7f, 0.8f, 0.9f);

            ui.FilterAllButton = CreateStyledButton("All", filters.transform, "Tất cả", new Color(0.15f, 0.25f, 0.4f), new Vector2(0.05f, 0.42f), new Vector2(0.48f, 0.74f), 16);
            ui.FilterLongTocButton = CreateStyledButton("LongToc", filters.transform, "Long tộc", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.52f, 0.42f), new Vector2(0.95f, 0.74f), 16);
            ui.FilterPhapSuButton = CreateStyledButton("PhapSu", filters.transform, "Pháp sư", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.05f, 0.06f), new Vector2(0.48f, 0.38f), 16);
            ui.FilterHoVeButton = CreateStyledButton("HoVe", filters.transform, "Hộ vệ", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.52f, 0.06f), new Vector2(0.95f, 0.38f), 16);

            // Cột Phải: Bộ sưu tập 4 thẻ 2x2
            Text ltTitle = CreateText("LinhThuTitle", screen.transform, "Linh thú", 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(ltTitle.rectTransform, new Vector2(0.38f, 0.88f), new Vector2(0.68f, 0.96f));

            Text ltCount = CreateText("LinhThuCount", screen.transform, "41 / 120 linh thú", 16, FontStyle.Normal, TextAnchor.MiddleRight);
            SetAnchors(ltCount.rectTransform, new Vector2(0.68f, 0.88f), new Vector2(0.98f, 0.96f));
            ltCount.color = new Color(0.6f, 0.7f, 0.8f);

            GameObject grid = CreateAnchoredPanel("CardsGrid", screen.transform, new Vector2(0.38f, 0.04f), new Vector2(0.98f, 0.86f));
            ui.CardItems = new GameObject[4];
            ui.CardItems[0] = CreateCollectionCard(grid.transform, "Thiên Long", "180", "1.080", CardThienLongPath, new Color(0.18f, 0.65f, 0.95f), new Vector2(0f, 0.52f), new Vector2(0.485f, 1f));
            ui.CardItems[1] = CreateCollectionCard(grid.transform, "Kiếm sĩ tinh tú", "160", "720", CardKiemSiPath, new Color(0.95f, 0.75f, 0.2f), new Vector2(0.515f, 0.52f), new Vector2(1f, 1f));
            ui.CardItems[2] = CreateCollectionCard(grid.transform, "Nguyệt pháp sư", "140", "640", CardNguyetSuPath, new Color(0.75f, 0.4f, 0.95f), new Vector2(0f, 0f), new Vector2(0.485f, 0.48f));
            ui.CardItems[3] = CreateCollectionCard(grid.transform, "Hộ vệ cổ thụ", "80", "1.450", CardCoThuPath, new Color(0.2f, 0.8f, 0.5f), new Vector2(0.515f, 0f), new Vector2(1f, 0.48f));

            return screen;
        }

        private static GameObject SetupScreen03CuaHang(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject screen = CreateAnchoredPanel("Screen03_CuaHang", parent, Vector2.zero, Vector2.one);

            // Cột Trái: Tiêu đề + Gói đặc biệt
            Text sub = CreateText("Sub", screen.transform, "CHỢ TRIỆU HỒI", 14, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(sub.rectTransform, new Vector2(0.02f, 0.90f), new Vector2(0.42f, 0.96f));
            sub.color = new Color(0.5f, 0.6f, 0.7f);

            Text title = CreateText("Title", screen.transform, "Cửa hàng", 28, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(title.rectTransform, new Vector2(0.02f, 0.81f), new Vector2(0.42f, 0.90f));

            GameObject pack = CreateAnchoredPanel("FeaturedPack", screen.transform, new Vector2(0.02f, 0.04f), new Vector2(0.42f, 0.79f), new Color(0.08f, 0.12f, 0.22f, 0.95f));
            CreateSpriteImage("PackArt", pack.transform, PackDiSanPath, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.95f), new Color(0.10f, 0.16f, 0.28f));

            Text pTitle = CreateText("PackTitle", pack.transform, "Di sản Thiên Long", 24, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(pTitle.rectTransform, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.35f));

            Text pDesc = CreateText("PackDesc", pack.transform, "5 thẻ mỗi gói · Cam kết ít nhất 1 SR\nARCANA LONG TỘC", 14, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(pDesc.rectTransform, new Vector2(0.06f, 0.04f), new Vector2(0.54f, 0.21f));
            pDesc.color = new Color(0.7f, 0.8f, 0.9f);

            Button openPackBtn = CreateStyledButton("OpenPackBtn", pack.transform, "💎 120 / Mở gói", new Color(0.95f, 0.68f, 0.18f), new Vector2(0.56f, 0.05f), new Vector2(0.94f, 0.19f), 16);
            openPackBtn.GetComponentInChildren<Text>().color = new Color(0.1f, 0.08f, 0.02f);
            ui.BuySpecialPackButton = openPackBtn;

            // Cột Phải: Categories + Trang bị + Tiếp tế
            GameObject catObj = CreateAnchoredPanel("Categories", screen.transform, new Vector2(0.44f, 0.87f), new Vector2(0.98f, 0.96f));
            CreateStyledButton("NoiBat", catObj.transform, "Nổi bật", new Color(0.18f, 0.30f, 0.48f), new Vector2(0f, 0f), new Vector2(0.235f, 1f), 16);
            CreateStyledButton("GoiThe", catObj.transform, "Gói thẻ", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.255f, 0f), new Vector2(0.49f, 1f), 16);
            CreateStyledButton("TrangBi", catObj.transform, "Trang bị", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.51f, 0f), new Vector2(0.745f, 1f), 16);
            CreateStyledButton("DacQuyen", catObj.transform, "Đặc quyền", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.765f, 0f), new Vector2(1f, 1f), 16);

            GameObject eqSec = CreateAnchoredPanel("EquipmentSection", screen.transform, new Vector2(0.44f, 0.27f), new Vector2(0.98f, 0.84f));
            Text eqTitle = CreateText("Title", eqSec.transform, "Trang bị chiến thuật", 20, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(eqTitle.rectTransform, new Vector2(0f, 0.86f), new Vector2(0.95f, 1f));

            Text eqDesc = CreateText("Desc", eqSec.transform, "Trang bị kích hoạt - Chỉ dùng trong trận", 14, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(eqDesc.rectTransform, new Vector2(0f, 0.76f), new Vector2(0.95f, 0.86f));
            eqDesc.color = new Color(0.6f, 0.7f, 0.8f);

            GameObject it1 = CreateEquipmentCard(eqSec.transform, "🗡", "Kiếm vô cực", "+20 Công · +15% chí mạng", "🪙 450", new Vector2(0f, 0f), new Vector2(0.485f, 0.73f));
            ui.BuySwordButton = it1.GetComponentInChildren<Button>();

            GameObject it2 = CreateEquipmentCard(eqSec.transform, "🛡", "Giáp cổ ngữ", "+200 HP · +10 Giáp", "🪙 350", new Vector2(0.515f, 0f), new Vector2(1f, 0.73f));
            ui.BuyArmorButton = it2.GetComponentInChildren<Button>();

            GameObject supply = CreateAnchoredPanel("DailySupply", screen.transform, new Vector2(0.44f, 0.04f), new Vector2(0.98f, 0.24f), new Color(0.08f, 0.12f, 0.18f, 0.95f));
            Text supTitle = CreateText("Title", supply.transform, "Gói tiếp tế mỗi ngày", 19, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(supTitle.rectTransform, new Vector2(0.04f, 0.50f), new Vector2(0.68f, 0.92f));

            Text supSub = CreateText("Sub", supply.transform, "1 thẻ ngẫu nhiên · Làm mới sau 04:12", 14, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(supSub.rectTransform, new Vector2(0.04f, 0.10f), new Vector2(0.68f, 0.50f));
            supSub.color = new Color(0.6f, 0.7f, 0.8f);

            Button freeBtn = CreateStyledButton("FreeBtn", supply.transform, "Miễn phí", new Color(0.12f, 0.7f, 0.6f), new Vector2(0.72f, 0.20f), new Vector2(0.96f, 0.80f), 16);
            ui.ClaimDailySupplyButton = freeBtn;
            ui.DailySupplyButtonText = freeBtn.GetComponentInChildren<Text>();

            return screen;
        }

        private static void SetupLobbyModals(Transform parent, FigmaMobileLobbyUI ui)
        {
            // Matchmaking Modal (thu gọn vào giữa màn hình ngang)
            GameObject mm = CreateAnchoredPanel("MatchmakingModal", parent, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.80f));
            GameObject mmCard = CreateAnchoredPanel("Card", mm.transform, new Vector2(0.28f, 0.25f), new Vector2(0.72f, 0.75f), new Color(0.08f, 0.12f, 0.20f, 0.98f));

            Text mmTxt = CreateText("StatusText", mmCard.transform, "Đang tìm trận...", 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(mmTxt.rectTransform);
            ui.MatchmakingModal = mm;
            ui.MatchmakingStatusText = mmTxt;

            // Dialog Modal
            GameObject dg = CreateAnchoredPanel("DialogModal", parent, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.80f));
            GameObject dgCard = CreateAnchoredPanel("Card", dg.transform, new Vector2(0.28f, 0.20f), new Vector2(0.72f, 0.80f), new Color(0.08f, 0.12f, 0.20f, 0.98f));

            Text title = CreateText("Title", dgCard.transform, "Thông báo", 24, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(title.rectTransform, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.94f));
            ui.DialogTitleText = title;

            Text content = CreateText("Content", dgCard.transform, "Nội dung...", 18, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetAnchors(content.rectTransform, new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.70f));
            ui.DialogContentText = content;

            Button close = CreateStyledButton("CloseBtn", dgCard.transform, "Đóng", new Color(0.2f, 0.5f, 0.8f), new Vector2(0.30f, 0.08f), new Vector2(0.70f, 0.24f), 18);
            ui.DialogCloseButton = close;
            ui.DialogModal = dg;
        }

        // ==========================================
        // SCREEN 04: CHUẨN BỊ ĐỘI HÌNH (PREP SCENE) - 1920x1080 LANDSCAPE
        // ==========================================
        [MenuItem("Tools/Antigravity/📱 Setup Screen 04 (Chuẩn bị đội hình)")]
        public static void SetupPrepScene()
        {
            var scene = EditorSceneManager.OpenScene(PrepScenePath, OpenSceneMode.Single);
            EnsureEventSystem();

            CleanOldObject("FigmaPrepCanvas");
            CleanOldObject("TeamSetupCanvas");
            CleanOldObject("LevelPreps");
            CleanOldObject("Levels");

            GameObject canvasObj = CreateCanvas("FigmaPrepCanvas", RefWidth, RefHeight);
            FigmaMobilePrepUI prepUI = canvasObj.AddComponent<FigmaMobilePrepUI>();

            Transform safeRoot = CreateDarkBackgroundAndSafeArea(canvasObj.transform);

            // 1. Top Match Bar (y: 0.90..1.00)
            SetupPrepTopBar(safeRoot, prepUI);

            // 2. Synergy Bar (y: 0.84..0.90)
            GameObject synBar = CreateAnchoredPanel("SynergyBar", safeRoot, new Vector2(0.02f, 0.84f), new Vector2(0.98f, 0.90f), new Color(0.05f, 0.08f, 0.13f, 0.90f));
            Text prompt = CreateText("Prompt", synBar.transform, "⚙ Sắp xếp đội hình", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(prompt.rectTransform, new Vector2(0.01f, 0.05f), new Vector2(0.28f, 0.95f));

            GameObject synDragon = CreateBadge(synBar.transform, "🐉 Long tộc: 3", new Color(0.96f, 0.72f, 0.2f), new Vector2(0.30f, 0.12f), new Vector2(0.49f, 0.88f), 15);
            prepUI.SynergyDragonText = synDragon.GetComponentInChildren<Text>();

            GameObject synMage = CreateBadge(synBar.transform, "✨ Pháp sư: 2", new Color(0.75f, 0.45f, 0.95f), new Vector2(0.51f, 0.12f), new Vector2(0.70f, 0.88f), 15);
            prepUI.SynergyMageText = synMage.GetComponentInChildren<Text>();

            Text cap = CreateText("Cap", synBar.transform, "4 / 4", 18, FontStyle.Bold, TextAnchor.MiddleRight);
            SetAnchors(cap.rectTransform, new Vector2(0.80f, 0.05f), new Vector2(0.99f, 0.95f));
            prepUI.CapacityText = cap;

            // 3. Battlefield Formation Area (y: 0.30..0.83) — Trái (AlliedGrid 2x3) vs Phải (OpponentGrid 2x3)
            GameObject board = CreateAnchoredPanel("BattlefieldGrid", safeRoot, new Vector2(0.02f, 0.30f), new Vector2(0.98f, 0.83f), new Color(0.06f, 0.09f, 0.14f, 0.95f));

            Text alliedHeader = CreateText("AlliedHeader", board.transform, "ĐỘI HÌNH PHE TA", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(alliedHeader.rectTransform, new Vector2(0.02f, 0.89f), new Vector2(0.26f, 0.98f));
            alliedHeader.color = new Color(0.3f, 0.85f, 1f);

            Text hint = CreateText("Hint", board.transform, "Chạm 2 ô quân ta để đổi vị trí", 16, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetAnchors(hint.rectTransform, new Vector2(0.27f, 0.89f), new Vector2(0.73f, 0.98f));
            hint.color = new Color(0.75f, 0.82f, 0.9f);

            Text oppHeader = CreateText("OpponentHeader", board.transform, "ĐỘI HÌNH ĐỐI THỦ", 16, FontStyle.Bold, TextAnchor.MiddleRight);
            SetAnchors(oppHeader.rectTransform, new Vector2(0.74f, 0.89f), new Vector2(0.98f, 0.98f));
            oppHeader.color = new Color(1f, 0.55f, 0.55f);

            Text vsTxt = CreateText("VS", board.transform, "VS", 26, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(vsTxt.rectTransform, new Vector2(0.46f, 0.38f), new Vector2(0.54f, 0.54f));
            vsTxt.color = new Color(0.96f, 0.72f, 0.2f);

            // Allied Grid (Left: Frontline bên phải gần giữa sân, Backline bên trái ngoài cùng)
            prepUI.AlliedGridSlots = new Button[6];
            prepUI.SlotUnitNameTexts = new Text[6];
            SetupHorizontalGridHalf(board.transform, "AlliedGrid", new Vector2(0.02f, 0.04f), new Vector2(0.46f, 0.88f), false, prepUI.AlliedGridSlots, prepUI.SlotUnitNameTexts);

            // Opponent Grid (Right: Frontline bên trái gần giữa sân, Backline bên phải ngoài cùng)
            SetupHorizontalGridHalf(board.transform, "OpponentGrid", new Vector2(0.54f, 0.04f), new Vector2(0.98f, 0.88f), true, null, null);

            // 4. Bottom Area (y: 0.01..0.29): Trái BenchSection | Giữa HeroShop | Phải BottomDock
            // 4a. BenchSection (Left)
            GameObject bench = CreateAnchoredPanel("BenchSection", safeRoot, new Vector2(0.02f, 0.02f), new Vector2(0.27f, 0.28f), new Color(0.07f, 0.10f, 0.16f, 0.95f));
            Text bnTitle = CreateText("BenchTitle", bench.transform, "Hàng chờ: 3/5", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(bnTitle.rectTransform, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.96f));
            prepUI.BenchCounterText = bnTitle;

            prepUI.BenchSlots = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                float x1 = 0.03f + i * 0.19f;
                float x2 = x1 + 0.175f;
                Button slot = CreateStyledButton($"BenchSlot_{i}", bench.transform, i < 3 ? "Tướng" : "+", new Color(0.10f, 0.15f, 0.22f), new Vector2(x1, 0.10f), new Vector2(x2, 0.68f), 14);
                prepUI.BenchSlots[i] = slot;
            }

            // 4b. HeroShop (Center)
            GameObject shop = CreateAnchoredPanel("HeroShop", safeRoot, new Vector2(0.28f, 0.02f), new Vector2(0.79f, 0.28f), new Color(0.07f, 0.10f, 0.16f, 0.95f));
            Text xpTxt = CreateText("XpText", shop.transform, "Cấp 6 · 12/32 XP", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(xpTxt.rectTransform, new Vector2(0.02f, 0.74f), new Vector2(0.38f, 0.96f));
            prepUI.LevelXpText = xpTxt;

            prepUI.BuyXpButton = CreateStyledButton("BuyXpBtn", shop.transform, "Mua XP (4)", new Color(0.18f, 0.35f, 0.55f), new Vector2(0.40f, 0.74f), new Vector2(0.68f, 0.96f), 15);
            prepUI.RerollShopButton = CreateStyledButton("RerollBtn", shop.transform, "Làm mới (2)", new Color(0.2f, 0.4f, 0.3f), new Vector2(0.70f, 0.74f), new Vector2(0.98f, 0.96f), 15);

            prepUI.ShopCardObjects = new GameObject[4];
            prepUI.ShopBuyButtons = new Button[4];
            prepUI.ShopUnitNameTexts = new Text[4];
            prepUI.ShopUnitCostTexts = new Text[4];

            string[] defaultNames = new string[] { "Thiên Long", "Kiếm sĩ", "Nguyệt sư", "Cổ thụ" };
            string[] defaultCosts = new string[] { "3 Vàng", "2 Vàng", "3 Vàng", "1 Vàng" };
            string[] defaultSprites = new string[] { CardThienLongPath, CardKiemSiPath, CardNguyetSuPath, CardCoThuPath };

            for (int i = 0; i < 4; i++)
            {
                float x1 = 0.015f + i * 0.245f;
                float x2 = x1 + 0.23f;
                GameObject cObj = CreateShopCard(shop.transform, defaultNames[i], defaultCosts[i], defaultSprites[i], new Vector2(x1, 0.05f), new Vector2(x2, 0.70f), out Button buyBtn, out Text nameText, out Text costText);
                prepUI.ShopCardObjects[i] = cObj;
                prepUI.ShopBuyButtons[i] = buyBtn;
                prepUI.ShopUnitNameTexts[i] = nameText;
                prepUI.ShopUnitCostTexts[i] = costText;
            }

            // 4c. BottomDock (Right)
            GameObject dock = CreateAnchoredPanel("BottomDock", safeRoot, new Vector2(0.80f, 0.02f), new Vector2(0.98f, 0.28f), new Color(0.05f, 0.07f, 0.12f, 0.98f));

            Text goldTxt = CreateText("Gold", dock.transform, "🪙 18", 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(goldTxt.rectTransform, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.95f));
            goldTxt.color = new Color(0.96f, 0.72f, 0.2f);
            prepUI.GoldText = goldTxt;

            Text intTxt = CreateText("Interest", dock.transform, "Dự đoán +5 vàng", 14, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetAnchors(intTxt.rectTransform, new Vector2(0.06f, 0.48f), new Vector2(0.94f, 0.68f));
            intTxt.color = new Color(0.6f, 0.7f, 0.8f);
            prepUI.InterestText = intTxt;

            Button rdyBtn = CreateStyledButton("ReadyBtn", dock.transform, "SẴN SÀNG", new Color(0.95f, 0.68f, 0.18f), new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.44f), 22);
            rdyBtn.GetComponentInChildren<Text>().color = new Color(0.1f, 0.08f, 0.02f);
            prepUI.ReadyButton = rdyBtn;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[FigmaSetup] -> Đã lưu PrepScene (Landscape 1920x1080)!");
        }

        // ==========================================
        // SCREEN 05: GIAO CHIẾN (COMBAT SCENE) - 1920x1080 LANDSCAPE
        // ==========================================
        [MenuItem("Tools/Antigravity/📱 Setup Screen 05 (Giao chiến)")]
        public static void SetupCombatScene()
        {
            var scene = EditorSceneManager.OpenScene(CombatScenePath, OpenSceneMode.Single);
            EnsureEventSystem();

            CleanOldObject("FigmaCombatCanvas");
            CleanOldObject("CombatHUDCanvas");
            CleanOldObject("CombatBackgroundButtons");
            CleanOldObject("Level1");

            GameObject canvasObj = CreateCanvas("FigmaCombatCanvas", RefWidth, RefHeight);
            FigmaMobileCombatUI combatUI = canvasObj.AddComponent<FigmaMobileCombatUI>();

            Transform safeRoot = CreateDarkBackgroundAndSafeArea(canvasObj.transform);

            // 1. Top Match Bar (y: 0.90..1.00)
            SetupCombatTopBar(safeRoot, combatUI);

            // 2. Top Info Strip (y: 0.81..0.89): SynergyBar (trái) | SkillBanner (giữa) | Ticker (phải)
            GameObject synBar = CreateAnchoredPanel("SynergyBar", safeRoot, new Vector2(0.02f, 0.81f), new Vector2(0.38f, 0.89f), new Color(0.06f, 0.09f, 0.14f, 0.90f));
            Text autoTxt = CreateText("AutoTxt", synBar.transform, "✨ Tự động chiến đấu", 15, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(autoTxt.rectTransform, new Vector2(0.02f, 0.52f), new Vector2(0.65f, 0.95f));

            Text cap = CreateText("Cap", synBar.transform, "4 / 4", 15, FontStyle.Bold, TextAnchor.MiddleRight);
            SetAnchors(cap.rectTransform, new Vector2(0.70f, 0.52f), new Vector2(0.97f, 0.95f));
            combatUI.CapacityText = cap;

            GameObject cDragon = CreateBadge(synBar.transform, "🐉 Long tộc: 3", new Color(0.96f, 0.72f, 0.2f), new Vector2(0.02f, 0.06f), new Vector2(0.49f, 0.48f), 14);
            combatUI.SynergyDragonText = cDragon.GetComponentInChildren<Text>();

            GameObject cMage = CreateBadge(synBar.transform, "✨ Pháp sư: 2", new Color(0.75f, 0.45f, 0.95f), new Vector2(0.51f, 0.06f), new Vector2(0.98f, 0.48f), 14);
            combatUI.SynergyMageText = cMage.GetComponentInChildren<Text>();

            GameObject skillBanner = CreateAnchoredPanel("SkillBanner", safeRoot, new Vector2(0.39f, 0.81f), new Vector2(0.81f, 0.89f), new Color(0.10f, 0.16f, 0.28f, 0.95f));
            Text skTitle = CreateText("Title", skillBanner.transform, "⚡ Thiên Long tung Lôi kích", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(skTitle.rectTransform, new Vector2(0.03f, 0.48f), new Vector2(0.97f, 0.95f));
            skTitle.color = new Color(0.2f, 0.9f, 1f);

            Text skDesc = CreateText("Desc", skillBanner.transform, "Gây 348 sát thương lên hàng sau!", 14, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(skDesc.rectTransform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.48f));
            skDesc.color = new Color(0.85f, 0.92f, 1f);

            combatUI.SkillBannerObject = skillBanner;
            combatUI.SkillBannerTitleText = skTitle;
            combatUI.SkillBannerDescText = skDesc;

            Text ticker = CreateText("Ticker", safeRoot, "TỰ ĐỘNG TIẾN CÔNG (+1)", 14, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(ticker.rectTransform, new Vector2(0.82f, 0.81f), new Vector2(0.98f, 0.89f));
            ticker.color = new Color(0.3f, 0.85f, 1f);

            // 3. Battle Arena (y: 0.17..0.80) — Trái (Phe Ta) vs Phải (Phe Địch)
            GameObject arena = CreateAnchoredPanel("BattleArena", safeRoot, new Vector2(0.02f, 0.17f), new Vector2(0.98f, 0.80f), new Color(0.06f, 0.08f, 0.13f, 0.95f));

            SetupCombatArenaUnits(arena.transform, combatUI);

            // Tia sét ngang mảnh nối phe Trái -> phe Phải
            GameObject lineObj = CreateAnchoredPanel("LightningLine", arena.transform, new Vector2(0.32f, 0.48f), new Vector2(0.68f, 0.52f), new Color(0f, 0.95f, 1f, 0.85f));
            lineObj.GetComponent<Image>().raycastTarget = false;
            combatUI.LightningLineRect = lineObj.GetComponent<RectTransform>();

            Text dmgTxt = CreateText("FloatingDmg", arena.transform, "-248", 30, FontStyle.Bold, TextAnchor.MiddleCenter);
            dmgTxt.raycastTarget = false;
            SetAnchors(dmgTxt.rectTransform, new Vector2(0.52f, 0.54f), new Vector2(0.72f, 0.68f));
            dmgTxt.color = new Color(1f, 0.85f, 0.2f);
            combatUI.FloatingDamageText = dmgTxt;

            // 4. Tactical Spells Dock (y: 0.02..0.15, x: 0.28..0.72)
            GameObject spellsDock = CreateAnchoredPanel("TacticalSpellsDock", safeRoot, new Vector2(0.28f, 0.02f), new Vector2(0.72f, 0.15f), new Color(0.06f, 0.09f, 0.14f, 0.98f));

            Text spTitle = CreateText("SpTitle", spellsDock.transform, "Ấn chú chiến thuật", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(spTitle.rectTransform, new Vector2(0.03f, 0.72f), new Vector2(0.58f, 0.96f));

            Text spAvail = CreateText("SpAvail", spellsDock.transform, "3/3 khả dụng", 15, FontStyle.Normal, TextAnchor.MiddleRight);
            SetAnchors(spAvail.rectTransform, new Vector2(0.58f, 0.72f), new Vector2(0.97f, 0.96f));
            spAvail.color = new Color(0.3f, 0.85f, 1f);
            combatUI.AvailableSpellsText = spAvail;

            combatUI.SpellLightningButton = CreateSpellButton(spellsDock.transform, "Lôi kích", SpellLoiKichPath, new Vector2(0.03f, 0.08f), new Vector2(0.33f, 0.70f), out combatUI.SpellLightningUsesText);
            combatUI.SpellBarrierButton = CreateSpellButton(spellsDock.transform, "Kết giới", SpellKetGioiPath, new Vector2(0.35f, 0.08f), new Vector2(0.65f, 0.70f), out combatUI.SpellBarrierUsesText);
            combatUI.SpellHealButton = CreateSpellButton(spellsDock.transform, "Hồi phục", SpellHoiPhucPath, new Vector2(0.67f, 0.08f), new Vector2(0.97f, 0.70f), out combatUI.SpellHealUsesText);

            // 5. Results Modal (thu gọn giữa màn hình)
            SetupCombatResultModal(safeRoot, combatUI);

            // Trạng thái mặc định sạch trong Edit Mode
            if (combatUI.ResultModal != null) combatUI.ResultModal.SetActive(false);
            if (combatUI.LightningLineRect != null) combatUI.LightningLineRect.gameObject.SetActive(false);
            if (combatUI.FloatingDamageText != null) combatUI.FloatingDamageText.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[FigmaSetup] -> Đã lưu CombatScene (Landscape 1920x1080)!");
        }

        private static void SetupCombatTopBar(Transform parent, FigmaMobileCombatUI ui)
        {
            SetupMatchTopBarBase(parent, "VÒNG 3-2 · GIAO CHIẾN", "00:12", out ui.PlayerHpText, out ui.RoundText, out ui.TimerText, out ui.OpponentHpText);
        }

        private static void SetupPrepTopBar(Transform parent, FigmaMobilePrepUI ui)
        {
            SetupMatchTopBarBase(parent, "VÒNG 3-2 · CHUẨN BỊ", "00:18", out ui.PlayerHpText, out ui.RoundText, out ui.TimerText, out ui.OpponentHpText);
        }

        private static void SetupMatchTopBarBase(Transform parent, string roundLabel, string defaultTimer, out Text playerHp, out Text roundText, out Text timerText, out Text opponentHp)
        {
            GameObject header = CreateAnchoredPanel("TopMatchBar", parent, new Vector2(0f, 0.90f), new Vector2(1f, 1f), new Color(0.06f, 0.09f, 0.14f, 0.96f));

            // Player (Left)
            CreateSpriteImage("PlayerAvatar", header.transform, AvatarKaizenPath, new Vector2(0.02f, 0.14f), new Vector2(0.07f, 0.86f), new Color(0.2f, 0.6f, 0.9f));

            Text pName = CreateText("Kaizen", header.transform, "Kaizen", 19, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(pName.rectTransform, new Vector2(0.08f, 0.50f), new Vector2(0.24f, 0.90f));

            playerHp = CreateText("PlayerHp", header.transform, "💚 92", 17, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(playerHp.rectTransform, new Vector2(0.08f, 0.10f), new Vector2(0.24f, 0.50f));
            playerHp.color = new Color(0.2f, 0.85f, 0.4f);

            // Center Match Status
            roundText = CreateText("Round", header.transform, roundLabel, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(roundText.rectTransform, new Vector2(0.36f, 0.50f), new Vector2(0.64f, 0.92f));
            roundText.color = new Color(0.96f, 0.72f, 0.2f);

            timerText = CreateText("Timer", header.transform, defaultTimer, 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(timerText.rectTransform, new Vector2(0.36f, 0.08f), new Vector2(0.64f, 0.50f));

            // Opponent (Right)
            CreateSpriteImage("OpponentAvatar", header.transform, AvatarVaruPath, new Vector2(0.93f, 0.14f), new Vector2(0.98f, 0.86f), new Color(0.9f, 0.3f, 0.3f));

            Text oName = CreateText("Varu", header.transform, "Varu", 19, FontStyle.Bold, TextAnchor.MiddleRight);
            SetAnchors(oName.rectTransform, new Vector2(0.76f, 0.50f), new Vector2(0.92f, 0.90f));

            opponentHp = CreateText("OpponentHp", header.transform, "💚 76", 17, FontStyle.Bold, TextAnchor.MiddleRight);
            SetAnchors(opponentHp.rectTransform, new Vector2(0.76f, 0.10f), new Vector2(0.92f, 0.50f));
            opponentHp.color = new Color(0.9f, 0.4f, 0.4f);
        }

        private static void SetupHorizontalGridHalf(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, bool isOpponent, Button[] btnArray, Text[] nameArray)
        {
            GameObject half = CreateAnchoredPanel(name, parent, anchorMin, anchorMax);

            string[] alliedDefault = new string[] { "Thiên Long", "Kiếm sĩ", "Nguyệt sư", "Cổ thụ", "", "" };
            string[] oppDefault = new string[] { "Đao Phủ", "Hắc Long", "Quỷ Lôi", "", "", "" };

            // 2 cột sâu (Frontline r=0 hướng vào giữa sân, Backline r=1 hướng ra ngoài) x 3 làn dọc (c=0,1,2)
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    int visualCol = isOpponent ? r : (1 - r);
                    float x1 = visualCol * 0.50f + 0.02f;
                    float x2 = (visualCol + 1) * 0.50f - 0.02f;
                    float y1 = (2 - c) * 0.333f + 0.02f;
                    float y2 = (3 - c) * 0.333f - 0.02f;

                    string unitName = isOpponent ? oppDefault[idx] : alliedDefault[idx];
                    Color cellColor = isOpponent ? new Color(0.18f, 0.10f, 0.14f, 0.85f) : new Color(0.10f, 0.16f, 0.25f, 0.90f);

                    GameObject cell = CreateAnchoredPanel($"Slot_{idx}", half.transform, new Vector2(x1, y1), new Vector2(x2, y2), cellColor);
                    Button btn = cell.AddComponent<Button>();
                    if (btnArray != null && idx < btnArray.Length) btnArray[idx] = btn;

                    Text txt = CreateText("UnitName", cell.transform, unitName, 17, FontStyle.Bold, TextAnchor.MiddleCenter);
                    StretchFull(txt.rectTransform);
                    txt.color = isOpponent ? new Color(1f, 0.6f, 0.6f) : Color.white;
                    if (nameArray != null && idx < nameArray.Length) nameArray[idx] = txt;
                }
            }
        }

        private static void SetupCombatArenaUnits(Transform parent, FigmaMobileCombatUI ui)
        {
            // Allied units (Left side, 2x2 facing right)
            string[] alliedUnits = new string[] { "Thiên Long", "Kiếm sĩ", "Nguyệt sư", "Cổ thụ" };
            string[] alliedSprites = new string[] { CardThienLongPath, CardKiemSiPath, CardNguyetSuPath, CardCoThuPath };
            List<RectTransform> alliedRects = new List<RectTransform>();

            for (int i = 0; i < 4; i++)
            {
                int col = i / 2; // 0 = hàng sau (trái), 1 = hàng trước (gần giữa)
                int row = i % 2; // 0 = trên, 1 = dưới
                float x1 = 0.04f + col * 0.20f;
                float x2 = x1 + 0.18f;
                float y1 = (row == 0) ? 0.54f : 0.12f;
                float y2 = y1 + 0.34f;

                RectTransform rect = CreateArenaUnit(parent, alliedUnits[i], alliedSprites[i], true, new Vector2(x1, y1), new Vector2(x2, y2));
                alliedRects.Add(rect);
            }
            ui.AlliedUnitRects = alliedRects.ToArray();

            // Opponent units (Right side, 2x2 facing left)
            string[] enemyUnits = new string[] { "Varu Shadow", "Hắc Kiếm", "Quỷ Lôi", "Đao Phủ" };
            List<RectTransform> enemyRects = new List<RectTransform>();

            for (int i = 0; i < 4; i++)
            {
                int col = i / 2; // 0 = hàng trước (gần giữa), 1 = hàng sau (phải)
                int row = i % 2; // 0 = trên, 1 = dưới
                float x1 = 0.58f + col * 0.20f;
                float x2 = x1 + 0.18f;
                float y1 = (row == 0) ? 0.54f : 0.12f;
                float y2 = y1 + 0.34f;

                RectTransform rect = CreateArenaUnit(parent, enemyUnits[i], CardKiemSiPath, false, new Vector2(x1, y1), new Vector2(x2, y2));
                enemyRects.Add(rect);
            }
            ui.EnemyUnitRects = enemyRects.ToArray();
        }

        private static RectTransform CreateArenaUnit(Transform parent, string name, string spritePath, bool isAllied, Vector2 aMin, Vector2 aMax)
        {
            Color bgCol = isAllied ? new Color(0.12f, 0.20f, 0.32f, 0.92f) : new Color(0.25f, 0.10f, 0.12f, 0.92f);
            GameObject uObj = CreateAnchoredPanel($"Unit_{name}", parent, aMin, aMax, bgCol);

            CreateSpriteImage("Portrait", uObj.transform, spritePath, new Vector2(0.06f, 0.24f), new Vector2(0.46f, 0.92f), Color.clear);

            Text nTxt = CreateText("Name", uObj.transform, name, 17, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(nTxt.rectTransform, new Vector2(0.49f, 0.36f), new Vector2(0.96f, 0.88f));

            GameObject hpBar = CreateAnchoredPanel("HpBar", uObj.transform, new Vector2(0.06f, 0.07f), new Vector2(0.94f, 0.19f), new Color(0.1f, 0.1f, 0.1f, 0.85f));
            CreateAnchoredPanel("Fill", hpBar.transform, new Vector2(0f, 0f), new Vector2(0.85f, 1f), isAllied ? new Color(0.2f, 0.85f, 0.4f) : new Color(0.9f, 0.3f, 0.3f));

            return uObj.GetComponent<RectTransform>();
        }

        private static Button CreateSpellButton(Transform parent, string label, string spritePath, Vector2 aMin, Vector2 aMax, out Text outUses)
        {
            GameObject spObj = CreateAnchoredPanel($"Spell_{label}", parent, aMin, aMax, new Color(0.10f, 0.15f, 0.24f, 0.95f));
            Button btn = spObj.AddComponent<Button>();

            CreateSpriteImage("Icon", spObj.transform, spritePath, new Vector2(0.06f, 0.14f), new Vector2(0.34f, 0.86f), Color.clear);

            Text lb = CreateText("Label", spObj.transform, label, 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(lb.rectTransform, new Vector2(0.37f, 0.46f), new Vector2(0.96f, 0.90f));

            Text usesTxt = CreateText("UsesText", spObj.transform, "1/1", 14, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(usesTxt.rectTransform, new Vector2(0.37f, 0.10f), new Vector2(0.96f, 0.46f));
            usesTxt.color = new Color(0.3f, 0.9f, 1f);
            outUses = usesTxt;

            return btn;
        }

        private static void SetupCombatResultModal(Transform parent, FigmaMobileCombatUI ui)
        {
            GameObject modal = CreateAnchoredPanel("ResultModal", parent, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.85f));
            GameObject card = CreateAnchoredPanel("ResultCard", modal.transform, new Vector2(0.30f, 0.22f), new Vector2(0.70f, 0.78f), new Color(0.08f, 0.12f, 0.20f, 0.98f));

            Text title = CreateText("Title", card.transform, "🏆 CHIẾN THẮNG!", 30, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(title.rectTransform, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.94f));
            title.color = new Color(0.96f, 0.72f, 0.2f);
            ui.ResultTitleText = title;

            Text desc = CreateText("Desc", card.transform, "Bạn đã chiến thắng Vòng 3-2!\nNhận thưởng: +5 Vàng", 19, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetAnchors(desc.rectTransform, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.70f));
            ui.ResultDescText = desc;

            Button nextBtn = CreateStyledButton("NextBtn", card.transform, "VÒNG KẾ TIẾP", new Color(0.95f, 0.68f, 0.18f), new Vector2(0.14f, 0.22f), new Vector2(0.86f, 0.39f), 20);
            nextBtn.GetComponentInChildren<Text>().color = new Color(0.1f, 0.08f, 0.02f);
            ui.NextRoundButton = nextBtn;

            Button lobbyBtn = CreateStyledButton("LobbyBtn", card.transform, "VỀ SẢNH", new Color(0.15f, 0.25f, 0.38f), new Vector2(0.14f, 0.06f), new Vector2(0.86f, 0.19f), 18);
            ui.ReturnLobbyButton = lobbyBtn;

            ui.ResultModal = modal;
        }

        // ==========================================
        // HELPER METHODS
        // ==========================================
        private static GameObject CreateCanvas(string name, int width, int height)
        {
            GameObject canvasObj = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObj, $"Create {name}");

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(width, height);
            scaler.matchWidthOrHeight = 0.5f;

            return canvasObj;
        }

        private static Transform CreateDarkBackgroundAndSafeArea(Transform canvasTransform)
        {
            GameObject bgObj = CreateAnchoredPanel("DarkBackground", canvasTransform, Vector2.zero, Vector2.one, new Color(0.04f, 0.06f, 0.09f, 1f));
            bgObj.GetComponent<Image>().raycastTarget = false;

            GameObject safeObj = CreateAnchoredPanel("SafeAreaContainer", canvasTransform, Vector2.zero, Vector2.one);
            safeObj.AddComponent<SafeAreaFitter>();
            return safeObj.transform;
        }

        private static GameObject CreateUIGameObject(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static GameObject CreateAnchoredPanel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Color? bgColor = null)
        {
            GameObject obj = CreateUIGameObject(name, parent);
            SetAnchors(obj.GetComponent<RectTransform>(), aMin, aMax);
            if (bgColor.HasValue && bgColor.Value.a > 0f)
            {
                Image img = obj.AddComponent<Image>();
                img.color = bgColor.Value;
            }
            return obj;
        }

        private static Image CreateSpriteImage(string name, Transform parent, string spritePath, Vector2 aMin, Vector2 aMax, Color fallbackColor)
        {
            GameObject obj = CreateAnchoredPanel(name, parent, aMin, aMax);
            Image img = obj.AddComponent<Image>();
            img.preserveAspect = true;
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null)
            {
                img.sprite = sp;
            }
            else if (fallbackColor.a > 0f)
            {
                img.color = fallbackColor;
            }
            else
            {
                img.color = new Color(1f, 1f, 1f, 0.1f);
            }
            return img;
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle style, TextAnchor alignment)
        {
            GameObject obj = CreateUIGameObject(name, parent);
            Text text = obj.AddComponent<Text>();
            text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Button CreateStyledButton(string name, Transform parent, string label, Color bgColor, Vector2? aMin = null, Vector2? aMax = null, int fontSize = 16)
        {
            GameObject btnObj = CreateUIGameObject(name, parent);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            if (aMin.HasValue && aMax.HasValue)
            {
                SetAnchors(rect, aMin.Value, aMax.Value);
            }

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;
            Button btn = btnObj.AddComponent<Button>();

            Text txt = CreateText("Label", btnObj.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform);

            return btn;
        }

        private static GameObject CreateBadge(Transform parent, string content, Color color, Vector2 aMin, Vector2 aMax, int fontSize = 15)
        {
            GameObject obj = CreateAnchoredPanel("Badge", parent, aMin, aMax, new Color(color.r * 0.2f, color.g * 0.2f, color.b * 0.2f, 0.9f));

            Text txt = CreateText("Text", obj.transform, content, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform);
            txt.color = color;

            return obj;
        }

        private static GameObject CreateQuestRow(Transform parent, string icon, string title, string desc, string btnText, Vector2 aMin, Vector2 aMax)
        {
            GameObject row = CreateAnchoredPanel($"QuestRow_{title}", parent, aMin, aMax, new Color(0.10f, 0.14f, 0.22f, 0.9f));

            Text ic = CreateText("Icon", row.transform, icon, 22, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetAnchors(ic.rectTransform, new Vector2(0.02f, 0.1f), new Vector2(0.13f, 0.9f));

            Text tTxt = CreateText("Title", row.transform, title, 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(tTxt.rectTransform, new Vector2(0.15f, 0.48f), new Vector2(0.70f, 0.92f));

            Text dTxt = CreateText("Desc", row.transform, desc, 13, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(dTxt.rectTransform, new Vector2(0.15f, 0.06f), new Vector2(0.70f, 0.48f));
            dTxt.color = new Color(0.6f, 0.7f, 0.8f);

            CreateStyledButton("Btn", row.transform, btnText, new Color(0.15f, 0.4f, 0.6f), new Vector2(0.72f, 0.16f), new Vector2(0.96f, 0.84f), 15);
            return row;
        }

        private static GameObject CreateCollectionCard(Transform parent, string name, string atk, string hp, string spritePath, Color accentColor, Vector2 aMin, Vector2 aMax)
        {
            GameObject card = CreateAnchoredPanel($"Card_{name}", parent, aMin, aMax, new Color(0.08f, 0.11f, 0.18f, 0.95f));

            CreateSpriteImage("Art", card.transform, spritePath, new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.95f), Color.clear);

            Text nTxt = CreateText("Name", card.transform, name, 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(nTxt.rectTransform, new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.29f));
            nTxt.color = accentColor;

            Text stats = CreateText("Stats", card.transform, $"CÔNG {atk}   HP {hp}", 14, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(stats.rectTransform, new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.16f));
            stats.color = new Color(0.7f, 0.8f, 0.9f);

            return card;
        }

        private static GameObject CreateEquipmentCard(Transform parent, string icon, string title, string stats, string price, Vector2 aMin, Vector2 aMax)
        {
            GameObject card = CreateAnchoredPanel($"EqCard_{title}", parent, aMin, aMax, new Color(0.08f, 0.12f, 0.19f, 0.95f));

            Text ic = CreateText("Icon", card.transform, icon, 30, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetAnchors(ic.rectTransform, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.92f));

            Text tTxt = CreateText("Title", card.transform, title, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(tTxt.rectTransform, new Vector2(0.05f, 0.39f), new Vector2(0.95f, 0.56f));

            Text sTxt = CreateText("Stats", card.transform, stats, 14, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetAnchors(sTxt.rectTransform, new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.39f));
            sTxt.color = new Color(0.6f, 0.7f, 0.8f);

            CreateStyledButton("BuyBtn", card.transform, price, new Color(0.15f, 0.4f, 0.6f), new Vector2(0.14f, 0.05f), new Vector2(0.86f, 0.21f), 15);
            return card;
        }

        private static GameObject CreateShopCard(Transform parent, string name, string cost, string spritePath, Vector2 aMin, Vector2 aMax, out Button outBuyBtn, out Text outName, out Text outCost)
        {
            GameObject card = CreateAnchoredPanel($"ShopCard_{name}", parent, aMin, aMax, new Color(0.10f, 0.14f, 0.22f, 0.95f));

            CreateSpriteImage("Art", card.transform, spritePath, new Vector2(0.06f, 0.38f), new Vector2(0.94f, 0.94f), Color.clear);

            Text nTxt = CreateText("Name", card.transform, name, 15, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(nTxt.rectTransform, new Vector2(0.04f, 0.22f), new Vector2(0.96f, 0.37f));
            outName = nTxt;

            Button buyBtn = CreateStyledButton("BuyBtn", card.transform, cost, new Color(0.95f, 0.68f, 0.18f), new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.21f), 14);
            outBuyBtn = buyBtn;
            outCost = buyBtn.GetComponentInChildren<Text>();
            outCost.color = new Color(0.1f, 0.08f, 0.02f);

            return card;
        }

        private static void SetAnchors(RectTransform rect, Vector2 aMin, Vector2 aMax)
        {
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void StretchFull(RectTransform rect)
        {
            SetAnchors(rect, Vector2.zero, Vector2.one);
        }

        private static void CleanOldObject(string name)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null)
            {
                obj.SetActive(false);
                Undo.DestroyObjectImmediate(obj);
            }
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
            }
        }
    }
}
