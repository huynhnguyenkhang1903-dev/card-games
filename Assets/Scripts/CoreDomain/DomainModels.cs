using System;
using System.Collections.Generic;

namespace Aurelia.Core
{
    public enum TeamSide
    {
        Player = 0,
        Enemy = 1
    }

    public enum PvpFaction
    {
        Light = 0,
        Shadow = 1
    }

    public enum DomainCardType
    {
        BasicAttack = 0,
        Skill = 1,
        Ultimate = 2,
        Tactical = 3
    }

    public enum DomainTargetRange
    {
        SingleFrontline = 0,
        PierceColumn = 1,
        BlastRow = 2,
        AnyAlly = 3,
        AllAllies = 4,
        Self = 5,
        AllEnemies = 6
    }

    public enum DomainStatusType
    {
        Stun = 0,
        Silence = 1,
        Taunt = 2,
        Root = 3,
        CCImmunity = 4,
        Vulnerability = 5,
        Poison = 6,
        Bleed = 7,
        Blind = 8,
        Burn = 9
    }

    public enum CombatCommandType
    {
        PlayCard = 0,
        MoveOrInvade = 1,
        EndTurn = 2
    }

    public enum CombatEventKind
    {
        Log = 0,
        DamageHP = 1,
        DamageShield = 2,
        TrueDamage = 3,
        Heal = 4,
        ShieldGain = 5,
        StatusApplied = 6,
        StatusText = 7,
        Miss = 8,
        UnitMoved = 9,
        UnitInvaded = 10,
        UnitRetreated = 11,
        UnitDied = 12,
        BossPhase2 = 13,
        BossArmorBroken = 14,
        TurnChanged = 15,
        BattleEnded = 16,
        Banter = 17,
        TerrainChanged = 18,
        CollisionDamage = 19,
        TelegraphPlaced = 20,
        TelegraphTriggered = 21,
        TelegraphInterrupted = 22,
        ElementalReaction = 23,
        RelicTriggered = 24
    }

    public enum TileTerrainKind
    {
        None = 0,
        Lava = 1,
        HolyGround = 2
    }

    [Serializable]
    public class BattleRulesConfig
    {
        public bool EnableInteractiveBoard;
        public bool EnableStanceAndReactions;
        public bool EnableRelics;

        public static BattleRulesConfig CreateClassic()
        {
            return new BattleRulesConfig
            {
                EnableInteractiveBoard = false,
                EnableStanceAndReactions = false,
                EnableRelics = false
            };
        }

        public static BattleRulesConfig CreateEnhanced()
        {
            return new BattleRulesConfig
            {
                EnableInteractiveBoard = true,
                EnableStanceAndReactions = true,
                EnableRelics = true
            };
        }

        public BattleRulesConfig Clone()
        {
            return new BattleRulesConfig
            {
                EnableInteractiveBoard = EnableInteractiveBoard,
                EnableStanceAndReactions = EnableStanceAndReactions,
                EnableRelics = EnableRelics
            };
        }
    }

    [Serializable]
    public class GridCoordDto
    {
        public int Row;
        public int Col;

        public GridCoordDto() { }

        public GridCoordDto(int row, int col)
        {
            Row = row;
            Col = col;
        }
    }

    [Serializable]
    public class TileTerrainDto
    {
        public TeamSide BoardSide;
        public int Row;
        public int Col;
        public TileTerrainKind Terrain;
        public int RemainingTurns;
    }

    [Serializable]
    public class TelegraphZoneDto
    {
        public string ZoneId = string.Empty;
        public string CasterUnitId = string.Empty;
        public TeamSide TargetBoardSide;
        public List<GridCoordDto> TargetCells = new List<GridCoordDto>();
        public GridCoordDto CenterCell = new GridCoordDto();
        public string SkillName = string.Empty;
        public int Damage;
        public bool ApplyStunOnHit;
        public bool SpawnLavaAtCenter;

        public TelegraphZoneDto Clone()
        {
            TelegraphZoneDto copy = new TelegraphZoneDto
            {
                ZoneId = ZoneId ?? string.Empty,
                CasterUnitId = CasterUnitId ?? string.Empty,
                TargetBoardSide = TargetBoardSide,
                CenterCell = CenterCell != null ? new GridCoordDto(CenterCell.Row, CenterCell.Col) : new GridCoordDto(),
                SkillName = SkillName ?? string.Empty,
                Damage = Damage,
                ApplyStunOnHit = ApplyStunOnHit,
                SpawnLavaAtCenter = SpawnLavaAtCenter
            };
            if (TargetCells != null)
            {
                for (int i = 0; i < TargetCells.Count; i++)
                {
                    GridCoordDto c = TargetCells[i];
                    if (c != null)
                    {
                        copy.TargetCells.Add(new GridCoordDto(c.Row, c.Col));
                    }
                }
            }
            return copy;
        }
    }

    public enum GameModeKind
    {
        Campaign = 0,
        Puzzle = 1,
        AsyncArena = 2,
        OnlinePvp = 3,
        Tower = 4
    }

    public enum Act3BranchKind
    {
        None = 0,
        SubmitToChurch = 1,
        AllyWithAshKin = 2
    }

    public enum InventoryItemKind
    {
        BronzeChest = 0,
        SilverChest = 1,
        GoldChest = 2,
        RuneChest = 3,
        HintPack = 4,
        SpinTicket = 5
    }

    [Serializable]
    public class InventoryItemEntryDto
    {
        public string ItemId = string.Empty;
        public InventoryItemKind Kind;
        public string DisplayName = string.Empty;
        public string Description = string.Empty;
        public int Quantity;
    }

    /// <summary>
    /// Deterministic PRNG based on xorshift32 so Unity Client and .NET Server stay 100% synced.
    /// </summary>
    [Serializable]
    public class DeterministicRng
    {
        public uint State;

        public DeterministicRng() : this(1337u) { }

        public DeterministicRng(int seed)
        {
            State = seed == 0 ? 1337u : unchecked((uint)seed);
        }

        public DeterministicRng(uint state)
        {
            State = state == 0 ? 1337u : state;
        }

        public uint NextUInt()
        {
            uint x = State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            State = x == 0 ? 1337u : x;
            return State;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            uint span = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt() % span);
        }

        public float NextFloat()
        {
            return (NextUInt() & 0x00FFFFFFu) / 16777216f;
        }

        public bool RollChance(float probability)
        {
            if (probability <= 0f) return false;
            if (probability >= 1f) return true;
            return NextFloat() < probability;
        }
    }

    [Serializable]
    public class CombatCommandDto
    {
        public CombatCommandType CommandType;
        public TeamSide ActorSide;
        public string CasterUnitId = string.Empty;
        public string CardId = string.Empty;
        public TeamSide TargetBoardSide;
        public int TargetRow;
        public int TargetCol;
        public string TargetUnitId = string.Empty;
    }

    [Serializable]
    public class CombatCommandResultDto
    {
        public bool Success;
        public string ErrorMessage = string.Empty;
        public List<CombatEventDto> Events = new List<CombatEventDto>();
    }

    [Serializable]
    public class CombatEventDto
    {
        public CombatEventKind Kind;
        public string SourceUnitId = string.Empty;
        public string TargetUnitId = string.Empty;
        public TeamSide BoardSide;
        public int Row;
        public int Col;
        public int Amount;
        public string Text = string.Empty;
        public DomainStatusType StatusType;
    }

    [Serializable]
    public class EnemyIntentDto
    {
        public string EnemyUnitId = string.Empty;
        public string SkillName = string.Empty;
        public string TargetDescription = string.Empty;
        public TeamSide TargetBoardSide;
        public int TargetRow;
        public int TargetCol;
        public string TargetUnitId = string.Empty;
        public int PredictedDamage;
        public bool IsBlast;
        public bool IsSummon;
        public int StunChancePercent;
        public string SummaryText = string.Empty;
    }

    [Serializable]
    public class UnitSetupSlotDto
    {
        public string UnitId = string.Empty;
        public string TemplateId = string.Empty;
        public string UnitName = string.Empty;
        public TeamSide OwnerSide;
        public TeamSide BoardSide;
        public int Row;
        public int Col;
        public bool IsBoss;
        public int MaxHP;
        public int CurrentHP;
        public int ATK;
        public int DEF;
        public int APContribution;
        public bool IgnoreFrontlineLock;
        public string PassiveId = string.Empty;
        public List<string> CardIds = new List<string>();
    }

    [Serializable]
    public class BattleStartConfigDto
    {
        public string MatchId = string.Empty;
        public int MatchSeed = 104729;
        public GameModeKind GameMode = GameModeKind.Campaign;
        public string StageId = "STAGE_1";
        public string StageName = string.Empty;
        public string EnvironmentName = string.Empty;
        public bool IsPvpMode;
        public bool HasFireEnvironment;
        public int MaxTurnsLimit;
        public int OverrideStartingAP = -1;
        public PvpFaction PlayerFaction = PvpFaction.Light;
        public PvpFaction EnemyFaction = PvpFaction.Shadow;
        public bool EnableFactionPassives;
        public bool EnableCardAiForEnemy;
        public BattleRulesConfig Rules;
        public List<string> ActiveRelicIds = new List<string>();
        public List<GridCoordDto> InitialEnemyLavaCells = new List<GridCoordDto>();
        public List<UnitSetupSlotDto> Units = new List<UnitSetupSlotDto>();
        public List<string> PlayerTacticalCardIds = new List<string>();
        public List<string> EnemyTacticalCardIds = new List<string>();
    }

    [Serializable]
    public class ActiveStatusDto
    {
        public DomainStatusType Type;
        public int Duration;
        public int Stack;
        public float Value;
        public bool SkipNextStartTick;
        public bool SkipNextEndDecay;
    }

    [Serializable]
    public class CardCooldownDto
    {
        public string CardId = string.Empty;
        public int RemainingCooldown;
    }

    [Serializable]
    public class UnitSnapshotDto
    {
        public string UnitId = string.Empty;
        public string TemplateId = string.Empty;
        public string UnitName = string.Empty;
        public TeamSide OwnerSide;
        public TeamSide BoardSide;
        public int Row;
        public int Col;
        public bool IsBoss;
        public int MaxHP;
        public int CurrentHP;
        public int CurrentShield;
        public int CurrentATK;
        public int CurrentDEF;
        public int APContribution;
        public bool HasTaunt;
        public bool IsRooted;
        public bool IgnoreFrontlineLock;
        public bool HasUsedFreeMoveThisTurn;
        public bool HasActedSkillThisTurn;
        public bool HasClaimedHolyEntryShieldThisTurn;
        public string PassiveId = string.Empty;
        public int BossPhase = 1;
        public int BossActionTurnCount;
        public bool HasRoyalAuthority;
        public bool HasSummonedPhase1Minions;
        public List<string> CardIds = new List<string>();
        public List<CardCooldownDto> Cooldowns = new List<CardCooldownDto>();
        public List<ActiveStatusDto> Statuses = new List<ActiveStatusDto>();
    }

    [Serializable]
    public class BattleSnapshotDto
    {
        public string MatchId = string.Empty;
        public uint RngState = 1337u;
        public GameModeKind GameMode;
        public string StageId = string.Empty;
        public int TurnNumber = 1;
        public TeamSide ActiveSide = TeamSide.Player;
        public int CurrentAP;
        public int MaxAP;
        public float PlayerTurnDamageBuff;
        public float EnemyTurnDamageBuff;
        public bool IsPvpMode;
        public bool HasFireEnvironment;
        public int MaxTurnsLimit;
        public PvpFaction PlayerFaction = PvpFaction.Light;
        public PvpFaction EnemyFaction = PvpFaction.Shadow;
        public bool EnableFactionPassives;
        public bool EnableCardAiForEnemy;
        public bool IsBattleEnded;
        public bool HasWinner;
        public TeamSide WinnerSide;
        public BattleRulesConfig Rules;
        public List<string> ActiveRelicIds = new List<string>();
        public List<TileTerrainDto> Tiles = new List<TileTerrainDto>();
        public List<TelegraphZoneDto> Telegraphs = new List<TelegraphZoneDto>();
        public List<string> PlayerTacticalCardIds = new List<string>();
        public List<string> EnemyTacticalCardIds = new List<string>();
        public List<CardCooldownDto> TacticalCooldowns = new List<CardCooldownDto>();
        public List<UnitSnapshotDto> Units = new List<UnitSnapshotDto>();
        public List<EnemyIntentDto> Intents = new List<EnemyIntentDto>();
    }

    [Serializable]
    public class DialogueLineDto
    {
        public string SpeakerId = string.Empty;
        public string SpeakerName = string.Empty;
        public string PortraitKey = string.Empty;
        public string Line = string.Empty;
    }

    [Serializable]
    public class StageEnemySpawnDto
    {
        public string EnemyId = string.Empty;
        public int Row;
        public int Col;
    }

    [Serializable]
    public class StageDefinitionDto
    {
        public string StageId = string.Empty;
        public int ActNumber = 1;
        public string StageTitle = string.Empty;
        public string EnvironmentName = string.Empty;
        public string EnvironmentDescription = string.Empty;
        public bool HasFireEnvironment;
        public int RewardGold = 250;
        public int RewardDiamonds = 10;
        public string PrerequisiteStageId = string.Empty;
        public Act3BranchKind RequiredBranch = Act3BranchKind.None;
        public List<StageEnemySpawnDto> Enemies = new List<StageEnemySpawnDto>();
        public List<DialogueLineDto> PreBattleDialogue = new List<DialogueLineDto>();
        public List<DialogueLineDto> PostBattleDialogue = new List<DialogueLineDto>();
    }

    [Serializable]
    public class PuzzleDefinitionDto
    {
        public string PuzzleId = string.Empty;
        public string Title = string.Empty;
        public string ObjectiveHint = string.Empty;
        public int MaxTurns = 1;
        public int OverrideStartingAP = -1;
        public string AuthorName = "Aurelia Studio";
        public List<UnitSetupSlotDto> Units = new List<UnitSetupSlotDto>();
        public List<string> TacticalCardIds = new List<string>();
    }

    [Serializable]
    public class PlayerSaveDataDto
    {
        public int SaveVersion = 1;
        public string PlayerId = string.Empty;
        public string Username = "Chiến Binh Sunsworn";
        public string AuthToken = string.Empty;
        public int Gold = 2480;
        public int Diamonds = 360;
        public int HintTokens = 3;
        public int WheelFreeSpins = 2;
        public string ActiveTitle = "Tân Binh Sunsworn";
        public string EquippedTitle = string.Empty;
        public List<string> UnlockedTitles = new List<string> { "Tân Binh Sunsworn" };
        public List<string> ClaimedAchievementIds = new List<string>();
        public int TotalAdsWatched;
        public List<string> UnlockedHeroIds = new List<string> { "Paladin", "Sniper", "Assassin", "Mage", "MagmaGolem" };
        public List<string> UnlockedTacticalCardIds = new List<string>
        {
            "CARD_TACTICAL_SHIELD",
            "CARD_TACTICAL_ATTACK_UP",
            "CARD_TACTICAL_CLEANSE",
            "CARD_TACTICAL_HEAL"
        };
        public List<string> ClearedStageIds = new List<string>();
        public Act3BranchKind Act3BranchChoice = Act3BranchKind.None;
        public bool UnlockedGoblinKingAlly;
        public List<string> SolvedPuzzleIds = new List<string>();
        public int BestBossLowTurns;
        public int BestTowerFloorCleared;
        public int TotalTowerClears;
        public int PvpWins;
        public int PvpMatches;
        public string ShowcaseHeroId = "Paladin";
        public List<InventoryItemEntryDto> InventoryItems = new List<InventoryItemEntryDto>();
        public long UpdatedAtUnix;
    }

    [Serializable]
    public class AuthRequestDto
    {
        public string Username = string.Empty;
        public string Password = string.Empty;
    }

    [Serializable]
    public class AuthResponseDto
    {
        public bool Success;
        public string Message = string.Empty;
        public string PlayerId = string.Empty;
        public string Username = string.Empty;
        public string Token = string.Empty;
        public PlayerSaveDataDto Profile;
    }

    [Serializable]
    public class LeaderboardEntryDto
    {
        public int Rank;
        public string PlayerId = string.Empty;
        public string Username = string.Empty;
        public string Category = "LOW_TURNS";
        public int Score;
        public string Detail = string.Empty;
    }

    [Serializable]
    public class LeaderboardListResponseDto
    {
        public List<LeaderboardEntryDto> Entries = new List<LeaderboardEntryDto>();
    }

    [Serializable]
    public class ArenaDefenseDto
    {
        public string PlayerId = string.Empty;
        public string Username = string.Empty;
        public int Rating = 1000;
        public List<UnitSetupSlotDto> Units = new List<UnitSetupSlotDto>();
        public List<string> TacticalCardIds = new List<string>();
    }

    [Serializable]
    public class ArenaOpponentListDto
    {
        public List<ArenaDefenseDto> Opponents = new List<ArenaDefenseDto>();
    }

    [Serializable]
    public class PuzzleShareListDto
    {
        public List<PuzzleDefinitionDto> Puzzles = new List<PuzzleDefinitionDto>();
    }

    [Serializable]
    public class PvpRoomStateDto
    {
        public string RoomCode = string.Empty;
        public string MatchId = string.Empty;
        public string Player1Id = string.Empty;
        public string Player1Name = string.Empty;
        public string Player2Id = string.Empty;
        public string Player2Name = string.Empty;
        public bool BothPlayersJoined;
        public bool MatchStarted;
        public BattleSnapshotDto Snapshot;
    }
}
