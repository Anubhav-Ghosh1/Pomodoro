using UnityEngine;

namespace PomodoroGarden
{
    /// <summary>A floating isometric plot: one tile per finished focus session.</summary>
    public class IslandGraphic : PlantGraphic
    {
        PlantedTree[] _trees = new PlantedTree[0];
        /// <summary>Leaves room above the back row. Off for the small pictures of bare ground.</summary>
        public bool Headroom = true;

        public void Show(string garden, PlantedTree[] trees, bool locked)
        {
            Theme = garden;
            _trees = trees;
            Silhouette = locked;
            SetVerticesDirty();
        }

        protected override void Draw(Rect r)
        {
            const float slope = .56f, depth = .2f;
            const int side = GardenModel.IslandSide;
            var above = Headroom ? .3f : 0f;
            var w = Mathf.Min(r.width * .48f, r.height / (slope * 2 + depth + above));
            var h = w * slope;
            var d = w * depth;
            var theme = GardenTheme.Get(Theme);
            _scale = 1;
            _coarse = false;
            _light = 0;
            _origin = new Vector2(r.center.x, r.center.y + (d - above * w) / 2);

            Vector2 left = new Vector2(-w, 0), right = new Vector2(w, 0), front = new Vector2(0, -h), back = new Vector2(0, h);
            var down = new Vector2(0, -d);
            Poly(theme.Soil, left, front, front + down, left + down);
            Poly(theme.SoilDark, front, right, right + down, front + down);
            // Turf hangs over the soil in soft scallops.
            var lip = down * .3f;
            Poly(theme.Rim, left, front, front + lip, left + lip);
            Poly(Color.Lerp(theme.Rim, theme.SoilDark, .25f), front, right, right + lip, front + lip);
            for (var i = 0; i < 9; i++)
            {
                var t = (i + .5f) / 9;
                var size = new Vector2(w / 17, d * (i % 2 == 0 ? .24f : .16f));
                Ellipse(Vector2.Lerp(left, front, t) + lip, size.x, size.y, theme.Rim);
                Ellipse(Vector2.Lerp(front, right, t) + lip, size.x, size.y, Color.Lerp(theme.Rim, theme.SoilDark, .25f));
            }
            Poly(theme.Top, left, back, right, front);

            Vector2 At(float x, float y) => new Vector2((x - y) * w / side, (side - 1 - x - y) * h / side);
            Vector2 cx = new Vector2(w / side, 0), cy = new Vector2(0, h / side);
            for (var x = 0; x < side; x++)
                for (var y = 0; y < side; y++)
                    if ((x + y) % 2 == 1) Poly(theme.TopAlt, At(x, y) - cx, At(x, y) + cy, At(x, y) + cx, At(x, y) - cy);

            var onTile = new PlantedTree[GardenModel.PlantsPerIsland];
            for (var i = 0; i < _trees.Length; i++) onTile[GardenModel.TileOf(i)] = _trees[i];

            var origin = _origin;
            // Back to front, so nearer plants overlap farther ones.
            for (var row = 0; row <= 2 * (side - 1); row++)
                for (var x = Mathf.Max(0, row - side + 1); x <= Mathf.Min(row, side - 1); x++)
                {
                    var tile = x * side + row - x;
                    var tree = onTile[tile];
                    var at = At(x, row - x);
                    if (tree == null)
                    {
                        if (tile % 3 != 0) continue;
                        var tuft = at + new Vector2((tile * 37 % 11 - 5) * w * .008f, 0);
                        for (var b = -1; b <= 1; b++) Leaf(tuft, 90 - b * 28, w * .045f, w * .014f, theme.Rim);
                        continue;
                    }
                    Ellipse(at, w * .085f, w * .04f, Color.Lerp(theme.Top, theme.SoilDark, .32f));
                    // Longer sessions leave slightly bigger plants.
                    var size = w / 330f * Mathf.Lerp(.85f, 1.12f, tree.minutes / 60f);
                    DrawPlant(tree.species, 1, origin + at, size, true);
                    _origin = origin;
                    _scale = 1;
                    _light = 0;
                }
        }
    }
}
