using System;
using System.Collections.Generic;
using System.Linq;
using GeometryWars.GameEngine;
using GeometryWars.GraphicsEngine;
using GeometryWars.Lab;
using GeometryWars.Transformations;

namespace GeometryWars.UI
{
    /// <summary>Academic Graphics Lab: independent of the game state. Pixel-grid view of every algorithm, parameter steppers, drag handles, info panel, comparison and matrix view.</summary>
    public class GraphicsLabScreen : Screen
    {
        enum Tab { Demo, Info, Compare }
        readonly LabModel m = new LabModel();
        Tab tab = Tab.Demo;
        LabHandle drag; bool dirty;
        float repeat; int repeatDir; LabParam repeatParam;
        const int CX = 270, CY = 136, CELL = 12;
        static readonly LabAlgo[] order = { LabAlgo.DDA, LabAlgo.BresenhamLine, LabAlgo.MidpointLine, LabAlgo.MidpointCircle, LabAlgo.BresenhamCircle, LabAlgo.MidpointEllipse, LabAlgo.ScanlineFill, LabAlgo.BoundaryFill, LabAlgo.FloodFill, LabAlgo.CohenSutherland, LabAlgo.Transformations };
        static readonly string[] names = { "DDA LINE", "BRESENHAM LINE", "MIDPOINT LINE", "MIDPOINT CIRCLE", "BRESENHAM CIRCLE", "MIDPOINT ELLIPSE", "SCANLINE FILL", "BOUNDARY FILL", "FLOOD FILL", "COHEN-SUTHERLAND", "TRANSFORMATIONS" };

        public override void OnEnter() { m.Run(); tab = Tab.Demo; }

        public override void Frame(float dt, UiInput input)
        {
            MenuRenderer.Background(app, app.Time * 0.3f);
            var r = app.R; var ui = app.Ui;
            r.FillRect(0, 0, GameConfig.W, 86, 0xFF07080F);
            BitmapFont.DrawGlow(r, "GRAPHICS LAB", 20, 18, 4, Colors.Cyan);
            BitmapFont.Draw(r, "ALGORITHM DEMONSTRATION - INDEPENDENT OF THE GAME", 20, 56, 1, Colors.Gray);
            app.D.NeonLine(0, 86, GameConfig.W, 86, 0xFF1F6FFF);
            m.Update(dt);

            // algorithm list
            for (int i = 0; i < order.Length; i++)
            {
                if (order[i] == m.Algo) app.R.FillRect(246, 96 + i * 46 + 4, 8, 32, Colors.Green);   // active-algorithm marker
                if (ui.Button(10, 96 + i * 46, 250, 40, names[i], order[i] == m.Algo ? Colors.Green : Colors.Cyan, 2))
                { if (order[i] != m.Algo) { m.Select(order[i]); if (m.Family == LabFamily.Transform) m.BuildTransform(1); } }
            }
            // tabs
            string[] tn = { "DEMO", "INFO", "COMPARE" };
            for (int i = 0; i < 3; i++)
            {
                int x = CX + i * 130; bool on = (int)tab == i;
                bool hov = ui.Hit(x, 96, 124, 30);
                ui.Box(x, 96, 124, 30, on ? 0xFF11304A : 0xFF0A0C1C, on ? Colors.Cyan : 0xFF2A3466);
                BitmapFont.DrawCentered(r, tn[i], x + 62, 104, 2, on ? Colors.White : Colors.Gray);
                if (hov && input.Clicked) tab = (Tab)i;
            }
            if (input.Has(Key.Tab)) tab = (Tab)(((int)tab + 1) % 3);
            if (ui.Button(1010, 96, 250, 34, "BACK TO MENU", Colors.Red, 2) || input.Has(Key.Escape)) { app.Goto(app.Menu); }

            if (tab == Tab.Info) DrawInfo();
            else
            {
                if (tab == Tab.Demo) { if (m.Family == LabFamily.Transform) DrawTransform(input); else DrawDemo(input); }
                else DrawCompare();
                DrawParams(input, dt);
            }
            // leave drag handling when not dragging in demo
            if (!input.MouseDown) { drag = null; if (dirty) { m.Run(); dirty = false; } }
        }

        // ------------------------------------------------------------------ grid helpers
        void DrawGrid(int ox, int oy, int cell, uint[] cells, LabResult diffAgainst = null)
        {
            var r = app.R;
            r.FillRect(ox, oy, LabModel.GW * cell, LabModel.GH * cell, 0xFF05060C);
            for (int y = 0; y < LabModel.GH; y++)
                for (int x = 0; x < LabModel.GW; x++)
                {
                    uint c = cells[y * LabModel.GW + x];
                    if (c != 0) r.FillRect(ox + x * cell, oy + y * cell, cell - (cell > 6 ? 1 : 0), cell - (cell > 6 ? 1 : 0), c);
                }
            if (cell >= 8)
            {
                uint g = 0xFF12162B;
                for (int x = 0; x <= LabModel.GW; x++) r.FillRect(ox + x * cell, oy, 1, LabModel.GH * cell, x % 8 == 0 ? 0xFF1E2548 : g);
                for (int y = 0; y <= LabModel.GH; y++) r.FillRect(ox, oy + y * cell, LabModel.GW * cell, 1, y % 8 == 0 ? 0xFF1E2548 : g);
            }
            app.Ui.Box(ox, oy, LabModel.GW * cell, LabModel.GH * cell, 0, 0xFF2A3466);
        }
        int Sx(int cx) { return CX + cx * CELL + CELL / 2; }
        int Sy(int cy) { return CY + cy * CELL + CELL / 2; }

        void DrawHandles(UiInput input)
        {
            var hs = m.Handles(); var r = app.R;
            bool inCanvas = input.MouseX >= CX && input.MouseX < CX + LabModel.GW * CELL && input.MouseY >= CY && input.MouseY < CY + LabModel.GH * CELL;
            if (input.Clicked && inCanvas)
            {
                LabHandle best = null; double bd = 22 * 22;
                foreach (var h in hs) { double d = Math.Pow(input.MouseX - Sx(h.X), 2) + Math.Pow(input.MouseY - Sy(h.Y), 2); if (d < bd) { bd = d; best = h; } }
                drag = best;
            }
            if (drag != null && input.MouseDown)
            {
                int gx = (int)((input.MouseX - CX) / CELL), gy = (int)((input.MouseY - CY) / CELL);
                gx = Math.Max(0, Math.Min(LabModel.GW - 1, gx)); gy = Math.Max(0, Math.Min(LabModel.GH - 1, gy));
                if (gx != drag.X || gy != drag.Y) { drag.Set(gx, gy); m.Run(false); dirty = true; hs = m.Handles(); }
            }
            foreach (var h in hs)
            {
                int x = Sx(h.X), y = Sy(h.Y);
                app.D.Circle(x, y, 7, Colors.White, CircleAlgorithm.Midpoint);
                BitmapFont.Draw(r, h.Name, x + 9, y - 14, 1, Colors.White);
            }
        }

        // ------------------------------------------------------------------ demo view
        void DrawDemo(UiInput input)
        {
            var r = app.R; var res = m.Result;
            DrawGrid(CX, CY, CELL, res.Cells);
            if (m.Family == LabFamily.Clip)
            {
                var ps = m.Params; int xmin = Math.Min(ps[4].Value, ps[6].Value), xmax = Math.Max(ps[4].Value, ps[6].Value), ymin = Math.Min(ps[5].Value, ps[7].Value), ymax = Math.Max(ps[5].Value, ps[7].Value);
                int x0 = CX + xmin * CELL, y0 = CY + ymin * CELL, x1 = CX + (xmax + 1) * CELL, y1 = CY + (ymax + 1) * CELL;
                app.D.NeonLine(x0, y0, x1, y0, Colors.Yellow); app.D.NeonLine(x1, y0, x1, y1, Colors.Yellow); app.D.NeonLine(x1, y1, x0, y1, Colors.Yellow); app.D.NeonLine(x0, y1, x0, y0, Colors.Yellow);
            }
            DrawHandles(input);
            // readout panel
            int px = 955, py = 136;
            app.Ui.Box(px, py, 315, 396, 0xFF0B0D1A, 0xFF26305A);
            var ai = LabInfo.All[m.Algo];
            BitmapFont.Draw(r, names[Array.IndexOf(order, m.Algo)], px + 10, py + 8, 2, Colors.Cyan);
            int y = py + 34;
            y = Wrap(r, res.Info, px + 10, y, 51, 1, 0xFFD0D6F0);
            BitmapFont.Draw(r, "PIXELS GENERATED " + res.Count, px + 10, y + 4, 1, Colors.Green); y += 16;
            BitmapFont.Draw(r, res.Micros >= 0 ? "TIME " + res.Micros.ToString("0.00") + " US/CALL (MEDIAN)" : "TIME - PRESS RUN", px + 10, y, 1, Colors.Yellow); y += 12;
            BitmapFont.Draw(r, "DEPENDS ON THIS PC AND RUNTIME", px + 10, y, 1, Colors.Gray); y += 18;
            BitmapFont.Draw(r, "INTERMEDIATE STEPS", px + 10, y, 1, Colors.Magenta); y += 12;
            int max = (py + 396 - y - 6) / 10;
            for (int i = 0; i < res.Trace.Count && i < max; i++) { BitmapFont.Draw(r, Clip(res.Trace[i], 51), px + 10, y, 1, 0xFFB8C0E0); y += 10; }
            BitmapFont.Draw(r, "DRAG THE WHITE HANDLES ON THE GRID", CX, CY + LabModel.GH * CELL + 4, 1, Colors.Gray);
        }

        static string Clip(string s, int n) { return s.Length <= n ? s : s.Substring(0, n); }
        int Wrap(PixelRenderer r, IEnumerable<string> lines, int x, int y, int cols, int scale, uint color)
        {
            foreach (var line in lines)
                foreach (var l in WrapText(line, cols)) { BitmapFont.Draw(r, l, x, y, scale, color); y += 8 * scale + 2; }
            return y;
        }
        public static List<string> WrapText(string text, int cols)
        {
            var res = new List<string>(); var words = text.Split(' '); string cur = "";
            foreach (var w in words)
            {
                if (cur.Length + w.Length + 1 > cols && cur.Length > 0) { res.Add(cur); cur = w; }
                else cur = cur.Length == 0 ? w : cur + " " + w;
            }
            if (cur.Length > 0) res.Add(cur); return res;
        }

        // ------------------------------------------------------------------ transformations view
        void DrawTransform(UiInput input)
        {
            var r = app.R; var tv = m.Transform; if (tv == null) { m.BuildTransform(1); tv = m.Transform; }
            DrawGrid(CX, CY, CELL, new uint[LabModel.GW * LabModel.GH]);
            // axes through the grid origin (0,0 top-left) + pivot
            Func<PointD, PointD> S = p => new PointD(CX + p.X * CELL, CY + p.Y * CELL);
            Action<PointD[], uint> poly = (pts, c) => { var sp = pts.Select(S).ToArray(); app.D.PolygonOutline(sp, c, true); };
            r.SetClip(CX + 1, CY + 1, CX + LabModel.GW * CELL - 1, CY + LabModel.GH * CELL - 1);
            poly(tv.Original, Colors.Cyan); poly(tv.Transformed, Colors.Orange);
            var pv = S(tv.Pivot); app.D.Line(pv.X - 8, pv.Y, pv.X + 8, pv.Y, Colors.Magenta); app.D.Line(pv.X, pv.Y - 8, pv.X, pv.Y + 8, Colors.Magenta);
            r.ResetClip();
            DrawHandles(input);
            BitmapFont.Draw(r, "ORIGINAL", CX + 6, CY + 6, 1, Colors.Cyan); BitmapFont.Draw(r, "TRANSFORMED", CX + 6, CY + 18, 1, Colors.Orange);
            int px = 955, py = 136;
            app.Ui.Box(px, py, 315, 396, 0xFF0B0D1A, 0xFF26305A);
            BitmapFont.Draw(r, "COMBINED MATRIX", px + 10, py + 8, 2, Colors.Cyan);
            int y = py + 30;
            foreach (var row in tv.Combined.ToText().Split('\n')) { if (row.Length == 0) continue; BitmapFont.Draw(r, row, px + 10, y, 1, Colors.White); y += 11; }
            y += 6; BitmapFont.Draw(r, "ORDER OF OPERATIONS", px + 10, y, 1, Colors.Magenta); y += 12;
            foreach (var s in tv.Steps) { BitmapFont.Draw(r, Clip(s, 51), px + 10, y, 1, 0xFFB8C0E0); y += 10; }
            y += 6; BitmapFont.Draw(r, "VERTICES (ORIGINAL -> RESULT)", px + 10, y, 1, Colors.Magenta); y += 12;
            for (int i = 0; i < tv.Original.Length && y < py + 390; i++)
            { BitmapFont.Draw(r, "(" + tv.Original[i].X.ToString("0.0") + "," + tv.Original[i].Y.ToString("0.0") + ") -> (" + tv.Transformed[i].X.ToString("0.0") + "," + tv.Transformed[i].Y.ToString("0.0") + ")", px + 10, y, 1, 0xFFD0D6F0); y += 10; }
            // matrices strip below the canvas handled by params area
        }

        // ------------------------------------------------------------------ compare view
        void DrawCompare()
        {
            var r = app.R; var list = m.Compare;
            if (list.Count < 2)
            {
                BitmapFont.DrawCentered(r, "NO SIDE-BY-SIDE COMPARISON FOR THIS ALGORITHM", 770, 300, 2, Colors.Gray);
                BitmapFont.DrawCentered(r, "TRY LINES, CIRCLES OR FILLS", 770, 330, 2, Colors.Gray);
                return;
            }
            int n = list.Count; int cell = n == 2 ? 8 : 5; int w = LabModel.GW * cell, gap = 14;
            int x = CX;
            for (int i = 0; i < n; i++)
            {
                var res = list[i];
                var cells = (uint[])res.Cells.Clone();
                if (i > 0) for (int k = 0; k < cells.Length; k++) if ((cells[k] != 0) != (list[0].Cells[k] != 0)) cells[k] = Colors.Red;
                BitmapFont.Draw(r, names[Array.IndexOf(order, res.Algo)], x, CY, 1, Colors.Cyan);
                DrawGrid(x, CY + 12, cell, cells);
                x += w + gap;
            }
            int ty = CY + 12 + LabModel.GH * cell + 10;
            string[] heads = { "ALGORITHM", "PIXELS", "TIME US", "DIFF VS 1ST", "MAX ERR", "MEAN ERR" };
            int[] cx = { 0, 250, 340, 440, 560, 650 };
            for (int c = 0; c < heads.Length; c++) BitmapFont.Draw(r, heads[c], CX + cx[c], ty, 1, Colors.Magenta);
            for (int i = 0; i < n; i++)
            {
                var res = list[i]; int y = ty + 14 + i * 14;
                BitmapFont.Draw(r, names[Array.IndexOf(order, res.Algo)], CX, y, 1, Colors.White);
                BitmapFont.Draw(r, res.Count.ToString(), CX + cx[1], y, 1, Colors.White);
                BitmapFont.Draw(r, res.Micros >= 0 ? res.Micros.ToString("0.00") : "-", CX + cx[2], y, 1, Colors.Yellow);
                BitmapFont.Draw(r, i == 0 ? "-" : LabModel.Diff(list[0], res).ToString(), CX + cx[3], y, 1, Colors.White);
                BitmapFont.Draw(r, res.MaxDev >= 0 ? res.MaxDev.ToString("0.000") : "-", CX + cx[4], y, 1, Colors.White);
                BitmapFont.Draw(r, res.MeanDev >= 0 ? res.MeanDev.ToString("0.000") : "-", CX + cx[5], y, 1, Colors.White);
            }
            int ny = ty + 14 + n * 14 + 4;
            bool same = n > 1 && list.Skip(1).All(q => LabModel.Diff(list[0], q) == 0);
            BitmapFont.Draw(r, same ? "RESULT: ALL ALGORITHMS PRODUCE THE SAME PIXELS FOR THESE INPUTS" : "RESULT: PIXELS DIFFER, RED CELLS MARK THE DIFFERENCE FROM THE FIRST", CX, ny, 1, same ? Colors.Green : Colors.Orange);
            BitmapFont.Draw(r, "TIMES: MEDIAN OF 5 RUNS OF N CALLS, MICROSECONDS PER CALL. DEPENDS ON HARDWARE AND RUNTIME.", CX, ny + 12, 1, Colors.Gray);
        }

        // ------------------------------------------------------------------ info view
        void DrawInfo()
        {
            var r = app.R; var ai = LabInfo.All[m.Algo];
            app.Ui.Box(CX, 136, 1000, 570, 0xFF0B0D1A, 0xFF26305A);
            BitmapFont.Draw(r, ai.Name, CX + 14, 146, 2, Colors.Cyan);
            string[,] sec = { { "MATHEMATICAL PRINCIPLE", ai.Principle }, { "HOW IT WORKS", ai.HowItWorks }, { "DECISION PARAMETERS", ai.Decision }, { "TIME COMPLEXITY", ai.Complexity }, { "ADVANTAGES", ai.Advantages }, { "DISADVANTAGES", ai.Disadvantages }, { "PRACTICAL USE IN THE GAME", ai.GameUse } };
            int y = 176;
            for (int i = 0; i < 7; i++)
            {
                BitmapFont.Draw(r, sec[i, 0], CX + 14, y, 1, Colors.Magenta); y += 12;
                foreach (var l in WrapText(sec[i, 1], 80)) { BitmapFont.Draw(r, l, CX + 14, y, 2, 0xFFD8DEF5, 1); y += 17; }
                y += 8;
            }
        }

        // ------------------------------------------------------------------ parameters
        void DrawParams(UiInput input, float dt)
        {
            var r = app.R; var ps = m.Params;
            int top = 552, colW = 245, rowH = 34;
            app.Ui.Box(CX - 4, top - 6, 1000, 170, 0xFF090B18, 0xFF1E2548);
            for (int i = 0; i < ps.Count; i++)
            {
                int col = i / 4, row = i % 4;
                int x = CX + col * colW, y = top + row * rowH;
                var p = ps[i];
                BitmapFont.Draw(r, p.Name, x + 4, y + 4, 1, Colors.Gray);
                int bx = x + 4, by = y + 15;
                bool hl = input.MouseX >= bx && input.MouseX < bx + 22 && input.MouseY >= by && input.MouseY < by + 16;
                bool hr = input.MouseX >= bx + 150 && input.MouseX < bx + 172 && input.MouseY >= by && input.MouseY < by + 16;
                app.Ui.Box(bx, by, 22, 16, hl ? 0xFF204060 : 0xFF11152A, 0xFF3A4580); BitmapFont.DrawCentered(r, "-", bx + 11, by + 4, 1, Colors.White);
                app.Ui.Box(bx + 150, by, 22, 16, hr ? 0xFF204060 : 0xFF11152A, 0xFF3A4580); BitmapFont.DrawCentered(r, "+", bx + 161, by + 4, 1, Colors.White);
                uint vc = p.Labels != null ? LabModel.Palette[Math.Min(7, p.Value)] : Colors.White;
                if (p.Labels != null && p.Name == "BOUNDARY" || p.Name == "FILL") vc = LabModel.Palette[Math.Min(7, p.Value)];
                else if (p.Labels != null) vc = Colors.White;
                BitmapFont.DrawCentered(r, p.Text, bx + 86, by + 4, 1, vc);
                int dir = 0;
                if (input.Clicked && hl) dir = -1; if (input.Clicked && hr) dir = 1;
                if (input.MouseDown && (hl || hr) && repeatParam == p) { repeat += dt; if (repeat > 0.4f) { repeat -= 0.07f; dir = repeatDir; } }
                if (input.Clicked && (hl || hr)) { repeatParam = p; repeatDir = hl ? -1 : 1; repeat = 0; }
                if (dir != 0) { p.Change(dir); m.ParamChanged(p); }
            }
            // action buttons
            int bx0 = CX + 3 * colW + 8;
            if (ui_Button(bx0 - 0, top, 230, 30, "RUN")) { m.Run(true); if (m.Family == LabFamily.Transform) m.BuildTransform(1); }
            if (ui_Button(bx0, top + 36, 112, 30, "RESET")) { m.Reset(); if (m.Family == LabFamily.Transform) m.BuildTransform(1); }
            if (ui_Button(bx0 + 118, top + 36, 112, 30, "CLEAR")) { m.ClearFamily(); }
            if (m.Family == LabFamily.Transform) { if (ui_Button(bx0, top + 72, 230, 30, "ANIMATE")) { m.StartAnimation(); } }
            else BitmapFont.Draw(r, "TAB SWITCHES VIEW", bx0, top + 82, 1, Colors.Gray);
        }

        bool ui_Button(int x, int y, int w, int h, string t)
        {
            var ui = app.Ui; var r = app.R;
            bool hov = ui.Hit(x, y, w, h);
            ui.Box(x, y, w, h, hov ? 0xFF14405A : 0xFF0C1226, hov ? Colors.Cyan : 0xFF2A3466);
            BitmapFont.DrawCentered(r, t, x + w / 2, y + (h - 14) / 2, 2, hov ? Colors.White : 0xFFB8C0E0);
            return hov && ui.In.Clicked;
        }
    }
}
