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

    public static int StageIndex = 0; // 0 = Ải 1: Tiền Đồn Goblin, 1 = Ải 2: Điện Vua Goblin
    public static string StageName = "Ải 1: Tiền Đồn Goblin";
    public static string EnvironmentEffectName = "Bình nguyên quang đãng";
    public static string EnvironmentEffectDescription = "Không có hiệu ứng môi trường đặc biệt.";

    public static CharacterStats[,] PlayerGridStats = new CharacterStats[Rows, Cols];
    public static List<CardData> SelectedTacticalCards = new List<CardData>();
    public static List<EnemySpawnData> EnemySpawns = new List<EnemySpawnData>();

    public static void ResetToDefault()
    {
        StageIndex = 0;
        StageName = "Ải 1: Tiền Đồn Goblin";
        EnvironmentEffectName = "Bình nguyên quang đãng";
        EnvironmentEffectDescription = "Không có hiệu ứng môi trường đặc biệt.";

        ClearPlayerGrid();
        SelectedTacticalCards.Clear();
        EnemySpawns.Clear();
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
