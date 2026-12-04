using System.Collections.Generic;
using System.IO;
using Antigravity.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Antigravity.Editor
{
    public static class Phase4FinalPolishAndAndroidTool
    {
        private const string CombatScenePath = "Assets/Scenes/CombatScene.unity";
        private const string FontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string CardsFolder = "Assets/ScriptableObjects/Cards";
        private const string PrefabUIFolder = "Assets/Prefabs/UI";
        private const string FloatingTextPrefabPath = "Assets/Prefabs/UI/FloatingTextItem.prefab";
        private const string StatusIconPrefabPath = "Assets/Prefabs/UI/StatusIconItem.prefab";
        private const string ApkOutputPath = "Builds/Aurelia_Sunsworn.apk";

        private static readonly string[] LegacyCanvasNames =
        {
            "FigmaCombatCanvas",
            "CombatHUDCanvas",
            "TacticalCombatCanvas"
        };

        [MenuItem("Tools/Antigravity/🚀 Đợt 4: Hoàn thiện Boss Phase 2, VFX Pool & Cấu hình Android")]
        public static void RunPhase4PolishAndAndroidConfig()
        {
            Debug.Log("[Phase4Tool] ===== BẮT ĐẦU ĐỢT 4: BOSS PHASE 2, VFX POOL & CẤU HÌNH ANDROID =====");

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Font uiFont = ResolveVietnameseFont();

            // 1. Sinh 9 CardData mới & gán cho Assassin, Mage, MagmaGolem
            int createdCards = 0;
            int updatedCards = 0;
            SetupRemainingHeroCardsAndPassives(ref createdCards, ref updatedCards);

            // 2. Tạo 2 UI Prefab (FloatingTextItem.prefab & StatusIconItem.prefab)
            GameObject floatingPrefab = CreateOrUpdateFloatingTextPrefab(uiFont);
            StatusIconUI statusIconPrefab = CreateOrUpdateStatusIconPrefab(uiFont);

            // 3. Cập nhật CombatScene.unity
            RebuildCombatSceneWithPhase4(uiFont, floatingPrefab, statusIconPrefab);

            // 4. Cấu hình Android PlayerSettings qua C# API
            ConfigureAndroidPlayerSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Phase4Tool] ===== HOÀN TẤT ĐỢT 4! Thẻ mới: {createdCards}, cập nhật: {updatedCards} | Prefabs: FloatingTextItem + StatusIconItem | CombatScene & Android PlayerSettings đã sẵn sàng! =====");
        }

        [MenuItem("Tools/Antigravity/🃏 Cập nhật CombatScene (Chọn Tướng Mới Hiện 3 Thẻ Lớn)")]
        public static void QuickRebuildCombatSceneForSelectedHeroCards()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Font uiFont = ResolveVietnameseFont();
            GameObject floatingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FloatingTextPrefabPath);
            if (floatingPrefab == null)
            {
                floatingPrefab = CreateOrUpdateFloatingTextPrefab(uiFont);
            }

            StatusIconUI statusIconPrefab = CreateOrUpdateStatusIconPrefab(uiFont);
            AssetDatabase.SaveAssets();

            RebuildCombatSceneWithPhase4(uiFont, floatingPrefab, statusIconPrefab);
            Debug.Log("[Phase4Tool] Đã cập nhật nhanh CombatScene.unity (StatusIconItem 112x24, Pause UI & Chọn Tướng 3 Thẻ Lớn)!");
        }

        [MenuItem("Tools/Antigravity/📦 Build Android APK (Aurelia_Sunsworn.apk)")]
        public static void BuildAndroidApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog(
                    "Chưa cài Android Build Support",
                    "Unity Editor trên máy hiện chưa cài module Android Build Support (SDK/NDK/OpenJDK).\n\nVui lòng mở Unity Hub → Installs → gear icon → Add Modules → chọn Android Build Support để xuất file APK.",
                    "Đã hiểu");
                Debug.LogWarning("[Phase4Tool] Build APK bị hủy: chưa cài module Android Build Support trong Unity.");
                return;
            }

            ConfigureAndroidPlayerSettings();

            List<string> enabledScenes = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                {
                    enabledScenes.Add(s.path);
                }
            }

            if (enabledScenes.Count == 0)
            {
                EditorUtility.DisplayDialog("Lỗi Build Settings", "Không có Scene nào được bật trong File → Build Profiles / Build Settings!", "Đóng");
                return;
            }

            string buildDir = Path.GetDirectoryName(ApkOutputPath);
            if (!string.IsNullOrEmpty(buildDir) && !Directory.Exists(buildDir))
            {
                Directory.CreateDirectory(buildDir);
            }

            Debug.Log($"[Phase4Tool] Bắt đầu build Android APK với {enabledScenes.Count} scenes → {ApkOutputPath}");
            BuildReport report = BuildPipeline.BuildPlayer(enabledScenes.ToArray(), ApkOutputPath, BuildTarget.Android, BuildOptions.None);

            if (report.summary.result == BuildResult.Succeeded)
            {
                float mb = report.summary.totalSize / (1024f * 1024f);
                Debug.Log($"[Phase4Tool] BUILD APK THÀNH CÔNG: {ApkOutputPath} ({mb:F2} MB)");
                EditorUtility.DisplayDialog("Build Android APK Thành Công", $"Đã xuất file APK thành công tại:\n{Path.GetFullPath(ApkOutputPath)}\nDung lượng: {mb:F2} MB", "OK");
            }
            else
            {
                Debug.LogError($"[Phase4Tool] BUILD APK THẤT BẠI: {report.summary.result} (Errors: {report.summary.totalErrors})");
                EditorUtility.DisplayDialog("Build APK Thất Bại", $"Kết quả: {report.summary.result}\nSố lỗi: {report.summary.totalErrors}\nXem Console để biết chi tiết.", "Đóng");
            }
        }

        private static void SetupRemainingHeroCardsAndPassives(ref int created, ref int updated)
        {
            EnsureFolder("Assets", "ScriptableObjects");
            EnsureFolder("Assets/ScriptableObjects", "Cards");

            // 1. Assassin (Chảy máu Bleed / Độc Poison + Dễ tổn thương / Kích nổ DoT)
            CardData assBasic = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Assassin_Basic.asset",
                "CARD_ASSASSIN_BASIC",
                "Nhát Chém Chảy Máu",
                CardType.BasicAttack,
                TargetRange.SingleFrontline,
                cost: 1, cooldown: 0, damageRatio: 1.0f, flatDamage: 0, shieldRatio: 0f, armorPenetration: 0,
                "Đánh đơn Tiền Tuyến gây 100% ATK và gắn 1 tầng Chảy Máu (Bleed, 2 lượt).",
                ref created, ref updated);

            CardData assSkill = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Assassin_Skill.asset",
                "CARD_ASSASSIN_SKILL",
                "Phi Tiêu Độc Dược",
                CardType.Skill,
                TargetRange.SingleFrontline,
                cost: 2, cooldown: 2, damageRatio: 0.8f, flatDamage: 0, shieldRatio: 0f, armorPenetration: 0,
                "Gây 80% ATK, gắn 2 tầng Độc (Poison, 3 lượt) và Dễ Tổn Thương (+50% sát thương chạm HP, 2 lượt).",
                ref created, ref updated);

            CardData assUlt = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Assassin_Ult.asset",
                "CARD_ASSASSIN_ULT",
                "Ám Sát Kích Nổ",
                CardType.Ultimate,
                TargetRange.SingleFrontline,
                cost: 4, cooldown: 4, damageRatio: 1.2f, flatDamage: 0, shieldRatio: 0f, armorPenetration: 20,
                "Gây 120% ATK (+20 Xuyên giáp) và Kích nổ toàn bộ sát thương Độc/Thiêu đốt/Chảy máu đang bám trên mục tiêu.",
                ref created, ref updated);

            UpdateHeroAssetCards(
                "Assets/ScriptableObjects/Assassin_Stats.asset",
                "PASSIVE_ASSASSIN_TOXIC_BLADE",
                "Lưỡi Dao Tẩm Độc",
                "Đòn đánh tích lũy Chảy máu, Độc, Dễ tổn thương và Kích nổ toàn bộ DoT.",
                new List<CardData> { assBasic, assSkill, assUlt });

            // 2. Mage (Thiêu đốt Burn / Mù + Câm Lặng / Bão Lửa Toàn Địch)
            CardData mageBasic = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Mage_Basic.asset",
                "CARD_MAGE_BASIC",
                "Cầu Lửa",
                CardType.BasicAttack,
                TargetRange.SingleFrontline,
                cost: 2, cooldown: 0, damageRatio: 1.0f, flatDamage: 0, shieldRatio: 0f, armorPenetration: 0,
                "Phóng cầu lửa gây 100% ATK và gắn 1 tầng Thiêu Đốt (Burn, 2 lượt; 50% lây sang ô kề cuối lượt).",
                ref created, ref updated);

            CardData mageSkill = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Mage_Skill.asset",
                "CARD_MAGE_SKILL",
                "Sương Mù Hỗn Loạn",
                CardType.Skill,
                TargetRange.BlastRow,
                cost: 2, cooldown: 3, damageRatio: 0.6f, flatDamage: 0, shieldRatio: 0f, armorPenetration: 0,
                "Nổ lan theo hàng (60% tâm / 30% ô kề), gắn Mù (50% đánh trượt) và Câm Lặng (2 lượt).",
                ref created, ref updated);

            CardData mageUlt = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Mage_Ult.asset",
                "CARD_MAGE_ULT",
                "Bão Lửa Thiên Thạch",
                CardType.Ultimate,
                TargetRange.AllEnemies,
                cost: 4, cooldown: 4, damageRatio: 1.3f, flatDamage: 0, shieldRatio: 0f, armorPenetration: 0,
                "Gây 130% ATK sát thương lên toàn bộ kẻ địch và gắn 2 tầng Thiêu Đốt (Burn, 2 lượt).",
                ref created, ref updated);

            UpdateHeroAssetCards(
                "Assets/ScriptableObjects/Mage_Stats.asset",
                "PASSIVE_MAGE_ETERNAL_FLAME",
                "Ngọn Lửa Vĩnh Hằng",
                "Phép thuật lửa gây Thiêu đốt lây lan ô kề, Mù và Câm lặng diện rộng.",
                new List<CardData> { mageBasic, mageSkill, mageUlt });

            // 3. MagmaGolem (Đẩy lùi ForcePush / Trói Root + Khiên / Kéo ForcePull + Blast)
            CardData golemBasic = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Golem_Basic.asset",
                "CARD_GOLEM_BASIC",
                "Cú Đấm Địa Chấn",
                CardType.BasicAttack,
                TargetRange.SingleFrontline,
                cost: 2, cooldown: 0, damageRatio: 1.0f, flatDamage: 0, shieldRatio: 0f, armorPenetration: 0,
                "Gây 100% ATK và Đẩy lùi cưỡng bức (ForcePush) mục tiêu Tiền Tuyến về Hậu Tuyến nếu ô sau trống.",
                ref created, ref updated);

            CardData golemSkill = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Golem_Skill.asset",
                "CARD_GOLEM_SKILL",
                "Trói Dung Nham",
                CardType.Skill,
                TargetRange.SingleFrontline,
                cost: 2, cooldown: 2, damageRatio: 0.7f, flatDamage: 0, shieldRatio: 1.2f, armorPenetration: 0,
                "Gây 70% ATK, Trói chân (Root, 2 lượt) khóa mọi dịch chuyển và tự tạo 120% DEF Khiên.",
                ref created, ref updated);

            CardData golemUlt = CreateOrUpdateCard(
                $"{CardsFolder}/Card_Golem_Ult.asset",
                "CARD_GOLEM_ULT",
                "Hấp Dẫn Nham Thạch",
                CardType.Ultimate,
                TargetRange.PierceColumn,
                cost: 4, cooldown: 3, damageRatio: 1.2f, flatDamage: 0, shieldRatio: 0f, armorPenetration: 0,
                "Kéo (ForcePull) mục tiêu Hậu Tuyến lên Tiền Tuyến rồi giáng đòn Blast 120% ATK (60% ô kề).",
                ref created, ref updated);

            UpdateHeroAssetCards(
                "Assets/ScriptableObjects/MagmaGolem_Stats.asset",
                "PASSIVE_GOLEM_LAVA_CRUST",
                "Vỏ Đá Dung Nham",
                "Khống chế đội hình địch bằng Đẩy lùi, Kéo lên và Trói chân kèm Khiên cứng cáp.",
                new List<CardData> { golemBasic, golemSkill, golemUlt });
        }

        private static CardData CreateOrUpdateCard(
            string assetPath,
            string cardId,
            string cardName,
            CardType cardType,
            TargetRange targetRange,
            int cost,
            int cooldown,
            float damageRatio,
            int flatDamage,
            float shieldRatio,
            int armorPenetration,
            string description,
            ref int createdCount,
            ref int updatedCount)
        {
            CardData card = AssetDatabase.LoadAssetAtPath<CardData>(assetPath);
            if (card == null)
            {
                card = ScriptableObject.CreateInstance<CardData>();
                AssetDatabase.CreateAsset(card, assetPath);
                createdCount++;
            }
            else
            {
                updatedCount++;
            }

            card.CardID = cardId;
            card.CardName = cardName;
            card.CardType = cardType;
            card.TargetRange = targetRange;
            card.CardCost = cost;
            card.Cooldown = cooldown;
            card.CurrentCooldown = 0;
            card.DamageMultiplier = damageRatio;
            card.FlatDamage = flatDamage;
            card.ShieldMultiplier = shieldRatio;
            card.ArmorPenetration = armorPenetration;
            card.Description = description;
            EditorUtility.SetDirty(card);
            return card;
        }

        private static void UpdateHeroAssetCards(
            string heroAssetPath,
            string passiveId,
            string passiveName,
            string passiveDesc,
            List<CardData> cards)
        {
            CharacterStats hero = AssetDatabase.LoadAssetAtPath<CharacterStats>(heroAssetPath);
            if (hero == null)
            {
                Debug.LogWarning($"[Phase4Tool] Không tìm thấy CharacterStats: {heroAssetPath}");
                return;
            }

            hero.PassiveID = passiveId;
            hero.PassiveName = passiveName;
            hero.PassiveDescription = passiveDesc;
            hero.Cards = cards;
            EditorUtility.SetDirty(hero);
        }

        private static GameObject CreateOrUpdateFloatingTextPrefab(Font uiFont)
        {
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "UI");

            GameObject root = new GameObject("FloatingTextItem", typeof(RectTransform));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, 56f);

            Text txt = root.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = "-100";
            txt.fontSize = 24;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            Shadow shadow = root.AddComponent<Shadow>();
            shadow.effectColor = Color.black;
            shadow.effectDistance = new Vector2(2f, -2f);

            root.AddComponent<CanvasGroup>();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, FloatingTextPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static StatusIconUI CreateOrUpdateStatusIconPrefab(Font uiFont)
        {
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "UI");

            GameObject root = new GameObject("StatusIconItem", typeof(RectTransform));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(68f, 16f);

            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.2f, 0.3f, 0.45f, 0.96f);
            bg.raycastTarget = false;

            LayoutElement le = root.AddComponent<LayoutElement>();
            le.preferredWidth = 68f;
            le.preferredHeight = 16f;
            le.minWidth = 60f;
            le.minHeight = 15f;

            StatusIconUI iconUI = root.AddComponent<StatusIconUI>();
            iconUI.IconImage = bg;

            Text codeTxt = CreateText("CodeText", root.transform, uiFont, "CH", 9, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRectAnchors(codeTxt.rectTransform, 0.03f, 0f, 0.54f, 1f);
            ConfigureBestFitSingleLine(codeTxt, 7, 9);
            iconUI.CodeText = codeTxt;

            Text stackTxt = CreateText("StackText", root.transform, uiFont, "x2", 9, FontStyle.Bold, new Color(1.0f, 0.90f, 0.30f), TextAnchor.MiddleCenter);
            SetRectAnchors(stackTxt.rectTransform, 0.54f, 0f, 0.72f, 1f);
            ConfigureBestFitSingleLine(stackTxt, 7, 9);
            iconUI.StackText = stackTxt;

            Text durTxt = CreateText("DurationText", root.transform, uiFont, "(2L)", 8, FontStyle.Normal, Color.white, TextAnchor.MiddleRight);
            SetRectAnchors(durTxt.rectTransform, 0.72f, 0f, 0.97f, 1f);
            ConfigureBestFitSingleLine(durTxt, 7, 9);
            iconUI.DurationText = durTxt;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, StatusIconPrefabPath);
            Object.DestroyImmediate(root);
            return saved != null ? saved.GetComponent<StatusIconUI>() : null;
        }

        private static void ConfigureBestFitSingleLine(Text txt, int minSize, int maxSize)
        {
            if (txt == null) return;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static void RebuildCombatSceneWithPhase4(Font uiFont, GameObject floatingPrefab, StatusIconUI statusIconPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(CombatScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[Phase4Tool] Không mở được scene: {CombatScenePath}");
                return;
            }

            EnsureEventSystemWithNewInputSystem();
            EnsureGameManagers();
            RemoveLegacySceneObjects();

            GameObject canvasObj = new GameObject("TacticalCombatCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            TacticalCombatUI combatUI = canvasObj.AddComponent<TacticalCombatUI>();
            combatUI.StatusIconPrefab = statusIconPrefab;

            GameObject backdrop = CreatePanel("CombatBackdrop", canvasObj.transform, new Color(0.043f, 0.063f, 0.098f, 1f));
            StretchFull(backdrop.GetComponent<RectTransform>());
            Image backdropImg = backdrop.GetComponent<Image>();
            backdropImg.preserveAspect = false;
            backdropImg.raycastTarget = false;
            combatUI.ArenaBackgroundImage = backdropImg;

            GameObject safeRoot = CreateUIObject("SafeAreaRoot", canvasObj.transform);
            StretchFull(safeRoot.GetComponent<RectTransform>());
            SafeAreaFitter fitter = safeRoot.AddComponent<SafeAreaFitter>();
            fitter.ConformX = true;
            fitter.ConformY = true;

            BuildTopHudBar(safeRoot.transform, combatUI, uiFont);
            BuildCombatBannerStrip(safeRoot.transform, combatUI, uiFont);
            BuildBattlefieldPanel(safeRoot.transform, combatUI, uiFont);
            BuildBottomCardDock(safeRoot.transform, combatUI, uiFont);

            // Lớp hoạt ảnh lao đánh & chém kiếm (nằm TRÊN 2 lưới, DƯỚI FloatingTextLayer & Modals)
            GameObject combatAnimLayer = CreateUIObject("CombatAnimationLayer", safeRoot.transform);
            RectTransform combatAnimLayerRt = combatAnimLayer.GetComponent<RectTransform>();
            StretchFull(combatAnimLayerRt);
            combatUI.CombatAnimationLayer = combatAnimLayerRt;

            // Lớp nổi cho ObjectPool FloatingTextManager (nằm trên CombatAnimationLayer & Card Dock, dưới ResultModal & PauseModal)
            GameObject floatingLayer = CreateUIObject("FloatingTextLayer", safeRoot.transform);
            RectTransform floatingLayerRt = floatingLayer.GetComponent<RectTransform>();
            StretchFull(floatingLayerRt);

            BuildResultModal(safeRoot.transform, combatUI, uiFont);
            BuildPauseModal(safeRoot.transform, combatUI, uiFont);
            WireFallbackAssets(combatUI);
            VerifyAndSerializeCombatUI(combatUI);

            // Gắn ObjectPool + FloatingTextManager lên FloatingTextSystem
            GameObject vfxSystem = new GameObject("FloatingTextSystem");
            ObjectPool pool = vfxSystem.AddComponent<ObjectPool>();
            pool.Prefab = floatingPrefab;
            pool.InitialSize = 24;

            FloatingTextManager ftMgr = vfxSystem.AddComponent<FloatingTextManager>();
            ftMgr.TextPool = pool;
            ftMgr.FloatingTextPrefab = floatingPrefab;
            ftMgr.FloatingContainer = floatingLayerRt;

            EditorUtility.SetDirty(combatUI);
            EditorUtility.SetDirty(canvasObj);
            EditorUtility.SetDirty(vfxSystem);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureEventSystemWithNewInputSystem()
        {
            EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                eventSystem = esObj.AddComponent<EventSystem>();
            }

            StandaloneInputModule legacy = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacy != null) Object.DestroyImmediate(legacy);

            InputSystemUIInputModule inputMod = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (inputMod == null) inputMod = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            if (inputMod.actionsAsset == null) inputMod.AssignDefaultActions();
            EditorUtility.SetDirty(eventSystem.gameObject);
        }

        private static void EnsureGameManagers()
        {
            GameObject mgrObj = GameObject.Find("GameManagers");
            if (mgrObj == null) mgrObj = new GameObject("GameManagers");
            if (mgrObj.GetComponent<GridManager>() == null) mgrObj.AddComponent<GridManager>();
            if (mgrObj.GetComponent<TurnManager>() == null) mgrObj.AddComponent<TurnManager>();
            EditorUtility.SetDirty(mgrObj);
        }

        private static void RemoveLegacySceneObjects()
        {
            for (int i = 0; i < LegacyCanvasNames.Length; i++)
            {
                GameObject old = GameObject.Find(LegacyCanvasNames[i]);
                while (old != null)
                {
                    Object.DestroyImmediate(old);
                    old = GameObject.Find(LegacyCanvasNames[i]);
                }
            }

            FigmaMobileCombatUI[] oldCombat = Object.FindObjectsByType<FigmaMobileCombatUI>(FindObjectsInactive.Include);
            for (int i = 0; i < oldCombat.Length; i++)
            {
                if (oldCombat[i] != null) Object.DestroyImmediate(oldCombat[i].gameObject);
            }

            GameObject oldVfx = GameObject.Find("FloatingTextSystem");
            while (oldVfx != null)
            {
                Object.DestroyImmediate(oldVfx);
                oldVfx = GameObject.Find("FloatingTextSystem");
            }

            FloatingTextManager[] oldFts = Object.FindObjectsByType<FloatingTextManager>(FindObjectsInactive.Include);
            for (int i = 0; i < oldFts.Length; i++)
            {
                if (oldFts[i] != null) Object.DestroyImmediate(oldFts[i].gameObject);
            }

            ObjectPool[] oldPools = Object.FindObjectsByType<ObjectPool>(FindObjectsInactive.Include);
            for (int i = 0; i < oldPools.Length; i++)
            {
                if (oldPools[i] != null) Object.DestroyImmediate(oldPools[i].gameObject);
            }
        }

        private static void BuildTopHudBar(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject topBar = CreatePanel("TopHudBar", parent, new Color(0.07f, 0.10f, 0.16f, 0.96f));
            RectTransform rt = topBar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(16f, -72f);
            rt.offsetMax = new Vector2(-16f, -6f);

            combatUI.StageTitleText = CreateText("StageTitleText", topBar.transform, uiFont, "Ải 1: Tiền Đồn Goblin", 20, FontStyle.Bold, new Color(0.96f, 0.82f, 0.42f), TextAnchor.MiddleLeft);
            SetRectAnchors(combatUI.StageTitleText.rectTransform, 0.01f, 0.46f, 0.32f, 0.96f);
            ConfigureBestFitSingleLine(combatUI.StageTitleText, 14, 20);

            combatUI.EnvironmentText = CreateText("EnvironmentText", topBar.transform, uiFont, "Môi trường: Bình nguyên quang đãng", 13, FontStyle.Normal, new Color(0.66f, 0.78f, 0.94f), TextAnchor.MiddleLeft);
            SetRectAnchors(combatUI.EnvironmentText.rectTransform, 0.01f, 0.06f, 0.32f, 0.48f);
            ConfigureBestFitSingleLine(combatUI.EnvironmentText, 10, 14);

            combatUI.TurnPhaseText = CreateText("TurnPhaseText", topBar.transform, uiFont, "LƯỢT 1 | PHE TA HÀNH ĐỘNG", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            SetRectAnchors(combatUI.TurnPhaseText.rectTransform, 0.33f, 0.48f, 0.63f, 0.96f);
            ConfigureBestFitSingleLine(combatUI.TurnPhaseText, 13, 18);

            combatUI.ApValueText = CreateText("ApValueText", topBar.transform, uiFont, "AP: 6 / 6", 19, FontStyle.Bold, new Color(0.42f, 0.90f, 1.0f), TextAnchor.MiddleCenter);
            SetRectAnchors(combatUI.ApValueText.rectTransform, 0.33f, 0.05f, 0.63f, 0.50f);
            ConfigureBestFitSingleLine(combatUI.ApValueText, 14, 19);

            combatUI.TacticalMoveButton = CreateActionButton("TacticalMoveButton", topBar.transform, uiFont, "DI CHUYỂN (1 AP)", 14, new Color(0.12f, 0.36f, 0.47f, 1f), out Text moveTxt);
            combatUI.TacticalMoveButtonText = moveTxt;
            ConfigureBestFitSingleLine(moveTxt, 11, 14);
            SetRectAnchors(combatUI.TacticalMoveButton.GetComponent<RectTransform>(), 0.64f, 0.14f, 0.77f, 0.86f);

            combatUI.EndTurnButton = CreateActionButton("EndTurnButton", topBar.transform, uiFont, "KẾT THÚC LƯỢT", 14, new Color(0.71f, 0.25f, 0.16f, 1f), out Text endTxt);
            combatUI.EndTurnButtonText = endTxt;
            ConfigureBestFitSingleLine(endTxt, 11, 14);
            SetRectAnchors(combatUI.EndTurnButton.GetComponent<RectTransform>(), 0.78f, 0.14f, 0.90f, 0.86f);

            combatUI.PauseButton = CreateActionButton("PauseButton", topBar.transform, uiFont, "|| TẠM DỪNG", 14, new Color(0.18f, 0.24f, 0.34f, 1f), out Text pauseTxt);
            ConfigureBestFitSingleLine(pauseTxt, 10, 14);
            SetRectAnchors(combatUI.PauseButton.GetComponent<RectTransform>(), 0.91f, 0.14f, 0.99f, 0.86f);
        }

        private static void BuildCombatBannerStrip(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject strip = CreatePanel("CombatBannerStrip", parent, new Color(0.06f, 0.09f, 0.14f, 0.90f));
            RectTransform rt = strip.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(16f, -124f);
            rt.offsetMax = new Vector2(-16f, -78f);

            combatUI.ActionBannerText = CreateText("ActionBannerText", strip.transform, uiFont, "Chọn một lá bài ở dưới hoặc bấm [DI CHUYỂN] để ra lệnh cho Tướng.", 15, FontStyle.Bold, new Color(0.95f, 0.97f, 1.0f), TextAnchor.MiddleLeft);
            SetRectAnchors(combatUI.ActionBannerText.rectTransform, 0.01f, 0.06f, 0.58f, 0.94f);
            ConfigureBestFitSingleLine(combatUI.ActionBannerText, 11, 15);

            combatUI.CombatLogHistoryText = CreateText("CombatLogHistoryText", strip.transform, uiFont, "• Sẵn sàng giao tranh.", 12, FontStyle.Normal, new Color(0.74f, 0.82f, 0.92f), TextAnchor.MiddleLeft);
            SetRectAnchors(combatUI.CombatLogHistoryText.rectTransform, 0.595f, 0.04f, 0.99f, 0.96f);
            ConfigureBestFitSingleLine(combatUI.CombatLogHistoryText, 9, 12);
        }

        private static void BuildBattlefieldPanel(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject arena = CreateUIObject("BattlefieldPanel", parent);
            RectTransform rt = arena.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(16f, 294f);
            rt.offsetMax = new Vector2(-16f, -132f);

            GameObject playerSide = CreatePanel("PlayerGridSide", arena.transform, new Color(0f, 0f, 0f, 0f));
            playerSide.GetComponent<Image>().raycastTarget = false;
            SetRectAnchors(playerSide.GetComponent<RectTransform>(), 0.0f, 0.0f, 0.34f, 1.0f);
            BuildGridHeaders(playerSide.transform, uiFont, true);

            GameObject playerGridContainer = CreateUIObject("PlayerCellsContainer", playerSide.transform);
            RectTransform pgRt = playerGridContainer.GetComponent<RectTransform>();
            pgRt.anchorMin = Vector2.zero;
            pgRt.anchorMax = Vector2.one;
            pgRt.offsetMin = new Vector2(4f, 6f);
            pgRt.offsetMax = new Vector2(-4f, -32f);

            combatUI.PlayerCells = new TacticalCombatUI.CombatCellSlot[6];
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    int visualCol = r == 0 ? 1 : 0;
                    combatUI.PlayerCells[idx] = CreateCellSlot(playerGridContainer.transform, uiFont, true, r, c, visualCol);
                }
            }

            GameObject centerVs = CreateUIObject("CenterVsDivider", arena.transform);
            SetRectAnchors(centerVs.GetComponent<RectTransform>(), 0.34f, 0.0f, 0.66f, 1.0f);
            Text vsText = CreateText("VsText", centerVs.transform, uiFont, "VS", 18, FontStyle.Bold, new Color(0.98f, 0.78f, 0.25f, 0.50f), TextAnchor.MiddleCenter);
            SetRectAnchors(vsText.rectTransform, 0.35f, 0.90f, 0.65f, 0.99f);
            Text lockHint = CreateText("FrontlineLockHint", centerVs.transform, uiFont, "Tiền Tuyến chắn đòn Hậu Tuyến", 11, FontStyle.Normal, new Color(0.68f, 0.78f, 0.90f, 0.55f), TextAnchor.MiddleCenter);
            SetRectAnchors(lockHint.rectTransform, 0.15f, 0.82f, 0.85f, 0.90f);

            GameObject enemySide = CreatePanel("EnemyGridSide", arena.transform, new Color(0f, 0f, 0f, 0f));
            enemySide.GetComponent<Image>().raycastTarget = false;
            SetRectAnchors(enemySide.GetComponent<RectTransform>(), 0.66f, 0.0f, 1.0f, 1.0f);
            BuildGridHeaders(enemySide.transform, uiFont, false);

            GameObject enemyGridContainer = CreateUIObject("EnemyCellsContainer", enemySide.transform);
            RectTransform egRt = enemyGridContainer.GetComponent<RectTransform>();
            egRt.anchorMin = Vector2.zero;
            egRt.anchorMax = Vector2.one;
            egRt.offsetMin = new Vector2(4f, 6f);
            egRt.offsetMax = new Vector2(-4f, -32f);

            combatUI.EnemyCells = new TacticalCombatUI.CombatCellSlot[6];
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    int visualCol = r == 0 ? 0 : 1;
                    combatUI.EnemyCells[idx] = CreateCellSlot(enemyGridContainer.transform, uiFont, false, r, c, visualCol);
                }
            }
        }

        private static void BuildGridHeaders(Transform sideParent, Font uiFont, bool isPlayerSide)
        {
            GameObject header = CreateUIObject("GridHeaders", sideParent);
            RectTransform hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.offsetMin = new Vector2(4f, -30f);
            hRt.offsetMax = new Vector2(-4f, -2f);

            string leftLabel = isPlayerSide ? "HẬU TUYẾN (HT)" : "TIỀN TUYẾN (TT)";
            string rightLabel = isPlayerSide ? "TIỀN TUYẾN (TT)" : "HẬU TUYẾN (HT)";
            Color leftColor = isPlayerSide ? new Color(0.58f, 0.72f, 0.90f, 0.85f) : new Color(1.0f, 0.55f, 0.55f, 0.85f);
            Color rightColor = isPlayerSide ? new Color(0.45f, 0.88f, 0.72f, 0.85f) : new Color(0.84f, 0.64f, 0.68f, 0.85f);

            Text lText = CreateText("LeftColumnLabel", header.transform, uiFont, leftLabel, 12, FontStyle.Bold, leftColor, TextAnchor.MiddleCenter);
            SetRectAnchors(lText.rectTransform, 0.0f, 0.0f, 0.46f, 1.0f);
            AddTextLegibilityOutline(lText.gameObject);

            Text rText = CreateText("RightColumnLabel", header.transform, uiFont, rightLabel, 12, FontStyle.Bold, rightColor, TextAnchor.MiddleCenter);
            SetRectAnchors(rText.rectTransform, 0.54f, 0.0f, 1.0f, 1.0f);
            AddTextLegibilityOutline(rText.gameObject);
        }

        private static TacticalCombatUI.CombatCellSlot CreateCellSlot(Transform container, Font uiFont, bool isPlayerSide, int row, int col, int visualCol)
        {
            float minX = visualCol == 0 ? 0.0f : 0.54f;
            float maxX = visualCol == 0 ? 0.46f : 1.0f;

            float slotHeight = 0.312f;
            float gapY = 0.032f;
            float maxY = 1.0f - col * (slotHeight + gapY);
            float minY = Mathf.Max(0f, maxY - slotHeight);

            string coordName = $"{(isPlayerSide ? "Player" : "Enemy")}_Cell_R{row}_C{col}";
            GameObject cellObj = CreatePanel(coordName, container, new Color(1f, 1f, 1f, 0f));
            RectTransform cellRt = cellObj.GetComponent<RectTransform>();
            SetRectAnchors(cellRt, minX, minY, maxX, maxY);

            Button btn = cellObj.AddComponent<Button>();
            Image bgImg = cellObj.GetComponent<Image>();
            bgImg.raycastTarget = true;
            btn.targetGraphic = bgImg;

            // Đĩa bệ đứng elip gọn dưới chân (~167x40 px) thay khung chữ nhật lớn để lộ tối đa sàn đấu
            Color pedestalColor = isPlayerSide
                ? new Color(0.14f, 0.30f, 0.48f, 0.52f)
                : new Color(0.45f, 0.16f, 0.22f, 0.52f);
            GameObject pedestalObj = CreatePanel("PedestalDisc", cellObj.transform, pedestalColor);
            SetRectAnchors(pedestalObj.GetComponent<RectTransform>(), 0.21f, 0.23f, 0.79f, 0.44f);
            Image pedestalImg = pedestalObj.GetComponent<Image>();
            pedestalImg.raycastTarget = false;

            GameObject highlightObj = CreatePanel("HighlightFrame", cellObj.transform, new Color(1f, 0.35f, 0.3f, 0.55f));
            SetRectAnchors(highlightObj.GetComponent<RectTransform>(), 0.19f, 0.21f, 0.81f, 0.46f);
            Image highlightImg = highlightObj.GetComponent<Image>();
            highlightImg.raycastTarget = false;
            highlightObj.SetActive(false);

            GameObject selectedHeroBorder = null;
            if (isPlayerSide)
            {
                selectedHeroBorder = CreatePanel("SelectedHeroBorder", cellObj.transform, new Color(1.0f, 0.86f, 0.22f, 0.95f));
                SetRectAnchors(selectedHeroBorder.GetComponent<RectTransform>(), 0.18f, 0.20f, 0.82f, 0.47f);
                selectedHeroBorder.GetComponent<Image>().raycastTarget = false;
                selectedHeroBorder.SetActive(false);
            }

            string emptyCoord = $"{(row == 0 ? "TT" : "HT")} {col + 1}";
            Text emptyText = CreateText("EmptyLabel", cellObj.transform, uiFont, emptyCoord, 11, FontStyle.Bold, new Color(0.65f, 0.78f, 0.92f, 0.65f), TextAnchor.MiddleCenter);
            SetRectAnchors(emptyText.rectTransform, 0.23f, 0.25f, 0.77f, 0.42f);
            ConfigureBestFitSingleLine(emptyText, 9, 12);

            GameObject visualRoot = CreateUIObject("UnitVisualRoot", cellObj.transform);
            RectTransform visualRt = visualRoot.GetComponent<RectTransform>();
            StretchFull(visualRt);

            // Bóng đổ mềm dưới chân & Ảnh đứng toàn thân (~60% giữa ô, chừa trên cho nhãn gọn, dưới cho 3 thanh)
            GameObject shadowObj = CreatePanel("GroundShadow", visualRoot.transform, new Color(0f, 0f, 0f, 0.72f));
            SetRectAnchors(shadowObj.GetComponent<RectTransform>(), 0.26f, 0.28f, 0.74f, 0.38f);
            Image groundShadowImg = shadowObj.GetComponent<Image>();
            groundShadowImg.raycastTarget = false;

            GameObject portraitObj = CreatePanel("Portrait", visualRoot.transform, Color.white);
            RectTransform portraitRt = portraitObj.GetComponent<RectTransform>();
            portraitRt.pivot = new Vector2(0.5f, 0f);
            SetRectAnchors(portraitRt, 0.22f, 0.31f, 0.78f, 0.91f);
            Image portraitImg = portraitObj.GetComponent<Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;

            // Dải tên rút gọn + ATK|DEF gọn phía trên đầu nhân vật
            Text nameText = CreateText("NameText", visualRoot.transform, uiFont, "Unit", 11, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRectAnchors(nameText.rectTransform, 0.08f, 0.905f, 0.56f, 1.02f);
            ConfigureBestFitSingleLine(nameText, 8, 11);
            AddTextLegibilityOutline(nameText.gameObject);

            Text statsText = CreateText("StatsText", visualRoot.transform, uiFont, "20 | 80", 10, FontStyle.Bold, new Color(0.75f, 0.88f, 1.0f), TextAnchor.MiddleRight);
            SetRectAnchors(statsText.rectTransform, 0.56f, 0.905f, 0.92f, 1.02f);
            ConfigureBestFitSingleLine(statsText, 7, 10);
            AddTextLegibilityOutline(statsText.gameObject);

            Text passiveBadge = CreateText("PassiveBadgeText", visualRoot.transform, uiFont, string.Empty, 9, FontStyle.Bold, new Color(0.55f, 0.94f, 0.82f), TextAnchor.MiddleCenter);
            SetRectAnchors(passiveBadge.rectTransform, 0.08f, 0.80f, 0.92f, 0.90f);
            passiveBadge.gameObject.SetActive(false);

            // Cụm 3 thanh chỉ số thu gọn quanh bệ (~204 px) + Hàng StatusIconUI (~68x16 px)
            Color hpColor = isPlayerSide ? new Color(0.18f, 0.80f, 0.44f, 1f) : new Color(0.92f, 0.28f, 0.30f, 1f);
            Slider hpSlider = CreateBarSlider("HpSlider", visualRoot.transform, new Color(0.08f, 0.06f, 0.10f, 0.95f), hpColor);
            SetRectAnchors(hpSlider.GetComponent<RectTransform>(), 0.145f, 0.228f, 0.855f, 0.305f);

            Text hpText = CreateText("HpText", hpSlider.transform, uiFont, "1800/1800", 10, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchFull(hpText.rectTransform);
            ConfigureBestFitSingleLine(hpText, 7, 10);
            AddTextLegibilityOutline(hpText.gameObject);

            Slider shieldSlider = CreateBarSlider("ShieldSlider", visualRoot.transform, new Color(0.07f, 0.14f, 0.22f, 0.92f), new Color(0.22f, 0.74f, 0.97f, 1f));
            SetRectAnchors(shieldSlider.GetComponent<RectTransform>(), 0.145f, 0.165f, 0.855f, 0.222f);

            Text shieldText = CreateText("ShieldText", shieldSlider.transform, uiFont, string.Empty, 9, FontStyle.Bold, new Color(0.86f, 0.97f, 1.0f), TextAnchor.MiddleCenter);
            StretchFull(shieldText.rectTransform);
            ConfigureBestFitSingleLine(shieldText, 7, 9);
            AddTextLegibilityOutline(shieldText.gameObject);

            Slider resourceSlider = CreateBarSlider("ResourceSlider", visualRoot.transform, new Color(0.07f, 0.10f, 0.18f, 0.92f), new Color(0.18f, 0.48f, 0.86f, 1f));
            SetRectAnchors(resourceSlider.GetComponent<RectTransform>(), 0.145f, 0.098f, 0.855f, 0.160f);
            Image resourceFillImg = resourceSlider.fillRect != null ? resourceSlider.fillRect.GetComponent<Image>() : null;

            Text resourceText = CreateText("ResourceText", resourceSlider.transform, uiFont, "ULT SẴN | +5AP", 9, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchFull(resourceText.rectTransform);
            ConfigureBestFitSingleLine(resourceText, 7, 9);
            AddTextLegibilityOutline(resourceText.gameObject);

            // Khối UI Boss Phase 2 + Uy Quyền đặt đồng vị trí thanh Resource
            GameObject bossPhaseRoot = CreateUIObject("BossPhaseBarRoot", visualRoot.transform);
            SetRectAnchors(bossPhaseRoot.GetComponent<RectTransform>(), 0.10f, 0.096f, 0.90f, 0.162f);

            Text bossPhaseText = CreateText("BossPhaseBadgeText", bossPhaseRoot.transform, uiFont, "PHASE 1/2", 9, FontStyle.Bold, new Color(1.0f, 0.82f, 0.25f), TextAnchor.MiddleLeft);
            SetRectAnchors(bossPhaseText.rectTransform, 0.0f, 0.0f, 0.28f, 1.0f);
            ConfigureBestFitSingleLine(bossPhaseText, 7, 9);
            AddTextLegibilityOutline(bossPhaseText.gameObject);

            Slider bossBar2 = CreateBarSlider("BossSecondHpBarSlider", bossPhaseRoot.transform, new Color(0.16f, 0.08f, 0.08f, 0.95f), new Color(0.98f, 0.56f, 0.16f, 1f));
            SetRectAnchors(bossBar2.GetComponent<RectTransform>(), 0.29f, 0.15f, 0.54f, 0.85f);

            Text royalBadge = CreateText("RoyalAuthorityBadgeText", bossPhaseRoot.transform, uiFont, "UY QUYỀN (150 DEF)", 8, FontStyle.Bold, new Color(1.0f, 0.84f, 0.22f), TextAnchor.MiddleRight);
            SetRectAnchors(royalBadge.rectTransform, 0.55f, 0.0f, 1.0f, 1.0f);
            ConfigureBestFitSingleLine(royalBadge, 6, 9);
            AddTextLegibilityOutline(royalBadge.gameObject);
            bossPhaseRoot.SetActive(false);

            // Hàng StatusIconUI dưới cùng (~68x16 px xếp ngang)
            GameObject statusContainerObj = CreateUIObject("StatusIconsContainer", visualRoot.transform);
            SetRectAnchors(statusContainerObj.GetComponent<RectTransform>(), 0.08f, 0.005f, 0.92f, 0.092f);
            HorizontalLayoutGroup hlg = statusContainerObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 3f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            Text statusText = CreateText("StatusBadgesText", visualRoot.transform, uiFont, string.Empty, 9, FontStyle.Bold, new Color(1.0f, 0.82f, 0.40f), TextAnchor.MiddleCenter);
            SetRectAnchors(statusText.rectTransform, 0.08f, 0.005f, 0.92f, 0.092f);
            ConfigureBestFitSingleLine(statusText, 7, 9);
            statusText.gameObject.SetActive(false);

            // Số fallback nếu chưa dùng FloatingTextManager
            Text popupText = CreateText("FloatingPopupText", cellObj.transform, uiFont, "-100", 20, FontStyle.Bold, new Color(1.0f, 0.35f, 0.30f), TextAnchor.MiddleCenter);
            RectTransform popRt = popupText.rectTransform;
            popRt.anchorMin = new Vector2(0.15f, 0.48f);
            popRt.anchorMax = new Vector2(0.85f, 0.92f);
            popRt.offsetMin = Vector2.zero;
            popRt.offsetMax = Vector2.zero;
            Shadow popShadow = popupText.gameObject.AddComponent<Shadow>();
            popShadow.effectColor = Color.black;
            popShadow.effectDistance = new Vector2(2f, -2f);
            popupText.gameObject.SetActive(false);

            return new TacticalCombatUI.CombatCellSlot
            {
                IsPlayerSide = isPlayerSide,
                Row = row,
                Column = col,
                CellButton = btn,
                BackgroundImage = bgImg,
                PedestalDisc = pedestalImg,
                HighlightFrame = highlightImg,
                SelectedHeroBorder = selectedHeroBorder,
                UnitVisualRoot = visualRt,
                PortraitImage = portraitImg,
                NameText = nameText,
                StatsText = statsText,
                HpSlider = hpSlider,
                HpText = hpText,
                ShieldSlider = shieldSlider,
                ShieldText = shieldText,
                StatusBadgesText = statusText,
                EmptyLabelText = emptyText,
                FloatingPopupText = popupText,
                StatusIconsContainer = statusContainerObj.transform,
                PassiveBadgeText = passiveBadge,
                BossPhaseBarRoot = bossPhaseRoot,
                BossPhaseBadgeText = bossPhaseText,
                RoyalAuthorityBadgeText = royalBadge,
                BossSecondHpBarSlider = bossBar2,
                GroundShadow = groundShadowImg,
                ResourceSlider = resourceSlider,
                ResourceFillImage = resourceFillImg,
                ResourceText = resourceText
            };
        }

        private static void BuildBottomCardDock(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject dock = CreateUIObject("BottomCardsPanel", parent);
            RectTransform rt = dock.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(16f, 10f);
            rt.offsetMax = new Vector2(-16f, 286f);

            GameObject heroPanel = CreatePanel("HeroCardsPanel", dock.transform, new Color(0.06f, 0.09f, 0.14f, 0.92f));
            SetRectAnchors(heroPanel.GetComponent<RectTransform>(), 0.0f, 0.0f, 0.71f, 1.0f);

            Text heroTitle = CreateText("HeroCardsHeader", heroPanel.transform, uiFont, "THẺ BÀI TƯỚNG (Chạm Tướng trên bàn cờ → Hiện 3 thẻ kỹ năng)", 13, FontStyle.Bold, new Color(0.62f, 0.78f, 0.96f), TextAnchor.MiddleLeft);
            SetRectAnchors(heroTitle.rectTransform, 0.015f, 0.90f, 0.98f, 0.99f);

            GameObject heroGridObj = CreateUIObject("HeroCardsGrid", heroPanel.transform);
            RectTransform heroGridRt = heroGridObj.GetComponent<RectTransform>();
            heroGridRt.anchorMin = Vector2.zero;
            heroGridRt.anchorMax = Vector2.one;
            heroGridRt.offsetMin = new Vector2(14f, 8f);
            heroGridRt.offsetMax = new Vector2(-14f, -28f);

            GridLayoutGroup heroGrid = heroGridObj.AddComponent<GridLayoutGroup>();
            heroGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            heroGrid.constraintCount = 3;
            heroGrid.cellSize = new Vector2(424f, 232f);
            heroGrid.spacing = new Vector2(14f, 0f);
            heroGrid.childAlignment = TextAnchor.MiddleCenter;

            combatUI.HeroCardSlots = new TacticalCombatUI.CombatCardSlot[3];
            for (int i = 0; i < 3; i++)
            {
                combatUI.HeroCardSlots[i] = CreateCardSlot($"HeroCardSlot_{i + 1}", heroGridObj.transform, uiFont, false);
                if (combatUI.HeroCardSlots[i].CardButton != null)
                {
                    combatUI.HeroCardSlots[i].CardButton.gameObject.SetActive(false);
                }
            }

            Text heroHint = CreateText(
                "HeroCardsHintText",
                heroPanel.transform,
                uiFont,
                "Chạm vào 1 tướng phe ta trên bàn cờ để mở 3 thẻ kỹ năng",
                20,
                FontStyle.Bold,
                new Color(0.76f, 0.87f, 0.98f, 0.92f),
                TextAnchor.MiddleCenter);
            RectTransform heroHintRt = heroHint.rectTransform;
            heroHintRt.anchorMin = Vector2.zero;
            heroHintRt.anchorMax = Vector2.one;
            heroHintRt.offsetMin = new Vector2(28f, 10f);
            heroHintRt.offsetMax = new Vector2(-28f, -30f);
            combatUI.HeroCardsHintText = heroHint;

            GameObject tacPanel = CreatePanel("TacticalCardsPanel", dock.transform, new Color(0.09f, 0.07f, 0.15f, 0.92f));
            SetRectAnchors(tacPanel.GetComponent<RectTransform>(), 0.72f, 0.0f, 1.0f, 1.0f);

            Text tacTitle = CreateText("TacticalCardsHeader", tacPanel.transform, uiFont, "THẺ CHIẾN THUẬT (BỘ BỔ TRỢ)", 13, FontStyle.Bold, new Color(0.84f, 0.71f, 1.0f), TextAnchor.MiddleLeft);
            SetRectAnchors(tacTitle.rectTransform, 0.03f, 0.90f, 0.97f, 0.99f);

            GameObject tacGridObj = CreateUIObject("TacticalCardsGrid", tacPanel.transform);
            RectTransform tacGridRt = tacGridObj.GetComponent<RectTransform>();
            tacGridRt.anchorMin = Vector2.zero;
            tacGridRt.anchorMax = Vector2.one;
            tacGridRt.offsetMin = new Vector2(10f, 6f);
            tacGridRt.offsetMax = new Vector2(-10f, -28f);

            GridLayoutGroup tacGrid = tacGridObj.AddComponent<GridLayoutGroup>();
            tacGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            tacGrid.constraintCount = 2;
            tacGrid.cellSize = new Vector2(238f, 114f);
            tacGrid.spacing = new Vector2(8f, 6f);
            tacGrid.childAlignment = TextAnchor.UpperLeft;

            combatUI.TacticalCardSlots = new TacticalCombatUI.CombatCardSlot[4];
            for (int i = 0; i < 4; i++)
            {
                combatUI.TacticalCardSlots[i] = CreateCardSlot($"TacticalCardSlot_{i + 1}", tacGridObj.transform, uiFont, true);
            }
        }

        private static TacticalCombatUI.CombatCardSlot CreateCardSlot(string name, Transform parent, Font uiFont, bool isTactical)
        {
            Color baseColor = isTactical
                ? new Color(0.22f, 0.16f, 0.32f, 0.96f)
                : new Color(0.14f, 0.20f, 0.32f, 0.96f);

            GameObject cardObj = CreatePanel(name, parent, baseColor);
            Button btn = cardObj.AddComponent<Button>();
            Image bgImg = cardObj.GetComponent<Image>();
            btn.targetGraphic = bgImg;

            GameObject borderHighlight = CreatePanel("SelectedBorder", cardObj.transform, new Color(0.98f, 0.75f, 0.15f, 0.35f));
            StretchFull(borderHighlight.GetComponent<RectTransform>());
            Image borderImg = borderHighlight.GetComponent<Image>();
            borderImg.raycastTarget = false;
            borderHighlight.SetActive(false);

            GameObject artObj = CreatePanel("ArtworkImage", cardObj.transform, new Color(1f, 1f, 1f, 0.35f));
            StretchFull(artObj.GetComponent<RectTransform>());
            Image artImg = artObj.GetComponent<Image>();
            artImg.raycastTarget = false;
            artObj.SetActive(false);

            Text headerTag;
            Text costText;
            Text cooldownText = null;
            Text titleText;
            Text statsLine;
            Text descriptionText = null;

            if (!isTactical)
            {
                headerTag = CreateText("HeaderTag", cardObj.transform, uiFont, "Tướng • Cơ Bản", 13, FontStyle.Bold, new Color(0.68f, 0.84f, 0.98f), TextAnchor.MiddleLeft);
                SetRectAnchors(headerTag.rectTransform, 0.04f, 0.80f, 0.64f, 0.96f);

                GameObject costBadge = CreatePanel("CostBadge", cardObj.transform, new Color(0.05f, 0.08f, 0.14f, 0.96f));
                SetRectAnchors(costBadge.GetComponent<RectTransform>(), 0.66f, 0.79f, 0.80f, 0.96f);
                costBadge.GetComponent<Image>().raycastTarget = false;
                costText = CreateText("CostText", costBadge.transform, uiFont, "2 AP", 15, FontStyle.Bold, new Color(1.0f, 0.90f, 0.25f), TextAnchor.MiddleCenter);
                StretchFull(costText.rectTransform);

                GameObject cdBadge = CreatePanel("CdBadge", cardObj.transform, new Color(0.11f, 0.15f, 0.25f, 0.96f));
                SetRectAnchors(cdBadge.GetComponent<RectTransform>(), 0.82f, 0.79f, 0.96f, 0.96f);
                cdBadge.GetComponent<Image>().raycastTarget = false;
                cooldownText = CreateText("CooldownText", cdBadge.transform, uiFont, "CD 0", 13, FontStyle.Bold, new Color(0.75f, 0.88f, 1.0f), TextAnchor.MiddleCenter);
                StretchFull(cooldownText.rectTransform);

                titleText = CreateText("TitleText", cardObj.transform, uiFont, "Tên Thẻ Bài", 19, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
                SetRectAnchors(titleText.rectTransform, 0.04f, 0.59f, 0.96f, 0.78f);

                statsLine = CreateText("StatsLineText", cardObj.transform, uiFont, "1 Địch R0 | 100% ATK", 13, FontStyle.Bold, new Color(0.58f, 0.90f, 1.0f), TextAnchor.MiddleLeft);
                SetRectAnchors(statsLine.rectTransform, 0.04f, 0.45f, 0.96f, 0.58f);

                GameObject descBg = CreatePanel("DescriptionBg", cardObj.transform, new Color(0.04f, 0.06f, 0.11f, 0.72f));
                SetRectAnchors(descBg.GetComponent<RectTransform>(), 0.04f, 0.05f, 0.96f, 0.43f);
                descBg.GetComponent<Image>().raycastTarget = false;

                descriptionText = CreateText("DescriptionText", descBg.transform, uiFont, "Mô tả chi tiết kỹ năng...", 13, FontStyle.Normal, new Color(0.88f, 0.92f, 0.98f), TextAnchor.UpperLeft);
                descriptionText.lineSpacing = 1.05f;
                descriptionText.resizeTextForBestFit = true;
                descriptionText.resizeTextMinSize = 10;
                descriptionText.resizeTextMaxSize = 13;
                RectTransform descRt = descriptionText.rectTransform;
                descRt.anchorMin = Vector2.zero;
                descRt.anchorMax = Vector2.one;
                descRt.offsetMin = new Vector2(10f, 5f);
                descRt.offsetMax = new Vector2(-10f, -5f);
            }
            else
            {
                headerTag = CreateText("HeaderTag", cardObj.transform, uiFont, "CHIẾN THUẬT", 11, FontStyle.Bold, new Color(0.68f, 0.80f, 0.96f), TextAnchor.MiddleLeft);
                SetRectAnchors(headerTag.rectTransform, 0.06f, 0.76f, 0.75f, 0.96f);

                GameObject costBadge = CreatePanel("CostBadge", cardObj.transform, new Color(0.05f, 0.08f, 0.14f, 0.95f));
                SetRectAnchors(costBadge.GetComponent<RectTransform>(), 0.77f, 0.73f, 0.95f, 0.96f);
                costBadge.GetComponent<Image>().raycastTarget = false;
                costText = CreateText("CostText", costBadge.transform, uiFont, "2", 15, FontStyle.Bold, new Color(1.0f, 0.90f, 0.25f), TextAnchor.MiddleCenter);
                StretchFull(costText.rectTransform);

                titleText = CreateText("TitleText", cardObj.transform, uiFont, "Tên Thẻ Bài", 15, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
                SetRectAnchors(titleText.rectTransform, 0.06f, 0.34f, 0.94f, 0.73f);

                statsLine = CreateText("StatsLineText", cardObj.transform, uiFont, "1 Địch R0 | 100% ATK", 12, FontStyle.Normal, new Color(0.76f, 0.90f, 1.0f), TextAnchor.MiddleLeft);
                SetRectAnchors(statsLine.rectTransform, 0.06f, 0.06f, 0.94f, 0.32f);
            }

            GameObject overlay = CreatePanel("LockOverlay", cardObj.transform, new Color(0.03f, 0.05f, 0.08f, 0.80f));
            StretchFull(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().raycastTarget = false;
            Text overlayText = CreateText("OverlayText", overlay.transform, uiFont, "HỒI: 2L", isTactical ? 16 : 22, FontStyle.Bold, new Color(1.0f, 0.42f, 0.42f), TextAnchor.MiddleCenter);
            StretchFull(overlayText.rectTransform);
            overlay.SetActive(false);

            return new TacticalCombatUI.CombatCardSlot
            {
                CardButton = btn,
                BackgroundImage = bgImg,
                ArtworkImage = artImg,
                BorderHighlightImage = borderImg,
                HeaderTagText = headerTag,
                CostText = costText,
                CooldownText = cooldownText,
                TitleText = titleText,
                StatsLineText = statsLine,
                DescriptionText = descriptionText,
                OverlayObject = overlay,
                OverlayText = overlayText,
                IsTactical = isTactical
            };
        }

        private static void BuildResultModal(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject modal = CreatePanel("ResultModal", parent, new Color(0.02f, 0.03f, 0.06f, 0.86f));
            StretchFull(modal.GetComponent<RectTransform>());
            modal.GetComponent<Image>().raycastTarget = true;
            combatUI.ResultModal = modal;

            GameObject card = CreatePanel("ResultCard", modal.transform, new Color(0.08f, 0.11f, 0.18f, 0.98f));
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(860f, 430f);

            combatUI.ResultTitleText = CreateText("ResultTitleText", card.transform, uiFont, "CHIẾN THẮNG!", 38, FontStyle.Bold, new Color(1.0f, 0.85f, 0.25f), TextAnchor.MiddleCenter);
            SetRectAnchors(combatUI.ResultTitleText.rectTransform, 0.05f, 0.72f, 0.95f, 0.93f);

            combatUI.ResultDescText = CreateText("ResultDescText", card.transform, uiFont, "Toàn bộ kẻ địch đã bị tiêu diệt!", 19, FontStyle.Normal, new Color(0.84f, 0.89f, 0.96f), TextAnchor.MiddleCenter);
            SetRectAnchors(combatUI.ResultDescText.rectTransform, 0.06f, 0.34f, 0.94f, 0.70f);

            GameObject buttonRow = CreateUIObject("ResultButtonRow", card.transform);
            RectTransform rowRt = buttonRow.GetComponent<RectTransform>();
            SetRectAnchors(rowRt, 0.05f, 0.08f, 0.95f, 0.26f);

            HorizontalLayoutGroup rowLayout = buttonRow.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 14f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;

            Button nextStageButton = CreateActionButton("NextStageButton", buttonRow.transform, uiFont, "SANG ẢI 2", 18, new Color(0.86f, 0.54f, 0.10f, 1f), out _);
            nextStageButton.gameObject.SetActive(false);

            combatUI.RetryButton = CreateActionButton("RetryButton", buttonRow.transform, uiFont, "ĐÁNH LẠI", 18, new Color(0.14f, 0.42f, 0.99f, 1f), out _);
            combatUI.ReturnPrepButton = CreateActionButton("ReturnPrepButton", buttonRow.transform, uiFont, "VỀ ĐỘI HÌNH", 18, new Color(0.12f, 0.56f, 0.43f, 1f), out _);
            combatUI.ReturnLobbyButton = CreateActionButton("ReturnLobbyButton", buttonRow.transform, uiFont, "VỀ SẢNH", 18, new Color(0.28f, 0.33f, 0.41f, 1f), out _);

            SerializedObject combatSo = new SerializedObject(combatUI);
            combatSo.Update();
            SerializedProperty nextStageProp = combatSo.FindProperty("NextStageButton");
            if (nextStageProp != null)
            {
                nextStageProp.objectReferenceValue = nextStageButton;
            }
            combatSo.ApplyModifiedPropertiesWithoutUndo();

            modal.SetActive(false);
        }

        private static void BuildPauseModal(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject modal = CreatePanel("PauseModal", parent, new Color(0.02f, 0.03f, 0.06f, 0.88f));
            StretchFull(modal.GetComponent<RectTransform>());
            modal.GetComponent<Image>().raycastTarget = true;
            combatUI.PauseModal = modal;

            GameObject card = CreatePanel("PauseCard", modal.transform, new Color(0.08f, 0.11f, 0.18f, 0.98f));
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(540f, 520f);

            Text title = CreateText("PauseTitleText", card.transform, uiFont, "TẠM DỪNG TRẬN ĐẤU", 28, FontStyle.Bold, new Color(0.96f, 0.82f, 0.32f), TextAnchor.MiddleCenter);
            SetRectAnchors(title.rectTransform, 0.06f, 0.83f, 0.94f, 0.96f);

            Text subtitle = CreateText("PauseSubtitleText", card.transform, uiFont, "Tiến trình trận đấu hiện tại được giữ nguyên.", 14, FontStyle.Normal, new Color(0.76f, 0.84f, 0.94f), TextAnchor.MiddleCenter);
            SetRectAnchors(subtitle.rectTransform, 0.06f, 0.74f, 0.94f, 0.83f);

            combatUI.PauseResumeButton = CreateActionButton("PauseResumeButton", card.transform, uiFont, "TIẾP TỤC CHIẾN ĐẤU", 18, new Color(0.14f, 0.48f, 0.92f, 1f), out _);
            SetRectAnchors(combatUI.PauseResumeButton.GetComponent<RectTransform>(), 0.10f, 0.60f, 0.90f, 0.72f);

            combatUI.PauseMuteButton = CreateActionButton("PauseMuteButton", card.transform, uiFont, "ÂM THANH: BẬT (Bấm để tắt)", 16, new Color(0.16f, 0.32f, 0.46f, 1f), out Text muteTxt);
            combatUI.PauseMuteButtonText = muteTxt;
            SetRectAnchors(combatUI.PauseMuteButton.GetComponent<RectTransform>(), 0.10f, 0.46f, 0.90f, 0.58f);

            combatUI.PauseRetryButton = CreateActionButton("PauseRetryButton", card.transform, uiFont, "CHƠI LẠI ẢI NÀY", 17, new Color(0.18f, 0.42f, 0.76f, 1f), out _);
            SetRectAnchors(combatUI.PauseRetryButton.GetComponent<RectTransform>(), 0.10f, 0.32f, 0.90f, 0.44f);

            combatUI.PauseReturnPrepButton = CreateActionButton("PauseReturnPrepButton", card.transform, uiFont, "VỀ ĐỘI HÌNH", 17, new Color(0.14f, 0.52f, 0.40f, 1f), out _);
            SetRectAnchors(combatUI.PauseReturnPrepButton.GetComponent<RectTransform>(), 0.10f, 0.18f, 0.90f, 0.30f);

            combatUI.PauseReturnLobbyButton = CreateActionButton("PauseReturnLobbyButton", card.transform, uiFont, "VỀ SẢNH CHÍNH", 17, new Color(0.46f, 0.19f, 0.22f, 1f), out _);
            SetRectAnchors(combatUI.PauseReturnLobbyButton.GetComponent<RectTransform>(), 0.10f, 0.04f, 0.90f, 0.16f);

            modal.SetActive(false);
        }

        private static void WireFallbackAssets(TacticalCombatUI combatUI)
        {
            combatUI.FallbackPaladinStats = AssetDatabase.LoadAssetAtPath<CharacterStats>("Assets/ScriptableObjects/Paladin_Stats.asset");
            combatUI.FallbackSniperStats = AssetDatabase.LoadAssetAtPath<CharacterStats>("Assets/ScriptableObjects/Sniper_Stats.asset");
            combatUI.FallbackGoblinStats = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/ScriptableObjects/Enemies/Goblin_Stats.asset");
            combatUI.FallbackGoblinKingStats = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/ScriptableObjects/Enemies/GoblinKing_Stats.asset");

            combatUI.FallbackTacticalCards = new List<CardData>();
            string[] tacticalPaths =
            {
                "Assets/ScriptableObjects/Cards/Card_Tactical_Shield.asset",
                "Assets/ScriptableObjects/Cards/Card_Tactical_AttackUp.asset",
                "Assets/ScriptableObjects/Cards/Card_Tactical_Cleanse.asset",
                "Assets/ScriptableObjects/Cards/Card_Tactical_Heal.asset"
            };

            for (int i = 0; i < tacticalPaths.Length; i++)
            {
                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(tacticalPaths[i]);
                if (card != null)
                {
                    combatUI.FallbackTacticalCards.Add(card);
                }
            }
        }

        private static void VerifyAndSerializeCombatUI(TacticalCombatUI combatUI)
        {
            if (combatUI == null) return;

            SerializedObject so = new SerializedObject(combatUI);
            so.Update();

            SyncCellArrayProperties(so, "PlayerCells", combatUI.PlayerCells);
            SyncCellArrayProperties(so, "EnemyCells", combatUI.EnemyCells);
            SyncCardArrayProperties(so, "HeroCardSlots", combatUI.HeroCardSlots);
            SyncCardArrayProperties(so, "TacticalCardSlots", combatUI.TacticalCardSlots);

            SerializedProperty pauseBtnProp = so.FindProperty("PauseButton");
            if (pauseBtnProp != null) pauseBtnProp.objectReferenceValue = combatUI.PauseButton;
            SerializedProperty pauseModalProp = so.FindProperty("PauseModal");
            if (pauseModalProp != null) pauseModalProp.objectReferenceValue = combatUI.PauseModal;
            SerializedProperty resultModalProp = so.FindProperty("ResultModal");
            if (resultModalProp != null) resultModalProp.objectReferenceValue = combatUI.ResultModal;
            SerializedProperty arenaBgProp = so.FindProperty("ArenaBackgroundImage");
            if (arenaBgProp != null) arenaBgProp.objectReferenceValue = combatUI.ArenaBackgroundImage;
            SerializedProperty animLayerProp = so.FindProperty("CombatAnimationLayer");
            if (animLayerProp != null) animLayerProp.objectReferenceValue = combatUI.CombatAnimationLayer;

            SerializedProperty nextStageProp = so.FindProperty("NextStageButton");
            if (nextStageProp != null && nextStageProp.objectReferenceValue == null && combatUI.ResultModal != null)
            {
                Transform nextTf = combatUI.ResultModal.transform.Find("ResultCard/ResultButtonRow/NextStageButton");
                if (nextTf != null) nextStageProp.objectReferenceValue = nextTf.GetComponent<Button>();
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(combatUI);
        }

        private static void SyncCellArrayProperties(SerializedObject so, string arrayPropName, TacticalCombatUI.CombatCellSlot[] slots)
        {
            SerializedProperty arrProp = so.FindProperty(arrayPropName);
            if (arrProp == null || slots == null) return;
            arrProp.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                TacticalCombatUI.CombatCellSlot slot = slots[i];
                if (slot == null) continue;
                SerializedProperty elem = arrProp.GetArrayElementAtIndex(i);
                AssignRelativeRef(elem, "CellButton", slot.CellButton);
                AssignRelativeRef(elem, "BackgroundImage", slot.BackgroundImage);
                AssignRelativeRef(elem, "PedestalDisc", slot.PedestalDisc);
                AssignRelativeRef(elem, "HighlightFrame", slot.HighlightFrame);
                AssignRelativeRef(elem, "SelectedHeroBorder", slot.SelectedHeroBorder);
                AssignRelativeRef(elem, "UnitVisualRoot", slot.UnitVisualRoot);
                AssignRelativeRef(elem, "PortraitImage", slot.PortraitImage);
                AssignRelativeRef(elem, "NameText", slot.NameText);
                AssignRelativeRef(elem, "StatsText", slot.StatsText);
                AssignRelativeRef(elem, "HpSlider", slot.HpSlider);
                AssignRelativeRef(elem, "HpText", slot.HpText);
                AssignRelativeRef(elem, "ShieldSlider", slot.ShieldSlider);
                AssignRelativeRef(elem, "ShieldText", slot.ShieldText);
                AssignRelativeRef(elem, "StatusBadgesText", slot.StatusBadgesText);
                AssignRelativeRef(elem, "EmptyLabelText", slot.EmptyLabelText);
                AssignRelativeRef(elem, "FloatingPopupText", slot.FloatingPopupText);
                AssignRelativeRef(elem, "StatusIconsContainer", slot.StatusIconsContainer);
                AssignRelativeRef(elem, "PassiveBadgeText", slot.PassiveBadgeText);
                AssignRelativeRef(elem, "BossPhaseBarRoot", slot.BossPhaseBarRoot);
                AssignRelativeRef(elem, "BossPhaseBadgeText", slot.BossPhaseBadgeText);
                AssignRelativeRef(elem, "RoyalAuthorityBadgeText", slot.RoyalAuthorityBadgeText);
                AssignRelativeRef(elem, "BossSecondHpBarSlider", slot.BossSecondHpBarSlider);
                AssignRelativeRef(elem, "GroundShadow", slot.GroundShadow);
                AssignRelativeRef(elem, "ResourceSlider", slot.ResourceSlider);
                AssignRelativeRef(elem, "ResourceFillImage", slot.ResourceFillImage);
                AssignRelativeRef(elem, "ResourceText", slot.ResourceText);
            }
        }

        private static void SyncCardArrayProperties(SerializedObject so, string arrayPropName, TacticalCombatUI.CombatCardSlot[] slots)
        {
            SerializedProperty arrProp = so.FindProperty(arrayPropName);
            if (arrProp == null || slots == null) return;
            arrProp.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                TacticalCombatUI.CombatCardSlot slot = slots[i];
                if (slot == null) continue;
                SerializedProperty elem = arrProp.GetArrayElementAtIndex(i);
                AssignRelativeRef(elem, "CardButton", slot.CardButton);
                AssignRelativeRef(elem, "BackgroundImage", slot.BackgroundImage);
                AssignRelativeRef(elem, "ArtworkImage", slot.ArtworkImage);
                AssignRelativeRef(elem, "BorderHighlightImage", slot.BorderHighlightImage);
                AssignRelativeRef(elem, "HeaderTagText", slot.HeaderTagText);
                AssignRelativeRef(elem, "CostText", slot.CostText);
                AssignRelativeRef(elem, "CooldownText", slot.CooldownText);
                AssignRelativeRef(elem, "TitleText", slot.TitleText);
                AssignRelativeRef(elem, "StatsLineText", slot.StatsLineText);
                AssignRelativeRef(elem, "DescriptionText", slot.DescriptionText);
                AssignRelativeRef(elem, "OverlayObject", slot.OverlayObject);
                AssignRelativeRef(elem, "OverlayText", slot.OverlayText);
            }
        }

        private static void AssignRelativeRef(SerializedProperty parentProp, string relativeName, Object value)
        {
            if (parentProp == null) return;
            SerializedProperty child = parentProp.FindPropertyRelative(relativeName);
            if (child != null)
            {
                child.objectReferenceValue = value;
            }
        }

        private static void AddTextLegibilityOutline(GameObject textObj)
        {
            if (textObj == null) return;
            Outline outline = textObj.GetComponent<Outline>();
            if (outline == null) outline = textObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "Antigravity Studio";
            PlayerSettings.productName = "Aurelia: Sunsworn";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.antigravity.aureliasunsworn");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            Debug.Log("[Phase4Tool] Đã cấu hình PlayerSettings Android: Aurelia: Sunsworn | com.antigravity.aureliasunsworn | Landscape Only | IL2CPP | ARM64 | MinSDK 26.");
        }

        private static Font ResolveVietnameseFont()
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font != null) return font;

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) return font;

            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreateOutlineBorder(string name, Transform parent, Color borderColor, float thickness)
        {
            GameObject root = CreateUIObject(name, parent);
            StretchFull(root.GetComponent<RectTransform>());

            string[] edgeNames = { "Top", "Bottom", "Left", "Right" };
            Vector2[] minAnchors = { new Vector2(0f, 1f), Vector2.zero, Vector2.zero, new Vector2(1f, 0f) };
            Vector2[] maxAnchors = { Vector2.one, new Vector2(1f, 0f), new Vector2(0f, 1f), Vector2.one };
            Vector2[] minOffsets = { new Vector2(0f, -thickness), Vector2.zero, Vector2.zero, new Vector2(-thickness, 0f) };
            Vector2[] maxOffsets = { Vector2.zero, new Vector2(0f, thickness), new Vector2(thickness, 0f), Vector2.zero };

            for (int i = 0; i < edgeNames.Length; i++)
            {
                GameObject edge = CreatePanel(edgeNames[i], root.transform, borderColor);
                edge.GetComponent<Image>().raycastTarget = false;
                RectTransform rt = edge.GetComponent<RectTransform>();
                rt.anchorMin = minAnchors[i];
                rt.anchorMax = maxAnchors[i];
                rt.offsetMin = minOffsets[i];
                rt.offsetMax = maxOffsets[i];
            }

            return root;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int fontSize, FontStyle style, Color color, TextAnchor alignment)
        {
            GameObject go = CreateUIObject(name, parent);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateActionButton(string name, Transform parent, Font font, string label, int fontSize, Color bgColor, out Text labelText)
        {
            GameObject go = CreatePanel(name, parent, bgColor);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            labelText = CreateText("Label", go.transform, font, label, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchFull(labelText.rectTransform);
            return btn;
        }

        private static Slider CreateBarSlider(string name, Transform parent, Color bgColor, Color fillColor)
        {
            GameObject root = CreatePanel(name, parent, bgColor);
            root.GetComponent<Image>().raycastTarget = false;

            Slider slider = root.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            GameObject fillArea = CreateUIObject("Fill Area", root.transform);
            StretchFull(fillArea.GetComponent<RectTransform>());

            GameObject fillObj = CreatePanel("Fill", fillArea.transform, fillColor);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            StretchFull(fillRt);
            fillObj.GetComponent<Image>().raycastTarget = false;

            slider.fillRect = fillRt;
            slider.handleRect = null;
            return slider;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetRectAnchors(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
