using System;

namespace Aurelia.Online
{
    /// <summary>
    /// Cấu hình kết nối tới Supabase Project của Aurelia: Sunsworn.
    /// Lưu ý: Chỉ sử dụng anon public key ở client, tuyệt đối không đưa service_role key vào Unity.
    /// </summary>
    public static class SupabaseConfig
    {
        public const string ProjectUrl = "https://twtmvfryklswxqlkrxro.supabase.co";

        // Anon public key của project Aurelia: Sunsworn (an toàn cho client kèm RLS).
        public static string AnonKey { get; private set; } =
            "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InR3dG12ZnJ5a2xzd3hxbGtyeHJvIiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTg1NDY5NzIsImV4cCI6MjExNDEyMjk3Mn0.CUnMp_DKDq11If_OYb-GvzOc-3bb_llEKje7lTYJYt0";

        public const string GoogleRedirectPc = "http://127.0.0.1:54321/callback";
        public const string GoogleRedirectAndroid = "com.antigravity.aureliasunsworn://login-callback";

        public static string GetRedirectUrlForCurrentPlatform()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return GoogleRedirectAndroid;
#else
            return GoogleRedirectPc;
#endif
        }

        public static void SetRuntimeAnonKey(string anonKey)
        {
            AnonKey = string.IsNullOrWhiteSpace(anonKey) ? string.Empty : anonKey.Trim();
        }

        public static bool IsConfigured =>
            !string.IsNullOrWhiteSpace(ProjectUrl) &&
            !string.IsNullOrWhiteSpace(AnonKey);
    }
}
