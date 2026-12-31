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
        Calibration,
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
        public RhythmDspClock DspClock { get; private set; }
        public RhythmBeatScheduler BeatScheduler { get; private set; }
        public FeverTracker Fever { get; private set; }
        public WeaponHeatSystem WeaponHeat { get; private set; }
        public UltimateEnergySystem UltEnergy { get; private set; }
        public LastStandController LastStand { get; private set; }
        public ChainSystem Chain { get; private set; }

        public GameScreenState CurrentState { get; private set; } = GameScreenState.Lobby;
        public GameScreenState StateBeforeSettings { get; private set; } = GameScreenState.Lobby;
        public GameScreenState StateBeforeCalibration { get; private set; } = GameScreenState.Settings;

        // Battle state
        public int CurrentWaveIndex { get; private set; } // 0..5
        public int TotalWaves => Config != null ? Config.waves.Count : 6;
        public float WallHp { get; private set; }
        public float WallMaxHp { get; private set; }
        public int BattleGold { get; private set; }
        public int RepairsThisWave { get; private set; }
        public float UpgradeCountdown { get; private set; }
        public int RerollsUsedThisMatch { get; private set; }
        public int TotalUpgradesBoughtThisMatch { get; private set; }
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
        public int BossParryCount { get; private set; }
        public int BossStunCount { get; private set; }
        public int NormalUltCasts { get; private set; }
        public int TrueUltCasts { get; private set; }
        public int ForbiddenResistedCount { get; private set; }
        public int ForbiddenHitCount { get; private set; }
        public int HoldSuccessCount { get; private set; }
        public int HoldFailCount { get; private set; }
        public int LastStandSuccessCount { get; private set; }
        public int MatchScore { get; private set; }
        public string LastChallengeCode { get; private set; } = "";
        public int ActiveMatchSeed { get; private set; } = AutoplayPolicy.DefaultSeed;
        public bool IsChallengeRun { get; private set; }
        public TowerSynergyInfo ActiveSynergy { get; private set; }
        public BeatNoteKind CurrentBeatNote { get; private set; } = BeatNoteKind.Normal;
        public string IntroBannerText { get; private set; } = "";
        public float IntroBannerTimer { get; private set; }
        public int OnboardingStep { get; private set; } // 0=inactive, 1=bubble1+slowmo, 2=bubble2, 3=done
        public double BattleRealtime => _battleRealtime;
        public EnemyUnit CurrentTarget { get; private set; }
        public RhythmGrade LastGrade { get; private set; } = RhythmGrade.None;

        // Per-wave telemetry
        public int WaveTotalCount { get; private set; }
        public int WaveSpawnedCount { get; private set; }
        public int WavePeakConcurrent { get; private set; }
        public int WaveKillCount { get; private set; }
        public float WaveKillYSum { get; private set; }
        public int WaveWallHits { get; private set; }
        public bool WaveHadWallContact { get; private set; }
        public int WaveGoldEarned { get; private set; }
        public int WaveGoldSpent { get; private set; }
        public int BossTelegraphCount { get; private set; }
        public int WaveExplosiveChains { get; private set; }
        public float WaveStartBattleTime { get; private set; }
        public float WaveFirstKillTime { get; private set; } = -1f;
        public float WaveAvgKillY => WaveKillCount > 0 ? WaveKillYSum / WaveKillCount : 0f;

        // Cards / Rule-breakers / Pacts / Tags
        public float HeroDamageMult { get; private set; } = 1f;
        public float TowerDamageMult { get; private set; } = 1f;
        public float TowerRateMult { get; private set; } = 1f;
        public float WallDamageTakenMult { get; private set; } = 1f;
        public float ExplosionDamageMult { get; private set; } = 1f;
        public float IceShatterMult { get; private set; } = 1f;
        public int ExtraLightningBounces { get; private set; }
        public bool RulePrecisionBlade { get; private set; }
        public bool RuleAllOrNothing { get; private set; }
        public bool RuleOverheatNova { get; private set; }
        public bool RuleChainAnchor { get; private set; }
        public bool PactOverclockActive { get; private set; }
        public int RuleBreakersBought { get; private set; }
        public readonly Dictionary<UpgradeCardId, int> CardPurchases = new Dictionary<UpgradeCardId, int>();
        public readonly Dictionary<CardTag, int> OwnedTagCounts = new Dictionary<CardTag, int>();
        private int _lastProcessedCycle = -1;
        private int _upgradeRollSeed = 1001;
        private bool _chainAnchorUsed;
        private float _hitStopTimer;
        private bool _ultPointerHolding;
        private float _ultHoldElapsed;
        private int _lastBeatTowerSyncCycle = -1;
        private bool _firstGreatDoneInOnboarding;
        private readonly HashSet<string> _shownIntros = new HashSet<string>();

        // Calibration state (8 beats median)
        public readonly List<float> CalibrationSamplesMs = new List<float>(8);
        public bool IsAutoCalibrating { get; private set; }
        public double CalibrationClock { get; private set; }

        // Telemetry
        public int LastEarnedBlue { get; private set; }
        public int LastEarnedDiamond { get; private set; }
        public int LastStars { get; private set; }
        public float CurrentFps { get; private set; } = 60f;
        public float P95FrameMs { get; private set; } = 16.6f;
        public float StartupToLobbyMs { get; private set; }
        private readonly List<float> _frameTimesMs = new List<float>(300);
        private readonly List<float> _frameTimesScratch = new List<float>(300);
        private int _p95UpdateCounter;

        private readonly Queue<WaveEntry> _spawnQueue = new Queue<WaveEntry>();
        private readonly float[] _lanes = { -2.70f, -1.35f, 0.0f, 1.35f, 2.70f };
        private int _laneCursor;
        private float _spawnTimer;
        private bool _allWavesSpawned;
        private double _battleRealtime;
        private bool _useDeterministicClock;
        private bool _firstWaveStarted;
        private float _bossTelegraphCooldown = 1.6f;
        private float _bossTelegraphTimer;
        private float _bossWeakpointStunCooldown;
        private const float BossTelegraphDuration = 2.8f;
        private const float BossTelegraphInterval = 3.6f;
        private const float BossWeakpointStunCooldownSeconds = 5.5f;

        public bool IsAutoplayEnabled { get; private set; }
        public AutoplayLaunchConfig AutoplayConfig { get; private set; }
        public bool IsWallDangerActive => CombatRules.IsWallDangerActive(WallHp, WallMaxHp);
        public bool IsUltHoldTriggering => _ultPointerHolding && _ultHoldElapsed >= UltimateEnergySystem.TrueUltimateHoldSeconds;
        public float UltHoldProgress01 => Mathf.Clamp01(_ultHoldElapsed / UltimateEnergySystem.TrueUltimateHoldSeconds);
        public bool CanTriggerTrueUltimate => UltEnergy != null && UltEnergy.IsReady && Chain != null && Chain.CanUseUltimate;

        public event Action<GameScreenState> OnStateChanged;
        public event Action OnHudUpdated;
        public event Action<int> OnWaveStarted;
        public event Action OnShieldBroken;
        public event Action OnExplosiveChain;
        public event Action<float> OnBossAppeared;
        public event Action<float, float, float> OnBossStunned;
        public event Action OnBossDied;
        public event Action OnBossParried;

        private void Awake()
        {
            float awakeStart = Time.realtimeSinceStartup;
            Application.targetFrameRate = 60;
            AutoplayConfig = Game2AutoplayDriver.DetectLaunchConfig();
            IsAutoplayEnabled = AutoplayConfig.Enabled;
            if (IsAutoplayEnabled)
            {
                SaveService.EnableMemoryOnlyTestProfile(new GameSaveData());
                OfflineAnalyticsService.SuppressDiskWrite = true;
            }
            // Do NOT call SaveService.DisableMemoryOnlyTestProfile() here — capture/test bootstraps
            // enable memory-only isolation in BeforeSceneLoad to protect the user's real save!

            LoadConfigAndSave();
            LocalizationService.SetLanguage(Save.languageCode);

            DspClock = new RhythmDspClock();
            BeatScheduler = new RhythmBeatScheduler();
            Fever = new FeverTracker();
            WeaponHeat = new WeaponHeatSystem();
            UltEnergy = new UltimateEnergySystem();
            LastStand = new LastStandController();
            Rhythm = new RhythmJudge(
                Config.rhythmCycleSeconds,
                Config.greatWindowMs,
                Config.goodWindowMs,
                Config.inputBufferMs,
                Config.missOverheatSeconds,
                Save.inputOffsetMs);
            Rhythm.AudioOffsetMs = Save.audioOffsetMs;
            Rhythm.InputOffsetMs = Save.inputOffsetMs;
            if (IsAutoplayEnabled)
                Rhythm.SetTimingPreset(AutoplayConfig.TimingPreset);
            Chain = new ChainSystem();

            if (MainCamera == null) MainCamera = Camera.main;
            if (Battlefield == null) Battlefield = gameObject.AddComponent<Game2Battlefield>();
            if (Audio == null) Audio = gameObject.AddComponent<ProceduralAudioService>();

            ApplySettingsToRuntime();
            Battlefield.Initialize(MainCamera, SpriteCatalog, Config);
            Game2WarmupService.WarmupAll(MainCamera, SpriteCatalog, Audio);
            ShowLobbyDemoStand();
            StartupToLobbyMs = (Time.realtimeSinceStartup - awakeStart) * 1000f;

            if (IsAutoplayEnabled)
            {
                var driver = GetComponent<Game2AutoplayDriver>();
                if (driver == null) driver = gameObject.AddComponent<Game2AutoplayDriver>();
                driver.Initialize(this, AutoplayConfig);
            }
        }

        private void LoadConfigAndSave()
        {
            var jsonAsset = Resources.Load<TextAsset>("Config/game2_config");
            if (jsonAsset != null)
                Config = JsonUtility.FromJson<GameConfigData>(jsonAsset.text);
            if (Config == null || Config.waves == null || Config.waves.Count == 0)
                Config = GameConfigData.CreateDefault();
            if (Config.chapters == null || Config.chapters.Count == 0)
                Config.chapters = GameConfigData.CreateDefaultChapters10x12();

            Save = SaveService.Load();
            SaveService.MigrateIfNeeded(Save);
            TowerSynergyRules.ValidateLoadout(ref Save.selectedTowerLeft, ref Save.selectedTowerRight);
            ActiveSynergy = TowerSynergyRules.Resolve(Save.selectedTowerLeft, Save.selectedTowerRight);
        }

        public void SetDeterministicClockMode(bool enabled)
        {
            _useDeterministicClock = enabled;
        }

        public void ApplySettingsToRuntime()
        {
            if (Audio != null)
            {
                Audio.SetMusic(Save.music);
                Audio.SfxEnabled = Save.sfx;
            }
            if (Rhythm != null)
            {
                Rhythm.AudioOffsetMs = Save.audioOffsetMs;
                Rhythm.InputOffsetMs = Save.inputOffsetMs;
            }
            if (Battlefield != null)
            {
                Battlefield.IsLowQuality = Save.quality == 0;
                Battlefield.ReduceMotionParticles = Save.reduceMotionParticles;
            }
            LocalizationService.SetLanguage(Save.languageCode);
            QualitySettings.SetQualityLevel(Save.quality == 0 ? 0 : Mathf.Min(1, QualitySettings.names.Length - 1), false);
        }

        public void SelectTowerPair(TowerKind left, TowerKind right)
        {
            TowerSynergyRules.ValidateLoadout(ref left, ref right);
            Save.selectedTowerLeft = left;
            Save.selectedTowerRight = right;
            ActiveSynergy = TowerSynergyRules.Resolve(left, right);
            SaveService.Save(Save);
            if (CurrentState == GameScreenState.Lobby || CurrentState == GameScreenState.TowerWall)
            {
                Battlefield.SetTower(0, left, Mathf.Clamp(GetMetaTowerLevel(left), 1, 3));
                Battlefield.SetTower(1, right, Mathf.Clamp(GetMetaTowerLevel(right), 1, 3));
            }
            OnHudUpdated?.Invoke();
        }

        public void ToggleTowerInLoadout(TowerKind chosen)
        {
            if (!TowerSynergyRules.IsSelectableTower(chosen)) return;
            if (Save.selectedTowerLeft == chosen || Save.selectedTowerRight == chosen) return;
            // Shift left into right, place newly clicked tower on left (never duplicate)
            SelectTowerPair(chosen, Save.selectedTowerLeft);
        }

        public int GetMetaTowerLevel(TowerKind kind)
        {
            return kind switch
            {
                TowerKind.MachineGun => Save.towerMachineLevel,
                TowerKind.Cannon => Save.towerCannonLevel,
                TowerKind.Ice => Save.towerIceLevel,
                TowerKind.Lightning => Save.towerLightningLevel,
                _ => 1
            };
        }

        public void SetScreen(GameScreenState state)
        {
            if (state == GameScreenState.Settings && CurrentState != GameScreenState.Settings)
                StateBeforeSettings = CurrentState;
            if (state == GameScreenState.Calibration && CurrentState != GameScreenState.Calibration)
                StateBeforeCalibration = CurrentState;

            CurrentState = state;
            if (state != GameScreenState.Battle)
            {
                WallHitAlertTimer = 0f;
                Time.timeScale = 1f;
                _hitStopTimer = 0f;
                _ultPointerHolding = false;
                _ultHoldElapsed = 0f;
            }
            DspClock?.SetPaused(state == GameScreenState.Pause || state == GameScreenState.Settings || state == GameScreenState.Calibration || state == GameScreenState.Upgrade, AudioSettings.dspTime);
            if (Battlefield != null && (state == GameScreenState.Upgrade || state == GameScreenState.Victory || state == GameScreenState.Defeat || state == GameScreenState.Lobby))
            {
                Battlefield.ClearFloatingFeedback();
            }
            OnStateChanged?.Invoke(state);
            OnHudUpdated?.Invoke();
        }

        public void OpenCalibration() => SetScreen(GameScreenState.Calibration);

        public void CloseCalibration()
        {
            Save.rhythmOffsetMs = Save.inputOffsetMs;
            SaveService.Save(Save);
            ApplySettingsToRuntime();
            IsAutoCalibrating = false;
            SetScreen(StateBeforeCalibration == GameScreenState.Calibration ? GameScreenState.Settings : StateBeforeCalibration);
        }

        public void StartAutoCalibration()
        {
            CalibrationSamplesMs.Clear();
            IsAutoCalibrating = true;
            CalibrationClock = 0.0;
            OnHudUpdated?.Invoke();
        }

        public void RegisterCalibrationTap()
        {
            if (!IsAutoCalibrating) return;
            double cycle = Config.rhythmCycleSeconds;
            int nearest = (int)Math.Round(CalibrationClock / cycle);
            float signedMs = (float)((CalibrationClock - nearest * cycle) * 1000.0);
            CalibrationSamplesMs.Add(signedMs);
            Audio?.Play(SfxKind.TowerSyncLeft);
            if (CalibrationSamplesMs.Count >= 8)
            {
                Save.inputOffsetMs = RhythmCalibrationMath.ComputeMedianOffsetMs(CalibrationSamplesMs);
                Save.rhythmOffsetMs = Save.inputOffsetMs;
                ApplySettingsToRuntime();
                IsAutoCalibrating = false;
            }
            OnHudUpdated?.Invoke();
        }

        public void ShowLobbyDemoStand()
        {
            WallHitAlertTimer = 0f;
            Time.timeScale = 1f;
            Battlefield.ClearAllDynamicEntities();
            Battlefield.SetWallVisual(1f);
            TowerSynergyRules.ValidateLoadout(ref Save.selectedTowerLeft, ref Save.selectedTowerRight);
            ActiveSynergy = TowerSynergyRules.Resolve(Save.selectedTowerLeft, Save.selectedTowerRight);
            Battlefield.SetTower(0, Save.selectedTowerLeft, Mathf.Clamp(GetMetaTowerLevel(Save.selectedTowerLeft), 1, 3));
            Battlefield.SetTower(1, Save.selectedTowerRight, Mathf.Clamp(GetMetaTowerLevel(Save.selectedTowerRight), 1, 3));
            SetScreen(GameScreenState.Lobby);
        }

        public void StartChallengeMatch(ChallengeCodeData code)
        {
            IsChallengeRun = true;
            ActiveMatchSeed = code.Seed;
            OfflineAnalyticsService.LogChallengeCode("loaded", code.RawCode);
            StartNewBattle();
        }

        public void StartNewBattle()
        {
            CardPurchases.Clear();
            OwnedTagCounts.Clear();
            _shownIntros.Clear();
            HeroDamageMult = 1f + (Save.heroLevel - 1) * 0.10f + (Save.gunLevel - 1) * 0.12f;
            TowerDamageMult = 1f;
            TowerRateMult = 1f;
            WallDamageTakenMult = 1f;
            ExplosionDamageMult = 1f;
            IceShatterMult = 1f;
            ExtraLightningBounces = 0;
            RulePrecisionBlade = false;
            RuleAllOrNothing = false;
            RuleOverheatNova = false;
            RuleChainAnchor = false;
            PactOverclockActive = false;
            RuleBreakersBought = 0;
            RerollsUsedThisMatch = 0;
            TotalUpgradesBoughtThisMatch = 0;
            _chainAnchorUsed = false;
            _upgradeRollSeed = ActiveMatchSeed ^ 0x45A31;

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
            BossTelegraphCount = 0;
            _bossTelegraphCooldown = 1.6f;
            _bossTelegraphTimer = 0f;
            _bossWeakpointStunCooldown = 0f;
            LastChainDelta = 0;
            LastChainDeltaTimer = 0f;
            WallHitAlertTimer = 0f;
            RealShieldBreaks = 0;
            BossParryCount = 0;
            BossStunCount = 0;
            NormalUltCasts = 0;
            TrueUltCasts = 0;
            ForbiddenResistedCount = 0;
            ForbiddenHitCount = 0;
            HoldSuccessCount = 0;
            HoldFailCount = 0;
            LastStandSuccessCount = 0;
            MatchScore = 0;
            LastGrade = RhythmGrade.None;
            _allWavesSpawned = false;
            _battleRealtime = 0.0;
            _lastProcessedCycle = -1;
            _lastBeatTowerSyncCycle = -1;
            _hitStopTimer = 0f;
            Time.timeScale = 1f;

            // Onboarding 60s for brand-new players (skipped in autoplay)
            _firstGreatDoneInOnboarding = false;
            OnboardingStep = (!Save.onboardingCompleted && !IsAutoplayEnabled) ? 1 : 0;
            if (OnboardingStep == 1) OfflineAnalyticsService.LogOnboardingStep("start_1_1", false);

            Chain.Reset();
            Chain.MissPenalty = 3;
            Chain.UltimateCost = Config.ultimateBaseCost;
            Fever.Reset();
            Fever.Threshold = 12;
            WeaponHeat.Reset();
            UltEnergy.Reset();
            UltEnergy.MaxEnergy = 100f;
            LastStand.Reset();
            BeatScheduler.Reset();
            DspClock.Reset(AudioSettings.dspTime);
            Rhythm.SetCycleSeconds(Config.rhythmCycleSeconds);
            Rhythm.Reset(0.0);
            if (!IsAutoplayEnabled) Rhythm.SetTimingPreset(TimingPreset.Default_90_210);

            TowerSynergyRules.ValidateLoadout(ref Save.selectedTowerLeft, ref Save.selectedTowerRight);
            ActiveSynergy = TowerSynergyRules.Resolve(Save.selectedTowerLeft, Save.selectedTowerRight);

            Battlefield.ClearAllDynamicEntities();
            Battlefield.SetWallVisual(1f);
            // Start with left selected tower built Lv1; right slot unlocks via between-wave upgrade!
            Battlefield.SetTower(0, Save.selectedTowerLeft, 1);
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
            var expanded = new List<WaveEntry>();
            bool hasBoss = false;
            WaveEntry bossEntry = null;
            for (int i = 0; i < wave.entries.Count; i++)
            {
                var e = wave.entries[i];
                for (int c = 0; c < e.count; c++)
                {
                    var clone = new WaveEntry
                    {
                        kind = e.kind,
                        count = 1,
                        isElite = e.isElite,
                        isChieftain = e.isChieftain,
                        affix1 = e.affix1,
                        affix2 = e.affix2
                    };
                    if (e.kind == EnemyKind.Boss && !hasBoss)
                    {
                        hasBoss = true;
                        bossEntry = clone;
                    }
                    else
                    {
                        expanded.Add(clone);
                    }
                }
            }

            if (bossEntry != null) _spawnQueue.Enqueue(bossEntry);
            // Interleave varied types fairly
            int half = expanded.Count / 2;
            for (int i = 0; i < half; i++)
            {
                _spawnQueue.Enqueue(expanded[i]);
                if (i + half < expanded.Count) _spawnQueue.Enqueue(expanded[i + half]);
            }
            if (expanded.Count % 2 == 1) _spawnQueue.Enqueue(expanded[expanded.Count - 1]);

            WaveTotalCount = _spawnQueue.Count;
            WaveSpawnedCount = 0;
            WavePeakConcurrent = 0;
            WaveKillCount = 0;
            WaveKillYSum = 0f;
            WaveWallHits = 0;
            WaveHadWallContact = false;
            WaveGoldEarned = 0;
            WaveGoldSpent = 0;
            WaveExplosiveChains = 0;
            WaveStartBattleTime = (float)_battleRealtime;
            WaveFirstKillTime = -1f;
            ShuffleLanes();

            // Show brief mechanic intro toast for Wave 2..4
            if (CurrentWaveIndex == 1 && _shownIntros.Add("w2_forb")) ShowIntroBanner("Phách Đỏ/Tím: NHỊN để +3 chuỗi & xả nhiệt!");
            else if (CurrentWaveIndex == 2 && _shownIntros.Add("w3_hold")) ShowIntroBanner("Phách Xanh Dài: GIỮ → THẢ bắn xuyên giáp!");
            else if (CurrentWaveIndex == 3 && _shownIntros.Add("w4_parry")) ShowIntroBanner("Bom Đếm Ngược & Boss: Great để PHẢN ĐÒN!");

            // Opening vanguard cluster
            if (CurrentWaveIndex == Config.waves.Count - 1)
            {
                if (_spawnQueue.Count > 0 && _spawnQueue.Peek().kind == EnemyKind.Boss)
                {
                    var bEnt = _spawnQueue.Dequeue();
                    var bossUnit = SpawnFromEntry(bEnt, 0f, -4.8f);
                    WaveSpawnedCount++;
                    if (bossUnit != null) InitBossState(bossUnit);
                }
                float[] exs = { -2.5f, 2.5f, -1.25f };
                float[] eys = { -4.4f, -4.6f, -5.6f };
                for (int i = 0; i < 3 && _spawnQueue.Count > 0; i++)
                {
                    SpawnFromEntry(_spawnQueue.Dequeue(), exs[i], eys[i]);
                    WaveSpawnedCount++;
                }
            }
            else if (CurrentWaveIndex == 0)
            {
                int burst = Mathf.Min(4, _spawnQueue.Count);
                float[] xs = { -2.4f, -0.8f, 0.85f, 2.3f };
                float[] ys = { -3.55f, -4.25f, -4.85f, -5.35f };
                for (int i = 0; i < burst; i++)
                {
                    SpawnFromEntry(_spawnQueue.Dequeue(), xs[i], ys[i]);
                    WaveSpawnedCount++;
                }
            }
            else
            {
                int burst = Mathf.Min(CurrentWaveIndex >= 3 ? 5 : 4, _spawnQueue.Count);
                for (int i = 0; i < burst; i++)
                {
                    SpawnFromEntry(_spawnQueue.Dequeue(), NextLaneX(), -3.65f - i * 0.45f);
                    WaveSpawnedCount++;
                }
            }

            if (Battlefield.ActiveEnemyCount > WavePeakConcurrent)
                WavePeakConcurrent = Battlefield.ActiveEnemyCount;

            _spawnTimer = 0.55f;
            _firstWaveStarted = true;
            OnWaveStarted?.Invoke(CurrentWaveIndex);
            OnHudUpdated?.Invoke();
        }

        private EnemyUnit SpawnFromEntry(WaveEntry entry, float x, float y)
        {
            var def = Config.GetEnemy(entry.kind);
            var unit = Battlefield.SpawnEnemy(def, x, y);
            if (unit == null) return null;

            unit.IsElite = entry.isElite;
            unit.IsChieftain = entry.isChieftain;
            unit.Affix1 = entry.affix1;
            unit.Affix2 = entry.affix2;
            if (entry.isChieftain)
            {
                unit.MaxHp *= 2.1f;
                unit.Hp = unit.MaxHp;
                unit.BaseScale *= 1.32f;
            }
            else if (entry.isElite)
            {
                unit.MaxHp *= 1.55f;
                unit.Hp = unit.MaxHp;
                unit.BaseScale *= 1.18f;
            }
            if (def.websTower)
            {
                // Web an unwebbed active tower immediately upon reaching mid courtyard
                unit.WebTargetSlot = -1;
                unit.WebGreatHitsLeft = 2;
            }
            Battlefield.UpdateEnemyVisualTransform(unit);
            return unit;
        }

        public void ShowIntroBanner(string text, float duration = 3.2f)
        {
            IntroBannerText = text;
            IntroBannerTimer = duration;
        }

        public void DismissOnboardingBubble()
        {
            if (OnboardingStep == 1) OnboardingStep = 2;
            else if (OnboardingStep == 2)
            {
                OnboardingStep = 0;
                Time.timeScale = 1f;
                OfflineAnalyticsService.LogOnboardingStep("bubbles_done", true);
            }
            OnHudUpdated?.Invoke();
        }

        public int CountEnemiesInEngageZone()
        {
            if (Battlefield == null) return 0;
            float engageMinY = Battlefield.GetEffectiveEngageMinY();
            var pool = Battlefield.EnemyPool;
            int count = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (e.Active && CombatRules.IsTargetInEngageZone(e.Y, engageMinY))
                    count++;
            }
            return count;
        }

        private void InitBossState(EnemyUnit unit)
        {
            BossActive = true;
            BossMaxHp = unit.MaxHp;
            BossHp = unit.Hp;
            BossWeakpointActive = true;
            BossTelegraphActive = false;
            BossTelegraphProgress = 0f;
            BossWeakpointHits = 0;
            BossStunRemaining = 0f;
            _bossTelegraphCooldown = 1.6f;
            _bossTelegraphTimer = 0f;
            _bossWeakpointStunCooldown = 0f;
            OnBossAppeared?.Invoke(BossMaxHp);
        }

        private void ShuffleLanes()
        {
            for (int i = _lanes.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                float tmp = _lanes[i];
                _lanes[i] = _lanes[j];
                _lanes[j] = tmp;
            }
            _laneCursor = 0;
        }

        private float NextLaneX()
        {
            float baseX = _lanes[_laneCursor % _lanes.Length];
            _laneCursor++;
            if (_laneCursor % _lanes.Length == 0) ShuffleLanes();
            return Mathf.Clamp(baseX + UnityEngine.Random.Range(-0.22f, 0.22f), -Game2Battlefield.LaneHalfWidth, Game2Battlefield.LaneHalfWidth);
        }

        public void StartNextWaveEarly()
        {
            if (CurrentState != GameScreenState.Upgrade) return;
            BattleGold += Config.earlyStartBonusGold;
            Audio.Play(SfxKind.Upgrade);
            SetScreen(GameScreenState.Battle);
            BeginWave(CurrentWaveIndex + 1);
            WaveGoldEarned += Config.earlyStartBonusGold;
        }

        public void TogglePause()
        {
            if (CurrentState == GameScreenState.Battle) SetScreen(GameScreenState.Pause);
            else if (CurrentState == GameScreenState.Pause) SetScreen(GameScreenState.Battle);
        }

        public void OpenSettings() => SetScreen(GameScreenState.Settings);

        public void CloseSettings()
        {
            Save.rhythmOffsetMs = Save.inputOffsetMs;
            SaveService.Save(Save);
            ApplySettingsToRuntime();
            SetScreen(StateBeforeSettings == GameScreenState.Settings ? GameScreenState.Lobby : StateBeforeSettings);
        }

        private void Update()
        {
            if (MainCamera != null && Screen.height > 0 && Screen.width > 0)
                Game2Battlefield.FitCameraToAspect(MainCamera, (float)Screen.width / Screen.height);

            // Track lightweight frame time stats
            float ftMs = Time.unscaledDeltaTime * 1000f;
            if (ftMs > 0f && ftMs < 500f)
            {
                CurrentFps = Mathf.Lerp(CurrentFps, 1000f / ftMs, 0.08f);
                if (_frameTimesMs.Count >= 300) _frameTimesMs.RemoveAt(0);
                _frameTimesMs.Add(ftMs);
                _p95UpdateCounter++;
                if (_frameTimesMs.Count >= 30 && _p95UpdateCounter >= 15)
                {
                    _p95UpdateCounter = 0;
                    _frameTimesScratch.Clear();
                    _frameTimesScratch.AddRange(_frameTimesMs);
                    _frameTimesScratch.Sort();
                    P95FrameMs = _frameTimesScratch[Mathf.Clamp(Mathf.FloorToInt(_frameTimesScratch.Count * 0.95f), 0, _frameTimesScratch.Count - 1)];
                }
            }

            if (CurrentState == GameScreenState.Calibration)
            {
                CalibrationClock += Time.unscaledDeltaTime;
                return;
            }

            if (_ultPointerHolding && CurrentState == GameScreenState.Battle)
            {
                _ultHoldElapsed += Time.unscaledDeltaTime;
            }

            if (CurrentState == GameScreenState.Battle)
            {
                if (_hitStopTimer > 0f)
                {
                    _hitStopTimer = Mathf.Max(0f, _hitStopTimer - Time.unscaledDeltaTime);
                    return;
                }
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
                Battlefield.SetRhythmRingVisible(false);
            }
            else
            {
                Battlefield.TickVisuals(Time.deltaTime, null, 0f, false, false, 0f);
            }
        }

        public void TickBattle(float dt)
        {
            if (_useDeterministicClock || Time.captureFramerate > 0)
            {
                _battleRealtime += dt;
            }
            else
            {
                _battleRealtime = DspClock.Sample(AudioSettings.dspTime);
            }

            Chain.Tick(dt);
            Fever.Tick(dt);
            WeaponHeat.Tick(dt);
            if (LastChainDeltaTimer > 0f) LastChainDeltaTimer = Mathf.Max(0f, LastChainDeltaTimer - dt);
            if (WallHitAlertTimer > 0f) WallHitAlertTimer = Mathf.Max(0f, WallHitAlertTimer - dt);
            if (IntroBannerTimer > 0f) IntroBannerTimer = Mathf.Max(0f, IntroBannerTimer - dt);
            if (_bossWeakpointStunCooldown > 0f) _bossWeakpointStunCooldown = Mathf.Max(0f, _bossWeakpointStunCooldown - dt);

            // Dynamic 3-layer music intensity
            Audio?.SetMusicIntensity(Chain.CurrentChain, Fever.IsActive, BossActive);

            // Onboarding slow-mo right before the first beat window until player lands first Great
            if (OnboardingStep == 1 && !_firstGreatDoneInOnboarding && CurrentTarget != null)
            {
                float bp = Rhythm.GetBeatProgress01(_battleRealtime);
                Time.timeScale = (bp >= 0.78f && bp <= 0.94f) ? 0.35f : 1f;
            }

            // Advance per-cycle special beat notes (Forbidden / Hold-Release / Parry / LastStand)
            int currentCycle = Rhythm.GetCurrentCycleIndex(_battleRealtime);
            int passedCycle = Rhythm.GetPassedCycleIndex(_battleRealtime);
            BeatScheduler.EnsurePlanned(CurrentWaveIndex, Math.Max(1, currentCycle), 6);
            CurrentBeatNote = BeatScheduler.GetNoteKind(currentCycle);
            Battlefield.SetRhythmVisualState(CurrentBeatNote, Fever.IsActive, WeaponHeat.IsSweetSpot);

            // Reward resisting Forbidden beats with capped auxiliary chain + energy + heat release
            int resisted = BeatScheduler.CollectExpiredForbidden(passedCycle);
            if (resisted > 0)
            {
                ForbiddenResistedCount += resisted;
                int auxDelta = Chain.ApplyAuxiliaryChainBonus(resisted);
                UltEnergy.AddEnergy(8f * resisted);
                WeaponHeat.ReleaseHalfHeat();
                LastChainDelta = auxDelta;
                LastChainDeltaTimer = auxDelta > 0 ? 0.65f : 0f;
                Audio?.Play(SfxKind.ForbiddenResist);
                string fbTxt = auxDelta > 0 ? $"NHỊN ĐÚNG! +{auxDelta} CHUỖI" : "NHỊN ĐÚNG! XẢ NHIỆT";
                Battlefield.ShowCalloutText(new Vector3(0f, 2.2f, 0f), fbTxt, new Color(0.35f, 1f, 0.72f), 0f);
            }

            // Tick countdown bombs & drummer haste aura on each new beat cycle
            bool hasDrummer = false;
            var pool = Battlefield.EnemyPool;
            if (passedCycle > _lastProcessedCycle)
            {
                _lastProcessedCycle = passedCycle;
                for (int i = 0; i < pool.Count; i++)
                {
                    var e = pool[i];
                    if (!e.Active) continue;
                    if (e.Def.hasteDrummer || e.Affix1 == EnemyAffix.HasteAura || e.Affix2 == EnemyAffix.HasteAura) hasDrummer = true;
                    if (e.Def.kind == EnemyKind.CountdownBomb && e.Y >= Battlefield.GetEffectiveEngageMinY())
                    {
                        e.BombBeatsLeft--;
                        if (e.BombBeatsLeft == 1)
                        {
                            e.ParryWindowActive = true;
                            BeatScheduler.ScheduleParryOnNextFreeBeat(passedCycle + 1, out _);
                        }
                        else if (e.BombBeatsLeft <= 0)
                        {
                            // Unparried bomb blasts wall!
                            Vector3 bp = e.Go.transform.position;
                            Battlefield.SpawnLayeredBlast(bp, 1.1f, new Color(1f, 0.45f, 0.16f), new Color(1f, 0.2f, 0.1f), 8, 3);
                            ApplyWallDamage(e.Def.wallDamage, bp);
                            Battlefield.KillEnemy(e);
                            if (CurrentState != GameScreenState.Battle) return;
                        }
                    }
                }
                Rhythm.SetCycleSeconds(hasDrummer ? Config.rhythmCycleSeconds * 0.90f : Config.rhythmCycleSeconds);
            }

            // Multi-lane surge spawning
            if (_spawnQueue.Count > 0 && Battlefield.ActiveEnemyCount < Config.maxAliveEnemies)
            {
                _spawnTimer -= dt;
                if (_spawnTimer <= 0f)
                {
                    var wave = Config.waves[CurrentWaveIndex];
                    float progress = WaveTotalCount > 0 ? (float)WaveSpawnedCount / WaveTotalCount : 0f;
                    int burstSize = 1;
                    if (CurrentWaveIndex >= 2 && progress >= 0.35f)
                        burstSize = 3;
                    else if (CurrentWaveIndex >= 1 && progress >= 0.25f)
                        burstSize = progress >= 0.70f ? 3 : 2;
                    else if (CurrentWaveIndex == 0 && progress >= 0.45f)
                        burstSize = 2;

                    int spawnedThisTick = 0;
                    for (int b = 0; b < burstSize && _spawnQueue.Count > 0 && Battlefield.ActiveEnemyCount < Config.maxAliveEnemies; b++)
                    {
                        var ent = _spawnQueue.Dequeue();
                        float laneX = ent.kind == EnemyKind.Boss ? 0f : NextLaneX();
                        float spawnY = Game2Battlefield.SpawnY - b * 0.32f;
                        var unit = SpawnFromEntry(ent, laneX, spawnY);
                        WaveSpawnedCount++;
                        spawnedThisTick++;
                        if (unit != null && ent.kind == EnemyKind.Boss)
                            InitBossState(unit);
                    }

                    if (Battlefield.ActiveEnemyCount > WavePeakConcurrent)
                        WavePeakConcurrent = Battlefield.ActiveEnemyCount;

                    float baseInt = UnityEngine.Random.Range(wave.spawnIntervalMin, wave.spawnIntervalMax);
                    _spawnTimer = spawnedThisTick > 1
                        ? Mathf.Clamp(baseInt * 1.48f, 1.18f, 1.55f)
                        : Mathf.Clamp(baseInt, 0.80f, 1.18f);
                }
            }
            else if (_spawnQueue.Count == 0 && CurrentWaveIndex == Config.waves.Count - 1)
            {
                _allWavesSpawned = true;
            }

            if (Battlefield.ActiveEnemyCount > WavePeakConcurrent)
                WavePeakConcurrent = Battlefield.ActiveEnemyCount;

            float engageMinY = Battlefield.GetEffectiveEngageMinY();
            CurrentTarget = PickSmartTarget(RhythmGrade.Great);

            // Check Webber enemies webbing unwebbed towers
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.Active || !e.Def.websTower || e.WebTargetSlot >= 0 || e.Y < engageMinY + 0.5f) continue;
                for (int s = 0; s < Battlefield.Towers.Length; s++)
                {
                    var tw = Battlefield.Towers[s];
                    if (tw != null && tw.Kind != TowerKind.None && tw.Level > 0 && !tw.Webbed)
                    {
                        tw.Webbed = true;
                        tw.WebHitsLeft = 2;
                        e.WebTargetSlot = s;
                        break;
                    }
                }
            }

            // Update enemies
            bool sawBoss = false;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.Active) continue;

                if (e.SlowTimer > 0f) e.SlowTimer = Mathf.Max(0f, e.SlowTimer - dt);
                if (e.ArmorShredTimer > 0f) e.ArmorShredTimer = Mathf.Max(0f, e.ArmorShredTimer - dt);
                if (e.FreezeTimer > 0f)
                {
                    e.FreezeTimer = Mathf.Max(0f, e.FreezeTimer - dt);
                    e.Body.color = new Color(0.62f, 0.94f, 1f);
                    Battlefield.UpdateEnemyVisualTransform(e);
                    continue;
                }

                float eliteSpeedBoost = e.IsChieftain ? 1.10f : (e.IsElite ? 1.08f : 1.0f);
                float speedMult = (e.SlowTimer > 0f ? (e.Def.kind == EnemyKind.Boss ? 0.82f : 0.64f) : (hasDrummer ? 1.22f : 1.0f)) * eliteSpeedBoost;
                e.AnimTimer += dt * (e.Def.moveSpeed * speedMult * 7.5f);
                if (e.ClimbFrames != null && e.ClimbFrames.Length == 4)
                {
                    var sp = e.ClimbFrames[((int)e.AnimTimer) % 4];
                    if (sp != null) e.Body.sprite = sp;
                }

                if (e.HitFlashTimer > 0f)
                {
                    e.HitFlashTimer -= dt;
                    e.Body.color = e.HitFlashTimer > 0f ? Color.white : (e.SlowTimer > 0f ? new Color(0.75f, 0.92f, 1f) : Color.white);
                    if (e.HitFlashTimer > 0f) e.Body.color = new Color(1.0f, 1.0f, 1.0f, 0.85f);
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
                        _bossTelegraphCooldown = 1.8f;
                        Battlefield.UpdateBossTelegraphVisual(e, false, 0f, true, e.StunTimer, (float)_battleRealtime);
                    }
                    continue;
                }

                if (e.Y < Game2Battlefield.WallTopY)
                {
                    float speedUnits = (e.Y < engageMinY)
                        ? (e.Def.kind == EnemyKind.Boss ? 1.55f : Mathf.Max(e.Def.moveSpeed * 1.45f, 1.65f))
                        : e.Def.moveSpeed * 1.15f * speedMult;
                    e.Y = Mathf.Min(Game2Battlefield.WallTopY, e.Y + speedUnits * dt);
                    e.Climbing = e.Y >= Game2Battlefield.WallFootY;
                    if (e.Climbing) WaveHadWallContact = true;
                    e.PreBiteTimer = 0f;
                }
                else
                {
                    e.AttackTimer -= dt;
                    e.PreBiteTimer = (e.AttackTimer <= 0.35f) ? e.AttackTimer : 0f;
                    if (e.AttackTimer <= 0f)
                    {
                        e.AttackTimer = e.Def.attackInterval;
                        Vector3 hitPos = new Vector3(e.X, Game2Battlefield.WallTopY + 0.35f, 0f);
                        WaveWallHits++;
                        WaveHadWallContact = true;
                        ApplyWallDamage(e.Def.wallDamage * WallDamageTakenMult, hitPos);
                        Battlefield.SpawnFx("fx_wall_spark", hitPos, 0.32f, 0.32f, 0.68f, Color.white);
                        Battlefield.SpawnWallStoneDust(hitPos);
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

                    if (BossTelegraphActive)
                    {
                        _bossTelegraphTimer += dt;
                        BossTelegraphProgress = Mathf.Clamp01(_bossTelegraphTimer / BossTelegraphDuration);
                        if (_bossTelegraphTimer >= BossTelegraphDuration)
                        {
                            BossTelegraphActive = false;
                            BossTelegraphProgress = 0f;
                            e.ParryWindowActive = false;
                            _bossTelegraphTimer = 0f;
                            _bossTelegraphCooldown = BossTelegraphInterval;
                            Vector3 slamPos = new Vector3(e.X, Game2Battlefield.WallTopY + 0.3f, 0f);
                            Battlefield.SpawnLayeredBlast(slamPos, 1.05f, new Color(1f, 0.38f, 0.22f), new Color(1f, 0.20f, 0.14f), 8, 3);
                            Battlefield.SpawnWallStoneDust(slamPos);
                            WaveWallHits++;
                            ApplyWallDamage(e.Def.wallDamage * 1.4f * WallDamageTakenMult, slamPos);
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
                            BossTelegraphCount++;
                            e.ParryWindowActive = true;
                            _bossTelegraphTimer = 0f;
                            BossTelegraphProgress = 0.02f;
                            BeatScheduler.ScheduleParryOnNextFreeBeat(currentCycle + 2, out _);
                        }
                    }

                    Battlefield.UpdateBossTelegraphVisual(e, BossTelegraphActive, BossTelegraphProgress, false, 0f, (float)_battleRealtime);
                }
            }

            Battlefield.ApplySoftSeparation(dt);
            for (int i = 0; i < pool.Count; i++)
                if (pool[i].Active) Battlefield.UpdateEnemyVisualTransform(pool[i]);

            if (!sawBoss)
            {
                BossTelegraphActive = false;
                BossTelegraphProgress = 0f;
                BossStunRemaining = 0f;
            }

            TickTowers(dt);
            TickProjectiles(dt);

            float beatProg = Rhythm.GetBeatProgress01(_battleRealtime);
            bool overheated = Rhythm.IsOverheated(_battleRealtime);
            float ohProg = Rhythm.GetOverheatProgress01(_battleRealtime);
            Battlefield.TickVisuals(dt, CurrentTarget, beatProg, true, overheated, ohProg);

            if (_firstWaveStarted && _spawnQueue.Count == 0 && Battlefield.ActiveEnemyCount == 0)
            {
                if (CurrentWaveIndex < Config.waves.Count - 1)
                {
                    int clearBonus = Config.waves[CurrentWaveIndex].waveClearBonus;
                    BattleGold += clearBonus;
                    WaveGoldEarned += clearBonus;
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

        private EnemyUnit PickSmartTarget(RhythmGrade grade)
        {
            float engageMinY = Battlefield.GetEffectiveEngageMinY();
            var pool = Battlefield.EnemyPool;
            EnemyUnit best = null;
            float bestScore = float.MinValue;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.Active || !CombatRules.IsTargetInEngageZone(e.Y, engageMinY)) continue;
                float s = CombatRules.ScoreTargetForGrade(
                    grade,
                    e.Def.kind,
                    e.Y,
                    e.HasShield,
                    e.IsElite || e.IsChieftain,
                    e.Def.kind == EnemyKind.Boss && BossTelegraphActive,
                    e.WebTargetSlot >= 0);
                if (e.Affix1 == EnemyAffix.BulletMagnet || e.Affix2 == EnemyAffix.BulletMagnet) s += 15f;
                if (s > bestScore) { bestScore = s; best = e; }
            }
            return best;
        }

        public void OnRhythmPointerDown()
        {
            if (CurrentState != GameScreenState.Battle) return;
            int cyc = Rhythm.GetCurrentCycleIndex(_battleRealtime);
            if (BeatScheduler.GetNoteKind(cyc) == BeatNoteKind.HoldStart)
            {
                BeatScheduler.BeginHold(cyc);
                Audio?.Play(SfxKind.TowerSyncLeft);
                return;
            }
            OnRhythmTap();
        }

        public void OnRhythmPointerUp()
        {
            if (CurrentState != GameScreenState.Battle) return;
            if (!BeatScheduler.IsHolding) return;
            int cyc = Rhythm.GetCurrentCycleIndex(_battleRealtime);
            if (BeatScheduler.ReleaseHold(cyc, out int targetRel))
            {
                float deltaMs = Rhythm.GetDeltaMsToNearestBeat(_battleRealtime, out _);
                bool ok = deltaMs <= Rhythm.GoodWindowMs && Math.Abs(cyc - targetRel) <= 1;
                if (ok)
                {
                    FireHoldReleasePiercingShot();
                }
                else
                {
                    HoldFailCount++;
                    OnRhythmTap();
                }
            }
        }

        public void FireHoldReleasePiercingShot()
        {
            HoldSuccessCount++;
            float dmg = Config.heroBaseDamage * HeroDamageMult * 1.85f * WeaponHeat.DamageMultiplier * Fever.DamageBonusMult;
            Audio?.Play(SfxKind.HoldRelease);
            Battlefield.ShowJudgment(RhythmGrade.Great, 0);
            Battlefield.TriggerHeroShootPose(false);
            Battlefield.SpawnBeam(Battlefield.GetHeroMuzzlePos(), new Vector3(0f, -5.0f, 0f), new Color(0.38f, 0.96f, 1f, 0.98f), 0.50f, 0.30f, 35);
            Battlefield.ShowCalloutText(new Vector3(0f, 2.2f, 0f), "XUYÊN GIÁP!", new Color(0.38f, 0.96f, 1f), 0f);
            float engageLimitY = Battlefield.GetEffectiveEngageMinY() - 0.5f;
            var pool = Battlefield.EnemyPool;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.Active || e.Y < engageLimitY) continue;
                if (Mathf.Abs(e.X) <= 1.55f)
                    ApplyDirectDamageToEnemy(e, dmg, RhythmGrade.Great, isHero: true);
            }
            Chain.ApplyAuxiliaryChainBonus(1);
            UltEnergy.AddEnergy(12f);
            OnHudUpdated?.Invoke();
        }

        public void OnRhythmTap()
        {
            if (CurrentState != GameScreenState.Battle) return;
            if (CurrentTarget == null || !CurrentTarget.Active)
            {
                CurrentTarget = PickSmartTarget(RhythmGrade.Great);
                if (CurrentTarget == null) return;
            }

            int cyc = Rhythm.GetCurrentCycleIndex(_battleRealtime);
            BeatNoteKind noteKind = BeatScheduler.GetNoteKind(cyc);

            // Pressing on Forbidden Beat immediately overheats + counts as miss!
            if (noteKind == BeatNoteKind.Forbidden && !BeatScheduler.IsResolved(cyc))
            {
                BeatScheduler.MarkResolved(cyc);
                ForbiddenHitCount++;
                Rhythm.TriggerOverheat(_battleRealtime);
                WeaponHeat.AddHeat(0.45f);
                Audio?.Play(SfxKind.ForbiddenHit);
                Battlefield.ShowCalloutText(new Vector3(0f, 1.5f, 0f), "QUÁ NHIỆT! (CẤM BẤM)", new Color(1f, 0.24f, 0.36f), 0f);
                ApplyRhythmGrade(RhythmGrade.Miss, cyc, noteKind);
                return;
            }

            var res = Rhythm.JudgeTap(_battleRealtime, hideGoodAsMiss: RuleAllOrNothing);
            if (!res.Accepted) return;

            ApplyRhythmGrade(res.Grade, res.CycleIndex, noteKind);
        }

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
            double targetTime = nextCycle * Rhythm.CycleSeconds + (Rhythm.TotalOffsetMs * 0.001) + offsetSec;
            if (targetTime <= _battleRealtime) targetTime += Rhythm.CycleSeconds;
            _battleRealtime = targetTime;
            if (Rhythm.IsOverheated(_battleRealtime)) _battleRealtime += Rhythm.OverheatSeconds + 0.05;

            var res = Rhythm.JudgeTap(_battleRealtime, hideGoodAsMiss: RuleAllOrNothing);
            if (res.Accepted) ApplyRhythmGrade(res.Grade, res.CycleIndex, BeatScheduler.GetNoteKind(res.CycleIndex));
            return res;
        }

        private void ApplyRhythmGrade(RhythmGrade grade, int cycleIndex, BeatNoteKind noteKind)
        {
            LastGrade = grade;
            int chainBefore = Chain.CurrentChain;

            // Onboarding slow-mo lifts after first Great
            if (OnboardingStep == 1 && grade == RhythmGrade.Great && !_firstGreatDoneInOnboarding)
            {
                _firstGreatDoneInOnboarding = true;
                Time.timeScale = 1f;
                OnboardingStep = 2;
                OfflineAnalyticsService.LogOnboardingStep("first_great", true);
            }

            // All-or-Nothing rule breaker: Great grants +1 bonus chain below chain 40
            if (RuleAllOrNothing && grade == RhythmGrade.Great)
            {
                Chain.ApplyGrade(RhythmGrade.Great);
                if (Chain.CurrentChain < 40) Chain.ApplyAuxiliaryChainBonus(1);
            }
            else
            {
                Chain.ApplyGrade(grade);
            }

            // Chain Anchor: first Miss keeps +1 chain bonus
            if (RuleChainAnchor && grade == RhythmGrade.Miss && !_chainAnchorUsed)
            {
                _chainAnchorUsed = true;
                Chain.SetChainForTest(Chain.CurrentChain + 1);
            }

            // Pact Overclock downside: Miss hurts wall 60 HP
            if (PactOverclockActive && grade == RhythmGrade.Miss)
                ApplyWallDamage(60f, null);

            // Fever & Energy & Heat
            bool startedFever = Fever.ApplyGrade(grade);
            if (startedFever)
            {
                Audio?.Play(SfxKind.FeverStart);
                Battlefield.ShowCalloutText(new Vector3(0f, 1.8f, 0f), "FEVER BÙNG NỔ!", new Color(1f, 0.88f, 0.16f), 0f);
            }
            UltEnergy.ApplyGrade(grade, Fever.IsActive);

            bool vented = WeaponHeat.ApplyGrade(grade);
            if (vented) TriggerHeatVentBlast();

            // Last Stand golden beat check
            if (LastStand.IsActive && noteKind == BeatNoteKind.LastStandGold)
            {
                var outcome = LastStand.RegisterGoldenBeat(grade);
                if (outcome == LastStandOutcome.Success)
                {
                    LastStandSuccessCount++;
                    WallHp = Mathf.Min(WallMaxHp, WallHp + WallMaxHp * 0.12f);
                    int aux = Chain.ApplyAuxiliaryChainBonus(8);
                    UltEnergy.AddEnergy(40f);
                    Battlefield.SetWallVisual(WallHp / WallMaxHp);
                    Audio?.Play(SfxKind.Victory);
                    string lsTxt = aux > 0 ? $"LẬT KÈO! +12% HP +{aux} CHUỖI" : "LẬT KÈO! +12% HP +40% ULT";
                    Battlefield.ShowCalloutText(new Vector3(0f, 2.2f, 0f), lsTxt, new Color(1f, 0.92f, 0.25f), 0f);
                }
            }

            // Parry check (only fires when player hits Great on the scheduled Parry Beat!)
            if (grade == RhythmGrade.Great && noteKind == BeatNoteKind.Parry)
            {
                HandleParryBeatSuccess();
                BeatScheduler.MarkResolved(cycleIndex);
            }

            // Beat-synced tower empowerment (left odd, right even)
            if (grade == RhythmGrade.Great && cycleIndex != _lastBeatTowerSyncCycle)
            {
                _lastBeatTowerSyncCycle = cycleIndex;
                for (int s = 0; s < Battlefield.Towers.Length; s++)
                {
                    var tw = Battlefield.Towers[s];
                    if (tw != null && tw.Kind != TowerKind.None && !tw.Webbed && TowerSynergyRules.IsBeatEmpowered(s, cycleIndex, grade))
                    {
                        tw.EmpowerTimer = 0.55f;
                        Audio?.Play(s == 0 ? SfxKind.TowerSyncLeft : SfxKind.TowerSyncRight);
                    }
                }
            }

            LastChainDelta = Chain.CurrentChain - chainBefore;
            LastChainDeltaTimer = 0.75f;
            MatchScore += grade == RhythmGrade.Great ? 150 + Chain.CurrentChain * 3 : (grade == RhythmGrade.Good ? 80 : 0);

            FireHeroShot(grade);
        }

        private void TriggerHeatVentBlast()
        {
            Audio?.Play(SfxKind.HeatVent);
            Battlefield.SpawnHeatVentBlast();
            float engageLimitY = Battlefield.GetEffectiveEngageMinY() - 0.5f;
            var pool = Battlefield.EnemyPool;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.Active || e.Y < engageLimitY) continue;
                if (e.Y >= Game2Battlefield.WallFootY - 0.5f)
                    e.Y = Mathf.Max(Game2Battlefield.SpawnY, e.Y - 1.35f);
                if (RuleOverheatNova)
                    ApplyDirectDamageToEnemy(e, 380f * HeroDamageMult, RhythmGrade.Good, isHero: true);
            }
            Battlefield.ShowCalloutText(new Vector3(0f, 2.2f, 0f), "XẢ NHIỆT ĐẨY LÙI!", new Color(1f, 0.52f, 0.16f), 0f);
        }

        private void HandleParryBeatSuccess()
        {
            var pool = Battlefield.EnemyPool;
            bool parriedAny = false;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.Active) continue;
                if (e.Def.kind == EnemyKind.Boss && BossTelegraphActive)
                {
                    BossParryCount++;
                    BossTelegraphActive = false;
                    BossTelegraphProgress = 0f;
                    e.ParryWindowActive = false;
                    _bossTelegraphTimer = 0f;
                    _bossTelegraphCooldown = 2.8f;
                    _bossWeakpointStunCooldown = BossWeakpointStunCooldownSeconds;
                    e.StunTimer = e.Def.stunDuration;
                    e.WeakpointGreatHits = 0;
                    BossWeakpointHits = 0;
                    e.Hp = Mathf.Max(1f, e.Hp - e.MaxHp * 0.08f);
                    BossHp = e.Hp;
                    BossStunRemaining = e.StunTimer;
                    BossStunCount++;
                    parriedAny = true;
                    OnBossParried?.Invoke();
                    OnBossStunned?.Invoke(e.Hp, e.MaxHp, e.StunTimer);
                }
                else if (e.Def.kind == EnemyKind.CountdownBomb && e.ParryWindowActive)
                {
                    e.ParryWindowActive = false;
                    Vector3 bp = e.Go.transform.position;
                    Battlefield.SpawnLayeredBlast(bp, 1.35f, new Color(1f, 0.90f, 0.25f), new Color(1f, 0.48f, 0.14f), 12, 4);
                    // Kick bomb back damaging nearby horde!
                    for (int k = 0; k < pool.Count; k++)
                    {
                        var o = pool[k];
                        if (o.Active && o != e && Vector2.Distance(o.Go.transform.position, bp) <= 2.4f)
                            ApplyDirectDamageToEnemy(o, e.Def.explosionDamage, RhythmGrade.Great, isHero: true);
                    }
                    Battlefield.KillEnemy(e);
                    parriedAny = true;
                }
            }
            if (parriedAny)
            {
                Audio?.Play(SfxKind.ParrySuccess);
                Battlefield.ShowCalloutText(new Vector3(0f, 1.7f, 0f), "PHẢN ĐÒN THÀNH CÔNG!", new Color(1f, 0.94f, 0.22f), 0f);
                Battlefield.ShakeScreen(0.18f);
            }
        }

        private void FireHeroShot(RhythmGrade grade)
        {
            Battlefield.ShowJudgment(grade, LastChainDelta);
            Battlefield.TriggerHeroShootPose(false);
            if (grade == RhythmGrade.Miss)
                Battlefield.SpawnOverheatSmokeAtHero();
            else
                Battlefield.SpawnFx("fx_muzzle", Battlefield.GetHeroMuzzlePos(), 0.16f, 0.28f, 0.45f, Color.white);

            Audio.Play(grade == RhythmGrade.Great ? SfxKind.Great : (grade == RhythmGrade.Good ? SfxKind.Good : SfxKind.Miss), Chain.CurrentChain);
            if (grade == RhythmGrade.Great && Save.vibration) Battlefield.ShakeScreen(0.06f);

            var target = PickSmartTarget(grade);
            if (target == null) return;
            CurrentTarget = target;
            if (grade == RhythmGrade.Great) Battlefield.ShowPriorityLockReticle(target);

            // Great shoots webbed tower webs first!
            if (grade == RhythmGrade.Great)
            {
                for (int s = 0; s < Battlefield.Towers.Length; s++)
                {
                    var tw = Battlefield.Towers[s];
                    if (tw != null && tw.Webbed)
                    {
                        tw.WebHitsLeft--;
                        if (tw.WebHitsLeft <= 0)
                        {
                            tw.Webbed = false;
                            Battlefield.ShowCalloutText(tw.BasePos, "GỠ TƠ THÁP!", new Color(0.45f, 1f, 0.78f), 0.8f);
                        }
                        break;
                    }
                }
            }

            float engageLimitY = Battlefield.GetEffectiveEngageMinY() - 0.5f;
            bool pierce = Chain.ActiveTier >= MilestoneTier.Pierce25;
            float dmg = Config.heroBaseDamage * HeroDamageMult;
            Battlefield.SpawnProjectile(Battlefield.GetHeroMuzzlePos(), target, true, false, pierce, 19f, dmg, 0f, 0f, grade);

            var pool = Battlefield.EnemyPool;
            if (Chain.ActiveTier == MilestoneTier.Ricochet10 && grade != RhythmGrade.Miss)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    var o = pool[i];
                    if (o.Active && o != target && o.Y >= engageLimitY)
                    {
                        Battlefield.SpawnProjectile(target.Go.transform.position + Vector3.up * 0.5f, o, true, false, false, 16f, dmg * 0.45f, 0f, 0f, grade);
                        break;
                    }
                }
            }

            if (Chain.ActiveTier >= MilestoneTier.ChainLightning50 && grade == RhythmGrade.Great)
            {
                int zapped = 0;
                for (int i = 0; i < pool.Count && zapped < 3; i++)
                {
                    var o = pool[i];
                    if (!o.Active || o.Y < engageLimitY) continue;
                    Battlefield.SpawnFx("fx_lightning", o.Go.transform.position + Vector3.up * 0.8f, 0.24f, 0.35f, 0.52f, Color.white);
                    ApplyDirectDamageToEnemy(o, dmg * 0.4f, RhythmGrade.Good, isHero: true);
                    zapped++;
                }
            }

            OnHudUpdated?.Invoke();
        }

        public void OnUltimatePointerDown()
        {
            if (CurrentState != GameScreenState.Battle) return;
            _ultPointerHolding = true;
            _ultHoldElapsed = 0f;
        }

        public void OnUltimatePointerUp()
        {
            if (!_ultPointerHolding) return;
            float held = _ultHoldElapsed;
            _ultPointerHolding = false;
            _ultHoldElapsed = 0f;

            if (held >= UltimateEnergySystem.TrueUltimateHoldSeconds && CanTriggerTrueUltimate)
                TryCastTrueUltimate(held);
            else
                TryCastUltimate();
        }

        /// <summary>Normal Ultimate: consumes Energy ONLY — NEVER breaks or consumes Chain!</summary>
        public bool TryCastUltimate()
        {
            if (CurrentState != GameScreenState.Battle) return false;
            if (!UltEnergy.TryCastNormal()) return false;

            NormalUltCasts++;
            _hitStopTimer = 0.055f;
            float engageLimitY = Battlefield.GetEffectiveEngageMinY() - 0.5f;
            var pool = Battlefield.EnemyPool;
            Battlefield.TriggerUltimateSequence(Battlefield.GetActiveEnemies(), isTrueUltimate: false);
            Audio.Play(SfxKind.Explosion);

            float ultDmg = Config.ultimateDamage * HeroDamageMult;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.Active || e.Y < engageLimitY) continue;
                float d = e.Def.kind == EnemyKind.Boss ? Mathf.Min(ultDmg, e.MaxHp * 0.08f) : ultDmg;
                ApplyDirectDamageToEnemy(e, d, RhythmGrade.Great, isHero: true);
            }
            OnHudUpdated?.Invoke();
            return true;
        }

        /// <summary>True Ultimate: requires Energy full + >= 0.4s hold + sacrifices Chain UltimateCost for 2.2x damage!</summary>
        public bool TryCastTrueUltimate(float holdSeconds = 0.45f)
        {
            if (CurrentState != GameScreenState.Battle) return false;
            if (!UltEnergy.TryCastTrue(Chain, holdSeconds)) return false;

            TrueUltCasts++;
            _hitStopTimer = 0.07f;
            float engageLimitY = Battlefield.GetEffectiveEngageMinY() - 0.5f;
            var pool = Battlefield.EnemyPool;
            Battlefield.TriggerUltimateSequence(Battlefield.GetActiveEnemies(), isTrueUltimate: true);
            Audio.Play(SfxKind.TrueUltimate);
            Battlefield.ShowCalloutText(new Vector3(0f, 2.2f, 0f), "TRUE ULTIMATE!", new Color(1f, 0.72f, 0.16f), 0f);

            float ultDmg = Config.ultimateDamage * HeroDamageMult * 2.2f;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.Active || e.Y < engageLimitY) continue;
                float d = e.Def.kind == EnemyKind.Boss ? Mathf.Min(ultDmg, e.MaxHp * 0.14f) : ultDmg;
                ApplyDirectDamageToEnemy(e, d, RhythmGrade.Great, isHero: true);
            }
            OnHudUpdated?.Invoke();
            return true;
        }

        private void TickTowers(float dt)
        {
            bool overcharged = ActiveSynergy.Kind == TowerSynergyKind.OverchargedRounds;
            for (int i = 0; i < Battlefield.Towers.Length; i++)
            {
                var slot = Battlefield.Towers[i];
                if (slot.Kind == TowerKind.None || slot.Level <= 0 || slot.Webbed) continue;

                slot.FireTimer -= dt;
                if (slot.FireTimer > 0f) continue;

                var target = PickSmartTarget(RhythmGrade.Good);
                if (target == null) continue;

                var def = Config.GetTower(slot.Kind);
                float dmg = def.baseDamage * TowerDamageMult;
                if (slot.Level >= 2) dmg *= def.level2DamageMult;
                dmg *= (1f + (GetMetaTowerLevel(slot.Kind) - 1) * 0.12f);

                bool empowered = slot.EmpowerTimer > 0f;
                if (empowered) dmg *= 1.45f;

                float rate = def.fireRate * TowerRateMult * (overcharged ? 1.25f : 1.0f);
                if (slot.Kind == TowerKind.MachineGun && slot.Level >= 3 && Chain.CurrentChain >= 20)
                    rate *= 1.25f;

                float blast = def.blastRadiusNorm * Game2Battlefield.WorldWidth;
                if (slot.Kind == TowerKind.Cannon && slot.Level >= 3)
                    blast *= def.level3BlastMult;

                float kb = (slot.Kind == TowerKind.Cannon && slot.Level >= 3) ? def.level3Knockback * 16f : 0f;
                bool isIce = slot.Kind == TowerKind.Ice;
                bool isLight = slot.Kind == TowerKind.Lightning;
                bool isCannon = slot.Kind == TowerKind.Cannon;
                bool pierce = slot.Kind == TowerKind.MachineGun && slot.Level >= 3 && def.level3Pierce;

                Battlefield.SpawnProjectile(
                    slot.BasePos + Vector3.down * 0.25f,
                    target, false, isCannon, pierce,
                    isCannon ? 9.5f : (isIce ? 12.5f : (isLight ? 22f : 16f)),
                    dmg, blast, kb, RhythmGrade.Good,
                    isIce: isIce, isLightning: isLight, beatEmpowered: empowered);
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
            float engageLimitY = Battlefield.GetEffectiveEngageMinY() - 0.5f;
            var pool = Battlefield.EnemyPool;

            if (b.IsIce && b.Target != null && b.Target.Active)
            {
                var e = b.Target;
                e.SlowTimer = 2.05f;
                e.IceStacks++;
                if (e.IceStacks >= 4)
                {
                    e.IceStacks = 0;
                    if (e.Def.kind != EnemyKind.Boss)
                    {
                        e.FreezeTimer = (e.IsElite || e.IsChieftain) ? 0.55f : 1.15f;
                        Battlefield.SpawnFx("fx_ice", e.Go.transform.position + Vector3.up * 0.6f, 0.3f, 0.42f, 0.86f, new Color(0.35f, 0.96f, 1f));
                    }
                }
                if (ActiveSynergy.Kind == TowerSynergyKind.Superconduct && e.ArmorShredTimer > 0f)
                {
                    Battlefield.SpawnLayeredBlast(b.TargetPos, 0.65f, new Color(0.42f, 0.96f, 1f), new Color(0.74f, 0.40f, 1f), 4, 1);
                }
                ApplyDirectDamageToEnemy(e, b.Damage, b.Grade, isHero: false);
                return;
            }

            if (b.IsLightning && b.Target != null && b.Target.Active)
            {
                int bounces = 3 + ExtraLightningBounces + (b.BeatEmpowered ? 1 : 0);
                var current = b.Target;
                b.HitSet.Add(current);
                Audio?.Play(SfxKind.LightningZap);
                for (int hop = 0; hop < bounces && current != null; hop++)
                {
                    if (ActiveSynergy.Kind == TowerSynergyKind.Superconduct && (current.SlowTimer > 0f || current.FreezeTimer > 0f))
                        current.ArmorShredTimer = 3.2f;
                    if (ActiveSynergy.Kind == TowerSynergyKind.OverchargedRounds && current.Y >= Game2Battlefield.WallTopY - 0.3f)
                        current.StunTimer = Mathf.Max(current.StunTimer, 0.30f);

                    float hopDmg = b.Damage * Mathf.Pow(0.76f, hop);
                    ApplyDirectDamageToEnemy(current, hopDmg, b.Grade, isHero: false);

                    EnemyUnit next = null;
                    float bestD = 2.6f;
                    for (int k = 0; k < pool.Count; k++)
                    {
                        var o = pool[k];
                        if (!o.Active || b.HitSet.Contains(o) || o.Y < engageLimitY) continue;
                        float d = Vector2.Distance(o.Go.transform.position, current.Go.transform.position);
                        if (d < bestD) { bestD = d; next = o; }
                    }
                    if (next != null)
                    {
                        Battlefield.SpawnBeam(current.Go.transform.position + Vector3.up * 0.6f, next.Go.transform.position + Vector3.up * 0.6f, new Color(0.76f, 0.36f, 1f, 0.96f), 0.17f, 0.18f, 35);
                        Battlefield.SpawnBeam(current.Go.transform.position + Vector3.up * 0.6f, next.Go.transform.position + Vector3.up * 0.6f, new Color(1f, 0.90f, 0.32f, 0.90f), 0.06f, 0.12f, 36);
                        b.HitSet.Add(next);
                    }
                    current = next;
                }
                return;
            }

            if (b.IsCannon && b.BlastRadius > 0f)
            {
                float blastDmg = b.Damage * ExplosionDamageMult;
                Battlefield.SpawnLayeredBlast(b.TargetPos, 0.95f, new Color(1f, 0.92f, 0.65f), new Color(1f, 0.55f, 0.15f), 8, 3);
                Audio.Play(SfxKind.Explosion);
                for (int i = 0; i < pool.Count; i++)
                {
                    var e = pool[i];
                    if (!e.Active || e.Y < engageLimitY) continue;
                    if (Vector2.Distance(e.Go.transform.position, b.TargetPos) <= b.BlastRadius)
                    {
                        ApplyDirectDamageToEnemy(e, blastDmg, b.Grade, isHero: false);
                        if (b.Knockback > 0f && e.Active)
                            e.Y = Mathf.Max(Game2Battlefield.SpawnY, e.Y - b.Knockback);
                    }
                }

                // Synergy: Ice + Cannon -> Shatter Shrapnel (3 ice shards!)
                if (ActiveSynergy.Kind == TowerSynergyKind.ShatterShrapnel)
                {
                    int spawned = 0;
                    for (int i = 0; i < pool.Count && spawned < 3; i++)
                    {
                        var e = pool[i];
                        if (!e.Active || e.Y < engageLimitY) continue;
                        Battlefield.SpawnProjectile(b.TargetPos, e, false, false, false, 15f, blastDmg * 0.32f, 0f, 0f, RhythmGrade.Good, isIce: true, isShrapnel: true);
                        spawned++;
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
                int hit = 0;
                for (int i = 0; i < pool.Count && hit < b.PierceLeft; i++)
                {
                    var e = pool[i];
                    if (e == b.Target || !e.Active || e.Y < engageLimitY) continue;
                    ApplyDirectDamageToEnemy(e, b.Damage * 0.65f, b.Grade, b.FromHero);
                    hit++;
                }
            }
        }

        public void ApplyDirectDamageToEnemy(EnemyUnit e, float baseDamage, RhythmGrade grade, bool isHero)
        {
            if (e == null || !e.Active) return;

            HitResolution res;
            bool iceShatter = false;
            if (isHero)
            {
                res = CombatRules.ResolveHeroHitEx(
                    e.Def,
                    ref e.Hp,
                    ref e.HasShield,
                    ref e.WeakpointGreatHits,
                    baseDamage,
                    grade,
                    e.Def.kind == EnemyKind.Boss && BossWeakpointActive,
                    e.FreezeTimer > 0f,
                    e.ArmorShredTimer > 0f,
                    e.Affix1 == EnemyAffix.RhythmArmor || e.Affix2 == EnemyAffix.RhythmArmor,
                    WeaponHeat.DamageMultiplier,
                    Fever.DamageBonusMult,
                    out iceShatter);
            }
            else
            {
                res = CombatRules.ResolveTowerHit(e.Def, ref e.Hp, e.HasShield, baseDamage);
            }

            e.HitFlashTimer = 0.06f;

            // Climb knockback on Great hits
            if (isHero && grade == RhythmGrade.Great && e.Climbing && e.Def.kind != EnemyKind.Boss)
                e.Y = Mathf.Max(Game2Battlefield.WallFootY - 0.35f, e.Y - 0.32f);

            if (res.WasBlockedByShield)
            {
                Battlefield.SpawnFx("fx_ice", e.Go.transform.position + Vector3.up * 0.65f, 0.24f, 0.28f, 0.48f, new Color(0.55f, 0.90f, 1f));
                Battlefield.ShowCalloutText(e.Go.transform.position, "CHẶN!", new Color(0.68f, 0.90f, 1f), 1.35f);
                return;
            }

            if (iceShatter)
            {
                Audio?.Play(SfxKind.IceShatter);
                Vector3 spos = e.Go.transform.position;
                var pool = Battlefield.EnemyPool;
                for (int i = 0; i < pool.Count; i++)
                {
                    var o = pool[i];
                    if (o.Active && o != e && Vector2.Distance(o.Go.transform.position, spos) <= 1.75f)
                        o.Hp -= res.FinalDamage * 0.45f * IceShatterMult;
                }
            }

            if (res.BrokeShield)
            {
                RealShieldBreaks++;
                OnShieldBroken?.Invoke();
                Audio.Play(SfxKind.ShieldBreak);
                Battlefield.SpawnFx("fx_shield_break", e.Go.transform.position + Vector3.up * 0.65f, 0.52f, 0.48f, 1.15f, Color.white);
                Battlefield.SpawnLayeredBlast(e.Go.transform.position + Vector3.up * 0.65f, 0.85f, new Color(0.45f, 0.96f, 1f), new Color(0.25f, 0.78f, 1f), 8, 2);
                Battlefield.ShowCalloutText(e.Go.transform.position, "VỠ KHIÊN!", new Color(0.38f, 0.96f, 1f), 2.75f);
                Battlefield.ShakeScreen(0.12f);
            }

            // Defer weakpoint stun while Boss is telegraphing (for natural Parry) or during brief stun cooldown (avoids stun-lock)!
            if (res.TriggeredBossStun && e.Def.kind == EnemyKind.Boss && (BossTelegraphActive || _bossWeakpointStunCooldown > 0f))
            {
                res.TriggeredBossStun = false;
                e.WeakpointGreatHits = Math.Max(0, e.Def.weakpointHitsToStun - 1);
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
                BossStunCount++;
                BossTelegraphActive = false;
                BossTelegraphProgress = 0f;
                _bossTelegraphTimer = 0f;
                _bossTelegraphCooldown = 1.8f;
                _bossWeakpointStunCooldown = BossWeakpointStunCooldownSeconds;
                Audio.Play(SfxKind.BossStun);
                OnBossStunned?.Invoke(e.Hp, e.MaxHp, e.StunTimer);
                Battlefield.ClearCalloutsContaining("ĐIỂM YẾU");
                Battlefield.SpawnLayeredBlast(e.Go.transform.position + Vector3.up * 1.1f, 1.18f, new Color(1f, 0.95f, 0.35f), new Color(1f, 0.78f, 0.16f), 12, 3);
                Battlefield.UpdateBossTelegraphVisual(e, false, 0f, true, e.StunTimer, (float)_battleRealtime);
            }

            bool isImportantDmg = isHero && (grade == RhythmGrade.Great || res.FinalDamage >= 120f);
            Color col = grade == RhythmGrade.Great ? new Color(1f, 0.85f, 0.15f) : (isHero ? Color.white : new Color(0.7f, 0.92f, 1f));
            Battlefield.AddDamagePopup(e, Mathf.RoundToInt(res.FinalDamage), col, isImportantDmg);

            if (e.Hp <= 0f)
            {
                Vector3 pos = e.Go.transform.position + Vector3.up * 0.5f;
                float waveGoldWeight = Config.waves[Mathf.Clamp(CurrentWaveIndex, 0, Config.waves.Count - 1)].goldWeight;
                int reward = Mathf.Max(1, Mathf.RoundToInt(e.Def.goldReward * waveGoldWeight * Fever.GoldBonusMult * (e.IsChieftain ? 2.2f : (e.IsElite ? 1.4f : 1.0f))));
                bool isBoss = e.Def.kind == EnemyKind.Boss;
                bool isChieftain = e.IsChieftain;
                bool explode = res.TriggeredChainExplosion;
                float expDmg = e.Def.explosionDamage * ExplosionDamageMult;
                float expRadius = e.Def.explosionRadiusNorm * Game2Battlefield.WorldWidth;

                WaveKillCount++;
                WaveKillYSum += e.Y;
                MatchScore += isBoss ? 3000 : (isChieftain ? 600 : (e.IsElite ? 250 : 60));
                if (WaveFirstKillTime < 0f) WaveFirstKillTime = (float)_battleRealtime - WaveStartBattleTime;

                Battlefield.KillEnemy(e);
                BattleGold += reward;
                WaveGoldEarned += reward;
                Battlefield.SpawnFx("fx_gold_burst", pos, 0.35f, 0.22f, 0.45f, Color.white, driftUp: true);

                if (isChieftain)
                {
                    Fever.TriggerMiniFever(4.5f);
                    Battlefield.ShowCalloutText(pos, "HẠ THỦ LĨNH! +FEVER", new Color(1f, 0.86f, 0.22f), 1.4f);
                }

                if (isBoss)
                {
                    BossDead = true;
                    BossActive = false;
                    BossTelegraphActive = false;
                    BossTelegraphProgress = 0f;
                    BossStunRemaining = 0f;
                    BossHp = 0f;
                    OnBossDied?.Invoke();
                }

                if (explode)
                {
                    WaveExplosiveChains++;
                    OnExplosiveChain?.Invoke();
                    Audio.Play(SfxKind.Explosion);
                    Battlefield.SpawnLayeredBlast(pos, 1.32f, new Color(1f, 0.88f, 0.42f), new Color(1f, 0.46f, 0.14f), 14, 5);
                    Battlefield.ShakeScreen(0.18f);
                    float engageLimitY = Battlefield.GetEffectiveEngageMinY() - 0.5f;
                    var pool = Battlefield.EnemyPool;
                    for (int i = 0; i < pool.Count; i++)
                    {
                        var other = pool[i];
                        if (!other.Active || other.Y < engageLimitY) continue;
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
            Battlefield.ShakeScreen(0.12f);
            if (hitPos.HasValue)
                Battlefield.ShowCalloutText(hitPos.Value, $"-{dmg:0} THÀNH!", new Color(1f, 0.32f, 0.24f), 0.75f);

            // Check Last Stand (max 2 triggers at 40% & 15%, pushes enemies back + 3 golden beats!)
            if (!defeated && LastStand.CheckTrigger(WallHp, WallMaxHp))
            {
                int cyc = Rhythm.GetCurrentCycleIndex(_battleRealtime);
                BeatScheduler.ScheduleLastStandBeats(cyc + 2);
                var pool = Battlefield.EnemyPool;
                for (int i = 0; i < pool.Count; i++)
                    if (pool[i].Active) pool[i].Y = Mathf.Max(Game2Battlefield.SpawnY, pool[i].Y - 1.8f);
                Battlefield.ShowCalloutText(new Vector3(0f, 1.8f, 0f), "LAST STAND! 3 PHÁCH VÀNG!", new Color(1f, 0.92f, 0.22f), 0f);
            }

            if (defeated)
            {
                LogMatchAnalytics("defeat");
                Audio.Play(SfxKind.Defeat);
                SetScreen(GameScreenState.Defeat);
            }
        }

        public void TriggerVictoryWithRewards() => FinishVictory();

        public void SetBattleStateForCapture(int battleGold, float wallHpRatio, float upgradeCountdown = 8f)
        {
            BattleGold = battleGold;
            WallHp = Mathf.Clamp(WallMaxHp * wallHpRatio, 100f, WallMaxHp);
            WallHitAlertTimer = 0f;
            Battlefield.SetWallVisual(WallHp / Mathf.Max(1f, WallMaxHp));
            UpgradeCountdown = upgradeCountdown;
            OnHudUpdated?.Invoke();
        }

        public void ResetBossTelegraphForCapture()
        {
            BossTelegraphActive = false;
            BossTelegraphProgress = 0f;
            _bossTelegraphTimer = 0f;
            _bossTelegraphCooldown = 4.0f;
            var active = Battlefield.GetActiveEnemies();
            for (int i = 0; i < active.Count; i++)
                if (active[i].Def.kind == EnemyKind.Boss)
                    Battlefield.UpdateBossTelegraphVisual(active[i], false, 0f, false, 0f, (float)_battleRealtime);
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
                if (active[i].Def.kind == EnemyKind.Boss)
                    Battlefield.UpdateBossTelegraphVisual(active[i], true, BossTelegraphProgress, false, 0f, (float)_battleRealtime);
            OnHudUpdated?.Invoke();
        }

        public void ForceHeroShotForCapture(RhythmGrade grade)
        {
            if (CurrentState != GameScreenState.Battle) return;
            if (grade == RhythmGrade.Miss) Rhythm.TriggerOverheat(_battleRealtime);
            FireHeroShot(grade);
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
            if (MatchScore > Save.bestScore) Save.bestScore = MatchScore;
            if (!Save.onboardingCompleted && !IsAutoplayEnabled)
            {
                Save.onboardingCompleted = true;
                OfflineAnalyticsService.LogOnboardingStep("first_win", true);
            }
            SaveService.Save(Save);

            int total = Math.Max(1, Chain.GreatCount + Chain.GoodCount + Chain.MissCount);
            int greatPct = Mathf.RoundToInt(100f * Chain.GreatCount / total);
            LastChallengeCode = ChallengeCodeService.Encode(1, 1, ActiveMatchSeed, MatchScore, greatPct);
            OfflineAnalyticsService.LogChallengeCode("code_generated", LastChallengeCode);
            LogMatchAnalytics("victory");

            Audio.Play(SfxKind.Victory);
            SetScreen(GameScreenState.Victory);
        }

        private void LogMatchAnalytics(string result)
        {
            OfflineAnalyticsService.LogMatchEnd(
                IsAutoplayEnabled,
                IsAutoplayEnabled ? AutoplayConfig.Profile : "player",
                ActiveMatchSeed,
                result,
                (float)_battleRealtime,
                CurrentWaveIndex + 1,
                Mathf.CeilToInt(WallHp),
                Mathf.CeilToInt(WallMaxHp),
                Mathf.CeilToInt(WallHp),
                BattleGold,
                Chain.GreatCount,
                Chain.GoodCount,
                Chain.MissCount,
                Chain.BestChain,
                Fever.ActivationCount,
                NormalUltCasts,
                TrueUltCasts,
                BossStunCount,
                BossParryCount,
                P95FrameMs,
                Rhythm.ActiveTimingPreset.ToString());
        }

        // ===== Between-Wave Upgrades =====
        public int GetCardPurchaseCount(UpgradeCardId id) => CardPurchases.TryGetValue(id, out var c) ? c : 0;
        public int GetTagCount(CardTag tag) => OwnedTagCounts.TryGetValue(tag, out var c) ? c : 0;
        public int GetRerollCost() => UpgradeOfferRules.GetRerollCost(RerollsUsedThisMatch);

        public bool TryRerollOffers()
        {
            int cost = GetRerollCost();
            int g = BattleGold;
            if (!CombatRules.TrySpendGold(ref g, cost)) return false;
            BattleGold = g;
            WaveGoldSpent += cost;
            RerollsUsedThisMatch++;
            _upgradeRollSeed += 7919;
            Audio?.Play(SfxKind.Upgrade);
            OnHudUpdated?.Invoke();
            return true;
        }

        public List<BetweenWaveOffer> GetBetweenWaveOffers()
        {
            var t0 = Battlefield.Towers[0];
            var t1 = Battlefield.Towers[1];
            return UpgradeOfferRules.BuildDotAOffers(
                Config,
                CardPurchases,
                OwnedTagCounts,
                RuleBreakersBought,
                t0 != null ? t0.Level : 0,
                t0 != null && t0.Kind != TowerKind.None ? t0.Kind : Save.selectedTowerLeft,
                t1 != null ? t1.Level : 0,
                t1 != null && t1.Kind != TowerKind.None ? t1.Kind : Save.selectedTowerRight,
                WallHp,
                WallMaxHp,
                RepairsThisWave,
                _upgradeRollSeed + CurrentWaveIndex * 131 + TotalUpgradesBoughtThisMatch * 17);
        }

        public bool TryBuyBetweenWaveOffer(BetweenWaveOffer offer)
        {
            bool ok = false;
            switch (offer.Kind)
            {
                case BetweenWaveOfferKind.HeroCard:
                case BetweenWaveOfferKind.TowerCard:
                case BetweenWaveOfferKind.WallCard:
                    ok = offer.CardDef != null && TryBuyCard(offer.CardDef);
                    break;
                case BetweenWaveOfferKind.TowerBuildOrUpgrade:
                    ok = TryBuildOrUpgradeTower(offer.SlotIndex, offer.TowerKind);
                    break;
                case BetweenWaveOfferKind.WallRepair:
                    ok = TryRepairWall();
                    break;
            }
            if (ok) TotalUpgradesBoughtThisMatch++;
            return ok;
        }

        public bool TryBuyCard(UpgradeCardDef card)
        {
            if (GetCardPurchaseCount(card.id) >= card.maxPurchasesPerMatch) return false;
            int g = BattleGold;
            if (!CombatRules.TrySpendGold(ref g, card.cost)) return false;
            BattleGold = g;
            WaveGoldSpent += card.cost;
            CardPurchases[card.id] = GetCardPurchaseCount(card.id) + 1;
            if (card.isRuleBreaker) RuleBreakersBought++;
            if (card.tag != CardTag.None)
                OwnedTagCounts[card.tag] = GetTagCount(card.tag) + 1;

            // Check 3-card Tag Evolution bonus!
            if (card.tag != CardTag.None && GetTagCount(card.tag) == UpgradeOfferRules.TagEvolutionThreshold)
            {
                switch (card.tag)
                {
                    case CardTag.Lightning: ExtraLightningBounces += 1; break;
                    case CardTag.Explosion: ExplosionDamageMult += 0.35f; break;
                    case CardTag.Rhythm: HeroDamageMult += 0.25f; break;
                    case CardTag.Wall: WallDamageTakenMult *= 0.80f; break;
                }
                Battlefield.ShowCalloutText(new Vector3(0f, 1.5f, 0f), $"TIẾN HÓA {UpgradeOfferRules.GetTagDisplayName(card.tag)}!", new Color(1f, 0.90f, 0.22f), 0f);
            }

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
                case UpgradeCardId.UltimateDiscount:
                    Chain.UltimateCost = (int)card.value;
                    UltEnergy.MaxEnergy = 80f;
                    break;
                case UpgradeCardId.PrecisionBlade:
                    RulePrecisionBlade = true;
                    Rhythm.SetTimingWindows(75f, 200f);
                    HeroDamageMult += card.value;
                    break;
                case UpgradeCardId.AllOrNothing:
                    RuleAllOrNothing = true;
                    break;
                case UpgradeCardId.OverheatNova:
                    RuleOverheatNova = true;
                    break;
                case UpgradeCardId.ChainAnchor:
                    RuleChainAnchor = true;
                    break;
                case UpgradeCardId.ExtendedFever:
                    Fever.Threshold = 10;
                    break;
                case UpgradeCardId.PactBloodFire:
                    HeroDamageMult += card.value;
                    WallMaxHp = Mathf.Max(1500f, WallMaxHp * 0.80f);
                    WallHp = Mathf.Min(WallHp, WallMaxHp);
                    Battlefield.SetWallVisual(WallHp / WallMaxHp);
                    break;
                case UpgradeCardId.PactOverclock:
                    PactOverclockActive = true;
                    TowerRateMult += card.value;
                    break;
                case UpgradeCardId.IceNovaCard:
                    IceShatterMult += card.value;
                    break;
                case UpgradeCardId.LightningStormCard:
                    ExtraLightningBounces += 1;
                    break;
                case UpgradeCardId.BlastWaveCard:
                    ExplosionDamageMult += card.value;
                    break;
                case UpgradeCardId.FortressRepairCard:
                    WallHp = Mathf.Min(WallMaxHp, WallHp + 450f);
                    WallDamageTakenMult *= 0.85f;
                    Battlefield.SetWallVisual(WallHp / WallMaxHp);
                    break;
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
            WaveGoldSpent += Config.repairCost;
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
            WaveGoldSpent += cost;
            Battlefield.SetTower(slotIndex, kind, slot.Level + 1);
            Audio.Play(SfxKind.Upgrade);
            OnHudUpdated?.Invoke();
            return true;
        }

        // ===== Meta Upgrades (Lobby Screens) =====
        public int GetMetaGunUpgradeCost() => 120 + (Save.gunLevel - 1) * 80;
        public int GetMetaTowerMachineCost() => 150 + (Save.towerMachineLevel - 1) * 90;
        public int GetMetaTowerCannonCost() => 180 + (Save.towerCannonLevel - 1) * 100;
        public int GetMetaTowerIceCost() => 170 + (Save.towerIceLevel - 1) * 95;
        public int GetMetaTowerLightningCost() => 190 + (Save.towerLightningLevel - 1) * 105;
        public int GetMetaWallCost() => 160 + (Save.wallLevel - 1) * 100;

        public bool TryMetaUpgradeGun()
        {
            int cost = GetMetaGunUpgradeCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost; Save.gunLevel++; Save.heroLevel++;
            SaveService.Save(Save); Audio.Play(SfxKind.Upgrade); OnHudUpdated?.Invoke();
            return true;
        }
        public bool TryMetaUpgradeTowerMachine()
        {
            int cost = GetMetaTowerMachineCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost; Save.towerMachineLevel++;
            SaveService.Save(Save); Audio.Play(SfxKind.Upgrade); OnHudUpdated?.Invoke();
            return true;
        }
        public bool TryMetaUpgradeTowerCannon()
        {
            int cost = GetMetaTowerCannonCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost; Save.towerCannonLevel++;
            SaveService.Save(Save); Audio.Play(SfxKind.Upgrade); OnHudUpdated?.Invoke();
            return true;
        }
        public bool TryMetaUpgradeTowerIce()
        {
            int cost = GetMetaTowerIceCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost; Save.towerIceLevel++;
            SaveService.Save(Save); Audio.Play(SfxKind.Upgrade); OnHudUpdated?.Invoke();
            return true;
        }
        public bool TryMetaUpgradeTowerLightning()
        {
            int cost = GetMetaTowerLightningCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost; Save.towerLightningLevel++;
            SaveService.Save(Save); Audio.Play(SfxKind.Upgrade); OnHudUpdated?.Invoke();
            return true;
        }
        public bool TryMetaUpgradeWall()
        {
            int cost = GetMetaWallCost();
            if (Save.goldBlue < cost) return false;
            Save.goldBlue -= cost; Save.wallLevel++;
            SaveService.Save(Save); Audio.Play(SfxKind.Upgrade); OnHudUpdated?.Invoke();
            return true;
        }

        // ===== Export 9:16 Shareable Record Card (captures real Victory/Result screen + gold frame!) =====
        public string ExportRecordCardPng(string outPath)
        {
            try
            {
                const int w = 720, h = 1280;
                var cam = MainCamera != null ? MainCamera : Camera.main;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                var prevT = cam.targetTexture;
                var prevA = RenderTexture.active;
                float prevOrtho = cam.orthographicSize;

                cam.targetTexture = rt;
                Game2Battlefield.FitCameraToAspect(cam, (float)w / h);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();

                cam.targetTexture = prevT;
                cam.orthographicSize = prevOrtho;
                RenderTexture.active = prevA;
                rt.Release();
                Destroy(rt);

                // Stamp crisp gold outer border marking shareable 9:16 Record Card
                var gold = new Color32(255, 214, 62, 255);
                var px = tex.GetPixels32();
                const int b = 14;
                for (int y = 0; y < h; y++)
                {
                    bool yEdge = y < b || y >= h - b;
                    for (int x = 0; x < w; x++)
                        if (yEdge || x < b || x >= w - b)
                            px[y * w + x] = gold;
                }
                tex.SetPixels32(px);
                tex.Apply();

                string dir = System.IO.Path.GetDirectoryName(outPath);
                if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
                    System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
                Destroy(tex);
                OfflineAnalyticsService.LogShareCardExport("ch01_s01", MatchScore, Chain.BestChain);
                return outPath;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RecordCard] Export failed: {e.Message}");
                return null;
            }
        }
    }
}
