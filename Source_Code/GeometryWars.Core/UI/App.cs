using System;
using System.Collections.Generic;
using GeometryWars.Data;
using GeometryWars.GameEngine;
using GeometryWars.GraphicsEngine;
using GeometryWars.MotionEngine;

namespace GeometryWars.UI
{
    public abstract class Screen
    {
        protected App app;
        public virtual void Init(App a) { app = a; }
        public virtual void OnEnter() { }
        public abstract void Frame(float dt, UiInput input);
    }

    /// <summary>Whole application (menus, game, lab) rendered into one PixelRenderer. Platform layers feed input and present the buffer.</summary>
    public class App
    {
        public readonly PixelRenderer R = new PixelRenderer(GameConfig.W, GameConfig.H);
        public readonly ShapeDrawer D;
        public readonly Ui Ui = new Ui();
        public SaveManager Save;
        public GameLoop Loop = new GameLoop();
        public GameManager Game;
        public Screen Current, Pending, ReturnTo;
        public bool QuitRequested;
        public float Time;
        public event Action<string> Sound;
        public readonly List<AchievementDef> Toasts = new List<AchievementDef>();
        public float ToastTime;
        float fade, fadeDir; // fade 0..1 black overlay
        public MainMenuScreen Menu; public GameScreen Play; public SettingsScreen SettingsScr; public HighScoresScreen Scores;
        public AchievementsScreen Achv; public HowToPlayScreen Help; public GraphicsLabScreen Lab;

        public SettingsData Settings { get { return Save.Data.Settings; } }

        public App(SaveManager save)
        {
            D = new ShapeDrawer(R); Ui.R = R; Ui.D = D; Save = save; Save.Load();
            Menu = new MainMenuScreen(); Play = new GameScreen(); SettingsScr = new SettingsScreen(); Scores = new HighScoresScreen();
            Achv = new AchievementsScreen(); Help = new HowToPlayScreen(); Lab = new GraphicsLabScreen();
            foreach (var s in new Screen[] { Menu, Play, SettingsScr, Scores, Achv, Help, Lab }) s.Init(this);
            Current = Menu; Menu.OnEnter();
        }

        public void PlaySound(string name) { if (Sound != null) Sound(name); }
        public void Goto(Screen s) { Pending = s; fadeDir = 1; }
        public void ApplyAlgorithms() { D.LineAlgo = Settings.LineAlgo; D.CircleAlgo = Settings.CircleAlgo; D.FillAlgo = Settings.FillAlgo; D.Glow = Settings.VisualEffects; }

        public void Frame(float dt, UiInput input)
        {
            if (dt > 0.1f) dt = 0.1f;
            Time += dt;
            ApplyAlgorithms();
            R.ResetClip(); R.Additive = false;
            Ui.Begin(input, dt);
            Current.Frame(dt, input);
            Ui.End();
            R.ResetClip(); R.Additive = false;
            // achievement toasts
            if (Toasts.Count > 0)
            {
                ToastTime += dt;
                var t = Toasts[0];
                Ui.Box(GameConfig.W - 380, 96, 360, 70, 0xFF0B1030, Colors.Yellow);
                BitmapFont.Draw(R, "ACHIEVEMENT UNLOCKED", GameConfig.W - 366, 106, 2, Colors.Yellow);
                BitmapFont.Draw(R, t.Title, GameConfig.W - 366, 134, 3, Colors.White);
                if (ToastTime > 3.2f) { Toasts.RemoveAt(0); ToastTime = 0; }
            }
            // screen transitions
            if (fadeDir != 0)
            {
                fade += fadeDir * dt * 8f;
                if (fade >= 1f) { fade = 1f; if (Pending != null) { Current = Pending; Pending = null; Ui.ResetFocus(); Current.OnEnter(); } fadeDir = -1; }
                else if (fade <= 0f) { fade = 0f; fadeDir = 0; }
            }
            if (fade > 0)
            {
                uint a = (uint)(fade * 255);
                R.FillRect(0, 0, GameConfig.W, GameConfig.H, (a << 24) | 0x000000);
            }
        }

        public void UnlockAchievements(List<AchievementDef> list)
        {
            foreach (var d in list) { Toasts.Add(d); PlaySound("achievement"); }
        }
        public void SaveNow() { Save.Save(); }
    }
}
