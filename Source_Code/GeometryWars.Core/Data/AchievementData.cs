using System.Collections.Generic;
using System.Linq;

namespace GeometryWars.Data
{
    public class AchievementDef
    {
        public string Id, Title, Description; public int Target;
        public AchievementDef(string id, string title, string desc, int target) { Id = id; Title = title; Description = desc; Target = target; }
    }

    public class AchievementData
    {
        public Dictionary<string, int> Progress { get; set; } = new Dictionary<string, int>();
        public HashSet<string> Unlocked { get; set; } = new HashSet<string>();
        public long TotalKills { get; set; }

        public static readonly AchievementDef[] Defs = new[]
        {
            new AchievementDef("first_kill", "First Kill", "Destroy your first enemy", 1),
            new AchievementDef("kills_100", "Centurion", "Destroy 100 enemies in total", 100),
            new AchievementDef("survive_5", "Survivor", "Complete five waves in a single run", 5),
            new AchievementDef("score_10000", "Rising Star", "Reach a score of 10,000", 10000),
            new AchievementDef("score_50000", "Neon Legend", "Reach a score of 50,000", 50000),
            new AchievementDef("elite_kill", "Hex Breaker", "Defeat an Elite enemy", 1),
            new AchievementDef("boss_kill", "Giant Slayer", "Defeat a Boss", 1),
            new AchievementDef("combo_10", "Combo Master", "Reach a 10-kill combo", 10),
        };

        public int Get(string id) { int v; return Progress.TryGetValue(id, out v) ? v : 0; }

        /// <summary>Update max-progress values; returns newly unlocked definitions.</summary>
        public List<AchievementDef> Set(string id, int value)
        {
            var res = new List<AchievementDef>();
            var d = Defs.FirstOrDefault(x => x.Id == id);
            if (d == null) return res;
            if (value > Get(id)) Progress[id] = value;
            if (Get(id) >= d.Target && Unlocked.Add(id)) res.Add(d);
            return res;
        }
        public void Sanitize()
        {
            if (Progress == null) Progress = new Dictionary<string, int>();
            if (Unlocked == null) Unlocked = new HashSet<string>();
        }
    }
}
