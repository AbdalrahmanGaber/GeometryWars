using System;
using System.IO;

namespace GeometryWars.Audio
{
    /// <summary>Procedural, original audio: all effects and the music loop are synthesised here (no copyrighted assets).</summary>
    public static class SoundSynth
    {
        public const int Rate = 22050;
        public static readonly string[] Effects = { "shoot", "explode", "hurt", "powerup", "special", "wave", "boss", "gameover", "click", "shield", "enemyshoot", "achievement" };

        public static byte[] Generate(string name)
        {
            switch (name)
            {
                case "shoot": return Wav(Tone(0.09, t => 1100 - 6000 * t, 0.35, Wave.Square, 30));
                case "enemyshoot": return Wav(Tone(0.14, t => 420 - 900 * t, 0.3, Wave.Saw, 14));
                case "explode": return Wav(Noise(0.38, 0.6, 9, 0.35));
                case "hurt": return Wav(Tone(0.28, t => 180 - 240 * t, 0.5, Wave.Saw, 6));
                case "powerup": return Wav(Arp(new[] { 523.25, 659.25, 783.99, 1046.5 }, 0.07, 0.35));
                case "special": return Wav(Tone(0.9, t => 120 + 1500 * t * t, 0.45, Wave.Sine, 2.5));
                case "wave": return Wav(Arp(new[] { 392.0, 523.25, 659.25 }, 0.12, 0.35));
                case "boss": return Wav(Tone(0.9, t => 80 + 20 * Math.Sin(t * 40), 0.55, Wave.Square, 1.5));
                case "gameover": return Wav(Arp(new[] { 392.0, 329.63, 261.63, 196.0 }, 0.2, 0.4));
                case "click": return Wav(Tone(0.04, t => 900, 0.25, Wave.Square, 40));
                case "shield": return Wav(Tone(0.12, t => 1500 - 400 * t, 0.3, Wave.Sine, 18));
                case "achievement": return Wav(Arp(new[] { 659.25, 783.99, 987.77, 1318.5 }, 0.09, 0.35));
                case "music": return Wav(Music());
                default: return Wav(new double[Rate / 50]);
            }
        }

        public enum Wave { Sine, Square, Saw }
        static double Osc(Wave w, double ph)
        {
            double f = ph - Math.Floor(ph);
            switch (w) { case Wave.Sine: return Math.Sin(f * 2 * Math.PI); case Wave.Square: return f < 0.5 ? 1 : -1; default: return 2 * f - 1; }
        }
        static double[] Tone(double dur, Func<double, double> freq, double vol, Wave w, double decay)
        {
            int n = (int)(dur * Rate); var s = new double[n]; double ph = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)n; ph += freq(t * dur) / Rate;
                double env = Math.Exp(-decay * i / Rate) * Math.Min(1.0, i / 80.0) * Math.Min(1.0, (n - i) / 200.0);
                s[i] = Osc(w, ph) * vol * env;
            }
            return s;
        }
        static double[] Noise(double dur, double vol, double decay, double lp)
        {
            int n = (int)(dur * Rate); var s = new double[n]; var rng = new Random(5); double y = 0;
            for (int i = 0; i < n; i++)
            {
                y += lp * ((rng.NextDouble() * 2 - 1) - y);
                s[i] = y * vol * Math.Exp(-decay * i / Rate) * 2.2;
            }
            return s;
        }
        static double[] Arp(double[] notes, double step, double vol)
        {
            int per = (int)(step * Rate); var s = new double[per * notes.Length + per];
            for (int k = 0; k < notes.Length; k++)
            {
                var t = Tone(step * 2, x => notes[k], vol, Wave.Square, 7);
                for (int i = 0; i < t.Length && k * per + i < s.Length; i++) s[k * per + i] += t[i];
            }
            return s;
        }
        static double[] Music()
        {
            // 8 bars of a dark A-minor arpeggio + bass at 120 BPM, seamless loop
            double[] bass = { 55.0, 55.0, 43.65, 43.65, 51.91, 51.91, 49.0, 49.0 };
            double[][] chords = { new[] { 220.0, 261.63, 329.63 }, new[] { 220.0, 261.63, 329.63 }, new[] { 174.61, 220.0, 261.63 }, new[] { 174.61, 220.0, 261.63 }, new[] { 207.65, 261.63, 311.13 }, new[] { 207.65, 261.63, 311.13 }, new[] { 196.0, 246.94, 293.66 }, new[] { 196.0, 246.94, 293.66 } };
            double beat = 0.25; int per = (int)(beat * Rate);
            int total = per * 4 * 8; var s = new double[total];
            for (int bar = 0; bar < 8; bar++)
                for (int q = 0; q < 4; q++)
                {
                    int start = (bar * 4 + q) * per;
                    var b = Tone(beat * 0.95, t => bass[bar], 0.30, Wave.Saw, 3);
                    for (int i = 0; i < b.Length && start + i < total; i++) s[start + i] += b[i];
                    double f = chords[bar][q % 3] * 2;
                    var a = Tone(beat * 0.9, t => f, 0.13, Wave.Square, 6);
                    for (int i = 0; i < a.Length && start + i < total; i++) s[start + i] += a[i];
                }
            return s;
        }

        public static byte[] Wav(double[] samples)
        {
            var ms = new MemoryStream();
            var bw = new BinaryWriter(ms);
            int bytes = samples.Length * 2;
            bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + bytes); bw.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(Rate); bw.Write(Rate * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(bytes);
            foreach (var d in samples) { double v = Math.Max(-1, Math.Min(1, d)); bw.Write((short)(v * 32000)); }
            bw.Flush(); return ms.ToArray();
        }
    }
}
