using System;
using UnityEngine;

namespace PomodoroGarden
{
    public interface IAds
    {
        /// <summary>Starts the SDK. Called once, after the player has answered the privacy question.</summary>
        void Init(bool personalisedAdsConsent);
        void SetConsent(bool personalisedAdsConsent);
        /// <summary>Where the banner's top left corner goes, in screen pixels from the top left.</summary>
        void PlaceBanner(Vector2Int topLeft);
        bool RewardedReady { get; }
        /// <summary>Calls back once: true only when the reward was earned.</summary>
        void ShowRewarded(Action<bool> done);
        bool InterstitialReady { get; }
        /// <summary>Calls back once, when the ad has closed or failed. The argument says whether it was displayed.</summary>
        void ShowInterstitial(Action<bool> done);
    }

    /// <summary>Used in release builds that have no ad ids yet: the app works, ad buttons say "not available".</summary>
    public class NoAds : IAds
    {
        public void Init(bool consent) { }
        public void SetConsent(bool consent) { }
        public void PlaceBanner(Vector2Int topLeft) { }
        public bool RewardedReady => false;
        public void ShowRewarded(Action<bool> done) => done(false);
        public bool InterstitialReady => false;
        public void ShowInterstitial(Action<bool> done) => done(false);
    }
}
