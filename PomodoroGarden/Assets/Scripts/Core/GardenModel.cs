using System;
using System.Globalization;
using System.Linq;

namespace PomodoroGarden
{
    /// <summary>All app rules: timer, growth, watering, unlocks, ad cadence and history. No Unity UI or ads code.</summary>
    public class GardenModel
    {
        public const double HoursUntilDry = 48;
        public const float ThirstyBelow = 0.35f;
        public const float WaterPerSession = 0.5f;
        public const int SessionsPerInterstitial = 2;
        public const int SessionsPerLongBreak = 4;

        public readonly SaveData Data;
        readonly Func<DateTime> _utcNow;
        readonly Func<DateTime, DateTime> _toLocal;

        /// <summary>60 normally. Development builds can lower it to try whole sessions in seconds.</summary>
        public double SecondsPerMinute = 60;

        public GardenModel(SaveData data, Func<DateTime> utcNow = null, Func<DateTime, DateTime> toLocal = null)
        {
            Data = data ?? new SaveData();
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _toLocal = toLocal ?? (d => d.ToLocalTime());
            foreach (var s in Species.All)
                if (Data.plants.All(p => p.id != s.Id))
                    Data.plants.Add(new PlantState { id = s.Id, unlocked = s.AdsToUnlock == 0, waterUtcTicks = _utcNow().Ticks });
            if (!Plant(Data.currentPlant).unlocked) Data.currentPlant = Species.All[0].Id;
            // Saves from before gardens existed: give every past session its place in the meadow.
            if (Data.planted.Count == 0)
                foreach (var day in Data.days)
                    for (var i = 0; i < day.sessions; i++)
                        Data.planted.Add(new PlantedTree { garden = Garden.All[0].Id, species = Data.currentPlant, minutes = day.minutes / day.sessions, date = day.date });
            if (!GardenUnlocked(Data.currentGarden)) Data.currentGarden = Garden.All[0].Id;
        }

        // ---- Timer ----

        public int MinutesFor(Phase p) =>
            p == Phase.Focus ? Data.focusMinutes : p == Phase.ShortBreak ? Data.shortBreakMinutes : Data.longBreakMinutes;

        public bool InProgress => Data.phaseMinutes > 0;
        public double TotalSeconds => (InProgress ? Data.phaseMinutes : MinutesFor(Data.phase)) * SecondsPerMinute;

        public double RemainingSeconds
        {
            get
            {
                if (!InProgress) return TotalSeconds;
                var left = Data.running
                    ? new TimeSpan(Data.endUtcTicks - _utcNow().Ticks).TotalSeconds
                    : Data.remainingSeconds;
                // The upper clamp keeps a backwards clock change from stretching the session.
                return Math.Max(0, Math.Min(TotalSeconds, left));
            }
        }

        public float Progress => InProgress ? (float)(1 - RemainingSeconds / TotalSeconds) : 0f;

        public void Start()
        {
            if (Data.running || Data.awaitingBreakChoice) return;
            if (!InProgress)
            {
                Data.phaseMinutes = MinutesFor(Data.phase);
                Data.remainingSeconds = TotalSeconds;
            }
            Data.endUtcTicks = _utcNow().AddSeconds(Data.remainingSeconds).Ticks;
            Data.running = true;
        }

        public void Pause()
        {
            if (!Data.running) return;
            Data.remainingSeconds = RemainingSeconds;
            Data.running = false;
        }

        /// <summary>Drops the phase in progress. An abandoned focus session earns nothing.</summary>
        public void Reset()
        {
            Data.running = false;
            Data.phaseMinutes = 0;
            Data.phase = Phase.Focus;
        }

        /// <summary>Call every frame. Returns true once, when the running phase has just finished.</summary>
        public bool Tick(out Phase finished)
        {
            finished = Data.phase;
            if (!Data.running || RemainingSeconds > 0) return false;
            var endedAt = new DateTime(Data.endUtcTicks, DateTimeKind.Utc);
            var minutes = Data.phaseMinutes;
            Data.running = false;
            Data.phaseMinutes = 0;
            if (finished == Phase.Focus) CompleteFocus(minutes, endedAt);
            else Data.phase = Phase.Focus;
            return true;
        }

        void CompleteFocus(int minutes, DateTime endedAtUtc)
        {
            var plant = Plant(Data.currentPlant);
            // Judge thirst at the moment the session ended, not when the app was reopened.
            var water = WaterAt(plant, endedAtUtc);
            if (water >= ThirstyBelow)
                plant.growthMinutes = Math.Min(Species.Get(plant.id).MinutesToGrow, plant.growthMinutes + minutes);
            plant.water = Math.Min(1f, water + WaterPerSession);
            plant.waterUtcTicks = endedAtUtc.Ticks;

            var before = TotalMinutes;
            var day = Day(_toLocal(endedAtUtc), true);
            day.minutes += minutes;
            day.sessions++;
            JustUnlocked = Array.Find(Garden.All, g => g.MinutesToUnlock > before && g.MinutesToUnlock <= before + minutes);
            Data.planted.Add(new PlantedTree { garden = Garden.Get(Data.currentGarden).Id, species = plant.id, minutes = minutes, date = day.date });

            Data.sessionsInCycle++;
            Data.sessionsSinceInterstitial++;
            Data.awaitingBreakChoice = true;
        }

        public Phase NextBreak => Data.sessionsInCycle >= SessionsPerLongBreak ? Phase.LongBreak : Phase.ShortBreak;

        public void ChooseBreak(bool takeBreak)
        {
            if (!Data.awaitingBreakChoice) return;
            var next = NextBreak;
            if (next == Phase.LongBreak) Data.sessionsInCycle = 0;
            Data.awaitingBreakChoice = false;
            Data.phase = takeBreak ? next : Phase.Focus;
            if (takeBreak) Start();
        }

        // ---- Ads cadence ----

        public bool InterstitialDue => Data.sessionsSinceInterstitial >= SessionsPerInterstitial;
        public void InterstitialShown() => Data.sessionsSinceInterstitial = 0;

        // ---- Plants ----

        public PlantState Plant(string id) => Data.plants.First(p => p.id == Species.Get(id).Id);

        static float WaterAt(PlantState p, DateTime utc)
        {
            var hours = Math.Max(0, new TimeSpan(utc.Ticks - p.waterUtcTicks).TotalHours);
            return (float)Math.Max(0, p.water - hours / HoursUntilDry);
        }

        public float Water(string id) => WaterAt(Plant(id), _utcNow());
        public bool IsThirsty(string id) => Plant(id).unlocked && Water(id) < ThirstyBelow;

        /// <summary>0..1, including the live growth of a focus session in progress.</summary>
        public float Growth(string id)
        {
            var p = Plant(id);
            var minutes = (float)p.growthMinutes;
            if (p.id == Data.currentPlant && Data.phase == Phase.Focus && InProgress && !IsThirsty(id))
                minutes += Data.phaseMinutes * Progress;
            return Math.Min(1f, minutes / Species.Get(id).MinutesToGrow);
        }

        public static string StageName(float growth) =>
            growth >= 1f ? "Full bloom" : growth >= .7f ? "Budding" : growth >= .4f ? "Young plant" : growth >= .1f ? "Sprout" : "Seedling";

        /// <summary>The plant can't be swapped mid-session, so the session's growth has one clear owner.</summary>
        public bool CanSwitchPlant => !(InProgress && Data.phase == Phase.Focus);

        public bool Select(string id)
        {
            if (!CanSwitchPlant || !Plant(id).unlocked) return false;
            Data.currentPlant = id;
            return true;
        }

        /// <summary>Returns true when this ad unlocked the plant.</summary>
        public bool UnlockAdWatched(string id)
        {
            var p = Plant(id);
            if (p.unlocked) return false;
            p.adsWatched++;
            if (p.adsWatched < Species.Get(id).AdsToUnlock) return false;
            p.unlocked = true;
            p.water = 1f;
            p.waterUtcTicks = _utcNow().Ticks;
            return true;
        }

        public void ReviveAdWatched(string id) => SetWater(id, 1f);

        public void SetWater(string id, float water)
        {
            var p = Plant(id);
            p.water = water;
            p.waterUtcTicks = _utcNow().Ticks;
        }

        // ---- Gardens ----

        public const int IslandSide = 5, PlantsPerIsland = IslandSide * IslandSide;

        /// <summary>The garden opened by the most recent session, or null.</summary>
        public Garden JustUnlocked { get; private set; }

        public bool GardenUnlocked(string id) => TotalMinutes >= Garden.Get(id).MinutesToUnlock;

        public bool SelectGarden(string id)
        {
            if (!GardenUnlocked(id)) return false;
            Data.currentGarden = Garden.Get(id).Id;
            return true;
        }

        public int PlantedIn(string garden) => Data.planted.Count(p => p.garden == garden);

        /// <summary>A full island stays on show until the next session starts a new one.</summary>
        public int Islands(string garden) => Math.Max(1, (PlantedIn(garden) + PlantsPerIsland - 1) / PlantsPerIsland);

        public PlantedTree[] Island(string garden, int index) =>
            Data.planted.Where(p => p.garden == garden).Skip(index * PlantsPerIsland).Take(PlantsPerIsland).ToArray();

        /// <summary>Scatters plants over the island instead of filling it row by row. 7 and 25 share no factor, so no tile repeats.</summary>
        public static int TileOf(int plant) => (plant * 7 + 12) % PlantsPerIsland;

        // ---- History ----

        public DateTime Today => _toLocal(_utcNow()).Date;
        static string Key(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        DayRecord Day(DateTime local, bool create)
        {
            var key = Key(local);
            var day = Data.days.Find(d => d.date == key);
            if (day == null && create) Data.days.Add(day = new DayRecord { date = key });
            return day;
        }

        public int MinutesOn(DateTime localDate) => Day(localDate, false)?.minutes ?? 0;
        public int SessionsOn(DateTime localDate) => Day(localDate, false)?.sessions ?? 0;
        public int TotalMinutes => Data.days.Sum(d => d.minutes);

        /// <summary>Heat level 0..4 for a day's focus minutes.</summary>
        public static int HeatLevel(int minutes) => minutes <= 0 ? 0 : minutes < 30 ? 1 : minutes < 60 ? 2 : minutes < 120 ? 3 : 4;

        /// <summary>Consecutive days with focus time. Today not being done yet doesn't break it.</summary>
        public int Streak
        {
            get
            {
                var d = Today;
                if (MinutesOn(d) == 0) d = d.AddDays(-1);
                var n = 0;
                while (MinutesOn(d) > 0) { n++; d = d.AddDays(-1); }
                return n;
            }
        }
    }
}
