using System;

namespace GeometryWars.MotionEngine
{
    /// <summary>Reusable steering components. Each returns a steering force (desired velocity minus current velocity, limited).</summary>
    public static class SteeringBehaviors
    {
        public static Vector2 Seek(Vector2 pos, Vector2 vel, Vector2 target, float maxSpeed, float maxForce)
        {
            Vector2 desired = (target - pos).Normalized * maxSpeed;
            return (desired - vel).Limit(maxForce);
        }
        public static Vector2 Flee(Vector2 pos, Vector2 vel, Vector2 threat, float maxSpeed, float maxForce)
        {
            Vector2 desired = (pos - threat).Normalized * maxSpeed;
            return (desired - vel).Limit(maxForce);
        }
        public static Vector2 Arrive(Vector2 pos, Vector2 vel, Vector2 target, float maxSpeed, float maxForce, float slowRadius)
        {
            Vector2 to = target - pos; float d = to.Length;
            float s = d < slowRadius ? maxSpeed * (d / slowRadius) : maxSpeed;
            return (to.Normalized * s - vel).Limit(maxForce);
        }
        /// <summary>Pursuit: seek where the target will be after a short look-ahead T = distance / speed.</summary>
        public static Vector2 Pursuit(Vector2 pos, Vector2 vel, Vector2 tPos, Vector2 tVel, float maxSpeed, float maxForce)
        {
            float dist = Vector2.Distance(pos, tPos);
            float t = maxSpeed > 0 ? Math.Min(dist / maxSpeed, 1.0f) : 0;
            return Seek(pos, vel, tPos + tVel * t, maxSpeed, maxForce);
        }
        public static Vector2 Evade(Vector2 pos, Vector2 vel, Vector2 tPos, Vector2 tVel, float maxSpeed, float maxForce)
        {
            float dist = Vector2.Distance(pos, tPos);
            float t = maxSpeed > 0 ? Math.Min(dist / maxSpeed, 1.0f) : 0;
            return Flee(pos, vel, tPos + tVel * t, maxSpeed, maxForce);
        }
        /// <summary>Orbit: tangential seek around the target at a given radius, with a radial correction term.</summary>
        public static Vector2 Orbit(Vector2 pos, Vector2 vel, Vector2 center, float radius, float maxSpeed, float maxForce, int dir = 1)
        {
            Vector2 radial = pos - center; float d = radial.Length;
            Vector2 n = radial.Normalized;
            Vector2 tangent = n.Perp * dir;
            Vector2 correction = n * ((radius - d) * 0.9f);
            Vector2 desired = (tangent * maxSpeed + correction).Limit(maxSpeed);
            return (desired - vel).Limit(maxForce);
        }
        /// <summary>
        /// Predictive interception: solves |tPos + tVel*t - pos| = speed*t for the smallest positive t (quadratic) and returns the intercept point.
        /// Falls back to the target position if no solution exists.
        /// </summary>
        public static bool InterceptPoint(Vector2 shooterPos, float speed, Vector2 tPos, Vector2 tVel, out Vector2 point)
        {
            Vector2 r = tPos - shooterPos;
            float a = Vector2.Dot(tVel, tVel) - speed * speed;
            float b = 2 * Vector2.Dot(r, tVel);
            float c = Vector2.Dot(r, r);
            float t = -1;
            if (Math.Abs(a) < 1e-6f)
            {
                if (Math.Abs(b) > 1e-6f) t = -c / b;
            }
            else
            {
                float disc = b * b - 4 * a * c;
                if (disc >= 0)
                {
                    float sq = (float)Math.Sqrt(disc);
                    float t1 = (-b - sq) / (2 * a), t2 = (-b + sq) / (2 * a);
                    t = float.MaxValue;
                    if (t1 > 0) t = Math.Min(t, t1);
                    if (t2 > 0) t = Math.Min(t, t2);
                    if (t == float.MaxValue) t = -1;
                }
            }
            if (t > 0) { point = tPos + tVel * t; return true; }
            point = tPos; return false;
        }
        public static Vector2 Intercept(Vector2 pos, Vector2 vel, Vector2 tPos, Vector2 tVel, float maxSpeed, float maxForce)
        {
            Vector2 p; InterceptPoint(pos, maxSpeed, tPos, tVel, out p);
            return Seek(pos, vel, p, maxSpeed, maxForce);
        }
        public static Vector2 Separation(Vector2 pos, Vector2 other, float radius, float strength)
        {
            Vector2 d = pos - other; float l = d.Length;
            if (l <= 1e-4f || l > radius) return Vector2.Zero;
            return d.Normalized * (strength * (1 - l / radius));
        }
    }
}
