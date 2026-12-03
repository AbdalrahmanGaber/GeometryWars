using System.Collections.Generic;

namespace GeometryWars.GraphicsEngine
{
    /// <summary>Cohen-Sutherland line clipping against an axis-aligned rectangle.</summary>
    public static class ClippingAlgorithms
    {
        public const int INSIDE = 0, LEFT = 1, RIGHT = 2, BOTTOM = 4, TOP = 8;

        public static int OutCode(double x, double y, double xmin, double ymin, double xmax, double ymax)
        {
            int c = INSIDE;
            if (x < xmin) c |= LEFT; else if (x > xmax) c |= RIGHT;
            if (y < ymin) c |= TOP; else if (y > ymax) c |= BOTTOM; // screen coords: y grows downwards
            return c;
        }

        /// <summary>Returns false if the line is entirely outside. Otherwise endpoints are replaced by the clipped segment.</summary>
        public static bool CohenSutherland(ref double x0, ref double y0, ref double x1, ref double y1,
            double xmin, double ymin, double xmax, double ymax, List<string> trace = null)
        {
            int c0 = OutCode(x0, y0, xmin, ymin, xmax, ymax);
            int c1 = OutCode(x1, y1, xmin, ymin, xmax, ymax);
            for (int iter = 0; iter < 16; iter++)
            {
                if (trace != null) trace.Add("iter " + iter + ": outcode0=" + Bits(c0) + " outcode1=" + Bits(c1));
                if ((c0 | c1) == 0) { if (trace != null) trace.Add("trivial ACCEPT"); return true; }
                if ((c0 & c1) != 0) { if (trace != null) trace.Add("trivial REJECT (codes share a bit)"); return false; }
                int co = c0 != 0 ? c0 : c1;
                double x = 0, y = 0;
                if ((co & BOTTOM) != 0) { y = ymax; x = x0 + (x1 - x0) * (ymax - y0) / (y1 - y0); }
                else if ((co & TOP) != 0) { y = ymin; x = x0 + (x1 - x0) * (ymin - y0) / (y1 - y0); }
                else if ((co & RIGHT) != 0) { x = xmax; y = y0 + (y1 - y0) * (xmax - x0) / (x1 - x0); }
                else { x = xmin; y = y0 + (y1 - y0) * (xmin - x0) / (x1 - x0); }
                if (trace != null) trace.Add("clip outside endpoint to (" + x.ToString("0.##") + "," + y.ToString("0.##") + ")");
                if (co == c0) { x0 = x; y0 = y; c0 = OutCode(x0, y0, xmin, ymin, xmax, ymax); }
                else { x1 = x; y1 = y; c1 = OutCode(x1, y1, xmin, ymin, xmax, ymax); }
            }
            return false;
        }

        static string Bits(int c) { return System.Convert.ToString(c, 2).PadLeft(4, '0'); }

        public static bool CohenSutherland(ref int x0, ref int y0, ref int x1, ref int y1, int xmin, int ymin, int xmax, int ymax)
        {
            double a = x0, b = y0, c = x1, d = y1;
            if (!CohenSutherland(ref a, ref b, ref c, ref d, xmin, ymin, xmax, ymax)) return false;
            x0 = (int)System.Math.Round(a); y0 = (int)System.Math.Round(b); x1 = (int)System.Math.Round(c); y1 = (int)System.Math.Round(d);
            return true;
        }
    }
}
