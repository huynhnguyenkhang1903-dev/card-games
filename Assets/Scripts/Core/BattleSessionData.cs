using System;
using System.Collections.Generic;
using Aurelia.Core;
using Aurelia.UnityClient;
using UnityEngine;

[Serializable]
public struct EnemySpawnData
{
    public EnemyStats Stats;
    public int Row;
    public int Column;

    public EnemySpawnData(EnemyStats stats, int row, int column)
    {
        Stats = stats;
        Row = row;
        Column = column;
    }
}

public static class BattleSessionData
{
    public const int Rows = 2; // 0 = Frontline (Tiền tuyến), 1 = Backline (Hậu phương)
    public const int Cols = 3; // Cột 0, 1, 2
    public const int MaxDeployedHeroes = 4;
    public const int MaxTacticalCards = 4;

    public const string Stage1Name = "Ch.1-1: Tiền Đồn Tro Tàn";
    public const string Stage1EnvName = "Bình nguyên Tro Tàn";
    public const string Stage1EnvDesc = "Không có hiệu ứng môi trường. Hãy tận dụng Khóa Tiền Tuyến và Đột kích sân địch.";

    public const string Stage2Name = "Ch.2-2: Điện Vua Goblin";
    public const string Stage2EnvName = "Hầm lửa Rực cháy";
    public const string Stage2EnvDesc = "Cuối lượt gắn 1 tầng Thiêu đốt (Burn) ngẫu nhiên lên đơn vị trên sân.";

    public static int StageIndex = 0;
    public static string StageName = Stage1Name;
    public static string EnvironmentEffectName = Stage1EnvName;
    public static string EnvironmentEffectDescription = Stage1EnvDesc;

    // Extended Campaign / Puzzle / Photon PvP Session State
    public static GameModeKind CurrentGameMode = GameModeKind.Campaign;
    public static string CurrentStageId = "STAGE_1";
    public static string CurrentPuzzleId = string.Empty;
    public static PuzzleDefinitionDto ActivePuzzle = null;
    public static TeamSide LocalPvpSide = TeamSide.Player;
    public static PvpFaction LocalPvpFaction = PvpFaction.Light;
    public static PvpFaction OpponentPvpFaction = PvpFaction.Shadow;
    public static bool IsLightAndShadowMatch = false;
    public static bool IsPvpBotMatch = false;
    public static string PvpRoomCode = string.Empty;
    public static string PvpOpponentName = string.Empty;
    public static string PvpOpponentTitle = string.Empty;
    public static BattleStartConfigDto PvpStartConfig = null;
    public static BattleSnapshotDto PvpInitialSnapshot = null;
    public static bool IncludeGoblinKingAlly = false;

    public static CharacterStats[,] PlayerGridStats = new CharacterStats[Rows, Cols];
    public static List<CardData> SelectedTacticalCards = new List<CardData>();
    public static List<EnemySpawnData> EnemySpawns = new List<EnemySpawnData>();
    public static List<string> ActiveRelicIds = new List<string>();

    // Tower 5-Floor Roguelite Session State
    public static bool IsTowerRunActive = false;
    public static int CurrentTowerFloor = 1;
    public static List<string> ActiveTowerRelicIds = new List<string>();
    public static int TowerRunSeed = 1337;

    public static BattleRulesConfig CreateRulesForMode(GameModeKind mode)
    {
        return mode == GameModeKind.Puzzle
            ? BattleRulesConfig.CreateClassic()
            : BattleRulesConfig.CreateEnhanced();
    }

    public static BattleStartConfigDto CreateBattleStartConfig(string matchId, int matchSeed, GameModeKind mode, string stageId)
    {
        BattleStartConfigDto cfg = new BattleStartConfigDto
        {
            MatchId = matchId ?? string.Empty,
            MatchSeed = matchSeed,
            GameMode = mode,
            StageId = string.IsNullOrEmpty(stageId) ? "STAGE_1" : stageId,
            Rules = CreateRulesForMode(mode)
        };
        if (mode == GameModeKind.Tower)
        {
            if (ActiveTowerRelicIds != null && ActiveTowerRelicIds.Count > 0)
            {
                cfg.ActiveRelicIds.AddRange(ActiveTowerRelicIds);
            }
            else if (ActiveRelicIds != null && ActiveRelicIds.Count > 0)
            {
                cfg.ActiveRelicIds.AddRange(ActiveRelicIds);
            }

            TowerFloorDefinitionDto floor = TowerAndRelicCatalog.GetTowerFloor(CurrentTowerFloor);
            if (floor != null && floor.InitialEnemyLavaCells != null)
            {
                for (int i = 0; i < floor.InitialEnemyLavaCells.Count; i++)
                {
                    GridCoordDto c = floor.InitialEnemyLavaCells[i];
                    if (c != null)
                    {
                        cfg.InitialEnemyLavaCells.Add(new GridCoordDto(c.Row, c.Col));
                    }
                }
            }
        }
        else if (mode != GameModeKind.Puzzle && ActiveRelicIds != null && ActiveRelicIds.Count > 0)
        {
            cfg.ActiveRelicIds.AddRange(ActiveRelicIds);
        }
        return cfg;
    }

    public static void StartNewTowerRun()
    {
        ResetToDefault();
        IsTowerRunActive = true;
        CurrentTowerFloor = 1;
        ActiveTowerRelicIds.Clear();
        ActiveRelicIds.Clear();
        TowerRunSeed = Environment.TickCount ^ Guid.NewGuid().GetHashCode();
        CurrentGameMode = GameModeKind.Tower;
        ConfigureTowerFloorBattle(1);
    }

    public static void RestartTowerRunKeepingFormation()
    {
        IsTowerRunActive = true;
        CurrentTowerFloor = 1;
        ActiveTowerRelicIds.Clear();
        ActiveRelicIds.Clear();
        TowerRunSeed = Environment.TickCount ^ Guid.NewGuid().GetHashCode();
        CurrentGameMode = GameModeKind.Tower;
        ConfigureTowerFloorBattle(1);
    }

    public static void ConfigureTowerFloorBattle(int floorNumber)
    {
        int clampedFloor = Mathf.Clamp(floorNumber, 1, TowerAndRelicCatalog.MaxFloors);
        TowerFloorDefinitionDto floor = TowerAndRelicCatalog.GetTowerFloor(clampedFloor);
        if (floor == null) return;

        IsTowerRunActive = true;
        CurrentTowerFloor = clampedFloor;
        CurrentGameMode = GameModeKind.Tower;
        CurrentStageId = floor.StageId;
        CurrentPuzzleId = string.Empty;
        ActivePuzzle = null;
        ClearPhotonPvpSession();

        StageIndex = (floor.IsBossFloor || (floor.InitialEnemyLavaCells != null && floor.InitialEnemyLavaCells.Count > 0)) ? 1 : 0;
        StageName = $"LEO THÁP - TẦNG {floor.FloorNumber}/{TowerAndRelicCatalog.MaxFloors}: {floor.Title}";
        EnvironmentEffectName = floor.Subtitle;
        EnvironmentEffectDescription = (floor.InitialEnemyLavaCells != null && floor.InitialEnemyLavaCells.Count > 0)
            ? "Sân địch có sẵn Ô Dung Nham khởi đầu. Tận dụng Di Vật Phá Luật & Đột kích!"
            : "Vượt tầng để chọn 1 trong 3 Di Vật Phá Luật và tiến lên đỉnh Tháp!";

        ActiveRelicIds.Clear();
        if (ActiveTowerRelicIds != null && ActiveTowerRelicIds.Count > 0)
        {
            ActiveRelicIds.AddRange(ActiveTowerRelicIds);
        }

        EnemySpawns.Clear();
        if (floor.EnemySpawns != null)
        {
            EnemyStats goblinFallback = AssetLookupBridge.GetEnemy("ENEMY_GOBLIN");
            EnemyStats bossFallback = AssetLookupBridge.GetEnemy("BOSS_GOBLIN_KING");
            for (int i = 0; i < floor.EnemySpawns.Count; i++)
            {
                StageEnemySpawnDto sp = floor.EnemySpawns[i];
                if (sp == null) continue;
                EnemyDefinition edef = GameCatalog.GetEnemy(sp.EnemyId);
                bool isBoss = edef != null && edef.IsBoss;
                EnemyStats stats = AssetLookupBridge.GetEnemy(sp.EnemyId) ?? (isBoss ? bossFallback : goblinFallback);
                if (stats != null)
                {
                    EnemySpawns.Add(new EnemySpawnData(stats, sp.Row, sp.Col));
                }
            }
        }
    }

    public static void AddTowerRelicAndAdvanceToNextFloor(string relicId)
    {
        if (!string.IsNullOrEmpty(relicId))
        {
            bool exists = false;
            for (int i = 0; i < ActiveTowerRelicIds.Count; i++)
            {
                if (string.Equals(ActiveTowerRelicIds[i], relicId, StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                ActiveTowerRelicIds.Add(relicId);
            }
        }

        int nextFloor = Mathf.Clamp(CurrentTowerFloor + 1, 1, TowerAndRelicCatalog.MaxFloors);
        ConfigureTowerFloorBattle(nextFloor);
    }

    public static void ResetTowerRun()
    {
        IsTowerRunActive = false;
        CurrentTowerFloor = 1;
        ActiveTowerRelicIds.Clear();
        ActiveRelicIds.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetToDefault()
    {
        StageIndex = 0;
        StageName = Stage1Name;
        EnvironmentEffectName = Stage1EnvName;
        EnvironmentEffectDescription = Stage1EnvDesc;

        CurrentGameMode = GameModeKind.Campaign;
        CurrentStageId = "STAGE_1";
        CurrentPuzzleId = string.Empty;
        ActivePuzzle = null;
        ClearPhotonPvpSession();
        IncludeGoblinKingAlly = false;

        ClearPlayerGrid();
        SelectedTacticalCards.Clear();
        EnemySpawns.Clear();
        ResetTowerRun();
    }

    public static void ClearAllBattleSession()
    {
        ResetToDefault();
    }

    public static void ConfigureCampaignStage(StageDefinitionDto stage, EnemyStats goblinStats, EnemyStats goblinKingStats)
    {
        if (stage == null) return;
        ResetTowerRun();
        CurrentGameMode = GameModeKind.Campaign;
        CurrentStageId = stage.StageId;
        CurrentPuzzleId = string.Empty;
        ActivePuzzle = null;
        ClearPhotonPvpSession();

        StageIndex = stage.HasFireEnvironment ? 1 : 0;
        StageName = stage.StageTitle;
        EnvironmentEffectName = stage.EnvironmentName;
        EnvironmentEffectDescription = stage.EnvironmentDescription;

        EnemySpawns.Clear();
        if (stage.Enemies != null)
        {
            for (int i = 0; i < stage.Enemies.Count; i++)
            {
                StageEnemySpawnDto e = stage.Enemies[i];
                if (e == null) continue;
                EnemyStats stats = e.EnemyId == "BOSS_GOBLIN_KING" ? goblinKingStats : goblinStats;
                if (stats != null)
                {
                    EnemySpawns.Add(new EnemySpawnData(stats, e.Row, e.Col));
                }
            }
        }
    }

    public static void ConfigurePhotonPvpBattle(
        TeamSide localSide,
        string roomCode,
        string opponentName,
        BattleStartConfigDto startConfig,
        BattleSnapshotDto initialSnapshot)
    {
        ConfigurePhotonPvpBattle(localSide, roomCode, opponentName, string.Empty, startConfig, initialSnapshot);
    }

    public static void ConfigurePhotonPvpBattle(
        TeamSide localSide,
        string roomCode,
        string opponentName,
        string opponentTitle,
        BattleStartConfigDto startConfig,
        BattleSnapshotDto initialSnapshot,
        PvpFaction localFaction = PvpFaction.Light,
        bool isLightAndShadow = false)
    {
        ResetTowerRun();
        CurrentGameMode = GameModeKind.OnlinePvp;
        CurrentStageId = "PVP_PHOTON";
        CurrentPuzzleId = string.Empty;
        ActivePuzzle = null;
        LocalPvpSide = localSide;
        LocalPvpFaction = localFaction;
        OpponentPvpFaction = localFaction == PvpFaction.Light ? PvpFaction.Shadow : PvpFaction.Light;
        IsLightAndShadowMatch = isLightAndShadow;
        IsPvpBotMatch = false;
        PvpRoomCode = roomCode ?? string.Empty;
        PvpOpponentName = string.IsNullOrWhiteSpace(opponentName) ? "Đối thủ PvP" : opponentName.Trim();
        PvpOpponentTitle = opponentTitle ?? string.Empty;
        PvpStartConfig = startConfig;
        PvpInitialSnapshot = initialSnapshot;
        StageIndex = 0;
        StageName = isLightAndShadow
            ? $"Light & Shadow (Phòng {PvpRoomCode})"
            : $"PvP 1v1 (Phòng {PvpRoomCode})";
        EnvironmentEffectName = isLightAndShadow
            ? (localFaction == PvpFaction.Light ? "Phe Ánh Sáng" : "Phe Bóng Tối")
            : "Đấu Trường Photon Cloud";
        EnvironmentEffectDescription = isLightAndShadow
            ? "Chế độ Light & Shadow: Kết quả phe được quyết định ngẫu nhiên bằng tung đồng xu."
            : "Đấu trường 1v1 thời gian thực: Đột kích sân địch, Va chạm, Địa hình & Thẻ biến hình!";
    }

    public static void ConfigurePvpBotBattle(
        PvpFaction localFaction,
        PvpFaction botFaction,
        List<UnitSetupSlotDto> playerSlots,
        List<UnitSetupSlotDto> botSlots)
    {
        GameCatalog.EnsureInitialized();
        ResetTowerRun();
        ClearPhotonPvpSession();

        CurrentGameMode = GameModeKind.AsyncArena;
        CurrentStageId = "PVP_BOT_FACTION";
        CurrentPuzzleId = string.Empty;
        ActivePuzzle = null;

        LocalPvpSide = TeamSide.Player;
        LocalPvpFaction = localFaction;
        OpponentPvpFaction = botFaction;
        IsLightAndShadowMatch = true;
        IsPvpBotMatch = true;
        PvpRoomCode = "VS_BOT";
        PvpOpponentName = $"Máy ({GameCatalog.GetFactionDisplayName(botFaction)})";
        PvpOpponentTitle = "Bot Chiến Thuật";

        string localLabel = localFaction == PvpFaction.Light ? "ÁNH SÁNG" : "BÓNG TỐI";
        string botLabel = botFaction == PvpFaction.Light ? "ÁNH SÁNG" : "BÓNG TỐI";

        BattleStartConfigDto cfg = new BattleStartConfigDto
        {
            MatchId = $"BOT_{Guid.NewGuid().ToString("N").Substring(0, 8)}",
            MatchSeed = Environment.TickCount ^ Guid.NewGuid().GetHashCode(),
            GameMode = GameModeKind.AsyncArena,
            StageId = "PVP_BOT_FACTION",
            StageName = $"ĐẤU VỚI MÁY | {localLabel} vs {botLabel}",
            EnvironmentName = $"Bị động: {GameCatalog.GetFactionPassiveName(localFaction)}",
            IsPvpMode = false,
            HasFireEnvironment = false,
            MaxTurnsLimit = 0,
            OverrideStartingAP = -1,
            PlayerFaction = localFaction,
            EnemyFaction = botFaction,
            EnableFactionPassives = true,
            EnableCardAiForEnemy = true,
            Rules = BattleRulesConfig.CreateEnhanced()
        };

        if (playerSlots != null)
        {
            for (int i = 0; i < playerSlots.Count; i++)
            {
                if (playerSlots[i] != null) cfg.Units.Add(playerSlots[i]);
            }
        }
        if (botSlots != null)
        {
            for (int i = 0; i < botSlots.Count; i++)
            {
                if (botSlots[i] != null) cfg.Units.Add(botSlots[i]);
            }
        }

        cfg.PlayerTacticalCardIds.AddRange(GameCatalog.GetFactionTacticalCardIds(localFaction));
        cfg.EnemyTacticalCardIds.AddRange(GameCatalog.GetFactionTacticalCardIds(botFaction));

        PvpStartConfig = cfg;
        PvpInitialSnapshot = null;

        StageIndex = 0;
        StageName = cfg.StageName;
        EnvironmentEffectName = cfg.EnvironmentName;
        EnvironmentEffectDescription = GameCatalog.GetFactionPassiveDescription(localFaction);
    }

    public static void ClearPhotonPvpSession()
    {
        LocalPvpSide = TeamSide.Player;
        LocalPvpFaction = PvpFaction.Light;
        OpponentPvpFaction = PvpFaction.Shadow;
        IsLightAndShadowMatch = false;
        IsPvpBotMatch = false;
        PvpRoomCode = string.Empty;
        PvpOpponentName = string.Empty;
        PvpOpponentTitle = string.Empty;
        PvpStartConfig = null;
        PvpInitialSnapshot = null;
    }

    /// <summary>
    /// Chuyển phiên hiện tại sang Ải tiếp theo (giữ nguyên đội hình phe ta và thẻ chiến thuật đã chọn).
    /// </summary>
    public static void ConfigureStage2ForNextBattle(EnemyStats goblinStats, EnemyStats goblinKingStats)
    {
        CurrentGameMode = GameModeKind.Campaign;
        CurrentStageId = "STAGE_4";
        StageIndex = 1;
        StageName = Stage2Name;
        EnvironmentEffectName = Stage2EnvName;
        EnvironmentEffectDescription = Stage2EnvDesc;

        EnemySpawns.Clear();
        if (goblinStats != null)
        {
            EnemySpawns.Add(new EnemySpawnData(goblinStats, 0, 0));
            EnemySpawns.Add(new EnemySpawnData(goblinStats, 0, 1));
            EnemySpawns.Add(new EnemySpawnData(goblinStats, 0, 2));
        }

        if (goblinKingStats != null)
        {
            EnemySpawns.Add(new EnemySpawnData(goblinKingStats, 1, 1));
        }
    }

    public static void ClearPlayerGrid()
    {
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                PlayerGridStats[r, c] = null;
            }
        }
    }

    public static int GetDeployedHeroCount()
    {
        int count = 0;
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                if (PlayerGridStats[r, c] != null)
                {
                    count++;
                }
            }
        }
        return count;
    }

    public static int CalculateTotalTurnCost()
    {
        int totalAP = 0;
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                CharacterStats stats = PlayerGridStats[r, c];
                if (stats != null)
                {
                    totalAP += stats.APContribution;
                }
            }
        }
        return totalAP;
    }

    public static bool HasValidSetup()
    {
        int deployed = GetDeployedHeroCount();
        return deployed > 0 && deployed <= MaxDeployedHeroes;
    }
}

/// <summary>
/// Kho lưu trữ Vàng & Kim Cương bền vững giữa các Scene qua PlayerPrefs & đồng bộ JsonSaveService.
/// </summary>
public static class PlayerCurrencyStore
{
    public const int DefaultGold = 2480;
    public const int DefaultDiamonds = 360;

    private const string GoldPrefKey = "Aurelia_PlayerGold";
    private const string DiamondsPrefKey = "Aurelia_PlayerDiamonds";

    public static int Gold => LoadGold();
    public static int Diamonds => LoadDiamonds();

    public static int LoadGold()
    {
        return Mathf.Max(0, PlayerPrefs.GetInt(GoldPrefKey, DefaultGold));
    }

    public static int LoadDiamonds()
    {
        return Mathf.Max(0, PlayerPrefs.GetInt(DiamondsPrefKey, DefaultDiamonds));
    }

    public static void SetCurrency(int gold, int diamonds)
    {
        int safeGold = Mathf.Max(0, gold);
        int safeDiamonds = Mathf.Max(0, diamonds);
        PlayerPrefs.SetInt(GoldPrefKey, safeGold);
        PlayerPrefs.SetInt(DiamondsPrefKey, safeDiamonds);
        PlayerPrefs.Save();
    }

    public static void AddCurrency(int goldDelta, int diamondsDelta)
    {
        int updatedGold = Mathf.Max(0, LoadGold() + goldDelta);
        int updatedDiamonds = Mathf.Max(0, LoadDiamonds() + diamondsDelta);
        SetCurrency(updatedGold, updatedDiamonds);

        PlayerSaveDataDto save = JsonSaveService.Load();
        save.Gold = updatedGold;
        save.Diamonds = updatedDiamonds;
        JsonSaveService.Save(save);
    }

    public static bool TrySpendGold(int amount)
    {
        if (amount < 0)
        {
            return false;
        }

        int currentGold = LoadGold();
        if (currentGold < amount)
        {
            return false;
        }

        int nextGold = currentGold - amount;
        PlayerPrefs.SetInt(GoldPrefKey, nextGold);
        PlayerPrefs.Save();

        PlayerSaveDataDto save = JsonSaveService.Load();
        save.Gold = nextGold;
        JsonSaveService.Save(save);
        return true;
    }

    public static bool TrySpendDiamonds(int amount)
    {
        if (amount < 0)
        {
            return false;
        }

        int currentDiamonds = LoadDiamonds();
        if (currentDiamonds < amount)
        {
            return false;
        }

        int nextDiamonds = currentDiamonds - amount;
        PlayerPrefs.SetInt(DiamondsPrefKey, nextDiamonds);
        PlayerPrefs.Save();

        PlayerSaveDataDto save = JsonSaveService.Load();
        save.Diamonds = nextDiamonds;
        JsonSaveService.Save(save);
        return true;
    }
}
