using System;
using System.IO;
using Aurelia.Core;
using UnityEngine;

namespace Aurelia.UnityClient
{
    /// <summary>
    /// Lưu và tải toàn bộ tiến trình người chơi dưới dạng JSON bền vững tại Application.persistentDataPath.
    /// Thay thế cơ chế lưu rời rạc trên RAM để chống lỗi farm vàng và hỗ trợ đồng bộ Cloud Save.
    /// </summary>
    public static class JsonSaveService
    {
        private const string FileName = "aurelia_save.json";
        private const string OfflinePlayerPrefsKey = "Aurelia_Offline_PlayerPrefs_Profile";
        private static PlayerSaveDataDto cachedSave;
        private static string activeAccountUserId = string.Empty;

        public static bool IsUsingOfflineProfile { get; private set; }
        public static string ActiveAccountUserId => activeAccountUserId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCacheOnPlay()
        {
            cachedSave = null;
            activeAccountUserId = string.Empty;
            IsUsingOfflineProfile = false;
        }

        public static string SaveFilePath => GetSaveFilePathForAccount(activeAccountUserId);

        private static string GetSaveFilePathForAccount(string accountId)
        {
            if (string.IsNullOrWhiteSpace(accountId))
            {
                return Path.Combine(Application.persistentDataPath, FileName);
            }

            return Path.Combine(Application.persistentDataPath, $"aurelia_save_{SanitizeFileKey(accountId)}.json");
        }

        private static string SanitizeFileKey(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "default";
            char[] invalid = Path.GetInvalidFileNameChars();
            string cleaned = raw.Trim();
            for (int i = 0; i < invalid.Length; i++)
            {
                cleaned = cleaned.Replace(invalid[i], '_');
            }
            return cleaned;
        }

        public static PlayerSaveDataDto CreateStarterProfileForNewAccount(string userId, string username)
        {
            PlayerSaveDataDto starter = new PlayerSaveDataDto
            {
                SaveVersion = 1,
                PlayerId = string.IsNullOrWhiteSpace(userId) ? Guid.NewGuid().ToString("N").Substring(0, 12) : userId.Trim(),
                Username = string.IsNullOrWhiteSpace(username) ? "Chiến Binh Sunsworn" : username.Trim(),
                Gold = 2480,
                Diamonds = 360,
                HintTokens = 3,
                WheelFreeSpins = 2,
                ActiveTitle = "Tân Binh Sunsworn",
                EquippedTitle = string.Empty,
                ShowcaseHeroId = "Paladin"
            };
            EnsureDefaults(starter);
            return starter;
        }

        public static PlayerSaveDataDto LoadForAccount(string accountId)
        {
            if (string.IsNullOrWhiteSpace(accountId)) return null;
            try
            {
                string path = GetSaveFilePathForAccount(accountId);
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                PlayerSaveDataDto loaded = JsonUtility.FromJson<PlayerSaveDataDto>(json);
                if (loaded != null && string.Equals(loaded.PlayerId, accountId, StringComparison.Ordinal))
                {
                    EnsureDefaults(loaded);
                    return loaded;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonSaveService] Không thể đọc save riêng của tài khoản {accountId}: {ex.Message}");
            }
            return null;
        }

        public static void ClearActiveAccountSession()
        {
            cachedSave = null;
            activeAccountUserId = string.Empty;
            IsUsingOfflineProfile = false;
            PlayerCurrencyStore.SetCurrency(0, 0);
        }

        public static PlayerSaveDataDto Load()
        {
            if (cachedSave != null)
            {
                return cachedSave;
            }

            if (IsUsingOfflineProfile)
            {
                return SwitchToOfflineProfile();
            }

            try
            {
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        PlayerSaveDataDto loaded = JsonUtility.FromJson<PlayerSaveDataDto>(json);
                        if (loaded != null)
                        {
                            EnsureDefaults(loaded);
                            cachedSave = loaded;
                            return cachedSave;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonSaveService] Không thể đọc file save, tạo mới: {ex.Message}");
            }

            cachedSave = CreateFreshDefault();
            Save(cachedSave);
            return cachedSave;
        }

        public static PlayerSaveDataDto SwitchToOfflineProfile()
        {
            activeAccountUserId = string.Empty;
            IsUsingOfflineProfile = true;
            PlayerSaveDataDto offline = null;

            try
            {
                string raw = PlayerPrefs.GetString(OfflinePlayerPrefsKey, string.Empty);
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    offline = JsonUtility.FromJson<PlayerSaveDataDto>(raw);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonSaveService] Lỗi đọc profile offline từ PlayerPrefs: {ex.Message}");
            }

            if (offline == null || string.IsNullOrWhiteSpace(offline.Username) ||
                string.Equals(offline.Username, "gamemaster1", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(offline.Username, "gamemaster2", StringComparison.OrdinalIgnoreCase))
            {
                offline = new PlayerSaveDataDto
                {
                    PlayerId = "OFFLINE_" + Guid.NewGuid().ToString("N").Substring(0, 10),
                    Username = "Chiến Binh Offline",
                    Gold = 2480,
                    Diamonds = 360,
                    HintTokens = 3,
                    WheelFreeSpins = 2,
                    ActiveTitle = "Tân Binh Sunsworn"
                };
            }

            EnsureDefaults(offline);
            cachedSave = offline;
            Save(cachedSave);
            PlayerCurrencyStore.SetCurrency(cachedSave.Gold, cachedSave.Diamonds);
            return cachedSave;
        }

        public static void Save(PlayerSaveDataDto data = null)
        {
            if (data != null)
            {
                cachedSave = data;
            }
            if (cachedSave == null)
            {
                cachedSave = CreateFreshDefault();
            }

            EnsureDefaults(cachedSave);
            cachedSave.UpdatedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            if (IsUsingOfflineProfile)
            {
                try
                {
                    string offlineJson = JsonUtility.ToJson(cachedSave);
                    PlayerPrefs.SetString(OfflinePlayerPrefsKey, offlineJson);
                    PlayerPrefs.Save();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[JsonSaveService] Lỗi ghi profile offline vào PlayerPrefs: {ex.Message}");
                }
                return;
            }

            try
            {
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(cachedSave, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonSaveService] Lỗi ghi save JSON: {ex.Message}");
            }
        }

        public static void ReplaceFromCloud(PlayerSaveDataDto cloudProfile)
        {
            if (cloudProfile == null) return;
            IsUsingOfflineProfile = false;
            activeAccountUserId = cloudProfile.PlayerId ?? string.Empty;
            EnsureDefaults(cloudProfile);
            cachedSave = cloudProfile;
            Save(cachedSave);
            PlayerCurrencyStore.SetCurrency(cachedSave.Gold, cachedSave.Diamonds);
        }

        public static void RecordStageCleared(string stageId, int rewardGold, int rewardDiamonds, int turnCount)
        {
            PlayerSaveDataDto save = Load();
            if (!string.IsNullOrEmpty(stageId) && !save.ClearedStageIds.Contains(stageId))
            {
                save.ClearedStageIds.Add(stageId);
            }

            save.Gold = Mathf.Max(0, save.Gold + rewardGold);
            save.Diamonds = Mathf.Max(0, save.Diamonds + rewardDiamonds);
            PlayerCurrencyStore.SetCurrency(save.Gold, save.Diamonds);

            if ((stageId == "STAGE_4" || stageId == "STAGE_6A" || stageId == "STAGE_6B") && turnCount > 0)
            {
                if (save.BestBossLowTurns <= 0 || turnCount < save.BestBossLowTurns)
                {
                    save.BestBossLowTurns = turnCount;
                }
            }

            // Rơi Rương thưởng vào Kho Đồ khi thắng Phó Bản
            if (stageId == "STAGE_4" || stageId == "STAGE_6A" || stageId == "STAGE_6B")
            {
                AddInventoryItemInternal(save, "CHEST_GOLD", InventoryItemKind.GoldChest, "Rương Hoàng Kim",
                    "Chiến lợi phẩm Boss: 350-550 Vàng, 30-60 KC, +2 Vé Gợi Ý & cơ hội Vé Quay / Tướng.", 1);
            }
            else if (stageId == "STAGE_3")
            {
                AddInventoryItemInternal(save, "CHEST_SILVER", InventoryItemKind.SilverChest, "Rương Bạc Sunsworn",
                    "Chứa 200-320 Vàng, 12-25 Kim Cương, +1 Vé Gợi Ý & cơ hội +1 Vé Quay.", 1);
            }
            else
            {
                AddInventoryItemInternal(save, "CHEST_BRONZE", InventoryItemKind.BronzeChest, "Rương Đồng Chiến Thuật",
                    "Chứa 100-180 Vàng, +1 Vé Gợi Ý & cơ hội nhận thêm Kim Cương.", 1);
            }

            Save(save);
        }

        public static void AddInventoryItem(string itemId, InventoryItemKind kind, string displayName, string description, int quantity = 1)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return;
            PlayerSaveDataDto save = Load();
            AddInventoryItemInternal(save, itemId, kind, displayName, description, quantity);
            Save(save);
        }

        public static bool TryConsumeInventoryItem(string itemId, int quantity = 1)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return false;
            PlayerSaveDataDto save = Load();
            if (save.InventoryItems == null) return false;
            for (int i = 0; i < save.InventoryItems.Count; i++)
            {
                InventoryItemEntryDto entry = save.InventoryItems[i];
                if (entry != null && string.Equals(entry.ItemId, itemId, StringComparison.OrdinalIgnoreCase) && entry.Quantity >= quantity)
                {
                    entry.Quantity -= quantity;
                    if (entry.Quantity <= 0)
                    {
                        save.InventoryItems.RemoveAt(i);
                    }
                    Save(save);
                    return true;
                }
            }
            return false;
        }

        public static int GetTotalInventoryCount(PlayerSaveDataDto save = null)
        {
            PlayerSaveDataDto data = save ?? Load();
            if (data == null || data.InventoryItems == null) return 0;
            int total = 0;
            for (int i = 0; i < data.InventoryItems.Count; i++)
            {
                if (data.InventoryItems[i] != null && data.InventoryItems[i].Quantity > 0)
                {
                    total += data.InventoryItems[i].Quantity;
                }
            }
            return total;
        }

        public static void SetShowcaseHero(string heroId)
        {
            if (string.IsNullOrEmpty(heroId)) return;
            PlayerSaveDataDto save = Load();
            save.ShowcaseHeroId = heroId;
            Save(save);
        }

        public static void IncrementAdsWatched()
        {
            PlayerSaveDataDto save = Load();
            save.TotalAdsWatched = Mathf.Max(0, save.TotalAdsWatched) + 1;
            Save(save);
        }

        public static void SetEquippedTitle(string title)
        {
            PlayerSaveDataDto save = Load();
            string clean = string.IsNullOrWhiteSpace(title) ? string.Empty : title.Trim();
            save.EquippedTitle = clean;
            if (!string.IsNullOrEmpty(clean))
            {
                if (!save.UnlockedTitles.Contains(clean))
                {
                    save.UnlockedTitles.Add(clean);
                }
                save.ActiveTitle = clean;
            }
            Save(save);
        }

        public static bool TryClaimAchievement(
            string achievementId,
            int rewardGold,
            int rewardDiamonds,
            string titleReward,
            int bonusSpins)
        {
            if (string.IsNullOrEmpty(achievementId)) return false;
            PlayerSaveDataDto save = Load();
            if (save.ClaimedAchievementIds.Contains(achievementId)) return false;

            save.ClaimedAchievementIds.Add(achievementId);
            save.Gold = Mathf.Max(0, save.Gold + Mathf.Max(0, rewardGold));
            save.Diamonds = Mathf.Max(0, save.Diamonds + Mathf.Max(0, rewardDiamonds));
            save.WheelFreeSpins = Mathf.Max(0, save.WheelFreeSpins + Mathf.Max(0, bonusSpins));

            if (!string.IsNullOrEmpty(titleReward))
            {
                if (!save.UnlockedTitles.Contains(titleReward))
                {
                    save.UnlockedTitles.Add(titleReward);
                }
                if (string.IsNullOrEmpty(save.EquippedTitle))
                {
                    save.EquippedTitle = titleReward;
                    save.ActiveTitle = titleReward;
                }
            }

            PlayerCurrencyStore.SetCurrency(save.Gold, save.Diamonds);
            Save(save);
            return true;
        }

        private static void AddInventoryItemInternal(PlayerSaveDataDto save, string itemId, InventoryItemKind kind, string displayName, string description, int quantity)
        {
            if (save == null || string.IsNullOrEmpty(itemId) || quantity <= 0) return;
            if (save.InventoryItems == null) save.InventoryItems = new System.Collections.Generic.List<InventoryItemEntryDto>();

            for (int i = 0; i < save.InventoryItems.Count; i++)
            {
                InventoryItemEntryDto existing = save.InventoryItems[i];
                if (existing != null && string.Equals(existing.ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    existing.Quantity += quantity;
                    if (!string.IsNullOrEmpty(displayName)) existing.DisplayName = displayName;
                    if (!string.IsNullOrEmpty(description)) existing.Description = description;
                    return;
                }
            }

            save.InventoryItems.Add(new InventoryItemEntryDto
            {
                ItemId = itemId,
                Kind = kind,
                DisplayName = displayName,
                Description = description,
                Quantity = quantity
            });
        }

        public static void ChooseAct3Branch(Act3BranchKind branch)
        {
            PlayerSaveDataDto save = Load();
            save.Act3BranchChoice = branch;
            if (branch == Act3BranchKind.AllyWithAshKin)
            {
                save.UnlockedGoblinKingAlly = true;
                if (!save.UnlockedHeroIds.Contains("GoblinKingAlly"))
                {
                    save.UnlockedHeroIds.Add("GoblinKingAlly");
                }
            }
            Save(save);
        }

        public static void RecordPuzzleSolved(string puzzleId)
        {
            if (string.IsNullOrEmpty(puzzleId)) return;
            PlayerSaveDataDto save = Load();
            if (!save.SolvedPuzzleIds.Contains(puzzleId))
            {
                save.SolvedPuzzleIds.Add(puzzleId);
                save.HintTokens += 1;
                Save(save);
            }
        }

        public static void RecordTowerFloorCleared(int floorNumber, int rewardGold, int rewardDiamonds, bool completedFullTower)
        {
            PlayerSaveDataDto save = Load();
            int clampedFloor = Mathf.Clamp(floorNumber, 0, TowerAndRelicCatalog.MaxFloors);
            if (clampedFloor > save.BestTowerFloorCleared)
            {
                save.BestTowerFloorCleared = clampedFloor;
            }
            if (completedFullTower)
            {
                save.TotalTowerClears += 1;
            }

            save.Gold = Mathf.Max(0, save.Gold + Mathf.Max(0, rewardGold));
            save.Diamonds = Mathf.Max(0, save.Diamonds + Mathf.Max(0, rewardDiamonds));
            PlayerCurrencyStore.SetCurrency(save.Gold, save.Diamonds);
            Save(save);
        }

        public static void ResetSaveForDebug()
        {
            cachedSave = CreateFreshDefault();
            Save(cachedSave);
            PlayerCurrencyStore.SetCurrency(cachedSave.Gold, cachedSave.Diamonds);
        }

        private static PlayerSaveDataDto CreateFreshDefault()
        {
            PlayerSaveDataDto fresh = new PlayerSaveDataDto
            {
                PlayerId = Guid.NewGuid().ToString("N").Substring(0, 12),
                Username = "Chiến Binh Sunsworn",
                Gold = PlayerCurrencyStore.LoadGold(),
                Diamonds = PlayerCurrencyStore.LoadDiamonds(),
                HintTokens = 3,
                WheelFreeSpins = 2,
                ActiveTitle = "Tân Binh Sunsworn"
            };
            EnsureDefaults(fresh);
            return fresh;
        }

        private static void EnsureDefaults(PlayerSaveDataDto save)
        {
            if (string.IsNullOrEmpty(save.PlayerId))
            {
                save.PlayerId = Guid.NewGuid().ToString("N").Substring(0, 12);
            }
            if (string.IsNullOrEmpty(save.Username))
            {
                save.Username = "Chiến Binh Sunsworn";
            }
            if (save.UnlockedHeroIds == null || save.UnlockedHeroIds.Count == 0)
            {
                save.UnlockedHeroIds = new System.Collections.Generic.List<string> { "Paladin", "Sniper", "Assassin", "Mage", "MagmaGolem" };
            }
            if (save.UnlockedTacticalCardIds == null || save.UnlockedTacticalCardIds.Count == 0)
            {
                save.UnlockedTacticalCardIds = new System.Collections.Generic.List<string>
                {
                    "CARD_TACTICAL_SHIELD",
                    "CARD_TACTICAL_ATTACK_UP",
                    "CARD_TACTICAL_CLEANSE",
                    "CARD_TACTICAL_HEAL"
                };
            }
            if (save.UnlockedTitles == null || save.UnlockedTitles.Count == 0)
            {
                save.UnlockedTitles = new System.Collections.Generic.List<string> { "Tân Binh Sunsworn" };
            }
            if (save.EquippedTitle == null)
            {
                save.EquippedTitle = string.Empty;
            }
            if (save.ClaimedAchievementIds == null)
            {
                save.ClaimedAchievementIds = new System.Collections.Generic.List<string>();
            }
            if (save.TotalAdsWatched < 0)
            {
                save.TotalAdsWatched = 0;
            }
            if (save.ClearedStageIds == null) save.ClearedStageIds = new System.Collections.Generic.List<string>();
            if (save.SolvedPuzzleIds == null) save.SolvedPuzzleIds = new System.Collections.Generic.List<string>();
            if (save.UnlockedGoblinKingAlly && !save.UnlockedHeroIds.Contains("GoblinKingAlly"))
            {
                save.UnlockedHeroIds.Add("GoblinKingAlly");
            }
            if (save.InventoryItems == null)
            {
                save.InventoryItems = new System.Collections.Generic.List<InventoryItemEntryDto>();
            }
            if (string.IsNullOrEmpty(save.ShowcaseHeroId) || !save.UnlockedHeroIds.Contains(save.ShowcaseHeroId))
            {
                save.ShowcaseHeroId = save.UnlockedHeroIds.Count > 0 ? save.UnlockedHeroIds[0] : "Paladin";
            }
            if (save.SaveVersion < 2)
            {
                save.SaveVersion = 2;
                AddInventoryItemInternal(save, "CHEST_BRONZE", InventoryItemKind.BronzeChest, "Rương Đồng Tân Thủ",
                    "Quà chào mừng Kho Đồ: Chứa Vàng, Kim Cương & +1 Vé Gợi Ý.", 1);
            }
        }
    }
}
