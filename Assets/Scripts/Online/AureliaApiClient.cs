using System;
using System.Collections;
using System.Text;
using Aurelia.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Aurelia.UnityClient.Online
{
    /// <summary>
    /// Client REST API giao tiếp với ASP.NET Core 9 Server (Auth, Cloud Save, Leaderboard, Async Arena, Puzzle UGC).
    /// </summary>
    public class AureliaApiClient : MonoBehaviour
    {
        public static AureliaApiClient Instance { get; private set; }

        public static AureliaApiClient EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("AureliaApiClient");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AureliaApiClient>();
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

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private string BaseUrl => string.IsNullOrEmpty(BattleSessionData.ServerBaseUrl)
            ? "http://127.0.0.1:5080"
            : BattleSessionData.ServerBaseUrl.TrimEnd('/');

        public void LoginOrRegister(string username, string password, Action<bool, string, AuthResponseDto> callback)
        {
            AuthRequestDto req = new AuthRequestDto { Username = username, Password = password };
            StartCoroutine(PostJsonCoroutine("/api/auth/login-or-register", JsonUtility.ToJson(req), null, (ok, body, err) =>
            {
                if (!ok)
                {
                    callback?.Invoke(false, err, null);
                    return;
                }
                if (!TryParseJson(body, out AuthResponseDto res) || res == null)
                {
                    callback?.Invoke(false, "Phản hồi đăng nhập từ Server không đúng định dạng JSON.", null);
                    return;
                }
                if (res.Success)
                {
                    PlayerSaveDataDto save = JsonSaveService.Load();
                    save.PlayerId = res.PlayerId;
                    save.Username = res.Username;
                    save.AuthToken = res.Token;
                    if (res.Profile != null && res.Profile.UpdatedAtUnix >= save.UpdatedAtUnix)
                    {
                        res.Profile.AuthToken = res.Token;
                        JsonSaveService.ReplaceFromCloud(res.Profile);
                    }
                    else
                    {
                        JsonSaveService.Save(save);
                    }
                }
                callback?.Invoke(res.Success, !string.IsNullOrEmpty(res.Message) ? res.Message : "Lỗi phản hồi", res);
            }));
        }

        public void UploadCloudSave(Action<bool, string> callback)
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            string json = JsonUtility.ToJson(save);
            StartCoroutine(PostJsonCoroutine("/api/profile/save", json, save.AuthToken, (ok, body, err) =>
            {
                callback?.Invoke(ok, ok ? "Đã đồng bộ Cloud Save!" : err);
            }));
        }

        public void DownloadCloudSave(Action<bool, string> callback)
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            StartCoroutine(GetJsonCoroutine($"/api/profile/{UnityWebRequest.EscapeURL(save.PlayerId)}", save.AuthToken, (ok, body, err) =>
            {
                if (!ok)
                {
                    callback?.Invoke(false, err);
                    return;
                }
                if (TryParseJson(body, out PlayerSaveDataDto cloud) && cloud != null)
                {
                    cloud.AuthToken = save.AuthToken;
                    JsonSaveService.ReplaceFromCloud(cloud);
                    callback?.Invoke(true, "Đã tải dữ liệu từ Cloud!");
                }
                else
                {
                    callback?.Invoke(false, "Dữ liệu Cloud trống hoặc không đúng định dạng JSON.");
                }
            }));
        }

        public void SubmitLeaderboardScore(string category, int score, string detail, Action<bool, string> callback = null)
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            LeaderboardEntryDto entry = new LeaderboardEntryDto
            {
                PlayerId = save.PlayerId,
                Username = save.Username,
                Category = category,
                Score = score,
                Detail = string.IsNullOrEmpty(detail) ? save.ActiveTitle : detail
            };
            StartCoroutine(PostJsonCoroutine("/api/leaderboard", JsonUtility.ToJson(entry), save.AuthToken, (ok, _, err) =>
            {
                callback?.Invoke(ok, ok ? "Đã ghi bảng xếp hạng!" : err);
            }));
        }

        public void GetLeaderboard(string category, Action<bool, LeaderboardListResponseDto, string> callback)
        {
            StartCoroutine(GetJsonCoroutine($"/api/leaderboard?category={UnityWebRequest.EscapeURL(category)}", null, (ok, body, err) =>
            {
                if (!ok)
                {
                    callback?.Invoke(false, null, err);
                    return;
                }
                if (!TryParseJson(body, out LeaderboardListResponseDto list) || list == null)
                {
                    callback?.Invoke(false, null, "Dữ liệu Bảng Xếp Hạng không đúng định dạng JSON.");
                    return;
                }
                callback?.Invoke(true, list, string.Empty);
            }));
        }

        public void UploadArenaDefense(ArenaDefenseDto defense, Action<bool, string> callback)
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            StartCoroutine(PostJsonCoroutine("/api/arena/defense", JsonUtility.ToJson(defense), save.AuthToken, (ok, _, err) =>
            {
                callback?.Invoke(ok, ok ? "Đã đăng đội hình phòng thủ Async Arena!" : err);
            }));
        }

        public void GetArenaOpponents(Action<bool, ArenaOpponentListDto, string> callback)
        {
            StartCoroutine(GetJsonCoroutine("/api/arena/opponents", null, (ok, body, err) =>
            {
                if (!ok)
                {
                    callback?.Invoke(false, null, err);
                    return;
                }
                if (!TryParseJson(body, out ArenaOpponentListDto list) || list == null)
                {
                    callback?.Invoke(false, null, "Dữ liệu đối thủ Arena không đúng định dạng JSON.");
                    return;
                }
                callback?.Invoke(true, list, string.Empty);
            }));
        }

        public void GetSharedPuzzles(Action<bool, PuzzleShareListDto, string> callback)
        {
            StartCoroutine(GetJsonCoroutine("/api/puzzles", null, (ok, body, err) =>
            {
                if (!ok)
                {
                    callback?.Invoke(false, null, err);
                    return;
                }
                if (!TryParseJson(body, out PuzzleShareListDto list) || list == null)
                {
                    callback?.Invoke(false, null, "Dữ liệu Cờ Thế cộng đồng không đúng định dạng JSON.");
                    return;
                }
                callback?.Invoke(true, list, string.Empty);
            }));
        }

        public void PublishPuzzle(PuzzleDefinitionDto puzzle, Action<bool, string> callback)
        {
            PlayerSaveDataDto save = JsonSaveService.Load();
            StartCoroutine(PostJsonCoroutine("/api/puzzles", JsonUtility.ToJson(puzzle), save.AuthToken, (ok, _, err) =>
            {
                callback?.Invoke(ok, ok ? "Đã chia sẻ màn Cờ Thế lên máy chủ!" : err);
            }));
        }

        private static bool TryParseJson<T>(string json, out T result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                result = JsonUtility.FromJson<T>(json);
                return result != null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AureliaApiClient] Lỗi parse JSON ({typeof(T).Name}): {ex.Message}");
                return false;
            }
        }

        private IEnumerator GetJsonCoroutine(string path, string token, Action<bool, string, string> done)
        {
            using (UnityWebRequest req = UnityWebRequest.Get(BaseUrl + path))
            {
                req.timeout = 6;
                if (!string.IsNullOrEmpty(token))
                {
                    req.SetRequestHeader("Authorization", "Bearer " + token);
                }
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    done?.Invoke(true, req.downloadHandler.text, string.Empty);
                }
                else
                {
                    done?.Invoke(false, string.Empty, $"Không kết nối được Server ({req.error})");
                }
            }
        }

        private IEnumerator PostJsonCoroutine(string path, string jsonBody, string token, Action<bool, string, string> done)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(jsonBody ?? "{}");
            using (UnityWebRequest req = new UnityWebRequest(BaseUrl + path, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = 6;
                req.SetRequestHeader("Content-Type", "application/json");
                if (!string.IsNullOrEmpty(token))
                {
                    req.SetRequestHeader("Authorization", "Bearer " + token);
                }
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    done?.Invoke(true, req.downloadHandler.text, string.Empty);
                }
                else
                {
                    done?.Invoke(false, req.downloadHandler != null ? req.downloadHandler.text : string.Empty,
                        $"Lỗi kết nối Server ({req.error})");
                }
            }
        }
    }
}
