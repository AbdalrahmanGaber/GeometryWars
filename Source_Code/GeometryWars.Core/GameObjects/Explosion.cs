using System;
using GeometryWars.MotionEngine;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.GameObjects
{
    /// <summary>Expanding concentric rings (circle + ellipse algorithms), colours Yellow -> Orange -> White.</summary>
    public class Explosion : GameObject
    {
        public float Time, Duration = 0.55f, MaxRadius = 40;
        public void Init(Vector2 pos, float maxRadius, float duration)
        {
            Position = pos; MaxRadius = maxRadius; Duration = duration; Time = 0; Active = true;
        }
        public void Update(float dt) { Time += dt; if (Time >= Duration) Active = false; }
        public void Render(ShapeDrawer d, Vector2 cam)
        {
            float t = Math.Min(1f, Time / Duration);
            float e = EasingFunctions.EaseOutCubic(t);
            float fade = 1f - t;
            bool add = d.R.Additive; d.R.Additive = true;
            int cx = (int)(Position.X + cam.X), cy = (int)(Position.Y + cam.Y);
            int r = (int)(MaxRadius * e);
            d.Circle(cx, cy, r, Colors.WithAlpha(Colors.Yellow, fade));
            if (r > 4) d.Circle(cx, cy, (int)(r * 0.72f), Colors.WithAlpha(Colors.Orange, fade));
            if (r > 8) d.Circle(cx, cy, (int)(r * 0.4f), Colors.WithAlpha(Colors.White, fade));
            d.Ellipse(cx, cy, (int)(r * 1.25f), (int)(r * 0.55f), Colors.WithAlpha(Colors.Orange, fade * 0.6f));
            d.R.Additive = add;
        }
    }
}
