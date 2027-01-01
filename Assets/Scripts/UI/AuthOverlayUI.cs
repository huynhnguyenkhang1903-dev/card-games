using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Aurelia.Core;
using Aurelia.Online;
using Aurelia.UnityClient;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Giao diện Đăng nhập / Đăng ký tài khoản Supabase (Username + Password & Google OAuth).
    /// Chạy trên Canvas Overlay riêng (nền đặc 100%, GraphicRaycaster riêng) để luôn nhận chuột
    /// và cảm ứng mobile ổn định, đồng thời che kín hoàn toàn menu phía sau.
    /// </summary>
    public class AuthOverlayUI : MonoBehaviour
    {
        private static AuthOverlayUI activeInstance;

        private GameObject rootPanel;
        private GameObject loginPanel;
        private GameObject registerPanel;

        // Đăng nhập
        private InputField usernameInput;
        private InputField passwordInput;
        private Button loginTogglePassButton;
        private Text loginTogglePassLabel;
        private bool loginPassVisible;
        private Text statusText;
        private Button loginButton;
        private Button registerButton;
        private Button googleButton;
        private Button offlineButton;

        // Đăng ký
        private InputField regUsernameInput;
        private InputField regPasswordInput;
        private InputField regConfirmPasswordInput;
        private Button regTogglePassButton;
        private Text regTogglePassLabel;
        private bool regPassVisible;
        private Button regToggleConfirmButton;
        private Text regToggleConfirmLabel;
        private bool regConfirmVisible;
        private Text regStatusText;
        private Button regSubmitButton;
        private Button regBackButton;

        private bool isBusy;

        private static readonly Color ColorStatusInfo = new Color(0.95f, 0.75f, 0.45f, 1f);
        private static readonly Color ColorStatusSuccess = new Color(0.42f, 0.90f, 0.56f, 1f);
        private static readonly Color ColorStatusError = new Color(0.98f, 0.48f, 0.48f, 1f);

        public Action OnAuthCompleted;
        public static bool IsShowing => activeInstance != null && activeInstance.rootPanel != null && activeInstance.rootPanel.activeSelf;

        public static AuthOverlayUI Show(Transform parentCanvas, Action onCompleted = null)
        {
            EnsureEventSystem();

            if (activeInstance != null)
            {
                activeInstance.OnAuthCompleted = onCompleted;
                activeInstance.rootPanel.SetActive(true);
                activeInstance.transform.SetAsLastSibling();
                activeInstance.SwitchToLoginPanel(string.Empty, ColorStatusInfo);
                if (activeInstance.passwordInput != null)
                {
                    activeInstance.passwordInput.text = string.Empty;
                }
                return activeInstance;
            }

            // Tạo Canvas Overlay độc lập với sortingOrder cao nhất để luôn nhận click chuột & chạm mobile
            GameObject obj = new GameObject("AuthOverlayUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            AuthOverlayUI ui = obj.AddComponent<AuthOverlayUI>();
            ui.OnAuthCompleted = onCompleted;
            ui.BuildUI();
            activeInstance = ui;
            return ui;
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            EventSystem existing = FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                return;
            }

            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.GetComponent<EventSystem>().sendNavigationEvents = true;
        }

        private void BuildUI()
        {
            Font font = ResolveFont();

            Canvas canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1000;
            canvas.pixelPerfect = false;

            CanvasGroup group = GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = gameObject.AddComponent<CanvasGroup>();
            }
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
            group.ignoreParentGroups = true;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GraphicRaycaster raycaster = GetComponent<GraphicRaycaster>();
            raycaster.ignoreReversedGraphics = true;
            raycaster.blockingObjects = GraphicRaycaster.BlockingObjects.None;

            rootPanel = gameObject;

            // Nền đặc 100% — che kín hoàn toàn Main Menu phía sau
            GameObject backdropGo = new GameObject("OpaqueBackdrop", typeof(RectTransform), typeof(Image));
            backdropGo.transform.SetParent(transform, false);
            RectTransform bgRt = backdropGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            Image backdrop = backdropGo.GetComponent<Image>();
            backdrop.color = new Color(0.032f, 0.044f, 0.078f, 1.0f);
            backdrop.raycastTarget = true;

            BuildLoginPanel(backdropGo.transform, font);
            BuildRegisterPanel(backdropGo.transform, font);

            SwitchToLoginPanel(string.Empty, ColorStatusInfo);

            // Đảm bảo toàn bộ đối tượng nằm trên layer UI (5) thay vì Default (0)
            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0)
            {
                SetLayerRecursive(gameObject, uiLayer);
            }
        }

        private void BuildLoginPanel(Transform parent, Font font)
        {
            loginPanel = new GameObject("AuthModal", typeof(RectTransform), typeof(Image));
            loginPanel.transform.SetParent(parent, false);
            RectTransform modalRect = loginPanel.GetComponent<RectTransform>();
            modalRect.anchorMin = new Vector2(0.5f, 0.5f);
            modalRect.anchorMax = new Vector2(0.5f, 0.5f);
            modalRect.sizeDelta = new Vector2(560f, 540f);

            Image modalBg = loginPanel.GetComponent<Image>();
            modalBg.color = new Color(0.078f, 0.106f, 0.165f, 1.0f);
            modalBg.raycastTarget = true;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(modalBg, DarkFantasyFrameStyle.ObsidianPanel, true);

            Text brand = CreateText(loginPanel.transform, "Brand", "AURELIA: SUNSWORN", font, 14, FontStyle.Bold,
                new Color(0.60f, 0.72f, 0.88f, 1f), new Vector2(0.08f, 0.90f), new Vector2(0.92f, 0.96f));
            brand.alignment = TextAnchor.MiddleCenter;

            Text title = CreateText(loginPanel.transform, "Title", "ĐĂNG NHẬP TÀI KHOẢN", font, 26, FontStyle.Bold,
                new Color(0.92f, 0.78f, 0.42f, 1f), new Vector2(0.08f, 0.81f), new Vector2(0.92f, 0.90f));
            title.alignment = TextAnchor.MiddleCenter;

            Text sub = CreateText(loginPanel.transform, "Subtitle", "Đồng bộ tiến trình & PvP qua Supabase Cloud", font, 14, FontStyle.Normal,
                new Color(0.72f, 0.78f, 0.86f, 1f), new Vector2(0.08f, 0.74f), new Vector2(0.92f, 0.81f));
            sub.alignment = TextAnchor.MiddleCenter;

            // Input Tên đăng nhập
            CreateText(loginPanel.transform, "UserLabel", "Tên đăng nhập (3-20 ký tự):", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.09f, 0.66f), new Vector2(0.91f, 0.72f));
            usernameInput = CreateInputField(loginPanel.transform, "UsernameInput", "Nhập tên đăng nhập...", font,
                new Vector2(0.09f, 0.56f), new Vector2(0.91f, 0.65f), false);

            // Input Mật khẩu (che bằng * + nút Hiện/Ẩn)
            CreateText(loginPanel.transform, "PassLabel", "Mật khẩu (>= 6 ký tự):", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.09f, 0.47f), new Vector2(0.91f, 0.53f));
            passwordInput = CreateInputField(loginPanel.transform, "PasswordInput", "Nhập mật khẩu...", font,
                new Vector2(0.09f, 0.37f), new Vector2(0.76f, 0.46f), true);
            loginTogglePassButton = CreateButton(loginPanel.transform, "TogglePassBtn", "Hiện", font, ButtonTone.Secondary,
                new Vector2(0.775f, 0.37f), new Vector2(0.91f, 0.46f));
            loginTogglePassLabel = loginTogglePassButton.GetComponentInChildren<Text>(true);
            loginTogglePassButton.onClick.AddListener(ToggleLoginPasswordVisibility);

            // Status Text
            statusText = CreateText(loginPanel.transform, "StatusText", string.Empty, font, 13, FontStyle.Normal,
                ColorStatusInfo, new Vector2(0.08f, 0.29f), new Vector2(0.92f, 0.36f));
            statusText.alignment = TextAnchor.MiddleCenter;

            // Hàng nút Đăng nhập & Mở form Đăng ký
            loginButton = CreateButton(loginPanel.transform, "LoginBtn", "ĐĂNG NHẬP", font, ButtonTone.Primary,
                new Vector2(0.09f, 0.19f), new Vector2(0.48f, 0.28f));
            loginButton.onClick.AddListener(() => _ = HandleLoginAsync());

            registerButton = CreateButton(loginPanel.transform, "RegisterBtn", "ĐĂNG KÝ", font, ButtonTone.Secondary,
                new Vector2(0.52f, 0.19f), new Vector2(0.91f, 0.28f));
            registerButton.onClick.AddListener(SwitchToRegisterPanel);

            // Nút Google
            googleButton = CreateButton(loginPanel.transform, "GoogleBtn", "ĐĂNG NHẬP BẰNG GOOGLE", font, ButtonTone.Positive,
                new Vector2(0.09f, 0.095f), new Vector2(0.91f, 0.175f));
            googleButton.onClick.AddListener(() => _ = HandleGoogleLoginAsync());

            // Nút Chơi Offline & Quên mật khẩu
            offlineButton = CreateButton(loginPanel.transform, "OfflineBtn", "Chơi Offline (Lưu trên máy)", font, ButtonTone.Secondary,
                new Vector2(0.09f, 0.025f), new Vector2(0.56f, 0.082f));
            offlineButton.onClick.AddListener(() =>
            {
                Debug.Log("[AuthOverlayUI] Chuyển sang tài khoản Offline cục bộ (PlayerPrefs).");
                JsonSaveService.SwitchToOfflineProfile();
                CloseOverlay();
            });

            Button forgotBtn = CreateButton(loginPanel.transform, "ForgotPasswordBtn", "Quên mật khẩu?", font, ButtonTone.Secondary,
                new Vector2(0.58f, 0.025f), new Vector2(0.91f, 0.082f));
            forgotBtn.onClick.AddListener(() =>
            {
                ForgotPasswordModalUI.Show(() =>
                {
                    if (passwordInput != null) passwordInput.text = string.Empty;
                    SwitchToLoginPanel("Đặt lại mật khẩu thành công! Vui lòng đăng nhập.", ColorStatusSuccess);
                });
            });
        }

        private void BuildRegisterPanel(Transform parent, Font font)
        {
            registerPanel = new GameObject("RegisterModal", typeof(RectTransform), typeof(Image));
            registerPanel.transform.SetParent(parent, false);
            RectTransform modalRect = registerPanel.GetComponent<RectTransform>();
            modalRect.anchorMin = new Vector2(0.5f, 0.5f);
            modalRect.anchorMax = new Vector2(0.5f, 0.5f);
            modalRect.sizeDelta = new Vector2(560f, 590f);

            Image modalBg = registerPanel.GetComponent<Image>();
            modalBg.color = new Color(0.078f, 0.106f, 0.165f, 1.0f);
            modalBg.raycastTarget = true;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(modalBg, DarkFantasyFrameStyle.ObsidianPanel, true);

            Text brand = CreateText(registerPanel.transform, "RegBrand", "AURELIA: SUNSWORN", font, 14, FontStyle.Bold,
                new Color(0.60f, 0.72f, 0.88f, 1f), new Vector2(0.08f, 0.91f), new Vector2(0.92f, 0.96f));
            brand.alignment = TextAnchor.MiddleCenter;

            Text title = CreateText(registerPanel.transform, "RegTitle", "ĐĂNG KÝ TÀI KHOẢN", font, 26, FontStyle.Bold,
                new Color(0.92f, 0.78f, 0.42f, 1f), new Vector2(0.08f, 0.825f), new Vector2(0.92f, 0.905f));
            title.alignment = TextAnchor.MiddleCenter;

            Text sub = CreateText(registerPanel.transform, "RegSubtitle", "Tạo tài khoản mới lưu trên Supabase Cloud", font, 14, FontStyle.Normal,
                new Color(0.72f, 0.78f, 0.86f, 1f), new Vector2(0.08f, 0.76f), new Vector2(0.92f, 0.82f));
            sub.alignment = TextAnchor.MiddleCenter;

            // Tên đăng nhập
            CreateText(registerPanel.transform, "RegUserLabel", "Tên đăng nhập (3-20 ký tự):", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.09f, 0.685f), new Vector2(0.91f, 0.74f));
            regUsernameInput = CreateInputField(registerPanel.transform, "RegUsernameInput", "Nhập tên đăng nhập...", font,
                new Vector2(0.09f, 0.59f), new Vector2(0.91f, 0.675f), false);

            // Mật khẩu (che thành dấu * + nút Hiện/Ẩn)
            CreateText(registerPanel.transform, "RegPassLabel", "Mật khẩu (>= 6 ký tự):", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.09f, 0.51f), new Vector2(0.91f, 0.565f));
            regPasswordInput = CreateInputField(registerPanel.transform, "RegPasswordInput", "Nhập mật khẩu...", font,
                new Vector2(0.09f, 0.415f), new Vector2(0.76f, 0.50f), true);
            regTogglePassButton = CreateButton(registerPanel.transform, "RegTogglePassBtn", "Hiện", font, ButtonTone.Secondary,
                new Vector2(0.775f, 0.415f), new Vector2(0.91f, 0.50f));
            regTogglePassLabel = regTogglePassButton.GetComponentInChildren<Text>(true);
            regTogglePassButton.onClick.AddListener(ToggleRegPasswordVisibility);

            // Xác nhận mật khẩu (che thành dấu * + nút Hiện/Ẩn)
            CreateText(registerPanel.transform, "RegConfirmLabel", "Xác nhận mật khẩu:", font, 14, FontStyle.Bold,
                Color.white, new Vector2(0.09f, 0.335f), new Vector2(0.91f, 0.39f));
            regConfirmPasswordInput = CreateInputField(registerPanel.transform, "RegConfirmInput", "Nhập lại mật khẩu...", font,
                new Vector2(0.09f, 0.24f), new Vector2(0.76f, 0.325f), true);
            regToggleConfirmButton = CreateButton(registerPanel.transform, "RegToggleConfirmBtn", "Hiện", font, ButtonTone.Secondary,
                new Vector2(0.775f, 0.24f), new Vector2(0.91f, 0.325f));
            regToggleConfirmLabel = regToggleConfirmButton.GetComponentInChildren<Text>(true);
            regToggleConfirmButton.onClick.AddListener(ToggleRegConfirmVisibility);

            // Trạng thái / lỗi đăng ký
            regStatusText = CreateText(registerPanel.transform, "RegStatusText", string.Empty, font, 13, FontStyle.Normal,
                ColorStatusInfo, new Vector2(0.08f, 0.165f), new Vector2(0.92f, 0.23f));
            regStatusText.alignment = TextAnchor.MiddleCenter;

            // Nút Tạo tài khoản & Quay lại đăng nhập
            regSubmitButton = CreateButton(registerPanel.transform, "RegSubmitBtn", "TẠO TÀI KHOẢN", font, ButtonTone.Positive,
                new Vector2(0.09f, 0.065f), new Vector2(0.51f, 0.15f));
            regSubmitButton.onClick.AddListener(() => _ = HandleRegisterSubmitAsync());

            regBackButton = CreateButton(registerPanel.transform, "RegBackBtn", "QUAY LẠI ĐĂNG NHẬP", font, ButtonTone.Secondary,
                new Vector2(0.54f, 0.065f), new Vector2(0.91f, 0.15f));
            regBackButton.onClick.AddListener(() => SwitchToLoginPanel(string.Empty, ColorStatusInfo));

            registerPanel.SetActive(false);
        }

        private void SwitchToLoginPanel(string message, Color color)
        {
            if (registerPanel != null) registerPanel.SetActive(false);
            if (loginPanel != null) loginPanel.SetActive(true);

            loginPassVisible = false;
            ApplyPasswordVisibility(passwordInput, loginTogglePassLabel, false);

            SetBusy(false, message, color);
        }

        private void SwitchToRegisterPanel()
        {
            if (isBusy) return;
            if (loginPanel != null) loginPanel.SetActive(false);
            if (registerPanel != null) registerPanel.SetActive(true);

            if (regUsernameInput != null)
            {
                regUsernameInput.text = usernameInput != null ? usernameInput.text.Trim() : string.Empty;
            }
            if (regPasswordInput != null) regPasswordInput.text = string.Empty;
            if (regConfirmPasswordInput != null) regConfirmPasswordInput.text = string.Empty;

            regPassVisible = false;
            regConfirmVisible = false;
            ApplyPasswordVisibility(regPasswordInput, regTogglePassLabel, false);
            ApplyPasswordVisibility(regConfirmPasswordInput, regToggleConfirmLabel, false);

            SetBusy(false, string.Empty, ColorStatusInfo);
        }

        private void ToggleLoginPasswordVisibility()
        {
            loginPassVisible = !loginPassVisible;
            ApplyPasswordVisibility(passwordInput, loginTogglePassLabel, loginPassVisible);
        }

        private void ToggleRegPasswordVisibility()
        {
            regPassVisible = !regPassVisible;
            ApplyPasswordVisibility(regPasswordInput, regTogglePassLabel, regPassVisible);
        }

        private void ToggleRegConfirmVisibility()
        {
            regConfirmVisible = !regConfirmVisible;
            ApplyPasswordVisibility(regConfirmPasswordInput, regToggleConfirmLabel, regConfirmVisible);
        }

        private static void ApplyPasswordVisibility(InputField input, Text label, bool visible)
        {
            if (input != null)
            {
                input.asteriskChar = '*';
                input.contentType = visible ? InputField.ContentType.Standard : InputField.ContentType.Password;
                input.ForceLabelUpdate();
            }
            if (label != null)
            {
                label.text = visible ? "Ẩn" : "Hiện";
            }
        }

        private static void SetLayerRecursive(GameObject obj, int layer)
        {
            if (obj == null) return;
            obj.layer = layer;
            Transform tr = obj.transform;
            for (int i = 0; i < tr.childCount; i++)
            {
                SetLayerRecursive(tr.GetChild(i).gameObject, layer);
            }
        }

        private async Task HandleLoginAsync()
        {
            if (isBusy) return;
            string user = usernameInput != null ? usernameInput.text.Trim() : string.Empty;
            string pass = passwordInput != null ? passwordInput.text : string.Empty;

            if (!ValidateInputs(statusText, user, pass)) return;

            SetBusy(true, "Đang đăng nhập...", ColorStatusInfo);
            SupabaseAuthResult res = await SupabaseAuthService.SignInWithUsernameAsync(user, pass);
            if (!res.Success)
            {
                SetBusy(false, $"Đăng nhập thất bại: {res.ErrorMessage}", ColorStatusError);
                return;
            }

            await FinishSyncAndCloseAsync(user, "password");
        }

        private async Task HandleRegisterSubmitAsync()
        {
            if (isBusy) return;
            string user = regUsernameInput != null ? regUsernameInput.text.Trim() : string.Empty;
            string pass = regPasswordInput != null ? regPasswordInput.text : string.Empty;
            string confirm = regConfirmPasswordInput != null ? regConfirmPasswordInput.text : string.Empty;

            if (!ValidateInputs(regStatusText, user, pass)) return;
            if (!string.Equals(pass, confirm, StringComparison.Ordinal))
            {
                if (regStatusText != null)
                {
                    regStatusText.color = ColorStatusError;
                    regStatusText.text = "Mật khẩu xác nhận không khớp.";
                }
                return;
            }

            SetBusy(true, "Đang tạo tài khoản...", ColorStatusInfo);
            SupabaseAuthResult res = await SupabaseAuthService.SignUpWithUsernameAsync(user, pass);
            if (!res.Success)
            {
                SetBusy(false, $"Đăng ký thất bại: {res.ErrorMessage}", ColorStatusError);
                return;
            }

            // Lưu hồ sơ mặc định của tài khoản mới lên CSDL rồi đăng xuất phiên tạm để quay về màn hình đăng nhập
            try
            {
                await SupabaseCloudSaveService.SyncProfileOnLoginAsync(user, "password");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AuthOverlayUI] Không thể đồng bộ profile ban đầu sau khi đăng ký: {ex.Message}");
            }

            await SupabaseAuthService.SignOutAsync();
            JsonSaveService.ClearActiveAccountSession();

            if (usernameInput != null) usernameInput.text = user;
            if (passwordInput != null) passwordInput.text = string.Empty;

            SwitchToLoginPanel("Tạo tài khoản thành công! Vui lòng đăng nhập.", ColorStatusSuccess);
        }

        private async Task HandleGoogleLoginAsync()
        {
            if (isBusy) return;
            SetBusy(true, "Đang mở trình duyệt đăng nhập Google...", ColorStatusInfo);
            SupabaseAuthResult res = await SupabaseAuthService.SignInWithGoogleAsync();
            if (!res.Success)
            {
                SetBusy(false, $"Google Sign-In thất bại: {res.ErrorMessage}", ColorStatusError);
                return;
            }

            await FinishSyncAndCloseAsync(null, "google");
        }

        private async Task FinishSyncAndCloseAsync(string username, string provider)
        {
            SetBusy(true, "Đang đồng bộ dữ liệu Cloud...", ColorStatusInfo);
            await SupabaseCloudSaveService.SyncProfileOnLoginAsync(username, provider);

            // Nếu là tài khoản GameMaster -> tự động mở khóa toàn bộ & đặt 10000 tiền tệ
            if (string.Equals(username, "gamemaster1", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(username, "gamemaster2", StringComparison.OrdinalIgnoreCase))
            {
                ApplyGameMasterPreset(username);
                await SupabaseCloudSaveService.PushProfileAsync(JsonSaveService.Load());
            }

            SetBusy(false, "Đăng nhập thành công!", ColorStatusSuccess);
            CloseOverlay();
        }

        private static void ApplyGameMasterPreset(string gmName)
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            save.Username = gmName;
            save.Gold = 10000;
            save.Diamonds = 10000;
            save.HintTokens = 99;
            save.WheelFreeSpins = 99;
            save.UnlockedGoblinKingAlly = true;
            save.BestTowerFloorCleared = 5;
            save.TotalTowerClears = Mathf.Max(1, save.TotalTowerClears);
            save.UnlockedHeroIds = new List<string>
            {
                "Paladin", "Sniper", "Assassin", "Mage", "MagmaGolem", "GoblinKingAlly"
            };
            save.ClearedStageIds = new List<string>
            {
                "STAGE_1", "STAGE_2", "STAGE_3", "STAGE_4", "STAGE_5", "STAGE_6A", "STAGE_6B"
            };
            JsonSaveService.Save(save);
            PlayerCurrencyStore.SetCurrency(save.Gold, save.Diamonds);
        }

        private static bool ValidateInputs(Text targetStatus, string user, string pass)
        {
            if (string.IsNullOrWhiteSpace(user) || user.Length < 3 || user.Length > 20)
            {
                if (targetStatus != null)
                {
                    targetStatus.color = ColorStatusError;
                    targetStatus.text = "Tên đăng nhập phải từ 3 đến 20 ký tự.";
                }
                return false;
            }
            if (string.IsNullOrEmpty(pass) || pass.Length < 6)
            {
                if (targetStatus != null)
                {
                    targetStatus.color = ColorStatusError;
                    targetStatus.text = "Mật khẩu phải có ít nhất 6 ký tự.";
                }
                return false;
            }
            return true;
        }

        private void SetBusy(bool busy, string message, Color? messageColor = null)
        {
            isBusy = busy;
            Color col = messageColor ?? ColorStatusInfo;

            if (statusText != null)
            {
                statusText.color = col;
                statusText.text = message ?? string.Empty;
            }
            if (regStatusText != null)
            {
                regStatusText.color = col;
                regStatusText.text = message ?? string.Empty;
            }

            if (usernameInput != null) usernameInput.interactable = !busy;
            if (passwordInput != null) passwordInput.interactable = !busy;
            if (loginTogglePassButton != null) loginTogglePassButton.interactable = !busy;
            if (loginButton != null) loginButton.interactable = !busy;
            if (registerButton != null) registerButton.interactable = !busy;
            if (googleButton != null) googleButton.interactable = !busy;
            if (offlineButton != null) offlineButton.interactable = !busy;

            if (regUsernameInput != null) regUsernameInput.interactable = !busy;
            if (regPasswordInput != null) regPasswordInput.interactable = !busy;
            if (regConfirmPasswordInput != null) regConfirmPasswordInput.interactable = !busy;
            if (regTogglePassButton != null) regTogglePassButton.interactable = !busy;
            if (regToggleConfirmButton != null) regToggleConfirmButton.interactable = !busy;
            if (regSubmitButton != null) regSubmitButton.interactable = !busy;
            if (regBackButton != null) regBackButton.interactable = !busy;
        }

        private void CloseOverlay()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
            OnAuthCompleted?.Invoke();
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int size, FontStyle style,
            Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.text = content;
            txt.alignment = TextAnchor.MiddleLeft;
            // Không chặn raycast để thao tác chuột/chạm đi thẳng xuống Button & InputField
            txt.raycastTarget = false;
            return txt;
        }

        private static InputField CreateInputField(Transform parent, string name, string placeholder, Font font,
            Vector2 anchorMin, Vector2 anchorMax, bool isPassword)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = go.GetComponent<Image>();
            bg.color = new Color(0.11f, 0.14f, 0.21f, 1f);
            bg.raycastTarget = true;

            Text textComp = CreateText(go.transform, "Text", string.Empty, font, 16, FontStyle.Normal,
                Color.white, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
            textComp.supportRichText = false;

            Text phComp = CreateText(go.transform, "Placeholder", placeholder, font, 15, FontStyle.Italic,
                new Color(0.55f, 0.60f, 0.68f, 0.85f), new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));

            InputField input = go.GetComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = textComp;
            input.placeholder = phComp;
            input.interactable = true;
            input.shouldHideMobileInput = false;
            input.asteriskChar = '*';
            input.contentType = isPassword ? InputField.ContentType.Password : InputField.ContentType.Standard;
            input.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            return input;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, ButtonTone tone,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.raycastTarget = true;

            Text txt = CreateText(go.transform, "Label", label, font, 15, FontStyle.Bold,
                Color.white, Vector2.zero, Vector2.one);
            txt.alignment = TextAnchor.MiddleCenter;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.interactable = true;
            btn.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            AureliaGraphicsUpgrader.ApplyButtonTheme(btn, tone);
            return btn;
        }

        private static Font ResolveFont()
        {
            Font loaded = Resources.Load<Font>("Fonts/LiberationSans") ?? Resources.Load<Font>("LiberationSans");
            if (loaded != null) return loaded;
            Font[] loadedFonts = Resources.FindObjectsOfTypeAll<Font>();
            for (int i = 0; i < loadedFonts.Length; i++)
            {
                if (loadedFonts[i] != null && loadedFonts[i].name.IndexOf("LiberationSans", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return loadedFonts[i];
                }
            }
            try
            {
                Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (builtin != null) return builtin;
            }
            catch { }
            return Font.CreateDynamicFontFromOSFont("Arial", 16);
        }
    }
}
