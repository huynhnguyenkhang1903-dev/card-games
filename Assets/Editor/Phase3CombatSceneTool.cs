using System.Collections.Generic;
using Antigravity.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Antigravity.Editor
{
    public static class Phase3CombatSceneTool
    {
        private const string CombatScenePath = "Assets/Scenes/CombatScene.unity";
        private const string FontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

        private static readonly string[] LegacyCanvasNames =
        {
            "FigmaCombatCanvas",
            "CombatHUDCanvas",
            "TacticalCombatCanvas"
        };

        [MenuItem("Tools/Antigravity/⚔️ Đợt 3: Cập nhật CombatScene Đánh Thẻ Bài Thực Chiến")]
        public static void RebuildCombatScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(CombatScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[Phase3CombatSceneTool] Không mở được scene: {CombatScenePath}");
                return;
            }

            Font uiFont = ResolveVietnameseFont();
            EnsureEventSystemWithNewInputSystem();
            EnsureGameManagers();
            RemoveLegacyCanvases();

            TacticalCombatUI combatUI = BuildTacticalCombatCanvas(uiFont);
            WireFallbackAssets(combatUI);

            EditorUtility.SetDirty(combatUI.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Phase3CombatSceneTool] Hoàn tất dựng CombatScene (1920x1080 + SafeAreaFitter + Lưới 2x3 + 12 Thẻ Tướng + 4 Thẻ Chiến Thuật)!");
        }

        private static Font ResolveVietnameseFont()
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font != null) return font;

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) return font;

            return Resources.GetBuiltinResource<Font>("Arial.ttf");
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
            if (legacy != null)
            {
                Object.DestroyImmediate(legacy);
            }

            InputSystemUIInputModule inputMod = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (inputMod == null)
            {
                inputMod = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }
            if (inputMod.actionsAsset == null)
            {
                inputMod.AssignDefaultActions();
            }
            EditorUtility.SetDirty(eventSystem.gameObject);
        }

        private static void EnsureGameManagers()
        {
            GameObject mgrObj = GameObject.Find("GameManagers");
            if (mgrObj == null)
            {
                mgrObj = new GameObject("GameManagers");
            }

            if (mgrObj.GetComponent<GridManager>() == null)
            {
                mgrObj.AddComponent<GridManager>();
            }
            if (mgrObj.GetComponent<TurnManager>() == null)
            {
                mgrObj.AddComponent<TurnManager>();
            }

            EditorUtility.SetDirty(mgrObj);
        }

        private static void RemoveLegacyCanvases()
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

            FigmaMobileCombatUI[] oldScripts = Object.FindObjectsByType<FigmaMobileCombatUI>(FindObjectsInactive.Include);
            for (int i = 0; i < oldScripts.Length; i++)
            {
                if (oldScripts[i] != null)
                {
                    Object.DestroyImmediate(oldScripts[i].gameObject);
                }
            }
        }

        private static TacticalCombatUI BuildTacticalCombatCanvas(Font uiFont)
        {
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

            // Nền tối toàn màn hình (không bị lộ viền khi SafeArea co lại)
            GameObject backdrop = CreateUIObject("CombatBackdrop", canvasObj.transform);
            StretchFull(backdrop.GetComponent<RectTransform>());
            Image backdropImg = backdrop.AddComponent<Image>();
            backdropImg.color = new Color(0.043f, 0.063f, 0.098f, 1f);
            backdropImg.raycastTarget = false;

            // Vùng an toàn cho tai thỏ / đục lỗ ngang
            GameObject safeRoot = CreateUIObject("SafeAreaRoot", canvasObj.transform);
            StretchFull(safeRoot.GetComponent<RectTransform>());
            SafeAreaFitter fitter = safeRoot.AddComponent<SafeAreaFitter>();
            fitter.ConformX = true;
            fitter.ConformY = true;

            BuildTopHudBar(safeRoot.transform, combatUI, uiFont);
            BuildCombatBannerStrip(safeRoot.transform, combatUI, uiFont);
            BuildBattlefieldPanel(safeRoot.transform, combatUI, uiFont);
            BuildBottomCardDock(safeRoot.transform, combatUI, uiFont);
            BuildResultModal(safeRoot.transform, combatUI, uiFont);

            return combatUI;
        }

        private static void BuildTopHudBar(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject topBar = CreatePanel("TopHudBar", parent, new Color(0.07f, 0.10f, 0.16f, 0.96f));
            RectTransform rt = topBar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(16f, -86f);
            rt.offsetMax = new Vector2(-16f, -8f);

            // Trái: Tên ải & hiệu ứng môi trường
            combatUI.StageTitleText = CreateText("StageTitleText", topBar.transform, uiFont, "ẢI 1: TRẠM GÁC GOBLIN", 22, FontStyle.Bold, new Color(0.96f, 0.82f, 0.42f), TextAnchor.MiddleLeft);
            SetRectAnchors(combatUI.StageTitleText.rectTransform, 0.01f, 0.46f, 0.32f, 0.96f);

            combatUI.EnvironmentText = CreateText("EnvironmentText", topBar.transform, uiFont, "Môi trường: Đồng Bằng Gió Lộng", 14, FontStyle.Normal, new Color(0.66f, 0.78f, 0.94f), TextAnchor.MiddleLeft);
            SetRectAnchors(combatUI.EnvironmentText.rectTransform, 0.01f, 0.06f, 0.32f, 0.48f);

            // Giữa: Lượt & AP
            combatUI.TurnPhaseText = CreateText("TurnPhaseText", topBar.transform, uiFont, "LƯỢT 1 | PHE TA HÀNH ĐỘNG", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            SetRectAnchors(combatUI.TurnPhaseText.rectTransform, 0.33f, 0.48f, 0.67f, 0.96f);

            combatUI.ApValueText = CreateText("ApValueText", topBar.transform, uiFont, "AP: 6 / 6", 22, FontStyle.Bold, new Color(0.42f, 0.90f, 1.0f), TextAnchor.MiddleCenter);
            SetRectAnchors(combatUI.ApValueText.rectTransform, 0.33f, 0.05f, 0.67f, 0.50f);

            // Phải: Di chuyển chiến thuật & Kết thúc lượt
            combatUI.TacticalMoveButton = CreateActionButton("TacticalMoveButton", topBar.transform, uiFont, "DI CHUYỂN (1 AP)", 16, new Color(0.12f, 0.36f, 0.47f, 1f), out Text moveTxt);
            combatUI.TacticalMoveButtonText = moveTxt;
            SetRectAnchors(combatUI.TacticalMoveButton.GetComponent<RectTransform>(), 0.685f, 0.14f, 0.835f, 0.86f);

            combatUI.EndTurnButton = CreateActionButton("EndTurnButton", topBar.transform, uiFont, "KẾT THÚC LƯỢT", 17, new Color(0.71f, 0.25f, 0.16f, 1f), out Text endTxt);
            combatUI.EndTurnButtonText = endTxt;
            SetRectAnchors(combatUI.EndTurnButton.GetComponent<RectTransform>(), 0.845f, 0.14f, 0.99f, 0.86f);
        }

        private static void BuildCombatBannerStrip(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject strip = CreatePanel("CombatBannerStrip", parent, new Color(0.06f, 0.09f, 0.14f, 0.90f));
            RectTransform rt = strip.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(16f, -158f);
            rt.offsetMax = new Vector2(-16f, -92f);

            combatUI.ActionBannerText = CreateText("ActionBannerText", strip.transform, uiFont, "Chọn một lá bài ở dưới hoặc bấm [DI CHUYỂN] để ra lệnh cho Tướng.", 16, FontStyle.Bold, new Color(0.95f, 0.97f, 1.0f), TextAnchor.MiddleLeft);
            SetRectAnchors(combatUI.ActionBannerText.rectTransform, 0.01f, 0.08f, 0.58f, 0.92f);

            combatUI.CombatLogHistoryText = CreateText("CombatLogHistoryText", strip.transform, uiFont, "• Sẵn sàng giao tranh.", 13, FontStyle.Normal, new Color(0.74f, 0.82f, 0.92f), TextAnchor.MiddleLeft);
            SetRectAnchors(combatUI.CombatLogHistoryText.rectTransform, 0.595f, 0.06f, 0.99f, 0.94f);
        }

        private static void BuildBattlefieldPanel(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject arena = CreateUIObject("BattlefieldPanel", parent);
            RectTransform rt = arena.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(16f, 326f);
            rt.offsetMax = new Vector2(-16f, -166f);

            // Lưới Phe Ta bên trái
            GameObject playerSide = CreatePanel("PlayerGridSide", arena.transform, new Color(0.055f, 0.085f, 0.135f, 0.68f));
            SetRectAnchors(playerSide.GetComponent<RectTransform>(), 0.0f, 0.0f, 0.47f, 1.0f);
            BuildGridHeaders(playerSide.transform, uiFont, true);

            GameObject playerGridContainer = CreateUIObject("PlayerCellsContainer", playerSide.transform);
            RectTransform pgRt = playerGridContainer.GetComponent<RectTransform>();
            pgRt.anchorMin = Vector2.zero;
            pgRt.anchorMax = Vector2.one;
            pgRt.offsetMin = new Vector2(8f, 8f);
            pgRt.offsetMax = new Vector2(-8f, -38f);

            combatUI.PlayerCells = new TacticalCombatUI.CombatCellSlot[6];
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    // Phe ta quay mặt sang phải -> Frontline (r=0) nằm cột phải (vx=1), Backline (r=1) nằm cột trái (vx=0)
                    int visualCol = r == 0 ? 1 : 0;
                    combatUI.PlayerCells[idx] = CreateCellSlot(playerGridContainer.transform, uiFont, true, r, c, visualCol);
                }
            }

            // Dải phân cách giữa
            GameObject centerVs = CreateUIObject("CenterVsDivider", arena.transform);
            SetRectAnchors(centerVs.GetComponent<RectTransform>(), 0.47f, 0.0f, 0.53f, 1.0f);
            Text vsText = CreateText("VsText", centerVs.transform, uiFont, "VS", 30, FontStyle.Bold, new Color(0.98f, 0.78f, 0.25f), TextAnchor.MiddleCenter);
            SetRectAnchors(vsText.rectTransform, 0.0f, 0.46f, 1.0f, 0.66f);
            Text lockHint = CreateText("FrontlineLockHint", centerVs.transform, uiFont, "Tiền Tuyến\nchắn đòn\nHậu Tuyến", 12, FontStyle.Normal, new Color(0.58f, 0.69f, 0.84f), TextAnchor.MiddleCenter);
            SetRectAnchors(lockHint.rectTransform, 0.0f, 0.22f, 1.0f, 0.46f);

            // Lưới Phe Địch bên phải
            GameObject enemySide = CreatePanel("EnemyGridSide", arena.transform, new Color(0.12f, 0.06f, 0.08f, 0.68f));
            SetRectAnchors(enemySide.GetComponent<RectTransform>(), 0.53f, 0.0f, 1.0f, 1.0f);
            BuildGridHeaders(enemySide.transform, uiFont, false);

            GameObject enemyGridContainer = CreateUIObject("EnemyCellsContainer", enemySide.transform);
            RectTransform egRt = enemyGridContainer.GetComponent<RectTransform>();
            egRt.anchorMin = Vector2.zero;
            egRt.anchorMax = Vector2.one;
            egRt.offsetMin = new Vector2(8f, 8f);
            egRt.offsetMax = new Vector2(-8f, -38f);

            combatUI.EnemyCells = new TacticalCombatUI.CombatCellSlot[6];
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    // Phe địch quay mặt sang trái -> Frontline (r=0) nằm cột trái (vx=0), Backline (r=1) nằm cột phải (vx=1)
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
            hRt.offsetMin = new Vector2(8f, -34f);
            hRt.offsetMax = new Vector2(-8f, -4f);

            string leftLabel = isPlayerSide ? "HẬU TUYẾN (R1)" : "TIỀN TUYẾN (R0)";
            string rightLabel = isPlayerSide ? "TIỀN TUYẾN (R0)" : "HẬU TUYẾN (R1)";
            Color leftColor = isPlayerSide ? new Color(0.58f, 0.72f, 0.90f) : new Color(1.0f, 0.55f, 0.55f);
            Color rightColor = isPlayerSide ? new Color(0.45f, 0.88f, 0.72f) : new Color(0.84f, 0.64f, 0.68f);

            Text lText = CreateText("LeftColumnLabel", header.transform, uiFont, leftLabel, 14, FontStyle.Bold, leftColor, TextAnchor.MiddleCenter);
            SetRectAnchors(lText.rectTransform, 0.0f, 0.0f, 0.49f, 1.0f);

            Text rText = CreateText("RightColumnLabel", header.transform, uiFont, rightLabel, 14, FontStyle.Bold, rightColor, TextAnchor.MiddleCenter);
            SetRectAnchors(rText.rectTransform, 0.51f, 0.0f, 1.0f, 1.0f);
        }

        private static TacticalCombatUI.CombatCellSlot CreateCellSlot(Transform container, Font uiFont, bool isPlayerSide, int row, int col, int visualCol)
        {
            float minX = visualCol == 0 ? 0.0f : 0.51f;
            float maxX = visualCol == 0 ? 0.49f : 1.0f;

            // Col 0 trên cùng, Col 1 giữa, Col 2 dưới cùng
            float slotHeight = 0.315f;
            float gapY = 0.027f;
            float maxY = 1.0f - col * (slotHeight + gapY);
            float minY = Mathf.Max(0f, maxY - slotHeight);

            string coordName = $"{(isPlayerSide ? "Player" : "Enemy")}_Cell_R{row}_C{col}";
            GameObject cellObj = CreatePanel(coordName, container, new Color(0.09f, 0.12f, 0.18f, 0.72f));
            RectTransform cellRt = cellObj.GetComponent<RectTransform>();
            SetRectAnchors(cellRt, minX, minY, maxX, maxY);

            Button btn = cellObj.AddComponent<Button>();
            Image bgImg = cellObj.GetComponent<Image>();
            btn.targetGraphic = bgImg;

            // Khung highlight khi chọn mục tiêu / di chuyển
            GameObject highlightObj = CreatePanel("HighlightFrame", cellObj.transform, new Color(1f, 0.35f, 0.3f, 0.36f));
            StretchFull(highlightObj.GetComponent<RectTransform>());
            Image highlightImg = highlightObj.GetComponent<Image>();
            highlightImg.raycastTarget = false;
            highlightObj.SetActive(false);

            // Nhãn ô trống
            Text emptyText = CreateText("EmptyLabel", cellObj.transform, uiFont, $"{(row == 0 ? "Tiền Tuyến" : "Hậu Tuyến")} {col + 1}", 15, FontStyle.Normal, new Color(0.45f, 0.56f, 0.70f), TextAnchor.MiddleCenter);
            StretchFull(emptyText.rectTransform);

            // Nội dung đơn vị trong ô
            GameObject visualRoot = CreateUIObject("UnitVisualRoot", cellObj.transform);
            RectTransform visualRt = visualRoot.GetComponent<RectTransform>();
            StretchFull(visualRt);

            // Avatar / Portrait trái
            GameObject portraitObj = CreatePanel("Portrait", visualRoot.transform, isPlayerSide ? new Color(0.24f, 0.54f, 0.88f) : new Color(0.82f, 0.25f, 0.28f));
            RectTransform portRt = portraitObj.GetComponent<RectTransform>();
            SetRectAnchors(portRt, 0.03f, 0.14f, 0.25f, 0.86f);
            Image portraitImg = portraitObj.GetComponent<Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;

            // Tên & chỉ số
            Text nameText = CreateText("NameText", visualRoot.transform, uiFont, "Unit", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRectAnchors(nameText.rectTransform, 0.28f, 0.72f, 0.97f, 0.95f);

            Text statsText = CreateText("StatsText", visualRoot.transform, uiFont, "ATK 20 | DEF 80", 13, FontStyle.Normal, new Color(0.68f, 0.80f, 0.95f), TextAnchor.MiddleLeft);
            SetRectAnchors(statsText.rectTransform, 0.28f, 0.54f, 0.97f, 0.72f);

            // Thanh HP
            Color hpColor = isPlayerSide ? new Color(0.18f, 0.80f, 0.44f, 1f) : new Color(0.92f, 0.28f, 0.30f, 1f);
            Slider hpSlider = CreateBarSlider("HpSlider", visualRoot.transform, new Color(0.10f, 0.06f, 0.08f, 0.95f), hpColor);
            SetRectAnchors(hpSlider.GetComponent<RectTransform>(), 0.28f, 0.34f, 0.97f, 0.52f);

            Text hpText = CreateText("HpText", hpSlider.transform, uiFont, "1800/1800", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchFull(hpText.rectTransform);

            // Thanh Shield + Text
            Slider shieldSlider = CreateBarSlider("ShieldSlider", visualRoot.transform, new Color(0.08f, 0.14f, 0.22f, 0.9f), new Color(0.22f, 0.74f, 0.97f, 1f));
            SetRectAnchors(shieldSlider.GetComponent<RectTransform>(), 0.28f, 0.20f, 0.64f, 0.31f);

            Text shieldText = CreateText("ShieldText", visualRoot.transform, uiFont, string.Empty, 12, FontStyle.Bold, new Color(0.49f, 0.83f, 0.99f), TextAnchor.MiddleLeft);
            SetRectAnchors(shieldText.rectTransform, 0.66f, 0.18f, 0.97f, 0.33f);

            // Thanh trạng thái Status Effects
            Text statusText = CreateText("StatusBadgesText", visualRoot.transform, uiFont, string.Empty, 12, FontStyle.Bold, new Color(1.0f, 0.82f, 0.40f), TextAnchor.MiddleLeft);
            SetRectAnchors(statusText.rectTransform, 0.28f, 0.02f, 0.97f, 0.19f);

            // Số sát thương / hồi máu bay lên
            Text popupText = CreateText("FloatingPopupText", cellObj.transform, uiFont, "-100", 22, FontStyle.Bold, new Color(1.0f, 0.35f, 0.30f), TextAnchor.MiddleCenter);
            RectTransform popRt = popupText.rectTransform;
            popRt.anchorMin = new Vector2(0.2f, 0.45f);
            popRt.anchorMax = new Vector2(0.9f, 0.95f);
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
                HighlightFrame = highlightImg,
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
                FloatingPopupText = popupText
            };
        }

        private static void BuildBottomCardDock(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject dock = CreateUIObject("BottomCardsPanel", parent);
            RectTransform rt = dock.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(16f, 12f);
            rt.offsetMax = new Vector2(-16f, 316f);

            // Nhóm 12 thẻ bài Tướng (71% chiều rộng)
            GameObject heroPanel = CreatePanel("HeroCardsPanel", dock.transform, new Color(0.06f, 0.09f, 0.14f, 0.92f));
            SetRectAnchors(heroPanel.GetComponent<RectTransform>(), 0.0f, 0.0f, 0.71f, 1.0f);

            Text heroTitle = CreateText("HeroCardsHeader", heroPanel.transform, uiFont, "THẺ BÀI TƯỚNG (Chọn thẻ → Chọn mục tiêu)", 14, FontStyle.Bold, new Color(0.62f, 0.78f, 0.96f), TextAnchor.MiddleLeft);
            SetRectAnchors(heroTitle.rectTransform, 0.015f, 0.90f, 0.98f, 0.99f);

            GameObject heroGridObj = CreateUIObject("HeroCardsGrid", heroPanel.transform);
            RectTransform heroGridRt = heroGridObj.GetComponent<RectTransform>();
            heroGridRt.anchorMin = Vector2.zero;
            heroGridRt.anchorMax = Vector2.one;
            heroGridRt.offsetMin = new Vector2(10f, 8f);
            heroGridRt.offsetMax = new Vector2(-10f, -32f);

            GridLayoutGroup heroGrid = heroGridObj.AddComponent<GridLayoutGroup>();
            heroGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            heroGrid.constraintCount = 6;
            heroGrid.cellSize = new Vector2(204f, 126f);
            heroGrid.spacing = new Vector2(6f, 6f);
            heroGrid.childAlignment = TextAnchor.UpperLeft;

            combatUI.HeroCardSlots = new TacticalCombatUI.CombatCardSlot[12];
            for (int i = 0; i < 12; i++)
            {
                combatUI.HeroCardSlots[i] = CreateCardSlot($"HeroCardSlot_{i + 1}", heroGridObj.transform, uiFont, false);
            }

            // Nhóm 4 thẻ Chiến Thuật (28% chiều rộng)
            GameObject tacPanel = CreatePanel("TacticalCardsPanel", dock.transform, new Color(0.09f, 0.07f, 0.15f, 0.92f));
            SetRectAnchors(tacPanel.GetComponent<RectTransform>(), 0.72f, 0.0f, 1.0f, 1.0f);

            Text tacTitle = CreateText("TacticalCardsHeader", tacPanel.transform, uiFont, "THẺ CHIẾN THUẬT (BỘ BỔ TRỢ)", 14, FontStyle.Bold, new Color(0.84f, 0.71f, 1.0f), TextAnchor.MiddleLeft);
            SetRectAnchors(tacTitle.rectTransform, 0.03f, 0.90f, 0.97f, 0.99f);

            GameObject tacGridObj = CreateUIObject("TacticalCardsGrid", tacPanel.transform);
            RectTransform tacGridRt = tacGridObj.GetComponent<RectTransform>();
            tacGridRt.anchorMin = Vector2.zero;
            tacGridRt.anchorMax = Vector2.one;
            tacGridRt.offsetMin = new Vector2(10f, 8f);
            tacGridRt.offsetMax = new Vector2(-10f, -32f);

            GridLayoutGroup tacGrid = tacGridObj.AddComponent<GridLayoutGroup>();
            tacGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            tacGrid.constraintCount = 2;
            tacGrid.cellSize = new Vector2(238f, 126f);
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

            Text headerTag = CreateText("HeaderTag", cardObj.transform, uiFont, isTactical ? "CHIẾN THUẬT" : "TƯỚNG • CƠ BẢN", 11, FontStyle.Bold, new Color(0.68f, 0.80f, 0.96f), TextAnchor.MiddleLeft);
            SetRectAnchors(headerTag.rectTransform, 0.06f, 0.76f, 0.75f, 0.96f);

            // Vòng Cost
            GameObject costBadge = CreatePanel("CostBadge", cardObj.transform, new Color(0.05f, 0.08f, 0.14f, 0.95f));
            SetRectAnchors(costBadge.GetComponent<RectTransform>(), 0.77f, 0.73f, 0.95f, 0.96f);
            costBadge.GetComponent<Image>().raycastTarget = false;
            Text costText = CreateText("CostText", costBadge.transform, uiFont, "2", 15, FontStyle.Bold, new Color(1.0f, 0.90f, 0.25f), TextAnchor.MiddleCenter);
            StretchFull(costText.rectTransform);

            Text titleText = CreateText("TitleText", cardObj.transform, uiFont, "Tên Thẻ Bài", 15, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRectAnchors(titleText.rectTransform, 0.06f, 0.34f, 0.94f, 0.73f);

            Text statsLine = CreateText("StatsLineText", cardObj.transform, uiFont, "1 Địch R0 | 100% ATK", 12, FontStyle.Normal, new Color(0.76f, 0.90f, 1.0f), TextAnchor.MiddleLeft);
            SetRectAnchors(statsLine.rectTransform, 0.06f, 0.06f, 0.94f, 0.32f);

            // Overlay khi Cooldown / Stun / Silence / Tử trận
            GameObject overlay = CreatePanel("LockOverlay", cardObj.transform, new Color(0.03f, 0.05f, 0.08f, 0.80f));
            StretchFull(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().raycastTarget = false;
            Text overlayText = CreateText("OverlayText", overlay.transform, uiFont, "HỒI: 2L", 16, FontStyle.Bold, new Color(1.0f, 0.42f, 0.42f), TextAnchor.MiddleCenter);
            StretchFull(overlayText.rectTransform);
            overlay.SetActive(false);

            return new TacticalCombatUI.CombatCardSlot
            {
                CardButton = btn,
                BackgroundImage = bgImg,
                BorderHighlightImage = borderImg,
                HeaderTagText = headerTag,
                CostText = costText,
                TitleText = titleText,
                StatsLineText = statsLine,
                OverlayObject = overlay,
                OverlayText = overlayText,
                IsTactical = isTactical
            };
        }

        private static void BuildResultModal(Transform parent, TacticalCombatUI combatUI, Font uiFont)
        {
            GameObject modal = CreatePanel("ResultModal", parent, new Color(0.02f, 0.03f, 0.06f, 0.86f));
            StretchFull(modal.GetComponent<RectTransform>());
            combatUI.ResultModal = modal;

            GameObject card = CreatePanel("ResultCard", modal.transform, new Color(0.08f, 0.11f, 0.18f, 0.98f));
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(700f, 380f);

            combatUI.ResultTitleText = CreateText("ResultTitleText", card.transform, uiFont, "CHIẾN THẮNG!", 38, FontStyle.Bold, new Color(1.0f, 0.85f, 0.25f), TextAnchor.MiddleCenter);
            SetRectAnchors(combatUI.ResultTitleText.rectTransform, 0.06f, 0.66f, 0.94f, 0.90f);

            combatUI.ResultDescText = CreateText("ResultDescText", card.transform, uiFont, "Toàn bộ kẻ địch đã bị tiêu diệt!", 20, FontStyle.Normal, new Color(0.84f, 0.89f, 0.96f), TextAnchor.MiddleCenter);
            SetRectAnchors(combatUI.ResultDescText.rectTransform, 0.08f, 0.34f, 0.92f, 0.64f);

            combatUI.RetryButton = CreateActionButton("RetryButton", card.transform, uiFont, "ĐÁNH LẠI", 18, new Color(0.14f, 0.42f, 0.99f, 1f), out _);
            SetRectAnchors(combatUI.RetryButton.GetComponent<RectTransform>(), 0.06f, 0.09f, 0.34f, 0.26f);

            combatUI.ReturnPrepButton = CreateActionButton("ReturnPrepButton", card.transform, uiFont, "VỀ ĐỘI HÌNH", 18, new Color(0.12f, 0.56f, 0.43f, 1f), out _);
            SetRectAnchors(combatUI.ReturnPrepButton.GetComponent<RectTransform>(), 0.36f, 0.09f, 0.64f, 0.26f);

            combatUI.ReturnLobbyButton = CreateActionButton("ReturnLobbyButton", card.transform, uiFont, "VỀ SẢNH", 18, new Color(0.28f, 0.33f, 0.41f, 1f), out _);
            SetRectAnchors(combatUI.ReturnLobbyButton.GetComponent<RectTransform>(), 0.66f, 0.09f, 0.94f, 0.26f);

            // Mặc định phải tắt trong Scene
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

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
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
