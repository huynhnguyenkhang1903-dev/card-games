using System;
using System.Collections.Generic;
using Antigravity.UI;
using Aurelia.Core;
using Aurelia.UnityClient.Online;
using UnityEngine;
using UnityEngine.UI;

namespace Aurelia.UnityClient
{
    /// <summary>
    /// Overlay chỉnh sửa đội hình 30 giây trước khi bắt đầu trận Đấu thường PvP.
    /// Tự khởi tạo Canvas nên không cần gắn prefab thủ công trên Scene.
    /// </summary>
    public class PvpFormationPrepOverlay : MonoBehaviour
    {
        private static PvpFormationPrepOverlay activeInstance;

        private const int GridRows = 2;
        private const int GridCols = 3;
        private const int MaxHeroes = 4;

        private Canvas overlayCanvas;
        private Font uiFont;

        private Text titleText;
        private Text timerText;
        private Text opponentStatusText;
        private Text helperText;
        private Button readyButton;
        private Text readyButtonText;
        private Button leaveButton;

        private readonly Button[,] cellButtons = new Button[GridRows, GridCols];
        private readonly Image[,] cellImages = new Image[GridRows, GridCols];
        private readonly Text[,] cellTexts = new Text[GridRows, GridCols];
        private readonly List<Button> heroPoolButtons = new List<Button>();
        private readonly List<Image> heroPoolImages = new List<Image>();
        private readonly List<string> heroPoolIds = new List<string>();

        private readonly string[,] gridHeroIds = new string[GridRows, GridCols];
        private int selectedRow = -1;
        private int selectedCol = -1;

        private float remainingSeconds = 30f;
        private bool localReady;
        private bool opponentReady;
        private bool isClosing;
        private string opponentName = "Đối thủ";

        private bool isLocalBotMode;
        private bool filterByFaction;
        private PvpFaction allowedFaction = PvpFaction.Light;
        private Action<List<UnitSetupSlotDto>> onLocalBotReady;
        private Action onLocalBotCancel;

        public static void Show(
            List<string> initialHeroIds,
            string oppName,
            int durationSeconds,
            bool oppReady)
        {
            Close();

            GameObject go = new GameObject("PvpFormationPrepOverlay");
            DontDestroyOnLoad(go);
            activeInstance = go.AddComponent<PvpFormationPrepOverlay>();
            activeInstance.isLocalBotMode = false;
            activeInstance.filterByFaction = false;
            activeInstance.opponentName = string.IsNullOrWhiteSpace(oppName) ? "Đối thủ" : oppName.Trim();
            activeInstance.remainingSeconds = Mathf.Max(1, durationSeconds);
            activeInstance.opponentReady = oppReady;
            activeInstance.localReady = false;
            activeInstance.InitGridFromHeroes(initialHeroIds);
            activeInstance.BuildUi();
            activeInstance.RefreshAllVisuals();
        }

        public static void ShowLocalBotPrep(
            PvpFaction localFaction,
            Action<List<UnitSetupSlotDto>> onReady,
            Action onCancel)
        {
            Close();

            GameObject go = new GameObject("PvpFormationPrepOverlay");
            DontDestroyOnLoad(go);
            activeInstance = go.AddComponent<PvpFormationPrepOverlay>();
            activeInstance.isLocalBotMode = true;
            activeInstance.filterByFaction = true;
            activeInstance.allowedFaction = localFaction;
            activeInstance.onLocalBotReady = onReady;
            activeInstance.onLocalBotCancel = onCancel;
            PvpFaction botFaction = localFaction == PvpFaction.Light ? PvpFaction.Shadow : PvpFaction.Light;
            activeInstance.opponentName = $"Máy ({GameCatalog.GetFactionDisplayName(botFaction)})";
            activeInstance.remainingSeconds = 0f;
            activeInstance.opponentReady = true;
            activeInstance.localReady = false;
            activeInstance.InitGridFromHeroes(GameCatalog.GetFactionDefaultTeam(localFaction));
            activeInstance.BuildUi();
            activeInstance.RefreshAllVisuals();
        }

        public static void UpdateStatus(bool oppReady, float serverRemainingSeconds = -1f)
        {
            if (activeInstance == null || activeInstance.isClosing) return;
            activeInstance.opponentReady = oppReady;
            if (serverRemainingSeconds >= 0f)
            {
                activeInstance.remainingSeconds = Mathf.Min(activeInstance.remainingSeconds, serverRemainingSeconds);
            }
            activeInstance.RefreshStatusVisuals();
        }

        public static void GetCurrentPlacement(out List<string> heroIds, out List<int> rows, out List<int> cols)
        {
            heroIds = new List<string>(MaxHeroes);
            rows = new List<int>(MaxHeroes);
            cols = new List<int>(MaxHeroes);
            if (activeInstance == null) return;

            for (int r = 0; r < GridRows; r++)
            {
                for (int c = 0; c < GridCols; c++)
                {
                    string id = activeInstance.gridHeroIds[r, c];
                    if (!string.IsNullOrEmpty(id))
                    {
                        heroIds.Add(id);
                        rows.Add(r);
                        cols.Add(c);
                    }
                }
            }
        }

        public static void Close()
        {
            if (activeInstance != null)
            {
                activeInstance.isClosing = true;
                Destroy(activeInstance.gameObject);
                activeInstance = null;
            }
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
            }
        }

        private void Update()
        {
            if (isClosing || isLocalBotMode) return;
            remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.unscaledDeltaTime);
            RefreshTimerVisual();
        }

        private void InitGridFromHeroes(List<string> initialHeroIds)
        {
            GameCatalog.EnsureInitialized();
            for (int r = 0; r < GridRows; r++)
            {
                for (int c = 0; c < GridCols; c++)
                {
                    gridHeroIds[r, c] = string.Empty;
                }
            }

            List<string> heroes = new List<string>(MaxHeroes);
            if (initialHeroIds != null)
            {
                for (int i = 0; i < initialHeroIds.Count && heroes.Count < MaxHeroes; i++)
                {
                    string id = initialHeroIds[i];
                    bool validFaction = !filterByFaction || GameCatalog.IsHeroValidForFaction(id, allowedFaction);
                    if (!string.IsNullOrWhiteSpace(id) && validFaction && GameCatalog.GetHero(id) != null && !heroes.Contains(id))
                    {
                        heroes.Add(id);
                    }
                }
            }

            List<string> fallbacks = filterByFaction
                ? GameCatalog.GetFactionDefaultTeam(allowedFaction)
                : new List<string> { "Paladin", "Assassin", "Sniper", "Mage" };
            for (int i = 0; i < fallbacks.Count && heroes.Count < MaxHeroes; i++)
            {
                if (!heroes.Contains(fallbacks[i]))
                {
                    heroes.Add(fallbacks[i]);
                }
            }

            int[,] frontCoords = { { 0, 1 }, { 0, 0 }, { 0, 2 } };
            int[,] backCoords = { { 1, 1 }, { 1, 2 }, { 1, 0 } };

            for (int i = 0; i < heroes.Count; i++)
            {
                string id = heroes[i];
                bool preferBack = IsBacklinePreferredHero(id);
                int[,] first = preferBack ? backCoords : frontCoords;
                int[,] second = preferBack ? frontCoords : backCoords;
                if (!TryPlace(id, first))
                {
                    TryPlace(id, second);
                }
            }
        }

        private static bool IsBacklinePreferredHero(string heroId)
        {
            return string.Equals(heroId, "Sniper", StringComparison.OrdinalIgnoreCase)
                || string.Equals(heroId, "Mage", StringComparison.OrdinalIgnoreCase)
                || string.Equals(heroId, "ShadowAshShaman", StringComparison.OrdinalIgnoreCase)
                || string.Equals(heroId, "ShadowEclipseLord", StringComparison.OrdinalIgnoreCase);
        }

        private bool TryPlace(string heroId, int[,] order)
        {
            for (int i = 0; i < order.GetLength(0); i++)
            {
                int r = order[i, 0];
                int c = order[i, 1];
                if (string.IsNullOrEmpty(gridHeroIds[r, c]))
                {
                    gridHeroIds[r, c] = heroId;
                    return true;
                }
            }
            return false;
        }

        private Font ResolveFont()
        {
            if (uiFont != null) return uiFont;
            Font loaded = Resources.Load<Font>("Fonts/LiberationSans") ?? Resources.Load<Font>("LiberationSans");
            if (loaded != null) return loaded;
            Font[] loadedFonts = Resources.FindObjectsOfTypeAll<Font>();
            for (int i = 0; i < loadedFonts.Length; i++)
            {
                if (loadedFonts[i] != null && loadedFonts[i].name.IndexOf("LiberationSans", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return loadedFonts[i];
                }
            }
            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 20);
        }

        private void BuildUi()
        {
            uiFont = ResolveFont();

            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 950;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            GameObject backdrop = CreateRect("Backdrop", transform, Vector2.zero, Vector2.one);
            Image bgImg = backdrop.AddComponent<Image>();
            bgImg.color = AureliaGraphicsUpgrader.ColorBackdropModal;
            bgImg.raycastTarget = true;

            GameObject win = CreateRect("PrepWindow", backdrop.transform, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f));
            Image winImg = win.AddComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(winImg, DarkFantasyFrameStyle.ObsidianPanel);

            // Header
            titleText = CreateText("Title", win.transform, 24, AureliaGraphicsUpgrader.ColorTextAccentGold, new Vector2(0.03f, 0.89f), new Vector2(0.68f, 0.97f));
            titleText.fontStyle = FontStyle.Bold;
            AureliaGraphicsUpgrader.ApplyTypographyRange(titleText, 16, 24, FontStyle.Bold, true, 1.2f);
            titleText.text = filterByFaction
                ? $"CHỌN ĐỘI HÌNH [{GameCatalog.GetFactionDisplayName(allowedFaction)}] — VS {opponentName}"
                : $"CHUẨN BỊ ĐỘI HÌNH — VS {opponentName}";

            timerText = CreateText("Timer", win.transform, 26, AureliaGraphicsUpgrader.ColorTextAccentBlue, new Vector2(0.70f, 0.89f), new Vector2(0.97f, 0.97f));
            timerText.alignment = TextAnchor.MiddleRight;
            timerText.fontStyle = FontStyle.Bold;

            opponentStatusText = CreateText("OpponentStatus", win.transform, 15, AureliaGraphicsUpgrader.ColorTextAccentGold, new Vector2(0.03f, 0.82f), new Vector2(0.97f, 0.88f));
            AureliaGraphicsUpgrader.ApplyTypographyRange(opponentStatusText, 13, 15, FontStyle.Bold, false);

            // Thanh thông tin Phe + Bị động + 4 Thẻ Sức Mạnh (khi chơi chế độ phân phe)
            if (filterByFaction)
            {
                GameObject factionBar = CreateRect("FactionInfoBar", win.transform, new Vector2(0.03f, 0.73f), new Vector2(0.97f, 0.82f));
                Image fImg = factionBar.AddComponent<Image>();
                bool isLight = allowedFaction == PvpFaction.Light;
                fImg.color = isLight
                    ? new Color(0.22f, 0.17f, 0.08f, 0.92f)
                    : new Color(0.22f, 0.09f, 0.16f, 0.92f);
                AureliaGraphicsUpgrader.EnsureSubtleOutline(factionBar, isLight
                    ? new Color(0.831f, 0.635f, 0.298f, 0.85f)
                    : new Color(0.680f, 0.310f, 0.480f, 0.85f), 1.3f);

                List<string> tacIds = GameCatalog.GetFactionTacticalCardIds(allowedFaction);
                List<string> tacNames = new List<string>(tacIds.Count);
                for (int i = 0; i < tacIds.Count; i++)
                {
                    CardDefinition cd = GameCatalog.GetCard(tacIds[i]);
                    tacNames.Add(cd != null ? cd.CardName : tacIds[i]);
                }

                Text passiveTxt = CreateText("FactionPassiveText", factionBar.transform, 12, AureliaGraphicsUpgrader.ColorTextPrimary, new Vector2(0.02f, 0.48f), new Vector2(0.98f, 0.96f));
                passiveTxt.alignment = TextAnchor.MiddleLeft;
                AureliaGraphicsUpgrader.ApplyTypographyRange(passiveTxt, 11, 13, FontStyle.Bold, false);
                passiveTxt.text = $"[{GameCatalog.GetFactionDisplayName(allowedFaction)}] {GameCatalog.GetFactionPassiveName(allowedFaction)}: {GameCatalog.GetFactionPassiveDescription(allowedFaction)}";

                Text tacTxt = CreateText("FactionTacticalsText", factionBar.transform, 12, AureliaGraphicsUpgrader.ColorTextAccentGold, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.48f));
                tacTxt.alignment = TextAnchor.MiddleLeft;
                AureliaGraphicsUpgrader.ApplyTypographyRange(tacTxt, 11, 13, FontStyle.Normal, false);
                tacTxt.text = $"4 Thẻ Sức Mạnh: {string.Join("  /  ", tacNames)}";
            }

            float gridShift = filterByFaction ? -0.025f : 0f;

            // Grid labels
            Text backLbl = CreateText("BacklineLbl", win.transform, 14, new Color(0.70f, 0.82f, 0.98f), new Vector2(0.04f, 0.70f + gridShift), new Vector2(0.68f, 0.75f + gridShift));
            backLbl.alignment = TextAnchor.MiddleCenter;
            backLbl.text = "HÀNG SAU (Hậu phương — bảo vệ bởi Hàng trước)";

            Text frontLbl = CreateText("FrontlineLbl", win.transform, 14, new Color(1.0f, 0.78f, 0.48f), new Vector2(0.04f, 0.45f + gridShift), new Vector2(0.68f, 0.50f + gridShift));
            frontLbl.alignment = TextAnchor.MiddleCenter;
            frontLbl.text = "HÀNG TRƯỚC (Tiền tuyến — Khóa tiền tuyến)";

            // Row 1 (Backline - displayed on top)
            BuildGridRow(win.transform, 1, 0.51f + gridShift, 0.69f + gridShift);
            // Row 0 (Frontline - displayed below)
            BuildGridRow(win.transform, 0, 0.26f + gridShift, 0.44f + gridShift);

            // Right panel: Hero Pool
            GameObject poolPanel = CreateRect("HeroPoolPanel", win.transform, new Vector2(0.71f, 0.26f + gridShift), new Vector2(0.96f, 0.75f + gridShift));
            Image poolImg = poolPanel.AddComponent<Image>();
            poolImg.color = new Color(0.05f, 0.08f, 0.14f, 0.95f);

            Text poolTitle = CreateText("PoolTitle", poolPanel.transform, 15, AureliaGraphicsUpgrader.ColorTextAccentGold, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.96f));
            poolTitle.alignment = TextAnchor.MiddleCenter;
            poolTitle.fontStyle = FontStyle.Bold;
            poolTitle.text = filterByFaction
                ? (allowedFaction == PvpFaction.Shadow ? "KHO BÓNG TỐI (5)" : "KHO ÁNH SÁNG (5)")
                : "ĐỔI TƯỚNG";

            BuildHeroPool(poolPanel.transform);

            // Helper text
            helperText = CreateText("HelperText", win.transform, 15, new Color(0.84f, 0.90f, 0.98f), new Vector2(0.04f, 0.15f), new Vector2(0.96f, 0.23f));
            helperText.alignment = TextAnchor.MiddleCenter;
            AureliaGraphicsUpgrader.ApplyTypographyRange(helperText, 13, 15, FontStyle.Normal, false);
            helperText.text = "Chạm 1 ô tướng rồi chạm ô khác để di chuyển/đổi chỗ, hoặc chạm đơn vị bên phải để thay vào ô đang chọn.";

            // Footer buttons
            leaveButton = CreateButton("BtnLeavePrep", win.transform, isLocalBotMode ? "QUAY LẠI" : "RỜI TRẬN", new Color(0.56f, 0.18f, 0.21f, 0.98f),
                new Vector2(0.04f, 0.04f), new Vector2(0.30f, 0.13f), out _, out _);
            AureliaGraphicsUpgrader.ApplyButtonTheme(leaveButton, ButtonTone.Danger);
            leaveButton.onClick.AddListener(OnLeaveClicked);

            readyButton = CreateButton("BtnReadyPrep", win.transform, isLocalBotMode ? "VÀO TRẬN ĐẤU VỚI MÁY" : "SẴN SÀNG", new Color(0.14f, 0.42f, 0.37f, 0.98f),
                new Vector2(0.34f, 0.04f), new Vector2(0.96f, 0.13f), out _, out readyButtonText);
            AureliaGraphicsUpgrader.ApplyButtonTheme(readyButton, ButtonTone.Positive);
            readyButton.onClick.AddListener(OnReadyClicked);
        }

        private void BuildGridRow(Transform parent, int row, float yMin, float yMax)
        {
            float colWidth = 0.20f;
            float gap = 0.02f;
            float startX = 0.04f;
            for (int c = 0; c < GridCols; c++)
            {
                float xMin = startX + c * (colWidth + gap);
                float xMax = xMin + colWidth;
                int capturedR = row;
                int capturedC = c;
                Button btn = CreateButton($"Cell_{row}_{c}", parent, string.Empty, new Color(0.11f, 0.16f, 0.26f, 0.96f),
                    new Vector2(xMin, yMin), new Vector2(xMax, yMax), out Image img, out Text txt);
                AureliaGraphicsUpgrader.ApplyTypographyRange(txt, 12, 16, FontStyle.Bold, false);
                btn.onClick.AddListener(() => OnCellClicked(capturedR, capturedC));

                cellButtons[row, c] = btn;
                cellImages[row, c] = img;
                cellTexts[row, c] = txt;
            }
        }

        private void BuildHeroPool(Transform poolParent)
        {
            GameCatalog.EnsureInitialized();
            List<string> candidates = new List<string>();
            if (filterByFaction)
            {
                List<string> factionIds = GameCatalog.GetFactionHeroIds(allowedFaction);
                for (int i = 0; i < factionIds.Count; i++)
                {
                    if (GameCatalog.GetHero(factionIds[i]) != null && !candidates.Contains(factionIds[i]))
                    {
                        candidates.Add(factionIds[i]);
                    }
                }
            }
            else
            {
                PlayerSaveDataDto save = JsonSaveService.Load();
                if (save != null && save.UnlockedHeroIds != null)
                {
                    for (int i = 0; i < save.UnlockedHeroIds.Count; i++)
                    {
                        string id = save.UnlockedHeroIds[i];
                        if (!string.IsNullOrWhiteSpace(id) && GameCatalog.GetHero(id) != null && !candidates.Contains(id))
                        {
                            candidates.Add(id);
                        }
                    }
                }
                string[] fallbacks = { "Paladin", "Assassin", "Sniper", "Mage", "MagmaGolem" };
                for (int i = 0; i < fallbacks.Length; i++)
                {
                    if (GameCatalog.GetHero(fallbacks[i]) != null && !candidates.Contains(fallbacks[i]))
                    {
                        candidates.Add(fallbacks[i]);
                    }
                }
            }

            heroPoolButtons.Clear();
            heroPoolImages.Clear();
            heroPoolIds.Clear();

            float topY = 0.82f;
            float bottomY = 0.04f;
            int count = Mathf.Min(candidates.Count, 6);
            if (count <= 0) return;

            float slotH = (topY - bottomY) / count;
            for (int i = 0; i < count; i++)
            {
                string id = candidates[i];
                HeroDefinition def = GameCatalog.GetHero(id);
                float yMax = topY - i * slotH - 0.01f;
                float yMin = topY - (i + 1) * slotH + 0.01f;
                string label = def != null ? def.HeroName : id;
                Button btn = CreateButton($"PoolHero_{id}", poolParent, label, new Color(0.14f, 0.21f, 0.34f, 0.96f),
                    new Vector2(0.06f, yMin), new Vector2(0.94f, yMax), out Image img, out Text txt);
                AureliaGraphicsUpgrader.ApplyTypographyRange(txt, 12, 14, FontStyle.Bold, false);
                string capturedId = id;
                btn.onClick.AddListener(() => OnPoolHeroClicked(capturedId));

                heroPoolIds.Add(id);
                heroPoolButtons.Add(btn);
                heroPoolImages.Add(img);
            }
        }

        private void OnCellClicked(int r, int c)
        {
            if (localReady) return;
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);

            if (selectedRow < 0 || selectedCol < 0)
            {
                if (!string.IsNullOrEmpty(gridHeroIds[r, c]))
                {
                    selectedRow = r;
                    selectedCol = c;
                }
                RefreshAllVisuals();
                return;
            }

            if (selectedRow == r && selectedCol == c)
            {
                selectedRow = -1;
                selectedCol = -1;
                RefreshAllVisuals();
                return;
            }

            // Hoán đổi hoặc di chuyển tướng giữa 2 ô
            string temp = gridHeroIds[r, c];
            gridHeroIds[r, c] = gridHeroIds[selectedRow, selectedCol];
            gridHeroIds[selectedRow, selectedCol] = temp;
            selectedRow = -1;
            selectedCol = -1;
            RefreshAllVisuals();
        }

        private void OnPoolHeroClicked(string heroId)
        {
            if (localReady || string.IsNullOrEmpty(heroId)) return;
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);

            // Nếu đang chọn 1 ô, đưa tướng vào ô đó (hoặc đổi chỗ nếu tướng đã có trên sân)
            if (selectedRow >= 0 && selectedCol >= 0)
            {
                if (TryFindHeroOnGrid(heroId, out int existingR, out int existingC))
                {
                    string tmp = gridHeroIds[selectedRow, selectedCol];
                    gridHeroIds[selectedRow, selectedCol] = heroId;
                    gridHeroIds[existingR, existingC] = tmp;
                }
                else
                {
                    gridHeroIds[selectedRow, selectedCol] = heroId;
                }
                selectedRow = -1;
                selectedCol = -1;
                RefreshAllVisuals();
                return;
            }

            // Nếu chưa chọn ô mà chưa có trên sân & còn dưới 4 tướng thì tự thêm vào ô trống
            if (!TryFindHeroOnGrid(heroId, out _, out _) && CountDeployedHeroes() < MaxHeroes)
            {
                int[,] order = { { 0, 1 }, { 0, 0 }, { 0, 2 }, { 1, 1 }, { 1, 0 }, { 1, 2 } };
                TryPlace(heroId, order);
                RefreshAllVisuals();
            }
        }

        private bool TryFindHeroOnGrid(string heroId, out int row, out int col)
        {
            for (int r = 0; r < GridRows; r++)
            {
                for (int c = 0; c < GridCols; c++)
                {
                    if (string.Equals(gridHeroIds[r, c], heroId, StringComparison.OrdinalIgnoreCase))
                    {
                        row = r;
                        col = c;
                        return true;
                    }
                }
            }
            row = -1;
            col = -1;
            return false;
        }

        private int CountDeployedHeroes()
        {
            int count = 0;
            for (int r = 0; r < GridRows; r++)
            {
                for (int c = 0; c < GridCols; c++)
                {
                    if (!string.IsNullOrEmpty(gridHeroIds[r, c])) count++;
                }
            }
            return count;
        }

        private void OnReadyClicked()
        {
            if (localReady || isClosing) return;
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);

            localReady = true;
            selectedRow = -1;
            selectedCol = -1;

            if (isLocalBotMode)
            {
                List<UnitSetupSlotDto> slots = BuildLocalUnitSlots();
                Action<List<UnitSetupSlotDto>> readyCb = onLocalBotReady;
                onLocalBotReady = null;
                onLocalBotCancel = null;
                Close();
                readyCb?.Invoke(slots);
                return;
            }

            ApplyReadyButtonLockedVisual();
            RefreshAllVisuals();

            GetCurrentPlacement(out List<string> ids, out List<int> rows, out List<int> cols);
            PhotonPvpClient.EnsureExists().SubmitPrepReady(ids, rows, cols);
        }

        private List<UnitSetupSlotDto> BuildLocalUnitSlots()
        {
            List<UnitSetupSlotDto> slots = new List<UnitSetupSlotDto>(MaxHeroes);
            int idx = 0;
            for (int r = 0; r < GridRows; r++)
            {
                for (int c = 0; c < GridCols; c++)
                {
                    string id = gridHeroIds[r, c];
                    if (string.IsNullOrEmpty(id)) continue;
                    if (filterByFaction && !GameCatalog.IsHeroValidForFaction(id, allowedFaction)) continue;
                    slots.Add(StoryCatalog.CreateHeroSlot($"P_{id}_{idx++}", id, TeamSide.Player, TeamSide.Player, r, c));
                }
            }
            if (slots.Count == 0)
            {
                List<string> defaults = GameCatalog.GetFactionDefaultTeam(allowedFaction);
                int[,] coords = { { 0, 1 }, { 0, 0 }, { 1, 1 }, { 1, 2 } };
                for (int i = 0; i < defaults.Count && i < 4; i++)
                {
                    slots.Add(StoryCatalog.CreateHeroSlot($"P_{defaults[i]}_{i}", defaults[i], TeamSide.Player, TeamSide.Player, coords[i, 0], coords[i, 1]));
                }
            }
            return slots;
        }

        private void OnLeaveClicked()
        {
            if (isClosing) return;
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            if (isLocalBotMode)
            {
                Action cancelCb = onLocalBotCancel;
                onLocalBotReady = null;
                onLocalBotCancel = null;
                Close();
                cancelCb?.Invoke();
                return;
            }
            PhotonPvpClient.Instance?.CancelPrepAndLeave();
            Close();
        }

        private void ApplyReadyButtonLockedVisual()
        {
            if (readyButton != null)
            {
                readyButton.interactable = false;
                AureliaGraphicsUpgrader.ApplyButtonTheme(readyButton, ButtonTone.Disabled);
            }
            if (readyButtonText != null)
            {
                readyButtonText.color = AureliaGraphicsUpgrader.ColorTextDisabled;
                readyButtonText.text = "Đang chờ đối thủ";
            }
        }

        private void RefreshAllVisuals()
        {
            RefreshTimerVisual();
            RefreshStatusVisuals();

            for (int r = 0; r < GridRows; r++)
            {
                for (int c = 0; c < GridCols; c++)
                {
                    string id = gridHeroIds[r, c];
                    bool isSelected = r == selectedRow && c == selectedCol;
                    Image img = cellImages[r, c];
                    Text txt = cellTexts[r, c];
                    Button btn = cellButtons[r, c];
                    if (btn != null) btn.interactable = !localReady;

                    if (img != null)
                    {
                        if (isSelected)
                        {
                            img.color = new Color(0.831f, 0.635f, 0.298f, 0.98f); // #D4A24C
                        }
                        else if (!string.IsNullOrEmpty(id))
                        {
                            img.color = r == 0
                                ? new Color(0.141f, 0.196f, 0.278f, 0.98f)
                                : new Color(0.106f, 0.149f, 0.220f, 0.98f);
                        }
                        else
                        {
                            img.color = new Color(0.086f, 0.106f, 0.141f, 0.90f);
                        }
                    }

                    if (txt != null)
                    {
                        if (string.IsNullOrEmpty(id))
                        {
                            txt.color = AureliaGraphicsUpgrader.ColorTextDisabled;
                            txt.text = "(Ô trống)";
                        }
                        else
                        {
                            HeroDefinition def = GameCatalog.GetHero(id);
                            string name = def != null ? def.HeroName : id;
                            string stats = def != null ? $"\nHP {def.BaseHP} | DEF {def.BaseDEF} | AP {def.APContribution}" : string.Empty;
                            txt.color = isSelected ? AureliaGraphicsUpgrader.ColorTextOnPrimary : AureliaGraphicsUpgrader.ColorTextPrimary;
                            txt.text = name + stats;
                        }
                    }
                }
            }

            for (int i = 0; i < heroPoolButtons.Count; i++)
            {
                string id = heroPoolIds[i];
                bool deployed = TryFindHeroOnGrid(id, out _, out _);
                if (heroPoolButtons[i] != null) heroPoolButtons[i].interactable = !localReady;
                if (heroPoolImages[i] != null)
                {
                    heroPoolImages[i].color = deployed
                        ? new Color(0.16f, 0.36f, 0.26f, 0.96f)
                        : new Color(0.14f, 0.20f, 0.32f, 0.96f);
                }
            }

            if (localReady)
            {
                ApplyReadyButtonLockedVisual();
            }
        }

        private void RefreshTimerVisual()
        {
            if (timerText == null) return;
            if (isLocalBotMode)
            {
                timerText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
                timerText.text = "ĐẤU VỚI MÁY";
                return;
            }
            int sec = Mathf.CeilToInt(remainingSeconds);
            timerText.text = $"{sec}s";
            if (sec <= 10)
            {
                timerText.color = AureliaGraphicsUpgrader.ColorTextWarningRed;
            }
            else
            {
                timerText.color = AureliaGraphicsUpgrader.ColorTextAccentBlue;
            }
        }

        private void RefreshStatusVisuals()
        {
            if (opponentStatusText == null) return;
            if (isLocalBotMode)
            {
                opponentStatusText.color = new Color(0.286f, 0.620f, 0.557f, 1.0f);
                opponentStatusText.text = $"Đối thủ ({opponentName}): ĐÃ SẴN SÀNG! Chọn 4 trong 5 đơn vị thuộc phe của bạn rồi bấm VÀO TRẬN.";
                return;
            }
            if (opponentReady)
            {
                opponentStatusText.color = new Color(0.286f, 0.620f, 0.557f, 1.0f);
                opponentStatusText.text = $"Đối thủ ({opponentName}): ĐÃ SẴN SÀNG!";
            }
            else
            {
                opponentStatusText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
                opponentStatusText.text = $"Đối thủ ({opponentName}): Đang chỉnh đội hình...";
            }
        }

        private GameObject CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private Text CreateText(string name, Transform parent, int size, Color color, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = CreateRect(name, parent, aMin, aMax);
            Text t = go.AddComponent<Text>();
            t.font = uiFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleLeft;
            return t;
        }

        private Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bg,
            Vector2 aMin,
            Vector2 aMax,
            out Image imgOut,
            out Text txtOut)
        {
            GameObject go = CreateRect(name, parent, aMin, aMax);
            imgOut = go.AddComponent<Image>();
            imgOut.color = bg;
            Button btn = go.AddComponent<Button>();

            txtOut = CreateText("Lbl", go.transform, 18, Color.white, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
            txtOut.alignment = TextAnchor.MiddleCenter;
            txtOut.fontStyle = FontStyle.Bold;
            txtOut.text = label;
            return btn;
        }
    }
}
