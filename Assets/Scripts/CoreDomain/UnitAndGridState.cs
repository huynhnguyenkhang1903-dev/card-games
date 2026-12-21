using System;
using System.Collections.Generic;

namespace Aurelia.Core
{
    public class ActiveStatusState
    {
        public DomainStatusType Type;
        public int Duration;
        public int Stack;
        public float Value;
        public bool SkipNextStartTick;
        public bool SkipNextEndDecay;

        public static bool IsNegative(DomainStatusType type)
        {
            return type == DomainStatusType.Stun
                || type == DomainStatusType.Silence
                || type == DomainStatusType.Root
                || type == DomainStatusType.Vulnerability
                || type == DomainStatusType.Poison
                || type == DomainStatusType.Bleed
                || type == DomainStatusType.Blind
                || type == DomainStatusType.Burn;
        }

        public static bool IsDoT(DomainStatusType type)
        {
            return type == DomainStatusType.Poison
                || type == DomainStatusType.Burn
                || type == DomainStatusType.Bleed;
        }
    }

    public class StatusCollection
    {
        public readonly List<ActiveStatusState> Items = new List<ActiveStatusState>();

        public bool HasStatus(DomainStatusType type)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                ActiveStatusState s = Items[i];
                if (s.Type != type) continue;
                if (ActiveStatusState.IsDoT(type) ? s.Stack > 0 : s.Duration > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasAnyDoT()
        {
            return HasStatus(DomainStatusType.Poison)
                || HasStatus(DomainStatusType.Burn)
                || HasStatus(DomainStatusType.Bleed);
        }

        public bool HasCCImmunity() => HasStatus(DomainStatusType.CCImmunity);
        public bool IsStunned() => HasStatus(DomainStatusType.Stun);
        public bool IsSilenced() => HasStatus(DomainStatusType.Silence);
        public bool IsRooted() => HasStatus(DomainStatusType.Root);
        public bool IsBlinded() => HasStatus(DomainStatusType.Blind);

        public float GetVulnerabilityMultiplier()
        {
            for (int i = 0; i < Items.Count; i++)
            {
                ActiveStatusState s = Items[i];
                if (s.Type == DomainStatusType.Vulnerability && s.Duration > 0)
                {
                    // Khóa tối đa 1 tầng Vulnerability (+50% mặc định), không nhân chồng theo Stack
                    float bonus = s.Value > 0f ? s.Value : 0.5f;
                    return 1.0f + bonus;
                }
            }
            return 1.0f;
        }

        public ActiveStatusState Find(DomainStatusType type)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].Type == type) return Items[i];
            }
            return null;
        }
    }

    public class UnitState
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
        private int currentHP;
        private int currentShield;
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
        public readonly List<string> ActiveMinionIds = new List<string>();

        public readonly List<string> CardIds = new List<string>();
        public readonly Dictionary<string, int> CardCooldowns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public readonly StatusCollection Statuses = new StatusCollection();

        public int CurrentHP
        {
            get => currentHP;
            set => currentHP = Math.Max(0, Math.Min(value, MaxHP > 0 ? MaxHP : int.MaxValue));
        }

        public int CurrentShield
        {
            get => currentShield;
            set => currentShield = Math.Max(0, value);
        }

        public bool IsDead => CurrentHP <= 0;
        public bool IsInvading => BoardSide != OwnerSide;

        public int GetCooldown(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return 0;
            return CardCooldowns.TryGetValue(cardId, out int cd) ? cd : 0;
        }

        public void SetCooldown(string cardId, int cd)
        {
            if (string.IsNullOrEmpty(cardId)) return;
            CardCooldowns[cardId] = Math.Max(0, cd);
        }
    }

    public struct TileTerrainState
    {
        public TileTerrainKind Terrain;
        public int RemainingTurns;
    }

    public enum PushPullOutcomeKind
    {
        BlockedByRoot = 0,
        Moved = 1,
        HitWall = 2,
        HitUnit = 3
    }

    public struct PushPullOutcome
    {
        public PushPullOutcomeKind OutcomeKind;
        public UnitState BlockerUnit;
        public TeamSide FinalBoardSide;
        public int FinalRow;
        public int FinalCol;
        public string StatusText;
    }

    public class GridBoardState
    {
        public const int Rows = 2; // 0 = Frontline, 1 = Backline
        public const int Cols = 3; // 0..2

        private readonly UnitState[,] playerBoard = new UnitState[Rows, Cols];
        private readonly UnitState[,] enemyBoard = new UnitState[Rows, Cols];
        private readonly TileTerrainState[,] playerTerrains = new TileTerrainState[Rows, Cols];
        private readonly TileTerrainState[,] enemyTerrains = new TileTerrainState[Rows, Cols];
        public readonly List<UnitState> AllUnits = new List<UnitState>();

        public void Clear()
        {
            Array.Clear(playerBoard, 0, playerBoard.Length);
            Array.Clear(enemyBoard, 0, enemyBoard.Length);
            ClearAllTerrains();
            AllUnits.Clear();
        }

        private TileTerrainState[,] GetTerrainBoard(TeamSide side)
        {
            return side == TeamSide.Player ? playerTerrains : enemyTerrains;
        }

        public void SetTerrain(TeamSide side, int row, int col, TileTerrainKind kind, int turns)
        {
            if (!IsValidCoordinate(row, col)) return;
            TileTerrainState[,] board = GetTerrainBoard(side);
            if (kind == TileTerrainKind.None || turns <= 0)
            {
                board[row, col] = new TileTerrainState { Terrain = TileTerrainKind.None, RemainingTurns = 0 };
            }
            else
            {
                board[row, col] = new TileTerrainState { Terrain = kind, RemainingTurns = turns };
            }
        }

        public TileTerrainState GetTerrain(TeamSide side, int row, int col)
        {
            if (!IsValidCoordinate(row, col))
            {
                return new TileTerrainState { Terrain = TileTerrainKind.None, RemainingTurns = 0 };
            }
            return GetTerrainBoard(side)[row, col];
        }

        public List<TileTerrainDto> ExportTerrains()
        {
            List<TileTerrainDto> result = new List<TileTerrainDto>();
            AppendExportTerrains(TeamSide.Player, playerTerrains, result);
            AppendExportTerrains(TeamSide.Enemy, enemyTerrains, result);
            return result;
        }

        private static void AppendExportTerrains(TeamSide side, TileTerrainState[,] board, List<TileTerrainDto> output)
        {
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    TileTerrainState state = board[r, c];
                    if (state.Terrain != TileTerrainKind.None && state.RemainingTurns > 0)
                    {
                        output.Add(new TileTerrainDto
                        {
                            BoardSide = side,
                            Row = r,
                            Col = c,
                            Terrain = state.Terrain,
                            RemainingTurns = state.RemainingTurns
                        });
                    }
                }
            }
        }

        public void ImportTerrains(List<TileTerrainDto> tiles)
        {
            ClearAllTerrains();
            if (tiles == null) return;
            for (int i = 0; i < tiles.Count; i++)
            {
                TileTerrainDto t = tiles[i];
                if (t == null) continue;
                SetTerrain(t.BoardSide, t.Row, t.Col, t.Terrain, t.RemainingTurns);
            }
        }

        public void ClearAllTerrains()
        {
            Array.Clear(playerTerrains, 0, playerTerrains.Length);
            Array.Clear(enemyTerrains, 0, enemyTerrains.Length);
        }

        public UnitState[,] GetBoard(TeamSide boardSide)
        {
            return boardSide == TeamSide.Player ? playerBoard : enemyBoard;
        }

        public static bool IsValidCoordinate(int row, int col)
        {
            return row >= 0 && row < Rows && col >= 0 && col < Cols;
        }

        public UnitState GetUnitAt(TeamSide boardSide, int row, int col)
        {
            if (!IsValidCoordinate(row, col)) return null;
            UnitState u = GetBoard(boardSide)[row, col];
            return (u != null && !u.IsDead) ? u : null;
        }

        public UnitState FindUnitById(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            for (int i = 0; i < AllUnits.Count; i++)
            {
                if (AllUnits[i].UnitId == unitId) return AllUnits[i];
            }
            return null;
        }

        public bool PlaceUnit(UnitState unit, TeamSide boardSide, int row, int col)
        {
            if (unit == null || !IsValidCoordinate(row, col)) return false;
            UnitState[,] board = GetBoard(boardSide);
            UnitState existing = board[row, col];
            if (existing != null && existing != unit && !existing.IsDead) return false;

            RemoveFromGridCells(unit);
            board[row, col] = unit;
            unit.BoardSide = boardSide;
            unit.Row = row;
            unit.Col = col;
            if (!AllUnits.Contains(unit))
            {
                AllUnits.Add(unit);
            }
            return true;
        }

        public void RemoveFromGridCells(UnitState unit)
        {
            if (unit == null) return;
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (playerBoard[r, c] == unit) playerBoard[r, c] = null;
                    if (enemyBoard[r, c] == unit) enemyBoard[r, c] = null;
                }
            }
        }

        public List<UnitState> GetLivingUnitsByOwner(TeamSide ownerSide)
        {
            List<UnitState> list = new List<UnitState>();
            for (int i = 0; i < AllUnits.Count; i++)
            {
                UnitState u = AllUnits[i];
                if (u != null && !u.IsDead && u.OwnerSide == ownerSide)
                {
                    list.Add(u);
                }
            }
            return list;
        }

        public List<UnitState> GetLivingUnitsOnBoard(TeamSide boardSide)
        {
            List<UnitState> list = new List<UnitState>();
            UnitState[,] board = GetBoard(boardSide);
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    UnitState u = board[r, c];
                    if (u != null && !u.IsDead)
                    {
                        list.Add(u);
                    }
                }
            }
            return list;
        }

        public bool IsUnitRooted(UnitState unit)
        {
            return unit != null && (unit.IsRooted || unit.Statuses.IsRooted());
        }

        public bool CanMoveOrInvade(UnitState unit, TeamSide targetBoardSide, int targetRow, int targetCol, out bool isInvasion, out bool isRetreat, out string reason)
        {
            isInvasion = false;
            isRetreat = false;
            reason = string.Empty;

            if (unit == null || unit.IsDead)
            {
                reason = "Đơn vị không tồn tại hoặc đã tử trận.";
                return false;
            }
            if (!IsValidCoordinate(targetRow, targetCol))
            {
                reason = "Tọa độ đích không hợp lệ.";
                return false;
            }
            if (unit.Statuses.IsStunned())
            {
                reason = $"{unit.UnitName} đang bị Choáng, không thể di chuyển!";
                return false;
            }
            if (IsUnitRooted(unit))
            {
                reason = $"{unit.UnitName} đang bị Trói chân (Root), không thể di chuyển!";
                return false;
            }
            if (unit.BoardSide == targetBoardSide && unit.Row == targetRow && unit.Col == targetCol)
            {
                reason = "Đơn vị đã đứng sẵn tại ô này.";
                return false;
            }

            UnitState occupant = GetUnitAt(targetBoardSide, targetRow, targetCol);
            bool movingToEnemyBoard = targetBoardSide != unit.OwnerSide;
            if (movingToEnemyBoard)
            {
                isInvasion = !unit.IsInvading;
                if (occupant != null)
                {
                    reason = "Ô đột kích trên sân địch đã có đơn vị chiếm giữ!";
                    return false;
                }

                // Breach rule: can invade Frontline (row 0) directly if empty, or Backline (row 1) if that column's frontline has no living enemy.
                if (targetRow == 1)
                {
                    UnitState front = GetUnitAt(targetBoardSide, 0, targetCol);
                    if (front != null && front.OwnerSide == targetBoardSide)
                    {
                        reason = $"Cần dọn Tiền tuyến cột {targetCol + 1} trước khi đột kích Hậu phương!";
                        return false;
                    }
                }
                return true;
            }

            // Returning from enemy board to home board OR moving within home board
            isRetreat = unit.IsInvading;
            if (occupant != null && occupant.OwnerSide != unit.OwnerSide)
            {
                reason = "Ô sân nhà đang bị kẻ địch đột kích chiếm giữ!";
                return false;
            }
            if (occupant != null && IsUnitRooted(occupant))
            {
                reason = $"Đồng minh {occupant.UnitName} đang bị Trói chân, không thể hoán đổi!";
                return false;
            }
            return true;
        }

        public bool ExecuteMoveOrInvade(UnitState unit, TeamSide targetBoardSide, int targetRow, int targetCol, out bool isInvasion, out bool isRetreat, out string reason)
        {
            if (!CanMoveOrInvade(unit, targetBoardSide, targetRow, targetCol, out isInvasion, out isRetreat, out reason))
            {
                return false;
            }

            TeamSide oldBoard = unit.BoardSide;
            int oldRow = unit.Row;
            int oldCol = unit.Col;
            UnitState occupant = GetUnitAt(targetBoardSide, targetRow, targetCol);

            UnitState[,] oldGrid = GetBoard(oldBoard);
            UnitState[,] newGrid = GetBoard(targetBoardSide);

            if (occupant == null)
            {
                if (IsValidCoordinate(oldRow, oldCol) && oldGrid[oldRow, oldCol] == unit)
                {
                    oldGrid[oldRow, oldCol] = null;
                }
                newGrid[targetRow, targetCol] = unit;
                unit.BoardSide = targetBoardSide;
                unit.Row = targetRow;
                unit.Col = targetCol;
            }
            else
            {
                // Swap with ally on home board
                oldGrid[oldRow, oldCol] = occupant;
                occupant.BoardSide = oldBoard;
                occupant.Row = oldRow;
                occupant.Col = oldCol;

                newGrid[targetRow, targetCol] = unit;
                unit.BoardSide = targetBoardSide;
                unit.Row = targetRow;
                unit.Col = targetCol;
            }

            return true;
        }

        public bool IsValidSingleTarget(UnitState attacker, UnitState target, bool ignoreFrontline = false)
        {
            if (attacker == null || target == null || target.IsDead) return false;
            if (attacker.OwnerSide == target.OwnerSide) return false;

            // 1. Check Taunt across all living units owned by target's side
            List<UnitState> defenders = GetLivingUnitsByOwner(target.OwnerSide);
            bool anyTaunt = false;
            for (int i = 0; i < defenders.Count; i++)
            {
                if (defenders[i].HasTaunt)
                {
                    anyTaunt = true;
                    break;
                }
            }
            if (anyTaunt)
            {
                return target.HasTaunt;
            }

            // 2. Frontline Lock: bypassed if attacker has IgnoreFrontlineLock OR is invading on the target's board
            bool bypass = ignoreFrontline || attacker.IgnoreFrontlineLock || (attacker.IsInvading && attacker.BoardSide == target.BoardSide);
            if (!bypass && target.Row == 1)
            {
                UnitState front = GetUnitAt(target.BoardSide, 0, target.Col);
                if (front != null && front.OwnerSide == target.OwnerSide)
                {
                    return false;
                }
            }

            return true;
        }

        public List<UnitState> GetValidTargetsForCard(UnitState caster, CardDefinition card)
        {
            List<UnitState> targets = new List<UnitState>();
            if (caster == null || caster.IsDead || card == null) return targets;

            TeamSide opposingOwner = caster.OwnerSide == TeamSide.Player ? TeamSide.Enemy : TeamSide.Player;
            switch (card.TargetRange)
            {
                case DomainTargetRange.SingleFrontline:
                case DomainTargetRange.BlastRow:
                    List<UnitState> oppUnits = GetLivingUnitsByOwner(opposingOwner);
                    for (int i = 0; i < oppUnits.Count; i++)
                    {
                        if (IsValidSingleTarget(caster, oppUnits[i], false))
                        {
                            targets.Add(oppUnits[i]);
                        }
                    }
                    break;

                case DomainTargetRange.PierceColumn:
                case DomainTargetRange.AllEnemies:
                    targets.AddRange(GetLivingUnitsByOwner(opposingOwner));
                    break;

                case DomainTargetRange.AnyAlly:
                case DomainTargetRange.AllAllies:
                    targets.AddRange(GetLivingUnitsByOwner(caster.OwnerSide));
                    break;

                case DomainTargetRange.Self:
                    targets.Add(caster);
                    break;
            }
            return targets;
        }

        public List<UnitState> GetBlastTargets(TeamSide boardSide, int row, int centerCol)
        {
            List<UnitState> result = new List<UnitState>();
            if (!IsValidCoordinate(row, centerCol)) return result;
            int[] cols = { centerCol, centerCol - 1, centerCol + 1 };
            for (int i = 0; i < cols.Length; i++)
            {
                UnitState u = GetUnitAt(boardSide, row, cols[i]);
                if (u != null && !u.IsDead)
                {
                    result.Add(u);
                }
            }
            return result;
        }

        public List<UnitState> GetPierceTargets(TeamSide boardSide, int col)
        {
            List<UnitState> result = new List<UnitState>();
            if (col < 0 || col >= Cols) return result;
            UnitState front = GetUnitAt(boardSide, 0, col);
            if (front != null) result.Add(front);
            UnitState back = GetUnitAt(boardSide, 1, col);
            if (back != null) result.Add(back);
            return result;
        }

        public List<UnitState> GetAdjacentLivingUnitsSameOwner(UnitState unit)
        {
            List<UnitState> list = new List<UnitState>();
            if (unit == null) return list;
            int[,] dirs = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
            for (int i = 0; i < 4; i++)
            {
                int nr = unit.Row + dirs[i, 0];
                int nc = unit.Col + dirs[i, 1];
                UnitState neighbor = GetUnitAt(unit.BoardSide, nr, nc);
                if (neighbor != null && neighbor != unit && neighbor.OwnerSide == unit.OwnerSide)
                {
                    list.Add(neighbor);
                }
            }
            return list;
        }

        public int CountAdjacentEnemiesOnBoard(UnitState unit)
        {
            if (unit == null) return 0;
            int count = 0;
            int[,] dirs = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
            for (int i = 0; i < 4; i++)
            {
                int nr = unit.Row + dirs[i, 0];
                int nc = unit.Col + dirs[i, 1];
                UnitState neighbor = GetUnitAt(unit.BoardSide, nr, nc);
                if (neighbor != null && neighbor.OwnerSide != unit.OwnerSide)
                {
                    count++;
                }
            }
            return count;
        }

        public PushPullOutcome ForcePushDetailed(UnitState target)
        {
            if (target == null || target.IsDead)
            {
                return new PushPullOutcome
                {
                    OutcomeKind = PushPullOutcomeKind.BlockedByRoot,
                    StatusText = string.Empty
                };
            }

            if (IsUnitRooted(target))
            {
                return new PushPullOutcome
                {
                    OutcomeKind = PushPullOutcomeKind.BlockedByRoot,
                    FinalBoardSide = target.BoardSide,
                    FinalRow = target.Row,
                    FinalCol = target.Col,
                    StatusText = "MIỄN ĐẨY (TRÓI)!"
                };
            }

            int destRow = target.Row + 1;
            if (destRow < 0 || destRow >= Rows)
            {
                return new PushPullOutcome
                {
                    OutcomeKind = PushPullOutcomeKind.HitWall,
                    FinalBoardSide = target.BoardSide,
                    FinalRow = target.Row,
                    FinalCol = target.Col,
                    StatusText = "VA CHAM TUONG!"
                };
            }

            UnitState blocker = GetUnitAt(target.BoardSide, destRow, target.Col);
            if (blocker != null && blocker != target && !blocker.IsDead)
            {
                return new PushPullOutcome
                {
                    OutcomeKind = PushPullOutcomeKind.HitUnit,
                    BlockerUnit = blocker,
                    FinalBoardSide = target.BoardSide,
                    FinalRow = target.Row,
                    FinalCol = target.Col,
                    StatusText = "VA CHAM!"
                };
            }

            UnitState[,] board = GetBoard(target.BoardSide);
            board[target.Row, target.Col] = null;
            board[destRow, target.Col] = target;
            target.Row = destRow;
            return new PushPullOutcome
            {
                OutcomeKind = PushPullOutcomeKind.Moved,
                FinalBoardSide = target.BoardSide,
                FinalRow = destRow,
                FinalCol = target.Col,
                StatusText = "BỊ ĐẨY LÙI!"
            };
        }

        public PushPullOutcome ForcePullDetailed(UnitState target)
        {
            if (target == null || target.IsDead)
            {
                return new PushPullOutcome
                {
                    OutcomeKind = PushPullOutcomeKind.BlockedByRoot,
                    StatusText = string.Empty
                };
            }

            if (IsUnitRooted(target))
            {
                return new PushPullOutcome
                {
                    OutcomeKind = PushPullOutcomeKind.BlockedByRoot,
                    FinalBoardSide = target.BoardSide,
                    FinalRow = target.Row,
                    FinalCol = target.Col,
                    StatusText = "MIỄN KÉO (TRÓI)!"
                };
            }

            int destRow = target.Row - 1;
            if (destRow < 0 || destRow >= Rows)
            {
                return new PushPullOutcome
                {
                    OutcomeKind = PushPullOutcomeKind.HitWall,
                    FinalBoardSide = target.BoardSide,
                    FinalRow = target.Row,
                    FinalCol = target.Col,
                    StatusText = "VA CHAM TUONG!"
                };
            }

            UnitState blocker = GetUnitAt(target.BoardSide, destRow, target.Col);
            if (blocker != null && blocker != target && !blocker.IsDead)
            {
                return new PushPullOutcome
                {
                    OutcomeKind = PushPullOutcomeKind.HitUnit,
                    BlockerUnit = blocker,
                    FinalBoardSide = target.BoardSide,
                    FinalRow = target.Row,
                    FinalCol = target.Col,
                    StatusText = "VA CHAM!"
                };
            }

            UnitState[,] board = GetBoard(target.BoardSide);
            board[target.Row, target.Col] = null;
            board[destRow, target.Col] = target;
            target.Row = destRow;
            return new PushPullOutcome
            {
                OutcomeKind = PushPullOutcomeKind.Moved,
                FinalBoardSide = target.BoardSide,
                FinalRow = destRow,
                FinalCol = target.Col,
                StatusText = "BỊ KÉO LÊN!"
            };
        }

        public bool ForcePush(UnitState target, out PushPullOutcome outcome)
        {
            outcome = ForcePushDetailed(target);
            return outcome.OutcomeKind == PushPullOutcomeKind.Moved;
        }

        public bool ForcePull(UnitState target, out PushPullOutcome outcome)
        {
            outcome = ForcePullDetailed(target);
            return outcome.OutcomeKind == PushPullOutcomeKind.Moved;
        }

        public bool ForcePush(UnitState target, out string statusText)
        {
            PushPullOutcome outcome = ForcePushDetailed(target);
            if (outcome.OutcomeKind == PushPullOutcomeKind.Moved)
            {
                statusText = outcome.StatusText;
                return true;
            }
            statusText = outcome.OutcomeKind == PushPullOutcomeKind.BlockedByRoot ? outcome.StatusText : string.Empty;
            return false;
        }

        public bool ForcePull(UnitState target, out string statusText)
        {
            PushPullOutcome outcome = ForcePullDetailed(target);
            if (outcome.OutcomeKind == PushPullOutcomeKind.Moved)
            {
                statusText = outcome.StatusText;
                return true;
            }
            statusText = outcome.OutcomeKind == PushPullOutcomeKind.BlockedByRoot ? outcome.StatusText : string.Empty;
            return false;
        }
    }
}
