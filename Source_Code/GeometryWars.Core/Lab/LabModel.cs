using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GeometryWars.GraphicsEngine;
using GeometryWars.Transformations;

namespace GeometryWars.Lab
{
    public enum LabFamily { Line, Circle, Ellipse, Fill, Clip, Transform }

    public class LabParam
    {
        public string Name; public int Value, Min, Max, Step = 1, Default; public string[] Labels;
        public LabParam(string n, int def, int min, int max, int step = 1, string[] labels = null) { Name = n; Value = Default = def; Min = min; Max = max; Step = step; Labels = labels; }
        public string Text { get { return Labels != null ? Labels[Value] : Value.ToString(); } }
        public void Change(int dir) { Value = Math.Max(Min, Math.Min(Max, Value + dir * Step)); }
    }

    public class LabResult
    {
        public LabAlgo Algo;
        public uint[] Cells = new uint[LabModel.GW * LabModel.GH];
        public List<PixelPoint> Pixels = new List<PixelPoint>();
        public List<string> Trace = new List<string>();
        public List<string> Info = new List<string>();
        public int Count; public double Micros = -1;
        public double MaxDev = -1, MeanDev = -1;
    }

    public class LabHandle { public int X, Y; public string Name; public Action<int, int> Set; }

    public class TransformView
    {
        public PointD[] Original, Transformed; public PointD Pivot;
        public Matrix3x3 Combined; public List<string> Steps = new List<string>(); public List<Matrix3x3> Matrices = new List<Matrix3x3>();
    }

    /// <summary>All Graphics Lab logic (parameters, algorithm execution, comparison, timing). The UI screen only draws it.</summary>
    public class LabModel
    {
        public const int GW = 56, GH = 33;
        public static readonly uint[] Palette = { Colors.Cyan, Colors.Green, Colors.Orange, Colors.Magenta, Colors.Yellow, Colors.Purple, Colors.Red, Colors.Blue };
        public static readonly string[] PaletteNames = { "CYAN", "GREEN", "ORANGE", "MAGENTA", "YELLOW", "PURPLE", "RED", "BLUE" };
        public static readonly string[] OnOff = { "OFF", "ON" };

        public LabAlgo Algo = LabAlgo.BresenhamLine;
        readonly Dictionary<LabFamily, List<LabParam>> sets = new Dictionary<LabFamily, List<LabParam>>();
        public PixelPoint[] Poly;
        public LabResult Result; public List<LabResult> Compare = new List<LabResult>();
        public TransformView Transform;
        public double AnimK = 1; public bool Animating; public double AnimTime;

        public LabModel() { ResetAll(); }

        public static LabFamily FamilyOf(LabAlgo a)
        {
            switch (a)
            {
                case LabAlgo.DDA: case LabAlgo.BresenhamLine: case LabAlgo.MidpointLine: return LabFamily.Line;
                case LabAlgo.MidpointCircle: case LabAlgo.BresenhamCircle: return LabFamily.Circle;
                case LabAlgo.MidpointEllipse: return LabFamily.Ellipse;
                case LabAlgo.ScanlineFill: case LabAlgo.BoundaryFill: case LabAlgo.FloodFill: return LabFamily.Fill;
                case LabAlgo.CohenSutherland: return LabFamily.Clip;
                default: return LabFamily.Transform;
            }
        }
        public LabFamily Family { get { return FamilyOf(Algo); } }
        public List<LabParam> Params { get { return sets[Family]; } }
        LabParam P(LabFamily f, string name) { return sets[f].First(p => p.Name == name); }
        int V(LabFamily f, string name) { return P(f, name).Value; }

        public void ResetAll() { foreach (LabFamily f in Enum.GetValues(typeof(LabFamily))) ResetFamily(f); Run(); }
        public void ResetFamily(LabFamily f)
        {
            switch (f)
            {
                case LabFamily.Line: sets[f] = new List<LabParam> { new LabParam("X1", 8, 0, GW - 1), new LabParam("Y1", 6, 0, GH - 1), new LabParam("X2", 48, 0, GW - 1), new LabParam("Y2", 26, 0, GH - 1) }; break;
                case LabFamily.Circle: sets[f] = new List<LabParam> { new LabParam("CENTER X", 28, 0, GW - 1), new LabParam("CENTER Y", 16, 0, GH - 1), new LabParam("RADIUS", 12, 0, 40) }; break;
                case LabFamily.Ellipse: sets[f] = new List<LabParam> { new LabParam("CENTER X", 28, 0, GW - 1), new LabParam("CENTER Y", 16, 0, GH - 1), new LabParam("WIDTH RX", 20, 0, 40), new LabParam("HEIGHT RY", 10, 0, 30) }; break;
                case LabFamily.Fill:
                    sets[f] = new List<LabParam> { new LabParam("VERTICES", 5, 3, 8), new LabParam("SEED X", 28, 0, GW - 1), new LabParam("SEED Y", 16, 0, GH - 1), new LabParam("BOUNDARY", 4, 0, 7, 1, PaletteNames), new LabParam("FILL", 0, 0, 7, 1, PaletteNames) };
                    RegenPoly(); break;
                case LabFamily.Clip: sets[f] = new List<LabParam> { new LabParam("X1", 4, 0, GW - 1), new LabParam("Y1", 3, 0, GH - 1), new LabParam("X2", 52, 0, GW - 1), new LabParam("Y2", 29, 0, GH - 1), new LabParam("CLIP XMIN", 14, 0, GW - 1), new LabParam("CLIP YMIN", 8, 0, GH - 1), new LabParam("CLIP XMAX", 42, 0, GW - 1), new LabParam("CLIP YMAX", 24, 0, GH - 1) }; break;
                default:
                    sets[f] = new List<LabParam> {
                        new LabParam("TRANSLATE X", 6, -30, 30), new LabParam("TRANSLATE Y", -3, -20, 20), new LabParam("SCALE X x10", 15, 1, 40), new LabParam("SCALE Y x10", 15, 1, 40),
                        new LabParam("ROTATE DEG", 30, -180, 180, 5), new LabParam("SHEAR X x10", 3, -20, 20), new LabParam("SHEAR Y x10", 0, -20, 20),
                        new LabParam("REFLECT H", 0, 0, 1, 1, OnOff), new LabParam("REFLECT V", 0, 0, 1, 1, OnOff), new LabParam("PIVOT X", 28, 0, GW - 1), new LabParam("PIVOT Y", 16, 0, GH - 1) };
                    break;
            }
        }
        public void ClearFamily() // "Clear": empty result, parameters kept
        {
            Result = new LabResult { Algo = Algo }; Result.Info.Add("CLEARED - PRESS RUN"); Compare.Clear();
        }
        void RegenPoly()
        {
            int n = V(LabFamily.Fill, "VERTICES");
            var pts = new List<PixelPoint>();
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI / 2 + i * 2 * Math.PI / n;
                pts.Add(new PixelPoint((int)Math.Round(28 + 12 * Math.Cos(a)), (int)Math.Round(16 + 10.5 * Math.Sin(a))));
            }
            Poly = pts.ToArray();
        }
        public void ParamChanged(LabParam p)
        {
            if (Family == LabFamily.Fill && p.Name == "VERTICES") RegenPoly();
            Run();
        }
        public void Reset() { ResetFamily(Family); Run(); }
        public void Select(LabAlgo a) { Algo = a; Run(); }

        // ---------------------------------------------------------------- handles
        public List<LabHandle> Handles()
        {
            var l = new List<LabHandle>(); var f = Family; var ps = sets[f];
            Action<LabParam, LabParam, string> pair = (px, py, name) => l.Add(new LabHandle { X = px.Value, Y = py.Value, Name = name, Set = (x, y) => { px.Value = Math.Max(px.Min, Math.Min(px.Max, x)); py.Value = Math.Max(py.Min, Math.Min(py.Max, y)); } });
            switch (f)
            {
                case LabFamily.Line: pair(ps[0], ps[1], "P1"); pair(ps[2], ps[3], "P2"); break;
                case LabFamily.Circle:
                    pair(ps[0], ps[1], "C");
                    l.Add(new LabHandle { X = ps[0].Value + ps[2].Value, Y = ps[1].Value, Name = "R", Set = (x, y) => ps[2].Value = Math.Max(0, Math.Min(ps[2].Max, Math.Abs(x - ps[0].Value))) }); break;
                case LabFamily.Ellipse:
                    pair(ps[0], ps[1], "C");
                    l.Add(new LabHandle { X = ps[0].Value + ps[2].Value, Y = ps[1].Value, Name = "RX", Set = (x, y) => ps[2].Value = Math.Max(0, Math.Min(ps[2].Max, Math.Abs(x - ps[0].Value))) });
                    l.Add(new LabHandle { X = ps[0].Value, Y = ps[1].Value + ps[3].Value, Name = "RY", Set = (x, y) => ps[3].Value = Math.Max(0, Math.Min(ps[3].Max, Math.Abs(y - ps[1].Value))) }); break;
                case LabFamily.Fill:
                    for (int i = 0; i < Poly.Length; i++) { int k = i; l.Add(new LabHandle { X = Poly[k].X, Y = Poly[k].Y, Name = "V" + k, Set = (x, y) => Poly[k] = new PixelPoint(Math.Max(1, Math.Min(GW - 2, x)), Math.Max(1, Math.Min(GH - 2, y))) }); }
                    pair(ps[1], ps[2], "SEED"); break;
                case LabFamily.Clip: pair(ps[0], ps[1], "P1"); pair(ps[2], ps[3], "P2"); pair(ps[4], ps[5], "MIN"); pair(ps[6], ps[7], "MAX"); break;
                default: pair(ps[9], ps[10], "PIVOT"); break;
            }
            return l;
        }

        // ---------------------------------------------------------------- execution
        public void Run(bool timing = true)
        {
            Compare.Clear();
            if (Family == LabFamily.Transform) { BuildTransform(AnimK); Result = new LabResult { Algo = Algo }; return; }
            Result = Execute(Algo, timing);
            foreach (var a in CompareGroup(Algo)) Compare.Add(a == Algo ? Result : Execute(a, timing));
            // pairwise info vs the first algorithm
            if (Compare.Count > 1) foreach (var r in Compare.Skip(1)) r.Info.Add("DIFFERS FROM " + Compare[0].Algo.ToString().ToUpper() + " IN " + Diff(Compare[0], r) + " CELLS");
        }

        public static LabAlgo[] CompareGroup(LabAlgo a)
        {
            switch (FamilyOf(a))
            {
                case LabFamily.Line: return new[] { LabAlgo.DDA, LabAlgo.BresenhamLine, LabAlgo.MidpointLine };
                case LabFamily.Circle: return new[] { LabAlgo.MidpointCircle, LabAlgo.BresenhamCircle };
                case LabFamily.Fill: return new[] { LabAlgo.ScanlineFill, LabAlgo.BoundaryFill, LabAlgo.FloodFill };
                default: return new LabAlgo[0];
            }
        }
        public static int Diff(LabResult a, LabResult b)
        {
            int d = 0; for (int i = 0; i < a.Cells.Length; i++) if ((a.Cells[i] != 0) != (b.Cells[i] != 0)) d++; return d;
        }

        void Plot(LabResult r, int x, int y, uint c)
        {
            r.Pixels.Add(new PixelPoint(x, y));
            if (x >= 0 && y >= 0 && x < GW && y < GH) r.Cells[y * GW + x] = c;
        }

        public LabResult Execute(LabAlgo a, bool timing)
        {
            var r = new LabResult { Algo = a };
            var f = FamilyOf(a); var ps = sets[f];
            uint col = Colors.Cyan;
            switch (f)
            {
                case LabFamily.Line:
                    {
                        int x1 = ps[0].Value, y1 = ps[1].Value, x2 = ps[2].Value, y2 = ps[3].Value;
                        Action<PixelSink, List<string>> run = (s, t) => { if (a == LabAlgo.DDA) LineAlgorithms.DDA(x1, y1, x2, y2, s, t); else if (a == LabAlgo.BresenhamLine) LineAlgorithms.Bresenham(x1, y1, x2, y2, s, t); else LineAlgorithms.Midpoint(x1, y1, x2, y2, s, t); };
                        run((x, y) => Plot(r, x, y, col), r.Trace);
                        r.Count = r.Pixels.Count;
                        r.Info.Add("INPUT (" + x1 + "," + y1 + ") -> (" + x2 + "," + y2 + ")");
                        double dx = x2 - x1, dy = y2 - y1, len = Math.Sqrt(dx * dx + dy * dy), mx = 0, sum = 0;
                        foreach (var p in r.Pixels) { double d = len < 1e-9 ? 0 : Math.Abs(dy * (p.X - x1) - dx * (p.Y - y1)) / len; mx = Math.Max(mx, d); sum += d; }
                        r.MaxDev = mx; r.MeanDev = r.Pixels.Count > 0 ? sum / r.Pixels.Count : 0;
                        r.Info.Add("MAX DISTANCE FROM IDEAL LINE " + mx.ToString("0.000") + " PX, MEAN " + r.MeanDev.ToString("0.000"));
                        if (timing) r.Micros = Bench(() => { int n = 0; run((x, y) => n += x ^ y, null); return n; }, 2000);
                        break;
                    }
                case LabFamily.Circle:
                    {
                        int cx = ps[0].Value, cy = ps[1].Value, rad = ps[2].Value;
                        Action<PixelSink, List<string>> run = (s, t) => { if (a == LabAlgo.MidpointCircle) CircleAlgorithms.Midpoint(cx, cy, rad, s, t); else CircleAlgorithms.Bresenham(cx, cy, rad, s, t); };
                        run((x, y) => Plot(r, x, y, col), r.Trace);
                        // count unique pixels (8-way symmetry plots a few points twice)
                        r.Count = r.Pixels.Distinct().Count();
                        r.Info.Add("INPUT CENTER (" + cx + "," + cy + ") R=" + rad);
                        double mx = 0, sum = 0; foreach (var p in r.Pixels) { double d = Math.Abs(Math.Sqrt((p.X - cx) * (double)(p.X - cx) + (p.Y - cy) * (double)(p.Y - cy)) - rad); mx = Math.Max(mx, d); sum += d; }
                        r.MaxDev = mx; r.MeanDev = r.Pixels.Count > 0 ? sum / r.Pixels.Count : 0;
                        r.Info.Add("MAX RADIAL ERROR " + mx.ToString("0.000") + " PX, MEAN " + r.MeanDev.ToString("0.000"));
                        if (timing) r.Micros = Bench(() => { int n = 0; run((x, y) => n += x ^ y, null); return n; }, 2000);
                        break;
                    }
                case LabFamily.Ellipse:
                    {
                        int cx = ps[0].Value, cy = ps[1].Value, rx = ps[2].Value, ry = ps[3].Value;
                        EllipseAlgorithms.Midpoint(cx, cy, rx, ry, (x, y) => Plot(r, x, y, col), r.Trace);
                        r.Count = r.Pixels.Distinct().Count();
                        r.Info.Add("INPUT CENTER (" + cx + "," + cy + ") RX=" + rx + " RY=" + ry);
                        if (timing) r.Micros = Bench(() => { int n = 0; EllipseAlgorithms.Midpoint(cx, cy, rx, ry, (x, y) => n += x ^ y); return n; }, 2000);
                        break;
                    }
                case LabFamily.Fill: ExecuteFill(r, a, ps, timing); break;
                case LabFamily.Clip:
                    {
                        int x1 = ps[0].Value, y1 = ps[1].Value, x2 = ps[2].Value, y2 = ps[3].Value;
                        int xmin = Math.Min(ps[4].Value, ps[6].Value), xmax = Math.Max(ps[4].Value, ps[6].Value), ymin = Math.Min(ps[5].Value, ps[7].Value), ymax = Math.Max(ps[5].Value, ps[7].Value);
                        LineAlgorithms.Bresenham(x1, y1, x2, y2, (x, y) => Plot(r, x, y, 0xFF6A3050));
                        r.Info.Add("LINE (" + x1 + "," + y1 + ")-(" + x2 + "," + y2 + ") WINDOW [" + xmin + "," + ymin + "]-[" + xmax + "," + ymax + "]");
                        r.Info.Add("OUTCODE P1 " + Convert.ToString(ClippingAlgorithms.OutCode(x1, y1, xmin, ymin, xmax, ymax), 2).PadLeft(4, '0') + "  P2 " + Convert.ToString(ClippingAlgorithms.OutCode(x2, y2, xmin, ymin, xmax, ymax), 2).PadLeft(4, '0') + " (TOP BOTTOM RIGHT LEFT = 8 4 2 1)");
                        double a0 = x1, b0 = y1, a1 = x2, b1 = y2;
                        bool vis = ClippingAlgorithms.CohenSutherland(ref a0, ref b0, ref a1, ref b1, xmin, ymin, xmax, ymax, r.Trace);
                        if (vis)
                        {
                            int cx1 = (int)Math.Round(a0), cy1 = (int)Math.Round(b0), cx2 = (int)Math.Round(a1), cy2 = (int)Math.Round(b1);
                            LineAlgorithms.Bresenham(cx1, cy1, cx2, cy2, (x, y) => { if (x >= xmin && x <= xmax && y >= ymin && y <= ymax) Plot(r, x, y, Colors.Green); });
                            r.Info.Add("VISIBLE PART (" + cx1 + "," + cy1 + ")-(" + cx2 + "," + cy2 + ")");
                        }
                        else r.Info.Add("LINE REJECTED (FULLY OUTSIDE)");
                        r.Count = r.Cells.Count(c => c == Colors.Green);
                        break;
                    }
            }
            return r;
        }

        void ExecuteFill(LabResult r, LabAlgo a, List<LabParam> ps, bool timing)
        {
            uint fill = Palette[ps[4].Value], bound = Palette[ps[3].Value];
            if (fill == bound) fill = Palette[(ps[4].Value + 1) % 8];
            int sx = ps[1].Value, sy = ps[2].Value;
            var tmp = new PixelRenderer(GW, GH);
            Action<PixelRenderer> outline = buf => { for (int i = 0; i < Poly.Length; i++) { var p = Poly[i]; var q = Poly[(i + 1) % Poly.Length]; LineAlgorithms.Bresenham(p.X, p.Y, q.X, q.Y, (x, y) => buf.SetRaw(x, y, bound)); } };
            Func<PixelRenderer, int> run = buf =>
            {
                if (a == LabAlgo.ScanlineFill) return FillScan(buf, fill);
                if (a == LabAlgo.BoundaryFill) return PolygonFillAlgorithms.BoundaryFill(buf, sx, sy, fill, bound, Connectivity.Four);
                return PolygonFillAlgorithms.FloodFill(buf, sx, sy, fill, Connectivity.Four);
            };
            if (a == LabAlgo.ScanlineFill) { FillScan(tmp, fill); outline(tmp); }
            else { outline(tmp); }
            int n = a == LabAlgo.ScanlineFill ? 0 : run(tmp);
            for (int i = 0; i < tmp.Pixels.Length; i++) { r.Cells[i] = tmp.Pixels[i]; }
            r.Count = r.Cells.Count(c => c == fill);
            r.Info.Add("POLYGON " + Poly.Length + " VERTICES" + (a == LabAlgo.ScanlineFill ? "" : ", SEED (" + sx + "," + sy + "), 4-CONNECTED"));
            r.Info.Add("FILLED PIXELS " + r.Count);
            bool leak = false; for (int x = 0; x < GW; x++) if (r.Cells[x] == fill || r.Cells[(GH - 1) * GW + x] == fill) leak = true;
            for (int y = 0; y < GH; y++) if (r.Cells[y * GW] == fill || r.Cells[y * GW + GW - 1] == fill) leak = true;
            if (leak) r.Info.Add("LEAK: FILL REACHED THE BUFFER EDGE (SEED OUTSIDE SHAPE)");
            r.Trace.Add(a + ": seed/edges processed, " + r.Count + " pixels set" + (leak ? ", leaked" : ", contained"));
            if (timing)
            {
                var proto = new PixelRenderer(GW, GH);
                if (a != LabAlgo.ScanlineFill) outline(proto);
                var work = new PixelRenderer(GW, GH);
                r.Micros = Bench(() => { Array.Copy(proto.Pixels, work.Pixels, proto.Pixels.Length); return run(work); }, 200);
            }
        }
        int FillScan(PixelRenderer buf, uint fill)
        {
            int c = 0; PolygonFillAlgorithms.Scanline(Poly, (y, xa, xb) => { for (int x = xa; x <= xb; x++) { buf.SetRaw(x, y, fill); c++; } }); return c;
        }

        /// <summary>Median of 5 samples, each the mean of 'reps' calls; microseconds per call. Hardware dependent.</summary>
        public static double Bench(Func<int> work, int reps)
        {
            int sink = 0;
            for (int i = 0; i < Math.Max(20, reps / 10); i++) sink += work();
            var samples = new double[5];
            for (int s = 0; s < 5; s++)
            {
                long t0 = Stopwatch.GetTimestamp();
                for (int i = 0; i < reps; i++) sink += work();
                long t1 = Stopwatch.GetTimestamp();
                samples[s] = (t1 - t0) * 1e6 / Stopwatch.Frequency / reps;
            }
            if (sink == int.MinValue) samples[0] += 0; // keep the loop from being optimised away
            Array.Sort(samples); return samples[2];
        }

        // ---------------------------------------------------------------- transformations
        public static PointD[] BaseShape()
        {
            double[,] s = { { 0, -8 }, { 6, 2 }, { 2, 2 }, { 2, 8 }, { -2, 8 }, { -2, 2 }, { -6, 2 } };
            var p = new PointD[7]; for (int i = 0; i < 7; i++) p[i] = new PointD(28 + s[i, 0], 16 + s[i, 1]); return p;
        }

        /// <summary>k=0 identity, k=1 full transformation (used for animated transformation; parameters are interpolated).</summary>
        public void BuildTransform(double k)
        {
            var ps = sets[LabFamily.Transform];
            double ease = k; // caller may supply an eased k
            double tx = ps[0].Value * ease, ty = ps[1].Value * ease;
            double sx = 1 + (ps[2].Value / 10.0 - 1) * ease, sy = 1 + (ps[3].Value / 10.0 - 1) * ease;
            double rot = ps[4].Value * ease, shx = ps[5].Value / 10.0 * ease, shy = ps[6].Value / 10.0 * ease;
            var t = new Transformation2D(ps[9].Value, ps[10].Value);
            t.Scale(sx, sy).RotateDegrees(rot).ShearX(shx).ShearY(shy);
            if (ps[7].Value == 1 && k >= 0.999) t.ReflectHorizontal();
            if (ps[8].Value == 1 && k >= 0.999) t.ReflectVertical();
            t.Translate(tx, ty);
            var tv = new TransformView { Original = BaseShape(), Pivot = new PointD(ps[9].Value, ps[10].Value), Combined = t.Current };
            tv.Transformed = GeometryTransformer.Transform(tv.Original, t.Current);
            tv.Steps.AddRange(t.Steps);
            // individual matrices for display
            tv.Matrices.Add(Matrix3x3.Scaling(sx, sy)); tv.Matrices.Add(Matrix3x3.Rotation(rot * Math.PI / 180)); tv.Matrices.Add(Matrix3x3.ShearHorizontal(shx));
            tv.Matrices.Add(Matrix3x3.ShearVertical(shy)); tv.Matrices.Add(Matrix3x3.Translation(tx, ty));
            Transform = tv;
        }
        public void StartAnimation() { Animating = true; AnimTime = 0; }
        public void Update(float dt)
        {
            if (!Animating) return;
            AnimTime += dt; double k = Math.Min(1.0, AnimTime / 1.6);
            AnimK = MotionEngine.EasingFunctions.EaseInOutCubic((float)k);
            if (k >= 1.0) { Animating = false; AnimK = 1; }
            if (Family == LabFamily.Transform) BuildTransform(AnimK);
        }
    }
}
