using UnityEngine;

public static class GameBalanceConfig
{
    // Chuẩn GDD: Boss Vua Goblin & Goblin (US-009, US-058 -> US-063, US-069)
    public const int Phase1HP = 800;
    public const int Phase2HP = 800;
    public const int BossATK = 90;
    public const int BossPhase1DEF = 30;
    public const int BossPhase2DEF = 150;

    public const int GoblinHP = 150;
    public const int GoblinATK = 40;
    public const int GoblinDEF = 10;

    // Hằng số tương thích ngược
    public const float STAGE_1_MONSTER_DAMAGE_MULTIPLIER = 0.85f;
    public const int GOBLIN_KING_PHASE1_HP = Phase1HP;
    public const int GOBLIN_KING_PHASE2_HP = Phase2HP;
    public const int GOBLIN_KING_PHASE2_BONUS_DEF = 120;
    public const int GOBLIN_KING_DEBUFFED_DEF = BossPhase1DEF;

    // US-070: Cấu hình Player Settings và Build Android APK
    public const string APP_NAME = "Antigravity - Grid Tactics";
    public const string PACKAGE_NAME = "com.antigravity.gameunity";
    public const string VERSION = "1.0.0";
    public const int BUNDLE_VERSION_CODE = 1;
    public const string TARGET_ARCH = "ARM64";
}
