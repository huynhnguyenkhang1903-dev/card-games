# TÍCH HỢP TOÀN BỘ 5 MÀN HÌNH GIAO DIỆN FIGMA VÀO GAME UNITY
> **Figma Design Reference**: [Figma Link](https://www.figma.com/design/t63VgliThY0PP4uDbPO7jb/Untitled?node-id=0-1&t=I93gPlGxTWec24xp-1)  
> **Định dạng**: Mobile Vertical Portrait (Chuẩn 1080 x 1920, Canvas Scaler Match = 0.5)  
> **Chủ đề**: Dark Celestial / Arcana Fantasy (Dark Obsidian `#0A0E17`, Vàng kim hoàng gia `#F5A623`, Cyan Neon `#00F0FF`, Tím Huyền bí `#8B5CF6`).

---

## 1. Tổng quan 5 màn hình đã tích hợp

### Màn hình 01 · Sảnh triệu hồi (`Assets/Scenes/MainMenuScene.unity` - Tab Sảnh)
1. **Top Header & Thông tin Người chơi**:
   - Avatar người chơi `Kaizen`, Cấp 24 · Huyền Thoại IV.
   - Tài nguyên hiển thị trực tiếp: `🪙 2.480 Vàng` và `💎 360 Kim Cương`.
   - Đồng hồ thời gian hệ thống `9:41`.
2. **Banner Triệu Hồi Linh Thú Đặc Biệt (Gacha Banner)**:
   - Minh họa rồng thần Thiên Long uy lực (`Banner_ThienLong.png`).
   - Nhãn danh mục: `MÙA 04 / LONG TỘC`.
   - Tiêu đề: `CHIẾN GIỚI - Thức tỉnh Thiên Long`.
   - Nút hành động: `TỰ HIỆN · 10 NHỊP >` (Tương tác triệu hồi linh thú và trừ kim cương trực tiếp).
3. **Khu vực Đấu Xếp Hạng (Ranked Match)**:
   - Huy hiệu bậc: `BẠCH KIM III`.
   - Nút phát sáng nổi bật: `⚔ TÌM TRẬN`.
   - Khi bấm, hệ thống kích hoạt hiệu ứng tìm trận: *"Đang tìm đối thủ... (00:02) -> Đã tìm thấy Varu!"* và tự động chuyển tiếp sang Màn hình 04 (Chuẩn bị đội hình).
4. **Hành Trình Hôm Nay (Daily Missions)**:
   - `Quà đăng nhập` (Ngày 3 - 100 Vàng): Bấm nút `Nhận quà` sẽ cộng ngay +100 Vàng vào ví.
   - `Bậc thầy triệu hồi` (Thắng 7/10 trận trong ngày): Nút `7/10` xem chi tiết tiến độ.
5. **Thanh Điều Hướng 5 Tab Dưới Cùng (Bottom Navigation Bar)**:
   - `🏠 Sảnh` (Đang chọn) | `🃏 Bộ bài` | `⚔ Chiến đấu` | `🛒 Cửa hàng` | `🛡 Đội`

---

### Màn hình 02 · Bộ bài (`Assets/Scenes/MainMenuScene.unity` - Tab Bộ bài)
1. **Tiêu đề & Bộ bài Kích hoạt**:
   - `BỘ SƯU TẬP CỦA BẠN - Bộ bài`.
   - Thẻ hiển thị bộ bài chính: **`Thiên Long thức tỉnh`** (Kích hoạt 3 Long tộc · 2 Pháp sư, 20/20 lá bài).
   - Nút `Chỉnh sửa` bộ bài.
2. **Bộ Sưu Tập Linh Thú (Collection)**:
   - Tiến độ: `41 / 120 linh thú`.
   - Bộ lọc danh mục tương tác: `[Tất cả]` `[Long tộc]` `[Pháp sư]` `[Hộ vệ]`.
3. **Lưới Thẻ Bài 2x2 Đầy Đủ Chỉ Số**:
   - **Thiên Long** (Arcana Long Tộc): `CÔNG 180` | `HP 1.080` (Viền Cyan).
   - **Kiếm sĩ tinh tú** (Chiến binh Ánh Sáng): `CÔNG 160` | `HP 720` (Viền Vàng Kim).
   - **Nguyệt pháp sư** (Bí thuật Hư Không): `CÔNG 140` | `HP 640` (Viền Tím Arcana).
   - **Hộ vệ cổ thụ** (Bảo hộ Tự Nhiên): `CÔNG 80` | `HP 1.450` (Viền Xanh Lá).

---

### Màn hình 03 · Cửa hàng (`Assets/Scenes/MainMenuScene.unity` - Tab Cửa hàng)
1. **Danh mục Mua Sắm**:
   - Tabs: `[Nổi bật]` `[Gói thẻ]` `[Trang bị]` `[Đặc quyền]`.
2. **Gói Triệu Hồi Đặc Biệt**:
   - Gói bài: **`Di sản Thiên Long`** (5 thẻ mỗi gói · Cam kết ít nhất 1 SR).
   - Nút mua: `💎 120 / Mở gói` (Trừ kim cương và hiển thị kết quả mở thẻ).
3. **Trang Bị Chiến Thuật (Tactical Gear)**:
   - `Kiếm vô cực` (+20 Công · +15% chí mạng): Mua với `🪙 450 Vàng`.
   - `Giáp cổ ngữ` (+200 HP · +10 Giáp): Mua với `🪙 350 Vàng`.
4. **Gói Tiếp Tế Hàng Ngày (Daily Free Supply)**:
   - Gói miễn phí làm mới sau 04:12 -> Nút `Miễn phí` nhận ngay 50 Vàng và thẻ bài ngẫu nhiên.

---

### Màn hình 04 · Chuẩn bị đội hình (`Assets/Scenes/PrepScene.unity`)
1. **Thanh Trạng Thái Trận Đấu Đỉnh Đầu**:
   - Bên ta: Avatar `Kaizen` (💚 92 HP) | `VÒNG 3-2 (CHUẨN BỊ)` | Đồng hồ đếm ngược `00:18` | Đối thủ: Avatar `Varu` (💚 76 HP).
2. **Tộc Hệ & Số Lượng Quân**:
   - `🐉 Long tộc: 3` | `✨ Pháp sư: 2` | Quân số: `4 / 4`.
   - Nhãn hướng dẫn: *"⚙ Sắp xếp đội hình - Kéo thả thẻ để đổi vị trí trên sàn đấu"*.
3. **Sàn Đấu Bàn Cờ Chiến Thuật (2x3 Battlefield Grid)**:
   - Nửa trên: Đội hình đối thủ Varu.
   - Nửa dưới: Đội hình quân ta gồm 4 vị trí xuất trận (`Thiên Long`, `Kiếm sĩ`, `Nguyệt sư`, `Cổ thụ`).
   - Có thể bấm vào bất kỳ 2 ô quân ta để hoán đổi vị trí chiến thuật trực tiếp!
4. **Hàng Chờ (Bench)**:
   - `Hàng chờ: 3/5` với 5 ô dự bị và nút mở rộng `+`.
5. **Khu Vực Chiêu Mộ Tướng (Recruit Shop)**:
   - Cấp độ & Kinh nghiệm: `Cấp 6 · 12/32 XP`.
   - Nút `Mua XP (4)` (Trừ 4 vàng, tăng 4 XP và thăng cấp người chơi).
   - Nút `Làm mới (2)` (Trừ 2 vàng, đổi lại 4 quân tướng trong shop).
   - 4 Thẻ tướng mua trực tiếp:
     - `Thiên Long` (3 Vàng)
     - `Kiếm sĩ` (2 Vàng)
     - `Nguyệt sư` (3 Vàng)
     - `Cổ thụ` (1 Vàng)
6. **Thanh Hành Động Đáy**:
   - Vàng hiện có: `🪙 18` (Kèm nhãn lợi tức `Dự đoán +5 vàng`).
   - Nút vàng phát sáng: **`SẴN SÀNG`** -> Chuyển ngay sang Màn hình 05 (Giao chiến) hoặc tự động chuyển khi hết 18 giây đếm ngược.

---

### Màn hình 05 · Giao chiến (`Assets/Scenes/CombatScene.unity`)
1. **Thanh Trạng Thái Giao Chiến**:
   - Kaizen (💚 92 HP) vs Varu (💚 76 HP) | `VÒNG 3-2 (GIAO CHIẾN)` | Timer `00:12`.
   - Nhãn: `✨ Tự động chiến đấu`.
2. **Sàn Đấu Thời Gian Thực & Hiệu Ứng Combat**:
   - Các linh thú tự động tung đòn đánh nhịp nhàng.
   - Tia sét giật kết nối giữa Thiên Long và mục tiêu địch (`LightningLine`).
   - Sát thương nhảy số bay lơ lửng: `-248`, `-120`, `CRIT! 348`.
   - Thanh máu đồng minh & kẻ địch tự động co giãn theo sát thương thực nhận.
3. **Biển Báo Tung Chiêu Cuối (Ultimate Banner)**:
   - `⚡ Thiên Long tung Lôi kích` - *"Gây 348 sát thương lên hàng sau!"*
   - Thông báo tiến công: `TỰ ĐỘNG TIẾN CÔNG (+1)`.
4. **Khay Ấn Chú Chiến Thuật (Tactical Spells - 3/3 Khả Dụng)**:
   - `Lôi kích`: Giật sét cực mạnh gây 348 sát thương lên mục tiêu địch.
   - `Kết giới`: Dựng khiên bảo vệ toàn đội +200 Giáp ảo.
   - `Hồi phục`: Hồi phục ngay +250 HP cho linh thú thấp máu nhất.
5. **Màn Hình Kết Quả Chiến Thắng (Victory Popup)**:
   - `🏆 CHIẾN THẮNG!` - *"Bạn đã đánh bại Varu tại Vòng 3-2! Nhận thưởng: +5 Vàng"*.
   - Nút `VÒNG KẾ TIẾP` (Tự động quay lại PrepScene) & Nút `VỀ SẢNH` (Quay lại MainMenuScene).

---

## 2. Danh mục File mã nguồn & Tài nguyên đã tạo

| Đường dẫn file | Vai trò chức năng |
|---|---|
| `Assets/Scripts/UI/FigmaMobileLobbyUI.cs` | Logic điều khiển Sảnh, chuyển tab 5 trang, Đấu hạng, Mua sắm, Điểm danh |
| `Assets/Scripts/UI/FigmaMobilePrepUI.cs` | Logic màn hình Chuẩn bị, Bàn cờ, Đổi vị trí quân, Shop tướng, Mua XP |
| `Assets/Scripts/UI/FigmaMobileCombatUI.cs` | Logic giao chiến tự động, Hoạt ảnh sét giật, Sát thương bay, 3 Ấn chú phép |
| `Assets/Editor/FigmaMobileUIAutoSetup.cs` | Công cụ tự động dựng toàn bộ UI và RectTransform cho cả 3 Scene |
| `Assets/Sprites/UI_Figma/` | Thư mục chứa đầy đủ Sprite của Figma (Banner, Card Thiên Long, Kiếm Sĩ, Ấn chú...) |
| `Assets/Scenes/MainMenuScene.unity` | Scene Sảnh chính (Màn hình 01, 02, 03) |
| `Assets/Scenes/PrepScene.unity` | Scene Chuẩn bị đội hình (Màn hình 04) |
| `Assets/Scenes/CombatScene.unity` | Scene Giao chiến (Màn hình 05) |

---

## 3. Hướng dẫn trải nghiệm trong Unity

1. Mở Unity Editor (Project: `game unity`).
2. Mở Scene: **`Assets/Scenes/MainMenuScene.unity`** (hoặc `BootScene.unity`).
3. Nhấn nút **Play (▶)** trên thanh công cụ Unity:
   - Trải nghiệm chuyển tab giữa **Sảnh**, **Bộ bài**, **Cửa hàng** ở thanh dưới cùng.
   - Bấm **"⚔ TÌM TRẬN"** hoặc tab **Chiến đấu**: Game sẽ tự động ghép trận và chuyển bạn sang màn hình **Chuẩn bị đội hình (Screen 04)**.
   - Tại màn hình Chuẩn bị, click các ô tướng để đảo vị trí, mua XP, roll tướng, rồi bấm **"SẴN SÀNG"**.
   - Game chuyển tiếp vào màn hình **Giao chiến (Screen 05)** với trận đấu tự động, tia sét đánh và có thể chạm dùng 3 Ấn chú chiến thuật (`Lôi kích`, `Kết giới`, `Hồi phục`)!
4. Nếu muốn tái tạo hoặc tùy biến lại bất kỳ màn hình nào bất kỳ lúc nào, chỉ cần chọn trên menu Unity:
   ```
   Tools > Antigravity > 📱 CÀI ĐẶT TOÀN BỘ GIAO DIỆN FIGMA (5 MÀN HÌNH)
   ```
