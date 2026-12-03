using System;
using GeometryWars.MotionEngine;
using GeometryWars.Transformations;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.GameObjects
{
    public class Player : GameObject
    {
        public const float AccelForce = 3000f, MaxMoveSpeed = 430f, StopDrag = 7f, TurnSpeed = 16f;
        public float Health = 100, MaxHealth = 100;
        public float ShootCooldown, Invulnerable;
        public float RapidTime, MultiTime, DamageTime, ShieldTime;
        public float SpecialCharge;      // 0..100
        public float AimAngle;
        public float HitFlash;
        public bool Thrusting;
        public readonly TrailSystem Trail = new TrailSystem(26);
        public static readonly PointD[] HullLocal = GeometryTransformer.Triangle(22, 13);
        public readonly Vector2[] World = new Vector2[4];
        public readonly PointD[] WorldD = new PointD[4];

        public Player() { Radius = 14; MaxSpeed = MaxMoveSpeed; }
        public bool Alive { get { return Health > 0; } }
        public bool HasShield { get { return ShieldTime > 0; } }
        public string WeaponName { get { return MultiTime > 0 ? (RapidTime > 0 ? "MULTI+RAPID" : "MULTI-SHOT") : (RapidTime > 0 ? "RAPID FIRE" : "STANDARD"); } }

        public void Reset(Vector2 pos)
        {
            Position = pos; Velocity = Vector2.Zero; Acceleration = Vector2.Zero; Health = MaxHealth;
            ShootCooldown = 0; Invulnerable = 1.5f; RapidTime = MultiTime = DamageTime = ShieldTime = 0; SpecialCharge = 0; HitFlash = 0;
            Trail.Clear(); UpdateShape();
        }

        /// <summary>Hull = T(position) * R(angle) applied to the local triangle via the matrix engine.</summary>
        public void UpdateShape()
        {
            Matrix3x3 m = Matrix3x3.Translation(Position.X, Position.Y) * Matrix3x3.Rotation(Angle);
            for (int i = 0; i < 4; i++) { PointD p = m.Apply(HullLocal[i]); WorldD[i] = p; World[i] = new Vector2((float)p.X, (float)p.Y); }
        }
    }
}
