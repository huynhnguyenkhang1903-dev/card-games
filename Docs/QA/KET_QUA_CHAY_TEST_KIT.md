# KẾT QUẢ CHẠY BỘ KIT TEST TỰ ĐỘNG (`AureliaTestKit`)

- **Thời gian chạy**: 01/01/2027 10:45:48
- **Môi trường**: .NET `8.0.31` (độc lập, không ảnh hưởng build Unity)
- **Tổng số bài test**: **40** | **PASS**: **40** | **FAIL**: **0**
- **Tỷ lệ đạt**: **100.0%**

## I. BẢNG KẾT QUẢ CHI TIẾT

| Mã Test | Nhóm | Nội Dung Kiểm Thử | Kết Quả | Ghi Chú |
| :---: | :---: | :--- | :---: | :--- |
| `SYN-01` | Syntax | Tồn tại & cân bằng ngoặc { }: JsonSaveService.cs | **PASS** | OK |
| `SYN-02` | Syntax | Tồn tại & cân bằng ngoặc { }: SupabaseAuthService.cs | **PASS** | OK |
| `SYN-03` | Syntax | Tồn tại & cân bằng ngoặc { }: SupabaseCloudSaveService.cs | **PASS** | OK |
| `SYN-04` | Syntax | Tồn tại & cân bằng ngoặc { }: SupabaseConfig.cs | **PASS** | OK |
| `SYN-05` | Syntax | Tồn tại & cân bằng ngoặc { }: LevelPlayAdsService.cs | **PASS** | OK |
| `SYN-06` | Syntax | Tồn tại & cân bằng ngoặc { }: AuthOverlayUI.cs | **PASS** | OK |
| `SYN-07` | Syntax | Tồn tại & cân bằng ngoặc { }: RewardedAdManager.cs | **PASS** | OK |
| `SYN-08` | Syntax | Tồn tại & cân bằng ngoặc { }: LobbyInventoryUI.cs | **PASS** | OK |
| `SYN-09` | Syntax | Tồn tại & cân bằng ngoặc { }: TacticalMainMenuUI.cs | **PASS** | OK |
| `AUTH-01` | Auth | Che mật khẩu bằng ký tự '*' và có nút Hiện/Ẩn | **PASS** | OK |
| `AUTH-02` | Auth | Có form đăng ký riêng & kiểm tra xác nhận mật khẩu khớp | **PASS** | OK |
| `AUTH-03` | Auth | Sau đăng ký: đồng bộ profile -> đăng xuất tạm -> ClearActiveAccountSession -> về màn hình Đăng nhập | **PASS** | OK |
| `AUTH-04` | Auth | Hàm BuildInternalEmail chuẩn hóa trim + lowercase @aurelia.game | **PASS** | OK |
| `AUTH-05` | Auth | Logic validate từ chối tên <3, >20 hoặc mật khẩu <6 ký tự | **PASS** | OK |
| `ISO-01` | Isolation | Supabase tạo user mới dùng CreateStarterProfileForNewAccount (không dùng localSave) | **PASS** | OK |
| `ISO-02` | Isolation | Supabase đồng bộ user cũ chỉ đọc file riêng LoadForAccount(userId) | **PASS** | OK |
| `ISO-03` | Isolation | Google Sign-In lần đầu không copy username của tài khoản cũ | **PASS** | OK |
| `ISO-04` | Isolation | JsonSaveService lưu file riêng theo userId (aurelia_save_{id}.json) | **PASS** | OK |
| `ISO-05` | Isolation | TacticalMainMenuUI.OnQuitGameClicked gọi ClearActiveAccountSession() | **PASS** | OK |
| `ISO-06` | Isolation | ClearActiveAccountSession reset tiền tệ RAM về (0,0) & xóa active user | **PASS** | OK |
| `ISO-07` | Isolation | Tài khoản B mới nhận đúng tài nguyên tân thủ sạch (không dính 10.000 của A) | **PASS** | OK |
| `ISO-08` | Isolation | File save A và B tồn tại riêng biệt trên đĩa, A không bị B ghi đè | **PASS** | OK |
| `ISO-09` | Isolation | LoadForAccount từ chối file nếu PlayerId bên trong không khớp accountId | **PASS** | OK |
| `ISO-10` | Isolation | SanitizeFileKey loại bỏ ký tự không hợp lệ trong tên file | **PASS** | OK |
| `GOOG-01` | GoogleOAuth | SupabaseConfig cấu hình ProjectUrl & Redirect URL cho PC và Android | **PASS** | OK |
| `GOOG-02` | GoogleOAuth | SupabaseConfig tuyệt đối không chứa service_role key ở client | **PASS** | OK |
| `GOOG-03` | GoogleOAuth | AndroidManifest.xml hợp lệ và khớp scheme/host Google OAuth callback | **PASS** | OK |
| `GOOG-04` | GoogleOAuth | SupabaseAuthService dùng PKCE SHA-256 (s256) và có xử lý timeout | **PASS** | OK |
| `OFF-01` | Offline | Profile Offline lưu riêng bằng PlayerPrefs key riêng | **PASS** | OK |
| `OFF-02` | Offline | Chặn Offline kế thừa tên gamemaster1 / gamemaster2 | **PASS** | OK |
| `SELL-01` | SellHero | OnSellSelectedHeroClicked chặn bán khi chỉ còn <= 1 tướng | **PASS** | OK |
| `SELL-02` | SellHero | Mở SellHeroConfirmPopup với nút XÁC NHẬN BÁN / HỦY trước khi gọi ExecuteSellHero | **PASS** | OK |
| `SELL-03` | SellHero | Mô phỏng luồng bán: Mở popup -> Hủy giữ nguyên -> Xác nhận +350 Vàng -> Chặn khi còn 1 | **PASS** | OK |
| `CHEST-01` | ChestDetail | TacticalMainMenuUI có GetBaseTemplateHeroes() phục vụ popup rương | **PASS** | OK |
| `CHEST-02` | ChestDetail | LobbyInventoryUI có ChestHeroesPopup hiển thị số lượng Đã sở hữu: X/5 | **PASS** | OK |
| `ADS-01` | LevelPlay | Đúng App Key & Rewarded Ad Unit ID Android, tắt Test Suite mặc định | **PASS** | OK |
| `ADS-02` | LevelPlay | Tạm dừng game khi hiện QC và có cờ chống trả thưởng trùng lặp | **PASS** | OK |
| `ADS-03` | LevelPlay | RewardedAdManager khởi tạo LevelPlayAdsService | **PASS** | OK |
| `ADS-04` | LevelPlay | Tồn tại file XML adapter IronSource & UnityAds | **PASS** | OK |
| `ADS-05` | LevelPlay | Mô phỏng callback OnAdRewarded bắn trùng 2 lần -> chỉ phát thưởng 1 lần | **PASS** | OK |

## II. CÁCH CHẠY LẠI BỘ KIT TEST

```powershell
dotnet run --project Tools/AureliaTestKit/AureliaTestKit.csproj
```

## III. LƯU Ý PHẠM VI
- Bộ kit test này kiểm tra **tĩnh (cấu trúc/cú pháp/bảo mật/cấu hình)** và **hành vi logic mô phỏng** (cô lập file save trên đĩa thật, reset phiên đăng xuất, validate form, luồng bán tướng, chống thưởng trùng LevelPlay).
- Để test **giao diện Unity, mạng Supabase thật, Google OAuth trên điện thoại và quảng cáo LevelPlay thật**, cần chạy thêm trên Unity Editor / thiết bị Android thật.
