using GeometryWars.GraphicsEngine;

namespace GeometryWars.Data
{
    public enum Difficulty { Easy, Normal, Hard }

    public class SettingsData
    {
        public int SoundVolume { get; set; } = 70;     // 0..100
        public int MusicVolume { get; set; } = 40;     // 0..100
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;
        public bool Fullscreen { get; set; } = false;
        public bool VisualEffects { get; set; } = true;   // glow + particles density
        public bool MotionEffects { get; set; } = true;   // screen shake + trails
        public bool ShowFps { get; set; } = false;
        public LineAlgorithm LineAlgo { get; set; } = LineAlgorithm.Bresenham;
        public CircleAlgorithm CircleAlgo { get; set; } = CircleAlgorithm.Midpoint;
        public FillAlgorithm FillAlgo { get; set; } = FillAlgorithm.Scanline;

        public void Sanitize()
        {
            if (SoundVolume < 0) SoundVolume = 0; if (SoundVolume > 100) SoundVolume = 100;
            if (MusicVolume < 0) MusicVolume = 0; if (MusicVolume > 100) MusicVolume = 100;
            if (!System.Enum.IsDefined(typeof(Difficulty), Difficulty)) Difficulty = Difficulty.Normal;
            if (!System.Enum.IsDefined(typeof(LineAlgorithm), LineAlgo)) LineAlgo = LineAlgorithm.Bresenham;
            if (!System.Enum.IsDefined(typeof(CircleAlgorithm), CircleAlgo)) CircleAlgo = CircleAlgorithm.Midpoint;
            if (!System.Enum.IsDefined(typeof(FillAlgorithm), FillAlgo)) FillAlgo = FillAlgorithm.Scanline;
        }
    }
}
