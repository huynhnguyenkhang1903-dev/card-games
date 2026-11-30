using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Hệ thống Xem Quảng Cáo Nhận Thưởng (Rewarded Ad System):
    /// - Hỗ trợ cả thiết bị di động thực tế và bộ mô phỏng giả lập trong Editor/Standalone
    /// - Đếm ngược 5 giây mô phỏng video quảng cáo tài trợ
    /// - Cộng thưởng 500 Vàng + 20 Kim Cương khi xem xong
    /// - Hạn chế tần suất bằng thời gian hồi chiêu (Cooldown)
    /// </summary>
    public class RewardedAdManager : MonoBehaviour
    {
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

        [Header("Settings")]
        public int GoldRewardAmount = 500;
        public int GemRewardAmount = 20;
        public float AdDurationSeconds = 5.0f;
        public float CooldownSeconds = 30.0f;

        private bool isWatching = false;
        private float cooldownRemaining = 0f;
        private TacticalMainMenuUI ownerMenu;
        private Action<int, int> onRewardGrantedCallback;

        public void SetMainMenuOwner(TacticalMainMenuUI menu)
        {
            ownerMenu = menu;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (isWatching)
            {
                isWatching = false;
                UpdateLobbyButtonVisual();
            }
        }

        public void Initialize(Action<int, int> onRewardGranted)
        {
            onRewardGrantedCallback = onRewardGranted;

            if (WatchAdLobbyButton != null)
            {
                WatchAdLobbyButton.onClick.RemoveAllListeners();
                WatchAdLobbyButton.onClick.AddListener(OnWatchAdClicked);
            }

            if (SkipButton != null)
            {
                SkipButton.onClick.RemoveAllListeners();
                SkipButton.onClick.AddListener(CancelAd);
            }

            if (ClaimRewardButton != null)
            {
                ClaimRewardButton.onClick.RemoveAllListeners();
                ClaimRewardButton.onClick.AddListener(CompleteAndClaim);
            }

            if (AdModalRoot != null) AdModalRoot.SetActive(false);
            UpdateLobbyButtonVisual();
        }

        private void Update()
        {
            if (cooldownRemaining > 0f)
            {
                cooldownRemaining -= Time.deltaTime;
                if (cooldownRemaining <= 0f)
                {
                    cooldownRemaining = 0f;
                    UpdateLobbyButtonVisual();
                }
                else
                {
                    UpdateLobbyButtonVisual();
                }
            }
        }

        public void OnWatchAdClicked()
        {
            if (isWatching || cooldownRemaining > 0f) return;
            StartCoroutine(PlaySimulatedAd());
        }

        private IEnumerator PlaySimulatedAd()
        {
            TacticalMainMenuUI menu = ownerMenu != null ? ownerMenu : FindAnyObjectByType<TacticalMainMenuUI>();
            if (menu != null)
            {
                menu.CloseAllModals();
            }

            isWatching = true;
            UpdateLobbyButtonVisual();
            GameObject modalRoot = AdModalRoot != null ? AdModalRoot : gameObject;
            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
            if (ClaimRewardButton != null) ClaimRewardButton.gameObject.SetActive(false);
            if (SkipButton != null) SkipButton.gameObject.SetActive(true);

            if (AdSponsorText != null)
            {
                AdSponsorText.text = "TÀI TRỢ: LIÊN MINH THẦN THOẠI AURELIA\nĐang phát video quảng cáo HD...";
            }

            float elapsed = 0f;
            while (elapsed < AdDurationSeconds)
            {
                if (!isWatching) yield break; // Cancelled

                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / AdDurationSeconds);
                int secondsLeft = Mathf.CeilToInt(AdDurationSeconds - elapsed);

                if (AdTimerText != null)
                {
                    AdTimerText.text = $"Phần thưởng sẽ mở sau: {secondsLeft}s";
                }

                if (AdProgressBar != null)
                {
                    AdProgressBar.fillAmount = progress;
                }

                yield return null;
            }

            // Finished playback
            if (AdTimerText != null)
            {
                AdTimerText.text = "ĐÃ HOÀN TẤT QUẢNG CÁO!";
            }

            if (AdProgressBar != null) AdProgressBar.fillAmount = 1f;
            if (SkipButton != null) SkipButton.gameObject.SetActive(false);
            if (ClaimRewardButton != null) ClaimRewardButton.gameObject.SetActive(true);
        }

        public void CompleteAndClaim()
        {
            isWatching = false;
            if (AdModalRoot != null) AdModalRoot.SetActive(false);

            cooldownRemaining = CooldownSeconds;
            UpdateLobbyButtonVisual();

            if (onRewardGrantedCallback != null)
            {
                onRewardGrantedCallback(GoldRewardAmount, GemRewardAmount);
            }
        }

        public void CancelAd()
        {
            isWatching = false;
            if (AdModalRoot != null) AdModalRoot.SetActive(false);
            UpdateLobbyButtonVisual();
        }

        private void UpdateLobbyButtonVisual()
        {
            if (WatchAdLobbyButton != null)
            {
                WatchAdLobbyButton.interactable = cooldownRemaining <= 0f && !isWatching;
            }

            if (WatchAdLobbyButtonText != null)
            {
                WatchAdLobbyButtonText.text = cooldownRemaining > 0f
                    ? $"QUẢNG CÁO ({Mathf.CeilToInt(cooldownRemaining)}s)"
                    : $"XEM QUẢNG CÁO (+{GoldRewardAmount} Vàng)";
            }
        }
    }
}
