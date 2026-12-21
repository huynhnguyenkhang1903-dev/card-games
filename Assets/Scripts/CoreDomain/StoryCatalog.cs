using System.Collections.Generic;

namespace Aurelia.Core
{
    public static class StoryCatalog
    {
        private static readonly List<StageDefinitionDto> stages = new List<StageDefinitionDto>();
        private static readonly List<PuzzleDefinitionDto> puzzles = new List<PuzzleDefinitionDto>();
        private static bool initialized;

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            BuildCampaignStages();
            BuildTacticalPuzzles();
        }

        public static List<StageDefinitionDto> GetAllStages()
        {
            EnsureInitialized();
            return stages;
        }

        public static StageDefinitionDto GetStage(string stageId)
        {
            EnsureInitialized();
            for (int i = 0; i < stages.Count; i++)
            {
                if (stages[i].StageId == stageId) return stages[i];
            }
            return stages.Count > 0 ? stages[0] : null;
        }

        public static List<PuzzleDefinitionDto> GetAllPuzzles()
        {
            EnsureInitialized();
            return puzzles;
        }

        public static PuzzleDefinitionDto GetPuzzle(string puzzleId)
        {
            EnsureInitialized();
            for (int i = 0; i < puzzles.Count; i++)
            {
                if (puzzles[i].PuzzleId == puzzleId) return puzzles[i];
            }
            return puzzles.Count > 0 ? puzzles[0] : null;
        }

        public static bool IsStageUnlocked(StageDefinitionDto stage, PlayerSaveDataDto save)
        {
            if (stage == null) return false;
            if (stage.RequiredBranch != Act3BranchKind.None && (save == null || save.Act3BranchChoice != stage.RequiredBranch))
            {
                return false;
            }
            if (string.IsNullOrEmpty(stage.PrerequisiteStageId)) return true;
            return save != null && save.ClearedStageIds != null && save.ClearedStageIds.Contains(stage.PrerequisiteStageId);
        }

        private static void BuildCampaignStages()
        {
            stages.Clear();

            // ACT 1 - STAGE 1
            stages.Add(new StageDefinitionDto
            {
                StageId = "STAGE_1",
                ActNumber = 1,
                StageTitle = "Ch.1-1: Tiền Đồn Tro Tàn",
                EnvironmentName = "Bình nguyên Tro Tàn",
                EnvironmentDescription = "Câu chuyện Chương 1: Đội Sunsworn nhận lệnh càn quét biên giới và phát hiện bí mật đầu tiên về tộc Ash-Kin.",
                HasFireEnvironment = false,
                RewardGold = 250,
                RewardDiamonds = 15,
                Enemies = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 1 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 2 }
                },
                PreBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Lệnh của Tổng Giám Mục Solarius: quét sạch đám Ash-Kin ngoài Tiền Đồn Tro Tàn trước khi mặt trời lặn." },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Khoan đã đội trưởng... Nhìn kỹ từ ống ngắm đi. Chúng không hề mang xe công thành hay đại bác." },
                    new DialogueLineDto { SpeakerId = "Goblin", SpeakerName = "Trinh Sát Ash-Kin", PortraitKey = "Goblin", Line = "Đừng bước qua ranh giới này! Sau lưng bọn ta là hầm trú ẩn của người già và trẻ nhỏ!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Quân lệnh là quân lệnh, nhưng cố giữ mức khống chế — hạ vũ khí chúng để tra hỏi điều gì đang xảy ra dưới lòng đất." }
                },
                PostBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "Assassin", SpeakerName = "Vesper (Assassin)", PortraitKey = "Assassin", Line = "Tôi vừa kiểm tra túi tên chỉ huy. Không hề có mật thư xâm lược — chỉ toàn danh sách lương thực và thuốc sưởi." },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Tại sao Giáo Hội bảo chúng ta rằng tộc Ash-Kin chuẩn bị đốt cháy kinh thành?" },
                    new DialogueLineDto { SpeakerId = "Mage", SpeakerName = "Ignis Vael (Mage)", PortraitKey = "Mage", Line = "Mặt đất dưới chân chúng ta đang đóng băng nhanh bất thường... Có thứ gì đó phía Aurelia đang hút cạn hơi ấm của vùng này." },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Tiến vào đường hầm địa đạo phía trước. Chúng ta cần tìm ra chân tướng trước khi quá muộn." }
                }
            });

            // ACT 1 - STAGE 2
            stages.Add(new StageDefinitionDto
            {
                StageId = "STAGE_2",
                ActNumber = 1,
                StageTitle = "Ch.1-2: Đường Hầm Địa Đạo",
                EnvironmentName = "Cửa Hang Đóng Băng",
                EnvironmentDescription = "Câu chuyện Chương 1: Golem Kael-04 đột ngột thức tỉnh ký ức bị phong ấn trong lòng hầm cổ đại.",
                HasFireEnvironment = false,
                RewardGold = 320,
                RewardDiamonds = 20,
                PrerequisiteStageId = "STAGE_1",
                Enemies = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_GUARD", Row = 0, Col = 1 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_SHAMAN", Row = 1, Col = 1 }
                },
                PreBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "Goblin", SpeakerName = "Vệ Binh Địa Đạo", PortraitKey = "Goblin", Line = "Cổng sương mù này dẫn thẳng tới mạch nham thạch nuôi sống bộ tộc! Ta thề không cho lính Giáo Hội bước qua!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Đội hình địch dồn hết về cột giữa và Thầy Cúng phía sau. Hãy chọc thủng một cánh để Đột kích hậu phương!" },
                    new DialogueLineDto { SpeakerId = "Assassin", SpeakerName = "Vesper (Assassin)", PortraitKey = "Assassin", Line = "Để tôi lo sườn phải. Chỉ cần dọn trống một ô Tiền tuyến là tôi có thể nhảy thẳng vào đội hình chúng." },
                    new DialogueLineDto { SpeakerId = "MagmaGolem", SpeakerName = "Kael-04 (Magma Golem)", PortraitKey = "MagmaGolem", Line = "[Lõi đá rền vang]... Kiến trúc hầm này... tại sao ta lại nhớ từng vết khắc trên bức tường kia?" }
                },
                PostBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "MagmaGolem", SpeakerName = "Kael-04 (Magma Golem)", PortraitKey = "MagmaGolem", Line = "[Âm thanh ký ức giải phong ấn]... Lò Thái Dương không phải thần thánh... Nó được dựng trên xác những người giữ lửa cổ đại!" },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Kael-04 vừa nói rõ từng chữ?! Giáo Hội luôn khẳng định Golem chỉ là giáp sắt vô tri do Solarius chế tạo!" },
                    new DialogueLineDto { SpeakerId = "Mage", SpeakerName = "Ignis Vael (Mage)", PortraitKey = "Mage", Line = "Nhìn dòng chữ cổ trên cổ nó kìa — 'Kael, Đội trưởng Hộ Vệ Sunsworn khóa thứ I'. Họ đã nhốt linh hồn chiến binh vào đá!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Nếu Kael-04 từng là người của chúng ta... thì thứ ở đáy Hầm Lửa phía dưới mới chính là lời giải đáp!" }
                }
            });

            // ACT 2 - STAGE 3
            stages.Add(new StageDefinitionDto
            {
                StageId = "STAGE_3",
                ActNumber = 2,
                StageTitle = "Ch.2-1: Cổng Hỏa Ngục",
                EnvironmentName = "Hầm lửa Rực cháy",
                EnvironmentDescription = "Câu chuyện Chương 2: Khám phá van hút sinh khí khổng lồ của Giáo Hội ngay bên trên Địa Tâm.",
                HasFireEnvironment = true,
                RewardGold = 420,
                RewardDiamonds = 25,
                PrerequisiteStageId = "STAGE_2",
                Enemies = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_GUARD", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_GUARD", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_SHAMAN", Row = 1, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_SHAMAN", Row = 1, Col = 2 }
                },
                PreBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "Mage", SpeakerName = "Ignis Vael (Mage)", PortraitKey = "Mage", Line = "Trời ơi... Những đường ống đồng khổng lồ trên trần hang chính là trận pháp hút nhiệt của Lò Thái Dương!" },
                    new DialogueLineDto { SpeakerId = "MagmaGolem", SpeakerName = "Kael-04 (Magma Golem)", PortraitKey = "MagmaGolem", Line = "Mạch lửa Địa Tâm đang gào thét. Đội quân Ash-Kin phía trước đang cố phá van hút để hang khỏi sập." },
                    new DialogueLineDto { SpeakerId = "Goblin", SpeakerName = "Thầy Cúng Tro Tàn", PortraitKey = "Goblin", Line = "Lũ người mang huy hiệu Sunsworn kia! Chính ống hút của các ngươi khiến quê hương ta hóa thành tro lạnh!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Cẩn thận hơi lửa bùng phát cuối mỗi lượt! Vượt qua cổng này, chúng ta sẽ nói chuyện trực tiếp với Vua Goblin." }
                },
                PostBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "Assassin", SpeakerName = "Vesper (Assassin)", PortraitKey = "Assassin", Line = "Cổng Hỏa Ngục đã tắt trận pháp khóa. Phía sau cánh cửa vàng là đại điện của Vua Krag'thar." },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Hãy nhìn dòng chữ khắc trên ấn chú ngực tất cả chúng ta — giống hệt hoa văn trên những ống hút năng lượng vừa rồi." },
                    new DialogueLineDto { SpeakerId = "Mage", SpeakerName = "Ignis Vael (Mage)", PortraitKey = "Mage", Line = "Ấn chú Sunsworn... chẳng lẽ không phải bùa hộ mệnh, mà là dây nối để Lò Thái Dương thu hồi ma lực từ chính chiến binh?!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Chỉ có Vua Krag'thar — kẻ nắm Mảnh Lõi Lửa cuối cùng — mới biết toàn bộ sự thật từ 10 năm trước." }
                }
            });

            // ACT 2 - STAGE 4 (BOSS GOBLIN KING + PLOT TWIST)
            stages.Add(new StageDefinitionDto
            {
                StageId = "STAGE_4",
                ActNumber = 2,
                StageTitle = "Ch.2-2: Điện Vua Goblin",
                EnvironmentName = "Hầm lửa Rực cháy",
                EnvironmentDescription = "Cao trào Chương 2: Đánh bại hoặc thức tỉnh sự thật cùng Vua Krag'thar để mở Ngã Rẽ Định Mệnh Chương 3!",
                HasFireEnvironment = true,
                RewardGold = 600,
                RewardDiamonds = 40,
                PrerequisiteStageId = "STAGE_3",
                Enemies = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 1 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "BOSS_GOBLIN_KING", Row = 1, Col = 1 }
                },
                PreBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "GoblinKing", SpeakerName = "Vua Krag'thar", PortraitKey = "GoblinKing", Line = "Lại thêm những con tốt mang ấn Sunsworn của Tổng Giám Mục Solarius à? Các ngươi thậm chí không biết dấu ấn trên tim mình là gì sao?" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Vua Krag'thar! Hãy giao nộp Mảnh Lõi Lửa và giải thích chuyện gì đã xảy ra với Đội Sunsworn 10 năm trước!" },
                    new DialogueLineDto { SpeakerId = "GoblinKing", SpeakerName = "Vua Krag'thar", PortraitKey = "GoblinKing", Line = "Muốn biết sự thật thì hãy sống sót qua ngọn giáo hoàng gia của ta trước đã! Hỡi cận vệ, bảo vệ Lõi Địa Tâm!" },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Cẩn thận khi hắn sang Phase 2! Hãy Đột kích chiếm ô trống sân địch để chặn hắn triệu hồi viện binh!" }
                },
                PostBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "GoblinKing", SpeakerName = "Vua Krag'thar", PortraitKey = "GoblinKing", Line = "Khụ... Khá lắm... Giờ thì nhìn thẳng vào Lõi Nhiệt đi — Kael-04, hãy chiếu lại ký ức đêm Nhật Thực 10 năm trước!" },
                    new DialogueLineDto { SpeakerId = "MagmaGolem", SpeakerName = "Kael-04 (Magma Golem)", PortraitKey = "MagmaGolem", Line = "[Mảnh ký ức hoàn chỉnh]: Aurelius... Solarius không hề dập tắt tai họa. Hắn ném hàng trăm chiến binh mang ấn Sunsworn vào Lò để duy trì ánh sáng giả tạo cho kinh thành!" },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Em trai tôi... Nó cũng vừa nhận ấn Sunsworn ở Giáo Hội tháng trước! Đội trưởng, chúng ta không thể đứng nhìn nữa!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Đã đến lúc quyết định vận mệnh của Aurelia: giao Lõi cho Giáo Hội để giữ sự yên ổn mong manh, hay liên minh với Vua Krag'thar lật đổ Solarius!" }
                }
            });

            // ACT 3A - CHURCH SUBMISSION BRANCH
            stages.Add(new StageDefinitionDto
            {
                StageId = "STAGE_5A",
                ActNumber = 3,
                StageTitle = "Ch.3A-1: Lò Thái Dương",
                EnvironmentName = "Bức Xạ Thái Dương",
                EnvironmentDescription = "Câu chuyện Nhánh 3A: Quay về Thánh Đường giao Mảnh Lõi Lửa và phát hiện âm mưu thanh trừng nhân chứng.",
                HasFireEnvironment = true,
                RewardGold = 700,
                RewardDiamonds = 50,
                PrerequisiteStageId = "STAGE_4",
                RequiredBranch = Act3BranchKind.SubmitToChurch,
                Enemies = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_GOBLIN_SHAMAN", Row = 1, Col = 1 }
                },
                PreBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Dù sự thật tàn khốc đến đâu, Lò Thái Dương là thứ duy nhất giữ hàng vạn dân thường Aurelia khỏi chết cóng." },
                    new DialogueLineDto { SpeakerId = "ENEMY_SUN_KNIGHT", SpeakerName = "Chỉ Huy Thánh Quang", PortraitKey = "ENEMY_SUN_KNIGHT", Line = "Lệnh tối mật của Tổng Giám Mục: những kẻ đã chạm vào Lõi Địa Tâm và biết bí mật Khắc Ấn — xử tử tại chỗ!" },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Khoan đã! Chúng tôi mang Mảnh Lõi về cho Giáo Hội cơ mà?! Tại sao chính Hiệp Sĩ Thánh Quang lại tấn công đồng đội?!" },
                    new DialogueLineDto { SpeakerId = "Assassin", SpeakerName = "Vesper (Assassin)", PortraitKey = "Assassin", Line = "Tỉnh lại đi Lyra! Với Solarius, kẻ sống sót biết sự thật còn nguy hiểm hơn cả tộc Ash-Kin!" }
                },
                PostBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "Mage", SpeakerName = "Ignis Vael (Mage)", PortraitKey = "Mage", Line = "Chết tiệt! Solarius vừa niêm phong cửa Nội Điện và hút toàn bộ Mảnh Lõi Lửa vào lò!" },
                    new DialogueLineDto { SpeakerId = "MagmaGolem", SpeakerName = "Kael-04 (Magma Golem)", PortraitKey = "MagmaGolem", Line = "Bức xạ Thái Dương đang bùng nổ... Mặt Trời Đói Khát đã thức tỉnh và bắt đầu đốt chính ấn chú trên tim chúng ta!" },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Chị em đồng đội ngoài kia cũng đang bị hút sinh khí! Phải vào trong đập vỡ lò trước khi toàn đội tan biến!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Ta đã từng mù quáng tin vào ngọn lửa giả dối này... Hôm nay ta sẽ tự tay dập tắt nó!" }
                }
            });

            stages.Add(new StageDefinitionDto
            {
                StageId = "STAGE_6A",
                ActNumber = 3,
                StageTitle = "Ch.3A-2: Mặt Trời Đói Khát",
                EnvironmentName = "Hỏa Ngục Thái Dương",
                EnvironmentDescription = "Hồi kết Nhánh 3A: Trận tử chiến phá hủy Hiện Thân Lò Thái Dương để giành lại sự sống.",
                HasFireEnvironment = true,
                RewardGold = 1200,
                RewardDiamonds = 100,
                PrerequisiteStageId = "STAGE_5A",
                RequiredBranch = Act3BranchKind.SubmitToChurch,
                Enemies = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "BOSS_HUNGRY_SUN", Row = 1, Col = 1 }
                },
                PreBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "BOSS_HUNGRY_SUN", SpeakerName = "Hiện Thân Mặt Trời Đói Khát", PortraitKey = "BOSS_HUNGRY_SUN", Line = "[Tiếng gầm Thái Dương]: HÃY HIẾN DÂNG ẤN CHÚ... ĐỂ KINH THÀNH AURELIA ĐƯỢC SÁNG MÃI MÃI..." },
                    new DialogueLineDto { SpeakerId = "Assassin", SpeakerName = "Vesper (Assassin)", PortraitKey = "Assassin", Line = "Không còn đường lùi! Nếu ấn chú phát sáng hết mức, linh hồn cả đội sẽ trở thành củi đốt tiếp theo!" },
                    new DialogueLineDto { SpeakerId = "Mage", SpeakerName = "Ignis Vael (Mage)", PortraitKey = "Mage", Line = "Tập trung toàn lực phá vỡ đội hình Hiệp Sĩ canh cửa rồi dồn sát thương vào Hiện Thân ở hàng sau!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Hãy chiến đấu trận cuối cùng này như những con người tự do, không còn là vật tế của ai nữa!" }
                },
                PostBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "Mage", SpeakerName = "Ignis Vael (Mage)", PortraitKey = "Mage", Line = "Lõi Thái Dương... vỡ vụn rồi! Những sợi xích ấn chú trên ngực tất cả chiến binh đều đã đứt gãy!" },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Bầu trời kinh thành cuối cùng cũng ngừng hút sinh lực... Nhưng nhìn xuống chân trời Tro Tàn kìa..." },
                    new DialogueLineDto { SpeakerId = "MagmaGolem", SpeakerName = "Kael-04 (Magma Golem)", PortraitKey = "MagmaGolem", Line = "Vì Mảnh Lõi Lửa đã bị thiêu rụi cùng Lò, mạch nhiệt lòng đất không còn đủ sức sưởi ấm vùng Ash-Kin nữa..." },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "[KẾT CỤC BI TRÁNG]: Nhân loại thoát khỏi lời nguyền hiến tế và bắt đầu học cách sống không cần ánh sáng cướp đoạt. Nhưng cái giá phải trả là sự lụi tàn của cả một nền văn minh dưới lòng đất..." }
                }
            });

            // ACT 3B - ASH-KIN ALLIANCE BRANCH
            stages.Add(new StageDefinitionDto
            {
                StageId = "STAGE_5B",
                ActNumber = 3,
                StageTitle = "Ch.3B-1: Cổng Thánh Đường Aurelia",
                EnvironmentName = "Bình Minh Phản Kháng",
                EnvironmentDescription = "Câu chuyện Nhánh 3B: Liên minh với Vua Krag'thar tiến công Thánh Đường lật đổ âm mưu Solarius.",
                HasFireEnvironment = false,
                RewardGold = 700,
                RewardDiamonds = 50,
                PrerequisiteStageId = "STAGE_4",
                RequiredBranch = Act3BranchKind.AllyWithAshKin,
                Enemies = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 1 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 2 }
                },
                PreBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "GoblinKing", SpeakerName = "Vua Krag'thar (Đồng Minh)", PortraitKey = "GoblinKingAlly", Line = "Ta giữ trọn lời thề! Hôm nay Vua Ash-Kin và Đội Sunsworn đứng chung một chiến tuyến đòi lại công lý!" },
                    new DialogueLineDto { SpeakerId = "ENEMY_SUN_KNIGHT", SpeakerName = "Cận Vệ Thánh Đường", PortraitKey = "ENEMY_SUN_KNIGHT", Line = "Kẻ phản bội Aurelius! Ngươi dám dẫn yêu quái lòng đất tấn công Thánh Đường Ánh Sáng?!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Ánh sáng thật sự không bao giờ được xây trên máu của dân lành và đồng đội! Toàn quân — phá cổng!" },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Vua Krag'thar ở tiền tuyến vừa hồi máu vừa kéo hỏa lực, còn cả đội hãy mở đường tiến thẳng vào đại điện!" }
                },
                PostBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "GoblinKing", SpeakerName = "Vua Krag'thar (Đồng Minh)", PortraitKey = "GoblinKingAlly", Line = "Phòng tuyến Thánh Quang sụp đổ rồi! Hơi ấm Địa Tâm đang cộng hưởng từ cánh cổng phía trong!" },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Em trai tôi và các tân binh bị giam giữ vừa được quân hậu cần giải thoát an toàn!" },
                    new DialogueLineDto { SpeakerId = "Assassin", SpeakerName = "Vesper (Assassin)", PortraitKey = "Assassin", Line = "Tổng Giám Mục Solarius đang đứng trên bệ Nhật Thực phía cuối đại sảnh — không còn cận vệ nào che chắn cho hắn nữa." },
                    new DialogueLineDto { SpeakerId = "Mage", SpeakerName = "Ignis Vael (Mage)", PortraitKey = "Mage", Line = "Nếu hạ gục Solarius mà không phá vỡ Lõi Nhiệt, ta có thể đưa toàn bộ nguồn lửa trở về Địa Tâm nguyên vẹn!" }
                }
            });

            stages.Add(new StageDefinitionDto
            {
                StageId = "STAGE_6B",
                ActNumber = 3,
                StageTitle = "Ch.3B-2: Tổng Giám Mục Solarius",
                EnvironmentName = "Thánh Điện Nhật Thực",
                EnvironmentDescription = "Hồi kết Nhánh 3B (True Ending): Đánh bại Tổng Giám Mục Solarius và trả Lõi Nhiệt về Địa Tâm.",
                HasFireEnvironment = true,
                RewardGold = 1500,
                RewardDiamonds = 120,
                PrerequisiteStageId = "STAGE_5B",
                RequiredBranch = Act3BranchKind.AllyWithAshKin,
                Enemies = new List<StageEnemySpawnDto>
                {
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 0 },
                    new StageEnemySpawnDto { EnemyId = "ENEMY_SUN_KNIGHT", Row = 0, Col = 2 },
                    new StageEnemySpawnDto { EnemyId = "BOSS_SOLARIUS", Row = 1, Col = 1 }
                },
                PreBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "BOSS_SOLARIUS", SpeakerName = "Tổng Giám Mục Solarius", PortraitKey = "BOSS_SOLARIUS", Line = "Lũ ngu xuẩn! Không có Lò Thái Dương của ta, mùa đông vĩnh cửu sẽ nuốt chửng cả Aurelia!" },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "Lòng đất vẫn luôn chia sẻ hơi ấm tự nhiên suốt hàng ngàn năm cho đến khi ngươi khóa chặt Địa Tâm bằng chiến tranh!" },
                    new DialogueLineDto { SpeakerId = "GoblinKing", SpeakerName = "Vua Krag'thar (Đồng Minh)", PortraitKey = "GoblinKingAlly", Line = "Mười năm bị giam cầm dưới tro lạnh — hôm nay cả hai tộc sẽ đòi lại món nợ máu này từ chính tay ngươi!" },
                    new DialogueLineDto { SpeakerId = "MagmaGolem", SpeakerName = "Kael-04 (Magma Golem)", PortraitKey = "MagmaGolem", Line = "Vì những chiến binh Sunsworn đã ngã xuống 10 năm trước — toàn đội tổng tiến công!" }
                },
                PostBattleDialogue = new List<DialogueLineDto>
                {
                    new DialogueLineDto { SpeakerId = "BOSS_SOLARIUS", SpeakerName = "Tổng Giám Mục Solarius", PortraitKey = "BOSS_SOLARIUS", Line = "Không thể nào... Ngọn lửa Thái Dương đang rời bỏ ta... Các ngươi sẽ chìm trong bóng tối..." },
                    new DialogueLineDto { SpeakerId = "Mage", SpeakerName = "Ignis Vael (Mage)", PortraitKey = "Mage", Line = "Nghi thức hoàn tất! Mảnh Lõi Nhiệt đã hạ xuống giếng Địa Tâm — luồng hơi ấm tự nhiên đang lan tỏa khắp cả mặt đất lẫn hầm sâu!" },
                    new DialogueLineDto { SpeakerId = "GoblinKing", SpeakerName = "Vua Krag'thar (Đồng Minh)", PortraitKey = "GoblinKingAlly", Line = "Lần đầu tiên sau một thập kỷ, bầu trời Aurelia và Tro Tàn cùng đón một bình minh thật sự!" },
                    new DialogueLineDto { SpeakerId = "Sniper", SpeakerName = "Lyra (Sniper)", PortraitKey = "Sniper", Line = "Ấn chú trên ngực tất cả chúng ta đã tan biến thành tro bụi — không còn ai là vật tế nữa." },
                    new DialogueLineDto { SpeakerId = "Paladin", SpeakerName = "Ser Aurelius (Paladin)", PortraitKey = "Paladin", Line = "[KẾT CỤC TÁI SINH — TRUE ENDING]: Liên minh Sunsworn & Ash-Kin chính thức được khắc lên bia đá Thánh Đường, mở ra kỷ nguyên hòa bình vĩnh viễn cho cả hai thế giới!" }
                }
            });
        }

        private static void BuildTacticalPuzzles()
        {
            puzzles.Clear();

            // Puzzle 1: Pierce through frontline
            puzzles.Add(new PuzzleDefinitionDto
            {
                PuzzleId = "PUZZLE_1",
                Title = "Cờ Thế 1: Xuyên Tâm Phá Khiên",
                ObjectiveHint = "Dùng đúng 4 AP tiêu diệt cả 2 quái trên cùng 1 cột trong 1 lượt.",
                MaxTurns = 1,
                OverrideStartingAP = 4,
                Units = new List<UnitSetupSlotDto>
                {
                    CreateHeroSlot("P1_SNIPER", "Sniper", TeamSide.Player, TeamSide.Player, 1, 0),
                    CreateCustomEnemySlot("E1_FRONT", "ENEMY_GOBLIN_GUARD", "Vệ Binh Giáp", 0, 0, 160, 30, false),
                    CreateCustomEnemySlot("E1_BACK", "ENEMY_GOBLIN", "Trinh Sát Ẩn", 1, 0, 120, 10, false)
                }
            });

            // Puzzle 2: Cross-Grid Invasion (+25% Flank + 30 Armor Pen)
            puzzles.Add(new PuzzleDefinitionDto
            {
                PuzzleId = "PUZZLE_2",
                Title = "Cờ Thế 2: Đột Kích Đánh Sườn",
                ObjectiveHint = "Chỉ có 2 AP! Đánh thường tại chỗ sẽ thiếu 2 sát thương — hãy Đột kích sang sân địch rồi tung nhát chém!",
                MaxTurns = 1,
                OverrideStartingAP = 2,
                Units = new List<UnitSetupSlotDto>
                {
                    CreateHeroSlot("P2_ASSASSIN", "Assassin", TeamSide.Player, TeamSide.Player, 0, 1),
                    CreateCustomEnemySlot("E2_TARGET", "ENEMY_GOBLIN_GUARD", "Hộ Vệ Độc Cô", 1, 1, 112, 55, false)
                }
            });

            // Puzzle 3: DoT + Detonate Combo obeying 1 skill per hero per turn
            puzzles.Add(new PuzzleDefinitionDto
            {
                PuzzleId = "PUZZLE_3",
                Title = "Cờ Thế 3: Kích Nổ DoT Liên Hoàn",
                ObjectiveHint = "Mỗi tướng chỉ dùng tối đa 1 skill/lượt! Dùng Pháp Sư đánh thường (2 AP) gắn Thiêu Đốt trước, rồi Sát Thủ tung Tuyệt Kỹ Kích Nổ DoT (4 AP)!",
                MaxTurns = 1,
                OverrideStartingAP = 6,
                Units = new List<UnitSetupSlotDto>
                {
                    CreateHeroSlot("P3_ASSASSIN", "Assassin", TeamSide.Player, TeamSide.Player, 0, 0),
                    CreateHeroSlot("P3_MAGE", "Mage", TeamSide.Player, TeamSide.Player, 1, 0),
                    CreateCustomEnemySlot("E3_TANK", "ENEMY_GOBLIN_GUARD", "Khiên Sắt", 0, 0, 205, 40, false)
                },
                TacticalCardIds = new List<string> { "CARD_TACTICAL_ATTACK_UP" }
            });

            // Puzzle 4: Blast Redirect (Invasion friendly fire) or Force Pull + Blast
            puzzles.Add(new PuzzleDefinitionDto
            {
                PuzzleId = "PUZZLE_4",
                Title = "Cờ Thế 4: Hấp Dẫn Nham Thạch",
                ObjectiveHint = "Kéo quái hàng sau lên rồi kết hợp Sóng Xung Kích dọn cả 2 mục tiêu trong 1 lượt (5 AP).",
                MaxTurns = 1,
                OverrideStartingAP = 5,
                Units = new List<UnitSetupSlotDto>
                {
                    CreateHeroSlot("P4_GOLEM", "MagmaGolem", TeamSide.Player, TeamSide.Player, 0, 1),
                    CreateHeroSlot("P4_PALADIN", "Paladin", TeamSide.Player, TeamSide.Player, 0, 0),
                    CreateCustomEnemySlot("E4_BACK", "ENEMY_GOBLIN_SHAMAN", "Pháp Sư Trốn", 1, 1, 33, 10, false),
                    CreateCustomEnemySlot("E4_SIDE", "ENEMY_GOBLIN", "Lính Cạnh", 0, 2, 20, 10, false)
                }
            });

            // Puzzle 5: Sniper Free Step + Invasion + Paladin Buff
            puzzles.Add(new PuzzleDefinitionDto
            {
                PuzzleId = "PUZZLE_5",
                Title = "Cờ Thế 5: Khinh Linh Đoạt Mạng",
                ObjectiveHint = "Tận dụng Bước Chân Khinh Linh (0 AP) Đột kích sân địch lấy +25% sát thương sườn với đúng 2 AP!",
                MaxTurns = 1,
                OverrideStartingAP = 2,
                Units = new List<UnitSetupSlotDto>
                {
                    CreateHeroSlot("P5_SNIPER", "Sniper", TeamSide.Player, TeamSide.Player, 1, 0),
                    CreateCustomEnemySlot("E5_ELITE", "ENEMY_GOBLIN_SHAMAN", "Thủ Lĩnh Tro Tàn", 1, 2, 165, 10, false)
                }
            });
        }

        public static UnitSetupSlotDto CreateHeroSlot(string unitId, string heroId, TeamSide ownerSide, TeamSide boardSide, int row, int col)
        {
            HeroDefinition def = GameCatalog.GetHero(heroId);
            return new UnitSetupSlotDto
            {
                UnitId = unitId,
                TemplateId = heroId,
                UnitName = def != null ? def.HeroName : heroId,
                OwnerSide = ownerSide,
                BoardSide = boardSide,
                Row = row,
                Col = col,
                IsBoss = false,
                MaxHP = def != null ? def.BaseHP : 1000,
                CurrentHP = def != null ? def.BaseHP : 1000,
                ATK = def != null ? def.BaseATK : 50,
                DEF = def != null ? def.BaseDEF : 20,
                APContribution = def != null ? def.APContribution : 2,
                IgnoreFrontlineLock = def != null && def.IgnoreFrontlineLock,
                PassiveId = def != null ? def.PassiveId : string.Empty,
                CardIds = def != null ? new List<string>(def.CardIds) : new List<string>()
            };
        }

        public static UnitSetupSlotDto CreateCustomEnemySlot(string unitId, string templateId, string name, int row, int col, int hp, int defStat, bool isBoss)
        {
            EnemyDefinition def = GameCatalog.GetEnemy(templateId);
            return new UnitSetupSlotDto
            {
                UnitId = unitId,
                TemplateId = templateId,
                UnitName = name,
                OwnerSide = TeamSide.Enemy,
                BoardSide = TeamSide.Enemy,
                Row = row,
                Col = col,
                IsBoss = isBoss,
                MaxHP = hp,
                CurrentHP = hp,
                ATK = def != null ? def.BaseATK : 40,
                DEF = defStat,
                APContribution = 0,
                IgnoreFrontlineLock = def != null && def.IgnoreFrontlineLock
            };
        }
    }
}
