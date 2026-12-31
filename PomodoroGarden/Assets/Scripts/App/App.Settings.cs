using System;
using TMPro;
using UnityEngine;

namespace PomodoroGarden
{
    public partial class App
    {
        void OpenSettings()
        {
            var d = Model.Data;
            var debug = Debug.isDebugBuild;
            var panel = OpenPanel(debug ? 1330 : 830, true);
            Ui.Label(panel, "Title", "Settings", 60, Palette.Text, TextAlignmentOptions.Center, true).rectTransform.Top(40, 80, 40);

            Stepper(panel, 150, "Focus", 5, 90, 5, () => d.focusMinutes, v => d.focusMinutes = v);
            Stepper(panel, 270, "Short break", 1, 30, 1, () => d.shortBreakMinutes, v => d.shortBreakMinutes = v);
            Stepper(panel, 390, "Long break", 5, 60, 5, () => d.longBreakMinutes, v => d.longBreakMinutes = v);
            Row(panel, 510, "Personalised ads", () => d.consentGiven ? "On" : "Off", () =>
            {
                d.consentGiven = !d.consentGiven;
                _ads.SetConsent(d.consentGiven);
            });

            var y = 650f;
            if (debug)
            {
                Ui.Label(panel, "TestHeader", "Testing (development build only)", 34, Palette.Warning, TextAlignmentOptions.Left).rectTransform.Top(y, 50, 50);
                Row(panel, y + 60, "1 minute lasts", () => Model.SecondsPerMinute < 60 ? "1 second" : "1 minute", () =>
                {
                    // Changing the speed of a session in progress would jump it, so start clean.
                    Model.Reset();
                    Model.SecondsPerMinute = Model.SecondsPerMinute < 60 ? 60 : 1;
                });
                Row(panel, y + 180, "Current plant", () => Model.IsThirsty(d.currentPlant) ? "Dry" : "Dry it out", () => Model.SetWater(d.currentPlant, .1f));
                Row(panel, y + 300, "LevelPlay tools", () => _ads.CanOpenTestSuite ? "Test Suite" : "Not ready", () => { if (_ads.CanOpenTestSuite) _ads.OpenTestSuite(); });
                y += 500;
            }
            var done = Ui.Button(panel, "DoneButton", "Done", 44, Palette.Accent, Palette.OnAccent, CloseDialog);
            ((RectTransform)done.transform).Top(y, 130, 60);
        }

        static RectTransform RowBase(Transform panel, float y, string label)
        {
            var row = Ui.Rect(panel, label).Top(y, 110, 50);
            Ui.Label(row, "Label", label, 40, Palette.Text, TextAlignmentOptions.Left).rectTransform.At(0, .5f, 0, 0, 420, 80);
            return row;
        }

        void Row(Transform panel, float y, string label, Func<string> value, Action change)
        {
            var row = RowBase(panel, y, label);
            UnityEngine.UI.Button b = null;
            b = Ui.Button(row, "Value", value(), 36, Palette.GlassStrong, Palette.Text, () =>
            {
                change();
                b.SetText(value());
                Save();
                RefreshAll();
            });
            ((RectTransform)b.transform).At(1, .5f, 0, 0, 330, 96);
        }

        void Stepper(Transform panel, float y, string label, int min, int max, int step, Func<int> get, Action<int> set)
        {
            var row = RowBase(panel, y, label);
            var value = Ui.Label(row, "Value", get() + " min", 40, Palette.Text, TextAlignmentOptions.Center, true);
            value.rectTransform.At(1, .5f, -110, 0, 200, 80);
            void Change(int by)
            {
                set(Mathf.Clamp(get() + by, min, max));
                value.text = get() + " min";
                Save();
                RefreshAll();
            }
            ((RectTransform)Ui.Button(row, "Less", "-", 52, Palette.GlassStrong, Palette.Text, () => Change(-step)).transform).At(1, .5f, -310, 0, 100, 96);
            ((RectTransform)Ui.Button(row, "More", "+", 52, Palette.GlassStrong, Palette.Text, () => Change(step)).transform).At(1, .5f, 0, 0, 100, 96);
        }
    }
}
