using System;

namespace GeometryWars.MotionEngine
{
    public struct Vector2
    {
        public float X, Y;
        public Vector2(float x, float y) { X = x; Y = y; }
        public static readonly Vector2 Zero = new Vector2(0, 0);
        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y); } }
        public float LengthSq { get { return X * X + Y * Y; } }
        public Vector2 Normalized { get { float l = Length; return l > 1e-6f ? new Vector2(X / l, Y / l) : Zero; } }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.X + b.X, a.Y + b.Y); }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.X - b.X, a.Y - b.Y); }
        public static Vector2 operator *(Vector2 a, float s) { return new Vector2(a.X * s, a.Y * s); }
        public static Vector2 operator *(float s, Vector2 a) { return new Vector2(a.X * s, a.Y * s); }
        public static Vector2 operator /(Vector2 a, float s) { return new Vector2(a.X / s, a.Y / s); }
        public static Vector2 operator -(Vector2 a) { return new Vector2(-a.X, -a.Y); }
        public static float Dot(Vector2 a, Vector2 b) { return a.X * b.X + a.Y * b.Y; }
        public static float Distance(Vector2 a, Vector2 b) { return (a - b).Length; }
        public static Vector2 FromAngle(float rad) { return new Vector2((float)Math.Cos(rad), (float)Math.Sin(rad)); }
        public float Angle { get { return (float)Math.Atan2(Y, X); } }
        public Vector2 Limit(float max) { float l = LengthSq; return l > max * max ? Normalized * max : this; }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { return a + (b - a) * t; }
        public Vector2 Perp { get { return new Vector2(-Y, X); } }
        public override string ToString() { return "(" + X.ToString("0.##") + "," + Y.ToString("0.##") + ")"; }
    }

    public static class MathUtil
    {
        public static float WrapAngle(float a)
        {
            while (a > Math.PI) a -= (float)(2 * Math.PI);
            while (a < -Math.PI) a += (float)(2 * Math.PI);
            return a;
        }
        /// <summary>Rotate angle toward target by at most maxStep (shortest way), frame-rate independent when maxStep=speed*dt.</summary>
        public static float RotateToward(float current, float target, float maxStep)
        {
            float d = WrapAngle(target - current);
            if (Math.Abs(d) <= maxStep) return target;
            return WrapAngle(current + Math.Sign(d) * maxStep);
        }
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        /// <summary>Frame-rate independent exponential smoothing factor.</summary>
        public static float Damp(float rate, float dt) { return 1f - (float)Math.Exp(-rate * dt); }
    }

    public static class EasingFunctions
    {
        public static float Linear(float t) { return t; }
        public static float EaseInQuad(float t) { return t * t; }
        public static float EaseOutQuad(float t) { return 1 - (1 - t) * (1 - t); }
        public static float EaseInOutQuad(float t) { return t < 0.5f ? 2 * t * t : 1 - (float)Math.Pow(-2 * t + 2, 2) / 2; }
        public static float EaseOutCubic(float t) { return 1 - (float)Math.Pow(1 - t, 3); }
        public static float EaseInOutCubic(float t) { return t < 0.5f ? 4 * t * t * t : 1 - (float)Math.Pow(-2 * t + 2, 3) / 2; }
        public static float EaseOutBack(float t) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * (float)Math.Pow(t - 1, 3) + c1 * (float)Math.Pow(t - 1, 2); }
        public static float EaseOutElastic(float t)
        {
            if (t <= 0) return 0; if (t >= 1) return 1;
            return (float)(Math.Pow(2, -10 * t) * Math.Sin((t * 10 - 0.75) * (2 * Math.PI / 3)) + 1);
        }
        public static float Clamp01(float t) { return t < 0 ? 0 : (t > 1 ? 1 : t); }
    }
}
