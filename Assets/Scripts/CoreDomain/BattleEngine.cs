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
        public bool IsBattleEnded;
        public bool HasWinner;
        public TeamSide WinnerSide;

        public readonly GridBoardState Grid = new GridBoardState();
        public readonly List<string> PlayerTacticalCardIds = new List<string>();
        public readonly List<string> EnemyTacticalCardIds = new List<string>();
        public readonly Dictionary<string, int> TacticalCooldowns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public readonly List<EnemyIntentDto> CurrentIntents = new List<EnemyIntentDto>();

        private readonly List<CombatEventDto> pendingEvents = new List<CombatEventDto>();
        private int summonedCounter = 0;

        public void Initialize(BattleStartConfigDto config)
        {
            GameCatalog.EnsureInitialized();
            Grid.Clear();
            pendingEvents.Clear();
            TacticalCooldowns.Clear();
            CurrentIntents.Clear();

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
            IsBattleEnded = false;
            HasWinner = false;
            summonedCounter = 0;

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
                if (GetTacticalCooldown(card.CardId) > 0)
                {
                    error = $"Thẻ đang hồi chiêu ({GetTacticalCooldown(card.CardId)} lượt).";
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
                SetTacticalCooldown(card.CardId, card.Cooldown);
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

            for (int i = 0; i < card.Effects.Count; i++)
            {
                if (caster.IsDead) break;
                ctx.Spec = card.Effects[i];
                CardEffectRegistry.ExecuteEffect(ctx);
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

            int moveCost = (unit.PassiveId == "PASSIVE_SNIPER_LIGHT_STEP" && !unit.HasUsedFreeMoveThisTurn) ? 0 : 1;
            if (CurrentAP < moveCost)
            {
                error = $"Không đủ AP để di chuyển (cần {moveCost}, còn {CurrentAP}).";
                return false;
            }

            CurrentAP -= moveCost;
            if (moveCost == 0 && unit.PassiveId == "PASSIVE_SNIPER_LIGHT_STEP")
            {
                unit.HasUsedFreeMoveThisTurn = true;
            }

            Grid.ExecuteMoveOrInvade(unit, cmd.TargetBoardSide, cmd.TargetRow, cmd.TargetCol, out isInvasion, out isRetreat, out _);

            if (isInvasion)
            {
                EmitEvent(CombatEventKind.UnitInvaded, unit.UnitId, unit.UnitId, unit.BoardSide, unit.Row, unit.Col, moveCost,
                    $"{unit.UnitName} ĐỘT KÍCH SÂN ĐỊCH tại ({unit.Row + 1}, {unit.Col + 1})! (+25% Sát thương sườn)");
                EmitEvent(CombatEventKind.Banter, unit.UnitId, string.Empty, unit.BoardSide, unit.Row, unit.Col, 0,
                    $"{unit.UnitName}: \"Mở đường thành công! Chặn đứng tuyến tiếp viện của chúng!\"");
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
            if (side == TeamSide.Player) PlayerTurnDamageBuff = 0f;
            else EnemyTurnDamageBuff = 0f;

            List<UnitState> living = Grid.GetLivingUnitsByOwner(side);
            int sumAP = 0;
            for (int i = 0; i < living.Count; i++)
            {
                sumAP += living[i].APContribution;
            }
            if (isFirstTurn && OverrideStartingAP >= 0)
            {
                sumAP = OverrideStartingAP;
            }
            MaxAP = sumAP;
            CurrentAP = sumAP;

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
                    if (TacticalCooldowns[tacKeys[k]] > 0)
                    {
                        TacticalCooldowns[tacKeys[k]]--;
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
                        AddShield(u, lowest, 30);
                    }
                }
                else if (u.PassiveId == "PASSIVE_GOBLIN_ROYAL_VOW" && (u.Row == 0 || u.IsInvading))
                {
                    HealUnit(u, u, 40);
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
                UnitState u = living[i];
                if (u.IsDead) continue;
                if (u.CurrentShield > 0)
                {
                    u.CurrentShield = 0;
                }
                ProcessTurnEndStatuses(u);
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
                int actual = Math.Max(1, rawDamage - effDef);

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

                // Magma Golem Passive: on taking direct attack, gain +25 Shield and reflect 15% DEF true dmg if same board
                if (!target.IsDead && attacker != null && !attacker.IsDead && target.PassiveId == "PASSIVE_GOLEM_LAVA_CRUST")
                {
                    AddShield(target, target, 25);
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

        public void ApplyStatus(UnitState source, UnitState target, DomainStatusType type, int duration, int stack, float value, bool skipNextEndDecay = false)
        {
            if (target == null || target.IsDead) return;
            if (ActiveStatusState.IsNegative(type) && target.Statuses.HasCCImmunity())
            {
                EmitEvent(CombatEventKind.StatusText, source != null ? source.UnitId : string.Empty, target.UnitId,
                    target.BoardSide, target.Row, target.Col, 0, "MIỄN CC!");
                return;
            }

            int safeDur = Math.Max(1, duration);
            int safeStack = Math.Max(1, stack);
            bool opposingTurn = !ActiveStatusState.IsDoT(type) && target.OwnerSide != ActiveSide;

            ActiveStatusState existing = target.Statuses.Find(type);
            if (existing != null)
            {
                existing.Duration = Math.Max(existing.Duration, safeDur);
                existing.Stack += safeStack;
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

            // Mage Passive: Eternal Flame spreads +1 Burn to an adjacent enemy on the same board
            if (type == DomainStatusType.Burn && !skipNextEndDecay && source != null && source.PassiveId == "PASSIVE_MAGE_ETERNAL_FLAME")
            {
                List<UnitState> neighbors = Grid.GetAdjacentLivingUnitsSameOwner(target);
                if (neighbors.Count > 0)
                {
                    UnitState extra = neighbors[Rng.NextInt(0, neighbors.Count)];
                    ApplyStatus(null, extra, DomainStatusType.Burn, 2, 1, 0f, skipNextEndDecay: true);
                    EmitEvent(CombatEventKind.StatusText, source.UnitId, extra.UnitId, extra.BoardSide, extra.Row, extra.Col, 1, "+1 LỬA LAN!");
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
                AddShield(caster, caster, 25);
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

            string banter = unit.TemplateId == "BOSS_GOBLIN_KING"
                ? "Vua Krag'thar: \"Lũ ngốc Sunsworn! Chính Giáo Hội Aurelia mới là kẻ đang đốt cạn Lõi Nhiệt của thế giới này!\""
                : $"{unit.UnitName} giải phóng sức mạnh Phase 2!";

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
            unit.CurrentHP = 0;
            unit.HasTaunt = false;
            Grid.RemoveFromGridCells(unit);

            EmitEvent(CombatEventKind.UnitDied, string.Empty, unit.UnitId, unit.BoardSide, unit.Row, unit.Col, 0,
                $"{unit.UnitName} đã bị hạ gục!");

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
            if (IsPvpMode || IsBattleEnded) return;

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

        private void ExecuteAiEnemyTurn()
        {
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

                    UnitState invader = FindInvaderOnBoard(TeamSide.Enemy);
                    TeamSide blastBoard = invader != null ? TeamSide.Enemy : TeamSide.Player;
                    int targetCol = invader != null ? invader.Col : 1;
                    int targetRow = invader != null ? invader.Row : ResolvePlayerFrontOrBackRow();

                    List<UnitState> targets = Grid.GetBlastTargets(blastBoard, targetRow, targetCol);
                    for (int t = 0; t < targets.Count; t++)
                    {
                        UnitState hit = targets[t];
                        if (hit == null || hit.IsDead) continue;
                        // If blasting Enemy board because of Invader, friendly-fire hits adjacent enemies too!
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
            return TacticalCooldowns.TryGetValue(cardId, out int cd) ? cd : 0;
        }

        public void SetTacticalCooldown(string cardId, int cd)
        {
            TacticalCooldowns[cardId] = Math.Max(0, cd);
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
                IsBattleEnded = IsBattleEnded,
                HasWinner = HasWinner,
                WinnerSide = WinnerSide
            };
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
                    PassiveId = u.PassiveId,
                    BossPhase = u.BossPhase,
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
