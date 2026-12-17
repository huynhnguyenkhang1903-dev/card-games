using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Antigravity.UI;

namespace Antigravity.Editor
{
    public static class Phase2MainMenuAndPrepTool
    {
        private const string BootScenePath = "Assets/Scenes/BootScene.unity";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenuScene.unity";
        private const string PrepScenePath = "Assets/Scenes/PrepScene.unity";
        private const string CombatScenePath = "Assets/Scenes/CombatScene.unity";

        private const int RefWidth = 1920;
        private const int RefHeight = 1080;

        private const string PaladinFullBodyPath = "Assets/Sprites/Heroes/Paladin/Paladin_FullBody.png";

        private static readonly string[] HeroAssetPaths = new string[]
        {
            "Assets/ScriptableObjects/Paladin_Stats.asset",
            "Assets/ScriptableObjects/Sniper_Stats.asset",
            "Assets/ScriptableObjects/Assassin_Stats.asset",
            "Assets/ScriptableObjects/Mage_Stats.asset",
            "Assets/ScriptableObjects/MagmaGolem_Stats.asset"
        };

        private static readonly string[] TacticalCardAssetPaths = new string[]
        {
            "Assets/ScriptableObjects/Cards/Card_Tactical_Shield.asset",
            "Assets/ScriptableObjects/Cards/Card_Tactical_AttackUp.asset",
            "Assets/ScriptableObjects/Cards/Card_Tactical_Cleanse.asset",
            "Assets/ScriptableObjects/Cards/Card_Tactical_Heal.asset"
        };

        private const string GoblinStatsPath = "Assets/ScriptableObjects/Enemies/Goblin_Stats.asset";
        private const string GoblinKingStatsPath = "Assets/ScriptableObjects/Enemies/GoblinKing_Stats.asset";

        [MenuItem("Tools/Antigravity/🛡️ Cập nhật riêng PrepScene (Hiện Hình Quái & Boss)")]
        public static void RunPrepSceneOnlyUpdate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (IsPhase1DataMissing())
            {
                Debug.LogWarning("[Phase2Tool] Thiếu một số asset Đợt 1 -> Tự động chạy Phase1DataAndPrefabTool trước...");
                Phase1DataAndPrefabTool.RunPhase1Setup(showDialog: false);
            }

            int connectedHeroes, connectedTacticals, connectedEnemies;
            SetupPrepScene(out connectedHeroes, out connectedTacticals, out connectedEnemies);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Phase2Tool] Đã cập nhật riêng PrepScene.unity (Hiện Hình Quái & Boss, Heroes={connectedHeroes}, Tactical={connectedTacticals}, Enemies={connectedEnemies})!");

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Cập nhật PrepScene Thành Công",
                    $"Đã cập nhật riêng PrepScene.unity (1920×1080 + SafeAreaFitter):\n\n" +
                    $"• Đã thêm Portrait quái & Boss cho 6 ô EnemySlots\n" +
                    $"• Đã căn lại vùng chữ + Pill BOSS · 2 PHASE\n" +
                    $"• Đã chỉnh RosterCard & nút VÀO TRẬN chuẩn LiberationSans.ttf\n" +
                    $"• Đã nối {connectedHeroes} Tướng, {connectedTacticals} Thẻ phụ trợ, {connectedEnemies} EnemyStats\n" +
                    $"• Giữ nguyên 100% BootScene / MainMenuScene / CombatScene",
                    "OK");
            }
        }

        [MenuItem("Tools/Antigravity/🏛️ Cập nhật Sảnh Chờ (Thêm Tướng & Thư Viện Thẻ)")]
        public static void RunMainMenuCollectionUpdate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            SetupMainMenuScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase2Tool] Đã cập nhật riêng MainMenuScene.unity (Tướng Sở Hữu + Thư Viện 19 Thẻ Bài)!");

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Cập nhật Sảnh Chờ Thành Công",
                    "Đã cập nhật MainMenuScene.unity (1920×1080 + SafeAreaFitter):\n\n" +
                    "• Thêm nút [🛡 TƯỚNG SỞ HỮU (5)] + HeroesModal\n" +
                    "• Thêm nút [🃏 THƯ VIỆN THẺ (19)] + CardLibraryModal (7 Tab lọc)\n" +
                    "• Giữ nguyên BootScene / PrepScene / CombatScene",
                    "OK");
            }
        }

        [MenuItem("Tools/Antigravity/🛠️ Đợt 2: Cập nhật MainMenu & PrepScene Chuẩn Lưới 2x3")]
        public static void RunPhase2Setup()
        {
            Debug.Log("[Phase2Tool] ===== BẮT ĐẦU ĐỢT 2: NÂNG CẤP MAINMENU & PREPSCENE =====");

            // a) Kiểm tra dữ liệu Đợt 1, tự chạy nếu thiếu để tránh None reference
            if (IsPhase1DataMissing())
            {
                Debug.LogWarning("[Phase2Tool] Thiếu một số asset Đợt 1 -> Tự động chạy Phase1DataAndPrefabTool trước...");
                Phase1DataAndPrefabTool.RunPhase1Setup(showDialog: false);
            }

            RegisterBuildSettings();

            // d) Đồng bộ EventSystem ở BootScene.unity
            bool bootUpdated = SyncBootSceneInputSystem();

            // b) Dựng lại MainMenuScene.unity chuẩn US-010
            SetupMainMenuScene();

            // c) Dựng lại PrepScene.unity chuẩn US-011 -> US-016
            int connectedHeroes, connectedTacticals, connectedEnemies;
            SetupPrepScene(out connectedHeroes, out connectedTacticals, out connectedEnemies);

            // Mở MainMenuScene làm màn bắt đầu test thuận tiện
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

            string summary =
                $"[Phase2Tool] HOÀN TẤT ĐỢT 2!\n" +
                $"• BootScene.unity: {(bootUpdated ? "Đã đồng bộ InputSystemUIInputModule" : "Đã sẵn sàng")}\n" +
                $"• MainMenuScene.unity: Đã xóa GameManagers thừa, dựng TacticalMainMenuUI (4 nút US-010 + Guide/Audio Modal + Paladin Artwork).\n" +
                $"• PrepScene.unity: Đã dựng TacticalPrepUI (Lưới 2x3 Trái–Phải, Kéo thả/Chạm, Nối {connectedHeroes} Heroes, {connectedTacticals} Tactical Cards, {connectedEnemies} EnemyStats).";
            Debug.Log(summary);

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Hoàn tất Đợt 2",
                    $"Đã cập nhật thành công MainMenuScene & PrepScene (1920x1080 Landscape):\n\n" +
                    $"• MainMenuScene: TacticalMainMenuUI (Chơi ngay, Hướng dẫn, Âm thanh, Thoát)\n" +
                    $"• PrepScene: Lưới 2x3, Kéo thả/Chạm, AP Preview, {connectedHeroes} Tướng, {connectedTacticals} Thẻ phụ trợ, {connectedEnemies} Dữ liệu địch\n" +
                    $"• BootScene: Đồng bộ InputSystemUIInputModule",
                    "OK");
            }
        }

        private static bool IsPhase1DataMissing()
        {
            foreach (string path in HeroAssetPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<CharacterStats>(path) == null) return true;
            }
            foreach (string path in TacticalCardAssetPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<CardData>(path) == null) return true;
            }
            if (AssetDatabase.LoadAssetAtPath<EnemyStats>(GoblinStatsPath) == null) return true;
            if (AssetDatabase.LoadAssetAtPath<EnemyStats>(GoblinKingStatsPath) == null) return true;
            return false;
        }

        private static void RegisterBuildSettings()
        {
            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(PrepScenePath, true),
                new EditorBuildSettingsScene(CombatScenePath, true)
            };
        }

        private static bool SyncBootSceneInputSystem()
        {
            var scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            bool changed = EnsureInputSystemEventSystem();
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Phase2Tool] Đã đồng bộ EventSystem sang InputSystemUIInputModule trong BootScene.unity.");
            }
            return changed;
        }

        // ==========================================
        // MAIN MENU SCENE (US-010) - 1920x1080
        // ==========================================
        private static void SetupMainMenuScene()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            EnsureInputSystemEventSystem();

            // Xóa GameManagers thừa và các UI cũ
            DestroyObjectIfFound("GameManagers");
            DestroyObjectIfFound("FigmaLobbyCanvas");
            DestroyObjectIfFound("HeroLobbyCanvas");
            DestroyObjectIfFound("TacticalMainMenuCanvas");
            DestroyObjectIfFound("MainMenu");
            DestroyObjectIfFound("Settings");

            if (Camera.main != null)
            {
                Camera.main.backgroundColor = new Color(0.03f, 0.05f, 0.08f, 1f);
            }

            GameObject canvasObj = CreateCanvas("TacticalMainMenuCanvas", RefWidth, RefHeight);
            TacticalMainMenuUI menuUI = canvasObj.AddComponent<TacticalMainMenuUI>();
            menuUI.PrepSceneName = "PrepScene";

            Transform safeRoot = CreateDarkBackgroundAndSafeArea(canvasObj.transform);

            // 1. Khối Trái: Showcase Paladin & Bối cảnh Vệ binh Ánh Sáng vs Vua Goblin
            GameObject showcase = CreateAnchoredPanel("ShowcasePanel", safeRoot, new Vector2(0.03f, 0.06f), new Vector2(0.55f, 0.94f), new Color(0.06f, 0.09f, 0.14f, 0.90f));

            Text tag = CreateText("ThemeTag", showcase.transform, "CHIẾN THUẬT THẺ BÀI 2D TẤT ĐỊNH • KHÔNG RNG", 15, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(tag.rectTransform, new Vector2(0.04f, 0.90f), new Vector2(0.96f, 0.97f));
            tag.color = new Color(0.25f, 0.90f, 1f);

            Image artwork = CreateSpriteImage("PaladinArtwork", showcase.transform, PaladinFullBodyPath, new Vector2(0.04f, 0.25f), new Vector2(0.96f, 0.89f), new Color(0.10f, 0.15f, 0.24f));
            menuUI.HeroArtworkImage = artwork;

            Text title = CreateText("GameTitle", showcase.transform, "AURELIA: SUNSWORN", 42, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(title.rectTransform, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.25f));
            title.color = new Color(0.96f, 0.77f, 0.26f);
            menuUI.GameTitleText = title;

            Text sub = CreateText("GameSubtitle", showcase.transform, "Vệ Binh Ánh Sáng vs Đạo Quân Vua Goblin", 22, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(sub.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.15f));
            menuUI.GameSubtitleText = sub;

            Text story = CreateText("StorySummary", showcase.transform,
                "Chỉ huy tối đa 4 Vệ binh trên bàn cờ 2×3, quản lý quỹ Action Points cố định đầu lượt và phối hợp thẻ kỹ năng phá vỡ Siêu Giáp của Vua Goblin.",
                15, FontStyle.Normal, TextAnchor.UpperLeft);
            SetAnchors(story.rectTransform, new Vector2(0.04f, 0.01f), new Vector2(0.96f, 0.09f));
            story.color = new Color(0.75f, 0.82f, 0.90f);
            menuUI.StorySummaryText = story;

            // 2. Khối Phải: 6 nút (Chơi ngay + Tướng sở hữu + Thư viện thẻ + Hướng dẫn + Âm thanh + Thoát)
            GameObject actionPanel = CreateAnchoredPanel("ActionPanel", safeRoot, new Vector2(0.58f, 0.06f), new Vector2(0.97f, 0.94f), new Color(0.06f, 0.09f, 0.14f, 0.92f));

            Text menuTitle = CreateText("MenuHeader", actionPanel.transform, "SẢNH CHIẾN DỊCH", 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(menuTitle.rectTransform, new Vector2(0.08f, 0.87f), new Vector2(0.92f, 0.95f));

            Text menuSub = CreateText("MenuSub", actionPanel.transform, "Bản dựng chuẩn Dark Fantasy Tactical Grid 2×3", 15, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(menuSub.rectTransform, new Vector2(0.08f, 0.81f), new Vector2(0.92f, 0.87f));
            menuSub.color = new Color(0.60f, 0.70f, 0.82f);

            Button playBtn = CreateStyledButton("PlayNowButton", actionPanel.transform, "⚔  CHƠI NGAY", new Color(0.95f, 0.68f, 0.18f, 1f), new Vector2(0.08f, 0.62f), new Vector2(0.92f, 0.78f), 28);
            playBtn.GetComponentInChildren<Text>().color = new Color(0.08f, 0.06f, 0.02f);
            menuUI.PlayNowButton = playBtn;

            Button heroesBtn = CreateStyledButton("HeroesButton", actionPanel.transform, "🛡  TƯỚNG SỞ HỮU (5)", new Color(0.12f, 0.31f, 0.46f, 1f), new Vector2(0.08f, 0.45f), new Vector2(0.485f, 0.58f), 17);
            menuUI.HeroesButton = heroesBtn;
            menuUI.HeroesButtonLabel = heroesBtn.GetComponentInChildren<Text>();

            Button cardsBtn = CreateStyledButton("CardLibraryButton", actionPanel.transform, "🃏  THƯ VIỆN THẺ (19)", new Color(0.24f, 0.16f, 0.40f, 1f), new Vector2(0.515f, 0.45f), new Vector2(0.92f, 0.58f), 17);
            menuUI.CardLibraryButton = cardsBtn;
            menuUI.CardLibraryButtonLabel = cardsBtn.GetComponentInChildren<Text>();

            menuUI.GuideButton = CreateStyledButton("GuideButton", actionPanel.transform, "📖  HƯỚNG DẪN LUẬT CHƠI", new Color(0.14f, 0.28f, 0.44f, 1f), new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.415f), 19);
            menuUI.AudioSettingsButton = CreateStyledButton("AudioSettingsButton", actionPanel.transform, "🔊  CÀI ĐẶT ÂM THANH", new Color(0.13f, 0.22f, 0.35f, 1f), new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.275f), 19);
            menuUI.QuitGameButton = CreateStyledButton("QuitGameButton", actionPanel.transform, "🚪  THOÁT GAME", new Color(0.28f, 0.13f, 0.17f, 1f), new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.135f), 18);

            // 3. Nạp dữ liệu thật 5 CharacterStats + 4 CardData phụ trợ
            WireMainMenuRealAssets(menuUI);

            // 4. Các Modal: Hướng dẫn, Âm thanh, Tướng sở hữu (5), Thư viện Thẻ bài (19)
            BuildMainMenuGuideModal(safeRoot, menuUI);
            BuildMainMenuAudioModal(safeRoot, menuUI);
            BuildMainMenuHeroesModal(safeRoot, menuUI);
            BuildMainMenuCardLibraryModal(safeRoot, menuUI);

            if (menuUI.GuideModal != null) menuUI.GuideModal.SetActive(false);
            if (menuUI.AudioModal != null) menuUI.AudioModal.SetActive(false);
            if (menuUI.HeroesModal != null) menuUI.HeroesModal.SetActive(false);
            if (menuUI.CardLibraryModal != null) menuUI.CardLibraryModal.SetActive(false);

            EditorUtility.SetDirty(menuUI);
            EditorUtility.SetDirty(canvasObj);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Phase2Tool] -> Đã lưu MainMenuScene.unity (1920x1080 Landscape, 4 Modals, 5 Heroes + 19 Cards).");
        }

        private static void WireMainMenuRealAssets(TacticalMainMenuUI menuUI)
        {
            menuUI.OwnedHeroes = new List<CharacterStats>();
            foreach (string heroPath in HeroAssetPaths)
            {
                CharacterStats hero = AssetDatabase.LoadAssetAtPath<CharacterStats>(heroPath);
                if (hero != null) menuUI.OwnedHeroes.Add(hero);
            }

            menuUI.TacticalCardsLibrary = new List<CardData>();
            foreach (string cardPath in TacticalCardAssetPaths)
            {
                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(cardPath);
                if (card != null) menuUI.TacticalCardsLibrary.Add(card);
            }

            SerializedObject so = new SerializedObject(menuUI);
            so.Update();
            SerializedProperty heroesProp = so.FindProperty("OwnedHeroes");
            if (heroesProp != null)
            {
                heroesProp.arraySize = menuUI.OwnedHeroes.Count;
                for (int i = 0; i < menuUI.OwnedHeroes.Count; i++)
                {
                    heroesProp.GetArrayElementAtIndex(i).objectReferenceValue = menuUI.OwnedHeroes[i];
                }
            }

            SerializedProperty tacProp = so.FindProperty("TacticalCardsLibrary");
            if (tacProp != null)
            {
                tacProp.arraySize = menuUI.TacticalCardsLibrary.Count;
                for (int i = 0; i < menuUI.TacticalCardsLibrary.Count; i++)
                {
                    tacProp.GetArrayElementAtIndex(i).objectReferenceValue = menuUI.TacticalCardsLibrary[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildMainMenuGuideModal(Transform parent, TacticalMainMenuUI menuUI)
        {
            GameObject modal = CreateAnchoredPanel("GuideModal", parent, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.82f));
            GameObject card = CreateAnchoredPanel("Card", modal.transform, new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f), new Color(0.07f, 0.11f, 0.18f, 0.98f));

            Text title = CreateText("Title", card.transform, "HƯỚNG DẪN LUẬT CHƠI NHANH", 28, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(title.rectTransform, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.95f));
            title.color = new Color(0.96f, 0.77f, 0.26f);

            string guideText =
                "1. BÀN CỜ CHIẾN THUẬT 2×3 (KHÓA TIỀN TUYẾN):\n" +
                "   • Mỗi bên có lưới 2 Hàng × 3 Cột. Tướng đứng ở TIỀN TUYẾN sẽ bảo vệ tướng HẬU PHƯƠNG khỏi đòn đánh đơn mục tiêu.\n\n" +
                "2. QUỸ NĂNG LƯỢNG AP ĐẦU LƯỢT (100% TẤT ĐỊNH - KHÔNG RNG):\n" +
                "   • Đầu mỗi lượt, hệ thống cộng tổng AP Contribution của các tướng còn sống làm Total Turn Cost (không bốc bài ngẫu nhiên).\n" +
                "   • Mỗi tướng mang sẵn 3 thẻ chiêu thức; 1 tướng trên sân mở thêm 1 slot Thẻ phụ trợ chung (tối đa 4).\n\n" +
                "3. TẦM ĐÁNH ĐẶC BIỆT & DI CHUYỂN:\n" +
                "   • Blast (Nổ ngang): 100% sát thương vào tâm + 50% sang 2 ô kề cùng hàng.\n" +
                "   • Pierce (Xuyên cột): Đánh xuyên Tiền tuyến xuống Hậu phương cùng cột.\n" +
                "   • Di chuyển / Đổi ô trong trận tốn 1 AP (riêng bị động Xạ thủ miễn phí lần đầu mỗi lượt).\n\n" +
                "4. QUY TRÌNH TRỪ SÁT THƯƠNG:\n" +
                "   • ActualDamage = max(1, RawDamage - DEF) → Trừ vào Khiên ảo (Shield) trước → Phần dư mới trừ vào Máu (HP).";

            Text body = CreateText("GuideContent", card.transform, guideText, 18, FontStyle.Normal, TextAnchor.UpperLeft);
            SetAnchors(body.rectTransform, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.82f));
            body.color = new Color(0.88f, 0.93f, 0.98f);
            menuUI.GuideContentText = body;

            Button closeBtn = CreateStyledButton("GuideCloseButton", card.transform, "ĐÃ HIỂU · ĐÓNG", new Color(0.16f, 0.52f, 0.76f, 1f), new Vector2(0.32f, 0.05f), new Vector2(0.68f, 0.14f), 20);
            menuUI.GuideCloseButton = closeBtn;
            menuUI.GuideModal = modal;
        }

        private static void BuildMainMenuAudioModal(Transform parent, TacticalMainMenuUI menuUI)
        {
            GameObject modal = CreateAnchoredPanel("AudioModal", parent, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.82f));
            GameObject card = CreateAnchoredPanel("Card", modal.transform, new Vector2(0.25f, 0.22f), new Vector2(0.75f, 0.78f), new Color(0.07f, 0.11f, 0.18f, 0.98f));

            Text title = CreateText("Title", card.transform, "CÀI ĐẶT ÂM THANH", 28, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(title.rectTransform, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.94f));
            title.color = new Color(0.25f, 0.90f, 1f);

            Text volText = CreateText("VolumePercentText", card.transform, "Âm lượng tổng: 100%", 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(volText.rectTransform, new Vector2(0.08f, 0.64f), new Vector2(0.92f, 0.76f));
            menuUI.VolumePercentText = volText;

            Slider slider = CreateStyledSlider("VolumeSlider", card.transform, new Vector2(0.10f, 0.50f), new Vector2(0.90f, 0.60f));
            menuUI.VolumeSlider = slider;

            Button muteBtn = CreateStyledButton("MuteToggleButton", card.transform, "🔊 ĐANG BẬT TIẾNG (Bấm để tắt)", new Color(0.16f, 0.30f, 0.45f, 1f), new Vector2(0.18f, 0.28f), new Vector2(0.82f, 0.42f), 19);
            menuUI.MuteToggleButton = muteBtn;
            menuUI.MuteToggleLabel = muteBtn.GetComponentInChildren<Text>();

            Button closeBtn = CreateStyledButton("AudioCloseButton", card.transform, "LƯU & ĐÓNG", new Color(0.95f, 0.68f, 0.18f, 1f), new Vector2(0.30f, 0.08f), new Vector2(0.70f, 0.20f), 20);
            closeBtn.GetComponentInChildren<Text>().color = new Color(0.08f, 0.06f, 0.02f);
            menuUI.AudioCloseButton = closeBtn;
            menuUI.AudioModal = modal;
        }

        private static void BuildMainMenuHeroesModal(Transform parent, TacticalMainMenuUI menuUI)
        {
            GameObject modal = CreateAnchoredPanel("HeroesModal", parent, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.84f));
            GameObject card = CreateAnchoredPanel("Card", modal.transform, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f), new Color(0.06f, 0.09f, 0.15f, 0.98f));

            Text title = CreateText("Title", card.transform, "KHO TƯỚNG SỞ HỮU (ĐỘI VỆ BINH ÁNH SÁNG)", 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(title.rectTransform, new Vector2(0.025f, 0.905f), new Vector2(0.84f, 0.985f));
            title.color = new Color(0.96f, 0.77f, 0.26f);

            Button closeBtn = CreateStyledButton("HeroesCloseButton", card.transform, "✕ Đóng", new Color(0.55f, 0.18f, 0.22f, 1f), new Vector2(0.88f, 0.91f), new Vector2(0.975f, 0.98f), 17);
            menuUI.HeroesCloseButton = closeBtn;
            menuUI.HeroesModal = modal;

            // CỘT TRÁI: Danh sách 5 Tướng
            GameObject leftCol = CreateAnchoredPanel("HeroRosterColumn", card.transform, new Vector2(0.02f, 0.03f), new Vector2(0.26f, 0.89f), new Color(0.045f, 0.07f, 0.12f, 0.94f));
            menuUI.HeroRosterItems = new List<TacticalMainMenuUI.HeroRosterItemSlot>();

            float slotH = 0.182f;
            float gapY = 0.015f;
            for (int i = 0; i < 5; i++)
            {
                float maxY = 0.985f - i * (slotH + gapY);
                float minY = maxY - slotH;
                GameObject itemObj = CreateAnchoredPanel($"HeroRosterItem_{i + 1}", leftCol.transform, new Vector2(0.04f, minY), new Vector2(0.96f, maxY), new Color(0.08f, 0.12f, 0.19f, 0.95f));
                Button itemBtn = itemObj.AddComponent<Button>();
                Image bgImg = itemObj.GetComponent<Image>();
                itemBtn.targetGraphic = bgImg;

                GameObject borderObj = CreateAnchoredPanel("SelectionBorder", itemObj.transform, Vector2.zero, new Vector2(0.03f, 1f), new Color(0.96f, 0.77f, 0.26f, 1f));
                Image borderImg = borderObj.GetComponent<Image>();
                borderImg.raycastTarget = false;
                borderObj.SetActive(false);

                GameObject avatarObj = CreateAnchoredPanel("Avatar", itemObj.transform, new Vector2(0.06f, 0.14f), new Vector2(0.30f, 0.86f), new Color(0.11f, 0.29f, 0.40f, 1f));
                Image avatarImg = avatarObj.GetComponent<Image>();
                avatarImg.preserveAspect = true;
                avatarImg.raycastTarget = false;

                Text initTxt = CreateText("FallbackInitial", avatarObj.transform, "PA", 20, FontStyle.Bold, TextAnchor.MiddleCenter);
                StretchFull(initTxt.rectTransform);
                initTxt.color = new Color(0.96f, 0.84f, 0.36f);
                initTxt.gameObject.SetActive(false);

                Text nameTxt = CreateText("NameText", itemObj.transform, $"Tướng {i + 1}", 15, FontStyle.Bold, TextAnchor.MiddleLeft);
                SetAnchors(nameTxt.rectTransform, new Vector2(0.34f, 0.46f), new Vector2(0.96f, 0.88f));

                Text miniStatsTxt = CreateText("StatsMiniText", itemObj.transform, "HP 1000 • ATK 100 • AP +3", 12, FontStyle.Normal, TextAnchor.MiddleLeft);
                SetAnchors(miniStatsTxt.rectTransform, new Vector2(0.34f, 0.10f), new Vector2(0.96f, 0.46f));
                miniStatsTxt.color = new Color(0.65f, 0.78f, 0.94f);

                menuUI.HeroRosterItems.Add(new TacticalMainMenuUI.HeroRosterItemSlot
                {
                    RootObject = itemObj,
                    SelectButton = itemBtn,
                    BackgroundImage = bgImg,
                    SelectionBorder = borderImg,
                    AvatarImage = avatarImg,
                    FallbackInitialText = initTxt,
                    NameText = nameTxt,
                    StatsMiniText = miniStatsTxt
                });
            }

            // CỘT GIỮA: Ảnh lớn + 4 Chỉ số + Bị động
            GameObject centerCol = CreateAnchoredPanel("HeroDetailColumn", card.transform, new Vector2(0.275f, 0.03f), new Vector2(0.595f, 0.89f), new Color(0.045f, 0.07f, 0.12f, 0.94f));

            Image fullBodyImg = CreateSpriteImage("HeroFullBody", centerCol.transform, null, new Vector2(0.06f, 0.45f), new Vector2(0.94f, 0.97f), Color.white);
            fullBodyImg.raycastTarget = false;
            menuUI.HeroDetailFullBodyImage = fullBodyImg;

            GameObject fallbackArtBox = CreateAnchoredPanel("HeroFallbackArtworkBox", centerCol.transform, new Vector2(0.14f, 0.47f), new Vector2(0.86f, 0.95f), new Color(0.09f, 0.22f, 0.34f, 0.95f));
            Text fallbackInit = CreateText("FallbackInitial", fallbackArtBox.transform, "SN", 64, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(fallbackInit.rectTransform, new Vector2(0.08f, 0.32f), new Vector2(0.92f, 0.86f));
            fallbackInit.color = new Color(0.96f, 0.82f, 0.34f);

            Text fallbackTitle = CreateText("FallbackTitle", fallbackArtBox.transform, "Xạ Thủ Tinh Anh", 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(fallbackTitle.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.30f));
            fallbackTitle.color = new Color(0.75f, 0.88f, 1.0f);
            fallbackArtBox.SetActive(false);

            menuUI.HeroDetailFallbackBox = fallbackArtBox;
            menuUI.HeroDetailFallbackInitialText = fallbackInit;
            menuUI.HeroDetailFallbackTitleText = fallbackTitle;

            Text detailName = CreateText("HeroDetailName", centerCol.transform, "Tên Tướng", 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(detailName.rectTransform, new Vector2(0.04f, 0.365f), new Vector2(0.96f, 0.44f));
            detailName.color = new Color(0.96f, 0.77f, 0.26f);
            menuUI.HeroDetailNameText = detailName;

            menuUI.HeroDetailHpText = CreateHeroStatTile("StatHP", centerCol.transform, "HP: 1800", new Color(0.12f, 0.28f, 0.22f, 0.95f), new Vector2(0.04f, 0.275f), new Vector2(0.485f, 0.355f));
            menuUI.HeroDetailAtkText = CreateHeroStatTile("StatATK", centerCol.transform, "ATK: 20", new Color(0.32f, 0.14f, 0.16f, 0.95f), new Vector2(0.515f, 0.275f), new Vector2(0.96f, 0.355f));
            menuUI.HeroDetailDefText = CreateHeroStatTile("StatDEF", centerCol.transform, "DEF: 80", new Color(0.14f, 0.22f, 0.36f, 0.95f), new Vector2(0.04f, 0.185f), new Vector2(0.485f, 0.265f));
            menuUI.HeroDetailApText = CreateHeroStatTile("StatAP", centerCol.transform, "AP / Lượt: +5", new Color(0.24f, 0.18f, 0.36f, 0.95f), new Vector2(0.515f, 0.185f), new Vector2(0.96f, 0.265f));

            GameObject passiveBox = CreateAnchoredPanel("PassiveBox", centerCol.transform, new Vector2(0.04f, 0.025f), new Vector2(0.96f, 0.17f), new Color(0.08f, 0.13f, 0.21f, 0.96f));
            Text pName = CreateText("PassiveName", passiveBox.transform, "Bị động:", 15, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(pName.rectTransform, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.94f));
            pName.color = new Color(0.35f, 0.90f, 1.0f);
            menuUI.HeroDetailPassiveNameText = pName;

            Text pDesc = CreateText("PassiveDesc", passiveBox.transform, string.Empty, 13, FontStyle.Normal, TextAnchor.UpperLeft);
            SetAnchors(pDesc.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.60f));
            pDesc.color = new Color(0.86f, 0.91f, 0.98f);
            pDesc.verticalOverflow = VerticalWrapMode.Overflow;
            menuUI.HeroDetailPassiveDescText = pDesc;

            // CỘT PHẢI: Bộ 3 Thẻ Chiêu Thức
            GameObject rightCol = CreateAnchoredPanel("HeroSkillsColumn", card.transform, new Vector2(0.61f, 0.03f), new Vector2(0.98f, 0.89f), new Color(0.045f, 0.07f, 0.12f, 0.94f));
            Text skillsHeader = CreateText("SkillsHeader", rightCol.transform, "BỘ 3 THẺ CHIÊU THỨC CỦA TƯỚNG", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(skillsHeader.rectTransform, new Vector2(0.04f, 0.925f), new Vector2(0.96f, 0.985f));
            skillsHeader.color = new Color(0.62f, 0.80f, 1.0f);

            menuUI.HeroSkillSlots = new TacticalMainMenuUI.HeroSkillCardSlot[3];
            float skillH = 0.285f;
            float skillGap = 0.02f;
            for (int i = 0; i < 3; i++)
            {
                float maxY = 0.91f - i * (skillH + skillGap);
                float minY = maxY - skillH;
                GameObject sObj = CreateAnchoredPanel($"HeroSkillCard_{i + 1}", rightCol.transform, new Vector2(0.04f, minY), new Vector2(0.96f, maxY), new Color(0.085f, 0.125f, 0.20f, 0.98f));

                GameObject accentObj = CreateAnchoredPanel("AccentBar", sObj.transform, Vector2.zero, new Vector2(0.022f, 1f), new Color(0.36f, 0.68f, 1.0f, 1f));
                Image accentImg = accentObj.GetComponent<Image>();
                accentImg.raycastTarget = false;

                Text typeTargetTxt = CreateText("TypeAndTarget", sObj.transform, "ĐÁNH THƯỜNG • Đơn Tiền Tuyến", 12, FontStyle.Bold, TextAnchor.MiddleLeft);
                SetAnchors(typeTargetTxt.rectTransform, new Vector2(0.05f, 0.77f), new Vector2(0.96f, 0.95f));

                Text skillNameTxt = CreateText("SkillName", sObj.transform, "Tên chiêu", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
                SetAnchors(skillNameTxt.rectTransform, new Vector2(0.05f, 0.56f), new Vector2(0.64f, 0.77f));

                Text costCdTxt = CreateText("CostCooldown", sObj.transform, "Cost: 2 AP | Hồi: 0 lượt", 14, FontStyle.Bold, TextAnchor.MiddleRight);
                SetAnchors(costCdTxt.rectTransform, new Vector2(0.60f, 0.56f), new Vector2(0.96f, 0.77f));
                costCdTxt.color = new Color(0.99f, 0.83f, 0.30f);

                Text descTxt = CreateText("Description", sObj.transform, string.Empty, 14, FontStyle.Normal, TextAnchor.UpperLeft);
                SetAnchors(descTxt.rectTransform, new Vector2(0.05f, 0.06f), new Vector2(0.96f, 0.54f));
                descTxt.color = new Color(0.86f, 0.91f, 0.97f);
                descTxt.verticalOverflow = VerticalWrapMode.Overflow;

                menuUI.HeroSkillSlots[i] = new TacticalMainMenuUI.HeroSkillCardSlot
                {
                    RootObject = sObj,
                    TypeAccentBar = accentImg,
                    TypeAndTargetText = typeTargetTxt,
                    NameText = skillNameTxt,
                    CostCooldownText = costCdTxt,
                    DescriptionText = descTxt
                };
            }
        }

        private static Text CreateHeroStatTile(string name, Transform parent, string textValue, Color bgColor, Vector2 aMin, Vector2 aMax)
        {
            GameObject tile = CreateAnchoredPanel(name, parent, aMin, aMax, bgColor);
            Text txt = CreateText("Label", tile.transform, textValue, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform);
            return txt;
        }

        private static void BuildMainMenuCardLibraryModal(Transform parent, TacticalMainMenuUI menuUI)
        {
            GameObject modal = CreateAnchoredPanel("CardLibraryModal", parent, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.84f));
            GameObject card = CreateAnchoredPanel("Card", modal.transform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), new Color(0.06f, 0.09f, 0.15f, 0.98f));

            Text title = CreateText("CardLibraryTitle", card.transform, "THƯ VIỆN THẺ BÀI (19 LÁ)", 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(title.rectTransform, new Vector2(0.025f, 0.91f), new Vector2(0.80f, 0.985f));
            title.color = new Color(0.96f, 0.77f, 0.26f);
            menuUI.CardLibraryTitleText = title;

            Button closeBtn = CreateStyledButton("CardLibraryCloseButton", card.transform, "✕ Đóng", new Color(0.55f, 0.18f, 0.22f, 1f), new Vector2(0.885f, 0.915f), new Vector2(0.975f, 0.982f), 17);
            menuUI.CardLibraryCloseButton = closeBtn;
            menuUI.CardLibraryModal = modal;

            // Hàng 7 Tab lọc
            GameObject tabsRow = CreateAnchoredPanel("FilterTabsRow", card.transform, new Vector2(0.025f, 0.825f), new Vector2(0.975f, 0.895f));
            HorizontalLayoutGroup tabsHlg = tabsRow.AddComponent<HorizontalLayoutGroup>();
            tabsHlg.spacing = 8f;
            tabsHlg.childControlWidth = true;
            tabsHlg.childControlHeight = true;
            tabsHlg.childForceExpandWidth = true;
            tabsHlg.childForceExpandHeight = true;

            string[] filterKeys =
            {
                TacticalMainMenuUI.FilterAll,
                TacticalMainMenuUI.FilterPaladin,
                TacticalMainMenuUI.FilterSniper,
                TacticalMainMenuUI.FilterAssassin,
                TacticalMainMenuUI.FilterMage,
                TacticalMainMenuUI.FilterGolem,
                TacticalMainMenuUI.FilterTactical
            };
            string[] tabDefaultLabels =
            {
                "TẤT CẢ (19)",
                "PALADIN (3)",
                "XẠ THỦ (3)",
                "SÁT THỦ (3)",
                "PHÁP SƯ (3)",
                "GOLEM (3)",
                "CHIẾN THUẬT (4)"
            };

            menuUI.FilterTabs = new List<TacticalMainMenuUI.CardFilterTabSlot>();
            for (int i = 0; i < filterKeys.Length; i++)
            {
                GameObject tabObj = CreateAnchoredPanel($"Tab_{filterKeys[i]}", tabsRow.transform, Vector2.zero, Vector2.one, new Color(0.11f, 0.16f, 0.25f, 0.96f));
                Button tabBtn = tabObj.AddComponent<Button>();
                Image tabBg = tabObj.GetComponent<Image>();
                tabBtn.targetGraphic = tabBg;

                Text tabTxt = CreateText("Label", tabObj.transform, tabDefaultLabels[i], 14, FontStyle.Bold, TextAnchor.MiddleCenter);
                StretchFull(tabTxt.rectTransform);

                menuUI.FilterTabs.Add(new TacticalMainMenuUI.CardFilterTabSlot
                {
                    FilterKey = filterKeys[i],
                    TabButton = tabBtn,
                    BackgroundImage = tabBg,
                    LabelText = tabTxt
                });
            }

            // Khu vực ScrollRect + GridLayoutGroup 3 cột
            GameObject scrollArea = CreateAnchoredPanel("CardScrollView", card.transform, new Vector2(0.025f, 0.03f), new Vector2(0.975f, 0.81f), new Color(0.04f, 0.06f, 0.10f, 0.95f));
            ScrollRect scrollRect = scrollArea.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 36f;

            GameObject viewport = CreateAnchoredPanel("Viewport", scrollArea.transform, new Vector2(0f, 0f), new Vector2(0.982f, 1f), new Color(0f, 0f, 0f, 0.01f));
            viewport.AddComponent<RectMask2D>();
            scrollRect.viewport = viewport.GetComponent<RectTransform>();

            GameObject content = CreateAnchoredPanel("Content", viewport.transform, new Vector2(0f, 1f), new Vector2(1f, 1f));
            RectTransform contentRt = content.GetComponent<RectTransform>();
            contentRt.pivot = new Vector2(0.5f, 1f);
            scrollRect.content = contentRt;

            GridLayoutGroup grid = content.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(528f, 206f);
            grid.spacing = new Vector2(14f, 14f);
            grid.padding = new RectOffset(14, 14, 14, 14);
            grid.childAlignment = TextAnchor.UpperLeft;

            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Thanh cuộn dọc bên phải
            GameObject scrollbarObj = CreateAnchoredPanel("ScrollbarVertical", scrollArea.transform, new Vector2(0.985f, 0.01f), new Vector2(0.997f, 0.99f), new Color(0.10f, 0.14f, 0.22f, 0.9f));
            Scrollbar scrollbar = scrollbarObj.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            GameObject slidingArea = CreateAnchoredPanel("Sliding Area", scrollbarObj.transform, Vector2.zero, Vector2.one);
            GameObject handleObj = CreateAnchoredPanel("Handle", slidingArea.transform, Vector2.zero, Vector2.one, new Color(0.45f, 0.62f, 0.85f, 0.9f));
            scrollbar.handleRect = handleObj.GetComponent<RectTransform>();
            scrollbar.targetGraphic = handleObj.GetComponent<Image>();

            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            menuUI.CardLibraryScrollRect = scrollRect;
            menuUI.CardLibraryContentRoot = contentRt;

            // Tạo sẵn 19 ô thẻ UI (tương ứng 15 thẻ Tướng + 4 thẻ Phụ trợ) để tránh Instantiate rác trong runtime
            menuUI.CardLibraryItems = new List<TacticalMainMenuUI.CardLibraryItemSlot>();
            for (int i = 0; i < 19; i++)
            {
                GameObject itemObj = CreateAnchoredPanel($"LibraryCardItem_{i + 1}", content.transform, Vector2.zero, Vector2.one, new Color(0.085f, 0.125f, 0.20f, 0.98f));
                Image itemBg = itemObj.GetComponent<Image>();

                GameObject accentObj = CreateAnchoredPanel("AccentBar", itemObj.transform, new Vector2(0f, 0f), new Vector2(0.02f, 1f), new Color(0.36f, 0.68f, 1.0f, 1f));
                Image accentImg = accentObj.GetComponent<Image>();
                accentImg.raycastTarget = false;

                Text ownerTypeTxt = CreateText("OwnerAndType", itemObj.transform, "PALADIN • ĐÁNH THƯỜNG", 12, FontStyle.Bold, TextAnchor.MiddleLeft);
                SetAnchors(ownerTypeTxt.rectTransform, new Vector2(0.045f, 0.81f), new Vector2(0.64f, 0.95f));

                Text costCdTxt = CreateText("CostCooldown", itemObj.transform, "Cost 2 AP | 0 CD", 13, FontStyle.Bold, TextAnchor.MiddleRight);
                SetAnchors(costCdTxt.rectTransform, new Vector2(0.62f, 0.81f), new Vector2(0.96f, 0.95f));
                costCdTxt.color = new Color(0.99f, 0.83f, 0.30f);

                Text cardTitleTxt = CreateText("CardTitle", itemObj.transform, "Tên Thẻ", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
                SetAnchors(cardTitleTxt.rectTransform, new Vector2(0.045f, 0.61f), new Vector2(0.96f, 0.80f));

                Text rangeTxt = CreateText("TargetRange", itemObj.transform, "Tầm: Đơn Tiền Tuyến", 12, FontStyle.Bold, TextAnchor.MiddleLeft);
                SetAnchors(rangeTxt.rectTransform, new Vector2(0.045f, 0.47f), new Vector2(0.96f, 0.60f));
                rangeTxt.color = new Color(0.58f, 0.80f, 1.0f);

                Text descTxt = CreateText("Description", itemObj.transform, string.Empty, 13, FontStyle.Normal, TextAnchor.UpperLeft);
                SetAnchors(descTxt.rectTransform, new Vector2(0.045f, 0.05f), new Vector2(0.96f, 0.46f));
                descTxt.color = new Color(0.86f, 0.91f, 0.97f);
                descTxt.verticalOverflow = VerticalWrapMode.Overflow;

                menuUI.CardLibraryItems.Add(new TacticalMainMenuUI.CardLibraryItemSlot
                {
                    RootObject = itemObj,
                    BackgroundImage = itemBg,
                    TypeAccentBar = accentImg,
                    OwnerAndTypeText = ownerTypeTxt,
                    CostCooldownText = costCdTxt,
                    CardTitleText = cardTitleTxt,
                    TargetRangeText = rangeTxt,
                    DescriptionText = descTxt
                });
            }
        }

        // ==========================================
        // PREP SCENE (US-011 -> US-016) - 1920x1080
        // ==========================================
        private static void SetupPrepScene(out int connectedHeroes, out int connectedTacticals, out int connectedEnemies)
        {
            var scene = EditorSceneManager.OpenScene(PrepScenePath, OpenSceneMode.Single);
            EnsureInputSystemEventSystem();

            DestroyObjectIfFound("FigmaPrepCanvas");
            DestroyObjectIfFound("TeamSetupCanvas");
            DestroyObjectIfFound("TacticalPrepCanvas");
            DestroyObjectIfFound("LevelPreps");
            DestroyObjectIfFound("Levels");
            DestroyObjectIfFound("MenuBackgroundButtons");
            DestroyObjectIfFound("Shop");
            DestroyObjectIfFound("BuyAsk");

            if (Camera.main != null)
            {
                Camera.main.backgroundColor = new Color(0.03f, 0.05f, 0.08f, 1f);
            }

            GameObject canvasObj = CreateCanvas("TacticalPrepCanvas", RefWidth, RefHeight);
            Canvas rootCanvas = canvasObj.GetComponent<Canvas>();
            TacticalPrepUI prepUI = canvasObj.AddComponent<TacticalPrepUI>();
            prepUI.MainMenuSceneName = "MainMenuScene";
            prepUI.CombatSceneName = "CombatScene";

            // Nạp toàn bộ asset Đợt 1
            prepUI.AvailableHeroes = new List<CharacterStats>();
            foreach (string heroPath in HeroAssetPaths)
            {
                CharacterStats stats = AssetDatabase.LoadAssetAtPath<CharacterStats>(heroPath);
                if (stats != null) prepUI.AvailableHeroes.Add(stats);
            }

            prepUI.AvailableTacticalCards = new List<CardData>();
            foreach (string cardPath in TacticalCardAssetPaths)
            {
                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(cardPath);
                if (card != null) prepUI.AvailableTacticalCards.Add(card);
            }

            prepUI.GoblinStats = AssetDatabase.LoadAssetAtPath<EnemyStats>(GoblinStatsPath);
            prepUI.GoblinKingStats = AssetDatabase.LoadAssetAtPath<EnemyStats>(GoblinKingStatsPath);

            connectedHeroes = prepUI.AvailableHeroes.Count;
            connectedTacticals = prepUI.AvailableTacticalCards.Count;
            connectedEnemies = (prepUI.GoblinStats != null ? 1 : 0) + (prepUI.GoblinKingStats != null ? 1 : 0);

            Transform safeRoot = CreateDarkBackgroundAndSafeArea(canvasObj.transform);
            Font uiFont = GetProjectVietnameseFont();

            // 1. TOP BAR (y: 0.90..0.99)
            BuildPrepTopBar(safeRoot, prepUI);

            // 2. CENTER BATTLEFIELD 2x3 LEFT VS RIGHT (y: 0.36..0.89)
            BuildPrepBattlefield(safeRoot, prepUI, rootCanvas, uiFont);

            // 3. BOTTOM AREA: KHO TƯỚNG | THẺ PHỤ TRỢ | TỔNG KẾT & VÀO TRẬN (y: 0.02..0.345)
            BuildPrepBottomSection(safeRoot, prepUI, rootCanvas, uiFont);

            SerializePrepUIFields(prepUI);
            EditorUtility.SetDirty(prepUI);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Phase2Tool] -> Đã lưu PrepScene.unity (1920x1080 Landscape, Heroes={connectedHeroes}, Tactical={connectedTacticals}, Enemies={connectedEnemies}).");
        }

        private static void BuildPrepTopBar(Transform safeRoot, TacticalPrepUI prepUI)
        {
            GameObject topBar = CreateAnchoredPanel("TopBar", safeRoot, new Vector2(0.015f, 0.90f), new Vector2(0.985f, 0.988f), new Color(0.06f, 0.09f, 0.14f, 0.96f));

            prepUI.BackToLobbyButton = CreateStyledButton("BackToLobbyButton", topBar.transform, "← SẢNH CHÍNH", new Color(0.14f, 0.22f, 0.34f, 1f), new Vector2(0.01f, 0.14f), new Vector2(0.135f, 0.86f), 16);

            Button stage1Btn = CreateStyledButton("Stage1Button", topBar.transform, "Ải 1: Tiền Đồn Goblin", new Color(0.92f, 0.65f, 0.18f, 1f), new Vector2(0.15f, 0.14f), new Vector2(0.355f, 0.86f), 17);
            prepUI.Stage1Button = stage1Btn;
            prepUI.Stage1ButtonBackground = stage1Btn.GetComponent<Image>();

            Button stage2Btn = CreateStyledButton("Stage2Button", topBar.transform, "Ải 2: Điện Vua Goblin", new Color(0.13f, 0.18f, 0.27f, 0.95f), new Vector2(0.365f, 0.14f), new Vector2(0.575f, 0.86f), 17);
            prepUI.Stage2Button = stage2Btn;
            prepUI.Stage2ButtonBackground = stage2Btn.GetComponent<Image>();

            GameObject envPanel = CreateAnchoredPanel("EnvironmentPanel", topBar.transform, new Vector2(0.59f, 0.10f), new Vector2(0.99f, 0.90f), new Color(0.09f, 0.14f, 0.22f, 0.95f));

            Text envName = CreateText("EnvironmentName", envPanel.transform, "Môi trường: Bình nguyên quang đãng", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(envName.rectTransform, new Vector2(0.03f, 0.50f), new Vector2(0.97f, 0.94f));
            envName.color = new Color(0.25f, 0.90f, 1f);
            prepUI.EnvironmentNameText = envName;

            Text envDesc = CreateText("EnvironmentDesc", envPanel.transform, "Không có hiệu ứng môi trường đặc biệt.", 13, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(envDesc.rectTransform, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.52f));
            envDesc.color = new Color(0.78f, 0.85f, 0.92f);
            prepUI.EnvironmentDescText = envDesc;
        }

        private static void BuildPrepBattlefield(Transform safeRoot, TacticalPrepUI prepUI, Canvas rootCanvas, Font uiFont)
        {
            GameObject center = CreateAnchoredPanel("BattlefieldSection", safeRoot, new Vector2(0.015f, 0.355f), new Vector2(0.985f, 0.888f), new Color(0.05f, 0.08f, 0.13f, 0.94f));

            // Trái: Bàn cờ phe ta (2x3)
            GameObject alliedArea = CreateAnchoredPanel("AlliedArea", center.transform, new Vector2(0.01f, 0.03f), new Vector2(0.472f, 0.97f), new Color(0.07f, 0.11f, 0.18f, 0.85f));
            Text alliedHeader = CreateText("AlliedHeader", alliedArea.transform, "ĐỘI HÌNH PHE TA (KÉO THẢ HOẶC CHẠM · TỐI ĐA 4 TƯỚNG)", 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(alliedHeader.rectTransform, new Vector2(0.02f, 0.90f), new Vector2(0.98f, 0.99f));
            alliedHeader.color = new Color(0.30f, 0.88f, 1f);

            Text backLabel = CreateText("BacklineLabel", alliedArea.transform, "HẬU PHƯƠNG (An toàn)", 15, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(backLabel.rectTransform, new Vector2(0.02f, 0.82f), new Vector2(0.49f, 0.90f));
            backLabel.color = new Color(0.40f, 0.80f, 1f);

            Text frontLabel = CreateText("FrontlineLabel", alliedArea.transform, "TIỀN TUYẾN (Chắn đòn)", 15, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(frontLabel.rectTransform, new Vector2(0.51f, 0.82f), new Vector2(0.98f, 0.90f));
            frontLabel.color = new Color(0.96f, 0.75f, 0.25f);

            prepUI.AlliedSlots = new List<TacticalPrepUI.AlliedGridSlotUI>();
            for (int r = 0; r < 2; r++)
            {
                // Row 0 (Tiền tuyến) nằm cột phải gần giữa sân; Row 1 (Hậu phương) nằm cột trái an toàn
                int visualCol = 1 - r;
                float x1 = visualCol * 0.50f + 0.02f;
                float x2 = (visualCol + 1) * 0.50f - 0.02f;

                for (int c = 0; c < 3; c++)
                {
                    float y1 = (2 - c) * 0.268f + 0.015f;
                    float y2 = (3 - c) * 0.268f;

                    GameObject slotObj = CreateAnchoredPanel($"AlliedSlot_{r}_{c}", alliedArea.transform, new Vector2(x1, y1), new Vector2(x2, y2), new Color(0.09f, 0.13f, 0.20f, 0.92f));
                    Button slotBtn = slotObj.AddComponent<Button>();

                    PrepDraggableHero drag = slotObj.AddComponent<PrepDraggableHero>();
                    drag.Kind = PrepDragSourceKind.GridSlot;
                    drag.Row = r;
                    drag.Column = c;
                    drag.OwnerUI = prepUI;
                    drag.RootCanvas = rootCanvas;
                    drag.GhostFont = uiFont;

                    Text coordTxt = CreateText("Coord", slotObj.transform, $"{(r == 0 ? "Tiền tuyến" : "Hậu phương")} · Cột {c + 1}", 12, FontStyle.Normal, TextAnchor.MiddleLeft);
                    SetAnchors(coordTxt.rectTransform, new Vector2(0.05f, 0.74f), new Vector2(0.58f, 0.96f));
                    coordTxt.color = new Color(0.62f, 0.72f, 0.84f);

                    Text apTxt = CreateText("APBadge", slotObj.transform, "+5 AP", 12, FontStyle.Bold, TextAnchor.MiddleCenter);
                    SetAnchors(apTxt.rectTransform, new Vector2(0.58f, 0.75f), new Vector2(0.83f, 0.96f));
                    apTxt.color = new Color(0.30f, 0.95f, 1f);
                    apTxt.gameObject.SetActive(false);

                    Button removeBtn = CreateStyledButton("RemoveBtn", slotObj.transform, "×", new Color(0.75f, 0.22f, 0.26f, 0.95f), new Vector2(0.85f, 0.73f), new Vector2(0.97f, 0.96f), 15);
                    removeBtn.gameObject.SetActive(false);

                    Image portrait = CreateSpriteImage("Portrait", slotObj.transform, null, new Vector2(0.05f, 0.08f), new Vector2(0.34f, 0.72f), Color.clear);
                    portrait.raycastTarget = false;
                    portrait.gameObject.SetActive(false);

                    Text heroName = CreateText("HeroName", slotObj.transform, "+ Trống", 15, FontStyle.Bold, TextAnchor.MiddleLeft);
                    SetAnchors(heroName.rectTransform, new Vector2(0.37f, 0.08f), new Vector2(0.95f, 0.72f));

                    prepUI.AlliedSlots.Add(new TacticalPrepUI.AlliedGridSlotUI
                    {
                        Row = r,
                        Column = c,
                        SlotButton = slotBtn,
                        RemoveButton = removeBtn,
                        Background = slotObj.GetComponent<Image>(),
                        PortraitImage = portrait,
                        CoordText = coordTxt,
                        HeroNameText = heroName,
                        APBadgeText = apTxt,
                        DragHandler = drag
                    });
                }
            }

            // Giữa: Ký hiệu VS
            Text vsTxt = CreateText("VSLabel", center.transform, "VS", 30, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(vsTxt.rectTransform, new Vector2(0.472f, 0.42f), new Vector2(0.528f, 0.58f));
            vsTxt.color = new Color(0.96f, 0.72f, 0.20f);

            // Phải: Xem trước đội hình địch (2x3)
            GameObject enemyArea = CreateAnchoredPanel("EnemyArea", center.transform, new Vector2(0.528f, 0.03f), new Vector2(0.99f, 0.97f), new Color(0.11f, 0.07f, 0.10f, 0.85f));
            Text enemyHeader = CreateText("EnemyHeader", enemyArea.transform, "XEM TRƯỚC ĐỘI HÌNH ĐỊCH (2×3)", 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(enemyHeader.rectTransform, new Vector2(0.02f, 0.90f), new Vector2(0.98f, 0.99f));
            enemyHeader.color = new Color(1f, 0.52f, 0.52f);

            Text eFrontLabel = CreateText("EnemyFrontLabel", enemyArea.transform, "TIỀN TUYẾN ĐỊCH", 15, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(eFrontLabel.rectTransform, new Vector2(0.02f, 0.82f), new Vector2(0.49f, 0.90f));
            eFrontLabel.color = new Color(1f, 0.60f, 0.45f);

            Text eBackLabel = CreateText("EnemyBackLabel", enemyArea.transform, "HẬU PHƯƠNG ĐỊCH (B2: BOSS)", 15, FontStyle.Bold, TextAnchor.MiddleCenter);
            SetAnchors(eBackLabel.rectTransform, new Vector2(0.51f, 0.82f), new Vector2(0.98f, 0.90f));
            eBackLabel.color = new Color(0.95f, 0.40f, 0.60f);

            prepUI.EnemySlots = new List<TacticalPrepUI.EnemyGridSlotUI>();
            for (int r = 0; r < 2; r++)
            {
                // Row 0 (Tiền tuyến địch) nằm cột trái đối mặt phe ta; Row 1 (Hậu phương địch) nằm cột phải
                int visualCol = r;
                float x1 = visualCol * 0.50f + 0.02f;
                float x2 = (visualCol + 1) * 0.50f - 0.02f;

                for (int c = 0; c < 3; c++)
                {
                    float y1 = (2 - c) * 0.268f + 0.015f;
                    float y2 = (3 - c) * 0.268f;

                    GameObject slotObj = CreateAnchoredPanel($"EnemySlot_{r}_{c}", enemyArea.transform, new Vector2(x1, y1), new Vector2(x2, y2), new Color(0.12f, 0.08f, 0.11f, 0.72f));

                    Text coordTxt = CreateText("Coord", slotObj.transform, $"{(r == 0 ? "Tiền tuyến" : "Hậu phương")} · Cột {c + 1}", 12, FontStyle.Normal, TextAnchor.MiddleLeft);
                    SetAnchors(coordTxt.rectTransform, new Vector2(0.04f, 0.74f), new Vector2(0.46f, 0.96f));
                    coordTxt.color = new Color(0.75f, 0.62f, 0.66f);
                    coordTxt.resizeTextForBestFit = true;
                    coordTxt.resizeTextMinSize = 9;
                    coordTxt.resizeTextMaxSize = 12;

                    GameObject bossBadgeBg = CreateAnchoredPanel("BossBadgeBg", slotObj.transform, new Vector2(0.48f, 0.75f), new Vector2(0.96f, 0.95f), new Color(0.58f, 0.12f, 0.16f, 0.96f));
                    Image bossBadgeBgImg = bossBadgeBg.GetComponent<Image>();
                    bossBadgeBgImg.raycastTarget = false;
                    Outline bossOutline = bossBadgeBg.AddComponent<Outline>();
                    bossOutline.effectColor = new Color(0.98f, 0.78f, 0.22f, 0.95f);
                    bossOutline.effectDistance = new Vector2(1.5f, -1.5f);

                    Text bossBadge = CreateText("BossBadge", bossBadgeBg.transform, "BOSS · 2 PHASE", 11, FontStyle.Bold, TextAnchor.MiddleCenter);
                    SetAnchors(bossBadge.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
                    bossBadge.color = new Color(1f, 0.88f, 0.30f);
                    bossBadge.resizeTextForBestFit = true;
                    bossBadge.resizeTextMinSize = 9;
                    bossBadge.resizeTextMaxSize = 11;
                    bossBadge.raycastTarget = false;
                    bossBadge.gameObject.SetActive(false);
                    bossBadgeBg.SetActive(false);

                    Image enemyPortrait = CreateSpriteImage("Portrait", slotObj.transform, null, new Vector2(0.04f, 0.08f), new Vector2(0.31f, 0.72f), Color.white);
                    enemyPortrait.color = Color.white;
                    enemyPortrait.preserveAspect = true;
                    enemyPortrait.raycastTarget = false;
                    enemyPortrait.gameObject.SetActive(false);

                    Text enemyName = CreateText("EnemyName", slotObj.transform, "Trống", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
                    SetAnchors(enemyName.rectTransform, new Vector2(0.34f, 0.36f), new Vector2(0.96f, 0.72f));
                    enemyName.resizeTextForBestFit = true;
                    enemyName.resizeTextMinSize = 12;
                    enemyName.resizeTextMaxSize = 16;

                    Text statsTxt = CreateText("Stats", slotObj.transform, "", 13, FontStyle.Normal, TextAnchor.MiddleLeft);
                    SetAnchors(statsTxt.rectTransform, new Vector2(0.34f, 0.08f), new Vector2(0.96f, 0.36f));
                    statsTxt.color = new Color(0.95f, 0.75f, 0.75f);
                    statsTxt.resizeTextForBestFit = true;
                    statsTxt.resizeTextMinSize = 10;
                    statsTxt.resizeTextMaxSize = 13;

                    prepUI.EnemySlots.Add(new TacticalPrepUI.EnemyGridSlotUI
                    {
                        Row = r,
                        Column = c,
                        Background = slotObj.GetComponent<Image>(),
                        PortraitImage = enemyPortrait,
                        CoordText = coordTxt,
                        EnemyNameText = enemyName,
                        StatsText = statsTxt,
                        BossBadgeText = bossBadge,
                        BossBadgeRoot = bossBadgeBg
                    });
                }
            }
        }

        private static void BuildPrepBottomSection(Transform safeRoot, TacticalPrepUI prepUI, Canvas rootCanvas, Font uiFont)
        {
            GameObject bottom = CreateAnchoredPanel("BottomSection", safeRoot, new Vector2(0.015f, 0.015f), new Vector2(0.985f, 0.342f));

            // 3a. Kho Tướng (Left: x 0..0.445)
            GameObject rosterPanel = CreateAnchoredPanel("HeroRosterPanel", bottom.transform, new Vector2(0f, 0f), new Vector2(0.445f, 1f), new Color(0.06f, 0.09f, 0.14f, 0.95f));
            Text rosterHeader = CreateText("Header", rosterPanel.transform, "KHO TƯỚNG (CHỈ SỐ & BỊ ĐỘNG)", 15, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(rosterHeader.rectTransform, new Vector2(0.02f, 0.84f), new Vector2(0.98f, 0.98f));
            rosterHeader.color = new Color(0.30f, 0.88f, 1f);

            prepUI.RosterItems = new List<TacticalPrepUI.RosterHeroItemUI>();
            int heroSlotCount = Mathf.Max(5, prepUI.AvailableHeroes.Count);
            float cardStep = 0.98f / heroSlotCount;

            for (int i = 0; i < heroSlotCount; i++)
            {
                float x1 = 0.01f + i * cardStep;
                float x2 = x1 + cardStep - 0.012f;

                GameObject cardObj = CreateAnchoredPanel($"RosterCard_{i}", rosterPanel.transform, new Vector2(x1, 0.04f), new Vector2(x2, 0.82f), new Color(0.11f, 0.16f, 0.24f, 0.95f));
                Button btn = cardObj.AddComponent<Button>();

                PrepDraggableHero drag = cardObj.AddComponent<PrepDraggableHero>();
                drag.Kind = PrepDragSourceKind.RosterCard;
                drag.OwnerUI = prepUI;
                drag.RootCanvas = rootCanvas;
                drag.GhostFont = uiFont;

                Image portrait = CreateSpriteImage("Portrait", cardObj.transform, null, new Vector2(0.12f, 0.50f), new Vector2(0.88f, 0.96f), Color.clear);
                portrait.raycastTarget = false;

                Text nameTxt = CreateText("Name", cardObj.transform, "Tướng", 13, FontStyle.Bold, TextAnchor.MiddleCenter);
                SetAnchors(nameTxt.rectTransform, new Vector2(0.04f, 0.365f), new Vector2(0.96f, 0.50f));
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 11;
                nameTxt.resizeTextMaxSize = 13;

                Text statsTxt = CreateText("Stats", cardObj.transform, "HP | ATK | DEF | AP", 11, FontStyle.Normal, TextAnchor.MiddleCenter);
                SetAnchors(statsTxt.rectTransform, new Vector2(0.04f, 0.245f), new Vector2(0.96f, 0.365f));
                statsTxt.color = new Color(0.75f, 0.85f, 0.94f);
                statsTxt.resizeTextForBestFit = true;
                statsTxt.resizeTextMinSize = 9;
                statsTxt.resizeTextMaxSize = 11;

                Text passiveTxt = CreateText("Passive", cardObj.transform, "Bị động:", 10, FontStyle.Normal, TextAnchor.MiddleCenter);
                SetAnchors(passiveTxt.rectTransform, new Vector2(0.04f, 0.125f), new Vector2(0.96f, 0.24f));
                passiveTxt.color = new Color(0.55f, 0.85f, 0.90f);
                passiveTxt.resizeTextForBestFit = true;
                passiveTxt.resizeTextMinSize = 8;
                passiveTxt.resizeTextMaxSize = 10;

                Text badgeTxt = CreateText("Badge", cardObj.transform, "CHỌN / KÉO", 11, FontStyle.Bold, TextAnchor.MiddleCenter);
                SetAnchors(badgeTxt.rectTransform, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.11f));
                badgeTxt.color = new Color(0.96f, 0.75f, 0.25f);
                badgeTxt.resizeTextForBestFit = true;
                badgeTxt.resizeTextMinSize = 9;
                badgeTxt.resizeTextMaxSize = 11;

                prepUI.RosterItems.Add(new TacticalPrepUI.RosterHeroItemUI
                {
                    CardButton = btn,
                    Background = cardObj.GetComponent<Image>(),
                    PortraitImage = portrait,
                    NameText = nameTxt,
                    StatsText = statsTxt,
                    PassiveText = passiveTxt,
                    StatusBadgeText = badgeTxt,
                    DragHandler = drag
                });
            }

            // 3b. Thẻ Phụ trợ (Center: x 0.453..0.770) - lưới 2x2
            GameObject tacticalPanel = CreateAnchoredPanel("TacticalDeckPanel", bottom.transform, new Vector2(0.453f, 0f), new Vector2(0.770f, 1f), new Color(0.06f, 0.09f, 0.14f, 0.95f));
            Text tacHeader = CreateText("Header", tacticalPanel.transform, "THẺ PHỤ TRỢ CHUNG (1 TƯỚNG = 1 SLOT)", 15, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(tacHeader.rectTransform, new Vector2(0.02f, 0.84f), new Vector2(0.98f, 0.98f));
            tacHeader.color = new Color(0.35f, 0.95f, 0.65f);

            prepUI.TacticalItems = new List<TacticalPrepUI.TacticalCardItemUI>();
            for (int i = 0; i < 4; i++)
            {
                int row = i / 2; // 0 = trên, 1 = dưới
                int col = i % 2; // 0 = trái, 1 = phải
                float x1 = 0.02f + col * 0.49f;
                float x2 = x1 + 0.47f;
                float y2 = row == 0 ? 0.82f : 0.41f;
                float y1 = y2 - 0.37f;

                GameObject tacObj = CreateAnchoredPanel($"TacticalCard_{i}", tacticalPanel.transform, new Vector2(x1, y1), new Vector2(x2, y2), new Color(0.11f, 0.15f, 0.23f, 0.95f));
                Button tacBtn = tacObj.AddComponent<Button>();

                Text tName = CreateText("Name", tacObj.transform, "Thẻ", 14, FontStyle.Bold, TextAnchor.MiddleLeft);
                SetAnchors(tName.rectTransform, new Vector2(0.05f, 0.64f), new Vector2(0.68f, 0.95f));

                Text tBadge = CreateText("SelectedBadge", tacObj.transform, "CHỌN", 12, FontStyle.Bold, TextAnchor.MiddleRight);
                SetAnchors(tBadge.rectTransform, new Vector2(0.68f, 0.64f), new Vector2(0.95f, 0.95f));

                Text tCost = CreateText("CostCD", tacObj.transform, "Cost 2 AP · CD 2", 12, FontStyle.Bold, TextAnchor.MiddleLeft);
                SetAnchors(tCost.rectTransform, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.64f));
                tCost.color = new Color(0.30f, 0.90f, 1f);

                Text tDesc = CreateText("Desc", tacObj.transform, "", 11, FontStyle.Normal, TextAnchor.UpperLeft);
                SetAnchors(tDesc.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.42f));
                tDesc.color = new Color(0.78f, 0.84f, 0.90f);

                prepUI.TacticalItems.Add(new TacticalPrepUI.TacticalCardItemUI
                {
                    CardButton = tacBtn,
                    Background = tacObj.GetComponent<Image>(),
                    NameText = tName,
                    CostCooldownText = tCost,
                    DescText = tDesc,
                    SelectedBadgeText = tBadge
                });
            }

            // 3c. Tổng kết & Vào trận (Right: x 0.778..1.00)
            GameObject summaryPanel = CreateAnchoredPanel("SummaryDock", bottom.transform, new Vector2(0.778f, 0f), new Vector2(1f, 1f), new Color(0.05f, 0.08f, 0.13f, 0.98f));

            Text heroCountTxt = CreateText("HeroCountText", summaryPanel.transform, "Đội hình: 2 / 4 Tướng", 17, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(heroCountTxt.rectTransform, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.96f));
            prepUI.HeroCountText = heroCountTxt;

            Text totalAPTxt = CreateText("TotalAPText", summaryPanel.transform, "AP / Lượt (Total Turn Cost): 6", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(totalAPTxt.rectTransform, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.80f));
            totalAPTxt.color = new Color(0.30f, 0.92f, 1f);
            prepUI.TotalAPText = totalAPTxt;

            Text tacCountTxt = CreateText("TacticalCountText", summaryPanel.transform, "Thẻ phụ trợ: 0 / 2", 16, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetAnchors(tacCountTxt.rectTransform, new Vector2(0.06f, 0.46f), new Vector2(0.94f, 0.62f));
            tacCountTxt.color = new Color(0.35f, 0.95f, 0.65f);
            prepUI.TacticalCountText = tacCountTxt;

            Text hintTxt = CreateText("HintText", summaryPanel.transform, "Kéo thả hoặc chạm để xếp đội hình 2×3.", 12, FontStyle.Normal, TextAnchor.MiddleLeft);
            SetAnchors(hintTxt.rectTransform, new Vector2(0.06f, 0.27f), new Vector2(0.94f, 0.45f));
            hintTxt.color = new Color(0.85f, 0.88f, 0.92f);
            prepUI.HintText = hintTxt;

            Button startBtn = CreateStyledButton("StartBattleButton", summaryPanel.transform, "VÀO TRẬN", new Color(0.95f, 0.68f, 0.18f, 1f), new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.25f), 22);
            startBtn.GetComponentInChildren<Text>().color = new Color(0.08f, 0.06f, 0.02f);
            prepUI.StartBattleButton = startBtn;
            prepUI.StartBattleButtonLabel = startBtn.GetComponentInChildren<Text>();
        }

        // ==========================================
        // HELPERS
        // ==========================================
        private static bool EnsureInputSystemEventSystem()
        {
            bool changed = false;
            EventSystem es = Object.FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem", typeof(EventSystem));
                Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
                es = esObj.GetComponent<EventSystem>();
                changed = true;
            }

            StandaloneInputModule legacyModule = es.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                Undo.DestroyObjectImmediate(legacyModule);
                changed = true;
            }

            InputSystemUIInputModule inputModule = es.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = Undo.AddComponent<InputSystemUIInputModule>(es.gameObject);
                changed = true;
            }

            if (inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
                EditorUtility.SetDirty(inputModule);
                changed = true;
            }

            return changed;
        }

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

        private static GameObject CreateAnchoredPanel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Color? bgColor = null)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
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

            Sprite sp = string.IsNullOrEmpty(spritePath) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null)
            {
                img.sprite = sp;
                img.color = Color.white;
            }
            else if (fallbackColor.a > 0f)
            {
                img.color = fallbackColor;
            }
            else
            {
                img.color = Color.white;
            }
            return img;
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle style, TextAnchor alignment)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            Text text = obj.AddComponent<Text>();
            text.font = GetProjectVietnameseFont();
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Font GetProjectVietnameseFont()
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }

        private static Button CreateStyledButton(string name, Transform parent, string label, Color bgColor, Vector2 aMin, Vector2 aMax, int fontSize)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            SetAnchors(btnObj.GetComponent<RectTransform>(), aMin, aMax);

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;
            Button btn = btnObj.AddComponent<Button>();

            Text txt = CreateText("Label", btnObj.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static Slider CreateStyledSlider(string name, Transform parent, Vector2 aMin, Vector2 aMax)
        {
            GameObject sliderObj = new GameObject(name, typeof(RectTransform));
            sliderObj.transform.SetParent(parent, false);
            SetAnchors(sliderObj.GetComponent<RectTransform>(), aMin, aMax);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            GameObject bgObj = CreateAnchoredPanel("Background", sliderObj.transform, new Vector2(0f, 0.28f), new Vector2(1f, 0.72f), new Color(0.14f, 0.19f, 0.28f, 1f));
            bgObj.GetComponent<Image>().raycastTarget = false;

            GameObject fillArea = CreateAnchoredPanel("Fill Area", sliderObj.transform, new Vector2(0f, 0.28f), new Vector2(1f, 0.72f));
            GameObject fillObj = CreateAnchoredPanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, new Color(0.15f, 0.75f, 0.95f, 1f));
            fillObj.GetComponent<Image>().raycastTarget = false;

            GameObject handleArea = CreateAnchoredPanel("Handle Slide Area", sliderObj.transform, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f));
            GameObject handleObj = CreateAnchoredPanel("Handle", handleArea.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Color(0.96f, 0.77f, 0.26f, 1f));
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(28f, 0f);

            slider.fillRect = fillObj.GetComponent<RectTransform>();
            slider.handleRect = handleRect;
            slider.targetGraphic = handleObj.GetComponent<Image>();
            return slider;
        }

        private static void SerializePrepUIFields(TacticalPrepUI prepUI)
        {
            if (prepUI == null) return;

            SerializedObject so = new SerializedObject(prepUI);
            so.Update();

            AssignPropRef(so, "GoblinStats", prepUI.GoblinStats);
            AssignPropRef(so, "GoblinKingStats", prepUI.GoblinKingStats);
            AssignPropRef(so, "StartBattleButton", prepUI.StartBattleButton);
            AssignPropRef(so, "StartBattleButtonLabel", prepUI.StartBattleButtonLabel);

            SerializedProperty alliedProp = so.FindProperty("AlliedSlots");
            if (alliedProp != null && prepUI.AlliedSlots != null)
            {
                alliedProp.arraySize = prepUI.AlliedSlots.Count;
                for (int i = 0; i < prepUI.AlliedSlots.Count; i++)
                {
                    TacticalPrepUI.AlliedGridSlotUI slot = prepUI.AlliedSlots[i];
                    if (slot == null) continue;
                    SerializedProperty elem = alliedProp.GetArrayElementAtIndex(i);
                    AssignPropRef(elem, "SlotButton", slot.SlotButton);
                    AssignPropRef(elem, "RemoveButton", slot.RemoveButton);
                    AssignPropRef(elem, "Background", slot.Background);
                    AssignPropRef(elem, "PortraitImage", slot.PortraitImage);
                    AssignPropRef(elem, "CoordText", slot.CoordText);
                    AssignPropRef(elem, "HeroNameText", slot.HeroNameText);
                    AssignPropRef(elem, "APBadgeText", slot.APBadgeText);
                    AssignPropRef(elem, "DragHandler", slot.DragHandler);
                }
            }

            SerializedProperty enemyProp = so.FindProperty("EnemySlots");
            if (enemyProp != null && prepUI.EnemySlots != null)
            {
                enemyProp.arraySize = prepUI.EnemySlots.Count;
                for (int i = 0; i < prepUI.EnemySlots.Count; i++)
                {
                    TacticalPrepUI.EnemyGridSlotUI slot = prepUI.EnemySlots[i];
                    if (slot == null) continue;
                    SerializedProperty elem = enemyProp.GetArrayElementAtIndex(i);
                    AssignPropRef(elem, "Background", slot.Background);
                    AssignPropRef(elem, "PortraitImage", slot.PortraitImage);
                    AssignPropRef(elem, "CoordText", slot.CoordText);
                    AssignPropRef(elem, "EnemyNameText", slot.EnemyNameText);
                    AssignPropRef(elem, "StatsText", slot.StatsText);
                    AssignPropRef(elem, "BossBadgeText", slot.BossBadgeText);
                    AssignPropRef(elem, "BossBadgeRoot", slot.BossBadgeRoot);
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignPropRef(SerializedObject so, string propName, Object obj)
        {
            if (so == null) return;
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.objectReferenceValue = obj;
        }

        private static void AssignPropRef(SerializedProperty parentProp, string relName, Object obj)
        {
            if (parentProp == null) return;
            SerializedProperty prop = parentProp.FindPropertyRelative(relName);
            if (prop != null) prop.objectReferenceValue = obj;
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

        private static void DestroyObjectIfFound(string name)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null)
            {
                obj.SetActive(false);
                Undo.DestroyObjectImmediate(obj);
            }
        }
    }
}
