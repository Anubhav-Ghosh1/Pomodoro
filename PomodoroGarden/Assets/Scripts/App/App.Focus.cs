using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PomodoroGarden
{
    public partial class App
    {
        const float ControlsHeight = 600;

        RectTransform _stage;
        PlantGraphic _plant;
        Image _ring;
        RectTransform _knob;
        TextMeshProUGUI _phaseLabel, _subtitle, _plantLabel, _time, _cycle, _waterText;
        RectTransform _waterFill;
        Button _primary, _reset, _revive;

        void BuildFocus(RectTransform root)
        {
            _phaseLabel = Ui.Label(root, "Phase", "", 60, Palette.Text, TextAlignmentOptions.Left, true);
            _phaseLabel.rectTransform.At(0, 1, 60, -30, 700, 80);
            _subtitle = Ui.Label(root, "Subtitle", "", 36, Palette.Muted, TextAlignmentOptions.Left);
            _subtitle.rectTransform.At(0, 1, 60, -106, 800, 50);
            var settings = Ui.Button(root, "SettingsButton", "", 38, Palette.GlassStrong, Palette.Text, OpenSettings);
            ((RectTransform)settings.transform).At(1, 1, -50, -36, 104, 104);
            Ui.Icon(settings.transform, Icon.Sliders, Palette.Text).rectTransform.At(.5f, .5f, 0, 0, 54, 54);

            _stage = Ui.Rect(root, "Stage");
            var glow = Ui.Shape(_stage, "Glow", Ui.Glow, Palette.Beam);
            glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, .34f);
            glow.rectTransform.Fill();
            var disc = Ui.Shape(_stage, "Disc", Ui.Circle, Palette.Glass);
            disc.color = new Color(disc.color.r, disc.color.g, disc.color.b, .42f);
            disc.rectTransform.Fill(8, 8, 8, 8);
            Ui.Shape(_stage, "Track", Ui.Ring, Palette.Track).rectTransform.Fill();
            _ring = Ui.Shape(_stage, "Progress", Ui.Ring, Palette.Accent);
            _ring.rectTransform.Fill();
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _knob = Ui.Shape(_stage, "Knob", Ui.Circle, Palette.Text).rectTransform;
            _plant = Ui.Vector<PlantGraphic>(_stage, "Plant");
            _plant.rectTransform.anchorMin = new Vector2(.15f, .17f);
            _plant.rectTransform.anchorMax = new Vector2(.85f, .9f);
            _plant.rectTransform.offsetMin = _plant.rectTransform.offsetMax = Vector2.zero;
            _plantLabel = Ui.Label(_stage, "PlantName", "", 36, Palette.Muted);
            _plantLabel.rectTransform.At(.5f, 0, 0, 84, 520, 50);

            var c = Ui.Rect(root, "Controls");
            c.anchorMin = Vector2.zero;
            c.anchorMax = new Vector2(1, 0);
            c.pivot = new Vector2(.5f, 0);
            c.sizeDelta = new Vector2(0, ControlsHeight);
            Ui.Glass(c, "TimerCard").rectTransform.Top(-6, 248, 60);
            _time = Ui.Label(c, "Time", "", 180, Palette.Text, TextAlignmentOptions.Center, true);
            _time.rectTransform.Top(-2, 180);
            _time.characterSpacing = -2;
            _cycle = Ui.Label(c, "Cycle", "", 38, Palette.Muted);
            _cycle.rectTransform.Top(170, 56);

            var card = Ui.Glass(c, "WaterCard");
            card.rectTransform.Top(262, 130, 60);
            _waterText = Ui.Label(card.transform, "Text", "", 36, Palette.Text, TextAlignmentOptions.Left);
            _waterText.rectTransform.At(0, 1, 84, -16, 800, 52);
            Ui.Icon(card.transform, Icon.Drop, Palette.Water).rectTransform.At(0, 1, 34, -22, 38, 38);
            var track = Ui.Box(card.transform, "Track", Palette.Track);
            track.pixelsPerUnitMultiplier = 4.5f;
            track.rectTransform.anchorMin = Vector2.zero;
            track.rectTransform.anchorMax = new Vector2(1, 0);
            track.rectTransform.offsetMin = new Vector2(36, 28);
            track.rectTransform.offsetMax = new Vector2(-36, 44);
            var fill = Ui.Box(track.transform, "Fill", Palette.Water);
            fill.pixelsPerUnitMultiplier = 4.5f;
            _waterFill = fill.rectTransform.Fill();
            _revive = Ui.Button(card.transform, "ReviveButton", "Watch ad to water", 34, Palette.Water, Palette.OnAccent,
                () => WatchAd(() => { Model.ReviveAdWatched(Model.Data.currentPlant); Toast("Watered! Your plant is perking up."); }));
            ((RectTransform)_revive.transform).At(1, .5f, -16, 0, 380, 98);

            _primary = Ui.Button(c, "PrimaryButton", "", 52, Palette.Accent, Palette.OnAccent, OnPrimary);
            _reset = Ui.Button(c, "ResetButton", "", 42, Palette.GlassStrong, Palette.Text, OnReset);
        }

        void LayoutFocus()
        {
            var free = _screens[0].rect.height - ControlsHeight - 170;
            var size = Mathf.Min(_screens[0].rect.width - 140, free - 20, 960);
            _stage.At(.5f, 1, 0, -170 - (free - size) / 2, size, size);
        }

        void OnPrimary()
        {
            if (Model.Data.running) Model.Pause(); else Model.Start();
            Save();
            RefreshFocus();
        }

        void OnReset()
        {
            if (Model.Data.phase != Phase.Focus) { Model.Reset(); Save(); return; }
            ShowDialog("Give up this session?", "The time so far won't count, and your plant won't grow from it.", true,
                ("Keep going", null), ("Give up", () => { Model.Reset(); Save(); RefreshAll(); }));
        }

        float WiltOf(string id) => Model.IsThirsty(id) ? Mathf.Lerp(1f, .45f, Model.Water(id) / GardenModel.ThirstyBelow) : 0f;

        void RefreshFocus()
        {
            var d = Model.Data;
            var id = d.currentPlant;
            var growth = Model.Growth(id);
            var focus = d.phase == Phase.Focus;
            _phaseLabel.text = focus ? "Focus" : d.phase == Phase.ShortBreak ? "Short break" : "Long break";
            var garden = Garden.Get(d.currentGarden).Name;
            _subtitle.text = !focus ? "Look away from the screen for a while" : d.running ? $"Planting in {garden}. Stay with it." : Model.InProgress ? "Paused. Come back when you're ready." : $"Your next plant goes in {garden}";
            _ring.fillAmount = Model.Progress;
            _ring.color = focus ? Palette.Accent : Palette.Water;
            _knob.gameObject.SetActive(Model.InProgress);
            var turn = Model.Progress * Mathf.PI * 2;
            _knob.At(.5f, .5f, 0, 0, 44, 44);
            _knob.anchoredPosition = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * _stage.sizeDelta.x * (501.5f / 1024f);
            _plant.Theme = d.currentGarden;
            _plant.Sparkling = d.running;
            _plant.Set(id, growth, WiltOf(id));
            _plantLabel.text = $"{Species.Get(id).Name}: {GardenModel.StageName(growth).ToLowerInvariant()}, {Mathf.FloorToInt(growth * 100)}%";

            var left = Mathf.CeilToInt((float)(Model.RemainingSeconds / Model.SecondsPerMinute * 60));
            // Equal digit widths keep the clock from jittering as it counts.
            _time.text = $"<mspace=.64em>{left / 60:00}</mspace>:<mspace=.64em>{left % 60:00}</mspace>";
            _cycle.text = focus ? $"Session {d.sessionsInCycle + 1} of {GardenModel.SessionsPerLongBreak}" : "Rest your eyes and stretch";

            var water = Model.Water(id);
            var thirsty = Model.IsThirsty(id);
            _waterText.text = thirsty ? "Thirsty, not growing" : $"Watered {Mathf.RoundToInt(water * 100)}%";
            _waterText.color = thirsty ? Palette.Warning : Palette.Text;
            _waterFill.anchorMax = new Vector2(Mathf.Max(.02f, water), 1);
            var track = (RectTransform)_waterFill.parent;
            track.offsetMax = new Vector2(thirsty ? -430 : -36, track.offsetMax.y);
            _revive.gameObject.SetActive(thirsty);

            _primary.SetText(d.running ? "Pause" : Model.InProgress ? "Resume" : "Start focus");
            _reset.SetText(focus ? "Give up" : "End break");
            _reset.gameObject.SetActive(Model.InProgress);
            if (Model.InProgress)
            {
                ((RectTransform)_primary.transform).At(0, 0, 60, 30, 580, 150);
                ((RectTransform)_reset.transform).At(1, 0, -60, 30, 350, 150);
            }
            else ((RectTransform)_primary.transform).At(.5f, 0, 0, 30, 960, 150);
        }
    }
}
