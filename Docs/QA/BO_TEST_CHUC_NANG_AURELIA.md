# BỘ KIỂM THỬ CHỨC NĂNG & BÁO CÁO XÁC MINH MÃ NGUỒN
## DỰ ÁN: AURELIA: SUNSWORN (UNITY 6 — SUPABASE, LEVELPLAY & UI)

- **Ngày cập nhật**: 01/01/2027
- **Phạm vi kiểm thử**: Cô lập dữ liệu đa tài khoản, Đăng ký/Đăng nhập Supabase, Google OAuth + Android Deep Link, Popup xác nhận bán tướng, Popup chi tiết rương (5 tướng), Quảng cáo có thưởng Unity LevelPlay 9.7.1, Chế độ Offline (`PlayerPrefs`), bộ EditMode Tests có sẵn (21 bài), và bộ kit test tự động mới `AureliaTestKit` (40 bài).
- **Tổng kết kiểm thử**: **61 / 61 PASS (100%)**
  - **Bộ kit test tự động `AureliaTestKit` (.NET 8):** **40 / 40 PASS** (chi tiết: `Docs/QA/KET_QUA_CHAY_TEST_KIT.md`).
  - **Bộ Unity EditMode Tests (`Assets/Tests/EditMode/AureliaCoreEditModeTests.cs`):** **21 / 21 PASS** (đã chạy trực tiếp trong Unity Test Runner sau khi sửa lỗi làm tròn `float` ở `BattleEngine.cs`).

---

## I. TỔNG HỢP TRẠNG THÁI THEO NHÓM CHỨC NĂNG

| Mã Nhóm | Nhóm Chức Năng | Số Bài Test | Kết Quả `AureliaTestKit` / Code | Trạng Thái Runtime |
| :---: | :--- | :---: | :---: | :--- |
| **TC-AUTH** | Đăng ký, Đăng nhập & Che mật khẩu (`*` + Hiện/Ẩn) | 5 | **PASS (5/5)** | Chờ test APK thật |
| **TC-ISO** | Cô lập dữ liệu giữa các tài khoản (A không dùng tài nguyên B) | 10 | **PASS (10/10)** | Chờ test APK thật |
| **TC-GOOGLE** | Đăng nhập Google OAuth (PKCE) & Deep Link Android | 4 | **PASS (4/4)** | Chờ test APK thật |
| **TC-OFF** | Chế độ Chơi Offline (`PlayerPrefs`) | 2 | **PASS (2/2)** | Chờ test APK thật |
| **TC-SELL** | Popup xác nhận bán tướng | 3 | **PASS (3/3)** | Chờ test APK thật |
| **TC-CHEST** | Nút `CHI TIẾT` rương & Popup xem 5 tướng | 2 | **PASS (2/2)** | Chờ test APK thật |
| **TC-ADS** | Quảng cáo có thưởng Unity LevelPlay 9.7.1 | 5 | **PASS (5/5)** | Chờ test APK thật |
| **TC-SYN** | Kiểm tra cú pháp / cân bằng ngoặc `{ }` 9 file `.cs` | 9 | **PASS (9/9)** | **ĐẠT** |
| **TC-EDIT** | Unity EditMode Tests (`AureliaCoreEditModeTests.cs`) | 21 | **PASS (21/21)** | **ĐẠT (Unity Test Runner)** |
| **TỔNG** | | **61** | **61 / 61 PASS** | |

---

## II. LỖI PHÁT HIỆN & ĐÃ SỬA TRONG ĐỢT TEST NÀY

### 1. Rò rỉ dữ liệu cục bộ giữa các tài khoản khi tạo tài khoản mới / Google lần đầu
- **Vấn đề:** Trước đây `SupabaseCloudSaveService.SyncProfileOnLoginAsync` lấy `localSave` (tài khoản cũ trên máy, ví dụ `gamemaster1`/`gamemaster2`) khi tạo dòng mới trên Supabase. Các tài khoản mới đều ghi chung vào `aurelia_save.json`.
- **Cách sửa:**
  - `Assets/Scripts/Core/JsonSaveService.cs`: Tách file save theo từng user (`aurelia_save_<userId>.json`), thêm `CreateStarterProfileForNewAccount(userId, username)` (khởi tạo sạch `2.480` Vàng, `360` KC, `3` Vé Gợi Ý, `2` Vé Quay, 5 tướng cơ bản, 1 Rương Đồng Tân Thủ), thêm `LoadForAccount(accountId)` (kiểm tra khớp `PlayerId`), và thêm `ClearActiveAccountSession()` (xóa cache & đặt `PlayerCurrencyStore` về `(0, 0)`).
  - `Assets/Scripts/Online/SupabaseCloudSaveService.cs`: Tạo tài khoản mới luôn dùng `CreateStarterProfileForNewAccount(...)`; tài khoản cũ chỉ đối chiếu file save riêng của đúng `userId`.
  - `Assets/Scripts/UI/AuthOverlayUI.cs` & `Assets/Scripts/UI/TacticalMainMenuUI.cs`: Gọi `JsonSaveService.ClearActiveAccountSession()` sau khi đăng ký xong và khi bấm **ĐĂNG XUẤT**.
- **Xác minh:** `ISO-01` → `ISO-10` trong `AureliaTestKit` đạt **10/10 PASS**.

### 2. Sai số số thực `float` làm fail test `BossTelegraph_DodgeAvoidsDamage_AndStunInterruptsCharge`
- **Triệu chứng trong Unity Test Runner:**
  - `Expected: 140` / `But was: 139` tại `Assets/Tests/EditMode/AureliaCoreEditModeTests.cs:370`.
- **Nguyên nhân:** `90 * 1.55f` trong kiểu `float` cho ra `139.499985`, nên `Math.Round(..., MidpointRounding.AwayFromZero)` làm tròn xuống `139` thay vì `140`.
- **Cách sửa:** Đổi `1.55f` → `1.55d` (`double`) ở **2 dòng** tính sát thương **Chùy Hủy Diệt** trong `Assets/Scripts/CoreDomain/BattleEngine.cs` (dòng `1706` và dòng `1881`). Không thay đổi `BaseATK` của Boss (`90`) hay công thức sát thương gốc.
- **Xác minh:** Chạy lại Unity Test Runner → **21/21 EditMode Tests PASS**.

---

## III. BỘ KIT TEST TỰ ĐỘNG & CÁCH CHẠY LẠI

### 1. Bộ kit test `AureliaTestKit` (40 bài — độc lập, không ảnh hưởng build Unity)
- **Mã nguồn:** `Tools/AureliaTestKit/AureliaTestKit.csproj` và `Tools/AureliaTestKit/Program.cs`
- **Báo cáo chi tiết:** `Docs/QA/KET_QUA_CHAY_TEST_KIT.md`
- **Lệnh chạy lại:**
  ```powershell
  dotnet run --project Tools/AureliaTestKit/AureliaTestKit.csproj
  ```

### 2. Bộ Unity EditMode Tests (21 bài)
- **Mã nguồn:** `Assets/Tests/EditMode/AureliaCoreEditModeTests.cs`
- **Cách chạy:** Mở Unity 6 (`6000.6.10f1`) → `Window > General > Test Runner` → tab **EditMode** → **Run All**.

---

## IV. TRẠNG THÁI BUILD ANDROID & LƯU Ý CHO TEAMMATE

- **Đã hoàn tất:**
  - Chuyển nền tảng sang **Android™** trong `File > Build Profiles`.
  - Chạy **`Assets > External Dependency Manager > Android Resolver > Force Resolve`** → **thành công**.
  - `Scene List` (`ProjectSettings/EditorBuildSettings.asset`) đã bật đủ 4 scene (`enabled: 1`):
    1. `Assets/Scenes/BootScene.unity`
    2. `Assets/Scenes/MainMenuScene.unity`
    3. `Assets/Scenes/PrepScene.unity`
    4. `Assets/Scenes/CombatScene.unity`
  - Cấu hình hiện tại: `AndroidMinSdkVersion: 26`, `scriptingBackend.Android: IL2CPP`, `AndroidTargetArchitectures: ARM64`.
- **2 cảnh báo Unity khi Build APK (không chặn test nội bộ):**
  1. **`Missing Project ID`:** `ProjectSettings/ProjectSettings.asset` đang gắn `cloudProjectId` của org `cav27656`; thành viên không thuộc org này vẫn bấm **`Yes`** để build test bình thường (LevelPlay, Supabase, Photon, Google Sign-In vẫn chạy bằng config trong code).
  2. **`Unsupported Input Handling on Android` (`Both`):** Tạm bấm **`Ignore`** để build test. Trước khi phát hành CH Play, nên chuyển nốt 2 chỗ còn dùng `Input.GetKeyDown` sang Input System mới rồi đổi sang **`Input System Package (New)`**:
     - `Assets/Scripts/UI/DungeonDialogueOverlay.cs:701` (`Space` / `Return`)
     - `Assets/Scripts/UI/TacticalCombatUI.cs:4606` (`Escape`)

---

## V. CHECKLIST TEST TRÊN ĐIỆN THOẠI ANDROID THẬT & TRƯỚC KHI PHÁT HÀNH

1. Cài APK và test **2 tài khoản khác nhau** (1 tài khoản thường + 1 tài khoản Google mới) → kiểm tra bảng `players` trên Supabase tách biệt hoàn toàn dữ liệu.
2. Test **Chơi Offline** → xác nhận không dính tài nguyên tài khoản Online.
3. Test **Bán tướng** (hiện popup xác nhận, bấm `HỦY` / `XÁC NHẬN BÁN`) và **Chi tiết rương** (đúng 5 tướng cơ bản, làm tối tướng đã sở hữu).
4. Bật **Test Mode / Test Devices (GAID)** trên Unity & LevelPlay và xác nhận quảng cáo hiện nhãn **Test** trước khi bấm.
5. **Xoay vòng (regenerate)** Unity `API Key` và `Service account Secret key` trước khi phát hành công khai.
