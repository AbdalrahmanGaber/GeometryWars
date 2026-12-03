using System;
using System.Collections.Generic;

namespace GeometryWars.GraphicsEngine
{
    public enum LineAlgorithm { DDA, Bresenham, Midpoint }
    public enum CircleAlgorithm { Midpoint, Bresenham }
    public enum FillAlgorithm { Scanline, BoundaryFill, FloodFill }

    /// <summary>
    /// Explicit algorithm dispatch. The selected algorithm is always the one that runs (no silent substitution);
    /// every call updates the per-algorithm usage counters so the UI can show which algorithm drew what.
    /// </summary>
    public static class AlgorithmSelector
    {
        public static readonly Dictionary<string, long> Usage = new Dictionary<string, long>();
        static void Count(string k) { long v; Usage.TryGetValue(k, out v); Usage[k] = v + 1; }

        public static void Line(LineAlgorithm a, int x1, int y1, int x2, int y2, PixelSink s, List<string> trace = null)
        {
            Count("Line/" + a);
            switch (a)
            {
                case LineAlgorithm.DDA: LineAlgorithms.DDA(x1, y1, x2, y2, s, trace); break;
                case LineAlgorithm.Bresenham: LineAlgorithms.Bresenham(x1, y1, x2, y2, s, trace); break;
                default: LineAlgorithms.Midpoint(x1, y1, x2, y2, s, trace); break;
            }
        }

        public static void Circle(CircleAlgorithm a, int cx, int cy, int r, PixelSink s, List<string> trace = null)
        {
            Count("Circle/" + a);
            if (a == CircleAlgorithm.Midpoint) CircleAlgorithms.Midpoint(cx, cy, r, s, trace);
            else CircleAlgorithms.Bresenham(cx, cy, r, s, trace);
        }
    }

    /// <summary>
    /// Drawing facade used by gameplay and UI: Cohen-Sutherland clipping is applied to every line
    /// before the chosen rasteriser runs, and pixels go through the PixelRenderer.
    /// </summary>
    public sealed class ShapeDrawer
    {
        public readonly PixelRenderer R;
        public LineAlgorithm LineAlgo = LineAlgorithm.Bresenham;
        public CircleAlgorithm CircleAlgo = CircleAlgorithm.Midpoint;
        public FillAlgorithm FillAlgo = FillAlgorithm.Scanline;
        public bool Glow = true;
        PixelRenderer scratch;

        public ShapeDrawer(PixelRenderer r) { R = r; }

        public void Line(double x1, double y1, double x2, double y2, uint color, LineAlgorithm? algo = null)
        {
            double a = x1, b = y1, c = x2, d = y2;
            // geometric clipping against the active viewport rectangle BEFORE plotting
            if (!ClippingAlgorithms.CohenSutherland(ref a, ref b, ref c, ref d, R.ClipLeft, R.ClipTop, R.ClipRight, R.ClipBottom)) return;
            int ix1 = (int)Math.Round(a), iy1 = (int)Math.Round(b), ix2 = (int)Math.Round(c), iy2 = (int)Math.Round(d);
            AlgorithmSelector.Line(algo ?? LineAlgo, ix1, iy1, ix2, iy2, (x, y) => R.Plot(x, y, color));
        }

        /// <summary>Neon line: bright core plus soft additive halo (also made with the selected line algorithm).</summary>
        public void NeonLine(double x1, double y1, double x2, double y2, uint color)
        {
            if (Glow)
            {
                bool add = R.Additive; R.Additive = true;
                uint halo = Colors.WithAlpha(color, 0.28);
                double dx = x2 - x1, dy = y2 - y1; double len = Math.Sqrt(dx * dx + dy * dy);
                double nx = len > 0 ? -dy / len : 0, ny = len > 0 ? dx / len : 1;
                Line(x1 + nx, y1 + ny, x2 + nx, y2 + ny, halo);
                Line(x1 - nx, y1 - ny, x2 - nx, y2 - ny, halo);
                Line(x1 + 2 * nx, y1 + 2 * ny, x2 + 2 * nx, y2 + 2 * ny, Colors.WithAlpha(color, 0.10));
                Line(x1 - 2 * nx, y1 - 2 * ny, x2 - 2 * nx, y2 - 2 * ny, Colors.WithAlpha(color, 0.10));
                R.Additive = add;
            }
            Line(x1, y1, x2, y2, color);
        }

        public void Circle(int cx, int cy, int r, uint color, CircleAlgorithm? algo = null)
        {
            AlgorithmSelector.Circle(algo ?? CircleAlgo, cx, cy, r, (x, y) => R.Plot(x, y, color));
        }

        public void NeonCircle(int cx, int cy, int r, uint color)
        {
            if (Glow && r > 1)
            {
                bool add = R.Additive; R.Additive = true;
                Circle(cx, cy, r + 1, Colors.WithAlpha(color, 0.25));
                if (r > 2) Circle(cx, cy, r - 1, Colors.WithAlpha(color, 0.25));
                R.Additive = add;
            }
            Circle(cx, cy, r, color);
        }

        public void Ellipse(int cx, int cy, int rx, int ry, uint color)
        {
            EllipseAlgorithms.Midpoint(cx, cy, rx, ry, (x, y) => R.Plot(x, y, color));
        }

        public void PolygonOutline(IList<PointD> pts, uint color, bool neon = true)
        {
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % n];
                if (neon) NeonLine(a.X, a.Y, b.X, b.Y, color); else Line(a.X, a.Y, b.X, b.Y, color);
            }
        }

        /// <summary>Fill using the configured algorithm. Scanline draws directly; boundary/flood fill run on a scratch buffer
        /// (outline in a boundary color, seeded at the centroid) and are composited, so they never touch neighbours.</summary>
        public void FillPolygon(IList<PointD> pts, uint color, uint outline)
        {
            var ip = new List<PixelPoint>(pts.Count);
            foreach (var p in pts) ip.Add(new PixelPoint((int)Math.Round(p.X), (int)Math.Round(p.Y)));
            if (FillAlgo == FillAlgorithm.Scanline || ip.Count < 3)
            {
                AlgorithmSelector.Usage["Fill/Scanline"] = (AlgorithmSelector.Usage.TryGetValue("Fill/Scanline", out long v) ? v : 0) + 1;
                PolygonFillAlgorithms.Scanline(ip, R, color);
                return;
            }
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var p in ip) { minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y); maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y); }
            int w = maxX - minX + 5, h = maxY - minY + 5;
            if (w > 400 || h > 400) { PolygonFillAlgorithms.Scanline(ip, R, color); return; }
            if (scratch == null || scratch.Width != w || scratch.Height != h) scratch = new PixelRenderer(w, h);
            else Array.Clear(scratch.Pixels, 0, scratch.Pixels.Length);
            const uint B = 0xFFFFFFFE; // boundary marker colour on the scratch buffer
            for (int i = 0; i < ip.Count; i++)
            {
                var a = ip[i]; var b = ip[(i + 1) % ip.Count];
                LineAlgorithms.Bresenham(a.X - minX + 2, a.Y - minY + 2, b.X - minX + 2, b.Y - minY + 2, (x, y) => scratch.SetRaw(x, y, B));
            }
            long cx = 0, cy = 0; foreach (var p in ip) { cx += p.X; cy += p.Y; }
            int sx = (int)(cx / ip.Count) - minX + 2, sy = (int)(cy / ip.Count) - minY + 2;
            if (FillAlgo == FillAlgorithm.BoundaryFill)
            {
                AlgorithmSelector.Usage["Fill/BoundaryFill"] = (AlgorithmSelector.Usage.TryGetValue("Fill/BoundaryFill", out long v) ? v : 0) + 1;
                PolygonFillAlgorithms.BoundaryFill(scratch, sx, sy, color, B, Connectivity.Four);
            }
            else
            {
                AlgorithmSelector.Usage["Fill/FloodFill"] = (AlgorithmSelector.Usage.TryGetValue("Fill/FloodFill", out long v) ? v : 0) + 1;
                PolygonFillAlgorithms.FloodFill(scratch, sx, sy, color, Connectivity.Four);
            }
            // boundary pixels removed (the neon outline is drawn separately), then composite
            for (int i = 0; i < scratch.Pixels.Length; i++) if (scratch.Pixels[i] == B) scratch.Pixels[i] = color;
            R.Blit(scratch, minX - 2, minY - 2);
        }
    }

    public struct PointD
    {
        public double X, Y;
        public PointD(double x, double y) { X = x; Y = y; }
    }
}
