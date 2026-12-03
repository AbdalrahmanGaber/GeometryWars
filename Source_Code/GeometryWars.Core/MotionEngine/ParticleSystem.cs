using System;
using System.Collections.Generic;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.MotionEngine
{
    public sealed class Particle
    {
        public Vector2 Pos, Vel, Accel;
        public float Life, MaxLife, Size, StartSize, Rotation, AngularVel, Drag;
        public uint Color;
        public bool Square;
        public bool Alive { get { return Life > 0; } }
    }

    /// <summary>Pooled particle engine with a hard cap. Rendering uses line/point primitives through the drawing algorithms.</summary>
    public sealed class ParticleSystem
    {
        public readonly List<Particle> Active = new List<Particle>();
        readonly ObjectPool<Particle> pool;
        public int MaxParticles = 1500;
        readonly Random rng;
        public ParticleSystem(int seed = 1234)
        {
            rng = new Random(seed);
            pool = new ObjectPool<Particle>(() => new Particle(), null, 400);
        }
        public ObjectPool<Particle> Pool { get { return pool; } }
        public float Rand() { return (float)rng.NextDouble(); }
        public float Range(float a, float b) { return a + (b - a) * (float)rng.NextDouble(); }

        public Particle Emit(Vector2 pos, Vector2 vel, float life, float size, uint color, float drag = 1.5f)
        {
            if (Active.Count >= MaxParticles) return null;
            var p = pool.Get();
            p.Pos = pos; p.Vel = vel; p.Accel = Vector2.Zero; p.Life = life; p.MaxLife = life;
            p.Size = size; p.StartSize = size; p.Color = color; p.Drag = drag;
            p.Rotation = Range(0, 6.28f); p.AngularVel = Range(-8, 8); p.Square = false;
            Active.Add(p);
            return p;
        }

        /// <summary>Radial burst with color variation between colorA and colorB.</summary>
        public void Burst(Vector2 pos, int count, float minSpeed, float maxSpeed, float life, float size, uint colorA, uint colorB)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Range(0, 6.2832f), s = Range(minSpeed, maxSpeed);
                var p = Emit(pos, new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * s, life * Range(0.6f, 1.2f), size * Range(0.6f, 1.3f), Colors.Lerp(colorA, colorB, Rand()));
                if (p != null) p.Square = Rand() > 0.5f;
            }
        }

        public void Update(float dt)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var p = Active[i];
                p.Life -= dt;
                if (p.Life <= 0) { pool.Release(p); Active[i] = Active[Active.Count - 1]; Active.RemoveAt(Active.Count - 1); continue; }
                p.Vel += p.Accel * dt;
                p.Vel = p.Vel * (float)Math.Exp(-p.Drag * dt);
                p.Pos += p.Vel * dt;
                p.Rotation += p.AngularVel * dt;
                float t = p.Life / p.MaxLife;
                p.Size = p.StartSize * (0.3f + 0.7f * t);
            }
        }

        public void Clear() { foreach (var p in Active) pool.Release(p); Active.Clear(); }

        public void Render(ShapeDrawer d)
        {
            var r = d.R;
            bool add = r.Additive; r.Additive = true;
            foreach (var p in Active)
            {
                float t = p.Life / p.MaxLife;
                uint c = Colors.WithAlpha(p.Color, Math.Min(1f, t * 1.3f));
                // short streak oriented along velocity: drawn with the Bresenham line algorithm
                float sp = p.Vel.Length;
                Vector2 dir = sp > 1 ? p.Vel / sp : Vector2.FromAngle(p.Rotation);
                float len = Math.Max(1f, p.Size * (0.8f + Math.Min(sp, 400) / 200f));
                d.Line(p.Pos.X, p.Pos.Y, p.Pos.X - dir.X * len, p.Pos.Y - dir.Y * len, c, LineAlgorithm.Bresenham);
                if (p.Size > 2.5f) r.Plot((int)p.Pos.X, (int)p.Pos.Y + 1, c);
            }
            r.Additive = add;
        }
    }

    /// <summary>Screen shake: decaying trauma-based offset (deterministic noise via sines, no allocation).</summary>
    public sealed class CameraShake
    {
        public float Trauma;      // 0..1
        public float Time;
        public float MaxOffset = 14f;
        public Vector2 Offset;
        public bool Enabled = true;
        public void Add(float amount) { if (Enabled) Trauma = Math.Min(1f, Trauma + amount); }
        public void Update(float dt)
        {
            Time += dt;
            if (!Enabled) { Trauma = 0; Offset = Vector2.Zero; return; }
            Trauma = Math.Max(0f, Trauma - 1.8f * dt);
            float s = Trauma * Trauma;
            Offset = new Vector2((float)Math.Sin(Time * 71.0) * MaxOffset * s, (float)Math.Cos(Time * 63.0) * MaxOffset * s);
            if (Trauma <= 0) Offset = Vector2.Zero;
        }
    }

    /// <summary>Ring-buffer motion trail: stores recent positions; old points expire automatically.</summary>
    public sealed class TrailSystem
    {
        readonly Vector2[] pts; readonly float[] ages; int head, count;
        public float Lifetime = 0.35f;
        public TrailSystem(int capacity = 24) { pts = new Vector2[capacity]; ages = new float[capacity]; }
        public int Count { get { return count; } }
        public void Add(Vector2 p)
        {
            pts[head] = p; ages[head] = 0; head = (head + 1) % pts.Length; if (count < pts.Length) count++;
        }
        public void Update(float dt)
        {
            for (int i = 0; i < pts.Length; i++) ages[i] += dt;
            while (count > 0)
            {
                int oldest = (head - count + pts.Length) % pts.Length;
                if (ages[oldest] > Lifetime) count--; else break;
            }
        }
        public void Clear() { count = 0; }
        public void Render(ShapeDrawer d, uint color)
        {
            bool add = d.R.Additive; d.R.Additive = true;
            for (int k = 0; k + 1 < count; k++)
            {
                int i = (head - count + k + pts.Length) % pts.Length, j = (i + 1) % pts.Length;
                float t = 1f - ages[i] / Lifetime; if (t <= 0) continue;
                d.Line(pts[i].X, pts[i].Y, pts[j].X, pts[j].Y, Colors.WithAlpha(color, 0.6 * t));
            }
            d.R.Additive = add;
        }
    }
}
