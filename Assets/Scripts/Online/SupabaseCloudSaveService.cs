using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Aurelia.Core;
using Aurelia.UnityClient;
using UnityEngine;
using UnityEngine.Networking;

namespace Aurelia.Online
{
    [Serializable]
    internal class SupabasePlayerRowDto
    {
        public string id;
        public string username;
        public string auth_provider = "password";
        public int save_version = 2;
        public int gold = 2480;
        public int diamonds = 360;
        public int hint_tokens = 3;
        public int wheel_free_spins = 2;
        public string active_title = "Tân Binh Sunsworn";
        public string equipped_title = string.Empty;
        public List<string> unlocked_titles = new List<string>();
        public List<string> claimed_achievement_ids = new List<string>();
        public int total_ads_watched;
        public List<string> unlocked_hero_ids = new List<string>();
        public List<string> unlocked_tactical_card_ids = new List<string>();
        public List<string> cleared_stage_ids = new List<string>();
        public int act3_branch_choice;
        public bool unlocked_goblin_king_ally;
        public List<string> solved_puzzle_ids = new List<string>();
        public int best_boss_low_turns;
        public int best_tower_floor_cleared;
        public int total_tower_clears;
        public int pvp_wins;
        public int pvp_matches;
        public int elo_rating = 1000;
        public string showcase_hero_id = "Paladin";
        public List<InventoryItemEntryDto> inventory_items = new List<InventoryItemEntryDto>();
        public long updated_at_unix;
    }

    [Serializable]
    internal class SupabasePlayerUpdateDto
    {
        public string username;
        public int save_version;
        public int gold;
        public int diamonds;
        public int hint_tokens;
        public int wheel_free_spins;
        public string active_title;
        public string equipped_title;
        public List<string> unlocked_titles;
        public List<string> claimed_achievement_ids;
        public int total_ads_watched;
        public List<string> unlocked_hero_ids;
        public List<string> unlocked_tactical_card_ids;
        public List<string> cleared_stage_ids;
        public int act3_branch_choice;
        public bool unlocked_goblin_king_ally;
        public List<string> solved_puzzle_ids;
        public int best_boss_low_turns;
        public int best_tower_floor_cleared;
        public int total_tower_clears;
        public int pvp_wins;
        public int pvp_matches;
        public string showcase_hero_id;
        public List<InventoryItemEntryDto> inventory_items;
        public long updated_at_unix;
    }

    [Serializable]
    public class SupabaseLeaderboardRowDto
    {
        public string id;
        public string username;
        public string active_title;
        public string equipped_title;
        public int elo_rating;
        public int pvp_wins;
        public int pvp_matches;
        public int best_tower_floor_cleared;
        public int best_boss_low_turns;
    }

    [Serializable]
    internal class PvpMatchInsertWithWinnerDto
    {
        public string room_code;
        public string mode;
        public string player1_id;
        public string player2_id;
        public string winner_id;
        public List<string> player1_heroes;
        public List<string> player2_heroes;
        public int total_turns;
        public string ended_reason;
    }

    [Serializable]
    internal class PvpMatchInsertNoWinnerDto
    {
        public string room_code;
        public string mode;
        public string player1_id;
        public string player2_id;
        public List<string> player1_heroes;
        public List<string> player2_heroes;
        public int total_turns;
        public string ended_reason;
    }

    [Serializable]
    internal class SupabaseArrayWrapper<T>
    {
        public List<T> items;
    }

    /// <summary>
    /// Đồng bộ hồ sơ người chơi (players), lịch sử PvP (pvp_matches) và bảng xếp hạng (leaderboard_view) với Supabase.
    /// Dùng JsonUtility với tên trường snake_case khớp 1-1 với PostgreSQL.
    /// </summary>
    public static class SupabaseCloudSaveService
    {
        public static async Task<bool> SyncProfileOnLoginAsync(string preferredUsername = null, string authProvider = "password")
        {
            if (!SupabaseConfig.IsConfigured || !SupabaseAuthService.IsAuthenticated)
            {
                return false;
            }

            string userId = SupabaseAuthService.CurrentUserId;
            string url = $"{SupabaseConfig.ProjectUrl}/rest/v1/players?id=eq.{userId}&select=*";
            string json = await SendAuthorizedRequestAsync(url, "GET", null);
            if (json == null) return false;

            List<SupabasePlayerRowDto> rows = DeserializeArray<SupabasePlayerRowDto>(json);

            if (rows == null || rows.Count == 0)
            {
                string baseName = string.IsNullOrWhiteSpace(preferredUsername) ? "Chiến Binh Sunsworn" : preferredUsername.Trim();
                PlayerSaveDataDto starterSave = JsonSaveService.CreateStarterProfileForNewAccount(userId, baseName);
                SupabasePlayerRowDto created = await CreatePlayerRowWithUniqueNameAsync(userId, baseName, authProvider, starterSave);
                if (created == null) return false;

                PlayerSaveDataDto synced = ToPlayerSaveDataDto(created);
                JsonSaveService.ReplaceFromCloud(synced);
                return true;
            }

            SupabasePlayerRowDto cloudRow = rows[0];
            SupabaseAuthService.SetAuthProvider(cloudRow.auth_provider);
            PlayerSaveDataDto localAccountSave = JsonSaveService.LoadForAccount(userId);
            if (localAccountSave != null && localAccountSave.UpdatedAtUnix > cloudRow.updated_at_unix)
            {
                await PushProfileAsync(localAccountSave);
                JsonSaveService.ReplaceFromCloud(localAccountSave);
            }
            else
            {
                PlayerSaveDataDto cloudDto = ToPlayerSaveDataDto(cloudRow);
                JsonSaveService.ReplaceFromCloud(cloudDto);
            }

            return true;
        }

        public static async Task<bool> UpdateRecoveryEmailAsync(string gmail, bool verified)
        {
            if (!SupabaseConfig.IsConfigured || !SupabaseAuthService.IsAuthenticated) return false;
            string userId = SupabaseAuthService.CurrentUserId;
            string clean = (gmail ?? string.Empty).Trim().ToLowerInvariant();
            string escaped = clean.Replace("\\", "\\\\").Replace("\"", "\\\"");
            string ver = verified ? "true" : "false";
            string body = $"{{\"recovery_email\":\"{escaped}\",\"recovery_verified\":{ver}}}";
            string url = $"{SupabaseConfig.ProjectUrl}/rest/v1/players?id=eq.{userId}";
            string result = await SendAuthorizedRequestAsync(url, "PATCH", body);
            return result != null;
        }

        public static async Task<bool> PushProfileAsync(PlayerSaveDataDto save)
        {
            if (save == null || !SupabaseConfig.IsConfigured || !SupabaseAuthService.IsAuthenticated)
            {
                return false;
            }

            string userId = SupabaseAuthService.CurrentUserId;
            SupabasePlayerUpdateDto updateDto = ToPlayerUpdateDto(save);
            string body = JsonUtility.ToJson(updateDto);
            string url = $"{SupabaseConfig.ProjectUrl}/rest/v1/players?id=eq.{userId}";
            string result = await SendAuthorizedRequestAsync(url, "PATCH", body);
            return result != null;
        }

        public static async Task<bool> RecordPvpMatchAsync(
            string roomCode,
            string mode,
            string player1Id,
            string player2Id,
            string winnerId,
            List<string> player1Heroes,
            List<string> player2Heroes,
            int totalTurns,
            string endedReason = "NORMAL")
        {
            if (!SupabaseConfig.IsConfigured || !SupabaseAuthService.IsAuthenticated) return false;
            if (!Guid.TryParse(player1Id, out _) || !Guid.TryParse(player2Id, out _))
            {
                Debug.LogWarning("[SupabaseCloudSaveService] Bỏ qua ghi pvp_matches vì có người chơi chưa đăng nhập Supabase UUID.");
                return false;
            }

            string body;
            if (Guid.TryParse(winnerId, out _))
            {
                body = JsonUtility.ToJson(new PvpMatchInsertWithWinnerDto
                {
                    room_code = roomCode ?? string.Empty,
                    mode = mode == "ls" ? "ls" : "std",
                    player1_id = player1Id,
                    player2_id = player2Id,
                    winner_id = winnerId,
                    player1_heroes = player1Heroes ?? new List<string>(),
                    player2_heroes = player2Heroes ?? new List<string>(),
                    total_turns = totalTurns,
                    ended_reason = string.IsNullOrEmpty(endedReason) ? "NORMAL" : endedReason
                });
            }
            else
            {
                body = JsonUtility.ToJson(new PvpMatchInsertNoWinnerDto
                {
                    room_code = roomCode ?? string.Empty,
                    mode = mode == "ls" ? "ls" : "std",
                    player1_id = player1Id,
                    player2_id = player2Id,
                    player1_heroes = player1Heroes ?? new List<string>(),
                    player2_heroes = player2Heroes ?? new List<string>(),
                    total_turns = totalTurns,
                    ended_reason = string.IsNullOrEmpty(endedReason) ? "NORMAL" : endedReason
                });
            }

            string result = await SendAuthorizedRequestAsync($"{SupabaseConfig.ProjectUrl}/rest/v1/pvp_matches", "POST", body);
            return result != null;
        }

        public static async Task<List<SupabaseLeaderboardRowDto>> GetTopLeaderboardAsync(int limit = 20)
        {
            if (!SupabaseConfig.IsConfigured || !SupabaseAuthService.IsAuthenticated)
            {
                return new List<SupabaseLeaderboardRowDto>();
            }

            string url = $"{SupabaseConfig.ProjectUrl}/rest/v1/leaderboard_view?select=*&order=elo_rating.desc&limit={Mathf.Clamp(limit, 1, 100)}";
            string json = await SendAuthorizedRequestAsync(url, "GET", null);
            if (string.IsNullOrEmpty(json)) return new List<SupabaseLeaderboardRowDto>();

            return DeserializeArray<SupabaseLeaderboardRowDto>(json);
        }

        private static async Task<SupabasePlayerRowDto> CreatePlayerRowWithUniqueNameAsync(
            string userId,
            string baseUsername,
            string authProvider,
            PlayerSaveDataDto sourceSave)
        {
            string candidate = string.IsNullOrWhiteSpace(baseUsername) ? "Chiến Binh Sunsworn" : baseUsername.Trim();
            for (int attempt = 0; attempt < 3; attempt++)
            {
                string nameToTry = attempt == 0
                    ? candidate
                    : $"{candidate}_{UnityEngine.Random.Range(1000, 9999)}";

                SupabasePlayerRowDto row = FromPlayerSaveDataDto(userId, sourceSave);
                row.username = nameToTry;
                row.auth_provider = authProvider == "google" ? "google" : "password";

                string body = JsonUtility.ToJson(row);
                string res = await SendAuthorizedRequestAsync($"{SupabaseConfig.ProjectUrl}/rest/v1/players", "POST", body);
                if (res != null)
                {
                    List<SupabasePlayerRowDto> created = DeserializeArray<SupabasePlayerRowDto>(res);
                    if (created != null && created.Count > 0) return created[0];
                }
            }
            return null;
        }

        private static PlayerSaveDataDto ToPlayerSaveDataDto(SupabasePlayerRowDto row)
        {
            return new PlayerSaveDataDto
            {
                SaveVersion = row.save_version,
                PlayerId = row.id,
                Username = row.username,
                Gold = row.gold,
                Diamonds = row.diamonds,
                HintTokens = row.hint_tokens,
                WheelFreeSpins = row.wheel_free_spins,
                ActiveTitle = row.active_title,
                EquippedTitle = row.equipped_title,
                UnlockedTitles = row.unlocked_titles ?? new List<string>(),
                ClaimedAchievementIds = row.claimed_achievement_ids ?? new List<string>(),
                TotalAdsWatched = row.total_ads_watched,
                UnlockedHeroIds = row.unlocked_hero_ids ?? new List<string>(),
                UnlockedTacticalCardIds = row.unlocked_tactical_card_ids ?? new List<string>(),
                ClearedStageIds = row.cleared_stage_ids ?? new List<string>(),
                Act3BranchChoice = (Act3BranchKind)row.act3_branch_choice,
                UnlockedGoblinKingAlly = row.unlocked_goblin_king_ally,
                SolvedPuzzleIds = row.solved_puzzle_ids ?? new List<string>(),
                BestBossLowTurns = row.best_boss_low_turns,
                BestTowerFloorCleared = row.best_tower_floor_cleared,
                TotalTowerClears = row.total_tower_clears,
                PvpWins = row.pvp_wins,
                PvpMatches = row.pvp_matches,
                ShowcaseHeroId = row.showcase_hero_id,
                InventoryItems = row.inventory_items ?? new List<InventoryItemEntryDto>(),
                UpdatedAtUnix = row.updated_at_unix
            };
        }

        private static SupabasePlayerUpdateDto ToPlayerUpdateDto(PlayerSaveDataDto save)
        {
            return new SupabasePlayerUpdateDto
            {
                username = save.Username,
                save_version = save.SaveVersion,
                gold = save.Gold,
                diamonds = save.Diamonds,
                hint_tokens = save.HintTokens,
                wheel_free_spins = save.WheelFreeSpins,
                active_title = save.ActiveTitle,
                equipped_title = save.EquippedTitle,
                unlocked_titles = save.UnlockedTitles ?? new List<string>(),
                claimed_achievement_ids = save.ClaimedAchievementIds ?? new List<string>(),
                total_ads_watched = save.TotalAdsWatched,
                unlocked_hero_ids = save.UnlockedHeroIds ?? new List<string>(),
                unlocked_tactical_card_ids = save.UnlockedTacticalCardIds ?? new List<string>(),
                cleared_stage_ids = save.ClearedStageIds ?? new List<string>(),
                act3_branch_choice = (int)save.Act3BranchChoice,
                unlocked_goblin_king_ally = save.UnlockedGoblinKingAlly,
                solved_puzzle_ids = save.SolvedPuzzleIds ?? new List<string>(),
                best_boss_low_turns = save.BestBossLowTurns,
                best_tower_floor_cleared = save.BestTowerFloorCleared,
                total_tower_clears = save.TotalTowerClears,
                pvp_wins = save.PvpWins,
                pvp_matches = save.PvpMatches,
                showcase_hero_id = save.ShowcaseHeroId,
                inventory_items = save.InventoryItems ?? new List<InventoryItemEntryDto>(),
                updated_at_unix = save.UpdatedAtUnix
            };
        }

        private static SupabasePlayerRowDto FromPlayerSaveDataDto(string userId, PlayerSaveDataDto save)
        {
            return new SupabasePlayerRowDto
            {
                id = userId,
                username = save.Username,
                save_version = save.SaveVersion,
                gold = save.Gold,
                diamonds = save.Diamonds,
                hint_tokens = save.HintTokens,
                wheel_free_spins = save.WheelFreeSpins,
                active_title = save.ActiveTitle,
                equipped_title = save.EquippedTitle,
                unlocked_titles = save.UnlockedTitles ?? new List<string>(),
                claimed_achievement_ids = save.ClaimedAchievementIds ?? new List<string>(),
                total_ads_watched = save.TotalAdsWatched,
                unlocked_hero_ids = save.UnlockedHeroIds ?? new List<string>(),
                unlocked_tactical_card_ids = save.UnlockedTacticalCardIds ?? new List<string>(),
                cleared_stage_ids = save.ClearedStageIds ?? new List<string>(),
                act3_branch_choice = (int)save.Act3BranchChoice,
                unlocked_goblin_king_ally = save.UnlockedGoblinKingAlly,
                solved_puzzle_ids = save.SolvedPuzzleIds ?? new List<string>(),
                best_boss_low_turns = save.BestBossLowTurns,
                best_tower_floor_cleared = save.BestTowerFloorCleared,
                total_tower_clears = save.TotalTowerClears,
                pvp_wins = save.PvpWins,
                pvp_matches = save.PvpMatches,
                showcase_hero_id = save.ShowcaseHeroId,
                inventory_items = save.InventoryItems ?? new List<InventoryItemEntryDto>(),
                updated_at_unix = save.UpdatedAtUnix
            };
        }

        private static List<T> DeserializeArray<T>(string jsonArray)
        {
            if (string.IsNullOrWhiteSpace(jsonArray)) return new List<T>();
            string wrapped = "{\"items\":" + jsonArray + "}";
            SupabaseArrayWrapper<T> wrapper = JsonUtility.FromJson<SupabaseArrayWrapper<T>>(wrapped);
            return wrapper != null && wrapper.items != null ? wrapper.items : new List<T>();
        }

        private static async Task<string> SendAuthorizedRequestAsync(string url, string method, string jsonBody)
        {
            using (UnityWebRequest req = new UnityWebRequest(url, method))
            {
                if (!string.IsNullOrEmpty(jsonBody))
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                }
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("apikey", SupabaseConfig.AnonKey);
                req.SetRequestHeader("Authorization", $"Bearer {SupabaseAuthService.CurrentSession.access_token}");
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Prefer", "return=representation");

                TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();
                UnityWebRequestAsyncOperation op = req.SendWebRequest();
                op.completed += _ => tcs.TrySetResult(true);
                await tcs.Task;

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[SupabaseCloudSaveService] {method} {url} thất bại: {req.error} | {req.downloadHandler.text}");
                    return null;
                }

                return req.downloadHandler.text;
            }
        }
    }
}
