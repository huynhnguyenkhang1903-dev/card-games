using System.Threading.Tasks;
using Aurelia.Online;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Popup Liên kết & Xác thực Gmail khôi phục bằng OTP 6 số (chỉ dùng cho tài khoản thường).
    /// </summary>
    public class LinkGmailModalUI : MonoBehaviour
    {
        private static LinkGmailModalUI activeInstance;

        private InputField gmailInput;
        private InputField otpInput;
        private Button sendOtpButton;
        private Button verifyButton;
        private Button closeButton;
        private Text statusText;
        private bool isBusy;
        private string pendingGmail = string.Empty;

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

            GameObject go = new GameObject("LinkGmailModalUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            LinkGmailModalUI ui = go.AddComponent<LinkGmailModalUI>();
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
            pendingGmail = string.Empty;
            if (gmailInput != null) gmailInput.text = string.Empty;
            if (otpInput != null) otpInput.text = string.Empty;
            SetBusy(false, "Nhập Gmail để nhận mã OTP 6 số xác thực.", ColorInfo);
        }

        private void BuildUI()
        {
            Font font = ResolveFont();

            Canvas canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 955;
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

            GameObject modal = new GameObject("LinkGmailPanel", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(backdropGo.transform, false);
            RectTransform mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.5f, 0.5f);
            mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(560f, 440f);
            Image modalBg = modal.GetComponent<Image>();
            modalBg.color = new Color(0.078f, 0.106f, 0.165f, 1f);
            modalBg.raycastTarget = true;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(modalBg, DarkFantasyFrameStyle.ObsidianPanel, true);

            Text title = CreateText(modal.transform, "Title", "LIÊN KẾT GMAIL KHÔI PHỤC", font, 23, FontStyle.Bold,
                new Color(0.92f, 0.78f, 0.42f, 1f), new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.94f));
            title.alignment = TextAnchor.MiddleCenter;

            CreateText(modal.transform, "GmailLabel", "Địa chỉ Gmail:", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.08f, 0.69f), new Vector2(0.92f, 0.76f));
            gmailInput = CreateInputField(modal.transform, "GmailInput", "vd: tenban@gmail.com", font,
                new Vector2(0.08f, 0.57f), new Vector2(0.66f, 0.68f), InputField.ContentType.EmailAddress);

            sendOtpButton = CreateButton(modal.transform, "SendOtpBtn", "GỬI MÃ OTP", font, ButtonTone.Secondary,
                new Vector2(0.68f, 0.57f), new Vector2(0.92f, 0.68f));
            sendOtpButton.onClick.AddListener(() => _ = HandleSendOtpAsync());

            CreateText(modal.transform, "OtpLabel", "Mã OTP (6 chữ số từ Gmail):", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.51f));
            otpInput = CreateInputField(modal.transform, "OtpInput", "Nhập mã OTP 6 số...", font,
                new Vector2(0.08f, 0.32f), new Vector2(0.92f, 0.43f), InputField.ContentType.IntegerNumber);

            statusText = CreateText(modal.transform, "StatusText", "Nhập Gmail để nhận mã OTP 6 số xác thực.", font, 13,
                FontStyle.Normal, ColorInfo, new Vector2(0.07f, 0.19f), new Vector2(0.93f, 0.30f));
            statusText.alignment = TextAnchor.MiddleCenter;

            closeButton = CreateButton(modal.transform, "CloseBtn", "ĐÓNG", font, ButtonTone.Secondary,
                new Vector2(0.08f, 0.06f), new Vector2(0.45f, 0.16f));
            closeButton.onClick.AddListener(() => gameObject.SetActive(false));

            verifyButton = CreateButton(modal.transform, "VerifyBtn", "XÁC NHẬN GMAIL", font, ButtonTone.Primary,
                new Vector2(0.49f, 0.06f), new Vector2(0.92f, 0.16f));
            verifyButton.onClick.AddListener(() => _ = HandleVerifyOtpAsync());

            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0) SetLayerRecursive(gameObject, uiLayer);
        }

        private async Task HandleSendOtpAsync()
        {
            if (isBusy) return;
            string gmail = gmailInput != null ? gmailInput.text.Trim().ToLowerInvariant() : string.Empty;
            if (string.IsNullOrEmpty(gmail) || !gmail.Contains("@"))
            {
                SetBusy(false, "Vui lòng nhập địa chỉ Gmail hợp lệ.", ColorError);
                return;
            }

            SetBusy(true, "Đang gửi mã OTP tới Gmail...", ColorInfo);
            SupabaseAuthResult res = await SupabaseAuthService.RequestLinkRecoveryEmailAsync(gmail);
            if (!res.Success)
            {
                SetBusy(false, res.ErrorMessage, ColorError);
                return;
            }

            pendingGmail = gmail;
            SetBusy(false, "Đã gửi mã OTP! Hãy kiểm tra hộp thư (hoặc Spam) rồi nhập mã bên trên.", ColorSuccess);
        }

        private async Task HandleVerifyOtpAsync()
        {
            if (isBusy) return;
            string gmail = !string.IsNullOrEmpty(pendingGmail)
                ? pendingGmail
                : (gmailInput != null ? gmailInput.text.Trim().ToLowerInvariant() : string.Empty);
            string otp = otpInput != null ? otpInput.text.Trim() : string.Empty;

            if (string.IsNullOrEmpty(gmail) || !gmail.Contains("@"))
            {
                SetBusy(false, "Vui lòng nhập Gmail và bấm GỬI MÃ OTP trước.", ColorError);
                return;
            }
            if (otp.Length < 6)
            {
                SetBusy(false, "Mã OTP phải gồm ít nhất 6 chữ số.", ColorError);
                return;
            }

            SetBusy(true, "Đang xác thực mã OTP...", ColorInfo);
            SupabaseAuthResult res = await SupabaseAuthService.VerifyLinkRecoveryEmailOtpAsync(gmail, otp);
            if (!res.Success)
            {
                SetBusy(false, "Mã OTP không đúng hoặc đã hết hạn.", ColorError);
                return;
            }

            await SupabaseCloudSaveService.UpdateRecoveryEmailAsync(gmail, true);
            SetBusy(false, $"Đã xác thực & liên kết thành công: {gmail}", ColorSuccess);
        }

        private void SetBusy(bool busy, string message, Color color)
        {
            isBusy = busy;
            if (sendOtpButton != null) sendOtpButton.interactable = !busy;
            if (verifyButton != null) verifyButton.interactable = !busy;
            if (closeButton != null) closeButton.interactable = !busy;
            if (gmailInput != null) gmailInput.interactable = !busy;
            if (otpInput != null) otpInput.interactable = !busy;

            if (statusText != null)
            {
                statusText.color = color;
                statusText.text = message;
            }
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
            Vector2 min, Vector2 max, InputField.ContentType type)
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
