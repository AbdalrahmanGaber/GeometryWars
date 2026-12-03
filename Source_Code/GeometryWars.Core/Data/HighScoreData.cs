using System;
using System.Collections.Generic;
using System.Linq;

namespace GeometryWars.Data
{
    public class HighScoreEntry
    {
        public int Score { get; set; }
        public DateTime Date { get; set; }
        public int Waves { get; set; }
        public int Kills { get; set; }
        public int BestCombo { get; set; }
        public double SurvivalSeconds { get; set; }
        public string Difficulty { get; set; } = "Normal";
    }

    public class HighScoreData
    {
        public List<HighScoreEntry> Entries { get; set; } = new List<HighScoreEntry>();
        public const int MaxEntries = 10;
        public int Highest { get { return Entries.Count == 0 ? 0 : Entries.Max(e => e.Score); } }
        /// <summary>Returns rank (1-based) if the entry made the Top 10, else 0.</summary>
        public int Add(HighScoreEntry e)
        {
            Entries.Add(e);
            Entries = Entries.OrderByDescending(x => x.Score).ThenBy(x => x.Date).Take(MaxEntries).ToList();
            int idx = Entries.IndexOf(e);
            return idx >= 0 ? idx + 1 : 0;
        }
        public void Sanitize()
        {
            if (Entries == null) Entries = new List<HighScoreEntry>();
            Entries = Entries.Where(x => x != null && x.Score >= 0).OrderByDescending(x => x.Score).Take(MaxEntries).ToList();
        }
    }
}
