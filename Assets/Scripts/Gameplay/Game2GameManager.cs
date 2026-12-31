using System;
using System.Collections.Generic;
using UnityEngine;
using Game2.Core;

namespace Game2.Gameplay
{
    public enum GameScreenState
    {
        Lobby,
        Character,
        TowerWall,
        ChapterMap,
        Battle,
        Upgrade,
        Pause,
        Settings,
        Victory,
        Defeat
    }

    public class Game2GameManager : MonoBehaviour
    {
        public Game2SpriteCatalog SpriteCatalog;
        public Camera MainCamera;
        public Game2Battlefield Battlefield;
        public ProceduralAudioService Audio;

        public GameConfigData Config { get; private set; }
        public GameSaveData Save { get; private set; }
        public RhythmJudge Rhythm { get; private set; }
        public ChainSystem Chain { get; private set; }

        public GameScreenState CurrentState { get; private set; } = GameScreenState.Lobby;
        public GameScreenState StateBeforeSettings { get; private set; } = GameScreenState.Lobby;

        // Battle state
        public int CurrentWaveIndex { get; private set; } // 0..5
        public int TotalWaves => Config != null ? Config.waves.Count : 6;
        public float WallHp { get; private set; }
        public float WallMaxHp { get; private set; }
        public int BattleGold { get; private set; }
        public int RepairsThisWave { get; private set; }
        public float UpgradeCountdown { get; private set; }
        public bool BossActive { get; private set; }
        public bool BossDead { get; private set; }
        public float BossHp { get; private set; }
        public float BossMaxHp { get; private set; }
        public bool BossWeakpointActive { get; private set; }
        public bool BossTelegraphActive { get; private set; }
        public float BossTelegraphProgress { get; private set; }
        public int BossWeakpointHits { get; private set; }
        public float BossStunRemaining { get; private set; }
        public int LastChainDelta { get; private set; }
        public float LastChainDeltaTimer { get; private set; }
        public float WallHitAlertTimer { get; private set; }
        public int RealShieldBreaks { get; private set; }
        public double BattleRealtime => _battleRealtime;
        public EnemyUnit CurrentTarget { get; private set; }
        public RhythmGrade LastGrade { get; private set; } = RhythmGrade.None;

        public float HeroDamageMult { get; private set; } = 1f;
        public float TowerDamageMult { get; private set; } = 1f;
        public readonly Dictionary<UpgradeCardId, int> CardPurchases = new Dictionary<UpgradeCardId, int>();

        // Telemetry
        public int LastEarnedBlue { get; private set; }
        public int LastEarnedDiamond { get; private set; }
        public int LastStars { get; private set; }
        public float CurrentFps { get; private set; } = 60f;
        public float P95FrameMs { get; private set; } = 16.6f;
        private readonly List<float> _frameTimesMs = new List<float>(300);

        private readonly Queue<EnemyKind> _spawnQueue = new Queue<EnemyKind>();
        private float _spawnTimer;
        private bool _allWavesSpawned;
        private double _battleRealtime;
        private bool _firstWaveStarted;
        private float _bossTelegraphCooldown = 3.0f;
        private float _bossTelegraphTimer;
        private const float BossTelegraphDuration = 2.2f;
        private const float BossTelegraphInterval = 5.5f;

        public event Action<GameScreenState> OnStateChanged;
        public event Action OnHudUpdated;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            LoadConfigAndSave();
            Rhythm = new RhythmJudge(
                Config.rhythmCycleSeconds,
                Config.greatWindowMs,
                Config.goodWindowMs,
                Config.inputBufferMs,
                Config.missOverheatSeconds,
                Save.rhythmOffsetMs);
            Chain = new ChainSystem();

            if (MainCamera == null) MainCamera = Camera.main;
            if (Battlefield == null) Battlefield = gameObject.AddComponent<Game2Battlefield>();
            if (Audio == null) Audio = gameObject.AddComponent<ProceduralAudioService>();

            ApplySettingsToRuntime();
            Battlefield.Initialize(MainCamera, SpriteCatalog, Config);
            ShowLobbyDemoStand();
        }

        private void LoadConfigAndSave()
        {
            var jsonAsset = Resources.Load<TextAsset>("Config/game2_config");
            if (jsonAsset != null)
                Config = JsonUtility.FromJson<GameConfigData>(jsonAsset.text);
            if (Config == null || Config.waves == null || Config.waves.Count == 0)
                Config = GameConfigData.CreateDefault();

            Save = SaveService.Load();
        }

        public void ApplySettingsToRuntime()
        {
            if (Audio != null)
            {
                Audio.SetMusic(Save.music);
                Audio.SfxEnabled = Save.sfx;
            }
            if (Rhythm != null) Rhythm.OffsetMs = Save.rhythmOffsetMs;
            if (Battlefield != null) Battlefield.IsLowQuality = Save.quality == 0;
            QualitySettings.SetQualityLevel(Save.quality == 0 ? 0 : Mathf.Min(1, QualitySettings.names.Length - 1), false);
        }

        public void SetScreen(GameScreenState state)
        {
            if (state == GameScreenState.Settings && CurrentState != GameScreenState.Settings)
                StateBeforeSettings = CurrentState;
            CurrentState = state;
            OnStateChanged?.Invoke(state);
            OnHudUpdated?.Invoke();
        }

        public void ShowLobbyDemoStand()
        {
            Battlefield.ClearAllDynamicEntities();
            Battlefield.SetWallVisual(1f);
            Battlefield.SetTower(0, TowerKind.MachineGun, Mathf.Clamp(Save.towerMachineLevel, 1, 3));
            Battlefield.SetTower(1, TowerKind.Cannon, Mathf.Clamp(Save.towerCannonLevel, 1, 3));
            SetScreen(GameScreenState.Lobby);
        }

        public void StartNewBattle()
        {
            CardPurchases.Clear();
            HeroDamageMult = 1f + (Save.heroLevel - 1) * 0.10f + (Save.gunLevel - 1) * 0.12f;
            TowerDamageMult = 1f;
            WallMaxHp = Config.baseWallMaxHp + (Save.wallLevel - 1) * 400f;
            WallHp = WallMaxHp;
            BattleGold = Config.startBattleGold;
            RepairsThisWave = 0;
            CurrentWaveIndex = 0;
            BossActive = false;
            BossDead = false;
            BossHp = 0f;
            BossMaxHp = 0f;
            BossWeakpointActive = false;
            BossTelegraphActive = false;
            BossTelegraphProgress = 0f;
            BossWeakpointHits = 0;
            BossStunRemaining = 0f;
            _bossTelegraphCooldown = 3.0f;
            _bossTelegraphTimer = 0f;
            LastChainDelta = 0;
            LastChainDeltaTimer = 0f;
            WallHitAlertTimer = 0f;
            RealShieldBreaks = 0;
            LastGrade = RhythmGrade.None;
            _allWavesSpawned = false;
            _battleRealtime = 0.0;

            Chain.Reset();
            Chain.MissPenalty = 3;
            Chain.UltimateCost = Config.ultimateBaseCost;
            Rhythm.Reset(0.0);

            Battlefield.ClearAllDynamicEntities();
            Battlefield.SetWallVisual(1f);
            // Start with 1 free starter Machine Gun Lv1 on left slot so player sees tower support immediately
            Battlefield.SetTower(0, TowerKind.MachineGun, 1);
            Battlefield.SetTower(1, TowerKind.None, 0);

            SetScreen(GameScreenState.Battle);
            BeginWave(0);
        }

        public void BeginWave(int waveIndex)
        {
            CurrentWaveIndex = Mathf.Clamp(waveIndex, 0, Config.waves.Count - 1);
            RepairsThisWave = 0;
            _spawnQueue.Clear();

            var wave = Config.waves[CurrentWaveIndex];
            // Interleave entries nicely
            var counts = new List<(EnemyKind kind, int left)>();
            foreach (var e in wave.entries)
                counts.Add((e.kind, e.count));

            // Always put Boss first in Wave 6 so player sees it right away
            if (CurrentWaveIndex == Config.waves.Count - 1)
            {
                for (int i = 0; i < counts.Count; i++)
                {
                    if (counts[i].kind == EnemyKind.Boss && counts[i].left > 0)
                    {
                        _spawnQueue.Enqueue(EnemyKind.Boss);
                        counts[i] = (counts[i].kind, counts[i].left - 1);
                    }
                }
            }

            bool added = true;
            while (added)
            {
                added = false;
                for (int i = 0; i < counts.Count; i++)
                {
                    if (counts[i].left > 0)
                    {
                        _spawnQueue.Enqueue(counts[i].kind);
                        counts[i] = (counts[i].kind, counts[i].left - 1);
                        added = true;
                    }
                }
            }

            // Spawn opening cluster immediately on Wave 1 so battlefield feels dense right away (<0.5s)
            if (CurrentWaveIndex == 0 && _spawnQueue.Count >= 4)
            {
                float[] xs = { -2.4f, -0.8f, 0.9f, 2.3f };
                float[] ys = { -6.4f, -5.6f, -4.9f, -4.2f };
                for (int i = 0; i < 4; i++)
                {
                    var k = _spawnQueue.Dequeue();
                    Battlefield.SpawnEnemy(Config.GetEnemy(k), xs[i], ys[i]);
                }
            }

            _spawnTimer = 0.08f;
            _firstWaveStarted = true;
            OnHudUpdated?.Invoke();
        }

        public void StartNextWaveEarly()
        {
            if (CurrentState != GameScreenState.Upgrade) return;
            BattleGold += Config.earlyStartBonusGold;
            Audio.Play(SfxKind.Upgrade);
            SetScreen(GameScreenState.Battle);
            BeginWave(CurrentWaveIndex + 1);
        }

        public void TogglePause()
        {
            if (CurrentState == GameScreenState.Battle) SetScreen(GameScreenState.Pause);
            else if (CurrentState == GameScreenState.Pause) SetScreen(GameScreenState.Battle);
        }

        public void OpenSettings() => SetScreen(GameScreenState.Settings);

        public void CloseSettings()
        {
            SaveService.Save(Save);
            ApplySettingsToRuntime();
            SetScreen(StateBeforeSettings == GameScreenState.Settings ? GameScreenState.Lobby : StateBeforeSettings);
        }

        private void Update()
        {
            if (MainCamera != null && Screen.height > 0 && Screen.width > 0)
            {
                Game2Battlefield.FitCameraToAspect(MainCamera, (float)Screen.width / Screen.height);
            }

            // Track lightweight frame time stats
            float ftMs = Time.unscaledDeltaTime * 1000f;
            if (ftMs > 0f && ftMs < 500f)
            {
                CurrentFps = Mathf.Lerp(CurrentFps, 1000f / ftMs, 0.08f);
                if (_frameTimesMs.Count >= 300) _frameTimesMs.RemoveAt(0);
                _frameTimesMs.Add(ftMs);
                if (_frameTimesMs.Count >= 30)
                {
                    var sorted = new List<float>(_frameTimesMs);
                    sorted.Sort();
                    P95FrameMs = sorted[Mathf.Clamp(Mathf.FloorToInt(sorted.Count * 0.95f), 0, sorted.Count - 1)];
                }
            }

            if (CurrentState == GameScreenState.Battle)
            {
                TickBattle(Mathf.Min(Time.deltaTime, 0.05f));
            }
            else if (CurrentState == GameScreenState.Upgrade)
            {
                UpgradeCountdown -= Time.deltaTime;
                Battlefield.SetRhythmRingVisible(false);
                if (UpgradeCountdown <= 0f)
                {
                    SetScreen(GameScreenState.Battle);
                    BeginWave(CurrentWaveIndex + 1);
                }
                OnHudUpdated?.Invoke();
            }
            else if (CurrentState == GameScreenState.Pause ||
                     CurrentState == GameScreenState.Victory ||
                     CurrentState == GameScreenState.Defeat ||
                     (CurrentState == GameScreenState.Settings && (StateBeforeSettings == GameScreenState.Battle || StateBeforeSettings == GameScreenState.Pause)))
            {
                // True pause/modal freeze: do NOT advance _battleRealtime, enemies, rhythm ring, or FX!
                Battlefield.SetRhythmRingVisible(false);
            }
            else
            {
                // Keep hero alive/idling on wall in Lobby & meta submenus
                Battlefield.TickVisuals(Time.deltaTime, null, 0f, false, false, 0f);
            }
        }

        public void TickBattle(float dt)
        {
            _battleRealtime += dt;
            Chain.Tick(dt);
            if (LastChainDeltaTimer > 0f) LastChainDeltaTimer = Mathf.Max(0f, LastChainDeltaTimer - dt);
            if (WallHitAlertTimer > 0f) WallHitAlertTimer = Mathf.Max(0f, WallHitAlertTimer - dt);

            // Spawn enemies
            if (_spawnQueue.Count > 0 && Battlefield.ActiveEnemyCount < Config.maxAliveEnemies)
            {
                _spawnTimer -= dt;
                if (_spawnTimer <= 0f)
                {
                    var wave = Config.waves[CurrentWaveIndex];
                    var kind = _spawnQueue.Dequeue();
                    float laneX = kind == EnemyKind.Boss ? 0f : UnityEngine.Random.Range(-Game2Battlefield.LaneHalfWidth, Game2Battlefield.LaneHalfWidth);
                    var unit = Battlefield.SpawnEnemy(Config.GetEnemy(kind), laneX, Game2Battlefield.SpawnY);
                    if (unit != null && kind == EnemyKind.Boss)
                    {
                        BossActive = true;
                        BossMaxHp = unit.MaxHp;
                        BossHp = unit.Hp;
                        BossWeakpointActive = true;
                        BossTelegraphActive = false;
                        BossTelegraphProgress = 0f;
                        BossWeakpointHits = 0;
                        BossStunRemaining = 0f;
                        _bossTelegraphCooldown = 3.0f;
                        _bossTelegraphTimer = 0f;
                    }
                    _spawnTimer = Mathf.Clamp(UnityEngine.Random.Range(wave.spawnIntervalMin, wave.spawnIntervalMax) * 0.68f, 0.42f, 0.85f);
                }
            }
            else if (_spawnQueue.Count == 0 && CurrentWaveIndex == Config.waves.Count - 1)
            {
                _allWavesSpawned = true;
            }

            // Pick auto-target
            CurrentTarget = Battlefield.PickPriorityTarget();

            // Move enemies & climb solid wall
            var active = Battlefield.GetActiveEnemies();
            bool sawBoss = false;
            for (int i = 0; i < active.Count; i++)
            {
                var e = active[i];
                e.AnimTimer += dt * (e.Def.moveSpeed * 7.5f);
                if (e.ClimbFrames != null && e.ClimbFrames.Length == 4)
                {
                    var sp = e.ClimbFrames[((int)e.AnimTimer) % 4];
                    if (sp != null) e.Body.sprite = sp;
                }

                if (e.HitFlashTimer > 0f)
                {
                    e.HitFlashTimer -= dt;
                    e.Body.color = e.HitFlashTimer > 0f ? new Color(1f, 0.8f, 0.75f) : Color.white;
                }

                if (e.StunTimer > 0f)
                {
                    e.StunTimer = Mathf.Max(0f, e.StunTimer - dt);
                    e.Body.color = new Color(0.95f, 0.95f, 0.4f);
                    if (e.Def.kind == EnemyKind.Boss)
                    {
                        sawBoss = true;
                        BossHp = e.Hp;
                        BossStunRemaining = e.StunTimer;
                        BossWeakpointActive = false;
                        BossTelegraphActive = false;
                        BossTelegraphProgress = 0f;
                        Battlefield.UpdateBossTelegraphVisual(e, false, 0f, true, e.StunTimer, (float)_battleRealtime);
                    }
                    Battlefield.UpdateEnemyVisualTransform(e);
                    continue;
                }

                if (e.Y < Game2Battlefield.WallTopY)
                {
                    float speedUnits = e.Def.moveSpeed * 1.15f;
                    e.Y = Mathf.Min(Game2Battlefield.WallTopY, e.Y + speedUnits * dt);
                    e.Climbing = e.Y >= Game2Battlefield.WallFootY;
                }
                else
                {
                    // Attack wall at battlement
                    e.AttackTimer -= dt;
                    if (e.AttackTimer <= 0f)
                    {
                        e.AttackTimer = e.Def.attackInterval;
                        Vector3 hitPos = new Vector3(e.X, Game2Battlefield.WallTopY + 0.35f, 0f);
                        ApplyWallDamage(e.Def.wallDamage, hitPos);
                        Battlefield.SpawnFx("fx_wall_spark", hitPos, 0.32f, 0.32f, 0.68f, Color.white);
                        Audio.Play(SfxKind.WallHit);
                        if (CurrentState != GameScreenState.Battle) return;
                    }
                }

                if (e.Def.kind == EnemyKind.Boss)
                {
                    sawBoss = true;
                    BossHp = e.Hp;
                    BossStunRemaining = 0f;
                    BossWeakpointActive = true;
                    BossWeakpointHits = e.WeakpointGreatHits;

                    // Boss telegraph windup -> heavy wall slam unless stunned by 3 Greats!
                    if (BossTelegraphActive)
                    {
                        _bossTelegraphTimer += dt;
                        BossTelegraphProgress = Mathf.Clamp01(_bossTelegraphTimer / BossTelegraphDuration);
                        if (_bossTelegraphTimer >= BossTelegraphDuration)
                        {
                            BossTelegraphActive = false;
                            BossTelegraphProgress = 0f;
                            _bossTelegraphTimer = 0f;
                            _bossTelegraphCooldown = BossTelegraphInterval;
                            Vector3 slamPos = new Vector3(e.X, Game2Battlefield.WallTopY + 0.3f, 0f);
                            Battlefield.SpawnLayeredBlast(slamPos, 1.05f, new Color(1f, 0.38f, 0.22f), new Color(1f, 0.20f, 0.14f), 8, 3);
                            ApplyWallDamage(e.Def.wallDamage * 1.4f, slamPos);
                            Audio.Play(SfxKind.WallHit);
                            if (CurrentState != GameScreenState.Battle) return;
                        }
                    }
                    else
                    {
                        _bossTelegraphCooldown -= dt;
                        if (_bossTelegraphCooldown <= 0f)
                        {
                            BossTelegraphActive = true;
                            _bossTelegraphTimer = 0f;
                            BossTelegraphProgress = 0.02f;
                        }
                    }

                    Battlefield.UpdateBossTelegraphVisual(e, BossTelegraphActive, BossTelegraphProgress, false, 0f, (float)_battleRealtime);
                }

                Battlefield.UpdateEnemyVisualTransform(e);
            }
            if (!sawBoss)
            {
                BossTelegraphActive = false;
                BossTelegraphProgress = 0f;
                BossStunRemaining = 0f;
            }

            // Update Towers (independent auto-fire)
            TickTowers(dt);

            // Update Projectiles
            TickProjectiles(dt);

            // Visuals + ALWAYS-VISIBLE multi-layer target rhythm ring + overheat state
            float beatProg = Rhythm.GetBeatProgress01(_battleRealtime);
            bool overheated = Rhythm.IsOverheated(_battleRealtime);
            float ohProg = Rhythm.GetOverheatProgress01(_battleRealtime);
            Battlefield.TickVisuals(dt, CurrentTarget, beatProg, true, overheated, ohProg);

            // Wave clear / Victory check
            if (_firstWaveStarted && _spawnQueue.Count == 0 && Battlefield.ActiveEnemyCount == 0)
            {
                if (CurrentWaveIndex < Config.waves.Count - 1)
                {
                    UpgradeCountdown = Config.betweenWaveSeconds;
                    SetScreen(GameScreenState.Upgrade);
                }
                else if (CombatRules.CheckVictory(_allWavesSpawned, Battlefield.ActiveEnemyCount, BossDead || !BossActive))
                {
                    FinishVictory();
                }
            }

            OnHudUpdated?.Invoke();
        }

        public void OnRhythmTap()
        {
            if (CurrentState != GameScreenState.Battle) return;
            var res = Rhythm.JudgeTap(_battleRealtime);
            if (!res.Accepted) return;

            FireHeroShot(res.Grade);
        }

        /// <summary>
        /// Drives the REAL RhythmJudge with exact deterministic millisecond offsets relative to the next beat cycle.
        /// Great: +20ms (<=90ms), Good: +140ms (91-210ms), Miss: +260ms (>210ms).
        /// </summary>
        public RhythmEvalResult TriggerDeterministicTap(RhythmGrade desiredGrade)
        {
            if (CurrentState != GameScreenState.Battle)
                return new RhythmEvalResult(RhythmGrade.None, 0f, -1, false);

            int nextCycle = Mathf.Max(1, Rhythm.GetCurrentCycleIndex(_battleRealtime) + 1);
            double offsetSec = desiredGrade switch
            {
                RhythmGrade.Great => 0.020,
                RhythmGrade.Good => 0.140,
                _ => 0.260
            };
            double targetTime = nextCycle * Rhythm.CycleSeconds + (Rhythm.OffsetMs * 0.001) + offsetSec;
            if (targetTime <= _battleRealtime)
                targetTime += Rhythm.CycleSeconds;
            _battleRealtime = targetTime;

            // Ensure any previous overheat has cleared before evaluating the new deterministic tap
            if (Rhythm.IsOverheated(_battleRealtime))
                _battleRealtime += Rhythm.OverheatSeconds + 0.05;

            var res = Rhythm.JudgeTap(_battleRealtime);
            if (res.Accepted) FireHeroShot(res.Grade);
            return res;
        }

        public void ResetBossTelegraphForCapture()
        {
            BossTelegraphActive = false;
            BossTelegraphProgress = 0f;
            _bossTelegraphTimer = 0f;
            _bossTelegraphCooldown = 4.0f;
            var active = Battlefield.GetActiveEnemies();
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].Def.kind == EnemyKind.Boss)
                    Battlefield.UpdateBossTelegraphVisual(active[i], false, 0f, false, 0f, (float)_battleRealtime);
            }
            OnHudUpdated?.Invoke();
        }

        public void ForceBossTelegraphForCapture(float progress01 = 0.65f)
        {
            BossTelegraphActive = true;
            BossTelegraphProgress = Mathf.Clamp01(progress01);
            _bossTelegraphTimer = BossTelegraphProgress * BossTelegraphDuration;
            _bossTelegraphCooldown = 0f;
            var active = Battlefield.GetActiveEnemies();
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].Def.kind == EnemyKind.Boss)
                    Battlefield.UpdateBossTelegraphVisual(active[i], true, BossTelegraphProgress, false, 0f, (float)_battleRealtime);
            }
            OnHudUpdated?.Invoke();
        }

        public void ForceHeroShotForCapture(RhythmGrade grade)
        {
            if (CurrentState != GameScreenState.Battle) return;
            if (grade == RhythmGrade.Miss)
                Rhythm.TriggerOverheat(_battleRealtime);
            FireHeroShot(grade);
        }

        private void FireHeroShot(RhythmGrade grade)
        {
            LastGrade = grade;
            int chainBefore = Chain.CurrentChain;
            Chain.ApplyGrade(grade);
            LastChainDelta = Chain.CurrentChain - chainBefore;
            LastChainDeltaTimer = 0.85f;
            Battlefield.ShowJudgment(grade, LastChainDelta);
            Battlefield.TriggerHeroShootPose(false);
            if (grade == RhythmGrade.Miss)
                Battlefield.SpawnOverheatSmokeAtHero();
            else
                Battlefield.SpawnFx("fx_muzzle", Battlefield.GetHeroMuzzlePos(), 0.16f, 0.28f, 0.45f, Color.white);

            Audio.Play(grade == RhythmGrade.Great ? SfxKind.Great : (grade == RhythmGrade.Good ? SfxKind.Good : SfxKind.Miss), Chain.CurrentChain);
            if (grade == RhythmGrade.Great && Save.vibration) Battlefield.ShakeScreen(0.08f);

            var target = CurrentTarget ?? Battlefield.PickPriorityTarget();
            if (target == null) return;

            bool pierce = Chain.ActiveTier >= MilestoneTier.Pierce25;
            float dmg = Config.heroBaseDamage * HeroDamageMult;
            Battlefield.SpawnProjectile(Battlefield.GetHeroMuzzlePos(), target, true, false, pierce, 18f, dmg, 0f, 0f, grade);

            // Milestone 10: Ricochet 1 extra nearby enemy
            if (Chain.ActiveTier == MilestoneTier.Ricochet10 && grade != RhythmGrade.Miss)
            {
                var others = Battlefield.GetActiveEnemies();
                for (int i = 0; i < others.Count; i++)
                {
                    if (others[i] != target)
                    {
                        Battlefield.SpawnProjectile(target.Go.transform.position + Vector3.up * 0.5f, others[i], true, false, false, 16f, dmg * 0.45f, 0f, 0f, grade);
                        break;
                    }
                }
            }

            // Milestone 50: Chain Lightning hits up to 3 targets
            if (Chain.ActiveTier >= MilestoneTier.ChainLightning50 && grade == RhythmGrade.Great)
            {
                var others = Battlefield.GetActiveEnemies();
                int zapped = 0;
                for (int i = 0; i < others.Count && zapped < 3; i++)
                {
                    var o = others[i];
                    if (!o.Active) continue;
                    Battlefield.SpawnFx("fx_lightning", o.Go.transform.position + Vector3.up * 0.8f, 0.26f, 0.35f, 0.55f, Color.white);
                    ApplyDirectDamageToEnemy(o, dmg * 0.4f, RhythmGrade.Good, isHero: true);
                    zapped++;
                }
            }

            OnHudUpdated?.Invoke();
        }

        public bool TryCastUltimate()
        {
            if (CurrentState != GameScreenState.Battle) return false;
            if (!Chain.TryConsumeUltimate()) return false;

            var active = Battlefield.GetActiveEnemies();
            Battlefield.TriggerUltimateSequence(active);
            Audio.Play(SfxKind.Explosion);

            float ultDmg = Config.ultimateDamage * HeroDamageMult;
            for (int i = 0; i < active.Count; i++)
            {
                var e = active[i];
                if (!e.Active) continue;
                ApplyDirectDamageToEnemy(e, ultDmg, RhythmGrade.Great, isHero: true);
            }
            OnHudUpdated?.Invoke();
            return true;
        }

        private void TickTowers(float dt)
        {
            for (int i = 0; i < Battlefield.Towers.Length; i++)
            {
                var slot = Battlefield.Towers[i];
                if (slot.Kind == TowerKind.None || slot.Level <= 0) continue;

                slot.FireTimer -= dt;
                if (slot.FireTimer > 0f) continue;

                var target = Battlefield.PickPriorityTarget();
                if (target == null) continue;

                var def = Config.GetTower(slot.Kind);
                float dmg = def.baseDamage * TowerDamageMult;
                if (slot.Level >= 2) dmg *= def.level2DamageMult;
                if (slot.Kind == TowerKind.MachineGun)
                    dmg *= (1f + (Save.towerMachineLevel - 1) * 0.12f);
                else
                    dmg *= (1f + (Save.towerCannonLevel - 1) * 0.12f);

                float rate = def.fireRate;
                if (slot.Kind == TowerKind.MachineGun && slot.Level >= 3 && Chain.CurrentChain >= 20)
                    rate *= 1.25f;

                float blast = def.blastRadiusNorm * Game2Battlefield.WorldWidth;
                if (slot.Kind == TowerKind.Cannon && slot.Level >= 3)
                    blast *= def.level3BlastMult;

                float kb = (slot.Kind == TowerKind.Cannon && slot.Level >= 3) ? def.level3Knockback * 16f : 0f;
                bool pierce = slot.Kind == TowerKind.MachineGun && slot.Level >= 3 && def.level3Pierce;

                Battlefield.SpawnProjectile(slot.BasePos + Vector3.down * 0.25f, target, false, slot.Kind == TowerKind.Cannon, pierce, slot.Kind == TowerKind.Cannon ? 9.5f : 16f, dmg, blast, kb, RhythmGrade.Good);
                slot.Recoil = 1f;
                slot.FireTimer = 1f / Mathf.Max(0.2f, rate);
                Audio.Play(SfxKind.TowerShot);
            }
        }

        private void TickProjectiles(float dt)
        {
            var pool = Battlefield.GetActiveProjectiles();
            for (int i = 0; i < pool.Count; i++)
            {
                var b = pool[i];
                if (!b.Active) continue;
                b.Life -= dt;
                if (b.Target != null && b.Target.Active)
                    b.TargetPos = b.Target.Go.transform.position + Vector3.up * 0.55f;

                Vector3 dir = b.TargetPos - b.Go.transform.position;
                float dist = dir.magnitude;
                float step = b.Speed * dt;
                if (dist > 0.05f)
                {
                    b.Go.transform.position += dir.normalized * Mathf.Min(step, dist);
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    b.Go.transform.rotation = Quaternion.Euler(0, 0, angle);
                }

                if (dist <= step + 0.25f || b.Life <= 0f)
                {
                    ResolveProjectileImpact(b);
                    b.Active = false;
                    b.Go.SetActive(false);
                }
            }
        }

        private void ResolveProjectileImpact(ProjectileUnit b)
        {
            if (b.IsCannon && b.BlastRadius > 0f)
            {
                Battlefield.SpawnLayeredBlast(b.TargetPos, 0.95f, new Color(1f, 0.92f, 0.65f), new Color(1f, 0.55f, 0.15f), 8, 3);
                Audio.Play(SfxKind.Explosion);
                var active = Battlefield.GetActiveEnemies();
                for (int i = 0; i < active.Count; i++)
                {
                    var e = active[i];
                    if (Vector2.Distance(e.Go.transform.position, b.TargetPos) <= b.BlastRadius)
                    {
                        ApplyDirectDamageToEnemy(e, b.Damage, b.Grade, isHero: false);
                        if (b.Knockback > 0f && e.Active)
                            e.Y = Mathf.Max(Game2Battlefield.SpawnY, e.Y - b.Knockback);
                    }
                }
                return;
            }

            if (b.Target != null && b.Target.Active)
            {
                ApplyDirectDamageToEnemy(b.Target, b.Damage, b.Grade, b.FromHero);
            }

            if (b.Pierce && b.PierceLeft > 0)
            {
                var active = Battlefield.GetActiveEnemies();
                int hit = 0;
                for (int i = 0; i < active.Count && hit < b.PierceLeft; i++)
                {
                    var e = active[i];
                    if (e == b.Target || !e.Active) continue;
                    ApplyDirectDamageToEnemy(e, b.Damage * 0.65f, b.Grade, b.FromHero);
                    hit++;
                }
            }
        }

        public void ApplyDirectDamageToEnemy(EnemyUnit e, float baseDamage, RhythmGrade grade, bool isHero)
        {
            if (e == null || !e.Active) return;

            HitResolution res;
            if (isHero)
            {
                res = CombatRules.ResolveHeroHit(
                    e.Def,
                    ref e.Hp,
                    ref e.HasShield,
                    ref e.WeakpointGreatHits,
                    baseDamage,
                    grade,
                    e.Def.kind == EnemyKind.Boss && BossWeakpointActive);
            }
            else
            {
                res = CombatRules.ResolveTowerHit(e.Def, ref e.Hp, e.HasShield, baseDamage);
            }

            e.HitFlashTimer = 0.08f;

            if (res.WasBlockedByShield)
            {
                Battlefield.SpawnFx("fx_ice", e.Go.transform.position + Vector3.up * 0.65f, 0.24f, 0.28f, 0.48f, new Color(0.55f, 0.90f, 1f));
                Battlefield.ShowCalloutText(e.Go.transform.position, "CHẶN!", new Color(0.68f, 0.90f, 1f), 1.35f);
                return;
            }

            if (res.BrokeShield)
            {
                RealShieldBreaks++;
                Audio.Play(SfxKind.ShieldBreak);
                Battlefield.SpawnFx("fx_shield_break", e.Go.transform.position + Vector3.up * 0.65f, 0.52f, 0.48f, 1.15f, Color.white);
                Battlefield.SpawnLayeredBlast(e.Go.transform.position + Vector3.up * 0.65f, 0.85f, new Color(0.45f, 0.96f, 1f), new Color(0.25f, 0.78f, 1f), 8, 2);
                Battlefield.ShowCalloutText(e.Go.transform.position, "VỠ KHIÊN!", new Color(0.38f, 0.96f, 1f), 2.75f);
                Battlefield.ShakeScreen(0.14f);
            }

            if (e.Def.kind == EnemyKind.Boss && BossWeakpointActive && grade == RhythmGrade.Great && !res.TriggeredBossStun)
            {
                BossWeakpointHits = e.WeakpointGreatHits;
                Battlefield.TriggerWeakpointPunch();
                Battlefield.ShowCalloutText(e.Go.transform.position, $"ĐIỂM YẾU {e.WeakpointGreatHits}/3!", new Color(1f, 0.86f, 0.22f), 2.55f);
            }

            if (res.TriggeredBossStun)
            {
                e.StunTimer = e.Def.stunDuration;
                BossWeakpointHits = 0;
                BossStunRemaining = e.StunTimer;
                BossTelegraphActive = false;
                BossTelegraphProgress = 0f;
                _bossTelegraphTimer = 0f;
                _bossTelegraphCooldown = BossTelegraphInterval;
                Audio.Play(SfxKind.BossStun);
                Battlefield.ClearCalloutsContaining("ĐIỂM YẾU");
                Battlefield.SpawnLayeredBlast(e.Go.transform.position + Vector3.up * 1.1f, 1.18f, new Color(1f, 0.95f, 0.35f), new Color(1f, 0.78f, 0.16f), 12, 3);
                Battlefield.UpdateBossTelegraphVisual(e, false, 0f, true, e.StunTimer, (float)_battleRealtime);
            }

            Color col = grade == RhythmGrade.Great ? new Color(1f, 0.85f, 0.15f) : (isHero ? Color.white : new Color(0.7f, 0.92f, 1f));
            Battlefield.AddDamagePopup(e, Mathf.RoundToInt(res.FinalDamage), col);

            if (e.Hp <= 0f)
            {
                Vector3 pos = e.Go.transform.position + Vector3.up * 0.5f;
                int reward = e.Def.goldReward;
                bool isBoss = e.Def.kind == EnemyKind.Boss;
                bool explode = res.TriggeredChainExplosion;
                float expDmg = e.Def.explosionDamage;
                float expRadius = e.Def.explosionRadiusNorm * Game2Battlefield.WorldWidth;

                Battlefield.KillEnemy(e);
                BattleGold += reward;
                Battlefield.SpawnFx("fx_gold_burst", pos, 0.35f, 0.22f, 0.45f, Color.white, driftUp: true);

                if (isBoss)
                {
                    BossDead = true;
                    BossActive = false;
                    BossTelegraphActive = false;
                    BossTelegraphProgress = 0f;
                    BossStunRemaining = 0f;
                    BossHp = 0f;
                }

                if (explode)
                {
                    Audio.Play(SfxKind.Explosion);
                    Battlefield.SpawnLayeredBlast(pos, 1.32f, new Color(1f, 0.88f, 0.42f), new Color(1f, 0.46f, 0.14f), 14, 5);
                    Battlefield.ShakeScreen(0.22f);
                    var active = Battlefield.GetActiveEnemies();
                    for (int i = 0; i < active.Count; i++)
                    {
                        var other = active[i];
                        if (Vector2.Distance(other.Go.transform.position, pos) <= expRadius)
                        {
                            Battlefield.SpawnChainArc(pos, other.Go.transform.position + Vector3.up * 0.5f, new Color(1f, 0.58f, 0.14f, 0.96f));
                            ApplyDirectDamageToEnemy(other, expDmg, RhythmGrade.Good, isHero: false);
                        }
                    }
                }
            }
            else
            {
                Battlefield.UpdateEnemyVisualTransform(e);
            }
        }

        public void ApplyWallDamage(float dmg, Vector3? hitPos = null)
        {
            float hp = WallHp;
            bool defeated = CombatRules.ApplyWallDamage(ref hp, dmg);
            WallHp = hp;
            WallHitAlertTimer = 0.55f;
            Battlefield.SetWallVisual(WallHp / Mathf.Max(1f, WallMaxHp));
            Battlefield.TriggerWallDangerFlash(0.28f);
            Battlefield.ShakeScreen(0.15f);
            if (hitPos.HasValue)
            {
                Battlefield.ShowCalloutText(hitPos.Value, $"-{dmg:0} THÀNH!", new Color(1f, 0.32f, 0.24f), 0.75f);
            }
            if (defeated)
            {
                Audio.Play(SfxKind.Defeat);
                SetScreen(GameScreenState.Defeat);
            }
        }

        public void TriggerVictoryWithRewards()
        {
            FinishVictory();
        }

        public void SetBattleStateForCapture(int battleGold, float wallHpRatio, float upgradeCountdown = 8f)
        {
            BattleGold = battleGold;
            WallHp = Mathf.Clamp(WallMaxHp * wallHpRatio, 100f, WallMaxHp);
            WallHitAlertTimer = 0f;
            Battlefield.SetWallVisual(WallHp / Mathf.Max(1f, WallMaxHp));
            UpgradeCountdown = upgradeCountdown;
            OnHudUpdated?.Invoke();
        }

        private void FinishVictory()
        {
            float ratio = WallHp / Mathf.Max(1f, WallMaxHp);
            LastStars = ratio >= 0.75f ? 3 : (ratio >= 0.4f ? 2 : 1);
            LastEarnedBlue = 180 + LastStars * 40;
            LastEarnedDiamond = 15 + LastStars * 5;
            Save.goldBlue += LastEarnedBlue;
            Save.diamond += LastEarnedDiamond;
            if (LastStars > Save.stage1Stars) Save.stage1Stars = LastStars;
            if (Chain.BestChain > Save.bestChain) Save.bestChain = Chain.BestChain;
            SaveService.Save(Save);

            Audio.Play(SfxKind.Victory);
            SetScreen(GameScreenState.Victory);
        }

        // ===== Between-Wave Upgrades (Strictly 3 Large Cards) =====
        public int GetCardPurchaseCount(UpgradeCardId id) => CardPurchases.TryGetValue(id, out var c) ? c : 0;

        public List<BetweenWaveOffer> GetBetweenWaveOffers()
        {
            var t0 = Battlefield.Towers[0];
            var t1 = Battlefield.Towers[1];
            return UpgradeOfferRules.BuildThreeOffers(
                Config,
                CardPurchases,
                t0 != null ? t0.Level : 0,
                t0 != null ? t0.Kind : TowerKind.None,
                t1 != null ? t1.Level : 0,
                t1 != null ? t1.Kind : TowerKind.None,
                WallHp,
                WallMaxHp,
                RepairsThisWave);
        }

        public bool TryBuyBetweenWaveOffer(BetweenWaveOffer offer)
        {
            switch (offer.Kind)
            {
                case BetweenWaveOfferKind.HeroCard:
                case BetweenWaveOfferKind.TowerCard:
                case BetweenWaveOfferKind.WallCard:
                    return offer.CardDef != null && TryBuyCard(offer.CardDef);
                case BetweenWaveOfferKind.TowerBuildOrUpgrade:
                    return TryBuildOrUpgradeTower(offer.SlotIndex, offer.TowerKind);
                case BetweenWaveOfferKind.WallRepair:
                    return TryRepairWall();
                default:
                    return false;
            }
        }

        public bool TryBuyCard(UpgradeCardDef card)
        {
            if (GetCardPurchaseCount(card.id) >= card.maxPurchasesPerMatch) return false;
            int g = BattleGold;
            if (!CombatRules.TrySpendGold(ref g, card.cost)) return false;
            BattleGold = g;
            CardPurchases[card.id] = GetCardPurchaseCount(card.id) + 1;

            switch (card.id)
            {
                case UpgradeCardId.HeroDamage: HeroDamageMult += card.value; break;
                case UpgradeCardId.TowerDamage: TowerDamageMult += card.value; break;
                case UpgradeCardId.WallMaxHp:
                    WallMaxHp += card.value;
                    WallHp = Mathf.Min(WallMaxHp, WallHp + card.value);
                    Battlefield.SetWallVisual(WallHp / WallMaxHp);
                    break;
                case UpgradeCardId.DurableChain: Chain.MissPenalty = (int)card.value; break;
                case UpgradeCardId.UltimateDiscount: Chain.UltimateCost = (int)card.value; break;
            }
            Audio.Play(SfxKind.Upgrade);
            OnHudUpdated?.Invoke();
            return true;
        }

        public bool TryRepairWall()
        {
            if (RepairsThisWave >= Config.maxRepairsPerWave || WallHp >= WallMaxHp) return false;
            int g = BattleGold;
            if (!CombatRules.TrySpendGold(ref g, Config.repairCost)) return false;
            BattleGold = g;
            RepairsThisWave++;
            WallHp = Mathf.Min(WallMaxHp, WallHp + Config.repairAmount);
            Battlefield.SetWallVisual(WallHp / WallMaxHp);
            Battlefield.SpawnFx("fx_heal", new Vector3(0f, 3.0f, 0f), 0.55f, 0.5f, 1.0f, Color.white, driftUp: true);
            Audio.Play(SfxKind.Upgrade);
            OnHudUpdated?.Invoke();
            return true;
        }

        public bool TryBuildOrUpgradeTower(int slotIndex, TowerKind preferredKind)
        {
            if (slotIndex < 0 || slotIndex > 1) return false;
            var slot = Battlefield.Towers[slotIndex];
            TowerKind kind = slot.Level == 0 ? preferredKind : slot.Kind;
            var def = Config.GetTower(kind);
            if (slot.Level >= 3) return false;

            int cost = slot.Level == 0 ? def.buildCost : (slot.Level == 1 ? def.level2Cost : def.level3Cost);
            int g = BattleGold;
            if (!CombatRules.TrySpendGold(ref g, cost)) return false;
            BattleGold = g;
            Battlefield.SetTower(slotIndex, kind, slot.Level + 1);
            Audio.Play(SfxKind.Upgrade);
            OnHudUpdated?.Invoke();
            return true;
        }

        // ===== Meta Upgrades (Lobby Screens) =====
        public int GetMetaGunUpgradeCost() => 120 + (Save.gunLevel - 1) * 80;
        public int GetMetaTowerMachineCost() => 150 + (Save.towerMachineLevel - 1) * 90;
        public int GetMetaTowerCannonCost() => 180 + (Save.towerCannonLevel - 1) * 100;
        public int GetMetaWallCost() => 160 + (Save.wallLevel - 1) * 100;

        public bool TryMetaUpgradeGun()
        {
            int cost = GetMetaGunUpgradeCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost;
            Save.gunLevel++;
            Save.heroLevel++;
            SaveService.Save(Save);
            Audio.Play(SfxKind.Upgrade);
            OnHudUpdated?.Invoke();
            return true;
        }

        public bool TryMetaUpgradeTowerMachine()
        {
            int cost = GetMetaTowerMachineCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost;
            Save.towerMachineLevel++;
            SaveService.Save(Save);
            Audio.Play(SfxKind.Upgrade);
            OnHudUpdated?.Invoke();
            return true;
        }

        public bool TryMetaUpgradeTowerCannon()
        {
            int cost = GetMetaTowerCannonCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost;
            Save.towerCannonLevel++;
            SaveService.Save(Save);
            Audio.Play(SfxKind.Upgrade);
            OnHudUpdated?.Invoke();
            return true;
        }

        public bool TryMetaUpgradeWall()
        {
            int cost = GetMetaWallCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost;
            Save.wallLevel++;
            SaveService.Save(Save);
            Audio.Play(SfxKind.Upgrade);
            OnHudUpdated?.Invoke();
            return true;
        }
    }
}
