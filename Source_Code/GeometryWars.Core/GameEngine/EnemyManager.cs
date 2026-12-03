using System;
using System.Collections.Generic;
using GeometryWars.GameObjects;
using GeometryWars.MotionEngine;

namespace GeometryWars.GameEngine
{
    /// <summary>Owns enemy instances (pooled) and the per-type steering/attack behaviour.</summary>
    public class EnemyManager
    {
        public readonly List<Enemy> Active = new List<Enemy>();
        readonly ObjectPool<Enemy> pool = new ObjectPool<Enemy>(() => new Enemy(), null, 32);
        readonly Random rng;
        public EnemyManager(Random rng) { this.rng = rng; }
        public ObjectPool<Enemy> Pool { get { return pool; } }

        public Enemy Spawn(EnemyType t, Vector2 pos, float speedMul, int wave)
        {
            var e = pool.Get(); e.Init(t, pos, speedMul, wave, rng); Active.Add(e); return e;
        }
        public void Remove(int i) { var e = Active[i]; e.Active = false; pool.Release(e); Active[i] = Active[Active.Count - 1]; Active.RemoveAt(Active.Count - 1); }
        public void Clear() { for (int i = Active.Count - 1; i >= 0; i--) Remove(i); }
        public int AliveCount { get { int c = 0; foreach (var e in Active) if (!e.Dying) c++; return c; } }

        /// <summary>Compute steering for one enemy (pure function of positions; used by tests too).</summary>
        public Vector2 Steer(Enemy e, Player pl, float dt)
        {
            Vector2 f = Vector2.Zero;
            Vector2 toP = pl.Position - e.Position; float dist = toP.Length;
            switch (e.Type)
            {
                case EnemyType.Chaser:
                    f = SteeringBehaviors.Pursuit(e.Position, e.Velocity, pl.Position, pl.Velocity, e.Speed, e.MaxForce);
                    break;
                case EnemyType.Runner:
                    f = SteeringBehaviors.Seek(e.Position, e.Velocity, pl.Position, e.Speed, e.MaxForce);
                    e.StrafeTimer -= dt;
                    if (e.StrafeTimer <= 0) { e.StrafeSign = -e.StrafeSign; e.StrafeTimer = 0.45f + (float)rng.NextDouble() * 0.7f; }
                    // quick directional changes: lateral strafing
                    f += toP.Normalized.Perp * (e.StrafeSign * e.MaxForce * 0.9f);
                    // evasion: if the player is aiming straight at us, break sideways
                    Vector2 aim = Vector2.FromAngle(pl.AimAngle);
                    Vector2 toE = (e.Position - pl.Position).Normalized;
                    if (dist < 520 && Vector2.Dot(aim, toE) > 0.96f) f += toE.Perp * (e.StrafeSign * e.MaxForce * 1.4f);
                    break;
                case EnemyType.Tank:
                    f = SteeringBehaviors.Seek(e.Position, e.Velocity, pl.Position, e.Speed, e.MaxForce);
                    break;
                case EnemyType.Hunter:
                    // predictive interception using the player's velocity and our own speed
                    f = SteeringBehaviors.Intercept(e.Position, e.Velocity, pl.Position, pl.Velocity, e.Speed, e.MaxForce);
                    break;
                case EnemyType.Elite:
                    e.StrafeTimer -= dt; if (e.StrafeTimer <= 0) { e.OrbitDir = -e.OrbitDir; e.StrafeTimer = 5f + (float)rng.NextDouble() * 3; }
                    if (dist > 420) f = SteeringBehaviors.Seek(e.Position, e.Velocity, pl.Position, e.Speed, e.MaxForce);
                    else f = SteeringBehaviors.Orbit(e.Position, e.Velocity, pl.Position, 270, e.Speed, e.MaxForce, e.OrbitDir);
                    break;
                case EnemyType.Boss:
                    // keep a standoff distance, slowly circling; accelerates in later phases
                    float sp = e.Speed * (1f + 0.35f * (e.Phase - 1));
                    if (dist > 480) f = SteeringBehaviors.Arrive(e.Position, e.Velocity, pl.Position, sp, e.MaxForce, 120);
                    else f = SteeringBehaviors.Orbit(e.Position, e.Velocity, pl.Position, 340, sp, e.MaxForce, e.OrbitDir);
                    break;
            }
            return f;
        }

        public void Update(float dt, Player pl, float speedMul, Action<Enemy> shoot, float l, float t, float r, float b)
        {
            for (int i = 0; i < Active.Count; i++)
            {
                var e = Active[i];
                e.Age += dt; e.Clock += dt;
                if (e.HitFlash > 0) e.HitFlash -= dt;
                if (e.Dying)
                {
                    e.DeathTimer += dt; e.Scale = Math.Max(0f, 1f - e.DeathTimer / 0.25f) * 1.2f; e.Angle += 12f * dt; e.UpdateShape();
                    continue;
                }
                if (e.Spawning)
                {
                    e.SpawnTime += dt;
                    float k = EasingFunctions.EaseOutBack(EasingFunctions.Clamp01(e.SpawnTime / e.SpawnDuration));
                    e.Scale = Math.Max(0.05f, k);
                    e.Angle += 4f * dt; e.UpdateShape();
                    continue;
                }
                e.Scale = 1f;
                if (e.Type == EnemyType.Boss) e.Phase = Boss.PhaseFor(e);
                Vector2 force = Steer(e, pl, dt);
                // separation from other enemies
                for (int j = 0; j < Active.Count; j++)
                {
                    if (j == i || Active[j].Dying) continue;
                    float rr = (e.Radius + Active[j].Radius) * 1.15f;
                    force += SteeringBehaviors.Separation(e.Position, Active[j].Position, rr, e.MaxForce * 0.8f);
                }
                e.ApplyForce(force);
                e.Integrate(dt);
                // knockback decays
                if (e.Knock.LengthSq > 1) { e.Position += e.Knock * dt; e.Knock = e.Knock * (float)Math.Exp(-7f * dt); }
                // heading
                if (e.Type == EnemyType.Runner || e.Type == EnemyType.Hunter)
                {
                    if (e.Velocity.LengthSq > 100) e.Angle = MathUtil.RotateToward(e.Angle, e.Velocity.Angle, 12f * dt);
                }
                else e.Angle = MathUtil.WrapAngle(e.Angle + e.AngularVelocity * dt);
                // keep inside arena
                float m = e.Radius * 0.6f;
                if (e.Position.X < l + m) { e.Position.X = l + m; if (e.Velocity.X < 0) e.Velocity.X = 0; }
                if (e.Position.X > r - m) { e.Position.X = r - m; if (e.Velocity.X > 0) e.Velocity.X = 0; }
                if (e.Position.Y < t + m) { e.Position.Y = t + m; if (e.Velocity.Y < 0) e.Velocity.Y = 0; }
                if (e.Position.Y > b - m) { e.Position.Y = b - m; if (e.Velocity.Y > 0) e.Velocity.Y = 0; }
                // attacks
                if (e.Type == EnemyType.Elite || e.Type == EnemyType.Boss)
                {
                    e.ShootTimer -= dt;
                    e.TelegraphTime = e.ShootTimer < 0.45f && e.ShootTimer > 0 ? e.ShootTimer : 0;
                    if (e.ShootTimer <= 0) { shoot(e); }
                }
                e.UpdateShape();
            }
            // remove finished dying enemies
            for (int i = Active.Count - 1; i >= 0; i--) if (Active[i].Dying && Active[i].DeathTimer >= 0.25f) Remove(i);
        }
    }
}
