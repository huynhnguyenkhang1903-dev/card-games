using System;
using System.Collections.Generic;
using Aurelia.Core;
using Aurelia.UnityClient;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Antigravity.UI
{
    public class TacticalMainMenuUI : MonoBehaviour
    {
        [Serializable]
        public class HeroRosterItemSlot
        {
            public GameObject RootObject;
            public Button SelectButton;
            public Image BackgroundImage;
            public Image SelectionBorder;
            public Image AvatarImage;
            public Text FallbackInitialText;
            public Text NameText;
            public Text StatsMiniText;
        }

        [Serializable]
        public class HeroSkillCardSlot
        {
            public GameObject RootObject;
            public Image TypeAccentBar;
            public Text TypeAndTargetText;
            public Text NameText;
            public Text CostCooldownText;
            public Text DescriptionText;
            [NonSerialized] public GameObject ArtworkThumbFrame;
            [NonSerialized] public Image ArtworkThumbImage;
            [NonSerialized] public bool HasInitializedArtworkLayout;
        }

        [Serializable]
        public class CardFilterTabSlot
        {
            public string FilterKey;
            public Button TabButton;
            public Image BackgroundImage;
            public Text LabelText;
        }

        [Serializable]
        public class CardLibraryItemSlot
        {
            public GameObject RootObject;
            public Image BackgroundImage;
            public Image TypeAccentBar;
            public Text OwnerAndTypeText;
            public Text CostCooldownText;
            public Text CardTitleText;
            public Text TargetRangeText;
            public Text DescriptionText;
            [NonSerialized] public GameObject ArtworkThumbFrame;
            [NonSerialized] public Image ArtworkThumbImage;
            [NonSerialized] public bool HasInitializedArtworkLayout;
        }

        private class CardCatalogEntry
        {
            public string OwnerKey;
            public string OwnerDisplayName;
            public CardData Card;
        }

        private const string PrefMasterVolumeKey = "Antigravity_MasterVolume";
        private const string PrefMutedKey = "Antigravity_Muted";

        public const string FilterAll = "ALL";
        public const string FilterPaladin = "PALADIN";
        public const string FilterSniper = "SNIPER";
        public const string FilterAssassin = "ASSASSIN";
        public const string FilterMage = "MAGE";
        public const string FilterGolem = "GOLEM";
        public const string FilterTactical = "TACTICAL";

        [Header("Real Game Data (No Hardcoding)")]
        public List<CharacterStats> OwnedHeroes = new List<CharacterStats>();
        public List<CardData> TacticalCardsLibrary = new List<CardData>();

        [Header("Hero Showcase")]
        public Image HeroArtworkImage;
        public Text GameTitleText;
        public Text GameSubtitleText;
        public Text StorySummaryText;

        [Header("Main Actions (US-010 + Collection Modals)")]
        public Button PlayNowButton;
        public Button HeroesButton;
        public Text HeroesButtonLabel;
        public Button CardLibraryButton;
        public Text CardLibraryButtonLabel;
        public Button GuideButton;
        public Button AudioSettingsButton;
        public Button QuitGameButton;

        [Header("Guide Popup")]
        public GameObject GuideModal;
        public Text GuideContentText;
        public Button GuideCloseButton;

        [Header("Audio Settings Popup")]
        public GameObject AudioModal;
        public Slider VolumeSlider;
        public Text VolumePercentText;
        public Button MuteToggleButton;
        public Text MuteToggleLabel;
        public Button AudioCloseButton;

        [Header("Owned Heroes Modal (5 Tướng)")]
        public GameObject HeroesModal;
        public Button HeroesCloseButton;
        public List<HeroRosterItemSlot> HeroRosterItems = new List<HeroRosterItemSlot>();
        public Image HeroDetailFullBodyImage;
        public GameObject HeroDetailFallbackBox;
        public Text HeroDetailFallbackInitialText;
        public Text HeroDetailFallbackTitleText;
        public Text HeroDetailNameText;
        public Text HeroDetailHpText;
        public Text HeroDetailAtkText;
        public Text HeroDetailDefText;
        public Text HeroDetailApText;
        public Text HeroDetailPassiveNameText;
        public Text HeroDetailPassiveDescText;
        public HeroSkillCardSlot[] HeroSkillSlots = new HeroSkillCardSlot[3];

        [Header("Hero Selling (Shop / Roster Feature)")]
        public Button SellHeroButton;
        public Text SellHeroButtonLabel;
        public Text SellHeroFeedbackText;

        [Header("Currencies & Rewards")]
        public Text GoldText;
        public Text DiamondText;
        public int PlayerGold = 2480;
        public int PlayerDiamonds = 360;

        [Header("Lucky Wheel & Rewarded Ads")]
        public Button OpenWheelButton;
        public LuckyWheelManager LuckyWheel;
        public GameObject LuckyWheelModal;
        public Button WatchAdButton;
        public RewardedAdManager RewardedAd;
        public GameObject RewardedAdModal;
        public LobbyMotionEffects MotionEffects;

        [Header("Card Library Modal (19 Thẻ)")]
        public GameObject CardLibraryModal;
        public Button CardLibraryCloseButton;
        public Text CardLibraryTitleText;
        public ScrollRect CardLibraryScrollRect;
        public RectTransform CardLibraryContentRoot;
        public List<CardFilterTabSlot> FilterTabs = new List<CardFilterTabSlot>();
        public List<CardLibraryItemSlot> CardLibraryItems = new List<CardLibraryItemSlot>();

        [Header("Navigation")]
        public string PrepSceneName = "PrepScene";

        private class ShowcaseHeroPill
        {
            public string HeroId;
            public Button Btn;
            public Image Bg;
            public Text Label;
        }

        private float masterVolume = 1.0f;
        private bool isMuted = false;
        private int selectedHeroIndex = 0;
        private string currentCardFilter = FilterAll;
        private readonly List<CardCatalogEntry> cachedCatalog = new List<CardCatalogEntry>();
        private readonly List<CharacterStats> allHeroTemplates = new List<CharacterStats>();
        private readonly List<ShowcaseHeroPill> showcasePills = new List<ShowcaseHeroPill>();
        private StoryAndOnlineHubUI storyOnlineHub;
        private LobbyInventoryUI inventoryUI;
        private Button inventoryButton;
        private Text inventoryButtonLabel;
        private Text themeTagText;
        private Image showcaseAuraImg;
        private RectTransform showcaseSwitcherBarRt;
        private Button setShowcaseModalBtn;
        private Text setShowcaseModalBtnLabel;
        private GameObject equippedTitleBadgeRoot;
        private Text equippedTitleBadgeText;
        private Text heroDetailBackstoryText;

        private static readonly Color ColorTabActive = new Color(0.95f, 0.68f, 0.18f, 1f);
        private static readonly Color ColorTabInactive = new Color(0.11f, 0.16f, 0.25f, 0.96f);
        private static readonly Color ColorRosterSelected = new Color(0.16f, 0.27f, 0.42f, 1f);
        private static readonly Color ColorRosterNormal = new Color(0.08f, 0.12f, 0.19f, 0.95f);

        private void Start()
        {
            ProceduralAudioManager.EnsureExists();
            CacheAllHeroTemplates();
            AssetLookupBridge.RegisterHeroes(allHeroTemplates);
            AssetLookupBridge.RegisterCards(TacticalCardsLibrary);
            PlayerSaveDataDto save = JsonSaveService.Load();
            PlayerCurrencyStore.SetCurrency(save.Gold, save.Diamonds);
            PlayerGold = save.Gold;
            PlayerDiamonds = save.Diamonds;
            SyncPersistentHeroRoster(save);
            EnsureFeatureModalReferences();
            ApplyUpdatedNarrativeCopy();
            UpgradeLobbyGraphics();
            LoadAudioPreferences();
            ApplyAudioSettings();

            inventoryUI = gameObject.GetComponent<LobbyInventoryUI>() ?? gameObject.AddComponent<LobbyInventoryUI>();
            inventoryUI.Initialize(this);
            EnsureInventoryLobbyButton();
            EnsureLobbyTitleBadge();
            BuildShowcaseHeroSwitcher();
            EnsureSetShowcaseButtonInHeroesModal();
            EnsureHeroBackstoryBoxInHeroesModal();
            EnsureHeroSkillCardThumbnails();
            EnsureCardLibraryThumbnails();

            SyncShowcaseHeroArtwork();
            RefreshEquippedTitleDisplay();
            SyncInitialHeroDetailArtwork();
            BuildCardCatalog();
            RefreshMainActionCounts();
            OnInventoryUpdated();
            BindListeners();
            storyOnlineHub = gameObject.GetComponent<StoryAndOnlineHubUI>() ?? gameObject.AddComponent<StoryAndOnlineHubUI>();
            storyOnlineHub.Initialize(this);
            CloseAllModals();
        }

        private void Update()
        {
            if (RewardedAd != null)
            {
                RewardedAd.RefreshLobbyButtonVisual();
            }
        }

        private void CacheAllHeroTemplates()
        {
            allHeroTemplates.Clear();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (OwnedHeroes != null)
            {
                for (int i = 0; i < OwnedHeroes.Count; i++)
                {
                    CharacterStats h = OwnedHeroes[i];
                    if (h == null) continue;
                    string id = GetHeroKey(h);
                    if (seen.Add(id)) allHeroTemplates.Add(h);
                }
            }
            CharacterStats[] loaded = Resources.FindObjectsOfTypeAll<CharacterStats>();
            for (int i = 0; i < loaded.Length; i++)
            {
                CharacterStats h = loaded[i];
                if (h == null) continue;
                string id = GetHeroKey(h);
                if (seen.Add(id)) allHeroTemplates.Add(h);
            }
        }

        private static string GetHeroKey(CharacterStats hero)
        {
            if (hero == null) return string.Empty;
            return !string.IsNullOrEmpty(hero.CharacterID) ? hero.CharacterID : hero.name;
        }

        public List<CharacterStats> GetMissingTemplateHeroes(PlayerSaveDataDto save)
        {
            List<CharacterStats> missing = new List<CharacterStats>();
            if (save == null || save.UnlockedHeroIds == null) return missing;
            for (int i = 0; i < allHeroTemplates.Count; i++)
            {
                CharacterStats h = allHeroTemplates[i];
                if (h == null) continue;
                string id = GetHeroKey(h);
                if (!save.UnlockedHeroIds.Contains(id))
                {
                    missing.Add(h);
                }
            }
            return missing;
        }

        /// <summary>
        /// Chỉ trả về các Tướng cơ bản bị thiếu (Paladin/Sniper/Assassin/Mage/MagmaGolem),
        /// tuyệt đối không cho vượt rào mở khóa GoblinKingAlly trước nhánh 3B Chiến dịch.
        /// </summary>
        public List<CharacterStats> GetMissingBaseTemplateHeroes(PlayerSaveDataDto save)
        {
            List<CharacterStats> missing = new List<CharacterStats>();
            if (save == null || save.UnlockedHeroIds == null) return missing;
            for (int i = 0; i < allHeroTemplates.Count; i++)
            {
                CharacterStats h = allHeroTemplates[i];
                if (h == null) continue;
                string id = GetHeroKey(h);
                if (string.Equals(id, "GoblinKingAlly", StringComparison.OrdinalIgnoreCase)) continue;
                if (!save.UnlockedHeroIds.Contains(id))
                {
                    missing.Add(h);
                }
            }
            return missing;
        }

        public void SyncUnlockedHeroesAfterChest()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            if (OwnedHeroes == null) OwnedHeroes = new List<CharacterStats>();
            OwnedHeroes.Clear();
            for (int i = 0; i < allHeroTemplates.Count; i++)
            {
                CharacterStats h = allHeroTemplates[i];
                if (h == null) continue;
                if (save.UnlockedHeroIds != null && save.UnlockedHeroIds.Contains(GetHeroKey(h)))
                {
                    OwnedHeroes.Add(h);
                }
            }
            AssetLookupBridge.RegisterHeroes(OwnedHeroes);
            RebuildShowcaseHeroPills();
            SyncShowcaseHeroArtwork();
            BuildCardCatalog();
            RefreshMainActionCounts();
        }

        private void SyncPersistentHeroRoster(PlayerSaveDataDto save)
        {
            if (OwnedHeroes == null || save == null || save.UnlockedHeroIds == null) return;
            for (int i = OwnedHeroes.Count - 1; i >= 0; i--)
            {
                CharacterStats h = OwnedHeroes[i];
                if (h == null) continue;
                string id = !string.IsNullOrEmpty(h.CharacterID) ? h.CharacterID : h.name;
                if (!save.UnlockedHeroIds.Contains(id))
                {
                    OwnedHeroes.RemoveAt(i);
                }
            }
        }

        private void ApplyUpdatedNarrativeCopy()
        {
            if (StorySummaryText != null)
            {
                StorySummaryText.text =
                    "Đấu trường thẻ bài chiến thuật 2×3 — Sắp xếp đội hình, Đột kích sân địch & khám phá cốt truyện bên trong các Phó Bản!";
            }
            if (GuideContentText != null)
            {
                GuideContentText.text =
                    "1. ĐỘI HÌNH 2×3 & AP: Tối đa 4 tướng. Tổng AP mỗi lượt = tổng AP đóng góp của các tướng còn sống.\n" +
                    "2. ĐỘT KÍCH SÂN ĐỊCH (MỚI): Khi cột Tiền tuyến địch trống, bấm [DI CHUYỂN] nhảy thẳng sang ô sân địch để +25% Sát thương sườn, chặn Boss triệu hồi đệ và ép đòn Blast đánh nhầm quân địch!\n" +
                    "3. PHÓ BẢN (3 CHƯƠNG) & CỜ THẾ: Hội thoại cốt truyện diễn ra trực tiếp trong Phó Bản; vượt ải mở nhánh Liên Minh với Vua Goblin, hoặc giải Cờ Thế 1 Lượt.\n" +
                    "4. ĐẤU TRƯỜNG PVP (PHOTON CLOUD): Tạo phòng mã 6 ký tự, vào phòng hoặc Tìm trận nhanh 1v1 trực tiếp với Bàn cờ tương tác & Đột kích sân địch.";
            }
        }

        private Transform ResolveSafeContainer()
        {
            return transform.Find("SafeAreaContainer") ?? transform.Find("SafeAreaRoot") ?? transform;
        }

        private void UpgradeLobbyGraphics()
        {
            Transform safeRoot = ResolveSafeContainer();

            StyleLobbyPanel(safeRoot.Find("ShowcasePanel"), DarkFantasyFrameStyle.ObsidianPanel, false);
            StyleLobbyPanel(safeRoot.Find("ActionPanel"), DarkFantasyFrameStyle.ObsidianPanel, false);
            StyleLobbyPanel(safeRoot.Find("TopHeaderBar"), DarkFantasyFrameStyle.ObsidianPanel, false);

            if (PlayNowButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(PlayNowButton.GetComponent<Image>(), DarkFantasyFrameStyle.GoldActionButton, false, true);
            }
            if (HeroesButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(HeroesButton.GetComponent<Image>(), DarkFantasyFrameStyle.ArcaneBlueButton, false);
            }
            if (CardLibraryButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(CardLibraryButton.GetComponent<Image>(), DarkFantasyFrameStyle.TacticalCardFrame, false);
            }
            if (GuideButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(GuideButton.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel, false);
            }
            if (AudioSettingsButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(AudioSettingsButton.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel, false);
            }
            if (QuitGameButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(QuitGameButton.GetComponent<Image>(), DarkFantasyFrameStyle.CrimsonButton, false);
            }
            if (OpenWheelButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(OpenWheelButton.GetComponent<Image>(), DarkFantasyFrameStyle.GoldActionButton, false);
            }
            if (WatchAdButton != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(WatchAdButton.GetComponent<Image>(), DarkFantasyFrameStyle.EmeraldButton, false);
            }

            StyleModalCard(GuideModal, "Card");
            StyleModalCard(AudioModal, "Card");
            StyleModalCard(HeroesModal, "Card");
            StyleModalCard(CardLibraryModal, "Card");
            StyleModalCard(LuckyWheelModal, "Card");
            StyleModalCard(RewardedAdModal, "Card");

            if (HeroArtworkImage != null && HeroArtworkImage.transform.parent != null)
            {
                Transform showcaseParent = HeroArtworkImage.transform.parent;
                if (showcaseParent.Find("HeroShowcaseAuraGlow") == null)
                {
                    GameObject glowGo = new GameObject("HeroShowcaseAuraGlow", typeof(RectTransform), typeof(Image));
                    glowGo.transform.SetParent(showcaseParent, false);
                    RectTransform grt = glowGo.GetComponent<RectTransform>();
                    grt.anchorMin = new Vector2(0.10f, 0.14f);
                    grt.anchorMax = new Vector2(0.90f, 0.92f);
                    grt.offsetMin = Vector2.zero;
                    grt.offsetMax = Vector2.zero;
                    glowGo.transform.SetSiblingIndex(HeroArtworkImage.transform.GetSiblingIndex());
                    Image gImg = glowGo.GetComponent<Image>();
                    gImg.sprite = AureliaGraphicsUpgrader.GetSoftGlowSprite();
                    gImg.color = new Color(0.26f, 0.72f, 1.00f, 0.34f);
                    gImg.raycastTarget = false;
                    showcaseAuraImg = gImg;
                }
                else
                {
                    showcaseAuraImg = showcaseParent.Find("HeroShowcaseAuraGlow").GetComponent<Image>();
                }
            }

            // Attach subtle volumetric rays + drifting sanctuary motes to background (keep Lobby_Sanctuary_BG sprite untouched)
            Transform bgTr = transform.Find("DarkBackground") ?? transform.Find("LobbyBackground") ?? safeRoot.Find("DarkBackground") ?? safeRoot;
            AureliaGraphicsUpgrader.AttachAtmosphere(bgTr, ArenaTheme.EclipseSanctum, 22, false);
        }

        private static void StyleLobbyPanel(Transform panel, DarkFantasyFrameStyle style, bool preserveTint)
        {
            if (panel == null) return;
            Image img = panel.GetComponent<Image>();
            if (img != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(img, style, preserveTint);
        }

        private static void StyleModalCard(GameObject modal, string cardChildName)
        {
            if (modal == null) return;
            Transform card = modal.transform.Find(cardChildName);
            if (card != null)
            {
                Image img = card.GetComponent<Image>();
                if (img != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(img, DarkFantasyFrameStyle.ObsidianPanel, false);
            }
        }

        private void EnsureFeatureModalReferences()
        {
            if (LuckyWheel == null)
            {
                LuckyWheel = GetComponentInChildren<LuckyWheelManager>(true);
            }
            if (LuckyWheelModal == null && LuckyWheel != null)
            {
                LuckyWheelModal = LuckyWheel.WheelModalRoot != null ? LuckyWheel.WheelModalRoot : LuckyWheel.gameObject;
            }

            if (RewardedAd == null)
            {
                RewardedAd = GetComponentInChildren<RewardedAdManager>(true);
            }
            if (RewardedAdModal == null && RewardedAd != null)
            {
                RewardedAdModal = RewardedAd.AdModalRoot != null ? RewardedAd.AdModalRoot : RewardedAd.gameObject;
            }
        }

        private void EnsureInventoryLobbyButton()
        {
            Transform safeRoot = ResolveSafeContainer();
            Transform quickBar = safeRoot.Find("QuickFeaturesBar");
            if (quickBar == null) return;

            // Giữ QuickFeaturesBar gọn bên trái (0.02..0.49), không chồng lấn AureliaModeHubBar (0.50..0.98)
            RectTransform qbRt = quickBar.GetComponent<RectTransform>();
            if (qbRt != null)
            {
                qbRt.anchorMin = new Vector2(0.02f, 0.79f);
                qbRt.anchorMax = new Vector2(0.49f, 0.87f);
                qbRt.offsetMin = Vector2.zero;
                qbRt.offsetMax = Vector2.zero;
            }

            // Nút 1: VÒNG QUAY (0.00..0.32)
            if (OpenWheelButton != null)
            {
                RectTransform wheelRt = OpenWheelButton.GetComponent<RectTransform>();
                if (wheelRt != null)
                {
                    wheelRt.anchorMin = new Vector2(0.00f, 0f);
                    wheelRt.anchorMax = new Vector2(0.32f, 1f);
                    wheelRt.offsetMin = Vector2.zero;
                    wheelRt.offsetMax = Vector2.zero;
                }
                Text wheelLbl = OpenWheelButton.GetComponentInChildren<Text>(true);
                if (wheelLbl != null)
                {
                    wheelLbl.text = "VÒNG QUAY";
                    wheelLbl.resizeTextForBestFit = true;
                    wheelLbl.resizeTextMinSize = 11;
                    wheelLbl.resizeTextMaxSize = 16;
                }
            }

            // Nút 2: XEM QUẢNG CÁO (0.34..0.66) — luôn bật rõ ràng, 0% IAP
            if (WatchAdButton != null)
            {
                WatchAdButton.gameObject.SetActive(true);
                RectTransform adRt = WatchAdButton.GetComponent<RectTransform>();
                if (adRt != null)
                {
                    adRt.anchorMin = new Vector2(0.34f, 0f);
                    adRt.anchorMax = new Vector2(0.66f, 1f);
                    adRt.offsetMin = Vector2.zero;
                    adRt.offsetMax = Vector2.zero;
                }
                Text adLbl = WatchAdButton.GetComponentInChildren<Text>(true);
                if (adLbl != null)
                {
                    adLbl.resizeTextForBestFit = true;
                    adLbl.resizeTextMinSize = 11;
                    adLbl.resizeTextMaxSize = 15;
                }
            }

            if (inventoryButton != null) return;
            Font f = ResolveMenuFont();

            // Nút 3: KHO ĐỒ (0.68..1.00)
            GameObject go = new GameObject("InventoryLobbyButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(quickBar, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.68f, 0f);
            rt.anchorMax = new Vector2(1.00f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(img, DarkFantasyFrameStyle.ArcaneBlueButton, false);

            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(go.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.04f, 0.04f);
            lrt.anchorMax = new Vector2(0.96f, 0.96f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            Text lbl = lblGo.GetComponent<Text>();
            lbl.font = f;
            lbl.fontSize = 16;
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 11;
            lbl.resizeTextMaxSize = 16;
            lbl.fontStyle = FontStyle.Bold;
            lbl.color = new Color(0.95f, 0.96f, 1f);
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.raycastTarget = false;

            inventoryButton = go.GetComponent<Button>();
            inventoryButtonLabel = lbl;
            inventoryButton.onClick.AddListener(() => inventoryUI?.OpenInventory());
        }

        private void EnsureLobbyTitleBadge()
        {
            if (equippedTitleBadgeRoot != null) return;
            Transform safeRoot = ResolveSafeContainer();
            Transform topBar = safeRoot.Find("TopHeaderBar");
            if (topBar == null) return;

            Transform lobbyTitle = topBar.Find("LobbyTitle");
            if (lobbyTitle != null)
            {
                RectTransform ltRt = lobbyTitle.GetComponent<RectTransform>();
                if (ltRt != null)
                {
                    ltRt.anchorMin = new Vector2(0.02f, 0f);
                    ltRt.anchorMax = new Vector2(0.335f, 1f);
                    ltRt.offsetMin = Vector2.zero;
                    ltRt.offsetMax = Vector2.zero;
                }
                Text ltTxt = lobbyTitle.GetComponent<Text>();
                if (ltTxt != null)
                {
                    ltTxt.resizeTextForBestFit = true;
                    ltTxt.resizeTextMinSize = 14;
                    ltTxt.resizeTextMaxSize = 20;
                }
            }

            GameObject badge = new GameObject("EquippedTitleBadge", typeof(RectTransform), typeof(Image));
            badge.transform.SetParent(topBar, false);
            RectTransform brt = badge.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.345f, 0.14f);
            brt.anchorMax = new Vector2(0.585f, 0.86f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            Image bg = badge.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(bg, DarkFantasyFrameStyle.NeutralTintableFrame, true);
            bg.color = new Color(0.24f, 0.17f, 0.07f, 0.95f);
            bg.raycastTarget = false;

            GameObject txtGo = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(badge.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.04f, 0.05f);
            trt.anchorMax = new Vector2(0.96f, 0.95f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            Text t = txtGo.GetComponent<Text>();
            t.font = ResolveMenuFont();
            t.fontSize = 15;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 11;
            t.resizeTextMaxSize = 15;
            t.fontStyle = FontStyle.Bold;
            t.color = new Color(1.0f, 0.86f, 0.32f);
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;

            equippedTitleBadgeRoot = badge;
            equippedTitleBadgeText = t;
            equippedTitleBadgeRoot.SetActive(false);
        }

        public void RefreshEquippedTitleDisplay()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            string equipped = save != null ? save.EquippedTitle : string.Empty;
            bool hasEquipped = !string.IsNullOrWhiteSpace(equipped);

            if (equippedTitleBadgeRoot != null)
            {
                equippedTitleBadgeRoot.SetActive(hasEquipped);
                if (hasEquipped && equippedTitleBadgeText != null)
                {
                    equippedTitleBadgeText.text = $"[{equipped.Trim()}]";
                }
            }
            SyncShowcaseHeroArtwork();
        }

        private void BuildShowcaseHeroSwitcher()
        {
            Transform safeRoot = ResolveSafeContainer();
            Transform showcasePanel = safeRoot.Find("ShowcasePanel");
            if (showcasePanel == null) return;

            Transform tt = showcasePanel.Find("ThemeTag");
            if (tt != null) themeTagText = tt.GetComponent<Text>();

            if (HeroArtworkImage != null)
            {
                RectTransform artRt = HeroArtworkImage.rectTransform;
                artRt.anchorMin = new Vector2(0.11f, 0.355f);
                artRt.anchorMax = new Vector2(0.89f, 0.89f);
                artRt.offsetMin = Vector2.zero;
                artRt.offsetMax = Vector2.zero;
            }

            Font f = ResolveMenuFont();

            if (showcasePanel.Find("PrevShowcaseHeroBtn") == null)
            {
                Button prevBtn = CreateShowcaseMiniButton("PrevShowcaseHeroBtn", showcasePanel, "<", f,
                    new Vector2(0.025f, 0.56f), new Vector2(0.105f, 0.69f), DarkFantasyFrameStyle.ObsidianPanel, 22);
                prevBtn.onClick.AddListener(() => CycleShowcaseHero(-1));
            }

            if (showcasePanel.Find("NextShowcaseHeroBtn") == null)
            {
                Button nextBtn = CreateShowcaseMiniButton("NextShowcaseHeroBtn", showcasePanel, ">", f,
                    new Vector2(0.895f, 0.56f), new Vector2(0.975f, 0.69f), DarkFantasyFrameStyle.ObsidianPanel, 22);
                nextBtn.onClick.AddListener(() => CycleShowcaseHero(1));
            }

            Transform existingBar = showcasePanel.Find("ShowcaseHeroSwitcherBar");
            if (existingBar == null)
            {
                GameObject bar = new GameObject("ShowcaseHeroSwitcherBar", typeof(RectTransform), typeof(Image));
                bar.transform.SetParent(showcasePanel, false);
                showcaseSwitcherBarRt = bar.GetComponent<RectTransform>();
                showcaseSwitcherBarRt.anchorMin = new Vector2(0.03f, 0.255f);
                showcaseSwitcherBarRt.anchorMax = new Vector2(0.97f, 0.34f);
                showcaseSwitcherBarRt.offsetMin = Vector2.zero;
                showcaseSwitcherBarRt.offsetMax = Vector2.zero;
                Image barBg = bar.GetComponent<Image>();
                barBg.color = new Color(0.04f, 0.07f, 0.12f, 0.78f);
                barBg.raycastTarget = false;

                Button detailBtn = CreateShowcaseMiniButton("InspectShowcaseHeroBtn", bar.transform, "CHI TIẾT", f,
                    new Vector2(0.81f, 0.10f), new Vector2(0.99f, 0.90f), DarkFantasyFrameStyle.GoldActionButton, 13);
                detailBtn.onClick.AddListener(OpenHeroesModalOnShowcaseHero);
            }
            else
            {
                showcaseSwitcherBarRt = existingBar as RectTransform;
            }

            RebuildShowcaseHeroPills();
        }

        private void RebuildShowcaseHeroPills()
        {
            if (showcaseSwitcherBarRt == null) return;
            for (int i = 0; i < showcasePills.Count; i++)
            {
                if (showcasePills[i].Btn != null) Destroy(showcasePills[i].Btn.gameObject);
            }
            showcasePills.Clear();

            if (OwnedHeroes == null || OwnedHeroes.Count == 0) return;

            Font f = ResolveMenuFont();

            int count = OwnedHeroes.Count;
            float usableWidth = 0.79f;
            float gap = 0.01f;
            float slotW = (usableWidth - gap * Mathf.Max(0, count - 1)) / Mathf.Max(1, count);

            for (int i = 0; i < count; i++)
            {
                CharacterStats h = OwnedHeroes[i];
                if (h == null) continue;
                string heroId = GetHeroKey(h);
                float xMin = 0.01f + i * (slotW + gap);
                float xMax = Mathf.Min(0.795f, xMin + slotW);

                Button btn = CreateShowcaseMiniButton($"HeroPill_{heroId}", showcaseSwitcherBarRt, GetShortShowcaseChipLabel(h), f,
                    new Vector2(xMin, 0.10f), new Vector2(xMax, 0.90f), DarkFantasyFrameStyle.NeutralTintableFrame, 12);

                string capturedId = heroId;
                btn.onClick.AddListener(() => SelectShowcaseHeroById(capturedId, true));

                showcasePills.Add(new ShowcaseHeroPill
                {
                    HeroId = heroId,
                    Btn = btn,
                    Bg = btn.GetComponent<Image>(),
                    Label = btn.GetComponentInChildren<Text>()
                });
            }
        }

        private void EnsureSetShowcaseButtonInHeroesModal()
        {
            if (HeroesModal == null || setShowcaseModalBtn != null) return;
            Transform card = HeroesModal.transform.Find("Card");
            if (card == null) return;

            Font f = ResolveMenuFont();

            setShowcaseModalBtn = CreateShowcaseMiniButton("SetShowcaseHeroBtn", card, "ĐẶT TƯỚNG SẢNH", f,
                new Vector2(0.35f, 0.91f), new Vector2(0.50f, 0.98f), DarkFantasyFrameStyle.ArcaneBlueButton, 13);
            setShowcaseModalBtnLabel = setShowcaseModalBtn.GetComponentInChildren<Text>();
            setShowcaseModalBtn.onClick.AddListener(() =>
            {
                if (OwnedHeroes != null && selectedHeroIndex >= 0 && selectedHeroIndex < OwnedHeroes.Count && OwnedHeroes[selectedHeroIndex] != null)
                {
                    SelectShowcaseHeroById(GetHeroKey(OwnedHeroes[selectedHeroIndex]), true);
                    RefreshSetShowcaseButtonState();
                }
            });
        }

        private void EnsureHeroBackstoryBoxInHeroesModal()
        {
            if (HeroesModal == null || heroDetailBackstoryText != null) return;
            Transform card = HeroesModal.transform.Find("Card");
            if (card == null) return;
            Transform centerCol = card.Find("HeroDetailColumn");
            if (centerCol == null) return;

            // Nén nhẹ tỉ lệ dọc cột giữa để dành đủ không gian cho mục TIỂU SỬ mà không chồng lấn chỉ số / bị động
            SetChildAnchorsIfPresent(centerCol, "HeroFullBody", new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.98f));
            SetChildAnchorsIfPresent(centerCol, "HeroFallbackArtworkBox", new Vector2(0.14f, 0.57f), new Vector2(0.86f, 0.97f));
            SetChildAnchorsIfPresent(centerCol, "HeroDetailName", new Vector2(0.04f, 0.495f), new Vector2(0.96f, 0.555f));
            SetChildAnchorsIfPresent(centerCol, "StatHP", new Vector2(0.04f, 0.425f), new Vector2(0.485f, 0.49f));
            SetChildAnchorsIfPresent(centerCol, "StatATK", new Vector2(0.515f, 0.425f), new Vector2(0.96f, 0.49f));
            SetChildAnchorsIfPresent(centerCol, "StatDEF", new Vector2(0.04f, 0.355f), new Vector2(0.485f, 0.42f));
            SetChildAnchorsIfPresent(centerCol, "StatAP", new Vector2(0.515f, 0.355f), new Vector2(0.96f, 0.42f));
            SetChildAnchorsIfPresent(centerCol, "PassiveBox", new Vector2(0.04f, 0.205f), new Vector2(0.96f, 0.345f));

            if (HeroDetailPassiveDescText != null)
            {
                HeroDetailPassiveDescText.resizeTextForBestFit = true;
                HeroDetailPassiveDescText.resizeTextMinSize = 10;
                HeroDetailPassiveDescText.resizeTextMaxSize = 13;
                HeroDetailPassiveDescText.verticalOverflow = VerticalWrapMode.Truncate;
            }

            GameObject box = new GameObject("BackstoryBox", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(centerCol, false);
            RectTransform brt = box.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.04f, 0.02f);
            brt.anchorMax = new Vector2(0.96f, 0.195f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            Image bImg = box.GetComponent<Image>();
            bImg.color = new Color(0.07f, 0.10f, 0.18f, 0.96f);
            bImg.raycastTarget = false;

            Font f = ResolveMenuFont();

            GameObject hdrGo = new GameObject("BackstoryHeader", typeof(RectTransform), typeof(Text));
            hdrGo.transform.SetParent(box.transform, false);
            RectTransform hrt = hdrGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.04f, 0.72f);
            hrt.anchorMax = new Vector2(0.96f, 0.96f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            Text hdrTxt = hdrGo.GetComponent<Text>();
            hdrTxt.font = f;
            hdrTxt.fontSize = 13;
            hdrTxt.fontStyle = FontStyle.Bold;
            hdrTxt.color = new Color(0.98f, 0.80f, 0.30f);
            hdrTxt.alignment = TextAnchor.MiddleLeft;
            hdrTxt.raycastTarget = false;
            hdrTxt.text = "TIỂU SỬ:";

            GameObject bodyGo = new GameObject("BackstoryDesc", typeof(RectTransform), typeof(Text));
            bodyGo.transform.SetParent(box.transform, false);
            RectTransform drt = bodyGo.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.04f, 0.05f);
            drt.anchorMax = new Vector2(0.96f, 0.72f);
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = Vector2.zero;
            heroDetailBackstoryText = bodyGo.GetComponent<Text>();
            heroDetailBackstoryText.font = f;
            heroDetailBackstoryText.fontSize = 12;
            heroDetailBackstoryText.resizeTextForBestFit = true;
            heroDetailBackstoryText.resizeTextMinSize = 9;
            heroDetailBackstoryText.resizeTextMaxSize = 12;
            heroDetailBackstoryText.color = new Color(0.89f, 0.92f, 0.98f);
            heroDetailBackstoryText.alignment = TextAnchor.UpperLeft;
            heroDetailBackstoryText.horizontalOverflow = HorizontalWrapMode.Wrap;
            heroDetailBackstoryText.verticalOverflow = VerticalWrapMode.Truncate;
            heroDetailBackstoryText.raycastTarget = false;
        }

        private void EnsureHeroSkillCardThumbnails()
        {
            if (HeroSkillSlots == null) return;
            for (int i = 0; i < HeroSkillSlots.Length; i++)
            {
                EnsureSingleHeroSkillThumbnail(HeroSkillSlots[i]);
            }
        }

        private static void EnsureSingleHeroSkillThumbnail(HeroSkillCardSlot slot)
        {
            if (slot == null || slot.RootObject == null || slot.HasInitializedArtworkLayout) return;
            slot.HasInitializedArtworkLayout = true;

            Transform root = slot.RootObject.transform;
            slot.ArtworkThumbFrame = EnsureArtworkThumbFrame(
                root,
                new Vector2(0.036f, 0.10f),
                new Vector2(0.256f, 0.90f),
                out Image thumbImg);
            slot.ArtworkThumbImage = thumbImg;

            SetRectAnchorsAbsolute(slot.TypeAndTargetText, new Vector2(0.275f, 0.78f), new Vector2(0.965f, 0.95f));
            ConfigureBestFitText(slot.TypeAndTargetText, 9, 13);

            SetRectAnchorsAbsolute(slot.NameText, new Vector2(0.275f, 0.55f), new Vector2(0.675f, 0.77f));
            ConfigureBestFitText(slot.NameText, 11, 18);

            SetRectAnchorsAbsolute(slot.CostCooldownText, new Vector2(0.680f, 0.55f), new Vector2(0.965f, 0.77f));
            ConfigureBestFitText(slot.CostCooldownText, 10, 14);

            SetRectAnchorsAbsolute(slot.DescriptionText, new Vector2(0.275f, 0.06f), new Vector2(0.965f, 0.53f));
            ConfigureBestFitText(slot.DescriptionText, 10, 14);
        }

        private void EnsureCardLibraryThumbnails()
        {
            if (CardLibraryItems == null) return;
            for (int i = 0; i < CardLibraryItems.Count; i++)
            {
                EnsureSingleCardLibraryThumbnail(CardLibraryItems[i]);
            }
        }

        private static void EnsureSingleCardLibraryThumbnail(CardLibraryItemSlot item)
        {
            if (item == null || item.RootObject == null || item.HasInitializedArtworkLayout) return;
            item.HasInitializedArtworkLayout = true;

            Transform root = item.RootObject.transform;
            item.ArtworkThumbFrame = EnsureArtworkThumbFrame(
                root,
                new Vector2(0.035f, 0.09f),
                new Vector2(0.285f, 0.91f),
                out Image thumbImg);
            item.ArtworkThumbImage = thumbImg;

            SetRectAnchorsAbsolute(item.OwnerAndTypeText, new Vector2(0.305f, 0.80f), new Vector2(0.665f, 0.95f));
            ConfigureBestFitText(item.OwnerAndTypeText, 8, 12);

            SetRectAnchorsAbsolute(item.CostCooldownText, new Vector2(0.670f, 0.80f), new Vector2(0.965f, 0.95f));
            ConfigureBestFitText(item.CostCooldownText, 8, 12);

            SetRectAnchorsAbsolute(item.CardTitleText, new Vector2(0.305f, 0.60f), new Vector2(0.965f, 0.79f));
            ConfigureBestFitText(item.CardTitleText, 11, 18);

            SetRectAnchorsAbsolute(item.TargetRangeText, new Vector2(0.305f, 0.46f), new Vector2(0.965f, 0.59f));
            ConfigureBestFitText(item.TargetRangeText, 9, 12);

            SetRectAnchorsAbsolute(item.DescriptionText, new Vector2(0.305f, 0.05f), new Vector2(0.965f, 0.45f));
            ConfigureBestFitText(item.DescriptionText, 9, 13);
        }

        private static GameObject EnsureArtworkThumbFrame(Transform parent, Vector2 aMin, Vector2 aMax, out Image thumbImg)
        {
            Transform existing = parent.Find("ArtworkThumbFrame");
            GameObject frameObj;
            if (existing != null)
            {
                frameObj = existing.gameObject;
                RectTransform frt = frameObj.GetComponent<RectTransform>();
                if (frt != null)
                {
                    frt.anchorMin = aMin;
                    frt.anchorMax = aMax;
                    frt.offsetMin = Vector2.zero;
                    frt.offsetMax = Vector2.zero;
                }
                Transform imgTr = existing.Find("ArtworkThumbImage");
                thumbImg = imgTr != null ? imgTr.GetComponent<Image>() : null;
                if (thumbImg != null) return frameObj;
            }
            else
            {
                frameObj = new GameObject("ArtworkThumbFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
                frameObj.transform.SetParent(parent, false);
                RectTransform frt = frameObj.GetComponent<RectTransform>();
                frt.anchorMin = aMin;
                frt.anchorMax = aMax;
                frt.offsetMin = Vector2.zero;
                frt.offsetMax = Vector2.zero;

                Image frameBg = frameObj.GetComponent<Image>();
                frameBg.color = new Color(0.04f, 0.06f, 0.11f, 0.96f);
                frameBg.raycastTarget = false;

                Outline border = frameObj.GetComponent<Outline>();
                border.effectColor = new Color(0.76f, 0.64f, 0.34f, 0.55f);
                border.effectDistance = new Vector2(1.5f, -1.5f);
            }

            GameObject imgObj = new GameObject("ArtworkThumbImage", typeof(RectTransform), typeof(Image));
            imgObj.transform.SetParent(frameObj.transform, false);
            RectTransform irt = imgObj.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.05f, 0.05f);
            irt.anchorMax = new Vector2(0.95f, 0.95f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;

            thumbImg = imgObj.GetComponent<Image>();
            thumbImg.color = Color.white;
            thumbImg.preserveAspect = true;
            thumbImg.raycastTarget = false;
            return frameObj;
        }

        private static void SetRectAnchorsAbsolute(Graphic graphic, Vector2 aMin, Vector2 aMax)
        {
            if (graphic == null) return;
            RectTransform rt = graphic.rectTransform;
            if (rt == null) return;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void ConfigureBestFitText(Text txt, int minSize, int maxSize)
        {
            if (txt == null) return;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static void SetChildAnchorsIfPresent(Transform parent, string childName, Vector2 aMin, Vector2 aMax)
        {
            if (parent == null) return;
            Transform child = parent.Find(childName);
            if (child == null) return;
            RectTransform rt = child.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private Font ResolveMenuFont()
        {
            if (GameTitleText != null && GameTitleText.font != null)
            {
                return GameTitleText.font;
            }
            Font[] loaded = Resources.FindObjectsOfTypeAll<Font>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].name.IndexOf("LiberationSans", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return loaded[i];
                }
            }
            return Font.CreateDynamicFontFromOSFont("Arial", 16);
        }

        private Button CreateShowcaseMiniButton(string name, Transform parent, string text, Font f, Vector2 aMin, Vector2 aMax, DarkFantasyFrameStyle style, int fontSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(img, style, style == DarkFantasyFrameStyle.NeutralTintableFrame);

            GameObject lblGo = new GameObject("Lbl", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(go.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            Text t = lblGo.GetComponent<Text>();
            t.font = f;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.color = Color.white;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.text = text;
            return go.GetComponent<Button>();
        }

        public void CycleShowcaseHero(int delta)
        {
            if (OwnedHeroes == null || OwnedHeroes.Count <= 1) return;
            PlayerSaveDataDto save = JsonSaveService.Load();
            int curIdx = FindOwnedHeroIndex(save.ShowcaseHeroId);
            if (curIdx < 0) curIdx = 0;
            int nextIdx = (curIdx + delta + OwnedHeroes.Count) % OwnedHeroes.Count;
            if (OwnedHeroes[nextIdx] != null)
            {
                SelectShowcaseHeroById(GetHeroKey(OwnedHeroes[nextIdx]), true);
            }
        }

        public void SelectShowcaseHeroById(string heroId, bool playAudio)
        {
            if (string.IsNullOrEmpty(heroId)) return;
            JsonSaveService.SetShowcaseHero(heroId);
            SyncShowcaseHeroArtwork();
            RefreshSetShowcaseButtonState();
            if (playAudio)
            {
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            }
        }

        private int FindOwnedHeroIndex(string heroId)
        {
            if (OwnedHeroes == null || string.IsNullOrEmpty(heroId)) return -1;
            for (int i = 0; i < OwnedHeroes.Count; i++)
            {
                if (OwnedHeroes[i] != null && string.Equals(GetHeroKey(OwnedHeroes[i]), heroId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private void OpenHeroesModalOnShowcaseHero()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            int idx = FindOwnedHeroIndex(save.ShowcaseHeroId);
            OpenSingleModal(HeroesModal);
            RefreshHeroRosterList();
            SelectHeroAt(idx >= 0 ? idx : (OwnedHeroes.Count > 0 ? 0 : -1));
        }

        private void SyncShowcaseHeroArtwork()
        {
            if (HeroArtworkImage == null) return;

            PlayerSaveDataDto save = JsonSaveService.Load();
            int idx = FindOwnedHeroIndex(save.ShowcaseHeroId);
            if (idx < 0 && OwnedHeroes != null && OwnedHeroes.Count > 0)
            {
                idx = 0;
                if (OwnedHeroes[0] != null)
                {
                    save.ShowcaseHeroId = GetHeroKey(OwnedHeroes[0]);
                    JsonSaveService.Save(save);
                }
            }

            CharacterStats hero = (idx >= 0 && OwnedHeroes != null && idx < OwnedHeroes.Count) ? OwnedHeroes[idx] : null;
            Sprite showcaseSprite = hero != null ? (hero.FullBody != null ? hero.FullBody : hero.Portrait) : null;

            if (showcaseSprite != null)
            {
                HeroArtworkImage.sprite = showcaseSprite;
            }
            HeroArtworkImage.preserveAspect = true;
            HeroArtworkImage.color = Color.white;
            HeroArtworkImage.enabled = (HeroArtworkImage.sprite != null);

            if (hero != null)
            {
                string activeHeroId = GetHeroKey(hero);
                if (themeTagText != null)
                {
                    string shortName = GetShortHeroName(hero.CharacterName);
                    string titleName = !string.IsNullOrWhiteSpace(save.EquippedTitle)
                        ? save.EquippedTitle.Trim()
                        : (string.IsNullOrEmpty(save.ActiveTitle) ? "Tân Binh Sunsworn" : save.ActiveTitle);
                    themeTagText.text = $"TƯỚNG SẢNH: {shortName.ToUpperInvariant()}  •  HP {hero.BaseHP} | ATK {hero.BaseATK} | AP +{hero.APContribution}  •  [{titleName}]";
                }

                if (showcaseAuraImg != null)
                {
                    showcaseAuraImg.color = ResolveHeroShowcaseAuraColor(activeHeroId);
                }

                for (int i = 0; i < showcasePills.Count; i++)
                {
                    ShowcaseHeroPill pill = showcasePills[i];
                    bool isSelected = string.Equals(pill.HeroId, activeHeroId, StringComparison.OrdinalIgnoreCase);
                    if (pill.Bg != null)
                    {
                        pill.Bg.color = isSelected ? new Color(0.88f, 0.62f, 0.16f, 0.98f) : new Color(0.11f, 0.16f, 0.25f, 0.92f);
                    }
                    if (pill.Label != null)
                    {
                        pill.Label.color = isSelected ? new Color(0.08f, 0.05f, 0.01f) : new Color(0.84f, 0.90f, 0.98f);
                    }
                }
            }
        }

        private static string GetShortShowcaseChipLabel(CharacterStats hero)
        {
            string key = ResolveHeroFilterKey(hero);
            return key switch
            {
                FilterPaladin => "PALADIN",
                FilterSniper => "XẠ THỦ",
                FilterAssassin => "SÁT THỦ",
                FilterMage => "PHÁP SƯ",
                FilterGolem => "GOLEM",
                _ => GetShortHeroName(hero != null ? hero.CharacterName : "TƯỚNG")
            };
        }

        private static Color ResolveHeroShowcaseAuraColor(string heroId)
        {
            if (string.IsNullOrEmpty(heroId)) return new Color(0.26f, 0.72f, 1f, 0.34f);
            if (heroId.IndexOf("Sniper", StringComparison.OrdinalIgnoreCase) >= 0) return new Color(0.22f, 0.85f, 0.95f, 0.36f);
            if (heroId.IndexOf("Assassin", StringComparison.OrdinalIgnoreCase) >= 0) return new Color(0.68f, 0.30f, 0.98f, 0.38f);
            if (heroId.IndexOf("Mage", StringComparison.OrdinalIgnoreCase) >= 0) return new Color(0.36f, 0.56f, 1.00f, 0.38f);
            if (heroId.IndexOf("Golem", StringComparison.OrdinalIgnoreCase) >= 0) return new Color(1.00f, 0.42f, 0.14f, 0.40f);
            if (heroId.IndexOf("Goblin", StringComparison.OrdinalIgnoreCase) >= 0) return new Color(0.28f, 0.86f, 0.42f, 0.36f);
            return new Color(0.95f, 0.74f, 0.25f, 0.36f);
        }

        private void SyncInitialHeroDetailArtwork()
        {
            if (HeroDetailFullBodyImage == null) return;
            HeroDetailFullBodyImage.preserveAspect = true;
            HeroDetailFullBodyImage.enabled = (HeroDetailFullBodyImage.sprite != null);
        }

        private void BindListeners()
        {
            if (PlayNowButton != null)
            {
                PlayNowButton.onClick.RemoveAllListeners();
                PlayNowButton.onClick.AddListener(OnPlayNowClicked);
            }

            if (HeroesButton != null)
            {
                HeroesButton.onClick.RemoveAllListeners();
                HeroesButton.onClick.AddListener(OnOpenHeroesModalClicked);
            }

            if (HeroesCloseButton != null)
            {
                HeroesCloseButton.onClick.RemoveAllListeners();
                HeroesCloseButton.onClick.AddListener(CloseAllModals);
            }

            if (CardLibraryButton != null)
            {
                CardLibraryButton.onClick.RemoveAllListeners();
                CardLibraryButton.onClick.AddListener(OnOpenCardLibraryModalClicked);
            }

            if (CardLibraryCloseButton != null)
            {
                CardLibraryCloseButton.onClick.RemoveAllListeners();
                CardLibraryCloseButton.onClick.AddListener(CloseAllModals);
            }

            if (GuideButton != null)
            {
                GuideButton.onClick.RemoveAllListeners();
                GuideButton.onClick.AddListener(OnOpenGuideClicked);
            }

            if (GuideCloseButton != null)
            {
                GuideCloseButton.onClick.RemoveAllListeners();
                GuideCloseButton.onClick.AddListener(CloseAllModals);
            }

            if (AudioSettingsButton != null)
            {
                AudioSettingsButton.onClick.RemoveAllListeners();
                AudioSettingsButton.onClick.AddListener(OnOpenAudioSettingsClicked);
            }

            if (AudioCloseButton != null)
            {
                AudioCloseButton.onClick.RemoveAllListeners();
                AudioCloseButton.onClick.AddListener(CloseAllModals);
            }

            if (VolumeSlider != null)
            {
                VolumeSlider.onValueChanged.RemoveAllListeners();
                VolumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);
            }

            if (MuteToggleButton != null)
            {
                MuteToggleButton.onClick.RemoveAllListeners();
                MuteToggleButton.onClick.AddListener(OnMuteToggleClicked);
            }

            if (QuitGameButton != null)
            {
                QuitGameButton.onClick.RemoveAllListeners();
                QuitGameButton.onClick.AddListener(OnQuitGameClicked);
            }

            for (int i = 0; i < HeroRosterItems.Count; i++)
            {
                int index = i;
                HeroRosterItemSlot item = HeroRosterItems[i];
                if (item != null && item.SelectButton != null)
                {
                    item.SelectButton.onClick.RemoveAllListeners();
                    item.SelectButton.onClick.AddListener(() => SelectHeroAt(index));
                }
            }

            for (int i = 0; i < FilterTabs.Count; i++)
            {
                CardFilterTabSlot tab = FilterTabs[i];
                if (tab != null && tab.TabButton != null)
                {
                    string filterKey = tab.FilterKey;
                    tab.TabButton.onClick.RemoveAllListeners();
                    tab.TabButton.onClick.AddListener(() => ApplyCardFilter(filterKey));
                }
            }

            if (SellHeroButton != null)
            {
                SellHeroButton.onClick.RemoveAllListeners();
                SellHeroButton.onClick.AddListener(OnSellSelectedHeroClicked);
            }

            if (LuckyWheel != null)
            {
                LuckyWheel.SetMainMenuOwner(this);
                LuckyWheel.Initialize(AddCurrency, TrySpendGold, () => PlayerGold, () => PlayerDiamonds);
            }

            UpdateCurrencyUI();

            if (OpenWheelButton != null)
            {
                OpenWheelButton.onClick.RemoveAllListeners();
                OpenWheelButton.onClick.AddListener(() =>
                {
                    if (LuckyWheel != null) LuckyWheel.OpenWheel();
                });
            }

            if (RewardedAd != null)
            {
                RewardedAd.SetMainMenuOwner(this);
                RewardedAd.Initialize(AddCurrency);
            }

            if (WatchAdButton != null && RewardedAd != null)
            {
                WatchAdButton.onClick.RemoveAllListeners();
                WatchAdButton.onClick.AddListener(RewardedAd.OnWatchAdClicked);
            }
        }

        public bool TrySpendGold(int amount)
        {
            if (!PlayerCurrencyStore.TrySpendGold(amount))
            {
                return false;
            }
            PlayerGold = PlayerCurrencyStore.LoadGold();
            PlayerDiamonds = PlayerCurrencyStore.LoadDiamonds();
            UpdateCurrencyUI();
            return true;
        }

        public bool TrySpendDiamonds(int amount)
        {
            if (!PlayerCurrencyStore.TrySpendDiamonds(amount))
            {
                return false;
            }
            PlayerGold = PlayerCurrencyStore.LoadGold();
            PlayerDiamonds = PlayerCurrencyStore.LoadDiamonds();
            UpdateCurrencyUI();
            return true;
        }

        public void SyncCurrencyFromStore()
        {
            PlayerGold = PlayerCurrencyStore.LoadGold();
            PlayerDiamonds = PlayerCurrencyStore.LoadDiamonds();
            UpdateCurrencyUI();
        }

        public void AddCurrency(int gold, int diamonds)
        {
            PlayerCurrencyStore.AddCurrency(gold, diamonds);
            PlayerGold = PlayerCurrencyStore.LoadGold();
            PlayerDiamonds = PlayerCurrencyStore.LoadDiamonds();
            UpdateCurrencyUI();
        }

        public void UpdateCurrencyUI()
        {
            if (GoldText != null) GoldText.text = $"Vàng: {PlayerGold:N0}";
            if (DiamondText != null) DiamondText.text = $"Kim Cương: {PlayerDiamonds:N0}";
            if (LuckyWheel != null)
            {
                LuckyWheel.SyncCurrencyDisplay(PlayerGold, PlayerDiamonds);
            }
        }

        public void OnSellSelectedHeroClicked()
        {
            if (OwnedHeroes == null || OwnedHeroes.Count <= 1)
            {
                if (SellHeroFeedbackText != null)
                {
                    SellHeroFeedbackText.gameObject.SetActive(true);
                    SellHeroFeedbackText.color = new Color(1f, 0.45f, 0.45f);
                    SellHeroFeedbackText.text = "Cần giữ lại ít nhất 1 Tướng để tham chiến!";
                }
                return;
            }

            if (selectedHeroIndex < 0 || selectedHeroIndex >= OwnedHeroes.Count) return;

            CharacterStats heroToSell = OwnedHeroes[selectedHeroIndex];
            if (heroToSell == null) return;

            int refundGold = 350;
            string heroName = heroToSell.CharacterName;
            string heroId = !string.IsNullOrEmpty(heroToSell.CharacterID) ? heroToSell.CharacterID : heroToSell.name;
            OwnedHeroes.RemoveAt(selectedHeroIndex);
            PlayerSaveDataDto save = JsonSaveService.Load();
            save.UnlockedHeroIds.Remove(heroId);
            JsonSaveService.Save(save);
            AddCurrency(refundGold, 0);

            selectedHeroIndex = Mathf.Clamp(selectedHeroIndex, 0, OwnedHeroes.Count - 1);
            RefreshHeroRosterList();
            SelectHeroAt(selectedHeroIndex);
            SyncShowcaseHeroArtwork();
            RefreshMainActionCounts();
            BuildCardCatalog();
            RebuildShowcaseHeroPills();
            SyncShowcaseHeroArtwork();
            OnInventoryUpdated();

            if (SellHeroFeedbackText != null)
            {
                SellHeroFeedbackText.gameObject.SetActive(true);
                SellHeroFeedbackText.color = new Color(0.45f, 1f, 0.55f);
                SellHeroFeedbackText.text = $"Đã bán {heroName}, thu hồi +{refundGold} Vàng!";
            }
        }

        private void BuildCardCatalog()
        {
            cachedCatalog.Clear();

            for (int i = 0; i < OwnedHeroes.Count; i++)
            {
                CharacterStats hero = OwnedHeroes[i];
                if (hero == null || hero.Cards == null) continue;

                string ownerKey = ResolveHeroFilterKey(hero);
                string shortName = GetShortHeroName(hero.CharacterName);

                for (int c = 0; c < hero.Cards.Count; c++)
                {
                    CardData card = hero.Cards[c];
                    if (card == null) continue;
                    cachedCatalog.Add(new CardCatalogEntry
                    {
                        OwnerKey = ownerKey,
                        OwnerDisplayName = shortName.ToUpperInvariant(),
                        Card = card
                    });
                }
            }

            for (int i = 0; i < TacticalCardsLibrary.Count; i++)
            {
                CardData tacCard = TacticalCardsLibrary[i];
                if (tacCard == null) continue;
                cachedCatalog.Add(new CardCatalogEntry
                {
                    OwnerKey = FilterTactical,
                    OwnerDisplayName = "PHỤ TRỢ",
                    Card = tacCard
                });
            }
        }

        private void RefreshMainActionCounts()
        {
            int heroCount = 0;
            for (int i = 0; i < OwnedHeroes.Count; i++)
            {
                if (OwnedHeroes[i] != null) heroCount++;
            }

            if (HeroesButtonLabel != null)
            {
                HeroesButtonLabel.text = $"TƯỚNG SỞ HỮU ({heroCount})";
            }

            if (CardLibraryButtonLabel != null)
            {
                CardLibraryButtonLabel.text = $"THƯ VIỆN THẺ ({cachedCatalog.Count})";
            }

            if (CardLibraryTitleText != null)
            {
                CardLibraryTitleText.text = $"THƯ VIỆN THẺ BÀI ({cachedCatalog.Count} LÁ)";
            }
        }

        public void OnInventoryUpdated()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            int totalItems = JsonSaveService.GetTotalInventoryCount(save);
            int claimableAch = LobbyInventoryUI.CountClaimableAchievements(save);
            int badgeCount = totalItems + claimableAch;
            if (inventoryButtonLabel != null)
            {
                inventoryButtonLabel.text = badgeCount > 0 ? $"KHO ĐỒ ({badgeCount})" : "KHO ĐỒ";
            }
            if (LuckyWheel != null)
            {
                LuckyWheel.SyncCurrencyDisplay(PlayerGold, PlayerDiamonds);
                LuckyWheel.FreeSpinsAvailable = Mathf.Max(0, save.WheelFreeSpins);
                LuckyWheel.UpdateSpinButtonState();
            }
            SyncShowcaseHeroArtwork();
        }

        public void RefreshModeBarVisibility()
        {
            bool anyOpen = (GuideModal != null && GuideModal.activeSelf)
                || (AudioModal != null && AudioModal.activeSelf)
                || (HeroesModal != null && HeroesModal.activeSelf)
                || (CardLibraryModal != null && CardLibraryModal.activeSelf)
                || (LuckyWheelModal != null && LuckyWheelModal.activeSelf)
                || (RewardedAdModal != null && RewardedAdModal.activeSelf)
                || (inventoryUI != null && inventoryUI.IsOpen)
                || (storyOnlineHub != null && storyOnlineHub.HasOpenSubModal());

            storyOnlineHub?.SetModeBarVisible(!anyOpen);
        }

        public void CloseAllModals()
        {
            EnsureFeatureModalReferences();
            storyOnlineHub?.CloseSubModals();
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.CloseInventory();
            if (GuideModal != null) GuideModal.SetActive(false);
            if (AudioModal != null) AudioModal.SetActive(false);
            if (HeroesModal != null) HeroesModal.SetActive(false);
            if (CardLibraryModal != null) CardLibraryModal.SetActive(false);
            if (LuckyWheelModal != null) LuckyWheelModal.SetActive(false);

            if (RewardedAdModal != null)
            {
                if (RewardedAdModal.activeSelf && RewardedAd != null)
                {
                    RewardedAd.CancelAd();
                }
                else
                {
                    RewardedAdModal.SetActive(false);
                }
            }
            RefreshModeBarVisibility();
        }

        private void OpenSingleModal(GameObject modal)
        {
            CloseAllModals();
            if (modal != null)
            {
                modal.SetActive(true);
                modal.transform.SetAsLastSibling();
            }
            RefreshModeBarVisibility();
        }

        public void OnPlayNowClicked()
        {
            if (storyOnlineHub != null)
            {
                storyOnlineHub.OpenPlayModeHubModal();
                return;
            }
            StartPracticeMode();
        }

        public void StartPracticeMode()
        {
            BattleSessionData.ResetToDefault();
            if (Application.CanStreamedLevelBeLoaded(PrepSceneName))
            {
                SceneManager.LoadScene(PrepSceneName);
            }
            else
            {
                Debug.LogWarning($"[TacticalMainMenuUI] Không tìm thấy Scene '{PrepSceneName}' trong Build Settings!");
            }
        }

        public void OnOpenHeroesModalClicked()
        {
            OpenSingleModal(HeroesModal);
            RefreshHeroRosterList();
            SelectHeroAt(OwnedHeroes.Count > 0 ? 0 : -1);
        }

        public void OnOpenCardLibraryModalClicked()
        {
            OpenSingleModal(CardLibraryModal);
            BuildCardCatalog();
            RefreshFilterTabLabels();
            ApplyCardFilter(FilterAll);
        }

        public void OnOpenGuideClicked()
        {
            OpenSingleModal(GuideModal);
        }

        public void OnOpenAudioSettingsClicked()
        {
            RefreshAudioUI();
            OpenSingleModal(AudioModal);
        }

        private void RefreshHeroRosterList()
        {
            for (int i = 0; i < HeroRosterItems.Count; i++)
            {
                HeroRosterItemSlot slot = HeroRosterItems[i];
                if (slot == null) continue;

                bool hasHero = i < OwnedHeroes.Count && OwnedHeroes[i] != null;
                if (slot.RootObject != null) slot.RootObject.SetActive(hasHero);
                if (!hasHero) continue;

                CharacterStats hero = OwnedHeroes[i];
                bool isSelected = i == selectedHeroIndex;

                if (slot.BackgroundImage != null)
                {
                    slot.BackgroundImage.color = isSelected ? ColorRosterSelected : ColorRosterNormal;
                }
                if (slot.SelectionBorder != null)
                {
                    slot.SelectionBorder.gameObject.SetActive(isSelected);
                }

                bool hasPortrait = hero.Portrait != null;
                if (slot.AvatarImage != null)
                {
                    slot.AvatarImage.sprite = hero.Portrait;
                    slot.AvatarImage.color = hasPortrait ? Color.white : new Color(0.11f, 0.29f, 0.40f, 1f);
                    slot.AvatarImage.preserveAspect = true;
                }
                if (slot.FallbackInitialText != null)
                {
                    slot.FallbackInitialText.gameObject.SetActive(!hasPortrait);
                    if (!hasPortrait)
                    {
                        slot.FallbackInitialText.text = GetHeroInitials(hero);
                    }
                }

                if (slot.NameText != null)
                {
                    slot.NameText.text = GetShortHeroName(hero.CharacterName);
                }
                if (slot.StatsMiniText != null)
                {
                    slot.StatsMiniText.text = $"HP {hero.BaseHP} • ATK {hero.BaseATK} • AP +{hero.APContribution}";
                }
            }
        }

        public void SelectHeroAt(int index)
        {
            if (OwnedHeroes == null || index < 0 || index >= OwnedHeroes.Count || OwnedHeroes[index] == null)
            {
                if (HeroDetailFullBodyImage != null)
                {
                    HeroDetailFullBodyImage.sprite = null;
                    HeroDetailFullBodyImage.enabled = false;
                    HeroDetailFullBodyImage.gameObject.SetActive(false);
                }
                if (HeroDetailFallbackBox != null) HeroDetailFallbackBox.SetActive(false);
                return;
            }

            selectedHeroIndex = index;
            RefreshHeroRosterList();
            RefreshSetShowcaseButtonState();

            CharacterStats hero = OwnedHeroes[index];
            Sprite showcaseSprite = hero.FullBody != null ? hero.FullBody : hero.Portrait;
            bool hasArtwork = showcaseSprite != null;

            if (HeroDetailFullBodyImage != null)
            {
                HeroDetailFullBodyImage.sprite = showcaseSprite;
                HeroDetailFullBodyImage.enabled = hasArtwork;
                HeroDetailFullBodyImage.gameObject.SetActive(hasArtwork);
                if (hasArtwork)
                {
                    HeroDetailFullBodyImage.color = Color.white;
                    HeroDetailFullBodyImage.preserveAspect = true;
                }
            }

            if (HeroDetailFallbackBox != null)
            {
                HeroDetailFallbackBox.SetActive(!hasArtwork);
            }
            if (!hasArtwork)
            {
                if (HeroDetailFallbackInitialText != null) HeroDetailFallbackInitialText.text = GetHeroInitials(hero);
                if (HeroDetailFallbackTitleText != null) HeroDetailFallbackTitleText.text = GetShortHeroName(hero.CharacterName);
            }

            if (HeroDetailNameText != null) HeroDetailNameText.text = hero.CharacterName;
            if (HeroDetailHpText != null) HeroDetailHpText.text = $"HP: {hero.BaseHP}";
            if (HeroDetailAtkText != null) HeroDetailAtkText.text = $"ATK: {hero.BaseATK}";
            if (HeroDetailDefText != null) HeroDetailDefText.text = $"DEF: {hero.BaseDEF}";
            if (HeroDetailApText != null) HeroDetailApText.text = $"AP / Lượt: +{hero.APContribution}";

            if (HeroDetailPassiveNameText != null)
            {
                HeroDetailPassiveNameText.text = string.IsNullOrEmpty(hero.PassiveName)
                    ? "Bị động: Chưa thiết lập"
                    : $"Bị động: {hero.PassiveName}";
            }
            if (HeroDetailPassiveDescText != null)
            {
                HeroDetailPassiveDescText.text = string.IsNullOrEmpty(hero.PassiveDescription)
                    ? "Không có mô tả."
                    : hero.PassiveDescription;
            }
            if (heroDetailBackstoryText != null)
            {
                HeroDefinition coreDef = GameCatalog.GetHero(GetHeroKey(hero));
                heroDetailBackstoryText.text = (coreDef != null && !string.IsNullOrEmpty(coreDef.Backstory))
                    ? coreDef.Backstory
                    : "Chiến binh thuộc Đội Vệ Binh Ánh Sáng Aurelia, sát cánh tìm ra sự thật phía sau Lò Thái Dương.";
            }

            for (int i = 0; i < HeroSkillSlots.Length; i++)
            {
                HeroSkillCardSlot skillSlot = HeroSkillSlots[i];
                if (skillSlot == null) continue;

                bool hasCard = hero.Cards != null && i < hero.Cards.Count && hero.Cards[i] != null;
                if (skillSlot.RootObject != null) skillSlot.RootObject.SetActive(hasCard);
                if (!hasCard) continue;

                CardData card = hero.Cards[i];
                EnsureSingleHeroSkillThumbnail(skillSlot);
                Color accent = GetCardTypeAccentColor(card.CardType);

                Sprite art = card.CardArtwork != null
                    ? card.CardArtwork
                    : AssetLookupBridge.ResolveCardArtwork(card.CardID);
                if (skillSlot.ArtworkThumbFrame != null)
                {
                    skillSlot.ArtworkThumbFrame.SetActive(art != null);
                }
                if (skillSlot.ArtworkThumbImage != null)
                {
                    skillSlot.ArtworkThumbImage.sprite = art;
                    skillSlot.ArtworkThumbImage.color = Color.white;
                    skillSlot.ArtworkThumbImage.preserveAspect = true;
                }

                if (skillSlot.TypeAccentBar != null) skillSlot.TypeAccentBar.color = accent;
                if (skillSlot.TypeAndTargetText != null)
                {
                    skillSlot.TypeAndTargetText.text = $"{GetCardTypeLabel(card.CardType).ToUpperInvariant()} • {GetTargetRangeLabel(card.TargetRange)}";
                    skillSlot.TypeAndTargetText.color = accent;
                }
                if (skillSlot.NameText != null) skillSlot.NameText.text = card.CardName;
                if (skillSlot.CostCooldownText != null)
                {
                    string cdText = card.Cooldown > 0 ? $"CD: {card.Cooldown} lượt" : "Hồi: 0 lượt";
                    skillSlot.CostCooldownText.text = $"Cost: {card.CardCost} AP   |   {cdText}";
                }
                if (skillSlot.DescriptionText != null) skillSlot.DescriptionText.text = card.Description;
            }
        }

        private void RefreshSetShowcaseButtonState()
        {
            if (setShowcaseModalBtn == null || setShowcaseModalBtnLabel == null) return;
            if (OwnedHeroes == null || selectedHeroIndex < 0 || selectedHeroIndex >= OwnedHeroes.Count || OwnedHeroes[selectedHeroIndex] == null)
            {
                setShowcaseModalBtn.interactable = false;
                return;
            }

            PlayerSaveDataDto save = JsonSaveService.Load();
            string curId = GetHeroKey(OwnedHeroes[selectedHeroIndex]);
            bool isShowcase = string.Equals(save.ShowcaseHeroId, curId, StringComparison.OrdinalIgnoreCase);
            setShowcaseModalBtn.interactable = !isShowcase;
            setShowcaseModalBtnLabel.text = isShowcase ? "ĐANG Ở SẢNH [OK]" : "ĐẶT TƯỚNG SẢNH";
        }

        private void RefreshFilterTabLabels()
        {
            for (int i = 0; i < FilterTabs.Count; i++)
            {
                CardFilterTabSlot tab = FilterTabs[i];
                if (tab == null || tab.LabelText == null) continue;

                int count = CountCardsForFilter(tab.FilterKey);
                string prefix = tab.FilterKey switch
                {
                    FilterAll => "TẤT CẢ",
                    FilterPaladin => "PALADIN",
                    FilterSniper => "XẠ THỦ",
                    FilterAssassin => "SÁT THỦ",
                    FilterMage => "PHÁP SƯ",
                    FilterGolem => "GOLEM",
                    FilterTactical => "CHIẾN THUẬT",
                    _ => tab.FilterKey
                };
                tab.LabelText.text = $"{prefix} ({count})";
            }
        }

        public void ApplyCardFilter(string filterKey)
        {
            currentCardFilter = string.IsNullOrEmpty(filterKey) ? FilterAll : filterKey;

            for (int i = 0; i < FilterTabs.Count; i++)
            {
                CardFilterTabSlot tab = FilterTabs[i];
                if (tab == null) continue;

                bool isActive = string.Equals(tab.FilterKey, currentCardFilter, StringComparison.OrdinalIgnoreCase);
                if (tab.BackgroundImage != null) tab.BackgroundImage.color = isActive ? ColorTabActive : ColorTabInactive;
                if (tab.LabelText != null)
                {
                    tab.LabelText.color = isActive ? new Color(0.08f, 0.06f, 0.02f) : new Color(0.86f, 0.91f, 0.98f);
                }
            }

            int slotCursor = 0;
            for (int i = 0; i < cachedCatalog.Count && slotCursor < CardLibraryItems.Count; i++)
            {
                CardCatalogEntry entry = cachedCatalog[i];
                if (currentCardFilter != FilterAll && !string.Equals(entry.OwnerKey, currentCardFilter, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                CardLibraryItemSlot item = CardLibraryItems[slotCursor];
                BindCardLibraryItem(item, entry);
                slotCursor++;
            }

            for (int i = slotCursor; i < CardLibraryItems.Count; i++)
            {
                if (CardLibraryItems[i] != null && CardLibraryItems[i].RootObject != null)
                {
                    CardLibraryItems[i].RootObject.SetActive(false);
                }
            }

            Canvas.ForceUpdateCanvases();
            if (CardLibraryScrollRect != null)
            {
                CardLibraryScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private static void BindCardLibraryItem(CardLibraryItemSlot item, CardCatalogEntry entry)
        {
            if (item == null || entry == null || entry.Card == null) return;

            if (item.RootObject != null) item.RootObject.SetActive(true);
            EnsureSingleCardLibraryThumbnail(item);
            CardData card = entry.Card;
            Color accent = GetCardTypeAccentColor(card.CardType);

            Sprite art = card.CardArtwork != null
                ? card.CardArtwork
                : AssetLookupBridge.ResolveCardArtwork(card.CardID);
            if (item.ArtworkThumbFrame != null)
            {
                item.ArtworkThumbFrame.SetActive(art != null);
            }
            if (item.ArtworkThumbImage != null)
            {
                item.ArtworkThumbImage.sprite = art;
                item.ArtworkThumbImage.color = Color.white;
                item.ArtworkThumbImage.preserveAspect = true;
            }

            if (item.TypeAccentBar != null) item.TypeAccentBar.color = accent;
            if (item.OwnerAndTypeText != null)
            {
                item.OwnerAndTypeText.text = $"{entry.OwnerDisplayName} • {GetCardTypeLabel(card.CardType).ToUpperInvariant()}";
                item.OwnerAndTypeText.color = accent;
            }
            if (item.CostCooldownText != null)
            {
                item.CostCooldownText.text = card.Cooldown > 0
                    ? $"Cost {card.CardCost} AP | CD {card.Cooldown}L"
                    : $"Cost {card.CardCost} AP | 0 CD";
            }
            if (item.CardTitleText != null) item.CardTitleText.text = card.CardName;
            if (item.TargetRangeText != null) item.TargetRangeText.text = $"Tầm: {GetTargetRangeLabel(card.TargetRange)}";
            if (item.DescriptionText != null) item.DescriptionText.text = card.Description;
        }

        private int CountCardsForFilter(string filterKey)
        {
            if (filterKey == FilterAll) return cachedCatalog.Count;
            int total = 0;
            for (int i = 0; i < cachedCatalog.Count; i++)
            {
                if (string.Equals(cachedCatalog[i].OwnerKey, filterKey, StringComparison.OrdinalIgnoreCase))
                {
                    total++;
                }
            }
            return total;
        }

        private static string ResolveHeroFilterKey(CharacterStats hero)
        {
            string id = hero.CharacterID ?? string.Empty;
            string name = hero.CharacterName ?? string.Empty;
            if (id.IndexOf("PALADIN", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Paladin", StringComparison.OrdinalIgnoreCase) >= 0) return FilterPaladin;
            if (id.IndexOf("SNIPER", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Sniper", StringComparison.OrdinalIgnoreCase) >= 0) return FilterSniper;
            if (id.IndexOf("ASSASSIN", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Assassin", StringComparison.OrdinalIgnoreCase) >= 0) return FilterAssassin;
            if (id.IndexOf("MAGE", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Mage", StringComparison.OrdinalIgnoreCase) >= 0) return FilterMage;
            if (id.IndexOf("GOLEM", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Golem", StringComparison.OrdinalIgnoreCase) >= 0) return FilterGolem;
            return FilterPaladin;
        }

        private static string GetHeroInitials(CharacterStats hero)
        {
            if (hero == null) return "??";
            string key = ResolveHeroFilterKey(hero);
            return key switch
            {
                FilterPaladin => "PA",
                FilterSniper => "SN",
                FilterAssassin => "AS",
                FilterMage => "MG",
                FilterGolem => "GO",
                _ => "HR"
            };
        }

        private static string GetShortHeroName(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return "Tướng";
            int idx = fullName.IndexOf('(');
            return idx > 0 ? fullName.Substring(0, idx).Trim() : fullName;
        }

        private static string GetCardTypeLabel(CardType type)
        {
            return type switch
            {
                CardType.BasicAttack => "Đánh thường",
                CardType.Skill => "Kỹ năng",
                CardType.Ultimate => "Tuyệt kỹ",
                CardType.Tactical => "Chiến thuật",
                _ => type.ToString()
            };
        }

        private static string GetTargetRangeLabel(TargetRange range)
        {
            return range switch
            {
                TargetRange.SingleFrontline => "Đơn Tiền Tuyến",
                TargetRange.PierceColumn => "Xuyên dọc Cột",
                TargetRange.BlastRow => "Nổ lan Hàng ngang",
                TargetRange.AnyAlly => "1 Đồng minh",
                TargetRange.AllAllies => "Toàn đội phe ta",
                TargetRange.Self => "Bản thân",
                TargetRange.AllEnemies => "Toàn bộ phe địch",
                _ => range.ToString()
            };
        }

        private static Color GetCardTypeAccentColor(CardType type)
        {
            return type switch
            {
                CardType.BasicAttack => new Color(0.36f, 0.68f, 1.00f, 1f),
                CardType.Skill => new Color(0.22f, 0.86f, 0.62f, 1f),
                CardType.Ultimate => new Color(1.00f, 0.68f, 0.18f, 1f),
                CardType.Tactical => new Color(0.75f, 0.48f, 1.00f, 1f),
                _ => Color.white
            };
        }

        private void OnVolumeSliderChanged(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            if (masterVolume > 0f && isMuted)
            {
                isMuted = false;
            }
            SaveAudioPreferences();
            ApplyAudioSettings();
            RefreshAudioUI();
        }

        private void OnMuteToggleClicked()
        {
            isMuted = !isMuted;
            SaveAudioPreferences();
            ApplyAudioSettings();
            RefreshAudioUI();
        }

        public void OnQuitGameClicked()
        {
            Debug.Log("[TacticalMainMenuUI] Thoát trò chơi.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void LoadAudioPreferences()
        {
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolumeKey, 1.0f));
            isMuted = PlayerPrefs.GetInt(PrefMutedKey, 0) == 1;
        }

        private void SaveAudioPreferences()
        {
            PlayerPrefs.SetFloat(PrefMasterVolumeKey, masterVolume);
            PlayerPrefs.SetInt(PrefMutedKey, isMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ApplyAudioSettings()
        {
            AudioListener.volume = isMuted ? 0f : masterVolume;
        }

        private void RefreshAudioUI()
        {
            if (VolumeSlider != null)
            {
                VolumeSlider.SetValueWithoutNotify(masterVolume);
            }

            if (VolumePercentText != null)
            {
                int percent = isMuted ? 0 : Mathf.RoundToInt(masterVolume * 100f);
                VolumePercentText.text = isMuted
                    ? $"Âm lượng tổng: 0% (Đã tắt tiếng · Mức lưu: {Mathf.RoundToInt(masterVolume * 100f)}%)"
                    : $"Âm lượng tổng: {percent}%";
            }

            if (MuteToggleLabel != null)
            {
                MuteToggleLabel.text = isMuted ? "[TẮT] ÂM THANH (Bấm để bật)" : "[BẬT] ÂM THANH (Bấm để tắt)";
            }
        }
    }
}
