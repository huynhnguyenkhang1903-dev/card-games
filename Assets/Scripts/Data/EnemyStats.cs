using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemyStats", menuName = "Antigravity/Data/Enemy")]
public class EnemyStats : ScriptableObject
{
    [Header("Enemy Info")]
    public string EnemyID;
    public string EnemyName;
    public bool IsBoss;

    [Header("Visuals")]
    public Sprite Portrait;
    public Sprite FullBody;
    public GameObject EnemyPrefab;

    [Header("Base Attributes")]
    public int BaseHP = 150;
    public int MaxHealthBars = 1;
    public int BaseATK = 40;
    public int BaseDEF = 10;

    [Header("Grid Placement")]
    [Range(0, 1)] public int DefaultRow = 0;    // 0 = Frontline, 1 = Backline
    [Range(0, 2)] public int DefaultColumn = 0; // 0..2
    public Vector2Int GridSize = Vector2Int.one;

    [Header("Special Rules & Behavior")]
    [Tooltip("Bỏ qua luật Khóa Tiền Tuyến (dành cho Goblin thường)")]
    public bool IgnoreFrontlineLock;
    [TextArea(2, 4)]
    public string BehaviorDescription;

    private void OnValidate()
    {
        DefaultRow = Mathf.Clamp(DefaultRow, 0, 1);
        DefaultColumn = Mathf.Clamp(DefaultColumn, 0, 2);
        MaxHealthBars = Mathf.Max(1, MaxHealthBars);
        if (GridSize.x < 1 || GridSize.y < 1)
        {
            GridSize = Vector2Int.one;
        }
    }
}
