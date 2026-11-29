using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Antigravity.UI
{
    public class FigmaMobileLobbyUI : MonoBehaviour
    {
        [Header("Global Header")]
        public Text PlayerNameText;
        public Text PlayerRankText;
        public Text GoldText;
        public Text DiamondText;
        public Image PlayerAvatarImage;

        [Header("Screens / Panels")]
        public GameObject PanelSanh;     // Screen 01 - Sảnh triệu hồi
        public GameObject PanelBoBai;    // Screen 02 - Bộ bài
        public GameObject PanelCuaHang;  // Screen 03 - Cửa hàng

        [Header("Bottom Nav Buttons")]
        public Button NavBtnSanh;
        public Button NavBtnBoBai;
        public Button NavBtnChienDau;
        public Button NavBtnCuaHang;
        public Button NavBtnDoi;

        [Header("Nav Visual Indicators")]
        public Text NavIconSanh;
        public Text NavIconBoBai;
        public Text NavIconChienDau;
        public Text NavIconCuaHang;
        public Text NavIconDoi;
        public Text NavLabelSanh;
        public Text NavLabelBoBai;
        public Text NavLabelChienDau;
        public Text NavLabelCuaHang;
        public Text NavLabelDoi;

        [Header("Screen 01: Sảnh Triệu Hồi")]
        public Button SummonBannerButton;
        public Button FindMatchButton;
        public Button ClaimDailyRewardButton;
        public Text ClaimDailyButtonText;
        public Button QuestDetailButton;
        public Text QuestProgressText;

        [Header("Screen 02: Bộ Bài")]
        public Button EditDeckButton;
        public Button FilterAllButton;
        public Button FilterLongTocButton;
        public Button FilterPhapSuButton;
        public Button FilterHoVeButton;
        public GameObject[] CardItems;

        [Header("Screen 03: Cửa Hàng")]
        public Button BuySpecialPackButton;
        public Button BuySwordButton;
        public Button BuyArmorButton;
        public Button ClaimDailySupplyButton;
        public Text DailySupplyButtonText;

        [Header("Matchmaking & Notification Popups")]
        public GameObject MatchmakingModal;
        public Text MatchmakingStatusText;
        public GameObject DialogModal;
        public Text DialogTitleText;
        public Text DialogContentText;
        public Button DialogCloseButton;

        [Header("Scene Navigation")]
        public string PrepSceneName = "PrepScene";

        // State
        private int gold = 2480;
        private int diamonds = 360;
        private bool dailyClaimed = false;
        private bool supplyClaimed = false;
        private Coroutine matchmakingCoroutine;

        private readonly Color activeColor = new Color(0.96f, 0.65f, 0.15f, 1f);     // Gold #F5A623
        private readonly Color inactiveColor = new Color(0.58f, 0.64f, 0.72f, 0.8f); // Slate #94A3B8

        private void Start()
        {
            UpdateCurrencyUI();

            // Setup Navigation Listeners
            if (NavBtnSanh != null) NavBtnSanh.onClick.AddListener(() => SwitchTab(0));
            if (NavBtnBoBai != null) NavBtnBoBai.onClick.AddListener(() => SwitchTab(1));
            if (NavBtnChienDau != null) NavBtnChienDau.onClick.AddListener(OnFindMatchClicked);
            if (NavBtnCuaHang != null) NavBtnCuaHang.onClick.AddListener(() => SwitchTab(2));
            if (NavBtnDoi != null) NavBtnDoi.onClick.AddListener(OnGuildClicked);

            // Screen 01 Listeners
            if (SummonBannerButton != null) SummonBannerButton.onClick.AddListener(OnSummonBannerClicked);
            if (FindMatchButton != null) FindMatchButton.onClick.AddListener(OnFindMatchClicked);
            if (ClaimDailyRewardButton != null) ClaimDailyRewardButton.onClick.AddListener(OnClaimDailyReward);
            if (QuestDetailButton != null) QuestDetailButton.onClick.AddListener(OnQuestDetailClicked);

            // Screen 02 Listeners
            if (EditDeckButton != null) EditDeckButton.onClick.AddListener(() => ShowDialog("Chỉnh sửa Bộ bài", "Đang mở trình biên soạn bộ bài: 20/20 lá hiện hành [Thiên Long thức tỉnh]."));
            if (FilterAllButton != null) FilterAllButton.onClick.AddListener(() => FilterCards("all"));
            if (FilterLongTocButton != null) FilterLongTocButton.onClick.AddListener(() => FilterCards("longtoc"));
            if (FilterPhapSuButton != null) FilterPhapSuButton.onClick.AddListener(() => FilterCards("phapsu"));
            if (FilterHoVeButton != null) FilterHoVeButton.onClick.AddListener(() => FilterCards("hove"));

            // Screen 03 Listeners
            if (BuySpecialPackButton != null) BuySpecialPackButton.onClick.AddListener(OnBuySpecialPack);
            if (BuySwordButton != null) BuySwordButton.onClick.AddListener(() => BuyEquipment("Kiếm vô cực", 450, "+20 Công · +15% chí mạng"));
            if (BuyArmorButton != null) BuyArmorButton.onClick.AddListener(() => BuyEquipment("Giáp cổ ngữ", 350, "+200 HP · +10 Giáp"));
            if (ClaimDailySupplyButton != null) ClaimDailySupplyButton.onClick.AddListener(OnClaimDailySupply);

            if (DialogCloseButton != null) DialogCloseButton.onClick.AddListener(() => DialogModal?.SetActive(false));
            if (DialogModal != null) DialogModal.SetActive(false);
            if (MatchmakingModal != null) MatchmakingModal.SetActive(false);

            // Default to Screen 01 (Sảnh)
            SwitchTab(0);
        }

        public void SwitchTab(int tabIndex)
        {
            if (PanelSanh != null) PanelSanh.SetActive(tabIndex == 0);
            if (PanelBoBai != null) PanelBoBai.SetActive(tabIndex == 1);
            if (PanelCuaHang != null) PanelCuaHang.SetActive(tabIndex == 2);

            SetNavState(NavIconSanh, NavLabelSanh, tabIndex == 0);
            SetNavState(NavIconBoBai, NavLabelBoBai, tabIndex == 1);
            SetNavState(NavIconChienDau, NavLabelChienDau, false);
            SetNavState(NavIconCuaHang, NavLabelCuaHang, tabIndex == 2);
            SetNavState(NavIconDoi, NavLabelDoi, false);
        }

        private void SetNavState(Text icon, Text label, bool isActive)
        {
            Color c = isActive ? activeColor : inactiveColor;
            if (icon != null) icon.color = c;
            if (label != null)
            {
                label.color = c;
                label.fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        public void OnFindMatchClicked()
        {
            if (matchmakingCoroutine != null) StopCoroutine(matchmakingCoroutine);
            matchmakingCoroutine = StartCoroutine(SimulateMatchmaking());
        }

        private IEnumerator SimulateMatchmaking()
        {
            if (MatchmakingModal != null) MatchmakingModal.SetActive(true);

            float timer = 0f;
            while (timer < 2.0f)
            {
                timer += Time.deltaTime;
                if (MatchmakingStatusText != null)
                {
                    MatchmakingStatusText.text = $"Đang tìm đối thủ... (00:0{(int)timer})\nBậc xếp hạng: Bạch Kim III";
                }
                yield return null;
            }

            if (MatchmakingStatusText != null)
            {
                MatchmakingStatusText.text = "Đã tìm thấy đối thủ: Varu (Lv.25)!\nĐang tiến vào Chuẩn bị đội hình...";
            }

            yield return new WaitForSeconds(0.8f);

            if (MatchmakingModal != null) MatchmakingModal.SetActive(false);
            SceneManager.LoadScene(PrepSceneName);
        }

        private void OnSummonBannerClicked()
        {
            if (diamonds >= 100)
            {
                diamonds -= 100;
                UpdateCurrencyUI();
                ShowDialog("Triệu Hồi Thiên Long", "Chúc mừng bạn đã triệu hồi thành công: [Thiên Long - Arcana SSR]!\nLinh thú đã được thêm vào Bộ sưu tập.");
            }
            else
            {
                ShowDialog("Thiếu Kim Cương", "Bạn cần ít nhất 100 Kim Cương để thực hiện triệu hồi đặc biệt.");
            }
        }

        private void OnClaimDailyReward()
        {
            if (!dailyClaimed)
            {
                dailyClaimed = true;
                gold += 100;
                UpdateCurrencyUI();
                if (ClaimDailyButtonText != null) ClaimDailyButtonText.text = "Đã nhận";
                if (ClaimDailyRewardButton != null) ClaimDailyRewardButton.interactable = false;
                ShowDialog("Nhận Quà Điểm Danh", "Bạn nhận được 100 Vàng danh dự cho ngày đăng nhập thứ 3!");
            }
        }

        private void OnQuestDetailClicked()
        {
            ShowDialog("Hành Trình Hôm Nay", "Nhiệm vụ: Bậc thầy triệu hồi (7/10 trận thắng)\nThắng thêm 3 trận nữa để nhận Rương Huyền Thoại + 500 Vàng!");
        }

        private void FilterCards(string filter)
        {
            // Simple visual feedback
            Debug.Log($"[FigmaMobileLobbyUI] Lọc thẻ theo danh mục: {filter}");
        }

        private void OnBuySpecialPack()
        {
            if (diamonds >= 120)
            {
                diamonds -= 120;
                UpdateCurrencyUI();
                ShowDialog("Mở Gói Di Sản Thiên Long", "Bạn nhận được 5 lá bài:\n• 1x Thiên Long (SR)\n• 2x Kiếm sĩ tinh tú (R)\n• 2x Thần chú Lôi kích");
            }
            else
            {
                ShowDialog("Không đủ Kim Cương", "Gói này cần 120 Kim Cương.");
            }
        }

        private void BuyEquipment(string itemName, int cost, string stat)
        {
            if (gold >= cost)
            {
                gold -= cost;
                UpdateCurrencyUI();
                ShowDialog("Mua Trang Bị Thành Công", $"Đã trang bị {itemName} ({stat}) vào kho chiến thuật!");
            }
            else
            {
                ShowDialog("Thiếu Vàng", $"Bạn cần {cost} Vàng để mua {itemName}. Hãy tham gia Đấu xếp hạng để kiếm thêm vàng!");
            }
        }

        private void OnClaimDailySupply()
        {
            if (!supplyClaimed)
            {
                supplyClaimed = true;
                gold += 50;
                UpdateCurrencyUI();
                if (DailySupplyButtonText != null) DailySupplyButtonText.text = "04:12";
                if (ClaimDailySupplyButton != null) ClaimDailySupplyButton.interactable = false;
                ShowDialog("Gói Tiếp Tế Hàng Ngày", "Nhận thành công 50 Vàng và 1 Thẻ Hộ vệ ngẫu nhiên!");
            }
        }

        private void OnGuildClicked()
        {
            ShowDialog("Bang Hội / Đội", "Bang hội: [Thiên Long Quân Đoàn]\nCấp: 5 | Thành viên: 28/30\nĐang xếp hạng #12 Toàn máy chủ.");
        }

        public void ShowDialog(string title, string content)
        {
            if (DialogTitleText != null) DialogTitleText.text = title;
            if (DialogContentText != null) DialogContentText.text = content;
            if (DialogModal != null) DialogModal.SetActive(true);
        }

        private void UpdateCurrencyUI()
        {
            if (GoldText != null) GoldText.text = gold.ToString("N0");
            if (DiamondText != null) DiamondText.text = diamonds.ToString("N0");
        }
    }
}
