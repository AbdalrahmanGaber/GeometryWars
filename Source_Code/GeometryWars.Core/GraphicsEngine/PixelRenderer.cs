using System;
using System.Collections.Generic;

namespace GeometryWars.GraphicsEngine
{
    /// <summary>Receives every pixel produced by a rasterisation algorithm.</summary>
    public delegate void PixelSink(int x, int y);

    public struct PixelPoint
    {
        public int X, Y;
        public PixelPoint(int x, int y) { X = x; Y = y; }
        public override string ToString() { return "(" + X + "," + Y + ")"; }
        public override bool Equals(object o) { return o is PixelPoint p && p.X == X && p.Y == Y; }
        public override int GetHashCode() { return X * 73856093 ^ Y * 19349663; }
    }

    /// <summary>Color helpers. Colors are 0xAARRGGBB.</summary>
    public static class Colors
    {
        public const uint Background = 0xFF050509;
        public const uint Cyan = 0xFF00E5FF;
        public const uint Red = 0xFFFF304F;
        public const uint Purple = 0xFFB44CFF;
        public const uint Orange = 0xFFFF9F1C;
        public const uint Magenta = 0xFFFF38B8;
        public const uint Green = 0xFF39FF88;
        public const uint Blue = 0xFF2F7BFF;
        public const uint Yellow = 0xFFFFE94D;
        public const uint White = 0xFFFFFFFF;
        public const uint Gray = 0xFF7C8196;
        public const uint DarkGray = 0xFF1A1C2B;

        public static uint Rgb(int r, int g, int b) { return 0xFF000000u | (uint)(Clamp(r) << 16) | (uint)(Clamp(g) << 8) | (uint)Clamp(b); }
        public static uint Argb(int a, uint rgb) { return ((uint)Clamp(a) << 24) | (rgb & 0xFFFFFF); }
        public static uint WithAlpha(uint c, double f) { int a = (int)((c >> 24) * f); return ((uint)Clamp(a) << 24) | (c & 0xFFFFFF); }
        static int Clamp(int v) { return v < 0 ? 0 : (v > 255 ? 255 : v); }
        public static uint Lerp(uint a, uint b, double t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            int ar = (int)((a >> 16) & 255), ag = (int)((a >> 8) & 255), ab = (int)(a & 255);
            int br = (int)((b >> 16) & 255), bg = (int)((b >> 8) & 255), bb = (int)(b & 255);
            return Rgb((int)(ar + (br - ar) * t), (int)(ag + (bg - ag) * t), (int)(ab + (bb - ab) * t));
        }
        public static uint Scale(uint c, double f)
        {
            return Rgb((int)(((c >> 16) & 255) * f), (int)(((c >> 8) & 255) * f), (int)((c & 255) * f));
        }
    }

    /// <summary>
    /// Reusable 32-bit pixel buffer. All drawing algorithms in this project plot through <see cref="Plot"/>,
    /// which applies the viewport clip rectangle and bounds checking. No System.Drawing is used here.
    /// </summary>
    public sealed class PixelRenderer
    {
        public readonly int Width, Height;
        public readonly uint[] Pixels;
        public int ClipLeft, ClipTop, ClipRight, ClipBottom; // inclusive
        public bool Additive;     // additive (glow) blending
        public long PlotCount;

        public PixelRenderer(int w, int h)
        {
            Width = w; Height = h; Pixels = new uint[w * h];
            ResetClip();
        }

        public void ResetClip() { ClipLeft = 0; ClipTop = 0; ClipRight = Width - 1; ClipBottom = Height - 1; }
        public void SetClip(int l, int t, int r, int b)
        {
            ClipLeft = Math.Max(0, l); ClipTop = Math.Max(0, t); ClipRight = Math.Min(Width - 1, r); ClipBottom = Math.Min(Height - 1, b);
        }

        public void Clear(uint color) { Array.Fill(Pixels, color); }

        public uint Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return 0;
            return Pixels[y * Width + x];
        }

        /// <summary>Raw set, still bounds-safe, ignoring clip and blend (used by fill tests).</summary>
        public void SetRaw(int x, int y, uint c)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            Pixels[y * Width + x] = c;
        }

        public void Plot(int x, int y, uint c)
        {
            if (x < ClipLeft || x > ClipRight || y < ClipTop || y > ClipBottom) return;
            PlotCount++;
            int i = y * Width + x;
            uint a = c >> 24;
            if (Additive)
            {
                uint d = Pixels[i];
                uint af = a;
                uint r = ((d >> 16) & 255) + (((c >> 16) & 255) * af >> 8);
                uint g = ((d >> 8) & 255) + (((c >> 8) & 255) * af >> 8);
                uint b = (d & 255) + ((c & 255) * af >> 8);
                if (r > 255) r = 255; if (g > 255) g = 255; if (b > 255) b = 255;
                Pixels[i] = 0xFF000000u | (r << 16) | (g << 8) | b;
            }
            else if (a >= 255) Pixels[i] = c;
            else if (a > 0)
            {
                uint d = Pixels[i];
                uint ia = 255 - a;
                uint r = (((c >> 16) & 255) * a + ((d >> 16) & 255) * ia) / 255;
                uint g = (((c >> 8) & 255) * a + ((d >> 8) & 255) * ia) / 255;
                uint b = ((c & 255) * a + (d & 255) * ia) / 255;
                Pixels[i] = 0xFF000000u | (r << 16) | (g << 8) | b;
            }
        }

        public void FillRect(int x, int y, int w, int h, uint c)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Plot(i, j, c);
        }

        /// <summary>Copy a sub-buffer onto this one with alpha (used for per-enemy scratch fills).</summary>
        public void Blit(PixelRenderer src, int dx, int dy)
        {
            for (int j = 0; j < src.Height; j++)
                for (int i = 0; i < src.Width; i++)
                {
                    uint c = src.Pixels[j * src.Width + i];
                    if ((c >> 24) != 0) Plot(dx + i, dy + j, c);
                }
        }
    }
}
