using System;

namespace GeometryWars.GameObjects
{
    /// <summary>Boss is an Enemy of type Boss; this helper holds its phase logic thresholds.</summary>
    public static class Boss
    {
        public static int PhaseFor(Enemy e)
        {
            float f = e.Health / e.MaxHealth;
            return f > 0.66f ? 1 : (f > 0.33f ? 2 : 3);
        }
        public static bool IsBoss(Enemy e) { return e.Type == EnemyType.Boss; }
    }
}
