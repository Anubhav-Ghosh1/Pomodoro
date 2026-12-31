#if DEVELOPMENT_BUILD && UNITY_STANDALONE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PomodoroGarden
{
    /// <summary>
    /// Desktop development check: "PomodoroGarden.exe -flowcheck C:/out" presses the real buttons through the whole
    /// app on throwaway data, saves a picture of each step and exits 1 if anything is wrong.
    /// </summary>
    public class FlowCheck : MonoBehaviour
    {
        static string _dir;
        int _failures, _shot;
        App _app;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, "-flowcheck");
            if (i < 0) return;
            _dir = args[i + 1];
            Directory.CreateDirectory(_dir);
            var d = new SaveData();
            var rng = new System.Random(7);
            for (var n = 1; n < 95; n++)
                if (n < 6 || rng.NextDouble() < .68)
                {
                    var sessions = rng.Next(1, 7);
                    d.days.Add(new DayRecord { date = DateTime.Now.AddDays(-n).ToString("yyyy-MM-dd"), sessions = sessions, minutes = sessions * 25 });
                }
            App.OverrideData = d;
            DontDestroyOnLoad(new GameObject("FlowCheck", typeof(FlowCheck)));
        }

        void Check(bool ok, string what)
        {
            Debug.Log((ok ? "[FlowCheck] PASS " : "[FlowCheck] FAIL ") + what);
            if (!ok) _failures++;
        }

        static Button Find(string path) => FindObjectsByType<Button>().FirstOrDefault(b => b.isActiveAndEnabled && (b.name == path || b.transform.parent.name + "/" + b.name == path));

        void Press(string path)
        {
            var b = Find(path);
            if (b == null || !b.interactable) { Check(false, "button available: " + path); return; }
            b.onClick.Invoke();
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(.35f);
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_dir, $"{++_shot:00}-{name}.png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        IEnumerator WaitFor(Func<bool> ready, float seconds, string what)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < end) yield return null;
            Check(ready(), what);
        }

        IEnumerator WatchSimulatedAd()
        {
            yield return WaitFor(() => Find("CloseAd") != null && Find("CloseAd").interactable, 5, "ad opened and can be closed");
            Press("CloseAd");
            yield return null;
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += (m, _, t) => { if (t == LogType.Exception || t == LogType.Error) _failures++; };
            yield return null;
            _app = FindAnyObjectByType<App>();
            var model = _app.Model;
            FindAnyObjectByType<SimulatedAds>().Seconds = .6f;

            yield return Shot("consent");
            Press("Button1");
            Check(model.Data.consentAsked && !model.Data.consentGiven, "declining personalised ads is stored");
            yield return Shot("focus-start");

            foreach (var inset in new[] { 60f, 0f })
            {
                App.SimulatedBottomInset = inset;
                yield return new WaitForSecondsRealtime(.8f);
                yield return Shot("banner-inset-" + inset);
                var corners = new Vector3[4];
                ((RectTransform)Find("FocusTab").transform).GetWorldCorners(corners);
                var tabsBottom = Screen.height - corners[0].y;
                var top = FindAnyObjectByType<SimulatedAds>().BannerAt.y;
                var bottom = top + 50 * Screen.width / 411f;
                Check(top >= tabsBottom && bottom <= Screen.height - inset + 1, $"banner is between the tabs and the screen edge, inset {inset}: tabs end {tabsBottom}, banner {top} to {bottom}");
            }

            model.SecondsPerMinute = .1;
            for (var s = 1; s <= 2; s++)
            {
                Press("PrimaryButton");
                Check(model.Data.running, "timer runs");
                if (s == 1) { yield return new WaitForSecondsRealtime(1f); yield return Shot("focus-running"); }
                yield return WaitFor(() => model.Data.awaitingBreakChoice, 6, $"session {s} completes");
                yield return Shot("session-complete-" + s);
                Press(s == 1 ? "Button1" : "Button0");
                yield return null;
                if (s == 1) Check(Find("CloseAd") == null, "no interstitial after session 1");
                else
                {
                    Check(!model.Data.running, "break waits for the ad");
                    yield return Shot("interstitial");
                    yield return WatchSimulatedAd();
                    Check(model.Data.phase == Phase.ShortBreak && model.Data.running, "break starts after the ad");
                }
            }
            yield return WaitFor(() => Find("Panel/Button0") != null, 3, "break ends with a dialog");
            Press("Button1");
            Check(Mathf.Approximately(model.Growth("daisy"), .5f), "two sessions grew the daisy to 50%");

            model.SetWater("daisy", .08f);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("thirsty");
            Press("ReviveButton");
            yield return WatchSimulatedAd();
            Check(!model.IsThirsty("daisy"), "ad waters the plant");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("revived");

            _app.ShowScreen(1);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("islands-meadow");
            var before = model.PlantedIn("meadow");
            Press("autumnChip");
            Press("PlantHere");
            Check(model.Data.currentGarden == "autumn", "an open garden can be chosen");
            Check(before == model.Data.days.Sum(x => x.sessions), "every past session has a plant");
            var rng = new System.Random(3);
            foreach (var g in Garden.All.Skip(1))
                for (var n = 0; n < 21; n++)
                    model.Data.planted.Add(new PlantedTree { garden = g.Id, species = Species.All[rng.Next(Species.All.Length)].Id, minutes = rng.Next(3, 13) * 5 });
            foreach (var g in Garden.All.Skip(1))
            {
                Press(g.Id + "Chip");
                yield return Shot("islands-" + g.Id);
            }
            var days = model.Data.days;
            model.Data.days = new System.Collections.Generic.List<DayRecord>();
            yield return new WaitForSecondsRealtime(1.5f);
            Press("snowChip");
            Check(!Find("PlantHere").interactable, "a locked garden can't be planted in");
            yield return Shot("islands-locked");
            model.Data.days = days;
            Press("PlantsTab");
            _app.ShowScreen(1);
            yield return Shot("garden-locked");
            Press("Sunflower/Action");
            yield return WatchSimulatedAd();
            Check(!model.Plant("sunflower").unlocked, "one ad is not enough for the sunflower");
            Press("Sunflower/Action");
            yield return WatchSimulatedAd();
            Check(model.Plant("sunflower").unlocked, "second ad unlocks the sunflower");
            yield return Shot("garden-unlocked");
            foreach (var p in model.Data.plants) { p.unlocked = true; p.growthMinutes = Species.Get(p.id).MinutesToGrow; p.water = 1; p.waterUtcTicks = DateTime.UtcNow.Ticks; }
            _app.ShowScreen(1);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("garden-full");
            foreach (var p in model.Data.plants) p.growthMinutes = Species.Get(p.id).MinutesToGrow * 45 / 100;
            _app.ShowScreen(1);
            yield return Shot("garden-half");
            Press("Cherry tree/Action");
            Check(model.Data.currentPlant == "cherry", "another plant can be selected");

            _app.ShowScreen(2);
            yield return Shot("history");
            Press("Day40");
            yield return Shot("history-day");
            _app.ShowScreen(0);
            Press("SettingsButton");
            yield return Shot("settings");
            Press("Focus/More");
            Check(model.Data.focusMinutes == 30, "focus length can be changed");
            Press("DoneButton");

            Debug.Log($"[FlowCheck] DONE failures={_failures}");
            Application.Quit(_failures == 0 ? 0 : 1);
        }
    }
}
#endif
