using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Antigravity.UI
{
    public class FigmaMobileCombatUI : MonoBehaviour
    {
        [Header("Top Header Bar")]
        public Text PlayerHpText;
        public Text OpponentHpText;
        public Slider PlayerHpSlider;
        public Slider OpponentHpSlider;
        public Text RoundText;
        public Text TimerText;

        [Header("Synergies")]
        public Text SynergyDragonText;
        public Text SynergyMageText;
        public Text CapacityText;

        [Header("Skill Notification Banner")]
        public GameObject SkillBannerObject;
        public Text SkillBannerTitleText;
        public Text SkillBannerDescText;

        [Header("Battlefield Units & Floating Numbers")]
        public RectTransform[] AlliedUnitRects;
        public RectTransform[] EnemyUnitRects;
        public Text FloatingDamageText;
        public RectTransform LightningLineRect;

        [Header("Tactical Spells (Ấn Chú Chiến Thuật)")]
        public Button SpellLightningButton;
        public Button SpellBarrierButton;
        public Button SpellHealButton;
        public Text SpellLightningUsesText;
        public Text SpellBarrierUsesText;
        public Text SpellHealUsesText;
        public Text AvailableSpellsText;

        [Header("Victory / Defeat Modal")]
        public GameObject ResultModal;
        public Text ResultTitleText;
        public Text ResultDescText;
        public Button NextRoundButton;
        public Button ReturnLobbyButton;

        [Header("Scene Navigation")]
        public string PrepSceneName = "PrepScene";
        public string LobbySceneName = "MainMenuScene";

        // Combat Simulation State
        private int playerHp = 92;
        private int opponentHp = 76;
        private float combatTimer = 12f;
        private bool combatEnded = false;
        private int lightningUses = 1;
        private int barrierUses = 1;
        private int healUses = 1;
        private Vector2 initialFloatingTextPos;
        private bool hasInitialFloatingTextPos = false;
        private Coroutine floatingTextCoroutine;
        private Coroutine lightningCoroutine;

        private void Start()
        {
            UpdateHpBars();
            UpdateAvailableSpellsText();

            if (FloatingDamageText != null)
            {
                initialFloatingTextPos = FloatingDamageText.rectTransform.anchoredPosition;
                hasInitialFloatingTextPos = true;
            }

            if (SpellLightningButton != null) SpellLightningButton.onClick.AddListener(OnCastLightningSpell);
            if (SpellBarrierButton != null) SpellBarrierButton.onClick.AddListener(OnCastBarrierSpell);
            if (SpellHealButton != null) SpellHealButton.onClick.AddListener(OnCastHealSpell);

            if (NextRoundButton != null) NextRoundButton.onClick.AddListener(() => SceneManager.LoadScene(PrepSceneName));
            if (ReturnLobbyButton != null) ReturnLobbyButton.onClick.AddListener(() => SceneManager.LoadScene(LobbySceneName));

            if (ResultModal != null) ResultModal.SetActive(false);
            if (LightningLineRect != null) LightningLineRect.gameObject.SetActive(false);
            if (FloatingDamageText != null) FloatingDamageText.gameObject.SetActive(false);

            StartCoroutine(CombatSimulationRoutine());
        }

        private void Update()
        {
            if (combatEnded) return;

            if (combatTimer > 0f)
            {
                combatTimer -= Time.deltaTime;
                int seconds = Mathf.Max(0, (int)combatTimer);
                if (TimerText != null)
                {
                    TimerText.text = $"00:{(seconds < 10 ? "0" : "")}{seconds}";
                }

                if (combatTimer <= 0f)
                {
                    EndCombat(true);
                }
            }
        }

        private IEnumerator CombatSimulationRoutine()
        {
            yield return new WaitForSeconds(1.5f);

            // Turn 1: Thien Long casts lightning attack
            TriggerSkillBanner("⚡ Thiên Long tung Lôi kích", "Gây 348 sát thương lên hàng sau!");
            ShowDamageEffect(248, true);
            opponentHp = Mathf.Max(0, opponentHp - 28);
            UpdateHpBars();

            yield return new WaitForSeconds(3f);

            // Turn 2: Opponent counter-attack
            TriggerSkillBanner("⚔ Varu phản kích", "Hộ vệ Varu chặn đòn thành công!");
            ShowDamageEffect(120, false);
            playerHp = Mathf.Max(0, playerHp - 16);
            UpdateHpBars();

            yield return new WaitForSeconds(3.5f);

            // Turn 3: Team ultimate combo
            TriggerSkillBanner("✨ Nguyệt pháp sư khai mở Bí thuật", "Toàn đội nhận hiệu ứng Tăng Công +30%!");
            ShowDamageEffect(348, true);
            opponentHp = Mathf.Max(0, opponentHp - 35);
            UpdateHpBars();

            yield return new WaitForSeconds(3f);

            if (!combatEnded)
            {
                EndCombat(playerHp > 0);
            }
        }

        private void TriggerSkillBanner(string title, string desc)
        {
            if (SkillBannerTitleText != null) SkillBannerTitleText.text = title;
            if (SkillBannerDescText != null) SkillBannerDescText.text = desc;
            if (SkillBannerObject != null)
            {
                SkillBannerObject.SetActive(true);
            }
        }

        private void ShowDamageEffect(int damage, bool isEnemyTarget)
        {
            if (FloatingDamageText != null)
            {
                if (floatingTextCoroutine != null)
                {
                    StopCoroutine(floatingTextCoroutine);
                }
                if (hasInitialFloatingTextPos)
                {
                    FloatingDamageText.rectTransform.anchoredPosition = initialFloatingTextPos;
                }
                FloatingDamageText.gameObject.SetActive(true);
                FloatingDamageText.text = $"-{damage}";
                FloatingDamageText.color = isEnemyTarget ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.3f, 0.3f);
                floatingTextCoroutine = StartCoroutine(FadeOutFloatingText(FloatingDamageText));
            }

            if (LightningLineRect != null && isEnemyTarget)
            {
                if (lightningCoroutine != null)
                {
                    StopCoroutine(lightningCoroutine);
                }
                LightningLineRect.gameObject.SetActive(true);
                lightningCoroutine = StartCoroutine(HideLightning());
            }
        }

        private IEnumerator HideLightning()
        {
            yield return new WaitForSeconds(0.4f);
            if (LightningLineRect != null) LightningLineRect.gameObject.SetActive(false);
            lightningCoroutine = null;
        }

        private IEnumerator FadeOutFloatingText(Text txt)
        {
            float elapsed = 0f;
            Vector2 startPos = hasInitialFloatingTextPos ? initialFloatingTextPos : txt.rectTransform.anchoredPosition;
            while (elapsed < 1f)
            {
                elapsed += Time.deltaTime;
                txt.rectTransform.anchoredPosition = startPos + new Vector2(0f, elapsed * 40f);
                yield return null;
            }
            txt.gameObject.SetActive(false);
            txt.rectTransform.anchoredPosition = startPos;
            floatingTextCoroutine = null;
        }

        private void OnCastLightningSpell()
        {
            if (lightningUses <= 0 || combatEnded) return;
            lightningUses--;
            if (SpellLightningUsesText != null) SpellLightningUsesText.text = "0/1";
            if (SpellLightningButton != null) SpellLightningButton.interactable = false;
            UpdateAvailableSpellsText();

            TriggerSkillBanner("⚡ Ấn chú: Lôi Kích", "Gây bộc phá 348 sát thương sét diện rộng!");
            ShowDamageEffect(348, true);
            opponentHp = Mathf.Max(0, opponentHp - 25);
            UpdateHpBars();

            if (opponentHp <= 0) EndCombat(true);
        }

        private void OnCastBarrierSpell()
        {
            if (barrierUses <= 0 || combatEnded) return;
            barrierUses--;
            if (SpellBarrierUsesText != null) SpellBarrierUsesText.text = "0/1";
            if (SpellBarrierButton != null) SpellBarrierButton.interactable = false;
            UpdateAvailableSpellsText();

            TriggerSkillBanner("🛡 Ấn chú: Kết Giới", "Tạo khiên bảo vệ toàn đội +200 Shield!");
            playerHp = Mathf.Min(100, playerHp + 10);
            UpdateHpBars();
        }

        private void OnCastHealSpell()
        {
            if (healUses <= 0 || combatEnded) return;
            healUses--;
            if (SpellHealUsesText != null) SpellHealUsesText.text = "0/1";
            if (SpellHealButton != null) SpellHealButton.interactable = false;
            UpdateAvailableSpellsText();

            TriggerSkillBanner("💚 Ấn chú: Hồi Phục", "Hồi phục 250 HP cho linh thú!");
            playerHp = Mathf.Min(100, playerHp + 20);
            UpdateHpBars();
        }

        private void UpdateAvailableSpellsText()
        {
            if (AvailableSpellsText != null)
            {
                int remaining = lightningUses + barrierUses + healUses;
                AvailableSpellsText.text = $"{remaining}/3 khả dụng";
            }
        }

        private void UpdateHpBars()
        {
            if (PlayerHpText != null) PlayerHpText.text = $"💚 {playerHp}";
            if (OpponentHpText != null) OpponentHpText.text = $"💚 {opponentHp}";
            if (PlayerHpSlider != null) PlayerHpSlider.value = playerHp / 100f;
            if (OpponentHpSlider != null) OpponentHpSlider.value = opponentHp / 100f;
        }

        private void EndCombat(bool victory)
        {
            combatEnded = true;
            if (ResultModal != null)
            {
                ResultModal.SetActive(true);
                if (ResultTitleText != null)
                {
                    ResultTitleText.text = victory ? "🏆 CHIẾN THẮNG!" : "THẤT BẠI";
                    ResultTitleText.color = victory ? new Color(1f, 0.85f, 0.2f) : new Color(0.9f, 0.3f, 0.3f);
                }
                if (ResultDescText != null)
                {
                    ResultDescText.text = victory ?
                        "Bạn đã đánh bại Varu tại Vòng 3-2!\nNhận thưởng: +5 Vàng · +2 Điểm Xếp Hạng." :
                        "Đội hình của bạn đã dừng bước tại Vòng 3-2.";
                }
            }
        }
    }
}
