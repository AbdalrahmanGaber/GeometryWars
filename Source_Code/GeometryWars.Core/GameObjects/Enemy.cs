using System;
using GeometryWars.MotionEngine;
using GeometryWars.Transformations;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.GameObjects
{
    public enum EnemyType { Chaser, Runner, Tank, Hunter, Elite, Boss }

    public class Enemy : GameObject
    {
        public EnemyType Type;
        public float Health, MaxHealth, Speed, MaxForce, ContactDamage;
        public int ScoreValue;
        public uint Color;
        public int Sides; public float ShapeRadius; public float ShapeRotation;
        public float SpawnTime, SpawnDuration = 0.7f;
        public float HitFlash, DeathTimer;
        public bool Dying;
        public int LastSpecialId;
        public float ShootTimer, Clock, StrafeTimer, TelegraphTime;
        public int StrafeSign = 1, OrbitDir = 1, Pattern, Phase;
        public Vector2 Knock;
        public Vector2[] World; public PointD[] WorldD; PointD[] local;
        public float Scale = 1f;
        public bool Spawning { get { return SpawnTime < SpawnDuration; } }
        public bool Vulnerable { get { return !Spawning && !Dying; } }
        public bool IsCircle { get { return Type == EnemyType.Chaser; } }

        public static string NameOf(EnemyType t) { return t.ToString().ToUpper(); }

        public void Init(EnemyType type, Vector2 pos, float speedMul, int wave, Random rng)
        {
            Type = type; Position = pos; Velocity = Vector2.Zero; Acceleration = Vector2.Zero; Active = true; Dying = false;
            SpawnTime = 0; HitFlash = 0; DeathTimer = 0; LastSpecialId = 0; Clock = (float)rng.NextDouble() * 5; Age = 0;
            StrafeSign = rng.Next(2) == 0 ? -1 : 1; OrbitDir = StrafeSign; Pattern = 0; Phase = 0; ShootTimer = 1.5f + (float)rng.NextDouble(); StrafeTimer = 0.5f; TelegraphTime = 0;
            Angle = (float)(rng.NextDouble() * 6.28); AngularVelocity = 0; Friction = 0;
            switch (type)
            {
                case EnemyType.Chaser: Radius = 15; ShapeRadius = 15; Sides = 0; Health = 20; Speed = 125; MaxForce = 420; ScoreValue = 100; ContactDamage = 10; Color = Colors.Red; break;
                case EnemyType.Runner: Radius = 14; ShapeRadius = 16; Sides = 3; Health = 12; Speed = 235; MaxForce = 1100; ScoreValue = 150; ContactDamage = 8; Color = Colors.Orange; break;
                case EnemyType.Tank: Radius = 26; ShapeRadius = 28; Sides = 4; ShapeRotation = (float)(Math.PI / 4); Health = 130; Speed = 55; MaxForce = 140; ScoreValue = 300; ContactDamage = 20; Color = Colors.Purple; AngularVelocity = 0.6f; break;
                case EnemyType.Hunter: Radius = 19; ShapeRadius = 22; Sides = 4; ShapeRotation = 0; Health = 42; Speed = 170; MaxForce = 700; ScoreValue = 250; ContactDamage = 14; Color = Colors.Magenta; break;
                case EnemyType.Elite: Radius = 30; ShapeRadius = 32; Sides = 6; Health = 240; Speed = 100; MaxForce = 380; ScoreValue = 600; ContactDamage = 22; Color = Colors.Green; AngularVelocity = 1.1f; break;
                default: Radius = 70; ShapeRadius = 74; Sides = 8; Health = 1400 + wave * 120; Speed = 60; MaxForce = 150; ScoreValue = 5000; ContactDamage = 30; Color = Colors.Red; AngularVelocity = 0.35f; SpawnDuration = 1.4f; ShootTimer = 2.0f; break;
            }
            Speed *= speedMul;
            MaxHealth = Health; MaxSpeed = Speed;
            int n = Sides == 0 ? 3 : Sides;
            local = Sides == 0 ? GeometryTransformer.RegularPolygon(18, ShapeRadius) : GeometryTransformer.RegularPolygon(Sides, ShapeRadius, ShapeRotation);
            if (Sides == 3) local = GeometryTransformer.RegularPolygon(3, ShapeRadius, 0);
            World = new Vector2[local.Length]; WorldD = new PointD[local.Length];
            Scale = 0.05f; UpdateShape();
        }

        /// <summary>World polygon = T(pos) * R(angle) * S(scale) * local, built with the 3x3 matrix engine.</summary>
        public void UpdateShape()
        {
            double a = (Sides == 3 || Type == EnemyType.Hunter) ? Angle : Angle; // runner/hunter point along heading
            Matrix3x3 m = Matrix3x3.Translation(Position.X, Position.Y) * Matrix3x3.Rotation(a) * Matrix3x3.Scaling(Scale, Scale);
            for (int i = 0; i < local.Length; i++)
            {
                PointD p = m.Apply(local[i]);
                WorldD[i] = p; World[i] = new Vector2((float)p.X, (float)p.Y);
            }
        }
    }
}
