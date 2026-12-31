using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PomodoroGarden
{
    /// <summary>Convex vector shapes with a thin transparent fringe for smooth edges and a soft top light.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public abstract class VectorGraphic : MaskableGraphic
    {
        protected float _scale;
        protected Vector2 _origin;
        /// <summary>Fewer points per shape, for pictures with many plants in one mesh.</summary>
        protected bool _coarse;
        /// <summary>How strongly shapes are lit from above, 0 for flat.</summary>
        protected float _light;
        VertexHelper _vh;
        readonly List<Vector2> _pts = new List<Vector2>();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            _vh = vh;
            Draw(GetPixelAdjustedRect());
        }

        protected abstract void Draw(Rect r);
        protected virtual Color Tint(Color c) => c;

        protected void Leaf(Vector2 from, float degrees, float length, float width, Color c)
        {
            if (length < .3f) return;
            var dir = Dir(degrees * Mathf.Deg2Rad);
            var side = new Vector2(-dir.y, dir.x);
            _pts.Clear();
            var n = _coarse ? 4 : 8;
            for (var i = 0; i <= n; i++) _pts.Add(from + dir * (length * i / n) + side * (Mathf.Sin(Mathf.PI * i / n) * width * .5f));
            for (var i = n - 1; i > 0; i--) _pts.Add(from + dir * (length * i / n) - side * (Mathf.Sin(Mathf.PI * i / n) * width * .5f));
            Fan(c);
        }

        protected void Ellipse(Vector2 centre, float rx, float ry, Color c)
        {
            _pts.Clear();
            var n = _coarse ? (rx < 6 ? 6 : 16) : rx < 3 ? 10 : 36;
            for (var i = 0; i < n; i++) _pts.Add(centre + Vector2.Scale(Dir(Mathf.PI * 2 * i / n), new Vector2(rx, ry)));
            Fan(c);
        }

        protected void Capsule(Vector2 a, Vector2 b, float radius, Color c)
        {
            var angle = Mathf.Atan2(b.y - a.y, b.x - a.x);
            var n = _coarse ? 3 : 12;
            _pts.Clear();
            for (var i = 0; i <= n; i++) _pts.Add(b + Dir(angle - Mathf.PI / 2 + Mathf.PI * i / n) * radius);
            for (var i = 0; i <= n; i++) _pts.Add(a + Dir(angle + Mathf.PI / 2 + Mathf.PI * i / n) * radius);
            Fan(c);
        }

        protected static Vector2 Dir(float rad) => new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

        protected void Poly(Color c, params Vector2[] points)
        {
            _pts.Clear();
            _pts.AddRange(points);
            Fan(c);
        }

        /// <summary>A tapering curve through three points.</summary>
        protected void Strip(Vector2 a, Vector2 mid, Vector2 b, float widthA, float widthB, Color c)
        {
            var n = _coarse ? 4 : 14;
            var light = _light;
            _light = 0; // lighting each piece separately would show the joins
            var prev = a;
            for (var i = 1; i <= n; i++)
            {
                var t = i / (float)n;
                var p = Vector2.Lerp(Vector2.Lerp(a, mid, t), Vector2.Lerp(mid, b, t), t);
                Capsule(prev, p, Mathf.Lerp(widthA, widthB, t) * .5f, c);
                prev = p;
            }
            _light = light;
        }

        /// <summary>Four-point glint, as in light catching dust.</summary>
        protected void Sparkle(Vector2 at, float size, Color c)
        {
            Poly(c, at + new Vector2(0, size), at + new Vector2(size * .16f, 0), at + new Vector2(0, -size), at + new Vector2(-size * .16f, 0));
            Poly(c, at + new Vector2(size * .7f, 0), at + new Vector2(0, -size * .16f), at + new Vector2(-size * .7f, 0), at + new Vector2(0, size * .16f));
        }

        void Fan(Color c)
        {
            c = Tint(c);
            var centre = Vector2.zero;
            float low = float.MaxValue, high = float.MinValue;
            foreach (var p in _pts)
            {
                centre += p;
                low = Mathf.Min(low, p.y);
                high = Mathf.Max(high, p.y);
            }
            centre /= _pts.Count;
            var fringe = 1.2f / _scale;
            var start = _vh.currentVertCount;
            Vert(centre, Lit(c, Mathf.InverseLerp(low, high, centre.y)));
            foreach (var p in _pts)
            {
                var lit = Lit(c, Mathf.InverseLerp(low, high, p.y));
                Vert(p, lit);
                lit.a = 0;
                Vert(p + (p - centre).normalized * fringe, lit);
            }
            var n = _pts.Count;
            for (var i = 0; i < n; i++)
            {
                int a = start + 1 + i * 2, b = start + 1 + (i + 1) % n * 2;
                _vh.AddTriangle(start, a, b);
                _vh.AddTriangle(a, a + 1, b + 1);
                _vh.AddTriangle(a, b + 1, b);
            }
        }

        Color Lit(Color c, float height)
        {
            if (_light <= 0) return c;
            var lit = height > .5f ? Color.Lerp(c, Color.white, (height - .5f) * _light) : Color.Lerp(c, Palette.Background, (.5f - height) * _light);
            lit.a = c.a;
            return lit;
        }

        void Vert(Vector2 p, Color c) => _vh.AddVert(_origin + p * _scale, c * color, Vector4.zero);
    }

    public enum Icon { Sprout, Island, Bars, Sliders, Drop, Lock, Left, Right }

    /// <summary>The app's icon set, drawn on a 24 unit grid in one colour.</summary>
    public class IconGraphic : VectorGraphic
    {
        public Icon Icon;

        static Vector2 P(float x, float y) => new Vector2(x, y);
        void Line(float x1, float y1, float x2, float y2, float width = 2.4f) => Capsule(P(x1, y1), P(x2, y2), width / 2, Color.white);

        protected override void Draw(Rect r)
        {
            _scale = Mathf.Min(r.width, r.height) / 24f;
            _origin = r.center;
            switch (Icon)
            {
                case Icon.Sprout:
                    Strip(P(0, -10), P(-1, -4), P(0, 1), 2.4f, 2.4f, Color.white);
                    Leaf(P(0, 0), 28, 13, 9.5f, Color.white);
                    Leaf(P(0, 1), 146, 12.5f, 9.5f, Color.white);
                    break;
                case Icon.Island:
                    Poly(Color.white, P(0, 9), P(11, 3), P(0, -3), P(-11, 3));
                    Line(-10, -2, 0, -7.4f); Line(0, -7.4f, 10, -2);
                    break;
                case Icon.Bars:
                    Line(-7, -8, -7, -1, 4); Line(0, -8, 0, 8, 4); Line(7, -8, 7, 3, 4);
                    break;
                case Icon.Sliders:
                    Line(-9, 6, 9, 6, 2); Line(-9, 0, 9, 0, 2); Line(-9, -6, 9, -6, 2);
                    Ellipse(P(4, 6), 3.2f, 3.2f, Color.white); Ellipse(P(-4, 0), 3.2f, 3.2f, Color.white); Ellipse(P(2, -6), 3.2f, 3.2f, Color.white);
                    break;
                case Icon.Drop:
                    Ellipse(P(0, -3), 7, 7, Color.white);
                    Poly(Color.white, P(0, 11), P(6.2f, 0), P(0, -4), P(-6.2f, 0));
                    break;
                case Icon.Lock:
                    Poly(Color.white, P(-7.5f, 1.5f), P(7.5f, 1.5f), P(7.5f, -9), P(-7.5f, -9));
                    Line(-4.6f, 1, -4.6f, 5); Line(4.6f, 1, 4.6f, 5);
                    for (var i = 0; i < 8; i++)
                    {
                        Vector2 a = Dir(Mathf.PI * i / 8) * 4.6f, b = Dir(Mathf.PI * (i + 1) / 8) * 4.6f;
                        Line(a.x, a.y + 5, b.x, b.y + 5);
                    }
                    break;
                case Icon.Left: Line(3, 7, -4, 0, 3); Line(-4, 0, 3, -7, 3); break;
                case Icon.Right: Line(-3, 7, 4, 0, 3); Line(4, 0, -3, -7, 3); break;
            }
        }
    }
}
