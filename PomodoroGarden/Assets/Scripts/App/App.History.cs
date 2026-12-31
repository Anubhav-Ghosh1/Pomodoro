using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PomodoroGarden
{
    public partial class App
    {
        const int Weeks = 13;
        const float Cell = 62, CellGap = 7;

        readonly Image[] _cells = new Image[Weeks * 7];
        readonly TextMeshProUGUI[] _months = new TextMeshProUGUI[Weeks];
        TextMeshProUGUI _todayStat, _streakStat, _totalStat, _dayTitle, _dayDetail;
        Image _selection;
        DateTime? _pickedDay;

        void BuildHistory(RectTransform root)
        {
            Ui.Label(root, "Title", "Your time", 60, Palette.Text, TextAlignmentOptions.Left, true).rectTransform.At(0, 1, 60, -30, 800, 90);
            _todayStat = Stat(root, "Today", 0);
            _streakStat = Stat(root, "Streak", 1);
            _totalStat = Stat(root, "All time", 2);

            var panel = Ui.Glass(root, "Heatmap");
            panel.rectTransform.At(.5f, 1, 0, -360, 1000, 770);
            Ui.Label(panel.transform, "Caption", "Focus minutes per day, last 13 weeks", 36, Palette.Text, TextAlignmentOptions.Left).rectTransform.At(0, 1, 36, -26, 900, 50);

            const float left = 92, top = 146;
            var dayNames = new[] { "Mon", null, "Wed", null, "Fri", null, "Sun" };
            for (var d = 0; d < 7; d++)
                if (dayNames[d] != null)
                    Ui.Label(panel.transform, dayNames[d], dayNames[d], 27, Palette.Muted, TextAlignmentOptions.Left)
                        .rectTransform.At(0, 1, 28, -top - d * (Cell + CellGap), 70, Cell);
            _selection = Ui.Box(panel.transform, "Selection", Palette.Text);
            for (var w = 0; w < Weeks; w++)
            {
                var x = left + w * (Cell + CellGap);
                _months[w] = Ui.Label(panel.transform, "Month" + w, "", 27, Palette.Muted, TextAlignmentOptions.Left);
                _months[w].rectTransform.At(0, 1, x, -96, 120, 40);
                for (var d = 0; d < 7; d++)
                {
                    var index = w * 7 + d;
                    var cell = _cells[index] = Ui.Box(panel.transform, "Day" + index, Palette.Heat[0], true);
                    cell.pixelsPerUnitMultiplier = 3f;
                    cell.rectTransform.At(0, 1, x, -top - d * (Cell + CellGap), Cell, Cell);
                    var b = cell.gameObject.AddComponent<Button>();
                    b.navigation = new Navigation { mode = Navigation.Mode.None };
                    b.onClick.AddListener(() => { _pickedDay = FirstDay.AddDays(index); RefreshHistory(); });
                }
            }

            var legend = Ui.Rect(panel.transform, "Legend");
            legend.At(1, 0, -36, 38, 900, 56);
            var names = new[] { "0", "1-29", "30-59", "60-119", "120+ min" };
            var widths = new[] { 90f, 145f, 160f, 175f, 200f };
            var lx = 130f;
            for (var i = 0; i < 5; i++)
            {
                var swatch = Ui.Box(legend, "Swatch" + i, Palette.Heat[i]);
                swatch.pixelsPerUnitMultiplier = 5f;
                swatch.rectTransform.At(0, .5f, lx, 0, 34, 34);
                Ui.Label(legend, "Range" + i, names[i], 27, Palette.Muted, TextAlignmentOptions.Left).rectTransform.At(0, .5f, lx + 44, 0, widths[i] - 44, 50);
                lx += widths[i];
            }

            var detail = Ui.Glass(root, "DayDetail");
            detail.rectTransform.At(.5f, 1, 0, -1152, 1000, 180);
            _dayTitle = Ui.Label(detail.transform, "Date", "", 40, Palette.Text, TextAlignmentOptions.Left, true);
            _dayTitle.rectTransform.At(0, 1, 36, -28, 920, 56);
            _dayDetail = Ui.Label(detail.transform, "Detail", "", 38, Palette.Muted, TextAlignmentOptions.Left);
            _dayDetail.rectTransform.At(0, 1, 36, -92, 920, 56);
        }

        static TextMeshProUGUI Stat(Transform root, string name, int column)
        {
            var box = Ui.Glass(root, name);
            box.rectTransform.At(.5f, 1, (column - 1) * 340, -150, 320, 188);
            var value = Ui.Label(box.transform, "Value", "", 56, Palette.Accent, TextAlignmentOptions.Center, true);
            value.rectTransform.Top(28, 80);
            Ui.Label(box.transform, "Name", name, 34, Palette.Muted).rectTransform.Top(112, 50);
            return value;
        }

        void LayoutHistory() { }

        /// <summary>Monday of the first column. The last column is the current week.</summary>
        DateTime FirstDay
        {
            get
            {
                var today = Model.Today;
                return today.AddDays(-(((int)today.DayOfWeek + 6) % 7) - (Weeks - 1) * 7);
            }
        }

        static string Duration(int minutes) => minutes < 60 ? $"{minutes}m" : minutes % 60 == 0 || minutes >= 6000 ? $"{minutes / 60}h" : $"{minutes / 60}h {minutes % 60}m";

        void RefreshHistory()
        {
            var today = Model.Today;
            var first = FirstDay;
            var streak = Model.Streak;
            _todayStat.text = Duration(Model.MinutesOn(today));
            _streakStat.text = streak == 1 ? "1 day" : streak + " days";
            _totalStat.text = Duration(Model.TotalMinutes);

            for (var i = 0; i < _cells.Length; i++)
            {
                var date = first.AddDays(i);
                _cells[i].gameObject.SetActive(date <= today);
                _cells[i].color = Palette.Heat[GardenModel.HeatLevel(Model.MinutesOn(date))];
            }
            for (var w = 0; w < Weeks; w++)
            {
                var monday = first.AddDays(w * 7);
                // A name marks the column holding the 1st; the first column gets one only when the next label isn't close.
                var start = monday.AddDays(6).Day <= 7;
                var alone = w == 0 && monday.AddDays(20).Month == monday.Month;
                _months[w].text = start ? monday.AddDays(6).ToString("MMM", CultureInfo.InvariantCulture)
                    : alone ? monday.ToString("MMM", CultureInfo.InvariantCulture) : "";
            }

            var picked = _pickedDay ?? today;
            if (picked < first || picked > today) picked = today;
            var index = (picked - first).Days;
            var cell = _cells[index].rectTransform;
            _selection.pixelsPerUnitMultiplier = 3f;
            _selection.rectTransform.At(0, 1, cell.anchoredPosition.x - 5, cell.anchoredPosition.y + 5, Cell + 10, Cell + 10);
            var minutes = Model.MinutesOn(picked);
            var sessions = Model.SessionsOn(picked);
            _dayTitle.text = picked == today ? "Today" : picked.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);
            _dayDetail.text = minutes == 0 ? "No focus time" : $"{Duration(minutes)} of focus in {sessions} {(sessions == 1 ? "session" : "sessions")}";
        }
    }
}
