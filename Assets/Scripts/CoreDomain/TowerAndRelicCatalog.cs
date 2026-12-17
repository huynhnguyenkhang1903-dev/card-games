using System;
using System.Collections.Generic;

namespace Aurelia.Core
{
    [Serializable]
    public class RelicDefinitionDto
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string CategoryTag = string.Empty;
        public string Description = string.Empty;
    }

    [Serializable]
    public class TowerFloorDefinitionDto
    {
        public int FloorNumber;
        public string StageId = string.Empty;
        public string Title = string.Empty;
        public string Subtitle = string.Empty;
        public List<StageEnemySpawnDto> EnemySpawns = new List<StageEnemySpawnDto>();
        public List<GridCoordDto> InitialEnemyLavaCells = new List<GridCoordDto>();
        public int RewardGold;
        public int RewardDiamonds;
        public bool IsBossFloor;
    }

    /// <summary>
    /// Danh mục thuần C# cho Chế độ Leo Tháp 5 Tầng và 12 Di Vật Phá Luật (Aurelia.Core, noEngineReferences).
    /// </summary>
    public static class TowerAndRelicCatalog
    {
        public const int MaxFloors = 5;

        public const string RelicInvaderMomentum = "RELIC_INVADER_MOMENTUM";
        public const string RelicFreeFootwork = "RELIC_FREE_FOOTWORK";
        public const string RelicWallCrusher = "RELIC_WALL_CRUSHER";
        public const string RelicLavaSpreader = "RELIC_LAVA_SPREADER";
        public const string RelicHolyBastion = "RELIC_HOLY_BASTION";
        public const string RelicToxicCatalyst = "RELIC_TOXIC_CATALYST";
        public const string RelicPinpointExecution = "RELIC_PINPOINT_EXECUTION";
        public const string RelicFlankLeech = "RELIC_FLANK_LEECH";
        public const string RelicApOverdrive = "RELIC_AP_OVERDRIVE";
        public const string RelicExecutionChain = "RELIC_EXECUTION_CHAIN";
        public const string RelicFirstStrike = "RELIC_FIRST_STRIKE";
        public const string RelicMartyrNova = "RELIC_MARTYR_NOVA";

        private static readonly List<RelicDefinitionDto> relics = new List<RelicDefinitionDto>();
        private static readonly Dictionary<string, RelicDefinitionDto> relicById = new Dictionary<string, RelicDefinitionDto>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<TowerFloorDefinitionDto> floors = new List<TowerFloorDefinitionDto>();
        private static bool initialized;

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            BuildRelics();
            BuildTowerFloors();
        }

        public static List<RelicDefinitionDto> GetAllRelics()
        {
            EnsureInitialized();
            return relics;
        }

        public static RelicDefinitionDto GetRelic(string relicId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(relicId)) return null;
            return relicById.TryGetValue(relicId, out RelicDefinitionDto def) ? def : null;
        }

        public static List<TowerFloorDefinitionDto> GetAllTowerFloors()
        {
            EnsureInitialized();
            return floors;
        }

        public static TowerFloorDefinitionDto GetTowerFloor(int floorNumber)
        {
            EnsureInitialized();
            for (int i = 0; i < floors.Count; i++)
            {
                if (floors[i].FloorNumber == floorNumber) return floors[i];
            }
            return null;
        }

        public static TowerFloorDefinitionDto GetTowerFloorByStageId(string stageId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(stageId)) return null;
            for (int i = 0; i < floors.Count; i++)
            {
                if (string.Equals(floors[i].StageId, stageId, StringComparison.OrdinalIgnoreCase))
                {
                    return floors[i];
                }
            }
            return null;
        }

        public static List<RelicDefinitionDto> RollRelicChoices(int floorNumber, List<string> ownedRelics, int seed, int count = 3)
        {
            EnsureInitialized();
            List<RelicDefinitionDto> pool = new List<RelicDefinitionDto>();
            for (int i = 0; i < relics.Count; i++)
            {
                RelicDefinitionDto r = relics[i];
                if (!ContainsIgnoreCase(ownedRelics, r.Id))
                {
                    pool.Add(r);
                }
            }

            if (pool.Count == 0 || count <= 0)
            {
                return new List<RelicDefinitionDto>();
            }

            int mixedSeed = unchecked(seed * 31 + floorNumber * 7919 + 17);
            Random rng = new Random(mixedSeed);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int swapIdx = rng.Next(0, i + 1);
                RelicDefinitionDto tmp = pool[i];
                pool[i] = pool[swapIdx];
                pool[swapIdx] = tmp;
            }

            int take = Math.Min(count, pool.Count);
            List<RelicDefinitionDto> result = new List<RelicDefinitionDto>(take);
            for (int i = 0; i < take; i++)
            {
                result.Add(pool[i]);
            }
            return result;
        }

        private static bool ContainsIgnoreCase(List<string> list, string target)
        {
            if (list == null || string.IsNullOrEmpty(target)) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static void AddRelic(RelicDefinitionDto def)
        {
            relics.Add(def);
            relicById[def.Id] = def;
        }

        private static void BuildRelics()
        {
            relics.Clear();
            relicById.Clear();

            AddRelic(new RelicDefinitionDto
            {
                Id = RelicInvaderMomentum,
                Name = "Chiến Hài Đột Kích",
                CategoryTag = "[ĐỘT KÍCH]",
                Description = "Lần đầu mỗi lượt 1 tướng nhảy Đột kích sân địch, hồi ngay +1 AP."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicFreeFootwork,
                Name = "Bộ Pháp Thần Tốc",
                CategoryTag = "[CƠ ĐỘNG]",
                Description = "Mọi tướng phe ta đều được 1 lần Di chuyển hoặc Đột kích miễn phí (0 AP) mỗi lượt."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicWallCrusher,
                Name = "Găng Tay Phá Tường",
                CategoryTag = "[VA CHẠM]",
                Description = "Sát thương Va chạm Đẩy/Kéo tăng thêm +50 sát thương chuẩn (tổng 110)."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicLavaSpreader,
                Name = "Nhẫn Dung Nham",
                CategoryTag = "[ĐỊA HÌNH]",
                Description = "Đầu mỗi lượt phe ta, tự tạo 1 Ô Dung Nham (2 lượt) dưới chân 1 kẻ địch ngẫu nhiên còn sống."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicHolyBastion,
                Name = "Thánh Ấn Bảo Hộ",
                CategoryTag = "[ĐỊA HÌNH]",
                Description = "Đầu trận đặt sẵn 1 Ô Thánh Quang (3 lượt) tại Tiền tuyến giữa (0,1) phe ta; Ô Thánh Quang hồi gấp đôi Khiên đầu lượt (+60 Shield)."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicToxicCatalyst,
                Name = "Lọ Độc Hỏa",
                CategoryTag = "[NGUYÊN TỐ]",
                Description = "Phản ứng Nổ Khí Độc (Poison + Burn) gây thêm +35 sát thương chuẩn lên mục tiêu chính và +20 lan kề."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicPinpointExecution,
                Name = "Mũi Tên Thẩm Phán",
                CategoryTag = "[NGUYÊN TỐ]",
                Description = "Phản ứng Đóng Đinh (Root + Sniper) nâng thành +60% sát thương và bỏ qua 80% DEF."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicFlankLeech,
                Name = "Dao Găm Hút Huyết",
                CategoryTag = "[ĐỘT KÍCH]",
                Description = "Tướng đang Đột kích sân địch mỗi khi gây sát thương kỹ năng tự hồi +35 HP."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicApOverdrive,
                Name = "Lõi Năng Lượng Cổ",
                CategoryTag = "[NĂNG LƯỢNG]",
                Description = "Đầu mỗi lượt phe ta được cộng thêm +1 AP cố định."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicExecutionChain,
                Name = "Huy Hiệu Truy Sát",
                CategoryTag = "[KẾT LIỄU]",
                Description = "Mỗi khi phe ta hạ gục 1 kẻ địch, hồi ngay +1 AP và toàn đội phe ta nhận +25 Shield."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicFirstStrike,
                Name = "Kiếm Tiên Phong",
                CategoryTag = "[TIÊN PHONG]",
                Description = "Đòn đánh gây sát thương đầu tiên của phe ta trong mỗi lượt tăng +30% sát thương."
            });
            AddRelic(new RelicDefinitionDto
            {
                Id = RelicMartyrNova,
                Name = "Trái Tim Tử Sĩ",
                CategoryTag = "[PHẢN ĐÒN]",
                Description = "Khi 1 tướng phe ta bị hạ gục, kích nổ APContribution x 35 thành sát thương chuẩn lên toàn bộ kẻ địch còn sống."
            });
        }

        private static void BuildTowerFloors()
        {
            floors.Clear();

            // Tầng 1: Tiền Đồn Bóng Đêm (3 quái cơ bản)
            floors.Add(new TowerFloorDefinitionDto
            {
                FloorNumber = 1,
                StageId = "TOWER_FLOOR_1",
                Title = "Tiền Đồn Bóng Đêm",
                Subtitle = "Tầng 1/5 — Khởi động chuỗi Leo Tháp với đội trinh sát tiền tuyến.",
                EnemySpawns = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 1 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 2 }
                },
                InitialEnemyLavaCells = new List<GridCoordDto>(),
                RewardGold = 180,
                RewardDiamonds = 10,
                IsBossFloor = false
            });

            // Tầng 2: Hẻm Núi Dung Nham (4 quái + sẵn 1 Ô Dung Nham khởi đầu)
            floors.Add(new TowerFloorDefinitionDto
            {
                FloorNumber = 2,
                StageId = "TOWER_FLOOR_2",
                Title = "Hẻm Núi Dung Nham",
                Subtitle = "Tầng 2/5 — Mặt sân địch có sẵn 1 Ô Dung Nham; đẩy địch vào lửa để tối ưu sát thương!",
                EnemySpawns = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_GUARD", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_GUARD", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_SHAMAN", Row = 1, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_SHAMAN", Row = 1, Col = 2 }
                },
                InitialEnemyLavaCells = new List<GridCoordDto>
                {
                    new GridCoordDto(0, 1)
                },
                RewardGold = 240,
                RewardDiamonds = 15,
                IsBossFloor = false
            });

            // Tầng 3: Pháo Đài Cận Vệ (5 quái tinh nhuệ Chương 2)
            floors.Add(new TowerFloorDefinitionDto
            {
                FloorNumber = 3,
                StageId = "TOWER_FLOOR_3",
                Title = "Pháo Đài Cận Vệ",
                Subtitle = "Tầng 3/5 — Đội hình cận vệ giáp dày kết hợp Thầy Cúng hậu phương.",
                EnemySpawns = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_GUARD", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 1 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_GUARD", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_SHAMAN", Row = 1, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_SHAMAN", Row = 1, Col = 2 }
                },
                InitialEnemyLavaCells = new List<GridCoordDto>(),
                RewardGold = 320,
                RewardDiamonds = 20,
                IsBossFloor = false
            });

            // Tầng 4: Ngai Vàng Vua Goblin (Boss Vua Goblin 2 Phase + 3 Goblin cận vệ)
            floors.Add(new TowerFloorDefinitionDto
            {
                FloorNumber = 4,
                StageId = "TOWER_FLOOR_4",
                Title = "Ngai Vàng Vua Goblin",
                Subtitle = "Tầng 4/5 (BOSS) — Vua Krag'thar 2 Phase cùng 3 hộ vệ Ash-Kin!",
                EnemySpawns = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_GUARD", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 1 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_GUARD", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "BOSS_GOBLIN_KING", Row = 1, Col = 1 }
                },
                InitialEnemyLavaCells = new List<GridCoordDto>(),
                RewardGold = 450,
                RewardDiamonds = 35,
                IsBossFloor = true
            });

            // Tầng 5: Đỉnh Tháp Nhật Thực (Boss cuối Chương 3 + hộ vệ tinh nhuệ)
            floors.Add(new TowerFloorDefinitionDto
            {
                FloorNumber = 5,
                StageId = "TOWER_FLOOR_5",
                Title = "Đỉnh Tháp Nhật Thực",
                Subtitle = "Tầng 5/5 (BOSS CUỐI) — Tổng Giám Mục Solarius 2 Phase & Hiệp Sĩ Thánh Quang!",
                EnemySpawns = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_SHAMAN", Row = 1, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "BOSS_SOLARIUS", Row = 1, Col = 1 }
                },
                InitialEnemyLavaCells = new List<GridCoordDto>
                {
                    new GridCoordDto(0, 1)
                },
                RewardGold = 700,
                RewardDiamonds = 80,
                IsBossFloor = true
            });
        }
    }
}
