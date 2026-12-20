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
        private Button watchAdSpinButton;
        private Text watchAdSpinButtonText;
        private Image watchAdSpinButtonBg;
        private RectTransform watchAdSpinButtonRt;
        private RewardedAdManager cachedAdManager;
        private bool adSpinVisualInitialized = false;
        private int lastAdSpinCooldownSec = -1;
        private bool lastAdSpinCanWatch = false;
        private bool lastAdSpinHighlight = false;

        public void SetMainMenuOwner(TacticalMainMenuUI menu)
        {
            ownerMenu = menu;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            isSpinning = false;
            if (watchAdSpinButtonRt != null)
            {
                watchAdSpinButtonRt.localScale = Vector3.one;
            }
        }

        private void Update()
        {
            if (WheelModalRoot != null && !WheelModalRoot.activeSelf) return;
            if (watchAdSpinButton == null) return;

            RefreshWatchAdSpinButtonVisual(false);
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
            ApplyWheelMutedTheme();
            EnsureWatchAdSpinButton();
            RefreshBalanceFromCallbacks();
            UpdateSpinButtonState();
        }

        private void ApplyWheelMutedTheme()
        {
            if (WheelModalRoot != null)
            {
                Image dim = WheelModalRoot.GetComponent<Image>();
                if (dim != null) dim.color = AureliaGraphicsUpgrader.ColorBackdropModal;
                Transform dialog = WheelModalRoot.transform.Find("WheelDialog");
                if (dialog != null)
                {
                    AureliaGraphicsUpgrader.ApplyBeveledFrame(dialog.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);
                }
            }
            if (ResultPopupRoot != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(ResultPopupRoot.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);
            }
            AureliaGraphicsUpgrader.ApplyButtonTheme(SpinButton, ButtonTone.Primary, true);
            AureliaGraphicsUpgrader.ApplyButtonTheme(CloseButton, ButtonTone.Danger);
            AureliaGraphicsUpgrader.ApplyButtonTheme(ResultClaimButton, ButtonTone.Positive);
            if (GoldBalanceText != null) GoldBalanceText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
            if (GemBalanceText != null) GemBalanceText.color = AureliaGraphicsUpgrader.ColorTextAccentBlue;
            if (ResultTitleText != null) ResultTitleText.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
            if (ResultDescText != null) ResultDescText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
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
            ApplyWheelMutedTheme();
            EnsureWatchAdSpinButton();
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
                        FreeSpinCountText.text = $"Cần {SpinCostGold} Vàng hoặc bấm [XEM QC +1 LƯỢT QUAY] miễn phí!";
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
            if (watchAdSpinButton != null) watchAdSpinButton.interactable = false;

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
                AureliaGraphicsUpgrader.ApplyTypographyRange(SpinButtonText, 14, 18, FontStyle.Bold, false);
                SpinButtonText.text = FreeSpinsAvailable > 0 ? "QUAY MIỄN PHÍ" : $"QUAY ({SpinCostGold} VÀNG)";
            }
            if (SpinButton != null)
            {
                SpinButton.interactable = !isSpinning;
            }
            RefreshWatchAdSpinButtonVisual(true);
        }

        private void EnsureWatchAdSpinButton()
        {
            if (SpinButton == null) return;
            Transform parent = SpinButton.transform.parent;
            if (parent == null) return;

            // Tách gọn 2 nút ngang hàng ở đáy hộp thoại Vòng Quay, không đè đĩa quay hay nút đóng
            RectTransform spinRt = SpinButton.GetComponent<RectTransform>();
            if (spinRt != null)
            {
                spinRt.anchorMin = new Vector2(0.05f, 0.03f);
                spinRt.anchorMax = new Vector2(0.49f, 0.12f);
                spinRt.offsetMin = Vector2.zero;
                spinRt.offsetMax = Vector2.zero;
            }

            if (watchAdSpinButton != null) return;

            Transform existing = parent.Find("WatchAdSpinButton");
            if (existing != null)
            {
                watchAdSpinButton = existing.GetComponent<Button>();
                watchAdSpinButtonBg = existing.GetComponent<Image>();
                watchAdSpinButtonRt = existing.GetComponent<RectTransform>();
                watchAdSpinButtonText = existing.GetComponentInChildren<Text>(true);
            }
            else
            {
                GameObject go = new GameObject("WatchAdSpinButton", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
                watchAdSpinButtonRt = go.GetComponent<RectTransform>();
                watchAdSpinButtonRt.anchorMin = new Vector2(0.51f, 0.03f);
                watchAdSpinButtonRt.anchorMax = new Vector2(0.95f, 0.12f);
                watchAdSpinButtonRt.offsetMin = Vector2.zero;
                watchAdSpinButtonRt.offsetMax = Vector2.zero;

                watchAdSpinButtonBg = go.GetComponent<Image>();

                GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                lblGo.transform.SetParent(go.transform, false);
                RectTransform lrt = lblGo.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.04f, 0.04f);
                lrt.anchorMax = new Vector2(0.96f, 0.96f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;

                watchAdSpinButtonText = lblGo.GetComponent<Text>();
                watchAdSpinButtonText.font = ResolveWheelFont();
                watchAdSpinButtonText.color = AureliaGraphicsUpgrader.ColorTextOnPositive;
                AureliaGraphicsUpgrader.ApplyTypographyRange(watchAdSpinButtonText, 13, 16, FontStyle.Bold, false);
                watchAdSpinButtonText.alignment = TextAnchor.MiddleCenter;
                watchAdSpinButtonText.raycastTarget = false;
                watchAdSpinButtonText.text = "XEM QC +1 LƯỢT QUAY";

                watchAdSpinButton = go.GetComponent<Button>();
                AureliaGraphicsUpgrader.ApplyButtonTheme(watchAdSpinButton, ButtonTone.Positive);
            }

            if (watchAdSpinButton != null)
            {
                watchAdSpinButton.onClick.RemoveAllListeners();
                watchAdSpinButton.onClick.AddListener(OnWatchAdSpinClicked);
            }
        }

        private void OnWatchAdSpinClicked()
        {
            if (isSpinning) return;
            RewardedAdManager adMgr = ResolveRewardedAdManager();
            if (adMgr == null || !adMgr.CanWatchSpinAd) return;

            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            adMgr.WatchAdForExtraSpin(OnExtraSpinGrantedFromAd);
        }

        private void OnExtraSpinGrantedFromAd()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            save.WheelFreeSpins = Mathf.Max(0, save.WheelFreeSpins) + 1;
            JsonSaveService.Save(save);
            FreeSpinsAvailable = save.WheelFreeSpins;

            UpdateSpinButtonState();
            RefreshBalanceFromCallbacks();
            TacticalMainMenuUI menu = ownerMenu != null ? ownerMenu : FindAnyObjectByType<TacticalMainMenuUI>();
            menu?.OnInventoryUpdated();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);

            if (FreeSpinCountText != null)
            {
                FreeSpinCountText.color = new Color(0.42f, 1f, 0.58f);
                FreeSpinCountText.text = $"Đã nhận +1 Lượt Quay từ QC! Lượt miễn phí: {FreeSpinsAvailable}";
            }
        }

        private void RefreshWatchAdSpinButtonVisual(bool force)
        {
            if (watchAdSpinButton == null) return;

            RewardedAdManager adMgr = ResolveRewardedAdManager();
            float cd = adMgr != null ? adMgr.SpinCooldownRemaining : 0f;
            int cdSec = cd > 0.01f ? Mathf.CeilToInt(cd) : 0;
            bool canWatch = !isSpinning && (adMgr == null || adMgr.CanWatchSpinAd);
            bool highlightFreeOption = canWatch && FreeSpinsAvailable == 0;

            if (force || !adSpinVisualInitialized || cdSec != lastAdSpinCooldownSec || canWatch != lastAdSpinCanWatch || highlightFreeOption != lastAdSpinHighlight)
            {
                adSpinVisualInitialized = true;
                lastAdSpinCooldownSec = cdSec;
                lastAdSpinCanWatch = canWatch;
                lastAdSpinHighlight = highlightFreeOption;

                watchAdSpinButton.interactable = canWatch;
                AureliaGraphicsUpgrader.ApplyButtonTheme(watchAdSpinButton, canWatch ? ButtonTone.Positive : ButtonTone.Disabled);

                if (watchAdSpinButtonText != null)
                {
                    if (cdSec > 0)
                    {
                        watchAdSpinButtonText.text = $"QC QUAY SAU {cdSec}s";
                        watchAdSpinButtonText.color = AureliaGraphicsUpgrader.ColorTextDisabled;
                    }
                    else if (highlightFreeOption)
                    {
                        watchAdSpinButtonText.text = "[MIỄN PHÍ] XEM QC +1 LƯỢT";
                        watchAdSpinButtonText.color = AureliaGraphicsUpgrader.ColorTextOnPositive;
                    }
                    else
                    {
                        watchAdSpinButtonText.text = "XEM QC +1 LƯỢT QUAY";
                        watchAdSpinButtonText.color = AureliaGraphicsUpgrader.ColorTextOnPositive;
                    }
                }

                if (watchAdSpinButtonBg != null)
                {
                    watchAdSpinButtonBg.color = Color.white;
                }
            }

            if (watchAdSpinButtonRt != null)
            {
                if (highlightFreeOption)
                {
                    float pulse = 1.0f + 0.02f * Mathf.Sin(Time.unscaledTime * 4.5f);
                    watchAdSpinButtonRt.localScale = new Vector3(pulse, pulse, 1f);
                }
                else if (watchAdSpinButtonRt.localScale != Vector3.one)
                {
                    watchAdSpinButtonRt.localScale = Vector3.one;
                }
            }
        }

        private RewardedAdManager ResolveRewardedAdManager()
        {
            if (ownerMenu != null && ownerMenu.RewardedAd != null)
            {
                cachedAdManager = ownerMenu.RewardedAd;
                return cachedAdManager;
            }
            if (cachedAdManager == null)
            {
                cachedAdManager = FindAnyObjectByType<RewardedAdManager>(FindObjectsInactive.Include);
            }
            return cachedAdManager;
        }

        private Font ResolveWheelFont()
        {
            if (SpinButtonText != null && SpinButtonText.font != null)
            {
                return SpinButtonText.font;
            }
            if (FreeSpinCountText != null && FreeSpinCountText.font != null)
            {
                return FreeSpinCountText.font;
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
    }
}
