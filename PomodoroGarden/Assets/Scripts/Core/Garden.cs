using System;

namespace PomodoroGarden
{
    /// <summary>A place to plant in. Gardens open with total focus time, never with ads.</summary>
    public class Garden
    {
        public readonly string Id, Name, Blurb;
        public readonly int MinutesToUnlock;

        Garden(string id, string name, string blurb, int minutes)
        {
            Id = id; Name = name; Blurb = blurb; MinutesToUnlock = minutes;
        }

        public static readonly Garden[] All =
        {
            new Garden("meadow", "Meadow", "Soft grass and morning light", 0),
            new Garden("autumn", "Autumn", "Copper leaves on warm ground", 120),
            new Garden("dunes", "Dunes", "Quiet sand at golden hour", 360),
            new Garden("snow", "Snowfield", "Fresh snow, nothing to rush for", 720),
            new Garden("moonlit", "Moonlit", "Violet moss under a full moon", 1500),
        };

        public static Garden Get(string id) => Array.Find(All, g => g.Id == id) ?? All[0];
    }
}
