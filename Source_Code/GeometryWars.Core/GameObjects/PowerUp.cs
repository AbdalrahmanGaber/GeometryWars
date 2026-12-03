using GeometryWars.GraphicsEngine;

namespace GeometryWars.GameObjects
{
    public enum PowerUpType { Health, RapidFire, Shield, MultiShot, DamageBoost }

    public class PowerUp : GameObject
    {
        public PowerUpType Type;
        public float Life = 12f;
        public bool Collecting; public float CollectTime;
        public static uint ColorOf(PowerUpType t)
        {
            switch (t) { case PowerUpType.Health: return Colors.Green; case PowerUpType.RapidFire: return Colors.Yellow; case PowerUpType.Shield: return Colors.Cyan; case PowerUpType.MultiShot: return Colors.Purple; default: return Colors.Orange; }
        }
        public static string NameOf(PowerUpType t)
        {
            switch (t) { case PowerUpType.Health: return "HEALTH"; case PowerUpType.RapidFire: return "RAPID FIRE"; case PowerUpType.Shield: return "SHIELD"; case PowerUpType.MultiShot: return "MULTI-SHOT"; default: return "DAMAGE x2"; }
        }
    }
}
