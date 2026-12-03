using System;
using System.Collections.Generic;
using GeometryWars.GameObjects;

namespace GeometryWars.GameEngine
{
    public class WaveManager
    {
        public int Wave;
        public float Intermission = 1.5f, SpawnTimer;
        public readonly Queue<EnemyType> Queue = new Queue<EnemyType>();
        public bool WaveActive;
        public int WaveEnemyTotal;
        public int MaxAlive = 22;
        readonly Random rng;
        public WaveManager(Random rng) { this.rng = rng; }

        public static float Cost(EnemyType t)
        {
            switch (t) { case EnemyType.Chaser: return 1f; case EnemyType.Runner: return 1.5f; case EnemyType.Hunter: return 2.5f; case EnemyType.Tank: return 3f; case EnemyType.Elite: return 6f; default: return 0; }
        }
        public static int UnlockWave(EnemyType t)
        {
            switch (t) { case EnemyType.Chaser: return 1; case EnemyType.Runner: return 2; case EnemyType.Tank: return 3; case EnemyType.Hunter: return 4; case EnemyType.Elite: return 6; default: return 5; }
        }
        public static bool IsBossWave(int wave) { return wave > 0 && wave % 5 == 0; }

        public void Reset() { Wave = 0; Intermission = 1.5f; WaveActive = false; Queue.Clear(); }

        public void BuildWave(int wave, float countMul)
        {
            Queue.Clear();
            float budget = (6f + wave * 3.2f) * countMul;
            if (IsBossWave(wave)) budget *= 0.45f;
            var avail = new List<EnemyType>();
            foreach (EnemyType t in new[] { EnemyType.Chaser, EnemyType.Runner, EnemyType.Tank, EnemyType.Hunter, EnemyType.Elite })
                if (wave >= UnlockWave(t)) avail.Add(t);
            // an Elite appears on every 3rd wave from wave 6 on (guaranteed encounter)
            if (wave >= 6 && wave % 3 == 0 && !IsBossWave(wave)) { Queue.Enqueue(EnemyType.Elite); budget -= 6; }
            int guard = 0;
            while (budget > 0.5f && guard++ < 200)
            {
                var t = avail[rng.Next(avail.Count)];
                if (t == EnemyType.Elite && rng.NextDouble() > 0.25) continue;
                float c = Cost(t);
                if (c > budget + 1.5f) { t = EnemyType.Chaser; c = 1f; }
                Queue.Enqueue(t); budget -= c;
            }
            if (IsBossWave(wave)) Queue.Enqueue(EnemyType.Boss);
            WaveEnemyTotal = Queue.Count;
        }
        public float SpawnInterval { get { return Math.Max(0.3f, 1.0f - Wave * 0.035f); } }
    }
}
