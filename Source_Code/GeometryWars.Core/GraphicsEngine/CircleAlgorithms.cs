using System.Collections.Generic;

namespace GeometryWars.GraphicsEngine
{
    public static class CircleAlgorithms
    {
        static void Sym8(int cx, int cy, int x, int y, PixelSink p)
        {
            p(cx + x, cy + y); p(cx - x, cy + y); p(cx + x, cy - y); p(cx - x, cy - y);
            p(cx + y, cy + x); p(cx - y, cy + x); p(cx + y, cy - x); p(cx - y, cy - x);
        }

        // Midpoint circle: decision p = F(x+1, y-1/2) = (x+1)^2 + (y-0.5)^2 - r^2, integer form p0 = 1 - r.
        public static void Midpoint(int cx, int cy, int r, PixelSink plot, List<string> trace = null)
        {
            if (r < 0) return;
            int x = 0, y = r, p = 1 - r;
            if (trace != null) trace.Add("Midpoint circle: r=" + r + " p0=1-r=" + p);
            while (x <= y)
            {
                if (trace != null && trace.Count < 40) trace.Add("x=" + x + " y=" + y + " p=" + p);
                Sym8(cx, cy, x, y, plot);
                x++;
                if (p < 0) p += 2 * x + 1;
                else { y--; p += 2 * (x - y) + 1; }
            }
        }

        // Bresenham circle: decision d = 3 - 2r, d<0 : d += 4x+6 ; else d += 4(x-y)+10, y--.
        public static void Bresenham(int cx, int cy, int r, PixelSink plot, List<string> trace = null)
        {
            if (r < 0) return;
            int x = 0, y = r, d = 3 - 2 * r;
            if (trace != null) trace.Add("Bresenham circle: r=" + r + " d0=3-2r=" + d);
            while (x <= y)
            {
                if (trace != null && trace.Count < 40) trace.Add("x=" + x + " y=" + y + " d=" + d);
                Sym8(cx, cy, x, y, plot);
                if (d < 0) d += 4 * x + 6;
                else { d += 4 * (x - y) + 10; y--; }
                x++;
            }
        }
    }

    public static class EllipseAlgorithms
    {
        static void Sym4(int cx, int cy, int x, int y, PixelSink p)
        {
            p(cx + x, cy + y); p(cx - x, cy + y); p(cx + x, cy - y); p(cx - x, cy - y);
        }

        /// <summary>Midpoint ellipse with two regions (slope magnitude < 1, then >= 1) and 4-way symmetry.</summary>
        public static void Midpoint(int cx, int cy, int rx, int ry, PixelSink plot, List<string> trace = null)
        {
            if (rx < 0 || ry < 0) return;
            if (rx == 0 && ry == 0) { plot(cx, cy); return; }
            if (rx == 0) { for (int y = -ry; y <= ry; y++) plot(cx, cy + y); return; }
            if (ry == 0) { for (int x = -rx; x <= rx; x++) plot(cx + x, cy); return; }
            long rx2 = (long)rx * rx, ry2 = (long)ry * ry;
            long twoRx2 = 2 * rx2, twoRy2 = 2 * ry2;
            int xx = 0, yy = ry;
            long px = 0, py = twoRx2 * yy;
            // Region 1: p1 = ry^2 - rx^2*ry + rx^2/4
            double p1 = ry2 - rx2 * ry + 0.25 * rx2;
            if (trace != null) trace.Add("Midpoint ellipse: rx=" + rx + " ry=" + ry + " region1 p1_0=" + p1.ToString("0.##"));
            Sym4(cx, cy, xx, yy, plot);
            while (px < py)
            {
                xx++; px += twoRy2;
                if (p1 < 0) p1 += ry2 + px;
                else { yy--; py -= twoRx2; p1 += ry2 + px - py; }
                if (trace != null && trace.Count < 40) trace.Add("R1 x=" + xx + " y=" + yy + " p1=" + p1.ToString("0.##"));
                Sym4(cx, cy, xx, yy, plot);
            }
            // Region 2: p2 = ry^2 (x+1/2)^2 + rx^2 (y-1)^2 - rx^2 ry^2
            double p2 = ry2 * (xx + 0.5) * (xx + 0.5) + rx2 * (double)(yy - 1) * (yy - 1) - (double)rx2 * ry2;
            if (trace != null) trace.Add("region2 p2_0=" + p2.ToString("0.##"));
            while (yy > 0)
            {
                yy--; py -= twoRx2;
                if (p2 > 0) p2 += rx2 - py;
                else { xx++; px += twoRy2; p2 += rx2 - py + px; }
                if (trace != null && trace.Count < 60) trace.Add("R2 x=" + xx + " y=" + yy + " p2=" + p2.ToString("0.##"));
                Sym4(cx, cy, xx, yy, plot);
            }
        }
    }
}
