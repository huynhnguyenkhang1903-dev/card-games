using System;
using System.Collections.Generic;
using Aurelia.Core;
using Aurelia.UnityClient.Online;
using UnityEngine;

namespace Aurelia.UnityClient.Combat
{
    public interface ICombatCommandDispatcher
    {
        BattleEngine Engine { get; }
        TeamSide LocalActorSide { get; }
        bool IsOnlineMode { get; }

        event Action<BattleSnapshotDto, List<CombatEventDto>> OnMatchStateUpdated;
        event Action<string> OnCommandRejected;

        void SubmitCommand(CombatCommandDto command);
        void Dispose();
    }

    public class LocalCombatDispatcher : ICombatCommandDispatcher
    {
        public BattleEngine Engine { get; private set; }
        public TeamSide LocalActorSide => TeamSide.Player;
        public bool IsOnlineMode => false;

        public event Action<BattleSnapshotDto, List<CombatEventDto>> OnMatchStateUpdated;
        public event Action<string> OnCommandRejected;

        public LocalCombatDispatcher(BattleStartConfigDto startConfig)
        {
            Engine = new BattleEngine();
            Engine.Initialize(startConfig);
        }

        public void RaiseInitialState()
        {
            BattleSnapshotDto snap = Engine != null ? Engine.ExportSnapshot() : new BattleSnapshotDto();
            NormalizeSnapshotCollections(snap);
            OnMatchStateUpdated?.Invoke(snap, new List<CombatEventDto>());
        }

        public void SubmitCommand(CombatCommandDto command)
        {
            if (Engine == null || command == null) return;
            command.ActorSide = Engine.ActiveSide;
            CombatCommandResultDto res = Engine.ExecuteCommand(command);
            if (!res.Success)
            {
                OnCommandRejected?.Invoke(res.ErrorMessage);
                return;
            }
            BattleSnapshotDto snap = Engine.ExportSnapshot();
            NormalizeSnapshotCollections(snap);
            OnMatchStateUpdated?.Invoke(snap, res.Events);
        }

        internal static void NormalizeSnapshotCollections(BattleSnapshotDto snap)
        {
            if (snap == null) return;
            if (snap.GameMode == GameModeKind.Puzzle || snap.Rules == null)
            {
                snap.Rules = BattleRulesConfig.CreateClassic();
            }
            if (snap.ActiveRelicIds == null) snap.ActiveRelicIds = new List<string>();
            if (snap.Tiles == null) snap.Tiles = new List<TileTerrainDto>();
            if (snap.Telegraphs == null) snap.Telegraphs = new List<TelegraphZoneDto>();
            if (snap.PlayerTacticalCardIds == null) snap.PlayerTacticalCardIds = new List<string>();
            if (snap.EnemyTacticalCardIds == null) snap.EnemyTacticalCardIds = new List<string>();
            if (snap.TacticalCooldowns == null) snap.TacticalCooldowns = new List<CardCooldownDto>();
            if (snap.Units == null) snap.Units = new List<UnitSnapshotDto>();
            if (snap.Intents == null) snap.Intents = new List<EnemyIntentDto>();
        }

        public void Dispose() { }
    }

    public class OnlinePvpDispatcher : ICombatCommandDispatcher
    {
        public BattleEngine Engine { get; private set; }
        public TeamSide LocalActorSide { get; private set; }
        public bool IsOnlineMode => true;

        public event Action<BattleSnapshotDto, List<CombatEventDto>> OnMatchStateUpdated;
        public event Action<string> OnCommandRejected;

        private readonly SignalRPvpClient client;
        private readonly string roomCode;
        private readonly string playerId;

        public OnlinePvpDispatcher(SignalRPvpClient signalRClient, string roomCode, string playerId, TeamSide localSide, BattleSnapshotDto initialSnapshot)
        {
            this.client = signalRClient;
            this.roomCode = roomCode;
            this.playerId = playerId;
            this.LocalActorSide = localSide;
            this.Engine = new BattleEngine();
            ApplySnapshotToLocalMirror(initialSnapshot);

            if (this.client != null)
            {
                this.client.OnCommandApplied += HandleServerCommandApplied;
                this.client.OnServerError += HandleServerError;
            }
        }

        public void RaiseInitialState(BattleSnapshotDto initialSnapshot)
        {
            BattleSnapshotDto safeSnap = initialSnapshot ?? Engine.ExportSnapshot();
            ApplySnapshotToLocalMirror(safeSnap);
            OnMatchStateUpdated?.Invoke(safeSnap, new List<CombatEventDto>());
        }

        public void SubmitCommand(CombatCommandDto command)
        {
            if (client == null || !client.IsConnected)
            {
                OnCommandRejected?.Invoke("Mất kết nối tới PvP Server!");
                return;
            }
            if (Engine.ActiveSide != LocalActorSide)
            {
                OnCommandRejected?.Invoke("Đang là lượt của đối thủ!");
                return;
            }
            command.ActorSide = LocalActorSide;
            client.SendCombatCommand(roomCode, playerId, command);
        }

        private void HandleServerCommandApplied(CombatCommandResultDto res, BattleSnapshotDto snap)
        {
            if (snap != null)
            {
                ApplySnapshotToLocalMirror(snap);
                OnMatchStateUpdated?.Invoke(snap, res != null ? res.Events : new List<CombatEventDto>());
            }
            else if (res != null && !res.Success)
            {
                OnCommandRejected?.Invoke(res.ErrorMessage);
            }
        }

        private void HandleServerError(string err)
        {
            OnCommandRejected?.Invoke(err);
        }

        private void ApplySnapshotToLocalMirror(BattleSnapshotDto snap)
        {
            if (snap == null) return;
            LocalCombatDispatcher.NormalizeSnapshotCollections(snap);
            Engine.MatchId = snap.MatchId;
            Engine.GameMode = snap.GameMode;
            Engine.StageId = snap.StageId;
            Engine.TurnNumber = snap.TurnNumber;
            Engine.ActiveSide = snap.ActiveSide;
            Engine.CurrentAP = snap.CurrentAP;
            Engine.MaxAP = snap.MaxAP;
            Engine.PlayerTurnDamageBuff = snap.PlayerTurnDamageBuff;
            Engine.EnemyTurnDamageBuff = snap.EnemyTurnDamageBuff;
            Engine.IsPvpMode = snap.IsPvpMode;
            Engine.HasFireEnvironment = snap.HasFireEnvironment;
            Engine.MaxTurnsLimit = snap.MaxTurnsLimit;
            Engine.IsBattleEnded = snap.IsBattleEnded;
            Engine.HasWinner = snap.HasWinner;
            Engine.WinnerSide = snap.WinnerSide;
            Engine.Rules = (snap.GameMode == GameModeKind.Puzzle || snap.Rules == null)
                ? BattleRulesConfig.CreateClassic()
                : snap.Rules.Clone();

            Engine.ActiveRelicIds.Clear();
            if (snap.ActiveRelicIds != null) Engine.ActiveRelicIds.AddRange(snap.ActiveRelicIds);

            Engine.PlayerTacticalCardIds.Clear();
            if (snap.PlayerTacticalCardIds != null) Engine.PlayerTacticalCardIds.AddRange(snap.PlayerTacticalCardIds);
            Engine.EnemyTacticalCardIds.Clear();
            if (snap.EnemyTacticalCardIds != null) Engine.EnemyTacticalCardIds.AddRange(snap.EnemyTacticalCardIds);

            Engine.TacticalCooldowns.Clear();
            if (snap.TacticalCooldowns != null)
            {
                for (int i = 0; i < snap.TacticalCooldowns.Count; i++)
                {
                    Engine.TacticalCooldowns[snap.TacticalCooldowns[i].CardId] = snap.TacticalCooldowns[i].RemainingCooldown;
                }
            }

            Engine.Grid.Clear();
            if (snap.Units != null)
            {
                for (int i = 0; i < snap.Units.Count; i++)
                {
                    UnitSnapshotDto us = snap.Units[i];
                    UnitState u = new UnitState
                    {
                        UnitId = us.UnitId,
                        TemplateId = us.TemplateId,
                        UnitName = us.UnitName,
                        OwnerSide = us.OwnerSide,
                        BoardSide = us.BoardSide,
                        Row = us.Row,
                        Col = us.Col,
                        IsBoss = us.IsBoss,
                        MaxHP = us.MaxHP,
                        CurrentATK = us.CurrentATK,
                        CurrentDEF = us.CurrentDEF,
                        APContribution = us.APContribution,
                        HasTaunt = us.HasTaunt,
                        IsRooted = us.IsRooted,
                        IgnoreFrontlineLock = us.IgnoreFrontlineLock,
                        HasUsedFreeMoveThisTurn = us.HasUsedFreeMoveThisTurn,
                        HasActedSkillThisTurn = us.HasActedSkillThisTurn,
                        HasClaimedHolyEntryShieldThisTurn = us.HasClaimedHolyEntryShieldThisTurn,
                        PassiveId = us.PassiveId,
                        BossPhase = us.BossPhase,
                        BossActionTurnCount = us.BossActionTurnCount,
                        HasRoyalAuthority = us.HasRoyalAuthority,
                        HasSummonedPhase1Minions = us.HasSummonedPhase1Minions
                    };
                    u.CurrentHP = us.CurrentHP;
                    u.CurrentShield = us.CurrentShield;
                    if (us.CardIds != null) u.CardIds.AddRange(us.CardIds);
                    if (us.Cooldowns != null)
                    {
                        for (int c = 0; c < us.Cooldowns.Count; c++)
                        {
                            u.CardCooldowns[us.Cooldowns[c].CardId] = us.Cooldowns[c].RemainingCooldown;
                        }
                    }
                    if (us.Statuses != null)
                    {
                        for (int s = 0; s < us.Statuses.Count; s++)
                        {
                            ActiveStatusDto st = us.Statuses[s];
                            u.Statuses.Items.Add(new ActiveStatusState
                            {
                                Type = st.Type,
                                Duration = st.Duration,
                                Stack = st.Stack,
                                Value = st.Value,
                                SkipNextStartTick = st.SkipNextStartTick,
                                SkipNextEndDecay = st.SkipNextEndDecay
                            });
                        }
                    }
                    if (!u.IsDead)
                    {
                        Engine.Grid.PlaceUnit(u, u.BoardSide, u.Row, u.Col);
                    }
                    else
                    {
                        Engine.Grid.AllUnits.Add(u);
                    }
                }
            }

            Engine.Grid.ImportTerrains(snap.Tiles);

            Engine.ActiveTelegraphs.Clear();
            if (snap.Telegraphs != null)
            {
                for (int i = 0; i < snap.Telegraphs.Count; i++)
                {
                    if (snap.Telegraphs[i] != null)
                    {
                        Engine.ActiveTelegraphs.Add(snap.Telegraphs[i].Clone());
                    }
                }
            }

            Engine.CurrentIntents.Clear();
            if (snap.Intents != null) Engine.CurrentIntents.AddRange(snap.Intents);
        }

        public void Dispose()
        {
            if (client != null)
            {
                client.OnCommandApplied -= HandleServerCommandApplied;
                client.OnServerError -= HandleServerError;
            }
        }
    }
}
