using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Antigravity.UI
{
    public class FigmaMobilePrepUI : MonoBehaviour
    {
        [Header("Top Header Bar")]
        public Text PlayerHpText;
        public Text OpponentHpText;
        public Text RoundText;
        public Text TimerText;

        [Header("Synergies")]
        public Text SynergyDragonText;
        public Text SynergyMageText;
        public Text CapacityText;

        [Header("Board Slots (Player Allied Grid)")]
        public Button[] AlliedGridSlots;
        public Text[] SlotUnitNameTexts;
        public Image[] SlotUnitPortraits;

        [Header("Bench (Hàng Chờ)")]
        public Text BenchCounterText;
        public Button[] BenchSlots;
        public Button AddBenchSlotButton;

        [Header("Recruit Shop (Chiêu Mộ)")]
        public Text LevelXpText;
        public Button BuyXpButton;
        public Button RerollShopButton;
        public GameObject[] ShopCardObjects;
        public Button[] ShopBuyButtons;
        public Text[] ShopUnitNameTexts;
        public Text[] ShopUnitCostTexts;

        [Header("Bottom Dock")]
        public Text GoldText;
        public Text InterestText;
        public Button ReadyButton;

        [Header("Sell Character Feature (Bán Nhân Vật)")]
        public Button SellUnitButton;
        public Text SellUnitText;

        [Header("Navigation")]
        public string CombatSceneName = "CombatScene";
        public string LobbySceneName = "MainMenuScene";

        // Internal State
        private int currentGold = 18;
        private int currentXp = 12;
        private int currentLevel = 6;
        private int maxXp = 32;
        private float prepTimer = 18f;
        private int selectedSlotIndex = -1;
        private bool isReady = false;

        private struct UnitData
        {
            public string Name;
            public int Cost;
            public string Synergy;
            public UnitData(string n, int c, string s) { Name = n; Cost = c; Synergy = s; }
        }

        private UnitData[] shopPool = new UnitData[]
        {
            new UnitData("Thiên Long", 3, "Long tộc"),
            new UnitData("Kiếm sĩ", 2, "Chiến binh"),
            new UnitData("Nguyệt sư", 3, "Pháp sư"),
            new UnitData("Cổ thụ", 1, "Hộ vệ"),
            new UnitData("Lôi Thần", 4, "Long tộc"),
            new UnitData("Băng Pháp", 2, "Pháp sư")
        };

        private string[] boardUnits = new string[]
        {
            "Thiên Long", "Kiếm sĩ", "Nguyệt sư", "Cổ thụ", "", ""
        };

        private void Start()
        {
            UpdateGoldUI();
            UpdateXpUI();
            RefreshShop();

            if (BuyXpButton != null) BuyXpButton.onClick.AddListener(OnBuyXpClicked);
            if (RerollShopButton != null) RerollShopButton.onClick.AddListener(OnRerollShopClicked);
            if (ReadyButton != null) ReadyButton.onClick.AddListener(OnReadyClicked);
            if (AddBenchSlotButton != null) AddBenchSlotButton.onClick.AddListener(OnAddBenchSlotClicked);
            if (SellUnitButton != null) SellUnitButton.onClick.AddListener(OnSellUnitClicked);

            // Bind allied grid click (swap mechanism)
            if (AlliedGridSlots != null)
            {
                for (int i = 0; i < AlliedGridSlots.Length; i++)
                {
                    int idx = i;
                    AlliedGridSlots[i].onClick.AddListener(() => OnGridSlotClicked(idx));
                }
            }

            // Bind shop buy buttons
            if (ShopBuyButtons != null)
            {
                for (int i = 0; i < ShopBuyButtons.Length; i++)
                {
                    int idx = i;
                    ShopBuyButtons[i].onClick.AddListener(() => OnBuyShopCard(idx));
                }
            }

            RefreshBoardUI();
        }

        private void Update()
        {
            if (isReady) return;

            if (prepTimer > 0f)
            {
                prepTimer -= Time.deltaTime;
                int seconds = Mathf.Max(0, (int)prepTimer);
                if (TimerText != null)
                {
                    TimerText.text = $"00:{(seconds < 10 ? "0" : "")}{seconds}";
                }

                if (prepTimer <= 0f)
                {
                    OnReadyClicked();
                }
            }
        }

        public void OnGridSlotClicked(int index)
        {
            if (selectedSlotIndex == -1)
            {
                selectedSlotIndex = index;
                HighlightSlot(index, true);
            }
            else
            {
                // Swap units
                string temp = boardUnits[selectedSlotIndex];
                boardUnits[selectedSlotIndex] = boardUnits[index];
                boardUnits[index] = temp;

                HighlightSlot(selectedSlotIndex, false);
                selectedSlotIndex = -1;
                RefreshBoardUI();
            }
        }

        private void HighlightSlot(int index, bool highlight)
        {
            if (AlliedGridSlots != null && index >= 0 && index < AlliedGridSlots.Length)
            {
                Image img = AlliedGridSlots[index].GetComponent<Image>();
                if (img != null)
                {
                    img.color = highlight ? new Color(0f, 0.94f, 1f, 0.8f) : new Color(0.12f, 0.18f, 0.28f, 0.95f);
                }
            }
        }

        private void RefreshBoardUI()
        {
            if (SlotUnitNameTexts == null) return;
            for (int i = 0; i < SlotUnitNameTexts.Length; i++)
            {
                if (i < boardUnits.Length && SlotUnitNameTexts[i] != null)
                {
                    SlotUnitNameTexts[i].text = string.IsNullOrEmpty(boardUnits[i]) ? "Trống" : boardUnits[i];
                    SlotUnitNameTexts[i].color = string.IsNullOrEmpty(boardUnits[i]) ? new Color(0.4f, 0.5f, 0.6f) : Color.white;
                }
            }
        }

        private void OnBuyXpClicked()
        {
            if (currentGold >= 4)
            {
                currentGold -= 4;
                currentXp += 4;
                if (currentXp >= maxXp)
                {
                    currentLevel++;
                    currentXp -= maxXp;
                    maxXp += 16;
                }
                UpdateGoldUI();
                UpdateXpUI();
            }
        }

        private void OnRerollShopClicked()
        {
            if (currentGold >= 2)
            {
                currentGold -= 2;
                UpdateGoldUI();
                RefreshShop();
            }
        }

        private void RefreshShop()
        {
            if (ShopUnitNameTexts == null || ShopUnitCostTexts == null) return;
            for (int i = 0; i < ShopUnitNameTexts.Length; i++)
            {
                if (i < ShopBuyButtons.Length && ShopBuyButtons[i] != null)
                {
                    ShopBuyButtons[i].interactable = true;
                }
                if (i < ShopCardObjects.Length && ShopCardObjects[i] != null)
                {
                    ShopCardObjects[i].SetActive(true);
                }

                int randIndex = (i + Random.Range(0, shopPool.Length)) % shopPool.Length;
                UnitData data = shopPool[randIndex];

                if (ShopUnitNameTexts[i] != null) ShopUnitNameTexts[i].text = data.Name;
                if (ShopUnitCostTexts[i] != null) ShopUnitCostTexts[i].text = $"{data.Cost} Vàng";
            }
        }

        private void OnBuyShopCard(int index)
        {
            if (index < 0 || index >= ShopUnitCostTexts.Length) return;
            string costStr = ShopUnitCostTexts[index].text.Replace(" Vàng", "").Trim();
            int cost = 2;
            int.TryParse(costStr, out cost);

            if (currentGold >= cost)
            {
                currentGold -= cost;
                UpdateGoldUI();

                if (ShopBuyButtons != null && index < ShopBuyButtons.Length && ShopBuyButtons[index] != null)
                {
                    ShopBuyButtons[index].interactable = false;
                }
                if (ShopCardObjects != null && index < ShopCardObjects.Length && ShopCardObjects[index] != null)
                {
                    // Dim or hide bought card
                    Image img = ShopCardObjects[index].GetComponent<Image>();
                    if (img != null) img.color = new Color(0.1f, 0.12f, 0.16f, 0.5f);
                }
            }
        }

        private void OnAddBenchSlotClicked()
        {
            if (currentGold >= 3)
            {
                currentGold -= 3;
                UpdateGoldUI();
                if (BenchCounterText != null) BenchCounterText.text = "Hàng chờ 4/5";
            }
        }

        private void OnSellUnitClicked()
        {
            int refund = 2;
            currentGold += refund;
            UpdateGoldUI();
            if (SellUnitText != null) SellUnitText.text = $"BÁN TƯỚNG (+{refund} Vàng)";
            Debug.Log($"[PrepUI] Đã bán nhân vật, nhận lại {refund} Vàng!");
        }

        private void OnReadyClicked()
        {
            if (isReady) return;
            isReady = true;

            if (ReadyButton != null)
            {
                Text label = ReadyButton.GetComponentInChildren<Text>();
                if (label != null) label.text = "VÀO TRẬN...";
            }

            StartCoroutine(TransitionToCombat());
        }

        private IEnumerator TransitionToCombat()
        {
            yield return new WaitForSeconds(0.5f);
            SceneManager.LoadScene(CombatSceneName);
        }

        private void UpdateGoldUI()
        {
            if (GoldText != null) GoldText.text = $"🪙 {currentGold}";
            if (InterestText != null) InterestText.text = "Dự đoán +5 vàng";
        }

        private void UpdateXpUI()
        {
            if (LevelXpText != null)
            {
                LevelXpText.text = $"Cấp {currentLevel} · {currentXp}/{maxXp} XP";
            }
        }
    }
}
