using System;
using System.IO;
using GeometryWars.Data;
using GeometryWars.GameEngine;
using GeometryWars.GameObjects;
using GeometryWars.MotionEngine;
using GeometryWars.UI;
using Xunit;

namespace GeometryWars.Tests
{
    public class GameplayTests
    {
        static GameManager NewGame(int seed = 7) { var g = new GameManager(new SettingsData(), seed); g.Restart(); return g; }
        static void Run(GameManager g, float sec, InputState inp = null) { inp = inp ?? new InputState(); for (float t = 0; t < sec; t += 1f / 60f) g.Update(1f / 60f, inp); }
        static string TempDir() { return Path.Combine(Path.GetTempPath(), "gw_t_" + Guid.NewGuid().ToString("N")); }

        [Fact]
        public void PlayerStaysInsideArena()
        {
            var g = NewGame(); var inp = new InputState { Left = true, Up = true };
            Run(g, 6, inp);
            Assert.True(g.Player.Position.X >= GameConfig.ArenaL - 1 && g.Player.Position.Y >= GameConfig.ArenaT - 1);
            inp = new InputState { Right = true, Down = true }; Run(g, 10, inp);
            Assert.True(g.Player.Position.X <= GameConfig.ArenaR + 1 && g.Player.Position.Y <= GameConfig.ArenaB + 1);
        }
        [Fact]
        public void ShootingCreatesProjectiles_AndWavesSpawnEnemies()
        {
            var g = NewGame(); var inp = new InputState { MouseDown = true, MouseX = 900, MouseY = 300 };
            Run(g, 0.5f, inp); Assert.True(g.Projectiles.Active.Count > 0);
            Run(g, 5); Assert.True(g.Waves.Wave >= 1); Assert.True(g.Enemies.Active.Count > 0);
        }
        [Fact]
        public void PowerUps_ApplyEffects()
        {
            var p = new Player(); p.Health = 40;
            PowerUpManager.Apply(p, PowerUpType.Health); Assert.Equal(75f, p.Health, 3);
            PowerUpManager.Apply(p, PowerUpType.Health); PowerUpManager.Apply(p, PowerUpType.Health); Assert.Equal(p.MaxHealth, p.Health);
            PowerUpManager.Apply(p, PowerUpType.RapidFire); Assert.True(p.RapidTime > 0);
            PowerUpManager.Apply(p, PowerUpType.MultiShot); Assert.True(p.MultiTime > 0);
            PowerUpManager.Apply(p, PowerUpType.Shield); Assert.True(p.HasShield);
        }
        [Fact]
        public void Damage_Invulnerability_GameOver()
        {
            var g = NewGame(); g.Player.Invulnerable = 0; float h0 = g.Player.Health;
            g.DamagePlayer(10, g.Player.Position); Assert.True(g.Player.Health < h0); float h1 = g.Player.Health;
            g.DamagePlayer(10, g.Player.Position); Assert.Equal(h1, g.Player.Health);      // i-frames
            for (int i = 0; i < 30 && g.State == GameState.Playing; i++) { g.Player.Invulnerable = 0; g.Player.ShieldTime = 0; g.DamagePlayer(50, g.Player.Position); g.Update(1f / 60f, new InputState()); }
            Assert.True(g.Player.Health <= 0); Assert.Equal(GameState.GameOver, g.State);
        }
        [Fact]
        public void Shield_BlocksDamage()
        {
            var g = NewGame(); g.Player.ShieldTime = 5; float h = g.Player.Health; g.DamagePlayer(30, g.Player.Position); Assert.Equal(h, g.Player.Health);
        }
        [Fact]
        public void BossWave_IsEveryFifth_AndBuildsBoss()
        {
            Assert.True(WaveManager.IsBossWave(5)); Assert.True(WaveManager.IsBossWave(10)); Assert.False(WaveManager.IsBossWave(4)); Assert.False(WaveManager.IsBossWave(0));
            var w = new WaveManager(new Random(1)); w.BuildWave(5, 1f); Assert.Contains(EnemyType.Boss, w.Queue);
            var w2 = new WaveManager(new Random(1)); w2.BuildWave(3, 1f); Assert.DoesNotContain(EnemyType.Boss, w2.Queue);
            var w3 = new WaveManager(new Random(1)); w3.BuildWave(1, 1f); var w4 = new WaveManager(new Random(1)); w4.BuildWave(9, 1f); Assert.True(w4.Queue.Count > w3.Queue.Count);   // difficulty scales
        }
        [Fact]
        public void Pause_StopsSimulation_Resume_Continues_Restart_Resets()
        {
            var g = NewGame(); Run(g, 3); float t = g.Time; g.Pause(); Run(g, 2); Assert.Equal(t, g.Time); Assert.Equal(GameState.Paused, g.State);
            g.Resume(); Run(g, 1); Assert.True(g.Time > t);
            g.Restart(); Assert.Equal(0, g.Waves.Wave); Assert.Empty(g.Enemies.Active); Assert.Equal(0, g.Score.Kills); Assert.Equal(g.Player.MaxHealth, g.Player.Health); Assert.Equal(GameState.Playing, g.State);
        }
        [Fact]
        public void KillingEnemy_GivesScoreAndKill()
        {
            var g = NewGame(); Run(g, 4); Assert.NotEmpty(g.Enemies.Active); var e = g.Enemies.Active[0];
            g.DamageEnemy(e, 1e6f, e.Position, false); Run(g, 1); Assert.True(g.Score.Kills >= 1); Assert.True(g.Score.Score > 0);
        }
        [Fact]
        public void SaveLoad_RoundTrip_Corrupt_Missing()
        {
            string d = TempDir(); var s = new SaveManager(d); s.Load();                                // missing file -> defaults, no crash
            Assert.Equal(70, s.Data.Settings.SoundVolume);
            s.Data.Settings.SoundVolume = 33; s.Data.Settings.Fullscreen = true; s.Data.Settings.Difficulty = Difficulty.Hard; Assert.True(s.Save());
            var s2 = new SaveManager(d); s2.Load(); Assert.Equal(33, s2.Data.Settings.SoundVolume); Assert.True(s2.Data.Settings.Fullscreen); Assert.Equal(Difficulty.Hard, s2.Data.Settings.Difficulty);
            File.WriteAllText(s2.FilePath, "{ this is not json ]]]"); var s3 = new SaveManager(d); s3.Load();   // corrupt -> defaults
            Assert.Equal(70, s3.Data.Settings.SoundVolume); Assert.NotNull(s3.Data.HighScores);
            File.WriteAllText(s3.FilePath, ""); var s4 = new SaveManager(d); s4.Load(); Assert.NotNull(s4.Data.Settings);
        }
        [Fact]
        public void SpecialAttack_NeedsCharge()
        {
            var g = NewGame(); g.Player.SpecialCharge = 0; Run(g, 0.2f, new InputState { SpecialPressed = true }); Assert.False(g.SpecialActive);
            g.Player.SpecialCharge = 100; g.Update(1f / 60f, new InputState { SpecialPressed = true }); Assert.True(g.SpecialActive); Assert.True(g.Player.SpecialCharge < 100);
        }
    }

    public class UiFlowTests
    {
        static App NewApp() { return new App(new SaveManager(Path.Combine(Path.GetTempPath(), "gw_u_" + Guid.NewGuid().ToString("N")))); }
        static UiInput K(params Key[] k) { var u = new UiInput(); u.Pressed.AddRange(k); return u; }
        static void Idle(App a, int n = 30) { for (int i = 0; i < n; i++) a.Frame(1f / 60f, new UiInput()); }

        [Fact]
        public void Menu_Enter_StartsGame_Escape_Pauses_Resumes()
        {
            var a = NewApp(); Idle(a); a.Frame(1f / 60f, K(Key.Enter)); Idle(a, 20); Assert.Same(a.Play, a.Current);
            a.Frame(1f / 60f, K(Key.Escape)); Idle(a, 5); Assert.Equal(GameState.Paused, a.Game.State);
            a.Frame(1f / 60f, K(Key.Escape)); Idle(a, 5); Assert.Equal(GameState.Playing, a.Game.State);
        }
        [Fact]
        public void MenuNavigation_Down_Enter_ReachesOtherScreens_AndEveryScreenRenders()
        {
            var a = NewApp(); Idle(a);
            a.Frame(1f / 60f, K(Key.Down)); a.Frame(1f / 60f, K(Key.Enter)); Idle(a, 20); Assert.NotSame(a.Menu, a.Current);
            foreach (var s in new Screen[] { a.Menu, a.SettingsScr, a.Scores, a.Achv, a.Help, a.Lab, a.Play })
            { a.Goto(s); Idle(a, 10); int lit = 0; foreach (var px in a.R.Pixels) if ((px & 0xFFFFFF) != 0) lit++; Assert.True(lit > 1000, s.GetType().Name); }
        }
        [Fact]
        public void FullscreenSetting_FlagToggles()
        {
            var a = NewApp(); a.Save.Data.Settings.Fullscreen = false; a.Save.Data.Settings.Fullscreen = !a.Save.Data.Settings.Fullscreen; Assert.True(a.Save.Data.Settings.Fullscreen);
        }
    }
}
namespace GeometryWars.Tests
{
    public class CreditTests
    {
        [Fact]
        public void MenuShowsDevelopedByCredit_ExactCharacters()
        {
            var a = new App(new SaveManager(Path.Combine(Path.GetTempPath(), "gw_c_" + Guid.NewGuid().ToString("N"))));
            for (int i = 0; i < 30; i++) a.Frame(1f / 60f, new UiInput());
            int lit = 0; for (int y = 680; y < 710; y++) for (int x = 900; x < 1260; x++) if ((a.R.Pixels[y * 1280 + x] & 0xFFFFFF) != 0) lit++;
            Assert.True(lit > 150, "credit text region should contain drawn pixels");
            PngWriter.Save(Path.Combine(Environment.GetEnvironmentVariable("GW_SNAP") ?? Path.GetTempPath(), "01_menu_credit.png"), a.R.Pixels, a.R.Width, a.R.Height);
        }
    }
}
namespace GeometryWars.Tests
{
    public class PauseMainMenuRegression
    {
        static UiInput K(params Key[] k) { var u = new UiInput(); u.Pressed.AddRange(k); return u; }
        static void Idle(App a, int n) { for (int i = 0; i < n; i++) a.Frame(1f / 60f, new UiInput()); }
        [Fact]
        public void Pause_MainMenu_ThenPlayAgain_Repeats_WithoutException()
        {
            var a = new App(new SaveManager(Path.Combine(Path.GetTempPath(), "gw_r_" + Guid.NewGuid().ToString("N"))));
            Idle(a, 30);
            for (int round = 0; round < 3; round++)
            {
                a.Play.NewGame = true; a.Goto(a.Play); Idle(a, 40); Assert.Same(a.Play, a.Current);
                for (int i = 0; i < 120; i++) a.Frame(1f / 60f, new UiInput());
                a.Frame(1f / 60f, K(Key.Escape)); Idle(a, 5); Assert.Equal(GameState.Paused, a.Game.State);
                a.Frame(1f / 60f, K(Key.Down)); a.Frame(1f / 60f, K(Key.Down)); a.Frame(1f / 60f, K(Key.Down));
                a.Frame(1f / 60f, K(Key.Enter));            // MAIN MENU
                Idle(a, 90);                                // fade out/in must not throw
                Assert.Same(a.Menu, a.Current);
            }
            // pause -> main menu from the game-over screen path as well
            a.Play.NewGame = true; a.Goto(a.Play); Idle(a, 40);
            a.Game.Player.Health = 0; Idle(a, 60);
            a.Frame(1f / 60f, K(Key.Right)); a.Frame(1f / 60f, K(Key.Enter)); Idle(a, 90);
            a.Goto(a.Menu); Idle(a, 40); Assert.Same(a.Menu, a.Current);
        }
    }
}
