using System;
using GeometryWars.GameEngine;
using GeometryWars.GraphicsEngine;
using GeometryWars.Transformations;

namespace GeometryWars.UI
{
    /// <summary>Animated menu backdrop (rotating polygons via the matrix engine) and common headings.</summary>
    public static class MenuRenderer
    {
        static readonly int[] sides = { 3, 4, 5, 6, 8, 4, 3, 6, 5, 8 };
        static readonly uint[] cols = { Colors.Red, Colors.Orange, Colors.Purple, Colors.Green, Colors.Magenta, Colors.Cyan, Colors.Orange, Colors.Purple, Colors.Red, Colors.Green };

        public static void Background(App app, float t)
        {
            var r = app.R; var d = app.D;
            r.ResetClip(); r.Additive = false; r.Clear(Colors.Background);
            uint g = 0xFF0B0D1B;
            for (int x = 0; x < GameConfig.W; x += 40) d.Line(x, 0, x, GameConfig.H, g, LineAlgorithm.Bresenham);
            for (int y = 0; y < GameConfig.H; y += 40) d.Line(0, y, GameConfig.W, y, g, LineAlgorithm.Bresenham);
            for (int i = 0; i < sides.Length; i++)
            {
                double px = (i * 311 + 90) % 1180 + 50 + Math.Sin(t * 0.3 + i) * 40, py = (i * 197 + 60) % 620 + 50 + Math.Cos(t * 0.25 + i * 2) * 30;
                double s = 1.0 + 0.25 * Math.Sin(t + i);
                var m = Matrix3x3.Translation(px, py) * Matrix3x3.Rotation(t * (0.2 + i * 0.05) * (i % 2 == 0 ? 1 : -1)) * Matrix3x3.Scaling(s, s);
                var poly = GeometryTransformer.Transform(GeometryTransformer.RegularPolygon(sides[i], 24 + (i % 3) * 14), m);
                d.PolygonOutline(poly, Colors.WithAlpha(cols[i], 0.55), true);
            }
        }

        public static void Title(App app, string text, int y = 22)
        {
            BitmapFont.DrawGlowCentered(app.R, text, GameConfig.W / 2, y, 5, Colors.Cyan, 1);
            app.D.NeonLine(GameConfig.W / 2 - 260, y + 50, GameConfig.W / 2 + 260, y + 50, Colors.Purple);
        }
    }
}
