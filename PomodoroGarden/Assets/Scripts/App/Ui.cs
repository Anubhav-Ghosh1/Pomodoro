using System;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace PomodoroGarden
{
    /// <summary>Small helpers for building the palette-styled uGUI hierarchy in code.</summary>
    public static class Ui
    {
        static Sprite _round, _outline, _pill, _glow, _backdrop, _circle, _ring;
        static TMP_FontAsset _regular, _bold;
        static Sprite Round => _round ? _round : _round = MakeSprite(96, 0, 36);
        public static Sprite Circle => _circle ? _circle : _circle = MakeSprite(128, 0, 0);
        public static Sprite Ring => _ring ? _ring : _ring = MakeSprite(1024, 493, 0);
        static Sprite Outline => _outline ? _outline : _outline = MakeSprite(96, 34, 36);
        static Sprite Pill => _pill ? _pill : _pill = MakeSprite(112, 0, 48);
        public static Sprite Glow => _glow ? _glow : _glow = Paint(128, 128, (u, v) =>
        {
            var fade = Mathf.Clamp01(1 - new Vector2(u - .5f, v - .5f).magnitude * 2);
            return new Color(1, 1, 1, fade * fade * (3 - 2 * fade));
        });
        /// <summary>Morning light falling through a forest onto dark undergrowth.</summary>
        public static Sprite Backdrop => _backdrop ? _backdrop : _backdrop = Paint(216, 480, BackdropAt);

        static readonly Vector4[] Bushes = // centre x, centre y, radius x, radius y
        {
            new Vector4(.05f, .02f, .42f, .24f), new Vector4(.45f, -.04f, .4f, .2f), new Vector4(.98f, .03f, .38f, .2f)
        };

        static Color BackdropAt(float u, float v)
        {
            var c = v > .5f ? Color.Lerp(Palette.Background, Palette.BackdropTop, Mathf.SmoothStep(0, 1, (v - .5f) * 2))
                : Color.Lerp(Palette.BackdropBottom, Palette.Background, Mathf.SmoothStep(0, 1, v * 2));
            float beams = 0, across = u - (v - 1) * -.42f;
            for (var i = 0; i < 5; i++)
            {
                var off = (across - (-.12f + i * .27f)) / (i % 2 == 0 ? .05f : .085f);
                beams += Mathf.Exp(-off * off) * (i % 2 == 0 ? .2f : .3f);
            }
            c = Color.Lerp(c, Palette.Beam, beams * Mathf.SmoothStep(0, 1, (v - .22f) / .78f) * (.55f + .45f * u));
            foreach (var b in Bushes)
            {
                var d = new Vector2((u - b.x) / b.z, (v - b.y) / b.w).magnitude;
                c = Color.Lerp(c, Palette.BackdropBottom, Mathf.SmoothStep(0, 1, (1.05f - d) / .12f) * .5f);
            }
            return c;
        }

        static Sprite Paint(int w, int h, Func<float, float, Color> at)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color[w * h];
            var rng = new System.Random(1);
            for (var i = 0; i < px.Length; i++)
            {
                var c = at((i % w + .5f) / w, (i / w + .5f) / h);
                var grain = ((float)rng.NextDouble() - .5f) / 200f; // hides banding in the dark gradients
                px[i] = new Color(c.r + grain, c.g + grain, c.b + grain, c.a);
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        }

        static TMP_FontAsset FontFor(bool bold)
        {
            var cached = bold ? _bold : _regular;
            if (cached) return cached;
            var font = Resources.Load<Font>(bold ? "Fonts/Inter-SemiBold" : "Fonts/Inter-Regular");
            var made = font ? TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024) : null;
            if (!made) made = TMP_Settings.defaultFontAsset;
            return bold ? _bold = made : _regular = made;
        }

        static Sprite MakeSprite(int size, float innerRadius, int corner)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[size * size];
            var half = size / 2f;
            var r = corner > 0 ? corner : half - 1;
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(0, Mathf.Abs(x + .5f - half) - (half - 1 - r));
                    var dy = Mathf.Max(0, Mathf.Abs(y + .5f - half) - (half - 1 - r));
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    var a = Mathf.Clamp01(r - d + .5f);
                    if (innerRadius > 0) a *= Mathf.Clamp01(d - innerRadius + .5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * corner);
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(this RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Anchors to a point of the parent (pivot matches), offset by x and y.</summary>
        public static RectTransform At(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Full width strip measured from the top of the parent.</summary>
        public static RectTransform Top(this RectTransform rt, float y, float h, float margin = 0)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(.5f, 1);
            rt.anchoredPosition = new Vector2(0, -y);
            rt.sizeDelta = new Vector2(-margin * 2, h);
            return rt;
        }

        public static Image Box(Transform parent, string name, Color color, bool blocksTouch = false)
        {
            var img = Rect(parent, name).gameObject.AddComponent<Image>();
            img.sprite = Round;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = blocksTouch;
            return img;
        }

        /// <summary>Frosted card: a breath of light with a hairline edge.</summary>
        public static Image Glass(Transform parent, string name, bool blocksTouch = false)
        {
            var img = Box(parent, name, Palette.Glass, blocksTouch);
            Edge(img.transform, Palette.Hairline);
            return img;
        }

        public static Image Edge(Transform parent, Color color)
        {
            var edge = Box(parent, "Edge", color);
            edge.sprite = Outline;
            edge.rectTransform.Fill();
            return edge;
        }

        public static T Vector<T>(Transform parent, string name) where T : VectorGraphic
        {
            var g = Rect(parent, name).gameObject.AddComponent<T>();
            g.raycastTarget = false;
            return g;
        }

        public static IconGraphic Icon(Transform parent, Icon icon, Color color)
        {
            var g = Vector<IconGraphic>(parent, "Icon");
            g.Icon = icon;
            g.color = color;
            return g;
        }

        public static Image Shape(Transform parent, string name, Sprite sprite, Color color)
        {
            var img = Rect(parent, name).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false)
        {
            var t = Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.font = FontFor(bold);
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string name, string text, float size, Color back, Color front, Action onClick)
        {
            var img = Box(parent, name, back, true);
            img.sprite = Pill;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.pressedColor = new Color(.8f, .8f, .8f);
            c.disabledColor = new Color(1, 1, 1, .4f);
            c.fadeDuration = .08f;
            b.colors = c;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => onClick());
            Label(img.transform, "Label", text, size, front, TextAlignmentOptions.Center, true).rectTransform.Fill(12, 4, 12, 4);
            return b;
        }

        public static void SetText(this Button b, string text) => b.GetComponentInChildren<TextMeshProUGUI>().text = text;

        public static void SetColors(this Button b, Color back, Color front)
        {
            b.image.color = back;
            b.GetComponentInChildren<TextMeshProUGUI>().color = front;
        }
    }
}
