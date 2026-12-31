using System;
using System.Collections.Generic;

namespace PomodoroGarden
{
    public enum Phase { Focus, ShortBreak, LongBreak }

    [Serializable]
    public class PlantState
    {
        public string id;
        public bool unlocked;
        public int adsWatched;
        public int growthMinutes;
        public float water = 1f;
        public long waterUtcTicks;
    }

    [Serializable]
    public class DayRecord
    {
        public string date; // yyyy-MM-dd, local time
        public int minutes;
        public int sessions;
    }

    /// <summary>One finished focus session, standing in a garden.</summary>
    [Serializable]
    public class PlantedTree
    {
        public string garden, species;
        public int minutes;
        public string date;
    }

    [Serializable]
    public class SaveData
    {
        public int focusMinutes = 25;
        public int shortBreakMinutes = 5;
        public int longBreakMinutes = 15;
        public string currentPlant = "daisy";
        public List<PlantState> plants = new List<PlantState>();
        public string currentGarden = "meadow";
        public List<PlantedTree> planted = new List<PlantedTree>();
        public List<DayRecord> days = new List<DayRecord>();
        public int sessionsSinceInterstitial;
        public int sessionsInCycle;

        public Phase phase = Phase.Focus;
        public bool running;
        public int phaseMinutes;       // length of the phase in progress, 0 when none has started
        public long endUtcTicks;       // valid while running
        public double remainingSeconds; // valid while paused

        public bool awaitingBreakChoice; // focus finished, the "session complete" dialog is still open
        public bool consentAsked;
        public bool consentGiven;
    }
}
