---
description: Project architecture, conventions, and active WIP context for Aurelia: Sunsworn (Unity card game)
---

# GEMINI.md — Context Dự Án `Aurelia: Sunsworn` (`card-games`)

> File context này được Antigravity và `agy` CLI tự động nạp ở đầu mỗi phiên làm việc trong repo này. Giữ file ngắn gọn dưới **24 KB** và cập nhật lại mục **Trạng thái WIP hiện tại** sau khi commit xong.

## 1. Tổng Quan Dự Án & Môi Trường

- **Tên game:** Aurelia: Sunsworn (game thẻ bài chiến thuật theo lượt lưới `2x3` phong cách Dark Fantasy, ngôn ngữ UI tiếng Việt).
- **Engine:** Unity `6000.6.10f1` (Unity 6) — URP 2D (`17.6.0`), uGUI (`2.6.0`), Input System (`1.20.0`), Test Framework (`1.8.0`).
- **Multiplayer:** Photon PUN 2 Cloud (`Assets/Photon`, `Assets/Scripts/Online/PhotonPvpClient.cs`) — mô hình MasterClient authoritative chạy trên `BattleEngine` thuần C# (đã gỡ bỏ SignalR cũ).
- **Nhánh Git hiện tại:** `feat/character-animations-teamsetup` (HEAD: `6f1b56d` — *Cân bằng nhân vật, tối ưu một số thao tác*).
- **Thứ tự Build 4 Scene chính (`ProjectSettings/EditorBuildSettings.asset`):**
  1. `Assets/Scenes/BootScene.unity` (`BootSceneUI`)
  2. `Assets/Scenes/MainMenuScene.unity` (`TacticalMainMenuUI`, `StoryAndOnlineHubUI`, `LobbyInventoryUI`, `LuckyWheelManager`, `RewardedAdManager`)
  3. `Assets/Scenes/PrepScene.unity` (`TacticalPrepUI`, `PrepDraggableHero`)
  4. `Assets/Scenes/CombatScene.unity` (`TacticalCombatUI`, `CombatCellDragHandler`, `CombatVfxController`, `ArenaAtmosphereController`, `CoinFlipOverlay`, `PvpFormationPrepOverlay`, `DungeonDialogueOverlay`)

## 2. Kiến Trúc Mã Nguồn & Ranh Giới Assembly

### 2.1. Core Domain thuần C# (`Aurelia.Core`)
- **Assembly:** `Assets/Scripts/CoreDomain/Aurelia.Core.asmdef` (`rootNamespace: Aurelia.Core`, **`noEngineReferences: true`**).
- **QUAN TRỌNG:** Không bao giờ dùng `UnityEngine` bên trong `Assets/Scripts/CoreDomain/`. Toàn bộ logic luật chơi, tính sát thương, trạng thái, AI, PvP sync đều nằm ở đây để chạy deterministic và test nhanh bằng EditMode Tests.
- **Các file chính:**
  - `BattleEngine.cs`: Engine trận đấu authoritative (nhận `CombatCommandDto`, trả `CombatCommandResultDto` gồm `BattleSnapshotDto` + `CombatEventDto`).
  - `CardDefinitions.cs` (`GameCatalog`): Đăng ký toàn bộ **6 Tướng**, **7 Quái/Boss**, và **22 lá bài**:
    - **6 Tướng:** `Paladin` (Hiệp Sĩ Ánh Sáng), `Sniper` (Xạ Thủ Tinh Anh), `Assassin` (Sát Thủ Bóng Đêm), `Mage` (Phù Thủy Tinh Tú), `MagmaGolem` (Người Đá Nham Thạch), `GoblinKingAlly` (Vua Krag'thar — Liên Minh Ash-Kin).
    - **7 Quái/Boss:** `ENEMY_GOBLIN`, `ENEMY_GOBLIN_GUARD`, `ENEMY_GOBLIN_SHAMAN`, `BOSS_GOBLIN_KING`, `ENEMY_SUN_KNIGHT`, `BOSS_HUNGRY_SUN`, `BOSS_SOLARIUS`.
  - `CardEffects.cs`: Hiệu ứng lá bài, phản ứng nguyên tố, 5 lá biến hình vị trí (stance morph), đẩy/kéo ô.
  - `DomainModels.cs`, `UnitAndGridState.cs`: DTOs, trạng thái lưới `2x3` (`Row 0` = Tiền tuyến, `Row 1` = Hậu phương, `Col 0..2`, tối đa 4 tướng & 4 thẻ chiến thuật).
  - `StoryCatalog.cs`: Dữ liệu các màn Phó Bản (Campaign), Giải Đố (Puzzle), hội thoại tiếng Việt chỉ hiện trong phó bản.
  - `TowerAndRelicCatalog.cs`: Chế độ Leo Tháp 5 tầng roguelite và hệ thống 12 Di Vật (Relics).

### 2.2. Unity Runtime (`Assembly-CSharp`)
- `Assets/Scripts/Core/`:
  - `BattleSessionData.cs`: State tĩnh truyền dữ liệu giữa 4 Scene (chế độ chơi `Campaign` / `Puzzle` / `Tower` / `PvP`, đội hình `PlayerGridStats`, `SelectedTacticalCards`, `ActiveRelicIds`, `ActiveTowerRelicIds`, state PvP).
  - `JsonSaveService.cs`: Lưu tiến trình bền vững dạng JSON tại `Application.persistentDataPath/aurelia_save.json` (vàng, kim cương, màn đã qua, kho đồ/rương thưởng, đồng bộ Cloud Save).
  - `AssetLookupBridge.cs`, `BattleUnit.cs`, `GameBalanceConfig.cs`, `IDamageable.cs`, `IStatusEffect.cs`.
- `Assets/Scripts/Combat/`, `GridSystem/`, `TurnSystem/`, `StatusEffects/`, `Heroes/`, `Enemies/`, `Data/`: Lớp biểu diễn trận đấu & pipeline Unity (`DamagePipeline.cs`, `CombatCommandDispatcher.cs`, `GridManager.cs`, `TurnManager.cs`, ScriptableObjects `CardData`, `CharacterStats`, `EnemyStats`).
- `Assets/Scripts/Online/PhotonPvpClient.cs`: PvP 1v1 thời gian thực (Đấu Thường + Ánh Sáng & Bóng Tối), RaiseEvent `1..7`, giai đoạn xếp đội hình PvP 30 giây (`PrepPhaseDurationSeconds = 30`).
- `Assets/Scripts/UI/`: Hệ UI Dark Fantasy runtime cho cả 4 Scene (xem mục 3 & 4).
- `Assets/Scripts/Audio/` & `VFX/`: `ProceduralAudioManager.cs`, `FloatingTextManager.cs`, `ObjectPool.cs`.
- `Assets/Editor/`: Các công cụ dựng Scene/Prefab/Animation/Shader tự động (`BootSceneAutoSetup`, `CharacterAnimationAutoSetup`, `Phase1..5*Tool`, `ShaderGraphicsSettingsTool`).

### 2.3. Kiểm Thử (`Aurelia.EditModeTests`)
- **Assembly:** `Assets/Tests/EditMode/Aurelia.EditModeTests.asmdef` (tham chiếu `Aurelia.Core`, NUnit).
- **File test:** `Assets/Tests/EditMode/AureliaCoreEditModeTests.cs`.
- Chạy qua **Unity Test Runner -> EditMode** sau mỗi lần sửa luật chiến đấu, cân bằng tướng/thẻ/di vật.

## 3. Trạng Thái WIP Hiện Tại (15 File Đã Sửa, Chưa Commit)

Trên nền commit `6f1b56d`, đang có **15 file modified (`+2466 / -503` dòng)** tập trung vào đợt đại tu **UI Muted Low-Glare, Thang Chữ 5 Cấp Mobile, Bố Cục Combat Gọn, Zoom Thẻ Bài 22/22 và Đồng Bộ Test**:

1. **`Assets/Scripts/UI/AureliaGraphicsUpgrader.cs` (+406/-)** — Design System lõi:
   - Thêm enum `ButtonTone` (`Primary`, `Secondary`, `Positive`, `Danger`, `Disabled`), `TypographyTier` (`Tier1_ModalHeader` 22–28pt, `Tier2_SubHeaderMetric` 17–22pt, `Tier3_ButtonAndCardTitle` 14–18pt, `Tier4_BodyAndLog` 13–16pt, `Tier5_CellMicroLabel` 11–14pt), và các frame style mới (`SurfaceCardPanel`, `SecondaryButton`, `DisabledButton`).
   - Thêm bảng màu Muted Low-Glare (`ColorBackdropModal` `#060911`, `ColorSurfacePanelTop/Bottom` `#131A26`/`#0E141F`, `ColorSurfaceCard` `#1B2434`, bộ màu chữ `ColorTextPrimary/Secondary/AccentGold/AccentBlue/WarningRed`, bộ màu chữ trên nút tương phản >= 4.5:1).
   - Thêm `GetHollowSelectionBorderSprite()` (khung chọn 9-slice rỗng ruột 32x32, viền 4px, tâm trong suốt để tô sáng thẻ mà không che tranh Artwork).
   - Thêm `ApplyButtonTheme(...)`, `ApplyTypographyTier(...)`, `ApplyTypographyRange(...)`, `EnsureSubtleOutline(...)`.
2. **`Assets/Scripts/UI/TacticalMainMenuUI.cs` (+1026/-)** — Sảnh chính, Thư viện 22/22 thẻ & Modal phóng to thẻ:
   - Áp 4 tông nút dịu mắt & chỉnh dịu màu chữ trên Sảnh/TopHeaderBar/Modal.
   - Thêm `FilterGoblinKing = "GOBLINKING"` và nạp đủ 3 lá của Tướng thứ 6 (`Vua Krag'thar / GoblinKingAlly`) để Thư Viện Thẻ đạt đủ **22/22 lá**, tự mở rộng slot (`EnsureCardLibrarySlotCapacity`).
   - Xây **Card Detail Zoom Modal** (`EnsureCardDetailZoomModalBuilt`, `OpenCardDetailZoom`, `CloseCardDetailZoom`, `BuildStanceMorphSummary`): bấm thẻ trong Kho Tướng / Thư Viện Thẻ mở popup phóng lớn tranh Artwork, tag, tên, 3 pill (AP / Hồi chiêu / Tầm đánh), mô tả đầy đủ, hộp **Biến hình vị trí** (tự hiện cho 5 lá có biến hình), bấm vùng tối bên ngoài hoặc nút `X` để đóng.
3. **`Assets/Scripts/UI/TacticalCombatUI.cs` (+872/-)** — Bố cục Combat gọn & Thẻ tối giản:
   - **Thẻ chiến đấu tối giản Phương án A** (`EnsureMinimalCombatCardLayouts`): ẩn text mô tả rườm rà trên mặt thẻ, phóng rộng Artwork, thêm dải `TitleBarBg` đáy + huy hiệu `CostBadge`/`CdBadge` góc trên + khung chọn rỗng `BorderHighlight` (gỡ `GoldSheen` để không che Artwork) + hiệu ứng nhấc thẻ khi chọn (`ApplyCardSlotSelectionElevation`).
   - **Sân đấu & khay thẻ gọn** (`EnsureCompactArenaAndCardDockLayout`): mở rộng chiều cao sân đấu +92px, gom khay 3 thẻ tướng (47.5%) & 4 thẻ chiến thuật 1 hàng (49.5%), mở rộng lưới `2x3` mỗi bên 36.5% (giữ 27% lối giữa cho đòn đánh & VS), bù chiều cao hiển thị cho Sniper, chống cắt cụt tên trong 12 ô, bọc `PassiveBadgeText` vào dải nền tối 1 dòng.
   - Áp thang chữ 5 cấp toàn màn Combat (`ApplyCombatTypographyScale`) và chỉnh dịu màu stance/HUD.
4. **`Assets/Scripts/UI/StoryAndOnlineHubUI.cs` (+206/-)**:
   - Chuyển các thẻ chế độ (Luyện Tập, Phó Bản, Leo Tháp, PvP Đấu Thường, Ánh Sáng & Bóng Tối) sang nền `SurfaceCardPanel` (`#1B2434`) + dải accent mảnh bên trái (thay `NeutralTintableFrame` trắng gây chói), áp `ApplyButtonTheme` & `ApplyTypographyRange`.
5. **`Assets/Scripts/UI/TacticalPrepUI.cs` (+111/-)**:
   - Chỉnh màu thẻ chiến thuật dịu mắt, áp thang chữ 5 cấp (`SetTacticalTextRect` dùng `ApplyTypographyRange`), áp `ApplyButtonTheme` cho nút chọn ải & nút Bắt Đầu.
6. **`Assets/Scripts/UI/BootSceneUI.cs` (+43/-)**:
   - Đổi thanh tải & text từ cyan neon sang `#7CC4FA`, tiêu đề vàng dịu, áp Tier 2/4 cho % tiến độ, trạng thái, LoreTip và VersionText.
7. **`Assets/Scripts/UI/CoinFlipOverlay.cs` (+65/-)**:
   - Thêm `ResolveLiberationFont()`, nền mờ `#060911`, giảm cỡ tiêu đề (44→30pt) và banner kết quả (38→26pt).
8. **`Assets/Scripts/UI/CombatCellDragHandler.cs` (+24/-)**:
   - Thay `LegacyRuntime.ttf` bằng `ResolveDragGhostFont()` (`LiberationSans` fallback) và màu accent dịu.
9. **`Assets/Scripts/UI/DungeonDialogueOverlay.cs`** & **`Assets/Scripts/UI/PrepDraggableHero.cs`**:
   - Đổi fallback OS font từ `"Arial"` sang `"Liberation Sans"` (chú ý `PrepDraggableHero.cs` đang có cảnh báo LF→CRLF của Git).
10. **`Assets/Scripts/UI/LobbyInventoryUI.cs`**, **`LuckyWheelManager.cs`** (`ApplyWheelMutedTheme`), **`PvpFormationPrepOverlay.cs`**, **`RewardedAdManager.cs`**:
    - Đồng bộ nền modal `ColorBackdropModal`, khung `ObsidianPanel`, `ApplyButtonTheme`, `ApplyTypographyRange`, và fallback font `Liberation Sans`.
11. **`Assets/Tests/EditMode/AureliaCoreEditModeTests.cs`**:
    - Cập nhật assertion bị động Vỏ Đá của Magma Golem khi kết hợp di vật Huy Hiệu Truy Sát từ `+50` xuống `+40` (`+25` di vật + `+15` bị động, khớp cân bằng từ commit `6f1b56d`).

## 4. Quy Ước Code & Checklist Cho Phiên Sau

- **Ngôn ngữ & giao tiếp:** Trả lời người dùng bằng tiếng Việt; toàn bộ text UI trong game là tiếng Việt có dấu.
- **Hệ UI chuẩn:** Mọi UI thêm mới hoặc chỉnh sửa phải dùng token và helper trong `AureliaGraphicsUpgrader` (`Color*`, `ButtonTone`, `TypographyTier`, `ApplyButtonTheme`, `ApplyTypographyTier`/`Range`, `DarkFantasyFrameStyle`). Tránh màu neon gắt, tránh `NeutralTintableFrame` làm nền chữ sáng, không dùng `LegacyRuntime.ttf` hay `"Arial"` làm fallback (dùng `Liberation Sans` để không lỗi dấu tiếng Việt).
- **Bảo toàn `Aurelia.Core`:** Tuyệt đối không kéo `UnityEngine` vào `Assets/Scripts/CoreDomain/`. Khi sửa chỉ số/cơ chế trong `CoreDomain`, cập nhật và chạy lại `AureliaCoreEditModeTests`.
- **Unity assets:** Không tự ý xóa/tạo lại file `.meta`; cẩn trọng khi sửa trực tiếp file `.unity` / `.prefab` YAML nếu đã có code runtime setup hoặc `Assets/Editor/Phase*Tool.cs`.
- **Việc nên làm tiếp ở phiên sau:**
  1. Mở Unity Editor kiểm tra compile & chạy **EditMode Tests** (`AureliaCoreEditModeTests`).
  2. PlayTest nhanh 4 Scene (`BootScene` -> `MainMenuScene` [Thư viện 22/22 thẻ + Modal Zoom, Kho đồ, Vòng quay, Hub Chế độ] -> `PrepScene` -> `CombatScene` [thẻ tối giản, sân gọn, kéo-thả, PvP overlay]) ở tỷ lệ desktop `1920x1080` và mobile `2340x1080`.
  3. Rà lại diff và commit cụm 15 file WIP trên nhánh `feat/character-animations-teamsetup`.
