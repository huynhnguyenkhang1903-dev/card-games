using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Aurelia.Online
{
    /// <summary>
    /// Dịch vụ quảng cáo có thưởng thật qua Unity LevelPlay (Ads Mediation 9.7.1).
    /// - Trên thiết bị Android / iOS thật: khởi tạo LevelPlay SDK, tải trước và phát Rewarded Ad thật.
    /// - Trên Unity Editor / Windows PC: giữ nguyên fallback giả lập ở RewardedAdManager để dễ demo.
    /// </summary>
    public class LevelPlayAdsService : MonoBehaviour
    {
        public const string DefaultAndroidAppKey = "2b25d4da5";
        public const string DefaultAndroidRewardedAdUnitId = "wqnhyw6elgzdrm67";

        [Header("LevelPlay App Keys")]
        [SerializeField] private string androidAppKey = DefaultAndroidAppKey;
        [SerializeField] private string iosAppKey = "";

        [Header("LevelPlay Rewarded Ad Unit IDs")]
        [SerializeField] private string androidRewardedAdUnitId = DefaultAndroidRewardedAdUnitId;
        [SerializeField] private string iosRewardedAdUnitId = "";

        [Header("Development Options")]
        [Tooltip("Chỉ bật khi cần mở LevelPlay Test Suite trên điện thoại thật. Tắt trước khi phát hành chính thức.")]
        [SerializeField] private bool enableTestSuite = false;

        [Tooltip("Bật nếu muốn dùng EditorRewardedAd mock của LevelPlay thay vì đếm ngược 5s khi chạy trong Unity Editor.")]
        [SerializeField] private bool useLevelPlayInEditor = false;

        private static LevelPlayAdsService instance;

        private LevelPlayRewardedAd rewardedAd;
        private bool isInitializing = false;
        private bool isInitialized = false;
        private bool isShowingAd = false;
        private bool rewardGrantedForCurrentShow = false;
        private int loadRetryCount = 0;
        private bool retryScheduled = false;

        private Action pendingOnRewarded;
        private Action<string> pendingOnFailed;
        private Action pendingOnClosed;

        public static LevelPlayAdsService Instance => instance;

        public bool IsPlatformSupported
        {
            get
            {
#if UNITY_EDITOR
                return useLevelPlayInEditor;
#elif UNITY_ANDROID || UNITY_IOS
                return true;
#else
                return false;
#endif
            }
        }

        public bool IsInitialized => isInitialized;
        public bool IsShowingAd => isShowingAd;
        public bool IsRewardedAdReady => IsPlatformSupported && isInitialized && rewardedAd != null && rewardedAd.IsAdReady();

        private string CurrentAppKey
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return iosAppKey;
#else
                return androidAppKey;
#endif
            }
        }

        private string CurrentRewardedAdUnitId
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return iosRewardedAdUnitId;
#else
                return androidRewardedAdUnitId;
#endif
            }
        }

        public static LevelPlayAdsService EnsureExists()
        {
            if (instance != null) return instance;

            instance = FindAnyObjectByType<LevelPlayAdsService>();
            if (instance != null) return instance;

            GameObject go = new GameObject("LevelPlayAdsService");
            instance = go.AddComponent<LevelPlayAdsService>();
            DontDestroyOnLoad(go);
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                UnsubscribeGlobalEvents();
                DisposeRewardedAd();
                instance = null;
            }
        }

        public void InitializeIfNeeded()
        {
            if (!IsPlatformSupported || isInitialized || isInitializing) return;

            string appKey = CurrentAppKey;
            string adUnitId = CurrentRewardedAdUnitId;
            if (string.IsNullOrWhiteSpace(appKey) || string.IsNullOrWhiteSpace(adUnitId))
            {
                Debug.LogWarning("[LevelPlayAdsService] Thiếu App Key hoặc Rewarded Ad Unit ID.");
                return;
            }

            isInitializing = true;

            if (enableTestSuite)
            {
                LevelPlay.SetMetaData("is_test_suite", "enable");
            }

            // Đảm bảo game tạm dừng đúng khi phát quảng cáo toàn màn hình
            LevelPlay.SetPauseGame(true);

            LevelPlay.OnInitSuccess -= HandleInitSuccess;
            LevelPlay.OnInitSuccess += HandleInitSuccess;
            LevelPlay.OnInitFailed -= HandleInitFailed;
            LevelPlay.OnInitFailed += HandleInitFailed;

            Debug.Log($"[LevelPlayAdsService] Khởi tạo LevelPlay SDK với AppKey={appKey}...");
            LevelPlay.Init(appKey);
        }

        public void LoadRewardedAd()
        {
            if (!IsPlatformSupported) return;

            if (!isInitialized)
            {
                InitializeIfNeeded();
                return;
            }

            if (rewardedAd == null)
            {
                CreateRewardedAd();
            }

            if (rewardedAd != null && !rewardedAd.IsAdReady())
            {
                rewardedAd.LoadAd();
            }
        }

        public void ShowRewardedAd(Action onRewarded, Action<string> onFailed = null, Action onClosed = null)
        {
            if (!IsPlatformSupported)
            {
                onFailed?.Invoke("Nền tảng hiện tại không hỗ trợ LevelPlay SDK.");
                return;
            }

            if (isShowingAd)
            {
                onFailed?.Invoke("Đang phát một quảng cáo khác.");
                return;
            }

            if (!IsRewardedAdReady)
            {
                LoadRewardedAd();
                onFailed?.Invoke("Quảng cáo đang tải, vui lòng thử lại sau vài giây.");
                return;
            }

            pendingOnRewarded = onRewarded;
            pendingOnFailed = onFailed;
            pendingOnClosed = onClosed;
            rewardGrantedForCurrentShow = false;
            isShowingAd = true;

            rewardedAd.ShowAd();
        }

        public void LaunchTestSuiteIfEnabled()
        {
            if (!IsPlatformSupported || !isInitialized || !enableTestSuite) return;
            LevelPlay.LaunchTestSuite();
        }

        private void HandleInitSuccess(LevelPlayConfiguration configuration)
        {
            isInitializing = false;
            isInitialized = true;
            Debug.Log("[LevelPlayAdsService] Khởi tạo LevelPlay SDK thành công.");

            CreateRewardedAd();
            LoadRewardedAd();
        }

        private void HandleInitFailed(LevelPlayInitError error)
        {
            isInitializing = false;
            isInitialized = false;
            Debug.LogWarning($"[LevelPlayAdsService] Khởi tạo LevelPlay thất bại: {error?.ErrorCode} - {error?.ErrorMessage}");
        }

        private void CreateRewardedAd()
        {
            DisposeRewardedAd();

            string adUnitId = CurrentRewardedAdUnitId;
            if (string.IsNullOrWhiteSpace(adUnitId)) return;

            rewardedAd = new LevelPlayRewardedAd(adUnitId);
            rewardedAd.OnAdLoaded += HandleAdLoaded;
            rewardedAd.OnAdLoadFailed += HandleAdLoadFailed;
            rewardedAd.OnAdDisplayed += HandleAdDisplayed;
            rewardedAd.OnAdDisplayFailed += HandleAdDisplayFailed;
            rewardedAd.OnAdRewarded += HandleAdRewarded;
            rewardedAd.OnAdClosed += HandleAdClosed;
        }

        private void DisposeRewardedAd()
        {
            if (rewardedAd == null) return;

            rewardedAd.OnAdLoaded -= HandleAdLoaded;
            rewardedAd.OnAdLoadFailed -= HandleAdLoadFailed;
            rewardedAd.OnAdDisplayed -= HandleAdDisplayed;
            rewardedAd.OnAdDisplayFailed -= HandleAdDisplayFailed;
            rewardedAd.OnAdRewarded -= HandleAdRewarded;
            rewardedAd.OnAdClosed -= HandleAdClosed;
            rewardedAd.Dispose();
            rewardedAd = null;
        }

        private void UnsubscribeGlobalEvents()
        {
            LevelPlay.OnInitSuccess -= HandleInitSuccess;
            LevelPlay.OnInitFailed -= HandleInitFailed;
        }

        private void HandleAdLoaded(LevelPlayAdInfo adInfo)
        {
            loadRetryCount = 0;
            retryScheduled = false;
            Debug.Log($"[LevelPlayAdsService] Rewarded Ad đã tải xong (AdUnit={adInfo?.AdUnitId}).");
        }

        private void HandleAdLoadFailed(LevelPlayAdError error)
        {
            Debug.LogWarning($"[LevelPlayAdsService] Tải Rewarded Ad thất bại: {error?.ErrorCode} - {error?.ErrorMessage}");
            ScheduleReloadRetry();
        }

        private void HandleAdDisplayed(LevelPlayAdInfo adInfo)
        {
            Debug.Log($"[LevelPlayAdsService] Bắt đầu hiển thị Rewarded Ad (AdUnit={adInfo?.AdUnitId}).");
        }

        private void HandleAdDisplayFailed(LevelPlayAdInfo adInfo, LevelPlayAdError error)
        {
            string message = $"Hiển thị quảng cáo thất bại ({error?.ErrorCode}: {error?.ErrorMessage})";
            Debug.LogWarning($"[LevelPlayAdsService] {message}");

            Action<string> failCb = pendingOnFailed;
            ClearPendingCallbacks();
            isShowingAd = false;

            failCb?.Invoke(message);
            ScheduleReloadRetry();
        }

        private void HandleAdRewarded(LevelPlayAdInfo adInfo, LevelPlayReward reward)
        {
            // Đảm bảo chỉ trao thưởng đúng 1 lần cho mỗi lượt xem
            if (rewardGrantedForCurrentShow) return;
            rewardGrantedForCurrentShow = true;

            Debug.Log($"[LevelPlayAdsService] Người chơi hoàn thành xem QC. Reward={reward?.Name} x{reward?.Amount}");
            Action rewardCb = pendingOnRewarded;
            pendingOnRewarded = null;
            rewardCb?.Invoke();
        }

        private void HandleAdClosed(LevelPlayAdInfo adInfo)
        {
            Debug.Log("[LevelPlayAdsService] Quảng cáo đã đóng.");
            Action closeCb = pendingOnClosed;

            // Lưu ý: Trên LevelPlay, OnAdRewarded và OnAdClosed là bất đồng bộ.
            // Nếu OnAdRewarded chưa gọi xong ngay tại thời điểm đóng, giữ lại pendingOnRewarded để không mất thưởng.
            pendingOnFailed = null;
            pendingOnClosed = null;
            if (rewardGrantedForCurrentShow)
            {
                pendingOnRewarded = null;
            }
            isShowingAd = false;

            closeCb?.Invoke();
            LoadRewardedAd();
        }

        private void ClearPendingCallbacks()
        {
            pendingOnRewarded = null;
            pendingOnFailed = null;
            pendingOnClosed = null;
            rewardGrantedForCurrentShow = false;
        }

        private void ScheduleReloadRetry()
        {
            if (retryScheduled || !IsPlatformSupported || !isInitialized) return;

            retryScheduled = true;
            loadRetryCount = Mathf.Min(loadRetryCount + 1, 5);
            float delaySeconds = Mathf.Min(30f, 3f * loadRetryCount);
            Invoke(nameof(ExecuteReloadRetry), delaySeconds);
        }

        private void ExecuteReloadRetry()
        {
            retryScheduled = false;
            if (rewardedAd != null && !rewardedAd.IsAdReady())
            {
                rewardedAd.LoadAd();
            }
        }
    }
}
