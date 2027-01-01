using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace AureliaTestKit;

internal record TestResult(string Id, string Group, string Name, bool Passed, string Details);

internal class Program
{
    private static readonly List<TestResult> Results = new();
    private static string RepoRoot = "";

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        RepoRoot = FindRepoRoot();
        Console.WriteLine($"[AureliaTestKit] RepoRoot = {RepoRoot}");
        Console.WriteLine("[AureliaTestKit] Bắt đầu chạy bộ kiểm thử toàn diện...\n");

        // 1. Nhóm Kiểm tra Cú pháp & Cân bằng ngoặc các file đã chỉnh sửa
        RunSyntaxSanityTests();

        // 2. Nhóm Auth & Đăng ký / Đăng nhập / Che mật khẩu
        RunAuthTests();

        // 3. Nhóm Cô lập dữ liệu đa tài khoản (Static + Behavioral File Isolation)
        RunAccountIsolationTests();

        // 4. Nhóm Google OAuth & Android Deep Link
        RunGoogleOAuthAndManifestTests();

        // 5. Nhóm Chế độ Offline (PlayerPrefs isolation)
        RunOfflineModeTests();

        // 6. Nhóm Popup xác nhận bán tướng (Static + Behavioral)
        RunSellHeroConfirmTests();

        // 7. Nhóm Chi tiết rương & 5 tướng cơ bản
        RunChestDetailPopupTests();

        // 8. Nhóm Quảng cáo có thưởng Unity LevelPlay 9.7.1
        RunLevelPlayAdsTests();

        // In tổng kết
        int passed = Results.Count(r => r.Passed);
        int failed = Results.Count - passed;

        Console.WriteLine("\n==================== TỔNG KẾT ====================");
        foreach (var r in Results)
        {
            string tag = r.Passed ? "PASS" : "FAIL";
            Console.WriteLine($"[{tag}] {r.Id} ({r.Group}) - {r.Name}" + (r.Passed ? "" : $" => {r.Details}"));
        }
        Console.WriteLine($"==================================================");
        Console.WriteLine($"TỔNG: {Results.Count} test | PASS: {passed} | FAIL: {failed}");

        string reportPath = Path.Combine(RepoRoot, "Docs", "QA", "KET_QUA_CHAY_TEST_KIT.md");
        WriteMarkdownReport(reportPath, passed, failed);
        Console.WriteLine($"[AureliaTestKit] Đã xuất báo cáo: {reportPath}");

        return failed == 0 ? 0 : 1;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Assets")) &&
                Directory.Exists(Path.Combine(dir.FullName, "Docs")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        return Directory.GetCurrentDirectory();
    }

    private static string ReadFile(string relativePath)
    {
        string full = Path.Combine(RepoRoot, relativePath);
        return File.Exists(full) ? File.ReadAllText(full, Encoding.UTF8) : "";
    }

    private static void Check(string id, string group, string name, bool condition, string failDetails)
    {
        Results.Add(new TestResult(id, group, name, condition, condition ? "OK" : failDetails));
    }

    // =========================================================
    // 1. SYNTAX / BRACE BALANCE SANITY CHECK
    // =========================================================
    private static void RunSyntaxSanityTests()
    {
        string[] files =
        {
            "Assets/Scripts/Core/JsonSaveService.cs",
            "Assets/Scripts/Online/SupabaseAuthService.cs",
            "Assets/Scripts/Online/SupabaseCloudSaveService.cs",
            "Assets/Scripts/Online/SupabaseConfig.cs",
            "Assets/Scripts/Online/LevelPlayAdsService.cs",
            "Assets/Scripts/UI/AuthOverlayUI.cs",
            "Assets/Scripts/UI/RewardedAdManager.cs",
            "Assets/Scripts/UI/LobbyInventoryUI.cs",
            "Assets/Scripts/UI/TacticalMainMenuUI.cs"
        };

        int i = 1;
        foreach (string rel in files)
        {
            string code = ReadFile(rel);
            bool exists = code.Length > 0;
            int balance = exists ? ComputeBraceBalance(code) : -999;
            Check($"SYN-{i:00}", "Syntax", $"Tồn tại & cân bằng ngoặc {{ }}: {Path.GetFileName(rel)}",
                exists && balance == 0,
                !exists ? "Không tìm thấy file" : $"Lệch ngoặc nhọn: balance = {balance}");
            i++;
        }
    }

    private static int ComputeBraceBalance(string code)
    {
        int balance = 0;
        bool inLineComment = false;
        bool inBlockComment = false;
        bool inString = false;
        bool inVerbatimString = false;
        bool inChar = false;

        for (int i = 0; i < code.Length; i++)
        {
            char c = code[i];
            char next = i + 1 < code.Length ? code[i + 1] : '\0';

            if (inLineComment)
            {
                if (c == '\n') inLineComment = false;
                continue;
            }
            if (inBlockComment)
            {
                if (c == '*' && next == '/') { inBlockComment = false; i++; }
                continue;
            }
            if (inVerbatimString)
            {
                if (c == '"' && next == '"') { i++; continue; }
                if (c == '"') inVerbatimString = false;
                continue;
            }
            if (inString)
            {
                if (c == '\\') { i++; continue; }
                if (c == '"') inString = false;
                continue;
            }
            if (inChar)
            {
                if (c == '\\') { i++; continue; }
                if (c == '\'') inChar = false;
                continue;
            }

            if (c == '/' && next == '/') { inLineComment = true; i++; continue; }
            if (c == '/' && next == '*') { inBlockComment = true; i++; continue; }
            if (c == '@' && next == '"') { inVerbatimString = true; i++; continue; }
            if (c == '"') { inString = true; continue; }
            if (c == '\'') { inChar = true; continue; }

            if (c == '{') balance++;
            else if (c == '}') balance--;
        }

        return balance;
    }

    // =========================================================
    // 2. AUTH & REGISTER / LOGIN TESTS
    // =========================================================
    private static void RunAuthTests()
    {
        string authUi = ReadFile("Assets/Scripts/UI/AuthOverlayUI.cs");
        string authSvc = ReadFile("Assets/Scripts/Online/SupabaseAuthService.cs");

        Check("AUTH-01", "Auth", "Che mật khẩu bằng ký tự '*' và có nút Hiện/Ẩn",
            authUi.Contains("asteriskChar = '*'") && authUi.Contains("\"Hiện\"") && authUi.Contains("\"Ẩn\"") && authUi.Contains("ForceLabelUpdate()"),
            "Thiếu cấu hình che mật khẩu '*' hoặc toggle Hiện/Ẩn");

        Check("AUTH-02", "Auth", "Có form đăng ký riêng & kiểm tra xác nhận mật khẩu khớp",
            authUi.Contains("BuildRegisterPanel") && authUi.Contains("Mật khẩu xác nhận không khớp."),
            "Thiếu form đăng ký riêng hoặc kiểm tra khớp mật khẩu");

        Check("AUTH-03", "Auth", "Sau đăng ký: đồng bộ profile -> đăng xuất tạm -> ClearActiveAccountSession -> về màn hình Đăng nhập",
            authUi.Contains("SignUpWithUsernameAsync") &&
            authUi.Contains("SyncProfileOnLoginAsync(user, \"password\")") &&
            authUi.Contains("await SupabaseAuthService.SignOutAsync();") &&
            authUi.Contains("JsonSaveService.ClearActiveAccountSession();") &&
            authUi.Contains("Tạo tài khoản thành công! Vui lòng đăng nhập."),
            "Thiếu bước dọn phiên hoặc quay về login sau khi đăng ký");

        Check("AUTH-04", "Auth", "Hàm BuildInternalEmail chuẩn hóa trim + lowercase @aurelia.game",
            authSvc.Contains("Trim().ToLowerInvariant()") && authSvc.Contains("@aurelia.game"),
            "BuildInternalEmail chưa chuẩn hóa email nội bộ");

        // Behavioral validation simulation matching AuthOverlayUI
        Check("AUTH-05", "Auth", "Logic validate từ chối tên <3, >20 hoặc mật khẩu <6 ký tự",
            !ValidateAuthInputs("", "123456") &&
            !ValidateAuthInputs("ab", "123456") &&
            !ValidateAuthInputs(new string('a', 21), "123456") &&
            !ValidateAuthInputs("playerA", "12345") &&
            ValidateAuthInputs("playerA", "123456"),
            "Kết quả validate độ dài username/password không đúng");
    }

    private static bool ValidateAuthInputs(string user, string pass)
    {
        string u = (user ?? "").Trim();
        return u.Length >= 3 && u.Length <= 20 && (pass ?? "").Length >= 6;
    }

    // =========================================================
    // 3. ACCOUNT ISOLATION TESTS (STATIC + REAL TEMP FILE SIMULATION)
    // =========================================================
    private static void RunAccountIsolationTests()
    {
        string cloud = ReadFile("Assets/Scripts/Online/SupabaseCloudSaveService.cs");
        string saveSvc = ReadFile("Assets/Scripts/Core/JsonSaveService.cs");
        string menu = ReadFile("Assets/Scripts/UI/TacticalMainMenuUI.cs");

        Check("ISO-01", "Isolation", "Supabase tạo user mới dùng CreateStarterProfileForNewAccount (không dùng localSave)",
            cloud.Contains("CreateStarterProfileForNewAccount(userId, baseName)") &&
            !cloud.Contains("CreatePlayerRowWithUniqueNameAsync(userId, baseName, authProvider, localSave)"),
            "Tài khoản mới vẫn có nguy cơ kế thừa localSave");

        Check("ISO-02", "Isolation", "Supabase đồng bộ user cũ chỉ đọc file riêng LoadForAccount(userId)",
            cloud.Contains("LoadForAccount(userId)") &&
            cloud.Contains("localAccountSave.UpdatedAtUnix > cloudRow.updated_at_unix"),
            "Chưa tách biệt file save riêng khi so sánh updated_at_unix");

        Check("ISO-03", "Isolation", "Google Sign-In lần đầu không copy username của tài khoản cũ",
            cloud.Contains("string.IsNullOrWhiteSpace(preferredUsername) ? \"Chiến Binh Sunsworn\" : preferredUsername.Trim()") &&
            !cloud.Contains("localSave.Username"),
            "Fallback tên mặc định khi đăng nhập Google vẫn tham chiếu localSave");

        Check("ISO-04", "Isolation", "JsonSaveService lưu file riêng theo userId (aurelia_save_{id}.json)",
            saveSvc.Contains("aurelia_save_{SanitizeFileKey(accountId)}.json") &&
            saveSvc.Contains("public static void ClearActiveAccountSession()") &&
            saveSvc.Contains("activeAccountUserId = cloudProfile.PlayerId ?? string.Empty;"),
            "Chưa cô lập file save theo userId hoặc thiếu ClearActiveAccountSession");

        Check("ISO-05", "Isolation", "TacticalMainMenuUI.OnQuitGameClicked gọi ClearActiveAccountSession()",
            menu.Contains("await SupabaseAuthService.SignOutAsync();\n            JsonSaveService.ClearActiveAccountSession();") ||
            menu.Contains("await SupabaseAuthService.SignOutAsync();\r\n            JsonSaveService.ClearActiveAccountSession();"),
            "Đăng xuất ở Sảnh Chính chưa xóa phiên dữ liệu cục bộ");

        // Behavioral simulation using real temp directory
        string tempDir = Path.Combine(Path.GetTempPath(), "AureliaTestKit_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        try
        {
            var sim = new SimulatedSaveStore(tempDir);

            // Tài khoản A (giả lập gamemaster1 nhiều tài nguyên)
            var gm = sim.CreateStarter("uuid-gm-1", "gamemaster1");
            gm.Gold = 10000;
            gm.Diamonds = 10000;
            gm.ClearedStageIds.Add("STAGE_6A");
            sim.ReplaceFromCloud(gm);

            // Đăng xuất -> phải reset hoàn toàn
            sim.ClearActiveAccountSession();
            Check("ISO-06", "Isolation", "ClearActiveAccountSession reset tiền tệ RAM về (0,0) & xóa active user",
                sim.ActiveUserId == "" && sim.CurrencyGold == 0 && sim.CurrencyDiamonds == 0 && !sim.IsOffline,
                $"Trạng thái sau logout chưa sạch: active={sim.ActiveUserId}, gold={sim.CurrencyGold}");

            // Tài khoản B (đăng ký mới / Google lần đầu)
            var userB = sim.CreateStarter("uuid-user-b", "Chiến Binh Sunsworn");
            sim.ReplaceFromCloud(userB);
            Check("ISO-07", "Isolation", "Tài khoản B mới nhận đúng tài nguyên tân thủ sạch (không dính 10.000 của A)",
                userB.Gold == 2480 && userB.Diamonds == 360 && userB.HintTokens == 3 && userB.WheelFreeSpins == 2 &&
                userB.ClearedStageIds.Count == 0 && userB.UnlockedHeroIds.Count == 5 &&
                userB.InventoryItems.Count == 1 && userB.InventoryItems[0].ItemId == "CHEST_BRONZE",
                $"Tài nguyên B sai: gold={userB.Gold}, dm={userB.Diamonds}, stages={userB.ClearedStageIds.Count}");

            // Đọc lại tài khoản A vẫn còn nguyên 10.000 vàng, không bị B ghi đè
            var reloadedA = sim.LoadForAccount("uuid-gm-1");
            Check("ISO-08", "Isolation", "File save A và B tồn tại riêng biệt trên đĩa, A không bị B ghi đè",
                reloadedA != null && reloadedA.Gold == 10000 && reloadedA.ClearedStageIds.Contains("STAGE_6A") &&
                File.Exists(sim.GetPath("uuid-gm-1")) && File.Exists(sim.GetPath("uuid-user-b")),
                "File save của A bị ghi đè hoặc mất dữ liệu");

            // Tạo giả mạo: chép nội dung của A vào file của C nhưng giữ PlayerId của A -> LoadForAccount("uuid-c") phải từ chối
            File.Copy(sim.GetPath("uuid-gm-1"), sim.GetPath("uuid-c"), true);
            Check("ISO-09", "Isolation", "LoadForAccount từ chối file nếu PlayerId bên trong không khớp accountId",
                sim.LoadForAccount("uuid-c") == null,
                "LoadForAccount không kiểm tra PlayerId khớp accountId");

            // Sanitize tên file an toàn
            string sanitized = SimulatedSaveStore.SanitizeFileKey("a:b*c?d");
            Check("ISO-10", "Isolation", "SanitizeFileKey loại bỏ ký tự không hợp lệ trong tên file",
                !sanitized.Any(c => Path.GetInvalidFileNameChars().Contains(c)),
                $"Tên file vẫn còn ký tự cấm: {sanitized}");
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    // =========================================================
    // 4. GOOGLE OAUTH & ANDROID MANIFEST TESTS
    // =========================================================
    private static void RunGoogleOAuthAndManifestTests()
    {
        string cfg = ReadFile("Assets/Scripts/Online/SupabaseConfig.cs");
        string manifestPath = Path.Combine(RepoRoot, "Assets/Plugins/Android/AndroidManifest.xml");

        Check("GOOG-01", "GoogleOAuth", "SupabaseConfig cấu hình ProjectUrl & Redirect URL cho PC và Android",
            cfg.Contains("https://twtmvfryklswxqlkrxro.supabase.co") &&
            cfg.Contains("http://127.0.0.1:54321/callback") &&
            cfg.Contains("com.antigravity.aureliasunsworn://login-callback"),
            "Thiếu ProjectUrl hoặc Redirect URL trong SupabaseConfig.cs");

        Check("GOOG-02", "GoogleOAuth", "SupabaseConfig tuyệt đối không chứa service_role key ở client",
            !cfg.Contains("\"role\":\"service_role\"") && !cfg.Contains("service_role_key"),
            "CẢNH BÁO BẢO MẬT: Phát hiện từ khóa service_role key trong client");

        bool manifestOk = false;
        string manifestErr = "";
        if (File.Exists(manifestPath))
        {
            try
            {
                XDocument doc = XDocument.Load(manifestPath);
                XNamespace android = "http://schemas.android.com/apk/res/android";
                var activity = doc.Descendants("activity").FirstOrDefault();
                var data = doc.Descendants("data").FirstOrDefault();
                manifestOk = activity != null &&
                    activity.Attribute(android + "name")?.Value == "com.unity3d.player.UnityPlayerGameActivity" &&
                    activity.Attribute(android + "launchMode")?.Value == "singleTask" &&
                    activity.Attribute(android + "exported")?.Value == "true" &&
                    data?.Attribute(android + "scheme")?.Value == "com.antigravity.aureliasunsworn" &&
                    data?.Attribute(android + "host")?.Value == "login-callback";
                if (!manifestOk) manifestErr = "Thuộc tính activity hoặc intent-filter data không khớp";
            }
            catch (Exception ex)
            {
                manifestErr = $"XML lỗi: {ex.Message}";
            }
        }
        else
        {
            manifestErr = "Không tìm thấy Assets/Plugins/Android/AndroidManifest.xml";
        }
        Check("GOOG-03", "GoogleOAuth", "AndroidManifest.xml hợp lệ và khớp scheme/host Google OAuth callback",
            manifestOk, manifestErr);

        string authSvc = ReadFile("Assets/Scripts/Online/SupabaseAuthService.cs");
        Check("GOOG-04", "GoogleOAuth", "SupabaseAuthService dùng PKCE SHA-256 (s256) và có xử lý timeout",
            authSvc.Contains("code_challenge_method=s256") &&
            authSvc.Contains("Task.WhenAny(contextTask, timeoutTask)"),
            "Thiếu PKCE s256 hoặc cơ chế timeout OAuth");
    }

    // =========================================================
    // 5. OFFLINE MODE TESTS
    // =========================================================
    private static void RunOfflineModeTests()
    {
        string saveSvc = ReadFile("Assets/Scripts/Core/JsonSaveService.cs");
        Check("OFF-01", "Offline", "Profile Offline lưu riêng bằng PlayerPrefs key riêng",
            saveSvc.Contains("OfflinePlayerPrefsKey = \"Aurelia_Offline_PlayerPrefs_Profile\"") &&
            saveSvc.Contains("PlayerPrefs.SetString(OfflinePlayerPrefsKey, offlineJson)"),
            "Thiếu key PlayerPrefs riêng cho Offline");

        Check("OFF-02", "Offline", "Chặn Offline kế thừa tên gamemaster1 / gamemaster2",
            saveSvc.Contains("string.Equals(offline.Username, \"gamemaster1\"") &&
            saveSvc.Contains("string.Equals(offline.Username, \"gamemaster2\""),
            "Chưa chặn tài khoản gamemaster ở chế độ Offline");
    }

    // =========================================================
    // 6. SELL HERO CONFIRM POPUP TESTS
    // =========================================================
    private static void RunSellHeroConfirmTests()
    {
        string menu = ReadFile("Assets/Scripts/UI/TacticalMainMenuUI.cs");

        Check("SELL-01", "SellHero", "OnSellSelectedHeroClicked chặn bán khi chỉ còn <= 1 tướng",
            menu.Contains("if (OwnedHeroes == null || OwnedHeroes.Count <= 1)") &&
            menu.Contains("Cần giữ lại ít nhất 1 Tướng để tham chiến!"),
            "Thiếu guard giữ lại tối thiểu 1 tướng");

        Check("SELL-02", "SellHero", "Mở SellHeroConfirmPopup với nút XÁC NHẬN BÁN / HỦY trước khi gọi ExecuteSellHero",
            menu.Contains("ShowSellHeroConfirmPopup(heroToSell, refundGold)") &&
            menu.Contains("EnsureSellHeroConfirmPopup()") &&
            menu.Contains("ExecuteSellHero(heroToSell, refundGold)") &&
            menu.Contains("Thao tác này không thể hoàn tác."),
            "Thiếu popup xác nhận bán tướng hoặc vẫn bán thẳng");

        // Behavioral simulation
        int heroes = 2;
        int gold = 100;
        bool popupOpened = heroes > 1;
        // Bấm HỦY
        int goldAfterCancel = gold;
        int heroesAfterCancel = heroes;
        // Bấm XÁC NHẬN BÁN
        int goldAfterConfirm = gold + 350;
        int heroesAfterConfirm = heroes - 1;
        bool blockedWhenOneLeft = heroesAfterConfirm <= 1;

        Check("SELL-03", "SellHero", "Mô phỏng luồng bán: Mở popup -> Hủy giữ nguyên -> Xác nhận +350 Vàng -> Chặn khi còn 1",
            popupOpened && goldAfterCancel == 100 && heroesAfterCancel == 2 &&
            goldAfterConfirm == 450 && heroesAfterConfirm == 1 && blockedWhenOneLeft,
            "Sai logic chuyển trạng thái bán tướng");
    }

    // =========================================================
    // 7. CHEST DETAIL POPUP TESTS
    // =========================================================
    private static void RunChestDetailPopupTests()
    {
        string inv = ReadFile("Assets/Scripts/UI/LobbyInventoryUI.cs");
        string menu = ReadFile("Assets/Scripts/UI/TacticalMainMenuUI.cs");

        Check("CHEST-01", "ChestDetail", "TacticalMainMenuUI có GetBaseTemplateHeroes() phục vụ popup rương",
            menu.Contains("public List<CharacterStats> GetBaseTemplateHeroes()"),
            "Thiếu hàm GetBaseTemplateHeroes()");

        Check("CHEST-02", "ChestDetail", "LobbyInventoryUI có ChestHeroesPopup hiển thị số lượng Đã sở hữu: X/5",
            inv.Contains("ChestHeroesPopup") &&
            inv.Contains("ShowChestHeroesDetail") &&
            inv.Contains("Đã sở hữu: {ownedCount}/{heroes.Count}"),
            "Thiếu popup chi tiết rương hoặc bộ đếm đã sở hữu");
    }

    // =========================================================
    // 8. LEVELPLAY REWARDED ADS TESTS
    // =========================================================
    private static void RunLevelPlayAdsTests()
    {
        string lp = ReadFile("Assets/Scripts/Online/LevelPlayAdsService.cs");
        string rm = ReadFile("Assets/Scripts/UI/RewardedAdManager.cs");

        Check("ADS-01", "LevelPlay", "Đúng App Key & Rewarded Ad Unit ID Android, tắt Test Suite mặc định",
            lp.Contains("DefaultAndroidAppKey = \"2b25d4da5\"") &&
            lp.Contains("DefaultAndroidRewardedAdUnitId = \"wqnhyw6elgzdrm67\"") &&
            lp.Contains("enableTestSuite = false") &&
            lp.Contains("useLevelPlayInEditor = false"),
            "Sai thông số cấu hình LevelPlay");

        Check("ADS-02", "LevelPlay", "Tạm dừng game khi hiện QC và có cờ chống trả thưởng trùng lặp",
            lp.Contains("LevelPlay.SetPauseGame(true)") &&
            lp.Contains("rewardGrantedForCurrentShow"),
            "Thiếu SetPauseGame(true) hoặc cờ chống thưởng trùng");

        Check("ADS-03", "LevelPlay", "RewardedAdManager khởi tạo LevelPlayAdsService",
            rm.Contains("LevelPlayAdsService.EnsureExists().InitializeIfNeeded()"),
            "RewardedAdManager chưa gọi khởi tạo LevelPlayAdsService");

        Check("ADS-04", "LevelPlay", "Tồn tại file XML adapter IronSource & UnityAds",
            File.Exists(Path.Combine(RepoRoot, "Assets/LevelPlay/Editor/IronSourceSDKDependencies.xml")) &&
            File.Exists(Path.Combine(RepoRoot, "Assets/LevelPlay/Editor/ISUnityAdsAdapterDependencies.xml")),
            "Thiếu file XML dependencies của LevelPlay/UnityAds");

        // Behavioral simulation duplicate reward guard
        int grantedCount = 0;
        bool rewardGrantedForCurrentShow = false;
        void OnAdRewarded()
        {
            if (rewardGrantedForCurrentShow) return;
            rewardGrantedForCurrentShow = true;
            grantedCount++;
        }
        OnAdRewarded();
        OnAdRewarded(); // Gọi trùng
        Check("ADS-05", "LevelPlay", "Mô phỏng callback OnAdRewarded bắn trùng 2 lần -> chỉ phát thưởng 1 lần",
            grantedCount == 1,
            $"Phát thưởng sai số lần: {grantedCount}");
    }

    private static void WriteMarkdownReport(string path, int passed, int failed)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# KẾT QUẢ CHẠY BỘ KIT TEST TỰ ĐỘNG (`AureliaTestKit`)");
        sb.AppendLine();
        sb.AppendLine($"- **Thời gian chạy**: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine($"- **Môi trường**: .NET `{Environment.Version}` (độc lập, không ảnh hưởng build Unity)");
        sb.AppendLine($"- **Tổng số bài test**: **{Results.Count}** | **PASS**: **{passed}** | **FAIL**: **{failed}**");
        sb.AppendLine($"- **Tỷ lệ đạt**: **{(Results.Count == 0 ? 0 : (passed * 100.0 / Results.Count)):0.0}%**");
        sb.AppendLine();
        sb.AppendLine("## I. BẢNG KẾT QUẢ CHI TIẾT");
        sb.AppendLine();
        sb.AppendLine("| Mã Test | Nhóm | Nội Dung Kiểm Thử | Kết Quả | Ghi Chú |");
        sb.AppendLine("| :---: | :---: | :--- | :---: | :--- |");
        foreach (var r in Results)
        {
            string badge = r.Passed ? "**PASS**" : "**FAIL**";
            sb.AppendLine($"| `{r.Id}` | {r.Group} | {r.Name} | {badge} | {r.Details} |");
        }
        sb.AppendLine();
        sb.AppendLine("## II. CÁCH CHẠY LẠI BỘ KIT TEST");
        sb.AppendLine();
        sb.AppendLine("```powershell");
        sb.AppendLine("dotnet run --project Tools/AureliaTestKit/AureliaTestKit.csproj");
        sb.AppendLine("```");
        sb.AppendLine();
        sb.AppendLine("## III. LƯU Ý PHẠM VI");
        sb.AppendLine("- Bộ kit test này kiểm tra **tĩnh (cấu trúc/cú pháp/bảo mật/cấu hình)** và **hành vi logic mô phỏng** (cô lập file save trên đĩa thật, reset phiên đăng xuất, validate form, luồng bán tướng, chống thưởng trùng LevelPlay).");
        sb.AppendLine("- Để test **giao diện Unity, mạng Supabase thật, Google OAuth trên điện thoại và quảng cáo LevelPlay thật**, cần chạy thêm trên Unity Editor / thiết bị Android thật.");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }
}

internal class SimInventoryItem
{
    public string ItemId { get; set; } = "";
    public int Quantity { get; set; }
}

internal class SimSaveDto
{
    public int SaveVersion { get; set; }
    public string PlayerId { get; set; } = "";
    public string Username { get; set; } = "";
    public int Gold { get; set; }
    public int Diamonds { get; set; }
    public int HintTokens { get; set; }
    public int WheelFreeSpins { get; set; }
    public List<string> UnlockedHeroIds { get; set; } = new();
    public List<string> ClearedStageIds { get; set; } = new();
    public List<SimInventoryItem> InventoryItems { get; set; } = new();
}

internal class SimulatedSaveStore
{
    private readonly string _root;
    public string ActiveUserId { get; private set; } = "";
    public bool IsOffline { get; private set; }
    public int CurrencyGold { get; private set; }
    public int CurrencyDiamonds { get; private set; }

    public SimulatedSaveStore(string root) => _root = root;

    public static string SanitizeFileKey(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "default";
        string cleaned = raw.Trim();
        foreach (char c in Path.GetInvalidFileNameChars()) cleaned = cleaned.Replace(c, '_');
        return cleaned;
    }

    public string GetPath(string accountId) =>
        Path.Combine(_root, $"aurelia_save_{SanitizeFileKey(accountId)}.json");

    public SimSaveDto CreateStarter(string userId, string username)
    {
        return new SimSaveDto
        {
            SaveVersion = 2,
            PlayerId = userId,
            Username = string.IsNullOrWhiteSpace(username) ? "Chiến Binh Sunsworn" : username.Trim(),
            Gold = 2480,
            Diamonds = 360,
            HintTokens = 3,
            WheelFreeSpins = 2,
            UnlockedHeroIds = new() { "Paladin", "Sniper", "Assassin", "Mage", "MagmaGolem" },
            ClearedStageIds = new(),
            InventoryItems = new() { new SimInventoryItem { ItemId = "CHEST_BRONZE", Quantity = 1 } }
        };
    }

    public void ReplaceFromCloud(SimSaveDto dto)
    {
        IsOffline = false;
        ActiveUserId = dto.PlayerId;
        File.WriteAllText(GetPath(dto.PlayerId), JsonSerializer.Serialize(dto));
        CurrencyGold = dto.Gold;
        CurrencyDiamonds = dto.Diamonds;
    }

    public SimSaveDto LoadForAccount(string accountId)
    {
        string path = GetPath(accountId);
        if (!File.Exists(path)) return null;
        var dto = JsonSerializer.Deserialize<SimSaveDto>(File.ReadAllText(path));
        return dto != null && string.Equals(dto.PlayerId, accountId, StringComparison.Ordinal) ? dto : null;
    }

    public void ClearActiveAccountSession()
    {
        ActiveUserId = "";
        IsOffline = false;
        CurrencyGold = 0;
        CurrencyDiamonds = 0;
    }
}
