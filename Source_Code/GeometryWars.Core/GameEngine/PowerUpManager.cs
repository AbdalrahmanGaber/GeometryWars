using System;
using System.Collections.Generic;
using GeometryWars.GameObjects;
using GeometryWars.MotionEngine;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.GameEngine
{
    public class PowerUpManager
    {
        public readonly List<PowerUp> Active = new List<PowerUp>();
        public const float RapidDuration = 10f, MultiDuration = 10f, DamageDuration = 12f, ShieldDuration = 8f, HealthAmount = 35f;
        readonly Random rng;
        public PowerUpManager(Random rng) { this.rng = rng; }

        public void Clear() { Active.Clear(); }
        public void Spawn(Vector2 pos, PowerUpType t)
        {
            if (Active.Count >= 6) Active.RemoveAt(0);
            Active.Add(new PowerUp { Type = t, Position = pos, Radius = 15, Life = 12f });
        }
        public PowerUpType Random() { return (PowerUpType)rng.Next(5); }
        /// <summary>Drop chance by enemy: elites/bosses always, tanks 30%, others 10%.</summary>
        public bool TryDrop(EnemyType e, Vector2 pos)
        {
            double chance = e == EnemyType.Elite || e == EnemyType.Boss ? 1.0 : (e == EnemyType.Tank ? 0.30 : 0.10);
            if (rng.NextDouble() > chance) return false;
            Spawn(pos, Random()); return true;
        }
        public void Update(float dt)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var p = Active[i]; p.Age += dt;
                if (p.Collecting) { p.CollectTime += dt; if (p.CollectTime > 0.25f) Active.RemoveAt(i); continue; }
                p.Life -= dt; if (p.Life <= 0) Active.RemoveAt(i);
            }
        }
        public static void Apply(Player pl, PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.Health: pl.Health = Math.Min(pl.MaxHealth, pl.Health + HealthAmount); break;
                case PowerUpType.RapidFire: pl.RapidTime = RapidDuration; break;
                case PowerUpType.MultiShot: pl.MultiTime = MultiDuration; break;
                case PowerUpType.DamageBoost: pl.DamageTime = DamageDuration; break;
                case PowerUpType.Shield: pl.ShieldTime = ShieldDuration; break;
            }
        }
    }
}
