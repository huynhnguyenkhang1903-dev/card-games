using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using Antigravity.Editor;
using Antigravity.UI;

namespace Antigravity.EditorTools
{
    public static class Phase5FullIntegrationTool
    {
        private const string BootScenePath = "Assets/Scenes/BootScene.unity";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenuScene.unity";
        private const string PrepScenePath = "Assets/Scenes/PrepScene.unity";
        private const string CombatScenePath = "Assets/Scenes/CombatScene.unity";
        private const string VietnameseFontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

        [MenuItem("Tools/Antigravity/🚀 Triển Khai Toàn Diện 7 Tính Năng (Phase 5)")]
        public static void RunFullIntegration()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Debug.Log("[Phase5] ===== BẮT ĐẦU TRIỂN KHAI TOÀN DIỆN & VÁ LỖI SAU ĐỢT 5 =====");

            // Bước 1: Chuẩn hóa TextureImporter cho toàn bộ Sprites
            ConfigureAllTexturesAsSprites();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Bước 2: Tạo Animations, Animator, Prefabs cho 5 Tướng & Enemies (đồng bộ Boss Phase 2 Minion)
            CharacterAnimationAutoSetup.BuildAllCharacters();
            BuildEnemies();

            // Bước 3: Gán CardArtwork cho toàn bộ 19 thẻ bài
            AssignCardArtworks();

            // Bước 4: Chuẩn hóa BootScene (SafeAreaFitter + LiberationSans.ttf) & Sảnh chờ MainMenuScene
            IntegrateBootScene();
            IntegrateMainMenuScene();

            // Bước 5: Cập nhật PrepScene & tái tạo CombatScene (3 thẻ lớn + ArtworkImage + Fallbacks)
            IntegratePrepScene();
            IntegrateCombatScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Phase5] ===== HOÀN TẤT 100% TOÀN BỘ 7 HẠNG MỤC YÊU CẦU! =====");
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Antigravity - Hoàn tất", 
                    "ĐÃ HOÀN TẤT TOÀN BỘ 7 TÍNH NĂNG:\n\n" +
                    "1. Sửa hiển thị Xạ thủ (Sniper Portrait, FullBody, Prefab, Animation)\n" +
                    "2. Thêm Animation cho Sniper, Goblin và Goblin King\n" +
                    "3. Bán nhân vật trong shop & sảnh thu hồi vàng\n" +
                    "4. Vòng quay may mắn (Lucky Wheel 8 ô phần thưởng + Hiệu ứng quay)\n" +
                    "5. Xem quảng cáo nhận thưởng (Rewarded Ad Manager + 500 Vàng + 20 KC)\n" +
                    "6. Nền đồ họa Thánh địa Sảnh chờ & Hiệu ứng chuyển động (Breathing + Bụi sáng Motes + Glow)\n" +
                    "7. Gán hình ảnh minh họa cho toàn bộ 19 thẻ bài chiến thuật!", 
                    "Tuyệt vời");
            }
        }

        // =========================================================================
        // 1. CONFIGURE TEXTURES
        // =========================================================================
        private static void ConfigureAllTexturesAsSprites()
        {
            string[] searchFolders = new string[]
            {
                "Assets/Sprites/Heroes",
                "Assets/Sprites/Enemies",
                "Assets/Sprites/Cards",
                "Assets/Sprites/UI_Figma"
            };

            foreach (string folder in searchFolders)
            {
                if (!Directory.Exists(folder)) continue;
                string[] files = Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories);
                foreach (string file in files)
                {
                    string assetPath = file.Replace("\\", "/");
                    TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (ti != null)
                    {
                        bool changed = false;
                        if (ti.textureType != TextureImporterType.Sprite)
                        {
                            ti.textureType = TextureImporterType.Sprite;
                            changed = true;
                        }
                        if (ti.spriteImportMode != SpriteImportMode.Single)
                        {
                            ti.spriteImportMode = SpriteImportMode.Single;
                            changed = true;
                        }
                        if (!ti.alphaIsTransparency)
                        {
                            ti.alphaIsTransparency = true;
                            changed = true;
                        }
                        if (changed)
                        {
                            ti.SaveAndReimport();
                        }
                    }
                }
            }
            AssetDatabase.Refresh();
        }

        // =========================================================================
        // 2. BUILD SNIPER HERO & PREFAB
        // =========================================================================
        private static void BuildSniperHero()
        {
            string spriteDir = "Assets/Sprites/Heroes/Sniper";
            string animDir = "Assets/Animations/Heroes/Sniper";
            EnsureFolder("Assets/Animations/Heroes", "Sniper");
            EnsureFolder("Assets", "Prefabs");

            List<Sprite> sprites = new List<Sprite>();
            for (int i = 0; i < 30; i++)
            {
                string path = $"{spriteDir}/Sniper_{i:D2}.png";
                Sprite sp = LoadSpriteSafe(path);
                if (sp != null) sprites.Add(sp);
            }

            if (sprites.Count == 0)
            {
                Debug.LogWarning("[Phase5] Chưa tìm thấy sprites Sniper tại: " + spriteDir);
                return;
            }

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            // Idle clip (0..11)
            int idleCount = Mathf.Min(12, sprites.Count);
            AnimationClip idleClip = new AnimationClip { frameRate = 12 };
            ObjectReferenceKeyframe[] idleKeys = new ObjectReferenceKeyframe[idleCount];
            for (int i = 0; i < idleCount; i++)
            {
                idleKeys[i] = new ObjectReferenceKeyframe { time = i / 12f, value = sprites[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(idleClip, binding, idleKeys);
            var idleSettings = AnimationUtility.GetAnimationClipSettings(idleClip);
            idleSettings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(idleClip, idleSettings);
            string idleClipPath = $"{animDir}/Sniper_Idle.anim";
            AssetDatabase.CreateAsset(idleClip, idleClipPath);

            // Attack clip (12..29)
            AnimationClip attackClip = new AnimationClip { frameRate = 15 };
            ObjectReferenceKeyframe[] attackKeys = new ObjectReferenceKeyframe[sprites.Count];
            for (int i = 0; i < sprites.Count; i++)
            {
                attackKeys[i] = new ObjectReferenceKeyframe { time = i / 15f, value = sprites[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(attackClip, binding, attackKeys);
            var attackSettings = AnimationUtility.GetAnimationClipSettings(attackClip);
            attackSettings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(attackClip, attackSettings);
            string attackClipPath = $"{animDir}/Sniper_Attack.anim";
            AssetDatabase.CreateAsset(attackClip, attackClipPath);

            // Controller
            string controllerPath = $"{animDir}/Sniper_Controller.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            var stateMachine = controller.layers[0].stateMachine;
            var idleState = stateMachine.AddState("Idle");
            idleState.motion = idleClip;
            stateMachine.defaultState = idleState;

            var attackState = stateMachine.AddState("Attack");
            attackState.motion = attackClip;

            var toAttack = idleState.AddTransition(attackState);
            toAttack.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            toAttack.hasExitTime = false;
            toAttack.duration = 0.05f;

            var toIdle = attackState.AddTransition(idleState);
            toIdle.hasExitTime = true;
            toIdle.exitTime = 1.0f;
            toIdle.duration = 0.05f;

            // Prefab GameObject
            GameObject go = new GameObject("Sniper");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSpriteSafe($"{spriteDir}/Sniper_FullBody.png") ?? (sprites.Count > 0 ? sprites[0] : null);
            sr.sortingOrder = 5;

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.1f, 1.6f);
            col.offset = new Vector2(0f, 0.8f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var unit = go.AddComponent<BattleUnit>();
            unit.UnitName = "Xạ Thủ Tinh Anh (Sniper)";
            unit.MaxHP = 700;
            unit.CurrentHP = 700;
            unit.CurrentATK = 140;
            unit.CurrentDEF = 10;
            unit.APContribution = 1;
            unit.IsPlayerSide = true;

            go.AddComponent<StatusEffectController>();
            HeroSniper heroSniper = go.AddComponent<HeroSniper>();
            heroSniper.Unit = unit;

            // CharacterStats asset
            string statsPath = "Assets/ScriptableObjects/Sniper_Stats.asset";
            CharacterStats statsAsset = AssetDatabase.LoadAssetAtPath<CharacterStats>(statsPath);
            if (statsAsset == null)
            {
                statsAsset = ScriptableObject.CreateInstance<CharacterStats>();
                AssetDatabase.CreateAsset(statsAsset, statsPath);
            }

            statsAsset.CharacterID = "HERO_SNIPER";
            statsAsset.CharacterName = "Xạ Thủ Tinh Anh (Sniper)";
            statsAsset.BaseHP = 700;
            statsAsset.BaseATK = 140;
            statsAsset.BaseDEF = 10;
            statsAsset.APContribution = 1;
            statsAsset.Portrait = LoadSpriteSafe($"{spriteDir}/Sniper_Portrait.png");
            statsAsset.FullBody = LoadSpriteSafe($"{spriteDir}/Sniper_FullBody.png");

            unit.CharacterData = statsAsset;

            string prefabPath = "Assets/Prefabs/Sniper.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            statsAsset.CharacterPrefab = savedPrefab;
            EditorUtility.SetDirty(statsAsset);
            GameObject.DestroyImmediate(go);

            Debug.Log("[Phase5] Đã thiết lập xong Sniper Prefab, Animations và ScriptableObject!");
        }

        // =========================================================================
        // 3. BUILD ENEMIES (GOBLIN & GOBLIN KING)
        // =========================================================================
        private static void BuildEnemies()
        {
            EnsureFolder("Assets/Animations", "Enemies");

            // 3a. Goblin
            BuildSingleEnemy("Goblin", "Yêu Tinh (Goblin)",
                GameBalanceConfig.GoblinHP, GameBalanceConfig.GoblinATK, GameBalanceConfig.GoblinDEF,
                "Assets/Sprites/Enemies/Goblin", "Assets/Animations/Enemies/Goblin",
                "Assets/ScriptableObjects/Enemies/Goblin_Stats.asset", false);
            AssetDatabase.SaveAssets();

            // 3b. Goblin King (đồng bộ 800 HP x 2, 90 ATK, 30 DEF & GoblinMinionPrefab từ GameBalanceConfig)
            BuildSingleEnemy("GoblinKing", "Vua Goblin (Boss)",
                GameBalanceConfig.Phase1HP, GameBalanceConfig.BossATK, GameBalanceConfig.BossPhase1DEF,
                "Assets/Sprites/Enemies/GoblinKing", "Assets/Animations/Enemies/GoblinKing",
                "Assets/ScriptableObjects/Enemies/GoblinKing_Stats.asset", true);
        }

        private static void BuildSingleEnemy(string key, string displayName, int hp, int atk, int def,
            string spriteDir, string animDir, string statsPath, bool isBoss)
        {
            EnsureFolder("Assets/Animations/Enemies", key);

            List<Sprite> sprites = new List<Sprite>();
            for (int i = 0; i < 30; i++)
            {
                string path = $"{spriteDir}/{key}_{i:D2}.png";
                Sprite sp = LoadSpriteSafe(path);
                if (sp != null) sprites.Add(sp);
            }

            Debug.Log($"[Phase5] Load được {sprites.Count} sprites cho {key} tại {spriteDir}");
            if (sprites.Count == 0) return;

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            // Idle
            AnimationClip idleClip = new AnimationClip { frameRate = 12 };
            ObjectReferenceKeyframe[] idleKeys = new ObjectReferenceKeyframe[12];
            for (int i = 0; i < 12; i++)
            {
                idleKeys[i] = new ObjectReferenceKeyframe { time = i / 12f, value = sprites[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(idleClip, binding, idleKeys);
            var idleSettings = AnimationUtility.GetAnimationClipSettings(idleClip);
            idleSettings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(idleClip, idleSettings);
            AssetDatabase.CreateAsset(idleClip, $"{animDir}/{key}_Idle.anim");

            // Attack
            AnimationClip attackClip = new AnimationClip { frameRate = 15 };
            ObjectReferenceKeyframe[] attackKeys = new ObjectReferenceKeyframe[sprites.Count];
            for (int i = 0; i < sprites.Count; i++)
            {
                attackKeys[i] = new ObjectReferenceKeyframe { time = i / 15f, value = sprites[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(attackClip, binding, attackKeys);
            var attackSettings = AnimationUtility.GetAnimationClipSettings(attackClip);
            attackSettings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(attackClip, attackSettings);
            AssetDatabase.CreateAsset(attackClip, $"{animDir}/{key}_Attack.anim");

            // Controller
            string controllerPath = $"{animDir}/{key}_Controller.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            var sm = controller.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var attackState = sm.AddState("Attack");
            attackState.motion = attackClip;

            var toAttack = idleState.AddTransition(attackState);
            toAttack.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            toAttack.hasExitTime = false;
            toAttack.duration = 0.05f;

            var toIdle = attackState.AddTransition(idleState);
            toIdle.hasExitTime = true;
            toIdle.exitTime = 1.0f;
            toIdle.duration = 0.05f;

            // GameObject & Prefab
            GameObject go = new GameObject(key);
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite enemyVisual = LoadSpriteSafe($"{spriteDir}/{key}_Portrait.png") ?? (sprites.Count > 0 ? sprites[0] : null);
            sr.sprite = enemyVisual;
            sr.sortingOrder = 5;

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = isBoss ? new Vector2(1.5f, 2.0f) : new Vector2(1.0f, 1.4f);
            col.offset = isBoss ? new Vector2(0f, 1.0f) : new Vector2(0f, 0.7f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var unit = go.AddComponent<BattleUnit>();
            unit.UnitName = displayName;
            unit.MaxHP = hp;
            unit.CurrentHP = hp;
            unit.CurrentATK = atk;
            unit.CurrentDEF = def;
            unit.IsPlayerSide = false;
            unit.IgnoreFrontlineLock = !isBoss;

            EnemyStats stats = AssetDatabase.LoadAssetAtPath<EnemyStats>(statsPath);
            if (stats != null)
            {
                unit.EnemyData = stats;
            }

            go.AddComponent<StatusEffectController>();

            if (isBoss)
            {
                GoblinKingBossAI bossAI = go.AddComponent<GoblinKingBossAI>();
                bossAI.Unit = unit;
                bossAI.StatusController = go.GetComponent<StatusEffectController>();
                bossAI.UnitAnimator = anim;
                bossAI.Phase = 1;
                bossAI.MaxHealthBars = 2;
                bossAI.Phase1MaxHP = hp;
                bossAI.Phase2MaxHP = GameBalanceConfig.Phase2HP;
                bossAI.CurrentBossHP = hp;
                bossAI.DefaultRow = 1;
                bossAI.DefaultColumn = 1;
                bossAI.GoblinMinionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Goblin.prefab");
                bossAI.GoblinMinionStats = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/ScriptableObjects/Enemies/Goblin_Stats.asset");
            }
            else
            {
                GoblinEnemyAI goblinAI = go.AddComponent<GoblinEnemyAI>();
                goblinAI.Unit = unit;
                goblinAI.StatusController = go.GetComponent<StatusEffectController>();
                goblinAI.UnitAnimator = anim;
            }

            // EnemyStats
            if (stats != null)
            {
                stats.Portrait = LoadSpriteSafe($"{spriteDir}/{key}_Portrait.png");
                stats.FullBody = enemyVisual;
                string prefabPath = $"Assets/Prefabs/{key}.prefab";
                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                if (savedPrefab != null) EditorUtility.SetDirty(savedPrefab);
                stats.EnemyPrefab = savedPrefab;
                EditorUtility.SetDirty(stats);
            }
            GameObject.DestroyImmediate(go);
            Debug.Log($"[Phase5] Đã thiết lập xong Enemy: {key}");
        }

        // =========================================================================
        // 4. ASSIGN CARD ARTWORKS
        // =========================================================================
        private static void AssignCardArtworks()
        {
            string cardsFolder = "Assets/ScriptableObjects/Cards";
            string spritesFolder = "Assets/Sprites/Cards";

            Dictionary<string, string> cardToSpriteMap = new Dictionary<string, string>
            {
                { "Card_Paladin_Basic.asset", "Card_Paladin_Basic.png" },
                { "Card_Paladin_Skill.asset", "Card_Paladin_Skill.png" },
                { "Card_Paladin_Ult.asset", "Card_Paladin_Ult.png" },
                { "Card_Sniper_Basic.asset", "Card_Sniper_Basic.png" },
                { "Card_Sniper_Skill.asset", "Card_Sniper_Skill.png" },
                { "Card_Sniper_Ult.asset", "Card_Sniper_Ult.png" },
                { "Card_Mage_Basic.asset", "Card_Mage_Basic.png" },
                { "Card_Mage_Skill.asset", "Card_Mage_Skill.png" },
                { "Card_Mage_Ult.asset", "Card_Mage_Ult.png" },
                { "Card_Assassin_Basic.asset", "Card_Assassin_Basic.png" },
                { "Card_Assassin_Skill.asset", "Card_Assassin_Skill.png" },
                { "Card_Assassin_Ult.asset", "Card_Assassin_Ult.png" },
                { "Card_Golem_Basic.asset", "Card_Golem_Basic.png" },
                { "Card_Golem_Skill.asset", "Card_Golem_Skill.png" },
                { "Card_Golem_Ult.asset", "Card_Golem_Ult.png" },
                { "Card_Tactical_AttackUp.asset", "Card_Tactical_AttackUp.png" },
                { "Card_Tactical_Cleanse.asset", "Card_Tactical_Cleanse.png" },
                { "Card_Tactical_Heal.asset", "Card_Tactical_Heal.png" },
                { "Card_Tactical_Shield.asset", "Card_Tactical_Shield.png" }
            };

            int assignedCount = 0;
            foreach (var pair in cardToSpriteMap)
            {
                string assetPath = $"{cardsFolder}/{pair.Key}";
                string spritePath = $"{spritesFolder}/{pair.Value}";

                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(assetPath);
                Sprite art = LoadSpriteSafe(spritePath);

                if (card != null && art != null)
                {
                    card.CardArtwork = art;
                    EditorUtility.SetDirty(card);
                    assignedCount++;
                }
            }

            Debug.Log($"[Phase5] Đã gán thành công CardArtwork cho {assignedCount}/19 Thẻ bài!");
        }

        // =========================================================================
        // 5A. INTEGRATE BOOT SCENE (SafeAreaFitter + LiberationSans.ttf)
        // =========================================================================
        private static void IntegrateBootScene()
        {
            var scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[Phase5] Không tìm thấy Canvas trong BootScene.");
                return;
            }

            Font uiFont = GetProjectVietnameseFont();
            Transform panelRoot = canvas.transform.Find("BootMainPanel") ?? canvas.transform;
            Transform safeRoot = panelRoot.Find("SafeAreaRoot") ?? panelRoot.Find("SafeAreaContainer");

            if (safeRoot == null)
            {
                List<Transform> childrenToMove = new List<Transform>();
                for (int i = 0; i < panelRoot.childCount; i++)
                {
                    childrenToMove.Add(panelRoot.GetChild(i));
                }

                GameObject safeObj = new GameObject("SafeAreaRoot", typeof(RectTransform));
                safeObj.transform.SetParent(panelRoot, false);
                StretchFull(safeObj.GetComponent<RectTransform>());
                SafeAreaFitter fitter = safeObj.AddComponent<SafeAreaFitter>();
                fitter.ConformX = true;
                fitter.ConformY = true;
                safeRoot = safeObj.transform;

                for (int i = 0; i < childrenToMove.Count; i++)
                {
                    childrenToMove[i].SetParent(safeRoot, false);
                }
            }
            else if (safeRoot.GetComponent<SafeAreaFitter>() == null)
            {
                SafeAreaFitter fitter = safeRoot.gameObject.AddComponent<SafeAreaFitter>();
                fitter.ConformX = true;
                fitter.ConformY = true;
            }

            Text[] allTexts = canvas.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                Text t = allTexts[i];
                if (t == null) continue;
                t.font = uiFont;
                if (t.gameObject.name == "Emblem")
                {
                    t.text = "A•S";
                }
                EditorUtility.SetDirty(t);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Phase5] Đã chuẩn hóa BootScene.unity (SafeAreaFitter + LiberationSans.ttf)!");
        }

        // =========================================================================
        // 5B. INTEGRATE MAIN MENU SCENE
        // =========================================================================
        private static void IntegrateMainMenuScene()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            TacticalMainMenuUI menuUI = UnityEngine.Object.FindAnyObjectByType<TacticalMainMenuUI>();
            if (menuUI == null)
            {
                Debug.LogWarning("[Phase5] Không tìm thấy TacticalMainMenuUI trong MainMenuScene.");
                return;
            }

            Font uiFont = GetProjectVietnameseFont();
            Transform canvasTransform = menuUI.transform;

            // a) Cập nhật Hình Nền Thánh Địa (Lobby Sanctuary Background)
            Transform darkBg = canvasTransform.Find("DarkBackground");
            if (darkBg != null)
            {
                Image bgImage = darkBg.GetComponent<Image>();
                Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI_Figma/Lobby_Sanctuary_BG.png");
                if (bgImage != null && bgSprite != null)
                {
                    bgImage.sprite = bgSprite;
                    bgImage.color = new Color(0.85f, 0.88f, 0.95f, 1f);
                    bgImage.type = Image.Type.Simple;
                    bgImage.preserveAspect = false;
                    EditorUtility.SetDirty(bgImage);
                }
            }

            Transform safeRoot = canvasTransform.Find("SafeAreaContainer") ?? canvasTransform.Find("SafeAreaRoot") ?? canvasTransform;

            // a2) Sửa khối trắng Showcase & HeroDetail: nạp lại Sprite chuẩn (spriteMode Single = fileID 21300000)
            Transform showcaseArtworkTr = safeRoot.Find("ShowcasePanel/PaladinArtwork");
            if (menuUI.HeroArtworkImage == null && showcaseArtworkTr != null)
            {
                menuUI.HeroArtworkImage = showcaseArtworkTr.GetComponent<Image>();
            }
            Sprite paladinFullSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Heroes/Paladin/Paladin_FullBody.png")
                                       ?? LoadSpriteSafe("Assets/Sprites/Heroes/Paladin/Paladin_FullBody.png");
            if (menuUI.HeroArtworkImage != null)
            {
                menuUI.HeroArtworkImage.sprite = paladinFullSprite;
                menuUI.HeroArtworkImage.color = Color.white;
                menuUI.HeroArtworkImage.preserveAspect = true;
                menuUI.HeroArtworkImage.enabled = (paladinFullSprite != null);
                EditorUtility.SetDirty(menuUI.HeroArtworkImage);
            }
            if (menuUI.HeroDetailFullBodyImage != null)
            {
                menuUI.HeroDetailFullBodyImage.sprite = paladinFullSprite;
                menuUI.HeroDetailFullBodyImage.color = Color.white;
                menuUI.HeroDetailFullBodyImage.preserveAspect = true;
                menuUI.HeroDetailFullBodyImage.enabled = (paladinFullSprite != null);
                EditorUtility.SetDirty(menuUI.HeroDetailFullBodyImage);
            }

            // b) Gắn LobbyMotionEffects & tạo MotesContainer nền
            LobbyMotionEffects motion = menuUI.GetComponent<LobbyMotionEffects>();
            if (motion == null) motion = menuUI.gameObject.AddComponent<LobbyMotionEffects>();

            Transform oldMotes = safeRoot.Find("MotesContainer") ?? canvasTransform.Find("MotesContainer");
            if (oldMotes != null) UnityEngine.Object.DestroyImmediate(oldMotes.gameObject);
            GameObject motesObj = new GameObject("MotesContainer", typeof(RectTransform));
            motesObj.transform.SetParent(safeRoot, false);
            motesObj.transform.SetAsFirstSibling();
            RectTransform motesRt = motesObj.GetComponent<RectTransform>();
            StretchFull(motesRt);

            motion.HeroShowcaseTransform = menuUI.HeroArtworkImage != null
                ? menuUI.HeroArtworkImage.rectTransform
                : (menuUI.HeroDetailFullBodyImage != null ? menuUI.HeroDetailFullBodyImage.rectTransform : null);
            if (darkBg != null) motion.BackgroundTransform = darkBg.GetComponent<RectTransform>();
            motion.MotesContainer = motesRt;
            EditorUtility.SetDirty(motion);
            menuUI.MotionEffects = motion;

            // c) Hạ ShowcasePanel & ActionPanel xuống anchorMax.y = 0.77f để không bị TopHeaderBar & QuickFeaturesBar đè
            Transform showcaseTr = safeRoot.Find("ShowcasePanel");
            if (showcaseTr != null)
            {
                SetRectAnchors(showcaseTr.GetComponent<RectTransform>(), 0.03f, 0.04f, 0.55f, 0.77f);
                EditorUtility.SetDirty(showcaseTr);
            }
            Transform actionTr = safeRoot.Find("ActionPanel");
            if (actionTr != null)
            {
                SetRectAnchors(actionTr.GetComponent<RectTransform>(), 0.58f, 0.04f, 0.97f, 0.77f);
                EditorUtility.SetDirty(actionTr);
            }

            // Loại bỏ Emoji trên các nút sẵn có của ActionPanel & AudioModal để không bị ô vuông □
            ReplaceTextLabel(safeRoot, "ActionPanel/PlayNowButton/Label", "CHƠI NGAY");
            ReplaceTextLabel(safeRoot, "ActionPanel/HeroesButton/Label", "TƯỚNG SỞ HỮU (5)");
            ReplaceTextLabel(safeRoot, "ActionPanel/CardLibraryButton/Label", "THƯ VIỆN THẺ (19)");
            ReplaceTextLabel(safeRoot, "ActionPanel/GuideButton/Label", "HƯỚNG DẪN LUẬT CHƠI");
            ReplaceTextLabel(safeRoot, "ActionPanel/AudioSettingsButton/Label", "CÀI ĐẶT ÂM THANH");
            ReplaceTextLabel(safeRoot, "ActionPanel/QuitGameButton/Label", "THOÁT GAME");
            ReplaceTextLabel(safeRoot, "AudioModal/Card/MuteToggleButton/Label", "[BẬT] ÂM THANH (Bấm để tắt)");

            // d) Tái tạo TopHeaderBar (y: 0.90..0.98) — sạch Emoji, dùng LiberationSans.ttf
            Transform oldTopBar = safeRoot.Find("TopHeaderBar");
            if (oldTopBar != null) UnityEngine.Object.DestroyImmediate(oldTopBar.gameObject);

            GameObject tb = CreatePanel("TopHeaderBar", safeRoot, new Color(0.05f, 0.08f, 0.14f, 0.92f));
            SetRectAnchors(tb.GetComponent<RectTransform>(), 0.02f, 0.90f, 0.98f, 0.98f);

            Text lobbyTitle = CreateText("LobbyTitle", tb.transform, uiFont, "AURELIA: SUNSWORN", 20, FontStyle.Bold, new Color(0.95f, 0.80f, 0.35f), TextAnchor.MiddleLeft);
            SetRectAnchors(lobbyTitle.rectTransform, 0.02f, 0f, 0.48f, 1f);

            GameObject goldObj = CreatePanel("GoldBadge", tb.transform, new Color(0.09f, 0.13f, 0.22f, 0.95f));
            SetRectAnchors(goldObj.GetComponent<RectTransform>(), 0.60f, 0.12f, 0.78f, 0.88f);
            Text gTxt = CreateText("GoldText", goldObj.transform, uiFont, "Vàng: 2.480", 17, FontStyle.Bold, new Color(1f, 0.82f, 0.2f), TextAnchor.MiddleCenter);
            StretchFull(gTxt.rectTransform);
            menuUI.GoldText = gTxt;

            GameObject diaObj = CreatePanel("DiaBadge", tb.transform, new Color(0.09f, 0.13f, 0.22f, 0.95f));
            SetRectAnchors(diaObj.GetComponent<RectTransform>(), 0.80f, 0.12f, 0.98f, 0.88f);
            Text dTxt = CreateText("DiamondText", diaObj.transform, uiFont, "Kim Cương: 360", 17, FontStyle.Bold, new Color(0.2f, 0.85f, 1f), TextAnchor.MiddleCenter);
            StretchFull(dTxt.rectTransform);
            menuUI.DiamondText = dTxt;

            // e) Tái tạo QuickFeaturesBar (y: 0.79..0.87) — nằm gọn trên ShowcasePanel
            Transform oldBtnBar = safeRoot.Find("QuickFeaturesBar");
            if (oldBtnBar != null) UnityEngine.Object.DestroyImmediate(oldBtnBar.gameObject);

            GameObject qb = CreatePanel("QuickFeaturesBar", safeRoot, Color.clear);
            qb.GetComponent<Image>().raycastTarget = false;
            SetRectAnchors(qb.GetComponent<RectTransform>(), 0.03f, 0.79f, 0.55f, 0.87f);

            Button wheelBtn = CreateActionButton("OpenWheelButton", qb.transform, uiFont, "VÒNG QUAY MAY MẮN", 16, new Color(0.85f, 0.45f, 0.15f), out _);
            SetRectAnchors(wheelBtn.GetComponent<RectTransform>(), 0f, 0f, 0.48f, 1f);
            menuUI.OpenWheelButton = wheelBtn;

            Button adBtn = CreateActionButton("WatchAdButton", qb.transform, uiFont, "XEM QUẢNG CÁO (+500 Vàng)", 15, new Color(0.18f, 0.55f, 0.35f), out Text adTxt);
            SetRectAnchors(adBtn.GetComponent<RectTransform>(), 0.52f, 0f, 1f, 1f);
            menuUI.WatchAdButton = adBtn;

            // f) Gắn nút BÁN TƯỚNG vào đúng bên trong HeroesModal/Card (dọn nút rơi ngoài cũ trước)
            if (menuUI.HeroesModal != null)
            {
                DestroyChildIfFound(menuUI.HeroesModal.transform, "SellHeroButton");
                DestroyChildIfFound(menuUI.HeroesModal.transform, "SellHeroFeedback");

                Transform heroesCard = menuUI.HeroesModal.transform.Find("Card") ?? menuUI.HeroesModal.transform;
                DestroyChildIfFound(heroesCard, "SellHeroButton");
                DestroyChildIfFound(heroesCard, "SellHeroFeedback");

                Transform cardTitle = heroesCard.Find("Title");
                if (cardTitle != null)
                {
                    SetRectAnchors(cardTitle.GetComponent<RectTransform>(), 0.025f, 0.905f, 0.50f, 0.985f);
                }

                Text feedback = CreateText("SellHeroFeedback", heroesCard, uiFont, string.Empty, 13, FontStyle.Bold, new Color(0.45f, 1f, 0.55f), TextAnchor.MiddleRight);
                SetRectAnchors(feedback.rectTransform, 0.51f, 0.91f, 0.71f, 0.98f);
                feedback.gameObject.SetActive(false);
                menuUI.SellHeroFeedbackText = feedback;

                Button sellBtn = CreateActionButton("SellHeroButton", heroesCard, uiFont, "BÁN TƯỚNG (+350 Vàng)", 15, new Color(0.72f, 0.22f, 0.25f), out Text sellTxt);
                SetRectAnchors(sellBtn.GetComponent<RectTransform>(), 0.72f, 0.91f, 0.865f, 0.98f);
                menuUI.SellHeroButton = sellBtn;
                menuUI.SellHeroButtonLabel = sellTxt;
            }

            // g) Xây dựng Modal VÒNG QUAY MAY MẮN & XEM QUẢNG CÁO (nối đủ SerializedObject)
            LuckyWheelManager wheelMgr = BuildLuckyWheelModal(safeRoot, menuUI, uiFont);
            RewardedAdManager adMgr = BuildRewardedAdModal(safeRoot, menuUI, uiFont, adBtn, adTxt);

            // h) Chuẩn hóa thứ tự Sibling (Toàn bộ 6 Modal nằm SAU CÙNG để che trọn TopHeaderBar & QuickFeaturesBar)
            ReorderSafeAreaChildren(safeRoot);

            // i) Chuẩn hóa font LiberationSans.ttf cho toàn bộ Text trên Canvas Sảnh chờ
            Text[] menuTexts = canvasTransform.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < menuTexts.Length; i++)
            {
                if (menuTexts[i] != null)
                {
                    menuTexts[i].font = uiFont;
                    EditorUtility.SetDirty(menuTexts[i]);
                }
            }

            EnsureAllHeroesInOwnedList(menuUI);
            WireMainMenuSerializedFields(
                menuUI, gTxt, dTxt, wheelBtn, adBtn,
                menuUI.SellHeroButton, menuUI.SellHeroButtonLabel, menuUI.SellHeroFeedbackText,
                wheelMgr, adMgr, motion);

            EditorUtility.SetDirty(menuUI);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Phase5] Đã nâng cấp & vá sạch MainMenuScene.unity!");
        }

        private static void ReorderSafeAreaChildren(Transform safeRoot)
        {
            if (safeRoot == null) return;
            string[] orderedNames =
            {
                "MotesContainer",
                "ShowcasePanel",
                "ActionPanel",
                "TopHeaderBar",
                "QuickFeaturesBar",
                "GuideModal",
                "AudioModal",
                "HeroesModal",
                "CardLibraryModal",
                "LuckyWheelModal",
                "RewardedAdModal"
            };

            int siblingIndex = 0;
            for (int i = 0; i < orderedNames.Length; i++)
            {
                Transform child = safeRoot.Find(orderedNames[i]);
                if (child != null)
                {
                    child.SetSiblingIndex(siblingIndex++);
                    EditorUtility.SetDirty(child);
                }
            }
        }

        private static LuckyWheelManager BuildLuckyWheelModal(Transform parent, TacticalMainMenuUI menuUI, Font uiFont)
        {
            Transform existing = parent.Find("LuckyWheelModal");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            GameObject modal = CreatePanel("LuckyWheelModal", parent, new Color(0.02f, 0.04f, 0.08f, 0.94f));
            StretchFull(modal.GetComponent<RectTransform>());

            LuckyWheelManager wheelMgr = modal.AddComponent<LuckyWheelManager>();

            // Content Box
            GameObject box = CreatePanel("WheelDialog", modal.transform, new Color(0.08f, 0.12f, 0.20f, 0.98f));
            SetRectAnchors(box.GetComponent<RectTransform>(), 0.20f, 0.08f, 0.80f, 0.92f);

            Text title = CreateText("Title", box.transform, uiFont, "VÒNG QUAY MAY MẮN", 22, FontStyle.Bold, new Color(0.95f, 0.80f, 0.30f), TextAnchor.MiddleLeft);
            SetRectAnchors(title.rectTransform, 0.04f, 0.88f, 0.50f, 0.98f);

            GameObject modalGoldBg = CreatePanel("ModalGoldBadge", box.transform, new Color(0.05f, 0.09f, 0.16f, 0.95f));
            SetRectAnchors(modalGoldBg.GetComponent<RectTransform>(), 0.51f, 0.89f, 0.69f, 0.97f);
            Text wheelGoldTxt = CreateText("GoldBalanceText", modalGoldBg.transform, uiFont, "Vàng: 2.480", 14, FontStyle.Bold, new Color(1f, 0.82f, 0.2f), TextAnchor.MiddleCenter);
            StretchFull(wheelGoldTxt.rectTransform);

            GameObject modalGemBg = CreatePanel("ModalGemBadge", box.transform, new Color(0.05f, 0.09f, 0.16f, 0.95f));
            SetRectAnchors(modalGemBg.GetComponent<RectTransform>(), 0.70f, 0.89f, 0.89f, 0.97f);
            Text wheelGemTxt = CreateText("GemBalanceText", modalGemBg.transform, uiFont, "Kim Cương: 360", 14, FontStyle.Bold, new Color(0.2f, 0.85f, 1f), TextAnchor.MiddleCenter);
            StretchFull(wheelGemTxt.rectTransform);

            Button closeBtn = CreateActionButton("CloseBtn", box.transform, uiFont, "X", 18, new Color(0.50f, 0.20f, 0.24f), out _);
            SetRectAnchors(closeBtn.GetComponent<RectTransform>(), 0.905f, 0.89f, 0.975f, 0.97f);

            // Wheel Graphic Disk
            GameObject wheelDiskObj = CreatePanel("WheelDisk", box.transform, Color.white);
            SetRectAnchors(wheelDiskObj.GetComponent<RectTransform>(), 0.15f, 0.22f, 0.85f, 0.86f);
            Image wheelImg = wheelDiskObj.GetComponent<Image>();
            wheelImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI_Figma/Lucky_Wheel.png");
            wheelImg.preserveAspect = true;
            RectTransform wheelDiskRt = wheelDiskObj.GetComponent<RectTransform>();

            // Pointer Arrow
            GameObject pointerObj = CreatePanel("WheelPointer", box.transform, Color.white);
            SetRectAnchors(pointerObj.GetComponent<RectTransform>(), 0.46f, 0.81f, 0.54f, 0.89f);
            Image arrowImg = pointerObj.GetComponent<Image>();
            arrowImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI_Figma/Wheel_Arrow.png");
            arrowImg.preserveAspect = true;

            // Free Spin Counter
            Text counterTxt = CreateText("CounterText", box.transform, uiFont, "Lượt quay miễn phí: 2", 16, FontStyle.Bold, new Color(0.75f, 0.90f, 1f), TextAnchor.MiddleCenter);
            SetRectAnchors(counterTxt.rectTransform, 0.10f, 0.13f, 0.90f, 0.20f);

            // Spin Button
            Button spinBtn = CreateActionButton("SpinBtn", box.transform, uiFont, "QUAY MIỄN PHÍ", 20, new Color(0.92f, 0.60f, 0.15f), out Text spinTxt);
            SetRectAnchors(spinBtn.GetComponent<RectTransform>(), 0.30f, 0.03f, 0.70f, 0.12f);

            // Result Popup
            GameObject resPop = CreatePanel("ResultPopup", modal.transform, new Color(0.01f, 0.02f, 0.05f, 0.96f));
            SetRectAnchors(resPop.GetComponent<RectTransform>(), 0.30f, 0.30f, 0.70f, 0.70f);

            Text resTitle = CreateText("ResTitle", resPop.transform, uiFont, "PHẦN THƯỞNG", 22, FontStyle.Bold, new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleCenter);
            SetRectAnchors(resTitle.rectTransform, 0.05f, 0.65f, 0.95f, 0.92f);

            Text resDesc = CreateText("ResDesc", resPop.transform, uiFont, "Chúc mừng bạn nhận được...", 16, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            SetRectAnchors(resDesc.rectTransform, 0.05f, 0.35f, 0.95f, 0.65f);

            Button claimBtn = CreateActionButton("ClaimBtn", resPop.transform, uiFont, "NHẬN THƯỞNG", 18, new Color(0.18f, 0.65f, 0.40f), out _);
            SetRectAnchors(claimBtn.GetComponent<RectTransform>(), 0.25f, 0.08f, 0.75f, 0.28f);

            wheelMgr.WheelModalRoot = modal;
            wheelMgr.WheelDisk = wheelDiskRt;
            wheelMgr.WheelPointer = arrowImg;
            wheelMgr.SpinButton = spinBtn;
            wheelMgr.SpinButtonText = spinTxt;
            wheelMgr.CloseButton = closeBtn;
            wheelMgr.FreeSpinCountText = counterTxt;
            wheelMgr.GoldBalanceText = wheelGoldTxt;
            wheelMgr.GemBalanceText = wheelGemTxt;
            wheelMgr.ResultPopupRoot = resPop;
            wheelMgr.ResultTitleText = resTitle;
            wheelMgr.ResultDescText = resDesc;
            wheelMgr.ResultClaimButton = claimBtn;

            SerializedObject so = new SerializedObject(wheelMgr);
            so.Update();
            AssignObjectRef(so, "WheelModalRoot", modal);
            AssignObjectRef(so, "WheelDisk", wheelDiskRt);
            AssignObjectRef(so, "WheelPointer", arrowImg);
            AssignObjectRef(so, "SpinButton", spinBtn);
            AssignObjectRef(so, "SpinButtonText", spinTxt);
            AssignObjectRef(so, "CloseButton", closeBtn);
            AssignObjectRef(so, "FreeSpinCountText", counterTxt);
            AssignObjectRef(so, "GoldBalanceText", wheelGoldTxt);
            AssignObjectRef(so, "GemBalanceText", wheelGemTxt);
            AssignObjectRef(so, "ResultPopupRoot", resPop);
            AssignObjectRef(so, "ResultTitleText", resTitle);
            AssignObjectRef(so, "ResultDescText", resDesc);
            AssignObjectRef(so, "ResultClaimButton", claimBtn);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(wheelMgr);

            menuUI.LuckyWheel = wheelMgr;
            resPop.SetActive(false);
            modal.SetActive(false);
            return wheelMgr;
        }

        private static RewardedAdManager BuildRewardedAdModal(Transform parent, TacticalMainMenuUI menuUI, Font uiFont, Button watchAdBtn, Text watchAdTxt)
        {
            Transform existing = parent.Find("RewardedAdModal");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            GameObject modal = CreatePanel("RewardedAdModal", parent, new Color(0.01f, 0.02f, 0.04f, 0.97f));
            StretchFull(modal.GetComponent<RectTransform>());

            RewardedAdManager adMgr = modal.AddComponent<RewardedAdManager>();

            // Dialog
            GameObject dialog = CreatePanel("AdDialog", modal.transform, new Color(0.07f, 0.10f, 0.16f, 0.98f));
            SetRectAnchors(dialog.GetComponent<RectTransform>(), 0.25f, 0.18f, 0.75f, 0.82f);

            Text title = CreateText("AdTitle", dialog.transform, uiFont, "ĐANG XEM QUẢNG CÁO TÀI TRỢ", 22, FontStyle.Bold, new Color(0.35f, 0.85f, 1f), TextAnchor.MiddleCenter);
            SetRectAnchors(title.rectTransform, 0.05f, 0.85f, 0.95f, 0.96f);

            GameObject screen = CreatePanel("VideoScreen", dialog.transform, new Color(0.03f, 0.05f, 0.08f, 1f));
            SetRectAnchors(screen.GetComponent<RectTransform>(), 0.08f, 0.32f, 0.92f, 0.82f);

            Text sponsor = CreateText("SponsorText", screen.transform, uiFont, "LIÊN MINH CHIẾN BÀI AURELIA\nĐang phát đoạn giới thiệu độc quyền...", 17, FontStyle.Normal, new Color(0.85f, 0.92f, 1f), TextAnchor.MiddleCenter);
            StretchFull(sponsor.rectTransform);

            GameObject barBg = CreatePanel("ProgressBarBg", dialog.transform, new Color(0.12f, 0.16f, 0.24f, 1f));
            SetRectAnchors(barBg.GetComponent<RectTransform>(), 0.08f, 0.22f, 0.92f, 0.28f);

            GameObject barFill = CreatePanel("ProgressBarFill", barBg.transform, new Color(0.20f, 0.75f, 0.50f, 1f));
            StretchFull(barFill.GetComponent<RectTransform>());
            Image fillImg = barFill.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;

            Text timer = CreateText("TimerText", dialog.transform, uiFont, "Phần thưởng sẽ mở sau: 5s", 16, FontStyle.Bold, new Color(1f, 0.90f, 0.3f), TextAnchor.MiddleCenter);
            SetRectAnchors(timer.rectTransform, 0.10f, 0.14f, 0.90f, 0.21f);

            Button skipBtn = CreateActionButton("SkipBtn", dialog.transform, uiFont, "BỎ QUA (HỦY)", 15, new Color(0.35f, 0.20f, 0.22f), out _);
            SetRectAnchors(skipBtn.GetComponent<RectTransform>(), 0.10f, 0.03f, 0.45f, 0.12f);

            Button claimBtn = CreateActionButton("ClaimBtn", dialog.transform, uiFont, "NHẬN 500 VÀNG + 20 KC!", 16, new Color(0.18f, 0.65f, 0.35f), out _);
            SetRectAnchors(claimBtn.GetComponent<RectTransform>(), 0.48f, 0.03f, 0.90f, 0.12f);

            adMgr.AdModalRoot = modal;
            adMgr.AdTitleText = title;
            adMgr.AdTimerText = timer;
            adMgr.AdProgressBar = fillImg;
            adMgr.AdSponsorText = sponsor;
            adMgr.SkipButton = skipBtn;
            adMgr.ClaimRewardButton = claimBtn;
            adMgr.WatchAdLobbyButton = watchAdBtn;
            adMgr.WatchAdLobbyButtonText = watchAdTxt;

            SerializedObject so = new SerializedObject(adMgr);
            so.Update();
            AssignObjectRef(so, "AdModalRoot", modal);
            AssignObjectRef(so, "AdTitleText", title);
            AssignObjectRef(so, "AdTimerText", timer);
            AssignObjectRef(so, "AdProgressBar", fillImg);
            AssignObjectRef(so, "AdSponsorText", sponsor);
            AssignObjectRef(so, "SkipButton", skipBtn);
            AssignObjectRef(so, "ClaimRewardButton", claimBtn);
            AssignObjectRef(so, "WatchAdLobbyButton", watchAdBtn);
            AssignObjectRef(so, "WatchAdLobbyButtonText", watchAdTxt);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(adMgr);

            menuUI.RewardedAd = adMgr;
            claimBtn.gameObject.SetActive(false);
            modal.SetActive(false);
            return adMgr;
        }

        private static void WireMainMenuSerializedFields(
            TacticalMainMenuUI menuUI,
            Text goldText,
            Text diamondText,
            Button openWheelBtn,
            Button watchAdBtn,
            Button sellHeroBtn,
            Text sellHeroLabel,
            Text sellHeroFeedback,
            LuckyWheelManager wheelMgr,
            RewardedAdManager adMgr,
            LobbyMotionEffects motion)
        {
            SerializedObject so = new SerializedObject(menuUI);
            so.Update();
            AssignObjectRef(so, "HeroArtworkImage", menuUI.HeroArtworkImage);
            AssignObjectRef(so, "HeroDetailFullBodyImage", menuUI.HeroDetailFullBodyImage);
            AssignObjectRef(so, "GoldText", goldText);
            AssignObjectRef(so, "DiamondText", diamondText);
            AssignObjectRef(so, "OpenWheelButton", openWheelBtn);
            AssignObjectRef(so, "WatchAdButton", watchAdBtn);
            AssignObjectRef(so, "SellHeroButton", sellHeroBtn);
            AssignObjectRef(so, "SellHeroButtonLabel", sellHeroLabel);
            AssignObjectRef(so, "SellHeroFeedbackText", sellHeroFeedback);
            AssignObjectRef(so, "LuckyWheel", wheelMgr);
            AssignObjectRef(so, "LuckyWheelModal", wheelMgr != null ? wheelMgr.WheelModalRoot : null);
            AssignObjectRef(so, "RewardedAd", adMgr);
            AssignObjectRef(so, "RewardedAdModal", adMgr != null ? adMgr.AdModalRoot : null);
            AssignObjectRef(so, "MotionEffects", motion);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureAllHeroesInOwnedList(TacticalMainMenuUI menuUI)
        {
            string[] heroAssets = new string[]
            {
                "Assets/ScriptableObjects/Paladin_Stats.asset",
                "Assets/ScriptableObjects/Sniper_Stats.asset",
                "Assets/ScriptableObjects/MagmaGolem_Stats.asset",
                "Assets/ScriptableObjects/Mage_Stats.asset",
                "Assets/ScriptableObjects/Assassin_Stats.asset"
            };

            foreach (string p in heroAssets)
            {
                CharacterStats h = AssetDatabase.LoadAssetAtPath<CharacterStats>(p);
                if (h != null && !menuUI.OwnedHeroes.Contains(h))
                {
                    menuUI.OwnedHeroes.Add(h);
                }
            }
        }

        // =========================================================================
        // 6. INTEGRATE PREP & COMBAT SCENES
        // =========================================================================
        private static void IntegratePrepScene()
        {
            var scene = EditorSceneManager.OpenScene(PrepScenePath, OpenSceneMode.Single);
            TacticalPrepUI prepUI = UnityEngine.Object.FindAnyObjectByType<TacticalPrepUI>();
            if (prepUI != null)
            {
                CharacterStats sniper = AssetDatabase.LoadAssetAtPath<CharacterStats>("Assets/ScriptableObjects/Sniper_Stats.asset");
                if (sniper != null && !prepUI.AvailableHeroes.Contains(sniper))
                {
                    prepUI.AvailableHeroes.Add(sniper);
                }
                EnemyStats goblin = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/ScriptableObjects/Enemies/Goblin_Stats.asset");
                EnemyStats king = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/ScriptableObjects/Enemies/GoblinKing_Stats.asset");
                if (goblin != null) prepUI.GoblinStats = goblin;
                if (king != null) prepUI.GoblinKingStats = king;
                EditorUtility.SetDirty(prepUI);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Phase5] Đã cập nhật PrepScene với Sniper & Enemy Visuals!");
            }
        }

        private static void IntegrateCombatScene()
        {
            // Tái tạo toàn bộ CombatScene.unity (3 HeroCardSlots + ArtworkImage + 4 TacticalCardSlots + SelectedHeroBorder)
            Phase4FinalPolishAndAndroidTool.QuickRebuildCombatSceneForSelectedHeroCards();

            var scene = EditorSceneManager.OpenScene(CombatScenePath, OpenSceneMode.Single);
            TacticalCombatUI combatUI = UnityEngine.Object.FindAnyObjectByType<TacticalCombatUI>();
            if (combatUI != null)
            {
                CharacterStats paladin = AssetDatabase.LoadAssetAtPath<CharacterStats>("Assets/ScriptableObjects/Paladin_Stats.asset");
                CharacterStats sniper = AssetDatabase.LoadAssetAtPath<CharacterStats>("Assets/ScriptableObjects/Sniper_Stats.asset");
                EnemyStats goblin = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/ScriptableObjects/Enemies/Goblin_Stats.asset");
                EnemyStats king = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/ScriptableObjects/Enemies/GoblinKing_Stats.asset");

                if (paladin != null) combatUI.FallbackPaladinStats = paladin;
                if (sniper != null) combatUI.FallbackSniperStats = sniper;
                if (goblin != null) combatUI.FallbackGoblinStats = goblin;
                if (king != null) combatUI.FallbackGoblinKingStats = king;

                SerializedObject so = new SerializedObject(combatUI);
                so.Update();
                if (paladin != null) AssignObjectRef(so, "FallbackPaladinStats", paladin);
                if (sniper != null) AssignObjectRef(so, "FallbackSniperStats", sniper);
                if (goblin != null) AssignObjectRef(so, "FallbackGoblinStats", goblin);
                if (king != null) AssignObjectRef(so, "FallbackGoblinKingStats", king);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(combatUI);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Phase5] Đã tái tạo & đồng bộ hoàn chỉnh CombatScene.unity (ArtworkImage + Fallbacks)!");
            }
        }

        // =========================================================================
        // UI & SERIALIZATION HELPERS
        // =========================================================================
        private static void AssignObjectRef(SerializedObject so, string propName, UnityEngine.Object obj)
        {
            if (so == null) return;
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.objectReferenceValue = obj;
            }
        }

        private static void ReplaceTextLabel(Transform root, string relativePath, string newText)
        {
            if (root == null) return;
            Transform tr = root.Find(relativePath);
            if (tr == null) return;
            Text txt = tr.GetComponent<Text>();
            if (txt != null)
            {
                txt.text = newText;
                EditorUtility.SetDirty(txt);
            }
        }

        private static void DestroyChildIfFound(Transform parent, string childName)
        {
            if (parent == null) return;
            Transform child = parent.Find(childName);
            if (child != null)
            {
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        private static Sprite LoadSpriteSafe(string path)
        {
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (subAssets != null)
            {
                foreach (var sub in subAssets)
                {
                    if (sub is Sprite s) return s;
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int size, FontStyle style, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.text = content;
            t.font = font != null ? font : GetProjectVietnameseFont();
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private static Button CreateActionButton(string name, Transform parent, Font font, string label, int size, Color bg, out Text textComp)
        {
            GameObject go = CreatePanel(name, parent, bg);
            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(Mathf.Min(1f, bg.r * 1.25f), Mathf.Min(1f, bg.g * 1.25f), Mathf.Min(1f, bg.b * 1.25f), 1f);
            cb.pressedColor = new Color(bg.r * 0.8f, bg.g * 0.8f, bg.b * 0.8f, 1f);
            btn.colors = cb;

            textComp = CreateText("Label", go.transform, font, label, size, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchFull(textComp.rectTransform);
            return btn;
        }

        private static void SetRectAnchors(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void StretchFull(RectTransform rt)
        {
            SetRectAnchors(rt, 0f, 0f, 1f, 1f);
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static Font GetProjectVietnameseFont()
        {
            Font libFont = AssetDatabase.LoadAssetAtPath<Font>(VietnameseFontPath);
            if (libFont != null) return libFont;

            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallback != null ? fallback : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
