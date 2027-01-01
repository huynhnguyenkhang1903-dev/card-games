using System;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Aurelia.Online
{
    [Serializable]
    public class SupabaseSession
    {
        public string access_token;
        public string refresh_token;
        public long expires_in;
        public string token_type;
        public SupabaseUser user;
    }

    [Serializable]
    public class SupabaseUser
    {
        public string id;
        public string email;
    }

    [Serializable]
    public class SupabaseAuthResult
    {
        public bool Success;
        public string ErrorMessage;
        public SupabaseSession Session;
    }

    [Serializable]
    internal class AuthEmailPasswordBody
    {
        public string email;
        public string password;
    }

    [Serializable]
    internal class AuthRefreshBody
    {
        public string refresh_token;
    }

    [Serializable]
    internal class AuthPkceBody
    {
        public string auth_code;
        public string code_verifier;
    }

    [Serializable]
    internal class AuthPasswordUpdateBody
    {
        public string password;
    }

    /// <summary>
    /// Quản lý xác thực Supabase Auth (Username/Password giả lập email @aurelia.game & Google OAuth PKCE).
    /// Dùng JsonUtility thuần của Unity, không phụ thuộc package ngoài.
    /// </summary>
    public static class SupabaseAuthService
    {
        private const string RefreshTokenPrefKey = "Aurelia_Supabase_RefreshToken";

        public static SupabaseSession CurrentSession { get; private set; }
        public static string CurrentAuthProvider { get; private set; } = string.Empty;
        public static bool IsAuthenticated => CurrentSession != null && !string.IsNullOrEmpty(CurrentSession.access_token);
        public static string CurrentUserId => CurrentSession?.user?.id ?? string.Empty;
        public static bool IsPasswordAccount
        {
            get
            {
                if (!IsAuthenticated) return false;
                if (string.Equals(CurrentAuthProvider, "google", StringComparison.OrdinalIgnoreCase)) return false;
                if (string.Equals(CurrentAuthProvider, "password", StringComparison.OrdinalIgnoreCase)) return true;
                return !string.IsNullOrEmpty(CurrentSession?.user?.email) &&
                       CurrentSession.user.email.EndsWith("@aurelia.game", StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void SetAuthProvider(string provider)
        {
            CurrentAuthProvider = string.Equals(provider, "google", StringComparison.OrdinalIgnoreCase)
                ? "google"
                : "password";
        }

        public static string BuildInternalEmail(string username)
        {
            string clean = (username ?? string.Empty).Trim().ToLowerInvariant();
            return $"{clean}@aurelia.game";
        }

        public static async Task<SupabaseAuthResult> SignUpWithUsernameAsync(string username, string password)
        {
            if (!SupabaseConfig.IsConfigured)
            {
                return Fail("Chưa cấu hình Supabase AnonKey.");
            }

            string payload = JsonUtility.ToJson(new AuthEmailPasswordBody
            {
                email = BuildInternalEmail(username),
                password = password
            });

            SupabaseAuthResult res = await PostAuthJsonAsync($"{SupabaseConfig.ProjectUrl}/auth/v1/signup", payload);
            if (res.Success) CurrentAuthProvider = "password";
            return res;
        }

        public static async Task<SupabaseAuthResult> SignInWithUsernameAsync(string username, string password)
        {
            if (!SupabaseConfig.IsConfigured)
            {
                return Fail("Chưa cấu hình Supabase AnonKey.");
            }

            string loginEmail = await ResolveLoginEmailByUsernameAsync(username);
            string payload = JsonUtility.ToJson(new AuthEmailPasswordBody
            {
                email = loginEmail,
                password = password
            });

            SupabaseAuthResult res = await PostAuthJsonAsync($"{SupabaseConfig.ProjectUrl}/auth/v1/token?grant_type=password", payload);
            if (res.Success) CurrentAuthProvider = "password";
            return res;
        }

        public static async Task<string> ResolveLoginEmailByUsernameAsync(string username)
        {
            string fallback = BuildInternalEmail(username);
            if (string.IsNullOrWhiteSpace(username) || !SupabaseConfig.IsConfigured) return fallback;

            string escaped = username.Trim().Replace("\\", "\\\\").Replace("\"", "\\\"");
            string body = $"{{\"p_username\":\"{escaped}\"}}";
            byte[] bodyBytes = Encoding.UTF8.GetBytes(body);

            using (UnityWebRequest req = new UnityWebRequest($"{SupabaseConfig.ProjectUrl}/rest/v1/rpc/get_login_email_by_username", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(bodyBytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("apikey", SupabaseConfig.AnonKey);
                req.SetRequestHeader("Content-Type", "application/json");
                await SendRequestAsync(req);

                if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrWhiteSpace(req.downloadHandler.text))
                {
                    string raw = req.downloadHandler.text.Trim();
                    if (raw.StartsWith("\"") && raw.EndsWith("\"") && raw.Length > 2)
                    {
                        string email = raw.Substring(1, raw.Length - 2).Trim();
                        if (email.Contains("@")) return email;
                    }
                }
            }

            return fallback;
        }

        public static async Task<SupabaseAuthResult> RequestLinkRecoveryEmailAsync(string gmail)
        {
            if (!SupabaseConfig.IsConfigured) return Fail("Chưa cấu hình Supabase AnonKey.");
            if (!IsAuthenticated) return Fail("Bạn chưa đăng nhập tài khoản.");
            if (!IsPasswordAccount) return Fail("Tài khoản Google không cần liên kết Gmail khôi phục.");

            string clean = (gmail ?? string.Empty).Trim().ToLowerInvariant();
            if (!IsValidGmailOrEmail(clean)) return Fail("Vui lòng nhập địa chỉ Gmail hợp lệ.");

            string escaped = clean.Replace("\\", "\\\\").Replace("\"", "\\\"");
            string body = $"{{\"email\":\"{escaped}\"}}";
            byte[] bytes = Encoding.UTF8.GetBytes(body);

            using (UnityWebRequest req = new UnityWebRequest($"{SupabaseConfig.ProjectUrl}/auth/v1/user", "PUT"))
            {
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("apikey", SupabaseConfig.AnonKey);
                req.SetRequestHeader("Authorization", $"Bearer {CurrentSession.access_token}");
                req.SetRequestHeader("Content-Type", "application/json");
                await SendRequestAsync(req);

                if (req.result != UnityWebRequest.Result.Success)
                {
                    string err = !string.IsNullOrEmpty(req.downloadHandler.text) ? req.downloadHandler.text : req.error;
                    return Fail($"Không gửi được mã OTP: {err}");
                }
            }

            return new SupabaseAuthResult { Success = true, Session = CurrentSession };
        }

        public static async Task<SupabaseAuthResult> VerifyLinkRecoveryEmailOtpAsync(string gmail, string otp)
        {
            if (!SupabaseConfig.IsConfigured) return Fail("Chưa cấu hình Supabase AnonKey.");
            if (!IsAuthenticated) return Fail("Bạn chưa đăng nhập tài khoản.");

            string cleanEmail = (gmail ?? string.Empty).Trim().ToLowerInvariant();
            string cleanOtp = (otp ?? string.Empty).Trim();
            if (!IsValidGmailOrEmail(cleanEmail)) return Fail("Địa chỉ Gmail không hợp lệ.");
            if (cleanOtp.Length < 6) return Fail("Mã OTP phải có ít nhất 6 chữ số.");

            string body = $"{{\"type\":\"email_change\",\"email\":\"{cleanEmail}\",\"token\":\"{cleanOtp}\"}}";
            SupabaseAuthResult res = await PostAuthJsonAsync($"{SupabaseConfig.ProjectUrl}/auth/v1/verify", body);
            if (res.Success)
            {
                CurrentAuthProvider = "password";
                if (CurrentSession?.user != null) CurrentSession.user.email = cleanEmail;
            }
            return res;
        }

        public static async Task<SupabaseAuthResult> RequestPasswordResetOtpAsync(string gmail)
        {
            if (!SupabaseConfig.IsConfigured) return Fail("Chưa cấu hình Supabase AnonKey.");

            string clean = (gmail ?? string.Empty).Trim().ToLowerInvariant();
            if (!IsValidGmailOrEmail(clean)) return Fail("Vui lòng nhập địa chỉ Gmail đã liên kết.");

            string body = $"{{\"email\":\"{clean}\"}}";
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            using (UnityWebRequest req = new UnityWebRequest($"{SupabaseConfig.ProjectUrl}/auth/v1/recover", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("apikey", SupabaseConfig.AnonKey);
                req.SetRequestHeader("Content-Type", "application/json");
                await SendRequestAsync(req);

                if (req.result != UnityWebRequest.Result.Success)
                {
                    string err = !string.IsNullOrEmpty(req.downloadHandler.text) ? req.downloadHandler.text : req.error;
                    return Fail($"Không gửi được OTP đặt lại mật khẩu: {err}");
                }
            }

            return new SupabaseAuthResult { Success = true };
        }

        public static async Task<SupabaseAuthResult> ResetPasswordWithOtpAsync(string gmail, string otp, string newPassword)
        {
            if (!SupabaseConfig.IsConfigured) return Fail("Chưa cấu hình Supabase AnonKey.");

            string cleanEmail = (gmail ?? string.Empty).Trim().ToLowerInvariant();
            string cleanOtp = (otp ?? string.Empty).Trim();
            if (!IsValidGmailOrEmail(cleanEmail)) return Fail("Địa chỉ Gmail không hợp lệ.");
            if (cleanOtp.Length < 6) return Fail("Mã OTP phải có ít nhất 6 chữ số.");
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6) return Fail("Mật khẩu mới phải có ít nhất 6 ký tự.");

            string verifyBody = $"{{\"type\":\"recovery\",\"email\":\"{cleanEmail}\",\"token\":\"{cleanOtp}\"}}";
            SupabaseAuthResult verifyRes = await PostAuthJsonAsync($"{SupabaseConfig.ProjectUrl}/auth/v1/verify", verifyBody);
            if (!verifyRes.Success || string.IsNullOrEmpty(verifyRes.Session?.access_token))
            {
                return Fail("Mã OTP không đúng hoặc đã hết hạn.");
            }

            string updatePayload = JsonUtility.ToJson(new AuthPasswordUpdateBody { password = newPassword });
            byte[] updateBytes = Encoding.UTF8.GetBytes(updatePayload);
            using (UnityWebRequest updateReq = new UnityWebRequest($"{SupabaseConfig.ProjectUrl}/auth/v1/user", "PUT"))
            {
                updateReq.uploadHandler = new UploadHandlerRaw(updateBytes);
                updateReq.downloadHandler = new DownloadHandlerBuffer();
                updateReq.SetRequestHeader("apikey", SupabaseConfig.AnonKey);
                updateReq.SetRequestHeader("Authorization", $"Bearer {verifyRes.Session.access_token}");
                updateReq.SetRequestHeader("Content-Type", "application/json");
                await SendRequestAsync(updateReq);

                if (updateReq.result != UnityWebRequest.Result.Success)
                {
                    await SignOutAsync();
                    string err = !string.IsNullOrEmpty(updateReq.downloadHandler.text) ? updateReq.downloadHandler.text : updateReq.error;
                    return Fail($"Đặt lại mật khẩu thất bại: {err}");
                }
            }

            await SignOutAsync();
            return new SupabaseAuthResult { Success = true };
        }

        private static bool IsValidGmailOrEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            int at = email.IndexOf('@');
            int dot = email.LastIndexOf('.');
            return at > 0 && dot > at + 1 && dot < email.Length - 1 && !email.Contains(" ");
        }

        public static async Task<SupabaseAuthResult> TryRestoreSessionAsync()
        {
            string savedRefresh = PlayerPrefs.GetString(RefreshTokenPrefKey, string.Empty);
            if (string.IsNullOrEmpty(savedRefresh) || !SupabaseConfig.IsConfigured)
            {
                return Fail("Không có phiên đăng nhập trước đó.");
            }

            string payload = JsonUtility.ToJson(new AuthRefreshBody { refresh_token = savedRefresh });
            return await PostAuthJsonAsync($"{SupabaseConfig.ProjectUrl}/auth/v1/token?grant_type=refresh_token", payload);
        }

        public static async Task<SupabaseAuthResult> SignInWithGoogleAsync(int timeoutSeconds = 120)
        {
            if (!SupabaseConfig.IsConfigured)
            {
                return Fail("Chưa cấu hình Supabase AnonKey.");
            }

            string codeVerifier = GenerateCodeVerifier();
            string codeChallenge = ComputeCodeChallenge(codeVerifier);
            string redirectUrl = SupabaseConfig.GetRedirectUrlForCurrentPlatform();

            string authUrl =
                $"{SupabaseConfig.ProjectUrl}/auth/v1/authorize" +
                $"?provider=google" +
                $"&redirect_to={UnityWebRequest.EscapeURL(redirectUrl)}" +
                $"&code_challenge={UnityWebRequest.EscapeURL(codeChallenge)}" +
                $"&code_challenge_method=s256";

#if UNITY_ANDROID && !UNITY_EDITOR
            string authCode = await WaitForAndroidDeepLinkCodeAsync(authUrl, timeoutSeconds);
#else
            string authCode = await WaitForLocalhostLoopbackCodeAsync(authUrl, redirectUrl, timeoutSeconds);
#endif
            if (string.IsNullOrEmpty(authCode))
            {
                return Fail("Đăng nhập Google bị hủy hoặc quá thời gian chờ.");
            }

            string exchangePayload = JsonUtility.ToJson(new AuthPkceBody
            {
                auth_code = authCode,
                code_verifier = codeVerifier
            });

            SupabaseAuthResult pkceRes = await PostAuthJsonAsync($"{SupabaseConfig.ProjectUrl}/auth/v1/token?grant_type=pkce", exchangePayload);
            if (pkceRes.Success) CurrentAuthProvider = "google";
            return pkceRes;
        }

        public static async Task SignOutAsync()
        {
            if (IsAuthenticated && SupabaseConfig.IsConfigured)
            {
                using (UnityWebRequest req = new UnityWebRequest($"{SupabaseConfig.ProjectUrl}/auth/v1/logout", "POST"))
                {
                    req.downloadHandler = new DownloadHandlerBuffer();
                    req.SetRequestHeader("apikey", SupabaseConfig.AnonKey);
                    req.SetRequestHeader("Authorization", $"Bearer {CurrentSession.access_token}");
                    await SendRequestAsync(req);
                }
            }

            CurrentSession = null;
            PlayerPrefs.DeleteKey(RefreshTokenPrefKey);
            PlayerPrefs.Save();
        }

        public static async Task<SupabaseAuthResult> ChangePasswordAsync(string currentPassword, string newPassword)
        {
            if (!SupabaseConfig.IsConfigured)
            {
                return Fail("Chưa cấu hình Supabase AnonKey.");
            }
            if (!IsAuthenticated)
            {
                return Fail("Bạn chưa đăng nhập tài khoản.");
            }
            if (!IsPasswordAccount)
            {
                return Fail("Tài khoản Google đổi mật khẩu trực tiếp trên Google.");
            }
            if (string.IsNullOrEmpty(currentPassword))
            {
                return Fail("Vui lòng nhập mật khẩu hiện tại.");
            }
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            {
                return Fail("Mật khẩu mới phải có ít nhất 6 ký tự.");
            }
            if (string.Equals(currentPassword, newPassword, StringComparison.Ordinal))
            {
                return Fail("Mật khẩu mới không được trùng mật khẩu hiện tại.");
            }

            // 1. Xác minh mật khẩu hiện tại trước khi cho phép đổi
            string verifyPayload = JsonUtility.ToJson(new AuthEmailPasswordBody
            {
                email = CurrentSession.user.email,
                password = currentPassword
            });

            byte[] verifyBytes = Encoding.UTF8.GetBytes(verifyPayload);
            using (UnityWebRequest verifyReq = new UnityWebRequest($"{SupabaseConfig.ProjectUrl}/auth/v1/token?grant_type=password", "POST"))
            {
                verifyReq.uploadHandler = new UploadHandlerRaw(verifyBytes);
                verifyReq.downloadHandler = new DownloadHandlerBuffer();
                verifyReq.SetRequestHeader("apikey", SupabaseConfig.AnonKey);
                verifyReq.SetRequestHeader("Content-Type", "application/json");

                await SendRequestAsync(verifyReq);
                if (verifyReq.result != UnityWebRequest.Result.Success)
                {
                    return Fail("Mật khẩu hiện tại không đúng.");
                }

                SupabaseSession refreshed = JsonUtility.FromJson<SupabaseSession>(verifyReq.downloadHandler.text);
                if (refreshed != null && !string.IsNullOrEmpty(refreshed.access_token))
                {
                    CurrentSession = refreshed;
                    if (!string.IsNullOrEmpty(refreshed.refresh_token))
                    {
                        PlayerPrefs.SetString(RefreshTokenPrefKey, refreshed.refresh_token);
                        PlayerPrefs.Save();
                    }
                }
            }

            // 2. Cập nhật mật khẩu mới qua PUT /auth/v1/user
            string updatePayload = JsonUtility.ToJson(new AuthPasswordUpdateBody { password = newPassword });
            byte[] updateBytes = Encoding.UTF8.GetBytes(updatePayload);
            using (UnityWebRequest updateReq = new UnityWebRequest($"{SupabaseConfig.ProjectUrl}/auth/v1/user", "PUT"))
            {
                updateReq.uploadHandler = new UploadHandlerRaw(updateBytes);
                updateReq.downloadHandler = new DownloadHandlerBuffer();
                updateReq.SetRequestHeader("apikey", SupabaseConfig.AnonKey);
                updateReq.SetRequestHeader("Authorization", $"Bearer {CurrentSession.access_token}");
                updateReq.SetRequestHeader("Content-Type", "application/json");

                await SendRequestAsync(updateReq);
                if (updateReq.result != UnityWebRequest.Result.Success)
                {
                    string err = !string.IsNullOrEmpty(updateReq.downloadHandler.text) ? updateReq.downloadHandler.text : updateReq.error;
                    return Fail($"Đổi mật khẩu thất bại: {err}");
                }
            }

            return new SupabaseAuthResult { Success = true, Session = CurrentSession };
        }

        private static async Task<SupabaseAuthResult> PostAuthJsonAsync(string url, string jsonBody)
        {
            byte[] bodyBytes = Encoding.UTF8.GetBytes(jsonBody);
            using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(bodyBytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("apikey", SupabaseConfig.AnonKey);
                req.SetRequestHeader("Content-Type", "application/json");

                await SendRequestAsync(req);

                if (req.result != UnityWebRequest.Result.Success)
                {
                    string err = !string.IsNullOrEmpty(req.downloadHandler.text) ? req.downloadHandler.text : req.error;
                    return Fail(err);
                }

                SupabaseSession session = JsonUtility.FromJson<SupabaseSession>(req.downloadHandler.text);
                if (session == null || string.IsNullOrEmpty(session.access_token))
                {
                    return Fail("Phản hồi xác thực không chứa access_token.");
                }

                CurrentSession = session;
                if (!string.IsNullOrEmpty(session.refresh_token))
                {
                    PlayerPrefs.SetString(RefreshTokenPrefKey, session.refresh_token);
                    PlayerPrefs.Save();
                }

                return new SupabaseAuthResult { Success = true, Session = session };
            }
        }

        private static async Task<string> WaitForLocalhostLoopbackCodeAsync(string authUrl, string redirectUrl, int timeoutSeconds)
        {
            HttpListener listener = new HttpListener();
            string prefix = redirectUrl.EndsWith("/") ? redirectUrl : redirectUrl + "/";
            listener.Prefixes.Add(prefix);

            try
            {
                listener.Start();
                Application.OpenURL(authUrl);

                Task<HttpListenerContext> contextTask = listener.GetContextAsync();
                Task timeoutTask = Task.Delay(TimeSpan.FromSeconds(timeoutSeconds));
                Task completed = await Task.WhenAny(contextTask, timeoutTask);

                if (completed != contextTask)
                {
                    return string.Empty;
                }

                HttpListenerContext ctx = await contextTask;
                string code = ctx.Request.QueryString["code"];

                byte[] responseBytes = Encoding.UTF8.GetBytes(
                    "<html><body style='font-family:sans-serif;background:#0e141f;color:#fff;text-align:center;padding-top:60px;'>" +
                    "<h2>Đăng nhập thành công!</h2><p>Bạn có thể đóng tab này và quay lại Aurelia: Sunsworn.</p>" +
                    "</body></html>");
                ctx.Response.ContentType = "text/html; charset=utf-8";
                ctx.Response.ContentLength64 = responseBytes.Length;
                await ctx.Response.OutputStream.WriteAsync(responseBytes, 0, responseBytes.Length);
                ctx.Response.Close();

                return code ?? string.Empty;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SupabaseAuthService] Lỗi Google OAuth loopback: {ex.Message}");
                return string.Empty;
            }
            finally
            {
                if (listener.IsListening) listener.Stop();
                listener.Close();
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static async Task<string> WaitForAndroidDeepLinkCodeAsync(string authUrl, int timeoutSeconds)
        {
            TaskCompletionSource<string> tcs = new TaskCompletionSource<string>();
            void OnDeepLink(string url)
            {
                string code = ExtractQueryParam(url, "code");
                if (!string.IsNullOrEmpty(code))
                {
                    tcs.TrySetResult(code);
                }
            }

            Application.deepLinkActivated += OnDeepLink;
            try
            {
                Application.OpenURL(authUrl);
                Task timeoutTask = Task.Delay(TimeSpan.FromSeconds(timeoutSeconds));
                Task completed = await Task.WhenAny(tcs.Task, timeoutTask);
                return completed == tcs.Task ? await tcs.Task : string.Empty;
            }
            finally
            {
                Application.deepLinkActivated -= OnDeepLink;
            }
        }

        private static string ExtractQueryParam(string url, string key)
        {
            if (string.IsNullOrEmpty(url)) return string.Empty;
            int qIndex = url.IndexOf('?');
            if (qIndex < 0) return string.Empty;
            string query = url.Substring(qIndex + 1);
            foreach (string pair in query.Split('&'))
            {
                string[] kv = pair.Split('=');
                if (kv.Length == 2 && kv[0] == key)
                {
                    return Uri.UnescapeDataString(kv[1]);
                }
            }
            return string.Empty;
        }
#endif

        private static string GenerateCodeVerifier()
        {
            byte[] bytes = new byte[32];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return Base64UrlEncode(bytes);
        }

        private static string ComputeCodeChallenge(string verifier)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(verifier));
                return Base64UrlEncode(hash);
            }
        }

        private static string Base64UrlEncode(byte[] bytes)
        {
            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private static Task SendRequestAsync(UnityWebRequest req)
        {
            TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();
            UnityWebRequestAsyncOperation op = req.SendWebRequest();
            op.completed += _ => tcs.TrySetResult(true);
            return tcs.Task;
        }

        private static SupabaseAuthResult Fail(string message) =>
            new SupabaseAuthResult { Success = false, ErrorMessage = message };
    }
}
