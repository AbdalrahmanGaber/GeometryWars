using System;
using System.Collections.Generic;

namespace GeometryWars.GraphicsEngine
{
    /// <summary>
    /// Three independent line rasterisers. Each has a PixelSink overload (used when drawing) and a
    /// List overload (used by tests and the Graphics Lab, with optional decision trace).
    /// </summary>
    public static class LineAlgorithms
    {
        // ---------- DDA ----------
        // Principle: dx,dy; steps = max(|dx|,|dy|); increments xInc=dx/steps, yInc=dy/steps;
        // starting at (x1,y1) add the increments each step and round to the nearest pixel.
        public static void DDA(int x1, int y1, int x2, int y2, PixelSink plot, List<string> trace = null)
        {
            int dx = x2 - x1, dy = y2 - y1;
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (steps == 0) { plot(x1, y1); return; }
            double xInc = dx / (double)steps, yInc = dy / (double)steps;
            double x = x1, y = y1;
            if (trace != null) trace.Add("DDA: dx=" + dx + " dy=" + dy + " steps=" + steps + " xInc=" + xInc.ToString("0.####") + " yInc=" + yInc.ToString("0.####"));
            for (int i = 0; i <= steps; i++)
            {
                int px = (int)Math.Floor(x + 0.5), py = (int)Math.Floor(y + 0.5);
                if (trace != null && trace.Count < 40) trace.Add("k=" + i + " x=" + x.ToString("0.###") + " y=" + y.ToString("0.###") + " -> (" + px + "," + py + ")");
                plot(px, py);
                x += xInc; y += yInc;
            }
        }

        // ---------- Bresenham ----------
        // Principle: integer error term. For |slope|<=1 step x, and increment y when 2*err exceeds dx.
        public static void Bresenham(int x1, int y1, int x2, int y2, PixelSink plot, List<string> trace = null)
        {
            int dx = Math.Abs(x2 - x1), dy = Math.Abs(y2 - y1);
            int sx = x1 < x2 ? 1 : -1, sy = y1 < y2 ? 1 : -1;
            int x = x1, y = y1;
            if (trace != null) trace.Add("Bresenham: dx=" + dx + " dy=" + dy + " (integer error term only)");
            if (dx >= dy)
            {
                int p = 2 * dy - dx; // decision parameter
                for (int i = 0; i <= dx; i++)
                {
                    if (trace != null && trace.Count < 40) trace.Add("i=" + i + " p=" + p + " plot (" + x + "," + y + ")");
                    plot(x, y);
                    if (p >= 0) { y += sy; p -= 2 * dx; }
                    p += 2 * dy; x += sx;
                }
            }
            else
            {
                int p = 2 * dx - dy;
                for (int i = 0; i <= dy; i++)
                {
                    if (trace != null && trace.Count < 40) trace.Add("i=" + i + " p=" + p + " plot (" + x + "," + y + ")");
                    plot(x, y);
                    if (p >= 0) { x += sx; p -= 2 * dy; }
                    p += 2 * dx; y += sy;
                }
            }
        }

        // ---------- Midpoint ----------
        // Principle: implicit line F(x,y)=a*x+b*y+c with a=dy, b=-dx. In the first octant (after
        // normalising) the decision variable d=F(x+1,y+0.5) selects E (d<0... sign convention below) or NE.
        // Implemented for all octants by swapping axes/reflecting, with the midpoint test on F.
        public static void Midpoint(int x1, int y1, int x2, int y2, PixelSink plot, List<string> trace = null)
        {
            int dx = x2 - x1, dy = y2 - y1;
            bool steep = Math.Abs(dy) > Math.Abs(dx);
            int ax1 = x1, ay1 = y1, ax2 = x2, ay2 = y2;
            if (steep) { ax1 = y1; ay1 = x1; ax2 = y2; ay2 = x2; }
            if (ax1 > ax2) { int t = ax1; ax1 = ax2; ax2 = t; t = ay1; ay1 = ay2; ay2 = t; }
            int ddx = ax2 - ax1, ddy = ay2 - ay1;
            int ystep = ddy >= 0 ? 1 : -1;
            int ady = Math.Abs(ddy);
            // F(x,y) = ady*(x-ax1) - ddx*(y-ay1) in the normalised frame (y measured in ystep direction).
            // Midpoint M=(x+1, y+1/2): F(M) scaled by 2 => d = 2*ady*(x+1-ax1) - ddx*(2*(y-ay1)*... ) ; we keep an incremental form.
            int d = 2 * ady - ddx;         // d = 2*F(x0+1, y0+1/2)
            int incE = 2 * ady;            // choose E (same y)
            int incNE = 2 * (ady - ddx);   // choose NE (y+ystep)
            int x = ax1, y = ay1;
            if (trace != null) trace.Add("Midpoint: dx=" + ddx + " dy=" + ady + " d0=2dy-dx=" + d + " incE=" + incE + " incNE=" + incNE + (steep ? " (steep: axes swapped)" : ""));
            for (; ; )
            {
                if (trace != null && trace.Count < 40) trace.Add("x=" + x + " d=" + d + " plot " + (steep ? "(" + y + "," + x + ")" : "(" + x + "," + y + ")"));
                if (steep) plot(y, x); else plot(x, y);
                if (x >= ax2) break;
                if (d <= 0) { d += incE; }
                else { d += incNE; y += ystep; }
                x++;
            }
        }

        public static List<PixelPoint> ToList(Action<PixelSink> run)
        {
            var l = new List<PixelPoint>();
            run((x, y) => l.Add(new PixelPoint(x, y)));
            return l;
        }
    }
}
