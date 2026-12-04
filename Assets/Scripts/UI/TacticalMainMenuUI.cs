using System;
using System.Collections.Generic;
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

        private float masterVolume = 1.0f;
        private bool isMuted = false;
        private int selectedHeroIndex = 0;
        private string currentCardFilter = FilterAll;
        private readonly List<CardCatalogEntry> cachedCatalog = new List<CardCatalogEntry>();

        private static readonly Color ColorTabActive = new Color(0.95f, 0.68f, 0.18f, 1f);
        private static readonly Color ColorTabInactive = new Color(0.11f, 0.16f, 0.25f, 0.96f);
        private static readonly Color ColorRosterSelected = new Color(0.16f, 0.27f, 0.42f, 1f);
        private static readonly Color ColorRosterNormal = new Color(0.08f, 0.12f, 0.19f, 0.95f);

        private void Start()
        {
            PlayerGold = PlayerCurrencyStore.LoadGold();
            PlayerDiamonds = PlayerCurrencyStore.LoadDiamonds();
            EnsureFeatureModalReferences();
            LoadAudioPreferences();
            ApplyAudioSettings();
            SyncShowcaseHeroArtwork();
            SyncInitialHeroDetailArtwork();
            BuildCardCatalog();
            RefreshMainActionCounts();
            BindListeners();
            CloseAllModals();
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

        private void SyncShowcaseHeroArtwork()
        {
            if (HeroArtworkImage == null) return;

            Sprite showcaseSprite = null;
            if (OwnedHeroes != null && OwnedHeroes.Count > 0)
            {
                for (int i = 0; i < OwnedHeroes.Count; i++)
                {
                    CharacterStats hero = OwnedHeroes[i];
                    if (hero == null) continue;
                    showcaseSprite = hero.FullBody != null ? hero.FullBody : hero.Portrait;
                    if (showcaseSprite != null) break;
                }
            }

            if (showcaseSprite != null)
            {
                HeroArtworkImage.sprite = showcaseSprite;
            }
            HeroArtworkImage.preserveAspect = true;
            HeroArtworkImage.color = Color.white;
            HeroArtworkImage.enabled = (HeroArtworkImage.sprite != null);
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
            OwnedHeroes.RemoveAt(selectedHeroIndex);
            AddCurrency(refundGold, 0);

            selectedHeroIndex = Mathf.Clamp(selectedHeroIndex, 0, OwnedHeroes.Count - 1);
            RefreshHeroRosterList();
            SelectHeroAt(selectedHeroIndex);
            SyncShowcaseHeroArtwork();
            RefreshMainActionCounts();
            BuildCardCatalog();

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

        public void CloseAllModals()
        {
            EnsureFeatureModalReferences();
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
        }

        private void OpenSingleModal(GameObject modal)
        {
            CloseAllModals();
            if (modal != null)
            {
                modal.SetActive(true);
                modal.transform.SetAsLastSibling();
            }
        }

        public void OnPlayNowClicked()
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

            for (int i = 0; i < HeroSkillSlots.Length; i++)
            {
                HeroSkillCardSlot skillSlot = HeroSkillSlots[i];
                if (skillSlot == null) continue;

                bool hasCard = hero.Cards != null && i < hero.Cards.Count && hero.Cards[i] != null;
                if (skillSlot.RootObject != null) skillSlot.RootObject.SetActive(hasCard);
                if (!hasCard) continue;

                CardData card = hero.Cards[i];
                Color accent = GetCardTypeAccentColor(card.CardType);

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
            CardData card = entry.Card;
            Color accent = GetCardTypeAccentColor(card.CardType);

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
