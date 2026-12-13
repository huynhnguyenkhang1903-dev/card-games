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
                        AureliaGraphicsUpgrader.ApplyGoldSheenMaterial(fillImg, 0.30f);
                    }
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
