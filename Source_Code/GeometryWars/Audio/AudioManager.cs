using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using GeometryWars.Audio;
using GeometryWars.Data;

namespace GeometryWars.Audio
{
    /// <summary>Plays the synthesised WAV files through the Windows MCI API. Every call is guarded: if audio is unavailable the game simply stays silent.</summary>
    public sealed class AudioManager : IDisposable
    {
        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        static extern int mciSendString(string command, StringBuilder ret, int retLen, IntPtr callback);

        readonly SettingsData settings;
        bool ok;
        readonly string dir;
        readonly System.Collections.Generic.Dictionary<string, long> lastPlay = new System.Collections.Generic.Dictionary<string, long>();
        bool musicStarted; int lastMusicVol = -1;

        public AudioManager(SettingsData s)
        {
            settings = s;
            dir = Path.Combine(Path.GetTempPath(), "GeometryWars_audio");
            try
            {
                Directory.CreateDirectory(dir);
                foreach (var n in SoundSynth.Effects) Open(n);
                Open("music");
                ok = true;
            }
            catch { ok = false; }
        }

        void Open(string name)
        {
            string path = Path.Combine(dir, name + ".wav");
            if (!File.Exists(path)) File.WriteAllBytes(path, SoundSynth.Generate(name));
            mciSendString("close gw_" + name, null, 0, IntPtr.Zero);
            mciSendString("open \"" + path + "\" type waveaudio alias gw_" + name, null, 0, IntPtr.Zero);
        }

        public void Play(string name)
        {
            if (!ok || settings.SoundVolume <= 0) return;
            try
            {
                long now = Environment.TickCount64; long last;
                if (lastPlay.TryGetValue(name, out last) && now - last < (name == "shoot" ? 55 : 30)) return;
                lastPlay[name] = now;
                mciSendString("setaudio gw_" + name + " volume to " + (settings.SoundVolume * 10), null, 0, IntPtr.Zero);
                mciSendString("seek gw_" + name + " to start", null, 0, IntPtr.Zero);
                mciSendString("play gw_" + name, null, 0, IntPtr.Zero);
            }
            catch { ok = false; }
        }

        /// <summary>Call regularly: starts the loop and applies the music volume.</summary>
        public void UpdateMusic()
        {
            if (!ok) return;
            try
            {
                int v = settings.MusicVolume * 10;
                if (v <= 0) { if (musicStarted) { mciSendString("stop gw_music", null, 0, IntPtr.Zero); musicStarted = false; } return; }
                if (!musicStarted) { mciSendString("seek gw_music to start", null, 0, IntPtr.Zero); mciSendString("play gw_music repeat", null, 0, IntPtr.Zero); musicStarted = true; lastMusicVol = -1; }
                if (v != lastMusicVol) { mciSendString("setaudio gw_music volume to " + v, null, 0, IntPtr.Zero); lastMusicVol = v; }
            }
            catch { ok = false; }
        }

        public void Dispose()
        {
            if (!ok) return;
            try { foreach (var n in SoundSynth.Effects) mciSendString("close gw_" + n, null, 0, IntPtr.Zero); mciSendString("close gw_music", null, 0, IntPtr.Zero); } catch { }
        }
    }
}
