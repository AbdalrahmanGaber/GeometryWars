using System;
using GeometryWars.GameEngine;
using GeometryWars.GameObjects;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.UI
{
    public static class HUD
    {
        public static void Draw(App app, GameManager g, long highScore)
        {
            var r = app.R; var ui = app.Ui; var p = g.Player;
            r.ResetClip(); r.Additive = false;
            r.FillRect(0, 0, GameConfig.W, 80, 0xFF07080F);
            app.D.NeonLine(0, 80, GameConfig.W, 80, 0xFF1F6FFF);
            // health
            BitmapFont.Draw(r, "HEALTH", 30, 10, 2, Colors.Gray);
            float hf = p.Health / p.MaxHealth;
            ui.Bar(30, 32, 250, 20, hf, hf > 0.35f ? Colors.Green : Colors.Red);
            BitmapFont.Draw(r, ((int)Math.Ceiling(p.Health)) + "/" + (int)p.MaxHealth, 36, 36, 1, Colors.White);
            if (p.HasShield) BitmapFont.Draw(r, "SHIELD " + (int)Math.Ceiling(p.ShieldTime) + "S", 30, 58, 1, Colors.Cyan);
            // score
            BitmapFont.Draw(r, "SCORE", 320, 10, 2, Colors.Gray);
            BitmapFont.Draw(r, g.Score.Score.ToString(), 320, 30, 4, Colors.White);
            BitmapFont.Draw(r, "BEST " + Math.Max(highScore, g.Score.Score), 320, 62, 1, Colors.Gray);
            // wave and time
            BitmapFont.Draw(r, "WAVE", 560, 10, 2, Colors.Gray);
            BitmapFont.Draw(r, g.Waves.Wave.ToString(), 560, 30, 4, Colors.Orange);
            BitmapFont.Draw(r, "TIME " + Ui.Time2(g.Time), 560, 62, 1, Colors.Gray);
            // combo
            BitmapFont.Draw(r, "COMBO", 690, 10, 2, Colors.Gray);
            BitmapFont.Draw(r, "x" + g.Score.Multiplier, 690, 30, 4, g.Score.Multiplier > 1 ? Colors.Yellow : Colors.White);
            BitmapFont.Draw(r, g.Score.Combo + " KILLS", 770, 36, 2, Colors.Gray);
            if (g.Score.Combo > 0) ui.Bar(690, 62, 160, 6, g.Score.ComboTimer / ScoreManager.ComboWindow, Colors.Yellow);
            // weapon + special
            BitmapFont.Draw(r, "WEAPON", 900, 10, 2, Colors.Gray);
            BitmapFont.Draw(r, p.WeaponName, 900, 30, 2, Colors.Cyan);
            BitmapFont.Draw(r, p.SpecialCharge >= 100 ? "SPECIAL READY [SPACE]" : "SPECIAL", 900, 50, 1, p.SpecialCharge >= 100 ? Colors.Magenta : Colors.Gray);
            ui.Bar(900, 62, 200, 8, p.SpecialCharge / 100f, Colors.Magenta);
            if (app.Save.Data.Settings.ShowFps) BitmapFont.DrawRight(r, "FPS " + (int)app.Loop.Fps, GameConfig.W - 20, 10, 2, Colors.Green);
            BitmapFont.DrawRight(r, "ESC PAUSE", GameConfig.W - 20, 60, 1, Colors.Gray);

            // active power-ups (bottom-left of arena)
            int px = GameConfig.ArenaL + 10, py = GameConfig.ArenaB - 22;
            DrawTimer(app, ref px, py, "RAPID", p.RapidTime, PowerUpManager.RapidDuration, Colors.Yellow);
            DrawTimer(app, ref px, py, "MULTI", p.MultiTime, PowerUpManager.MultiDuration, Colors.Purple);
            DrawTimer(app, ref px, py, "DMG x2", p.DamageTime, PowerUpManager.DamageDuration, Colors.Orange);
            DrawTimer(app, ref px, py, "SHIELD", p.ShieldTime, PowerUpManager.ShieldDuration, Colors.Cyan);

            // boss bar
            foreach (var e in g.Enemies.Active)
                if (e.Type == EnemyType.Boss && !e.Dying)
                {
                    int bw = 640, bx = (GameConfig.W - bw) / 2;
                    BitmapFont.DrawCentered(r, "BOSS", GameConfig.W / 2, 92, 2, Colors.Red);
                    ui.Bar(bx, 112, bw, 12, e.Health / e.MaxHealth, Colors.Red);
                }

            // floating texts
            foreach (var t in g.Texts)
            {
                float f = t.Life / t.MaxLife;
                BitmapFont.DrawCentered(r, t.Text, (int)t.Pos.X, (int)t.Pos.Y, (int)t.Scale, Colors.WithAlpha(t.Color, Math.Min(1f, f * 2)));
            }
            // banner
            if (g.BannerTime > 0)
            {
                float k = Math.Min(1f, (2.4f - g.BannerTime) / 0.35f);
                float a = Math.Min(1f, g.BannerTime / 0.6f);
                int sc = (int)Math.Max(3, 8 * MotionEngine.EasingFunctions.EaseOutBack(k));
                uint c = Colors.WithAlpha(Colors.White, a);
                BitmapFont.DrawGlowCentered(r, g.Banner, GameConfig.W / 2, 290, sc, Colors.WithAlpha(Colors.Cyan, a));
                if (!string.IsNullOrEmpty(g.BannerSub)) BitmapFont.DrawCentered(r, g.BannerSub, GameConfig.W / 2, 290 + sc * 9 + 10, 3, Colors.WithAlpha(g.BannerSub.StartsWith("WARN") ? Colors.Red : Colors.Yellow, a));
            }
        }

        static void DrawTimer(App app, ref int x, int y, string label, float t, float dur, uint color)
        {
            if (t <= 0) return;
            BitmapFont.Draw(app.R, label, x, y - 9, 1, color);
            app.Ui.Bar(x, y, 90, 6, t / dur, color);
            x += 110;
        }
    }
}
