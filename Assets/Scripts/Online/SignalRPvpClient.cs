using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Aurelia.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Aurelia.UnityClient.Online
{
    /// <summary>
    /// Client SignalR JSON Hub thuần .NET Standard 2.1 (dùng ClientWebSocket + /negotiate)
    /// giúp kết nối thẳng tới ASP.NET Core 9 SignalR Hub mà không cần thêm DLL ngoài.
    /// </summary>
    public class SignalRPvpClient : MonoBehaviour
    {
        public static SignalRPvpClient Instance { get; private set; }

        private const char RecordSeparator = '\u001e';

        public bool IsConnected => webSocket != null && webSocket.State == WebSocketState.Open && handshakeDone;

        public event Action<PvpRoomStateDto> OnRoomUpdated;
        public event Action<PvpRoomStateDto> OnMatchStarted;
        public event Action<CombatCommandResultDto, BattleSnapshotDto> OnCommandApplied;
        public event Action<string> OnServerError;
        public event Action<string> OnConnectionStatusChanged;

        private ClientWebSocket webSocket;
        private CancellationTokenSource cts;
        private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
        private bool isDisposed;
        private bool handshakeDone;
        private int nextInvocationId = 1;
        private readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();

        public static SignalRPvpClient EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("SignalRPvpClient");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SignalRPvpClient>();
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
        }

        private void Update()
        {
            while (mainThreadQueue.TryDequeue(out Action act))
            {
                act?.Invoke();
            }
        }

        private void OnDestroy()
        {
            isDisposed = true;
            Disconnect();
            try
            {
                sendLock.Dispose();
            }
            catch { }
            if (Instance == this) Instance = null;
        }

        public void ConnectAndRun(string baseUrl, Action onReady, Action<string> onError)
        {
            if (IsConnected)
            {
                onReady?.Invoke();
                return;
            }
            StartCoroutine(ConnectRoutine(baseUrl, onReady, onError));
        }

        public void Disconnect()
        {
            handshakeDone = false;
            try
            {
                cts?.Cancel();
                webSocket?.Dispose();
            }
            catch { }
            cts = null;
            webSocket = null;
        }

        private IEnumerator ConnectRoutine(string baseUrl, Action onReady, Action<string> onError)
        {
            Disconnect();
            string cleanBase = string.IsNullOrEmpty(baseUrl) ? "http://127.0.0.1:5080" : baseUrl.TrimEnd('/');
            string negotiateUrl = cleanBase + "/hubs/pvp/negotiate?negotiateVersion=1";

            string connectionToken = string.Empty;
            using (UnityWebRequest req = new UnityWebRequest(negotiateUrl, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Array.Empty<byte>());
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = 5;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    string err = $"Không kết nối được SignalR /negotiate: {req.error}";
                    OnConnectionStatusChanged?.Invoke(err);
                    onError?.Invoke(err);
                    yield break;
                }

                string negBody = req.downloadHandler.text;
                connectionToken = ExtractJsonStringField(negBody, "connectionToken");
                if (string.IsNullOrEmpty(connectionToken))
                {
                    connectionToken = ExtractJsonStringField(negBody, "connectionId");
                }
            }

            string wsBase = cleanBase.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? "wss://" + cleanBase.Substring(8)
                : (cleanBase.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? "ws://" + cleanBase.Substring(7) : "ws://" + cleanBase);

            string wsUrl = string.IsNullOrEmpty(connectionToken)
                ? $"{wsBase}/hubs/pvp"
                : $"{wsBase}/hubs/pvp?id={Uri.EscapeDataString(connectionToken)}";

            cts = new CancellationTokenSource();
            webSocket = new ClientWebSocket();

            Task connectTask = ConnectAndHandshakeAsync(wsUrl, cts.Token);
            while (!connectTask.IsCompleted)
            {
                yield return null;
            }

            if (connectTask.IsFaulted || !handshakeDone)
            {
                string msg = connectTask.Exception != null ? connectTask.Exception.GetBaseException().Message : "Lỗi bắt tay WebSocket SignalR";
                OnConnectionStatusChanged?.Invoke(msg);
                onError?.Invoke(msg);
                yield break;
            }

            OnConnectionStatusChanged?.Invoke("Đã kết nối SignalR PvP Server!");
            _ = ReceiveLoopAsync(cts.Token);
            onReady?.Invoke();
        }

        private async Task ConnectAndHandshakeAsync(string wsUrl, CancellationToken token)
        {
            await webSocket.ConnectAsync(new Uri(wsUrl), token);
            string handshake = "{\"protocol\":\"json\",\"version\":1}" + RecordSeparator;
            await SendRawAsync(handshake, token);

            string firstFrame = await ReadOneFrameAsync(token);
            if (!string.IsNullOrEmpty(firstFrame))
            {
                handshakeDone = true;
            }
        }

        private async Task ReceiveLoopAsync(CancellationToken token)
        {
            StringBuilder buffer = new StringBuilder();
            byte[] chunk = new byte[8192];

            try
            {
                while (!token.IsCancellationRequested && webSocket != null && webSocket.State == WebSocketState.Open)
                {
                    WebSocketReceiveResult res = await webSocket.ReceiveAsync(new ArraySegment<byte>(chunk), token);
                    if (res.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }
                    buffer.Append(Encoding.UTF8.GetString(chunk, 0, res.Count));
                    if (res.EndOfMessage)
                    {
                        string all = buffer.ToString();
                        buffer.Clear();
                        string[] frames = all.Split(new[] { RecordSeparator }, StringSplitOptions.RemoveEmptyEntries);
                        for (int i = 0; i < frames.Length; i++)
                        {
                            HandleHubFrame(frames[i]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                {
                    mainThreadQueue.Enqueue(() => OnConnectionStatusChanged?.Invoke("Mất kết nối PvP: " + ex.Message));
                }
            }
        }

        private async Task<string> ReadOneFrameAsync(CancellationToken token)
        {
            byte[] buf = new byte[4096];
            StringBuilder sb = new StringBuilder();
            while (!token.IsCancellationRequested)
            {
                WebSocketReceiveResult res = await webSocket.ReceiveAsync(new ArraySegment<byte>(buf), token);
                sb.Append(Encoding.UTF8.GetString(buf, 0, res.Count));
                if (res.EndOfMessage) break;
            }
            return sb.ToString();
        }

        private void HandleHubFrame(string frame)
        {
            int msgType = ExtractJsonIntField(frame, "type");
            if (msgType == 6)
            {
                // Ping -> Pong
                _ = SendRawAsync("{\"type\":6}" + RecordSeparator, cts != null ? cts.Token : CancellationToken.None);
                return;
            }
            if (msgType == 7)
            {
                string closeErr = ExtractJsonStringField(frame, "error");
                mainThreadQueue.Enqueue(() => OnServerError?.Invoke(string.IsNullOrEmpty(closeErr) ? "Phòng đấu đã đóng." : closeErr));
                return;
            }
            if (msgType != 1) return;

            string target = ExtractJsonStringField(frame, "target");
            List<string> args = ExtractJsonStringArrayField(frame, "arguments");

            mainThreadQueue.Enqueue(() => DispatchInvocation(target, args));
        }

        private void DispatchInvocation(string target, List<string> args)
        {
            string arg0 = args.Count > 0 ? args[0] : string.Empty;
            string arg1 = args.Count > 1 ? args[1] : string.Empty;

            switch (target)
            {
                case "RoomUpdated":
                    if (!string.IsNullOrEmpty(arg0))
                    {
                        PvpRoomStateDto room = JsonUtility.FromJson<PvpRoomStateDto>(arg0);
                        BattleSessionData.ActivePvpRoom = room;
                        OnRoomUpdated?.Invoke(room);
                    }
                    break;

                case "MatchStarted":
                    if (!string.IsNullOrEmpty(arg0))
                    {
                        PvpRoomStateDto started = JsonUtility.FromJson<PvpRoomStateDto>(arg0);
                        BattleSessionData.ActivePvpRoom = started;
                        OnMatchStarted?.Invoke(started);
                    }
                    break;

                case "CommandApplied":
                    CombatCommandResultDto res = !string.IsNullOrEmpty(arg0) ? JsonUtility.FromJson<CombatCommandResultDto>(arg0) : null;
                    BattleSnapshotDto snap = !string.IsNullOrEmpty(arg1) ? JsonUtility.FromJson<BattleSnapshotDto>(arg1) : null;
                    OnCommandApplied?.Invoke(res, snap);
                    break;

                case "ServerError":
                    OnServerError?.Invoke(arg0);
                    break;
            }
        }

        public void CreateRoom(string playerId, string playerName, List<UnitSetupSlotDto> units, List<string> tacticalIds)
        {
            ArenaDefenseDto setup = new ArenaDefenseDto
            {
                PlayerId = playerId,
                Username = playerName,
                Units = units,
                TacticalCardIds = tacticalIds
            };
            InvokeHubMethod("CreateRoom", playerId, playerName, JsonUtility.ToJson(setup));
        }

        public void JoinRoom(string roomCode, string playerId, string playerName, List<UnitSetupSlotDto> units, List<string> tacticalIds)
        {
            ArenaDefenseDto setup = new ArenaDefenseDto
            {
                PlayerId = playerId,
                Username = playerName,
                Units = units,
                TacticalCardIds = tacticalIds
            };
            InvokeHubMethod("JoinRoom", roomCode, playerId, playerName, JsonUtility.ToJson(setup));
        }

        public void QuickMatch(string playerId, string playerName, List<UnitSetupSlotDto> units, List<string> tacticalIds)
        {
            ArenaDefenseDto setup = new ArenaDefenseDto
            {
                PlayerId = playerId,
                Username = playerName,
                Units = units,
                TacticalCardIds = tacticalIds
            };
            InvokeHubMethod("QuickMatch", playerId, playerName, JsonUtility.ToJson(setup));
        }

        public void SendCombatCommand(string roomCode, string playerId, CombatCommandDto cmd)
        {
            InvokeHubMethod("SendCombatCommand", roomCode, playerId, JsonUtility.ToJson(cmd));
        }

        public void ReconnectRoom(string roomCode, string playerId)
        {
            InvokeHubMethod("ReconnectRoom", roomCode, playerId);
        }

        private void InvokeHubMethod(string targetMethod, params string[] stringArgs)
        {
            if (!IsConnected)
            {
                OnServerError?.Invoke("Chưa kết nối tới SignalR Server.");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.Append("{\"type\":1,\"invocationId\":\"").Append(nextInvocationId++).Append("\",");
            sb.Append("\"target\":\"").Append(EscapeJson(targetMethod)).Append("\",");
            sb.Append("\"arguments\":[");
            for (int i = 0; i < stringArgs.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('"').Append(EscapeJson(stringArgs[i] ?? string.Empty)).Append('"');
            }
            sb.Append("]}").Append(RecordSeparator);

            _ = SendRawAsync(sb.ToString(), cts != null ? cts.Token : CancellationToken.None);
        }

        private async Task SendRawAsync(string payload, CancellationToken token)
        {
            if (isDisposed || webSocket == null || webSocket.State != WebSocketState.Open) return;
            bool lockTaken = false;
            try
            {
                await sendLock.WaitAsync(token);
                lockTaken = true;
                if (isDisposed || webSocket == null || webSocket.State != WebSocketState.Open) return;
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                await webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (WebSocketException ex)
            {
                if (!token.IsCancellationRequested && !isDisposed)
                {
                    mainThreadQueue.Enqueue(() => OnConnectionStatusChanged?.Invoke("Lỗi gửi WebSocket: " + ex.Message));
                }
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested && !isDisposed)
                {
                    mainThreadQueue.Enqueue(() => OnConnectionStatusChanged?.Invoke("Lỗi gửi dữ liệu PvP: " + ex.Message));
                }
            }
            finally
            {
                if (lockTaken && !isDisposed)
                {
                    try
                    {
                        sendLock.Release();
                    }
                    catch (ObjectDisposedException) { }
                }
            }
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\\", "\\\\")
                    .Replace("\"", "\\\"")
                    .Replace("\n", "\\n")
                    .Replace("\r", "\\r")
                    .Replace("\t", "\\t");
        }

        private static string ExtractJsonStringField(string json, string field)
        {
            if (string.IsNullOrEmpty(json)) return string.Empty;
            string needle = "\"" + field + "\":";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return string.Empty;
            int pos = idx + needle.Length;
            while (pos < json.Length && char.IsWhiteSpace(json[pos])) pos++;
            if (pos >= json.Length || json[pos] != '"') return string.Empty;
            return ReadQuotedString(json, ref pos);
        }

        private static int ExtractJsonIntField(string json, string field)
        {
            if (string.IsNullOrEmpty(json)) return 0;
            string needle = "\"" + field + "\":";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return 0;
            int pos = idx + needle.Length;
            while (pos < json.Length && char.IsWhiteSpace(json[pos])) pos++;
            int start = pos;
            while (pos < json.Length && (char.IsDigit(json[pos]) || json[pos] == '-')) pos++;
            if (pos > start && int.TryParse(json.Substring(start, pos - start), out int val)) return val;
            return 0;
        }

        private static List<string> ExtractJsonStringArrayField(string json, string field)
        {
            List<string> list = new List<string>();
            if (string.IsNullOrEmpty(json)) return list;
            string needle = "\"" + field + "\":";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return list;
            int pos = idx + needle.Length;
            while (pos < json.Length && char.IsWhiteSpace(json[pos])) pos++;
            if (pos >= json.Length || json[pos] != '[') return list;
            pos++;
            while (pos < json.Length)
            {
                while (pos < json.Length && (char.IsWhiteSpace(json[pos]) || json[pos] == ',')) pos++;
                if (pos >= json.Length || json[pos] == ']') break;
                if (json[pos] == '"')
                {
                    list.Add(ReadQuotedString(json, ref pos));
                }
                else
                {
                    pos++;
                }
            }
            return list;
        }

        private static string ReadQuotedString(string json, ref int pos)
        {
            if (pos >= json.Length || json[pos] != '"') return string.Empty;
            pos++;
            StringBuilder sb = new StringBuilder();
            while (pos < json.Length)
            {
                char c = json[pos++];
                if (c == '"') break;
                if (c == '\\' && pos < json.Length)
                {
                    char esc = json[pos++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (pos + 4 <= json.Length && int.TryParse(json.Substring(pos, 4), System.Globalization.NumberStyles.HexNumber, null, out int code))
                            {
                                sb.Append((char)code);
                                pos += 4;
                            }
                            break;
                        default: sb.Append(esc); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}
