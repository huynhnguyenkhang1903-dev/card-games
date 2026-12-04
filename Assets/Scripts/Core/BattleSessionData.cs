using System;
using System.Collections.Generic;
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

    public const string Stage1Name = "Ải 1: Tiền Đồn Goblin";
    public const string Stage1EnvName = "Bình nguyên quang đãng";
    public const string Stage1EnvDesc = "Không có hiệu ứng môi trường đặc biệt.";

    public const string Stage2Name = "Ải 2: Điện Vua Goblin";
    public const string Stage2EnvName = "Hầm lửa Rực cháy";
    public const string Stage2EnvDesc = "Cuối lượt gắn 1 tầng Thiêu đốt (Burn) ngẫu nhiên lên đơn vị trên sân.";

    public static int StageIndex = 0; // 0 = Ải 1: Tiền Đồn Goblin, 1 = Ải 2: Điện Vua Goblin
    public static string StageName = Stage1Name;
    public static string EnvironmentEffectName = Stage1EnvName;
    public static string EnvironmentEffectDescription = Stage1EnvDesc;

    public static CharacterStats[,] PlayerGridStats = new CharacterStats[Rows, Cols];
    public static List<CardData> SelectedTacticalCards = new List<CardData>();
    public static List<EnemySpawnData> EnemySpawns = new List<EnemySpawnData>();

    public static void ResetToDefault()
    {
        StageIndex = 0;
        StageName = Stage1Name;
        EnvironmentEffectName = Stage1EnvName;
        EnvironmentEffectDescription = Stage1EnvDesc;

        ClearPlayerGrid();
        SelectedTacticalCards.Clear();
        EnemySpawns.Clear();
    }

    /// <summary>
    /// Chuyển phiên hiện tại sang Ải 2 (giữ nguyên đội hình phe ta và thẻ chiến thuật đã chọn).
    /// </summary>
    public static void ConfigureStage2ForNextBattle(EnemyStats goblinStats, EnemyStats goblinKingStats)
    {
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
/// Kho lưu trữ Vàng & Kim Cương bền vững giữa các Scene qua PlayerPrefs.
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
        PlayerPrefs.SetInt(GoldPrefKey, Mathf.Max(0, gold));
        PlayerPrefs.SetInt(DiamondsPrefKey, Mathf.Max(0, diamonds));
        PlayerPrefs.Save();
    }

    public static void AddCurrency(int goldDelta, int diamondsDelta)
    {
        int updatedGold = Mathf.Max(0, LoadGold() + goldDelta);
        int updatedDiamonds = Mathf.Max(0, LoadDiamonds() + diamondsDelta);
        SetCurrency(updatedGold, updatedDiamonds);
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

        PlayerPrefs.SetInt(GoldPrefKey, currentGold - amount);
        PlayerPrefs.Save();
        return true;
    }
}
