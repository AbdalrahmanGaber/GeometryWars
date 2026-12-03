using System;
using System.Collections.Generic;
using System.Linq;
using GeometryWars.GraphicsEngine;
using Xunit;

namespace GeometryWars.Tests
{
    public class AlgorithmTests
    {
        delegate void LineFn(int a, int b, int c, int d, PixelSink s, List<string> t);
        static readonly Dictionary<string, LineFn> Lines = new Dictionary<string, LineFn>
        {
            { "DDA", LineAlgorithms.DDA }, { "Bresenham", LineAlgorithms.Bresenham }, { "Midpoint", LineAlgorithms.Midpoint }
        };
        static List<PixelPoint> Run(LineFn f, int x1, int y1, int x2, int y2)
        { var l = new List<PixelPoint>(); f(x1, y1, x2, y2, (x, y) => l.Add(new PixelPoint(x, y)), null); return l; }
        static double Dev(PixelPoint p, int x1, int y1, int x2, int y2)
        {
            double dx = x2 - x1, dy = y2 - y1, len = Math.Sqrt(dx * dx + dy * dy);
            return len == 0 ? 0 : Math.Abs(dy * (p.X - x1) - dx * (p.Y - y1)) / len;
        }

        public static IEnumerable<object[]> Cases()
        {
            var cs = new (int, int, int, int)[] { (0, 0, 10, 0), (3, 3, 3, 12), (0, 0, 10, 4), (0, 10, 10, 0), (2, 2, 5, 20), (20, 2, 4, 3), (10, 10, 0, 0), (7, 7, 7, 7), (-5, -3, 6, 8), (0, 0, 1, 1), (0, 5, 17, -9) };
            foreach (var n in Lines.Keys) foreach (var c in cs) yield return new object[] { n, c.Item1, c.Item2, c.Item3, c.Item4 };
        }

        [Theory, MemberData(nameof(Cases))]
        public void Line_IsCorrect(string name, int x1, int y1, int x2, int y2)
        {
            var px = Run(Lines[name], x1, y1, x2, y2);
            int expected = Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1)) + 1;
            Assert.Equal(expected, px.Count);                               // one pixel per major-axis step
            Assert.Contains(new PixelPoint(x1, y1), px); Assert.Contains(new PixelPoint(x2, y2), px); // endpoints present (any direction)
            foreach (var p in px) Assert.True(Dev(p, x1, y1, x2, y2) <= 0.5 + 1e-9 + 0.0 || name == "DDA" && Dev(p, x1, y1, x2, y2) <= 0.71, name + " pixel " + p + " too far from ideal line");
            for (int i = 1; i < px.Count; i++) Assert.True(Math.Abs(px[i].X - px[i - 1].X) <= 1 && Math.Abs(px[i].Y - px[i - 1].Y) <= 1, "gap in line");
        }

        [Fact]
        public void Lines_RandomProperty_ReversedEndpointsSameCountAndEndpoints()
        {
            var rng = new Random(3);
            foreach (var kv in Lines)
                for (int i = 0; i < 400; i++)
                {
                    int x1 = rng.Next(-50, 100), y1 = rng.Next(-50, 100), x2 = rng.Next(-50, 100), y2 = rng.Next(-50, 100);
                    var a = Run(kv.Value, x1, y1, x2, y2); var b = Run(kv.Value, x2, y2, x1, y1);
                    Assert.Equal(a.Count, b.Count);
                    Assert.Contains(new PixelPoint(x2, y2), a); Assert.Contains(new PixelPoint(x1, y1), b);
                    foreach (var p in a) Assert.True(Dev(p, x1, y1, x2, y2) <= 0.71, kv.Key + " deviation");
                    foreach (var p in b) Assert.True(Dev(p, x1, y1, x2, y2) <= 0.71, kv.Key + " reversed deviation");
                }
        }

        [Fact]
        public void Bresenham_And_Midpoint_Agree_Except_OnTies()
        {
            int total = 0, differ = 0; var rng = new Random(9);
            for (int i = 0; i < 300; i++)
            {
                int x1 = rng.Next(0, 60), y1 = rng.Next(0, 60), x2 = rng.Next(0, 60), y2 = rng.Next(0, 60);
                var a = Run(LineAlgorithms.Bresenham, x1, y1, x2, y2); var b = Run(LineAlgorithms.Midpoint, x1, y1, x2, y2);
                total++; if (!a.OrderBy(p => p.X).ThenBy(p => p.Y).SequenceEqual(b.OrderBy(p => p.X).ThenBy(p => p.Y))) differ++;
            }
            Assert.True(differ < total / 2, "Bresenham and Midpoint should agree on most lines (differ on exact ties only): " + differ + "/" + total);
        }

        [Fact]
        public void Line_Horizontal_And_Vertical_AreExact()
        {
            foreach (var f in Lines.Values)
            {
                Assert.True(Run(f, 2, 5, 9, 5).All(p => p.Y == 5)); Assert.True(Run(f, 4, 1, 4, 8).All(p => p.X == 4));
            }
        }

        [Fact]
        public void Circle_Midpoint_And_Bresenham()
        {
            foreach (int r in new[] { 0, 1, 2, 5, 10, 25 })
                foreach (var alg in new[] { 0, 1 })
                {
                    var set = new HashSet<PixelPoint>();
                    PixelSink s = (x, y) => set.Add(new PixelPoint(x, y));
                    if (alg == 0) CircleAlgorithms.Midpoint(50, 40, r, s); else CircleAlgorithms.Bresenham(50, 40, r, s);
                    Assert.Contains(new PixelPoint(50 + r, 40), set); Assert.Contains(new PixelPoint(50 - r, 40), set);
                    Assert.Contains(new PixelPoint(50, 40 + r), set); Assert.Contains(new PixelPoint(50, 40 - r), set);
                    foreach (var p in set)
                    {
                        double d = Math.Sqrt((p.X - 50.0) * (p.X - 50) + (p.Y - 40.0) * (p.Y - 40));
                        Assert.True(Math.Abs(d - r) <= 0.75, "radial error r=" + r + " alg=" + alg + " " + p);
                        Assert.Contains(new PixelPoint(100 - p.X, p.Y), set); Assert.Contains(new PixelPoint(p.X, 80 - p.Y), set); // symmetry
                        Assert.Contains(new PixelPoint(50 + (p.Y - 40), 40 + (p.X - 50)), set);                                    // 8-way
                    }
                    if (r == 0) Assert.Single(set);
                }
        }

        [Fact]
        public void Circle_NegativeRadius_DrawsNothing()
        {
            int n = 0; CircleAlgorithms.Midpoint(0, 0, -3, (x, y) => n++); CircleAlgorithms.Bresenham(0, 0, -3, (x, y) => n++); Assert.Equal(0, n);
        }

        [Theory]
        [InlineData(20, 10)] [InlineData(10, 20)] [InlineData(5, 5)] [InlineData(1, 8)] [InlineData(30, 2)]
        public void Ellipse_Midpoint(int rx, int ry)
        {
            var set = new HashSet<PixelPoint>();
            EllipseAlgorithms.Midpoint(60, 50, rx, ry, (x, y) => set.Add(new PixelPoint(x, y)));
            Assert.Contains(new PixelPoint(60 + rx, 50), set); Assert.Contains(new PixelPoint(60 - rx, 50), set);
            Assert.Contains(new PixelPoint(60, 50 + ry), set); Assert.Contains(new PixelPoint(60, 50 - ry), set);
            foreach (var p in set)
            {
                double e = Math.Pow((p.X - 60.0) / rx, 2) + Math.Pow((p.Y - 50.0) / ry, 2);
                Assert.InRange(Math.Sqrt(e), 0.7, 1.35);                                         // near the implicit curve
                Assert.Contains(new PixelPoint(120 - p.X, p.Y), set); Assert.Contains(new PixelPoint(p.X, 100 - p.Y), set); // 4-way symmetry
            }
        }

        [Fact]
        public void Ellipse_DegenerateDimensions()
        {
            var a = new HashSet<PixelPoint>(); EllipseAlgorithms.Midpoint(10, 10, 0, 0, (x, y) => a.Add(new PixelPoint(x, y))); Assert.Single(a);
            var b = new HashSet<PixelPoint>(); EllipseAlgorithms.Midpoint(10, 10, 5, 0, (x, y) => b.Add(new PixelPoint(x, y))); Assert.Equal(11, b.Count); Assert.All(b, p => Assert.Equal(10, p.Y));
            var c = new HashSet<PixelPoint>(); EllipseAlgorithms.Midpoint(10, 10, 0, 4, (x, y) => c.Add(new PixelPoint(x, y))); Assert.Equal(9, c.Count); Assert.All(c, p => Assert.Equal(10, p.X));
            int n = 0; EllipseAlgorithms.Midpoint(10, 10, -1, 3, (x, y) => n++); Assert.Equal(0, n);
        }

        // ------------------------------------------------------------ fills
        static PixelRenderer Square(int w, int h, int x0, int y0, int x1, int y1, uint c)
        {
            var r = new PixelRenderer(w, h);
            LineAlgorithms.Bresenham(x0, y0, x1, y0, (x, y) => r.SetRaw(x, y, c)); LineAlgorithms.Bresenham(x1, y0, x1, y1, (x, y) => r.SetRaw(x, y, c));
            LineAlgorithms.Bresenham(x1, y1, x0, y1, (x, y) => r.SetRaw(x, y, c)); LineAlgorithms.Bresenham(x0, y1, x0, y0, (x, y) => r.SetRaw(x, y, c));
            return r;
        }

        [Fact]
        public void Scanline_Rectangle_FillsExpectedArea()
        {
            var poly = new[] { new PixelPoint(5, 5), new PixelPoint(15, 5), new PixelPoint(15, 10), new PixelPoint(5, 10) };
            var cells = new HashSet<PixelPoint>();
            PolygonFillAlgorithms.Scanline(poly, (y, xa, xb) => { for (int x = xa; x <= xb; x++) cells.Add(new PixelPoint(x, y)); });
            Assert.Equal(11 * 5, cells.Count);                         // rows 5..9 (top inclusive, bottom exclusive) x columns 5..15
            Assert.DoesNotContain(new PixelPoint(4, 6), cells); Assert.DoesNotContain(new PixelPoint(16, 6), cells); Assert.DoesNotContain(new PixelPoint(8, 10), cells);
        }

        [Fact]
        public void Scanline_Triangle_Diamond_Concave_SharedVertices()
        {
            // diamond: shared vertices at top/bottom must not create stray single-pixel spans
            var d = new[] { new PixelPoint(10, 0), new PixelPoint(20, 10), new PixelPoint(10, 20), new PixelPoint(0, 10) };
            int area = 0; var spans = new List<(int y, int a, int b)>();
            PolygonFillAlgorithms.Scanline(d, (y, a, b) => { area += b - a + 1; spans.Add((y, a, b)); });
            Assert.InRange(area, 190, 230);                               // true area is 200
            Assert.Equal(20, spans.Select(s => s.y).Distinct().Count());
            // concave "U" shape: spans must be split into pairs, hole in the middle stays empty
            var u = new[] { new PixelPoint(0, 0), new PixelPoint(10, 0), new PixelPoint(10, 10), new PixelPoint(7, 10), new PixelPoint(7, 4), new PixelPoint(3, 4), new PixelPoint(3, 10), new PixelPoint(0, 10) };
            var cells = new HashSet<PixelPoint>();
            PolygonFillAlgorithms.Scanline(u, (y, a, b) => { for (int x = a; x <= b; x++) cells.Add(new PixelPoint(x, y)); });
            Assert.DoesNotContain(new PixelPoint(5, 7), cells); Assert.Contains(new PixelPoint(1, 7), cells); Assert.Contains(new PixelPoint(8, 7), cells); Assert.Contains(new PixelPoint(5, 2), cells);
        }

        [Fact]
        public void Scanline_Degenerate_NoCrash()
        {
            int n = 0; PolygonFillAlgorithms.Scanline(new[] { new PixelPoint(1, 1), new PixelPoint(5, 1) }, (y, a, b) => n++);
            PolygonFillAlgorithms.Scanline(new[] { new PixelPoint(1, 1), new PixelPoint(5, 1), new PixelPoint(9, 1) }, (y, a, b) => n++); Assert.Equal(0, n);
        }

        [Fact]
        public void BoundaryFill_And_FloodFill_FillExactInterior()
        {
            uint B = 0xFFFFFFFF, F = 0xFFFF0000;
            var a = Square(30, 30, 5, 5, 14, 14, B); int n1 = PolygonFillAlgorithms.BoundaryFill(a, 8, 8, F, B, Connectivity.Four);
            var b = Square(30, 30, 5, 5, 14, 14, B); int n2 = PolygonFillAlgorithms.FloodFill(b, 8, 8, F, Connectivity.Four);
            Assert.Equal(64, n1); Assert.Equal(64, n2);
            Assert.Equal(F, a.Get(6, 6)); Assert.Equal(B, a.Get(5, 5)); Assert.Equal(0u, a.Get(4, 4)); Assert.Equal(0u, b.Get(15, 15));
            Assert.Equal(a.Pixels, b.Pixels);
        }

        [Fact]
        public void Fill_Connectivity_DiagonalGap()
        {
            uint B = 0xFFFFFFFF, F = 0xFF00FF00;
            Func<PixelRenderer> make = () => { var r = new PixelRenderer(20, 20); for (int i = 0; i < 20; i++) r.SetRaw(i, 19 - i, B); return r; }; // diagonal wall
            var four = make(); int n4 = PolygonFillAlgorithms.BoundaryFill(four, 2, 2, F, B, Connectivity.Four);
            var eight = make(); int n8 = PolygonFillAlgorithms.BoundaryFill(eight, 2, 2, F, B, Connectivity.Eight);
            Assert.Equal(190, n4); Assert.Equal(380, n8); // 8-connected fill leaks through the diagonal wall (documented behaviour)
            var fl4 = make(); Assert.Equal(n4, PolygonFillAlgorithms.FloodFill(fl4, 2, 2, F, Connectivity.Four));
        }

        [Fact]
        public void Fill_Bounds_And_SafeTermination()
        {
            var r = new PixelRenderer(40, 40);
            Assert.Equal(0, PolygonFillAlgorithms.FloodFill(r, -1, 5, 1u, Connectivity.Four)); Assert.Equal(0, PolygonFillAlgorithms.BoundaryFill(r, 5, 99, 1u, 2u, Connectivity.Four));
            Assert.Equal(1600, PolygonFillAlgorithms.FloodFill(r, 0, 0, 0xFFABCDEF, Connectivity.Four));          // fills image edge to edge, no overflow
            Assert.Equal(0, PolygonFillAlgorithms.FloodFill(r, 3, 3, 0xFFABCDEF, Connectivity.Four));             // already that color
            var big = new PixelRenderer(1200, 1000);
            Assert.Equal(1200 * 1000, PolygonFillAlgorithms.FloodFill(big, 600, 500, 0xFF111111, Connectivity.Eight)); // iterative: no stack overflow
            var big2 = new PixelRenderer(1200, 1000);
            Assert.Equal(1200 * 1000, PolygonFillAlgorithms.BoundaryFill(big2, 0, 0, 0xFF111111, 0xFFFFFFFF, Connectivity.Four));
        }

        [Fact]
        public void Fill_Leaks_When_SeedOutsideShape()
        {
            var r = Square(30, 30, 5, 5, 14, 14, 0xFFFFFFFF);
            Assert.Equal(900 - 100, PolygonFillAlgorithms.FloodFill(r, 1, 1, 0xFFFF0000, Connectivity.Four)); // everything except the 10x10 outline-and-interior block
        }

        // ------------------------------------------------------------ clipping
        [Fact]
        public void CohenSutherland_AllCases()
        {
            double a, b, c, d;
            a = 2; b = 2; c = 8; d = 8; Assert.True(ClippingAlgorithms.CohenSutherland(ref a, ref b, ref c, ref d, 0, 0, 10, 10)); Assert.Equal((2, 2, 8, 8), (a, b, c, d)); // trivial accept
            a = -5; b = 1; c = -1; d = 9; Assert.False(ClippingAlgorithms.CohenSutherland(ref a, ref b, ref c, ref d, 0, 0, 10, 10));                                            // trivial reject
            a = -5; b = 5; c = 15; d = 5; Assert.True(ClippingAlgorithms.CohenSutherland(ref a, ref b, ref c, ref d, 0, 0, 10, 10)); Assert.Equal((0.0, 5.0, 10.0, 5.0), (a, b, c, d)); // horizontal
            a = 5; b = -5; c = 5; d = 15; Assert.True(ClippingAlgorithms.CohenSutherland(ref a, ref b, ref c, ref d, 0, 0, 10, 10)); Assert.Equal((5.0, 0.0, 5.0, 10.0), (a, b, c, d)); // vertical
            a = -5; b = -5; c = 15; d = 15; Assert.True(ClippingAlgorithms.CohenSutherland(ref a, ref b, ref c, ref d, 0, 0, 10, 10)); Assert.Equal((0.0, 0.0, 10.0, 10.0), (a, b, c, d)); // corner to corner
            a = -3; b = 8; c = 3; d = 14; Assert.False(ClippingAlgorithms.CohenSutherland(ref a, ref b, ref c, ref d, 0, 0, 10, 10));                                             // misses the corner (needs iterations)
            a = 10; b = 3; c = 20; d = 3; Assert.True(ClippingAlgorithms.CohenSutherland(ref a, ref b, ref c, ref d, 0, 0, 10, 10)); Assert.Equal(10.0, a);                      // touching the boundary
            a = 4; b = 4; c = 4; d = 4; Assert.True(ClippingAlgorithms.CohenSutherland(ref a, ref b, ref c, ref d, 0, 0, 10, 10));                                                // degenerate point inside
        }

        [Fact]
        public void CohenSutherland_Random_ResultInsideAndOnOriginalLine()
        {
            var rng = new Random(11);
            for (int i = 0; i < 2000; i++)
            {
                double x0 = rng.Next(-30, 40), y0 = rng.Next(-30, 40), x1 = rng.Next(-30, 40), y1 = rng.Next(-30, 40);
                double ox0 = x0, oy0 = y0, ox1 = x1, oy1 = y1;
                if (!ClippingAlgorithms.CohenSutherland(ref x0, ref y0, ref x1, ref y1, 0, 0, 10, 10)) continue;
                foreach (var (x, y) in new[] { (x0, y0), (x1, y1) })
                {
                    Assert.InRange(x, -1e-9, 10 + 1e-9); Assert.InRange(y, -1e-9, 10 + 1e-9);
                    double cross = (ox1 - ox0) * (y - oy0) - (oy1 - oy0) * (x - ox0);
                    Assert.True(Math.Abs(cross) < 1e-6 * (1 + Math.Abs(ox1 - ox0) + Math.Abs(oy1 - oy0)) * 40);
                }
            }
        }

        [Fact]
        public void ShapeDrawer_ClipsToViewport_NoPixelsOutside()
        {
            var r = new PixelRenderer(100, 100); var d = new ShapeDrawer(r) { Glow = false };
            r.SetClip(20, 20, 79, 79);
            d.Line(-50, 50, 150, 50, 0xFFFFFFFF);
            d.Circle(50, 50, 60, 0xFFFFFFFF);
            d.NeonLine(0, 0, 99, 99, 0xFFFFFFFF);
            for (int y = 0; y < 100; y++) for (int x = 0; x < 100; x++) if (r.Pixels[y * 100 + x] != 0) Assert.True(x >= 20 && x <= 79 && y >= 20 && y <= 79, "pixel escaped viewport at " + x + "," + y);
        }

        [Fact]
        public void AlgorithmSelector_UsesChosenAlgorithm_NoSilentSubstitution()
        {
            AlgorithmSelector.Usage.Clear();
            var r = new PixelRenderer(60, 60); var d = new ShapeDrawer(r) { Glow = false };
            d.LineAlgo = LineAlgorithm.DDA; d.Line(1, 1, 40, 20, 0xFFFFFFFF);
            d.LineAlgo = LineAlgorithm.Midpoint; d.Line(1, 1, 40, 20, 0xFFFFFFFF);
            d.CircleAlgo = CircleAlgorithm.Bresenham; d.Circle(30, 30, 10, 0xFFFFFFFF);
            Assert.Equal(1, AlgorithmSelector.Usage["Line/DDA"]); Assert.Equal(1, AlgorithmSelector.Usage["Line/Midpoint"]); Assert.Equal(1, AlgorithmSelector.Usage["Circle/Bresenham"]);
            Assert.False(AlgorithmSelector.Usage.ContainsKey("Line/Bresenham")); Assert.False(AlgorithmSelector.Usage.ContainsKey("Circle/Midpoint"));
        }

        [Theory]
        [InlineData(FillAlgorithm.Scanline)] [InlineData(FillAlgorithm.BoundaryFill)] [InlineData(FillAlgorithm.FloodFill)]
        public void ShapeDrawer_FillPolygon_AllAlgorithms_FillCenter(FillAlgorithm algo)
        {
            var r = new PixelRenderer(200, 200); var d = new ShapeDrawer(r) { Glow = false, FillAlgo = algo };
            var hex = GeometryWars.Transformations.GeometryTransformer.RegularPolygon(6, 40).Select(p => new PointD(p.X + 100, p.Y + 100)).ToArray();
            d.FillPolygon(hex, 0xFFFF0000, 0xFFFFFFFF);
            Assert.Equal(0xFFFF0000u, r.Get(100, 100)); Assert.Equal(0xFFFF0000u, r.Get(110, 95)); Assert.Equal(0u, r.Get(10, 10)); Assert.Equal(0u, r.Get(190, 100));
            int filled = r.Pixels.Count(p => p == 0xFFFF0000); Assert.InRange(filled, 3800, 4400);   // hexagon area = 3*sqrt(3)/2*40^2 = 4157
        }
    }
}
