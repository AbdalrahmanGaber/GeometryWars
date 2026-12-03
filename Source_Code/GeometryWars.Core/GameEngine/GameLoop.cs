using System;
using GeometryWars.MotionEngine;

namespace GeometryWars.GameEngine
{
    /// <summary>Fixed-timestep simulation driver. The renderer calls Frame() once per presented frame with real elapsed seconds.</summary>
    public class GameLoop
    {
        public readonly MotionManager Motion = new MotionManager { FixedStep = 1f / 120f, MaxFrameTime = 0.1f };
        public GameManager Game;
        public float Fps;
        float fpsAcc; int fpsFrames;
        public void Frame(float realDt, InputState input)
        {
            fpsAcc += realDt; fpsFrames++;
            if (fpsAcc >= 0.5f) { Fps = fpsFrames / fpsAcc; fpsAcc = 0; fpsFrames = 0; }
            if (Game == null || Game.State != GameState.Playing) { Motion.Reset(); return; }
            Motion.Advance(realDt, step =>
            {
                Game.Update(step, input);
                input.SpecialPressed = false; // edge consumed by first step
            });
        }
    }
}
