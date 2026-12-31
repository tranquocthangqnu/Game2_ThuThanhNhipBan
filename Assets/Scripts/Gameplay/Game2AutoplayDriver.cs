using System;
using System.IO;
using UnityEngine;
using Game2.Core;

namespace Game2.Gameplay
{
    /// <summary>
    /// Internal test-only autoplay driver that plays directly through Game2GameManager's
    /// real input/rhythm/upgrade APIs using the game's beat clock (no ADB taps, no cheats).
    /// Activated ONLY by explicit Android intent extras or Editor CLI flag.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class Game2AutoplayDriver : MonoBehaviour
    {
        public const string LogFileName = "game2_autoplay_last.log";

        private Game2GameManager _gm;
        private AutoplayLaunchConfig _config;
        private AutoplayPolicy _policy;
        private string _logPath;

        private bool _initialized;
        private bool _matchStarted;
        private bool _matchEnded;
        private float _lobbyWaitTimer;

        private int _nextCycleIndex = 1;
        private bool _hasScheduledTap;
        private double _scheduledTapTime;

        private float _upgradeTimer;
        private int _upgradeBuysThisWave;
        private bool _upgradeDoneBuying;

        private int _activeWaveIndex = -1;
        private int _waveGoldStart;
        private float _waveMinWallHp;
        private float _matchMinWallHp;
        private bool _waveLoggedEnd = true;
        private float _lastHordeLogTime;
        private int _maxHordeWavePeak;

        private int _totalUpgradesBought;
        private int _totalUltCasts;
        private int _totalBossStuns;
        private int _totalExplosiveChains;
        private float _bossAppearTime = -1f;

        public static AutoplayLaunchConfig DetectLaunchConfig()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                    if (activity == null) return AutoplayLaunchConfig.Disabled;
                    var intent = activity.Call<AndroidJavaObject>("getIntent");
                    if (intent == null) return AutoplayLaunchConfig.Disabled;

                    bool enabled = intent.Call<bool>("getBooleanExtra", "game2_autoplay", false);
                    if (!enabled) return AutoplayLaunchConfig.Disabled;

                    string profile = intent.Call<string>("getStringExtra", "game2_autoplay_profile");
                    int seed = intent.Call<int>("getIntExtra", "game2_autoplay_seed", AutoplayPolicy.DefaultSeed);
                    return AutoplayLaunchConfig.ParseFromFlags(true, profile, seed);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AUTOPLAY] Intent read failed, staying disabled: {e.Message}");
                return AutoplayLaunchConfig.Disabled;
            }
#elif UNITY_EDITOR
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                bool enabled = false;
                string profile = "realistic";
                int seed = AutoplayPolicy.DefaultSeed;
                TimingPreset preset = TimingPreset.Default_90_210;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "-game2_autoplay") enabled = true;
                    else if (args[i] == "-game2_autoplay_profile" && i + 1 < args.Length) profile = args[i + 1];
                    else if (args[i] == "-game2_autoplay_seed" && i + 1 < args.Length && int.TryParse(args[i + 1], out int parsed)) seed = parsed;
                    else if (args[i] == "-game2_autoplay_timing" && i + 1 < args.Length && args[i + 1].ToLowerInvariant() == "tight") preset = TimingPreset.Tight_75_180;
                }
                return AutoplayLaunchConfig.ParseFromFlags(enabled, profile, seed, preset);
            }
            catch
            {
                return AutoplayLaunchConfig.Disabled;
            }
#else
            return AutoplayLaunchConfig.Disabled;
#endif
        }

        public void Initialize(Game2GameManager gm, AutoplayLaunchConfig config)
        {
            if (_initialized || gm == null || !config.Enabled) return;
            _initialized = true;
            _gm = gm;
            _config = config;
            _policy = new AutoplayPolicy(config.Seed, config.Profile);
            _logPath = Path.Combine(Application.persistentDataPath, LogFileName);
            _lobbyWaitTimer = 2.0f;

            try
            {
                string dir = Path.GetDirectoryName(_logPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(_logPath, string.Empty);
            }
            catch { /* keep logcat flowing even if file IO fails */ }

            Log($"INIT enabled=true profile={_config.Profile} seed={_config.Seed} saveIsolated={SaveService.IsMemoryOnlyTestProfile}");

            _gm.OnStateChanged += HandleStateChanged;
            _gm.OnWaveStarted += HandleWaveStarted;
            _gm.OnShieldBroken += HandleShieldBroken;
            _gm.OnExplosiveChain += HandleExplosiveChain;
            _gm.OnBossAppeared += HandleBossAppeared;
            _gm.OnBossStunned += HandleBossStunned;
            _gm.OnBossDied += HandleBossDied;

            if (_gm.CurrentState == GameScreenState.Lobby)
                Log("LOBBY_READY waiting=2.0s");
        }

        private void OnDestroy()
        {
            if (_gm == null) return;
            _gm.OnStateChanged -= HandleStateChanged;
            _gm.OnWaveStarted -= HandleWaveStarted;
            _gm.OnShieldBroken -= HandleShieldBroken;
            _gm.OnExplosiveChain -= HandleExplosiveChain;
            _gm.OnBossAppeared -= HandleBossAppeared;
            _gm.OnBossStunned -= HandleBossStunned;
            _gm.OnBossDied -= HandleBossDied;
        }

        private void Log(string message)
        {
            string line = $"[AUTOPLAY] t={Time.realtimeSinceStartup:0.00} {message}";
            Debug.Log(line);
            if (!string.IsNullOrEmpty(_logPath))
            {
                try { File.AppendAllText(_logPath, line + "\n"); }
                catch { /* ignore log file IO failure */ }
            }
        }

        private void HandleStateChanged(GameScreenState state)
        {
            if (!_initialized || _gm == null) return;

            if (state == GameScreenState.Upgrade)
            {
                LogWaveEndIfNeeded("cleared");
                LogUpgradeOffers();
                _upgradeTimer = 2.0f;
                _upgradeBuysThisWave = 0;
                _upgradeDoneBuying = false;
            }
            else if (state == GameScreenState.Victory || state == GameScreenState.Defeat)
            {
                if (_matchEnded) return;
                _matchEnded = true;
                LogWaveEndIfNeeded(state == GameScreenState.Victory ? "victory" : "defeat");
                LogMatchEnd(state);
            }
        }

        private void HandleWaveStarted(int waveIndex)
        {
            if (!_initialized || _gm == null) return;
            _activeWaveIndex = waveIndex;
            _waveGoldStart = _gm.BattleGold;
            _waveMinWallHp = _gm.WallHp;
            if (!_matchStarted)
            {
                _matchStarted = true;
                _matchMinWallHp = _gm.WallHp;
            }
            else
            {
                _matchMinWallHp = Mathf.Min(_matchMinWallHp, _gm.WallHp);
            }
            _waveLoggedEnd = false;
            _maxHordeWavePeak = 0;
            _lastHordeLogTime = -10f;

            _nextCycleIndex = Mathf.Max(1, _gm.Rhythm.GetCurrentCycleIndex(_gm.BattleRealtime) + 1);
            _hasScheduledTap = false;

            Log($"WAVE_START wave={waveIndex + 1}/{_gm.TotalWaves} goldStart={_waveGoldStart} wallHp={Mathf.CeilToInt(_gm.WallHp)}/{Mathf.CeilToInt(_gm.WallMaxHp)} totalEnemies={_gm.WaveTotalCount}");
        }

        private void HandleShieldBroken()
        {
            if (!_initialized || _gm == null) return;
            Log($"SHIELD_BREAK wave={_gm.CurrentWaveIndex + 1} count={_gm.RealShieldBreaks} chain={_gm.Chain.CurrentChain}");
        }

        private void HandleExplosiveChain()
        {
            if (!_initialized || _gm == null) return;
            _totalExplosiveChains++;
            Log($"EXPLOSIVE_CHAIN wave={_gm.CurrentWaveIndex + 1} total={_totalExplosiveChains} waveChains={_gm.WaveExplosiveChains}");
        }

        private void HandleBossAppeared(float bossMaxHp)
        {
            if (!_initialized || _gm == null) return;
            _bossAppearTime = (float)_gm.BattleRealtime;
            Log($"BOSS_APPEAR wave={_gm.CurrentWaveIndex + 1} hp={Mathf.CeilToInt(bossMaxHp)} time={_bossAppearTime:0.00}");
        }

        private void HandleBossStunned(float bossHp, float bossMaxHp, float stunDuration)
        {
            if (!_initialized || _gm == null) return;
            _totalBossStuns++;
            Log($"BOSS_STUN wave={_gm.CurrentWaveIndex + 1} count={_totalBossStuns} hp={Mathf.CeilToInt(bossHp)}/{Mathf.CeilToInt(bossMaxHp)} dur={stunDuration:0.0}s");
        }

        private void HandleBossDied()
        {
            if (!_initialized || _gm == null) return;
            Log($"BOSS_DEAD wave={_gm.CurrentWaveIndex + 1} time={_gm.BattleRealtime:0.00} stuns={_totalBossStuns}");
        }

        private void LogWaveEndIfNeeded(string reason)
        {
            if (_waveLoggedEnd || _activeWaveIndex < 0 || _gm == null) return;
            _waveLoggedEnd = true;
            float dur = Mathf.Max(0f, (float)_gm.BattleRealtime - _gm.WaveStartBattleTime);
            Log($"WAVE_END wave={_activeWaveIndex + 1}/{_gm.TotalWaves} reason={reason} dur={dur:0.0}s peakAlive={_gm.WavePeakConcurrent} goldStart={_waveGoldStart} goldEnd={_gm.BattleGold} wallHp={Mathf.CeilToInt(_gm.WallHp)}/{Mathf.CeilToInt(_gm.WallMaxHp)} wallHpMin={Mathf.CeilToInt(_waveMinWallHp)} wallHits={_gm.WaveWallHits} chain={_gm.Chain.CurrentChain} bestChain={_gm.Chain.BestChain} great={_gm.Chain.GreatCount} good={_gm.Chain.GoodCount} miss={_gm.Chain.MissCount}");
        }

        private void LogUpgradeOffers()
        {
            var offers = _gm.GetBetweenWaveOffers();
            string summary = "";
            for (int i = 0; i < offers.Count; i++)
            {
                if (i > 0) summary += " | ";
                summary += $"[{i}]{offers[i].Title}:{offers[i].Cost}g(rem={offers[i].RemainingPurchases})";
            }
            Log($"UPGRADE_OFFERS wave={_gm.CurrentWaveIndex + 1} gold={_gm.BattleGold} offers=\"{summary}\"");
        }

        private void LogMatchEnd(GameScreenState result)
        {
            int g = _gm.Chain.GreatCount;
            int gd = _gm.Chain.GoodCount;
            int m = _gm.Chain.MissCount;
            int total = Mathf.Max(1, g + gd + m);
            float gPct = 100f * g / total;
            float gdPct = 100f * gd / total;
            float mPct = 100f * m / total;

            Log($"MATCH_END result={result} duration={_gm.BattleRealtime:0.00}s waveReached={_gm.CurrentWaveIndex + 1}/{_gm.TotalWaves} wallHpFinal={Mathf.CeilToInt(_gm.WallHp)}/{Mathf.CeilToInt(_gm.WallMaxHp)} wallHpMin={Mathf.CeilToInt(_matchMinWallHp)} battleGoldFinal={_gm.BattleGold} bestChain={_gm.Chain.BestChain} great={g} good={gd} miss={m} greatPct={gPct:0.0}% goodPct={gdPct:0.0}% missPct={mPct:0.0}% upgradesBought={_totalUpgradesBought} ultCasts={_totalUltCasts} shieldBreaks={_gm.RealShieldBreaks} explosiveChains={_totalExplosiveChains} bossStuns={_totalBossStuns} bossDead={_gm.BossDead}");
        }

        private void Update()
        {
            if (!_initialized || _gm == null || _matchEnded) return;

            var state = _gm.CurrentState;
            if (state == GameScreenState.Lobby)
            {
                if (_matchStarted) return;
                _lobbyWaitTimer -= Time.unscaledDeltaTime;
                if (_lobbyWaitTimer <= 0f)
                {
                    Log("START_BATTLE from=Lobby");
                    _gm.StartNewBattle();
                }
                return;
            }

            if (state == GameScreenState.Upgrade)
            {
                TickUpgradeModal();
                return;
            }

            if (state != GameScreenState.Battle) return;

            // Track live min wall HP
            if (_gm.WallHp < _waveMinWallHp) _waveMinWallHp = _gm.WallHp;
            if (_gm.WallHp < _matchMinWallHp) _matchMinWallHp = _gm.WallHp;

            int alive = _gm.Battlefield != null ? _gm.Battlefield.ActiveEnemyCount : 0;
            int engageAlive = _gm.CountEnemiesInEngageZone();
            float wallRatio = _gm.WallHp / Mathf.Max(1f, _gm.WallMaxHp);

            // Report dense horde moments (waves 2-5) for evidence capture
            if (_gm.CurrentWaveIndex >= 1 && _gm.CurrentWaveIndex <= 4 && alive >= 8)
            {
                float now = (float)_gm.BattleRealtime;
                if (alive > _maxHordeWavePeak || now - _lastHordeLogTime >= 2.5f)
                {
                    _maxHordeWavePeak = Mathf.Max(_maxHordeWavePeak, alive);
                    _lastHordeLogTime = now;
                    Log($"HORDE_PEAK wave={_gm.CurrentWaveIndex + 1} alive={alive} engageAlive={engageAlive} wallHp={Mathf.CeilToInt(_gm.WallHp)}/{Mathf.CeilToInt(_gm.WallMaxHp)}");
                }
            }

            // Ultimate check: Normal Ult (doesn't break chain) or True Ult (when holding >=0.4s & chain ready)
            bool energyReady = _gm.UltEnergy != null && _gm.UltEnergy.IsReady;
            if (energyReady && engageAlive >= 4 || (energyReady && _gm.BossActive))
            {
                if (_policy.ShouldUseTrueUltimate(true, _gm.Chain.CanUseUltimate, _gm.BossActive, engageAlive, _gm.Chain.CurrentChain))
                {
                    if (_gm.TryCastTrueUltimate(0.45f))
                    {
                        _totalUltCasts++;
                        Log($"TRUE_ULTIMATE time={_gm.BattleRealtime:0.00} wave={_gm.CurrentWaveIndex + 1} chainAfter={_gm.Chain.CurrentChain}");
                    }
                }
                else if (_gm.TryCastUltimate())
                {
                    _totalUltCasts++;
                    Log($"ULTIMATE time={_gm.BattleRealtime:0.00} wave={_gm.CurrentWaveIndex + 1} chainAfter={_gm.Chain.CurrentChain}");
                }
            }

            TickRhythmScheduler();
        }

        private void TickRhythmScheduler()
        {
            double now = _gm.BattleRealtime;
            double cycle = _gm.Rhythm.CycleSeconds;
            double offsetShift = _gm.Rhythm.OffsetMs * 0.001;

            if (!_hasScheduledTap)
            {
                // Advance past cycles whose beat window already elapsed or are still inside overheat.
                int safety = 0;
                while (safety++ < 8)
                {
                    double beatTime = _nextCycleIndex * cycle + offsetShift;
                    if (beatTime + 0.28 < now || _gm.Rhythm.IsOverheated(beatTime))
                    {
                        _nextCycleIndex++;
                        continue;
                    }
                    break;
                }

                var noteKind = _gm.BeatScheduler != null ? _gm.BeatScheduler.GetNoteKind(_nextCycleIndex) : BeatNoteKind.Normal;
                if (noteKind == BeatNoteKind.Forbidden && _policy.ShouldResistForbidden())
                {
                    _nextCycleIndex++;
                    return;
                }

                var target = _gm.CurrentTarget;
                bool highPriority = target != null && target.Active &&
                    (target.HasShield || noteKind == BeatNoteKind.Parry || noteKind == BeatNoteKind.LastStandGold ||
                     (target.Def.kind == EnemyKind.Boss && _gm.BossWeakpointActive));

                RhythmGrade grade = (noteKind == BeatNoteKind.Parry && _policy.Profile != "casual") ? RhythmGrade.Great : _policy.SampleNextGrade(highPriority);
                double tapOffset = _policy.GetTapOffsetSeconds(grade, _config.TimingPreset);
                _scheduledTapTime = _nextCycleIndex * cycle + offsetShift + tapOffset;
                _hasScheduledTap = true;
            }

            if (_hasScheduledTap && now >= _scheduledTapTime)
            {
                if (_gm.CurrentTarget != null && _gm.CurrentTarget.Active && !_gm.Rhythm.IsOverheated(now))
                {
                    var nk = _gm.BeatScheduler != null ? _gm.BeatScheduler.GetNoteKind(_nextCycleIndex) : BeatNoteKind.Normal;
                    if (nk == BeatNoteKind.HoldStart && _policy.ShouldSucceedHoldRelease())
                        _gm.FireHoldReleasePiercingShot();
                    else
                        _gm.OnRhythmTap();
                }
                _nextCycleIndex = Mathf.Max(_nextCycleIndex + 1, _gm.Rhythm.GetCurrentCycleIndex(now) + 1);
                _hasScheduledTap = false;
            }
        }

        private void TickUpgradeModal()
        {
            _upgradeTimer -= Time.unscaledDeltaTime;
            if (_upgradeTimer > 0f) return;

            if (!_upgradeDoneBuying && _upgradeBuysThisWave < 3)
            {
                var offers = _gm.GetBetweenWaveOffers();
                float wallRatio = _gm.WallHp / Mathf.Max(1f, _gm.WallMaxHp);
                int idx = AutoplayPolicy.SelectBestUpgradeIndex(offers, _gm.BattleGold, wallRatio);
                if (idx >= 0)
                {
                    var chosen = offers[idx];
                    int goldBefore = _gm.BattleGold;
                    if (_gm.TryBuyBetweenWaveOffer(chosen))
                    {
                        _upgradeBuysThisWave++;
                        _totalUpgradesBought++;
                        Log($"UPGRADE_BUY wave={_gm.CurrentWaveIndex + 1} card=\"{chosen.Title}\" cost={chosen.Cost} goldBefore={goldBefore} goldAfter={_gm.BattleGold}");
                        _upgradeTimer = 1.1f;
                        return;
                    }
                }
                _upgradeDoneBuying = true;
                _upgradeTimer = 1.2f;
                return;
            }

            Log($"NEXT_WAVE_EARLY fromWave={_gm.CurrentWaveIndex + 1} gold={_gm.BattleGold}");
            _gm.StartNextWaveEarly();
        }
    }
}
