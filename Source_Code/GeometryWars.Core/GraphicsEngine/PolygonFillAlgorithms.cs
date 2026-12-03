using System;
using System.Collections.Generic;

namespace GeometryWars.GraphicsEngine
{
    public enum Connectivity { Four, Eight }

    public static class PolygonFillAlgorithms
    {
        // ---------- Scanline fill (edge table + active edge list) ----------
        sealed class Edge { public int YMax; public double X; public double InvSlope; }

        /// <summary>
        /// Even-odd scanline fill. Horizontal edges are skipped; each edge covers [yMin, yMax) so shared
        /// vertices are counted once. Spans are filled between sorted intersection pairs.
        /// </summary>
        public static void Scanline(IList<PixelPoint> poly, Action<int, int, int> span)
        {
            int n = poly.Count;
            if (n < 3) return;
            int minY = int.MaxValue, maxY = int.MinValue;
            for (int i = 0; i < n; i++) { minY = Math.Min(minY, poly[i].Y); maxY = Math.Max(maxY, poly[i].Y); }
            // edge table, bucketed by YMin
            var table = new Dictionary<int, List<Edge>>();
            for (int i = 0; i < n; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % n];
                if (a.Y == b.Y) continue;
                if (a.Y > b.Y) { var t = a; a = b; b = t; }
                var e = new Edge { YMax = b.Y, X = a.X, InvSlope = (b.X - a.X) / (double)(b.Y - a.Y) };
                List<Edge> l; if (!table.TryGetValue(a.Y, out l)) { l = new List<Edge>(); table[a.Y] = l; }
                l.Add(e);
            }
            var active = new List<Edge>();
            var xs = new List<double>();
            for (int y = minY; y < maxY; y++)
            {
                List<Edge> add; if (table.TryGetValue(y, out add)) active.AddRange(add);
                active.RemoveAll(e => e.YMax <= y);
                xs.Clear();
                foreach (var e in active) xs.Add(e.X);
                xs.Sort();
                for (int k = 0; k + 1 < xs.Count; k += 2)
                {
                    int xa = (int)Math.Ceiling(xs[k] - 1e-9), xb = (int)Math.Floor(xs[k + 1] + 1e-9);
                    if (xb >= xa) span(y, xa, xb);
                }
                foreach (var e in active) e.X += e.InvSlope;
            }
        }

        public static void Scanline(IList<PixelPoint> poly, PixelRenderer r, uint color)
        {
            Scanline(poly, (y, xa, xb) => { for (int x = xa; x <= xb; x++) r.Plot(x, y, color); });
        }

        // ---------- Boundary fill (iterative stack) ----------
        // Fills from the seed until pixels equal to boundaryColor are met (or already fillColor).
        public static int BoundaryFill(PixelRenderer r, int sx, int sy, uint fill, uint boundary, Connectivity conn)
        {
            int count = 0;
            if (sx < 0 || sy < 0 || sx >= r.Width || sy >= r.Height) return 0;
            var stack = new Stack<int>();
            stack.Push(sy * r.Width + sx);
            while (stack.Count > 0)
            {
                int idx = stack.Pop();
                int x = idx % r.Width, y = idx / r.Width;
                uint c = r.Pixels[idx];
                if (c == boundary || c == fill) continue;
                r.Pixels[idx] = fill; count++;
                Push(stack, r, x + 1, y, boundary, fill); Push(stack, r, x - 1, y, boundary, fill);
                Push(stack, r, x, y + 1, boundary, fill); Push(stack, r, x, y - 1, boundary, fill);
                if (conn == Connectivity.Eight)
                {
                    Push(stack, r, x + 1, y + 1, boundary, fill); Push(stack, r, x - 1, y + 1, boundary, fill);
                    Push(stack, r, x + 1, y - 1, boundary, fill); Push(stack, r, x - 1, y - 1, boundary, fill);
                }
            }
            return count;
        }
        static void Push(Stack<int> s, PixelRenderer r, int x, int y, uint boundary, uint fill)
        {
            if (x < 0 || y < 0 || x >= r.Width || y >= r.Height) return;
            uint c = r.Pixels[y * r.Width + x];
            if (c != boundary && c != fill) s.Push(y * r.Width + x);
        }

        // ---------- Flood fill (iterative queue, replaces connected pixels of the target color) ----------
        public static int FloodFill(PixelRenderer r, int sx, int sy, uint fill, Connectivity conn)
        {
            if (sx < 0 || sy < 0 || sx >= r.Width || sy >= r.Height) return 0;
            uint target = r.Pixels[sy * r.Width + sx];
            if (target == fill) return 0;
            int count = 0;
            var q = new Queue<int>();
            r.Pixels[sy * r.Width + sx] = fill; count++;
            q.Enqueue(sy * r.Width + sx);
            while (q.Count > 0)
            {
                int idx = q.Dequeue();
                int x = idx % r.Width, y = idx / r.Width;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        if (conn == Connectivity.Four && dx != 0 && dy != 0) continue;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= r.Width || ny >= r.Height) continue;
                        int ni = ny * r.Width + nx;
                        if (r.Pixels[ni] == target) { r.Pixels[ni] = fill; count++; q.Enqueue(ni); }
                    }
            }
            return count;
        }
    }
}
