using System;
using System.Linq;
using GeometryWars.Data;
using GeometryWars.GameEngine;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.UI
{
    public class MainMenuScreen : Screen
    {
        float t;
        public override void Frame(float dt, UiInput input)
        {
            t += dt;
            MenuRenderer.Background(app, t);
            var r = app.R;
            int cx = GameConfig.W / 2;
            float pop = MotionEngine.EasingFunctions.EaseOutBack(Math.Min(1f, t / 0.8f));
            BitmapFont.DrawGlowCentered(r, "GEOMETRY WARS", cx, 50, (int)Math.Max(4, 9 * pop), Colors.Cyan, 2);
            BitmapFont.DrawCentered(r, "NEON GEOMETRIC SURVIVAL", cx, 140, 3, Colors.Magenta, 2);
            app.D.NeonLine(cx - 330, 175, cx + 330, 175, Colors.Purple);
            string[] items = { "PLAY", "HOW TO PLAY", "GRAPHICS LAB", "HIGH SCORES", "SETTINGS", "ACHIEVEMENTS", "EXIT" };
            int bx = cx - 190, by = 205;
            for (int i = 0; i < items.Length; i++)
            {
                int slide = (int)(Math.Max(0, 1 - Math.Max(0, t - i * 0.06f) / 0.3f) * 200);
                if (app.Ui.Button(bx - slide, by + i * 62, 380, 52, items[i], i == 6 ? Colors.Red : Colors.Cyan))
                {
                    app.PlaySound("click");
                    switch (i)
                    {
                        case 0: app.Play.NewGame = true; app.Goto(app.Play); break;
                        case 1: app.Goto(app.Help); break;
                        case 2: app.Goto(app.Lab); break;
                        case 3: app.Goto(app.Scores); break;
                        case 4: app.ReturnTo = app.Menu; app.Goto(app.SettingsScr); break;
                        case 5: app.Goto(app.Achv); break;
                        default: app.SaveNow(); app.QuitRequested = true; break;
                    }
                }
            }
            BitmapFont.DrawCentered(r, "HIGHEST SCORE " + app.Save.Data.HighScores.Highest, cx, 660, 2, Colors.Gray);
            BitmapFont.DrawCentered(r, "UP/DOWN + ENTER OR MOUSE", cx, 690, 1, Colors.Gray);
            BitmapFont.DrawMixed(r, "Developed by 0x\u039BBD\u00D8_", GameConfig.W - 20 - BitmapFont.Measure("Developed by 0x\u039BBD\u00D8_", 2), 686, 2, Colors.Cyan);
        }
        public override void OnEnter() { t = 0; }
    }

    public class GameScreen : Screen
    {
        public bool NewGame = true;
        enum Mode { Playing, Paused, Over }
        Mode mode;
        int rank; bool newBest; long bestBefore; int lastKills; int lastPopups;
        public override void OnEnter()
        {
            if (NewGame || app.Game == null)
            {
                app.Game = new GameManager(app.Settings, Environment.TickCount);
                app.Game.Sound += app.PlaySound;
                app.Loop.Game = app.Game;
                mode = Mode.Playing; rank = 0; lastKills = 0; bestBefore = app.Save.Data.HighScores.Highest;
                NewGame = false;
            }
            else app.Game.ApplySettings();
        }
        void Restart()
        {
            app.Game.Restart(); mode = Mode.Playing; rank = 0; lastKills = 0; bestBefore = app.Save.Data.HighScores.Highest; app.Loop.Motion.Reset();
        }
        public override void Frame(float dt, UiInput input)
        {
            var g = app.Game;
            if (mode == Mode.Playing)
            {
                if (input.Has(Key.Escape) || input.Has(Key.P)) { g.Pause(); mode = Mode.Paused; app.Ui.ResetFocus(); }
                else
                {
                    app.Loop.Frame(dt, input.Game);
                    Achievements(g);
                    if (g.State == GameState.GameOver) { mode = Mode.Over; OnGameOver(g); app.Ui.ResetFocus(); }
                }
            }
            else if (mode == Mode.Paused)
            {
                if (input.Has(Key.Escape) || input.Has(Key.P)) { g.Resume(); mode = Mode.Playing; }
                if (input.Has(Key.R)) Restart();
            }
            else if (input.Has(Key.R)) Restart();
            var d = app.D;
            g.Render(d);
            HUD.Draw(app, g, bestBefore);
            if (mode == Mode.Paused) DrawPause();
            else if (mode == Mode.Over) DrawGameOver(g);
        }

        void Achievements(GameManager g)
        {
            var a = app.Save.Data.Achievements;
            int dk = g.Score.Kills - lastKills;
            if (dk > 0) { a.TotalKills += dk; lastKills = g.Score.Kills; }
            var list = a.Set("first_kill", a.TotalKills > 0 ? 1 : 0);
            list.AddRange(a.Set("kills_100", (int)Math.Min(a.TotalKills, int.MaxValue)));
            list.AddRange(a.Set("survive_5", g.Stats.WavesCompleted));
            list.AddRange(a.Set("score_10000", (int)Math.Min(g.Score.Score, int.MaxValue)));
            list.AddRange(a.Set("score_50000", (int)Math.Min(g.Score.Score, int.MaxValue)));
            list.AddRange(a.Set("elite_kill", g.Stats.ElitesKilled));
            list.AddRange(a.Set("boss_kill", g.Stats.BossesKilled));
            list.AddRange(a.Set("combo_10", g.Score.BestCombo));
            if (list.Count > 0) { app.UnlockAchievements(list); app.SaveNow(); }
        }

        void OnGameOver(GameManager g)
        {
            var e = new HighScoreEntry { Score = (int)Math.Min(g.Score.Score, int.MaxValue), Date = DateTime.Now, Waves = g.Stats.WavesCompleted, Kills = g.Score.Kills, BestCombo = g.Score.BestCombo, SurvivalSeconds = g.Time, Difficulty = app.Settings.Difficulty.ToString() };
            newBest = e.Score > bestBefore;
            rank = app.Save.Data.HighScores.Add(e);
            app.SaveNow();
        }

        void DrawPause()
        {
            var r = app.R; int cx = GameConfig.W / 2;
            r.FillRect(0, 0, GameConfig.W, GameConfig.H, 0xB0000008);
            BitmapFont.DrawGlowCentered(r, "PAUSED", cx, 150, 8, Colors.Cyan);
            string[] items = { "RESUME", "RESTART", "SETTINGS", "MAIN MENU" };
            for (int i = 0; i < items.Length; i++)
                if (app.Ui.Button(cx - 190, 260 + i * 66, 380, 54, items[i]))
                {
                    app.PlaySound("click");
                    switch (i)
                    {
                        case 0: app.Game.Resume(); mode = Mode.Playing; break;
                        case 1: Restart(); break;
                        case 2: app.ReturnTo = this; app.Goto(app.SettingsScr); break;
                        default: app.Play.NewGame = true; app.Goto(app.Menu); break;   // keep Game alive during the fade; OnEnter builds a fresh one
                    }
                }
        }

        void DrawGameOver(GameManager g)
        {
            var r = app.R; int cx = GameConfig.W / 2;
            r.FillRect(0, 0, GameConfig.W, GameConfig.H, 0xC0000008);
            BitmapFont.DrawGlowCentered(r, "GAME OVER", cx, 90, 8, Colors.Red);
            app.Ui.Box(cx - 300, 180, 600, 280, 0xFF0B0D1A, 0xFF26305A);
            string[,] rows = {
                { "FINAL SCORE", g.Score.Score.ToString() }, { "HIGHEST SCORE", Math.Max(bestBefore, g.Score.Score).ToString() },
                { "WAVES SURVIVED", g.Stats.WavesCompleted.ToString() }, { "ENEMIES DESTROYED", g.Score.Kills.ToString() },
                { "SURVIVAL TIME", Ui.Time2(g.Time) }, { "BEST COMBO", g.Score.BestCombo.ToString() } };
            for (int i = 0; i < 6; i++)
            {
                BitmapFont.Draw(r, rows[i, 0], cx - 270, 200 + i * 40, 2, Colors.Gray);
                BitmapFont.DrawRight(r, rows[i, 1], cx + 270, 196 + i * 40, 3, i == 0 ? Colors.Yellow : Colors.White);
            }
            if (newBest) BitmapFont.DrawGlowCentered(r, "NEW HIGH SCORE!", cx, 480, 3, Colors.Yellow);
            else if (rank > 0) BitmapFont.DrawCentered(r, "TOP 10 - RANK " + rank, cx, 484, 2, Colors.Green);
            if (app.Ui.Button(cx - 320, 540, 300, 54, "PLAY AGAIN") ) { Restart(); }
            if (app.Ui.Button(cx + 20, 540, 300, 54, "MAIN MENU")) { app.Play.NewGame = true; app.Goto(app.Menu); }
        }
    }

    public class SettingsScreen : Screen
    {
        public override void Frame(float dt, UiInput input)
        {
            MenuRenderer.Background(app, app.Time);
            MenuRenderer.Title(app, "SETTINGS");
            var s = app.Settings; var ui = app.Ui; int x = 240, w = 800, y = 100, h = 46;
            int d;
            d = ui.Option(x, y, w, "SOUND VOLUME", s.SoundVolume + "%", s.SoundVolume / 100f); if (d != 0) { s.SoundVolume = Math.Max(0, Math.Min(100, s.SoundVolume + d * 10)); app.PlaySound("shoot"); }
            d = ui.Option(x, y + h, w, "MUSIC VOLUME", s.MusicVolume + "%", s.MusicVolume / 100f); if (d != 0) s.MusicVolume = Math.Max(0, Math.Min(100, s.MusicVolume + d * 10));
            d = ui.Option(x, y + 2 * h, w, "DIFFICULTY", s.Difficulty.ToString().ToUpper()); if (d != 0) s.Difficulty = (Difficulty)(((int)s.Difficulty + d + 3) % 3);
            d = ui.Option(x, y + 3 * h, w, "FULLSCREEN", s.Fullscreen ? "ON" : "OFF"); if (d != 0) s.Fullscreen = !s.Fullscreen;
            d = ui.Option(x, y + 4 * h, w, "VISUAL EFFECTS (GLOW, PARTICLES)", s.VisualEffects ? "ON" : "OFF"); if (d != 0) s.VisualEffects = !s.VisualEffects;
            d = ui.Option(x, y + 5 * h, w, "MOTION EFFECTS (SHAKE, TRAILS)", s.MotionEffects ? "ON" : "OFF"); if (d != 0) s.MotionEffects = !s.MotionEffects;
            d = ui.Option(x, y + 6 * h, w, "SHOW FPS", s.ShowFps ? "ON" : "OFF"); if (d != 0) s.ShowFps = !s.ShowFps;
            d = ui.Option(x, y + 7 * h, w, "LINE ALGORITHM", s.LineAlgo.ToString().ToUpper()); if (d != 0) s.LineAlgo = (LineAlgorithm)(((int)s.LineAlgo + d + 3) % 3);
            d = ui.Option(x, y + 8 * h, w, "CIRCLE ALGORITHM", s.CircleAlgo.ToString().ToUpper()); if (d != 0) s.CircleAlgo = (CircleAlgorithm)(((int)s.CircleAlgo + d + 2) % 2);
            d = ui.Option(x, y + 9 * h, w, "ENEMY FILL ALGORITHM", s.FillAlgo.ToString().ToUpper()); if (d != 0) s.FillAlgo = (FillAlgorithm)(((int)s.FillAlgo + d + 3) % 3);
            if (ui.Button(x, y + 10 * h + 20, 300, 54, "BACK") || ui.In.Has(Key.Escape))
            {
                app.SaveNow();
                app.Goto(app.ReturnTo ?? app.Menu);
            }
            BitmapFont.Draw(app.R, "SETTINGS ARE SAVED AUTOMATICALLY", x + 340, y + 10 * h + 40, 2, Colors.Gray);
        }
    }

    public class HighScoresScreen : Screen
    {
        public override void Frame(float dt, UiInput input)
        {
            MenuRenderer.Background(app, app.Time);
            MenuRenderer.Title(app, "HIGH SCORES");
            var r = app.R; int x = 140;
            app.Ui.Box(x, 100, 1000, 480, 0xFF0B0D1A, 0xFF26305A);
            string[] heads = { "#", "SCORE", "DATE", "WAVES", "KILLS", "COMBO", "TIME", "DIFF" };
            int[] xs = { 20, 90, 280, 460, 560, 670, 780, 890 };
            for (int i = 0; i < heads.Length; i++) BitmapFont.Draw(r, heads[i], x + xs[i], 112, 2, Colors.Cyan);
            var list = app.Save.Data.HighScores.Entries;
            for (int i = 0; i < 10; i++)
            {
                int y = 150 + i * 42;
                uint c = i == 0 ? Colors.Yellow : (i < 3 ? Colors.White : 0xFFB8C0E0);
                if (i < list.Count)
                {
                    var e = list[i];
                    BitmapFont.Draw(r, (i + 1).ToString(), x + xs[0], y, 2, c);
                    BitmapFont.Draw(r, e.Score.ToString(), x + xs[1], y, 2, c);
                    BitmapFont.Draw(r, e.Date.ToString("yyyy-MM-dd HH:mm"), x + xs[2], y, 2, c);
                    BitmapFont.Draw(r, e.Waves.ToString(), x + xs[3], y, 2, c);
                    BitmapFont.Draw(r, e.Kills.ToString(), x + xs[4], y, 2, c);
                    BitmapFont.Draw(r, e.BestCombo.ToString(), x + xs[5], y, 2, c);
                    BitmapFont.Draw(r, Ui.Time2((float)e.SurvivalSeconds), x + xs[6], y, 2, c);
                    BitmapFont.Draw(r, (e.Difficulty ?? "").ToUpper(), x + xs[7], y, 2, c);
                }
                else { BitmapFont.Draw(r, (i + 1).ToString(), x + xs[0], y, 2, 0xFF3A4066); BitmapFont.Draw(r, "---", x + xs[1], y, 2, 0xFF3A4066); }
            }
            if (app.Ui.Button(500, 610, 280, 54, "BACK") || app.Ui.In.Has(Key.Escape)) app.Goto(app.Menu);
        }
    }

    public class AchievementsScreen : Screen
    {
        public override void Frame(float dt, UiInput input)
        {
            MenuRenderer.Background(app, app.Time);
            MenuRenderer.Title(app, "ACHIEVEMENTS");
            var r = app.R; var a = app.Save.Data.Achievements;
            int y = 100;
            foreach (var d in AchievementData.Defs)
            {
                bool un = a.Unlocked.Contains(d.Id);
                app.Ui.Box(240, y, 800, 56, un ? 0xFF0F1A2A : 0xFF0A0C1C, un ? Colors.Yellow : 0xFF222B55);
                BitmapFont.Draw(r, d.Title, 260, y + 8, 3, un ? Colors.Yellow : Colors.Gray);
                BitmapFont.Draw(r, d.Description, 260, y + 36, 1, 0xFFB8C0E0);
                int prog = Math.Min(a.Get(d.Id), d.Target);
                BitmapFont.DrawRight(r, un ? "UNLOCKED" : prog + "/" + d.Target, 1020, y + 18, 2, un ? Colors.Green : Colors.Gray);
                y += 62;
            }
            if (app.Ui.Button(500, 610, 280, 54, "BACK") || app.Ui.In.Has(Key.Escape)) app.Goto(app.Menu);
        }
    }

    public class HowToPlayScreen : Screen
    {
        public override void Frame(float dt, UiInput input)
        {
            MenuRenderer.Background(app, app.Time);
            MenuRenderer.Title(app, "HOW TO PLAY");
            var r = app.R; int x = 120, y = 100;
            app.Ui.Box(100, 90, 1080, 500, 0xFF0B0D1A, 0xFF26305A);
            string[] lines = {
                "WASD  MOVE        MOUSE  AIM        LEFT CLICK  SHOOT (HOLD)",
                "SPACE  SPECIAL ATTACK (WHEN THE BAR IS FULL)     ESC  PAUSE     R  RESTART",
                "",
                "ENEMIES",
                "CHASER (CIRCLE)  FOLLOWS YOU          RUNNER (TRIANGLE)  FAST, DODGES YOUR AIM",
                "TANK (SQUARE)  SLOW, VERY TOUGH       HUNTER (DIAMOND)  PREDICTS YOUR MOVEMENT",
                "ELITE (HEXAGON)  ORBITS AND SHOOTS    BOSS (OCTAGON)  EVERY 5TH WAVE, 3 PHASES",
                "",
                "POWER-UPS",
                "GREEN HEALTH +35   YELLOW RAPID FIRE   CYAN SHIELD   PURPLE MULTI-SHOT   ORANGE DAMAGE x2",
                "",
                "SCORING",
                "KILL POINTS x MULTIPLIER. MULTIPLIER = 1 + COMBO/5 (MAX 8). COMBO RESETS AFTER 2.5 S.",
                "WAVE BONUS 500 x WAVE.  SURVIVAL 5 PTS PER SECOND.  NEAR MISS 25 x MULTIPLIER.",
            };
            for (int i = 0; i < lines.Length; i++)
            {
                bool head = lines[i] == "ENEMIES" || lines[i] == "POWER-UPS" || lines[i] == "SCORING";
                BitmapFont.Draw(r, lines[i], x, y + i * 32, head ? 3 : 2, head ? Colors.Cyan : 0xFFD0D6F0, 1);
            }
            if (app.Ui.Button(500, 610, 280, 54, "BACK") || app.Ui.In.Has(Key.Escape)) app.Goto(app.Menu);
        }
    }
}
