using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GeometryWars.Audio;
using GeometryWars.Data;
using GeometryWars.GameEngine;
using GeometryWars.UI;

namespace GeometryWars.Forms
{
    /// <summary>Thin platform host: forwards input to the App, presents the PixelRenderer buffer scaled with preserved aspect ratio.</summary>
    public class GameForm : Form
    {
        readonly App app;
        readonly InputManager input = new InputManager();
        readonly AudioManager audio;
        readonly Canvas canvas;
        readonly Bitmap frame;
        readonly Stopwatch clock = Stopwatch.StartNew();
        double lastTime;
        bool isFullscreen;
        Rectangle restoreBounds;
        int[] copy = new int[GameConfig.W * GameConfig.H];
        RectangleF dest;
        int frameErrors;

        sealed class Canvas : Control
        {
            public Canvas() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.OptimizedDoubleBuffer, true); BackColor = Color.Black; TabStop = false; }
            public Action<Graphics> OnDraw;
            protected override void OnPaint(PaintEventArgs e) { if (OnDraw != null) OnDraw(e.Graphics); }
            protected override bool IsInputKey(Keys keyData) { return true; }
        }

        [DllImport("user32.dll")] static extern bool PeekMessage(out NativeMessage msg, IntPtr hWnd, uint min, uint max, uint remove);
        [StructLayout(LayoutKind.Sequential)] struct NativeMessage { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public Point p; }

        public GameForm()
        {
            Text = "GEOMETRY WARS - NEON GEOMETRIC SURVIVAL";
            ClientSize = new Size(1280, 720); MinimumSize = new Size(640, 400);
            StartPosition = FormStartPosition.CenterScreen; BackColor = Color.Black; KeyPreview = true;
            frame = new Bitmap(GameConfig.W, GameConfig.H, PixelFormat.Format32bppRgb);
            canvas = new Canvas { Dock = DockStyle.Fill };
            Controls.Add(canvas);
            canvas.OnDraw = Present;
            app = new App(new SaveManager());
            audio = new AudioManager(app.Settings);
            app.Sound += audio.Play;
            canvas.MouseMove += (s, e) => { var p = ToLogical(e.Location); input.MouseMove(p.X, p.Y); };
            canvas.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) input.MouseButton(true); };
            canvas.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left) input.MouseButton(false); };
            canvas.MouseWheel += (s, e) => input.Wheel += e.Delta;
            KeyDown += (s, e) => { var k = Map(e.KeyCode); input.KeyDown(k); if (k == Key.F11) ToggleFullscreen(); e.Handled = true; e.SuppressKeyPress = true; };
            KeyUp += (s, e) => { input.KeyUp(Map(e.KeyCode)); e.Handled = true; };
            Deactivate += (s, e) => input.LoseFocus();
            FormClosing += (s, e) => { try { app.SaveNow(); audio.Dispose(); } catch { } };
            Application.Idle += OnIdle;
            Shown += (s, e) => canvas.Focus();
        }

        static Key Map(Keys k)
        {
            switch (k)
            {
                case Keys.W: return Key.W; case Keys.A: return Key.A; case Keys.S: return Key.S; case Keys.D: return Key.D;
                case Keys.Up: return Key.Up; case Keys.Down: return Key.Down; case Keys.Left: return Key.Left; case Keys.Right: return Key.Right;
                case Keys.Enter: return Key.Enter; case Keys.Escape: return Key.Escape; case Keys.Space: return Key.Space;
                case Keys.R: return Key.R; case Keys.P: return Key.P; case Keys.Tab: return Key.Tab; case Keys.F11: return Key.F11;
                case Keys.Back: return Key.Back; case Keys.Delete: return Key.Delete; case Keys.Home: return Key.Home;
                case Keys.Oemplus: case Keys.Add: return Key.Plus; case Keys.OemMinus: case Keys.Subtract: return Key.Minus;
                default: return Key.None;
            }
        }

        PointF ToLogical(Point p)
        {
            if (dest.Width < 1) return new PointF(0, 0);
            return new PointF((p.X - dest.X) * GameConfig.W / dest.Width, (p.Y - dest.Y) * GameConfig.H / dest.Height);
        }

        void ToggleFullscreen() { app.Settings.Fullscreen = !app.Settings.Fullscreen; }

        void ApplyFullscreen()
        {
            bool want = app.Settings.Fullscreen;
            if (want == isFullscreen) return;
            isFullscreen = want;
            if (want) { restoreBounds = Bounds; FormBorderStyle = FormBorderStyle.None; WindowState = FormWindowState.Normal; Bounds = System.Windows.Forms.Screen.FromControl(this).Bounds; }
            else { FormBorderStyle = FormBorderStyle.Sizable; Bounds = restoreBounds.Width > 0 ? restoreBounds : Bounds; }
        }

        void OnIdle(object sender, EventArgs e)
        {
            NativeMessage msg;
            while (!PeekMessage(out msg, IntPtr.Zero, 0, 0, 0))
            {
                if (IsDisposed) return;
                double now = clock.Elapsed.TotalSeconds;
                double dt = now - lastTime;
                if (dt < 1.0 / 62.0) { System.Threading.Thread.Sleep(1); continue; }
                lastTime = now;
                try
                {
                    app.Frame((float)dt, input.Poll());
                    ApplyFullscreen();
                    audio.UpdateMusic();
                    if (app.QuitRequested) { Close(); return; }
                }
                catch (Exception ex)
                {
                    CrashLog.Write(ex);
                    if (++frameErrors > 30) { MessageBox.Show("GEOMETRY WARS hit repeated errors.\n\n" + ex.GetType().Name + ": " + ex.Message + "\n\n" + (ex.StackTrace ?? "").Split('\n')[0].Trim() + "\n\nFull details: crash.log in %APPDATA%\\GeometryWars", "GEOMETRY WARS"); Close(); return; }
                }
                canvas.Invalidate(); canvas.Update();
            }
        }

        void Present(Graphics g)
        {
            // copy pixel buffer into the reusable Bitmap
            var px = app.R.Pixels;
            Buffer.BlockCopy(px, 0, copy, 0, px.Length * 4);
            var bd = frame.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            Marshal.Copy(copy, 0, bd.Scan0, copy.Length);
            frame.UnlockBits(bd);
            float cw = canvas.ClientSize.Width, ch = canvas.ClientSize.Height;
            float scale = Math.Min(cw / GameConfig.W, ch / GameConfig.H);
            float w = GameConfig.W * scale, h = GameConfig.H * scale;
            dest = new RectangleF((cw - w) / 2, (ch - h) / 2, w, h);
            g.Clear(Color.Black);
            g.InterpolationMode = scale >= 1f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(frame, dest, new RectangleF(0, 0, GameConfig.W, GameConfig.H), GraphicsUnit.Pixel);
        }
    }
}
