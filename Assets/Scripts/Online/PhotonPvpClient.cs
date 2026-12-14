using System;
using System.Collections.Generic;
using Aurelia.Core;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aurelia.UnityClient.Online
{
    [Serializable]
    public class PvpRosterSubmitPayload
    {
        public string PlayerName = string.Empty;
        public string EquippedTitle = string.Empty;
        public int ActorNumber;
        public List<string> HeroIds = new List<string>();
        public List<string> TacticalCardIds = new List<string>();
    }

    [Serializable]
    public class PvpStartMatchPayload
    {
        public string RoomCode = string.Empty;
        public string MasterPlayerName = string.Empty;
        public string MasterTitle = string.Empty;
        public string ClientPlayerName = string.Empty;
        public string ClientTitle = string.Empty;
        public BattleStartConfigDto StartConfig;
        public BattleSnapshotDto InitialSnapshot;
    }

    [Serializable]
    public class PvpEngineResultPayload
    {
        public bool Success = true;
        public string ErrorMessage = string.Empty;
        public int TargetActorNumber;
        public BattleSnapshotDto Snapshot;
        public List<CombatEventDto> Events = new List<CombatEventDto>();
    }

    [Serializable]
    public class PvpForfeitOrSyncPayload
    {
        public bool IsForfeit;
        public bool IsSyncRequest;
        public string SenderName = string.Empty;
        public string Message = string.Empty;
    }

    /// <summary>
    /// Kết nối PvP 1v1 thời gian thực qua Photon PUN 2 Cloud (MasterClient authoritative trên BattleEngine thuần C#).
    /// </summary>
    public class PhotonPvpClient : MonoBehaviourPunCallbacks, IOnEventCallback
    {
        public const byte EVT_SUBMIT_ROSTER = 1;
        public const byte EVT_START_MATCH = 2;
        public const byte EVT_CLIENT_COMMAND = 3;
        public const byte EVT_ENGINE_RESULT = 4;
        public const byte EVT_FORFEIT_OR_SYNC = 5;

        private const string RoomCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        private enum PendingRoomAction
        {
            None = 0,
            CreateRoom = 1,
            JoinByCode = 2,
            QuickMatch = 3
        }

        public static PhotonPvpClient Instance { get; private set; }

        public bool IsConnectedToCloud => PhotonNetwork.IsConnectedAndReady;
        public bool IsInRoom => PhotonNetwork.InRoom;
        public bool IsMasterClient => PhotonNetwork.IsMasterClient;
        public int CurrentRoomPlayerCount => PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
            ? PhotonNetwork.CurrentRoom.PlayerCount
            : 0;
        public bool IsInActiveMatch { get; private set; }
        public bool HasPendingOpponentForfeit { get; private set; }
        public string PendingOpponentForfeitReason { get; private set; } = string.Empty;
        public bool HasPendingDisconnectMidMatch { get; private set; }
        public string PendingDisconnectReason { get; private set; } = string.Empty;
        public string CurrentRoomCode => PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
            ? PhotonNetwork.CurrentRoom.Name
            : string.Empty;
        public string ConnectionStatusText { get; private set; } = "Chưa kết nối";
        public BattleEngine MasterAuthEngine { get; private set; }
        public BattleSnapshotDto LatestSyncedSnapshot { get; private set; }

        public event Action<string> OnConnectionStatusChanged;
        public event Action<string> OnError;
        public event Action<string> OnWaitingRoomChanged;
        public event Action<PvpStartMatchPayload> OnMatchReadyToStart;
        public event Action<int, CombatCommandDto> OnClientCommandReceived;
        public event Action<PvpEngineResultPayload> OnEngineResultReceived;
        public event Action<int> OnSnapshotResyncRequested;
        public event Action<string> OnOpponentLeftOrForfeited;
        public event Action<string> OnDisconnectedMidMatch;

        private PendingRoomAction pendingAction = PendingRoomAction.None;
        private string pendingRoomCode = string.Empty;
        private readonly List<string> pendingSelectedHeroIds = new List<string>();
        private PvpRosterSubmitPayload masterRoster;
        private PvpRosterSubmitPayload clientRoster;
        private bool hasBroadcastMatchStart;
        private bool matchStartedInCurrentRoom;

        public static PhotonPvpClient EnsureExists()
        {
            if (Instance != null) return Instance;
            PhotonPvpClient existing = FindAnyObjectByType<PhotonPvpClient>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }
            GameObject go = new GameObject("PhotonPvpClient");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PhotonPvpClient>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            PhotonNetwork.AutomaticallySyncScene = false;
        }

        public override void OnEnable()
        {
            base.OnEnable();
            PhotonNetwork.AddCallbackTarget(this);
        }

        public override void OnDisable()
        {
            PhotonNetwork.RemoveCallbackTarget(this);
            base.OnDisable();
        }

        private void OnDestroy()
        {
            PhotonNetwork.RemoveCallbackTarget(this);
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ConnectToPhoton(string nickname)
        {
            PhotonNetwork.AutomaticallySyncScene = false;
            string cleanName = SanitizeNickname(nickname);
            PhotonNetwork.NickName = cleanName;

            if (PhotonNetwork.IsConnectedAndReady)
            {
                if (PhotonNetwork.InRoom)
                {
                    UpdateStatus($"Đang ở phòng - Mã phòng: {CurrentRoomCode}");
                }
                else
                {
                    UpdateStatus(BuildConnectedRegionStatus());
                    ExecutePendingRoomActionIfAny();
                }
                return;
            }

            if (PhotonNetwork.NetworkClientState == ClientState.Disconnected ||
                PhotonNetwork.NetworkClientState == ClientState.PeerCreated)
            {
                UpdateStatus("Đang kết nối Photon Cloud...");
                bool started = PhotonNetwork.ConnectUsingSettings();
                if (!started)
                {
                    UpdateStatus("Chưa kết nối");
                    OnError?.Invoke("Không thể khởi tạo kết nối Photon Cloud. Kiểm tra mạng và App ID.");
                }
            }
            else
            {
                UpdateStatus("Đang kết nối Photon Cloud...");
            }
        }

        public void ClearPendingCombatTerminalState()
        {
            HasPendingOpponentForfeit = false;
            PendingOpponentForfeitReason = string.Empty;
            HasPendingDisconnectMidMatch = false;
            PendingDisconnectReason = string.Empty;
        }

        public bool ConsumePendingCombatTerminalState(out bool isOpponentForfeitWin, out string reason)
        {
            if (HasPendingOpponentForfeit)
            {
                isOpponentForfeitWin = true;
                reason = PendingOpponentForfeitReason;
                ClearPendingCombatTerminalState();
                return true;
            }
            if (HasPendingDisconnectMidMatch)
            {
                isOpponentForfeitWin = false;
                reason = PendingDisconnectReason;
                ClearPendingCombatTerminalState();
                return true;
            }
            isOpponentForfeitWin = false;
            reason = string.Empty;
            return false;
        }

        public void CreatePvpRoom(List<string> selectedHeroIds)
        {
            ClearPendingCombatTerminalState();
            StoreSelectedHeroes(selectedHeroIds);
            pendingRoomCode = GenerateReadableRoomCode(6);
            pendingAction = PendingRoomAction.CreateRoom;

            if (!EnsureReadyForRoomOperation()) return;
            ExecutePendingRoomActionIfAny();
        }

        public void JoinPvpRoomByCode(string code, List<string> selectedHeroIds)
        {
            string normalized = NormalizeRoomCode(code);
            if (string.IsNullOrEmpty(normalized))
            {
                OnError?.Invoke("Hãy nhập mã phòng PvP gồm 6 ký tự.");
                return;
            }

            ClearPendingCombatTerminalState();
            StoreSelectedHeroes(selectedHeroIds);
            pendingRoomCode = normalized;
            pendingAction = PendingRoomAction.JoinByCode;

            if (!EnsureReadyForRoomOperation()) return;
            ExecutePendingRoomActionIfAny();
        }

        public void QuickMatchPvp(List<string> selectedHeroIds)
        {
            ClearPendingCombatTerminalState();
            StoreSelectedHeroes(selectedHeroIds);
            pendingRoomCode = string.Empty;
            pendingAction = PendingRoomAction.QuickMatch;

            if (!EnsureReadyForRoomOperation()) return;
            ExecutePendingRoomActionIfAny();
        }

        public void LeavePvpRoom()
        {
            pendingAction = PendingRoomAction.None;
            pendingRoomCode = string.Empty;
            hasBroadcastMatchStart = false;
            matchStartedInCurrentRoom = false;
            IsInActiveMatch = false;
            ClearPendingCombatTerminalState();
            masterRoster = null;
            clientRoster = null;
            MasterAuthEngine = null;
            LatestSyncedSnapshot = null;

            if (PhotonNetwork.InRoom)
            {
                PhotonNetwork.LeaveRoom();
            }
            else if (PhotonNetwork.IsConnectedAndReady)
            {
                UpdateStatus(BuildConnectedRegionStatus());
            }
            else
            {
                UpdateStatus("Chưa kết nối");
            }

            OnWaitingRoomChanged?.Invoke(string.Empty);
        }

        public void SendForfeit()
        {
            if (!PhotonNetwork.InRoom)
            {
                IsInActiveMatch = false;
                return;
            }

            if (IsInActiveMatch)
            {
                PvpForfeitOrSyncPayload payload = new PvpForfeitOrSyncPayload
                {
                    IsForfeit = true,
                    IsSyncRequest = false,
                    SenderName = PhotonNetwork.NickName,
                    Message = $"{PhotonNetwork.NickName} đã đầu hàng và rời trận PvP."
                };
                RaiseReliableJsonEvent(EVT_FORFEIT_OR_SYNC, payload, new RaiseEventOptions { Receivers = ReceiverGroup.Others });
                PhotonNetwork.SendAllOutgoingCommands();
            }

            IsInActiveMatch = false;
        }

        public void NotifyLocalMatchFinished()
        {
            IsInActiveMatch = false;
        }

        public void SendClientCommand(CombatCommandDto command)
        {
            if (command == null || !PhotonNetwork.InRoom) return;
            RaiseReliableJsonEvent(EVT_CLIENT_COMMAND, command, new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient });
        }

        public void BroadcastEngineResult(BattleSnapshotDto snapshot, List<CombatEventDto> events)
        {
            if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
            LatestSyncedSnapshot = snapshot;
            PvpEngineResultPayload payload = new PvpEngineResultPayload
            {
                Success = true,
                ErrorMessage = string.Empty,
                TargetActorNumber = 0,
                Snapshot = snapshot,
                Events = events != null ? new List<CombatEventDto>(events) : new List<CombatEventDto>()
            };
            RaiseReliableJsonEvent(EVT_ENGINE_RESULT, payload, new RaiseEventOptions { Receivers = ReceiverGroup.Others });
        }

        public void SendCommandRejection(int targetActorNumber, string errorMessage)
        {
            if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
            PvpEngineResultPayload payload = new PvpEngineResultPayload
            {
                Success = false,
                ErrorMessage = errorMessage ?? "Lệnh không hợp lệ.",
                TargetActorNumber = targetActorNumber,
                Snapshot = null,
                Events = new List<CombatEventDto>()
            };
            RaiseEventOptions opts = targetActorNumber > 0
                ? new RaiseEventOptions { TargetActors = new[] { targetActorNumber } }
                : new RaiseEventOptions { Receivers = ReceiverGroup.All };
            RaiseReliableJsonEvent(EVT_ENGINE_RESULT, payload, opts);
        }

        public void SendResyncSnapshotToActor(int targetActorNumber, BattleSnapshotDto snapshot)
        {
            if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || snapshot == null) return;
            PvpEngineResultPayload payload = new PvpEngineResultPayload
            {
                Success = true,
                ErrorMessage = string.Empty,
                TargetActorNumber = targetActorNumber,
                Snapshot = snapshot,
                Events = new List<CombatEventDto>()
            };
            RaiseEventOptions opts = targetActorNumber > 0
                ? new RaiseEventOptions { TargetActors = new[] { targetActorNumber } }
                : new RaiseEventOptions { Receivers = ReceiverGroup.Others };
            RaiseReliableJsonEvent(EVT_ENGINE_RESULT, payload, opts);
        }

        public void RequestSnapshotResync()
        {
            if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient) return;
            PvpForfeitOrSyncPayload payload = new PvpForfeitOrSyncPayload
            {
                IsForfeit = false,
                IsSyncRequest = true,
                SenderName = PhotonNetwork.NickName,
                Message = "SYNC"
            };
            RaiseReliableJsonEvent(EVT_FORFEIT_OR_SYNC, payload, new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient });
        }

        public BattleEngine TakeOrCreateMasterEngine(BattleStartConfigDto fallbackConfig)
        {
            if (MasterAuthEngine != null)
            {
                return MasterAuthEngine;
            }
            BattleEngine engine = new BattleEngine();
            engine.Initialize(fallbackConfig ?? new BattleStartConfigDto
            {
                GameMode = GameModeKind.OnlinePvp,
                IsPvpMode = true,
                Rules = BattleRulesConfig.CreateEnhanced()
            });
            MasterAuthEngine = engine;
            return engine;
        }

        public override void OnConnectedToMaster()
        {
            UpdateStatus(BuildConnectedRegionStatus());
            ExecutePendingRoomActionIfAny();
        }

        public override void OnJoinedRoom()
        {
            pendingAction = PendingRoomAction.None;
            hasBroadcastMatchStart = false;
            matchStartedInCurrentRoom = false;
            IsInActiveMatch = false;
            ClearPendingCombatTerminalState();
            masterRoster = null;
            clientRoster = null;
            MasterAuthEngine = null;
            LatestSyncedSnapshot = null;

            string code = CurrentRoomCode;
            OnWaitingRoomChanged?.Invoke(code);

            PvpRosterSubmitPayload localRoster = BuildLocalRosterPayload();
            if (PhotonNetwork.IsMasterClient)
            {
                masterRoster = localRoster;
                UpdateStatus($"Đang chờ đối thủ - Mã phòng: {code}");
            }
            else
            {
                UpdateStatus($"Đã vào phòng {code} - Đang gửi đội hình...");
                RaiseReliableJsonEvent(EVT_SUBMIT_ROSTER, localRoster, new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient });
            }
        }

        public override void OnCreateRoomFailed(short returnCode, string message)
        {
            pendingAction = PendingRoomAction.None;
            UpdateStatus(BuildConnectedRegionStatus());
            OnWaitingRoomChanged?.Invoke(string.Empty);
            OnError?.Invoke($"Không thể tạo phòng PvP ({returnCode}): {message}");
        }

        public override void OnJoinRoomFailed(short returnCode, string message)
        {
            pendingAction = PendingRoomAction.None;
            UpdateStatus(BuildConnectedRegionStatus());
            OnWaitingRoomChanged?.Invoke(string.Empty);
            OnError?.Invoke($"Không vào được phòng '{pendingRoomCode}': {message}");
        }

        public override void OnJoinRandomFailed(short returnCode, string message)
        {
            // Fallback an toàn nếu JoinRandomOrCreateRoom báo lỗi tìm phòng
            pendingAction = PendingRoomAction.None;
            string publicCode = GenerateReadableRoomCode(6);
            pendingRoomCode = publicCode;
            UpdateStatus($"Đang tạo phòng ghép nhanh ({publicCode})...");
            RoomOptions opts = new RoomOptions
            {
                MaxPlayers = 2,
                IsVisible = true,
                IsOpen = true
            };
            PhotonNetwork.CreateRoom(publicCode, opts);
        }

        public override void OnLeftRoom()
        {
            hasBroadcastMatchStart = false;
            matchStartedInCurrentRoom = false;
            IsInActiveMatch = false;
            ClearPendingCombatTerminalState();
            masterRoster = null;
            clientRoster = null;
            MasterAuthEngine = null;
            LatestSyncedSnapshot = null;
            OnWaitingRoomChanged?.Invoke(string.Empty);
            if (PhotonNetwork.IsConnectedAndReady)
            {
                UpdateStatus(BuildConnectedRegionStatus());
            }
            else
            {
                UpdateStatus("Đang quay về máy chủ Photon Cloud...");
            }
        }

        public override void OnPlayerEnteredRoom(Player newPlayer)
        {
            if (!PhotonNetwork.IsMasterClient) return;
            string oppName = newPlayer != null && !string.IsNullOrWhiteSpace(newPlayer.NickName)
                ? newPlayer.NickName
                : "Đối thủ";
            UpdateStatus($"Đối thủ {oppName} đã vào phòng! Đang đồng bộ đội hình...");

            if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.PlayerCount >= 2)
            {
                PhotonNetwork.CurrentRoom.IsOpen = false;
                PhotonNetwork.CurrentRoom.IsVisible = false;
            }
        }

        public override void OnPlayerLeftRoom(Player otherPlayer)
        {
            string oppName = otherPlayer != null && !string.IsNullOrWhiteSpace(otherPlayer.NickName)
                ? otherPlayer.NickName
                : "Đối thủ";

            if (IsInActiveMatch)
            {
                string msg = $"{oppName} đã rời trận hoặc mất kết nối! Bạn giành chiến thắng kỹ thuật.";
                IsInActiveMatch = false;
                HasPendingOpponentForfeit = true;
                PendingOpponentForfeitReason = msg;
                OnOpponentLeftOrForfeited?.Invoke(msg);
                return;
            }

            // Chỉ mở lại phòng nếu 2 người mới đang ở sảnh chờ (chưa bắt đầu trận nào trong phòng này)
            if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient && !matchStartedInCurrentRoom)
            {
                clientRoster = null;
                hasBroadcastMatchStart = false;
                if (PhotonNetwork.CurrentRoom != null)
                {
                    PhotonNetwork.CurrentRoom.IsOpen = true;
                }
                UpdateStatus($"Đối thủ đã rời phòng. Đang chờ đối thủ - Mã phòng: {CurrentRoomCode}");
            }
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            bool wasInMatch = IsInActiveMatch;
            pendingAction = PendingRoomAction.None;
            hasBroadcastMatchStart = false;
            matchStartedInCurrentRoom = false;
            IsInActiveMatch = false;
            masterRoster = null;
            clientRoster = null;
            MasterAuthEngine = null;
            LatestSyncedSnapshot = null;
            OnWaitingRoomChanged?.Invoke(string.Empty);

            UpdateStatus("Chưa kết nối");

            if (wasInMatch)
            {
                string msg = $"Mất kết nối Photon Cloud ({cause}). Trận PvP đã kết thúc.";
                HasPendingDisconnectMidMatch = true;
                PendingDisconnectReason = msg;
                OnDisconnectedMidMatch?.Invoke(msg);
            }
            else if (cause != DisconnectCause.DisconnectByClientLogic)
            {
                OnError?.Invoke($"Ngắt kết nối Photon Cloud: {cause}");
            }
        }

        public void OnEvent(EventData photonEvent)
        {
            if (photonEvent == null) return;
            byte code = photonEvent.Code;
            if (code < EVT_SUBMIT_ROSTER || code > EVT_FORFEIT_OR_SYNC) return;

            string json = photonEvent.CustomData as string;
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                switch (code)
                {
                    case EVT_SUBMIT_ROSTER:
                        HandleRosterSubmittedEvent(json, photonEvent.Sender);
                        break;

                    case EVT_START_MATCH:
                        HandleStartMatchEvent(json);
                        break;

                    case EVT_CLIENT_COMMAND:
                        HandleClientCommandEvent(json, photonEvent.Sender);
                        break;

                    case EVT_ENGINE_RESULT:
                        HandleEngineResultEvent(json);
                        break;

                    case EVT_FORFEIT_OR_SYNC:
                        HandleForfeitOrSyncEvent(json, photonEvent.Sender);
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PhotonPvpClient] Lỗi xử lý sự kiện {code}: {ex.Message}");
            }
        }

        private void HandleRosterSubmittedEvent(string json, int senderActor)
        {
            if (!PhotonNetwork.IsMasterClient || hasBroadcastMatchStart) return;
            PvpRosterSubmitPayload submitted = JsonUtility.FromJson<PvpRosterSubmitPayload>(json);
            if (submitted == null) return;
            submitted.ActorNumber = senderActor;

            if (masterRoster == null)
            {
                masterRoster = BuildLocalRosterPayload();
            }
            clientRoster = submitted;
            StartAuthoritativeMatchFromRosters();
        }

        private void StartAuthoritativeMatchFromRosters()
        {
            if (!PhotonNetwork.IsMasterClient || hasBroadcastMatchStart || masterRoster == null || clientRoster == null) return;
            hasBroadcastMatchStart = true;
            matchStartedInCurrentRoom = true;
            ClearPendingCombatTerminalState();

            string roomCode = CurrentRoomCode;
            BattleStartConfigDto cfg = BuildAuthoritativePvpStartConfig(roomCode, masterRoster, clientRoster);

            BattleEngine engine = new BattleEngine();
            engine.Initialize(cfg);
            MasterAuthEngine = engine;
            BattleSnapshotDto initialSnap = engine.ExportSnapshot();
            LatestSyncedSnapshot = initialSnap;

            PvpStartMatchPayload startPayload = new PvpStartMatchPayload
            {
                RoomCode = roomCode,
                MasterPlayerName = masterRoster.PlayerName,
                MasterTitle = masterRoster.EquippedTitle,
                ClientPlayerName = clientRoster.PlayerName,
                ClientTitle = clientRoster.EquippedTitle,
                StartConfig = cfg,
                InitialSnapshot = initialSnap
            };

            RaiseReliableJsonEvent(EVT_START_MATCH, startPayload, new RaiseEventOptions { Receivers = ReceiverGroup.All });
        }

        private void HandleStartMatchEvent(string json)
        {
            PvpStartMatchPayload payload = JsonUtility.FromJson<PvpStartMatchPayload>(json);
            if (payload == null || payload.InitialSnapshot == null) return;

            TeamSide localSide = PhotonNetwork.IsMasterClient ? TeamSide.Player : TeamSide.Enemy;
            string oppName = localSide == TeamSide.Player ? payload.ClientPlayerName : payload.MasterPlayerName;
            string oppTitle = localSide == TeamSide.Player ? payload.ClientTitle : payload.MasterTitle;

            IsInActiveMatch = true;
            matchStartedInCurrentRoom = true;
            ClearPendingCombatTerminalState();
            LatestSyncedSnapshot = payload.InitialSnapshot;

            BattleSessionData.ConfigurePhotonPvpBattle(
                localSide,
                payload.RoomCode,
                oppName,
                oppTitle,
                payload.StartConfig,
                payload.InitialSnapshot);

            OnMatchReadyToStart?.Invoke(payload);

            if (!string.Equals(SceneManager.GetActiveScene().name, "CombatScene", StringComparison.OrdinalIgnoreCase))
            {
                SceneManager.LoadScene("CombatScene");
            }
        }

        private void HandleClientCommandEvent(string json, int senderActor)
        {
            if (!PhotonNetwork.IsMasterClient) return;
            CombatCommandDto cmd = JsonUtility.FromJson<CombatCommandDto>(json);
            if (cmd == null) return;
            OnClientCommandReceived?.Invoke(senderActor, cmd);
        }

        private void HandleEngineResultEvent(string json)
        {
            PvpEngineResultPayload payload = JsonUtility.FromJson<PvpEngineResultPayload>(json);
            if (payload == null) return;

            if (payload.TargetActorNumber > 0 &&
                PhotonNetwork.LocalPlayer != null &&
                PhotonNetwork.LocalPlayer.ActorNumber != payload.TargetActorNumber)
            {
                return;
            }

            if (payload.Snapshot != null)
            {
                LatestSyncedSnapshot = payload.Snapshot;
                BattleSessionData.PvpInitialSnapshot = payload.Snapshot;
                if (payload.Snapshot.IsBattleEnded)
                {
                    IsInActiveMatch = false;
                }
            }

            OnEngineResultReceived?.Invoke(payload);
        }

        private void HandleForfeitOrSyncEvent(string json, int senderActor)
        {
            PvpForfeitOrSyncPayload payload = JsonUtility.FromJson<PvpForfeitOrSyncPayload>(json);
            if (payload == null) return;

            if (payload.IsSyncRequest)
            {
                if (PhotonNetwork.IsMasterClient)
                {
                    OnSnapshotResyncRequested?.Invoke(senderActor);
                }
                return;
            }

            if (payload.IsForfeit && IsInActiveMatch)
            {
                string msg = !string.IsNullOrWhiteSpace(payload.Message)
                    ? payload.Message
                    : "Đối thủ đã đầu hàng! Bạn giành chiến thắng kỹ thuật.";
                IsInActiveMatch = false;
                HasPendingOpponentForfeit = true;
                PendingOpponentForfeitReason = msg;
                OnOpponentLeftOrForfeited?.Invoke(msg);
            }
        }

        private bool EnsureReadyForRoomOperation()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            string nick = save != null ? save.Username : "Chiến Binh";

            if (PhotonNetwork.InRoom)
            {
                OnError?.Invoke("Bạn đang ở trong một phòng PvP. Hãy bấm RỜI PHÒNG trước khi thao tác mới.");
                pendingAction = PendingRoomAction.None;
                return false;
            }

            if (PhotonNetwork.IsConnectedAndReady)
            {
                PhotonNetwork.NickName = SanitizeNickname(nick);
                return true;
            }

            ConnectToPhoton(nick);
            return false;
        }

        private void ExecutePendingRoomActionIfAny()
        {
            if (pendingAction == PendingRoomAction.None || !PhotonNetwork.IsConnectedAndReady || PhotonNetwork.InRoom)
            {
                return;
            }

            PendingRoomAction action = pendingAction;
            switch (action)
            {
                case PendingRoomAction.CreateRoom:
                {
                    string code = string.IsNullOrEmpty(pendingRoomCode) ? GenerateReadableRoomCode(6) : pendingRoomCode;
                    pendingRoomCode = code;
                    UpdateStatus($"Đang tạo phòng PvP ({code})...");
                    RoomOptions opts = new RoomOptions
                    {
                        MaxPlayers = 2,
                        IsVisible = false,
                        IsOpen = true
                    };
                    PhotonNetwork.CreateRoom(code, opts);
                    break;
                }

                case PendingRoomAction.JoinByCode:
                {
                    UpdateStatus($"Đang vào phòng {pendingRoomCode}...");
                    PhotonNetwork.JoinRoom(pendingRoomCode);
                    break;
                }

                case PendingRoomAction.QuickMatch:
                {
                    string publicCode = GenerateReadableRoomCode(6);
                    pendingRoomCode = publicCode;
                    UpdateStatus("Đang tìm trận nhanh trên Photon Cloud...");
                    RoomOptions opts = new RoomOptions
                    {
                        MaxPlayers = 2,
                        IsVisible = true,
                        IsOpen = true
                    };
                    PhotonNetwork.JoinRandomOrCreateRoom(
                        expectedCustomRoomProperties: null,
                        expectedMaxPlayers: 2,
                        matchingType: MatchmakingMode.FillRoom,
                        typedLobby: null,
                        sqlLobbyFilter: null,
                        roomName: publicCode,
                        roomOptions: opts,
                        expectedUsers: null);
                    break;
                }
            }
        }

        private void StoreSelectedHeroes(List<string> selectedHeroIds)
        {
            pendingSelectedHeroIds.Clear();
            if (selectedHeroIds != null)
            {
                for (int i = 0; i < selectedHeroIds.Count; i++)
                {
                    string id = selectedHeroIds[i];
                    if (!string.IsNullOrWhiteSpace(id) && !pendingSelectedHeroIds.Contains(id))
                    {
                        pendingSelectedHeroIds.Add(id.Trim());
                    }
                    if (pendingSelectedHeroIds.Count >= 4) break;
                }
            }
        }

        private PvpRosterSubmitPayload BuildLocalRosterPayload()
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            string displayName = !string.IsNullOrWhiteSpace(PhotonNetwork.NickName)
                ? PhotonNetwork.NickName
                : (save != null && !string.IsNullOrWhiteSpace(save.Username) ? save.Username : "Chiến Binh");
            string title = save != null && !string.IsNullOrWhiteSpace(save.EquippedTitle)
                ? save.EquippedTitle
                : (save != null ? save.ActiveTitle : "Tân Binh Sunsworn");

            List<string> heroes = SanitizeHeroIdList(pendingSelectedHeroIds, save);
            List<string> tacticals = BuildTacticalCardList(save);

            return new PvpRosterSubmitPayload
            {
                PlayerName = displayName,
                EquippedTitle = title ?? string.Empty,
                ActorNumber = PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : 0,
                HeroIds = heroes,
                TacticalCardIds = tacticals
            };
        }

        private static List<string> SanitizeHeroIdList(List<string> preferred, PlayerSaveDataDto save)
        {
            GameCatalog.EnsureInitialized();
            List<string> result = new List<string>(4);

            if (preferred != null)
            {
                for (int i = 0; i < preferred.Count && result.Count < 4; i++)
                {
                    string id = preferred[i];
                    if (!string.IsNullOrWhiteSpace(id) && GameCatalog.GetHero(id) != null && !result.Contains(id))
                    {
                        result.Add(id);
                    }
                }
            }

            if (result.Count < 4 && save != null && save.UnlockedHeroIds != null)
            {
                for (int i = 0; i < save.UnlockedHeroIds.Count && result.Count < 4; i++)
                {
                    string id = save.UnlockedHeroIds[i];
                    if (!string.IsNullOrWhiteSpace(id) && GameCatalog.GetHero(id) != null && !result.Contains(id))
                    {
                        result.Add(id);
                    }
                }
            }

            string[] fallbacks = { "Paladin", "Assassin", "Sniper", "Mage" };
            for (int i = 0; i < fallbacks.Length && result.Count < 4; i++)
            {
                if (!result.Contains(fallbacks[i]))
                {
                    result.Add(fallbacks[i]);
                }
            }

            return result;
        }

        private static List<string> BuildTacticalCardList(PlayerSaveDataDto save)
        {
            List<string> result = new List<string>(4);
            if (BattleSessionData.SelectedTacticalCards != null && BattleSessionData.SelectedTacticalCards.Count > 0)
            {
                for (int i = 0; i < BattleSessionData.SelectedTacticalCards.Count && result.Count < 4; i++)
                {
                    CardData cd = BattleSessionData.SelectedTacticalCards[i];
                    if (cd != null && !string.IsNullOrEmpty(cd.CardID) && !result.Contains(cd.CardID))
                    {
                        result.Add(cd.CardID);
                    }
                }
            }

            if (result.Count == 0 && save != null && save.UnlockedTacticalCardIds != null)
            {
                for (int i = 0; i < save.UnlockedTacticalCardIds.Count && result.Count < 4; i++)
                {
                    string cid = save.UnlockedTacticalCardIds[i];
                    if (!string.IsNullOrEmpty(cid) && !result.Contains(cid))
                    {
                        result.Add(cid);
                    }
                }
            }

            string[] defaults =
            {
                "CARD_TACTICAL_SHIELD",
                "CARD_TACTICAL_ATTACK_UP",
                "CARD_TACTICAL_CLEANSE",
                "CARD_TACTICAL_HEAL"
            };
            for (int i = 0; i < defaults.Length && result.Count < 4; i++)
            {
                if (!result.Contains(defaults[i]))
                {
                    result.Add(defaults[i]);
                }
            }

            return result;
        }

        private static BattleStartConfigDto BuildAuthoritativePvpStartConfig(
            string roomCode,
            PvpRosterSubmitPayload p1Roster,
            PvpRosterSubmitPayload p2Roster)
        {
            GameCatalog.EnsureInitialized();
            BattleStartConfigDto cfg = new BattleStartConfigDto
            {
                MatchId = $"PHOTON_{roomCode}_{Guid.NewGuid().ToString("N").Substring(0, 6)}",
                MatchSeed = Environment.TickCount ^ Guid.NewGuid().GetHashCode(),
                GameMode = GameModeKind.OnlinePvp,
                StageId = "PVP_PHOTON",
                StageName = $"PvP 1v1 (Phòng {roomCode})",
                EnvironmentName = "Đấu Trường Photon Cloud — Bàn Cờ Tương Tác & Đột Kích",
                IsPvpMode = true,
                HasFireEnvironment = false,
                MaxTurnsLimit = 0,
                OverrideStartingAP = -1,
                Rules = BattleRulesConfig.CreateEnhanced()
            };

            AddSquadToPvpConfig(cfg, TeamSide.Player, "P", p1Roster.HeroIds);
            AddSquadToPvpConfig(cfg, TeamSide.Enemy, "E", p2Roster.HeroIds);

            if (p1Roster.TacticalCardIds != null) cfg.PlayerTacticalCardIds.AddRange(p1Roster.TacticalCardIds);
            if (p2Roster.TacticalCardIds != null) cfg.EnemyTacticalCardIds.AddRange(p2Roster.TacticalCardIds);

            EnsureDefaultTacticals(cfg.PlayerTacticalCardIds);
            EnsureDefaultTacticals(cfg.EnemyTacticalCardIds);
            return cfg;
        }

        private static void AddSquadToPvpConfig(BattleStartConfigDto cfg, TeamSide ownerSide, string prefix, List<string> heroIds)
        {
            List<string> safeHeroes = SanitizeHeroIdList(heroIds, null);
            List<string> frontlinePreferred = new List<string>();
            List<string> backlinePreferred = new List<string>();

            for (int i = 0; i < safeHeroes.Count; i++)
            {
                string id = safeHeroes[i];
                if (id == "Sniper" || id == "Mage")
                {
                    backlinePreferred.Add(id);
                }
                else
                {
                    frontlinePreferred.Add(id);
                }
            }

            int[,] frontCoords = { { 0, 1 }, { 0, 0 }, { 0, 2 } };
            int[,] backCoords = { { 1, 1 }, { 1, 2 }, { 1, 0 } };
            bool[,] occupied = new bool[GridBoardState.Rows, GridBoardState.Cols];

            int unitIdx = 0;
            for (int i = 0; i < frontlinePreferred.Count; i++)
            {
                if (TryAllocateSlot(occupied, frontCoords, out int r, out int c) ||
                    TryAllocateSlot(occupied, backCoords, out r, out c))
                {
                    cfg.Units.Add(StoryCatalog.CreateHeroSlot($"{prefix}_{frontlinePreferred[i]}_{unitIdx++}", frontlinePreferred[i], ownerSide, ownerSide, r, c));
                }
            }
            for (int i = 0; i < backlinePreferred.Count; i++)
            {
                if (TryAllocateSlot(occupied, backCoords, out int r, out int c) ||
                    TryAllocateSlot(occupied, frontCoords, out r, out c))
                {
                    cfg.Units.Add(StoryCatalog.CreateHeroSlot($"{prefix}_{backlinePreferred[i]}_{unitIdx++}", backlinePreferred[i], ownerSide, ownerSide, r, c));
                }
            }
        }

        private static bool TryAllocateSlot(bool[,] occupied, int[,] preferredOrder, out int row, out int col)
        {
            for (int i = 0; i < preferredOrder.GetLength(0); i++)
            {
                int r = preferredOrder[i, 0];
                int c = preferredOrder[i, 1];
                if (!occupied[r, c])
                {
                    occupied[r, c] = true;
                    row = r;
                    col = c;
                    return true;
                }
            }
            row = 0;
            col = 0;
            return false;
        }

        private static void EnsureDefaultTacticals(List<string> list)
        {
            if (list.Count > 0) return;
            list.Add("CARD_TACTICAL_SHIELD");
            list.Add("CARD_TACTICAL_ATTACK_UP");
            list.Add("CARD_TACTICAL_CLEANSE");
            list.Add("CARD_TACTICAL_HEAL");
        }

        private static void RaiseReliableJsonEvent<T>(byte eventCode, T payload, RaiseEventOptions options)
        {
            string json = JsonUtility.ToJson(payload);
            PhotonNetwork.RaiseEvent(eventCode, json, options, SendOptions.SendReliable);
        }

        private void UpdateStatus(string text)
        {
            ConnectionStatusText = text ?? string.Empty;
            OnConnectionStatusChanged?.Invoke(ConnectionStatusText);
        }

        private static string BuildConnectedRegionStatus()
        {
            string rawRegion = PhotonNetwork.CloudRegion;
            if (string.IsNullOrWhiteSpace(rawRegion))
            {
                return "Đã kết nối Photon Cloud (Asia)";
            }

            string clean = rawRegion.Replace("/*", string.Empty).Trim();
            if (string.Equals(clean, "asia", StringComparison.OrdinalIgnoreCase))
            {
                return "Đã kết nối Photon Cloud (Asia)";
            }
            return $"Đã kết nối Photon Cloud ({clean.ToUpperInvariant()})";
        }

        private static string SanitizeNickname(string nickname)
        {
            string clean = string.IsNullOrWhiteSpace(nickname) ? "Chiến Binh" : nickname.Trim();
            return clean.Length > 24 ? clean.Substring(0, 24) : clean;
        }

        private static string NormalizeRoomCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            return raw.Trim().ToUpperInvariant();
        }

        private static string GenerateReadableRoomCode(int length)
        {
            System.Random rng = new System.Random(Environment.TickCount ^ Guid.NewGuid().GetHashCode());
            char[] buf = new char[length];
            for (int i = 0; i < length; i++)
            {
                buf[i] = RoomCodeAlphabet[rng.Next(RoomCodeAlphabet.Length)];
            }
            return new string(buf);
        }
    }
}
