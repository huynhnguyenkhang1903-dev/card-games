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

    // Extended Campaign / Puzzle / Online PvP Session State
    public static GameModeKind CurrentGameMode = GameModeKind.Campaign;
    public static string CurrentStageId = "STAGE_1";
    public static string CurrentPuzzleId = string.Empty;
    public static PuzzleDefinitionDto ActivePuzzle = null;
    public static ArenaDefenseDto ActiveArenaOpponent = null;
    public static PvpRoomStateDto ActivePvpRoom = null;
    public static TeamSide LocalPvpSide = TeamSide.Player;
    public static string ServerBaseUrl = "http://127.0.0.1:5080";
    public static bool IncludeGoblinKingAlly = false;

    public static CharacterStats[,] PlayerGridStats = new CharacterStats[Rows, Cols];
    public static List<CardData> SelectedTacticalCards = new List<CardData>();
    public static List<EnemySpawnData> EnemySpawns = new List<EnemySpawnData>();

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
        ActiveArenaOpponent = null;
        ActivePvpRoom = null;
        LocalPvpSide = TeamSide.Player;
        IncludeGoblinKingAlly = false;

        ClearPlayerGrid();
        SelectedTacticalCards.Clear();
        EnemySpawns.Clear();
    }

    public static void ConfigureCampaignStage(StageDefinitionDto stage, EnemyStats goblinStats, EnemyStats goblinKingStats)
    {
        if (stage == null) return;
        CurrentGameMode = GameModeKind.Campaign;
        CurrentStageId = stage.StageId;
        CurrentPuzzleId = string.Empty;
        ActivePuzzle = null;
        ActiveArenaOpponent = null;
        ActivePvpRoom = null;
        LocalPvpSide = TeamSide.Player;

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
}
