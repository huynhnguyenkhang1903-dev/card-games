using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    [Serializable]
    public class WheelRewardItem
    {
        public string Title;
        public int GoldReward;
        public int GemReward;
        public float Weight = 1.0f;
        public string Description;
    }

    /// <summary>
    /// Hệ thống Vòng Quay May Mắn (Lucky Wheel):
    /// - Hiệu ứng quay mượt mà với đường cong giảm tốc (Ease-out)
    /// - 8 ô phần thưởng (Vàng, Kim Cương, Vé Quay, Rương Trang Bị)
    /// - Tích hợp cộng thưởng vào tài khoản và cập nhật UI ngay lập tức
    /// </summary>
    public class LuckyWheelManager : MonoBehaviour
    {
        [Header("UI Elements")]
        public GameObject WheelModalRoot;
        public RectTransform WheelDisk;
        public Image WheelPointer;
        public Button SpinButton;
        public Text SpinButtonText;
        public Button CloseButton;
        public Text FreeSpinCountText;
        public Text GoldBalanceText;
        public Text GemBalanceText;

        [Header("Reward Result Popup")]
        public GameObject ResultPopupRoot;
        public Text ResultTitleText;
        public Text ResultDescText;
        public Button ResultClaimButton;

        [Header("Settings")]
        public int FreeSpinsAvailable = 2;
        public int SpinCostGold = 150;
        public float SpinDuration = 4.2f;
        public int MinimumFullRotations = 5;

        [Header("Rewards (8 Segments)")]
        public List<WheelRewardItem> Rewards = new List<WheelRewardItem>
        {
            new WheelRewardItem { Title = "500 Vàng", GoldReward = 500, GemReward = 0, Weight = 25f, Description = "Nhận 500 Vàng vào kho tài nguyên!" },
            new WheelRewardItem { Title = "50 Kim Cương", GoldReward = 0, GemReward = 50, Weight = 15f, Description = "Nhận 50 Kim Cương lấp lánh!" },
            new WheelRewardItem { Title = "Thẻ Chiến Thuật", GoldReward = 300, GemReward = 10, Weight = 20f, Description = "Nhận 1 Thẻ Chiến Thuật đặc biệt & 300 Vàng!" },
            new WheelRewardItem { Title = "200 Vàng", GoldReward = 200, GemReward = 0, Weight = 30f, Description = "Nhận 200 Vàng thưởng may mắn!" },
            new WheelRewardItem { Title = "1 Vé Quay Thêm", GoldReward = 100, GemReward = 5, Weight = 18f, Description = "Tặng thêm 1 Lượt quay miễn phí!" },
            new WheelRewardItem { Title = "1.000 Vàng", GoldReward = 1000, GemReward = 0, Weight = 10f, Description = "Đại thắng! Nhận ngay 1.000 Vàng ròng!" },
            new WheelRewardItem { Title = "100 Kim Cương", GoldReward = 0, GemReward = 100, Weight = 8f, Description = "Đại phú hào! Nhận 100 Kim Cương quý giá!" },
            new WheelRewardItem { Title = "Rương Huyền Thoại", GoldReward = 800, GemReward = 80, Weight = 6f, Description = "Rương Kho Báu Thần Thánh: 800 Vàng + 80 Kim Cương!" }
        };

        private bool isSpinning = false;
        private TacticalMainMenuUI ownerMenu;
        private Action<int, int> onRewardGrantedCallback;
        private Func<int, bool> trySpendGoldCallback;
        private Func<int> getGoldBalanceCallback;
        private Func<int> getGemBalanceCallback;

        public void SetMainMenuOwner(TacticalMainMenuUI menu)
        {
            ownerMenu = menu;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            isSpinning = false;
        }

        public void Initialize(
            Action<int, int> onRewardGranted,
            Func<int, bool> trySpendGold = null,
            Func<int> getGoldBalance = null,
            Func<int> getGemBalance = null)
        {
            onRewardGrantedCallback = onRewardGranted;
            trySpendGoldCallback = trySpendGold;
            getGoldBalanceCallback = getGoldBalance;
            getGemBalanceCallback = getGemBalance;

            if (SpinButton != null)
            {
                SpinButton.onClick.RemoveAllListeners();
                SpinButton.onClick.AddListener(OnSpinClicked);
            }

            if (CloseButton != null)
            {
                CloseButton.onClick.RemoveAllListeners();
                CloseButton.onClick.AddListener(CloseWheel);
            }

            if (ResultClaimButton != null)
            {
                ResultClaimButton.onClick.RemoveAllListeners();
                ResultClaimButton.onClick.AddListener(() =>
                {
                    if (ResultPopupRoot != null) ResultPopupRoot.SetActive(false);
                });
            }

            if (ResultPopupRoot != null) ResultPopupRoot.SetActive(false);
            RefreshBalanceFromCallbacks();
            UpdateSpinButtonState();
        }

        public void OpenWheel()
        {
            TacticalMainMenuUI menu = ownerMenu != null ? ownerMenu : FindAnyObjectByType<TacticalMainMenuUI>();
            if (menu != null)
            {
                menu.CloseAllModals();
            }

            GameObject modalRoot = WheelModalRoot != null ? WheelModalRoot : gameObject;
            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
            if (ResultPopupRoot != null) ResultPopupRoot.SetActive(false);
            RefreshBalanceFromCallbacks();
            UpdateSpinButtonState();
        }

        public void CloseWheel()
        {
            if (isSpinning) return;
            if (WheelModalRoot != null) WheelModalRoot.SetActive(false);
        }

        public void SyncCurrencyDisplay(int gold, int gems)
        {
            if (GoldBalanceText != null)
            {
                GoldBalanceText.text = $"Vàng: {gold:N0}";
            }
            if (GemBalanceText != null)
            {
                GemBalanceText.text = $"Kim Cương: {gems:N0}";
            }
        }

        private void RefreshBalanceFromCallbacks()
        {
            if (getGoldBalanceCallback != null || getGemBalanceCallback != null)
            {
                int gold = getGoldBalanceCallback != null ? getGoldBalanceCallback() : 0;
                int gems = getGemBalanceCallback != null ? getGemBalanceCallback() : 0;
                SyncCurrencyDisplay(gold, gems);
            }
        }

        public void OnSpinClicked()
        {
            if (isSpinning) return;

            bool isFree = FreeSpinsAvailable > 0;
            if (isFree)
            {
                FreeSpinsAvailable--;
            }
            else
            {
                int currentGold = getGoldBalanceCallback != null ? getGoldBalanceCallback() : 0;
                if (currentGold < SpinCostGold || trySpendGoldCallback == null || !trySpendGoldCallback(SpinCostGold))
                {
                    if (FreeSpinCountText != null)
                    {
                        FreeSpinCountText.color = new Color(1f, 0.42f, 0.42f);
                        FreeSpinCountText.text = $"Không đủ {SpinCostGold} Vàng để quay!";
                    }
                    Debug.LogWarning($"[LuckyWheel] Không đủ {SpinCostGold} Vàng để quay (hiện có: {currentGold}).");
                    return;
                }
            }

            RefreshBalanceFromCallbacks();
            UpdateSpinButtonState();
            StartCoroutine(DoSpinWheel());
        }

        private IEnumerator DoSpinWheel()
        {
            isSpinning = true;
            if (SpinButton != null) SpinButton.interactable = false;

            // Pick reward by weight
            int targetIndex = PickRewardIndex();
            float segmentAngle = 360f / Mathf.Max(1, Rewards.Count); // 45 degrees for 8 segments
            // Segment 0 is at top, rotation goes counter-clockwise so angle target is:
            float targetAngle = (MinimumFullRotations * 360f) + (targetIndex * segmentAngle) + UnityEngine.Random.Range(-12f, 12f);

            float elapsed = 0f;
            float startAngle = WheelDisk != null ? WheelDisk.eulerAngles.z : 0f;

            while (elapsed < SpinDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / SpinDuration);
                // Cubic ease out: 1 - (1-t)^3
                float ease = 1f - Mathf.Pow(1f - t, 3.2f);
                float curAngle = Mathf.Lerp(startAngle, startAngle + targetAngle, ease);

                if (WheelDisk != null)
                {
                    WheelDisk.eulerAngles = new Vector3(0f, 0f, curAngle);
                }

                yield return null;
            }

            // Finished spin
            if (WheelDisk != null)
            {
                WheelDisk.eulerAngles = new Vector3(0f, 0f, startAngle + targetAngle);
            }

            isSpinning = false;
            UpdateSpinButtonState();

            // Grant Reward
            WheelRewardItem reward = Rewards[targetIndex];
            if (reward.Title.Contains("Vé"))
            {
                FreeSpinsAvailable++;
                UpdateSpinButtonState();
            }

            if (onRewardGrantedCallback != null)
            {
                onRewardGrantedCallback(reward.GoldReward, reward.GemReward);
            }
            RefreshBalanceFromCallbacks();

            // Show Popup
            ShowResultPopup(reward);
        }

        private int PickRewardIndex()
        {
            float total = 0f;
            for (int i = 0; i < Rewards.Count; i++) total += Rewards[i].Weight;

            float r = UnityEngine.Random.Range(0f, total);
            float accum = 0f;
            for (int i = 0; i < Rewards.Count; i++)
            {
                accum += Rewards[i].Weight;
                if (r <= accum) return i;
            }
            return 0;
        }

        private void ShowResultPopup(WheelRewardItem reward)
        {
            if (ResultPopupRoot != null)
            {
                ResultPopupRoot.SetActive(true);
                if (ResultTitleText != null) ResultTitleText.text = $"CHÚC MỪNG: {reward.Title}!";
                if (ResultDescText != null) ResultDescText.text = reward.Description;
            }
        }

        public void UpdateSpinButtonState()
        {
            if (FreeSpinCountText != null)
            {
                FreeSpinCountText.color = new Color(0.75f, 0.90f, 1f);
                FreeSpinCountText.text = $"Lượt quay miễn phí: {FreeSpinsAvailable}";
            }

            if (SpinButtonText != null)
            {
                SpinButtonText.text = FreeSpinsAvailable > 0 ? "QUAY MIỄN PHÍ" : $"QUAY ({SpinCostGold} VÀNG)";
            }

            if (SpinButton != null)
            {
                SpinButton.interactable = !isSpinning;
            }
        }
    }
}
