using System;
using System.Collections.Generic;
using Aurelia.Core;
using Aurelia.Online;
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
            [NonSerialized] public Button ClickButton;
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
            [NonSerialized] public Button ClickButton;
            [NonSerialized] public bool HasInitializedArtworkLayout;
        }

        private class CardCatalogEntry
        {
            public string OwnerKey;
            public string OwnerDisplayName;
            public string CardId;
            public string CardName;
            public CardType CardType;
            public TargetRange TargetRange;
            public int Cost;
            public int Cooldown;
            public string Description;
            public Sprite Artwork;
        }

        private const string PrefMasterVolumeKey = "Antigravity_MasterVolume";
        private const string PrefMutedKey = "Antigravity_Muted";

        public const string FilterAll = "ALL";
        public const string FilterPaladin = "PALADIN";
        public const string FilterSniper = "SNIPER";
        public const string FilterAssassin = "ASSASSIN";
        public const string FilterMage = "MAGE";
        public const string FilterGolem = "GOLEM";
        public const string FilterGoblinKing = "GOBLINKING";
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
        private readonly Dictionary<CardLibraryItemSlot, CardCatalogEntry> librarySlotEntries = new Dictionary<CardLibraryItemSlot, CardCatalogEntry>();
        private readonly Dictionary<HeroSkillCardSlot, CardCatalogEntry> heroSkillSlotEntries = new Dictionary<HeroSkillCardSlot, CardCatalogEntry>();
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
        private Text cardLibraryZoomHintText;
        private GameObject cardDetailZoomModal;
        private Image zoomArtworkImage;
        private Outline zoomArtworkOutline;
        private Text zoomTagText;
        private Text zoomTitleText;
        private Text zoomCostPillText;
        private Text zoomCdPillText;
        private Text zoomRangePillText;
        private RectTransform zoomDescBoxRt;
        private RectTransform zoomDescHeaderRt;
        private RectTransform zoomDescBodyRt;
        private Text zoomDescText;
        private GameObject zoomStanceBox;
        private Text zoomStanceText;

        private static readonly Color ColorTabActive = new Color(0.831f, 0.635f, 0.298f, 1f);        // #D4A24C
        private static readonly Color ColorTabInactive = new Color(0.141f, 0.196f, 0.278f, 0.96f);   // #243247
        private static readonly Color ColorRosterSelected = new Color(0.180f, 0.263f, 0.376f, 1f);
        private static readonly Color ColorRosterNormal = new Color(0.106f, 0.141f, 0.204f, 0.96f);  // #1B2434

        private bool isLobbyInitialized;

        private void Start()
        {
            ProceduralAudioManager.EnsureExists();

            if (!SupabaseAuthService.IsAuthenticated)
            {
                // Ẩn và không khởi tạo phần menu phía sau khi đang ở khung đăng nhập
                ShowAuthOverlay();
                return;
            }

            SetLobbyMenuVisible(true);
            EnsureLobbyInitialized();
        }

        private void EnsureLobbyInitialized()
        {
            if (isLobbyInitialized) return;
            isLobbyInitialized = true;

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
            BuildCardCatalog();
            EnsureCardLibrarySlotCapacity(cachedCatalog.Count);
            EnsureHeroSkillCardThumbnails();
            EnsureCardLibraryThumbnails();
            EnsureCardLibraryHeaderHint();
            EnsureCardDetailZoomModalBuilt();

            SyncShowcaseHeroArtwork();
            RefreshEquippedTitleDisplay();
            SyncInitialHeroDetailArtwork();
            RefreshMainActionCounts();
            OnInventoryUpdated();
            BindListeners();
            storyOnlineHub = gameObject.GetComponent<StoryAndOnlineHubUI>() ?? gameObject.AddComponent<StoryAndOnlineHubUI>();
            storyOnlineHub.Initialize(this);
            CloseAllModals();
        }

        private void Update()
        {
            if (!isLobbyInitialized || AuthOverlayUI.IsShowing) return;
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

        /// <summary>
        /// Trả về toàn bộ danh sách 5 Tướng cơ bản có thể xuất hiện trong rương (Paladin/Sniper/Assassin/Mage/MagmaGolem),
        /// không bao gồm GoblinKingAlly.
        /// </summary>
        public List<CharacterStats> GetBaseTemplateHeroes()
        {
            List<CharacterStats> heroes = new List<CharacterStats>();
            for (int i = 0; i < allHeroTemplates.Count; i++)
            {
                CharacterStats h = allHeroTemplates[i];
                if (h == null) continue;
                string id = GetHeroKey(h);
                if (string.Equals(id, "GoblinKingAlly", StringComparison.OrdinalIgnoreCase)) continue;
                heroes.Add(h);
            }
            return heroes;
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
            EnsureCardLibrarySlotCapacity(cachedCatalog.Count);
            EnsureCardLibraryThumbnails();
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

            // Chuẩn hóa 4 tông nút dịu mắt toàn Sảnh (tương phản >= 4.5:1, không loạn màu)
            AureliaGraphicsUpgrader.ApplyButtonTheme(PlayNowButton, ButtonTone.Primary, true);
            AureliaGraphicsUpgrader.ApplyButtonTheme(HeroesButton, ButtonTone.Secondary);
            AureliaGraphicsUpgrader.ApplyButtonTheme(CardLibraryButton, ButtonTone.Secondary);
            AureliaGraphicsUpgrader.ApplyButtonTheme(GuideButton, ButtonTone.Secondary);
            AureliaGraphicsUpgrader.ApplyButtonTheme(AudioSettingsButton, ButtonTone.Secondary);
            AureliaGraphicsUpgrader.ApplyButtonTheme(QuitGameButton, ButtonTone.Danger);
            if (QuitGameButton != null)
            {
                Text quitLabel = QuitGameButton.GetComponentInChildren<Text>(true);
                if (quitLabel != null)
                {
                    quitLabel.text = "ĐĂNG XUẤT";
                }
            }
            AureliaGraphicsUpgrader.ApplyButtonTheme(OpenWheelButton, ButtonTone.Primary);
            AureliaGraphicsUpgrader.ApplyButtonTheme(WatchAdButton, ButtonTone.Positive);

            // Đồng bộ nút trong các Modal gắn sẵn trên Scene
            AureliaGraphicsUpgrader.ApplyButtonTheme(GuideCloseButton, ButtonTone.Secondary);
            AureliaGraphicsUpgrader.ApplyButtonTheme(MuteToggleButton, ButtonTone.Secondary);
            AureliaGraphicsUpgrader.ApplyButtonTheme(AudioCloseButton, ButtonTone.Primary);
            AureliaGraphicsUpgrader.ApplyButtonTheme(HeroesCloseButton, ButtonTone.Danger);
            AureliaGraphicsUpgrader.ApplyButtonTheme(CardLibraryCloseButton, ButtonTone.Danger);
            AureliaGraphicsUpgrader.ApplyButtonTheme(SellHeroButton, ButtonTone.Danger);

            // Chỉnh dịu hệ màu chữ trên Sảnh chính & TopHeaderBar (bỏ neon gắt #40E6FF)
            if (GameTitleText != null) GameTitleText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
            if (GameSubtitleText != null) GameSubtitleText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
            if (StorySummaryText != null) StorySummaryText.color = AureliaGraphicsUpgrader.ColorTextSecondary;
            if (GoldText != null) GoldText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
            if (DiamondText != null) DiamondText.color = AureliaGraphicsUpgrader.ColorTextAccentBlue;

            ApplyChildTextColorIfPresent(safeRoot.Find("TopHeaderBar"), "LobbyTitle", AureliaGraphicsUpgrader.ColorTextAccentGold);
            ApplyChildTextColorIfPresent(safeRoot.Find("ShowcasePanel"), "ThemeTag", AureliaGraphicsUpgrader.ColorTextAccentBlue);
            ApplyChildTextColorIfPresent(safeRoot.Find("ActionPanel"), "MenuHeader", AureliaGraphicsUpgrader.ColorTextPrimary);
            ApplyChildTextColorIfPresent(safeRoot.Find("ActionPanel"), "MenuSub", AureliaGraphicsUpgrader.ColorTextSecondary);
            if (AudioModal != null)
            {
                ApplyChildTextColorIfPresent(AudioModal.transform.Find("Card"), "Title", AureliaGraphicsUpgrader.ColorTextAccentBlue);
            }
            if (GuideModal != null)
            {
                ApplyChildTextColorIfPresent(GuideModal.transform.Find("Card"), "Title", AureliaGraphicsUpgrader.ColorTextAccentGold);
            }
            if (HeroesModal != null)
            {
                ApplyChildTextColorIfPresent(HeroesModal.transform.Find("Card"), "Title", AureliaGraphicsUpgrader.ColorTextAccentGold);
            }
            if (CardLibraryTitleText != null)
            {
                CardLibraryTitleText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
            }

            if (HeroDetailFallbackInitialText != null)
            {
                AureliaGraphicsUpgrader.ApplyTypographyRange(HeroDetailFallbackInitialText, 32, 44, FontStyle.Bold, false);
            }
            if (SellHeroFeedbackText != null)
            {
                AureliaGraphicsUpgrader.ApplyTypographyRange(SellHeroFeedbackText, 13, 15, FontStyle.Normal, false);
            }
            if (HeroRosterItems != null)
            {
                for (int i = 0; i < HeroRosterItems.Count; i++)
                {
                    HeroRosterItemSlot rSlot = HeroRosterItems[i];
                    if (rSlot == null) continue;
                    AureliaGraphicsUpgrader.ApplyTypographyRange(rSlot.NameText, 14, 17, FontStyle.Bold, false);
                    AureliaGraphicsUpgrader.ApplyTypographyRange(rSlot.StatsMiniText, 13, 15, FontStyle.Normal, false);
                }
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
            Image backdrop = modal.GetComponent<Image>();
            if (backdrop != null) backdrop.color = AureliaGraphicsUpgrader.ColorBackdropModal;
            Transform card = modal.transform.Find(cardChildName);
            if (card != null)
            {
                Image img = card.GetComponent<Image>();
                if (img != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(img, DarkFantasyFrameStyle.ObsidianPanel, false);
            }
        }

        private static void ApplyChildTextColorIfPresent(Transform parent, string childName, Color color)
        {
            if (parent == null) return;
            Transform child = parent.Find(childName);
            if (child == null) return;
            Text txt = child.GetComponent<Text>();
            if (txt != null) txt.color = color;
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
                    AureliaGraphicsUpgrader.ApplyTypographyRange(wheelLbl, 13, 16, FontStyle.Bold, false);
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
                    AureliaGraphicsUpgrader.ApplyTypographyRange(adLbl, 13, 16, FontStyle.Bold, false);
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
            lbl.color = new Color(0.95f, 0.96f, 1f);
            AureliaGraphicsUpgrader.ApplyTypographyRange(lbl, 13, 16, FontStyle.Bold, false);
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.raycastTarget = false;

            inventoryButton = go.GetComponent<Button>();
            inventoryButtonLabel = lbl;
            AureliaGraphicsUpgrader.ApplyButtonTheme(inventoryButton, ButtonTone.Secondary);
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
            t.color = new Color(1.0f, 0.86f, 0.32f);
            AureliaGraphicsUpgrader.ApplyTypographyRange(t, 13, 16, FontStyle.Bold, false);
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
                new Vector2(0.35f, 0.91f), new Vector2(0.50f, 0.98f), DarkFantasyFrameStyle.SecondaryButton, 13);
            setShowcaseModalBtnLabel = setShowcaseModalBtn.GetComponentInChildren<Text>();
            AureliaGraphicsUpgrader.ApplyButtonTheme(setShowcaseModalBtn, ButtonTone.Secondary);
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
                AureliaGraphicsUpgrader.ApplyTypographyRange(HeroDetailPassiveDescText, 13, 15, FontStyle.Normal, false);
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
            hrt.anchorMin = new Vector2(0.04f, 0.74f);
            hrt.anchorMax = new Vector2(0.96f, 0.97f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            Text hdrTxt = hdrGo.GetComponent<Text>();
            hdrTxt.font = f;
            hdrTxt.color = new Color(0.98f, 0.80f, 0.30f);
            AureliaGraphicsUpgrader.ApplyTypographyRange(hdrTxt, 13, 15, FontStyle.Bold, false);
            hdrTxt.alignment = TextAnchor.MiddleLeft;
            hdrTxt.raycastTarget = false;
            hdrTxt.text = "TIỂU SỬ:";

            GameObject bodyGo = new GameObject("BackstoryDesc", typeof(RectTransform), typeof(Text));
            bodyGo.transform.SetParent(box.transform, false);
            RectTransform drt = bodyGo.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.04f, 0.04f);
            drt.anchorMax = new Vector2(0.96f, 0.74f);
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = Vector2.zero;
            heroDetailBackstoryText = bodyGo.GetComponent<Text>();
            heroDetailBackstoryText.font = f;
            heroDetailBackstoryText.color = new Color(0.89f, 0.92f, 0.98f);
            AureliaGraphicsUpgrader.ApplyTypographyRange(heroDetailBackstoryText, 13, 15, FontStyle.Normal, false);
            heroDetailBackstoryText.alignment = TextAnchor.UpperLeft;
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

        private void EnsureSingleHeroSkillThumbnail(HeroSkillCardSlot slot)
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
            ConfigureBestFitText(slot.TypeAndTargetText, 13, 15);
            DisableTextRaycast(slot.TypeAndTargetText);

            SetRectAnchorsAbsolute(slot.NameText, new Vector2(0.275f, 0.55f), new Vector2(0.675f, 0.77f));
            ConfigureBestFitText(slot.NameText, 15, 20);
            if (slot.NameText != null)
            {
                slot.NameText.fontStyle = FontStyle.Bold;
                slot.NameText.color = Color.white;
            }
            DisableTextRaycast(slot.NameText);

            SetRectAnchorsAbsolute(slot.CostCooldownText, new Vector2(0.680f, 0.55f), new Vector2(0.965f, 0.77f));
            ConfigureBestFitText(slot.CostCooldownText, 13, 15);
            DisableTextRaycast(slot.CostCooldownText);

            SetRectAnchorsAbsolute(slot.DescriptionText, new Vector2(0.275f, 0.06f), new Vector2(0.965f, 0.53f));
            ConfigureBestFitText(slot.DescriptionText, 13, 15);
            if (slot.DescriptionText != null) slot.DescriptionText.color = new Color(0.91f, 0.95f, 1.0f, 1f);
            DisableTextRaycast(slot.DescriptionText);

            if (slot.TypeAccentBar != null) slot.TypeAccentBar.raycastTarget = false;

            Image rootImg = slot.RootObject.GetComponent<Image>();
            if (rootImg != null) rootImg.raycastTarget = true;

            Button clickBtn = slot.RootObject.GetComponent<Button>() ?? slot.RootObject.AddComponent<Button>();
            if (rootImg != null) clickBtn.targetGraphic = rootImg;
            ConfigureInteractiveCardButtonColors(clickBtn);
            clickBtn.onClick.RemoveAllListeners();
            HeroSkillCardSlot capturedSlot = slot;
            clickBtn.onClick.AddListener(() =>
            {
                if (capturedSlot != null && heroSkillSlotEntries.TryGetValue(capturedSlot, out CardCatalogEntry entry) && entry != null)
                {
                    OpenCardDetailZoom(entry);
                }
            });
            slot.ClickButton = clickBtn;
        }

        private void EnsureCardLibrarySlotCapacity(int requiredCount)
        {
            if (requiredCount <= 0 || CardLibraryItems == null || CardLibraryItems.Count == 0) return;

            CardLibraryItemSlot templateSlot = null;
            for (int i = CardLibraryItems.Count - 1; i >= 0; i--)
            {
                if (CardLibraryItems[i] != null && CardLibraryItems[i].RootObject != null)
                {
                    templateSlot = CardLibraryItems[i];
                    break;
                }
            }
            if (templateSlot == null) return;

            Transform parentTr = CardLibraryContentRoot != null
                ? (Transform)CardLibraryContentRoot
                : templateSlot.RootObject.transform.parent;
            if (parentTr == null) return;

            while (CardLibraryItems.Count < requiredCount)
            {
                int slotNumber = CardLibraryItems.Count + 1;
                string cloneName = $"LibraryCardItem_{slotNumber}";
                Transform existingClone = parentTr.Find(cloneName);
                GameObject itemObj;
                if (existingClone != null)
                {
                    itemObj = existingClone.gameObject;
                }
                else
                {
                    itemObj = Instantiate(templateSlot.RootObject, parentTr, false);
                    itemObj.name = cloneName;
                }
                itemObj.SetActive(false);

                CardLibraryItemSlot newSlot = new CardLibraryItemSlot
                {
                    RootObject = itemObj,
                    BackgroundImage = itemObj.GetComponent<Image>(),
                    TypeAccentBar = FindChildComponent<Image>(itemObj.transform, "AccentBar"),
                    OwnerAndTypeText = FindChildComponent<Text>(itemObj.transform, "OwnerAndType"),
                    CostCooldownText = FindChildComponent<Text>(itemObj.transform, "CostCooldown"),
                    CardTitleText = FindChildComponent<Text>(itemObj.transform, "CardTitle"),
                    TargetRangeText = FindChildComponent<Text>(itemObj.transform, "TargetRange"),
                    DescriptionText = FindChildComponent<Text>(itemObj.transform, "Description"),
                    HasInitializedArtworkLayout = false
                };
                CardLibraryItems.Add(newSlot);
            }
        }

        private static T FindChildComponent<T>(Transform parent, string childName) where T : Component
        {
            if (parent == null) return null;
            Transform child = parent.Find(childName);
            return child != null ? child.GetComponent<T>() : null;
        }

        private void EnsureCardLibraryHeaderHint()
        {
            if (CardLibraryTitleText == null) return;

            Transform cardParent = CardLibraryTitleText.transform.parent;
            SetRectAnchorsAbsolute(CardLibraryTitleText, new Vector2(0.025f, 0.91f), new Vector2(0.465f, 0.985f));
            ConfigureBestFitText(CardLibraryTitleText, 16, 26);
            CardLibraryTitleText.raycastTarget = false;

            if (cardParent == null) return;
            if (cardLibraryZoomHintText == null)
            {
                Transform existingHint = cardParent.Find("CardLibraryZoomHint");
                GameObject hintGo;
                if (existingHint != null)
                {
                    hintGo = existingHint.gameObject;
                    cardLibraryZoomHintText = hintGo.GetComponent<Text>();
                }
                else
                {
                    hintGo = new GameObject("CardLibraryZoomHint", typeof(RectTransform), typeof(Text));
                    hintGo.transform.SetParent(cardParent, false);
                    cardLibraryZoomHintText = hintGo.GetComponent<Text>();
                }
                RectTransform hrt = hintGo.GetComponent<RectTransform>();
                hrt.anchorMin = new Vector2(0.470f, 0.912f);
                hrt.anchorMax = new Vector2(0.875f, 0.982f);
                hrt.offsetMin = Vector2.zero;
                hrt.offsetMax = Vector2.zero;
            }

            if (cardLibraryZoomHintText != null)
            {
                cardLibraryZoomHintText.font = ResolveMenuFont();
                cardLibraryZoomHintText.fontSize = 17;
                cardLibraryZoomHintText.fontStyle = FontStyle.Normal;
                cardLibraryZoomHintText.alignment = TextAnchor.MiddleRight;
                cardLibraryZoomHintText.color = new Color(0.66f, 0.85f, 1.0f, 0.96f);
                cardLibraryZoomHintText.resizeTextForBestFit = true;
                cardLibraryZoomHintText.resizeTextMinSize = 12;
                cardLibraryZoomHintText.resizeTextMaxSize = 18;
                cardLibraryZoomHintText.horizontalOverflow = HorizontalWrapMode.Wrap;
                cardLibraryZoomHintText.verticalOverflow = VerticalWrapMode.Truncate;
                cardLibraryZoomHintText.raycastTarget = false;
                cardLibraryZoomHintText.text = "Chạm vào lá bài để phóng to xem chi tiết";
            }
        }

        private void EnsureCardLibraryThumbnails()
        {
            if (CardLibraryItems == null) return;
            for (int i = 0; i < CardLibraryItems.Count; i++)
            {
                EnsureSingleCardLibraryThumbnail(CardLibraryItems[i]);
            }
        }

        private void EnsureSingleCardLibraryThumbnail(CardLibraryItemSlot item)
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

            SetRectAnchorsAbsolute(item.OwnerAndTypeText, new Vector2(0.302f, 0.79f), new Vector2(0.655f, 0.96f));
            ConfigureBestFitText(item.OwnerAndTypeText, 13, 15);
            DisableTextRaycast(item.OwnerAndTypeText);

            SetRectAnchorsAbsolute(item.CostCooldownText, new Vector2(0.660f, 0.79f), new Vector2(0.970f, 0.96f));
            ConfigureBestFitText(item.CostCooldownText, 13, 15);
            if (item.CostCooldownText != null) item.CostCooldownText.color = new Color(1.0f, 0.88f, 0.40f, 1f);
            DisableTextRaycast(item.CostCooldownText);

            SetRectAnchorsAbsolute(item.CardTitleText, new Vector2(0.302f, 0.58f), new Vector2(0.970f, 0.79f));
            ConfigureBestFitText(item.CardTitleText, 15, 20);
            if (item.CardTitleText != null)
            {
                item.CardTitleText.fontStyle = FontStyle.Bold;
                item.CardTitleText.color = Color.white;
            }
            DisableTextRaycast(item.CardTitleText);

            SetRectAnchorsAbsolute(item.TargetRangeText, new Vector2(0.302f, 0.44f), new Vector2(0.970f, 0.58f));
            ConfigureBestFitText(item.TargetRangeText, 13, 15);
            if (item.TargetRangeText != null) item.TargetRangeText.color = new Color(0.62f, 0.88f, 1.0f, 1f);
            DisableTextRaycast(item.TargetRangeText);

            SetRectAnchorsAbsolute(item.DescriptionText, new Vector2(0.302f, 0.04f), new Vector2(0.970f, 0.44f));
            ConfigureBestFitText(item.DescriptionText, 13, 15);
            if (item.DescriptionText != null) item.DescriptionText.color = new Color(0.91f, 0.95f, 1.0f, 1f);
            DisableTextRaycast(item.DescriptionText);

            if (item.TypeAccentBar != null) item.TypeAccentBar.raycastTarget = false;

            Image rootBg = item.BackgroundImage != null ? item.BackgroundImage : item.RootObject.GetComponent<Image>();
            if (rootBg != null) rootBg.raycastTarget = true;

            Button clickBtn = item.RootObject.GetComponent<Button>() ?? item.RootObject.AddComponent<Button>();
            if (rootBg != null) clickBtn.targetGraphic = rootBg;
            ConfigureInteractiveCardButtonColors(clickBtn);
            clickBtn.onClick.RemoveAllListeners();
            CardLibraryItemSlot capturedItem = item;
            clickBtn.onClick.AddListener(() =>
            {
                if (capturedItem != null && librarySlotEntries.TryGetValue(capturedItem, out CardCatalogEntry entry) && entry != null)
                {
                    OpenCardDetailZoom(entry);
                }
            });
            item.ClickButton = clickBtn;
        }

        private static void DisableTextRaycast(Text txt)
        {
            if (txt != null) txt.raycastTarget = false;
        }

        private static void ConfigureInteractiveCardButtonColors(Button btn)
        {
            if (btn == null) return;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.14f, 1.20f, 1f);
            cb.pressedColor = new Color(0.84f, 0.90f, 0.98f, 1f);
            cb.selectedColor = Color.white;
            btn.colors = cb;
        }

        private void EnsureCardDetailZoomModalBuilt()
        {
            if (cardDetailZoomModal != null) return;

            Transform safeRoot = ResolveSafeContainer();
            if (safeRoot == null) return;

            Transform existing = safeRoot.Find("CardDetailZoomModal");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            Font uiFont = ResolveMenuFont();

            // 1. Root container + Nền mờ toàn màn hình là sibling phía sau khung Zoom
            //    (bấm ra vùng trống bên ngoài đóng Popup ngay; bấm vào bên trong khung Zoom không bị đóng nhầm)
            GameObject modalGo = new GameObject("CardDetailZoomModal", typeof(RectTransform));
            modalGo.transform.SetParent(safeRoot, false);
            RectTransform modalRt = modalGo.GetComponent<RectTransform>();
            modalRt.anchorMin = Vector2.zero;
            modalRt.anchorMax = Vector2.one;
            modalRt.offsetMin = Vector2.zero;
            modalRt.offsetMax = Vector2.zero;

            GameObject backdropGo = new GameObject("BackdropCloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            backdropGo.transform.SetParent(modalGo.transform, false);
            RectTransform backdropRt = backdropGo.GetComponent<RectTransform>();
            backdropRt.anchorMin = Vector2.zero;
            backdropRt.anchorMax = Vector2.one;
            backdropRt.offsetMin = Vector2.zero;
            backdropRt.offsetMax = Vector2.zero;

            Image backdropImg = backdropGo.GetComponent<Image>();
            backdropImg.color = AureliaGraphicsUpgrader.ColorBackdropModal;
            backdropImg.raycastTarget = true;

            Button backdropBtn = backdropGo.GetComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(CloseCardDetailZoom);

            // 2. Khung thẻ phóng to giữa màn hình (anchor 0.14..0.86, 0.10..0.90)
            GameObject panelGo = new GameObject("ZoomCardPanel", typeof(RectTransform), typeof(Image), typeof(Outline));
            panelGo.transform.SetParent(modalGo.transform, false);
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.14f, 0.10f);
            panelRt.anchorMax = new Vector2(0.86f, 0.90f);
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;

            Image panelImg = panelGo.GetComponent<Image>();
            panelImg.color = new Color(0.047f, 0.071f, 0.125f, 0.99f); // #0C1220, alpha 0.99
            panelImg.raycastTarget = true;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(panelImg, DarkFantasyFrameStyle.ObsidianPanel, true);

            Outline panelOutline = panelGo.GetComponent<Outline>();
            panelOutline.effectColor = new Color(0.90f, 0.74f, 0.34f, 0.72f);
            panelOutline.effectDistance = new Vector2(2.2f, -2.2f);

            // 3. Cột Trái (x: 0.03..0.41, y: 0.06..0.92): Khung Artwork phóng lớn có viền màu loại thẻ
            GameObject artFrameGo = new GameObject("ZoomArtworkFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
            artFrameGo.transform.SetParent(panelGo.transform, false);
            RectTransform artFrameRt = artFrameGo.GetComponent<RectTransform>();
            artFrameRt.anchorMin = new Vector2(0.03f, 0.06f);
            artFrameRt.anchorMax = new Vector2(0.41f, 0.92f);
            artFrameRt.offsetMin = Vector2.zero;
            artFrameRt.offsetMax = Vector2.zero;

            Image artFrameImg = artFrameGo.GetComponent<Image>();
            artFrameImg.color = new Color(0.025f, 0.039f, 0.075f, 0.98f);
            artFrameImg.raycastTarget = false;

            zoomArtworkOutline = artFrameGo.GetComponent<Outline>();
            zoomArtworkOutline.effectColor = new Color(0.36f, 0.68f, 1.0f, 0.95f);
            zoomArtworkOutline.effectDistance = new Vector2(3f, -3f);

            GameObject artImgGo = new GameObject("ZoomArtworkImage", typeof(RectTransform), typeof(Image));
            artImgGo.transform.SetParent(artFrameGo.transform, false);
            RectTransform artImgRt = artImgGo.GetComponent<RectTransform>();
            artImgRt.anchorMin = new Vector2(0.04f, 0.04f);
            artImgRt.anchorMax = new Vector2(0.96f, 0.96f);
            artImgRt.offsetMin = Vector2.zero;
            artImgRt.offsetMax = Vector2.zero;

            zoomArtworkImage = artImgGo.GetComponent<Image>();
            zoomArtworkImage.preserveAspect = true;
            zoomArtworkImage.color = Color.white;
            zoomArtworkImage.raycastTarget = false;

            // 4. Cột Phải (x: 0.44..0.95): Tag, Tên lá bài, 3 Pill thông số, Mô tả, Biến hình vị trí
            zoomTagText = CreateZoomText(
                "ZoomTagText", panelGo.transform, uiFont,
                new Vector2(0.44f, 0.86f), new Vector2(0.90f, 0.94f),
                18, 16, 20, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Color(0.55f, 0.84f, 1.0f, 1f));

            zoomTitleText = CreateZoomText(
                "ZoomTitleText", panelGo.transform, uiFont,
                new Vector2(0.44f, 0.725f), new Vector2(0.90f, 0.855f),
                30, 24, 34, FontStyle.Bold, TextAnchor.MiddleLeft,
                Color.white);
            Outline titleOutline = zoomTitleText.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0f, 0f, 0f, 0.96f);
            titleOutline.effectDistance = new Vector2(2f, -2f);

            // Hàng 3 Pill thông số (Cost AP, Hồi chiêu, Tầm đánh)
            zoomCostPillText = CreateZoomStatPill(
                "ZoomCostPill", panelGo.transform, uiFont,
                new Vector2(0.440f, 0.61f), new Vector2(0.590f, 0.71f),
                new Color(1.0f, 0.878f, 0.40f, 1f));

            zoomCdPillText = CreateZoomStatPill(
                "ZoomCdPill", panelGo.transform, uiFont,
                new Vector2(0.602f, 0.61f), new Vector2(0.758f, 0.71f),
                new Color(1.0f, 0.878f, 0.40f, 1f));

            zoomRangePillText = CreateZoomStatPill(
                "ZoomRangePill", panelGo.transform, uiFont,
                new Vector2(0.770f, 0.61f), new Vector2(0.950f, 0.71f),
                new Color(0.478f, 0.910f, 1.0f, 1f));

            // Khung Mô tả chi tiết đầy đủ (#070B14)
            GameObject descBoxGo = new GameObject("ZoomDescBox", typeof(RectTransform), typeof(Image), typeof(Outline));
            descBoxGo.transform.SetParent(panelGo.transform, false);
            zoomDescBoxRt = descBoxGo.GetComponent<RectTransform>();
            zoomDescBoxRt.anchorMin = new Vector2(0.44f, 0.34f);
            zoomDescBoxRt.anchorMax = new Vector2(0.95f, 0.585f);
            zoomDescBoxRt.offsetMin = Vector2.zero;
            zoomDescBoxRt.offsetMax = Vector2.zero;

            Image descBg = descBoxGo.GetComponent<Image>();
            descBg.color = new Color(0.027f, 0.043f, 0.078f, 1f); // #070B14
            descBg.raycastTarget = false;

            Outline descOutline = descBoxGo.GetComponent<Outline>();
            descOutline.effectColor = new Color(0.24f, 0.36f, 0.56f, 0.65f);
            descOutline.effectDistance = new Vector2(1.4f, -1.4f);

            Text descHeader = CreateZoomText(
                "ZoomDescHeader", descBoxGo.transform, uiFont,
                new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.95f),
                16, 14, 17, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Color(0.478f, 0.910f, 1.0f, 1f));
            descHeader.text = "MÔ TẢ KỸ NĂNG";
            zoomDescHeaderRt = descHeader.rectTransform;

            zoomDescText = CreateZoomText(
                "ZoomDescText", descBoxGo.transform, uiFont,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.79f),
                22, 18, 24, FontStyle.Normal, TextAnchor.UpperLeft,
                new Color(0.949f, 0.965f, 0.988f, 1f)); // #F2F6FC
            zoomDescText.lineSpacing = 1.15f;
            zoomDescBodyRt = zoomDescText.rectTransform;

            // Khung Biến hình vị trí (#1B140A — chỉ bật cho 5 lá có biến hình)
            GameObject stanceBoxGo = new GameObject("ZoomStanceBox", typeof(RectTransform), typeof(Image), typeof(Outline));
            stanceBoxGo.transform.SetParent(panelGo.transform, false);
            RectTransform stanceRt = stanceBoxGo.GetComponent<RectTransform>();
            stanceRt.anchorMin = new Vector2(0.44f, 0.06f);
            stanceRt.anchorMax = new Vector2(0.95f, 0.315f);
            stanceRt.offsetMin = Vector2.zero;
            stanceRt.offsetMax = Vector2.zero;

            Image stanceBg = stanceBoxGo.GetComponent<Image>();
            stanceBg.color = new Color(0.106f, 0.078f, 0.039f, 1f); // #1B140A
            stanceBg.raycastTarget = false;

            Outline stanceOutline = stanceBoxGo.GetComponent<Outline>();
            stanceOutline.effectColor = new Color(0.95f, 0.66f, 0.22f, 0.82f);
            stanceOutline.effectDistance = new Vector2(1.5f, -1.5f);

            Text stanceHeader = CreateZoomText(
                "ZoomStanceHeader", stanceBoxGo.transform, uiFont,
                new Vector2(0.04f, 0.77f), new Vector2(0.96f, 0.95f),
                16, 14, 17, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Color(1.0f, 0.68f, 0.22f, 1f));
            stanceHeader.text = "BIẾN HÌNH THEO VỊ TRÍ";

            zoomStanceText = CreateZoomText(
                "ZoomStanceText", stanceBoxGo.transform, uiFont,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.76f),
                17, 15, 19, FontStyle.Normal, TextAnchor.UpperLeft,
                new Color(1.0f, 0.824f, 0.490f, 1f)); // #FFD27D
            zoomStanceText.lineSpacing = 1.12f;

            zoomStanceBox = stanceBoxGo;
            zoomStanceBox.SetActive(false);

            // 5. Nút đóng ASCII 'X' góc trên bên phải khung zoom (anchor 0.915..0.985, 0.875..0.975)
            GameObject closeGo = new GameObject("ZoomCloseButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            closeGo.transform.SetParent(panelGo.transform, false);
            RectTransform closeRt = closeGo.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(0.915f, 0.875f);
            closeRt.anchorMax = new Vector2(0.985f, 0.975f);
            closeRt.offsetMin = Vector2.zero;
            closeRt.offsetMax = Vector2.zero;

            Image closeBg = closeGo.GetComponent<Image>();
            closeBg.color = new Color(0.561f, 0.176f, 0.212f, 1f); // #8F2D36
            closeBg.raycastTarget = true;

            Outline closeOutline = closeGo.GetComponent<Outline>();
            closeOutline.effectColor = new Color(0.761f, 0.357f, 0.392f, 0.85f); // #C25B64
            closeOutline.effectDistance = new Vector2(1.5f, -1.5f);

            Button closeBtn = closeGo.GetComponent<Button>();
            closeBtn.targetGraphic = closeBg;
            closeBtn.onClick.AddListener(CloseCardDetailZoom);

            GameObject closeLblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            closeLblGo.transform.SetParent(closeGo.transform, false);
            RectTransform closeLblRt = closeLblGo.GetComponent<RectTransform>();
            closeLblRt.anchorMin = Vector2.zero;
            closeLblRt.anchorMax = Vector2.one;
            closeLblRt.offsetMin = Vector2.zero;
            closeLblRt.offsetMax = Vector2.zero;

            Text closeLbl = closeLblGo.GetComponent<Text>();
            closeLbl.font = uiFont;
            closeLbl.text = "X";
            closeLbl.fontSize = 22;
            closeLbl.fontStyle = FontStyle.Bold;
            closeLbl.color = AureliaGraphicsUpgrader.ColorTextOnDanger;
            closeLbl.alignment = TextAnchor.MiddleCenter;
            closeLbl.raycastTarget = false;

            cardDetailZoomModal = modalGo;
            cardDetailZoomModal.SetActive(false);
        }

        private static Text CreateZoomText(
            string name,
            Transform parent,
            Font font,
            Vector2 aMin,
            Vector2 aMax,
            int fontSize,
            int minFit,
            int maxFit,
            FontStyle style,
            TextAnchor align,
            Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minFit;
            txt.resizeTextMaxSize = maxFit;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;
            return txt;
        }

        private static Text CreateZoomStatPill(
            string name,
            Transform parent,
            Font font,
            Vector2 aMin,
            Vector2 aMax,
            Color textColor)
        {
            GameObject pillGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            pillGo.transform.SetParent(parent, false);
            RectTransform prt = pillGo.GetComponent<RectTransform>();
            prt.anchorMin = aMin;
            prt.anchorMax = aMax;
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;

            Image bg = pillGo.GetComponent<Image>();
            bg.color = new Color(0.086f, 0.133f, 0.220f, 1f); // #162238
            bg.raycastTarget = false;

            Outline outline = pillGo.GetComponent<Outline>();
            outline.effectColor = new Color(0.32f, 0.48f, 0.72f, 0.65f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            Text txt = CreateZoomText(
                "Label", pillGo.transform, font,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f),
                18, 16, 21, FontStyle.Bold, TextAnchor.MiddleCenter,
                textColor);
            return txt;
        }

        private void OpenCardDetailZoom(CardCatalogEntry entry)
        {
            if (entry == null) return;
            EnsureCardDetailZoomModalBuilt();
            if (cardDetailZoomModal == null) return;

            Color accent = GetCardTypeAccentColor(entry.CardType);
            Color vividAccent = Color.Lerp(accent, Color.white, 0.16f);

            Sprite art = entry.Artwork != null
                ? entry.Artwork
                : AssetLookupBridge.ResolveCardArtwork(entry.CardId);

            if (zoomArtworkImage != null)
            {
                zoomArtworkImage.sprite = art;
                zoomArtworkImage.enabled = art != null;
                zoomArtworkImage.color = Color.white;
                zoomArtworkImage.preserveAspect = true;
            }
            if (zoomArtworkOutline != null)
            {
                zoomArtworkOutline.effectColor = vividAccent;
            }

            if (zoomTagText != null)
            {
                zoomTagText.text = $"{entry.OwnerDisplayName}  ·  {GetCardTypeLabel(entry.CardType).ToUpperInvariant()}";
                zoomTagText.color = vividAccent;
            }
            if (zoomTitleText != null)
            {
                zoomTitleText.text = entry.CardName;
            }
            if (zoomCostPillText != null)
            {
                zoomCostPillText.text = $"COST: {entry.Cost} AP";
            }
            if (zoomCdPillText != null)
            {
                zoomCdPillText.text = entry.Cooldown > 0 ? $"HỒI: {entry.Cooldown} LƯỢT" : "HỒI: 0 LƯỢT";
                zoomCdPillText.color = entry.Cooldown > 0
                    ? new Color(1.0f, 0.878f, 0.40f, 1f)
                    : new Color(0.478f, 0.910f, 1.0f, 1f);
            }
            if (zoomRangePillText != null)
            {
                zoomRangePillText.text = GetTargetRangeLabel(entry.TargetRange);
            }
            if (zoomDescText != null)
            {
                zoomDescText.text = string.IsNullOrEmpty(entry.Description)
                    ? "Không có mô tả chi tiết."
                    : entry.Description;
            }

            string stanceSummary = BuildStanceMorphSummary(entry.CardId);
            bool hasStance = !string.IsNullOrEmpty(stanceSummary);

            if (zoomStanceBox != null) zoomStanceBox.SetActive(hasStance);
            if (zoomStanceText != null && hasStance) zoomStanceText.text = stanceSummary;

            if (zoomDescBoxRt != null)
            {
                zoomDescBoxRt.anchorMin = hasStance ? new Vector2(0.44f, 0.34f) : new Vector2(0.44f, 0.06f);
                zoomDescBoxRt.anchorMax = new Vector2(0.95f, 0.585f);
                zoomDescBoxRt.offsetMin = Vector2.zero;
                zoomDescBoxRt.offsetMax = Vector2.zero;
            }
            if (zoomDescHeaderRt != null)
            {
                zoomDescHeaderRt.anchorMin = hasStance ? new Vector2(0.04f, 0.80f) : new Vector2(0.04f, 0.87f);
                zoomDescHeaderRt.anchorMax = new Vector2(0.96f, 0.96f);
                zoomDescHeaderRt.offsetMin = Vector2.zero;
                zoomDescHeaderRt.offsetMax = Vector2.zero;
            }
            if (zoomDescBodyRt != null)
            {
                zoomDescBodyRt.anchorMin = new Vector2(0.04f, 0.06f);
                zoomDescBodyRt.anchorMax = hasStance ? new Vector2(0.96f, 0.79f) : new Vector2(0.96f, 0.85f);
                zoomDescBodyRt.offsetMin = Vector2.zero;
                zoomDescBodyRt.offsetMax = Vector2.zero;
            }

            cardDetailZoomModal.SetActive(true);
            cardDetailZoomModal.transform.SetAsLastSibling();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.CardSelect);
            RefreshModeBarVisibility();
        }

        private void CloseCardDetailZoom()
        {
            if (cardDetailZoomModal != null && cardDetailZoomModal.activeSelf)
            {
                cardDetailZoomModal.SetActive(false);
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
                RefreshModeBarVisibility();
            }
        }

        private static string BuildStanceMorphSummary(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return string.Empty;

            BattleRulesConfig enhanced = BattleRulesConfig.CreateEnhanced();
            UnitState frontlineUnit = new UnitState { OwnerSide = TeamSide.Player, BoardSide = TeamSide.Player, Row = 0, Col = 1 };
            UnitState backlineUnit = new UnitState { OwnerSide = TeamSide.Player, BoardSide = TeamSide.Player, Row = 1, Col = 1 };
            UnitState invadingUnit = new UnitState { OwnerSide = TeamSide.Player, BoardSide = TeamSide.Enemy, Row = 0, Col = 1 };

            if (string.Equals(cardId, "CARD_PALADIN_BASIC", StringComparison.OrdinalIgnoreCase))
            {
                var front = CardDefinitions.GetDynamicCardDisplay(cardId, frontlineUnit, enhanced);
                var back = CardDefinitions.GetDynamicCardDisplay(cardId, backlineUnit, enhanced);
                return $"- {front.StanceTag}: {front.DisplayDescription}\n- {back.StanceTag} ({back.DisplayName}): {back.DisplayDescription}";
            }

            if (string.Equals(cardId, "CARD_SNIPER_BASIC", StringComparison.OrdinalIgnoreCase))
            {
                var back = CardDefinitions.GetDynamicCardDisplay(cardId, backlineUnit, enhanced);
                var front = CardDefinitions.GetDynamicCardDisplay(cardId, frontlineUnit, enhanced);
                return $"- {back.StanceTag} ({back.DisplayName}): {back.DisplayDescription}\n- {front.StanceTag} ({front.DisplayName}): {front.DisplayDescription}";
            }

            if (string.Equals(cardId, "CARD_ASSASSIN_SKILL", StringComparison.OrdinalIgnoreCase))
            {
                var std = CardDefinitions.GetDynamicCardDisplay(cardId, frontlineUnit, enhanced);
                var inv = CardDefinitions.GetDynamicCardDisplay(cardId, invadingUnit, enhanced);
                return $"- {std.StanceTag}: {std.DisplayDescription}\n- {inv.StanceTag} ({inv.DisplayName}): {inv.DisplayDescription}";
            }

            if (string.Equals(cardId, "CARD_MAGE_BASIC", StringComparison.OrdinalIgnoreCase))
            {
                var back = CardDefinitions.GetDynamicCardDisplay(cardId, backlineUnit, enhanced);
                var inv = CardDefinitions.GetDynamicCardDisplay(cardId, invadingUnit, enhanced);
                return $"- {back.StanceTag}: {back.DisplayDescription}\n- {inv.StanceTag} ({inv.DisplayName}): {inv.DisplayDescription}";
            }

            if (string.Equals(cardId, "CARD_GOLEM_BASIC", StringComparison.OrdinalIgnoreCase))
            {
                var front = CardDefinitions.GetDynamicCardDisplay(cardId, frontlineUnit, enhanced);
                var inv = CardDefinitions.GetDynamicCardDisplay(cardId, invadingUnit, enhanced);
                return $"- {front.StanceTag}: {front.DisplayDescription}\n- {inv.StanceTag} ({inv.DisplayName}): {inv.DisplayDescription}";
            }

            return string.Empty;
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
            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 16);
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
                        pill.Bg.color = isSelected ? ColorTabActive : ColorTabInactive;
                    }
                    if (pill.Label != null)
                    {
                        pill.Label.color = isSelected ? AureliaGraphicsUpgrader.ColorTextOnPrimary : AureliaGraphicsUpgrader.ColorTextOnSecondary;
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

        private GameObject sellHeroConfirmPopup;
        private Text sellHeroConfirmBodyText;
        private Button sellHeroConfirmOkBtn;
        private Button sellHeroConfirmCancelBtn;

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
            ShowSellHeroConfirmPopup(heroToSell, refundGold);
        }

        private void ShowSellHeroConfirmPopup(CharacterStats heroToSell, int refundGold)
        {
            if (heroToSell == null) return;
            EnsureSellHeroConfirmPopup();

            string heroName = !string.IsNullOrEmpty(heroToSell.CharacterName) ? heroToSell.CharacterName : heroToSell.name;
            if (sellHeroConfirmBodyText != null)
            {
                sellHeroConfirmBodyText.text =
                    $"Bạn có chắc chắn muốn bán tướng [{heroName}] không?\n" +
                    $"Bạn sẽ nhận lại +{refundGold:N0} Vàng.\n" +
                    "Thao tác này không thể hoàn tác.";
            }

            if (sellHeroConfirmOkBtn != null)
            {
                sellHeroConfirmOkBtn.onClick.RemoveAllListeners();
                sellHeroConfirmOkBtn.onClick.AddListener(() =>
                {
                    if (sellHeroConfirmPopup != null) sellHeroConfirmPopup.SetActive(false);
                    ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
                    ExecuteSellHero(heroToSell, refundGold);
                });
            }

            if (sellHeroConfirmCancelBtn != null)
            {
                sellHeroConfirmCancelBtn.onClick.RemoveAllListeners();
                sellHeroConfirmCancelBtn.onClick.AddListener(() =>
                {
                    if (sellHeroConfirmPopup != null) sellHeroConfirmPopup.SetActive(false);
                    ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
                });
            }

            if (sellHeroConfirmPopup != null)
            {
                sellHeroConfirmPopup.SetActive(true);
                sellHeroConfirmPopup.transform.SetAsLastSibling();
            }
        }

        private void EnsureSellHeroConfirmPopup()
        {
            if (sellHeroConfirmPopup != null) return;

            Transform parent = transform.Find("SafeAreaContainer")
                ?? transform.Find("SafeAreaRoot")
                ?? transform;

            Font font = (GameTitleText != null && GameTitleText.font != null)
                ? GameTitleText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            sellHeroConfirmPopup = new GameObject("SellHeroConfirmPopup", typeof(RectTransform), typeof(Image));
            sellHeroConfirmPopup.transform.SetParent(parent, false);
            RectTransform rt = sellHeroConfirmPopup.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image dim = sellHeroConfirmPopup.GetComponent<Image>();
            dim.color = AureliaGraphicsUpgrader.ColorBackdropModal;
            dim.raycastTarget = true;

            GameObject dialog = new GameObject("ConfirmDialog", typeof(RectTransform), typeof(Image));
            dialog.transform.SetParent(sellHeroConfirmPopup.transform, false);
            RectTransform drt = dialog.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.5f, 0.5f);
            drt.anchorMax = new Vector2(0.5f, 0.5f);
            drt.sizeDelta = new Vector2(520f, 300f);
            Image dbg = dialog.GetComponent<Image>();
            dbg.color = new Color(0.08f, 0.11f, 0.17f, 1f);
            dbg.raycastTarget = true;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(dbg, DarkFantasyFrameStyle.ObsidianPanel, true);

            // Title
            GameObject titleGo = new GameObject("ConfirmTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(dialog.transform, false);
            RectTransform trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.06f, 0.72f);
            trt.anchorMax = new Vector2(0.94f, 0.92f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            Text titleTxt = titleGo.GetComponent<Text>();
            titleTxt.font = font;
            titleTxt.fontSize = 23;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.color = new Color(1f, 0.80f, 0.28f, 1f);
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.raycastTarget = false;
            titleTxt.text = "XÁC NHẬN BÁN TƯỚNG";

            // Body
            GameObject bodyGo = new GameObject("ConfirmBody", typeof(RectTransform), typeof(Text));
            bodyGo.transform.SetParent(dialog.transform, false);
            RectTransform brt = bodyGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.07f, 0.30f);
            brt.anchorMax = new Vector2(0.93f, 0.70f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            sellHeroConfirmBodyText = bodyGo.GetComponent<Text>();
            sellHeroConfirmBodyText.font = font;
            sellHeroConfirmBodyText.fontSize = 17;
            sellHeroConfirmBodyText.color = new Color(0.92f, 0.95f, 1f, 1f);
            sellHeroConfirmBodyText.alignment = TextAnchor.MiddleCenter;
            sellHeroConfirmBodyText.raycastTarget = false;

            // Nút HỦY
            sellHeroConfirmCancelBtn = CreateConfirmDialogButton(
                dialog.transform, "CancelSellBtn", "HỦY", font, ButtonTone.Secondary,
                new Vector2(0.09f, 0.08f), new Vector2(0.46f, 0.24f));

            // Nút XÁC NHẬN BÁN
            sellHeroConfirmOkBtn = CreateConfirmDialogButton(
                dialog.transform, "ConfirmSellBtn", "XÁC NHẬN BÁN", font, ButtonTone.Danger,
                new Vector2(0.54f, 0.08f), new Vector2(0.91f, 0.24f));

            sellHeroConfirmPopup.SetActive(false);
        }

        private static Button CreateConfirmDialogButton(Transform parent, string name, string label, Font font, ButtonTone tone,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.raycastTarget = true;

            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(go.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            Text txt = lblGo.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = 15;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            txt.text = label;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.interactable = true;
            AureliaGraphicsUpgrader.ApplyButtonTheme(btn, tone);
            return btn;
        }

        private void ExecuteSellHero(CharacterStats heroToSell, int refundGold)
        {
            if (heroToSell == null || OwnedHeroes == null || OwnedHeroes.Count <= 1) return;
            int idx = OwnedHeroes.IndexOf(heroToSell);
            if (idx < 0) return;

            string heroName = heroToSell.CharacterName;
            string heroId = !string.IsNullOrEmpty(heroToSell.CharacterID) ? heroToSell.CharacterID : heroToSell.name;
            OwnedHeroes.RemoveAt(idx);
            PlayerSaveDataDto save = JsonSaveService.Load();
            save.UnlockedHeroIds.Remove(heroId);
            JsonSaveService.Save(save);
            AddCurrency(refundGold, 0);

            selectedHeroIndex = Mathf.Clamp(selectedHeroIndex, 0, OwnedHeroes.Count - 1);
            RefreshHeroRosterList();
            SelectHeroAt(selectedHeroIndex);
            SyncShowcaseHeroArtwork();
            BuildCardCatalog();
            EnsureCardLibrarySlotCapacity(cachedCatalog.Count);
            EnsureCardLibraryThumbnails();
            RefreshMainActionCounts();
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
            HashSet<string> addedCardIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddHeroCardsToCatalog(OwnedHeroes, addedCardIds);
            AddHeroCardsToCatalog(allHeroTemplates, addedCardIds);

            // Bổ sung đủ 3 lá bài của Tướng thứ 6 (Vua Krag'thar / GoblinKingAlly) để Thư Viện đạt trọn 22/22 lá
            string[] goblinKingCardIds =
            {
                "CARD_GOBLINKING_BASIC",
                "CARD_GOBLINKING_SKILL",
                "CARD_GOBLINKING_ULT"
            };
            for (int i = 0; i < goblinKingCardIds.Length; i++)
            {
                string cid = goblinKingCardIds[i];
                if (addedCardIds.Contains(cid)) continue;
                CardDefinition def = GameCatalog.GetCard(cid);
                if (def == null) continue;
                addedCardIds.Add(cid);
                cachedCatalog.Add(CreateEntryFromDomainCard(FilterGoblinKing, "VUA KRAG'THAR", def));
            }

            for (int i = 0; i < TacticalCardsLibrary.Count; i++)
            {
                CardData tacCard = TacticalCardsLibrary[i];
                if (tacCard == null) continue;
                if (!string.IsNullOrEmpty(tacCard.CardID) && !addedCardIds.Add(tacCard.CardID)) continue;
                cachedCatalog.Add(CreateEntryFromCardData(FilterTactical, "PHỤ TRỢ", tacCard));
            }
        }

        private void AddHeroCardsToCatalog(List<CharacterStats> heroes, HashSet<string> addedCardIds)
        {
            if (heroes == null) return;
            for (int i = 0; i < heroes.Count; i++)
            {
                CharacterStats hero = heroes[i];
                if (hero == null || hero.Cards == null) continue;

                string ownerKey = ResolveHeroFilterKey(hero);
                string shortName = GetShortHeroName(hero.CharacterName);

                for (int c = 0; c < hero.Cards.Count; c++)
                {
                    CardData card = hero.Cards[c];
                    if (card == null) continue;
                    if (!string.IsNullOrEmpty(card.CardID) && !addedCardIds.Add(card.CardID)) continue;
                    cachedCatalog.Add(CreateEntryFromCardData(ownerKey, shortName.ToUpperInvariant(), card));
                }
            }
        }

        private static CardCatalogEntry CreateEntryFromCardData(string ownerKey, string ownerDisplayName, CardData card)
        {
            string cardId = card != null ? (card.CardID ?? string.Empty) : string.Empty;
            CardDefinition coreDef = !string.IsNullOrEmpty(cardId) ? GameCatalog.GetCard(cardId) : null;
            string desc = (card != null && !string.IsNullOrWhiteSpace(card.Description))
                ? card.Description
                : (coreDef != null ? coreDef.Description : string.Empty);

            Sprite art = (card != null && card.CardArtwork != null)
                ? card.CardArtwork
                : AssetLookupBridge.ResolveCardArtwork(cardId);

            return new CardCatalogEntry
            {
                OwnerKey = ownerKey,
                OwnerDisplayName = ownerDisplayName,
                CardId = cardId,
                CardName = card != null ? card.CardName : (coreDef != null ? coreDef.CardName : string.Empty),
                CardType = card != null ? card.CardType : (coreDef != null ? ConvertDomainCardType(coreDef.CardType) : CardType.BasicAttack),
                TargetRange = card != null ? card.TargetRange : (coreDef != null ? ConvertDomainTargetRange(coreDef.TargetRange) : TargetRange.SingleFrontline),
                Cost = card != null ? card.CardCost : (coreDef != null ? coreDef.Cost : 0),
                Cooldown = card != null ? card.Cooldown : (coreDef != null ? coreDef.Cooldown : 0),
                Description = desc,
                Artwork = art
            };
        }

        private static CardCatalogEntry CreateEntryFromDomainCard(string ownerKey, string ownerDisplayName, CardDefinition def)
        {
            return new CardCatalogEntry
            {
                OwnerKey = ownerKey,
                OwnerDisplayName = ownerDisplayName,
                CardId = def.CardId ?? string.Empty,
                CardName = def.CardName ?? string.Empty,
                CardType = ConvertDomainCardType(def.CardType),
                TargetRange = ConvertDomainTargetRange(def.TargetRange),
                Cost = def.Cost,
                Cooldown = def.Cooldown,
                Description = def.Description ?? string.Empty,
                Artwork = AssetLookupBridge.ResolveCardArtwork(def.CardId)
            };
        }

        private static CardType ConvertDomainCardType(DomainCardType domainType)
        {
            return domainType switch
            {
                DomainCardType.BasicAttack => CardType.BasicAttack,
                DomainCardType.Skill => CardType.Skill,
                DomainCardType.Ultimate => CardType.Ultimate,
                DomainCardType.Tactical => CardType.Tactical,
                _ => CardType.BasicAttack
            };
        }

        private static TargetRange ConvertDomainTargetRange(DomainTargetRange domainRange)
        {
            return domainRange switch
            {
                DomainTargetRange.SingleFrontline => TargetRange.SingleFrontline,
                DomainTargetRange.PierceColumn => TargetRange.PierceColumn,
                DomainTargetRange.BlastRow => TargetRange.BlastRow,
                DomainTargetRange.AnyAlly => TargetRange.AnyAlly,
                DomainTargetRange.AllAllies => TargetRange.AllAllies,
                DomainTargetRange.Self => TargetRange.Self,
                DomainTargetRange.AllEnemies => TargetRange.AllEnemies,
                _ => TargetRange.SingleFrontline
            };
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
                || (cardDetailZoomModal != null && cardDetailZoomModal.activeSelf)
                || (inventoryUI != null && inventoryUI.IsOpen)
                || (storyOnlineHub != null && storyOnlineHub.HasOpenSubModal());

            storyOnlineHub?.SetModeBarVisible(!anyOpen);
        }

        public void CloseAllModals()
        {
            EnsureFeatureModalReferences();
            storyOnlineHub?.CloseSubModals();
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.CloseInventory();
            if (cardDetailZoomModal != null) cardDetailZoomModal.SetActive(false);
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
            EnsureCardLibrarySlotCapacity(cachedCatalog.Count);
            EnsureCardLibraryThumbnails();
            EnsureCardLibraryHeaderHint();
            RefreshMainActionCounts();
            RefreshFilterTabLabels();
            ApplyCardFilter(FilterAll);
        }

        public void OnOpenGuideClicked()
        {
            OpenSingleModal(GuideModal);
        }

        private Button changePasswordInAudioBtn;
        private Button linkGmailInAudioBtn;

        public void OnOpenAudioSettingsClicked()
        {
            RefreshAudioUI();
            OpenSingleModal(AudioModal);
            EnsureChangePasswordButtonInAudioModal();
        }

        private void EnsureChangePasswordButtonInAudioModal()
        {
            if (AudioCloseButton == null || AudioCloseButton.transform.parent == null) return;

            Transform parent = AudioCloseButton.transform.parent;
            RectTransform closeRt = AudioCloseButton.GetComponent<RectTransform>();
            Font font = (GameTitleText != null && GameTitleText.font != null)
                ? GameTitleText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (changePasswordInAudioBtn == null)
            {
                changePasswordInAudioBtn = CreateAudioModalActionButton(
                    parent, closeRt, "ChangePasswordBtn", "ĐỔI MẬT KHẨU", font, 1,
                    () => ChangePasswordModalUI.Show());
            }

            if (linkGmailInAudioBtn == null)
            {
                linkGmailInAudioBtn = CreateAudioModalActionButton(
                    parent, closeRt, "LinkGmailBtn", "LIÊN KẾT GMAIL", font, 2,
                    () => LinkGmailModalUI.Show());
            }

            bool isPasswordAccount = SupabaseAuthService.IsPasswordAccount;
            changePasswordInAudioBtn.gameObject.SetActive(isPasswordAccount);
            linkGmailInAudioBtn.gameObject.SetActive(isPasswordAccount);
        }

        private static Button CreateAudioModalActionButton(
            Transform parent, RectTransform closeRt, string objName, string labelText,
            Font font, int stackIndexAboveClose, Action onClick)
        {
            GameObject btnGo = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            if (closeRt != null)
            {
                rt.anchorMin = closeRt.anchorMin;
                rt.anchorMax = closeRt.anchorMax;
                rt.pivot = closeRt.pivot;
                rt.sizeDelta = new Vector2(Mathf.Max(180f, closeRt.sizeDelta.x), Mathf.Max(38f, closeRt.sizeDelta.y));
                rt.anchoredPosition = closeRt.anchoredPosition + new Vector2(0f, (rt.sizeDelta.y + 10f) * stackIndexAboveClose);
            }

            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(btnGo.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            Text lbl = lblGo.GetComponent<Text>();
            lbl.font = font;
            lbl.fontSize = 15;
            lbl.fontStyle = FontStyle.Bold;
            lbl.color = Color.white;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.raycastTarget = false;
            lbl.text = labelText;

            Button btn = btnGo.GetComponent<Button>();
            AureliaGraphicsUpgrader.ApplyButtonTheme(btn, ButtonTone.Secondary);
            btn.onClick.AddListener(() =>
            {
                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
                onClick?.Invoke();
            });
            return btn;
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
                if (!hasCard)
                {
                    heroSkillSlotEntries.Remove(skillSlot);
                    continue;
                }

                CardData card = hero.Cards[i];
                EnsureSingleHeroSkillThumbnail(skillSlot);
                heroSkillSlotEntries[skillSlot] = CreateEntryFromCardData(
                    ResolveHeroFilterKey(hero),
                    GetShortHeroName(hero.CharacterName).ToUpperInvariant(),
                    card);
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
            AureliaGraphicsUpgrader.ApplyButtonTheme(setShowcaseModalBtn, isShowcase ? ButtonTone.Disabled : ButtonTone.Secondary);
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
                    tab.LabelText.color = isActive ? AureliaGraphicsUpgrader.ColorTextOnPrimary : AureliaGraphicsUpgrader.ColorTextOnSecondary;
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
                if (CardLibraryItems[i] != null)
                {
                    librarySlotEntries.Remove(CardLibraryItems[i]);
                    if (CardLibraryItems[i].RootObject != null)
                    {
                        CardLibraryItems[i].RootObject.SetActive(false);
                    }
                }
            }

            Canvas.ForceUpdateCanvases();
            if (CardLibraryScrollRect != null)
            {
                CardLibraryScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void BindCardLibraryItem(CardLibraryItemSlot item, CardCatalogEntry entry)
        {
            if (item == null || entry == null) return;

            if (item.RootObject != null) item.RootObject.SetActive(true);
            EnsureSingleCardLibraryThumbnail(item);
            librarySlotEntries[item] = entry;
            Color accent = GetCardTypeAccentColor(entry.CardType);

            Sprite art = entry.Artwork != null
                ? entry.Artwork
                : AssetLookupBridge.ResolveCardArtwork(entry.CardId);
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
                item.OwnerAndTypeText.text = $"{entry.OwnerDisplayName} • {GetCardTypeLabel(entry.CardType).ToUpperInvariant()}";
                item.OwnerAndTypeText.color = Color.Lerp(accent, Color.white, 0.14f);
            }
            if (item.CostCooldownText != null)
            {
                item.CostCooldownText.text = entry.Cooldown > 0
                    ? $"Cost {entry.Cost} AP | CD {entry.Cooldown}L"
                    : $"Cost {entry.Cost} AP | 0 CD";
            }
            if (item.CardTitleText != null) item.CardTitleText.text = entry.CardName;
            if (item.TargetRangeText != null) item.TargetRangeText.text = $"Tầm: {GetTargetRangeLabel(entry.TargetRange)}";
            if (item.DescriptionText != null) item.DescriptionText.text = entry.Description;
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

        public async void OnQuitGameClicked()
        {
            Debug.Log("[TacticalMainMenuUI] Đăng xuất tài khoản Supabase.");
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            await SupabaseAuthService.SignOutAsync();
            JsonSaveService.ClearActiveAccountSession();
            CloseAllModals();
            SetLobbyMenuVisible(false);
            ShowAuthOverlay();
        }

        private void ShowAuthOverlay()
        {
            SetLobbyMenuVisible(false);
            Transform canvasParent = ResolveAuthCanvasParent();
            AuthOverlayUI.Show(canvasParent, RefreshAllAfterAuth);
        }

        private Transform ResolveAuthCanvasParent()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) return canvas.transform;
            return transform;
        }

        private void SetLobbyMenuVisible(bool visible)
        {
            Transform safeRoot = ResolveSafeContainer();
            if (safeRoot != null && safeRoot != transform)
            {
                safeRoot.gameObject.SetActive(visible);
                return;
            }

            string[] panelNames = { "TopHeaderBar", "QuickFeaturesBar", "ShowcasePanel", "ActionPanel", "AureliaModeHubBar" };
            for (int i = 0; i < panelNames.Length; i++)
            {
                Transform panel = transform.Find(panelNames[i]);
                if (panel != null)
                {
                    panel.gameObject.SetActive(visible);
                }
            }
        }

        private void RefreshAllAfterAuth()
        {
            SetLobbyMenuVisible(true);
            if (!isLobbyInitialized)
            {
                EnsureLobbyInitialized();
                return;
            }

            PlayerSaveDataDto save = JsonSaveService.Load();
            PlayerCurrencyStore.SetCurrency(save.Gold, save.Diamonds);
            PlayerGold = save.Gold;
            PlayerDiamonds = save.Diamonds;
            SyncPersistentHeroRoster(save);
            BuildCardCatalog();
            EnsureCardLibrarySlotCapacity(cachedCatalog.Count);
            EnsureHeroSkillCardThumbnails();
            EnsureCardLibraryThumbnails();
            SyncShowcaseHeroArtwork();
            RefreshEquippedTitleDisplay();
            RefreshMainActionCounts();
            OnInventoryUpdated();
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
