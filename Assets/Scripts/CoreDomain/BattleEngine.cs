using System;
using System.Collections.Generic;

namespace Aurelia.Core
{
    /// <summary>
    /// Shared pure-C# deterministic combat engine used identically by Unity Client and ASP.NET Core Server.
    /// Supports Campaign PvE, 1-Turn Tactical Puzzles, Async Arena, and Live 2-Player PvP.
    /// </summary>
    public class BattleEngine
    {
        public string MatchId = string.Empty;
        public DeterministicRng Rng = new DeterministicRng(1337);
        public GameModeKind GameMode = GameModeKind.Campaign;
        public string StageId = "STAGE_1";
        public int TurnNumber = 1;
        public TeamSide ActiveSide = TeamSide.Player;
        public int CurrentAP;
        public int MaxAP;
        public float PlayerTurnDamageBuff;
        public float EnemyTurnDamageBuff;
        public bool IsPvpMode;
        public bool HasFireEnvironment;
        public int MaxTurnsLimit;
        public int OverrideStartingAP = -1;
        public PvpFaction PlayerFaction = PvpFaction.Light;
        public PvpFaction EnemyFaction = PvpFaction.Shadow;
        public bool EnableFactionPassives;
        public bool EnableCardAiForEnemy;
        public bool IsBattleEnded;
        public bool HasWinner;
        public TeamSide WinnerSide;
        public BattleRulesConfig Rules = BattleRulesConfig.CreateClassic();

        public PvpFaction GetFactionForSide(TeamSide side)
        {
            return side == TeamSide.Player ? PlayerFaction : EnemyFaction;
        }

        public readonly GridBoardState Grid = new GridBoardState();
        public readonly List<string> ActiveRelicIds = new List<string>();
        public readonly List<TelegraphZoneDto> ActiveTelegraphs = new List<TelegraphZoneDto>();
        public readonly List<string> PlayerTacticalCardIds = new List<string>();
        public readonly List<string> EnemyTacticalCardIds = new List<string>();
        public readonly Dictionary<string, int> TacticalCooldowns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public readonly List<EnemyIntentDto> CurrentIntents = new List<EnemyIntentDto>();

        private readonly List<CombatEventDto> pendingEvents = new List<CombatEventDto>();
        private readonly HashSet<string> shadowPassiveTriggeredUnitIdsThisTurn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private int summonedCounter = 0;

        public bool CanTriggerShadowFactionPassive(UnitState caster)
        {
            return EnableFactionPassives
                && caster != null
                && !caster.IsDead
                && GetFactionForSide(caster.OwnerSide) == PvpFaction.Shadow
                && !shadowPassiveTriggeredUnitIdsThisTurn.Contains(caster.UnitId);
        }
        public bool HasTriggeredInvadeApRelicThisTurn;
        public bool HasTriggeredFirstStrikeThisTurn;
        private bool isMartyrNovaActive;

        public bool HasRelic(string relicId)
        {
            if (Rules == null || !Rules.EnableRelics || string.IsNullOrEmpty(relicId)) return false;
            for (int i = 0; i < ActiveRelicIds.Count; i++)
            {
                if (string.Equals(ActiveRelicIds[i], relicId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public void EmitRelicTriggered(string relicId, UnitState unit = null, TeamSide fallbackSide = TeamSide.Player, int fallbackRow = 0, int fallbackCol = 1, int amount = 0)
        {
            RelicDefinitionDto def = TowerAndRelicCatalog.GetRelic(relicId);
            string relicName = def != null ? def.Name : relicId;
            TeamSide side = unit != null ? unit.BoardSide : fallbackSide;
            int row = unit != null ? unit.Row : fallbackRow;
            int col = unit != null ? unit.Col : fallbackCol;
            string uid = unit != null ? unit.UnitId : string.Empty;
            EmitEvent(CombatEventKind.RelicTriggered, uid, uid, side, row, col, amount, $"DI VAT: {relicName}");
        }

        public void Initialize(BattleStartConfigDto config)
        {
            GameCatalog.EnsureInitialized();
            config = config ?? new BattleStartConfigDto();
            Grid.Clear();
            pendingEvents.Clear();
            TacticalCooldowns.Clear();
            CurrentIntents.Clear();
            ActiveTelegraphs.Clear();
            ActiveRelicIds.Clear();

            if (config.GameMode == GameModeKind.Puzzle || config.Rules == null)
            {
                Rules = BattleRulesConfig.CreateClassic();
            }
            else
            {
                Rules = config.Rules.Clone();
            }

            if (config.ActiveRelicIds != null)
            {
                ActiveRelicIds.AddRange(config.ActiveRelicIds);
            }

            MatchId = string.IsNullOrEmpty(config.MatchId) ? Guid.NewGuid().ToString("N") : config.MatchId;
            Rng = new DeterministicRng(config.MatchSeed);
            GameMode = config.GameMode;
            StageId = config.StageId ?? "STAGE_1";
            TurnNumber = 1;
            ActiveSide = TeamSide.Player;
            PlayerTurnDamageBuff = 0f;
            EnemyTurnDamageBuff = 0f;
            IsPvpMode = config.IsPvpMode;
            HasFireEnvironment = config.HasFireEnvironment;
            MaxTurnsLimit = config.MaxTurnsLimit;
            OverrideStartingAP = config.OverrideStartingAP;
            PlayerFaction = config.PlayerFaction;
            EnemyFaction = config.EnemyFaction;
            EnableFactionPassives = config.EnableFactionPassives;
            EnableCardAiForEnemy = config.EnableCardAiForEnemy;
            IsBattleEnded = false;
            HasWinner = false;
            summonedCounter = 0;
            HasTriggeredInvadeApRelicThisTurn = false;
            HasTriggeredFirstStrikeThisTurn = false;
            isMartyrNovaActive = false;
            shadowPassiveTriggeredUnitIdsThisTurn.Clear();

            PlayerTacticalCardIds.Clear();
            if (config.PlayerTacticalCardIds != null)
            {
                PlayerTacticalCardIds.AddRange(config.PlayerTacticalCardIds);
            }
            EnemyTacticalCardIds.Clear();
            if (config.EnemyTacticalCardIds != null)
            {
                EnemyTacticalCardIds.AddRange(config.EnemyTacticalCardIds);
            }

            if (config.Units != null)
            {
                for (int i = 0; i < config.Units.Count; i++)
                {
                    UnitSetupSlotDto slot = config.Units[i];
                    UnitState unit = BuildUnitFromSetup(slot, i);
                    Grid.PlaceUnit(unit, slot.BoardSide, slot.Row, slot.Col);
                }
            }

            RegisterExistingMinionsForBosses();

            // Hook 1 (Khởi tạo trận): Địa hình khởi đầu của tầng Leo Tháp & Relic #5 Thánh Ấn Bảo Hộ
            if (Rules.EnableInteractiveBoard)
            {
                if (config.InitialEnemyLavaCells != null)
                {
                    for (int i = 0; i < config.InitialEnemyLavaCells.Count; i++)
                    {
                        GridCoordDto c = config.InitialEnemyLavaCells[i];
                        if (c != null && GridBoardState.IsValidCoordinate(c.Row, c.Col))
                        {
                            Grid.SetTerrain(TeamSide.Enemy, c.Row, c.Col, TileTerrainKind.Lava, 2);
                        }
                    }
                }

                if (HasRelic(TowerAndRelicCatalog.RelicHolyBastion))
                {
                    Grid.SetTerrain(TeamSide.Player, 0, 1, TileTerrainKind.HolyGround, 3);
                }
            }

            // Luật cân bằng Lượt 1 (chỉ khi EnableFactionPassives): Phe đi sau nhận sẵn +80 Khiên toàn đội đỡ đòn mở màn
            if (EnableFactionPassives)
            {
                List<UnitState> secondSideUnits = Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
                for (int i = 0; i < secondSideUnits.Count; i++)
                {
                    AddShield(null, secondSideUnits[i], 80);
                }
                if (secondSideUnits.Count > 0)
                {
                    EmitEvent(CombatEventKind.Log, string.Empty, string.Empty, TeamSide.Enemy, 0, 0, 80,
                        "Luật cân bằng Lượt 1: Phe đi sau nhận +80 Khiên khởi đầu.");
                }
            }

            BeginTurnForSide(TeamSide.Player, isFirstTurn: true);
        }

        private UnitState BuildUnitFromSetup(UnitSetupSlotDto slot, int index)
        {
            UnitState unit = new UnitState
            {
                UnitId = string.IsNullOrEmpty(slot.UnitId) ? $"U_{slot.OwnerSide}_{index}" : slot.UnitId,
                TemplateId = slot.TemplateId ?? string.Empty,
                UnitName = slot.UnitName ?? string.Empty,
                OwnerSide = slot.OwnerSide,
                BoardSide = slot.BoardSide,
                Row = slot.Row,
                Col = slot.Col,
                IsBoss = slot.IsBoss,
                MaxHP = slot.MaxHP > 0 ? slot.MaxHP : 100,
                CurrentATK = slot.ATK,
                CurrentDEF = slot.DEF,
                APContribution = slot.APContribution,
                IgnoreFrontlineLock = slot.IgnoreFrontlineLock,
                PassiveId = slot.PassiveId ?? string.Empty,
                BossPhase = 1
            };
            unit.CurrentHP = slot.CurrentHP > 0 ? slot.CurrentHP : unit.MaxHP;
            if (slot.CardIds != null && slot.CardIds.Count > 0)
            {
                unit.CardIds.AddRange(slot.CardIds);
            }
            return unit;
        }

        private void RegisterExistingMinionsForBosses()
        {
            List<UnitState> enemies = Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
            for (int i = 0; i < enemies.Count; i++)
            {
                if (!enemies[i].IsBoss) continue;
                enemies[i].ActiveMinionIds.Clear();
                for (int j = 0; j < enemies.Count; j++)
                {
                    if (enemies[j] != enemies[i])
                    {
                        enemies[i].ActiveMinionIds.Add(enemies[j].UnitId);
                    }
                }
                if (enemies[i].ActiveMinionIds.Count > 0)
                {
                    enemies[i].HasSummonedPhase1Minions = true;
                }
            }
        }

        public CombatCommandResultDto ExecuteCommand(CombatCommandDto cmd)
        {
            pendingEvents.Clear();
            CombatCommandResultDto result = new CombatCommandResultDto();

            if (IsBattleEnded)
            {
                result.ErrorMessage = "Trận đấu đã kết thúc!";
                return result;
            }
            if (cmd == null)
            {
                result.ErrorMessage = "Lệnh không hợp lệ.";
                return result;
            }
            if (cmd.ActorSide != ActiveSide)
            {
                result.ErrorMessage = "Chưa đến lượt hành động của bạn!";
                return result;
            }

            switch (cmd.CommandType)
            {
                case CombatCommandType.PlayCard:
                    result.Success = HandlePlayCard(cmd, out string cardErr);
                    result.ErrorMessage = cardErr;
                    break;

                case CombatCommandType.MoveOrInvade:
                    result.Success = HandleMoveOrInvade(cmd, out string moveErr);
                    result.ErrorMessage = moveErr;
                    break;

                case CombatCommandType.EndTurn:
                    result.Success = HandleEndTurn();
                    break;
            }

            if (result.Success && !IsBattleEnded)
            {
                CheckBattleEnd();
                if (!IsBattleEnded && !IsPvpMode && ActiveSide == TeamSide.Player)
                {
                    RefreshEnemyIntents();
                }
            }

            result.Events.AddRange(pendingEvents);
            return result;
        }

        private bool HandlePlayCard(CombatCommandDto cmd, out string error)
        {
            error = string.Empty;
            CardDefinition card = GameCatalog.GetCard(cmd.CardId);
            if (card == null)
            {
                error = $"Không tìm thấy thẻ '{cmd.CardId}'.";
                return false;
            }

            bool isTactical = card.CardType == DomainCardType.Tactical;
            UnitState caster = Grid.FindUnitById(cmd.CasterUnitId);
            if (isTactical)
            {
                List<string> tacticalPool = ActiveSide == TeamSide.Player ? PlayerTacticalCardIds : EnemyTacticalCardIds;
                if (!tacticalPool.Contains(card.CardId))
                {
                    error = "Thẻ chiến thuật không nằm trong bộ bài trận này.";
                    return false;
                }
                if (GetTacticalCooldown(ActiveSide, card.CardId) > 0)
                {
                    error = $"Thẻ đang hồi chiêu ({GetTacticalCooldown(ActiveSide, card.CardId)} lượt).";
                    return false;
                }
                if (caster == null || caster.IsDead || caster.OwnerSide != ActiveSide)
                {
                    List<UnitState> living = Grid.GetLivingUnitsByOwner(ActiveSide);
                    caster = living.Count > 0 ? living[0] : null;
                }
                if (caster == null)
                {
                    error = "Không còn tướng sống để kích hoạt thẻ.";
                    return false;
                }
            }
            else
            {
                if (caster == null || caster.IsDead || caster.OwnerSide != ActiveSide)
                {
                    error = "Tướng sở hữu thẻ không hợp lệ hoặc đã tử trận.";
                    return false;
                }
                if (!caster.CardIds.Contains(card.CardId))
                {
                    error = "Tướng không sở hữu thẻ bài này.";
                    return false;
                }
                if (caster.Statuses.IsStunned())
                {
                    error = $"{caster.UnitName} đang bị Choáng (Stun)!";
                    return false;
                }
                if (caster.HasActedSkillThisTurn)
                {
                    error = $"{caster.UnitName} đã sử dụng kỹ năng trong lượt này rồi (mỗi tướng tối đa 1 skill/lượt)!";
                    return false;
                }
                if (caster.Statuses.IsSilenced() && card.CardType != DomainCardType.BasicAttack)
                {
                    error = $"{caster.UnitName} đang bị Câm lặng, chỉ có thể đánh cơ bản!";
                    return false;
                }
                if (caster.GetCooldown(card.CardId) > 0)
                {
                    error = $"Thẻ đang hồi chiêu ({caster.GetCooldown(card.CardId)} lượt).";
                    return false;
                }
            }

            if (CurrentAP < card.Cost)
            {
                error = $"Không đủ AP (cần {card.Cost}, còn {CurrentAP}).";
                return false;
            }

            UnitState target = ResolveTarget(caster, card, cmd);
            if (target == null && card.TargetRange != DomainTargetRange.AllEnemies && card.TargetRange != DomainTargetRange.AllAllies)
            {
                error = "Mục tiêu không hợp lệ hoặc bị Frontline Lock / Taunt chặn!";
                return false;
            }

            // Deduct cost & set cooldown
            CurrentAP -= card.Cost;
            if (isTactical)
            {
                SetTacticalCooldown(ActiveSide, card.CardId, card.Cooldown);
            }
            else
            {
                caster.HasActedSkillThisTurn = true;
                caster.SetCooldown(card.CardId, card.Cooldown);
                TriggerBleedOnAction(caster);
                if (caster.IsDead)
                {
                    CheckBattleEnd();
                    return true;
                }
            }

            bool isAttackCard = card.DamageMultiplier > 0f || card.FlatDamage > 0;
            if (isAttackCard && CheckBlindMiss(caster))
            {
                EmitEvent(CombatEventKind.Log, caster.UnitId, string.Empty, caster.BoardSide, caster.Row, caster.Col, 0,
                    $"{caster.UnitName} bị Mù → [{card.CardName}] ĐÁNH TRƯỢT!");
                return true;
            }

            float turnBuff = ActiveSide == TeamSide.Player ? PlayerTurnDamageBuff : EnemyTurnDamageBuff;
            CardEffectContext ctx = new CardEffectContext
            {
                Engine = this,
                Caster = caster,
                PrimaryTarget = target ?? caster,
                Card = card,
                TurnDamageBuff = turnBuff
            };

            // Relic #11: Kiếm Tiên Phong (+30% sát thương đòn gây sát thương đầu tiên của phe ta mỗi lượt)
            if (caster.OwnerSide == TeamSide.Player &&
                isAttackCard &&
                !HasTriggeredFirstStrikeThisTurn &&
                HasRelic(TowerAndRelicCatalog.RelicFirstStrike))
            {
                HasTriggeredFirstStrikeThisTurn = true;
                ctx.IsFirstStrikeRelicActive = true;
                EmitRelicTriggered(TowerAndRelicCatalog.RelicFirstStrike, caster, caster.BoardSide, caster.Row, caster.Col, 30);
            }

            // Capture target coordinates before damage resolves (for Lava terrain creation even if target dies)
            bool hasPrimaryTargetCoord = target != null;
            TeamSide primaryBoardSide = target != null ? target.BoardSide : TeamSide.Enemy;
            int primaryRow = target != null ? target.Row : 0;
            int primaryCol = target != null ? target.Col : 0;

            List<(TeamSide Side, int Row, int Col)> capturedAllEnemyCoords = null;
            if (Rules.EnableInteractiveBoard && string.Equals(card.CardId, "CARD_MAGE_ULT", StringComparison.OrdinalIgnoreCase))
            {
                TeamSide oppOwner = caster.OwnerSide == TeamSide.Player ? TeamSide.Enemy : TeamSide.Player;
                List<UnitState> livingOpp = Grid.GetLivingUnitsByOwner(oppOwner);
                capturedAllEnemyCoords = new List<(TeamSide, int, int)>(livingOpp.Count);
                for (int i = 0; i < livingOpp.Count; i++)
                {
                    capturedAllEnemyCoords.Add((livingOpp[i].BoardSide, livingOpp[i].Row, livingOpp[i].Col));
                }
            }

            for (int i = 0; i < card.Effects.Count; i++)
            {
                if (caster.IsDead) break;
                ctx.Spec = card.Effects[i];
                CardEffectRegistry.ExecuteEffect(ctx);
            }

            // Shadow Faction Passive (Lời Nguyền Tro Tàn): hồi +15 HP cho người đánh khi gây sát thương bằng thẻ lên địch dính DoT (tối đa 1 lần/đơn vị/lượt)
            if (!isTactical &&
                ctx.ShadowPassiveDotHitTriggered &&
                CanTriggerShadowFactionPassive(caster))
            {
                shadowPassiveTriggeredUnitIdsThisTurn.Add(caster.UnitId);
                HealUnit(caster, caster, 15);
            }

            // Relic #8: Dao Găm Hút Huyết (Tướng đang Đột kích sân địch gây sát thương kỹ năng tự hồi +35 HP)
            if (ctx.DealtDamageToEnemy &&
                !caster.IsDead &&
                caster.OwnerSide == TeamSide.Player &&
                caster.IsInvading &&
                HasRelic(TowerAndRelicCatalog.RelicFlankLeech))
            {
                HealUnit(caster, caster, 35);
                EmitRelicTriggered(TowerAndRelicCatalog.RelicFlankLeech, caster, caster.BoardSide, caster.Row, caster.Col, 35);
            }

            // Post-effect Stance bonuses (only when EnableStanceAndReactions is enabled)
            if (Rules.EnableStanceAndReactions && !caster.IsDead)
            {
                if (string.Equals(card.CardId, "CARD_PALADIN_BASIC", StringComparison.OrdinalIgnoreCase))
                {
                    if (caster.Row == 0)
                    {
                        AddShield(caster, caster, 20);
                    }
                    else if (caster.Row == 1)
                    {
                        GainAP(1, caster, "CO VU +1 AP");
                    }
                }
                else if (string.Equals(card.CardId, "CARD_SNIPER_BASIC", StringComparison.OrdinalIgnoreCase))
                {
                    if (caster.Row == 0)
                    {
                        AddShield(caster, caster, 15);
                    }
                }
            }

            // Post-effect Terrain creation (only when EnableInteractiveBoard is enabled)
            if (Rules.EnableInteractiveBoard)
            {
                if (string.Equals(card.CardId, "CARD_MAGE_BASIC", StringComparison.OrdinalIgnoreCase) && hasPrimaryTargetCoord)
                {
                    SetTileTerrain(caster, primaryBoardSide, primaryRow, primaryCol, TileTerrainKind.Lava, 2);
                    if (Rules.EnableStanceAndReactions && caster.IsInvading)
                    {
                        if (GridBoardState.IsValidCoordinate(primaryRow, primaryCol - 1))
                        {
                            SetTileTerrain(caster, primaryBoardSide, primaryRow, primaryCol - 1, TileTerrainKind.Lava, 2);
                        }
                        if (GridBoardState.IsValidCoordinate(primaryRow, primaryCol + 1))
                        {
                            SetTileTerrain(caster, primaryBoardSide, primaryRow, primaryCol + 1, TileTerrainKind.Lava, 2);
                        }
                    }
                }
                else if (string.Equals(card.CardId, "CARD_SHADOW_SHAMAN_BASIC", StringComparison.OrdinalIgnoreCase) && hasPrimaryTargetCoord)
                {
                    SetTileTerrain(caster, primaryBoardSide, primaryRow, primaryCol, TileTerrainKind.Lava, 2);
                }
                else if (capturedAllEnemyCoords != null)
                {
                    for (int i = 0; i < capturedAllEnemyCoords.Count; i++)
                    {
                        var coord = capturedAllEnemyCoords[i];
                        SetTileTerrain(caster, coord.Side, coord.Row, coord.Col, TileTerrainKind.Lava, 2);
                    }
                }
            }

            EmitEvent(CombatEventKind.Log, caster.UnitId, target != null ? target.UnitId : string.Empty,
                caster.BoardSide, caster.Row, caster.Col, card.Cost,
                $"{caster.UnitName} sử dụng [{card.CardName}]!");

            return true;
        }

        private UnitState ResolveTarget(UnitState caster, CardDefinition card, CombatCommandDto cmd)
        {
            if (card.TargetRange == DomainTargetRange.Self) return caster;

            UnitState explicitTarget = !string.IsNullOrEmpty(cmd.TargetUnitId)
                ? Grid.FindUnitById(cmd.TargetUnitId)
                : Grid.GetUnitAt(cmd.TargetBoardSide, cmd.TargetRow, cmd.TargetCol);

            List<UnitState> valid = Grid.GetValidTargetsForCard(caster, card);
            if (valid.Count == 0) return null;

            if (explicitTarget != null && valid.Contains(explicitTarget))
            {
                return explicitTarget;
            }
            if (card.TargetRange == DomainTargetRange.AllAllies || card.TargetRange == DomainTargetRange.AllEnemies)
            {
                return valid[0];
            }
            return null;
        }

        private bool HandleMoveOrInvade(CombatCommandDto cmd, out string error)
        {
            error = string.Empty;
            UnitState unit = Grid.FindUnitById(cmd.CasterUnitId);
            if (unit == null || unit.OwnerSide != ActiveSide)
            {
                error = "Không tìm thấy tướng hợp lệ để di chuyển.";
                return false;
            }

            if (!Grid.CanMoveOrInvade(unit, cmd.TargetBoardSide, cmd.TargetRow, cmd.TargetCol, out bool isInvasion, out bool isRetreat, out error))
            {
                return false;
            }

            bool freeByPassive = unit.PassiveId == "PASSIVE_SNIPER_LIGHT_STEP" && !unit.HasUsedFreeMoveThisTurn;
            bool freeByRelic = unit.OwnerSide == TeamSide.Player && !unit.HasUsedFreeMoveThisTurn && HasRelic(TowerAndRelicCatalog.RelicFreeFootwork);
            int moveCost = (freeByPassive || freeByRelic) ? 0 : 1;
            if (CurrentAP < moveCost)
            {
                error = $"Không đủ AP để di chuyển (cần {moveCost}, còn {CurrentAP}).";
                return false;
            }

            CurrentAP -= moveCost;
            if (moveCost == 0 && (freeByPassive || freeByRelic))
            {
                unit.HasUsedFreeMoveThisTurn = true;
                if (!freeByPassive && freeByRelic)
                {
                    EmitRelicTriggered(TowerAndRelicCatalog.RelicFreeFootwork, unit);
                }
            }

            UnitState swappedAlly = Grid.GetUnitAt(cmd.TargetBoardSide, cmd.TargetRow, cmd.TargetCol);
            Grid.ExecuteMoveOrInvade(unit, cmd.TargetBoardSide, cmd.TargetRow, cmd.TargetCol, out isInvasion, out isRetreat, out _);

            if (isInvasion)
            {
                EmitEvent(CombatEventKind.UnitInvaded, unit.UnitId, unit.UnitId, unit.BoardSide, unit.Row, unit.Col, moveCost,
                    $"{unit.UnitName} ĐỘT KÍCH SÂN ĐỊCH tại ({unit.Row + 1}, {unit.Col + 1})! (+25% Sát thương sườn)");
                EmitEvent(CombatEventKind.Banter, unit.UnitId, string.Empty, unit.BoardSide, unit.Row, unit.Col, 0,
                    $"{unit.UnitName}: \"Mở đường thành công! Chặn đứng tuyến tiếp viện của chúng!\"");

                // Relic #1: Chiến Hài Đột Kích (lần đầu mỗi lượt 1 tướng nhảy Đột kích sân địch hồi ngay +1 AP)
                if (unit.OwnerSide == TeamSide.Player &&
                    !HasTriggeredInvadeApRelicThisTurn &&
                    HasRelic(TowerAndRelicCatalog.RelicInvaderMomentum))
                {
                    HasTriggeredInvadeApRelicThisTurn = true;
                    GainAP(1, unit, "CHIEN HAI +1 AP");
                    EmitRelicTriggered(TowerAndRelicCatalog.RelicInvaderMomentum, unit, unit.BoardSide, unit.Row, unit.Col, 1);
                }
            }
            else if (isRetreat)
            {
                EmitEvent(CombatEventKind.UnitRetreated, unit.UnitId, unit.UnitId, unit.BoardSide, unit.Row, unit.Col, moveCost,
                    $"{unit.UnitName} rút lui an toàn về sân nhà ({unit.Row + 1}, {unit.Col + 1}).");
            }
            else
            {
                EmitEvent(CombatEventKind.UnitMoved, unit.UnitId, unit.UnitId, unit.BoardSide, unit.Row, unit.Col, moveCost,
                    $"{unit.UnitName} di chuyển chiến thuật sang ({unit.Row + 1}, {unit.Col + 1}) (-{moveCost} AP).");
            }

            if (Rules.EnableInteractiveBoard)
            {
                TriggerTileEntryEffect(unit);
                if (swappedAlly != null && swappedAlly != unit && !swappedAlly.IsDead)
                {
                    TriggerTileEntryEffect(swappedAlly);
                }
            }

            return true;
        }

        private bool HandleEndTurn()
        {
            EndTurnForSide(ActiveSide);
            if (IsBattleEnded) return true;

            if (IsPvpMode)
            {
                TeamSide nextSide = ActiveSide == TeamSide.Player ? TeamSide.Enemy : TeamSide.Player;
                if (nextSide == TeamSide.Player)
                {
                    TurnNumber++;
                    if (HasFireEnvironment) TriggerFireEnvironment();
                }
                if (!CheckBattleEnd())
                {
                    BeginTurnForSide(nextSide, isFirstTurn: false);
                }
            }
            else
            {
                // Execute AI Enemy Turn deterministically
                BeginTurnForSide(TeamSide.Enemy, isFirstTurn: false);
                if (!IsBattleEnded)
                {
                    ExecuteAiEnemyTurn();
                }
                if (!IsBattleEnded)
                {
                    EndTurnForSide(TeamSide.Enemy);
                    if (HasFireEnvironment)
                    {
                        TriggerFireEnvironment();
                    }
                    if (!CheckBattleEnd())
                    {
                        TurnNumber++;
                        if (MaxTurnsLimit > 0 && TurnNumber > MaxTurnsLimit)
                        {
                            EndBattle(TeamSide.Enemy, "HẾT SỐ LƯỢT GIẢI ĐỐ! Chưa tiêu diệt toàn bộ địch trong lượt quy định.");
                        }
                        else
                        {
                            BeginTurnForSide(TeamSide.Player, isFirstTurn: false);
                        }
                    }
                }
            }

            return true;
        }

        private void BeginTurnForSide(TeamSide side, bool isFirstTurn)
        {
            ActiveSide = side;
            shadowPassiveTriggeredUnitIdsThisTurn.Clear();
            if (side == TeamSide.Player)
            {
                PlayerTurnDamageBuff = 0f;
                HasTriggeredInvadeApRelicThisTurn = false;
                HasTriggeredFirstStrikeThisTurn = false;
            }
            else
            {
                EnemyTurnDamageBuff = 0f;
            }

            List<UnitState> living = Grid.GetLivingUnitsByOwner(side);

            // Vòng đời Khiên chuẩn: xóa Khiên cũ của chính phe này ở ĐẦU lượt mới (sau khi đã đỡ đòn đối thủ)
            // TRƯỚC khi cộng các nguồn Khiên mới đầu lượt (Paladin, Thánh Quang Bảo Hộ, ô Thánh Quang).
            if (!isFirstTurn)
            {
                for (int i = 0; i < living.Count; i++)
                {
                    UnitState u = living[i];
                    if (u != null && !u.IsDead && u.CurrentShield > 0)
                    {
                        u.CurrentShield = 0;
                    }
                }
            }

            int sumAP = 0;
            for (int i = 0; i < living.Count; i++)
            {
                sumAP += living[i].APContribution;
            }
            bool appliedTurn1ApPenalty = false;
            if (isFirstTurn && OverrideStartingAP >= 0)
            {
                sumAP = OverrideStartingAP;
            }
            else if (isFirstTurn && EnableFactionPassives && TurnNumber == 1 && side == TeamSide.Player)
            {
                sumAP = Math.Max(1, sumAP - 2);
                appliedTurn1ApPenalty = true;
            }
            bool triggeredApOverdrive = side == TeamSide.Player && HasRelic(TowerAndRelicCatalog.RelicApOverdrive);
            if (triggeredApOverdrive)
            {
                sumAP += 1;
            }
            MaxAP = sumAP;
            CurrentAP = sumAP;
            if (appliedTurn1ApPenalty)
            {
                EmitEvent(CombatEventKind.Log, string.Empty, string.Empty, side, 0, 0, -2,
                    "Luật cân bằng Lượt 1: Phe đi trước -2 AP.");
            }
            if (triggeredApOverdrive)
            {
                EmitRelicTriggered(TowerAndRelicCatalog.RelicApOverdrive, living.Count > 0 ? living[0] : null, TeamSide.Player, 0, 1, 1);
            }

            // Reduce cooldowns on turn start (except very first turn of match)
            if (!isFirstTurn)
            {
                for (int i = 0; i < living.Count; i++)
                {
                    UnitState u = living[i];
                    List<string> keys = new List<string>(u.CardCooldowns.Keys);
                    for (int k = 0; k < keys.Count; k++)
                    {
                        if (u.CardCooldowns[keys[k]] > 0)
                        {
                            u.CardCooldowns[keys[k]]--;
                        }
                    }
                }

                List<string> tacKeys = new List<string>(TacticalCooldowns.Keys);
                for (int k = 0; k < tacKeys.Count; k++)
                {
                    string key = tacKeys[k];
                    bool belongsToSide = side == TeamSide.Enemy
                        ? key.StartsWith("E|", StringComparison.Ordinal)
                        : !key.StartsWith("E|", StringComparison.Ordinal);
                    if (belongsToSide && TacticalCooldowns[key] > 0)
                    {
                        TacticalCooldowns[key]--;
                    }
                }
            }

            // Status Start Tick (duration--, Poison & Burn)
            for (int i = 0; i < living.Count; i++)
            {
                if (!living[i].IsDead)
                {
                    ProcessTurnStartStatuses(living[i]);
                }
            }

            if (CheckBattleEnd()) return;

            // Hero Passives on turn start
            living = Grid.GetLivingUnitsByOwner(side);
            for (int i = 0; i < living.Count; i++)
            {
                UnitState u = living[i];
                if (u.IsDead) continue;

                u.HasUsedFreeMoveThisTurn = false;
                u.HasActedSkillThisTurn = false;
                u.HasClaimedHolyEntryShieldThisTurn = false;
                if (u.PassiveId == "PASSIVE_PALADIN_MORNING_LIGHT" && u.MaxHP > 0 && u.CurrentHP > u.MaxHP * 0.8f)
                {
                    UnitState lowest = null;
                    int minHp = int.MaxValue;
                    for (int j = 0; j < living.Count; j++)
                    {
                        if (!living[j].IsDead && living[j].CurrentHP < minHp)
                        {
                            minHp = living[j].CurrentHP;
                            lowest = living[j];
                        }
                    }
                    if (lowest != null)
                    {
                        AddShield(u, lowest, 20);
                    }
                }
                else if (u.PassiveId == "PASSIVE_GOBLIN_ROYAL_VOW" && (u.Row == 0 || u.IsInvading))
                {
                    HealUnit(u, u, 40);
                }
            }

            // Light Faction Passive (Thánh Quang Bảo Hộ):
            // Đồng minh % HP thấp nhất nhận +50 Khiên, đồng minh khác +20 Khiên (+15 Khiên nếu đứng trên ô Thánh Quang)
            if (EnableFactionPassives && GetFactionForSide(side) == PvpFaction.Light && living.Count > 0)
            {
                UnitState lowestRatioUnit = null;
                float minRatio = 2.0f;
                for (int i = 0; i < living.Count; i++)
                {
                    UnitState u = living[i];
                    if (u == null || u.IsDead) continue;
                    float ratio = u.MaxHP > 0 ? (float)u.CurrentHP / u.MaxHP : 1f;
                    if (lowestRatioUnit == null || ratio < minRatio || (Math.Abs(ratio - minRatio) < 0.0001f && u.CurrentHP < lowestRatioUnit.CurrentHP))
                    {
                        minRatio = ratio;
                        lowestRatioUnit = u;
                    }
                }

                for (int i = 0; i < living.Count; i++)
                {
                    UnitState u = living[i];
                    if (u == null || u.IsDead) continue;
                    int factionShield = (u == lowestRatioUnit) ? 50 : 20;
                    if (Rules.EnableInteractiveBoard)
                    {
                        TileTerrainState standingTile = Grid.GetTerrain(u.BoardSide, u.Row, u.Col);
                        if (standingTile.Terrain == TileTerrainKind.HolyGround && standingTile.RemainingTurns > 0)
                        {
                            factionShield += 15;
                        }
                    }
                    AddShield(u, u, factionShield);
                    if (u == lowestRatioUnit)
                    {
                        EmitEvent(CombatEventKind.StatusText, u.UnitId, u.UnitId,
                            u.BoardSide, u.Row, u.Col, factionShield, "THÁNH QUANG BẢO HỘ");
                    }
                }
            }

            if (Rules.EnableInteractiveBoard)
            {
                bool hasHolyBastion = side == TeamSide.Player && HasRelic(TowerAndRelicCatalog.RelicHolyBastion);
                int holyShieldAmount = hasHolyBastion ? 60 : 30;
                for (int i = 0; i < living.Count; i++)
                {
                    UnitState u = living[i];
                    if (u.IsDead || u.OwnerSide != u.BoardSide) continue;
                    TileTerrainState tile = Grid.GetTerrain(u.BoardSide, u.Row, u.Col);
                    if (tile.Terrain == TileTerrainKind.HolyGround && tile.RemainingTurns > 0)
                    {
                        AddShield(null, u, holyShieldAmount);
                        if (hasHolyBastion)
                        {
                            EmitRelicTriggered(TowerAndRelicCatalog.RelicHolyBastion, u, u.BoardSide, u.Row, u.Col, holyShieldAmount);
                        }
                    }
                }

                // Relic #4: Nhẫn Dung Nham (đầu mỗi lượt phe ta đặt 1 Ô Dung Nham 2 lượt dưới chân 1 kẻ địch ngẫu nhiên còn sống)
                if (side == TeamSide.Player && HasRelic(TowerAndRelicCatalog.RelicLavaSpreader))
                {
                    List<UnitState> livingEnemies = Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
                    if (livingEnemies.Count > 0)
                    {
                        UnitState pick = livingEnemies[Rng.NextInt(0, livingEnemies.Count)];
                        SetTileTerrain(null, pick.BoardSide, pick.Row, pick.Col, TileTerrainKind.Lava, 2);
                        EmitRelicTriggered(TowerAndRelicCatalog.RelicLavaSpreader, pick);
                    }
                }

                if (!isFirstTurn)
                {
                    TickTerrainsOnBoard(side);
                }
            }

            if (side == TeamSide.Player)
            {
                RefreshEnemyIntents();
            }

            EmitEvent(CombatEventKind.TurnChanged, string.Empty, string.Empty, side, 0, 0, TurnNumber,
                $"LƯỢT {TurnNumber} — {(side == TeamSide.Player ? "PHE TA" : "PHE ĐỊCH")} (AP: {CurrentAP}/{MaxAP})");
        }

        private void EndTurnForSide(TeamSide side)
        {
            List<UnitState> living = Grid.GetLivingUnitsByOwner(side);
            for (int i = 0; i < living.Count; i++)
            {
                if (IsBattleEnded) break;
                UnitState u = living[i];
                if (u.IsDead) continue;
                ProcessTurnEndStatuses(u);
                if (Rules.EnableInteractiveBoard && !u.IsDead)
                {
                    TileTerrainState tile = Grid.GetTerrain(u.BoardSide, u.Row, u.Col);
                    if (tile.Terrain == TileTerrainKind.Lava && tile.RemainingTurns > 0)
                    {
                        ApplyStatus(null, u, DomainStatusType.Burn, 2, 1, 0f, skipNextEndDecay: false, allowReaction: true);
                    }
                }
            }
        }

        private void ProcessTurnStartStatuses(UnitState u)
        {
            for (int i = u.Statuses.Items.Count - 1; i >= 0; i--)
            {
                ActiveStatusState s = u.Statuses.Items[i];
                if (ActiveStatusState.IsDoT(s.Type)) continue;
                if (s.SkipNextStartTick)
                {
                    s.SkipNextStartTick = false;
                    continue;
                }

                s.Duration--;
                if (s.Duration <= 0)
                {
                    DomainStatusType expired = s.Type;
                    u.Statuses.Items.RemoveAt(i);
                    if (expired == DomainStatusType.Taunt && !u.Statuses.HasStatus(DomainStatusType.Taunt)) u.HasTaunt = false;
                    if (expired == DomainStatusType.Root && !u.Statuses.HasStatus(DomainStatusType.Root)) u.IsRooted = false;
                }
            }

            ActiveStatusState poison = u.Statuses.Find(DomainStatusType.Poison);
            if (poison != null && poison.Stack > 0 && !u.IsDead)
            {
                float per = poison.Value > 0f ? poison.Value : 10f;
                int dmg = Math.Max(1, (int)Math.Round(per * poison.Stack, MidpointRounding.AwayFromZero));
                ApplyDamage(null, u, dmg, true, 1.0f, 0);
            }

            ActiveStatusState burn = u.Statuses.Find(DomainStatusType.Burn);
            if (burn != null && burn.Stack > 0 && !u.IsDead)
            {
                float per = burn.Value > 0f ? burn.Value : 12f;
                int dmg = Math.Max(1, (int)Math.Round(per * burn.Stack, MidpointRounding.AwayFromZero));
                ApplyDamage(null, u, dmg, true, 1.0f, 0);
            }
        }

        private void ProcessTurnEndStatuses(UnitState u)
        {
            ActiveStatusState burn = u.Statuses.Find(DomainStatusType.Burn);
            if (burn != null && burn.Stack > 0 && !burn.SkipNextEndDecay && Rng.RollChance(0.5f))
            {
                List<UnitState> neighbors = Grid.GetAdjacentLivingUnitsSameOwner(u);
                if (neighbors.Count > 0)
                {
                    UnitState pick = neighbors[Rng.NextInt(0, neighbors.Count)];
                    ApplyStatus(u, pick, DomainStatusType.Burn, 2, 1, 0f, skipNextEndDecay: true);
                    EmitEvent(CombatEventKind.StatusText, u.UnitId, pick.UnitId, pick.BoardSide, pick.Row, pick.Col, 1, "LÂY THIÊU ĐỐT!");
                }
            }

            for (int i = u.Statuses.Items.Count - 1; i >= 0; i--)
            {
                ActiveStatusState s = u.Statuses.Items[i];
                if (!ActiveStatusState.IsDoT(s.Type)) continue;
                if (s.SkipNextEndDecay)
                {
                    s.SkipNextEndDecay = false;
                    continue;
                }
                s.Stack--;
                if (s.Stack <= 0)
                {
                    u.Statuses.Items.RemoveAt(i);
                }
            }
        }

        private void TriggerBleedOnAction(UnitState actor)
        {
            ActiveStatusState bleed = actor.Statuses.Find(DomainStatusType.Bleed);
            if (bleed != null && bleed.Stack > 0 && !actor.IsDead)
            {
                float per = bleed.Value > 0f ? bleed.Value : 8f;
                int dmg = Math.Max(1, (int)Math.Round(per * bleed.Stack, MidpointRounding.AwayFromZero));
                ApplyDamage(null, actor, dmg, true, 1.0f, 0);
            }
        }

        private void TriggerFireEnvironment()
        {
            List<UnitState> all = new List<UnitState>();
            all.AddRange(Grid.GetLivingUnitsByOwner(TeamSide.Player));
            all.AddRange(Grid.GetLivingUnitsByOwner(TeamSide.Enemy));
            if (all.Count == 0) return;

            UnitState victim = all[Rng.NextInt(0, all.Count)];
            ApplyStatus(null, victim, DomainStatusType.Burn, 2, 1, 0f);
            EmitEvent(CombatEventKind.StatusText, string.Empty, victim.UnitId, victim.BoardSide, victim.Row, victim.Col, 1, "+1 THIÊU ĐỐT (Ải)");
        }

        public void ApplyDamage(UnitState attacker, UnitState target, int rawDamage, bool isTrueDamage, float vulnerabilityMultiplier, int armorPenetration)
        {
            if (target == null || target.IsDead) return;

            if (isTrueDamage)
            {
                int trueLoss = Math.Max(1, rawDamage);
                target.CurrentHP -= trueLoss;
                EmitEvent(CombatEventKind.TrueDamage, attacker != null ? attacker.UnitId : string.Empty, target.UnitId,
                    target.BoardSide, target.Row, target.Col, trueLoss, $"-{trueLoss}");
            }
            else
            {
                int effDef = Math.Max(0, target.CurrentDEF - armorPenetration);
                int minFloor = EnableFactionPassives
                    ? Math.Max(1, (int)Math.Round(rawDamage * 0.20f, MidpointRounding.AwayFromZero))
                    : 1;
                int actual = Math.Max(minFloor, rawDamage - effDef);

                int shieldAbsorbed = 0;
                if (target.CurrentShield > 0)
                {
                    shieldAbsorbed = Math.Min(target.CurrentShield, actual);
                    target.CurrentShield -= shieldAbsorbed;
                    if (shieldAbsorbed > 0)
                    {
                        EmitEvent(CombatEventKind.DamageShield, attacker != null ? attacker.UnitId : string.Empty, target.UnitId,
                            target.BoardSide, target.Row, target.Col, shieldAbsorbed, $"-{shieldAbsorbed}");
                    }
                }

                int overkill = actual - shieldAbsorbed;
                if (overkill > 0)
                {
                    float statusVuln = target.Statuses.GetVulnerabilityMultiplier();
                    float surroundedBonus = target.IsInvading && Grid.CountAdjacentEnemiesOnBoard(target) >= 2 ? 0.15f : 0f;
                    float effectiveVuln = Math.Max(vulnerabilityMultiplier, statusVuln) + surroundedBonus;

                    int hpLoss = (int)Math.Round(overkill * effectiveVuln, MidpointRounding.AwayFromZero);
                    target.CurrentHP -= hpLoss;
                    EmitEvent(CombatEventKind.DamageHP, attacker != null ? attacker.UnitId : string.Empty, target.UnitId,
                        target.BoardSide, target.Row, target.Col, hpLoss, $"-{hpLoss}");
                }

                // Magma Golem Passive: on taking direct attack, gain +15 Shield and reflect 15% DEF true dmg if same board
                if (!target.IsDead && attacker != null && !attacker.IsDead && target.PassiveId == "PASSIVE_GOLEM_LAVA_CRUST")
                {
                    AddShield(target, target, 15);
                    if (attacker.BoardSide == target.BoardSide)
                    {
                        int reflect = Math.Max(1, (int)Math.Round(target.CurrentDEF * 0.15f, MidpointRounding.AwayFromZero));
                        ApplyDamage(null, attacker, reflect, true, 1.0f, 0);
                    }
                }
            }

            if (target.IsDead)
            {
                if (TryInterceptBossDeath(target))
                {
                    return;
                }
                HandleUnitDeath(target);
            }
        }

        public void AddShield(UnitState source, UnitState target, int amount)
        {
            if (target == null || target.IsDead || amount <= 0) return;
            target.CurrentShield += amount;
            EmitEvent(CombatEventKind.ShieldGain, source != null ? source.UnitId : string.Empty, target.UnitId,
                target.BoardSide, target.Row, target.Col, amount, $"+{amount} KHIÊN");
        }

        public void HealUnit(UnitState source, UnitState target, int amount)
        {
            if (target == null || target.IsDead || amount <= 0) return;
            int missing = Math.Max(0, target.MaxHP - target.CurrentHP);
            int actual = Math.Min(amount, missing);
            if (actual > 0)
            {
                target.CurrentHP += actual;
                EmitEvent(CombatEventKind.Heal, source != null ? source.UnitId : string.Empty, target.UnitId,
                    target.BoardSide, target.Row, target.Col, actual, $"+{actual}");
            }
        }

        public void GainAP(int amount, UnitState source = null, string statusText = null)
        {
            if (amount <= 0) return;
            CurrentAP += amount;
            if (source != null)
            {
                EmitEvent(CombatEventKind.StatusText, source.UnitId, source.UnitId,
                    source.BoardSide, source.Row, source.Col, amount,
                    string.IsNullOrEmpty(statusText) ? $"+{amount} AP" : statusText);
            }
        }

        public void SetTileTerrain(UnitState source, TeamSide side, int row, int col, TileTerrainKind kind, int turns)
        {
            if (!GridBoardState.IsValidCoordinate(row, col)) return;
            Grid.SetTerrain(side, row, col, kind, turns);
            string label = kind == TileTerrainKind.Lava
                ? "O DUNG NHAM"
                : (kind == TileTerrainKind.HolyGround ? "O THANH QUANG" : "HET DIA HINH");
            int emitTurns = kind == TileTerrainKind.None ? 0 : Math.Max(0, turns);
            EmitEvent(CombatEventKind.TerrainChanged, source != null ? source.UnitId : string.Empty, string.Empty,
                side, row, col, emitTurns, label);
        }

        private void TickTerrainsOnBoard(TeamSide side)
        {
            for (int r = 0; r < GridBoardState.Rows; r++)
            {
                for (int c = 0; c < GridBoardState.Cols; c++)
                {
                    TileTerrainState state = Grid.GetTerrain(side, r, c);
                    if (state.Terrain == TileTerrainKind.None || state.RemainingTurns <= 0) continue;
                    int nextTurns = state.RemainingTurns - 1;
                    if (nextTurns <= 0)
                    {
                        Grid.SetTerrain(side, r, c, TileTerrainKind.None, 0);
                        EmitEvent(CombatEventKind.TerrainChanged, string.Empty, string.Empty, side, r, c, 0, "HET DIA HINH");
                    }
                    else
                    {
                        Grid.SetTerrain(side, r, c, state.Terrain, nextTurns);
                    }
                }
            }
        }

        public void TriggerTileEntryEffect(UnitState unit)
        {
            if (!Rules.EnableInteractiveBoard || unit == null || unit.IsDead) return;
            TileTerrainState tile = Grid.GetTerrain(unit.BoardSide, unit.Row, unit.Col);
            if (tile.Terrain == TileTerrainKind.None || tile.RemainingTurns <= 0) return;

            if (tile.Terrain == TileTerrainKind.Lava)
            {
                EmitEvent(CombatEventKind.StatusText, string.Empty, unit.UnitId,
                    unit.BoardSide, unit.Row, unit.Col, 50, "DUNG NHAM -50");
                ApplyDamage(null, unit, 50, true, 1.0f, 0);
            }
            else if (tile.Terrain == TileTerrainKind.HolyGround)
            {
                if (unit.OwnerSide == unit.BoardSide)
                {
                    if (!unit.HasClaimedHolyEntryShieldThisTurn)
                    {
                        unit.HasClaimedHolyEntryShieldThisTurn = true;
                        AddShield(null, unit, 20);
                    }
                }
                else
                {
                    if (unit.CurrentShield > 0)
                    {
                        int stripped = Math.Min(40, unit.CurrentShield);
                        unit.CurrentShield -= stripped;
                        EmitEvent(CombatEventKind.DamageShield, string.Empty, unit.UnitId,
                            unit.BoardSide, unit.Row, unit.Col, stripped, $"THANH QUANG -{stripped} KHIEN");
                    }
                    else
                    {
                        for (int i = unit.Statuses.Items.Count - 1; i >= 0; i--)
                        {
                            if (!ActiveStatusState.IsNegative(unit.Statuses.Items[i].Type))
                            {
                                DomainStatusType removedType = unit.Statuses.Items[i].Type;
                                unit.Statuses.Items.RemoveAt(i);
                                if (removedType == DomainStatusType.Taunt && !unit.Statuses.HasStatus(DomainStatusType.Taunt))
                                {
                                    unit.HasTaunt = false;
                                }
                                EmitEvent(CombatEventKind.StatusText, string.Empty, unit.UnitId,
                                    unit.BoardSide, unit.Row, unit.Col, 1, "THANH QUANG XOA BUFF");
                                break;
                            }
                        }
                    }
                }
            }
        }

        public void ExecutePushOrPull(UnitState caster, UnitState target, bool isPush, CardDefinition sourceCard = null)
        {
            if (target == null || target.IsDead) return;

            PushPullOutcome outcome = isPush ? Grid.ForcePushDetailed(target) : Grid.ForcePullDetailed(target);
            switch (outcome.OutcomeKind)
            {
                case PushPullOutcomeKind.BlockedByRoot:
                    if (!string.IsNullOrEmpty(outcome.StatusText))
                    {
                        EmitEvent(CombatEventKind.StatusText, caster != null ? caster.UnitId : string.Empty, target.UnitId,
                            target.BoardSide, target.Row, target.Col, 0, outcome.StatusText);
                    }
                    break;

                case PushPullOutcomeKind.Moved:
                    EmitEvent(CombatEventKind.UnitMoved, caster != null ? caster.UnitId : string.Empty, target.UnitId,
                        target.BoardSide, target.Row, target.Col, 0, outcome.StatusText);
                    OnControlOrDisplaceUsed(caster);
                    if (Rules.EnableInteractiveBoard && !target.IsDead)
                    {
                        TriggerTileEntryEffect(target);
                    }
                    break;

                case PushPullOutcomeKind.HitWall:
                    if (!Rules.EnableInteractiveBoard) return;
                    {
                        int collisionDmg = ComputeCollisionDamage(caster, sourceCard, out bool usedWallCrusher);
                        if (usedWallCrusher)
                        {
                            EmitRelicTriggered(TowerAndRelicCatalog.RelicWallCrusher, caster, target.BoardSide, target.Row, target.Col, 50);
                        }
                        EmitEvent(CombatEventKind.CollisionDamage, caster != null ? caster.UnitId : string.Empty, target.UnitId,
                            target.BoardSide, target.Row, target.Col, collisionDmg, $"VA CHAM TUONG -{collisionDmg}");
                        ApplyDamage(caster, target, collisionDmg, true, 1.0f, 0);
                        OnControlOrDisplaceUsed(caster);
                    }
                    break;

                case PushPullOutcomeKind.HitUnit:
                    if (!Rules.EnableInteractiveBoard) return;
                    {
                        UnitState blocker = outcome.BlockerUnit;
                        int collisionDmg = ComputeCollisionDamage(caster, sourceCard, out bool usedWallCrusher);
                        if (usedWallCrusher)
                        {
                            EmitRelicTriggered(TowerAndRelicCatalog.RelicWallCrusher, caster, target.BoardSide, target.Row, target.Col, 50);
                        }

                        EmitEvent(CombatEventKind.CollisionDamage, caster != null ? caster.UnitId : string.Empty, target.UnitId,
                            target.BoardSide, target.Row, target.Col, collisionDmg, $"VA CHAM -{collisionDmg}");
                        ApplyDamage(caster, target, collisionDmg, true, 1.0f, 0);

                        if (!target.IsDead)
                        {
                            ApplyStatus(caster, target, DomainStatusType.Stun, 1, 1, 0f);
                        }

                        if (blocker != null && !blocker.IsDead)
                        {
                            EmitEvent(CombatEventKind.CollisionDamage, caster != null ? caster.UnitId : string.Empty, blocker.UnitId,
                                blocker.BoardSide, blocker.Row, blocker.Col, collisionDmg, $"VA CHAM -{collisionDmg}");
                            ApplyDamage(caster, blocker, collisionDmg, true, 1.0f, 0);
                        }

                        OnControlOrDisplaceUsed(caster);
                    }
                    break;
            }
        }

        private int ComputeCollisionDamage(UnitState caster, CardDefinition sourceCard, out bool usedWallCrusher)
        {
            usedWallCrusher = false;
            int dmg = 60;
            if (Rules.EnableStanceAndReactions &&
                caster != null &&
                caster.IsInvading &&
                sourceCard != null &&
                string.Equals(sourceCard.CardId, "CARD_GOLEM_BASIC", StringComparison.OrdinalIgnoreCase))
            {
                dmg += 30;
            }
            if (caster != null && caster.OwnerSide == TeamSide.Player && HasRelic(TowerAndRelicCatalog.RelicWallCrusher))
            {
                dmg += 50;
                usedWallCrusher = true;
            }
            return dmg;
        }

        public void ApplyStatus(UnitState source, UnitState target, DomainStatusType type, int duration, int stack, float value, bool skipNextEndDecay = false, bool allowReaction = true)
        {
            if (target == null || target.IsDead) return;
            if (ActiveStatusState.IsNegative(type) && target.Statuses.HasCCImmunity())
            {
                EmitEvent(CombatEventKind.StatusText, source != null ? source.UnitId : string.Empty, target.UnitId,
                    target.BoardSide, target.Row, target.Col, 0, "MIỄN CC!");
                return;
            }

            int safeDur = Math.Max(1, duration);
            int safeStack = type == DomainStatusType.Vulnerability ? 1 : Math.Max(1, stack);
            bool opposingTurn = !ActiveStatusState.IsDoT(type) && target.OwnerSide != ActiveSide;

            ActiveStatusState existing = target.Statuses.Find(type);
            if (existing != null)
            {
                existing.Duration = Math.Max(existing.Duration, safeDur);
                if (type == DomainStatusType.Vulnerability)
                {
                    // Khóa tối đa 1 tầng Vulnerability (+50%), chỉ làm mới Duration
                    existing.Stack = 1;
                }
                else
                {
                    existing.Stack += safeStack;
                }
                if (value > 0f) existing.Value = value;
                if (opposingTurn) existing.SkipNextStartTick = true;
                if (skipNextEndDecay) existing.SkipNextEndDecay = true;
            }
            else
            {
                target.Statuses.Items.Add(new ActiveStatusState
                {
                    Type = type,
                    Duration = safeDur,
                    Stack = safeStack,
                    Value = value,
                    SkipNextStartTick = opposingTurn,
                    SkipNextEndDecay = skipNextEndDecay
                });
            }

            if (type == DomainStatusType.Taunt) target.HasTaunt = true;
            if (type == DomainStatusType.Root) target.IsRooted = true;

            EmitEvent(CombatEventKind.StatusApplied, source != null ? source.UnitId : string.Empty, target.UnitId,
                target.BoardSide, target.Row, target.Col, safeStack, type.ToString(), type);

            // Elemental Reaction #1: NO KHI DOC (Poison + Burn)
            if (allowReaction &&
                Rules.EnableStanceAndReactions &&
                (type == DomainStatusType.Poison || type == DomainStatusType.Burn))
            {
                TryTriggerPoisonBurnReaction(source, target);
            }

            // Mage Passive: Eternal Flame spreads +1 Burn to an adjacent enemy on the same board
            if (!target.IsDead && type == DomainStatusType.Burn && !skipNextEndDecay && source != null && source.PassiveId == "PASSIVE_MAGE_ETERNAL_FLAME")
            {
                List<UnitState> neighbors = Grid.GetAdjacentLivingUnitsSameOwner(target);
                if (neighbors.Count > 0)
                {
                    UnitState extra = neighbors[Rng.NextInt(0, neighbors.Count)];
                    ApplyStatus(null, extra, DomainStatusType.Burn, 2, 1, 0f, skipNextEndDecay: true, allowReaction: allowReaction);
                    EmitEvent(CombatEventKind.StatusText, source.UnitId, extra.UnitId, extra.BoardSide, extra.Row, extra.Col, 1, "+1 LỬA LAN!");
                }
            }
        }

        private void TryTriggerPoisonBurnReaction(UnitState source, UnitState target)
        {
            if (target == null || target.IsDead) return;
            ActiveStatusState poison = target.Statuses.Find(DomainStatusType.Poison);
            ActiveStatusState burn = target.Statuses.Find(DomainStatusType.Burn);
            if (poison == null || poison.Stack <= 0 || burn == null || burn.Stack <= 0) return;

            poison.Stack--;
            if (poison.Stack <= 0) target.Statuses.Items.Remove(poison);

            burn.Stack--;
            if (burn.Stack <= 0) target.Statuses.Items.Remove(burn);

            // Capture neighbors before dealing damage in case target dies and is removed from grid
            List<UnitState> neighbors = Grid.GetAdjacentLivingUnitsSameOwner(target);
            int mainDmg = 45;
            int splashDmg = 25;
            if (target.OwnerSide == TeamSide.Enemy && HasRelic(TowerAndRelicCatalog.RelicToxicCatalyst))
            {
                mainDmg += 35;
                splashDmg += 20;
                EmitRelicTriggered(TowerAndRelicCatalog.RelicToxicCatalyst, target, target.BoardSide, target.Row, target.Col, mainDmg);
            }

            EmitEvent(CombatEventKind.ElementalReaction, source != null ? source.UnitId : string.Empty, target.UnitId,
                target.BoardSide, target.Row, target.Col, mainDmg, "NO KHI DOC!");

            ApplyDamage(source, target, mainDmg, true, 1.0f, 0);
            for (int i = 0; i < neighbors.Count; i++)
            {
                UnitState nb = neighbors[i];
                if (nb != null && !nb.IsDead)
                {
                    ApplyDamage(source, nb, splashDmg, true, 1.0f, 0);
                }
            }
        }

        public void CleanseDebuffs(UnitState target, int maxCount)
        {
            if (target == null || maxCount == 0) return;
            int removed = 0;
            if (maxCount < 0)
            {
                for (int i = target.Statuses.Items.Count - 1; i >= 0; i--)
                {
                    if (ActiveStatusState.IsNegative(target.Statuses.Items[i].Type))
                    {
                        target.Statuses.Items.RemoveAt(i);
                        removed++;
                    }
                }
            }
            else
            {
                List<ActiveStatusState> negs = new List<ActiveStatusState>();
                for (int i = 0; i < target.Statuses.Items.Count; i++)
                {
                    if (ActiveStatusState.IsNegative(target.Statuses.Items[i].Type)) negs.Add(target.Statuses.Items[i]);
                }
                while (removed < maxCount && negs.Count > 0)
                {
                    int idx = Rng.NextInt(0, negs.Count);
                    target.Statuses.Items.Remove(negs[idx]);
                    negs.RemoveAt(idx);
                    removed++;
                }
            }

            if (!target.Statuses.HasStatus(DomainStatusType.Root)) target.IsRooted = false;
            EmitEvent(CombatEventKind.StatusText, target.UnitId, target.UnitId, target.BoardSide, target.Row, target.Col, removed,
                removed > 0 ? $"TẨY {removed} HIỆU ỨNG" : "SẠCH SẼ");
        }

        public void DetonateAllDoTs(UnitState caster, UnitState target)
        {
            if (target == null || target.IsDead) return;
            int total = 0;
            for (int i = target.Statuses.Items.Count - 1; i >= 0; i--)
            {
                ActiveStatusState s = target.Statuses.Items[i];
                if (!ActiveStatusState.IsDoT(s.Type)) continue;
                if (s.Stack > 0)
                {
                    float per = s.Value > 0f ? s.Value : (s.Type == DomainStatusType.Burn ? 12f : (s.Type == DomainStatusType.Bleed ? 8f : 10f));
                    total += Math.Max(1, (int)Math.Round(per * s.Stack, MidpointRounding.AwayFromZero));
                }
                target.Statuses.Items.RemoveAt(i);
            }
            if (total > 0)
            {
                ApplyDamage(caster, target, total, true, 1.0f, 0);
                EmitEvent(CombatEventKind.StatusText, caster != null ? caster.UnitId : string.Empty, target.UnitId,
                    target.BoardSide, target.Row, target.Col, total, $"KÍCH NỔ DoT: -{total}!");
            }
        }

        public void OnControlOrDisplaceUsed(UnitState caster)
        {
            if (caster != null && !caster.IsDead && caster.PassiveId == "PASSIVE_GOLEM_LAVA_CRUST")
            {
                AddShield(caster, caster, 15);
            }
        }

        public void AddTurnDamageBuff(TeamSide side, float bonus)
        {
            if (side == TeamSide.Player) PlayerTurnDamageBuff += bonus;
            else EnemyTurnDamageBuff += bonus;
        }

        private bool CheckBlindMiss(UnitState unit)
        {
            if (unit == null || !unit.Statuses.IsBlinded()) return false;
            if (Rng.RollChance(0.5f))
            {
                EmitEvent(CombatEventKind.Miss, unit.UnitId, unit.UnitId, unit.BoardSide, unit.Row, unit.Col, 0, "TRƯỢT!");
                return true;
            }
            return false;
        }

        private bool TryInterceptBossDeath(UnitState unit)
        {
            if (!unit.IsBoss || unit.BossPhase >= 2) return false;
            ClearTelegraphsForCaster(unit.UnitId);
            unit.BossPhase = 2;
            unit.HasRoyalAuthority = true;

            // Clear old phase 1 minions
            for (int i = 0; i < unit.ActiveMinionIds.Count; i++)
            {
                UnitState m = Grid.FindUnitById(unit.ActiveMinionIds[i]);
                if (m != null && m != unit)
                {
                    m.CurrentHP = 0;
                    Grid.RemoveFromGridCells(m);
                }
            }
            unit.ActiveMinionIds.Clear();

            unit.CurrentHP = unit.MaxHP;
            unit.CurrentDEF = unit.TemplateId == "BOSS_GOBLIN_KING" ? 150 : unit.CurrentDEF + 110;
            ApplyStatus(unit, unit, DomainStatusType.CCImmunity, 99, 1, 0f);

            int summoned = SummonMinionsIntoEmptyEnemyCells(unit, 5);

            string banter;
            if (string.Equals(unit.TemplateId, "BOSS_GOBLIN_KING", StringComparison.OrdinalIgnoreCase))
            {
                banter = "Vua Krag'thar: \"Lũ ngốc Sunsworn! Chính Giáo Hội Aurelia mới là kẻ đang đốt cạn Lõi Nhiệt của thế giới này!\"";
            }
            else if (string.Equals(unit.TemplateId, "BOSS_HUNGRY_SUN", StringComparison.OrdinalIgnoreCase))
            {
                banter = "Mặt Trời Đói Khát: \"ẤN CHÚ TRÊN NGỰC CÁC NGƯƠI THUỘC VỀ LÒ THÁI DƯƠNG! HÃY HIẾN DÂNG SINH LỰC ĐỂ AURELIA BẤT DIỆT!\"";
            }
            else if (string.Equals(unit.TemplateId, "BOSS_SOLARIUS", StringComparison.OrdinalIgnoreCase))
            {
                banter = "Tổng Giám Mục Solarius: \"Kẻ phản nghịch Aurelius! Ta đã giữ cho kinh thành sống sót suốt mười năm — ngọn lửa Nhật Thực sẽ thiêu rụi cả hai tộc!\"";
            }
            else
            {
                banter = $"{unit.UnitName} giải phóng sức mạnh Phase 2!";
            }

            EmitEvent(CombatEventKind.BossPhase2, unit.UnitId, unit.UnitId, unit.BoardSide, unit.Row, unit.Col, summoned,
                $"{unit.UnitName} SANG PHASE 2! Gọi {summoned} hộ vệ (các ô bị Đột kích giữ nguyên không thể triệu hồi)!");
            EmitEvent(CombatEventKind.Banter, unit.UnitId, string.Empty, unit.BoardSide, unit.Row, unit.Col, 0, banter);
            return true;
        }

        private int SummonMinionsIntoEmptyEnemyCells(UnitState boss, int maxCount)
        {
            int spawned = 0;
            string minionTemplate = boss.TemplateId == "BOSS_SOLARIUS" ? "ENEMY_SUN_KNIGHT" : "ENEMY_GOBLIN";
            EnemyDefinition def = GameCatalog.GetEnemy(minionTemplate);

            for (int r = 0; r < GridBoardState.Rows && spawned < maxCount; r++)
            {
                for (int c = 0; c < GridBoardState.Cols && spawned < maxCount; c++)
                {
                    // Note: If a Player unit is INVADING (TeamSide.Enemy, r, c), GetUnitAt != null -> slot denied!
                    if (Grid.GetUnitAt(TeamSide.Enemy, r, c) != null) continue;

                    summonedCounter++;
                    UnitState minion = new UnitState
                    {
                        UnitId = $"SUMMON_{boss.UnitId}_{summonedCounter}",
                        TemplateId = minionTemplate,
                        UnitName = def != null ? $"{def.EnemyName} #{summonedCounter}" : $"Hộ Vệ #{summonedCounter}",
                        OwnerSide = TeamSide.Enemy,
                        BoardSide = TeamSide.Enemy,
                        Row = r,
                        Col = c,
                        MaxHP = def != null ? def.BaseHP : 150,
                        CurrentATK = def != null ? def.BaseATK : 40,
                        CurrentDEF = def != null ? def.BaseDEF : 10,
                        IgnoreFrontlineLock = def != null && def.IgnoreFrontlineLock
                    };
                    minion.CurrentHP = minion.MaxHP;
                    Grid.PlaceUnit(minion, TeamSide.Enemy, r, c);
                    boss.ActiveMinionIds.Add(minion.UnitId);
                    spawned++;
                }
            }
            return spawned;
        }

        private void HandleUnitDeath(UnitState unit)
        {
            ClearTelegraphsForCaster(unit.UnitId);
            unit.CurrentHP = 0;
            unit.HasTaunt = false;
            Grid.RemoveFromGridCells(unit);

            EmitEvent(CombatEventKind.UnitDied, string.Empty, unit.UnitId, unit.BoardSide, unit.Row, unit.Col, 0,
                $"{unit.UnitName} đã bị hạ gục!");

            // Hook 5 — Relic #10 Huy Hiệu Truy Sát (hạ gục 1 địch -> +1 AP & +25 Shield toàn đội phe ta)
            if (unit.OwnerSide == TeamSide.Enemy && HasRelic(TowerAndRelicCatalog.RelicExecutionChain))
            {
                GainAP(1);
                List<UnitState> livingPlayers = Grid.GetLivingUnitsByOwner(TeamSide.Player);
                for (int i = 0; i < livingPlayers.Count; i++)
                {
                    AddShield(null, livingPlayers[i], 25);
                }
                EmitRelicTriggered(TowerAndRelicCatalog.RelicExecutionChain, unit, unit.BoardSide, unit.Row, unit.Col, 25);
            }

            // Hook 5 — Relic #12 Trái Tim Tử Sĩ (tướng phe ta chết -> kích nổ APContribution * 35 sát thương chuẩn toàn địch)
            if (unit.OwnerSide == TeamSide.Player && !isMartyrNovaActive && HasRelic(TowerAndRelicCatalog.RelicMartyrNova))
            {
                int novaDmg = Math.Max(1, unit.APContribution * 35);
                isMartyrNovaActive = true;
                EmitRelicTriggered(TowerAndRelicCatalog.RelicMartyrNova, unit, unit.BoardSide, unit.Row, unit.Col, novaDmg);
                List<UnitState> livingEnemies = Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
                for (int i = 0; i < livingEnemies.Count; i++)
                {
                    if (!livingEnemies[i].IsDead)
                    {
                        ApplyDamage(null, livingEnemies[i], novaDmg, true, 1.0f, 0);
                    }
                }
                isMartyrNovaActive = false;
            }

            // Check Boss Royal Authority break
            if (unit.OwnerSide == TeamSide.Enemy && !unit.IsBoss)
            {
                List<UnitState> livingEnemies = Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
                for (int i = 0; i < livingEnemies.Count; i++)
                {
                    UnitState boss = livingEnemies[i];
                    if (!boss.IsBoss || boss.BossPhase < 2 || !boss.HasRoyalAuthority) continue;
                    boss.ActiveMinionIds.Remove(unit.UnitId);
                    boss.ActiveMinionIds.RemoveAll(id =>
                    {
                        UnitState m = Grid.FindUnitById(id);
                        return m == null || m.IsDead;
                    });
                    if (boss.ActiveMinionIds.Count == 0)
                    {
                        boss.HasRoyalAuthority = false;
                        boss.CurrentDEF = boss.TemplateId == "BOSS_GOBLIN_KING" ? 30 : Math.Max(20, boss.CurrentDEF - 110);
                        for (int s = boss.Statuses.Items.Count - 1; s >= 0; s--)
                        {
                            if (boss.Statuses.Items[s].Type == DomainStatusType.CCImmunity)
                            {
                                boss.Statuses.Items.RemoveAt(s);
                            }
                        }
                        EmitEvent(CombatEventKind.BossArmorBroken, boss.UnitId, boss.UnitId, boss.BoardSide, boss.Row, boss.Col, boss.CurrentDEF,
                            $"PHÁ GIÁP UY QUYỀN! DEF của {boss.UnitName} giảm về {boss.CurrentDEF}!");
                    }
                }
            }
        }

        public void RefreshEnemyIntents()
        {
            CurrentIntents.Clear();
            if (IsPvpMode || EnableCardAiForEnemy || IsBattleEnded) return;

            List<UnitState> enemies = Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
            for (int i = 0; i < enemies.Count; i++)
            {
                UnitState enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;

                EnemyIntentDto intent = PredictEnemyIntent(enemy);
                if (intent != null)
                {
                    CurrentIntents.Add(intent);
                }
            }
        }

        private EnemyIntentDto PredictEnemyIntent(UnitState enemy)
        {
            if (enemy.Statuses.IsStunned())
            {
                return new EnemyIntentDto
                {
                    EnemyUnitId = enemy.UnitId,
                    SkillName = "Bị Choáng",
                    TargetDescription = "Bỏ lượt",
                    SummaryText = "CHOÁNG (Nghỉ)"
                };
            }

            if (enemy.IsBoss)
            {
                if (Rules.EnableInteractiveBoard)
                {
                    TelegraphZoneDto activeZone = FindTelegraphForCaster(enemy.UnitId);
                    if (activeZone != null)
                    {
                        return new EnemyIntentDto
                        {
                            EnemyUnitId = enemy.UnitId,
                            SkillName = activeZone.SkillName,
                            TargetBoardSide = activeZone.TargetBoardSide,
                            TargetRow = activeZone.CenterCell != null ? activeZone.CenterCell.Row : 0,
                            TargetCol = activeZone.CenterCell != null ? activeZone.CenterCell.Col : 1,
                            PredictedDamage = activeZone.Damage,
                            IsBlast = true,
                            StunChancePercent = activeZone.ApplyStunOnHit ? 30 : 0,
                            TargetDescription = $"Vùng đỏ ({activeZone.TargetCells.Count} ô)",
                            SummaryText = $"KÍCH NỔ {activeZone.Damage} (VÙNG ĐỎ)"
                        };
                    }

                    if ((enemy.BossActionTurnCount + 1) % 2 == 0)
                    {
                        int chargeDmg = Math.Max(1, (int)Math.Round(enemy.CurrentATK * 1.55d, MidpointRounding.AwayFromZero));
                        return new EnemyIntentDto
                        {
                            EnemyUnitId = enemy.UnitId,
                            SkillName = "Chùy Hủy Diệt",
                            TargetBoardSide = TeamSide.Player,
                            TargetRow = ResolvePlayerFrontOrBackRow(),
                            TargetCol = 1,
                            PredictedDamage = chargeDmg,
                            IsBlast = true,
                            StunChancePercent = enemy.BossPhase >= 2 ? 30 : 0,
                            TargetDescription = "Tụ lực 2 ô đỏ",
                            SummaryText = "GỒNG CHÙY HỦY DIỆT"
                        };
                    }
                }

                // Check if any Player unit is INVADING the Enemy board -> Boss blasts that invader (Blast Redirect friendly-fire!)
                UnitState invaderTarget = FindInvaderOnBoard(TeamSide.Enemy);
                TeamSide blastBoard = invaderTarget != null ? TeamSide.Enemy : TeamSide.Player;
                int targetCol = invaderTarget != null ? invaderTarget.Col : 1;
                int targetRow = invaderTarget != null ? invaderTarget.Row : ResolvePlayerFrontOrBackRow();
                int stunPct = enemy.BossPhase >= 2 ? 30 : 0;

                return new EnemyIntentDto
                {
                    EnemyUnitId = enemy.UnitId,
                    SkillName = enemy.BossPhase >= 2 ? "Trọng Kích Uy Quyền" : "Đòn Blast",
                    TargetBoardSide = blastBoard,
                    TargetRow = targetRow,
                    TargetCol = targetCol,
                    TargetUnitId = invaderTarget != null ? invaderTarget.UnitId : string.Empty,
                    PredictedDamage = enemy.CurrentATK,
                    IsBlast = true,
                    StunChancePercent = stunPct,
                    TargetDescription = invaderTarget != null ? $"Đánh nhầm ô {invaderTarget.UnitName}!" : $"Hàng {targetRow + 1}",
                    SummaryText = stunPct > 0 ? $"BLAST {enemy.CurrentATK} +30% Choáng" : $"BLAST {enemy.CurrentATK}"
                };
            }

            UnitState target = SelectLowestHpRatioPlayerTarget(enemy);
            return new EnemyIntentDto
            {
                EnemyUnitId = enemy.UnitId,
                SkillName = enemy.TemplateId == "ENEMY_GOBLIN_SHAMAN" ? "Thiêu Đốt Tro Tàn" : "Tập Kích",
                TargetBoardSide = target != null ? target.BoardSide : TeamSide.Player,
                TargetRow = target != null ? target.Row : 0,
                TargetCol = target != null ? target.Col : 0,
                TargetUnitId = target != null ? target.UnitId : string.Empty,
                PredictedDamage = enemy.CurrentATK,
                TargetDescription = target != null ? target.UnitName : "Phe ta",
                SummaryText = $"ĐÁNH {enemy.CurrentATK} → {(target != null ? target.UnitName : "?")}"
            };
        }

        private UnitState FindInvaderOnBoard(TeamSide boardSide)
        {
            List<UnitState> onBoard = Grid.GetLivingUnitsOnBoard(boardSide);
            for (int i = 0; i < onBoard.Count; i++)
            {
                if (onBoard[i].OwnerSide != boardSide)
                {
                    return onBoard[i];
                }
            }
            return null;
        }

        private int ResolvePlayerFrontOrBackRow()
        {
            for (int c = 0; c < GridBoardState.Cols; c++)
            {
                UnitState u = Grid.GetUnitAt(TeamSide.Player, 0, c);
                if (u != null && u.OwnerSide == TeamSide.Player) return 0;
            }
            return 1;
        }

        private UnitState SelectLowestHpRatioPlayerTarget(UnitState attacker)
        {
            List<UnitState> players = Grid.GetLivingUnitsByOwner(TeamSide.Player);
            if (players.Count == 0) return null;

            UnitState best = null;
            float minRatio = 2.0f;
            for (int i = 0; i < players.Count; i++)
            {
                UnitState p = players[i];
                if (!Grid.IsValidSingleTarget(attacker, p, attacker.IgnoreFrontlineLock)) continue;
                if (p.HasTaunt) return p;
                float ratio = p.MaxHP > 0 ? (float)p.CurrentHP / p.MaxHP : 1f;
                if (ratio < minRatio)
                {
                    minRatio = ratio;
                    best = p;
                }
            }
            return best ?? players[0];
        }

        private void ClearTelegraphsForCaster(string casterUnitId)
        {
            if (string.IsNullOrEmpty(casterUnitId) || ActiveTelegraphs.Count == 0) return;
            for (int i = ActiveTelegraphs.Count - 1; i >= 0; i--)
            {
                if (ActiveTelegraphs[i] == null || ActiveTelegraphs[i].CasterUnitId == casterUnitId)
                {
                    ActiveTelegraphs.RemoveAt(i);
                }
            }
        }

        private TelegraphZoneDto FindTelegraphForCaster(string casterUnitId)
        {
            if (string.IsNullOrEmpty(casterUnitId)) return null;
            for (int i = 0; i < ActiveTelegraphs.Count; i++)
            {
                if (ActiveTelegraphs[i] != null && ActiveTelegraphs[i].CasterUnitId == casterUnitId)
                {
                    return ActiveTelegraphs[i];
                }
            }
            return null;
        }

        private bool HasPendingTelegraphForCaster(string casterUnitId)
        {
            return FindTelegraphForCaster(casterUnitId) != null;
        }

        private TelegraphZoneDto CreateBossTelegraphZone(UnitState boss)
        {
            int centerRow = 0;
            int centerCol = 1;
            UnitState anchor = null;

            for (int r = 0; r < GridBoardState.Rows && anchor == null; r++)
            {
                for (int c = 0; c < GridBoardState.Cols; c++)
                {
                    UnitState u = Grid.GetUnitAt(TeamSide.Player, r, c);
                    if (u != null && !u.IsDead && u.OwnerSide == TeamSide.Player)
                    {
                        anchor = u;
                        centerRow = r;
                        centerCol = c;
                        break;
                    }
                }
            }

            int secondCol = -1;
            int[] candidateCols = centerCol == 0
                ? new[] { 1 }
                : (centerCol == 2 ? new[] { 1 } : new[] { 2, 0 });
            for (int i = 0; i < candidateCols.Length; i++)
            {
                UnitState neighbor = Grid.GetUnitAt(TeamSide.Player, centerRow, candidateCols[i]);
                if (neighbor != null && !neighbor.IsDead && neighbor.OwnerSide == TeamSide.Player)
                {
                    secondCol = candidateCols[i];
                    break;
                }
            }
            if (secondCol < 0)
            {
                secondCol = candidateCols[0];
            }

            List<GridCoordDto> cells = new List<GridCoordDto>
            {
                new GridCoordDto(centerRow, centerCol),
                new GridCoordDto(centerRow, secondCol)
            };

            int dmg = Math.Max(1, (int)Math.Round(boss.CurrentATK * 1.55d, MidpointRounding.AwayFromZero));
            return new TelegraphZoneDto
            {
                ZoneId = $"TEL_{boss.UnitId}_{TurnNumber}_{boss.BossActionTurnCount}",
                CasterUnitId = boss.UnitId,
                TargetBoardSide = TeamSide.Player,
                TargetCells = cells,
                CenterCell = new GridCoordDto(centerRow, centerCol),
                SkillName = "Chùy Hủy Diệt",
                Damage = dmg,
                ApplyStunOnHit = boss.BossPhase >= 2,
                SpawnLavaAtCenter = true
            };
        }

        private HashSet<string> ProcessPendingTelegraphsAtEnemyTurnStart()
        {
            HashSet<string> castersActedViaTelegraph = new HashSet<string>();
            if (!Rules.EnableInteractiveBoard || ActiveTelegraphs.Count == 0)
            {
                return castersActedViaTelegraph;
            }

            List<TelegraphZoneDto> pending = new List<TelegraphZoneDto>(ActiveTelegraphs);
            ActiveTelegraphs.Clear();

            for (int i = 0; i < pending.Count; i++)
            {
                if (IsBattleEnded) break;
                TelegraphZoneDto zone = pending[i];
                if (zone == null) continue;

                UnitState caster = Grid.FindUnitById(zone.CasterUnitId);
                if (caster == null || caster.IsDead)
                {
                    continue;
                }

                if (caster.Statuses.IsStunned())
                {
                    EmitEvent(CombatEventKind.TelegraphInterrupted, caster.UnitId, caster.UnitId,
                        caster.BoardSide, caster.Row, caster.Col, 0, "PHA CHIEU TU LUC!");
                    continue;
                }

                castersActedViaTelegraph.Add(caster.UnitId);

                int centerRow = zone.CenterCell != null ? zone.CenterCell.Row : 0;
                int centerCol = zone.CenterCell != null ? zone.CenterCell.Col : 1;
                EmitEvent(CombatEventKind.TelegraphTriggered, caster.UnitId, string.Empty,
                    zone.TargetBoardSide, centerRow, centerCol, zone.Damage, $"{zone.SkillName} KICH NO!");

                int hitCount = 0;
                if (zone.TargetCells != null)
                {
                    for (int c = 0; c < zone.TargetCells.Count; c++)
                    {
                        GridCoordDto coord = zone.TargetCells[c];
                        if (coord == null) continue;
                        UnitState victim = Grid.GetUnitAt(zone.TargetBoardSide, coord.Row, coord.Col);
                        if (victim == null || victim.IsDead || victim == caster || victim.OwnerSide == caster.OwnerSide) continue;

                        hitCount++;
                        ApplyDamage(caster, victim, zone.Damage, false, 1.0f, 0);
                        if (!victim.IsDead && zone.ApplyStunOnHit && Rng.RollChance(0.30f))
                        {
                            ApplyStatus(caster, victim, DomainStatusType.Stun, 1, 1, 0f);
                        }
                    }
                }

                if (zone.SpawnLavaAtCenter && GridBoardState.IsValidCoordinate(centerRow, centerCol))
                {
                    SetTileTerrain(caster, zone.TargetBoardSide, centerRow, centerCol, TileTerrainKind.Lava, 2);
                }

                if (hitCount == 0)
                {
                    EmitEvent(CombatEventKind.StatusText, caster.UnitId, string.Empty,
                        zone.TargetBoardSide, centerRow, centerCol, 0, "NE DON THANH CONG!");
                }

                CheckBattleEnd();
            }

            return castersActedViaTelegraph;
        }

        private void ExecuteAiEnemyTurn()
        {
            if (EnableCardAiForEnemy && !IsPvpMode)
            {
                ExecuteCardAiEnemyTurn();
                return;
            }

            HashSet<string> castersActedViaTelegraph = ProcessPendingTelegraphsAtEnemyTurnStart();
            if (IsBattleEnded) return;

            List<UnitState> enemies = Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
            for (int i = 0; i < enemies.Count; i++)
            {
                if (IsBattleEnded) break;
                UnitState enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;

                if (enemy.Statuses.IsStunned())
                {
                    EmitEvent(CombatEventKind.Log, enemy.UnitId, string.Empty, enemy.BoardSide, enemy.Row, enemy.Col, 0,
                        $"{enemy.UnitName} bị Choáng — bỏ qua lượt!");
                    continue;
                }

                if (castersActedViaTelegraph.Contains(enemy.UnitId))
                {
                    if (enemy.IsBoss)
                    {
                        enemy.BossActionTurnCount++;
                    }
                    continue;
                }

                TriggerBleedOnAction(enemy);
                if (enemy.IsDead)
                {
                    CheckBattleEnd();
                    continue;
                }

                if (CheckBlindMiss(enemy))
                {
                    EmitEvent(CombatEventKind.Log, enemy.UnitId, string.Empty, enemy.BoardSide, enemy.Row, enemy.Col, 0,
                        $"{enemy.UnitName} bị Mù → Đòn tấn công TRƯỢT!");
                    continue;
                }

                if (enemy.IsBoss)
                {
                    if (!enemy.HasSummonedPhase1Minions)
                    {
                        enemy.HasSummonedPhase1Minions = true;
                        SummonMinionsIntoEmptyEnemyCells(enemy, 3);
                    }

                    enemy.BossActionTurnCount++;
                    if (Rules.EnableInteractiveBoard &&
                        enemy.BossActionTurnCount % 2 == 0 &&
                        !HasPendingTelegraphForCaster(enemy.UnitId))
                    {
                        TelegraphZoneDto zone = CreateBossTelegraphZone(enemy);
                        ActiveTelegraphs.Add(zone);
                        EmitEvent(CombatEventKind.TelegraphPlaced, enemy.UnitId, string.Empty,
                            zone.TargetBoardSide, zone.CenterCell.Row, zone.CenterCell.Col, zone.Damage,
                            "GONG CHUY HUY DIET!");
                        CheckBattleEnd();
                        continue;
                    }

                    UnitState invader = FindInvaderOnBoard(TeamSide.Enemy);
                    TeamSide blastBoard = invader != null ? TeamSide.Enemy : TeamSide.Player;
                    int targetCol = invader != null ? invader.Col : 1;
                    int targetRow = invader != null ? invader.Row : ResolvePlayerFrontOrBackRow();

                    List<UnitState> targets = Grid.GetBlastTargets(blastBoard, targetRow, targetCol);
                    for (int t = 0; t < targets.Count; t++)
                    {
                        UnitState hit = targets[t];
                        if (hit == null || hit.IsDead || hit == enemy) continue;
                        // If blasting Enemy board because of Invader, friendly-fire hits adjacent enemies too (never the Boss itself)!
                        if (blastBoard == TeamSide.Player && hit.OwnerSide != TeamSide.Player) continue;

                        bool isCenter = hit.Col == targetCol;
                        int dmg = isCenter ? enemy.CurrentATK : (int)Math.Round(enemy.CurrentATK * 0.5f, MidpointRounding.AwayFromZero);
                        ApplyDamage(enemy, hit, dmg, false, 1.0f, 0);

                        if (!hit.IsDead && enemy.BossPhase >= 2 && Rng.RollChance(0.30f))
                        {
                            ApplyStatus(enemy, hit, DomainStatusType.Stun, 1, 1, 0f);
                        }
                    }

                    if (invader != null)
                    {
                        EmitEvent(CombatEventKind.Banter, enemy.UnitId, invader.UnitId, blastBoard, targetRow, targetCol, 0,
                            $"{enemy.UnitName} đánh Blast vào {invader.UnitName} khiến đạn lan sang đồng đội phe địch!");
                    }
                }
                else
                {
                    UnitState target = SelectLowestHpRatioPlayerTarget(enemy);
                    if (target != null && !target.IsDead)
                    {
                        ApplyDamage(enemy, target, enemy.CurrentATK, false, 1.0f, 0);
                        if (!target.IsDead && enemy.TemplateId == "ENEMY_GOBLIN_SHAMAN")
                        {
                            ApplyStatus(enemy, target, DomainStatusType.Burn, 2, 1, 0f);
                        }
                        if (!target.IsDead && enemy.TemplateId == "ENEMY_GOBLIN_GUARD")
                        {
                            ApplyStatus(enemy, enemy, DomainStatusType.Taunt, 1, 1, 0f);
                        }
                    }
                }

                CheckBattleEnd();
            }
        }

        private void ExecuteCardAiEnemyTurn()
        {
            const int maxCommandsPerTurn = 12;
            HashSet<string> movedUnitIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> rejectedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int step = 0; step < maxCommandsPerTurn && !IsBattleEnded; step++)
            {
                if (CurrentAP <= 0 && !HasAnyFreeBotMoveAvailable(movedUnitIds))
                {
                    break;
                }

                CombatCommandDto bestCmd = SelectBestBotCommand(movedUnitIds, rejectedKeys, out string cmdKey);
                if (bestCmd == null)
                {
                    break;
                }

                bool ok;
                if (bestCmd.CommandType == CombatCommandType.MoveOrInvade)
                {
                    ok = HandleMoveOrInvade(bestCmd, out _);
                    if (ok && !string.IsNullOrEmpty(bestCmd.CasterUnitId))
                    {
                        movedUnitIds.Add(bestCmd.CasterUnitId);
                    }
                }
                else if (bestCmd.CommandType == CombatCommandType.PlayCard)
                {
                    ok = HandlePlayCard(bestCmd, out _);
                }
                else
                {
                    break;
                }

                if (!ok)
                {
                    if (!string.IsNullOrEmpty(cmdKey))
                    {
                        rejectedKeys.Add(cmdKey);
                    }
                    else
                    {
                        break;
                    }
                    continue;
                }

                if (CheckBattleEnd())
                {
                    break;
                }
            }
        }

        private bool HasAnyFreeBotMoveAvailable(HashSet<string> movedUnitIds)
        {
            List<UnitState> allies = Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
            for (int i = 0; i < allies.Count; i++)
            {
                UnitState u = allies[i];
                if (u == null || u.IsDead || movedUnitIds.Contains(u.UnitId)) continue;
                if (u.PassiveId == "PASSIVE_SNIPER_LIGHT_STEP" && !u.HasUsedFreeMoveThisTurn && !u.Statuses.IsStunned() && !Grid.IsUnitRooted(u))
                {
                    return true;
                }
            }
            return false;
        }

        private CombatCommandDto SelectBestBotCommand(
            HashSet<string> movedUnitIds,
            HashSet<string> rejectedKeys,
            out string bestKey)
        {
            bestKey = string.Empty;
            CombatCommandDto bestCmd = null;
            float bestScore = 0f;

            List<UnitState> allies = Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
            List<UnitState> opponents = Grid.GetLivingUnitsByOwner(TeamSide.Player);
            if (allies.Count == 0 || opponents.Count == 0) return null;

            int unactedAttackCapableAllies = 0;
            for (int i = 0; i < allies.Count; i++)
            {
                UnitState a = allies[i];
                if (a != null && !a.IsDead && !a.HasActedSkillThisTurn && !a.Statuses.IsStunned())
                {
                    unactedAttackCapableAllies++;
                }
            }

            // 1. Evaluate Tactical Cards in EnemyTacticalCardIds
            UnitState defaultCaster = allies[0];
            for (int i = 0; i < EnemyTacticalCardIds.Count; i++)
            {
                string cardId = EnemyTacticalCardIds[i];
                CardDefinition card = GameCatalog.GetCard(cardId);
                if (card == null || card.CardType != DomainCardType.Tactical) continue;
                if (CurrentAP < card.Cost || GetTacticalCooldown(TeamSide.Enemy, cardId) > 0) continue;

                List<UnitState> validTargets = Grid.GetValidTargetsForCard(defaultCaster, card);
                if (validTargets.Count == 0) continue;

                for (int t = 0; t < validTargets.Count; t++)
                {
                    UnitState target = validTargets[t];
                    if (target == null || target.IsDead) continue;

                    string key = $"TAC|{cardId}|{target.UnitId}";
                    if (rejectedKeys.Contains(key)) continue;

                    float score = EvaluateBotTacticalCard(card, target, allies, unactedAttackCapableAllies);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestKey = key;
                        bestCmd = new CombatCommandDto
                        {
                            CommandType = CombatCommandType.PlayCard,
                            ActorSide = TeamSide.Enemy,
                            CasterUnitId = defaultCaster.UnitId,
                            CardId = cardId,
                            TargetBoardSide = target.BoardSide,
                            TargetRow = target.Row,
                            TargetCol = target.Col,
                            TargetUnitId = target.UnitId
                        };
                    }
                }
            }

            // 2. Evaluate Smart Movement / Cross-Grid Invasion
            for (int i = 0; i < allies.Count; i++)
            {
                UnitState u = allies[i];
                if (u == null || u.IsDead || movedUnitIds.Contains(u.UnitId)) continue;
                if (u.Statuses.IsStunned() || Grid.IsUnitRooted(u)) continue;

                bool freeMove = u.PassiveId == "PASSIVE_SNIPER_LIGHT_STEP" && !u.HasUsedFreeMoveThisTurn;
                int moveCost = freeMove ? 0 : 1;
                if (CurrentAP < moveCost) continue;

                TileTerrainState currentTile = Rules.EnableInteractiveBoard
                    ? Grid.GetTerrain(u.BoardSide, u.Row, u.Col)
                    : default;
                bool standingOnLava = currentTile.Terrain == TileTerrainKind.Lava && currentTile.RemainingTurns > 0;

                // 2a. Escape Lava tile onto a safe home cell
                if (standingOnLava)
                {
                    for (int r = 0; r < GridBoardState.Rows; r++)
                    {
                        for (int c = 0; c < GridBoardState.Cols; c++)
                        {
                            if (!Grid.CanMoveOrInvade(u, TeamSide.Enemy, r, c, out _, out _, out _)) continue;
                            TileTerrainState destTile = Grid.GetTerrain(TeamSide.Enemy, r, c);
                            if (destTile.Terrain == TileTerrainKind.Lava && destTile.RemainingTurns > 0) continue;
                            UnitState occ = Grid.GetUnitAt(TeamSide.Enemy, r, c);
                            if (occ != null) continue;

                            string key = $"MOV|{u.UnitId}|E|{r}|{c}";
                            if (rejectedKeys.Contains(key)) continue;

                            float score = 88f + (destTile.Terrain == TileTerrainKind.HolyGround ? 10f : 0f);
                            if (score > bestScore)
                            {
                                bestScore = score;
                                bestKey = key;
                                bestCmd = new CombatCommandDto
                                {
                                    CommandType = CombatCommandType.MoveOrInvade,
                                    ActorSide = TeamSide.Enemy,
                                    CasterUnitId = u.UnitId,
                                    TargetBoardSide = TeamSide.Enemy,
                                    TargetRow = r,
                                    TargetCol = c
                                };
                            }
                        }
                    }
                }

                // 2b. Opportunistic Invasion for flank-oriented units that haven't acted yet
                bool prefersInvasion = string.Equals(u.TemplateId, "Assassin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(u.TemplateId, "ShadowAshScout", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(u.TemplateId, "ShadowKragthar", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(u.TemplateId, "Sniper", StringComparison.OrdinalIgnoreCase);

                if (prefersInvasion && !u.IsInvading && !u.HasActedSkillThisTurn && (freeMove || CurrentAP >= 3))
                {
                    for (int r = 0; r < GridBoardState.Rows; r++)
                    {
                        for (int c = 0; c < GridBoardState.Cols; c++)
                        {
                            if (!Grid.CanMoveOrInvade(u, TeamSide.Player, r, c, out bool isInv, out _, out _) || !isInv) continue;
                            if (Rules.EnableInteractiveBoard)
                            {
                                TileTerrainState destTile = Grid.GetTerrain(TeamSide.Player, r, c);
                                if (destTile.Terrain == TileTerrainKind.Lava && destTile.RemainingTurns > 0) continue;
                            }

                            string key = $"MOV|{u.UnitId}|P|{r}|{c}";
                            if (rejectedKeys.Contains(key)) continue;

                            float score = freeMove ? 78f : 62f;
                            if (score > bestScore)
                            {
                                bestScore = score;
                                bestKey = key;
                                bestCmd = new CombatCommandDto
                                {
                                    CommandType = CombatCommandType.MoveOrInvade,
                                    ActorSide = TeamSide.Enemy,
                                    CasterUnitId = u.UnitId,
                                    TargetBoardSide = TeamSide.Player,
                                    TargetRow = r,
                                    TargetCol = c
                                };
                            }
                        }
                    }
                }
            }

            // 3. Evaluate Unit Cards (Basic / Skill / Ultimate)
            for (int i = 0; i < allies.Count; i++)
            {
                UnitState u = allies[i];
                if (u == null || u.IsDead || u.HasActedSkillThisTurn || u.Statuses.IsStunned()) continue;

                bool isSilenced = u.Statuses.IsSilenced();
                for (int c = 0; c < u.CardIds.Count; c++)
                {
                    string cardId = u.CardIds[c];
                    CardDefinition card = GameCatalog.GetCard(cardId);
                    if (card == null) continue;
                    if (CurrentAP < card.Cost || u.GetCooldown(cardId) > 0) continue;
                    if (isSilenced && card.CardType != DomainCardType.BasicAttack) continue;

                    List<UnitState> validTargets = Grid.GetValidTargetsForCard(u, card);
                    if (validTargets.Count == 0) continue;

                    for (int t = 0; t < validTargets.Count; t++)
                    {
                        UnitState target = validTargets[t];
                        if (target == null || target.IsDead) continue;

                        string key = $"CARD|{u.UnitId}|{cardId}|{target.UnitId}";
                        if (rejectedKeys.Contains(key)) continue;

                        float score = EvaluateBotUnitCard(u, card, target, allies, opponents, unactedAttackCapableAllies);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestKey = key;
                            bestCmd = new CombatCommandDto
                            {
                                CommandType = CombatCommandType.PlayCard,
                                ActorSide = TeamSide.Enemy,
                                CasterUnitId = u.UnitId,
                                CardId = cardId,
                                TargetBoardSide = target.BoardSide,
                                TargetRow = target.Row,
                                TargetCol = target.Col,
                                TargetUnitId = target.UnitId
                            };
                        }
                    }
                }
            }

            return bestCmd;
        }

        private float EvaluateBotTacticalCard(CardDefinition card, UnitState target, List<UnitState> allies, int unactedAllies)
        {
            if (card == null || target == null) return 0f;

            if (string.Equals(card.CardId, "CARD_TACTICAL_CLEANSE", StringComparison.OrdinalIgnoreCase))
            {
                bool hasHardDebuff = target.Statuses.IsStunned()
                    || target.Statuses.IsSilenced()
                    || target.Statuses.IsRooted()
                    || target.Statuses.IsBlinded()
                    || target.Statuses.HasStatus(DomainStatusType.Vulnerability);
                int dotStacks = CountTotalDotStacks(target);
                if (!hasHardDebuff && dotStacks < 2) return 0f;
                return (target.Statuses.IsStunned() || target.Statuses.IsSilenced()) ? 105f : 78f;
            }

            if (string.Equals(card.CardId, "CARD_TACTICAL_HEAL", StringComparison.OrdinalIgnoreCase))
            {
                float ratio = target.MaxHP > 0 ? (float)target.CurrentHP / target.MaxHP : 1f;
                if (ratio >= 0.75f) return 0f;
                return ratio < 0.45f ? 96f : 72f;
            }

            if (string.Equals(card.CardId, "CARD_TACTICAL_SHIELD", StringComparison.OrdinalIgnoreCase))
            {
                float ratio = target.MaxHP > 0 ? (float)target.CurrentHP / target.MaxHP : 1f;
                bool isFrontlineOrLow = target.Row == 0 || ratio < 0.78f;
                if (!isFrontlineOrLow || target.CurrentShield >= 150) return 0f;
                return ratio < 0.55f ? 84f : 62f;
            }

            if (string.Equals(card.CardId, "CARD_TACTICAL_ATTACK_UP", StringComparison.OrdinalIgnoreCase))
            {
                if (EnemyTurnDamageBuff > 0.01f || unactedAllies < 2 || CurrentAP < card.Cost + 2) return 0f;
                return 92f;
            }

            if (string.Equals(card.CardId, "CARD_SHADOW_FRENZY", StringComparison.OrdinalIgnoreCase))
            {
                if (EnemyTurnDamageBuff > 0.01f || unactedAllies < 2 || CurrentAP < card.Cost + 2) return 0f;
                int healthyCount = 0;
                for (int i = 0; i < allies.Count; i++)
                {
                    if (allies[i] != null && !allies[i].IsDead && allies[i].CurrentHP > 220) healthyCount++;
                }
                if (healthyCount < 2) return 0f;
                return 94f;
            }

            if (string.Equals(card.CardId, "CARD_SHADOW_SIPHON", StringComparison.OrdinalIgnoreCase))
            {
                float lowestAllyRatio = 1f;
                for (int i = 0; i < allies.Count; i++)
                {
                    UnitState a = allies[i];
                    if (a == null || a.IsDead || a.MaxHP <= 0) continue;
                    float r = (float)a.CurrentHP / a.MaxHP;
                    if (r < lowestAllyRatio) lowestAllyRatio = r;
                }
                bool lethal = target.CurrentHP <= 75;
                if (!lethal && lowestAllyRatio >= 0.75f) return 0f;
                return lethal ? 125f : (lowestAllyRatio < 0.45f ? 95f : 76f);
            }

            if (string.Equals(card.CardId, "CARD_SHADOW_CURSE", StringComparison.OrdinalIgnoreCase))
            {
                if (target.Statuses.HasCCImmunity()) return 0f;
                bool alreadyVuln = target.Statuses.HasStatus(DomainStatusType.Vulnerability);
                return alreadyVuln ? 38f : (80f + target.CurrentATK * 0.12f);
            }

            if (string.Equals(card.CardId, "CARD_SHADOW_PLAGUE", StringComparison.OrdinalIgnoreCase))
            {
                List<UnitState> blastHits = Grid.GetBlastTargets(target.BoardSide, target.Row, target.Col);
                int enemyHits = 0;
                for (int i = 0; i < blastHits.Count; i++)
                {
                    if (blastHits[i] != null && !blastHits[i].IsDead && blastHits[i].OwnerSide != TeamSide.Enemy)
                    {
                        enemyHits++;
                    }
                }
                if (enemyHits <= 0) return 0f;
                return enemyHits >= 2 ? 86f : 60f;
            }

            return 0f;
        }

        private float EvaluateBotUnitCard(
            UnitState caster,
            CardDefinition card,
            UnitState target,
            List<UnitState> allies,
            List<UnitState> opponents,
            int unactedAllies)
        {
            if (caster == null || card == null || target == null) return 0f;

            // Support / Defensive / Buff skills
            if (card.DamageMultiplier <= 0f && card.FlatDamage <= 0)
            {
                float score = 20f;
                bool hasTauntEffect = false;
                bool hasShieldEffect = false;
                bool hasCleanseEffect = false;
                bool hasHealEffect = false;
                bool hasDmgBuffEffect = false;

                for (int i = 0; i < card.Effects.Count; i++)
                {
                    CardEffectSpec sp = card.Effects[i];
                    if (sp.Kind == CardEffectKind.ApplyStatus && sp.StatusType == DomainStatusType.Taunt) hasTauntEffect = true;
                    if (sp.Kind == CardEffectKind.Shield) hasShieldEffect = true;
                    if (sp.Kind == CardEffectKind.Cleanse) hasCleanseEffect = true;
                    if (sp.Kind == CardEffectKind.Heal) hasHealEffect = true;
                    if (sp.Kind == CardEffectKind.TurnDamageBuff) hasDmgBuffEffect = true;
                }

                if (hasDmgBuffEffect)
                {
                    if (unactedAllies >= 2 && CurrentAP >= card.Cost + 1) score += 68f;
                    else score += 18f;
                }

                if (hasTauntEffect)
                {
                    if (!caster.HasTaunt) score += 52f;
                    else score -= 10f;
                }

                if (hasShieldEffect)
                {
                    UnitState shieldTarget = card.TargetRange == DomainTargetRange.Self ? caster : target;
                    float ratio = shieldTarget.MaxHP > 0 ? (float)shieldTarget.CurrentHP / shieldTarget.MaxHP : 1f;
                    if (ratio < 0.80f || shieldTarget.Row == 0) score += 32f + (1f - ratio) * 28f;
                    else score += 10f;
                }

                if (hasCleanseEffect)
                {
                    bool debuffed = target.Statuses.IsStunned() || target.Statuses.IsSilenced() || target.Statuses.IsRooted() ||
                                    target.Statuses.IsBlinded() || CountTotalDotStacks(target) >= 2;
                    if (debuffed) score += 45f;
                }

                if (hasHealEffect)
                {
                    int injuredCount = 0;
                    for (int i = 0; i < allies.Count; i++)
                    {
                        if (allies[i] != null && !allies[i].IsDead && allies[i].MaxHP > 0 && allies[i].CurrentHP < allies[i].MaxHP * 0.80f)
                        {
                            injuredCount++;
                        }
                    }
                    if (injuredCount > 0) score += 25f + injuredCount * 15f;
                }

                return score;
            }

            // Offensive cards
            float effMult = Math.Max(0.75f, card.DamageMultiplier);
            float buffFactor = 1f + EnemyTurnDamageBuff + (caster.IsInvading ? 0.25f : 0f);
            int rawEst = (int)Math.Round((card.FlatDamage + caster.CurrentATK * effMult) * buffFactor, MidpointRounding.AwayFromZero);
            int effDef = Math.Max(0, target.CurrentDEF - card.ArmorPenetration);
            int estDmg = Math.Max(1, rawEst - effDef);

            float offScore = 35f + estDmg * 0.35f;

            // Bonus for multi-target hits
            if (card.TargetRange == DomainTargetRange.AllEnemies)
            {
                offScore += opponents.Count * 24f;
            }
            else if (card.TargetRange == DomainTargetRange.BlastRow)
            {
                List<UnitState> blast = Grid.GetBlastTargets(target.BoardSide, target.Row, target.Col);
                int hitOpp = 0;
                for (int i = 0; i < blast.Count; i++)
                {
                    if (blast[i] != null && !blast[i].IsDead && blast[i].OwnerSide != TeamSide.Enemy) hitOpp++;
                }
                offScore += Math.Max(0, hitOpp - 1) * 28f;
            }
            else if (card.TargetRange == DomainTargetRange.PierceColumn)
            {
                List<UnitState> pierce = Grid.GetPierceTargets(target.BoardSide, target.Col);
                int hitOpp = 0;
                for (int i = 0; i < pierce.Count; i++)
                {
                    if (pierce[i] != null && !pierce[i].IsDead && pierce[i].OwnerSide != TeamSide.Enemy) hitOpp++;
                }
                offScore += Math.Max(0, hitOpp - 1) * 32f;
            }

            // Finish low HP target
            int effHp = target.CurrentHP + target.CurrentShield;
            if (estDmg >= effHp)
            {
                offScore += 62f;
            }
            else
            {
                float hpRatio = target.MaxHP > 0 ? (float)target.CurrentHP / target.MaxHP : 1f;
                offScore += (1f - hpRatio) * 30f + target.CurrentATK * 0.12f;
            }

            // Secondary card effects valuation
            for (int i = 0; i < card.Effects.Count; i++)
            {
                CardEffectSpec sp = card.Effects[i];
                switch (sp.Kind)
                {
                    case CardEffectKind.DetonateDoTs:
                    {
                        int dotStacks = CountTotalDotStacks(target);
                        if (dotStacks >= 2) offScore += 45f + dotStacks * 14f;
                        else if (dotStacks == 1) offScore += 12f;
                        else if (estDmg < effHp) offScore -= 28f;
                        break;
                    }
                    case CardEffectKind.ConditionalStunOnHpLoss:
                        if (target.CurrentShield == 0 && !target.Statuses.HasCCImmunity()) offScore += 24f;
                        break;
                    case CardEffectKind.ApplyStatus:
                        if (sp.ApplyToSelf)
                        {
                            offScore += 14f;
                        }
                        else if (!target.Statuses.HasCCImmunity())
                        {
                            offScore += ActiveStatusState.IsDoT(sp.StatusType) ? 16f : 22f;
                        }
                        break;
                    case CardEffectKind.LifestealDamage:
                    case CardEffectKind.AllEnemiesLifestealDamage:
                        if (caster.MaxHP > 0 && caster.CurrentHP < caster.MaxHP * 0.80f) offScore += 22f;
                        break;
                    case CardEffectKind.Shield:
                        offScore += 16f;
                        break;
                    case CardEffectKind.ForcePush:
                    case CardEffectKind.ForcePull:
                        if (Rules.EnableInteractiveBoard) offScore += 18f;
                        break;
                }
            }

            // Prefer using impactful Skill/Ult when affordable so Bot feels tactical
            if (card.CardType == DomainCardType.Skill) offScore += 10f;
            else if (card.CardType == DomainCardType.Ultimate) offScore += 14f;

            return offScore;
        }

        private static int CountTotalDotStacks(UnitState unit)
        {
            if (unit == null) return 0;
            int total = 0;
            for (int i = 0; i < unit.Statuses.Items.Count; i++)
            {
                ActiveStatusState s = unit.Statuses.Items[i];
                if (ActiveStatusState.IsDoT(s.Type) && s.Stack > 0)
                {
                    total += s.Stack;
                }
            }
            return total;
        }

        public bool CheckBattleEnd()
        {
            if (IsBattleEnded) return true;
            int alivePlayers = Grid.GetLivingUnitsByOwner(TeamSide.Player).Count;
            int aliveEnemies = Grid.GetLivingUnitsByOwner(TeamSide.Enemy).Count;

            if (aliveEnemies == 0)
            {
                EndBattle(TeamSide.Player, "CHIẾN THẮNG! Toàn bộ kẻ địch đã bị tiêu diệt!");
                return true;
            }
            if (alivePlayers == 0)
            {
                EndBattle(TeamSide.Enemy, "THẤT BẠI! Toàn bộ đội hình phe ta đã gục ngã...");
                return true;
            }
            return false;
        }

        private void EndBattle(TeamSide winner, string msg)
        {
            IsBattleEnded = true;
            HasWinner = true;
            WinnerSide = winner;
            EmitEvent(CombatEventKind.BattleEnded, string.Empty, string.Empty, winner, 0, 0, winner == TeamSide.Player ? 1 : 0, msg);
        }

        public int GetTacticalCooldown(string cardId)
        {
            return GetTacticalCooldown(TeamSide.Player, cardId);
        }

        public int GetTacticalCooldown(TeamSide side, string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return 0;
            string key = ResolveTacticalCooldownKey(side, cardId);
            return TacticalCooldowns.TryGetValue(key, out int cd) ? cd : 0;
        }

        public void SetTacticalCooldown(string cardId, int cd)
        {
            SetTacticalCooldown(TeamSide.Player, cardId, cd);
        }

        public void SetTacticalCooldown(TeamSide side, string cardId, int cd)
        {
            if (string.IsNullOrEmpty(cardId)) return;
            TacticalCooldowns[ResolveTacticalCooldownKey(side, cardId)] = Math.Max(0, cd);
        }

        private static string ResolveTacticalCooldownKey(TeamSide side, string cardId)
        {
            return side == TeamSide.Enemy ? "E|" + cardId : cardId;
        }

        public void EmitEvent(CombatEventKind kind, string srcId, string dstId, TeamSide side, int row, int col, int amount, string text, DomainStatusType statusType = DomainStatusType.Stun)
        {
            pendingEvents.Add(new CombatEventDto
            {
                Kind = kind,
                SourceUnitId = srcId ?? string.Empty,
                TargetUnitId = dstId ?? string.Empty,
                BoardSide = side,
                Row = row,
                Col = col,
                Amount = amount,
                Text = text ?? string.Empty,
                StatusType = statusType
            });
        }

        public BattleSnapshotDto ExportSnapshot()
        {
            BattleSnapshotDto snap = new BattleSnapshotDto
            {
                MatchId = MatchId,
                RngState = Rng.State,
                GameMode = GameMode,
                StageId = StageId,
                TurnNumber = TurnNumber,
                ActiveSide = ActiveSide,
                CurrentAP = CurrentAP,
                MaxAP = MaxAP,
                PlayerTurnDamageBuff = PlayerTurnDamageBuff,
                EnemyTurnDamageBuff = EnemyTurnDamageBuff,
                IsPvpMode = IsPvpMode,
                HasFireEnvironment = HasFireEnvironment,
                MaxTurnsLimit = MaxTurnsLimit,
                PlayerFaction = PlayerFaction,
                EnemyFaction = EnemyFaction,
                EnableFactionPassives = EnableFactionPassives,
                EnableCardAiForEnemy = EnableCardAiForEnemy,
                IsBattleEnded = IsBattleEnded,
                HasWinner = HasWinner,
                WinnerSide = WinnerSide,
                Rules = Rules != null ? Rules.Clone() : BattleRulesConfig.CreateClassic()
            };
            snap.ActiveRelicIds.AddRange(ActiveRelicIds);
            snap.Tiles = Grid.ExportTerrains();
            for (int i = 0; i < ActiveTelegraphs.Count; i++)
            {
                if (ActiveTelegraphs[i] != null)
                {
                    snap.Telegraphs.Add(ActiveTelegraphs[i].Clone());
                }
            }
            snap.PlayerTacticalCardIds.AddRange(PlayerTacticalCardIds);
            snap.EnemyTacticalCardIds.AddRange(EnemyTacticalCardIds);
            foreach (KeyValuePair<string, int> kv in TacticalCooldowns)
            {
                snap.TacticalCooldowns.Add(new CardCooldownDto { CardId = kv.Key, RemainingCooldown = kv.Value });
            }

            for (int i = 0; i < Grid.AllUnits.Count; i++)
            {
                UnitState u = Grid.AllUnits[i];
                UnitSnapshotDto us = new UnitSnapshotDto
                {
                    UnitId = u.UnitId,
                    TemplateId = u.TemplateId,
                    UnitName = u.UnitName,
                    OwnerSide = u.OwnerSide,
                    BoardSide = u.BoardSide,
                    Row = u.Row,
                    Col = u.Col,
                    IsBoss = u.IsBoss,
                    MaxHP = u.MaxHP,
                    CurrentHP = u.CurrentHP,
                    CurrentShield = u.CurrentShield,
                    CurrentATK = u.CurrentATK,
                    CurrentDEF = u.CurrentDEF,
                    APContribution = u.APContribution,
                    HasTaunt = u.HasTaunt,
                    IsRooted = u.IsRooted,
                    IgnoreFrontlineLock = u.IgnoreFrontlineLock,
                    HasUsedFreeMoveThisTurn = u.HasUsedFreeMoveThisTurn,
                    HasActedSkillThisTurn = u.HasActedSkillThisTurn,
                    HasClaimedHolyEntryShieldThisTurn = u.HasClaimedHolyEntryShieldThisTurn,
                    PassiveId = u.PassiveId,
                    BossPhase = u.BossPhase,
                    BossActionTurnCount = u.BossActionTurnCount,
                    HasRoyalAuthority = u.HasRoyalAuthority,
                    HasSummonedPhase1Minions = u.HasSummonedPhase1Minions
                };
                us.CardIds.AddRange(u.CardIds);
                foreach (KeyValuePair<string, int> kv in u.CardCooldowns)
                {
                    us.Cooldowns.Add(new CardCooldownDto { CardId = kv.Key, RemainingCooldown = kv.Value });
                }
                for (int s = 0; s < u.Statuses.Items.Count; s++)
                {
                    ActiveStatusState st = u.Statuses.Items[s];
                    us.Statuses.Add(new ActiveStatusDto
                    {
                        Type = st.Type,
                        Duration = st.Duration,
                        Stack = st.Stack,
                        Value = st.Value,
                        SkipNextStartTick = st.SkipNextStartTick,
                        SkipNextEndDecay = st.SkipNextEndDecay
                    });
                }
                snap.Units.Add(us);
            }

            snap.Intents.AddRange(CurrentIntents);
            return snap;
        }
    }
}
