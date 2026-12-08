using System;
using System.Collections.Generic;
using Aurelia.Core;
using Aurelia.UnityClient;
using Aurelia.UnityClient.Online;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Giao diện Mở rộng cho MainMenu:
    /// 1. Chiến dịch Cốt truyện 3 Chương phân nhánh (Aurelia: Lò Tro Tàn & Lời Thề Mặt Trời)
    /// 2. Chế độ Cờ Thế 1 Lượt (Tactical Puzzle + Cộng đồng UGC)
    /// 3. Hub Online (Auth, Cloud Save, Bảng Xếp Hạng, Async Arena & Live PvP SignalR)
    /// Tự động dựng UI sạch sẽ lúc runtime để chạy ngay trên MainMenuScene hiện có.
    /// </summary>
    public class StoryAndOnlineHubUI : MonoBehaviour
    {
        private TacticalMainMenuUI ownerMenu;
        private Font uiFont;
        private GameObject modeHubBar;

        private GameObject campaignModal;
        private RectTransform campaignListRoot;

        private GameObject towerModal;
        private Text towerRecordText;
        private Text towerButtonLabel;

        private GameObject puzzleModal;
        private RectTransform puzzleListRoot;
        private Text puzzleStatusText;

        private GameObject onlineModal;
        private InputField serverUrlInput;
        private InputField usernameInput;
        private InputField passwordInput;
        private InputField roomCodeInput;
        private Text onlineStatusText;
        private Text onlineOutputText;

        private readonly List<GameObject> spawnedCampaignRows = new List<GameObject>();
        private readonly List<GameObject> spawnedPuzzleRows = new List<GameObject>();
        private bool eventsBound;

        public void Initialize(TacticalMainMenuUI menu)
        {
            ownerMenu = menu;
            uiFont = ResolveHubFont(menu);

            AureliaApiClient.EnsureExists();
            SignalRPvpClient.EnsureExists();
            BindSignalREvents();
            BuildTopModeBar();
        }

        private static Font ResolveHubFont(TacticalMainMenuUI menu)
        {
            if (menu != null && menu.GameTitleText != null && menu.GameTitleText.font != null)
            {
                return menu.GameTitleText.font;
            }
            Font loaded = Resources.Load<Font>("Fonts/LiberationSans") ?? Resources.Load<Font>("LiberationSans");
            if (loaded != null) return loaded;
            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 20);
        }

        private void OnDestroy()
        {
            if (eventsBound && SignalRPvpClient.Instance != null)
            {
                SignalRPvpClient.Instance.OnRoomUpdated -= HandleRoomUpdated;
                SignalRPvpClient.Instance.OnMatchStarted -= HandleMatchStarted;
                SignalRPvpClient.Instance.OnServerError -= HandleServerError;
                SignalRPvpClient.Instance.OnConnectionStatusChanged -= HandleConnectionStatus;
            }
            eventsBound = false;
        }

        private void BindSignalREvents()
        {
            if (eventsBound || SignalRPvpClient.Instance == null) return;
            eventsBound = true;
            SignalRPvpClient.Instance.OnRoomUpdated += HandleRoomUpdated;
            SignalRPvpClient.Instance.OnMatchStarted += HandleMatchStarted;
            SignalRPvpClient.Instance.OnServerError += HandleServerError;
            SignalRPvpClient.Instance.OnConnectionStatusChanged += HandleConnectionStatus;
        }

        public bool HasOpenSubModal()
        {
            return (campaignModal != null && campaignModal.activeSelf)
                || (towerModal != null && towerModal.activeSelf)
                || (puzzleModal != null && puzzleModal.activeSelf)
                || (onlineModal != null && onlineModal.activeSelf);
        }

        public void SetModeBarVisible(bool visible)
        {
            if (modeHubBar != null && modeHubBar.activeSelf != visible)
            {
                modeHubBar.SetActive(visible);
            }
        }

        public void CloseSubModals()
        {
            if (campaignModal != null) campaignModal.SetActive(false);
            if (towerModal != null) towerModal.SetActive(false);
            if (puzzleModal != null) puzzleModal.SetActive(false);
            if (onlineModal != null) onlineModal.SetActive(false);
        }

        private Transform ResolveSafeContainer()
        {
            Transform rootCanvas = ownerMenu != null ? ownerMenu.transform : transform;
            return rootCanvas.Find("SafeAreaContainer")
                ?? rootCanvas.Find("SafeAreaRoot")
                ?? rootCanvas;
        }

        private void BuildTopModeBar()
        {
            Transform safeRoot = ResolveSafeContainer();
            Transform existing = safeRoot.Find("AureliaModeHubBar");
            if (existing != null)
            {
                modeHubBar = existing.gameObject;
                return;
            }

            GameObject bar = new GameObject("AureliaModeHubBar", typeof(RectTransform));
            bar.transform.SetParent(safeRoot, false);
            modeHubBar = bar;

            // Đảm bảo thanh chế độ luôn nằm ngay sau QuickFeaturesBar, PHÍA SAU toàn bộ các Modal popup
            Transform quickBar = safeRoot.Find("QuickFeaturesBar");
            if (quickBar != null)
            {
                bar.transform.SetSiblingIndex(quickBar.GetSiblingIndex() + 1);
            }
            else
            {
                bar.transform.SetAsFirstSibling();
            }

            RectTransform rt = bar.GetComponent<RectTransform>();
            // Đặt ở khoảng trống phía trên ActionPanel (0.50..0.98, 0.79..0.87), cân 4 nút không chồng lấn
            rt.anchorMin = new Vector2(0.50f, 0.79f);
            rt.anchorMax = new Vector2(0.98f, 0.87f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            PlayerSaveDataDto save = JsonSaveService.Load();
            int bestFloor = save != null ? save.BestTowerFloorCleared : 0;

            Button btnStory = CreateBtn("BtnCampaign", bar.transform, "PHÓ BẢN", new Color(0.16f, 0.42f, 0.72f, 0.96f), DarkFantasyFrameStyle.ArcaneBlueButton);
            ConfigureModeBarButtonText(btnStory);
            btnStory.onClick.AddListener(OpenCampaignModal);

            Button btnTower = CreateBtn("BtnTower", bar.transform, $"LEO THÁP ({bestFloor}/5)", new Color(0.68f, 0.18f, 0.28f, 0.96f), DarkFantasyFrameStyle.CrimsonButton);
            towerButtonLabel = ConfigureModeBarButtonText(btnTower);
            btnTower.onClick.AddListener(OpenTowerModal);

            Button btnPuzzle = CreateBtn("BtnPuzzle", bar.transform, "CỜ THẾ", new Color(0.68f, 0.44f, 0.14f, 0.96f), DarkFantasyFrameStyle.GoldActionButton);
            ConfigureModeBarButtonText(btnPuzzle);
            btnPuzzle.onClick.AddListener(OpenPuzzleModal);

            Button btnOnline = CreateBtn("BtnOnline", bar.transform, "ONLINE / PvP", new Color(0.18f, 0.56f, 0.38f, 0.96f), DarkFantasyFrameStyle.EmeraldButton);
            ConfigureModeBarButtonText(btnOnline);
            btnOnline.onClick.AddListener(OpenOnlineModal);
        }

        private static Text ConfigureModeBarButtonText(Button btn)
        {
            if (btn == null) return null;
            Text t = btn.GetComponentInChildren<Text>();
            if (t != null)
            {
                t.fontSize = 15;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 10;
                t.resizeTextMaxSize = 15;
            }
            return t;
        }

        public void OpenTowerModal()
        {
            ownerMenu?.CloseAllModals();
            EnsureTowerModal();
            RefreshTowerModalContent();
            towerModal.SetActive(true);
            towerModal.transform.SetAsLastSibling();
            ownerMenu?.RefreshModeBarVisibility();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
        }

        private void EnsureTowerModal()
        {
            if (towerModal != null) return;
            towerModal = CreateModalShell("TowerModeModal", "CHẾ ĐỘ LEO THÁP 5 TẦNG — 12 DI VẬT PHÁ LUẬT", out RectTransform body, () => towerModal.SetActive(false));

            towerRecordText = CreateText("TowerRecord", body, 19, new Color(1.0f, 0.86f, 0.32f), new Vector2(0.03f, 0.86f), new Vector2(0.97f, 0.96f));
            towerRecordText.fontStyle = FontStyle.Bold;

            GameObject listPanel = new GameObject("TowerFloorsSummary", typeof(RectTransform), typeof(Image));
            listPanel.transform.SetParent(body, false);
            RectTransform lrt = listPanel.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.03f, 0.24f);
            lrt.anchorMax = new Vector2(0.97f, 0.84f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(listPanel.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel, true);
            listPanel.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.18f, 0.96f);

            VerticalLayoutGroup vlg = listPanel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 12, 12);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            List<TowerFloorDefinitionDto> floors = TowerAndRelicCatalog.GetAllTowerFloors();
            for (int i = 0; i < floors.Count; i++)
            {
                TowerFloorDefinitionDto f = floors[i];
                GameObject row = new GameObject($"TowerFloorRow_{f.FloorNumber}", typeof(RectTransform), typeof(Image));
                row.transform.SetParent(listPanel.transform, false);
                row.GetComponent<Image>().color = f.IsBossFloor
                    ? new Color(0.28f, 0.10f, 0.14f, 0.92f)
                    : new Color(0.11f, 0.16f, 0.25f, 0.92f);

                string bossTag = f.IsBossFloor ? "[BOSS] " : string.Empty;
                string lavaNote = (f.InitialEnemyLavaCells != null && f.InitialEnemyLavaCells.Count > 0) ? " | Sẵn Ô Dung Nham" : string.Empty;
                Text rowTxt = CreateText("Txt", row.transform, 16, f.IsBossFloor ? new Color(1.0f, 0.86f, 0.45f) : Color.white, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f));
                rowTxt.text = $"{bossTag}Tầng {f.FloorNumber}: {f.Title} (+{f.RewardGold} Vàng, +{f.RewardDiamonds} KC{lavaNote})\n{f.Subtitle}";
                rowTxt.resizeTextForBestFit = true;
                rowTxt.resizeTextMinSize = 11;
                rowTxt.resizeTextMaxSize = 16;
            }

            Text ruleHint = CreateText("TowerRuleHint", body, 15, new Color(0.75f, 0.90f, 1.0f), new Vector2(0.03f, 0.14f), new Vector2(0.62f, 0.22f));
            ruleHint.text = "Mỗi tầng vượt qua được chọn 1 trong 3 Di Vật Phá Luật cộng dồn đến Tầng 5 (Đỉnh Tháp Nhật Thực)!";
            ruleHint.resizeTextForBestFit = true;
            ruleHint.resizeTextMinSize = 11;
            ruleHint.resizeTextMaxSize = 15;

            Button startBtn = CreateBtn("BtnStartTower", body, "BẮT ĐẦU LEO THÁP (TẦNG 1/5)", new Color(0.76f, 0.24f, 0.20f),
                new Vector2(0.64f, 0.06f), new Vector2(0.97f, 0.21f), DarkFantasyFrameStyle.GoldActionButton);
            startBtn.onClick.AddListener(LaunchTowerRun);
        }

        private void RefreshTowerModalContent()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            int best = save != null ? save.BestTowerFloorCleared : 0;
            int clears = save != null ? save.TotalTowerClears : 0;
            if (towerRecordText != null)
            {
                towerRecordText.text = $"Kỷ lục cao nhất: Tầng {best}/{TowerAndRelicCatalog.MaxFloors}  |  Số lần phá đảo Đỉnh Tháp: {clears}";
            }
            if (towerButtonLabel != null)
            {
                towerButtonLabel.text = $"LEO THÁP ({best}/5)";
            }
        }

        private void LaunchTowerRun()
        {
            BattleSessionData.StartNewTowerRun();
            SceneManager.LoadScene(ownerMenu != null ? ownerMenu.PrepSceneName : "PrepScene");
        }

        public void OpenCampaignModal()
        {
            ownerMenu?.CloseAllModals();
            EnsureCampaignModal();
            RefreshCampaignList();
            campaignModal.SetActive(true);
            campaignModal.transform.SetAsLastSibling();
            ownerMenu?.RefreshModeBarVisibility();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
        }

        public void OpenPuzzleModal()
        {
            ownerMenu?.CloseAllModals();
            EnsurePuzzleModal();
            RefreshLocalPuzzleList();
            puzzleModal.SetActive(true);
            puzzleModal.transform.SetAsLastSibling();
            ownerMenu?.RefreshModeBarVisibility();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
        }

        public void OpenOnlineModal()
        {
            ownerMenu?.CloseAllModals();
            EnsureOnlineModal();
            onlineModal.SetActive(true);
            onlineModal.transform.SetAsLastSibling();
            ownerMenu?.RefreshModeBarVisibility();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
        }

        private void EnsureCampaignModal()
        {
            if (campaignModal != null) return;
            campaignModal = CreateModalShell("CampaignStoryModal", "CHỌN PHÓ BẢN (CHIẾN DỊCH 3 CHƯƠNG)", out RectTransform body, () => campaignModal.SetActive(false));

            GameObject listGo = new GameObject("StageList", typeof(RectTransform));
            listGo.transform.SetParent(body, false);
            RectTransform lrt = listGo.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.02f, 0.03f); lrt.anchorMax = new Vector2(0.98f, 0.96f);
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            VerticalLayoutGroup vlg = listGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = true;
            campaignListRoot = lrt;
        }

        private void RefreshCampaignList()
        {
            for (int i = 0; i < spawnedCampaignRows.Count; i++) Destroy(spawnedCampaignRows[i]);
            spawnedCampaignRows.Clear();

            PlayerSaveDataDto save = JsonSaveService.Load();
            List<StageDefinitionDto> stages = StoryCatalog.GetAllStages();

            for (int i = 0; i < stages.Count; i++)
            {
                StageDefinitionDto st = stages[i];
                bool unlocked = StoryCatalog.IsStageUnlocked(st, save);
                bool cleared = save.ClearedStageIds.Contains(st.StageId);

                GameObject row = new GameObject($"Row_{st.StageId}", typeof(RectTransform), typeof(Image));
                row.transform.SetParent(campaignListRoot, false);
                Image rowImg = row.GetComponent<Image>();
                AureliaGraphicsUpgrader.ApplyBeveledFrame(rowImg, DarkFantasyFrameStyle.ObsidianPanel, true);
                rowImg.color = cleared
                    ? new Color(0.55f, 0.95f, 0.72f, 0.95f)
                    : (unlocked ? Color.white : new Color(0.55f, 0.58f, 0.65f, 0.75f));

                string tag = cleared ? "[ĐÃ QUA]" : (unlocked ? "[MỞ]" : "[KHÓA]");
                Text label = CreateText("Txt", row.transform, 15, unlocked ? Color.white : new Color(0.55f, 0.6f, 0.68f), new Vector2(0.02f, 0.04f), new Vector2(0.76f, 0.96f));
                label.text = $"{tag} {st.StageTitle}  (+{st.RewardGold}V, +{st.RewardDiamonds}KC)\n{st.EnvironmentDescription}";

                Button goBtn = CreateBtn("PlayStage", row.transform, unlocked ? "VÀO PHÓ BẢN" : "CHƯA MỞ", unlocked ? new Color(0.20f, 0.52f, 0.85f) : new Color(0.25f, 0.25f, 0.28f),
                    new Vector2(0.78f, 0.12f), new Vector2(0.98f, 0.88f), unlocked ? DarkFantasyFrameStyle.ArcaneBlueButton : DarkFantasyFrameStyle.ObsidianPanel);
                goBtn.interactable = unlocked;
                StageDefinitionDto captured = st;
                goBtn.onClick.AddListener(() => LaunchCampaignStage(captured));

                spawnedCampaignRows.Add(row);
            }
        }

        private void LaunchCampaignStage(StageDefinitionDto stage)
        {
            BattleSessionData.ResetToDefault();
            EnemyStats goblin = AssetLookupBridge.GetEnemy("ENEMY_GOBLIN");
            EnemyStats king = AssetLookupBridge.GetEnemy("BOSS_GOBLIN_KING");
            BattleSessionData.ConfigureCampaignStage(stage, goblin, king);
            SceneManager.LoadScene(ownerMenu != null ? ownerMenu.PrepSceneName : "PrepScene");
        }

        private void EnsurePuzzleModal()
        {
            if (puzzleModal != null) return;
            puzzleModal = CreateModalShell("PuzzleModeModal", "CỜ THẾ CHIẾN THUẬT 1 LƯỢT (ZERO-RNG PUZZLES)", out RectTransform body, () => puzzleModal.SetActive(false));

            puzzleStatusText = CreateText("PuzzleInfo", body, 18, new Color(1f, 0.88f, 0.45f), new Vector2(0.02f, 0.86f), new Vector2(0.60f, 0.98f));

            Button btnFetch = CreateBtn("FetchCommunity", body, "TẢI CỜ THẾ ONLINE", new Color(0.18f, 0.50f, 0.78f), new Vector2(0.62f, 0.86f), new Vector2(0.80f, 0.98f));
            btnFetch.onClick.AddListener(FetchCommunityPuzzles);

            Button btnPublish = CreateBtn("PublishPuzzle", body, "ĐĂNG CỜ THẾ", new Color(0.22f, 0.56f, 0.36f), new Vector2(0.82f, 0.86f), new Vector2(0.98f, 0.98f));
            btnPublish.onClick.AddListener(PublishSampleCommunityPuzzle);

            GameObject listGo = new GameObject("PuzzleList", typeof(RectTransform));
            listGo.transform.SetParent(body, false);
            RectTransform lrt = listGo.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.02f, 0.04f); lrt.anchorMax = new Vector2(0.98f, 0.83f);
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            VerticalLayoutGroup vlg = listGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = true;
            puzzleListRoot = lrt;
        }

        private void RefreshLocalPuzzleList(List<PuzzleDefinitionDto> extraOnlinePuzzles = null)
        {
            for (int i = 0; i < spawnedPuzzleRows.Count; i++) Destroy(spawnedPuzzleRows[i]);
            spawnedPuzzleRows.Clear();

            PlayerSaveDataDto save = JsonSaveService.Load();
            if (puzzleStatusText != null)
            {
                puzzleStatusText.text = $"Đã giải: {save.SolvedPuzzleIds.Count} màn | Vé Gợi Ý hiện có: {save.HintTokens}";
            }

            List<PuzzleDefinitionDto> combined = new List<PuzzleDefinitionDto>(StoryCatalog.GetAllPuzzles());
            if (extraOnlinePuzzles != null) combined.AddRange(extraOnlinePuzzles);

            for (int i = 0; i < combined.Count && i < 8; i++)
            {
                PuzzleDefinitionDto pz = combined[i];
                bool solved = save.SolvedPuzzleIds.Contains(pz.PuzzleId);
                GameObject row = new GameObject($"Puzzle_{pz.PuzzleId}", typeof(RectTransform), typeof(Image));
                row.transform.SetParent(puzzleListRoot, false);
                row.GetComponent<Image>().color = solved ? new Color(0.11f, 0.25f, 0.19f, 0.95f) : new Color(0.13f, 0.17f, 0.26f, 0.95f);

                Text lbl = CreateText("Txt", row.transform, 17, Color.white, new Vector2(0.02f, 0.05f), new Vector2(0.76f, 0.95f));
                lbl.text = $"{(solved ? "[OK ĐÃ GIẢI] " : "")}{pz.Title} ({pz.AuthorName}) — {pz.ObjectiveHint}";

                Button playBtn = CreateBtn("Solve", row.transform, "GIẢI NGAY", new Color(0.80f, 0.52f, 0.16f), new Vector2(0.78f, 0.12f), new Vector2(0.98f, 0.88f));
                PuzzleDefinitionDto captured = pz;
                playBtn.onClick.AddListener(() => LaunchPuzzle(captured));
                spawnedPuzzleRows.Add(row);
            }
        }

        private void LaunchPuzzle(PuzzleDefinitionDto puzzle)
        {
            BattleSessionData.ResetToDefault();
            BattleSessionData.CurrentGameMode = GameModeKind.Puzzle;
            BattleSessionData.CurrentPuzzleId = puzzle.PuzzleId;
            BattleSessionData.ActivePuzzle = puzzle;
            SceneManager.LoadScene("CombatScene");
        }

        private void FetchCommunityPuzzles()
        {
            BattleSessionData.ServerBaseUrl = serverUrlInput != null && !string.IsNullOrEmpty(serverUrlInput.text)
                ? serverUrlInput.text.Trim()
                : BattleSessionData.ServerBaseUrl;

            AureliaApiClient.Instance.GetSharedPuzzles((ok, res, err) =>
            {
                if (!ok || res == null)
                {
                    if (puzzleStatusText != null) puzzleStatusText.text = err;
                    return;
                }
                RefreshLocalPuzzleList(res.Puzzles);
                if (puzzleStatusText != null) puzzleStatusText.text = $"Đã tải {res.Puzzles.Count} Cờ Thế cộng đồng từ Server!";
            });
        }

        private void PublishSampleCommunityPuzzle()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            PuzzleDefinitionDto custom = new PuzzleDefinitionDto
            {
                PuzzleId = "UGC_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                Title = $"Thử Thách của {save.Username}",
                ObjectiveHint = "Đột kích sân địch với Assassin + Paladin dọn 2 mục tiêu trong 1 lượt!",
                MaxTurns = 1,
                OverrideStartingAP = 3,
                AuthorName = save.Username,
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("U_ASS", "Assassin", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateHeroSlot("U_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateCustomEnemySlot("U_E1", "ENEMY_GOBLIN_GUARD", "Hộ Vệ Độc Cô", 1, 1, 112, 55, false),
                    StoryCatalog.CreateCustomEnemySlot("U_E2", "ENEMY_GOBLIN", "Lính Gác", 0, 0, 15, 10, false)
                }
            };
            AureliaApiClient.Instance.PublishPuzzle(custom, (ok, msg) =>
            {
                if (puzzleStatusText != null) puzzleStatusText.text = msg;
                if (ok) FetchCommunityPuzzles();
            });
        }

        private void EnsureOnlineModal()
        {
            if (onlineModal != null) return;
            onlineModal = CreateModalShell("OnlineHubModal", "ĐẤU TRƯỜNG ONLINE (CLOUD SAVE • LEADERBOARD • ASYNC ARENA • LIVE PvP)", out RectTransform body, () => onlineModal.SetActive(false));

            PlayerSaveDataDto save = JsonSaveService.Load();
            serverUrlInput = CreateInput("ServerUrl", body, BattleSessionData.ServerBaseUrl, "http://127.0.0.1:5080", new Vector2(0.02f, 0.87f), new Vector2(0.36f, 0.96f));
            usernameInput = CreateInput("Username", body, save.Username, "Tên tài khoản", new Vector2(0.38f, 0.87f), new Vector2(0.62f, 0.96f));
            passwordInput = CreateInput("Password", body, "123456", "Mật khẩu", new Vector2(0.64f, 0.87f), new Vector2(0.80f, 0.96f));

            Button btnLogin = CreateBtn("BtnLogin", body, "ĐĂNG NHẬP", new Color(0.18f, 0.50f, 0.85f), new Vector2(0.82f, 0.87f), new Vector2(0.98f, 0.96f));
            btnLogin.onClick.AddListener(OnLoginClicked);

            // Row 2: Cloud Save & Leaderboards & Async Arena
            Button btnUpSave = CreateBtn("UpSave", body, "LƯU CLOUD", new Color(0.16f, 0.45f, 0.65f), new Vector2(0.02f, 0.74f), new Vector2(0.19f, 0.83f));
            btnUpSave.onClick.AddListener(() => { SyncUrl(); AureliaApiClient.Instance.UploadCloudSave((ok, m) => SetOnlineLog(m)); });

            Button btnDownSave = CreateBtn("DownSave", body, "TẢI CLOUD", new Color(0.16f, 0.45f, 0.65f), new Vector2(0.21f, 0.74f), new Vector2(0.38f, 0.83f));
            btnDownSave.onClick.AddListener(() => { SyncUrl(); AureliaApiClient.Instance.DownloadCloudSave((ok, m) => { ownerMenu?.UpdateCurrencyUI(); SetOnlineLog(m); }); });

            Button btnRank = CreateBtn("Leaderboard", body, "BXH BOSS / PvP", new Color(0.68f, 0.46f, 0.14f), new Vector2(0.40f, 0.74f), new Vector2(0.59f, 0.83f));
            btnRank.onClick.AddListener(OnFetchLeaderboardClicked);

            Button btnUpArena = CreateBtn("UpArena", body, "ĐĂNG ĐỘI HÌNH", new Color(0.38f, 0.34f, 0.68f), new Vector2(0.61f, 0.74f), new Vector2(0.79f, 0.83f));
            btnUpArena.onClick.AddListener(OnUploadArenaDefenseClicked);

            Button btnFightAsync = CreateBtn("FightAsync", body, "ĐẤU ASYNC ARENA", new Color(0.66f, 0.24f, 0.32f), new Vector2(0.81f, 0.74f), new Vector2(0.98f, 0.83f));
            btnFightAsync.onClick.AddListener(OnFightAsyncArenaClicked);

            // Row 3: Live PvP via SignalR
            roomCodeInput = CreateInput("RoomCode", body, string.Empty, "Nhập Mã Phòng PvP...", new Vector2(0.02f, 0.61f), new Vector2(0.28f, 0.70f));

            Button btnCreateRoom = CreateBtn("CreateRoom", body, "TẠO PHÒNG PvP", new Color(0.16f, 0.56f, 0.36f), new Vector2(0.30f, 0.61f), new Vector2(0.52f, 0.70f));
            btnCreateRoom.onClick.AddListener(OnCreatePvpRoomClicked);

            Button btnJoinRoom = CreateBtn("JoinRoom", body, "VÀO PHÒNG", new Color(0.18f, 0.50f, 0.82f), new Vector2(0.54f, 0.61f), new Vector2(0.74f, 0.70f));
            btnJoinRoom.onClick.AddListener(OnJoinPvpRoomClicked);

            Button btnQuickMatch = CreateBtn("QuickMatch", body, "TÌM TRẬN NHANH", new Color(0.76f, 0.44f, 0.14f), new Vector2(0.76f, 0.61f), new Vector2(0.98f, 0.70f));
            btnQuickMatch.onClick.AddListener(OnQuickMatchClicked);

            onlineStatusText = CreateText("OnlineStatus", body, 18, new Color(1f, 0.88f, 0.38f), new Vector2(0.02f, 0.51f), new Vector2(0.98f, 0.59f));
            onlineStatusText.text = $"ID: {save.PlayerId} | Tên: {save.Username} | Danh hiệu: {save.ActiveTitle}";

            GameObject outBox = new GameObject("OutputBox", typeof(RectTransform), typeof(Image));
            outBox.transform.SetParent(body, false);
            RectTransform ort = outBox.GetComponent<RectTransform>();
            ort.anchorMin = new Vector2(0.02f, 0.03f); ort.anchorMax = new Vector2(0.98f, 0.49f);
            ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;
            outBox.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 0.96f);

            onlineOutputText = CreateText("OutputTxt", outBox.transform, 17, Color.white, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f));
            onlineOutputText.alignment = TextAnchor.UpperLeft;
            onlineOutputText.text = "Hướng dẫn Online:\n1. Chạy `dotnet run` trong thư mục AureliaServer.\n2. Bấm ĐĂNG NHẬP để đồng bộ tài khoản & Cloud Save.\n3. Thử Đấu Async Arena hoặc mở 2 cửa sổ game bấm TÌM TRẬN NHANH / TẠO PHÒNG PvP để đấu Live 2 người!";
        }

        private void SyncUrl()
        {
            if (serverUrlInput != null && !string.IsNullOrWhiteSpace(serverUrlInput.text))
            {
                BattleSessionData.ServerBaseUrl = serverUrlInput.text.Trim().TrimEnd('/');
            }
        }

        private void OnLoginClicked()
        {
            SyncUrl();
            string u = usernameInput != null ? usernameInput.text.Trim() : "Player";
            string p = passwordInput != null ? passwordInput.text : "123456";
            SetOnlineLog("Đang đăng nhập...");
            AureliaApiClient.Instance.LoginOrRegister(u, p, (ok, msg, res) =>
            {
                ownerMenu?.UpdateCurrencyUI();
                PlayerSaveDataDto save = JsonSaveService.Load();
                if (onlineStatusText != null) onlineStatusText.text = $"ID: {save.PlayerId} | Tên: {save.Username} | Danh hiệu: {save.ActiveTitle}";
                SetOnlineLog(ok ? $"Đăng nhập thành công ({save.Username})!" : msg);
            });
        }

        private void OnFetchLeaderboardClicked()
        {
            SyncUrl();
            AureliaApiClient.Instance.GetLeaderboard("LOW_TURNS", (ok, list, err) =>
            {
                if (!ok || list == null) { SetOnlineLog(err); return; }
                List<string> lines = new List<string> { "=== BẢNG XẾP HẠNG CHIẾN THUẬT ===" };
                for (int i = 0; i < list.Entries.Count && i < 10; i++)
                {
                    LeaderboardEntryDto e = list.Entries[i];
                    lines.Add($"#{e.Rank} {e.Username} — Điểm: {e.Score} ({e.Detail})");
                }
                if (list.Entries.Count == 0) lines.Add("Chưa có kỷ lục nào trên máy chủ.");
                SetOnlineLog(string.Join("\n", lines));
            });
        }

        private List<UnitSetupSlotDto> BuildDefaultOnlineSquad(TeamSide ownerSide)
        {
            return new List<UnitSetupSlotDto>
            {
                StoryCatalog.CreateHeroSlot($"{ownerSide}_PAL", "Paladin", ownerSide, ownerSide, 0, 1),
                StoryCatalog.CreateHeroSlot($"{ownerSide}_ASS", "Assassin", ownerSide, ownerSide, 0, 0),
                StoryCatalog.CreateHeroSlot($"{ownerSide}_SNI", "Sniper", ownerSide, ownerSide, 1, 1),
                StoryCatalog.CreateHeroSlot($"{ownerSide}_MAG", "Mage", ownerSide, ownerSide, 1, 2)
            };
        }

        private void OnUploadArenaDefenseClicked()
        {
            SyncUrl();
            PlayerSaveDataDto save = JsonSaveService.Load();
            ArenaDefenseDto def = new ArenaDefenseDto
            {
                PlayerId = save.PlayerId,
                Username = save.Username,
                Rating = 1000 + save.PvpWins * 25,
                Units = BuildDefaultOnlineSquad(TeamSide.Enemy),
                TacticalCardIds = new List<string>(save.UnlockedTacticalCardIds)
            };
            AureliaApiClient.Instance.UploadArenaDefense(def, (ok, msg) => SetOnlineLog(msg));
        }

        private void OnFightAsyncArenaClicked()
        {
            SyncUrl();
            AureliaApiClient.Instance.GetArenaOpponents((ok, list, err) =>
            {
                if (!ok || list == null || list.Opponents == null || list.Opponents.Count == 0)
                {
                    SetOnlineLog(ok ? "Chưa có đối thủ Async Arena trên server. Hãy bấm ĐĂNG ĐỘI HÌNH trước!" : err);
                    return;
                }
                ArenaDefenseDto opp = list.Opponents[0];
                BattleSessionData.ResetToDefault();
                BattleSessionData.CurrentGameMode = GameModeKind.AsyncArena;
                BattleSessionData.ActiveArenaOpponent = opp;
                SceneManager.LoadScene("CombatScene");
            });
        }

        private void OnCreatePvpRoomClicked()
        {
            SyncUrl();
            PlayerSaveDataDto save = JsonSaveService.Load();
            SetOnlineLog("Đang kết nối SignalR và tạo phòng PvP...");
            SignalRPvpClient.Instance.ConnectAndRun(BattleSessionData.ServerBaseUrl, () =>
            {
                SignalRPvpClient.Instance.CreateRoom(save.PlayerId, save.Username, BuildDefaultOnlineSquad(TeamSide.Player), save.UnlockedTacticalCardIds);
            }, SetOnlineLog);
        }

        private void OnJoinPvpRoomClicked()
        {
            SyncUrl();
            string code = roomCodeInput != null ? roomCodeInput.text.Trim().ToUpperInvariant() : string.Empty;
            if (string.IsNullOrEmpty(code)) { SetOnlineLog("Hãy nhập Mã Phòng PvP!"); return; }
            PlayerSaveDataDto save = JsonSaveService.Load();
            SignalRPvpClient.Instance.ConnectAndRun(BattleSessionData.ServerBaseUrl, () =>
            {
                SignalRPvpClient.Instance.JoinRoom(code, save.PlayerId, save.Username, BuildDefaultOnlineSquad(TeamSide.Enemy), save.UnlockedTacticalCardIds);
            }, SetOnlineLog);
        }

        private void OnQuickMatchClicked()
        {
            SyncUrl();
            PlayerSaveDataDto save = JsonSaveService.Load();
            SetOnlineLog("Đang tìm đối thủ PvP trên SignalR...");
            SignalRPvpClient.Instance.ConnectAndRun(BattleSessionData.ServerBaseUrl, () =>
            {
                SignalRPvpClient.Instance.QuickMatch(save.PlayerId, save.Username, BuildDefaultOnlineSquad(TeamSide.Player), save.UnlockedTacticalCardIds);
            }, SetOnlineLog);
        }

        private void HandleRoomUpdated(PvpRoomStateDto room)
        {
            if (room == null) return;
            SetOnlineLog($"Phòng [{room.RoomCode}] | Người chơi 1: {room.Player1Name} | Người chơi 2: {(string.IsNullOrEmpty(room.Player2Name) ? "Đang chờ..." : room.Player2Name)}");
            if (roomCodeInput != null && string.IsNullOrEmpty(roomCodeInput.text)) roomCodeInput.text = room.RoomCode;
        }

        private void HandleMatchStarted(PvpRoomStateDto room)
        {
            if (room == null) return;
            PlayerSaveDataDto save = JsonSaveService.Load();
            BattleSessionData.CurrentGameMode = GameModeKind.LivePvP;
            BattleSessionData.ActivePvpRoom = room;
            BattleSessionData.LocalPvpSide = room.Player1Id == save.PlayerId ? TeamSide.Player : TeamSide.Enemy;
            SceneManager.LoadScene("CombatScene");
        }

        private void HandleServerError(string err) => SetOnlineLog("Lỗi Server: " + err);
        private void HandleConnectionStatus(string status) => SetOnlineLog(status);

        private void SetOnlineLog(string msg)
        {
            if (onlineOutputText != null) onlineOutputText.text = msg;
        }

        private GameObject CreateModalShell(string name, string title, out RectTransform bodyRoot, Action onClose)
        {
            Transform parent = ResolveSafeContainer();
            GameObject shell = new GameObject(name, typeof(RectTransform), typeof(Image));
            shell.transform.SetParent(parent, false);
            RectTransform srt = shell.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            Image dim = shell.GetComponent<Image>();
            dim.color = new Color(0.02f, 0.03f, 0.06f, 0.88f);
            dim.raycastTarget = true;

            GameObject win = new GameObject("Window", typeof(RectTransform), typeof(Image));
            win.transform.SetParent(shell.transform, false);
            RectTransform wrt = win.GetComponent<RectTransform>();
            wrt.anchorMin = new Vector2(0.07f, 0.08f); wrt.anchorMax = new Vector2(0.93f, 0.92f);
            wrt.offsetMin = Vector2.zero; wrt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(win.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);

            Text titleTxt = CreateText("Title", win.transform, 24, new Color(1f, 0.84f, 0.28f), new Vector2(0.03f, 0.89f), new Vector2(0.84f, 0.98f));
            titleTxt.text = title;

            Button closeBtn = CreateBtn("Close", win.transform, "ĐÓNG X", new Color(0.65f, 0.22f, 0.24f), new Vector2(0.86f, 0.89f), new Vector2(0.98f, 0.97f), DarkFantasyFrameStyle.CrimsonButton);
            closeBtn.onClick.AddListener(() =>
            {
                onClose?.Invoke();
                ownerMenu?.RefreshModeBarVisibility();
            });

            GameObject body = new GameObject("Body", typeof(RectTransform));
            body.transform.SetParent(win.transform, false);
            bodyRoot = body.GetComponent<RectTransform>();
            bodyRoot.anchorMin = new Vector2(0.02f, 0.02f); bodyRoot.anchorMax = new Vector2(0.98f, 0.87f);
            bodyRoot.offsetMin = Vector2.zero; bodyRoot.offsetMax = Vector2.zero;
            return shell;
        }

        private Text CreateText(string name, Transform parent, int size, Color color, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Text t = go.GetComponent<Text>();
            t.font = uiFont; t.fontSize = size; t.color = color; t.alignment = TextAnchor.MiddleLeft;
            return t;
        }

        private Button CreateBtn(string name, Transform parent, string label, Color bg, Vector2 aMin = default, Vector2 aMax = default, DarkFantasyFrameStyle frameStyle = DarkFantasyFrameStyle.ArcaneBlueButton)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            if (aMin != default || aMax != default)
            {
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            }
            Image img = go.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(img, frameStyle);
            if (frameStyle == DarkFantasyFrameStyle.ObsidianPanel) img.color = bg;
            Text t = CreateText("Lbl", go.transform, 17, Color.white, Vector2.zero, Vector2.one);
            t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold;
            t.text = label;
            return go.GetComponent<Button>();
        }

        private Button CreateBtn(string name, Transform parent, string label, Color bg, DarkFantasyFrameStyle frameStyle)
        {
            return CreateBtn(name, parent, label, bg, default, default, frameStyle);
        }

        private InputField CreateInput(string name, Transform parent, string initialText, string placeholder, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.13f, 1f);

            Text textComp = CreateText("Text", go.transform, 17, Color.white, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
            textComp.supportRichText = false;
            Text phComp = CreateText("Placeholder", go.transform, 16, new Color(0.55f, 0.62f, 0.72f), new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
            phComp.text = placeholder;

            InputField input = go.GetComponent<InputField>();
            input.textComponent = textComp;
            input.placeholder = phComp;
            input.text = initialText;
            return input;
        }
    }
}
