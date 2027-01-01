using System;
using System.Threading.Tasks;
using Aurelia.Online;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Popup Quên mật khẩu qua OTP 6 số gửi về Gmail đã xác thực.
    /// Hiển thị trên AuthOverlayUI (sortingOrder=1050).
    /// </summary>
    public class ForgotPasswordModalUI : MonoBehaviour
    {
        private static ForgotPasswordModalUI activeInstance;

        private InputField gmailInput;
        private InputField otpInput;
        private InputField newPassInput;
        private InputField confirmPassInput;
        private Text newToggleLabel;
        private Text confirmToggleLabel;
        private bool newVisible;
        private bool confirmVisible;

        private Button sendOtpButton;
        private Button resetButton;
        private Button closeButton;
        private Text statusText;
        private bool isBusy;
        private Action onResetSuccess;

        private static readonly Color ColorInfo = new Color(0.95f, 0.75f, 0.45f, 1f);
        private static readonly Color ColorSuccess = new Color(0.42f, 0.90f, 0.56f, 1f);
        private static readonly Color ColorError = new Color(0.98f, 0.48f, 0.48f, 1f);

        public static void Show(Action onSuccessCallback = null)
        {
            if (activeInstance != null)
            {
                activeInstance.onResetSuccess = onSuccessCallback;
                activeInstance.ResetAndShow();
                return;
            }

            GameObject go = new GameObject("ForgotPasswordModalUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ForgotPasswordModalUI ui = go.AddComponent<ForgotPasswordModalUI>();
            ui.onResetSuccess = onSuccessCallback;
            ui.BuildUI();
            activeInstance = ui;
        }

        private void OnDestroy()
        {
            if (activeInstance == this) activeInstance = null;
        }

        private void ResetAndShow()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (gmailInput != null) gmailInput.text = string.Empty;
            if (otpInput != null) otpInput.text = string.Empty;
            if (newPassInput != null) newPassInput.text = string.Empty;
            if (confirmPassInput != null) confirmPassInput.text = string.Empty;
            newVisible = false;
            confirmVisible = false;
            ApplyPasswordVisibility(newPassInput, newToggleLabel, false);
            ApplyPasswordVisibility(confirmPassInput, confirmToggleLabel, false);
            SetBusy(false, "Nhập Gmail đã liên kết để nhận mã OTP 6 số.", ColorInfo);
        }

        private void BuildUI()
        {
            Font font = ResolveFont();

            Canvas canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1050;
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
            backdrop.color = new Color(0.02f, 0.03f, 0.06f, 0.90f);
            backdrop.raycastTarget = true;

            GameObject modal = new GameObject("ForgotPasswordPanel", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(backdropGo.transform, false);
            RectTransform mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.5f, 0.5f);
            mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(560f, 590f);
            Image modalBg = modal.GetComponent<Image>();
            modalBg.color = new Color(0.078f, 0.106f, 0.165f, 1f);
            modalBg.raycastTarget = true;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(modalBg, DarkFantasyFrameStyle.ObsidianPanel, true);

            Text title = CreateText(modal.transform, "Title", "QUÊN MẬT KHẨU (OTP GMAIL)", font, 23, FontStyle.Bold,
                new Color(0.92f, 0.78f, 0.42f, 1f), new Vector2(0.06f, 0.87f), new Vector2(0.94f, 0.95f));
            title.alignment = TextAnchor.MiddleCenter;

            // Gmail
            CreateText(modal.transform, "GmailLabel", "Gmail đã xác thực:", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.84f));
            gmailInput = CreateInputField(modal.transform, "GmailInput", "vd: tenban@gmail.com", font,
                new Vector2(0.08f, 0.69f), new Vector2(0.66f, 0.77f), InputField.ContentType.EmailAddress, false);
            sendOtpButton = CreateButton(modal.transform, "SendOtpBtn", "GỬI MÃ OTP", font, ButtonTone.Secondary,
                new Vector2(0.68f, 0.69f), new Vector2(0.92f, 0.77f));
            sendOtpButton.onClick.AddListener(() => _ = HandleSendOtpAsync());

            // OTP
            CreateText(modal.transform, "OtpLabel", "Mã OTP (6 chữ số):", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.08f, 0.61f), new Vector2(0.92f, 0.67f));
            otpInput = CreateInputField(modal.transform, "OtpInput", "Nhập mã OTP từ Gmail...", font,
                new Vector2(0.08f, 0.52f), new Vector2(0.92f, 0.60f), InputField.ContentType.IntegerNumber, false);

            // Mật khẩu mới
            CreateText(modal.transform, "NewPassLabel", "Mật khẩu mới (>= 6 ký tự):", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.50f));
            newPassInput = CreateInputField(modal.transform, "NewPassInput", "Nhập mật khẩu mới...", font,
                new Vector2(0.08f, 0.35f), new Vector2(0.76f, 0.43f), InputField.ContentType.Password, true);
            Button newToggle = CreateButton(modal.transform, "NewToggleBtn", "Hiện", font, ButtonTone.Secondary,
                new Vector2(0.775f, 0.35f), new Vector2(0.92f, 0.43f));
            newToggleLabel = newToggle.GetComponentInChildren<Text>(true);
            newToggle.onClick.AddListener(() =>
            {
                newVisible = !newVisible;
                ApplyPasswordVisibility(newPassInput, newToggleLabel, newVisible);
            });

            // Xác nhận mật khẩu mới
            CreateText(modal.transform, "ConfirmLabel", "Xác nhận mật khẩu mới:", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.08f, 0.27f), new Vector2(0.92f, 0.33f));
            confirmPassInput = CreateInputField(modal.transform, "ConfirmPassInput", "Nhập lại mật khẩu mới...", font,
                new Vector2(0.08f, 0.18f), new Vector2(0.76f, 0.26f), InputField.ContentType.Password, true);
            Button confirmToggle = CreateButton(modal.transform, "ConfirmToggleBtn", "Hiện", font, ButtonTone.Secondary,
                new Vector2(0.775f, 0.18f), new Vector2(0.92f, 0.26f));
            confirmToggleLabel = confirmToggle.GetComponentInChildren<Text>(true);
            confirmToggle.onClick.AddListener(() =>
            {
                confirmVisible = !confirmVisible;
                ApplyPasswordVisibility(confirmPassInput, confirmToggleLabel, confirmVisible);
            });

            statusText = CreateText(modal.transform, "StatusText", "Nhập Gmail đã liên kết để nhận mã OTP 6 số.", font, 13,
                FontStyle.Normal, ColorInfo, new Vector2(0.07f, 0.11f), new Vector2(0.93f, 0.17f));
            statusText.alignment = TextAnchor.MiddleCenter;

            closeButton = CreateButton(modal.transform, "CloseBtn", "HỦY", font, ButtonTone.Secondary,
                new Vector2(0.08f, 0.03f), new Vector2(0.45f, 0.10f));
            closeButton.onClick.AddListener(() => gameObject.SetActive(false));

            resetButton = CreateButton(modal.transform, "ResetBtn", "ĐẶT LẠI MẬT KHẨU", font, ButtonTone.Primary,
                new Vector2(0.49f, 0.03f), new Vector2(0.92f, 0.10f));
            resetButton.onClick.AddListener(() => _ = HandleResetPasswordAsync());

            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0) SetLayerRecursive(gameObject, uiLayer);
        }

        private async Task HandleSendOtpAsync()
        {
            if (isBusy) return;
            string gmail = gmailInput != null ? gmailInput.text.Trim().ToLowerInvariant() : string.Empty;
            if (string.IsNullOrEmpty(gmail) || !gmail.Contains("@"))
            {
                SetBusy(false, "Vui lòng nhập Gmail đã liên kết.", ColorError);
                return;
            }

            SetBusy(true, "Đang gửi mã OTP đặt lại mật khẩu...", ColorInfo);
            SupabaseAuthResult res = await SupabaseAuthService.RequestPasswordResetOtpAsync(gmail);
            if (!res.Success)
            {
                SetBusy(false, res.ErrorMessage, ColorError);
                return;
            }

            SetBusy(false, "Đã gửi mã OTP! Kiểm tra hộp thư (hoặc Spam) rồi nhập mã bên trên.", ColorSuccess);
        }

        private async Task HandleResetPasswordAsync()
        {
            if (isBusy) return;
            string gmail = gmailInput != null ? gmailInput.text.Trim().ToLowerInvariant() : string.Empty;
            string otp = otpInput != null ? otpInput.text.Trim() : string.Empty;
            string newPass = newPassInput != null ? newPassInput.text : string.Empty;
            string confirm = confirmPassInput != null ? confirmPassInput.text : string.Empty;

            if (string.IsNullOrEmpty(gmail) || !gmail.Contains("@"))
            {
                SetBusy(false, "Vui lòng nhập Gmail đã liên kết.", ColorError);
                return;
            }
            if (otp.Length < 6)
            {
                SetBusy(false, "Mã OTP phải gồm ít nhất 6 chữ số.", ColorError);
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

            SetBusy(true, "Đang xác thực OTP & đặt lại mật khẩu...", ColorInfo);
            SupabaseAuthResult res = await SupabaseAuthService.ResetPasswordWithOtpAsync(gmail, otp, newPass);
            if (!res.Success)
            {
                SetBusy(false, res.ErrorMessage, ColorError);
                return;
            }

            SetBusy(false, "Đặt lại mật khẩu thành công!", ColorSuccess);
            gameObject.SetActive(false);
            onResetSuccess?.Invoke();
        }

        private void SetBusy(bool busy, string message, Color color)
        {
            isBusy = busy;
            if (sendOtpButton != null) sendOtpButton.interactable = !busy;
            if (resetButton != null) resetButton.interactable = !busy;
            if (closeButton != null) closeButton.interactable = !busy;
            if (gmailInput != null) gmailInput.interactable = !busy;
            if (otpInput != null) otpInput.interactable = !busy;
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

        private static InputField CreateInputField(Transform parent, string name, string placeholder, Font font,
            Vector2 min, Vector2 max, InputField.ContentType type, bool isPassword)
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
            input.contentType = type;
            if (isPassword) input.asteriskChar = '*';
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
            Text lbl = CreateText(go.transform, "Label", label, font, 14, FontStyle.Bold,
                Color.white, Vector2.zero, Vector2.one);
            lbl.alignment = TextAnchor.MiddleCenter;
            AureliaGraphicsUpgrader.ApplyButtonTheme(btn, tone);
            return btn;
        }
    }
}
