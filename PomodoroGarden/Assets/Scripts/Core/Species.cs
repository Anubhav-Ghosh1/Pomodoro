using System;

namespace PomodoroGarden
{
    public class Species
    {
        public readonly string Id, Name;
        public readonly int AdsToUnlock, MinutesToGrow;

        Species(string id, string name, int ads, int minutes)
        {
            Id = id; Name = name; AdsToUnlock = ads; MinutesToGrow = minutes;
        }

        public static readonly Species[] All =
        {
            new Species("daisy", "Daisy", 0, 100),
            new Species("tulip", "Tulips", 1, 150),
            new Species("pine", "Pine", 1, 150),
            new Species("sunflower", "Sunflower", 2, 200),
            new Species("cactus", "Cactus", 2, 200),
            new Species("maple", "Maple", 3, 250),
            new Species("lavender", "Lavender", 3, 250),
            new Species("cherry", "Cherry tree", 4, 300),
            new Species("jacaranda", "Jacaranda", 5, 350),
        };

        public static Species Get(string id) => Array.Find(All, s => s.Id == id) ?? All[0];
    }
}
