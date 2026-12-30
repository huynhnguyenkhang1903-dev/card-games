# Hướng dẫn tích hợp Supabase cho Aurelia: Sunsworn (Unity 6 + Photon PUN 2)

Tài liệu này hướng dẫn thiết kế cơ sở dữ liệu **PostgreSQL trên Supabase**, cấu hình xác thực (**Tên đăng nhập & Mật khẩu** + **Google Sign-In**), và cách kết nối trực tiếp vào mã nguồn hiện tại của dự án (`PlayerSaveDataDto`, `JsonSaveService`, `PhotonPvpClient`).

---

## 1. Kiến trúc tổng thể & phân vai hệ thống

| Hệ thống | Vai trò chính |
| :--- | :--- |
| **Photon PUN 2** | Xử lý phòng PvP 1v1 thời gian thực, đồng bộ lệnh đánh, giai đoạn chỉnh đội hình 30s (`EVT_PREP_PHASE`, `EVT_PREP_READY`) và tung đồng xu Light & Shadow. |
| **Supabase Auth** | Quản lý đăng ký, đăng nhập (`Username + Password` và `Google OAuth`), cấp phát JWT `access_token` và `refresh_token`. |
| **Supabase PostgreSQL** | Lưu trữ bền vững hồ sơ tài khoản, tiền tệ, tướng/thẻ đã mở khóa, kho đồ, tiến trình PvE/Leo Tháp/Cờ Thế, lịch sử trận PvP và bảng xếp hạng. |
| **`JsonSaveService` (cục bộ)** | Đóng vai trò bộ nhớ đệm offline (`aurelia_save.json`), tự động nhận dữ liệu từ cloud qua hàm `JsonSaveService.ReplaceFromCloud(cloudProfile)`. |

> **Lý do phù hợp với Unity 6:** Gọi trực tiếp REST API của Supabase thông qua `UnityWebRequest` và `Newtonsoft.Json` (`com.unity.nuget.newtonsoft-json` đã cài sẵn trong dự án), **không cần import SDK nặng**, tránh xung đột gói khi build Windows (`.exe`) và Android (`.apk`), đồng thời ánh xạ chuẩn xác `PascalCase` ↔ `snake_case` và parse được mảng JSON gốc.

---

## 2. Các thành phần cần thiết

### Phía Supabase Cloud (miễn phí Free Tier)
1. **Project Supabase** — vào **Project Settings → API** để lấy `Project URL` (dán vào biến `ProjectUrl`) và `anon public key` (**tuyệt đối không đưa `service_role` key vào code Unity hoặc GitHub**).
2. **Authentication**
   - Bật provider **Email** (dùng cho luồng `Username + Password`).
   - Tắt tùy chọn **Confirm email** để người chơi đăng ký xong có thể vào game ngay.
   - Bật provider **Google** (kết nối với OAuth Client ID từ Google Cloud Console).
3. **PostgreSQL Database** gồm 2 bảng cốt lõi (có thể mở rộng thêm `arena_defenses` nếu cần):
   - `players`: hồ sơ tài khoản và tiến trình (ánh xạ 1-1 với `PlayerSaveDataDto`).
   - `pvp_matches`: lịch sử các trận PvP (`std` / `ls`).
4. **Row Level Security (RLS)** — bắt buộc bật trên tất cả các bảng để người chơi chỉ sửa được dữ liệu của chính mình.

### Phía Unity Client
Các script đề xuất đặt trong `Assets/Scripts/Online/`:
- `SupabaseConfig.cs` *(hoặc `ScriptableObject`)*: chứa `ProjectUrl`, `AnonKey`, `GoogleRedirectPc`, `GoogleRedirectAndroid` (nên thêm file chứa key thật vào `.gitignore` nếu repo công khai).
- `SupabaseAuthService.cs`: xử lý đăng ký/đăng nhập `Username + Password`, luồng `Google OAuth` (PKCE), làm mới token (`refresh_token`) và đăng xuất.
- `SupabaseCloudSaveService.cs`: tải/lưu bảng `players` và ghi lịch sử `pvp_matches`, gọi `JsonSaveService.ReplaceFromCloud(...)` sau khi đăng nhập.
- `AuthOverlayUI.cs` *(tùy chọn)*: giao diện Đăng nhập / Đăng ký ở `BootScene` hoặc `MainMenuScene` (tái sử dụng `AuthRequestDto` và `AuthResponseDto` đã có trong `Assets/Scripts/CoreDomain/DomainModels.cs`).

---

## 3. Thiết kế CSDL & mô tả thuộc tính

### 3.1. Bảng `players` (ánh xạ với `PlayerSaveDataDto`)

| Cột (PostgreSQL) | Kiểu dữ liệu | Thuộc tính C# (`PlayerSaveDataDto`) | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` (PK, FK → `auth.users.id`) | `PlayerId` | Định danh duy nhất của tài khoản từ Supabase Auth. |
| `username` | `text` (UNIQUE, NOT NULL) | `Username` | Tên người chơi hiển thị trong sảnh và PvP (mặc định `"Chiến Binh Sunsworn"`). |
| `auth_provider` | `text` | *(mới)* | Phương thức đăng nhập: `'password'` hoặc `'google'`. |
| `save_version` | `integer` | `SaveVersion` | Phiên bản schema lưu trữ (mặc định `1`). |
| `gold` | `integer` | `Gold` | Số Vàng hiện có (mặc định `2480`, `>= 0`). |
| `diamonds` | `integer` | `Diamonds` | Số Kim Cương hiện có (mặc định `360`, `>= 0`). |
| `hint_tokens` | `integer` | `HintTokens` | Vé gợi ý (mặc định `3`). |
| `wheel_free_spins` | `integer` | `WheelFreeSpins` | Lượt quay miễn phí Vòng Quay May Mắn (mặc định `2`). |
| `active_title` | `text` | `ActiveTitle` | Danh hiệu đang kích hoạt. |
| `equipped_title` | `text` | `EquippedTitle` | Danh hiệu gắn hiển thị trong PvP. |
| `unlocked_titles` | `jsonb` | `UnlockedTitles` | Mảng JSON danh hiệu đã mở khóa. |
| `claimed_achievement_ids` | `jsonb` | `ClaimedAchievementIds` | Mảng JSON thành tựu đã nhận thưởng. |
| `total_ads_watched` | `integer` | `TotalAdsWatched` | Tổng số lần xem quảng cáo thưởng (mô phỏng). |
| `unlocked_hero_ids` | `jsonb` | `UnlockedHeroIds` | Danh sách tướng đã mở khóa (`Paladin`, `Sniper`, `Assassin`, `Mage`, `MagmaGolem`, ...). |
| `unlocked_tactical_card_ids` | `jsonb` | `UnlockedTacticalCardIds` | Danh sách thẻ phụ trợ đã mở khóa. |
| `cleared_stage_ids` | `jsonb` | `ClearedStageIds` | Danh sách ải cốt truyện (Phó Bản) đã vượt. |
| `act3_branch_choice` | `integer` | `Act3BranchChoice` | Nhánh cốt truyện Chương 3 (`enum Act3BranchKind`). |
| `unlocked_goblin_king_ally` | `boolean` | `UnlockedGoblinKingAlly` | Đã mở khóa đồng minh Vua Goblin hay chưa. |
| `solved_puzzle_ids` | `jsonb` | `SolvedPuzzleIds` | Danh sách màn Cờ Thế đã giải. |
| `best_boss_low_turns` | `integer` | `BestBossLowTurns` | Kỷ lục ít lượt nhất khi hạ Boss (`0` = chưa có). |
| `best_tower_floor_cleared` | `integer` | `BestTowerFloorCleared` | Tầng Leo Tháp cao nhất đã vượt (`0..5`). |
| `total_tower_clears` | `integer` | `TotalTowerClears` | Tổng số lần phá đảo Tháp. |
| `pvp_wins` | `integer` | `PvpWins` | Tổng số trận thắng PvP. |
| `pvp_matches` | `integer` | `PvpMatches` | Tổng số trận PvP đã đấu. |
| `elo_rating` | `integer` | `Rating` *(trong `ArenaDefenseDto`)* | Điểm xếp hạng PvP (mặc định `1000`). |
| `showcase_hero_id` | `text` | `ShowcaseHeroId` | Tướng hiển thị ở sảnh chính (mặc định `'Paladin'`). |
| `inventory_items` | `jsonb` | `InventoryItems` | Danh sách vật phẩm kho đồ (`List<InventoryItemEntryDto>`). |
| `updated_at_unix` | `bigint` | `UpdatedAtUnix` | Dấu thời gian cập nhật (Unix seconds) để đối chiếu bản lưu mới nhất giữa máy và cloud. |
| `updated_at` | `timestamptz` | *(DB tự quản lý)* | Thời điểm cập nhật dạng ISO trên PostgreSQL. |

### 3.2. Bảng `pvp_matches` (lịch sử trận đấu PvP)

| Cột | Kiểu dữ liệu | Mô tả |
| :--- | :--- | :--- |
| `id` | `uuid` (PK) | Mã trận đấu tự sinh (`gen_random_uuid()`). |
| `room_code` | `text` | Mã phòng Photon 6 ký tự (ví dụ `A7K9P2`). |
| `mode` | `text` | `'std'` (Đấu thường) hoặc `'ls'` (Light & Shadow). |
| `player1_id` | `uuid` (FK → `players.id`) | ID người chơi chủ phòng (`MasterClient`). |
| `player2_id` | `uuid` (FK → `players.id`) | ID người chơi thứ 2. |
| `winner_id` | `uuid` (FK → `players.id`, nullable) | ID người chiến thắng (`NULL` nếu hòa/hủy). |
| `player1_heroes` | `jsonb` | Đội hình 4 tướng của người chơi 1. |
| `player2_heroes` | `jsonb` | Đội hình 4 tướng của người chơi 2. |
| `total_turns` | `integer` | Tổng số lượt diễn ra trong trận. |
| `ended_reason` | `text` | `'NORMAL'`, `'FORFEIT'`, `'DISCONNECT'`. |
| `ended_at` | `timestamptz` | Thời điểm kết thúc trận. |

---

## 4. Script SQL khởi tạo (dán vào Supabase SQL Editor)

Vào **Supabase Dashboard → SQL Editor → New Query**, dán toàn bộ đoạn SQL sau và nhấn **Run**:

```sql
-- 1. Bảng hồ sơ người chơi (khớp với PlayerSaveDataDto)
create table if not exists public.players (
  id uuid primary key references auth.users(id) on delete cascade,
  username text unique not null,
  auth_provider text not null default 'password' check (auth_provider in ('password', 'google')),
  save_version integer not null default 2,

  gold integer not null default 2480 check (gold >= 0),
  diamonds integer not null default 360 check (diamonds >= 0),
  hint_tokens integer not null default 3 check (hint_tokens >= 0),
  wheel_free_spins integer not null default 2 check (wheel_free_spins >= 0),

  active_title text not null default 'Tân Binh Sunsworn',
  equipped_title text not null default '',
  unlocked_titles jsonb not null default '["Tân Binh Sunsworn"]'::jsonb,
  claimed_achievement_ids jsonb not null default '[]'::jsonb,
  total_ads_watched integer not null default 0,

  unlocked_hero_ids jsonb not null default '["Paladin","Sniper","Assassin","Mage","MagmaGolem"]'::jsonb,
  unlocked_tactical_card_ids jsonb not null default '["CARD_TACTICAL_SHIELD","CARD_TACTICAL_ATTACK_UP","CARD_TACTICAL_CLEANSE","CARD_TACTICAL_HEAL"]'::jsonb,
  cleared_stage_ids jsonb not null default '[]'::jsonb,
  act3_branch_choice integer not null default 0,
  unlocked_goblin_king_ally boolean not null default false,
  solved_puzzle_ids jsonb not null default '[]'::jsonb,

  best_boss_low_turns integer not null default 0,
  best_tower_floor_cleared integer not null default 0,
  total_tower_clears integer not null default 0,
  pvp_wins integer not null default 0,
  pvp_matches integer not null default 0,
  elo_rating integer not null default 1000,

  showcase_hero_id text not null default 'Paladin',
  inventory_items jsonb not null default '[]'::jsonb,
  updated_at_unix bigint not null default 0,
  updated_at timestamptz not null default now()
);

-- 2. Bảng lịch sử trận đấu PvP
create table if not exists public.pvp_matches (
  id uuid primary key default gen_random_uuid(),
  room_code text not null,
  mode text not null default 'std' check (mode in ('std', 'ls')),
  player1_id uuid not null references public.players(id) on delete cascade,
  player2_id uuid not null references public.players(id) on delete cascade,
  winner_id uuid references public.players(id) on delete set null,
  player1_heroes jsonb not null default '[]'::jsonb,
  player2_heroes jsonb not null default '[]'::jsonb,
  total_turns integer not null default 0,
  ended_reason text not null default 'NORMAL',
  ended_at timestamptz not null default now()
);

-- 3. Index hỗ trợ truy vấn bảng xếp hạng & lịch sử trận
create index if not exists idx_players_elo on public.players (elo_rating desc);
create index if not exists idx_players_tower on public.players (best_tower_floor_cleared desc);
create index if not exists idx_players_boss_turns on public.players (best_boss_low_turns asc) where best_boss_low_turns > 0;
create index if not exists idx_pvp_matches_p1 on public.pvp_matches (player1_id, ended_at desc);
create index if not exists idx_pvp_matches_p2 on public.pvp_matches (player2_id, ended_at desc);

-- 4. Tự động cập nhật updated_at khi sửa dòng
create or replace function public.set_updated_at()
returns trigger language plpgsql as $$
begin
  new.updated_at = now();
  return new;
end;
$$;

drop trigger if exists trg_players_updated_at on public.players;
create trigger trg_players_updated_at
  before update on public.players
  for each row execute function public.set_updated_at();

-- 5. Bật Row Level Security (RLS)
alter table public.players enable row level security;
alter table public.pvp_matches enable row level security;

-- Người chơi chỉ xem được hồ sơ đầy đủ của chính mình
create policy "players_select_own"
  on public.players for select
  to authenticated
  using (auth.uid() = id);

-- View công khai chỉ lộ thông tin bảng xếp hạng (tránh lộ kho đồ/vàng của người khác)
create or replace view public.leaderboard_view as
select
  id,
  username,
  active_title,
  equipped_title,
  elo_rating,
  pvp_wins,
  pvp_matches,
  best_tower_floor_cleared,
  best_boss_low_turns
from public.players;

grant select on public.leaderboard_view to authenticated;

-- Chỉ tạo/sửa được hồ sơ của chính mình
create policy "players_insert_own"
  on public.players for insert
  to authenticated
  with check (auth.uid() = id);

create policy "players_update_own"
  on public.players for update
  to authenticated
  using (auth.uid() = id)
  with check (auth.uid() = id);

-- Xem được lịch sử trận đấu mình tham gia
create policy "pvp_matches_select_participant"
  on public.pvp_matches for select
  to authenticated
  using (auth.uid() = player1_id or auth.uid() = player2_id);

-- Chỉ người tham gia trận mới ghi được bản ghi trận đấu
create policy "pvp_matches_insert_participant"
  on public.pvp_matches for insert
  to authenticated
  with check (auth.uid() = player1_id or auth.uid() = player2_id);
```

---

## 5. Hướng dẫn cấu hình xác thực (Auth)

### 5.1. Tên đăng nhập & Mật khẩu
Supabase Auth dùng `email + password` mặc định. Để giữ trải nghiệm **tên đăng nhập + mật khẩu** đúng yêu cầu:
1. Ở giao diện Unity, người chơi chỉ nhập `username` (ví dụ `hieudinh`, chỉ cho phép chữ/số/gạch dưới, dài 3–20 ký tự) và `password` (`>= 6` ký tự).
2. Khi gọi API Supabase Auth, code tự chuyển thành email nội bộ:
   ```text
   email = username.Trim().ToLowerInvariant() + "@aurelia.game"
   ```
3. **Đăng ký:** gọi `POST /auth/v1/signup` với `{ email, password }`. Nhận `user.id` + `access_token`, sau đó `POST /rest/v1/players` để tạo dòng hồ sơ có `username` thật và `auth_provider = 'password'`.
4. **Đăng nhập:** gọi `POST /auth/v1/token?grant_type=password` với `{ email, password }`.
5. Trong **Supabase Dashboard → Authentication → Providers → Email**: **tắt `Confirm email`** để người chơi không phải mở hộp thư xác nhận email giả định.

### 5.2. Đăng nhập bằng Google (OAuth)
1. **Google Cloud Console:**
   - Tạo OAuth 2.0 Client ID (loại *Web application*).
   - Thêm Authorized redirect URI sao chép trực tiếp từ **Supabase → Authentication → Providers → Google**.
2. **Supabase Dashboard:**
   - Bật **Google** provider, dán `Client ID` và `Client Secret`.
   - Trong **Authentication → URL Configuration → Redirect URLs**, thêm:
     - Cho PC / Unity Editor: địa chỉ callback loopback cục bộ (dùng `127.0.0.1` kèm cổng cố định, ví dụ cổng `54321`, đường dẫn `/callback`).
     - Cho Android: custom scheme khớp với `applicationIdentifier.Android` trong `ProjectSettings/ProjectSettings.asset`: `com.antigravity.aureliasunsworn://login-callback`.
3. **Luồng đăng nhập trong Unity (PKCE Flow):**
   - **Trên Windows (`.exe` / Editor):** tạo `code_verifier` & `code_challenge` (SHA256 Base64Url), mở trình duyệt hệ thống tới `{ProjectUrl}/auth/v1/authorize?provider=google&redirect_to=<CALLBACK_LOOPBACK>&code_challenge=<CHALLENGE>&code_challenge_method=s256`, dùng `System.Net.HttpListener` lắng nghe cổng local để bắt `?code=...` rồi gọi `POST /auth/v1/token?grant_type=pkce` đổi lấy `access_token` / `refresh_token`.
   - **Trên Android (`.apk`):** đăng ký `<intent-filter>` custom scheme `com.antigravity.aureliasunsworn` trong `AndroidManifest.xml`, mở trình duyệt bằng `Application.OpenURL(...)`, và đọc `?code=...` qua `Application.deepLinkActivated`.
4. Sau khi có token từ Google, kiểm tra xem `players` đã có dòng `id = auth.uid()` chưa; nếu chưa thì `INSERT` dòng mới với `auth_provider = 'google'` và tên lấy từ Google profile (tự động gắn hậu tố ngẫu nhiên nếu trùng `username`).

---

## 6. Hướng dẫn kết nối từ Unity (`UnityWebRequest`)

Các header chuẩn cho **mọi** request REST gọi tới Supabase:

```text
apikey: <ANON_PUBLIC_KEY>
Authorization: Bearer <USER_ACCESS_TOKEN>
Content-Type: application/json
Prefer: return=representation
```

Các endpoint chính sẽ dùng:

| Thao tác | Method & Endpoint |
| :--- | :--- |
| Đăng ký (Username/Pass) | `POST {ProjectUrl}/auth/v1/signup` |
| Đăng nhập (Username/Pass) | `POST {ProjectUrl}/auth/v1/token?grant_type=password` |
| Làm mới phiên (Refresh Token) | `POST {ProjectUrl}/auth/v1/token?grant_type=refresh_token` |
| Đăng xuất | `POST {ProjectUrl}/auth/v1/logout` |
| Tải hồ sơ của tôi | `GET {ProjectUrl}/rest/v1/players?id=eq.{userId}&select=*` |
| Tạo hồ sơ lần đầu | `POST {ProjectUrl}/rest/v1/players` |
| Lưu cập nhật hồ sơ | `PATCH {ProjectUrl}/rest/v1/players?id=eq.{userId}` |
| Ghi kết quả trận PvP | `POST {ProjectUrl}/rest/v1/pvp_matches` |
| Lấy Top 20 xếp hạng Elo | `GET {ProjectUrl}/rest/v1/leaderboard_view?select=id,username,elo_rating,pvp_wins,pvp_matches&order=elo_rating.desc&limit=20` |

> **Lưu ý khi parse JSON:** Dùng `JsonConvert.DeserializeObject<List<T>>(responseText)` của `Newtonsoft.Json` để parse trực tiếp mảng JSON và ánh xạ `[JsonProperty("snake_case")]` sang `PascalCase` của C#.

---

## 7. Điểm tích hợp vào dự án hiện tại

1. **Khi đăng nhập thành công:**
   - Gán `PlayerId`, `Username`, `AuthToken` (hoặc lưu `refresh_token` riêng để tự đăng nhập lại lần sau).
   - Chuyển đổi dữ liệu từ bảng `players` sang `PlayerSaveDataDto`.
   - So sánh `UpdatedAtUnix` giữa bản lưu trên máy và cloud trước khi quyết định đồng bộ, sau đó gọi **`JsonSaveService.ReplaceFromCloud(cloudProfile)`** (`Assets/Scripts/Core/JsonSaveService.cs:88`) — hàm này tự cập nhật cache, ghi file cục bộ và đồng bộ `PlayerCurrencyStore`.
2. **Khi kết thúc trận PvP (`PhotonPvpClient`):**
   - Hai máy trao đổi `SupabaseUserId` (UUID) qua Photon `CustomProperties` khi vào phòng. `MasterClient` chỉ ghi 1 dòng vào bảng `pvp_matches` khi cả 2 người chơi đều đã đăng nhập có UUID hợp lệ.
   - Cả 2 máy cập nhật `pvp_wins`, `pvp_matches`, `elo_rating` rồi đồng bộ `PATCH /rest/v1/players`.
3. **Khi người chơi nhận thưởng / vượt Phó Bản / Leo Tháp:**
   - Sau khi `JsonSaveService.Save()` ghi local, gọi thêm hàm bất đồng bộ `SupabaseCloudSaveService.PushProfileAsync(save)` để cập nhật lên cloud.

---

## 8. Bảo mật & Checklist kiểm thử trước khi nộp đồ án

- [ ] **Không commit `service_role` key** lên GitHub hoặc đóng gói vào bản build Unity. Chỉ dùng `anon public key` kèm RLS.
- [ ] **Nâng cấp chống cheat (tùy chọn cho điểm cộng báo cáo):** thay vì cho Client tự `PATCH` `gold`/`elo_rating`, chuyển logic cộng thưởng/tính Elo vào **PostgreSQL RPC Function** hoặc **Supabase Edge Function**.
- [ ] Test đăng ký tài khoản mới bằng `username + password` (kiểm tra báo lỗi khi trùng `username`).
- [ ] Test đăng nhập lại trên **máy/cửa sổ thứ 2** để xác nhận Vàng, Kim Cương, tướng mở khóa và thành tích PvP đồng bộ đúng.
- [ ] Test đăng nhập **Google OAuth** trên đúng nền tảng bạn sẽ demo (Windows hoặc Android).
- [ ] Test 1 trận **Đấu thường PvP** và xác nhận bản ghi xuất hiện đúng trong bảng `pvp_matches` trên Supabase Dashboard.
- [ ] Xuất **sơ đồ ERD** từ tab **Database → Schema Visualizer** của Supabase để đưa thẳng vào báo cáo đồ án.
