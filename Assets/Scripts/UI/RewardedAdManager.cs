using System;
using System.Collections;
using Aurelia.Core;
using Aurelia.UnityClient;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Đã gỡ bỏ mô hình "Xem quảng cáo cày tiền" (Zero-P2W).
    /// Chuyển thành Quỹ Hỗ Trợ Chiến Thuật (cấp Vé Gợi Ý Cờ Thế miễn phí không tốn tiền / không quảng cáo ép buộc).
    /// Giữ nguyên chữ ký trường public để tương thích MainMenuScene.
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

        [Header("Settings (Non-P2W Hint Supply)")]
        public int GoldRewardAmount = 0;
        public int GemRewardAmount = 0;
        public float AdDurationSeconds = 0.25f;
        public float CooldownSeconds = 60.0f;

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
            isWatching = false;
        }

        public void Initialize(Action<int, int> onRewardGranted)
        {
            onRewardGrantedCallback = onRewardGranted;

            if (WatchAdLobbyButton != null)
            {
                // Ẩn nút xem quảng cáo kiếm tiền cũ để tránh lặp vòng P2W; thay thế bằng Hub Chế Độ Chơi Mới.
                WatchAdLobbyButton.gameObject.SetActive(false);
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
        }

        private void Update()
        {
            if (cooldownRemaining > 0f)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            }
        }

        public void OnWatchAdClicked()
        {
            if (isWatching || cooldownRemaining > 0f) return;
            StartCoroutine(GrantTacticalHintRoutine());
        }

        private IEnumerator GrantTacticalHintRoutine()
        {
            TacticalMainMenuUI menu = ownerMenu != null ? ownerMenu : FindAnyObjectByType<TacticalMainMenuUI>();
            menu?.CloseAllModals();

            isWatching = true;
            GameObject modalRoot = AdModalRoot != null ? AdModalRoot : gameObject;
            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();

            if (AdTitleText != null) AdTitleText.text = "TIẾP TẾ CHIẾN THUẬT (PHI P2W)";
            if (AdSponsorText != null) AdSponsorText.text = "Nhận +1 Vé Gợi Ý Cờ Thế miễn phí (không quảng cáo, không nạp tiền).";
            if (AdProgressBar != null) AdProgressBar.fillAmount = 1f;
            if (AdTimerText != null) AdTimerText.text = "Sẵn sàng nhận tiếp tế!";
            if (SkipButton != null) SkipButton.gameObject.SetActive(false);
            if (ClaimRewardButton != null) ClaimRewardButton.gameObject.SetActive(true);
            yield break;
        }

        public void CompleteAndClaim()
        {
            isWatching = false;
            if (AdModalRoot != null) AdModalRoot.SetActive(false);
            cooldownRemaining = CooldownSeconds;

            PlayerSaveDataDto save = JsonSaveService.Load();
            save.HintTokens += 1;
            JsonSaveService.Save(save);

            onRewardGrantedCallback?.Invoke(0, 0);
        }

        public void CancelAd()
        {
            isWatching = false;
            if (AdModalRoot != null) AdModalRoot.SetActive(false);
        }
    }
}
