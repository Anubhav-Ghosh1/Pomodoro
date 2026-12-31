using UnityEngine;

namespace PomodoroGarden
{
    /// <summary>Small things drifting through the scene: petals, leaves, snow or fireflies, depending on the garden.</summary>
    public class SceneryGraphic : VectorGraphic
    {
        const int Count = 18;
        public string Garden = "meadow";

        void Update() => SetVerticesDirty();

        protected override void Draw(Rect r)
        {
            _scale = 1;
            _origin = new Vector2(r.xMin, r.yMin);
            _coarse = true;
            var t = Time.unscaledTime;
            for (var i = 0; i < Count; i++)
            {
                float a = Mathf.Repeat(i * .618f, 1), b = Mathf.Repeat(i * .377f + .13f, 1), size = 7 + i % 4 * 2.5f;
                var sway = Mathf.Sin(t * (.5f + b * .5f) + i * 1.9f);
                if (Garden == "moonlit")
                {
                    // Fireflies wander near the ground and pulse.
                    var pulse = .5f + .5f * Mathf.Sin(t * (1.1f + b) + i * 2.3f);
                    var at = new Vector2((a + Mathf.Sin(t * .11f + i) * .06f) * r.width, (.16f + b * .42f) * r.height + sway * 26);
                    Ellipse(at, size * 2.2f, size * 2.2f, new Color(1, .9f, .5f, .1f * pulse));
                    Ellipse(at, size * .55f, size * .55f, new Color(1, .95f, .65f, .9f * pulse));
                    continue;
                }
                var fall = Mathf.Repeat(b + t * (.012f + a * .014f), 1.1f);
                var p = new Vector2(Mathf.Repeat(a + t * .006f, 1) * r.width + sway * 46, (1.05f - fall) * r.height);
                var turn = t * 40 * (i % 2 == 0 ? 1 : -1) + i * 50;
                if (Garden == "snow") Ellipse(p, size * .6f, size * .6f, new Color(1, 1, 1, .75f));
                else if (Garden == "autumn") Leaf(p, turn, size * 2.6f, size * 1.4f, i % 3 == 0 ? Palette.PetalYellow : i % 3 == 1 ? Palette.MapleLight : Palette.MapleDark);
                else if (Garden == "dunes") Ellipse(p, size * .3f, size * .3f, new Color(1, .93f, .7f, .6f));
                else Leaf(p, turn, size * 1.8f, size * 1.1f, i % 2 == 0 ? Palette.PetalPink : Palette.PetalWhite);
            }
        }
    }
}
