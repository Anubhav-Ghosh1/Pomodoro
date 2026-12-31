using UnityEngine;

namespace PomodoroGarden
{
    /// <summary>Draws every plant as vector shapes, so growth and wilting are continuous rather than swapped sprites.</summary>
    public class PlantGraphic : VectorGraphic
    {
        public string Species = "daisy";
        public string Theme = "meadow";
        public bool Silhouette;
        public bool Animated = true;
        /// <summary>Glints of light drifting around the plant.</summary>
        public bool Sparkling;

        float _growth, _wilt, _shownGrowth = -1, _shownWilt;
        float _sway;
        bool _living; // only the plant itself dries out, not the ground

        public void Set(string species, float growth, float wilt)
        {
            if (species != Species || _shownGrowth < 0) { _shownGrowth = growth; _shownWilt = wilt; }
            Species = species; _growth = growth; _wilt = wilt;
            SetVerticesDirty();
        }

        public void SnapToTarget()
        {
            _shownGrowth = _growth;
            _shownWilt = _wilt;
            SetVerticesDirty();
        }

        void Update()
        {
            if (!Animated) return;
            _shownGrowth = Mathf.Lerp(_shownGrowth, _growth, Time.unscaledDeltaTime * 3f);
            _shownWilt = Mathf.Lerp(_shownWilt, _wilt, Time.unscaledDeltaTime * 3f);
            _sway = Mathf.Sin(Time.unscaledTime * 1.3f) * 1.6f;
            SetVerticesDirty();
        }

        // Drawing units: the ground is y = 0, its underside reaches -28 and a full-grown plant reaches about 100.
        protected override void Draw(Rect r)
        {
            _scale = Mathf.Min(r.width / 120f, r.height / 140f);
            _origin = new Vector2(r.center.x, r.yMin + 30f * _scale);
            if (_shownGrowth < 0) { _shownGrowth = _growth; _shownWilt = _wilt; }

            var theme = GardenTheme.Get(Theme);
            _light = 0;
            const float rx = 47, ry = 12;
            Ellipse(new Vector2(0, -15), rx - 5, ry, theme.SoilDark);
            Poly(theme.SoilDark, new Vector2(-rx, -3), new Vector2(rx, -3), new Vector2(rx - 5, -15), new Vector2(-rx + 5, -15));
            Ellipse(new Vector2(-3, -11), rx - 6, ry, theme.Soil);
            Ellipse(new Vector2(0, -4), rx, ry, theme.Rim);
            Ellipse(Vector2.zero, rx, ry, theme.Top);
            Ellipse(new Vector2(-6, 1), rx * .72f, ry * .66f, theme.TopAlt);
            for (var i = 0; i < 4; i++)
            {
                var tuft = new Vector2(new[] { -31f, 29f, -17f, 18f }[i], new[] { 1f, -1f, -6f, 5f }[i]);
                for (var b = -1; b <= 1; b++) Leaf(tuft, 90 - b * 28, 6, 2, theme.Rim);
            }
            Ellipse(Vector2.zero, 10, 3, theme.Soil);

            DrawPlant(Species, Mathf.Clamp01(_shownGrowth), _origin, _scale, false);

            if (!Sparkling) return;
            _light = 0;
            for (var i = 0; i < 6; i++)
            {
                var phase = Time.unscaledTime * .22f + i * .37f;
                var glow = Mathf.Sin(Mathf.Repeat(phase, 1) * Mathf.PI);
                var c = Palette.Text;
                c.a = glow * .85f;
                var x = (i % 2 == 0 ? -1 : 1) * (22 + i * 13 % 27);
                Sparkle(new Vector2(x, 20 + i * 29 % 71 + Mathf.Repeat(phase, 1) * 7), 2.2f + i % 3 * 1.1f, c);
            }
        }

        protected void DrawPlant(string species, float g, Vector2 origin, float scale, bool coarse)
        {
            _origin = origin;
            _scale = scale;
            _coarse = coarse;
            _light = .42f;
            _living = true;
            switch (species)
            {
                case "tulip": Tulips(g); break;
                case "pine": Pine(g); break;
                case "sunflower": Sunflower(g); break;
                case "cactus": Cactus(g); break;
                case "lavender": Lavender(g); break;
                case "maple": Blossom(g, Palette.MapleLight, Palette.MapleDark, Palette.PetalYellow); break;
                case "cherry": Blossom(g, Palette.PetalPink, Palette.PetalPinkDark, Palette.PetalWhite); break;
                case "jacaranda": Blossom(g, Palette.PetalPurple, Palette.PetalPurpleDark, Palette.PetalWhite); break;
                default: Daisy(g); break;
            }
            _living = false;
            _coarse = false;
        }

        // ---- Species ----

        void Daisy(float g)
        {
            var top = Stem(new Vector2(0, -1), Mathf.Lerp(10, 66, g), 0, 3f);
            LeavesAlong(new Vector2(0, -1), top, g, 3, 20);
            var bloom = Bloom(g);
            if (bloom <= 0) { Bud(top, g, Palette.Leaf); return; }
            FlowerHead(top, 12, 17 * bloom, 5.5f * bloom, 6.5f * bloom, Palette.PetalWhite, Palette.PetalYellow);
        }

        void Sunflower(float g)
        {
            var top = Stem(new Vector2(0, -1), Mathf.Lerp(10, 78, g), 0, 4.5f);
            LeavesAlong(new Vector2(0, -1), top, g, 4, 25);
            var bloom = Bloom(g);
            if (bloom <= 0) { Bud(top, g, Palette.Leaf); return; }
            FlowerHead(top, 18, 24 * bloom, 6.5f * bloom, 11 * bloom, Palette.PetalYellow, Palette.SeedBrown);
        }

        void Tulips(float g)
        {
            for (var i = 0; i < 3; i++)
            {
                var side = i == 0 ? -1 : i == 1 ? 1 : 0;
                var own = Mathf.Clamp01(g * 1.25f - (i == 2 ? 0 : .25f));
                if (own <= 0) continue;
                var root = new Vector2(side * 6, -1);
                var top = Stem(root, Mathf.Lerp(8, side == 0 ? 72 : 54, own), side * 17, 3f);
                Leaf(root, 90 - side * 28 + (side == 0 ? 16 : 0), 34 * own, 8 * own, Palette.LeafDark);
                var size = Mathf.Lerp(3, 17, Bloom(own));
                var red = side == 0 ? Palette.PetalRed : Palette.PetalPinkDark;
                var tilt = Droop(top);
                if (Bloom(own) <= 0) { Leaf(top, tilt, 8, 5, Palette.Leaf); continue; }
                Leaf(top, tilt + 20, size * 1.15f, size * .7f, Dim(red));
                Leaf(top, tilt - 20, size * 1.15f, size * .7f, Dim(red));
                Leaf(top, tilt, size * 1.2f, size * .85f, red);
            }
        }

        void Lavender(float g)
        {
            for (var i = 0; i < 7; i++)
            {
                var own = Mathf.Clamp01(g * 1.35f - Mathf.Abs(i - 3) * .1f);
                if (own <= 0) continue;
                var side = i - 3;
                var root = new Vector2(side * 3f, -1);
                var h = Mathf.Lerp(8, 82 - Mathf.Abs(side) * 9, own);
                var top = Stem(root, h, side * 9f, 1.8f);
                Leaf(root, 90 - side * 16, 22 * own, 3.5f, Palette.LeafDark);
                var bloom = Mathf.Clamp01((own - .35f) / .65f);
                for (var k = 0; k < 7 * bloom; k++)
                {
                    var p = Vector2.Lerp(top, root, k * .055f);
                    var w = Mathf.Lerp(2.2f, 4.6f, k / 6f);
                    Ellipse(p + new Vector2(k % 2 == 0 ? -1.6f : 1.6f, 0), w, 3.2f, k % 2 == 0 ? Palette.PetalPurple : Dim(Palette.PetalPurple));
                }
            }
        }

        void Cactus(float g)
        {
            var h = Mathf.Lerp(12, 68, g);
            var w = Mathf.Lerp(7, 14, g);
            var lean = _shownWilt * 10 + _sway * .3f;
            Arm(new Vector2(-w + 2, h * .38f), -1, Mathf.Clamp01((g - .35f) / .4f));
            Arm(new Vector2(w - 2, h * .52f), 1, Mathf.Clamp01((g - .55f) / .4f));
            var top = new Vector2(lean, h);
            Capsule(new Vector2(0, 0), top, w, Palette.LeafDark);
            Capsule(new Vector2(-w * .2f, 3), top + new Vector2(-w * .2f, -2), w * .55f, Palette.Leaf);
            for (var i = 0; i < 5 * g + 1; i++)
            {
                var y = 8 + i * 11f;
                if (y > h - 2) break;
                Ellipse(new Vector2(w * .55f + lean * y / h, y), 1.1f, 1.1f, Palette.PetalWhite);
                Ellipse(new Vector2(-w * .35f + lean * y / h, y + 5), 1.1f, 1.1f, Palette.PetalWhite);
            }
            var bloom = Mathf.Clamp01((g - .8f) / .2f);
            if (bloom > 0) FlowerHead(top + new Vector2(0, w * .85f), 8, 12 * bloom, 5 * bloom, 3.5f * bloom, Palette.PetalPinkDark, Palette.PetalYellow);
        }

        void Arm(Vector2 from, int side, float g)
        {
            if (g <= 0) return;
            var elbow = from + new Vector2(side * 15 * g, 0);
            Capsule(from, elbow, 5.5f, Palette.LeafDark);
            Capsule(elbow, elbow + new Vector2(0, 20 * g), 5.5f, Palette.LeafDark);
            Capsule(elbow + new Vector2(-1, 1), elbow + new Vector2(-1, 19 * g), 2.6f, Palette.Leaf);
        }

        void Pine(float g)
        {
            var h = Mathf.Lerp(16, 92, g);
            var lean = _sway * .6f + _shownWilt * 8;
            Capsule(new Vector2(0, 0), new Vector2(0, h * .3f), Mathf.Lerp(1.5f, 4, g), Palette.Bark);
            var tiers = 2 + Mathf.FloorToInt(g * 2.99f);
            for (var i = 0; i < tiers; i++)
            {
                float t = i / (float)tiers, y = h * Mathf.Lerp(.16f, .72f, t), top = Mathf.Min(h, y + h * .42f);
                var w = Mathf.Lerp(8, 30, g) * (1 - t * .62f) * (1 - _shownWilt * .2f);
                float a = lean * y / h, b = lean * top / h, sag = 3 + _shownWilt * 5;
                Poly(Palette.PineDark, new Vector2(b, top), new Vector2(a + w, y - sag), new Vector2(a + w * .4f, y - sag - 3), new Vector2(a - w * .4f, y - sag - 3), new Vector2(a - w, y - sag));
                Poly(Palette.Pine, new Vector2(b, top), new Vector2(a + w * .25f, y - 1), new Vector2(a - w * .4f, y - 3), new Vector2(a - w, y - sag));
            }
        }

        /// <summary>A tree that leafs out green and turns its own colour as it blooms.</summary>
        void Blossom(float g, Color light, Color dark, Color dots)
        {
            var h = Mathf.Lerp(12, 52, g);
            var fork = new Vector2(_sway * .3f + 3 * g, h);
            Strip(new Vector2(0, -1), new Vector2(-6 * g, h * .5f), fork, Mathf.Lerp(3, 11, g), Mathf.Lerp(2, 6, g), Palette.Bark);
            if (g < .18f)
            {
                Leaf(fork, 50, 16, 7, Palette.Leaf); Leaf(fork, 130, 16, 7, Palette.Leaf);
                return;
            }
            var drop = _shownWilt * 9;
            var tips = new[] { new Vector2(-31, 14 - drop), new Vector2(29, 16 - drop), new Vector2(-14, 31 - drop), new Vector2(15, 33 - drop), new Vector2(0, 19) };
            foreach (var t in tips) Strip(fork, fork + t * g * .5f + new Vector2(0, 2), fork + t * g, 4 * g, 2 * g, Palette.Bark);
            var pink = Bloom(g);
            var back = Color.Lerp(Palette.LeafDark, dark, pink);
            var front = Color.Lerp(Palette.Leaf, light, pink);
            var size = g * (1 - _shownWilt * .3f);
            foreach (var t in tips) Ellipse(fork + t * g + new Vector2(_sway * .5f, -2), 20 * size, 15 * size, back);
            foreach (var t in tips) Ellipse(fork + t * g + new Vector2(_sway * .5f - 2, 3), 16 * size, 11.5f * size, front);
            if (pink <= 0) return;
            for (var i = 0; i < 12; i++)
            {
                var t = tips[i % 5] * g + new Vector2(Mathf.Sin(i * 2.4f) * 11, Mathf.Cos(i * 1.7f) * 7 + 3);
                Ellipse(fork + t, 1.9f * pink, 1.9f * pink, dots);
            }
        }

        // ---- Shared parts ----

        static float Bloom(float g) => Mathf.SmoothStep(0, 1, Mathf.Clamp01((g - .6f) / .4f));
        static Color Dim(Color c) => Color.Lerp(c, Palette.Background, .18f);
        float Droop(Vector2 top) => 90 - _shownWilt * 95 - _sway - Mathf.Clamp(top.x * .4f, -12, 12);

        Vector2 Stem(Vector2 root, float height, float lean, float width)
        {
            var bend = _shownWilt * height * .32f + _sway * height / 60f;
            var top = root + new Vector2(lean + bend, height * (1 - _shownWilt * .22f));
            Strip(root, root + new Vector2(lean * .25f, height * .55f), top, width, width * .7f, Palette.LeafDark);
            return top;
        }

        void LeavesAlong(Vector2 root, Vector2 top, float g, int pairs, float size)
        {
            for (var i = 0; i < pairs; i++)
            {
                var grown = Mathf.Clamp01((g - i * .16f) / .3f + (i == 0 ? .45f : 0));
                if (grown <= 0) continue;
                var p = Vector2.Lerp(root, top, .16f + i * .2f);
                var up = 34 - _shownWilt * 75;
                var len = size * grown * (1 - i * .12f);
                Leaf(p, up, len, len * .4f, Palette.Leaf);
                Leaf(p, 180 - up, len, len * .4f, i % 2 == 0 ? Palette.LeafDark : Palette.Leaf);
            }
        }

        void Bud(Vector2 at, float g, Color c)
        {
            var s = Mathf.Lerp(6, 13, g / .6f);
            Leaf(at, Droop(at) + 14, s, s * .55f, c);
            Leaf(at, Droop(at) - 14, s, s * .55f, Palette.LeafDark);
        }

        void FlowerHead(Vector2 at, int petals, float length, float width, float centre, Color petal, Color middle)
        {
            var squash = 1 - _shownWilt * .35f;
            for (var layer = 0; layer < 2; layer++)
                for (var i = 0; i < petals; i++)
                    Leaf(at, (i + layer * .5f) * 360f / petals + _sway, length * squash * (layer == 0 ? 1 : .86f), width, layer == 0 ? Dim(petal) : petal);
            Ellipse(at, centre, centre, middle);
            Ellipse(at + new Vector2(-centre * .15f, centre * .15f), centre * .6f, centre * .6f, Color.Lerp(middle, Palette.PetalWhite, .16f));
        }

        protected override Color Tint(Color c)
        {
            var alpha = c.a;
            if (Silhouette) c = Color.Lerp(Palette.Locked, c, .1f);
            else if (_living && _shownWilt > 0) c = Color.Lerp(c, Palette.Dry, _shownWilt * .75f);
            c.a = alpha;
            return c;
        }
    }
}
