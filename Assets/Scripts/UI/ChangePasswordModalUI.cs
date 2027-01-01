using System;
using System.Threading.Tasks;
using Aurelia.Online;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Popup Đổi mật khẩu cho tài khoản Supabase Username + Password.
    /// Hiển thị trên Canvas Overlay độc lập (sortingOrder=950) để luôn nhận chuột & cảm ứng ổn định.
    /// </summary>
    public class ChangePasswordModalUI : MonoBehaviour
    {
        private static ChangePasswordModalUI activeInstance;

        private InputField currentPassInput;
        private InputField newPassInput;
        private InputField confirmPassInput;

        private Text currentToggleLabel;
        private Text newToggleLabel;
        private Text confirmToggleLabel;

        private bool currentVisible;
        private bool newVisible;
        private bool confirmVisible;

        private Text statusText;
        private Button saveButton;
        private Button closeButton;
        private bool isBusy;

        private static readonly Color ColorInfo = new Color(0.95f, 0.75f, 0.45f, 1f);
        private static readonly Color ColorSuccess = new Color(0.42f, 0.90f, 0.56f, 1f);
        private static readonly Color ColorError = new Color(0.98f, 0.48f, 0.48f, 1f);

        public static void Show()
        {
            if (activeInstance != null)
            {
                activeInstance.ResetAndShow();
                return;
            }

            GameObject go = new GameObject("ChangePasswordModalUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ChangePasswordModalUI ui = go.AddComponent<ChangePasswordModalUI>();
            ui.BuildUI();
            activeInstance = ui;
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
            }
        }

        private void ResetAndShow()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (currentPassInput != null) currentPassInput.text = string.Empty;
            if (newPassInput != null) newPassInput.text = string.Empty;
            if (confirmPassInput != null) confirmPassInput.text = string.Empty;

            currentVisible = false;
            newVisible = false;
            confirmVisible = false;
            ApplyPasswordVisibility(currentPassInput, currentToggleLabel, false);
            ApplyPasswordVisibility(newPassInput, newToggleLabel, false);
            ApplyPasswordVisibility(confirmPassInput, confirmToggleLabel, false);

            SetBusy(false, string.Empty, ColorInfo);
        }

        private void BuildUI()
        {
            Font font = ResolveFont();

            Canvas canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 950;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GraphicRaycaster raycaster = GetComponent<GraphicRaycaster>();
            raycaster.ignoreReversedGraphics = true;
            raycaster.blockingObjects = GraphicRaycaster.BlockingObjects.None;

            GameObject backdropGo = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            backdropGo.transform.SetParent(transform, false);
            RectTransform bgRt = backdropGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image backdrop = backdropGo.GetComponent<Image>();
            backdrop.color = new Color(0.02f, 0.03f, 0.06f, 0.86f);
            backdrop.raycastTarget = true;

            GameObject modal = new GameObject("ChangePasswordPanel", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(backdropGo.transform, false);
            RectTransform mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.5f, 0.5f);
            mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(560f, 520f);

            Image modalBg = modal.GetComponent<Image>();
            modalBg.color = new Color(0.078f, 0.106f, 0.165f, 1f);
            modalBg.raycastTarget = true;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(modalBg, DarkFantasyFrameStyle.ObsidianPanel, true);

            Text title = CreateText(modal.transform, "Title", "ĐỔI MẬT KHẨU", font, 25, FontStyle.Bold,
                new Color(0.92f, 0.78f, 0.42f, 1f), new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.94f));
            title.alignment = TextAnchor.MiddleCenter;

            // Mật khẩu hiện tại
            CreateText(modal.transform, "CurrentLabel", "Mật khẩu hiện tại:", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.09f, 0.74f), new Vector2(0.91f, 0.80f));
            currentPassInput = CreatePasswordField(modal.transform, "CurrentPassInput", "Nhập mật khẩu hiện tại...", font,
                new Vector2(0.09f, 0.64f), new Vector2(0.76f, 0.73f));
            Button curToggle = CreateButton(modal.transform, "CurToggleBtn", "Hiện", font, ButtonTone.Secondary,
                new Vector2(0.775f, 0.64f), new Vector2(0.91f, 0.73f));
            currentToggleLabel = curToggle.GetComponentInChildren<Text>(true);
            curToggle.onClick.AddListener(() =>
            {
                currentVisible = !currentVisible;
                ApplyPasswordVisibility(currentPassInput, currentToggleLabel, currentVisible);
            });

            // Mật khẩu mới
            CreateText(modal.transform, "NewLabel", "Mật khẩu mới (>= 6 ký tự):", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.09f, 0.55f), new Vector2(0.91f, 0.61f));
            newPassInput = CreatePasswordField(modal.transform, "NewPassInput", "Nhập mật khẩu mới...", font,
                new Vector2(0.09f, 0.45f), new Vector2(0.76f, 0.54f));
            Button newToggle = CreateButton(modal.transform, "NewToggleBtn", "Hiện", font, ButtonTone.Secondary,
                new Vector2(0.775f, 0.45f), new Vector2(0.91f, 0.54f));
            newToggleLabel = newToggle.GetComponentInChildren<Text>(true);
            newToggle.onClick.AddListener(() =>
            {
                newVisible = !newVisible;
                ApplyPasswordVisibility(newPassInput, newToggleLabel, newVisible);
            });

            // Xác nhận mật khẩu mới
            CreateText(modal.transform, "ConfirmLabel", "Xác nhận mật khẩu mới:", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.09f, 0.36f), new Vector2(0.91f, 0.42f));
            confirmPassInput = CreatePasswordField(modal.transform, "ConfirmPassInput", "Nhập lại mật khẩu mới...", font,
                new Vector2(0.09f, 0.26f), new Vector2(0.76f, 0.35f));
            Button confirmToggle = CreateButton(modal.transform, "ConfirmToggleBtn", "Hiện", font, ButtonTone.Secondary,
                new Vector2(0.775f, 0.26f), new Vector2(0.91f, 0.35f));
            confirmToggleLabel = confirmToggle.GetComponentInChildren<Text>(true);
            confirmToggle.onClick.AddListener(() =>
            {
                confirmVisible = !confirmVisible;
                ApplyPasswordVisibility(confirmPassInput, confirmToggleLabel, confirmVisible);
            });

            // Status
            statusText = CreateText(modal.transform, "StatusText", string.Empty, font, 13, FontStyle.Normal,
                ColorInfo, new Vector2(0.08f, 0.17f), new Vector2(0.92f, 0.24f));
            statusText.alignment = TextAnchor.MiddleCenter;

            // Buttons
            closeButton = CreateButton(modal.transform, "CloseBtn", "ĐÓNG", font, ButtonTone.Secondary,
                new Vector2(0.09f, 0.06f), new Vector2(0.46f, 0.15f));
            closeButton.onClick.AddListener(() => gameObject.SetActive(false));

            saveButton = CreateButton(modal.transform, "SaveBtn", "LƯU MẬT KHẨU", font, ButtonTone.Primary,
                new Vector2(0.50f, 0.06f), new Vector2(0.91f, 0.15f));
            saveButton.onClick.AddListener(() => _ = HandleSubmitAsync());

            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0) SetLayerRecursive(gameObject, uiLayer);
        }

        private async Task HandleSubmitAsync()
        {
            if (isBusy) return;

            string curPass = currentPassInput != null ? currentPassInput.text : string.Empty;
            string newPass = newPassInput != null ? newPassInput.text : string.Empty;
            string confirm = confirmPassInput != null ? confirmPassInput.text : string.Empty;

            if (string.IsNullOrEmpty(curPass))
            {
                SetBusy(false, "Vui lòng nhập mật khẩu hiện tại.", ColorError);
                return;
            }
            if (newPass.Length < 6)
            {
                SetBusy(false, "Mật khẩu mới phải có ít nhất 6 ký tự.", ColorError);
                return;
            }
            if (!string.Equals(newPass, confirm, StringComparison.Ordinal))
            {
                SetBusy(false, "Mật khẩu xác nhận không khớp.", ColorError);
                return;
            }
            if (string.Equals(curPass, newPass, StringComparison.Ordinal))
            {
                SetBusy(false, "Mật khẩu mới không được trùng mật khẩu hiện tại.", ColorError);
                return;
            }

            SetBusy(true, "Đang cập nhật mật khẩu...", ColorInfo);
            SupabaseAuthResult res = await SupabaseAuthService.ChangePasswordAsync(curPass, newPass);
            if (!res.Success)
            {
                SetBusy(false, res.ErrorMessage, ColorError);
                return;
            }

            if (currentPassInput != null) currentPassInput.text = string.Empty;
            if (newPassInput != null) newPassInput.text = string.Empty;
            if (confirmPassInput != null) confirmPassInput.text = string.Empty;

            SetBusy(false, "Đổi mật khẩu thành công!", ColorSuccess);
        }

        private void SetBusy(bool busy, string message, Color color)
        {
            isBusy = busy;
            if (saveButton != null) saveButton.interactable = !busy;
            if (closeButton != null) closeButton.interactable = !busy;
            if (currentPassInput != null) currentPassInput.interactable = !busy;
            if (newPassInput != null) newPassInput.interactable = !busy;
            if (confirmPassInput != null) confirmPassInput.interactable = !busy;

            if (statusText != null)
            {
                statusText.color = color;
                statusText.text = message;
            }
        }

        private static void ApplyPasswordVisibility(InputField input, Text label, bool visible)
        {
            if (input != null)
            {
                input.asteriskChar = '*';
                input.contentType = visible ? InputField.ContentType.Standard : InputField.ContentType.Password;
                input.ForceLabelUpdate();
            }
            if (label != null) label.text = visible ? "Ẩn" : "Hiện";
        }

        private static Font ResolveFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }

        private static void SetLayerRecursive(GameObject obj, int layer)
        {
            if (obj == null) return;
            obj.layer = layer;
            Transform tr = obj.transform;
            for (int i = 0; i < tr.childCount; i++) SetLayerRecursive(tr.GetChild(i).gameObject, layer);
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int fontSize,
            FontStyle style, Color color, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.text = content;
            t.alignment = TextAnchor.MiddleLeft;
            t.raycastTarget = false;
            return t;
        }

        private static InputField CreatePasswordField(Transform parent, string name, string placeholder, Font font, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = go.GetComponent<Image>();
            bg.color = new Color(0.04f, 0.06f, 0.10f, 1f);
            bg.raycastTarget = true;

            Text ph = CreateText(go.transform, "Placeholder", placeholder, font, 14, FontStyle.Italic,
                new Color(0.55f, 0.62f, 0.72f, 0.8f), new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.9f));
            Text txt = CreateText(go.transform, "Text", string.Empty, font, 15, FontStyle.Normal,
                Color.white, new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.9f));
            txt.supportRichText = false;

            InputField input = go.GetComponent<InputField>();
            input.targetGraphic = bg;
            input.placeholder = ph;
            input.textComponent = txt;
            input.asteriskChar = '*';
            input.contentType = InputField.ContentType.Password;
            input.interactable = true;
            return input;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, ButtonTone tone, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Button btn = go.GetComponent<Button>();
            Text lbl = CreateText(go.transform, "Label", label, font, 15, FontStyle.Bold,
                Color.white, Vector2.zero, Vector2.one);
            lbl.alignment = TextAnchor.MiddleCenter;

            AureliaGraphicsUpgrader.ApplyButtonTheme(btn, tone);
            return btn;
        }
    }
}
