using GeometryWars.MotionEngine;

namespace GeometryWars.GameObjects
{
    public enum ProjectileOwner { Player, Enemy }

    public class Projectile : GameObject
    {
        public ProjectileOwner Owner;
        public float Damage, Life;
        public uint Color;
        public bool NearMissed;
        public readonly TrailSystem Trail = new TrailSystem(10);
        public void Init(ProjectileOwner owner, Vector2 pos, Vector2 vel, float damage, float radius, float life, uint color)
        {
            Owner = owner; Position = pos; Velocity = vel; Damage = damage; Radius = radius; Life = life; Color = color;
            Active = true; NearMissed = false; Age = 0; Trail.Clear(); Angle = vel.Angle; Trail.Lifetime = 0.18f;
        }
    }
}
