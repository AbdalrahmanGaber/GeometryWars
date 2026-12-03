using System;
using System.IO;
using System.Text.Json;

namespace GeometryWars.Data
{
    public class SaveFile
    {
        public int Version { get; set; } = 1;
        public SettingsData Settings { get; set; } = new SettingsData();
        public HighScoreData HighScores { get; set; } = new HighScoreData();
        public AchievementData Achievements { get; set; } = new AchievementData();
    }

    /// <summary>JSON persistence in a local application data folder. Never throws to callers.</summary>
    public class SaveManager
    {
        public readonly string Directory;
        public readonly string FilePath;
        public SaveFile Data { get; private set; } = new SaveFile();
        public string LastError { get; private set; }
        static readonly JsonSerializerOptions Opts = new JsonSerializerOptions { WriteIndented = true };

        public SaveManager(string directory = null)
        {
            Directory = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GeometryWars");
            FilePath = Path.Combine(Directory, "save.json");
        }

        public void Load()
        {
            Data = new SaveFile();
            try
            {
                if (!File.Exists(FilePath)) return;
                string json = File.ReadAllText(FilePath);
                var d = JsonSerializer.Deserialize<SaveFile>(json, Opts);
                if (d == null) throw new InvalidDataException("empty");
                if (d.Settings == null) d.Settings = new SettingsData();
                if (d.HighScores == null) d.HighScores = new HighScoreData();
                if (d.Achievements == null) d.Achievements = new AchievementData();
                d.Settings.Sanitize(); d.HighScores.Sanitize(); d.Achievements.Sanitize();
                Data = d;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                try { File.Copy(FilePath, FilePath + ".corrupt", true); } catch { }
                Data = new SaveFile();
            }
        }

        /// <summary>Safe write: temp file first, then atomic replace.</summary>
        public bool Save()
        {
            try
            {
                System.IO.Directory.CreateDirectory(Directory);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(Data, Opts));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
                return true;
            }
            catch (Exception ex) { LastError = ex.Message; return false; }
        }
    }
}
