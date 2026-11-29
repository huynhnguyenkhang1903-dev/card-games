using System.IO;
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

            Debug.Log("[FigmaSetup] ===== BẮT ĐẦU CÀI ĐẶT 5 MÀN HÌNH FIGMA MOBILE =====");

            // 1. Setup MainMenuScene (Screens 01, 02, 03)
            SetupMainMenuScene();

            // 2. Setup PrepScene (Screen 04)
            SetupPrepScene();

            // 3. Setup CombatScene (Screen 05)
            SetupCombatScene();

            // Open MainMenuScene as active scene
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Cài đặt thành công 100%!",
                    "ĐÃ TÍCH HỢP TOÀN BỘ GIAO DIỆN FIGMA VÀO DỰ ÁN UNITY:\n\n" +
                    "• 01 · Sảnh triệu hồi (Banner Thiên Long, Đấu hạng, Nhiệm vụ ngày)\n" +
                    "• 02 · Bộ bài (Bộ bài kích hoạt, 4 Thẻ linh thú 2x2, Bộ sưu tập)\n" +
                    "• 03 · Cửa hàng (Gói Di sản, Trang bị chiến thuật, Tiếp tế miễn phí)\n" +
                    "• 04 · Chuẩn bị đội hình (Bàn cờ chiến thuật, Hàng chờ, Shop chiêu mộ tướng)\n" +
                    "• 05 · Giao chiến (Tự động chiến đấu, Đòn đánh sét, Sát thương bay, 3 Ấn chú)\n\n" +
                    "Hãy bấm nút PLAY (▶) trong Unity để trải nghiệm!",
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
        // SCREEN 01, 02, 03: MAIN MENU (LOBBY / DECK / SHOP)
        // ==========================================
        [MenuItem("Tools/Antigravity/📱 Setup Screen 01, 02, 03 (Sảnh, Bộ bài, Cửa hàng)")]
        public static void SetupMainMenuScene()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            EnsureEventSystem();

            CleanOldObject("HeroLobbyCanvas");
            CleanOldObject("MainMenu");
            CleanOldObject("Settings");

            GameObject canvasObj = CreateCanvas("FigmaLobbyCanvas", 1080, 1920);
            FigmaMobileLobbyUI lobbyUI = canvasObj.AddComponent<FigmaMobileLobbyUI>();

            // Root Background
            GameObject bgObj = CreateUIGameObject("DarkBackground", canvasObj.transform);
            StretchFull(bgObj.GetComponent<RectTransform>());
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.04f, 0.06f, 0.09f, 1f);

            // Top Status & Header Bar
            SetupLobbyHeader(canvasObj.transform, lobbyUI);

            // Container for 3 Screens
            GameObject contentArea = CreateUIGameObject("ContentArea", canvasObj.transform);
            RectTransform contentRect = contentArea.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0.09f);
            contentRect.anchorMax = new Vector2(1f, 0.90f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            // Screen 01: Sảnh triệu hồi
            GameObject panelSanh = SetupScreen01Sanh(contentArea.transform, lobbyUI);
            lobbyUI.PanelSanh = panelSanh;

            // Screen 02: Bộ bài
            GameObject panelBoBai = SetupScreen02BoBai(contentArea.transform, lobbyUI);
            lobbyUI.PanelBoBai = panelBoBai;

            // Screen 03: Cửa hàng
            GameObject panelCuaHang = SetupScreen03CuaHang(contentArea.transform, lobbyUI);
            lobbyUI.PanelCuaHang = panelCuaHang;

            // Bottom Navigation Bar
            SetupBottomNavBar(canvasObj.transform, lobbyUI);

            // Modals
            SetupLobbyModals(canvasObj.transform, lobbyUI);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[FigmaSetup] -> Đã lưu MainMenuScene (Screens 01, 02, 03)!");
        }

        private static void SetupLobbyHeader(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject header = CreateUIGameObject("TopHeaderBar", parent);
            RectTransform rect = header.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.90f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = header.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);

            // Status bar clock
            Text clock = CreateText("Clock", header.transform, "9:41", 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform clkRect = clock.GetComponent<RectTransform>();
            clkRect.anchorMin = new Vector2(0.4f, 0.70f);
            clkRect.anchorMax = new Vector2(0.6f, 0.98f);
            clkRect.offsetMin = Vector2.zero;
            clkRect.offsetMax = Vector2.zero;
            clock.color = Color.white;

            // Profile Container (Left)
            GameObject profile = CreateUIGameObject("ProfileGroup", header.transform);
            RectTransform profRect = profile.GetComponent<RectTransform>();
            profRect.anchorMin = new Vector2(0.04f, 0.05f);
            profRect.anchorMax = new Vector2(0.55f, 0.68f);
            profRect.offsetMin = Vector2.zero;
            profRect.offsetMax = Vector2.zero;

            // Avatar
            GameObject avObj = CreateUIGameObject("Avatar", profile.transform);
            RectTransform avRect = avObj.GetComponent<RectTransform>();
            avRect.anchorMin = new Vector2(0f, 0.05f);
            avRect.anchorMax = new Vector2(0.24f, 0.95f);
            avRect.offsetMin = Vector2.zero;
            avRect.offsetMax = Vector2.zero;
            Image avImg = avObj.AddComponent<Image>();
            Sprite avSp = AssetDatabase.LoadAssetAtPath<Sprite>(AvatarKaizenPath);
            if (avSp != null) avImg.sprite = avSp;
            else avImg.color = new Color(0.2f, 0.6f, 0.9f);
            ui.PlayerAvatarImage = avImg;

            // Name & Rank
            Text nameTxt = CreateText("Name", profile.transform, "Kaizen", 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform nRect = nameTxt.GetComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0.28f, 0.45f);
            nRect.anchorMax = new Vector2(1f, 1f);
            nRect.offsetMin = Vector2.zero;
            nRect.offsetMax = Vector2.zero;
            ui.PlayerNameText = nameTxt;

            Text rankTxt = CreateText("Rank", profile.transform, "Cấp 24 · Huyền Thoại IV", 18, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform rRect = rankTxt.GetComponent<RectTransform>();
            rRect.anchorMin = new Vector2(0.28f, 0f);
            rRect.anchorMax = new Vector2(1f, 0.45f);
            rRect.offsetMin = Vector2.zero;
            rRect.offsetMax = Vector2.zero;
            rankTxt.color = new Color(0.6f, 0.7f, 0.8f);
            ui.PlayerRankText = rankTxt;

            // Currencies (Right)
            GameObject curGroup = CreateUIGameObject("Currencies", header.transform);
            RectTransform curRect = curGroup.GetComponent<RectTransform>();
            curRect.anchorMin = new Vector2(0.55f, 0.05f);
            curRect.anchorMax = new Vector2(0.96f, 0.68f);
            curRect.offsetMin = Vector2.zero;
            curRect.offsetMax = Vector2.zero;

            // Gold badge
            GameObject goldObj = CreateBadge(curGroup.transform, "🪙 2.480", new Color(1f, 0.82f, 0.2f), new Vector2(0f, 0.1f), new Vector2(0.48f, 0.9f));
            ui.GoldText = goldObj.GetComponentInChildren<Text>();

            // Diamond badge
            GameObject diaObj = CreateBadge(curGroup.transform, "💎 360", new Color(0.2f, 0.85f, 1f), new Vector2(0.52f, 0.1f), new Vector2(1f, 0.9f));
            ui.DiamondText = diaObj.GetComponentInChildren<Text>();
        }

        private static GameObject SetupScreen01Sanh(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject screen = CreateUIGameObject("Screen01_Sanh", parent);
            StretchFull(screen.GetComponent<RectTransform>());

            // 1. Featured Dragon Banner
            GameObject banner = CreateUIGameObject("DragonBanner", screen.transform);
            RectTransform bRect = banner.GetComponent<RectTransform>();
            bRect.anchorMin = new Vector2(0.04f, 0.52f);
            bRect.anchorMax = new Vector2(0.96f, 0.98f);
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;

            Image bImg = banner.AddComponent<Image>();
            Sprite bSp = AssetDatabase.LoadAssetAtPath<Sprite>(BannerThienLongPath);
            if (bSp != null) bImg.sprite = bSp;
            else bImg.color = new Color(0.08f, 0.12f, 0.22f);

            // Season tag
            Text seasonTag = CreateText("SeasonTag", banner.transform, "MÙA 04 / LONG TỘC", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform stRect = seasonTag.GetComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0.06f, 0.88f);
            stRect.anchorMax = new Vector2(0.6f, 0.96f);
            stRect.offsetMin = Vector2.zero;
            stRect.offsetMax = Vector2.zero;
            seasonTag.color = new Color(0.2f, 0.9f, 1f);

            // Title "CHIẾN GIỚI"
            Text titleTxt = CreateText("Title", banner.transform, "CHIẾN GIỚI\nThức tỉnh Thiên Long", 34, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform tRect = titleTxt.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.06f, 0.25f);
            tRect.anchorMax = new Vector2(0.9f, 0.45f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            // Subtitle
            Text descTxt = CreateText("Desc", banner.transform, "Triệu hồi linh thú, Làm chủ trận đấu", 18, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform dRect = descTxt.GetComponent<RectTransform>();
            dRect.anchorMin = new Vector2(0.06f, 0.15f);
            dRect.anchorMax = new Vector2(0.9f, 0.24f);
            dRect.offsetMin = Vector2.zero;
            dRect.offsetMax = Vector2.zero;
            descTxt.color = new Color(0.7f, 0.8f, 0.9f);

            // Button "TỰ HIỆN · 10 NHỊP"
            Button summonBtn = CreateStyledButton("SummonBtn", banner.transform, "TỰ HIỆN · 10 NHỊP  >", new Color(0.1f, 0.7f, 0.8f, 0.9f));
            RectTransform sbnRect = summonBtn.GetComponent<RectTransform>();
            sbnRect.anchorMin = new Vector2(0.06f, 0.04f);
            sbnRect.anchorMax = new Vector2(0.55f, 0.13f);
            sbnRect.offsetMin = Vector2.zero;
            sbnRect.offsetMax = Vector2.zero;
            ui.SummonBannerButton = summonBtn;

            // 2. Ranked Match Card
            GameObject rankCard = CreateUIGameObject("RankedCard", screen.transform);
            RectTransform rcRect = rankCard.GetComponent<RectTransform>();
            rcRect.anchorMin = new Vector2(0.04f, 0.30f);
            rcRect.anchorMax = new Vector2(0.96f, 0.49f);
            rcRect.offsetMin = Vector2.zero;
            rcRect.offsetMax = Vector2.zero;
            Image rcImg = rankCard.AddComponent<Image>();
            rcImg.color = new Color(0.08f, 0.11f, 0.18f, 0.95f);

            Text rcTitle = CreateText("RankTitle", rankCard.transform, "Đấu xếp hạng", 20, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform rctRect = rcTitle.GetComponent<RectTransform>();
            rctRect.anchorMin = new Vector2(0.06f, 0.72f);
            rctRect.anchorMax = new Vector2(0.5f, 0.92f);
            rctRect.offsetMin = Vector2.zero;
            rctRect.offsetMax = Vector2.zero;
            rcTitle.color = new Color(0.6f, 0.7f, 0.8f);

            Text tierTxt = CreateText("Tier", rankCard.transform, "BẠCH KIM III", 22, FontStyle.Bold, TextAnchor.MiddleRight);
            RectTransform tierRect = tierTxt.GetComponent<RectTransform>();
            tierRect.anchorMin = new Vector2(0.5f, 0.72f);
            tierRect.anchorMax = new Vector2(0.94f, 0.92f);
            tierRect.offsetMin = Vector2.zero;
            tierRect.offsetMax = Vector2.zero;
            tierTxt.color = new Color(0.96f, 0.72f, 0.2f);

            // Find match button (Golden glowing button)
            Button findMatchBtn = CreateStyledButton("FindMatchBtn", rankCard.transform, "⚔ TÌM TRẬN", new Color(0.95f, 0.68f, 0.18f, 1f));
            RectTransform fmbRect = findMatchBtn.GetComponent<RectTransform>();
            fmbRect.anchorMin = new Vector2(0.06f, 0.22f);
            fmbRect.anchorMax = new Vector2(0.94f, 0.65f);
            fmbRect.offsetMin = Vector2.zero;
            fmbRect.offsetMax = Vector2.zero;
            Text fmbText = findMatchBtn.GetComponentInChildren<Text>();
            fmbText.fontSize = 28;
            fmbText.color = new Color(0.1f, 0.08f, 0.02f);
            ui.FindMatchButton = findMatchBtn;

            Text hintTxt = CreateText("Hint", rankCard.transform, "Chiến thuật mùa hè: Huyền Thoại mùa hạ", 16, FontStyle.Normal, TextAnchor.MiddleCenter);
            RectTransform htRect = hintTxt.GetComponent<RectTransform>();
            htRect.anchorMin = new Vector2(0.06f, 0.04f);
            htRect.anchorMax = new Vector2(0.94f, 0.20f);
            htRect.offsetMin = Vector2.zero;
            htRect.offsetMax = Vector2.zero;
            hintTxt.color = new Color(0.5f, 0.6f, 0.7f);

            // 3. Hành trình hôm nay (Daily Quests)
            GameObject questSec = CreateUIGameObject("DailyQuests", screen.transform);
            RectTransform qsRect = questSec.GetComponent<RectTransform>();
            qsRect.anchorMin = new Vector2(0.04f, 0.02f);
            qsRect.anchorMax = new Vector2(0.96f, 0.28f);
            qsRect.offsetMin = Vector2.zero;
            qsRect.offsetMax = Vector2.zero;
            Image qsImg = questSec.AddComponent<Image>();
            qsImg.color = new Color(0.07f, 0.10f, 0.16f, 0.95f);

            Text qsTitle = CreateText("Title", questSec.transform, "Hành trình hôm nay", 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform qstRect = qsTitle.GetComponent<RectTransform>();
            qstRect.anchorMin = new Vector2(0.06f, 0.78f);
            qstRect.anchorMax = new Vector2(0.6f, 0.96f);
            qstRect.offsetMin = Vector2.zero;
            qstRect.offsetMax = Vector2.zero;

            Text viewAll = CreateText("ViewAll", questSec.transform, "Xem tất cả >", 18, FontStyle.Normal, TextAnchor.MiddleRight);
            RectTransform vaRect = viewAll.GetComponent<RectTransform>();
            vaRect.anchorMin = new Vector2(0.6f, 0.78f);
            vaRect.anchorMax = new Vector2(0.94f, 0.96f);
            vaRect.offsetMin = Vector2.zero;
            vaRect.offsetMax = Vector2.zero;
            viewAll.color = new Color(0.4f, 0.7f, 0.9f);

            // Quest 1: Quà đăng nhập
            GameObject q1 = CreateQuestRow(questSec.transform, "🎁", "Quà đăng nhập", "Ngày 3 - 100 Vàng đang chờ bạn", "Nhận quà", new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.74f));
            ui.ClaimDailyRewardButton = q1.GetComponentInChildren<Button>();
            ui.ClaimDailyButtonText = q1.GetComponentInChildren<Button>().GetComponentInChildren<Text>();

            // Quest 2: Bậc thầy triệu hồi
            GameObject q2 = CreateQuestRow(questSec.transform, "⚔", "Bậc thầy triệu hồi", "Thắng 7/10 trận trong ngày", "7/10", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.38f));
            ui.QuestDetailButton = q2.GetComponentInChildren<Button>();
            ui.QuestProgressText = q2.GetComponentInChildren<Button>().GetComponentInChildren<Text>();

            return screen;
        }

        private static GameObject SetupScreen02BoBai(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject screen = CreateUIGameObject("Screen02_BoBai", parent);
            StretchFull(screen.GetComponent<RectTransform>());

            // Title
            Text sub = CreateText("Sub", screen.transform, "BỘ SƯU TẬP CỦA BẠN", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform sRect = sub.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.04f, 0.94f);
            sRect.anchorMax = new Vector2(0.9f, 0.98f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;
            sub.color = new Color(0.5f, 0.6f, 0.7f);

            Text title = CreateText("Title", screen.transform, "Bộ bài", 32, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform tRect = title.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.04f, 0.88f);
            tRect.anchorMax = new Vector2(0.9f, 0.94f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            // Active Deck Widget
            GameObject deckCard = CreateUIGameObject("ActiveDeckCard", screen.transform);
            RectTransform dcRect = deckCard.GetComponent<RectTransform>();
            dcRect.anchorMin = new Vector2(0.04f, 0.70f);
            dcRect.anchorMax = new Vector2(0.96f, 0.86f);
            dcRect.offsetMin = Vector2.zero;
            dcRect.offsetMax = Vector2.zero;
            Image dcImg = deckCard.AddComponent<Image>();
            dcImg.color = new Color(0.08f, 0.12f, 0.19f, 0.95f);

            Text dName = CreateText("DeckName", deckCard.transform, "Thiên Long thức tỉnh", 24, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform dnRect = dName.GetComponent<RectTransform>();
            dnRect.anchorMin = new Vector2(0.05f, 0.60f);
            dnRect.anchorMax = new Vector2(0.65f, 0.90f);
            dnRect.offsetMin = Vector2.zero;
            dnRect.offsetMax = Vector2.zero;

            Text dSyn = CreateText("DeckSynergy", deckCard.transform, "3 Long tộc · 2 Pháp sư", 18, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform dsRect = dSyn.GetComponent<RectTransform>();
            dsRect.anchorMin = new Vector2(0.05f, 0.35f);
            dsRect.anchorMax = new Vector2(0.65f, 0.60f);
            dsRect.offsetMin = Vector2.zero;
            dsRect.offsetMax = Vector2.zero;
            dSyn.color = new Color(0.3f, 0.85f, 1f);

            Text dCount = CreateText("DeckCount", deckCard.transform, "🃏 20 / 20 lá", 16, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform dcntRect = dCount.GetComponent<RectTransform>();
            dcntRect.anchorMin = new Vector2(0.05f, 0.10f);
            dcntRect.anchorMax = new Vector2(0.65f, 0.35f);
            dcntRect.offsetMin = Vector2.zero;
            dcntRect.offsetMax = Vector2.zero;
            dCount.color = new Color(0.6f, 0.7f, 0.8f);

            Button editBtn = CreateStyledButton("EditBtn", deckCard.transform, "Chỉnh sửa", new Color(0.12f, 0.22f, 0.34f));
            RectTransform ebRect = editBtn.GetComponent<RectTransform>();
            ebRect.anchorMin = new Vector2(0.70f, 0.30f);
            ebRect.anchorMax = new Vector2(0.95f, 0.70f);
            ebRect.offsetMin = Vector2.zero;
            ebRect.offsetMax = Vector2.zero;
            ui.EditDeckButton = editBtn;

            // Linh thú collection header
            Text ltTitle = CreateText("LinhThuTitle", screen.transform, "Linh thú", 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform ltRect = ltTitle.GetComponent<RectTransform>();
            ltRect.anchorMin = new Vector2(0.04f, 0.64f);
            ltRect.anchorMax = new Vector2(0.5f, 0.69f);
            ltRect.offsetMin = Vector2.zero;
            ltRect.offsetMax = Vector2.zero;

            Text ltCount = CreateText("LinhThuCount", screen.transform, "41 / 120 linh thú", 18, FontStyle.Normal, TextAnchor.MiddleRight);
            RectTransform ltcRect = ltCount.GetComponent<RectTransform>();
            ltcRect.anchorMin = new Vector2(0.5f, 0.64f);
            ltcRect.anchorMax = new Vector2(0.96f, 0.69f);
            ltcRect.offsetMin = Vector2.zero;
            ltcRect.offsetMax = Vector2.zero;
            ltCount.color = new Color(0.6f, 0.7f, 0.8f);

            // Filter Tabs
            GameObject filters = CreateUIGameObject("FilterTabs", screen.transform);
            RectTransform fltRect = filters.GetComponent<RectTransform>();
            fltRect.anchorMin = new Vector2(0.04f, 0.58f);
            fltRect.anchorMax = new Vector2(0.96f, 0.63f);
            fltRect.offsetMin = Vector2.zero;
            fltRect.offsetMax = Vector2.zero;

            ui.FilterAllButton = CreateStyledButton("All", filters.transform, "Tất cả", new Color(0.15f, 0.25f, 0.4f), new Vector2(0f, 0f), new Vector2(0.23f, 1f));
            ui.FilterLongTocButton = CreateStyledButton("LongToc", filters.transform, "Long tộc", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.25f, 0f), new Vector2(0.48f, 1f));
            ui.FilterPhapSuButton = CreateStyledButton("PhapSu", filters.transform, "Pháp sư", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.50f, 0f), new Vector2(0.73f, 1f));
            ui.FilterHoVeButton = CreateStyledButton("HoVe", filters.transform, "Hộ vệ", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.75f, 0f), new Vector2(1f, 1f));

            // 4 Collection Cards (2x2 Grid)
            GameObject grid = CreateUIGameObject("CardsGrid", screen.transform);
            RectTransform gRect = grid.GetComponent<RectTransform>();
            gRect.anchorMin = new Vector2(0.04f, 0.02f);
            gRect.anchorMax = new Vector2(0.96f, 0.56f);
            gRect.offsetMin = Vector2.zero;
            gRect.offsetMax = Vector2.zero;

            // Card 1: Thiên Long (Top-Left)
            CreateCollectionCard(grid.transform, "Thiên Long", "180", "1.080", CardThienLongPath, new Color(0.18f, 0.65f, 0.95f), new Vector2(0f, 0.52f), new Vector2(0.48f, 1f));
            // Card 2: Kiếm sĩ tinh tú (Top-Right)
            CreateCollectionCard(grid.transform, "Kiếm sĩ tinh tú", "160", "720", CardKiemSiPath, new Color(0.95f, 0.75f, 0.2f), new Vector2(0.52f, 0.52f), new Vector2(1f, 1f));
            // Card 3: Nguyệt pháp sư (Bottom-Left)
            CreateCollectionCard(grid.transform, "Nguyệt pháp sư", "140", "640", CardNguyetSuPath, new Color(0.75f, 0.4f, 0.95f), new Vector2(0f, 0f), new Vector2(0.48f, 0.48f));
            // Card 4: Hộ vệ cổ thụ (Bottom-Right)
            CreateCollectionCard(grid.transform, "Hộ vệ cổ thụ", "80", "1.450", CardCoThuPath, new Color(0.2f, 0.8f, 0.5f), new Vector2(0.52f, 0f), new Vector2(1f, 0.48f));

            return screen;
        }

        private static GameObject SetupScreen03CuaHang(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject screen = CreateUIGameObject("Screen03_CuaHang", parent);
            StretchFull(screen.GetComponent<RectTransform>());

            Text sub = CreateText("Sub", screen.transform, "CHỢ TRIỆU HỒI", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform sRect = sub.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.04f, 0.94f);
            sRect.anchorMax = new Vector2(0.9f, 0.98f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;
            sub.color = new Color(0.5f, 0.6f, 0.7f);

            Text title = CreateText("Title", screen.transform, "Cửa hàng", 32, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform tRect = title.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.04f, 0.88f);
            tRect.anchorMax = new Vector2(0.9f, 0.94f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            // Categories
            GameObject catObj = CreateUIGameObject("Categories", screen.transform);
            RectTransform cRect = catObj.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.04f, 0.82f);
            cRect.anchorMax = new Vector2(0.96f, 0.87f);
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;

            CreateStyledButton("NoiBat", catObj.transform, "Nổi bật", new Color(0.18f, 0.30f, 0.48f), new Vector2(0f, 0f), new Vector2(0.23f, 1f));
            CreateStyledButton("GoiThe", catObj.transform, "Gói thẻ", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.25f, 0f), new Vector2(0.48f, 1f));
            CreateStyledButton("TrangBi", catObj.transform, "Trang bị", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.50f, 0f), new Vector2(0.73f, 1f));
            CreateStyledButton("DacQuyen", catObj.transform, "Đặc quyền", new Color(0.09f, 0.14f, 0.22f), new Vector2(0.75f, 0f), new Vector2(1f, 1f));

            // Featured Pack Card
            GameObject pack = CreateUIGameObject("FeaturedPack", screen.transform);
            RectTransform pRect = pack.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.04f, 0.48f);
            pRect.anchorMax = new Vector2(0.96f, 0.80f);
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;
            Image pImg = pack.AddComponent<Image>();
            Sprite pSp = AssetDatabase.LoadAssetAtPath<Sprite>(PackDiSanPath);
            if (pSp != null) pImg.sprite = pSp;
            else pImg.color = new Color(0.08f, 0.12f, 0.22f);

            Text pTitle = CreateText("PackTitle", pack.transform, "Di sản\nThiên Long", 30, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform ptRect = pTitle.GetComponent<RectTransform>();
            ptRect.anchorMin = new Vector2(0.06f, 0.50f);
            ptRect.anchorMax = new Vector2(0.60f, 0.90f);
            ptRect.offsetMin = Vector2.zero;
            ptRect.offsetMax = Vector2.zero;

            Text pDesc = CreateText("PackDesc", pack.transform, "5 thẻ mỗi gói\nCam kết ít nhất 1 SR\nARCANA LONG TỘC", 18, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform pdRect = pDesc.GetComponent<RectTransform>();
            pdRect.anchorMin = new Vector2(0.06f, 0.20f);
            pdRect.anchorMax = new Vector2(0.60f, 0.50f);
            pdRect.offsetMin = Vector2.zero;
            pdRect.offsetMax = Vector2.zero;
            pDesc.color = new Color(0.7f, 0.8f, 0.9f);

            Button openPackBtn = CreateStyledButton("OpenPackBtn", pack.transform, "💎 120 / Mở gói", new Color(0.95f, 0.68f, 0.18f));
            RectTransform opbRect = openPackBtn.GetComponent<RectTransform>();
            opbRect.anchorMin = new Vector2(0.06f, 0.04f);
            opbRect.anchorMax = new Vector2(0.48f, 0.18f);
            opbRect.offsetMin = Vector2.zero;
            opbRect.offsetMax = Vector2.zero;
            ui.BuySpecialPackButton = openPackBtn;

            // Tactical Equipment Section
            GameObject eqSec = CreateUIGameObject("EquipmentSection", screen.transform);
            RectTransform eqRect = eqSec.GetComponent<RectTransform>();
            eqRect.anchorMin = new Vector2(0.04f, 0.16f);
            eqRect.anchorMax = new Vector2(0.96f, 0.46f);
            eqRect.offsetMin = Vector2.zero;
            eqRect.offsetMax = Vector2.zero;

            Text eqTitle = CreateText("Title", eqSec.transform, "Trang bị chiến thuật", 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform eqtRect = eqTitle.GetComponent<RectTransform>();
            eqtRect.anchorMin = new Vector2(0f, 0.88f);
            eqtRect.anchorMax = new Vector2(0.9f, 1f);
            eqtRect.offsetMin = Vector2.zero;
            eqtRect.offsetMax = Vector2.zero;

            Text eqDesc = CreateText("Desc", eqSec.transform, "Trang bị kích hoạt - Chỉ dùng trong trận", 16, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform eqdRect = eqDesc.GetComponent<RectTransform>();
            eqdRect.anchorMin = new Vector2(0f, 0.78f);
            eqdRect.anchorMax = new Vector2(0.9f, 0.88f);
            eqdRect.offsetMin = Vector2.zero;
            eqdRect.offsetMax = Vector2.zero;
            eqDesc.color = new Color(0.6f, 0.7f, 0.8f);

            // Item 1: Kiếm vô cực
            GameObject it1 = CreateEquipmentCard(eqSec.transform, "🗡", "Kiếm vô cực", "+20 Công · +15% chí mạng", "🪙 450", new Vector2(0f, 0f), new Vector2(0.48f, 0.74f));
            ui.BuySwordButton = it1.GetComponentInChildren<Button>();

            // Item 2: Giáp cổ ngữ
            GameObject it2 = CreateEquipmentCard(eqSec.transform, "🛡", "Giáp cổ ngữ", "+200 HP · +10 Giáp", "🪙 350", new Vector2(0.52f, 0f), new Vector2(1f, 0.74f));
            ui.BuyArmorButton = it2.GetComponentInChildren<Button>();

            // Daily Free Supply Banner
            GameObject supply = CreateUIGameObject("DailySupply", screen.transform);
            RectTransform supRect = supply.GetComponent<RectTransform>();
            supRect.anchorMin = new Vector2(0.04f, 0.02f);
            supRect.anchorMax = new Vector2(0.96f, 0.14f);
            supRect.offsetMin = Vector2.zero;
            supRect.offsetMax = Vector2.zero;
            Image supImg = supply.AddComponent<Image>();
            supImg.color = new Color(0.08f, 0.12f, 0.18f, 0.95f);

            Text supTitle = CreateText("Title", supply.transform, "Gói tiếp tế mỗi ngày", 20, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform suptRect = supTitle.GetComponent<RectTransform>();
            suptRect.anchorMin = new Vector2(0.06f, 0.50f);
            suptRect.anchorMax = new Vector2(0.65f, 0.90f);
            suptRect.offsetMin = Vector2.zero;
            suptRect.offsetMax = Vector2.zero;

            Text supSub = CreateText("Sub", supply.transform, "1 thẻ ngẫu nhiên · Làm mới sau 04:12", 16, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform supsRect = supSub.GetComponent<RectTransform>();
            supsRect.anchorMin = new Vector2(0.06f, 0.10f);
            supsRect.anchorMax = new Vector2(0.65f, 0.50f);
            supsRect.offsetMin = Vector2.zero;
            supsRect.offsetMax = Vector2.zero;
            supSub.color = new Color(0.6f, 0.7f, 0.8f);

            Button freeBtn = CreateStyledButton("FreeBtn", supply.transform, "Miễn phí", new Color(0.12f, 0.7f, 0.6f));
            RectTransform fbRect = freeBtn.GetComponent<RectTransform>();
            fbRect.anchorMin = new Vector2(0.70f, 0.20f);
            fbRect.anchorMax = new Vector2(0.95f, 0.80f);
            fbRect.offsetMin = Vector2.zero;
            fbRect.offsetMax = Vector2.zero;
            ui.ClaimDailySupplyButton = freeBtn;
            ui.DailySupplyButtonText = freeBtn.GetComponentInChildren<Text>();

            return screen;
        }

        private static void SetupBottomNavBar(Transform parent, FigmaMobileLobbyUI ui)
        {
            GameObject nav = CreateUIGameObject("BottomNavBar", parent);
            RectTransform nRect = nav.GetComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0f, 0f);
            nRect.anchorMax = new Vector2(1f, 0.09f);
            nRect.offsetMin = Vector2.zero;
            nRect.offsetMax = Vector2.zero;

            Image bg = nav.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.08f, 0.12f, 0.98f);

            // 5 Tabs
            ui.NavBtnSanh = CreateNavTab(nav.transform, "🏠", "Sảnh", 0, out ui.NavIconSanh, out ui.NavLabelSanh);
            ui.NavBtnBoBai = CreateNavTab(nav.transform, "🃏", "Bộ bài", 1, out ui.NavIconBoBai, out ui.NavLabelBoBai);
            ui.NavBtnChienDau = CreateNavTab(nav.transform, "⚔", "Chiến đấu", 2, out ui.NavIconChienDau, out ui.NavLabelChienDau);
            ui.NavBtnCuaHang = CreateNavTab(nav.transform, "🛒", "Cửa hàng", 3, out ui.NavIconCuaHang, out ui.NavLabelCuaHang);
            ui.NavBtnDoi = CreateNavTab(nav.transform, "🛡", "Đội", 4, out ui.NavIconDoi, out ui.NavLabelDoi);
        }

        private static Button CreateNavTab(Transform parent, string icon, string label, int index, out Text outIcon, out Text outLabel)
        {
            GameObject tab = CreateUIGameObject($"NavTab_{index}", parent);
            RectTransform rect = tab.GetComponent<RectTransform>();
            float w = 1f / 5f;
            rect.anchorMin = new Vector2(index * w, 0f);
            rect.anchorMax = new Vector2((index + 1) * w, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Button btn = tab.AddComponent<Button>();

            // Icon
            Text ic = CreateText("Icon", tab.transform, icon, 24, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform icRect = ic.GetComponent<RectTransform>();
            icRect.anchorMin = new Vector2(0f, 0.35f);
            icRect.anchorMax = new Vector2(1f, 0.95f);
            icRect.offsetMin = Vector2.zero;
            icRect.offsetMax = Vector2.zero;
            outIcon = ic;

            // Label
            Text lb = CreateText("Label", tab.transform, label, 16, FontStyle.Normal, TextAnchor.MiddleCenter);
            RectTransform lbRect = lb.GetComponent<RectTransform>();
            lbRect.anchorMin = new Vector2(0f, 0.05f);
            lbRect.anchorMax = new Vector2(1f, 0.40f);
            lbRect.offsetMin = Vector2.zero;
            lbRect.offsetMax = Vector2.zero;
            outLabel = lb;

            return btn;
        }

        private static void SetupLobbyModals(Transform parent, FigmaMobileLobbyUI ui)
        {
            // Matchmaking Modal
            GameObject mm = CreateUIGameObject("MatchmakingModal", parent);
            StretchFull(mm.GetComponent<RectTransform>());
            Image mmBg = mm.AddComponent<Image>();
            mmBg.color = new Color(0f, 0f, 0f, 0.85f);

            GameObject mmCard = CreateUIGameObject("Card", mm.transform);
            RectTransform cRect = mmCard.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.1f, 0.38f);
            cRect.anchorMax = new Vector2(0.9f, 0.62f);
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;
            Image cBg = mmCard.AddComponent<Image>();
            cBg.color = new Color(0.08f, 0.12f, 0.20f, 0.98f);

            Text mmTxt = CreateText("StatusText", mmCard.transform, "Đang tìm trận...", 24, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(mmTxt.GetComponent<RectTransform>());
            ui.MatchmakingModal = mm;
            ui.MatchmakingStatusText = mmTxt;

            // Dialog Modal
            GameObject dg = CreateUIGameObject("DialogModal", parent);
            StretchFull(dg.GetComponent<RectTransform>());
            Image dgBg = dg.AddComponent<Image>();
            dgBg.color = new Color(0f, 0f, 0f, 0.85f);

            GameObject dgCard = CreateUIGameObject("Card", dg.transform);
            RectTransform dgcRect = dgCard.GetComponent<RectTransform>();
            dgcRect.anchorMin = new Vector2(0.1f, 0.35f);
            dgcRect.anchorMax = new Vector2(0.9f, 0.65f);
            dgcRect.offsetMin = Vector2.zero;
            dgcRect.offsetMax = Vector2.zero;
            Image dgcBg = dgCard.AddComponent<Image>();
            dgcBg.color = new Color(0.08f, 0.12f, 0.20f, 0.98f);

            Text title = CreateText("Title", dgCard.transform, "Thông báo", 26, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform tRect = title.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.05f, 0.70f);
            tRect.anchorMax = new Vector2(0.95f, 0.95f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            ui.DialogTitleText = title;

            Text content = CreateText("Content", dgCard.transform, "Nội dung...", 20, FontStyle.Normal, TextAnchor.MiddleCenter);
            RectTransform cntRect = content.GetComponent<RectTransform>();
            cntRect.anchorMin = new Vector2(0.05f, 0.30f);
            cntRect.anchorMax = new Vector2(0.95f, 0.70f);
            cntRect.offsetMin = Vector2.zero;
            cntRect.offsetMax = Vector2.zero;
            ui.DialogContentText = content;

            Button close = CreateStyledButton("CloseBtn", dgCard.transform, "Đóng", new Color(0.2f, 0.5f, 0.8f));
            RectTransform clRect = close.GetComponent<RectTransform>();
            clRect.anchorMin = new Vector2(0.25f, 0.08f);
            clRect.anchorMax = new Vector2(0.75f, 0.26f);
            clRect.offsetMin = Vector2.zero;
            clRect.offsetMax = Vector2.zero;
            ui.DialogCloseButton = close;
            ui.DialogModal = dg;
        }

        // ==========================================
        // SCREEN 04: CHUẨN BỊ ĐỘI HÌNH (PREP SCENE)
        // ==========================================
        [MenuItem("Tools/Antigravity/📱 Setup Screen 04 (Chuẩn bị đội hình)")]
        public static void SetupPrepScene()
        {
            var scene = EditorSceneManager.OpenScene(PrepScenePath, OpenSceneMode.Single);
            EnsureEventSystem();

            CleanOldObject("TeamSetupCanvas");
            CleanOldObject("LevelPreps");
            CleanOldObject("Levels");

            GameObject canvasObj = CreateCanvas("FigmaPrepCanvas", 1080, 1920);
            FigmaMobilePrepUI prepUI = canvasObj.AddComponent<FigmaMobilePrepUI>();

            // Root Dark BG
            GameObject bgObj = CreateUIGameObject("DarkBackground", canvasObj.transform);
            StretchFull(bgObj.GetComponent<RectTransform>());
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.04f, 0.06f, 0.09f, 1f);

            // 1. Top Match Bar
            SetupMatchTopBar(canvasObj.transform, prepUI, "CHUẨN BỊ", "00:18");

            // 2. Subheader & Synergies
            GameObject synBar = CreateUIGameObject("SynergyBar", canvasObj.transform);
            RectTransform sbRect = synBar.GetComponent<RectTransform>();
            sbRect.anchorMin = new Vector2(0.04f, 0.83f);
            sbRect.anchorMax = new Vector2(0.96f, 0.89f);
            sbRect.offsetMin = Vector2.zero;
            sbRect.offsetMax = Vector2.zero;

            Text prompt = CreateText("Prompt", synBar.transform, "⚙ Sắp xếp đội hình", 20, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform pRect = prompt.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0f, 0.5f);
            pRect.anchorMax = new Vector2(0.5f, 1f);
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;

            CreateBadge(synBar.transform, "🐉 Long tộc: 3", new Color(0.96f, 0.72f, 0.2f), new Vector2(0f, 0f), new Vector2(0.35f, 0.48f));
            CreateBadge(synBar.transform, "✨ Pháp sư: 2", new Color(0.75f, 0.45f, 0.95f), new Vector2(0.38f, 0f), new Vector2(0.70f, 0.48f));
            Text cap = CreateText("Cap", synBar.transform, "4 / 4", 20, FontStyle.Bold, TextAnchor.MiddleRight);
            RectTransform cRect = cap.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.75f, 0f);
            cRect.anchorMax = new Vector2(1f, 0.48f);
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;
            prepUI.CapacityText = cap;

            // 3. Battlefield Formation Area (2x3 Grid)
            GameObject board = CreateUIGameObject("BattlefieldGrid", canvasObj.transform);
            RectTransform bRect = board.GetComponent<RectTransform>();
            bRect.anchorMin = new Vector2(0.04f, 0.46f);
            bRect.anchorMax = new Vector2(0.96f, 0.82f);
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;
            Image bImg = board.AddComponent<Image>();
            bImg.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);

            Text hint = CreateText("Hint", board.transform, "Kéo thả thẻ để đổi vị trí trên sàn đấu", 16, FontStyle.Normal, TextAnchor.MiddleCenter);
            RectTransform hRect = hint.GetComponent<RectTransform>();
            hRect.anchorMin = new Vector2(0.05f, 0.93f);
            hRect.anchorMax = new Vector2(0.95f, 0.99f);
            hRect.offsetMin = Vector2.zero;
            hRect.offsetMax = Vector2.zero;
            hint.color = new Color(0.5f, 0.6f, 0.7f);

            // Opponent Grid Slots (Top 2x3)
            SetupGridHalf(board.transform, "OpponentGrid", new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.91f), true, null, null);

            // Allied Grid Slots (Bottom 2x3)
            prepUI.AlliedGridSlots = new Button[6];
            prepUI.SlotUnitNameTexts = new Text[6];
            SetupGridHalf(board.transform, "AlliedGrid", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.48f), false, prepUI.AlliedGridSlots, prepUI.SlotUnitNameTexts);

            // 4. Bench (Hàng chờ)
            GameObject bench = CreateUIGameObject("BenchSection", canvasObj.transform);
            RectTransform bnRect = bench.GetComponent<RectTransform>();
            bnRect.anchorMin = new Vector2(0.04f, 0.36f);
            bnRect.anchorMax = new Vector2(0.96f, 0.44f);
            bnRect.offsetMin = Vector2.zero;
            bnRect.offsetMax = Vector2.zero;

            Text bnTitle = CreateText("BenchTitle", bench.transform, "Hàng chờ: 3/5", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform bntRect = bnTitle.GetComponent<RectTransform>();
            bntRect.anchorMin = new Vector2(0f, 0.65f);
            bntRect.anchorMax = new Vector2(0.5f, 1f);
            bntRect.offsetMin = Vector2.zero;
            bntRect.offsetMax = Vector2.zero;
            prepUI.BenchCounterText = bnTitle;

            // 5 Bench slots
            prepUI.BenchSlots = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                float x1 = i * 0.20f;
                float x2 = (i + 1) * 0.20f - 0.02f;
                Button slot = CreateStyledButton($"BenchSlot_{i}", bench.transform, i < 3 ? "Tướng" : "+", new Color(0.10f, 0.15f, 0.22f), new Vector2(x1, 0f), new Vector2(x2, 0.60f));
                prepUI.BenchSlots[i] = slot;
            }

            // 5. Chiêu mộ (Hero Shop Pool)
            GameObject shop = CreateUIGameObject("HeroShop", canvasObj.transform);
            RectTransform shRect = shop.GetComponent<RectTransform>();
            shRect.anchorMin = new Vector2(0.04f, 0.11f);
            shRect.anchorMax = new Vector2(0.96f, 0.34f);
            shRect.offsetMin = Vector2.zero;
            shRect.offsetMax = Vector2.zero;
            Image shImg = shop.AddComponent<Image>();
            shImg.color = new Color(0.07f, 0.10f, 0.16f, 0.95f);

            // Shop controls header
            Text xpTxt = CreateText("XpText", shop.transform, "Cấp 6 · 12/32 XP", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform xptRect = xpTxt.GetComponent<RectTransform>();
            xptRect.anchorMin = new Vector2(0.03f, 0.78f);
            xptRect.anchorMax = new Vector2(0.40f, 0.96f);
            xptRect.offsetMin = Vector2.zero;
            xptRect.offsetMax = Vector2.zero;
            prepUI.LevelXpText = xpTxt;

            prepUI.BuyXpButton = CreateStyledButton("BuyXpBtn", shop.transform, "Mua XP (4)", new Color(0.18f, 0.35f, 0.55f), new Vector2(0.42f, 0.78f), new Vector2(0.70f, 0.96f));
            prepUI.RerollShopButton = CreateStyledButton("RerollBtn", shop.transform, "Làm mới (2)", new Color(0.2f, 0.4f, 0.3f), new Vector2(0.72f, 0.78f), new Vector2(0.97f, 0.96f));

            // 4 Shop Cards
            prepUI.ShopCardObjects = new GameObject[4];
            prepUI.ShopBuyButtons = new Button[4];
            prepUI.ShopUnitNameTexts = new Text[4];
            prepUI.ShopUnitCostTexts = new Text[4];

            string[] defaultNames = new string[] { "Thiên Long", "Kiếm sĩ", "Nguyệt sư", "Cổ thụ" };
            string[] defaultCosts = new string[] { "3 Vàng", "2 Vàng", "3 Vàng", "1 Vàng" };
            string[] defaultSprites = new string[] { CardThienLongPath, CardKiemSiPath, CardNguyetSuPath, CardCoThuPath };

            for (int i = 0; i < 4; i++)
            {
                float x1 = i * 0.25f + 0.01f;
                float x2 = (i + 1) * 0.25f - 0.01f;
                GameObject cObj = CreateShopCard(shop.transform, defaultNames[i], defaultCosts[i], defaultSprites[i], new Vector2(x1, 0.05f), new Vector2(x2, 0.72f), out Button buyBtn, out Text nameText, out Text costText);
                prepUI.ShopCardObjects[i] = cObj;
                prepUI.ShopBuyButtons[i] = buyBtn;
                prepUI.ShopUnitNameTexts[i] = nameText;
                prepUI.ShopUnitCostTexts[i] = costText;
            }

            // 6. Bottom Dock
            GameObject dock = CreateUIGameObject("BottomDock", canvasObj.transform);
            RectTransform dkRect = dock.GetComponent<RectTransform>();
            dkRect.anchorMin = new Vector2(0f, 0f);
            dkRect.anchorMax = new Vector2(1f, 0.10f);
            dkRect.offsetMin = Vector2.zero;
            dkRect.offsetMax = Vector2.zero;
            Image dkImg = dock.AddComponent<Image>();
            dkImg.color = new Color(0.05f, 0.07f, 0.12f, 0.98f);

            Text goldTxt = CreateText("Gold", dock.transform, "🪙 18", 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform gtRect = goldTxt.GetComponent<RectTransform>();
            gtRect.anchorMin = new Vector2(0.06f, 0.45f);
            gtRect.anchorMax = new Vector2(0.40f, 0.90f);
            gtRect.offsetMin = Vector2.zero;
            gtRect.offsetMax = Vector2.zero;
            goldTxt.color = new Color(0.96f, 0.72f, 0.2f);
            prepUI.GoldText = goldTxt;

            Text intTxt = CreateText("Interest", dock.transform, "Dự đoán +5 vàng", 16, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform itRect = intTxt.GetComponent<RectTransform>();
            itRect.anchorMin = new Vector2(0.06f, 0.10f);
            itRect.anchorMax = new Vector2(0.40f, 0.45f);
            itRect.offsetMin = Vector2.zero;
            itRect.offsetMax = Vector2.zero;
            intTxt.color = new Color(0.6f, 0.7f, 0.8f);
            prepUI.InterestText = intTxt;

            // Ready Button (Big glowing button)
            Button rdyBtn = CreateStyledButton("ReadyBtn", dock.transform, "SẴN SÀNG", new Color(0.95f, 0.68f, 0.18f));
            RectTransform rbRect = rdyBtn.GetComponent<RectTransform>();
            rbRect.anchorMin = new Vector2(0.50f, 0.15f);
            rbRect.anchorMax = new Vector2(0.96f, 0.85f);
            rbRect.offsetMin = Vector2.zero;
            rbRect.offsetMax = Vector2.zero;
            Text rbText = rdyBtn.GetComponentInChildren<Text>();
            rbText.fontSize = 26;
            rbText.color = new Color(0.1f, 0.08f, 0.02f);
            prepUI.ReadyButton = rdyBtn;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[FigmaSetup] -> Đã lưu PrepScene (Screen 04)!");
        }

        // ==========================================
        // SCREEN 05: GIAO CHIẾN (COMBAT SCENE)
        // ==========================================
        [MenuItem("Tools/Antigravity/📱 Setup Screen 05 (Giao chiến)")]
        public static void SetupCombatScene()
        {
            var scene = EditorSceneManager.OpenScene(CombatScenePath, OpenSceneMode.Single);
            EnsureEventSystem();

            CleanOldObject("CombatHUDCanvas");
            CleanOldObject("CombatBackgroundButtons");
            CleanOldObject("Level1");

            GameObject canvasObj = CreateCanvas("FigmaCombatCanvas", 1080, 1920);
            FigmaMobileCombatUI combatUI = canvasObj.AddComponent<FigmaMobileCombatUI>();

            // Root Dark BG
            GameObject bgObj = CreateUIGameObject("DarkBackground", canvasObj.transform);
            StretchFull(bgObj.GetComponent<RectTransform>());
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.04f, 0.06f, 0.09f, 1f);

            // 1. Top Match Bar
            SetupCombatTopBar(canvasObj.transform, combatUI);

            // 2. Subheader & Synergies
            GameObject synBar = CreateUIGameObject("SynergyBar", canvasObj.transform);
            RectTransform sbRect = synBar.GetComponent<RectTransform>();
            sbRect.anchorMin = new Vector2(0.04f, 0.83f);
            sbRect.anchorMax = new Vector2(0.96f, 0.89f);
            sbRect.offsetMin = Vector2.zero;
            sbRect.offsetMax = Vector2.zero;

            Text autoTxt = CreateText("AutoTxt", synBar.transform, "✨ Tự động chiến đấu", 20, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform atRect = autoTxt.GetComponent<RectTransform>();
            atRect.anchorMin = new Vector2(0f, 0.5f);
            atRect.anchorMax = new Vector2(0.5f, 1f);
            atRect.offsetMin = Vector2.zero;
            atRect.offsetMax = Vector2.zero;

            CreateBadge(synBar.transform, "🐉 Long tộc: 3", new Color(0.96f, 0.72f, 0.2f), new Vector2(0f, 0f), new Vector2(0.35f, 0.48f));
            CreateBadge(synBar.transform, "✨ Pháp sư: 2", new Color(0.75f, 0.45f, 0.95f), new Vector2(0.38f, 0f), new Vector2(0.70f, 0.48f));
            Text cap = CreateText("Cap", synBar.transform, "4 / 4", 20, FontStyle.Bold, TextAnchor.MiddleRight);
            RectTransform cRect = cap.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.75f, 0f);
            cRect.anchorMax = new Vector2(1f, 0.48f);
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;

            // 3. Battlefield Area with Combat Action
            GameObject arena = CreateUIGameObject("BattleArena", canvasObj.transform);
            RectTransform arRect = arena.GetComponent<RectTransform>();
            arRect.anchorMin = new Vector2(0.04f, 0.38f);
            arRect.anchorMax = new Vector2(0.96f, 0.82f);
            arRect.offsetMin = Vector2.zero;
            arRect.offsetMax = Vector2.zero;
            Image arImg = arena.AddComponent<Image>();
            arImg.color = new Color(0.06f, 0.08f, 0.13f, 0.95f);

            // Units on grid
            SetupCombatArenaUnits(arena.transform, combatUI);

            // Floating Damage Text
            Text dmgTxt = CreateText("FloatingDmg", arena.transform, "-248", 34, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform dtRect = dmgTxt.GetComponent<RectTransform>();
            dtRect.anchorMin = new Vector2(0.4f, 0.55f);
            dtRect.anchorMax = new Vector2(0.6f, 0.65f);
            dtRect.offsetMin = Vector2.zero;
            dtRect.offsetMax = Vector2.zero;
            dmgTxt.color = new Color(1f, 0.85f, 0.2f);
            combatUI.FloatingDamageText = dmgTxt;

            // Lightning attack beam
            GameObject lineObj = CreateUIGameObject("LightningLine", arena.transform);
            RectTransform lRect = lineObj.GetComponent<RectTransform>();
            lRect.anchorMin = new Vector2(0.25f, 0.30f);
            lRect.anchorMax = new Vector2(0.75f, 0.70f);
            lRect.offsetMin = Vector2.zero;
            lRect.offsetMax = Vector2.zero;
            Image lineImg = lineObj.AddComponent<Image>();
            lineImg.color = new Color(0f, 0.95f, 1f, 0.8f);
            combatUI.LightningLineRect = lRect;

            // 4. Action notification ticker
            Text ticker = CreateText("Ticker", canvasObj.transform, "TỰ ĐỘNG TIẾN CÔNG (+1)", 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform tkRect = ticker.GetComponent<RectTransform>();
            tkRect.anchorMin = new Vector2(0.2f, 0.33f);
            tkRect.anchorMax = new Vector2(0.8f, 0.37f);
            tkRect.offsetMin = Vector2.zero;
            tkRect.offsetMax = Vector2.zero;
            ticker.color = new Color(0.3f, 0.85f, 1f);

            // 5. Skill Announcement Banner
            GameObject skillBanner = CreateUIGameObject("SkillBanner", canvasObj.transform);
            RectTransform skRect = skillBanner.GetComponent<RectTransform>();
            skRect.anchorMin = new Vector2(0.04f, 0.22f);
            skRect.anchorMax = new Vector2(0.96f, 0.32f);
            skRect.offsetMin = Vector2.zero;
            skRect.offsetMax = Vector2.zero;
            Image skImg = skillBanner.AddComponent<Image>();
            skImg.color = new Color(0.10f, 0.16f, 0.28f, 0.95f);

            Text skTitle = CreateText("Title", skillBanner.transform, "⚡ Thiên Long tung Lôi kích", 24, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform sktRect = skTitle.GetComponent<RectTransform>();
            sktRect.anchorMin = new Vector2(0.05f, 0.50f);
            sktRect.anchorMax = new Vector2(0.95f, 0.90f);
            sktRect.offsetMin = Vector2.zero;
            sktRect.offsetMax = Vector2.zero;
            skTitle.color = new Color(0.2f, 0.9f, 1f);

            Text skDesc = CreateText("Desc", skillBanner.transform, "Gây 348 sát thương lên hàng sau", 18, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform skdRect = skDesc.GetComponent<RectTransform>();
            skdRect.anchorMin = new Vector2(0.05f, 0.10f);
            skdRect.anchorMax = new Vector2(0.95f, 0.50f);
            skdRect.offsetMin = Vector2.zero;
            skdRect.offsetMax = Vector2.zero;
            skDesc.color = new Color(0.8f, 0.9f, 1f);

            combatUI.SkillBannerObject = skillBanner;
            combatUI.SkillBannerTitleText = skTitle;
            combatUI.SkillBannerDescText = skDesc;

            // 6. Tactical Spells Dock (Ấn chú chiến thuật)
            GameObject spellsDock = CreateUIGameObject("TacticalSpellsDock", canvasObj.transform);
            RectTransform spdRect = spellsDock.GetComponent<RectTransform>();
            spdRect.anchorMin = new Vector2(0.04f, 0.02f);
            spdRect.anchorMax = new Vector2(0.96f, 0.20f);
            spdRect.offsetMin = Vector2.zero;
            spdRect.offsetMax = Vector2.zero;
            Image spdImg = spellsDock.AddComponent<Image>();
            spdImg.color = new Color(0.06f, 0.09f, 0.14f, 0.98f);

            Text spTitle = CreateText("SpTitle", spellsDock.transform, "Ấn chú chiến thuật", 20, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform sptRect = spTitle.GetComponent<RectTransform>();
            sptRect.anchorMin = new Vector2(0.04f, 0.78f);
            sptRect.anchorMax = new Vector2(0.6f, 0.96f);
            sptRect.offsetMin = Vector2.zero;
            sptRect.offsetMax = Vector2.zero;

            Text spAvail = CreateText("SpAvail", spellsDock.transform, "3/3 khả dụng", 16, FontStyle.Normal, TextAnchor.MiddleRight);
            RectTransform spaRect = spAvail.GetComponent<RectTransform>();
            spaRect.anchorMin = new Vector2(0.6f, 0.78f);
            spaRect.anchorMax = new Vector2(0.96f, 0.96f);
            spaRect.offsetMin = Vector2.zero;
            spaRect.offsetMax = Vector2.zero;
            spAvail.color = new Color(0.3f, 0.85f, 1f);

            // 3 Spell buttons
            combatUI.SpellLightningButton = CreateSpellButton(spellsDock.transform, "Lôi kích", SpellLoiKichPath, new Vector2(0.04f, 0.15f), new Vector2(0.32f, 0.74f), out combatUI.SpellLightningUsesText);
            combatUI.SpellBarrierButton = CreateSpellButton(spellsDock.transform, "Kết giới", SpellKetGioiPath, new Vector2(0.36f, 0.15f), new Vector2(0.64f, 0.74f), out combatUI.SpellBarrierUsesText);
            combatUI.SpellHealButton = CreateSpellButton(spellsDock.transform, "Hồi phục", SpellHoiPhucPath, new Vector2(0.68f, 0.15f), new Vector2(0.96f, 0.74f), out combatUI.SpellHealUsesText);

            // 7. Results Modal
            SetupCombatResultModal(canvasObj.transform, combatUI);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[FigmaSetup] -> Đã lưu CombatScene (Screen 05)!");
        }

        private static void SetupCombatTopBar(Transform parent, FigmaMobileCombatUI ui)
        {
            GameObject header = CreateUIGameObject("TopMatchBar", parent);
            RectTransform rect = header.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.90f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = header.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);

            // Player Avatar & HP (Left)
            GameObject pAvObj = CreateUIGameObject("PlayerAvatar", header.transform);
            RectTransform pavRect = pAvObj.GetComponent<RectTransform>();
            pavRect.anchorMin = new Vector2(0.04f, 0.15f);
            pavRect.anchorMax = new Vector2(0.18f, 0.85f);
            pavRect.offsetMin = Vector2.zero;
            pavRect.offsetMax = Vector2.zero;
            Image pavImg = pAvObj.AddComponent<Image>();
            Sprite pavSp = AssetDatabase.LoadAssetAtPath<Sprite>(AvatarKaizenPath);
            if (pavSp != null) pavImg.sprite = pavSp;
            else pavImg.color = new Color(0.2f, 0.6f, 0.9f);

            Text pName = CreateText("Kaizen", header.transform, "Kaizen", 20, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform pnRect = pName.GetComponent<RectTransform>();
            pnRect.anchorMin = new Vector2(0.20f, 0.50f);
            pnRect.anchorMax = new Vector2(0.40f, 0.85f);
            pnRect.offsetMin = Vector2.zero;
            pnRect.offsetMax = Vector2.zero;

            Text pHp = CreateText("PlayerHp", header.transform, "💚 92", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform phpRect = pHp.GetComponent<RectTransform>();
            phpRect.anchorMin = new Vector2(0.20f, 0.15f);
            phpRect.anchorMax = new Vector2(0.40f, 0.50f);
            phpRect.offsetMin = Vector2.zero;
            phpRect.offsetMax = Vector2.zero;
            pHp.color = new Color(0.2f, 0.85f, 0.4f);
            ui.PlayerHpText = pHp;

            // Center Match Status
            Text rTxt = CreateText("Round", header.transform, "VÒNG 3-2\nGIAO CHIẾN", 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform rtRect = rTxt.GetComponent<RectTransform>();
            rtRect.anchorMin = new Vector2(0.38f, 0.45f);
            rtRect.anchorMax = new Vector2(0.62f, 0.90f);
            rtRect.offsetMin = Vector2.zero;
            rtRect.offsetMax = Vector2.zero;
            rTxt.color = new Color(0.96f, 0.72f, 0.2f);
            ui.RoundText = rTxt;

            Text timer = CreateText("Timer", header.transform, "00:12", 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform trRect = timer.GetComponent<RectTransform>();
            trRect.anchorMin = new Vector2(0.38f, 0.10f);
            trRect.anchorMax = new Vector2(0.62f, 0.45f);
            trRect.offsetMin = Vector2.zero;
            trRect.offsetMax = Vector2.zero;
            ui.TimerText = timer;

            // Opponent Avatar & HP (Right)
            GameObject oAvObj = CreateUIGameObject("OpponentAvatar", header.transform);
            RectTransform oavRect = oAvObj.GetComponent<RectTransform>();
            oavRect.anchorMin = new Vector2(0.82f, 0.15f);
            oavRect.anchorMax = new Vector2(0.96f, 0.85f);
            oavRect.offsetMin = Vector2.zero;
            oavRect.offsetMax = Vector2.zero;
            Image oavImg = oAvObj.AddComponent<Image>();
            Sprite oavSp = AssetDatabase.LoadAssetAtPath<Sprite>(AvatarVaruPath);
            if (oavSp != null) oavImg.sprite = oavSp;
            else oavImg.color = new Color(0.9f, 0.3f, 0.3f);

            Text oName = CreateText("Varu", header.transform, "Varu", 20, FontStyle.Bold, TextAnchor.MiddleRight);
            RectTransform onRect = oName.GetComponent<RectTransform>();
            onRect.anchorMin = new Vector2(0.60f, 0.50f);
            onRect.anchorMax = new Vector2(0.80f, 0.85f);
            onRect.offsetMin = Vector2.zero;
            onRect.offsetMax = Vector2.zero;

            Text oHp = CreateText("OpponentHp", header.transform, "💚 76", 18, FontStyle.Bold, TextAnchor.MiddleRight);
            RectTransform ohpRect = oHp.GetComponent<RectTransform>();
            ohpRect.anchorMin = new Vector2(0.60f, 0.15f);
            ohpRect.anchorMax = new Vector2(0.80f, 0.50f);
            ohpRect.offsetMin = Vector2.zero;
            ohpRect.offsetMax = Vector2.zero;
            oHp.color = new Color(0.9f, 0.4f, 0.4f);
            ui.OpponentHpText = oHp;
        }

        private static void SetupMatchTopBar(Transform parent, FigmaMobilePrepUI ui, string phase, string defaultTimer)
        {
            GameObject header = CreateUIGameObject("TopMatchBar", parent);
            RectTransform rect = header.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.90f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = header.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);

            // Player Avatar (Left)
            GameObject pAvObj = CreateUIGameObject("PlayerAvatar", header.transform);
            RectTransform pavRect = pAvObj.GetComponent<RectTransform>();
            pavRect.anchorMin = new Vector2(0.04f, 0.15f);
            pavRect.anchorMax = new Vector2(0.18f, 0.85f);
            pavRect.offsetMin = Vector2.zero;
            pavRect.offsetMax = Vector2.zero;
            Image pavImg = pAvObj.AddComponent<Image>();
            Sprite pavSp = AssetDatabase.LoadAssetAtPath<Sprite>(AvatarKaizenPath);
            if (pavSp != null) pavImg.sprite = pavSp;
            else pavImg.color = new Color(0.2f, 0.6f, 0.9f);

            Text pName = CreateText("Kaizen", header.transform, "Kaizen", 20, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform pnRect = pName.GetComponent<RectTransform>();
            pnRect.anchorMin = new Vector2(0.20f, 0.50f);
            pnRect.anchorMax = new Vector2(0.40f, 0.85f);
            pnRect.offsetMin = Vector2.zero;
            pnRect.offsetMax = Vector2.zero;

            Text pHp = CreateText("PlayerHp", header.transform, "💚 92", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform phpRect = pHp.GetComponent<RectTransform>();
            phpRect.anchorMin = new Vector2(0.20f, 0.15f);
            phpRect.anchorMax = new Vector2(0.40f, 0.50f);
            phpRect.offsetMin = Vector2.zero;
            phpRect.offsetMax = Vector2.zero;
            pHp.color = new Color(0.2f, 0.85f, 0.4f);
            ui.PlayerHpText = pHp;

            // Center Match Status
            Text rTxt = CreateText("Round", header.transform, $"VÒNG 3-2\n{phase}", 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform rtRect = rTxt.GetComponent<RectTransform>();
            rtRect.anchorMin = new Vector2(0.38f, 0.45f);
            rtRect.anchorMax = new Vector2(0.62f, 0.90f);
            rtRect.offsetMin = Vector2.zero;
            rtRect.offsetMax = Vector2.zero;
            rTxt.color = new Color(0.96f, 0.72f, 0.2f);
            ui.RoundText = rTxt;

            Text timer = CreateText("Timer", header.transform, defaultTimer, 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform trRect = timer.GetComponent<RectTransform>();
            trRect.anchorMin = new Vector2(0.38f, 0.10f);
            trRect.anchorMax = new Vector2(0.62f, 0.45f);
            trRect.offsetMin = Vector2.zero;
            trRect.offsetMax = Vector2.zero;
            ui.TimerText = timer;

            // Opponent Avatar (Right)
            GameObject oAvObj = CreateUIGameObject("OpponentAvatar", header.transform);
            RectTransform oavRect = oAvObj.GetComponent<RectTransform>();
            oavRect.anchorMin = new Vector2(0.82f, 0.15f);
            oavRect.anchorMax = new Vector2(0.96f, 0.85f);
            oavRect.offsetMin = Vector2.zero;
            oavRect.offsetMax = Vector2.zero;
            Image oavImg = oAvObj.AddComponent<Image>();
            Sprite oavSp = AssetDatabase.LoadAssetAtPath<Sprite>(AvatarVaruPath);
            if (oavSp != null) oavImg.sprite = oavSp;
            else oavImg.color = new Color(0.9f, 0.3f, 0.3f);

            Text oName = CreateText("Varu", header.transform, "Varu", 20, FontStyle.Bold, TextAnchor.MiddleRight);
            RectTransform onRect = oName.GetComponent<RectTransform>();
            onRect.anchorMin = new Vector2(0.60f, 0.50f);
            onRect.anchorMax = new Vector2(0.80f, 0.85f);
            onRect.offsetMin = Vector2.zero;
            onRect.offsetMax = Vector2.zero;

            Text oHp = CreateText("OpponentHp", header.transform, "💚 76", 18, FontStyle.Bold, TextAnchor.MiddleRight);
            RectTransform ohpRect = oHp.GetComponent<RectTransform>();
            ohpRect.anchorMin = new Vector2(0.60f, 0.15f);
            ohpRect.anchorMax = new Vector2(0.80f, 0.50f);
            ohpRect.offsetMin = Vector2.zero;
            ohpRect.offsetMax = Vector2.zero;
            oHp.color = new Color(0.9f, 0.4f, 0.4f);
            ui.OpponentHpText = oHp;
        }

        private static void SetupGridHalf(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, bool isOpponent, Button[] btnArray, Text[] nameArray)
        {
            GameObject half = CreateUIGameObject(name, parent);
            RectTransform hRect = half.GetComponent<RectTransform>();
            hRect.anchorMin = anchorMin;
            hRect.anchorMax = anchorMax;
            hRect.offsetMin = Vector2.zero;
            hRect.offsetMax = Vector2.zero;

            string[] alliedDefault = new string[] { "Thiên Long", "Kiếm sĩ", "Nguyệt sư", "Cổ thụ", "", "" };
            string[] oppDefault = new string[] { "Đao Phủ", "Hắc Long", "Quỷ Lôi", "", "", "" };

            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    float x1 = c * 0.333f + 0.02f;
                    float x2 = (c + 1) * 0.333f - 0.02f;
                    float y1 = (1 - r) * 0.5f + 0.04f;
                    float y2 = (2 - r) * 0.5f - 0.04f;

                    string unitName = isOpponent ? oppDefault[idx] : alliedDefault[idx];
                    Color cellColor = isOpponent ? new Color(0.18f, 0.10f, 0.14f, 0.8f) : new Color(0.10f, 0.16f, 0.25f, 0.85f);

                    GameObject cell = CreateUIGameObject($"Slot_{idx}", half.transform);
                    RectTransform clRect = cell.GetComponent<RectTransform>();
                    clRect.anchorMin = new Vector2(x1, y1);
                    clRect.anchorMax = new Vector2(x2, y2);
                    clRect.offsetMin = Vector2.zero;
                    clRect.offsetMax = Vector2.zero;

                    Image cImg = cell.AddComponent<Image>();
                    cImg.color = cellColor;

                    Button btn = cell.AddComponent<Button>();
                    if (btnArray != null && idx < btnArray.Length) btnArray[idx] = btn;

                    Text txt = CreateText("UnitName", cell.transform, unitName, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
                    StretchFull(txt.GetComponent<RectTransform>());
                    txt.color = isOpponent ? new Color(1f, 0.6f, 0.6f) : Color.white;
                    if (nameArray != null && idx < nameArray.Length) nameArray[idx] = txt;
                }
            }
        }

        private static void SetupCombatArenaUnits(Transform parent, FigmaMobileCombatUI ui)
        {
            // Allied units (Bottom)
            string[] alliedUnits = new string[] { "Thiên Long", "Kiếm sĩ", "Nguyệt sư", "Cổ thụ" };
            string[] alliedSprites = new string[] { CardThienLongPath, CardKiemSiPath, CardNguyetSuPath, CardCoThuPath };

            for (int i = 0; i < 4; i++)
            {
                float x1 = (i % 2) * 0.40f + 0.10f;
                float x2 = x1 + 0.38f;
                float y1 = (i / 2) * 0.20f + 0.08f;
                float y2 = y1 + 0.18f;

                CreateArenaUnit(parent, alliedUnits[i], alliedSprites[i], true, new Vector2(x1, y1), new Vector2(x2, y2));
            }

            // Opponent units (Top)
            string[] enemyUnits = new string[] { "Varu Shadow", "Hắc Kiếm", "Quỷ Lôi", "Đao Phủ" };
            for (int i = 0; i < 4; i++)
            {
                float x1 = (i % 2) * 0.40f + 0.10f;
                float x2 = x1 + 0.38f;
                float y1 = 0.90f - ((i / 2) * 0.20f + 0.18f);
                float y2 = y1 + 0.18f;

                CreateArenaUnit(parent, enemyUnits[i], CardKiemSiPath, false, new Vector2(x1, y1), new Vector2(x2, y2));
            }
        }

        private static void CreateArenaUnit(Transform parent, string name, string spritePath, bool isAllied, Vector2 aMin, Vector2 aMax)
        {
            GameObject uObj = CreateUIGameObject($"Unit_{name}", parent);
            RectTransform uRect = uObj.GetComponent<RectTransform>();
            uRect.anchorMin = aMin;
            uRect.anchorMax = aMax;
            uRect.offsetMin = Vector2.zero;
            uRect.offsetMax = Vector2.zero;

            Image uBg = uObj.AddComponent<Image>();
            uBg.color = isAllied ? new Color(0.12f, 0.20f, 0.32f, 0.9f) : new Color(0.25f, 0.10f, 0.12f, 0.9f);

            // Portrait
            GameObject pObj = CreateUIGameObject("Portrait", uObj.transform);
            RectTransform pRect = pObj.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.05f, 0.25f);
            pRect.anchorMax = new Vector2(0.45f, 0.95f);
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;
            Image pImg = pObj.AddComponent<Image>();
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null) pImg.sprite = sp;

            // Name
            Text nTxt = CreateText("Name", uObj.transform, name, 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform nRect = nTxt.GetComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0.48f, 0.55f);
            nRect.anchorMax = new Vector2(0.98f, 0.95f);
            nRect.offsetMin = Vector2.zero;
            nRect.offsetMax = Vector2.zero;

            // HP bar
            GameObject hpBar = CreateUIGameObject("HpBar", uObj.transform);
            RectTransform hpRect = hpBar.GetComponent<RectTransform>();
            hpRect.anchorMin = new Vector2(0.05f, 0.05f);
            hpRect.anchorMax = new Vector2(0.95f, 0.20f);
            hpRect.offsetMin = Vector2.zero;
            hpRect.offsetMax = Vector2.zero;
            Image hpBg = hpBar.AddComponent<Image>();
            hpBg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

            GameObject hpFill = CreateUIGameObject("Fill", hpBar.transform);
            RectTransform hpfRect = hpFill.GetComponent<RectTransform>();
            hpfRect.anchorMin = new Vector2(0f, 0f);
            hpfRect.anchorMax = new Vector2(0.85f, 1f);
            hpfRect.offsetMin = Vector2.zero;
            hpfRect.offsetMax = Vector2.zero;
            Image hpfImg = hpFill.AddComponent<Image>();
            hpfImg.color = isAllied ? new Color(0.2f, 0.85f, 0.4f) : new Color(0.9f, 0.3f, 0.3f);
        }

        private static Button CreateSpellButton(Transform parent, string label, string spritePath, Vector2 aMin, Vector2 aMax, out Text outUses)
        {
            GameObject spObj = CreateUIGameObject($"Spell_{label}", parent);
            RectTransform rect = spObj.GetComponent<RectTransform>();
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = spObj.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.15f, 0.24f, 0.95f);
            Button btn = spObj.AddComponent<Button>();

            // Icon
            GameObject icObj = CreateUIGameObject("Icon", spObj.transform);
            RectTransform icRect = icObj.GetComponent<RectTransform>();
            icRect.anchorMin = new Vector2(0.1f, 0.35f);
            icRect.anchorMax = new Vector2(0.9f, 0.92f);
            icRect.offsetMin = Vector2.zero;
            icRect.offsetMax = Vector2.zero;
            Image icImg = icObj.AddComponent<Image>();
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null) icImg.sprite = sp;

            // Name
            Text lb = CreateText("Label", spObj.transform, label, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform lRect = lb.GetComponent<RectTransform>();
            lRect.anchorMin = new Vector2(0f, 0.05f);
            lRect.anchorMax = new Vector2(1f, 0.32f);
            lRect.offsetMin = Vector2.zero;
            lRect.offsetMax = Vector2.zero;
            outUses = lb;

            return btn;
        }

        private static void SetupCombatResultModal(Transform parent, FigmaMobileCombatUI ui)
        {
            GameObject modal = CreateUIGameObject("ResultModal", parent);
            StretchFull(modal.GetComponent<RectTransform>());
            Image mBg = modal.AddComponent<Image>();
            mBg.color = new Color(0f, 0f, 0f, 0.88f);

            GameObject card = CreateUIGameObject("ResultCard", modal.transform);
            RectTransform cRect = card.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.08f, 0.30f);
            cRect.anchorMax = new Vector2(0.92f, 0.70f);
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;
            Image cBg = card.AddComponent<Image>();
            cBg.color = new Color(0.08f, 0.12f, 0.20f, 0.98f);

            Text title = CreateText("Title", card.transform, "🏆 CHIẾN THẮNG!", 34, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform tRect = title.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.05f, 0.75f);
            tRect.anchorMax = new Vector2(0.95f, 0.95f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            title.color = new Color(0.96f, 0.72f, 0.2f);
            ui.ResultTitleText = title;

            Text desc = CreateText("Desc", card.transform, "Bạn đã chiến thắng Vòng 3-2!\nNhận thưởng: +5 Vàng", 22, FontStyle.Normal, TextAnchor.MiddleCenter);
            RectTransform dRect = desc.GetComponent<RectTransform>();
            dRect.anchorMin = new Vector2(0.05f, 0.40f);
            dRect.anchorMax = new Vector2(0.95f, 0.70f);
            dRect.offsetMin = Vector2.zero;
            dRect.offsetMax = Vector2.zero;
            ui.ResultDescText = desc;

            Button nextBtn = CreateStyledButton("NextBtn", card.transform, "VÒNG KẾ TIẾP", new Color(0.95f, 0.68f, 0.18f));
            RectTransform nbRect = nextBtn.GetComponent<RectTransform>();
            nbRect.anchorMin = new Vector2(0.10f, 0.22f);
            nbRect.anchorMax = new Vector2(0.90f, 0.38f);
            nbRect.offsetMin = Vector2.zero;
            nbRect.offsetMax = Vector2.zero;
            Text nbt = nextBtn.GetComponentInChildren<Text>();
            nbt.fontSize = 24;
            nbt.color = new Color(0.1f, 0.08f, 0.02f);
            ui.NextRoundButton = nextBtn;

            Button lobbyBtn = CreateStyledButton("LobbyBtn", card.transform, "VỀ SẢNH", new Color(0.15f, 0.25f, 0.38f));
            RectTransform lbRect = lobbyBtn.GetComponent<RectTransform>();
            lbRect.anchorMin = new Vector2(0.10f, 0.06f);
            lbRect.anchorMax = new Vector2(0.90f, 0.18f);
            lbRect.offsetMin = Vector2.zero;
            lbRect.offsetMax = Vector2.zero;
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

        private static GameObject CreateUIGameObject(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj;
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
            return text;
        }

        private static Button CreateStyledButton(string name, Transform parent, string label, Color bgColor, Vector2? aMin = null, Vector2? aMax = null)
        {
            GameObject btnObj = CreateUIGameObject(name, parent);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            if (aMin.HasValue && aMax.HasValue)
            {
                rect.anchorMin = aMin.Value;
                rect.anchorMax = aMax.Value;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;
            Button btn = btnObj.AddComponent<Button>();

            Text txt = CreateText("Label", btnObj.transform, label, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(txt.GetComponent<RectTransform>());

            return btn;
        }

        private static GameObject CreateBadge(Transform parent, string content, Color color, Vector2 aMin, Vector2 aMax)
        {
            GameObject obj = CreateUIGameObject("Badge", parent);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = obj.AddComponent<Image>();
            bg.color = new Color(color.r * 0.2f, color.g * 0.2f, color.b * 0.2f, 0.9f);

            Text txt = CreateText("Text", obj.transform, content, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(txt.GetComponent<RectTransform>());
            txt.color = color;

            return obj;
        }

        private static GameObject CreateQuestRow(Transform parent, string icon, string title, string desc, string btnText, Vector2 aMin, Vector2 aMax)
        {
            GameObject row = CreateUIGameObject($"QuestRow_{title}", parent);
            RectTransform rect = row.GetComponent<RectTransform>();
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = row.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.14f, 0.22f, 0.9f);

            Text ic = CreateText("Icon", row.transform, icon, 24, FontStyle.Normal, TextAnchor.MiddleCenter);
            RectTransform icRect = ic.GetComponent<RectTransform>();
            icRect.anchorMin = new Vector2(0.02f, 0.1f);
            icRect.anchorMax = new Vector2(0.14f, 0.9f);
            icRect.offsetMin = Vector2.zero;
            icRect.offsetMax = Vector2.zero;

            Text tTxt = CreateText("Title", row.transform, title, 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform ttRect = tTxt.GetComponent<RectTransform>();
            ttRect.anchorMin = new Vector2(0.16f, 0.45f);
            ttRect.anchorMax = new Vector2(0.68f, 0.9f);
            ttRect.offsetMin = Vector2.zero;
            ttRect.offsetMax = Vector2.zero;

            Text dTxt = CreateText("Desc", row.transform, desc, 14, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform dtRect = dTxt.GetComponent<RectTransform>();
            dtRect.anchorMin = new Vector2(0.16f, 0.05f);
            dtRect.anchorMax = new Vector2(0.68f, 0.45f);
            dtRect.offsetMin = Vector2.zero;
            dtRect.offsetMax = Vector2.zero;
            dTxt.color = new Color(0.6f, 0.7f, 0.8f);

            CreateStyledButton("Btn", row.transform, btnText, new Color(0.15f, 0.4f, 0.6f), new Vector2(0.72f, 0.18f), new Vector2(0.96f, 0.82f));
            return row;
        }

        private static void CreateCollectionCard(Transform parent, string name, string atk, string hp, string spritePath, Color accentColor, Vector2 aMin, Vector2 aMax)
        {
            GameObject card = CreateUIGameObject($"Card_{name}", parent);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = card.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.18f, 0.95f);

            // Card Art
            GameObject art = CreateUIGameObject("Art", card.transform);
            RectTransform artRect = art.GetComponent<RectTransform>();
            artRect.anchorMin = new Vector2(0.05f, 0.28f);
            artRect.anchorMax = new Vector2(0.95f, 0.95f);
            artRect.offsetMin = Vector2.zero;
            artRect.offsetMax = Vector2.zero;
            Image artImg = art.AddComponent<Image>();
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null) artImg.sprite = sp;

            // Name
            Text nTxt = CreateText("Name", card.transform, name, 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform nRect = nTxt.GetComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0.05f, 0.16f);
            nRect.anchorMax = new Vector2(0.95f, 0.28f);
            nRect.offsetMin = Vector2.zero;
            nRect.offsetMax = Vector2.zero;
            nTxt.color = accentColor;

            // Stats: CÔNG & HP
            Text stats = CreateText("Stats", card.transform, $"CÔNG {atk}   HP {hp}", 14, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform sRect = stats.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.05f, 0.02f);
            sRect.anchorMax = new Vector2(0.95f, 0.16f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;
            stats.color = new Color(0.7f, 0.8f, 0.9f);
        }

        private static GameObject CreateEquipmentCard(Transform parent, string icon, string title, string stats, string price, Vector2 aMin, Vector2 aMax)
        {
            GameObject card = CreateUIGameObject($"EqCard_{title}", parent);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = card.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.12f, 0.19f, 0.95f);

            Text ic = CreateText("Icon", card.transform, icon, 32, FontStyle.Normal, TextAnchor.MiddleCenter);
            RectTransform icRect = ic.GetComponent<RectTransform>();
            icRect.anchorMin = new Vector2(0.05f, 0.50f);
            icRect.anchorMax = new Vector2(0.95f, 0.92f);
            icRect.offsetMin = Vector2.zero;
            icRect.offsetMax = Vector2.zero;

            Text tTxt = CreateText("Title", card.transform, title, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform ttRect = tTxt.GetComponent<RectTransform>();
            ttRect.anchorMin = new Vector2(0.05f, 0.35f);
            ttRect.anchorMax = new Vector2(0.95f, 0.52f);
            ttRect.offsetMin = Vector2.zero;
            ttRect.offsetMax = Vector2.zero;

            Text sTxt = CreateText("Stats", card.transform, stats, 13, FontStyle.Normal, TextAnchor.MiddleCenter);
            RectTransform stRect = sTxt.GetComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0.05f, 0.20f);
            stRect.anchorMax = new Vector2(0.95f, 0.35f);
            stRect.offsetMin = Vector2.zero;
            stRect.offsetMax = Vector2.zero;
            sTxt.color = new Color(0.6f, 0.7f, 0.8f);

            CreateStyledButton("BuyBtn", card.transform, price, new Color(0.15f, 0.4f, 0.6f), new Vector2(0.15f, 0.04f), new Vector2(0.85f, 0.19f));
            return card;
        }

        private static GameObject CreateShopCard(Transform parent, string name, string cost, string spritePath, Vector2 aMin, Vector2 aMax, out Button outBuyBtn, out Text outName, out Text outCost)
        {
            GameObject card = CreateUIGameObject($"ShopCard_{name}", parent);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = aMin;
            rect.anchorMax = aMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image bg = card.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.14f, 0.22f, 0.95f);

            // Sprite Art
            GameObject art = CreateUIGameObject("Art", card.transform);
            RectTransform artRect = art.GetComponent<RectTransform>();
            artRect.anchorMin = new Vector2(0.05f, 0.35f);
            artRect.anchorMax = new Vector2(0.95f, 0.95f);
            artRect.offsetMin = Vector2.zero;
            artRect.offsetMax = Vector2.zero;
            Image artImg = art.AddComponent<Image>();
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null) artImg.sprite = sp;

            // Name
            Text nTxt = CreateText("Name", card.transform, name, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform nRect = nTxt.GetComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0.02f, 0.22f);
            nRect.anchorMax = new Vector2(0.98f, 0.36f);
            nRect.offsetMin = Vector2.zero;
            nRect.offsetMax = Vector2.zero;
            outName = nTxt;

            // Buy button with cost
            Button buyBtn = CreateStyledButton("BuyBtn", card.transform, cost, new Color(0.95f, 0.68f, 0.18f), new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.22f));
            outBuyBtn = buyBtn;
            outCost = buyBtn.GetComponentInChildren<Text>();
            outCost.color = new Color(0.1f, 0.08f, 0.02f);

            return card;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
            }
        }
    }
}
