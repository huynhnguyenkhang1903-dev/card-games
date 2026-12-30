using System;
using System.Collections;
using Aurelia.Core;
using Aurelia.Online;
using Aurelia.UnityClient;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Quản lý Xem Quảng Cáo có thưởng (0% nạp tiền thật / 0% IAP):
    /// 1. Xem QC từ Sảnh: đếm ngược 5 giây -> thưởng +500 Vàng & +20 Kim Cương (+1 Vé Gợi Ý), hồi chiêu 30 giây.
    /// 2. Xem QC nhận thêm lượt quay Vòng Quay May Mắn: đếm ngược 5 giây -> thưởng +1 Lượt Quay miễn phí, hồi chiêu 30 giây.
    /// Lưu ý: Cooldown tính bằng mốc thời gian tuyệt đối Time.realtimeSinceStartup nên vẫn đếm chuẩn ngay cả khi RewardedAdModal tắt.
    /// </summary>
    public class RewardedAdManager : MonoBehaviour
    {
        private enum RewardedAdMode
        {
            Currency = 0,
            ExtraSpin = 1,
            TacticalHint = 2
        }

        [Header("UI Elements")]
        public GameObject AdModalRoot;
        public Text AdTitleText;
        public Text AdTimerText;
        public Image AdProgressBar;
        public Text AdSponsorText;
        public Button SkipButton;
        public Button ClaimRewardButton;

        [Header("Lobby Button Indicator")]
        public Button WatchAdLobbyButton;
        public Text WatchAdLobbyButtonText;

        [Header("Settings (Rewarded Ad — 0% IAP)")]
        public int GoldRewardAmount = 500;
        public int GemRewardAmount = 20;
        public float AdDurationSeconds = 5.0f;
        public float CooldownSeconds = 30.0f;

        private bool isWatching = false;
        private float currencyCooldownEndTime = -1f;
        private float spinCooldownEndTime = -1f;
        private RewardedAdMode currentMode = RewardedAdMode.Currency;
        private TacticalMainMenuUI ownerMenu;
        private Action<int, int> onRewardGrantedCallback;
        private Action onExtraSpinGrantedCallback;
        private Text claimButtonLabel;

        private bool lobbyVisualInitialized = false;
        private int lastDisplayedCurrencyCooldownSec = -1;
        private bool lastDisplayedCurrencyReady = false;

        public bool IsWatching => isWatching;
        public float CurrencyCooldownRemaining => Mathf.Max(0f, currencyCooldownEndTime - Time.realtimeSinceStartup);
        public float SpinCooldownRemaining => Mathf.Max(0f, spinCooldownEndTime - Time.realtimeSinceStartup);
        public bool IsCurrencyOnCooldown => CurrencyCooldownRemaining > 0.01f;
        public bool IsSpinOnCooldown => SpinCooldownRemaining > 0.01f;
        public bool CanWatchCurrencyAd => !isWatching && !IsCurrencyOnCooldown;
        public bool CanWatchSpinAd => !isWatching && !IsSpinOnCooldown;

        public void SetMainMenuOwner(TacticalMainMenuUI menu)
        {
            ownerMenu = menu;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            isWatching = false;
            onExtraSpinGrantedCallback = null;
        }

        private void OnDestroy()
        {
            StopAllCoroutines();
            isWatching = false;
            onExtraSpinGrantedCallback = null;
            onRewardGrantedCallback = null;
            ownerMenu = null;
        }

        public void Initialize(Action<int, int> onRewardGranted)
        {
            onRewardGrantedCallback = onRewardGranted;

            if (GoldRewardAmount <= 0) GoldRewardAmount = 500;
            if (GemRewardAmount <= 0) GemRewardAmount = 20;
            if (AdDurationSeconds < 1.0f) AdDurationSeconds = 5.0f;
            if (CooldownSeconds < 5.0f) CooldownSeconds = 30.0f;

            LevelPlayAdsService.EnsureExists().InitializeIfNeeded();

            if (WatchAdLobbyButton != null)
            {
                WatchAdLobbyButton.gameObject.SetActive(true);
            }

            if (WatchAdLobbyButtonText != null)
            {
                AureliaGraphicsUpgrader.ApplyTypographyRange(WatchAdLobbyButtonText, 13, 16, FontStyle.Bold, false);
            }

            if (SkipButton != null)
            {
                AureliaGraphicsUpgrader.ApplyButtonTheme(SkipButton, ButtonTone.Danger);
                SkipButton.onClick.RemoveAllListeners();
                SkipButton.onClick.AddListener(CancelAd);
            }

            if (ClaimRewardButton != null)
            {
                AureliaGraphicsUpgrader.ApplyButtonTheme(ClaimRewardButton, ButtonTone.Positive);
                claimButtonLabel = ClaimRewardButton.GetComponentInChildren<Text>(true);
                ClaimRewardButton.onClick.RemoveAllListeners();
                ClaimRewardButton.onClick.AddListener(CompleteAndClaim);
            }

            if (AdModalRoot != null)
            {
                Image dim = AdModalRoot.GetComponent<Image>();
                if (dim != null) dim.color = AureliaGraphicsUpgrader.ColorBackdropModal;
                Transform dialog = AdModalRoot.transform.Find("AdDialog");
                if (dialog != null) AureliaGraphicsUpgrader.ApplyBeveledFrame(dialog.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);
                if (AdTitleText != null) AdTitleText.color = AureliaGraphicsUpgrader.ColorTextAccentBlue;
                if (AdTimerText != null) AdTimerText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
                if (AdSponsorText != null) AdSponsorText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
                AdModalRoot.SetActive(false);
            }
            RefreshLobbyButtonVisual(true);
        }

        public void OnWatchAdClicked()
        {
            WatchAdForCurrency();
        }

        public void WatchAdForCurrency()
        {
            if (!CanWatchCurrencyAd) return;

            TacticalMainMenuUI menu = ResolveOwnerMenu();
            menu?.CloseAllModals();

            currentMode = RewardedAdMode.Currency;
            onExtraSpinGrantedCallback = null;

            if (TryStartRealLevelPlayAd(RewardedAdMode.Currency, null)) return;

            if (!ActivateModalForCoroutine()) return;
            isWatching = true;
            RefreshLobbyButtonVisual(true);
            menu?.RefreshModeBarVisibility();

            StartCoroutine(RunRewardedAdCountdownRoutine(
                "XEM QUẢNG CÁO TÀI TRỢ (+500 VÀNG, +20 KC)",
                $"AURELIA: SUNSWORN — 0% NẠP TIỀN THẬT\nXem quảng cáo tài trợ {Mathf.CeilToInt(AdDurationSeconds)} giây để nhận +{GoldRewardAmount} Vàng & +{GemRewardAmount} Kim Cương!",
                $"NHẬN +{GoldRewardAmount} VÀNG & +{GemRewardAmount} KC!"));
        }

        public void WatchAdForExtraSpin(Action onSpinGranted)
        {
            if (!CanWatchSpinAd) return;

            currentMode = RewardedAdMode.ExtraSpin;
            onExtraSpinGrantedCallback = onSpinGranted;

            if (TryStartRealLevelPlayAd(RewardedAdMode.ExtraSpin, onSpinGranted)) return;

            if (!ActivateModalForCoroutine())
            {
                onExtraSpinGrantedCallback = null;
                return;
            }

            isWatching = true;
            RefreshLobbyButtonVisual(true);
            ResolveOwnerMenu()?.RefreshModeBarVisibility();

            StartCoroutine(RunRewardedAdCountdownRoutine(
                "XEM QUẢNG CÁO NHẬN +1 LƯỢT QUAY",
                $"AURELIA: SUNSWORN — 0% NẠP TIỀN THẬT\nXem quảng cáo tài trợ {Mathf.CeilToInt(AdDurationSeconds)} giây để nhận ngay +1 Lượt Quay May Mắn miễn phí!",
                "NHẬN +1 LƯỢT QUAY MIỄN PHÍ!"));
        }

        private bool TryStartRealLevelPlayAd(RewardedAdMode mode, Action spinCallback)
        {
            LevelPlayAdsService ads = LevelPlayAdsService.EnsureExists();
            if (!ads.IsPlatformSupported) return false;

            if (!ads.IsRewardedAdReady)
            {
                ads.LoadRewardedAd();
                ShowStatusNoticeModal(
                    "QUẢNG CÁO ĐANG TẢI",
                    "Hệ thống chưa tải xong quảng cáo. Vui lòng thử lại sau vài giây.");
                return true;
            }

            TacticalMainMenuUI menu = ResolveOwnerMenu();
            Action<int, int> currencyCb = onRewardGrantedCallback;
            isWatching = true;
            RefreshLobbyButtonVisual(true);
            menu?.RefreshModeBarVisibility();

            ads.ShowRewardedAd(
                onRewarded: () =>
                {
                    GrantRewardForMode(mode, spinCallback, currencyCb);
                },
                onFailed: err =>
                {
                    isWatching = false;
                    onExtraSpinGrantedCallback = null;
                    RefreshLobbyButtonVisual(true);
                    menu?.RefreshModeBarVisibility();
                    ShowStatusNoticeModal("CHƯA THỂ PHÁT QUẢNG CÁO", err);
                },
                onClosed: () =>
                {
                    isWatching = false;
                    onExtraSpinGrantedCallback = null;
                    RefreshLobbyButtonVisual(true);
                    menu?.RefreshModeBarVisibility();
                });

            return true;
        }

        private void ShowStatusNoticeModal(string title, string message)
        {
            if (!ActivateModalForCoroutine()) return;
            isWatching = false;
            onExtraSpinGrantedCallback = null;

            if (AdTitleText != null) AdTitleText.text = title;
            if (AdSponsorText != null) AdSponsorText.text = message;
            if (AdTimerText != null) AdTimerText.text = "Bấm nút đóng để quay lại.";
            if (AdProgressBar != null) AdProgressBar.fillAmount = 0f;
            if (ClaimRewardButton != null) ClaimRewardButton.gameObject.SetActive(false);
            if (SkipButton != null) SkipButton.gameObject.SetActive(true);
        }

        /// <summary>
        /// Giữ tương thích với các luồng gọi tiếp tế Vé Gợi Ý Cờ Thế (nếu có).
        /// </summary>
        public void GrantTacticalHint()
        {
            if (isWatching) return;

            TacticalMainMenuUI menu = ResolveOwnerMenu();
            menu?.CloseAllModals();

            currentMode = RewardedAdMode.TacticalHint;
            onExtraSpinGrantedCallback = null;

            if (!ActivateModalForCoroutine()) return;
            isWatching = true;
            RefreshLobbyButtonVisual(true);
            menu?.RefreshModeBarVisibility();

            StartCoroutine(GrantTacticalHintRoutine());
        }

        private bool ActivateModalForCoroutine()
        {
            GameObject modalRoot = AdModalRoot != null ? AdModalRoot : gameObject;
            if (!modalRoot.activeSelf)
            {
                modalRoot.SetActive(true);
            }
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            modalRoot.transform.SetAsLastSibling();
            return gameObject.activeInHierarchy;
        }

        private IEnumerator RunRewardedAdCountdownRoutine(string title, string sponsorCopy, string claimText)
        {
            if (AdTitleText != null) AdTitleText.text = title;
            if (AdSponsorText != null) AdSponsorText.text = sponsorCopy;
            if (AdProgressBar != null) AdProgressBar.fillAmount = 0f;
            if (SkipButton != null) SkipButton.gameObject.SetActive(true);
            if (ClaimRewardButton != null)
            {
                ClaimRewardButton.gameObject.SetActive(false);
                if (claimButtonLabel == null)
                {
                    claimButtonLabel = ClaimRewardButton.GetComponentInChildren<Text>(true);
                }
                if (claimButtonLabel != null)
                {
                    claimButtonLabel.text = claimText;
                }
            }

            float duration = Mathf.Max(1.0f, AdDurationSeconds);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                int remainSec = Mathf.Max(1, Mathf.CeilToInt(duration - elapsed));
                if (AdProgressBar != null) AdProgressBar.fillAmount = progress;
                if (AdTimerText != null) AdTimerText.text = $"Phần thưởng sẽ mở sau: {remainSec}s";
                yield return null;
            }

            if (AdProgressBar != null) AdProgressBar.fillAmount = 1f;
            if (AdTimerText != null) AdTimerText.text = "Đã xem xong quảng cáo! Bấm nút bên dưới để nhận thưởng.";
            if (SkipButton != null) SkipButton.gameObject.SetActive(false);
            if (ClaimRewardButton != null) ClaimRewardButton.gameObject.SetActive(true);
        }

        private IEnumerator GrantTacticalHintRoutine()
        {
            if (AdTitleText != null) AdTitleText.text = "TIẾP TẾ VÉ GỢI Ý CỜ THẾ";
            if (AdSponsorText != null) AdSponsorText.text = "Nhận +1 Vé Gợi Ý Cờ Thế miễn phí (không nạp tiền).";
            if (AdProgressBar != null) AdProgressBar.fillAmount = 1f;
            if (AdTimerText != null) AdTimerText.text = "Sẵn sàng nhận tiếp tế!";
            if (SkipButton != null) SkipButton.gameObject.SetActive(false);
            if (ClaimRewardButton != null)
            {
                ClaimRewardButton.gameObject.SetActive(true);
                if (claimButtonLabel == null)
                {
                    claimButtonLabel = ClaimRewardButton.GetComponentInChildren<Text>(true);
                }
                if (claimButtonLabel != null)
                {
                    claimButtonLabel.text = "NHẬN +1 VÉ GỢI Ý!";
                }
            }
            yield break;
        }

        public void CompleteAndClaim()
        {
            if (!isWatching) return;
            isWatching = false;

            // Sao chép toàn bộ trạng thái & callback TRƯỚC khi SetActive(false) gọi đồng bộ OnDisable()
            RewardedAdMode modeToGrant = currentMode;
            Action spinCb = onExtraSpinGrantedCallback;
            onExtraSpinGrantedCallback = null;
            Action<int, int> currencyCb = onRewardGrantedCallback;

            StopAllCoroutines();
            if (AdModalRoot != null)
            {
                AdModalRoot.SetActive(false);
            }
            else if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }

            GrantRewardForMode(modeToGrant, spinCb, currencyCb);
        }

        private void GrantRewardForMode(RewardedAdMode modeToGrant, Action spinCb, Action<int, int> currencyCb)
        {
            TacticalMainMenuUI menu = ResolveOwnerMenu();

            if (modeToGrant == RewardedAdMode.Currency)
            {
                currencyCooldownEndTime = Time.realtimeSinceStartup + CooldownSeconds;
                JsonSaveService.IncrementAdsWatched();

                PlayerSaveDataDto save = JsonSaveService.Load();
                save.HintTokens += 1;
                JsonSaveService.Save(save);

                if (currencyCb != null)
                {
                    currencyCb.Invoke(GoldRewardAmount, GemRewardAmount);
                }
                else
                {
                    PlayerCurrencyStore.AddCurrency(GoldRewardAmount, GemRewardAmount);
                }

                ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);
            }
            else if (modeToGrant == RewardedAdMode.ExtraSpin)
            {
                spinCooldownEndTime = Time.realtimeSinceStartup + CooldownSeconds;
                JsonSaveService.IncrementAdsWatched();
                spinCb?.Invoke();
            }
            else
            {
                PlayerSaveDataDto save = JsonSaveService.Load();
                save.HintTokens += 1;
                JsonSaveService.Save(save);
                currencyCb?.Invoke(0, 0);
            }

            RefreshLobbyButtonVisual(true);
            menu?.OnInventoryUpdated();
            menu?.RefreshModeBarVisibility();
        }

        public void CancelAd()
        {
            StopAllCoroutines();
            isWatching = false;
            onExtraSpinGrantedCallback = null;
            if (AdModalRoot != null)
            {
                AdModalRoot.SetActive(false);
            }
            else if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
            RefreshLobbyButtonVisual(true);
            ResolveOwnerMenu()?.RefreshModeBarVisibility();
        }

        public void RefreshLobbyButtonVisual(bool force = false)
        {
            if (WatchAdLobbyButton == null) return;

            float remain = CurrencyCooldownRemaining;
            int remainSec = remain > 0.01f ? Mathf.CeilToInt(remain) : 0;
            bool ready = CanWatchCurrencyAd;

            if (!force && lobbyVisualInitialized && remainSec == lastDisplayedCurrencyCooldownSec && ready == lastDisplayedCurrencyReady)
            {
                return;
            }

            lobbyVisualInitialized = true;
            lastDisplayedCurrencyCooldownSec = remainSec;
            lastDisplayedCurrencyReady = ready;

            WatchAdLobbyButton.interactable = ready;
            AureliaGraphicsUpgrader.ApplyButtonTheme(WatchAdLobbyButton, ready ? ButtonTone.Positive : ButtonTone.Disabled);

            if (WatchAdLobbyButtonText != null)
            {
                if (remainSec > 0)
                {
                    WatchAdLobbyButtonText.text = $"QC SAU {remainSec}s";
                }
                else
                {
                    WatchAdLobbyButtonText.text = $"XEM QC (+{GoldRewardAmount}V/{GemRewardAmount}KC)";
                }
            }
        }

        private TacticalMainMenuUI ResolveOwnerMenu()
        {
            if (ownerMenu == null)
            {
                ownerMenu = FindAnyObjectByType<TacticalMainMenuUI>();
            }
            return ownerMenu;
        }
    }
}
