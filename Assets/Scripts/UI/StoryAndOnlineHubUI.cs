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
    /// 2. Chế độ Leo Tháp 5 Tầng & 12 Di Vật Phá Luật
    /// 3. Chế độ Cờ Thế 1 Lượt (Zero-RNG Puzzles)
    /// 4. Đấu Trường PvP 1v1 thời gian thực qua Photon PUN 2 Cloud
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
        private InputField playerNameInput;
        private InputField roomCodeInput;
        private Text photonStatusText;
        private Text personalRecordText;
        private Text squadPreviewText;
        private Text waitingRoomHintText;
        private Text onlineOutputText;
        private Button createRoomButton;
        private Button joinRoomButton;
        private Button quickMatchButton;
        private Button leaveRoomButton;

        private readonly List<GameObject> spawnedCampaignRows = new List<GameObject>();
        private readonly List<GameObject> spawnedPuzzleRows = new List<GameObject>();
        private bool eventsBound;

        public void Initialize(TacticalMainMenuUI menu)
        {
            ownerMenu = menu;
            uiFont = ResolveHubFont(menu);

            PhotonPvpClient.EnsureExists();
            BindPhotonEvents();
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

        private void OnDestroy()
        {
            if (eventsBound && PhotonPvpClient.Instance != null)
            {
                PhotonPvpClient.Instance.OnConnectionStatusChanged -= HandlePhotonStatusChanged;
                PhotonPvpClient.Instance.OnError -= HandlePhotonError;
                PhotonPvpClient.Instance.OnWaitingRoomChanged -= HandleWaitingRoomChanged;
                PhotonPvpClient.Instance.OnMatchReadyToStart -= HandleMatchReadyToStart;
            }
            eventsBound = false;
        }

        private void BindPhotonEvents()
        {
            if (eventsBound || PhotonPvpClient.Instance == null) return;
            eventsBound = true;
            PhotonPvpClient.Instance.OnConnectionStatusChanged += HandlePhotonStatusChanged;
            PhotonPvpClient.Instance.OnError += HandlePhotonError;
            PhotonPvpClient.Instance.OnWaitingRoomChanged += HandleWaitingRoomChanged;
            PhotonPvpClient.Instance.OnMatchReadyToStart += HandleMatchReadyToStart;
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

            Button btnOnline = CreateBtn("BtnOnline", bar.transform, "ĐẤU PvP", new Color(0.18f, 0.56f, 0.38f, 0.96f), DarkFantasyFrameStyle.EmeraldButton);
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
            RefreshPvpLobbyModal();
            onlineModal.SetActive(true);
            onlineModal.transform.SetAsLastSibling();
            ownerMenu?.RefreshModeBarVisibility();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);

            PhotonPvpClient client = PhotonPvpClient.EnsureExists();
            BindPhotonEvents();
            if (!client.IsConnectedToCloud && !client.IsInRoom)
            {
                PlayerSaveDataDto save = JsonSaveService.Load();
                client.ConnectToPhoton(save != null ? save.Username : "Chiến Binh");
            }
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

            puzzleStatusText = CreateText("PuzzleInfo", body, 18, new Color(1f, 0.88f, 0.45f), new Vector2(0.02f, 0.87f), new Vector2(0.98f, 0.98f));

            GameObject listGo = new GameObject("PuzzleList", typeof(RectTransform));
            listGo.transform.SetParent(body, false);
            RectTransform lrt = listGo.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.02f, 0.04f); lrt.anchorMax = new Vector2(0.98f, 0.85f);
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            VerticalLayoutGroup vlg = listGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = true;
            puzzleListRoot = lrt;
        }

        private void RefreshLocalPuzzleList()
        {
            for (int i = 0; i < spawnedPuzzleRows.Count; i++) Destroy(spawnedPuzzleRows[i]);
            spawnedPuzzleRows.Clear();

            PlayerSaveDataDto save = JsonSaveService.Load();
            List<PuzzleDefinitionDto> puzzles = StoryCatalog.GetAllPuzzles();
            if (puzzleStatusText != null)
            {
                puzzleStatusText.text = $"Đã giải: {save.SolvedPuzzleIds.Count}/{puzzles.Count} màn Cờ Thế | Vé Gợi Ý hiện có: {save.HintTokens}";
            }

            for (int i = 0; i < puzzles.Count; i++)
            {
                PuzzleDefinitionDto pz = puzzles[i];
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

        private void EnsureOnlineModal()
        {
            if (onlineModal != null) return;
            onlineModal = CreateModalShell("OnlineHubModal", "ĐẤU TRƯỜNG PVP (PHOTON CLOUD)", out RectTransform body, () => onlineModal.SetActive(false));

            PlayerSaveDataDto save = JsonSaveService.Load();

            // Hàng 1: Tên người chơi + Trạng thái kết nối Photon Cloud
            Text nameLbl = CreateText("PlayerNameLabel", body, 16, new Color(0.80f, 0.90f, 1.0f), new Vector2(0.02f, 0.86f), new Vector2(0.18f, 0.96f));
            nameLbl.fontStyle = FontStyle.Bold;
            nameLbl.text = "Tên người chơi:";

            playerNameInput = CreateInput("PlayerNameInput", body, save.Username, "Nhập tên hiển thị...", new Vector2(0.19f, 0.86f), new Vector2(0.49f, 0.96f));
            playerNameInput.onEndEdit.AddListener(OnPlayerNameEdited);

            GameObject statusBox = new GameObject("PhotonStatusBox", typeof(RectTransform), typeof(Image));
            statusBox.transform.SetParent(body, false);
            RectTransform srt = statusBox.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.51f, 0.86f);
            srt.anchorMax = new Vector2(0.98f, 0.96f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            statusBox.GetComponent<Image>().color = new Color(0.08f, 0.14f, 0.22f, 0.95f);

            photonStatusText = CreateText("PhotonStatusText", statusBox.transform, 15, new Color(0.42f, 0.95f, 0.65f), new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f));
            photonStatusText.fontStyle = FontStyle.Bold;
            photonStatusText.resizeTextForBestFit = true;
            photonStatusText.resizeTextMinSize = 11;
            photonStatusText.resizeTextMaxSize = 15;
            photonStatusText.text = "Trạng thái: Chưa kết nối";

            // Hàng 2: Khung Thành Tích Cá Nhân + Đội hình 4 tướng PvP
            GameObject recordBox = new GameObject("PersonalRecordBox", typeof(RectTransform), typeof(Image));
            recordBox.transform.SetParent(body, false);
            RectTransform rrt = recordBox.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.02f, 0.66f);
            rrt.anchorMax = new Vector2(0.98f, 0.83f);
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(recordBox.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel, true);
            recordBox.GetComponent<Image>().color = new Color(0.09f, 0.13f, 0.21f, 0.96f);

            personalRecordText = CreateText("PersonalRecordText", recordBox.transform, 17, new Color(1.0f, 0.88f, 0.36f), new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.94f));
            personalRecordText.fontStyle = FontStyle.Bold;
            personalRecordText.resizeTextForBestFit = true;
            personalRecordText.resizeTextMinSize = 12;
            personalRecordText.resizeTextMaxSize = 17;

            squadPreviewText = CreateText("SquadPreviewText", recordBox.transform, 15, new Color(0.82f, 0.92f, 1.0f), new Vector2(0.02f, 0.06f), new Vector2(0.98f, 0.48f));
            squadPreviewText.resizeTextForBestFit = true;
            squadPreviewText.resizeTextMinSize = 11;
            squadPreviewText.resizeTextMaxSize = 15;

            // Hàng 3: 3 hành động chính (TẠO PHÒNG PVP | Mã phòng + VÀO PHÒNG | TÌM TRẬN NHANH)
            createRoomButton = CreateBtn("BtnCreateRoom", body, "TẠO PHÒNG PVP", new Color(0.16f, 0.56f, 0.36f),
                new Vector2(0.02f, 0.50f), new Vector2(0.26f, 0.62f), DarkFantasyFrameStyle.EmeraldButton);
            createRoomButton.onClick.AddListener(OnCreatePvpRoomClicked);

            roomCodeInput = CreateInput("RoomCodeInput", body, string.Empty, "Mã phòng 6 ký tự...", new Vector2(0.28f, 0.50f), new Vector2(0.50f, 0.62f));

            joinRoomButton = CreateBtn("BtnJoinRoom", body, "VÀO PHÒNG", new Color(0.18f, 0.50f, 0.82f),
                new Vector2(0.52f, 0.50f), new Vector2(0.72f, 0.62f), DarkFantasyFrameStyle.ArcaneBlueButton);
            joinRoomButton.onClick.AddListener(OnJoinPvpRoomClicked);

            quickMatchButton = CreateBtn("BtnQuickMatch", body, "TÌM TRẬN NHANH", new Color(0.76f, 0.44f, 0.14f),
                new Vector2(0.74f, 0.50f), new Vector2(0.98f, 0.62f), DarkFantasyFrameStyle.GoldActionButton);
            quickMatchButton.onClick.AddListener(OnQuickMatchClicked);

            // Hàng 4: Thanh trạng thái chờ phòng & nút RỜI PHÒNG / HỦY CHỜ
            waitingRoomHintText = CreateText("WaitingRoomHint", body, 16, new Color(1.0f, 0.92f, 0.55f), new Vector2(0.02f, 0.37f), new Vector2(0.68f, 0.47f));
            waitingRoomHintText.resizeTextForBestFit = true;
            waitingRoomHintText.resizeTextMinSize = 11;
            waitingRoomHintText.resizeTextMaxSize = 16;
            waitingRoomHintText.text = "Sẵn sàng ghép trận 1v1 trực tiếp trên máy chủ Photon Cloud (Asia).";

            leaveRoomButton = CreateBtn("BtnLeaveRoom", body, "RỜI PHÒNG / HỦY CHỜ", new Color(0.68f, 0.22f, 0.24f),
                new Vector2(0.70f, 0.37f), new Vector2(0.98f, 0.47f), DarkFantasyFrameStyle.CrimsonButton);
            leaveRoomButton.onClick.AddListener(OnLeaveRoomClicked);
            leaveRoomButton.gameObject.SetActive(false);

            // Hàng 5: Hộp nhật ký & hướng dẫn PvP Photon
            GameObject outBox = new GameObject("OutputBox", typeof(RectTransform), typeof(Image));
            outBox.transform.SetParent(body, false);
            RectTransform ort = outBox.GetComponent<RectTransform>();
            ort.anchorMin = new Vector2(0.02f, 0.03f);
            ort.anchorMax = new Vector2(0.98f, 0.34f);
            ort.offsetMin = Vector2.zero;
            ort.offsetMax = Vector2.zero;
            outBox.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 0.96f);

            onlineOutputText = CreateText("OutputTxt", outBox.transform, 15, Color.white, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));
            onlineOutputText.alignment = TextAnchor.UpperLeft;
            onlineOutputText.resizeTextForBestFit = true;
            onlineOutputText.resizeTextMinSize = 11;
            onlineOutputText.resizeTextMaxSize = 15;
            onlineOutputText.text =
                "ĐẤU TRƯỜNG PVP 1V1 QUA PHOTON CLOUD (KHÔNG CẦN CÀI SERVER):\n" +
                "1. Nhập Tên người chơi của bạn (tự lưu vào hồ sơ).\n" +
                "2. Bấm TẠO PHÒNG PVP để nhận mã 6 ký tự gửi bạn bè, nhập mã bấm VÀO PHÒNG, hoặc bấm TÌM TRẬN NHANH.\n" +
                "3. Hai máy tự đồng bộ đội hình 4 tướng và vào thẳng CombatScene với đầy đủ Đột kích sân địch, Va chạm, Địa hình & Thẻ biến hình!";
        }

        private void RefreshPvpLobbyModal()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            if (playerNameInput != null && save != null && string.IsNullOrWhiteSpace(playerNameInput.text))
            {
                playerNameInput.text = save.Username;
            }

            if (personalRecordText != null && save != null)
            {
                string bossStr = save.BestBossLowTurns > 0 ? $"{save.BestBossLowTurns} lượt" : "Chưa có";
                personalRecordText.text = $"THÀNH TÍCH CÁ NHÂN  |  PvP: {save.PvpWins} thắng / {save.PvpMatches} trận  |  Leo Tháp: Tầng {save.BestTowerFloorCleared}/5  |  Kỷ lục Boss: {bossStr}";
            }

            List<string> squadIds = ResolveLocalPvpSquadHeroIds();
            if (squadPreviewText != null)
            {
                List<string> names = new List<string>(squadIds.Count);
                for (int i = 0; i < squadIds.Count; i++)
                {
                    HeroDefinition def = GameCatalog.GetHero(squadIds[i]);
                    names.Add(def != null ? def.HeroName : squadIds[i]);
                }
                squadPreviewText.text = $"Đội hình 4 tướng xuất trận PvP: {string.Join("  |  ", names)}";
            }

            PhotonPvpClient client = PhotonPvpClient.Instance;
            string status = client != null ? client.ConnectionStatusText : "Chưa kết nối";
            UpdatePhotonStatusVisual(status);
            UpdateWaitingRoomControls(client != null && client.IsInRoom ? client.CurrentRoomCode : string.Empty);
        }

        private void SavePlayerNameFromInput()
        {
            if (playerNameInput == null) return;
            string trimmed = playerNameInput.text != null ? playerNameInput.text.Trim() : string.Empty;
            if (string.IsNullOrEmpty(trimmed)) return;
            if (trimmed.Length > 24) trimmed = trimmed.Substring(0, 24);

            PlayerSaveDataDto save = JsonSaveService.Load();
            if (save != null && !string.Equals(save.Username, trimmed, StringComparison.Ordinal))
            {
                save.Username = trimmed;
                JsonSaveService.Save(save);
            }
            if (PhotonPvpClient.Instance != null && PhotonPvpClient.Instance.IsConnectedToCloud && !PhotonPvpClient.Instance.IsInRoom)
            {
                PhotonPvpClient.Instance.ConnectToPhoton(trimmed);
            }
        }

        private void OnPlayerNameEdited(string _)
        {
            SavePlayerNameFromInput();
        }

        private List<string> ResolveLocalPvpSquadHeroIds()
        {
            GameCatalog.EnsureInitialized();
            List<string> result = new List<string>(4);

            if (BattleSessionData.HasValidSetup())
            {
                for (int r = 0; r < BattleSessionData.Rows && result.Count < 4; r++)
                {
                    for (int c = 0; c < BattleSessionData.Cols && result.Count < 4; c++)
                    {
                        CharacterStats st = BattleSessionData.PlayerGridStats[r, c];
                        if (st == null) continue;
                        string id = !string.IsNullOrEmpty(st.CharacterID) ? st.CharacterID : st.name;
                        if (GameCatalog.GetHero(id) != null && !result.Contains(id))
                        {
                            result.Add(id);
                        }
                    }
                }
            }

            PlayerSaveDataDto save = JsonSaveService.Load();
            if (result.Count < 4 && save != null && save.UnlockedHeroIds != null)
            {
                for (int i = 0; i < save.UnlockedHeroIds.Count && result.Count < 4; i++)
                {
                    string id = save.UnlockedHeroIds[i];
                    if (!string.IsNullOrWhiteSpace(id) && GameCatalog.GetHero(id) != null && !result.Contains(id))
                    {
                        result.Add(id);
                    }
                }
            }

            string[] fallbacks = { "Paladin", "Assassin", "Sniper", "Mage" };
            for (int i = 0; i < fallbacks.Length && result.Count < 4; i++)
            {
                if (!result.Contains(fallbacks[i]))
                {
                    result.Add(fallbacks[i]);
                }
            }

            return result;
        }

        private void OnCreatePvpRoomClicked()
        {
            SavePlayerNameFromInput();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            List<string> squad = ResolveLocalPvpSquadHeroIds();
            SetOnlineLog("Đang tạo phòng PvP riêng trên Photon Cloud...");
            PhotonPvpClient.EnsureExists().CreatePvpRoom(squad);
        }

        private void OnJoinPvpRoomClicked()
        {
            SavePlayerNameFromInput();
            string code = roomCodeInput != null ? roomCodeInput.text.Trim().ToUpperInvariant() : string.Empty;
            if (string.IsNullOrEmpty(code))
            {
                SetOnlineLog("Hãy nhập Mã Phòng PvP (6 ký tự) từ máy chủ phòng!");
                return;
            }
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            List<string> squad = ResolveLocalPvpSquadHeroIds();
            SetOnlineLog($"Đang vào phòng PvP [{code}] trên Photon Cloud...");
            PhotonPvpClient.EnsureExists().JoinPvpRoomByCode(code, squad);
        }

        private void OnQuickMatchClicked()
        {
            SavePlayerNameFromInput();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            List<string> squad = ResolveLocalPvpSquadHeroIds();
            SetOnlineLog("Đang tìm đối thủ công khai trên Photon Cloud (tự tạo phòng chờ nếu chưa có ai)...");
            PhotonPvpClient.EnsureExists().QuickMatchPvp(squad);
        }

        private void OnLeaveRoomClicked()
        {
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            PhotonPvpClient.Instance?.LeavePvpRoom();
            SetOnlineLog("Đã rời phòng PvP. Bạn có thể tạo phòng mới hoặc Tìm trận nhanh.");
        }

        private void HandlePhotonStatusChanged(string status)
        {
            UpdatePhotonStatusVisual(status);
            if (!string.IsNullOrEmpty(status))
            {
                SetOnlineLog(status);
            }
        }

        private void HandlePhotonError(string error)
        {
            SetOnlineLog("Thông báo Photon: " + error);
            UpdateWaitingRoomControls(PhotonPvpClient.Instance != null && PhotonPvpClient.Instance.IsInRoom
                ? PhotonPvpClient.Instance.CurrentRoomCode
                : string.Empty);
        }

        private void HandleWaitingRoomChanged(string roomCode)
        {
            UpdateWaitingRoomControls(roomCode);
            if (!string.IsNullOrEmpty(roomCode))
            {
                if (roomCodeInput != null) roomCodeInput.text = roomCode;
                SetOnlineLog($"Đã vào phòng PvP! Mã phòng của bạn là: {roomCode}\nHãy chia sẻ mã {roomCode} cho đối thủ để bấm VÀO PHÒNG và bắt đầu trận 1v1 ngay.");
            }
        }

        private void HandleMatchReadyToStart(PvpStartMatchPayload payload)
        {
            if (payload == null) return;
            SetOnlineLog($"Ghép trận thành công (Phòng {payload.RoomCode})! Đang tải đấu trường PvP 1v1...");
        }

        private void UpdatePhotonStatusVisual(string status)
        {
            if (photonStatusText == null) return;
            string safe = string.IsNullOrEmpty(status) ? "Chưa kết nối" : status;
            photonStatusText.text = $"Trạng thái: {safe}";
            if (safe.IndexOf("Đã kết nối", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                photonStatusText.color = new Color(0.38f, 0.95f, 0.60f);
            }
            else if (safe.IndexOf("Mã phòng", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     safe.IndexOf("Đang chờ", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                photonStatusText.color = new Color(1.0f, 0.86f, 0.34f);
            }
            else
            {
                photonStatusText.color = new Color(0.86f, 0.90f, 0.98f);
            }
        }

        private void UpdateWaitingRoomControls(string roomCode)
        {
            bool inRoom = !string.IsNullOrEmpty(roomCode);
            if (leaveRoomButton != null)
            {
                leaveRoomButton.gameObject.SetActive(inRoom);
            }
            if (createRoomButton != null) createRoomButton.interactable = !inRoom;
            if (joinRoomButton != null) joinRoomButton.interactable = !inRoom;
            if (quickMatchButton != null) quickMatchButton.interactable = !inRoom;
            if (waitingRoomHintText != null)
            {
                waitingRoomHintText.text = inRoom
                    ? $"Đang chờ đối thủ - Mã phòng: {roomCode} (bấm RỜI PHÒNG nếu muốn hủy)"
                    : "Sẵn sàng ghép trận 1v1 trực tiếp trên Photon Cloud (Asia).";
            }
        }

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
            Text t = CreateText("Lbl", go.transform, 16, Color.white, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f));
            t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 11;
            t.resizeTextMaxSize = 16;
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

            Text textComp = CreateText("Text", go.transform, 17, Color.white, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
            textComp.supportRichText = false;
            Text phComp = CreateText("Placeholder", go.transform, 15, new Color(0.50f, 0.56f, 0.65f), new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
            phComp.text = placeholder;

            InputField input = go.GetComponent<InputField>();
            input.textComponent = textComp;
            input.placeholder = phComp;
            input.text = initialText ?? string.Empty;
            return input;
        }
    }
}
