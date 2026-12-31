using System;
using System.Collections;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace PomodoroGarden
{
    /// <summary>Real ads through Unity LevelPlay.</summary>
    public class LevelPlayAds : MonoBehaviour, IAds
    {
        const float MaxRetryDelay = 64f;

        public AdConfig Config;
        LevelPlayRewardedAd _rewarded;
        LevelPlayInterstitialAd _interstitial;
        LevelPlayBannerAd _banner;
        Vector2Int _bannerAt;
        Action<bool> _rewardedDone, _interstitialDone;
        bool _interstitialDisplayed, _ready;
        int _initFailures, _rewardedFailures, _interstitialFailures, _bannerFailures;

        public void Init(bool personalisedAdsConsent)
        {
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;
            // Must be set before Init.
            SetConsent(personalisedAdsConsent);
            LevelPlay.Init(Config.androidAppKey.Trim());
        }

        public void SetConsent(bool personalisedAdsConsent)
        {
            LevelPlayPrivacySettings.SetGDPRConsent(personalisedAdsConsent);
            LevelPlayPrivacySettings.SetCCPA(!personalisedAdsConsent); // true means "opted out of sale"
        }

        void OnInitFailed(LevelPlayInitError e)
        {
            Debug.LogWarning("[Ads] init failed: " + e);
            Retry(ref _initFailures, () => LevelPlay.Init(Config.androidAppKey.Trim()));
        }

        void OnInitSuccess(LevelPlayConfiguration _)
        {
            if (_ready) return;
            _ready = true;
            Debug.Log("[Ads] LevelPlay ready");

            _rewarded = new LevelPlayRewardedAd(Config.rewardedAdUnitId.Trim());
            _rewarded.OnAdLoaded += OnRewardedLoaded;
            _rewarded.OnAdLoadFailed += OnRewardedLoadFailed;
            _rewarded.OnAdDisplayFailed += OnRewardedDisplayFailed;
            _rewarded.OnAdRewarded += OnRewardEarned;
            _rewarded.OnAdClosed += OnRewardedClosed;
            _rewarded.LoadAd();

            _interstitial = new LevelPlayInterstitialAd(Config.interstitialAdUnitId.Trim());
            _interstitial.OnAdLoaded += OnInterstitialLoaded;
            _interstitial.OnAdLoadFailed += OnInterstitialLoadFailed;
            _interstitial.OnAdDisplayed += OnInterstitialDisplayed;
            _interstitial.OnAdDisplayFailed += OnInterstitialDisplayFailed;
            _interstitial.OnAdClosed += OnInterstitialClosed;
            _interstitial.LoadAd();

            CreateBanner();
        }

        void Retry(ref int failures, Action load)
        {
            var delay = Mathf.Min(MaxRetryDelay, 4 * Mathf.Pow(2, failures++));
            StartCoroutine(After(delay, load));
        }

        static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }

        // ---- Rewarded ----

        public bool RewardedReady => _rewarded != null && _rewarded.IsAdReady();

        public void ShowRewarded(Action<bool> done)
        {
            if (!RewardedReady || _rewardedDone != null) { done(false); return; }
            _rewardedDone = done;
            _rewarded.ShowAd();
        }

        void FinishRewarded(bool earned)
        {
            var done = _rewardedDone;
            _rewardedDone = null;
            done?.Invoke(earned);
        }

        void OnRewardedLoaded(LevelPlayAdInfo _) => _rewardedFailures = 0;
        void OnRewardedLoadFailed(LevelPlayAdError e)
        {
            Debug.LogWarning("[Ads] rewarded load failed: " + e);
            Retry(ref _rewardedFailures, () => _rewarded?.LoadAd());
        }
        void OnRewardedDisplayFailed(LevelPlayAdInfo _, LevelPlayAdError e)
        {
            Debug.LogWarning("[Ads] rewarded display failed: " + e);
            FinishRewarded(false);
            _rewarded.LoadAd();
        }
        void OnRewardEarned(LevelPlayAdInfo _, LevelPlayReward __) => FinishRewarded(true);
        void OnRewardedClosed(LevelPlayAdInfo _)
        {
            _rewarded.LoadAd();
            // The reward event may arrive slightly after the close event, so wait before calling it unearned.
            var pending = _rewardedDone;
            if (pending != null) StartCoroutine(After(2f, () => { if (_rewardedDone == pending) FinishRewarded(false); }));
        }

        // ---- Interstitial ----

        public bool InterstitialReady => _interstitial != null && _interstitial.IsAdReady();

        public void ShowInterstitial(Action<bool> done)
        {
            if (!InterstitialReady || _interstitialDone != null) { done(false); return; }
            _interstitialDone = done;
            _interstitialDisplayed = false;
            _interstitial.ShowAd();
        }

        void FinishInterstitial(bool displayed)
        {
            var done = _interstitialDone;
            _interstitialDone = null;
            done?.Invoke(displayed);
            _interstitial.LoadAd();
        }

        void OnInterstitialLoaded(LevelPlayAdInfo _) => _interstitialFailures = 0;
        void OnInterstitialLoadFailed(LevelPlayAdError e)
        {
            Debug.LogWarning("[Ads] interstitial load failed: " + e);
            Retry(ref _interstitialFailures, () => _interstitial?.LoadAd());
        }
        void OnInterstitialDisplayed(LevelPlayAdInfo _) => _interstitialDisplayed = true;
        void OnInterstitialDisplayFailed(LevelPlayAdInfo _, LevelPlayAdError e)
        {
            Debug.LogWarning("[Ads] interstitial display failed: " + e);
            FinishInterstitial(false);
        }
        void OnInterstitialClosed(LevelPlayAdInfo _) => FinishInterstitial(_interstitialDisplayed);

        // ---- Banner ----

        /// <summary>
        /// The app decides the exact spot. The SDK's own "bottom, respecting the safe area" uses different insets
        /// from Unity's on some phones, which put the banner on top of the tabs.
        /// </summary>
        public void PlaceBanner(Vector2Int topLeft)
        {
            if (topLeft == _bannerAt) return;
            _bannerAt = topLeft;
            if (_ready) CreateBanner(); // a banner can't be moved once made
        }

        void CreateBanner()
        {
            DestroyBanner();
            var config = new LevelPlayBannerAd.Config.Builder()
                .SetSize(LevelPlayAdSize.BANNER)
                .SetPosition(new LevelPlayBannerPosition(_bannerAt))
                .SetRespectSafeArea(false)
                .Build();
            _banner = new LevelPlayBannerAd(Config.bannerAdUnitId.Trim(), config);
            _banner.OnAdLoaded += OnBannerLoaded;
            _banner.OnAdLoadFailed += OnBannerLoadFailed;
            _banner.LoadAd();
        }

        void DestroyBanner()
        {
            if (_banner == null) return;
            _banner.OnAdLoaded -= OnBannerLoaded;
            _banner.OnAdLoadFailed -= OnBannerLoadFailed;
            _banner.DestroyAd();
            _banner = null;
        }

        void OnBannerLoaded(LevelPlayAdInfo _) => _bannerFailures = 0;
        void OnBannerLoadFailed(LevelPlayAdError e)
        {
            Debug.LogWarning("[Ads] banner load failed: " + e);
            // After the first success the SDK refreshes the banner by itself.
            Retry(ref _bannerFailures, () => _banner?.LoadAd());
        }

        void OnDestroy()
        {
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;
            if (_rewarded != null)
            {
                _rewarded.OnAdLoaded -= OnRewardedLoaded;
                _rewarded.OnAdLoadFailed -= OnRewardedLoadFailed;
                _rewarded.OnAdDisplayFailed -= OnRewardedDisplayFailed;
                _rewarded.OnAdRewarded -= OnRewardEarned;
                _rewarded.OnAdClosed -= OnRewardedClosed;
                _rewarded.DestroyAd();
            }
            if (_interstitial != null)
            {
                _interstitial.OnAdLoaded -= OnInterstitialLoaded;
                _interstitial.OnAdLoadFailed -= OnInterstitialLoadFailed;
                _interstitial.OnAdDisplayed -= OnInterstitialDisplayed;
                _interstitial.OnAdDisplayFailed -= OnInterstitialDisplayFailed;
                _interstitial.OnAdClosed -= OnInterstitialClosed;
                _interstitial.DestroyAd();
            }
            DestroyBanner();
        }
    }
}
