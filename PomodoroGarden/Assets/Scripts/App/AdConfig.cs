using UnityEngine;

namespace PomodoroGarden
{
    /// <summary>The one place for the LevelPlay ids. Edit Assets/Resources/AdConfig.asset in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Pomodoro Garden/Ad Config")]
    public class AdConfig : ScriptableObject
    {
        [Tooltip("LevelPlay dashboard > Apps > the text under your app's name")]
        public string androidAppKey = "";
        [Tooltip("LevelPlay dashboard > Ad units")]
        public string rewardedAdUnitId = "";
        public string interstitialAdUnitId = "";
        public string bannerAdUnitId = "";

        public bool IsComplete =>
            !string.IsNullOrWhiteSpace(androidAppKey) && !string.IsNullOrWhiteSpace(rewardedAdUnitId) &&
            !string.IsNullOrWhiteSpace(interstitialAdUnitId) && !string.IsNullOrWhiteSpace(bannerAdUnitId);
    }
}
