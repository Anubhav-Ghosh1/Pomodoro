using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PomodoroGarden
{
    /// <summary>Boots the app, owns the model and ads, and switches between the three screens.</summary>
    public partial class App : MonoBehaviour
    {
        const float NavHeight = 156;
        const float BannerDp = 50, BannerGapDp = 8; // the gap keeps thumbs on the tabs away from the ad

        /// <summary>Set before the scene loads to run on throwaway data (used by the screenshot run).</summary>
        public static SaveData OverrideData;

        public GardenModel Model { get; private set; }
        IAds _ads;
        Canvas _canvas;
        RectTransform _safe, _content, _dialogLayer;
        RectTransform[] _screens;
        Button[] _tabs;
        IconGraphic[] _tabIcons;
        Image _backdrop, _shade, _veil, _adDock;
        SceneryGraphic _scenery;
        readonly RectTransform[] _clouds = new RectTransform[3];
        string _scene;
        TextMeshProUGUI _toast;
        float _toastUntil;
        GameObject _dialog;
        bool _dialogDismissable;
        AudioSource _audio;
        AudioClip _chime;
        Vector2 _laidOutFor;
        Rect _laidOutSafe;
        float _bottomInset, _nextInsetCheck;
        /// <summary>Stands in for Android's navigation bar, in pixels, when checking on a desktop.</summary>
        public static float SimulatedBottomInset;

        void Awake()
        {
            Application.targetFrameRate = 30; // plenty for a timer, and easy on the battery
            Model = new GardenModel(OverrideData ?? SaveFile.Load());
            BuildCanvas();
            BuildFocus(_screens[0]);
            BuildGarden(_screens[1]);
            BuildHistory(_screens[2]);
            CreateAds();
            _audio = gameObject.AddComponent<AudioSource>();
            _chime = MakeChime();
            ShowScreen(0);
        }

        void Start()
        {
            Layout();
            if (!Model.Data.consentAsked) AskConsent();
            else
            {
                _ads.Init(Model.Data.consentGiven);
                if (Model.Data.awaitingBreakChoice) ShowSessionComplete();
            }
        }

        void CreateAds()
        {
            var config = Resources.Load<AdConfig>("AdConfig");
            if (config != null && config.IsComplete && OverrideData == null)
            {
                var real = gameObject.AddComponent<LevelPlayAds>();
                real.Config = config;
                _ads = real;
            }
            else if (Debug.isDebugBuild)
            {
                var sim = gameObject.AddComponent<SimulatedAds>();
                sim.Layer = Ui.Rect(_canvas.transform, "SimulatedAds").Fill();
                _ads = sim;
                _adDock.GetComponentInChildren<TextMeshProUGUI>().text = "Banner ad (simulated)";
                sim.Layer.SetAsLastSibling();
            }
            else _ads = new NoAds();
        }

        void Save()
        {
            if (OverrideData == null) SaveFile.Save(Model.Data);
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();

        void Update()
        {
            if (_laidOutFor != new Vector2(Screen.width, Screen.height) || _laidOutSafe != Screen.safeArea || InsetChanged()) Layout();

            // Until the privacy question is answered its dialog must stay on top.
            if (Model.Data.consentAsked && Model.Tick(out var finished)) OnPhaseFinished(finished);

            Screen.sleepTimeout = Model.Data.running ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            DriftClouds();
            if (_screens[0].gameObject.activeSelf) RefreshFocus();
            if (_toast.gameObject.activeSelf && Time.unscaledTime > _toastUntil) _toast.transform.parent.gameObject.SetActive(false);
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnBack(); // Android back
        }

        void OnBack()
        {
            if (_dialog != null) { if (_dialogDismissable) CloseDialog(); }
            else if (!_screens[0].gameObject.activeSelf) ShowScreen(0);
            else Application.Quit(); // the timer is saved as an end time, so it carries on
        }

        // ---- Session flow ----

        void OnPhaseFinished(Phase finished)
        {
            Save();
            _audio.PlayOneShot(_chime);
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
            RefreshAll();
            if (finished == Phase.Focus) ShowSessionComplete();
            else ShowDialog("Break's over", "Ready for the next focus session?", false,
                ("Start focus", () => { Model.Start(); Save(); }), ("Not yet", null));
        }

        void ShowSessionComplete()
        {
            var plant = Species.Get(Model.Data.currentPlant);
            var growth = Model.Growth(plant.Id);
            var brk = Model.NextBreak;
            var body = $"{plant.Name} added to {Garden.Get(Model.Data.currentGarden).Name}. " + (growth >= 1f
                ? "It's in full bloom and freshly watered."
                : $"It's watered and {Mathf.FloorToInt(growth * 100)}% grown.");
            if (Model.JustUnlocked != null) body += $"\n\nA new garden is open: {Model.JustUnlocked.Name}.";
            ShowDialog("Time well spent", body, false, plant.Id, new (string, Action)[]
            {
                ($"Start {Model.MinutesFor(brk)} min break", () => LeaveSession(true)),
                ("Skip break", () => LeaveSession(false))
            });
        }

        /// <summary>The natural pause between focus and break: the only place an interstitial can appear.</summary>
        void LeaveSession(bool takeBreak)
        {
            if (Model.InterstitialDue && _ads.InterstitialReady)
                _ads.ShowInterstitial(shown =>
                {
                    if (shown) Model.InterstitialShown();
                    Continue();
                });
            else Continue();

            void Continue()
            {
                Model.ChooseBreak(takeBreak);
                Save();
                RefreshAll();
            }
        }

        void WatchAd(Action onEarned)
        {
            if (!_ads.RewardedReady)
            {
                Toast("No ad is ready yet. Check your connection and try again soon.");
                return;
            }
            _ads.ShowRewarded(earned =>
            {
                if (earned) { onEarned(); Save(); RefreshAll(); }
                else Toast("The ad didn't finish, so there's no reward this time.");
            });
        }

        void AskConsent()
        {
            ShowDialog("Your ad choices",
                "This app is free because it shows ads. Can our ad partners use your device's advertising ID to personalise them?\n\nIf you say no, you'll still see ads, just not personalised ones. You can change this in Settings.",
                false, ("Allow", () => Answer(true)), ("Don't allow", () => Answer(false)));
            // Neither answer is highlighted, so the choice isn't nudged.
            foreach (var b in _dialog.GetComponentsInChildren<Button>()) b.SetColors(Palette.GlassStrong, Palette.Text);

            void Answer(bool yes)
            {
                Model.Data.consentAsked = true;
                Model.Data.consentGiven = yes;
                Save();
                _ads.Init(yes);
                if (Model.Data.awaitingBreakChoice) ShowSessionComplete();
            }
        }

        // ---- Shell ----

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            BuildScene(go.transform);
            _safe = Ui.Rect(go.transform, "SafeArea").Fill();
            BuildAdDock();
            _content = Ui.Rect(_safe, "Content").Fill();

            _screens = new RectTransform[3];
            _tabs = new Button[3];
            _tabIcons = new IconGraphic[3];
            var icons = new[] { Icon.Sprout, Icon.Island, Icon.Bars };
            var names = new[] { "Focus", "Garden", "History" };
            for (var i = 0; i < 3; i++) _screens[i] = Ui.Rect(_content, names[i]).Fill(0, NavHeight, 0, 0);
            var nav = Ui.Rect(_content, "Tabs");
            nav.anchorMin = Vector2.zero;
            nav.anchorMax = new Vector2(1, 0);
            nav.pivot = new Vector2(.5f, 0);
            nav.sizeDelta = new Vector2(0, NavHeight);
            var bar = Ui.Shape(nav, "Bar", null, Palette.Bar);
            bar.rectTransform.Fill(-400, 0, -400, 0);
            Ui.Shape(nav, "Hairline", null, Palette.Hairline).rectTransform.Top(0, 2, -400);
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                _tabs[i] = Ui.Button(nav, names[i] + "Tab", names[i], 30, Color.clear, Palette.Muted, () => ShowScreen(index));
                var rt = (RectTransform)_tabs[i].transform;
                rt.anchorMin = new Vector2(i / 3f, 0);
                rt.anchorMax = new Vector2((i + 1) / 3f, 1);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                ((RectTransform)_tabs[i].GetComponentInChildren<TextMeshProUGUI>().transform).At(.5f, 0, 0, 20, 300, 44);
                _tabIcons[i] = Ui.Icon(rt, icons[i], Palette.Muted);
                _tabIcons[i].rectTransform.At(.5f, 1, 0, -24, 60, 60);
            }

            _dialogLayer = Ui.Rect(_safe, "Dialogs").Fill();
            var toastBox = Ui.Box(_safe, "Toast", Palette.Text);
            toastBox.rectTransform.At(.5f, 1, 0, -30, 960, 130);
            _toast = Ui.Label(toastBox.transform, "Label", "", 38, Palette.OnAccent);
            _toast.rectTransform.Fill(30, 10, 30, 10);
            toastBox.gameObject.SetActive(false);
        }

        /// <summary>A painted garden behind everything. It has its own canvas so its drifting parts don't redraw the screens.</summary>
        void BuildScene(Transform root)
        {
            var layer = Ui.Rect(root, "Scene").Fill();
            layer.gameObject.AddComponent<Canvas>();
            _backdrop = Ui.Shape(layer, "Picture", null, Color.white);
            var fit = _backdrop.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 1080f / 2400f;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var cloud = Resources.Load<Sprite>("Backdrops/cloud");
            for (var i = 0; i < _clouds.Length; i++) _clouds[i] = Ui.Shape(layer, "Cloud" + i, cloud, Color.white).rectTransform;
            _scenery = Ui.Vector<SceneryGraphic>(layer, "Drift");
            _scenery.rectTransform.Fill();
            _shade = Ui.Shape(layer, "Shade", Ui.Fade, Color.white);
            _shade.rectTransform.anchorMin = Vector2.zero;
            _shade.rectTransform.anchorMax = new Vector2(1, .56f);
            _shade.rectTransform.offsetMin = _shade.rectTransform.offsetMax = Vector2.zero;
            _veil = Ui.Shape(layer, "Veil", null, Color.clear);
            _veil.rectTransform.Fill();
        }

        /// <summary>Browsing the islands previews each garden's scene. Pages full of cards get a calmer, dimmed one.</summary>
        void RefreshScene()
        {
            var gardenTab = _screens[1].gameObject.activeSelf;
            var browsing = gardenTab && _islandsPage.gameObject.activeSelf;
            ShowScene(browsing ? _viewed : Model.Data.currentGarden);
            var veil = GardenTheme.Get(_scene).Shade;
            veil.a = _screens[2].gameObject.activeSelf || gardenTab && !browsing ? .5f : 0;
            _veil.color = veil;
        }

        void ShowScene(string garden)
        {
            if (_scene == garden) return;
            _scene = garden;
            _backdrop.sprite = Resources.Load<Sprite>("Backdrops/" + garden);
            _scenery.Garden = garden;
            var shade = GardenTheme.Get(garden).Shade;
            shade.a = .8f;
            _shade.color = shade;
            var cloud = garden == "moonlit" ? new Color(.62f, .6f, .86f, .3f) : garden == "autumn" || garden == "dunes" ? new Color(1, .9f, .82f, .5f) : new Color(1, 1, 1, .62f);
            foreach (var c in _clouds) c.GetComponent<Image>().color = cloud;
        }

        void DriftClouds()
        {
            var size = ((RectTransform)_backdrop.transform.parent).rect.size;
            for (var i = 0; i < _clouds.Length; i++)
            {
                var w = new[] { 400f, 270f, 330f }[i];
                var span = size.x + w;
                var x = Mathf.Repeat(new[] { .12f, .62f, .93f }[i] * span + Time.unscaledTime * (7 + i * 3), span) - w;
                _clouds[i].At(0, 1, x, -size.y * new[] { .1f, .065f, .3f }[i], w, w * 240 / 560);
            }
        }

        /// <summary>
        /// The banner's home: a quiet strip in the app's own style. The ad network draws its banner on top,
        /// so when none has loaded the strip still looks finished. It isn't tappable, so no tap can land on a late ad.
        /// </summary>
        void BuildAdDock()
        {
            _adDock = Ui.Shape(_safe, "AdDock", null, Palette.Bar);
            var strip = Ui.Glass(_adDock.transform, "Strip");
            strip.pixelsPerUnitMultiplier = strip.GetComponentsInChildren<Image>()[1].pixelsPerUnitMultiplier = 1.6f;
            Ui.Label(strip.transform, "Label", "Small steps grow whole gardens", 32, Palette.Muted).rectTransform.Fill(80, 4, 80, 4);
            Ui.Icon(strip.transform, Icon.Sprout, Palette.Mint).rectTransform.At(0, .5f, 34, 0, 48, 48);
        }

        void Layout()
        {
            _laidOutFor = new Vector2(Screen.width, Screen.height);
            _laidOutSafe = Screen.safeArea;
            _bottomInset = BottomInset();
            var s = Screen.safeArea;
            // Unity's safe area can leave out the navigation bar, so take whichever reaches higher.
            s.yMin = Mathf.Max(s.yMin, _bottomInset);
            _safe.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
            _safe.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            var dp = PixelsPerDp() / _canvas.scaleFactor;
            var dock = (BannerDp + BannerGapDp) * dp;
            _content.offsetMin = new Vector2(0, dock);
            // Reaches past the safe area so the screen's bottom edge is one solid piece.
            _adDock.rectTransform.anchorMin = Vector2.zero;
            _adDock.rectTransform.anchorMax = new Vector2(1, 0);
            _adDock.rectTransform.offsetMin = new Vector2(-400, -400);
            _adDock.rectTransform.offsetMax = new Vector2(400, dock);
            ((RectTransform)_adDock.transform.GetChild(0)).At(.5f, 1, 0, -BannerGapDp * dp, 320 * dp, BannerDp * dp);
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            ((RectTransform)_adDock.transform.GetChild(0)).GetWorldCorners(corners); // pixels, as the canvas is an overlay
            _ads.PlaceBanner(new Vector2Int(Mathf.RoundToInt(corners[1].x), Mathf.RoundToInt(Screen.height - corners[1].y)));
            Canvas.ForceUpdateCanvases();
            LayoutFocus();
            LayoutGarden();
            LayoutHistory();
        }

        bool InsetChanged()
        {
            if (Time.unscaledTime < _nextInsetCheck) return false;
            _nextInsetCheck = Time.unscaledTime + .5f;
            return !Mathf.Approximately(BottomInset(), _bottomInset);
        }

        /// <summary>Height of Android's navigation bar in pixels, 0 while it is hidden.</summary>
        static float BottomInset()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var window = activity.Call<AndroidJavaObject>("getWindow"))
            using (var decor = window.Call<AndroidJavaObject>("getDecorView"))
            using (var insets = decor.Call<AndroidJavaObject>("getRootWindowInsets"))
                return insets == null ? 0 : insets.Call<int>("getSystemWindowInsetBottom");
#else
            return SimulatedBottomInset;
#endif
        }

        static float PixelsPerDp()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Screen.dpi is the physical density; banners are sized with Android's logical one.
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var res = activity.Call<AndroidJavaObject>("getResources"))
            using (var metrics = res.Call<AndroidJavaObject>("getDisplayMetrics"))
                return metrics.Get<float>("density");
#else
            return Screen.width / 411f; // a typical phone's width in dp
#endif
        }

        public void ShowScreen(int index)
        {
            for (var i = 0; i < 3; i++)
            {
                _screens[i].gameObject.SetActive(i == index);
                _tabs[i].SetColors(Color.clear, i == index ? Palette.Text : Palette.Muted);
                _tabIcons[i].color = i == index ? Palette.Mint : Palette.Muted;
            }
            RefreshAll();
        }

        void RefreshAll()
        {
            RefreshFocus();
            RefreshGarden();
            RefreshHistory();
        }

        void Toast(string text)
        {
            _toast.text = text;
            _toast.transform.parent.gameObject.SetActive(true);
            _toastUntil = Time.unscaledTime + 2.5f;
        }

        // ---- Dialogs ----

        void CloseDialog()
        {
            if (_dialog != null) Destroy(_dialog);
            _dialog = null;
        }

        RectTransform OpenPanel(float height, bool dismissable)
        {
            CloseDialog();
            var scrim = Ui.Shape(_dialogLayer, "Dialog", null, Palette.Scrim);
            scrim.raycastTarget = true;
            scrim.rectTransform.Fill(-400, -400, -400, -400);
            _dialog = scrim.gameObject;
            _dialogDismissable = dismissable;
            var panel = Ui.Box(scrim.transform, "Panel", Palette.Sheet, true);
            Ui.Edge(panel.transform, Palette.Hairline);
            panel.rectTransform.At(.5f, .5f, 0, 0, 940, height);
            return panel.rectTransform;
        }

        void ShowDialog(string title, string body, bool dismissable, params (string text, Action act)[] buttons) =>
            ShowDialog(title, body, dismissable, null, buttons);

        /// <param name="plant">Shows this plant above the title, or nothing when null.</param>
        void ShowDialog(string title, string body, bool dismissable, string plant, (string text, Action act)[] buttons)
        {
            var panel = OpenPanel(100, dismissable);
            var top = 0f;
            if (plant != null)
            {
                top = 400;
                var glow = Ui.Shape(panel, "Glow", Ui.Glow, Palette.Beam);
                glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, .3f);
                glow.rectTransform.At(.5f, 1, 0, -10, 760, 440);
                var art = Ui.Vector<PlantGraphic>(panel, "Plant");
                art.Theme = Model.Data.currentGarden;
                art.Sparkling = true;
                art.Set(plant, Model.Growth(plant), WiltOf(plant));
                art.rectTransform.At(.5f, 1, 0, -40, 500, 370);
            }
            Ui.Label(panel, "Title", title, 60, Palette.Text, TextAlignmentOptions.Center, true).rectTransform.Top(top + 50, 90, 40);
            var text = Ui.Label(panel, "Body", body, 42, Palette.Muted);
            var h = text.GetPreferredValues(body, 940 - 120, 0).y + 10;
            text.rectTransform.Top(top + 160, h, 60);
            var y = top + 160 + h + 50;
            for (var i = 0; i < buttons.Length; i++)
            {
                var act = buttons[i].act;
                var b = Ui.Button(panel, "Button" + i, buttons[i].text, 44, i == 0 ? Palette.Accent : Palette.GlassStrong, i == 0 ? Palette.OnAccent : Palette.Text,
                    () => { CloseDialog(); act?.Invoke(); });
                ((RectTransform)b.transform).Top(y, 130, 60);
                y += 150;
            }
            panel.sizeDelta = new Vector2(940, y + 30);
        }

        static AudioClip MakeChime()
        {
            const int rate = 44100;
            var data = new float[rate * 2];
            var notes = new[] { 523.25f, 659.25f, 783.99f };
            for (var n = 0; n < notes.Length; n++)
                for (int i = 0, at = n * rate / 5; at + i < data.Length; i++)
                {
                    var t = i / (float)rate;
                    data[at + i] += Mathf.Sin(2 * Mathf.PI * notes[n] * t) * Mathf.Exp(-3.2f * t) * Mathf.Min(1, t * 200) * .22f;
                }
            var clip = AudioClip.Create("Chime", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
