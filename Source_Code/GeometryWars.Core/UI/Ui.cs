using System;
using GeometryWars.GameEngine;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.UI
{
    /// <summary>Immediate-mode UI helper drawing into the PixelRenderer (custom styled, no WinForms controls).</summary>
    public class Ui
    {
        public PixelRenderer R; public ShapeDrawer D; public UiInput In = new UiInput();
        public int Focus; int idCounter, lastCount; public float Time;
        float lastMx, lastMy; public bool MouseMoved;
        public bool NavEnabled = true;
        public const uint Panel = 0xFF0B0D1A, PanelEdge = 0xFF26305A;

        public void Begin(UiInput input, float dt)
        {
            In = input; Time += dt; idCounter = 0;
            MouseMoved = Math.Abs(input.MouseX - lastMx) > 0.5f || Math.Abs(input.MouseY - lastMy) > 0.5f;
            lastMx = input.MouseX; lastMy = input.MouseY;
            if (NavEnabled && lastCount > 0)
            {
                if (input.Has(Key.Down)) Focus = (Focus + 1) % lastCount;
                if (input.Has(Key.Up)) Focus = (Focus - 1 + lastCount) % lastCount;
            }
        }
        public void End() { lastCount = idCounter; if (Focus >= lastCount) Focus = 0; }
        public void ResetFocus() { Focus = 0; }
        public bool Hit(int x, int y, int w, int h) { return In.MouseX >= x && In.MouseX < x + w && In.MouseY >= y && In.MouseY < y + h; }

        public void Box(int x, int y, int w, int h, uint fill, uint edge)
        {
            R.FillRect(x, y, w, h, fill);
            D.Line(x, y, x + w - 1, y, edge, LineAlgorithm.Bresenham); D.Line(x, y + h - 1, x + w - 1, y + h - 1, edge, LineAlgorithm.Bresenham);
            D.Line(x, y, x, y + h - 1, edge, LineAlgorithm.Bresenham); D.Line(x + w - 1, y, x + w - 1, y + h - 1, edge, LineAlgorithm.Bresenham);
        }

        public bool Button(int x, int y, int w, int h, string text, uint accent = Colors.Cyan, int scale = 3)
        {
            int id = idCounter++;
            bool hover = Hit(x, y, w, h);
            if (hover && MouseMoved) Focus = id;
            bool sel = Focus == id;
            float pulse = sel ? 0.75f + 0.25f * (float)Math.Sin(Time * 6) : 0f;
            uint edge = sel ? Colors.Lerp(accent, Colors.White, pulse * 0.4f) : 0xFF2A3466;
            uint fill = sel ? Colors.Argb(255, Colors.Scale(accent, 0.18 + 0.06 * pulse)) : 0xFF0C0F20;
            int off = sel ? 6 : 0;
            Box(x, y, w, h, fill, edge);
            if (sel) { R.FillRect(x, y, 4, h, accent); }
            uint tc = sel ? Colors.White : 0xFFB8C0E0;
            int ty = y + (h - 7 * scale) / 2;
            BitmapFont.Draw(R, text, x + 22 + off, ty, scale, tc);
            return (hover && In.Clicked) || (sel && (In.Has(Key.Enter) || In.Has(Key.Space)));
        }

        /// <summary>Settings row with value and left/right arrows. Returns -1/0/+1.</summary>
        public int Option(int x, int y, int w, string label, string value, float bar = -1)
        {
            int id = idCounter++;
            int h = 40;
            bool hover = Hit(x, y, w, h);
            if (hover && MouseMoved) Focus = id;
            bool sel = Focus == id;
            Box(x, y, w, h, sel ? 0xFF11183A : 0xFF0A0C1C, sel ? Colors.Cyan : 0xFF222B55);
            BitmapFont.Draw(R, label, x + 16, y + 12, 2, sel ? Colors.White : 0xFFB8C0E0);
            int vx = x + w - 330;
            int delta = 0;
            if (bar >= 0)
            {
                R.FillRect(vx + 30, y + 14, 200, 12, 0xFF1A2040);
                R.FillRect(vx + 30, y + 14, (int)(200 * bar), 12, Colors.Cyan);
                BitmapFont.DrawRight(R, value, x + w - 12, y + 12, 2, Colors.White);
            }
            else BitmapFont.DrawCentered(R, value, vx + 150, y + 12, 2, Colors.Cyan);
            uint ac = sel ? Colors.White : Colors.Gray;
            BitmapFont.Draw(R, "<", vx, y + 12, 2, ac);
            BitmapFont.Draw(R, ">", bar >= 0 ? vx + 240 : vx + 296, y + 12, 2, ac);
            if (hover && In.Clicked)
            {
                if (In.MouseX < vx + 40) delta = -1;
                else if (In.MouseX > (bar >= 0 ? vx + 236 : vx + 280) && In.MouseX < x + w - (bar >= 0 ? 80 : 0)) delta = 1;
                else if (bar >= 0 && In.MouseX >= vx + 30 && In.MouseX <= vx + 230) delta = In.MouseX > vx + 30 + 200 * bar ? 1 : -1;
                else delta = 1;
            }
            if (sel) { if (In.Has(Key.Left)) delta = -1; if (In.Has(Key.Right) || In.Has(Key.Enter)) delta = 1; }
            return delta;
        }

        public static string Time2(float s) { int m = (int)(s / 60); int sec = (int)(s % 60); return m.ToString("00") + ":" + sec.ToString("00"); }

        public void Bar(int x, int y, int w, int h, float frac, uint color, uint back = 0xFF171B33)
        {
            if (frac < 0) frac = 0; if (frac > 1) frac = 1;
            R.FillRect(x, y, w, h, back);
            R.FillRect(x, y, (int)(w * frac), h, color);
            bool add = R.Additive; R.Additive = true;
            R.FillRect(x, y, (int)(w * frac), Math.Max(1, h / 3), 0x30FFFFFF);
            R.Additive = add;
            D.Line(x, y, x + w, y, 0xFF3A4580, LineAlgorithm.Bresenham); D.Line(x, y + h, x + w, y + h, 0xFF3A4580, LineAlgorithm.Bresenham);
            D.Line(x, y, x, y + h, 0xFF3A4580, LineAlgorithm.Bresenham); D.Line(x + w, y, x + w, y + h, 0xFF3A4580, LineAlgorithm.Bresenham);
        }
    }
}
