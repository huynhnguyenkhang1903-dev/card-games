using UnityEngine;

namespace Antigravity.UI
{
    /// <summary>
    /// Tự động co vùng nội dung UI theo Screen.safeArea (tránh tai thỏ, camera đục lỗ, thanh điều hướng)
    /// trong Awake và khi độ phân giải hoặc hướng màn hình thay đổi.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [Header("Safe Area Axes")]
        public bool ConformX = true;
        public bool ConformY = true;

        private RectTransform panelRect;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;
        private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            panelRect = GetComponent<RectTransform>();
            Refresh();
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void Update()
        {
            if (HasScreenChanged())
            {
                Refresh();
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (panelRect != null && HasScreenChanged())
            {
                Refresh();
            }
        }

        private bool HasScreenChanged()
        {
            return Screen.safeArea != lastSafeArea
                || Screen.width != lastScreenSize.x
                || Screen.height != lastScreenSize.y
                || Screen.orientation != lastOrientation;
        }

        public void Refresh()
        {
            if (panelRect == null)
            {
                panelRect = GetComponent<RectTransform>();
            }
            if (panelRect == null || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            if (safeArea.width <= 0f || safeArea.height <= 0f)
            {
                return;
            }

            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastOrientation = Screen.orientation;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x = ConformX ? Mathf.Clamp01(anchorMin.x / Screen.width) : 0f;
            anchorMin.y = ConformY ? Mathf.Clamp01(anchorMin.y / Screen.height) : 0f;
            anchorMax.x = ConformX ? Mathf.Clamp01(anchorMax.x / Screen.width) : 1f;
            anchorMax.y = ConformY ? Mathf.Clamp01(anchorMax.y / Screen.height) : 1f;

            if (anchorMin.x > anchorMax.x || anchorMin.y > anchorMax.y)
            {
                return;
            }

            panelRect.anchorMin = anchorMin;
            panelRect.anchorMax = anchorMax;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
        }
    }
}
