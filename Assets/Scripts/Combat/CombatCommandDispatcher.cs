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
        bool IsAwaitingRemoteResponse { get; }

        event Action<BattleSnapshotDto, List<CombatEventDto>> OnMatchStateUpdated;
        event Action<string> OnCommandRejected;

        void SubmitCommand(CombatCommandDto command);
        void Tick(float realtimeNow);
        void Dispose();
    }

    public class LocalCombatDispatcher : ICombatCommandDispatcher
    {
        public BattleEngine Engine { get; private set; }
        public TeamSide LocalActorSide => TeamSide.Player;
        public bool IsOnlineMode => false;
        public bool IsAwaitingRemoteResponse => false;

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

        public void Tick(float realtimeNow) { }
        public void Dispose() { }
    }

    /// <summary>
    /// Dispatcher PvP 1v1 thời gian thực dùng Photon PUN 2:
    /// - MasterClient (TeamSide.Player): giữ thực thể BattleEngine authoritative (BattleRulesConfig.CreateEnhanced),
    ///   xử lý lệnh cục bộ + EVT_CLIENT_COMMAND, phát EVT_ENGINE_RESULT tới cả 2 máy.
    /// - Client (TeamSide.Enemy): gửi CombatCommandDto qua EVT_CLIENT_COMMAND và đồng bộ bản sao local từ EVT_ENGINE_RESULT.
    /// </summary>
    public class PhotonPvpDispatcher : ICombatCommandDispatcher
    {
        public BattleEngine Engine { get; private set; }
        public TeamSide LocalActorSide { get; private set; }
        public bool IsOnlineMode => true;
        public bool IsAwaitingRemoteResponse => !isAuthoritativeMaster && isAwaitingRemoteResponse;

        public event Action<BattleSnapshotDto, List<CombatEventDto>> OnMatchStateUpdated;
        public event Action<string> OnCommandRejected;

        private const float RemoteResponseTimeoutSeconds = 3.0f;

        private readonly PhotonPvpClient client;
        private readonly bool isAuthoritativeMaster;
        private bool isAwaitingRemoteResponse;
        private float awaitingResponseDeadlineRealtime;

        public PhotonPvpDispatcher(
            PhotonPvpClient photonClient,
            TeamSide localSide,
            BattleStartConfigDto startConfig,
            BattleSnapshotDto initialSnapshot)
        {
            this.client = photonClient;
            this.LocalActorSide = localSide;
            this.isAuthoritativeMaster = localSide == TeamSide.Player && (photonClient == null || photonClient.IsMasterClient);

            if (isAuthoritativeMaster)
            {
                Engine = photonClient != null
                    ? photonClient.TakeOrCreateMasterEngine(startConfig)
                    : CreateEnhancedFallbackEngine(startConfig);
            }
            else
            {
                Engine = new BattleEngine();
                BattleSnapshotDto snapToApply = (photonClient != null && photonClient.LatestSyncedSnapshot != null)
                    ? photonClient.LatestSyncedSnapshot
                    : initialSnapshot;
                ApplySnapshotToLocalMirror(snapToApply);
            }

            if (this.client != null)
            {
                this.client.OnEngineResultReceived += HandleEngineResultReceived;
                this.client.OnOpponentLeftOrForfeited += HandleRemoteTerminalState;
                this.client.OnDisconnectedMidMatch += HandleRemoteTerminalState;
                if (isAuthoritativeMaster)
                {
                    this.client.OnClientCommandReceived += HandleRemoteClientCommand;
                    this.client.OnSnapshotResyncRequested += HandleSnapshotResyncRequested;
                }
            }
        }

        public void RaiseInitialState(BattleSnapshotDto initialSnapshot)
        {
            if (isAuthoritativeMaster)
            {
                BattleSnapshotDto snap = Engine != null ? Engine.ExportSnapshot() : initialSnapshot;
                LocalCombatDispatcher.NormalizeSnapshotCollections(snap);
                OnMatchStateUpdated?.Invoke(snap, new List<CombatEventDto>());
                return;
            }

            BattleSnapshotDto safeSnap = (client != null && client.LatestSyncedSnapshot != null)
                ? client.LatestSyncedSnapshot
                : (initialSnapshot ?? Engine.ExportSnapshot());
            ApplySnapshotToLocalMirror(safeSnap);
            OnMatchStateUpdated?.Invoke(safeSnap, new List<CombatEventDto>());
            client?.RequestSnapshotResync();
        }

        public void SubmitCommand(CombatCommandDto command)
        {
            if (command == null || Engine == null) return;
            if (client == null || !client.IsInRoom)
            {
                OnCommandRejected?.Invoke("Mất kết nối tới phòng PvP Photon!");
                return;
            }
            if (Engine.IsBattleEnded)
            {
                OnCommandRejected?.Invoke("Trận đấu đã kết thúc!");
                return;
            }
            if (Engine.ActiveSide != LocalActorSide)
            {
                OnCommandRejected?.Invoke("Đang là lượt của đối thủ!");
                return;
            }

            command.ActorSide = LocalActorSide;

            if (isAuthoritativeMaster)
            {
                CombatCommandResultDto res = Engine.ExecuteCommand(command);
                if (!res.Success)
                {
                    OnCommandRejected?.Invoke(res.ErrorMessage);
                    return;
                }
                BattleSnapshotDto snap = Engine.ExportSnapshot();
                LocalCombatDispatcher.NormalizeSnapshotCollections(snap);
                // Gửi sang máy Client qua ReceiverGroup.Others và cập nhật cục bộ ngay lập tức cho MasterClient (khử độ trễ echo)
                client.BroadcastEngineResult(snap, res.Events);
                OnMatchStateUpdated?.Invoke(snap, res.Events);
            }
            else
            {
                if (isAwaitingRemoteResponse)
                {
                    OnCommandRejected?.Invoke("Đang đồng bộ lệnh trước với Chủ phòng, vui lòng chờ...");
                    return;
                }
                isAwaitingRemoteResponse = true;
                awaitingResponseDeadlineRealtime = Time.realtimeSinceStartup + RemoteResponseTimeoutSeconds;
                client.SendClientCommand(command);
            }
        }

        public void Tick(float realtimeNow)
        {
            if (isAuthoritativeMaster || !isAwaitingRemoteResponse) return;
            if (realtimeNow >= awaitingResponseDeadlineRealtime)
            {
                isAwaitingRemoteResponse = false;
                client?.RequestSnapshotResync();
                OnCommandRejected?.Invoke("Mạng chậm — đang tự đồng bộ lại trạng thái bàn cờ...");
            }
        }

        private void HandleRemoteTerminalState(string _)
        {
            isAwaitingRemoteResponse = false;
        }

        private void HandleRemoteClientCommand(int senderActor, CombatCommandDto command)
        {
            if (!isAuthoritativeMaster || Engine == null || command == null) return;

            if (Engine.IsBattleEnded)
            {
                client?.SendCommandRejection(senderActor, "Trận đấu đã kết thúc!");
                return;
            }

            if (Engine.ActiveSide != TeamSide.Enemy)
            {
                client?.SendCommandRejection(senderActor, "Chưa đến lượt hành động của bạn!");
                return;
            }

            command.ActorSide = TeamSide.Enemy;
            CombatCommandResultDto res = Engine.ExecuteCommand(command);
            if (!res.Success)
            {
                client?.SendCommandRejection(senderActor, res.ErrorMessage);
                return;
            }

            BattleSnapshotDto snap = Engine.ExportSnapshot();
            LocalCombatDispatcher.NormalizeSnapshotCollections(snap);
            client?.BroadcastEngineResult(snap, res.Events);
            OnMatchStateUpdated?.Invoke(snap, res.Events);
        }

        private void HandleSnapshotResyncRequested(int requesterActor)
        {
            if (!isAuthoritativeMaster || Engine == null || client == null) return;
            BattleSnapshotDto snap = Engine.ExportSnapshot();
            LocalCombatDispatcher.NormalizeSnapshotCollections(snap);
            client.SendResyncSnapshotToActor(requesterActor, snap);
        }

        private void HandleEngineResultReceived(PvpEngineResultPayload payload)
        {
            if (payload == null) return;
            isAwaitingRemoteResponse = false;
            if (!payload.Success)
            {
                OnCommandRejected?.Invoke(string.IsNullOrEmpty(payload.ErrorMessage) ? "Lệnh bị từ chối!" : payload.ErrorMessage);
                return;
            }

            if (payload.Snapshot != null)
            {
                LocalCombatDispatcher.NormalizeSnapshotCollections(payload.Snapshot);
                if (!isAuthoritativeMaster)
                {
                    ApplySnapshotToLocalMirror(payload.Snapshot);
                }
                OnMatchStateUpdated?.Invoke(payload.Snapshot, payload.Events ?? new List<CombatEventDto>());
            }
        }

        private static BattleEngine CreateEnhancedFallbackEngine(BattleStartConfigDto startConfig)
        {
            BattleStartConfigDto cfg = startConfig ?? new BattleStartConfigDto();
            cfg.GameMode = GameModeKind.OnlinePvp;
            cfg.IsPvpMode = true;
            if (cfg.Rules == null) cfg.Rules = BattleRulesConfig.CreateEnhanced();
            BattleEngine eng = new BattleEngine();
            eng.Initialize(cfg);
            return eng;
        }

        private void ApplySnapshotToLocalMirror(BattleSnapshotDto snap)
        {
            if (snap == null || Engine == null) return;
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
            Engine.PlayerFaction = snap.PlayerFaction;
            Engine.EnemyFaction = snap.EnemyFaction;
            Engine.EnableFactionPassives = snap.EnableFactionPassives;
            Engine.EnableCardAiForEnemy = snap.EnableCardAiForEnemy;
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
            isAwaitingRemoteResponse = false;
            if (client != null)
            {
                client.OnEngineResultReceived -= HandleEngineResultReceived;
                client.OnOpponentLeftOrForfeited -= HandleRemoteTerminalState;
                client.OnDisconnectedMidMatch -= HandleRemoteTerminalState;
                client.OnClientCommandReceived -= HandleRemoteClientCommand;
                client.OnSnapshotResyncRequested -= HandleSnapshotResyncRequested;
            }
        }
    }
}
