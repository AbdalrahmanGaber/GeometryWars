using System;
using System.Collections.Generic;
using GeometryWars.Data;
using GeometryWars.GameObjects;
using GeometryWars.GraphicsEngine;
using GeometryWars.MotionEngine;
using GeometryWars.Transformations;

namespace GeometryWars.GameEngine
{
    public static class GameConfig
    {
        public const int W = 1280, H = 720;
        public const int ArenaL = 30, ArenaT = 84, ArenaR = 1250, ArenaB = 700;
        public static Vector2 ArenaCenter { get { return new Vector2((ArenaL + ArenaR) / 2f, (ArenaT + ArenaB) / 2f); } }
    }

    public enum GameState { Playing, Paused, GameOver }

    public class FloatText { public Vector2 Pos; public string Text; public float Life, MaxLife; public uint Color; public float Scale = 2; }

    public class GameStats
    {
        public long Score; public int Kills, BestCombo, WavesCompleted, WaveReached, ElitesKilled, BossesKilled, NearMisses;
        public float SurvivalSeconds;
    }

    public class GameManager
    {
        public GameState State = GameState.Playing;
        public readonly Player Player = new Player();
        public readonly EnemyManager Enemies;
        public readonly ProjectileManager Projectiles = new ProjectileManager();
        public readonly PowerUpManager PowerUps;
        public readonly WaveManager Waves;
        public readonly ScoreManager Score = new ScoreManager();
        public readonly ParticleSystem Particles;
        public readonly CameraShake Shake = new CameraShake();
        public readonly List<Explosion> Explosions = new List<Explosion>();
        readonly ObjectPool<Explosion> explosionPool = new ObjectPool<Explosion>(() => new Explosion(), null, 16);
        public readonly List<FloatText> Texts = new List<FloatText>();
        public readonly SettingsData Settings;
        public readonly Random Rng;
        public readonly GameStats Stats = new GameStats();
        public event Action<string> Sound;
        public float Time;
        public string Banner = ""; public float BannerTime; public string BannerSub = "";
        // special attack
        public bool SpecialActive; public float SpecialRadius; public int SpecialId; public Vector2 SpecialOrigin;
        public const float SpecialMaxRadius = 760f;
        readonly SpatialGrid<Enemy> grid = new SpatialGrid<Enemy>(GameConfig.ArenaL, GameConfig.ArenaT, GameConfig.ArenaR - GameConfig.ArenaL, GameConfig.ArenaB - GameConfig.ArenaT, 80f);
        readonly List<Enemy> candidates = new List<Enemy>();
        public float EnemySpeedMul = 1, DamageMul = 1, CountMul = 1;
        public bool GameOverReported;
        uint[] background;
        public static uint BulletColor = 0xFF3D8BFF;

        public GameManager(SettingsData settings, int seed = 12345)
        {
            Settings = settings ?? new SettingsData();
            Rng = new Random(seed);
            Enemies = new EnemyManager(Rng); PowerUps = new PowerUpManager(Rng); Waves = new WaveManager(Rng);
            Particles = new ParticleSystem(seed + 1);
            ApplySettings();
            Restart();
        }

        public void ApplySettings()
        {
            switch (Settings.Difficulty)
            {
                case Difficulty.Easy: EnemySpeedMul = 0.85f; DamageMul = 0.6f; CountMul = 0.8f; break;
                case Difficulty.Hard: EnemySpeedMul = 1.15f; DamageMul = 1.4f; CountMul = 1.3f; break;
                default: EnemySpeedMul = 1f; DamageMul = 1f; CountMul = 1f; break;
            }
            Particles.MaxParticles = Settings.VisualEffects ? 1500 : 350;
            Shake.Enabled = Settings.MotionEffects;
        }

        public void Restart()
        {
            State = GameState.Playing; Time = 0; GameOverReported = false;
            Enemies.Clear(); Projectiles.Clear(); PowerUps.Clear(); Particles.Clear();
            foreach (var e in Explosions) explosionPool.Release(e); Explosions.Clear(); Texts.Clear();
            Score.Reset(); Waves.Reset(); Shake.Trauma = 0; SpecialActive = false;
            Player.Reset(GameConfig.ArenaCenter);
            Banner = ""; BannerTime = 0;
            Stats.Score = 0; Stats.Kills = 0; Stats.BestCombo = 0; Stats.WavesCompleted = 0; Stats.WaveReached = 0; Stats.ElitesKilled = 0; Stats.BossesKilled = 0; Stats.NearMisses = 0; Stats.SurvivalSeconds = 0;
        }

        void Snd(string s) { if (Sound != null) Sound(s); }
        public void Pause() { if (State == GameState.Playing) State = GameState.Paused; }
        public void Resume() { if (State == GameState.Paused) State = GameState.Playing; }

        // ------------------------------------------------------------------ update
        public void Update(float dt, InputState input)
        {
            if (State != GameState.Playing) return;
            Time += dt; Stats.SurvivalSeconds = Time;
            UpdatePlayer(dt, input);
            UpdateWaves(dt);
            Enemies.Update(dt, Player, EnemySpeedMul, EnemyShoot, GameConfig.ArenaL, GameConfig.ArenaT, GameConfig.ArenaR, GameConfig.ArenaB);
            Projectiles.Update(dt, GameConfig.ArenaL, GameConfig.ArenaT, GameConfig.ArenaR, GameConfig.ArenaB, Settings.MotionEffects, WallHit);
            UpdateSpecial(dt);
            ResolveCollisions(dt);
            PowerUps.Update(dt);
            for (int i = Explosions.Count - 1; i >= 0; i--) { Explosions[i].Update(dt); if (!Explosions[i].Active) { explosionPool.Release(Explosions[i]); Explosions.RemoveAt(i); } }
            for (int i = Texts.Count - 1; i >= 0; i--) { Texts[i].Life -= dt; Texts[i].Pos.Y -= 28 * dt; if (Texts[i].Life <= 0) Texts.RemoveAt(i); }
            Particles.Update(dt); Shake.Update(dt);
            if (BannerTime > 0) BannerTime -= dt;
            Score.Update(dt);
            Stats.Score = Score.Score; Stats.Kills = Score.Kills; Stats.BestCombo = Score.BestCombo; Stats.NearMisses = Score.NearMisses; Stats.WaveReached = Waves.Wave;
            if (!Player.Alive) EndGame();
        }

        void EndGame()
        {
            if (State == GameState.GameOver) return;
            State = GameState.GameOver;
            Burst(Player.Position, 60, 60, 520, 1.0f, 3f, Colors.Cyan, Colors.White);
            AddExplosion(Player.Position, 120, 0.9f);
            Shake.Add(1f);
            Snd("gameover");
        }

        void UpdatePlayer(float dt, InputState input)
        {
            var p = Player;
            Vector2 dir = new Vector2((input.Right ? 1 : 0) - (input.Left ? 1 : 0), (input.Down ? 1 : 0) - (input.Up ? 1 : 0)).Normalized;
            p.Thrusting = dir.LengthSq > 0;
            if (p.Thrusting) p.ApplyForce(dir * Player.AccelForce);
            else p.Velocity = p.Velocity * (float)Math.Exp(-Player.StopDrag * dt);   // deceleration
            p.Integrate(dt);
            p.Angle = p.AimAngle; // Integrate doesn't rotate (AngularVelocity 0); aim controls angle
            // boundaries
            float m = 16f;
            if (p.Position.X < GameConfig.ArenaL + m) { p.Position.X = GameConfig.ArenaL + m; if (p.Velocity.X < 0) p.Velocity.X = 0; }
            if (p.Position.X > GameConfig.ArenaR - m) { p.Position.X = GameConfig.ArenaR - m; if (p.Velocity.X > 0) p.Velocity.X = 0; }
            if (p.Position.Y < GameConfig.ArenaT + m) { p.Position.Y = GameConfig.ArenaT + m; if (p.Velocity.Y < 0) p.Velocity.Y = 0; }
            if (p.Position.Y > GameConfig.ArenaB - m) { p.Position.Y = GameConfig.ArenaB - m; if (p.Velocity.Y > 0) p.Velocity.Y = 0; }
            // aim (smooth)
            float target = (float)Math.Atan2(input.MouseY - p.Position.Y, input.MouseX - p.Position.X);
            p.AimAngle = MathUtil.RotateToward(p.AimAngle, target, Player.TurnSpeed * dt);
            p.Angle = p.AimAngle;
            p.UpdateShape();
            if (Settings.MotionEffects) { p.Trail.Add(p.Position - Vector2.FromAngle(p.Angle) * 10f); p.Trail.Update(dt); }
            // timers
            p.ShootCooldown -= dt; p.Invulnerable -= dt; p.HitFlash -= dt;
            p.RapidTime = Math.Max(0, p.RapidTime - dt); p.MultiTime = Math.Max(0, p.MultiTime - dt);
            p.DamageTime = Math.Max(0, p.DamageTime - dt); p.ShieldTime = Math.Max(0, p.ShieldTime - dt);
            p.SpecialCharge = Math.Min(100f, p.SpecialCharge + 1.5f * dt);
            // thruster particles
            if (p.Thrusting && Rng.NextDouble() < 0.5 * dt * 60)
                Particles.Emit(p.Position - Vector2.FromAngle(p.Angle) * 14f, -p.Velocity * 0.2f + Vector2.FromAngle(p.Angle + (float)Math.PI + (float)(Rng.NextDouble() - 0.5)) * 90f, 0.3f, 2.5f, Colors.Cyan, 3f);
            // shooting
            if (input.MouseDown && p.ShootCooldown <= 0) Fire();
            if (input.SpecialPressed && p.SpecialCharge >= 100f && !SpecialActive) StartSpecial();
        }

        void Fire()
        {
            var p = Player;
            float dmg = 10f * (p.DamageTime > 0 ? 2f : 1f);
            Vector2 muzzle = p.Position + Vector2.FromAngle(p.Angle) * 24f;
            int n = p.MultiTime > 0 ? 3 : 1;
            for (int i = 0; i < n; i++)
            {
                float a = p.Angle + (n == 1 ? 0 : (i - 1) * 0.17f);
                Projectiles.Spawn(ProjectileOwner.Player, muzzle, Vector2.FromAngle(a) * 950f, dmg, 4f, 1.1f, p.DamageTime > 0 ? Colors.Orange : BulletColor);
            }
            p.ShootCooldown = p.RapidTime > 0 ? 0.075f : 0.2f;
            Burst(muzzle, 2, 80, 220, 0.12f, 2f, Colors.Cyan, BulletColor, p.Angle, 0.5f);
            Snd("shoot");
        }

        void StartSpecial()
        {
            SpecialActive = true; SpecialRadius = 10; SpecialId++; SpecialOrigin = Player.Position; Player.SpecialCharge = 0;
            Shake.Add(0.8f); Snd("special");
        }

        void UpdateSpecial(float dt)
        {
            if (!SpecialActive) return;
            SpecialRadius += 1050f * dt;
            for (int i = 0; i < Enemies.Active.Count; i++)
            {
                var e = Enemies.Active[i];
                if (!e.Vulnerable || e.LastSpecialId == SpecialId) continue;
                if (Vector2.Distance(e.Position, SpecialOrigin) <= SpecialRadius + e.Radius)
                {
                    e.LastSpecialId = SpecialId;
                    DamageEnemy(e, e.Type == EnemyType.Boss ? 160f : 100f, e.Position, true);
                }
            }
            for (int i = Projectiles.Active.Count - 1; i >= 0; i--)
            {
                var b = Projectiles.Active[i];
                if (b.Owner == ProjectileOwner.Enemy && Vector2.Distance(b.Position, SpecialOrigin) <= SpecialRadius) { Burst(b.Position, 4, 40, 160, 0.3f, 2, Colors.Magenta, Colors.White); Projectiles.Remove(i); }
            }
            if (Rng.NextDouble() < 0.8) { float a = (float)(Rng.NextDouble() * 6.283); Particles.Emit(SpecialOrigin + Vector2.FromAngle(a) * SpecialRadius, Vector2.FromAngle(a) * 120f, 0.5f, 3f, Colors.Magenta); }
            if (SpecialRadius >= SpecialMaxRadius) SpecialActive = false;
        }

        // ------------------------------------------------------------------ waves
        void UpdateWaves(float dt)
        {
            var w = Waves;
            if (!w.WaveActive)
            {
                w.Intermission -= dt;
                if (w.Intermission <= 0)
                {
                    w.Wave++; w.BuildWave(w.Wave, CountMul); w.WaveActive = true; w.SpawnTimer = 0.4f;
                    bool boss = WaveManager.IsBossWave(w.Wave);
                    SetBanner("WAVE " + w.Wave, boss ? "WARNING - BOSS INCOMING" : (w.Wave >= 6 && w.Wave % 3 == 0 ? "ELITE DETECTED" : ""));
                    Snd(boss ? "boss" : "wave");
                }
                return;
            }
            w.SpawnTimer -= dt;
            if (w.SpawnTimer <= 0 && w.Queue.Count > 0 && Enemies.AliveCount < w.MaxAlive)
            {
                var t = w.Queue.Dequeue();
                Enemies.Spawn(t, PickSpawnPoint(t), EnemySpeedMul, w.Wave);
                w.SpawnTimer = w.SpawnInterval / Math.Max(0.5f, CountMul);
            }
            if (w.Queue.Count == 0 && Enemies.AliveCount == 0)
            {
                int bonus = Score.AddWaveBonus(w.Wave);
                Stats.WavesCompleted = w.Wave;
                w.WaveActive = false; w.Intermission = 3f;
                SetBanner("WAVE " + w.Wave + " CLEARED", "BONUS +" + bonus);
                Burst(Player.Position, 40, 80, 400, 0.9f, 3, Colors.Green, Colors.Cyan);
                Snd("wave");
            }
        }

        public void SetBanner(string main, string sub) { Banner = main; BannerSub = sub; BannerTime = 2.4f; }

        Vector2 PickSpawnPoint(EnemyType t)
        {
            if (t == EnemyType.Boss) return new Vector2(GameConfig.ArenaCenter.X, GameConfig.ArenaT + 130);
            for (int tries = 0; tries < 12; tries++)
            {
                float x = GameConfig.ArenaL + 50 + (float)Rng.NextDouble() * (GameConfig.ArenaR - GameConfig.ArenaL - 100);
                float y = GameConfig.ArenaT + 50 + (float)Rng.NextDouble() * (GameConfig.ArenaB - GameConfig.ArenaT - 100);
                var p = new Vector2(x, y);
                if (Vector2.Distance(p, Player.Position) > 330) return p;
            }
            return new Vector2(GameConfig.ArenaL + 60, GameConfig.ArenaT + 60);
        }

        // ------------------------------------------------------------------ enemy attacks
        void EnemyShoot(Enemy e)
        {
            Vector2 toP = (Player.Position - e.Position).Normalized;
            float dmg = 10f * DamageMul;
            if (e.Type == EnemyType.Elite)
            {
                if (e.Pattern % 2 == 0) for (int i = -1; i <= 1; i++) EnemyBullet(e.Position, toP.Angle + i * 0.22f, 330, dmg);
                else for (int i = 0; i < 8; i++) EnemyBullet(e.Position, e.Angle + i * (float)(Math.PI / 4), 280, dmg);
                e.Pattern++; e.ShootTimer = 2.2f / (Settings.Difficulty == Difficulty.Hard ? 1.2f : 1f);
                Snd("enemyshoot");
            }
            else if (e.Type == EnemyType.Boss)
            {
                int phase = e.Phase;
                float off = e.Pattern * 0.21f;
                if (phase == 1) { for (int i = 0; i < 10; i++) EnemyBullet(e.Position, off + i * (float)(Math.PI * 2 / 10), 260, dmg); e.ShootTimer = 0.95f; }
                else if (phase == 2)
                {
                    for (int i = -2; i <= 2; i++) EnemyBullet(e.Position, toP.Angle + i * 0.2f, 340, dmg);
                    if (e.Pattern % 3 == 0) { Enemies.Spawn(EnemyType.Chaser, e.Position + new Vector2(-60, 0), EnemySpeedMul, Waves.Wave); Enemies.Spawn(EnemyType.Chaser, e.Position + new Vector2(60, 0), EnemySpeedMul, Waves.Wave); }
                    e.ShootTimer = 0.8f;
                }
                else
                {
                    for (int i = 0; i < 16; i++) EnemyBullet(e.Position, off + i * (float)(Math.PI * 2 / 16), 290, dmg);
                    for (int i = -1; i <= 1; i++) EnemyBullet(e.Position, toP.Angle + i * 0.15f, 380, dmg);
                    e.ShootTimer = 0.7f;
                }
                e.Pattern++;
                Shake.Add(0.12f); Snd("enemyshoot");
            }
        }
        void EnemyBullet(Vector2 pos, float angle, float speed, float dmg)
        {
            Projectiles.Spawn(ProjectileOwner.Enemy, pos, Vector2.FromAngle(angle) * speed, dmg, 5f, 5f, Colors.Red);
        }
        void WallHit(Projectile p)
        {
            if (p.Owner == ProjectileOwner.Player) Burst(p.Position, 3, 40, 150, 0.2f, 2, BulletColor, Colors.White);
        }

        // ------------------------------------------------------------------ collisions
        void ResolveCollisions(float dt)
        {
            grid.Clear();
            foreach (var e in Enemies.Active) if (e.Vulnerable) grid.Insert(e, e.Position, e.Radius);
            var pl = Player;
            // projectiles
            for (int i = Projectiles.Active.Count - 1; i >= 0; i--)
            {
                var b = Projectiles.Active[i];
                if (b.Owner == ProjectileOwner.Player)
                {
                    grid.Query(b.Position, b.Radius + 2f, candidates);
                    for (int k = 0; k < candidates.Count; k++)
                    {
                        var e = candidates[k];
                        if (!e.Vulnerable) continue;
                        if (!CollisionManager.AabbOverlap(b.Position, b.Radius, e.Position, e.ShapeRadius * e.Scale)) continue;
                        bool hit = e.IsCircle ? CollisionManager.CircleCircle(b.Position, b.Radius, e.Position, e.Radius) : CollisionManager.CirclePolygon(b.Position, b.Radius, e.World);
                        if (hit)
                        {
                            DamageEnemy(e, b.Damage, b.Position, false);
                            e.Knock += b.Velocity.Normalized * (e.Type == EnemyType.Boss ? 4f : 40f);
                            Projectiles.Remove(i);
                            break;
                        }
                    }
                }
                else
                {
                    if (pl.Alive && CollisionManager.CirclePolygon(b.Position, b.Radius, pl.World))
                    {
                        DamagePlayer(b.Damage, b.Position);
                        Burst(b.Position, 5, 40, 200, 0.3f, 2, Colors.Red, Colors.Orange);
                        Projectiles.Remove(i);
                    }
                    else if (!b.NearMissed && pl.Invulnerable <= 0 && Vector2.Distance(b.Position, pl.Position) < pl.Radius + b.Radius + 22f)
                    {
                        b.NearMissed = true;
                        int pts = Score.AddNearMiss();
                        AddText(pl.Position + new Vector2(0, -26), "NEAR MISS +" + pts, Colors.Yellow, 1);
                    }
                }
            }
            // player vs enemies
            if (pl.Alive)
                foreach (var e in Enemies.Active)
                {
                    if (!e.Vulnerable) continue;
                    bool hit = e.IsCircle ? CollisionManager.CirclePolygon(e.Position, e.Radius, pl.World) : CollisionManager.PolygonPolygon(pl.World, e.World);
                    if (!hit) continue;
                    Vector2 away = (e.Position - pl.Position).Normalized;
                    if (away.LengthSq < 0.0001f) away = new Vector2(1, 0);
                    e.Knock += away * (e.Type == EnemyType.Boss ? 30f : 120f);
                    DamagePlayer(e.ContactDamage * DamageMul, e.Position);
                }
            // enemy vs enemy (circle-circle push apart)
            var list = Enemies.Active;
            for (int i = 0; i < list.Count; i++)
            {
                if (!list[i].Vulnerable) continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    if (!list[j].Vulnerable) continue;
                    var a = list[i]; var c = list[j];
                    if (!CollisionManager.CircleCircle(a.Position, a.Radius * 0.9f, c.Position, c.Radius * 0.9f)) continue;
                    Vector2 d = a.Position - c.Position; float len = d.Length; if (len < 0.01f) { d = new Vector2(1, 0); len = 1; }
                    float overlap = (a.Radius + c.Radius) * 0.9f - len;
                    Vector2 push = d / len * (overlap * 0.5f);
                    float wa = a.Type == EnemyType.Boss ? 0.1f : 1f, wc = c.Type == EnemyType.Boss ? 0.1f : 1f;
                    a.Position += push * wa; c.Position -= push * wc;
                }
            }
            // power-ups
            foreach (var u in PowerUps.Active)
            {
                if (u.Collecting || !pl.Alive) continue;
                if (CollisionManager.CircleCircle(pl.Position, pl.Radius, u.Position, u.Radius + 6))
                {
                    PowerUpManager.Apply(pl, u.Type); u.Collecting = true; u.CollectTime = 0;
                    Burst(u.Position, 22, 60, 260, 0.6f, 3, PowerUp.ColorOf(u.Type), Colors.White);
                    AddText(u.Position + new Vector2(0, -24), PowerUp.NameOf(u.Type), PowerUp.ColorOf(u.Type), 1);
                    Snd("powerup");
                }
            }
        }

        public void DamageEnemy(Enemy e, float dmg, Vector2 at, bool fromSpecial)
        {
            if (!e.Vulnerable) return;
            e.Health -= dmg; e.HitFlash = 0.09f;
            if (!fromSpecial) Burst(at, 3, 50, 200, 0.25f, 2, e.Color, Colors.White);
            if (e.Health <= 0) KillEnemy(e);
        }

        void KillEnemy(Enemy e)
        {
            e.Dying = true; e.DeathTimer = 0;
            int pts = Score.AddKill(e.ScoreValue);
            AddText(e.Position, "+" + pts, e.Color, e.Type == EnemyType.Boss ? 3 : 2);
            float size = e.Type == EnemyType.Boss ? 200 : (e.Type == EnemyType.Elite ? 90 : (e.Type == EnemyType.Tank ? 70 : 46));
            AddExplosion(e.Position, size, e.Type == EnemyType.Boss ? 1.2f : 0.55f);
            Burst(e.Position, e.Type == EnemyType.Boss ? 160 : (int)(size / 2.5f) + 10, 60, e.Type == EnemyType.Boss ? 600 : 360, 0.8f, 3, e.Color, Colors.Yellow);
            Shake.Add(e.Type == EnemyType.Boss ? 1f : (e.Type == EnemyType.Elite ? 0.5f : (e.Type == EnemyType.Tank ? 0.3f : 0.12f)));
            Snd("explode");
            Player.SpecialCharge = Math.Min(100f, Player.SpecialCharge + (e.Type == EnemyType.Boss ? 100f : (e.Type == EnemyType.Elite ? 25f : 6f)));
            PowerUps.TryDrop(e.Type, e.Position);
            if (e.Type == EnemyType.Elite) Stats.ElitesKilled++;
            if (e.Type == EnemyType.Boss)
            {
                Stats.BossesKilled++;
                for (int i = Projectiles.Active.Count - 1; i >= 0; i--) if (Projectiles.Active[i].Owner == ProjectileOwner.Enemy) Projectiles.Remove(i);
            }
        }

        public void DamagePlayer(float amount, Vector2 from)
        {
            var p = Player;
            if (!p.Alive || p.Invulnerable > 0) return;
            if (p.HasShield)
            {
                p.Invulnerable = 0.35f;
                Burst(p.Position + (from - p.Position).Normalized * 20f, 8, 60, 240, 0.3f, 2, Colors.Cyan, Colors.White);
                Snd("shield"); return;
            }
            p.Health = Math.Max(0, p.Health - amount);
            p.Invulnerable = 1.2f; p.HitFlash = 0.2f;
            p.ApplyImpulse((p.Position - from).Normalized * 380f);
            Burst(p.Position, 16, 80, 320, 0.5f, 3, Colors.Red, Colors.Orange);
            Shake.Add(0.45f); Snd("hurt");
        }

        public void AddExplosion(Vector2 pos, float radius, float duration)
        {
            var x = explosionPool.Get(); x.Init(pos, radius, duration); Explosions.Add(x);
        }
        public void AddText(Vector2 pos, string text, uint color, float scale)
        {
            if (Texts.Count > 30) Texts.RemoveAt(0);
            Texts.Add(new FloatText { Pos = pos, Text = text, Life = 0.9f, MaxLife = 0.9f, Color = color, Scale = scale });
        }
        void Burst(Vector2 pos, int count, float minS, float maxS, float life, float size, uint a, uint b, float dirAngle = float.NaN, float spread = 0)
        {
            if (!Settings.VisualEffects) count = Math.Max(1, count / 3);
            if (float.IsNaN(dirAngle)) { Particles.Burst(pos, count, minS, maxS, life, size, a, b); return; }
            for (int i = 0; i < count; i++)
            {
                float ang = dirAngle + (Particles.Rand() - 0.5f) * 2 * spread;
                Particles.Emit(pos, Vector2.FromAngle(ang) * Particles.Range(minS, maxS), life, size, Colors.Lerp(a, b, Particles.Rand()));
            }
        }

        // ------------------------------------------------------------------ rendering
        public void BuildBackground(PixelRenderer r)
        {
            var save = new ShapeDrawer(r) { Glow = false };
            r.Additive = false; r.ResetClip(); r.Clear(Colors.Background);
            r.SetClip(GameConfig.ArenaL, GameConfig.ArenaT, GameConfig.ArenaR, GameConfig.ArenaB);
            uint minor = 0xFF0C0E1C, major = 0xFF14182C;
            for (int x = GameConfig.ArenaL; x <= GameConfig.ArenaR; x += 40)
                save.Line(x, GameConfig.ArenaT, x, GameConfig.ArenaB, ((x - GameConfig.ArenaL) / 40) % 5 == 0 ? major : minor, LineAlgorithm.Bresenham);
            for (int y = GameConfig.ArenaT; y <= GameConfig.ArenaB; y += 40)
                save.Line(GameConfig.ArenaL, y, GameConfig.ArenaR, y, ((y - GameConfig.ArenaT) / 40) % 5 == 0 ? major : minor, LineAlgorithm.Bresenham);
            var rng = new Random(77);
            for (int i = 0; i < 140; i++) r.Plot(rng.Next(GameConfig.ArenaL, GameConfig.ArenaR), rng.Next(GameConfig.ArenaT, GameConfig.ArenaB), 0xFF2A2F55);
            // central ring decoration (Midpoint circle + Bresenham circle)
            var c = GameConfig.ArenaCenter;
            CircleAlgorithms.Midpoint((int)c.X, (int)c.Y, 150, (x, y) => r.Plot(x, y, 0xFF10132A));
            CircleAlgorithms.Bresenham((int)c.X, (int)c.Y, 152, (x, y) => r.Plot(x, y, 0xFF0D1024));
            r.ResetClip();
            background = new uint[r.Pixels.Length]; Array.Copy(r.Pixels, background, r.Pixels.Length);
        }

        public void Render(ShapeDrawer d)
        {
            var r = d.R;
            d.Glow = Settings.VisualEffects;
            d.LineAlgo = Settings.LineAlgo; d.CircleAlgo = Settings.CircleAlgo; d.FillAlgo = Settings.FillAlgo;
            if (background == null || background.Length != r.Pixels.Length) BuildBackground(r);
            Array.Copy(background, r.Pixels, background.Length);
            r.Additive = false;
            Vector2 cam = Settings.MotionEffects ? Shake.Offset : Vector2.Zero;
            // arena border (neon, Bresenham lines through the selected algorithm)
            r.ResetClip();
            uint border = 0xFF1F6FFF;
            d.NeonLine(GameConfig.ArenaL, GameConfig.ArenaT, GameConfig.ArenaR, GameConfig.ArenaT, border);
            d.NeonLine(GameConfig.ArenaR, GameConfig.ArenaT, GameConfig.ArenaR, GameConfig.ArenaB, border);
            d.NeonLine(GameConfig.ArenaR, GameConfig.ArenaB, GameConfig.ArenaL, GameConfig.ArenaB, border);
            d.NeonLine(GameConfig.ArenaL, GameConfig.ArenaB, GameConfig.ArenaL, GameConfig.ArenaT, border);
            // viewport clipping to the arena for everything inside
            r.SetClip(GameConfig.ArenaL + 1, GameConfig.ArenaT + 1, GameConfig.ArenaR - 1, GameConfig.ArenaB - 1);

            RenderPowerUps(d, cam);
            RenderEnemies(d, cam);
            RenderProjectiles(d, cam);
            RenderPlayer(d, cam);
            RenderSpecial(d, cam);
            foreach (var x in Explosions) x.Render(d, cam);
            Particles.Render(d);
            r.ResetClip();
        }

        void RenderPowerUps(ShapeDrawer d, Vector2 cam)
        {
            foreach (var u in PowerUps.Active)
            {
                if (u.Life < 3f && !u.Collecting && ((int)(u.Age * 8)) % 2 == 0) continue;
                uint c = PowerUp.ColorOf(u.Type);
                float bob = (float)Math.Sin(u.Age * 4) * 3f;
                float s = u.Collecting ? 1f + u.CollectTime * 6f : 1f;
                float fade = u.Collecting ? 1f - u.CollectTime / 0.25f : 1f;
                int cx = (int)(u.Position.X + cam.X), cy = (int)(u.Position.Y + cam.Y + bob);
                uint cc = Colors.WithAlpha(c, fade);
                d.NeonCircle(cx, cy, (int)(14 * s), cc);
                // rotating hexagon ring (rotation matrix)
                var m = Matrix3x3.Translation(cx, cy) * Matrix3x3.Rotation(u.Age * 1.5) * Matrix3x3.Scaling(s, s);
                var hex = GeometryTransformer.Transform(GeometryTransformer.RegularPolygon(6, 18), m);
                d.PolygonOutline(hex, Colors.WithAlpha(c, 0.55 * fade), false);
                // icon
                switch (u.Type)
                {
                    case PowerUpType.Health: d.Line(cx - 6, cy, cx + 6, cy, cc, LineAlgorithm.DDA); d.Line(cx, cy - 6, cx, cy + 6, cc, LineAlgorithm.DDA); break;
                    case PowerUpType.RapidFire: d.Line(cx - 6, cy - 6, cx, cy, cc); d.Line(cx, cy, cx - 6, cy + 6, cc); d.Line(cx + 1, cy - 6, cx + 7, cy, cc); d.Line(cx + 7, cy, cx + 1, cy + 6, cc); break;
                    case PowerUpType.Shield: d.Circle(cx, cy, 6, cc); break;
                    case PowerUpType.MultiShot: d.Line(cx, cy + 6, cx - 6, cy - 6, cc); d.Line(cx, cy + 6, cx, cy - 7, cc); d.Line(cx, cy + 6, cx + 6, cy - 6, cc); break;
                    default: d.Line(cx - 6, cy + 5, cx, cy - 6, cc); d.Line(cx, cy - 6, cx + 6, cy + 5, cc); d.Line(cx - 4, cy + 1, cx + 4, cy + 1, cc); break;
                }
            }
        }

        void RenderEnemies(ShapeDrawer d, Vector2 cam)
        {
            foreach (var e in Enemies.Active)
            {
                uint c = e.Color;
                float flash = e.HitFlash > 0 ? 1f : 0f;
                if (e.Dying) { c = Colors.Lerp(c, Colors.White, 0.8); }
                else if (flash > 0) c = Colors.Lerp(c, Colors.White, 0.7);
                uint fill = Colors.Argb(e.Spawning ? 70 : 110, Colors.Scale(c, 0.45));
                if (e.Dying) fill = Colors.Argb(200, Colors.White);
                // spawn warning ring
                if (e.Spawning)
                {
                    float k = e.SpawnTime / e.SpawnDuration;
                    d.Circle((int)(e.Position.X + cam.X), (int)(e.Position.Y + cam.Y), (int)(e.ShapeRadius * (2.2f - 1.2f * k)), Colors.WithAlpha(c, 0.6));
                }
                var pts = new PointD[e.WorldD.Length];
                for (int i = 0; i < pts.Length; i++) pts[i] = new PointD(e.WorldD[i].X + cam.X, e.WorldD[i].Y + cam.Y);
                d.FillPolygon(pts, fill, c);
                if (e.IsCircle) d.NeonCircle((int)(e.Position.X + cam.X), (int)(e.Position.Y + cam.Y), (int)Math.Max(1, e.Radius * e.Scale), c);
                else d.PolygonOutline(pts, c, true);
                if (e.Type == EnemyType.Elite || e.Type == EnemyType.Boss)
                {
                    // mirrored inner pattern: reflected + rotated inner polygon (reflection matrix)
                    var m = Matrix3x3.AboutPivot(Matrix3x3.ReflectionVertical() * Matrix3x3.Rotation(e.Clock * 1.2), e.Position.X + cam.X, e.Position.Y + cam.Y);
                    var inner = GeometryTransformer.Transform(pts, Matrix3x3.AboutPivot(Matrix3x3.Scaling(0.55, 0.55), e.Position.X + cam.X, e.Position.Y + cam.Y));
                    inner = GeometryTransformer.Transform(inner, m);
                    d.PolygonOutline(inner, Colors.WithAlpha(c, 0.7), false);
                }
                if (e.Type == EnemyType.Boss && e.TelegraphTime > 0 && e.Phase != 1)
                    d.Line(e.Position.X + cam.X, e.Position.Y + cam.Y, Player.Position.X + cam.X, Player.Position.Y + cam.Y, Colors.WithAlpha(Colors.Red, 0.55), LineAlgorithm.DDA);
                if (e.Type == EnemyType.Boss && !e.Dying && e.Phase == 3)
                {
                    // shear-distorted outer ring flicker (shear matrix) for the final phase
                    var sh = Matrix3x3.AboutPivot(Matrix3x3.ShearHorizontal(0.25 * Math.Sin(e.Clock * 6)), e.Position.X + cam.X, e.Position.Y + cam.Y);
                    d.PolygonOutline(GeometryTransformer.Transform(pts, sh), Colors.WithAlpha(Colors.Orange, 0.6), false);
                }
            }
        }

        void RenderProjectiles(ShapeDrawer d, Vector2 cam)
        {
            foreach (var b in Projectiles.Active)
            {
                if (Settings.MotionEffects) b.Trail.Render(d, b.Color);
                if (b.Owner == ProjectileOwner.Player)
                {
                    Vector2 t = b.Velocity.Normalized * 16f;
                    d.NeonLine(b.Position.X + cam.X, b.Position.Y + cam.Y, b.Position.X + cam.X - t.X, b.Position.Y + cam.Y - t.Y, b.Color);
                }
                else d.NeonCircle((int)(b.Position.X + cam.X), (int)(b.Position.Y + cam.Y), 4, b.Color);
            }
        }

        void RenderPlayer(ShapeDrawer d, Vector2 cam)
        {
            var p = Player;
            if (!p.Alive) return;
            if (Settings.MotionEffects) p.Trail.Render(d, Colors.Cyan);
            bool blink = p.Invulnerable > 0 && ((int)(p.Invulnerable * 14)) % 2 == 0;
            // weapon indicator (dotted aim line)
            Vector2 dir = Vector2.FromAngle(p.Angle);
            for (int i = 0; i < 6; i++)
            {
                Vector2 a = p.Position + dir * (40 + i * 16), b = p.Position + dir * (44 + i * 16);
                d.Line(a.X + cam.X, a.Y + cam.Y, b.X + cam.X, b.Y + cam.Y, Colors.WithAlpha(Colors.Cyan, 0.35 - i * 0.05), LineAlgorithm.DDA);
            }
            if (!blink)
            {
                var pts = new PointD[4];
                for (int i = 0; i < 4; i++) pts[i] = new PointD(p.WorldD[i].X + cam.X, p.WorldD[i].Y + cam.Y);
                uint c = p.HitFlash > 0 ? Colors.Red : Colors.Cyan;
                d.FillPolygon(pts, Colors.Argb(120, Colors.Scale(c, 0.5)), c);
                d.PolygonOutline(pts, c, true);
                if (p.Thrusting)
                {
                    Vector2 back = p.Position - dir * 14f;
                    float fl = 10 + (float)Math.Sin(Time * 60) * 4;
                    d.Line(back.X + cam.X, back.Y + cam.Y, back.X - dir.X * fl + cam.X, back.Y - dir.Y * fl + cam.Y, Colors.Orange, LineAlgorithm.Midpoint);
                }
            }
            if (p.HasShield)
            {
                bool dim = p.ShieldTime < 2f && ((int)(p.ShieldTime * 6)) % 2 == 0;
                d.NeonCircle((int)(p.Position.X + cam.X), (int)(p.Position.Y + cam.Y), 26, Colors.WithAlpha(Colors.Cyan, dim ? 0.3 : 0.9));
                d.Circle((int)(p.Position.X + cam.X), (int)(p.Position.Y + cam.Y), 29, Colors.WithAlpha(Colors.Cyan, 0.3), CircleAlgorithm.Bresenham);
            }
        }

        void RenderSpecial(ShapeDrawer d, Vector2 cam)
        {
            if (!SpecialActive) return;
            float t = SpecialRadius / SpecialMaxRadius;
            float fade = 1f - EasingFunctions.EaseInQuad(Math.Min(1f, t));
            int cx = (int)(SpecialOrigin.X + cam.X), cy = (int)(SpecialOrigin.Y + cam.Y);
            bool add = d.R.Additive; d.R.Additive = true;
            for (int k = 0; k < 4; k++) d.Circle(cx, cy, (int)SpecialRadius - k * 3, Colors.WithAlpha(k % 2 == 0 ? Colors.Magenta : Colors.Cyan, fade * (1 - k * 0.2)), CircleAlgorithm.Midpoint);
            d.Circle(cx, cy, (int)(SpecialRadius * 0.82f), Colors.WithAlpha(Colors.Purple, fade * 0.7), CircleAlgorithm.Bresenham);
            d.Ellipse(cx, cy, (int)(SpecialRadius * 1.0f), (int)(SpecialRadius * 0.6f), Colors.WithAlpha(Colors.White, fade * 0.35));
            for (int i = 0; i < 24; i++)
            {
                float a = i * (float)(Math.PI / 12) + SpecialRadius * 0.004f;
                Vector2 u = Vector2.FromAngle(a);
                d.Line(cx + u.X * SpecialRadius * 0.7f, cy + u.Y * SpecialRadius * 0.7f, cx + u.X * SpecialRadius, cy + u.Y * SpecialRadius, Colors.WithAlpha(Colors.Magenta, fade * 0.8), LineAlgorithm.DDA);
            }
            d.R.Additive = add;
        }
    }
}
