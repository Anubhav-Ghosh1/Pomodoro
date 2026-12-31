using System;
using NUnit.Framework;

namespace PomodoroGarden.Tests
{
    public class GardenModelTests
    {
        DateTime _now;
        GardenModel _m;

        [SetUp]
        public void SetUp()
        {
            _now = new DateTime(2026, 6, 10, 9, 0, 0, DateTimeKind.Utc);
            _m = Make(new SaveData());
        }

        GardenModel Make(SaveData d) => new GardenModel(d, () => _now, t => t);

        void Focus()
        {
            _m.Start();
            _now = _now.AddMinutes(_m.Data.focusMinutes);
            Assert.IsTrue(_m.Tick(out var p));
            Assert.AreEqual(Phase.Focus, p);
        }

        [Test] public void FinishedSessionGrowsPlantAndRecordsDayOnce()
        {
            Focus();
            Assert.IsFalse(_m.Tick(out _));
            Assert.AreEqual(.25f, _m.Growth("daisy"), 1e-4);
            Assert.AreEqual(25, _m.MinutesOn(_now));
            Assert.AreEqual(1, _m.SessionsOn(_now));
        }

        [Test] public void PauseFreezesTimeAndResumeContinues()
        {
            _m.Start(); _now = _now.AddMinutes(10); _m.Pause();
            _now = _now.AddHours(1);
            Assert.AreEqual(15 * 60, _m.RemainingSeconds, .01);
            _m.Start(); _now = _now.AddMinutes(15);
            Assert.IsTrue(_m.Tick(out _));
        }

        [Test] public void SessionFinishedWhileAppWasClosedCountsOnTheDayItEnded()
        {
            _now = new DateTime(2026, 6, 10, 23, 30, 0, DateTimeKind.Utc);
            _m.Start();
            var ended = _now.AddMinutes(25);
            _now = _now.AddDays(3);
            _m = Make(_m.Data);
            Assert.IsTrue(_m.Tick(out _));
            Assert.AreEqual(25, _m.MinutesOn(ended));
            Assert.AreEqual(0, _m.MinutesOn(_now));
            Assert.AreEqual(.25f, _m.Growth("daisy"), 1e-4, "it was watered when the session ended");
            Assert.IsTrue(_m.IsThirsty("daisy"), "and has dried out since");
        }

        [Test] public void AbandonedSessionEarnsNothing()
        {
            _m.Start(); _now = _now.AddMinutes(20); _m.Reset();
            Assert.AreEqual(0f, _m.Growth("daisy"));
            Assert.AreEqual(0, _m.TotalMinutes);
        }

        [Test] public void InterstitialIsDueAfterEverySecondSession()
        {
            Focus(); Assert.IsFalse(_m.InterstitialDue); _m.ChooseBreak(false);
            Focus(); Assert.IsTrue(_m.InterstitialDue);
            _m.InterstitialShown(); _m.ChooseBreak(false);
            Focus(); Assert.IsFalse(_m.InterstitialDue);
        }

        [Test] public void EveryFourthBreakIsLong()
        {
            for (var i = 1; i <= 5; i++)
            {
                Focus();
                Assert.AreEqual(i == 4 ? Phase.LongBreak : Phase.ShortBreak, _m.NextBreak, "session " + i);
                _m.ChooseBreak(false);
            }
        }

        [Test] public void ThirstyPlantStopsGrowingUntilWatered()
        {
            _now = _now.AddHours(40);
            Assert.IsTrue(_m.IsThirsty("daisy"));
            Focus(); _m.ChooseBreak(false);
            Assert.AreEqual(0f, _m.Growth("daisy"));
            Assert.IsFalse(_m.IsThirsty("daisy"), "the session itself waters it, so no ad is required");
            Focus();
            Assert.AreEqual(.25f, _m.Growth("daisy"), 1e-4);
        }

        [Test] public void ReviveAdRefillsWater()
        {
            _now = _now.AddDays(5);
            _m.ReviveAdWatched("daisy");
            Assert.AreEqual(1f, _m.Water("daisy"));
        }

        [Test] public void PlantUnlocksAfterItsNumberOfAds()
        {
            Assert.IsFalse(_m.Select("sunflower"));
            Assert.IsFalse(_m.UnlockAdWatched("sunflower"));
            Assert.IsTrue(_m.UnlockAdWatched("sunflower"));
            Assert.IsTrue(_m.Select("sunflower"));
        }

        [Test] public void PlantCannotBeSwappedMidSession()
        {
            _m.UnlockAdWatched("tulip"); _m.Start();
            Assert.IsFalse(_m.Select("tulip"));
        }

        [Test] public void StreakSurvivesUntilTodayIsOver()
        {
            Focus(); _m.ChooseBreak(false); _now = _now.AddDays(1);
            Focus(); _m.ChooseBreak(false);
            Assert.AreEqual(2, _m.Streak);
            _now = _now.AddDays(1); Assert.AreEqual(2, _m.Streak);
            _now = _now.AddDays(1); Assert.AreEqual(0, _m.Streak);
        }

        [Test] public void ClockMovedBackDoesNotStretchTheSession()
        {
            _m.Start(); _now = _now.AddHours(-5);
            Assert.AreEqual(25 * 60, _m.RemainingSeconds, .01);
        }

        [Test] public void FinishedSessionIsPlantedInTheCurrentGarden()
        {
            Focus();
            Assert.AreEqual(1, _m.PlantedIn("meadow"));
            Assert.AreEqual("daisy", _m.Island("meadow", 0)[0].species);
            _m.ChooseBreak(false); _m.Start(); _m.Reset();
            Assert.AreEqual(1, _m.PlantedIn("meadow"), "giving up plants nothing");
        }

        [Test] public void GardensOpenWithFocusTimeAndReceiveNewPlants()
        {
            Assert.IsFalse(_m.SelectGarden("autumn"));
            for (var i = 1; i <= 5; i++)
            {
                Focus(); _m.ChooseBreak(false);
                Assert.AreEqual(i == 5 ? "autumn" : null, _m.JustUnlocked?.Id, "session " + i);
            }
            Assert.IsTrue(_m.SelectGarden("autumn"));
            Focus();
            Assert.IsNull(_m.JustUnlocked);
            Assert.AreEqual(5, _m.PlantedIn("meadow"));
            Assert.AreEqual(1, _m.PlantedIn("autumn"));
        }

        [Test] public void FullIslandIsFollowedByANewOne()
        {
            for (var i = 0; i < 25; i++) _m.Data.planted.Add(new PlantedTree { garden = "meadow", species = "daisy", minutes = 25 });
            Assert.AreEqual(1, _m.Islands("meadow"));
            Focus();
            Assert.AreEqual(2, _m.Islands("meadow"));
            Assert.AreEqual(1, _m.Island("meadow", 1).Length);
        }

        [Test] public void EveryTileOfAnIslandIsUsedOnce()
        {
            var tiles = new System.Collections.Generic.HashSet<int>();
            for (var i = 0; i < GardenModel.PlantsPerIsland; i++) tiles.Add(GardenModel.TileOf(i));
            Assert.AreEqual(GardenModel.PlantsPerIsland, tiles.Count);
        }

        [Test] public void OlderSavesGetTheirPastSessionsPlantedOnce()
        {
            var d = new SaveData();
            d.days.Add(new DayRecord { date = "2026-06-01", minutes = 75, sessions = 3 });
            Assert.AreEqual(3, Make(d).PlantedIn("meadow"));
            Assert.AreEqual(3, Make(d).PlantedIn("meadow"));
        }

        [TestCase(0, 0)] [TestCase(1, 1)] [TestCase(30, 2)] [TestCase(60, 3)] [TestCase(120, 4)]
        public void HeatLevels(int minutes, int level) => Assert.AreEqual(level, GardenModel.HeatLevel(minutes));
    }
}
