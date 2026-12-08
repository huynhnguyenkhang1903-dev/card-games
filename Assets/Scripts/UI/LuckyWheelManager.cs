using System;
using System.Collections;
using System.Collections.Generic;
using Aurelia.Core;
using Aurelia.UnityClient;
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
        public int HintReward;
        public string CosmeticTitleReward;
        public bool SendToInventory = true;
        public string InventoryItemId = "CHEST_BRONZE";
        public InventoryItemKind InventoryKind = InventoryItemKind.BronzeChest;
        public int InventoryQuantity = 1;
        public float Weight = 1.0f;
        public string Description;
    }

    /// <summary>
    /// Vòng Quay May Mắn & Kho Báu Chiến Thuật:
    /// - Quay trúng Rương (Đồng / Bạc / Hoàng Kim / Cổ Ngữ) & Vật phẩm Tiếp tế được cất thẳng vào KHO ĐỒ để người chơi tự mở.
    /// - Lưu số lượt quay bền vững vào JsonSaveService (chống reset khi reload Scene).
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
        public float SpinDuration = 3.2f;
        public int MinimumFullRotations = 4;

        [Header("Rewards (8 Segments - Chests & Tactical Supplies)")]
        public List<WheelRewardItem> Rewards = new List<WheelRewardItem>
        {
            new WheelRewardItem
            {
                Title = "Rương Đồng Chiến Thuật",
                SendToInventory = true,
                InventoryItemId = "CHEST_BRONZE",
                InventoryKind = InventoryItemKind.BronzeChest,
                InventoryQuantity = 1,
                Weight = 24f,
                Description = "Đã cất Rương Đồng vào Kho Đồ! Về Kho mở để nhận 100-180 Vàng, Vé Gợi Ý & Kim Cương."
            },
            new WheelRewardItem
            {
                Title = "Rương Cổ Ngữ Ánh Sáng",
                SendToInventory = true,
                InventoryItemId = "CHEST_RUNE",
                InventoryKind = InventoryItemKind.RuneChest,
                InventoryQuantity = 1,
                CosmeticTitleReward = "Kẻ Phá Tuyến",
                Weight = 12f,
                Description = "Đã gửi Rương Cổ Ngữ vào Kho Đồ + mở Danh Hiệu 'Kẻ Phá Tuyến'! Mở Rương có cơ hội chiêu mộ Tướng!"
            },
            new WheelRewardItem
            {
                Title = "Túi +2 Vé Gợi Ý Cờ Thế",
                SendToInventory = true,
                InventoryItemId = "SUPPLY_HINTS",
                InventoryKind = InventoryItemKind.HintPack,
                InventoryQuantity = 1,
                Weight = 18f,
                Description = "Đã gửi Túi Vé Gợi Ý (+2) vào Kho Đồ! Vào Kho để dùng bất kỳ lúc nào."
            },
            new WheelRewardItem
            {
                Title = "Rương Bạc Sunsworn",
                SendToInventory = true,
                InventoryItemId = "CHEST_SILVER",
                InventoryKind = InventoryItemKind.SilverChest,
                InventoryQuantity = 1,
                Weight = 16f,
                Description = "Đã gửi Rương Bạc vào Kho Đồ! Chứa 200-320 Vàng, Kim Cương & cơ hội Vé Quay."
            },
            new WheelRewardItem
            {
                Title = "Hộp +1 Vé Quay May Mắn",
                SendToInventory = true,
                InventoryItemId = "SUPPLY_SPIN_TICKET",
                InventoryKind = InventoryItemKind.SpinTicket,
                InventoryQuantity = 1,
                Weight = 14f,
                Description = "Đã cất Hộp Vé Quay vào Kho Đồ! Mở trong Kho để nhận thêm lượt quay."
            },
            new WheelRewardItem
            {
                Title = "Rương Hoàng Kim",
                SendToInventory = true,
                InventoryItemId = "CHEST_GOLD",
                InventoryKind = InventoryItemKind.GoldChest,
                InventoryQuantity = 1,
                CosmeticTitleReward = "Kỵ Sĩ Nhật Thực",
                Weight = 7f,
                Description = "CỰC HIẾM! Đã cất Rương Hoàng Kim vào Kho Đồ + Danh Hiệu 'Kỵ Sĩ Nhật Thực'!"
            },
            new WheelRewardItem
            {
                Title = "Danh Hiệu: Đồng Minh Tro Tàn",
                SendToInventory = false,
                GoldReward = 150,
                CosmeticTitleReward = "Đồng Minh Tro Tàn",
                Weight = 11f,
                Description = "Mở khóa danh hiệu 'Đồng Minh Tro Tàn' & nhận ngay +150 Vàng!"
            },
            new WheelRewardItem
            {
                Title = "Kho Báu Chiến Thuật (Rương Vàng)",
                SendToInventory = true,
                InventoryItemId = "CHEST_GOLD",
                InventoryKind = InventoryItemKind.GoldChest,
                InventoryQuantity = 1,
                GoldReward = 150,
                CosmeticTitleReward = "Bậc Thầy Lưới 2x3",
                Weight = 6f,
                Description = "JACKPOT! +150 Vàng, Danh hiệu 'Bậc Thầy Lưới 2x3' & +1 Rương Hoàng Kim trong Kho Đồ!"
            }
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

            PlayerSaveDataDto save = JsonSaveService.Load();
            FreeSpinsAvailable = Mathf.Max(0, save.WheelFreeSpins);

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
            menu?.CloseAllModals();

            PlayerSaveDataDto save = JsonSaveService.Load();
            FreeSpinsAvailable = Mathf.Max(0, save.WheelFreeSpins);

            GameObject modalRoot = WheelModalRoot != null ? WheelModalRoot : gameObject;
            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
            if (ResultPopupRoot != null) ResultPopupRoot.SetActive(false);
            RefreshBalanceFromCallbacks();
            UpdateSpinButtonState();
            menu?.RefreshModeBarVisibility();
        }

        public void CloseWheel()
        {
            if (isSpinning) return;
            if (WheelModalRoot != null) WheelModalRoot.SetActive(false);
            TacticalMainMenuUI menu = ownerMenu != null ? ownerMenu : FindAnyObjectByType<TacticalMainMenuUI>();
            menu?.RefreshModeBarVisibility();
        }

        public void SyncCurrencyDisplay(int gold, int gems)
        {
            if (GoldBalanceText != null)
            {
                GoldBalanceText.text = $"Vàng: {gold:N0}";
            }
            if (GemBalanceText != null)
            {
                PlayerSaveDataDto save = JsonSaveService.Load();
                int invCount = JsonSaveService.GetTotalInventoryCount(save);
                GemBalanceText.text = invCount > 0 ? $"KC: {gems:N0} | Kho: {invCount}" : $"Kim Cương: {gems:N0}";
            }
        }

        private void RefreshBalanceFromCallbacks()
        {
            int gold = getGoldBalanceCallback != null ? getGoldBalanceCallback() : PlayerCurrencyStore.LoadGold();
            int gems = getGemBalanceCallback != null ? getGemBalanceCallback() : PlayerCurrencyStore.LoadDiamonds();
            SyncCurrencyDisplay(gold, gems);
        }

        public void OnSpinClicked()
        {
            if (isSpinning) return;

            PlayerSaveDataDto save = JsonSaveService.Load();
            FreeSpinsAvailable = Mathf.Max(0, save.WheelFreeSpins);

            if (FreeSpinsAvailable > 0)
            {
                FreeSpinsAvailable--;
                save.WheelFreeSpins = FreeSpinsAvailable;
                JsonSaveService.Save(save);
            }
            else
            {
                int currentGold = getGoldBalanceCallback != null ? getGoldBalanceCallback() : 0;
                if (currentGold < SpinCostGold || trySpendGoldCallback == null || !trySpendGoldCallback(SpinCostGold))
                {
                    if (FreeSpinCountText != null)
                    {
                        FreeSpinCountText.color = new Color(1f, 0.42f, 0.42f);
                        FreeSpinCountText.text = $"Cần {SpinCostGold} Vàng hoặc Vé quay (nhận khi thắng ải)!";
                    }
                    return;
                }
            }

            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            RefreshBalanceFromCallbacks();
            UpdateSpinButtonState();
            StartCoroutine(DoSpinWheel());
        }

        private IEnumerator DoSpinWheel()
        {
            isSpinning = true;
            if (SpinButton != null) SpinButton.interactable = false;

            int targetIndex = PickRewardIndex();
            float segmentAngle = 360f / Mathf.Max(1, Rewards.Count);
            float targetAngle = (MinimumFullRotations * 360f) + (targetIndex * segmentAngle) + UnityEngine.Random.Range(-12f, 12f);

            float elapsed = 0f;
            float startAngle = WheelDisk != null ? WheelDisk.eulerAngles.z : 0f;

            while (elapsed < SpinDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / SpinDuration);
                float ease = 1f - Mathf.Pow(1f - t, 3.2f);
                if (WheelDisk != null)
                {
                    WheelDisk.eulerAngles = new Vector3(0f, 0f, Mathf.Lerp(startAngle, startAngle + targetAngle, ease));
                }
                yield return null;
            }

            if (WheelDisk != null)
            {
                WheelDisk.eulerAngles = new Vector3(0f, 0f, startAngle + targetAngle);
            }

            isSpinning = false;

            WheelRewardItem reward = Rewards[targetIndex];
            PlayerSaveDataDto save = JsonSaveService.Load();

            if (!reward.SendToInventory && reward.Title.Contains("Lượt"))
            {
                FreeSpinsAvailable++;
                save.WheelFreeSpins = FreeSpinsAvailable;
            }
            if (reward.HintReward > 0)
            {
                save.HintTokens += reward.HintReward;
            }
            if (!string.IsNullOrEmpty(reward.CosmeticTitleReward))
            {
                if (!save.UnlockedTitles.Contains(reward.CosmeticTitleReward))
                {
                    save.UnlockedTitles.Add(reward.CosmeticTitleReward);
                }
                save.ActiveTitle = reward.CosmeticTitleReward;
            }
            JsonSaveService.Save(save);

            if (reward.SendToInventory && !string.IsNullOrEmpty(reward.InventoryItemId))
            {
                JsonSaveService.AddInventoryItem(
                    reward.InventoryItemId,
                    reward.InventoryKind,
                    reward.Title,
                    reward.Description,
                    Mathf.Max(1, reward.InventoryQuantity));
            }

            UpdateSpinButtonState();
            onRewardGrantedCallback?.Invoke(reward.GoldReward, reward.GemReward);
            TacticalMainMenuUI menu = ownerMenu != null ? ownerMenu : FindAnyObjectByType<TacticalMainMenuUI>();
            menu?.OnInventoryUpdated();
            RefreshBalanceFromCallbacks();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);

            if (ResultPopupRoot != null)
            {
                ResultPopupRoot.SetActive(true);
                ResultPopupRoot.transform.SetAsLastSibling();
                if (ResultTitleText != null)
                {
                    ResultTitleText.text = reward.SendToInventory
                        ? $"CẤT VÀO KHO ĐỒ: {reward.Title}!"
                        : $"NHẬN THƯỞNG: {reward.Title}!";
                }
                if (ResultDescText != null)
                {
                    ResultDescText.text = reward.Description;
                }
            }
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

        public void UpdateSpinButtonState()
        {
            if (FreeSpinCountText != null)
            {
                FreeSpinCountText.color = new Color(0.75f, 0.90f, 1f);
                FreeSpinCountText.text = $"Lượt quay miễn phí: {FreeSpinsAvailable}";
            }
            if (SpinButtonText != null)
            {
                SpinButtonText.text = FreeSpinsAvailable > 0 ? "QUAY DANH HIỆU (MIỄN PHÍ)" : $"QUAY ({SpinCostGold} VÀNG)";
            }
            if (SpinButton != null)
            {
                SpinButton.interactable = !isSpinning;
            }
        }
    }
}
