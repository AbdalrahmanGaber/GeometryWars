using System;
using System.IO;
using GeometryWars.Data;
using GeometryWars.GameEngine;
using GeometryWars.GameObjects;
using GeometryWars.UI;
using GeometryWars.MotionEngine;
using Xunit;

namespace GeometryWars.Tests
{
    public class SnapshotTests
    {
        static string OutDir { get { var d = Environment.GetEnvironmentVariable("GW_SNAP") ?? Path.Combine(Path.GetTempPath(), "gw_snap"); Directory.CreateDirectory(d); return d; } }
        static App NewApp()
        {
            string dir = Path.Combine(Path.GetTempPath(), "gw_test_" + Guid.NewGuid().ToString("N"));
            return new App(new SaveManager(dir));
        }
        static void Snap(App a, string name) { PngWriter.Save(Path.Combine(OutDir, name + ".png"), a.R.Pixels, a.R.Width, a.R.Height); }
        static UiInput Ui(params Key[] keys) { var u = new UiInput(); u.Pressed.AddRange(keys); return u; }
        static void Run(App a, float seconds, Func<UiInput> make)
        {
            for (float t = 0; t < seconds; t += 1f / 60f) a.Frame(1f / 60f, make());
        }

        [Fact]
        public void MenuToGameplayToGameOver_Snapshots()
        {
            var a = NewApp();
            Run(a, 1.2f, () => Ui());
            Snap(a, "01_menu");
            // click PLAY via Enter
            a.Frame(1f / 60f, Ui(Key.Enter));
            Run(a, 0.6f, () => Ui());
            Assert.Same(a.Play, a.Current);
            // scripted bot: aim at nearest enemy, shoot, strafe
            var input = new UiInput();
            float elapsed = 0; int shot = 0;
            Func<UiInput> bot = () =>
            {
                var u = new UiInput();
                var g = a.Game; var p = g.Player;
                Enemy best = null; float bd = 1e9f;
                foreach (var e in g.Enemies.Active) { if (e.Dying) continue; float d = Vector2.Distance(e.Position, p.Position); if (d < bd) { bd = d; best = e; } }
                if (best != null) { u.MouseX = best.Position.X; u.MouseY = best.Position.Y; } else { u.MouseX = 640; u.MouseY = 100; }
                u.MouseDown = true; u.Game.MouseDown = true; u.Game.MouseX = u.MouseX; u.Game.MouseY = u.MouseY;
                u.Game.Left = (int)(elapsed * 0.7f) % 2 == 0; u.Game.Right = !u.Game.Left; u.Game.Up = best != null && bd < 250 && p.Position.Y > 200 && ((int)elapsed % 3 == 0);
                if (best != null && bd < 220) { u.Game.Left = p.Position.X > best.Position.X ? false : true; u.Game.Right = !u.Game.Left; }
                if (p.SpecialCharge >= 100) { u.Pressed.Add(Key.Space); u.Game.SpecialPressed = true; }
                elapsed += 1f / 60f; return u;
            };
            for (int i = 0; i < 60 * 40; i++)
            {
                a.Frame(1f / 60f, bot());
                if (i == 60 * 6) Snap(a, "02_play_early");
                if (i == 60 * 25) Snap(a, "03_play_mid");
            }
            Snap(a, "04_play_40s");
            Assert.True(a.Game.Score.Kills > 0, "bot should have killed something");
            Assert.True(a.Game.Waves.Wave >= 1);
        }

        [Fact]
        public void AllScreensRender_Snapshots()
        {
            var a = NewApp();
            Func<Screen, string, int> shot = (s, n) => { a.Goto(s); Run(a, 0.5f, () => Ui()); Snap(a, n); return 0; };
            shot(a.SettingsScr, "10_settings"); shot(a.Scores, "11_scores"); shot(a.Achv, "12_achievements"); shot(a.Help, "13_help"); shot(a.Lab, "14_lab");
        }
    }
}
