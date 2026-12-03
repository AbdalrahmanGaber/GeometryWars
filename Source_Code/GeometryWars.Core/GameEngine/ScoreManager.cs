using System;

namespace GeometryWars.GameEngine
{
    /// <summary>
    /// Scoring rules (all applied here, nowhere else):
    ///  - Kill: base value x multiplier.   - Multiplier = 1 + combo/5 (integer), max 8x.
    ///  - Combo grows by 1 per kill and resets after 2.5 s without a kill.
    ///  - Wave bonus: 500 x wave number.   - Survival: 5 points per second alive.   - Near miss: 25 x multiplier.
    /// </summary>
    public class ScoreManager
    {
        public const float ComboWindow = 2.5f;
        public long Score; public int Combo, BestCombo, Kills, NearMisses;
        public float ComboTimer;
        float survivalAcc;
        public int Multiplier { get { return Math.Min(8, 1 + Combo / 5); } }

        public void Reset() { Score = 0; Combo = BestCombo = Kills = NearMisses = 0; ComboTimer = 0; survivalAcc = 0; }
        public int AddKill(int baseValue)
        {
            int pts = baseValue * Multiplier;
            Score += pts; Kills++; Combo++; ComboTimer = ComboWindow; if (Combo > BestCombo) BestCombo = Combo;
            return pts;
        }
        public int AddNearMiss() { int p = 25 * Multiplier; Score += p; NearMisses++; return p; }
        public int AddWaveBonus(int wave) { int p = 500 * wave; Score += p; return p; }
        public void Update(float dt)
        {
            if (Combo > 0) { ComboTimer -= dt; if (ComboTimer <= 0) { Combo = 0; ComboTimer = 0; } }
            survivalAcc += dt * 5f;
            if (survivalAcc >= 1f) { int w = (int)survivalAcc; Score += w; survivalAcc -= w; }
        }
    }
}
