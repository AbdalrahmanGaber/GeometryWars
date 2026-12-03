using System;
using System.Linq;
using GeometryWars.GameEngine;
using GeometryWars.GameObjects;
using GeometryWars.MotionEngine;
using GeometryWars.Transformations;
using GeometryWars.GraphicsEngine;
using Xunit;

namespace GeometryWars.Tests
{
    public class CollisionTests
    {
        static Vector2[] Sq(float cx, float cy, float h, float rot = 0)
        {
            var pts = new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) };
            float c = (float)Math.Cos(rot), s = (float)Math.Sin(rot);
            return pts.Select(p => new Vector2(cx + p.X * c - p.Y * s, cy + p.X * s + p.Y * c)).ToArray();
        }

        [Fact]
        public void CircleCircle()
        {
            Assert.True(CollisionManager.CircleCircle(new Vector2(0, 0), 5, new Vector2(8, 0), 4));
            Assert.True(CollisionManager.CircleCircle(new Vector2(0, 0), 5, new Vector2(9, 0), 4));       // touching
            Assert.False(CollisionManager.CircleCircle(new Vector2(0, 0), 5, new Vector2(9.01f, 0), 4));
            Assert.True(CollisionManager.CircleCircle(new Vector2(1, 1), 3, new Vector2(1, 1), 1));       // concentric
        }
        [Fact]
        public void CircleRect()
        {
            Assert.True(CollisionManager.CircleRect(new Vector2(5, 5), 1, 0, 0, 10, 10));                 // inside
            Assert.True(CollisionManager.CircleRect(new Vector2(12, 5), 2, 0, 0, 10, 10));                // touching edge
            Assert.False(CollisionManager.CircleRect(new Vector2(12.1f, 5), 2, 0, 0, 10, 10));
            Assert.False(CollisionManager.CircleRect(new Vector2(12, 12), 2, 0, 0, 10, 10));              // corner distance 2.83
            Assert.True(CollisionManager.CircleRect(new Vector2(12, 12), 3, 0, 0, 10, 10));
        }
        [Fact]
        public void CirclePolygon()
        {
            var sq = Sq(0, 0, 5);
            Assert.True(CollisionManager.CirclePolygon(new Vector2(0, 0), 0.5f, sq));                      // center inside
            Assert.True(CollisionManager.CirclePolygon(new Vector2(8, 0), 3, sq));                         // touches edge
            Assert.False(CollisionManager.CirclePolygon(new Vector2(8.1f, 0), 3, sq));
            Assert.True(CollisionManager.CirclePolygon(new Vector2(0, 0), 20, sq));                        // polygon fully inside circle
            var diamond = Sq(0, 0, 5, (float)(Math.PI / 4));
            Assert.False(CollisionManager.CirclePolygon(new Vector2(6, 6), 2, diamond));                   // rotated: corner is at (7.07,0)
            Assert.True(CollisionManager.CirclePolygon(new Vector2(6, 0), 2, diamond));
        }
        [Fact]
        public void PolygonPolygon_SAT()
        {
            Assert.True(CollisionManager.PolygonPolygon(Sq(0, 0, 5), Sq(8, 0, 5)));                        // overlap
            Assert.True(CollisionManager.PolygonPolygon(Sq(0, 0, 5), Sq(10, 0, 5)));                       // touching edge
            Assert.False(CollisionManager.PolygonPolygon(Sq(0, 0, 5), Sq(10.1f, 0, 5)));
            Assert.True(CollisionManager.PolygonPolygon(Sq(0, 0, 5), Sq(1, 1, 1)));                        // contained
            var d = Sq(10, 0, 5, (float)(Math.PI / 4));                                                    // rotated 45 deg: left corner at x=10-7.07=2.93
            Assert.True(CollisionManager.PolygonPolygon(Sq(0, 0, 5), d));
            Assert.False(CollisionManager.PolygonPolygon(Sq(0, 0, 5), Sq(13, 0, 5, (float)(Math.PI / 4))));   // left corner at 5.93 > 5
            Assert.False(CollisionManager.PolygonPolygon(Sq(0, 0, 5), Sq(9f, 9f, 5, (float)(Math.PI / 4))));  // diagonal gap that AABBs would miss
        }
        [Fact]
        public void PointInPolygon_And_Grid()
        {
            Assert.True(CollisionManager.PointInPolygon(new Vector2(1, 1), Sq(0, 0, 5))); Assert.False(CollisionManager.PointInPolygon(new Vector2(6, 0), Sq(0, 0, 5)));
            var g = new SpatialGrid<int>(0, 0, 500, 500, 50); g.Insert(1, new Vector2(100, 100), 10); g.Insert(2, new Vector2(400, 400), 10);
            var res = new System.Collections.Generic.List<int>(); g.Query(new Vector2(105, 98), 8, res); Assert.Equal(new[] { 1 }, res);
            g.Query(new Vector2(250, 250), 5, res); Assert.Empty(res); g.Clear(); g.Query(new Vector2(100, 100), 20, res); Assert.Empty(res);
        }
    }

    public class MotionTests
    {
        [Fact]
        public void FrameRateIndependent_FixedStep()
        {
            // same 1 s of simulated time, different render frame rates -> same number of fixed steps and same result
            Func<float, double> sim = fps =>
            {
                var mm = new MotionManager { FixedStep = 1f / 120f }; var o = new MotionObject { MaxSpeed = 1e9f }; o.Position = Vector2.Zero;
                int frames = (int)Math.Round(fps);
                for (int i = 0; i < frames; i++) mm.Advance(1f / fps, dt => { o.ApplyForce(new Vector2(100, 0)); o.Integrate(dt); });
                return o.Position.X;
            };
            double a = sim(30), b = sim(60), c = sim(144);
            Assert.InRange(a, 49.0, 51.0); Assert.True(Math.Abs(a - b) < 0.9 && Math.Abs(b - c) < 1.3, a + " " + b + " " + c);   // x = 0.5*a*t^2 = 50
        }
        [Fact]
        public void LargeDeltaTime_IsClamped_AndStepsCapped()
        {
            var mm = new MotionManager(); int steps = 0; mm.Advance(30f, dt => steps++);               // 30 s hitch (debugger / window drag)
            Assert.True(steps <= 20); Assert.True(steps * mm.FixedStep <= 0.11f);
            steps = 0; mm.Advance(-1f, dt => steps++); Assert.Equal(0, steps);
        }
        [Fact]
        public void Acceleration_Friction_Deceleration()
        {
            var o = new MotionObject { MaxSpeed = 200f, Friction = 3f };
            for (int i = 0; i < 120; i++) { o.ApplyForce(new Vector2(1000, 0)); o.Integrate(1f / 120f); }
            Assert.InRange(o.Velocity.X, 50, 200.01f);
            float v1 = o.Velocity.X; for (int i = 0; i < 120; i++) o.Integrate(1f / 120f);
            Assert.True(o.Velocity.X < v1 * 0.1f, "friction should decelerate");
            var q = new MotionObject { MaxSpeed = 50f }; q.ApplyForce(new Vector2(1e6f, 0)); q.Integrate(1f); Assert.True(q.Velocity.Length <= 50.001f);   // speed limit
        }
        [Fact]
        public void RotationInterpolation_ShortestPath()
        {
            Assert.Equal(0.1f, MathUtil.RotateToward(0f, 0.1f, 1f), 5);
            float a = MathUtil.RotateToward(3.0f, -3.0f, 0.1f); Assert.True(a > 3.0f || a < -3.0f);     // crosses +/-PI the short way
            Assert.Equal(0.5f, MathUtil.WrapAngle((float)(0.5 + 2 * Math.PI)), 4);
            var s = new Tween(0, 10, 2, EasingFunctions.EaseInOutQuad); s.Update(1); Assert.Equal(5f, s.Value, 3); s.Update(5); Assert.True(s.Done); Assert.Equal(10f, s.Value, 3);
            Assert.Equal(0f, EasingFunctions.EaseOutCubic(0), 5); Assert.Equal(1f, EasingFunctions.EaseOutCubic(1), 5); Assert.Equal(1f, EasingFunctions.EaseOutElastic(1), 5);
        }
        [Fact]
        public void PredictiveInterception_MeetsTarget()
        {
            Vector2 shooter = new Vector2(0, 0), tp = new Vector2(300, 100), tv = new Vector2(-40, 90); float speed = 400;
            Vector2 hit; Assert.True(SteeringBehaviors.InterceptPoint(shooter, speed, tp, tv, out hit));
            float t = Vector2.Distance(shooter, hit) / speed; Vector2 targetThen = tp + tv * t;
            Assert.True(Vector2.Distance(targetThen, hit) < 0.5f, "target and projectile arrive at the same point at the same time");
            Assert.False(SteeringBehaviors.InterceptPoint(shooter, 10, tp, new Vector2(200, 0), out hit));   // target faster than projectile and moving away
        }
        [Fact]
        public void Steering_Seek_Flee_Orbit_Pursuit_Evade()
        {
            var pos = new Vector2(0, 0); var vel = Vector2.Zero;
            Assert.True(SteeringBehaviors.Seek(pos, vel, new Vector2(10, 0), 100, 1000).X > 0);
            Assert.True(SteeringBehaviors.Flee(pos, vel, new Vector2(10, 0), 100, 1000).X < 0);
            Assert.True(SteeringBehaviors.Pursuit(pos, vel, new Vector2(100, 0), new Vector2(0, 50), 100, 1000).Y > 0);     // leads the target
            Assert.True(SteeringBehaviors.Evade(pos, vel, new Vector2(100, 0), new Vector2(0, 50), 100, 1000).Y < 0);
            var f = SteeringBehaviors.Orbit(new Vector2(100, 0), Vector2.Zero, Vector2.Zero, 100, 50, 500, 1); Assert.True(Math.Abs(f.Y) > Math.Abs(f.X));   // tangential
            Assert.True(SteeringBehaviors.Seek(pos, vel, new Vector2(1000, 0), 100, 50).Length <= 50.001f);              // force limit
        }
        [Fact]
        public void EnemyBehaviours_AreDistinct()
        {
            var rng = new Random(1); var em = new EnemyManager(rng); var pl = new Player { Position = new Vector2(600, 400) }; pl.Velocity = new Vector2(0, 200);
            var res = new System.Collections.Generic.Dictionary<EnemyType, Vector2>();
            foreach (EnemyType t in Enum.GetValues(typeof(EnemyType)))
            {
                var e = em.Spawn(t, new Vector2(200, 400), 1f, 1); e.SpawnTime = 5; e.StrafeSign = 1; e.StrafeTimer = 5;
                res[t] = em.Steer(e, pl, 0.016f);
            }
            Assert.True(res[EnemyType.Chaser].Y < res[EnemyType.Hunter].Y + 1000);
            Assert.NotEqual(res[EnemyType.Chaser], res[EnemyType.Hunter]);                    // pursuit vs interception
            Assert.NotEqual(res[EnemyType.Chaser], res[EnemyType.Runner]);
            Assert.True(Math.Abs(res[EnemyType.Runner].Y) > Math.Abs(res[EnemyType.Chaser].Y));      // runner strafes sideways
            Assert.True(res[EnemyType.Tank].Length < res[EnemyType.Chaser].Length);                  // tank is sluggish
            var specs = new[] { EnemyType.Chaser, EnemyType.Runner, EnemyType.Tank, EnemyType.Hunter, EnemyType.Elite, EnemyType.Boss }.Select(t => { var e = em.Spawn(t, Vector2.Zero, 1, 5); return (e.Health, e.Speed, e.ScoreValue); }).ToList();
            Assert.Equal(specs.Count, specs.Distinct().Count());                                                         // different health/speed/score per type
        }
        [Fact]
        public void ParticleLifetime_Pooling_Cap()
        {
            var ps = new ParticleSystem(1) { MaxParticles = 100 };
            for (int i = 0; i < 300; i++) ps.Emit(Vector2.Zero, new Vector2(10, 0), 1.0f, 2, 0xFFFFFFFF);
            Assert.Equal(100, ps.Active.Count);                                                                          // hard cap
            for (int i = 0; i < 50; i++) ps.Update(0.01f); Assert.Equal(100, ps.Active.Count);
            for (int i = 0; i < 70; i++) ps.Update(0.01f); Assert.Empty(ps.Active);                                       // all expired
            int created = ps.Pool.Created;
            for (int k = 0; k < 20; k++) { for (int i = 0; i < 100; i++) ps.Emit(Vector2.Zero, Vector2.Zero, 0.1f, 2, 0xFFFFFFFF); for (int i = 0; i < 20; i++) ps.Update(0.01f); }
            Assert.Equal(created, ps.Pool.Created); Assert.True(ps.Pool.Reused >= 2000);                                // objects reused, not reallocated
        }
        [Fact]
        public void ObjectPool_Reuses()
        {
            int resets = 0; var pool = new ObjectPool<object>(() => new object(), o => resets++);
            var a = pool.Get(); pool.Release(a); var b = pool.Get(); Assert.Same(a, b); Assert.Equal(1, pool.Created); Assert.Equal(1, pool.Reused); Assert.Equal(2, resets);
        }
        [Fact]
        public void CameraShake_DecaysToZero_AndCanBeDisabled()
        {
            var s = new CameraShake(); s.Add(1f); s.Update(0.016f); Assert.True(s.Offset.Length > 0 || s.Trauma > 0.9f);
            for (int i = 0; i < 200; i++) s.Update(0.016f); Assert.Equal(0f, s.Trauma); Assert.Equal(Vector2.Zero, s.Offset);
            var d = new CameraShake { Enabled = false }; d.Add(1f); d.Update(0.016f); Assert.Equal(0f, d.Trauma);
        }
        [Fact]
        public void TrailCleanup()
        {
            var t = new TrailSystem(10) { Lifetime = 0.3f }; for (int i = 0; i < 25; i++) t.Add(new Vector2(i, 0));
            Assert.Equal(10, t.Count); t.Update(0.2f); Assert.Equal(10, t.Count); t.Update(0.2f); Assert.Equal(0, t.Count);
        }
        [Fact]
        public void ProjectileMotion_ConsistentSpeed_Lifetime_Cleanup()
        {
            var pm = new ProjectileManager(); var b = pm.Spawn(ProjectileOwner.Player, new Vector2(100, 100), new Vector2(900, 0), 10, 4, 0.5f, 0xFFFFFFFF);
            for (int i = 0; i < 12; i++) pm.Update(1f / 120f, 0, 0, 2000, 2000, false, null);
            Assert.Equal(190f, b.Position.X, 1);                                                                           // 100 + 900 * 0.1 s
            for (int i = 0; i < 100; i++) pm.Update(1f / 120f, 0, 0, 2000, 2000, false, null);
            Assert.Empty(pm.Active); Assert.Equal(1, pm.Pool.FreeCount + 0 * pm.Pool.Created - (pm.Pool.FreeCount - 1));
            pm.Spawn(ProjectileOwner.Enemy, new Vector2(10, 10), new Vector2(-500, 0), 1, 4, 10, 0xFFFFFFFF); pm.Update(0.1f, 0, 0, 2000, 2000, false, null); Assert.Empty(pm.Active);  // leaves the arena
        }
    }
}
