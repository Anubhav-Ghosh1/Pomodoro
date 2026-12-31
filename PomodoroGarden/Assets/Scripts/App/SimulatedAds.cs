using System;
using TMPro;
using UnityEngine;

namespace PomodoroGarden
{
    /// <summary>Labelled stand-ins for development builds without ad ids, so the whole flow can be tried first.</summary>
    public class SimulatedAds : MonoBehaviour, IAds
    {
        public Transform Layer;
        public float Seconds = 3f;
        GameObject _open;

        public void Init(bool consent) { }
        public void SetConsent(bool consent) { }
        public Vector2Int BannerAt { get; private set; }
        public void PlaceBanner(Vector2Int topLeft) => BannerAt = topLeft;
        public bool RewardedReady => _open == null;
        public bool InterstitialReady => _open == null;
        public void ShowRewarded(Action<bool> done) => Open("Rewarded ad", "The reward is given when the countdown ends.", done);
        public void ShowInterstitial(Action<bool> done) => Open("Interstitial ad", "Shown after every 2 focus sessions.", done);

        void Open(string title, string note, Action<bool> done)
        {
            if (_open != null) { done(false); return; }
            var box = Ui.Box(Layer, "SimulatedAd", Palette.Background, true);
            box.sprite = null;
            box.rectTransform.Fill();
            _open = box.gameObject;
            Ui.Label(box.transform, "Tag", "SIMULATED - NOT A REAL AD", 34, Palette.Warning, TextAlignmentOptions.Center, true).rectTransform.At(.5f, .5f, 0, 260, 960, 60);
            Ui.Label(box.transform, "Title", title, 84, Palette.Text, TextAlignmentOptions.Center, true).rectTransform.At(.5f, .5f, 0, 130, 960, 120);
            Ui.Label(box.transform, "Note", note, 38, Palette.Muted).rectTransform.At(.5f, .5f, 0, 20, 900, 110);
            var close = Ui.Button(box.transform, "CloseAd", "", 44, Palette.GlassStrong, Palette.Text, () =>
            {
                Destroy(_open);
                _open = null;
                done(true);
            });
            ((RectTransform)close.transform).At(.5f, .5f, 0, -150, 520, 130);
            StartCoroutine(Countdown(close));
        }

        System.Collections.IEnumerator Countdown(UnityEngine.UI.Button close)
        {
            close.interactable = false;
            for (var left = Seconds; left > 0; left -= Time.unscaledDeltaTime)
            {
                close.SetText("Close in " + Mathf.CeilToInt(left));
                yield return null;
            }
            close.SetText("Close");
            close.interactable = true;
        }
    }
}
