using UnityEngine;

namespace PomodoroGarden
{
    /// <summary>
    /// Forest floor in the morning: deep green shade, cream type, mint and gold light.
    /// Every colour in the app comes from here.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Background = Hex("0D3327");
        public static readonly Color BackdropTop = Hex("2B7257");
        public static readonly Color BackdropBottom = Hex("051A13");
        public static readonly Color Beam = Hex("C9D98F");
        // Translucent colours look stronger than their alpha suggests, because the project blends in linear space.
        public static readonly Color Glass = Hex("7FE3BD", .035f);
        public static readonly Color GlassStrong = Hex("8CE8C4", .1f);
        public static readonly Color Hairline = Hex("B5F0D6", .1f);
        public static readonly Color Track = Hex("B5F0D6", .1f);
        public static readonly Color Sheet = Hex("124233");
        public static readonly Color Bar = Hex("061F17");
        public static readonly Color Text = Hex("FCF6E4");
        public static readonly Color Muted = Hex("A9BFAE");
        public static readonly Color Accent = Hex("F2CC5A");
        public static readonly Color OnAccent = Hex("0F3933");
        public static readonly Color Mint = Hex("69DBB2");
        public static readonly Color Water = Hex("7FD3E8");
        public static readonly Color Warning = Hex("F7A27E");
        public static readonly Color Scrim = Hex("03100C", .8f);
        public static readonly Color Locked = Hex("2A5C4B");

        public static readonly Color Leaf = Hex("7ED321");
        public static readonly Color LeafDark = Hex("3FA535");
        public static readonly Color Pine = Hex("2F8F6B");
        public static readonly Color PineDark = Hex("1D6A55");
        public static readonly Color Dry = Hex("A38B5B");
        public static readonly Color Bark = Hex("8A5A3C");
        public static readonly Color PetalWhite = Hex("FFFBEF");
        public static readonly Color PetalRed = Hex("F2575B");
        public static readonly Color PetalYellow = Hex("FFC93C");
        public static readonly Color PetalPink = Hex("FFB3CC");
        public static readonly Color PetalPinkDark = Hex("EE7FA8");
        public static readonly Color PetalPurple = Hex("A98BF0");
        public static readonly Color PetalPurpleDark = Hex("7C5FCB");
        public static readonly Color MapleLight = Hex("FF8A3D");
        public static readonly Color MapleDark = Hex("D9502B");
        public static readonly Color SeedBrown = Hex("5B3A22");

        public static readonly Color[] Heat = { Hex("1C4A3B"), Hex("2A735C"), Hex("3FA481"), Hex("69DBB2"), Hex("DDF7C2") };

        public static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c.a = alpha;
            return c;
        }
    }

    /// <summary>How each garden's ground is painted, and how it tints the light behind the app.</summary>
    public class GardenTheme
    {
        public Color Top, TopAlt, Rim, Soil, SoilDark, Light;

        static GardenTheme Make(string top, string alt, string rim, string soil, string soilDark, string light) => new GardenTheme
        {
            Top = Palette.Hex(top), TopAlt = Palette.Hex(alt), Rim = Palette.Hex(rim),
            Soil = Palette.Hex(soil), SoilDark = Palette.Hex(soilDark), Light = Palette.Hex(light)
        };

        static readonly GardenTheme Meadow = Make("A4DB3A", "98D030", "6FAE1F", "9A6236", "74461F", "FFFFFF");
        static readonly GardenTheme Autumn = Make("E9B45C", "E0A84E", "C27F2E", "8A4F2D", "66361C", "FFE9C4");
        static readonly GardenTheme Dunes = Make("F7DFAE", "F0D59E", "DDB673", "C98F55", "A56F3C", "FFF0D0");
        static readonly GardenTheme Snow = Make("F4F8FA", "E6EFF4", "C4D8E3", "8C7566", "6A564A", "D2ECFF");
        static readonly GardenTheme Moonlit = Make("7C78C9", "706CBD", "534F9E", "4A3F73", "352C57", "C8CCFF");

        public static GardenTheme Get(string id) =>
            id == "autumn" ? Autumn : id == "dunes" ? Dunes : id == "snow" ? Snow : id == "moonlit" ? Moonlit : Meadow;
    }
}
