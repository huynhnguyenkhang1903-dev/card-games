using System;
using System.Collections.Generic;
using System.Text;
using Aurelia.Core;
using Aurelia.UnityClient;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Kho Đồ Riêng ở Sảnh chính:
    /// - Lưu trữ Rương (Đồng / Bạc / Hoàng Kim / Cổ Ngữ) & Vật phẩm Tiếp tế quay từ Vòng Quay hoặc thắng Phó Bản.
    /// - Cho phép mở x1 hoặc mở tất cả, hiển thị bảng phần thưởng rơi ra (Vàng, Kim Cương, Vé Gợi Ý, Vé Quay, Danh hiệu, Tướng).
    /// - Tích hợp nhận Rương Tiếp Tế miễn phí theo chu kỳ 60 giây (phi-P2W).
    /// </summary>
    public class LobbyInventoryUI : MonoBehaviour
    {
        private TacticalMainMenuUI ownerMenu;
        private Font uiFont;

        private GameObject modalRoot;
        private Text headerStatsText;
        private Text emptyStateText;
        private RectTransform cardsGridRoot;
        private Button freeSupplyBtn;
        private Text freeSupplyBtnText;
        private readonly List<GameObject> spawnedCards = new List<GameObject>();

        private GameObject lootResultPopup;
        private Text lootResultTitleText;
        private Text lootResultBodyText;

        private float supplyCooldownRemaining;
        private const float SupplyCooldownSeconds = 60f;

        private static readonly string[] RuneRareTitles =
        {
            "Chiến Binh Nhật Thực",
            "Thủ Lĩnh Đội Hình 2x3",
            "Người Giữ Ngọn Lửa",
            "Hộ Vệ Tro Tàn"
        };

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        public void Initialize(TacticalMainMenuUI menu)
        {
            ownerMenu = menu;
            uiFont = (menu != null && menu.GameTitleText != null && menu.GameTitleText.font != null)
                ? menu.GameTitleText.font
                : ResolveFallbackLiberationFont();
        }

        private static Font ResolveFallbackLiberationFont()
        {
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

        private void Update()
        {
            if (supplyCooldownRemaining > 0f)
            {
                supplyCooldownRemaining = Mathf.Max(0f, supplyCooldownRemaining - Time.unscaledDeltaTime);
                if (IsOpen)
                {
                    RefreshFreeSupplyButtonText();
                }
            }
        }

        public void OpenInventory()
        {
            if (ownerMenu != null)
            {
                ownerMenu.CloseAllModals();
            }
            EnsureModalBuilt();
            RefreshInventoryUI();
            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
            if (lootResultPopup != null) lootResultPopup.SetActive(false);
            ownerMenu?.RefreshModeBarVisibility();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
        }

        public void CloseInventory()
        {
            if (lootResultPopup != null) lootResultPopup.SetActive(false);
            if (modalRoot != null) modalRoot.SetActive(false);
            ownerMenu?.RefreshModeBarVisibility();
        }

        private void EnsureModalBuilt()
        {
            if (modalRoot != null) return;

            Transform safeParent = ResolveSafeContainer();
            modalRoot = new GameObject("InventoryModal", typeof(RectTransform), typeof(Image));
            modalRoot.transform.SetParent(safeParent, false);
            RectTransform rootRt = modalRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            Image dim = modalRoot.GetComponent<Image>();
            dim.color = new Color(0.02f, 0.03f, 0.06f, 0.88f);
            dim.raycastTarget = true;

            GameObject win = new GameObject("InventoryWindow", typeof(RectTransform), typeof(Image));
            win.transform.SetParent(modalRoot.transform, false);
            RectTransform wrt = win.GetComponent<RectTransform>();
            wrt.anchorMin = new Vector2(0.06f, 0.07f);
            wrt.anchorMax = new Vector2(0.94f, 0.93f);
            wrt.offsetMin = Vector2.zero;
            wrt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(win.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);

            // Header bar inside Window
            GameObject headerBar = new GameObject("Header", typeof(RectTransform));
            headerBar.transform.SetParent(win.transform, false);
            RectTransform hrt = headerBar.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.02f, 0.87f);
            hrt.anchorMax = new Vector2(0.98f, 0.98f);
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;

            Text titleTxt = CreateText("Title", headerBar.transform, 24, new Color(1f, 0.84f, 0.28f),
                new Vector2(0.01f, 0.36f), new Vector2(0.55f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            titleTxt.text = "KHO ĐỒ & RƯƠNG CHIẾN LỢI PHẨM";

            headerStatsText = CreateText("Stats", headerBar.transform, 15, new Color(0.76f, 0.88f, 1f),
                new Vector2(0.01f, 0f), new Vector2(0.84f, 0.42f), TextAnchor.MiddleLeft, FontStyle.Normal);

            Button closeBtn = CreateBtn("CloseInventoryBtn", headerBar.transform, "ĐÓNG X",
                DarkFantasyFrameStyle.CrimsonButton, new Vector2(0.86f, 0.14f), new Vector2(1f, 0.88f));
            closeBtn.onClick.AddListener(CloseInventory);

            // Scroll Area for Inventory Cards
            GameObject scrollGo = new GameObject("InventoryScroll", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            scrollGo.transform.SetParent(win.transform, false);
            RectTransform srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.02f, 0.14f);
            srt.anchorMax = new Vector2(0.98f, 0.85f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            Image scrollBg = scrollGo.GetComponent<Image>();
            scrollBg.sprite = AureliaGraphicsUpgrader.GetFullRectWhiteSprite();
            scrollBg.color = new Color(0.03f, 0.05f, 0.09f, 0.72f);
            Mask mask = scrollGo.GetComponent<Mask>();
            mask.showMaskGraphic = true;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            cardsGridRoot = contentGo.GetComponent<RectTransform>();
            cardsGridRoot.anchorMin = new Vector2(0f, 1f);
            cardsGridRoot.anchorMax = new Vector2(1f, 1f);
            cardsGridRoot.pivot = new Vector2(0.5f, 1f);
            cardsGridRoot.offsetMin = Vector2.zero;
            cardsGridRoot.offsetMax = Vector2.zero;

            GridLayoutGroup glg = contentGo.GetComponent<GridLayoutGroup>();
            glg.padding = new RectOffset(14, 14, 14, 14);
            glg.spacing = new Vector2(14f, 14f);
            glg.cellSize = new Vector2(360f, 200f);
            glg.constraint = GridLayoutGroup.Constraint.Flexible;
            glg.childAlignment = TextAnchor.UpperLeft;

            ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = cardsGridRoot;
            sr.viewport = srt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;

            emptyStateText = CreateText("EmptyText", scrollGo.transform, 19, new Color(0.75f, 0.82f, 0.92f),
                new Vector2(0.08f, 0.25f), new Vector2(0.92f, 0.75f), TextAnchor.MiddleCenter, FontStyle.Normal);
            emptyStateText.text = "Kho đồ hiện đang trống.\nHãy quay Vòng Quay May Mắn, nhận Tiếp Tế hoặc vượt ải Phó Bản để nhận Rương về mở!";

            // Footer Actions
            GameObject footer = new GameObject("Footer", typeof(RectTransform));
            footer.transform.SetParent(win.transform, false);
            RectTransform frt = footer.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0.02f, 0.02f);
            frt.anchorMax = new Vector2(0.98f, 0.12f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            freeSupplyBtn = CreateBtn("FreeSupplyBtn", footer.transform, "NHẬN RƯƠNG TIẾP TẾ MIỄN PHÍ",
                DarkFantasyFrameStyle.EmeraldButton, new Vector2(0.01f, 0.08f), new Vector2(0.56f, 0.92f));
            freeSupplyBtnText = freeSupplyBtn.GetComponentInChildren<Text>();
            freeSupplyBtn.onClick.AddListener(OnClaimFreeSupplyChestClicked);

            Button goWheelBtn = CreateBtn("GoToWheelBtn", footer.transform, "MỞ VÒNG QUAY MAY MẮN",
                DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.59f, 0.08f), new Vector2(0.99f, 0.92f));
            goWheelBtn.onClick.AddListener(() =>
            {
                CloseInventory();
                if (ownerMenu != null && ownerMenu.LuckyWheel != null)
                {
                    ownerMenu.LuckyWheel.OpenWheel();
                }
            });

            BuildLootResultSubPopup(modalRoot.transform);
            modalRoot.SetActive(false);
        }

        private void BuildLootResultSubPopup(Transform parent)
        {
            lootResultPopup = new GameObject("LootResultPopup", typeof(RectTransform), typeof(Image));
            lootResultPopup.transform.SetParent(parent, false);
            RectTransform rrt = lootResultPopup.GetComponent<RectTransform>();
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            Image bg = lootResultPopup.GetComponent<Image>();
            bg.color = new Color(0.01f, 0.02f, 0.04f, 0.80f);
            bg.raycastTarget = true;

            GameObject card = new GameObject("LootCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(lootResultPopup.transform, false);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.24f, 0.22f);
            crt.anchorMax = new Vector2(0.76f, 0.78f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(card.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel);

            GameObject glow = new GameObject("LootGlow", typeof(RectTransform), typeof(Image));
            glow.transform.SetParent(card.transform, false);
            RectTransform grt = glow.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.15f, 0.55f);
            grt.anchorMax = new Vector2(0.85f, 1.05f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;
            Image gImg = glow.GetComponent<Image>();
            gImg.sprite = AureliaGraphicsUpgrader.GetSoftGlowSprite();
            gImg.color = new Color(1f, 0.78f, 0.24f, 0.35f);
            gImg.raycastTarget = false;

            lootResultTitleText = CreateText("LootTitle", card.transform, 24, new Color(1f, 0.85f, 0.26f),
                new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f), TextAnchor.MiddleCenter, FontStyle.Bold);

            lootResultBodyText = CreateText("LootBody", card.transform, 18, new Color(0.92f, 0.95f, 1f),
                new Vector2(0.07f, 0.24f), new Vector2(0.93f, 0.76f), TextAnchor.MiddleCenter, FontStyle.Normal);

            Button okBtn = CreateBtn("LootClaimOk", card.transform, "NHẬN VỀ TÚI",
                DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.26f, 0.06f), new Vector2(0.74f, 0.20f), true);
            okBtn.onClick.AddListener(() => lootResultPopup.SetActive(false));

            lootResultPopup.SetActive(false);
        }

        private Transform ResolveSafeContainer()
        {
            if (ownerMenu == null) return transform;
            return ownerMenu.transform.Find("SafeAreaContainer")
                ?? ownerMenu.transform.Find("SafeAreaRoot")
                ?? ownerMenu.transform;
        }

        public void RefreshInventoryUI()
        {
            if (modalRoot == null) return;

            for (int i = 0; i < spawnedCards.Count; i++)
            {
                if (spawnedCards[i] != null) Destroy(spawnedCards[i]);
            }
            spawnedCards.Clear();

            PlayerSaveDataDto save = JsonSaveService.Load();
            int totalQty = JsonSaveService.GetTotalInventoryCount(save);

            if (headerStatsText != null)
            {
                headerStatsText.text =
                    $"Tổng vật phẩm: {totalQty}   •   Vàng: {save.Gold:N0}   •   Kim Cương: {save.Diamonds:N0}   •   Vé Gợi Ý: {save.HintTokens}   •   Lượt Quay: {save.WheelFreeSpins}";
            }

            bool hasItems = save.InventoryItems != null && save.InventoryItems.Count > 0;
            if (emptyStateText != null)
            {
                emptyStateText.gameObject.SetActive(!hasItems);
            }

            if (hasItems)
            {
                for (int i = 0; i < save.InventoryItems.Count; i++)
                {
                    InventoryItemEntryDto item = save.InventoryItems[i];
                    if (item == null || item.Quantity <= 0) continue;
                    spawnedCards.Add(CreateItemCard(item));
                }
            }

            RefreshFreeSupplyButtonText();
            Canvas.ForceUpdateCanvases();
        }

        private GameObject CreateItemCard(InventoryItemEntryDto entry)
        {
            GameObject card = new GameObject($"InvCard_{entry.ItemId}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(cardsGridRoot, false);

            Image cardBg = card.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(cardBg, DarkFantasyFrameStyle.NeutralTintableFrame, true);
            cardBg.color = GetRarityCardTint(entry.Kind);

            // Top accent strip
            GameObject accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(card.transform, false);
            RectTransform art = accent.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0.02f, 0.94f);
            art.anchorMax = new Vector2(0.98f, 0.985f);
            art.offsetMin = Vector2.zero;
            art.offsetMax = Vector2.zero;
            Image accImg = accent.GetComponent<Image>();
            accImg.color = GetRarityAccentColor(entry.Kind);
            accImg.raycastTarget = false;

            // Icon container
            GameObject iconBg = new GameObject("IconBg", typeof(RectTransform), typeof(Image));
            iconBg.transform.SetParent(card.transform, false);
            RectTransform ibRt = iconBg.GetComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.04f, 0.34f);
            ibRt.anchorMax = new Vector2(0.30f, 0.88f);
            ibRt.offsetMin = Vector2.zero;
            ibRt.offsetMax = Vector2.zero;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(iconBg.GetComponent<Image>(), DarkFantasyFrameStyle.ObsidianPanel, false);

            GameObject iconImgGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconImgGo.transform.SetParent(iconBg.transform, false);
            RectTransform iiRt = iconImgGo.GetComponent<RectTransform>();
            iiRt.anchorMin = new Vector2(0.08f, 0.08f);
            iiRt.anchorMax = new Vector2(0.92f, 0.92f);
            iiRt.offsetMin = Vector2.zero;
            iiRt.offsetMax = Vector2.zero;
            Image iconImg = iconImgGo.GetComponent<Image>();
            iconImg.sprite = AureliaGraphicsUpgrader.GetInventoryItemSprite(entry.Kind);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Quantity badge
            GameObject qtyBadge = new GameObject("QtyBadge", typeof(RectTransform), typeof(Image));
            qtyBadge.transform.SetParent(iconBg.transform, false);
            RectTransform qrt = qtyBadge.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(0.55f, 0.02f);
            qrt.anchorMax = new Vector2(0.98f, 0.34f);
            qrt.offsetMin = Vector2.zero;
            qrt.offsetMax = Vector2.zero;
            Image qImg = qtyBadge.GetComponent<Image>();
            qImg.color = new Color(0.06f, 0.08f, 0.14f, 0.94f);
            qImg.raycastTarget = false;

            Text qtyTxt = CreateText("QtyTxt", qtyBadge.transform, 14, new Color(1f, 0.86f, 0.32f),
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
            qtyTxt.text = $"x{entry.Quantity}";

            // Title & Description
            Text nameTxt = CreateText("ItemName", card.transform, 18, GetRarityAccentColor(entry.Kind),
                new Vector2(0.33f, 0.68f), new Vector2(0.96f, 0.90f), TextAnchor.MiddleLeft, FontStyle.Bold);
            nameTxt.text = string.IsNullOrEmpty(entry.DisplayName) ? entry.ItemId : entry.DisplayName;

            Text descTxt = CreateText("ItemDesc", card.transform, 13, new Color(0.84f, 0.88f, 0.95f),
                new Vector2(0.33f, 0.32f), new Vector2(0.96f, 0.68f), TextAnchor.UpperLeft, FontStyle.Normal);
            descTxt.text = entry.Description;

            bool isConsumableTicket = entry.Kind == InventoryItemKind.HintPack || entry.Kind == InventoryItemKind.SpinTicket;
            string singleVerb = isConsumableTicket ? "DÙNG x1" : "MỞ x1";

            string capturedId = entry.ItemId;
            int capturedQty = entry.Quantity;

            if (capturedQty > 1)
            {
                Button openOneBtn = CreateBtn("OpenOneBtn", card.transform, singleVerb,
                    DarkFantasyFrameStyle.ArcaneBlueButton, new Vector2(0.04f, 0.06f), new Vector2(0.49f, 0.26f));
                openOneBtn.onClick.AddListener(() => OpenOrUseItem(capturedId, 1));

                Button openAllBtn = CreateBtn("OpenAllBtn", card.transform, isConsumableTicket ? $"DÙNG HẾT ({capturedQty})" : $"MỞ HẾT ({capturedQty})",
                    DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.51f, 0.06f), new Vector2(0.96f, 0.26f), true);
                openAllBtn.onClick.AddListener(() => OpenOrUseItem(capturedId, capturedQty));
            }
            else
            {
                Button openOneBtn = CreateBtn("OpenOneBtn", card.transform, isConsumableTicket ? "SỬ DỤNG NGAY" : "MỞ RƯƠNG NGAY",
                    DarkFantasyFrameStyle.GoldActionButton, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.26f), true);
                openOneBtn.onClick.AddListener(() => OpenOrUseItem(capturedId, 1));
            }

            return card;
        }

        private void OnClaimFreeSupplyChestClicked()
        {
            if (supplyCooldownRemaining > 0f) return;
            supplyCooldownRemaining = SupplyCooldownSeconds;
            JsonSaveService.AddInventoryItem(
                "CHEST_BRONZE",
                InventoryItemKind.BronzeChest,
                "Rương Đồng Chiến Thuật",
                "Rương Tiếp Tế: Chứa 100-180 Vàng, +1 Vé Gợi Ý & cơ hội Kim Cương.",
                1);
            ownerMenu?.OnInventoryUpdated();
            RefreshInventoryUI();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);

            ShowLootPopup("NHẬN RƯƠNG TIẾP TẾ!", "Bạn đã nhận +1 [Rương Đồng Chiến Thuật] vào Kho Đồ.\nHãy bấm [MỞ RƯƠNG NGAY] để lấy phần thưởng!");
        }

        private void OpenOrUseItem(string itemId, int count)
        {
            if (count <= 0) return;

            PlayerSaveDataDto save = JsonSaveService.Load();
            InventoryItemEntryDto target = null;
            if (save.InventoryItems != null)
            {
                for (int i = 0; i < save.InventoryItems.Count; i++)
                {
                    if (save.InventoryItems[i] != null && string.Equals(save.InventoryItems[i].ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                    {
                        target = save.InventoryItems[i];
                        break;
                    }
                }
            }
            if (target == null || target.Quantity <= 0) return;

            int actualCount = Mathf.Min(count, target.Quantity);
            InventoryItemKind kind = target.Kind;
            string itemTitle = target.DisplayName;

            if (!JsonSaveService.TryConsumeInventoryItem(itemId, actualCount))
            {
                return;
            }

            save = JsonSaveService.Load();
            int totalGold = 0;
            int totalGems = 0;
            int totalHints = 0;
            int totalSpins = 0;
            List<string> unlockedTitles = new List<string>();
            List<string> unlockedHeroes = new List<string>();

            for (int i = 0; i < actualCount; i++)
            {
                RollSingleItemReward(kind, save, ref totalGold, ref totalGems, ref totalHints, ref totalSpins, unlockedTitles, unlockedHeroes);
            }

            save.HintTokens += totalHints;
            save.WheelFreeSpins += totalSpins;
            JsonSaveService.Save(save);

            if (totalGold > 0 || totalGems > 0)
            {
                if (ownerMenu != null)
                {
                    ownerMenu.AddCurrency(totalGold, totalGems);
                }
                else
                {
                    PlayerCurrencyStore.AddCurrency(totalGold, totalGems);
                }
            }

            if (unlockedHeroes.Count > 0)
            {
                ownerMenu?.SyncUnlockedHeroesAfterChest();
            }

            ownerMenu?.OnInventoryUpdated();
            RefreshInventoryUI();
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.Victory);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Đã mở {actualCount}x {itemTitle}:");
            sb.AppendLine();
            if (totalGold > 0) sb.AppendLine($"• +{totalGold:N0} Vàng");
            if (totalGems > 0) sb.AppendLine($"• +{totalGems:N0} Kim Cương");
            if (totalHints > 0) sb.AppendLine($"• +{totalHints} Vé Gợi Ý Cờ Thế");
            if (totalSpins > 0) sb.AppendLine($"• +{totalSpins} Vé Quay May Mắn");
            for (int i = 0; i < unlockedTitles.Count; i++)
            {
                sb.AppendLine($"• Mở khóa Danh Hiệu mới: [{unlockedTitles[i]}]");
            }
            for (int i = 0; i < unlockedHeroes.Count; i++)
            {
                sb.AppendLine($"• CHIÊU MỘ TƯỚNG MỚI: [{unlockedHeroes[i]}] (Đã đặt vào Sảnh & Kho Tướng!)");
            }

            ShowLootPopup(actualCount > 1 ? $"MỞ {actualCount} RƯƠNG THÀNH CÔNG!" : "MỞ RƯƠNG THÀNH CÔNG!", sb.ToString().TrimEnd());
        }

        private void RollSingleItemReward(
            InventoryItemKind kind,
            PlayerSaveDataDto save,
            ref int totalGold,
            ref int totalGems,
            ref int totalHints,
            ref int totalSpins,
            List<string> unlockedTitles,
            List<string> unlockedHeroes)
        {
            switch (kind)
            {
                case InventoryItemKind.HintPack:
                    totalHints += 2;
                    return;

                case InventoryItemKind.SpinTicket:
                    totalSpins += 1;
                    return;

                case InventoryItemKind.BronzeChest:
                    totalGold += UnityEngine.Random.Range(100, 181);
                    if (UnityEngine.Random.value < 0.45f) totalGems += UnityEngine.Random.Range(3, 9);
                    if (UnityEngine.Random.value < 0.65f) totalHints += 1;
                    return;

                case InventoryItemKind.SilverChest:
                    totalGold += UnityEngine.Random.Range(200, 321);
                    totalGems += UnityEngine.Random.Range(12, 26);
                    totalHints += 1;
                    if (UnityEngine.Random.value < 0.45f) totalSpins += 1;
                    TryUnlockBonusHero(save, 0.15f, unlockedHeroes);
                    return;

                case InventoryItemKind.GoldChest:
                    totalGold += UnityEngine.Random.Range(350, 561);
                    totalGems += UnityEngine.Random.Range(30, 61);
                    totalHints += 2;
                    if (UnityEngine.Random.value < 0.80f) totalSpins += 1;
                    TryGrantRandomTitle(save, unlockedTitles);
                    TryUnlockBonusHero(save, 0.38f, unlockedHeroes);
                    return;

                case InventoryItemKind.RuneChest:
                    totalGold += UnityEngine.Random.Range(160, 261);
                    totalGems += UnityEngine.Random.Range(25, 46);
                    totalHints += 2;
                    if (!TryGrantRandomTitle(save, unlockedTitles))
                    {
                        totalGems += 35;
                    }
                    TryUnlockBonusHero(save, 0.55f, unlockedHeroes);
                    return;
            }
        }

        private static bool TryGrantRandomTitle(PlayerSaveDataDto save, List<string> outUnlocked)
        {
            if (save == null) return false;
            if (save.UnlockedTitles == null) save.UnlockedTitles = new List<string>();
            List<string> candidates = new List<string>();
            for (int i = 0; i < RuneRareTitles.Length; i++)
            {
                if (!save.UnlockedTitles.Contains(RuneRareTitles[i]))
                {
                    candidates.Add(RuneRareTitles[i]);
                }
            }
            if (candidates.Count == 0) return false;
            string picked = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            save.UnlockedTitles.Add(picked);
            save.ActiveTitle = picked;
            outUnlocked.Add(picked);
            return true;
        }

        private void TryUnlockBonusHero(PlayerSaveDataDto save, float chance, List<string> outUnlockedHeroes)
        {
            if (ownerMenu == null || save == null || UnityEngine.Random.value > chance) return;
            List<CharacterStats> missing = ownerMenu.GetMissingTemplateHeroes(save);
            if (missing.Count == 0) return;

            CharacterStats picked = missing[UnityEngine.Random.Range(0, missing.Count)];
            if (picked == null) return;
            string heroId = !string.IsNullOrEmpty(picked.CharacterID) ? picked.CharacterID : picked.name;
            if (!save.UnlockedHeroIds.Contains(heroId))
            {
                save.UnlockedHeroIds.Add(heroId);
                save.ShowcaseHeroId = heroId;
                outUnlockedHeroes.Add(picked.CharacterName);
            }
        }

        private void ShowLootPopup(string title, string body)
        {
            if (lootResultPopup == null) return;
            lootResultPopup.SetActive(true);
            lootResultPopup.transform.SetAsLastSibling();
            if (lootResultTitleText != null) lootResultTitleText.text = title;
            if (lootResultBodyText != null) lootResultBodyText.text = body;
        }

        private void RefreshFreeSupplyButtonText()
        {
            if (freeSupplyBtn == null || freeSupplyBtnText == null) return;
            if (supplyCooldownRemaining > 0.1f)
            {
                freeSupplyBtn.interactable = false;
                freeSupplyBtnText.text = $"TIẾP TẾ SAU {Mathf.CeilToInt(supplyCooldownRemaining)}s";
            }
            else
            {
                freeSupplyBtn.interactable = true;
                freeSupplyBtnText.text = "NHẬN RƯƠNG TIẾP TẾ MIỄN PHÍ (+1 Rương Đồng)";
            }
        }

        private static Color GetRarityCardTint(InventoryItemKind kind)
        {
            return kind switch
            {
                InventoryItemKind.SilverChest => new Color(0.11f, 0.16f, 0.25f, 0.96f),
                InventoryItemKind.GoldChest => new Color(0.22f, 0.16f, 0.08f, 0.96f),
                InventoryItemKind.RuneChest => new Color(0.16f, 0.11f, 0.26f, 0.96f),
                InventoryItemKind.HintPack => new Color(0.08f, 0.17f, 0.24f, 0.96f),
                InventoryItemKind.SpinTicket => new Color(0.21f, 0.11f, 0.16f, 0.96f),
                _ => new Color(0.16f, 0.12f, 0.09f, 0.96f)
            };
        }

        private static Color GetRarityAccentColor(InventoryItemKind kind)
        {
            return kind switch
            {
                InventoryItemKind.SilverChest => new Color(0.76f, 0.90f, 1.00f, 1f),
                InventoryItemKind.GoldChest => new Color(1.00f, 0.80f, 0.24f, 1f),
                InventoryItemKind.RuneChest => new Color(0.78f, 0.56f, 1.00f, 1f),
                InventoryItemKind.HintPack => new Color(0.36f, 0.88f, 1.00f, 1f),
                InventoryItemKind.SpinTicket => new Color(1.00f, 0.58f, 0.42f, 1f),
                _ => new Color(0.88f, 0.62f, 0.34f, 1f)
            };
        }

        private Text CreateText(string name, Transform parent, int size, Color color, Vector2 aMin, Vector2 aMax, TextAnchor align, FontStyle style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Text t = go.GetComponent<Text>();
            t.font = uiFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            return t;
        }

        private Button CreateBtn(string name, Transform parent, string label, DarkFantasyFrameStyle style, Vector2 aMin, Vector2 aMax, bool withSheen = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(img, style, false, withSheen);

            Text t = CreateText("Label", go.transform, 15, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.text = label;
            return go.GetComponent<Button>();
        }
    }
}
