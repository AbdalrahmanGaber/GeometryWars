using System;
using System.IO;
using System.Text;
using System.Linq;
using GeometryWars.Audio;
using GeometryWars.Data;
using GeometryWars.GameEngine;
using GeometryWars.GameObjects;
using GeometryWars.UI;
using GeometryWars.MotionEngine;
using Xunit;

namespace GeometryWars.Tests
{
    // Only runs when GW_VIDEO is set: dumps 30 fps PNG frames + segments.txt for the tutorial video.
    public class VideoFrames
    {
        [Fact]
        public void DumpTutorialFrames()
        {
            string dir = Environment.GetEnvironmentVariable("GW_VIDEO"); if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            var a = new App(new SaveManager(Path.Combine(Path.GetTempPath(), "gw_v_" + Guid.NewGuid().ToString("N"))));
            var evlog = new StringBuilder(); int n = 0, tick = 0;
            foreach (var ef in SoundSynth.Effects.Concat(new[] { "music" })) File.WriteAllBytes(Path.Combine(dir, "snd_" + ef + ".wav"), SoundSynth.Generate(ef));
            a.Sound += nm0 => evlog.AppendLine(n + "|" + nm0);
            int dummyInit = 0; var seg = new StringBuilder(); float mx = 640, my = 360; bool inSeg = false; int segStart = 0;
            Action<string> Begin = name => { if (inSeg) seg.AppendLine((n - segStart).ToString()); seg.Append(name + "|"); segStart = n; inSeg = true; };
            Action<UiInput> Step = u => { u.MouseX = mx; u.MouseY = my; a.Frame(1f / 60f, u); if (tick++ % 2 == 0) { PngWriter.Save(Path.Combine(dir, "f" + (n++).ToString("D5") + ".png"), a.R.Pixels, a.R.Width, a.R.Height); } };
            Action<float> Idle = s => { for (float t = 0; t < s; t += 1f / 60f) Step(new UiInput()); };
            Action<float, float, float> MoveTo = (x, y, s) => { int k = (int)(s * 60); float sx = mx, sy = my; for (int i = 1; i <= k; i++) { mx = sx + (x - sx) * i / k; my = sy + (y - sy) * i / k; Step(new UiInput()); } };
            Action<float, float> Click = (x, y) => { MoveTo(x, y, 0.5f); var u = new UiInput { Clicked = true, MouseDown = true }; Step(u); Step(new UiInput { Released = true }); Idle(0.1f); };
            Func<Key, UiInput> KeyIn = k => { var u = new UiInput(); u.Pressed.Add(k); return u; };

            Begin("menu"); Idle(1.0f); MoveTo(640, 300, 0.8f); Step(KeyIn(Key.Down)); Idle(0.8f); Step(KeyIn(Key.Up)); Idle(0.8f);
            Step(KeyIn(Key.Enter)); Idle(0.6f); if (a.Current != a.Play) { a.Goto(a.Play); Idle(0.5f); }
            Begin("play");
            float elapsed = 0;
            for (int i = 0; i < 60 * 22; i++)
            {
                var u = new UiInput(); var g = a.Game; var p = g.Player; Enemy best = null; float bd = 1e9f;
                foreach (var e in g.Enemies.Active) { if (e.Dying) continue; float d = Vector2.Distance(e.Position, p.Position); if (d < bd) { bd = d; best = e; } }
                if (best != null) { mx = best.Position.X; my = best.Position.Y; } else { mx = 640; my = 150; }
                u.MouseDown = true; u.Game.MouseDown = true; u.Game.MouseX = mx; u.Game.MouseY = my;
                u.Game.Left = (int)(elapsed * 0.7f) % 2 == 0; u.Game.Right = !u.Game.Left; u.Game.Up = best != null && bd < 250 && p.Position.Y > 200 && ((int)elapsed % 3 == 0);
                if (best != null && bd < 220) { u.Game.Left = p.Position.X <= best.Position.X; u.Game.Right = !u.Game.Left; }
                if (p.SpecialCharge >= 100) { u.Pressed.Add(Key.Space); u.Game.SpecialPressed = true; }
                elapsed += 1f / 60f; Step(u);
            }
            Begin("pause"); Step(KeyIn(Key.Escape)); Idle(2.0f); Step(KeyIn(Key.Escape)); Idle(0.5f);
            Step(KeyIn(Key.Escape)); Idle(0.3f); Step(KeyIn(Key.Escape)); Idle(0.2f);
            a.Goto(a.Lab); Idle(0.3f);
            int[] algs = { 0, 1, 3, 6, 8, 9, 10 };
            string[] nm = { "lab_dda", "lab_bres", "lab_circle", "lab_scan", "lab_flood", "lab_clip", "lab_xform" };
            for (int k = 0; k < algs.Length; k++)
            {
                Begin(nm[k]); Click(330, 111); Click(120, 96 + algs[k] * 46 + 20); Idle(0.6f);
                if (algs[k] != 10) { Click(1128, 567); Idle(1.2f); }
                else { Idle(0.4f); Click(1128, 567); Idle(2.2f); }
                if (algs[k] == 1) { Begin("lab_compare"); Click(590, 111); Idle(3.0f); Begin("lab_info"); Click(460, 111); Idle(3.2f); Click(330, 111); }
            }
            seg.AppendLine((n - segStart).ToString());
            File.WriteAllText(Path.Combine(dir, "segments.txt"), seg.ToString()); File.WriteAllText(Path.Combine(dir, "events.txt"), evlog.ToString());
        }
    }
}
