using System.Collections.Generic;
using GeometryWars.GameObjects;
using GeometryWars.MotionEngine;

namespace GeometryWars.GameEngine
{
    public class ProjectileManager
    {
        public readonly List<Projectile> Active = new List<Projectile>();
        public readonly ObjectPool<Projectile> Pool = new ObjectPool<Projectile>(() => new Projectile(), null, 128);
        public int MaxProjectiles = 600;

        public Projectile Spawn(ProjectileOwner owner, Vector2 pos, Vector2 vel, float damage, float radius, float life, uint color)
        {
            if (Active.Count >= MaxProjectiles) return null;
            var p = Pool.Get(); p.Init(owner, pos, vel, damage, radius, life, color); Active.Add(p); return p;
        }
        public void Remove(int index)
        {
            var p = Active[index]; p.Active = false; Pool.Release(p);
            Active[index] = Active[Active.Count - 1]; Active.RemoveAt(Active.Count - 1);
        }
        public void Clear() { for (int i = Active.Count - 1; i >= 0; i--) Remove(i); }
        public void Update(float dt, float left, float top, float right, float bottom, bool trails, System.Action<Projectile> onWall)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var p = Active[i];
                p.Position += p.Velocity * dt; p.Life -= dt; p.Age += dt;
                if (trails) { p.Trail.Add(p.Position); p.Trail.Update(dt); }
                bool out_ = p.Position.X < left || p.Position.X > right || p.Position.Y < top || p.Position.Y > bottom;
                if (out_ && onWall != null) onWall(p);
                if (p.Life <= 0 || out_) Remove(i);
            }
        }
    }
}
