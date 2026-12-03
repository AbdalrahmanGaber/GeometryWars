using System;

namespace GeometryWars.MotionEngine
{
    /// <summary>Kinematic state integrated with semi-implicit Euler using delta time (seconds).</summary>
    public class MotionObject
    {
        public Vector2 Position, Velocity, Acceleration;
        public float Angle, AngularVelocity;
        public float MaxSpeed = 1e9f;
        public float Friction;           // exponential drag rate (1/s); 0 = none
        public Vector2 Direction { get { return Vector2.FromAngle(Angle); } }

        public virtual void Integrate(float dt)
        {
            Velocity += Acceleration * dt;
            if (Friction > 0) Velocity = Velocity * (float)Math.Exp(-Friction * dt);
            Velocity = Velocity.Limit(MaxSpeed);
            Position += Velocity * dt;
            Angle = MathUtil.WrapAngle(Angle + AngularVelocity * dt);
            Acceleration = Vector2.Zero;
        }

        public void ApplyForce(Vector2 f) { Acceleration += f; }
        public void ApplyImpulse(Vector2 j) { Velocity += j; }
    }

    /// <summary>Linear interpolation helper with easing, used by UI and spawn/scale animations.</summary>
    public sealed class Tween
    {
        public float From, To, Duration, Time;
        public Func<float, float> Ease = EasingFunctions.Linear;
        public bool Done { get { return Time >= Duration; } }
        public float Value { get { float t = Duration <= 0 ? 1 : EasingFunctions.Clamp01(Time / Duration); return From + (To - From) * Ease(t); } }
        public Tween(float from, float to, float duration, Func<float, float> ease = null) { From = from; To = to; Duration = duration; if (ease != null) Ease = ease; }
        public void Update(float dt) { Time += dt; }
        public void Retarget(float to, float duration) { From = Value; To = to; Duration = duration; Time = 0; }
    }

    /// <summary>
    /// Fixed-timestep driver: render-rate independent. Large frame gaps (window drag, debugger) are clamped.
    /// </summary>
    public sealed class MotionManager
    {
        public float FixedStep = 1f / 120f;
        public float MaxFrameTime = 0.1f;
        public float TimeScale = 1f;
        float acc;
        public int LastSteps;
        public void Advance(float frameSeconds, Action<float> step)
        {
            if (frameSeconds > MaxFrameTime) frameSeconds = MaxFrameTime;
            if (frameSeconds < 0) frameSeconds = 0;
            acc += frameSeconds * TimeScale;
            LastSteps = 0;
            while (acc >= FixedStep && LastSteps < 20) { step(FixedStep); acc -= FixedStep; LastSteps++; }
            if (LastSteps >= 20) acc = 0;
        }
        public void Reset() { acc = 0; }
    }
}
