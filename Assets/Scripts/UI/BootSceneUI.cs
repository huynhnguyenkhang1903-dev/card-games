using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Antigravity.UI
{
    public class BootSceneUI : MonoBehaviour
    {
        [Header("UI References")]
        public Slider LoadingProgressBar;
        public Text ProgressPercentText;
        public Text LoadingStatusText;
        public Text LoreTipText;
        public CanvasGroup FadeCanvasGroup;

        [Header("Settings")]
        public string NextSceneName = "MainMenuScene";
        public float LoadingDuration = 2.5f;

        private static readonly string[] LoreTips = new string[]
        {
            "Truyền thuyết: Kinh thành Aurelia đứng vững giữa mùa đông vĩnh cửu nhờ Lò Thái Dương — nhưng ngọn lửa ấy đòi hỏi cái giá bằng chính sinh khí chiến binh.",
            "Truyền thuyết: Đội Sunsworn mang ấn chú mặt trời tiến vào vùng Tro Tàn, không ngờ tộc Ash-Kin dưới lòng đất mới là người giữ Mảnh Lõi Lửa cuối cùng.",
            "Truyền thuyết: Đêm Nhật Thực 10 năm trước đã chôn vùi cả khóa hộ vệ Sunsworn đầu tiên; ký ức bị phong ấn ấy vẫn rền vang trong lõi đá Golem Kael-04.",
            "Chiến thuật: Khi hàng Tiền Tuyến địch hở, bấm Di chuyển để Đột kích sang sân địch 2x3 (+25% sát thương sườn, kích hoạt thẻ [ĐỘT KÍCH] và chặn Boss gọi đệ).",
            "Chiến thuật: Đẩy/Kéo địch va vào tường hoặc đồng đội gây 60 sát thương chuẩn + Choáng; kết hợp Độc + Thiêu Đốt sẽ kích hoạt Nổ Khí Độc lan kề.",
            "Chiến thuật: Tiêu diệt toàn bộ đệ tử hộ vệ sẽ phá vỡ lớp Siêu Giáp 150 DEF và Miễn Khống Chế Phase 2 của Boss Vua Goblin."
        };

        private void Start()
        {
            ApplyEnhancedBootVisuals();

            if (LoreTipText != null && LoreTips.Length > 0)
            {
                LoreTipText.text = LoreTips[Random.Range(0, LoreTips.Length)];
            }

            StartCoroutine(SimulateBootProcess());
        }

        private void ApplyEnhancedBootVisuals()
        {
            Transform bgTr = transform.Find("BootMainPanel") ?? transform.Find("SafeAreaRoot/BootMainPanel");
            Image bgImg = bgTr != null ? bgTr.GetComponent<Image>() : GetComponent<Image>();
            if (bgImg != null)
            {
                AureliaGraphicsUpgrader.ApplyArenaBackdrop(bgImg, ArenaTheme.EclipseSanctum);
                AureliaGraphicsUpgrader.AttachAtmosphere(bgImg.transform, ArenaTheme.EclipseSanctum, 28, true);
            }

            if (LoadingProgressBar != null)
            {
                AureliaGraphicsUpgrader.EnhanceSliderVisuals(LoadingProgressBar);
                if (LoadingProgressBar.fillRect != null)
                {
                    Image fillImg = LoadingProgressBar.fillRect.GetComponent<Image>();
                    if (fillImg != null)
                    {
                        // Đổi từ #00D9FF neon gắt sang lam dịu #7CC4FA
                        fillImg.color = AureliaGraphicsUpgrader.ColorTextAccentBlue;
                        AureliaGraphicsUpgrader.ApplyGoldSheenMaterial(fillImg, 0.24f);
                    }
                }
            }

            // Chỉnh dịu các Text trên BootScene (#00E6FF -> #7CC4FA, VersionText #66738C -> #9FB0C7)
            // + Áp dụng thang chữ Tier 4 (14-15pt) cho LoreTipText và VersionText cho dễ đọc trên điện thoại
            if (ProgressPercentText != null)
            {
                ProgressPercentText.color = AureliaGraphicsUpgrader.ColorTextAccentBlue;
                AureliaGraphicsUpgrader.ApplyTypographyTier(ProgressPercentText, TypographyTier.Tier2_SubHeaderMetric, true);
            }
            if (LoadingStatusText != null)
            {
                LoadingStatusText.color = AureliaGraphicsUpgrader.ColorTextSecondary;
                AureliaGraphicsUpgrader.ApplyTypographyTier(LoadingStatusText, TypographyTier.Tier4_BodyAndLog, false);
            }
            if (LoreTipText != null)
            {
                LoreTipText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
                AureliaGraphicsUpgrader.ApplyTypographyRange(LoreTipText, 14, 15, FontStyle.Normal, true, 1.0f);
            }

            Text[] allTexts = GetComponentsInChildren<Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                Text txt = allTexts[i];
                if (txt == null) continue;
                if (string.Equals(txt.name, "VersionText", System.StringComparison.OrdinalIgnoreCase))
                {
                    txt.color = new Color(0.624f, 0.690f, 0.780f, 1.0f); // #9FB0C7
                    AureliaGraphicsUpgrader.ApplyTypographyRange(txt, 14, 15, FontStyle.Normal, false);
                }
                else if (string.Equals(txt.name, "MainTitle", System.StringComparison.OrdinalIgnoreCase))
                {
                    txt.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
                }
                else if (string.Equals(txt.name, "SubTitle", System.StringComparison.OrdinalIgnoreCase))
                {
                    txt.color = AureliaGraphicsUpgrader.ColorTextSecondary;
                    AureliaGraphicsUpgrader.ApplyTypographyTier(txt, TypographyTier.Tier4_BodyAndLog, false);
                }
            }
        }

        private IEnumerator SimulateBootProcess()
        {
            float elapsed = 0f;
            if (LoadingProgressBar != null) LoadingProgressBar.value = 0f;

            while (elapsed < LoadingDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / LoadingDuration);

                if (LoadingProgressBar != null)
                {
                    LoadingProgressBar.value = progress;
                }

                if (ProgressPercentText != null)
                {
                    ProgressPercentText.text = $"{(int)(progress * 100)}%";
                }

                if (LoadingStatusText != null)
                {
                    if (progress < 0.35f) LoadingStatusText.text = "Khởi tạo hệ thống chiến thuật...";
                    else if (progress < 0.70f) LoadingStatusText.text = "Tải dữ liệu tướng và bàn cờ...";
                    else if (progress < 0.95f) LoadingStatusText.text = "Đồng bộ tài nguyên Dark Fantasy...";
                    else LoadingStatusText.text = "Hoàn tất! Đang tiến vào Sảnh Game...";
                }

                yield return null;
            }

            // Fade out nhẹ nhàng
            if (FadeCanvasGroup != null)
            {
                float fadeTime = 0.4f;
                float f = 0f;
                while (f < fadeTime)
                {
                    f += Time.deltaTime;
                    FadeCanvasGroup.alpha = 1f - (f / fadeTime);
                    yield return null;
                }
            }

            // Chuyển sang Sảnh game
            if (Application.CanStreamedLevelBeLoaded(NextSceneName))
            {
                SceneManager.LoadScene(NextSceneName);
            }
            else
            {
                Debug.Log($"[BootScene] Đã tải xong! Không tìm thấy Scene '{NextSceneName}' trong Build Settings, vui lòng add vào.");
            }
        }
    }
}
