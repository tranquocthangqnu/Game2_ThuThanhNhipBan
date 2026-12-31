using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game2.Core
{
    [Serializable]
    public class StageProgressRecord
    {
        public string stageId;
        public int stars;
        public int bestScore;
        public int bestChain;
    }

    [Serializable]
    public class GameSaveData
    {
        public int version = 1; // kept for v1 backward compatibility tests
        public int schemaVersion = 2;
        public int goldBlue = 1200;
        public int diamond = 120;
        public int heroLevel = 1;
        public int gunLevel = 1;
        public int towerMachineLevel = 1;
        public int towerCannonLevel = 1;
        public int towerIceLevel = 1;
        public int towerLightningLevel = 1;
        public int wallLevel = 1;
        public int stage1Stars = 0;
        public int bestChain = 0;
        public int bestScore = 0;
        public bool music = true;
        public bool sfx = true;
        public bool vibration = true;
        public bool reduceMotionParticles = false;
        public int quality = 1; // 0 = Low, 1 = High
        public int rhythmOffsetMs = 0; // legacy alias (-200..+200)
        public int audioOffsetMs = 0;  // -200..+200 step 5
        public int inputOffsetMs = 0;  // -200..+200 step 5
        public string languageCode = "vi";
        public TowerKind selectedTowerLeft = TowerKind.Cannon;
        public TowerKind selectedTowerRight = TowerKind.Ice;
        public bool onboardingCompleted = false;
        public List<StageProgressRecord> stageProgress = new List<StageProgressRecord>();
        public string checksum = "";
    }

    public static class SaveService
    {
        public const string DefaultFileName = "game2_save.json";
        public const int CurrentSchemaVersion = 2;

        public static bool IsMemoryOnlyTestProfile { get; private set; }
        private static GameSaveData _memoryTestData;

        public static void EnableMemoryOnlyTestProfile(GameSaveData initialData = null)
        {
            IsMemoryOnlyTestProfile = true;
            _memoryTestData = Clone(initialData ?? new GameSaveData());
        }

        public static void DisableMemoryOnlyTestProfile()
        {
            IsMemoryOnlyTestProfile = false;
            _memoryTestData = null;
        }

        private static GameSaveData Clone(GameSaveData src)
        {
            if (src == null) return new GameSaveData();
            return JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(src)) ?? new GameSaveData();
        }

        public static string GetDefaultPath()
        {
            return Path.Combine(Application.persistentDataPath, DefaultFileName);
        }

        public static string ComputeChecksum(GameSaveData d)
        {
            if (d == null) return "";
            string canonical = $"{d.version}|{d.schemaVersion}|{d.goldBlue}|{d.diamond}|{d.heroLevel}|{d.gunLevel}|" +
                               $"{d.towerMachineLevel}|{d.towerCannonLevel}|{d.towerIceLevel}|{d.towerLightningLevel}|" +
                               $"{d.wallLevel}|{d.stage1Stars}|{d.bestChain}|{d.bestScore}|" +
                               $"{d.audioOffsetMs}|{d.inputOffsetMs}|{d.rhythmOffsetMs}|{(int)d.selectedTowerLeft}|{(int)d.selectedTowerRight}|{d.languageCode}|" +
                               $"{(d.onboardingCompleted ? 1 : 0)}";
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < canonical.Length; i++)
            {
                hash ^= canonical[i];
                hash *= 1099511628211UL;
            }
            return hash.ToString("X16");
        }

        public static void MigrateIfNeeded(GameSaveData data)
        {
            if (data == null) return;
            if (data.inputOffsetMs == 0 && data.rhythmOffsetMs != 0)
                data.inputOffsetMs = RhythmCalibrationMath.ClampStep5(data.rhythmOffsetMs);

            if (data.stageProgress == null)
                data.stageProgress = new List<StageProgressRecord>();
            if (data.stage1Stars > 0 && !HasStageRecord(data, "ch01_s01"))
            {
                data.stageProgress.Add(new StageProgressRecord
                {
                    stageId = "ch01_s01",
                    stars = data.stage1Stars,
                    bestChain = data.bestChain,
                    bestScore = data.bestScore
                });
            }
            if (string.IsNullOrEmpty(data.languageCode)) data.languageCode = "vi";
            data.schemaVersion = CurrentSchemaVersion;

            data.audioOffsetMs = RhythmCalibrationMath.ClampStep5(data.audioOffsetMs);
            data.inputOffsetMs = RhythmCalibrationMath.ClampStep5(data.inputOffsetMs);
            data.rhythmOffsetMs = data.inputOffsetMs;
            data.heroLevel = Mathf.Max(1, data.heroLevel);
            data.gunLevel = Mathf.Max(1, data.gunLevel);
            data.towerMachineLevel = Mathf.Max(1, data.towerMachineLevel);
            data.towerCannonLevel = Mathf.Max(1, data.towerCannonLevel);
            data.towerIceLevel = Mathf.Max(1, data.towerIceLevel);
            data.towerLightningLevel = Mathf.Max(1, data.towerLightningLevel);
            data.wallLevel = Mathf.Max(1, data.wallLevel);
            if (data.stageProgress == null) data.stageProgress = new List<StageProgressRecord>();
            TowerSynergyRules.ValidateLoadout(ref data.selectedTowerLeft, ref data.selectedTowerRight);
        }

        private static bool HasStageRecord(GameSaveData data, string stageId)
        {
            if (data.stageProgress == null) return false;
            for (int i = 0; i < data.stageProgress.Count; i++)
                if (data.stageProgress[i].stageId == stageId) return true;
            return false;
        }

        private static bool TryParseAndValidate(string json, bool requireChecksum, out GameSaveData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                var parsed = JsonUtility.FromJson<GameSaveData>(json);
                if (parsed == null || parsed.version <= 0) return false;
                if (requireChecksum && !string.IsNullOrEmpty(parsed.checksum))
                {
                    string expected = ComputeChecksum(parsed);
                    if (!string.Equals(parsed.checksum, expected, StringComparison.Ordinal))
                        return false;
                }
                MigrateIfNeeded(parsed);
                data = parsed;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static GameSaveData Load(string path = null)
        {
            if (IsMemoryOnlyTestProfile && path == null)
            {
                var mem = Clone(_memoryTestData ?? new GameSaveData());
                MigrateIfNeeded(mem);
                return mem;
            }

            path = path ?? GetDefaultPath();
            if (!File.Exists(path))
                return new GameSaveData();

            string goodBakPath = path + ".good.bak";
            try
            {
                string json = File.ReadAllText(path);
                if (TryParseAndValidate(json, requireChecksum: true, out var data))
                    return data;
                throw new FormatException("Invalid save structure or checksum mismatch");
            }
            catch
            {
                // Preserve corrupt primary file at .bak for diagnostics / unit tests
                try
                {
                    string bakPath = path + ".bak";
                    if (File.Exists(bakPath)) File.Delete(bakPath);
                    File.Move(path, bakPath);
                }
                catch { /* ignore backup IO error */ }

                // Recover from last known-good backup if available and valid
                if (File.Exists(goodBakPath))
                {
                    try
                    {
                        string bakJson = File.ReadAllText(goodBakPath);
                        if (TryParseAndValidate(bakJson, requireChecksum: true, out var restored))
                        {
                            Save(restored, path);
                            return restored;
                        }
                    }
                    catch { /* fall through to fresh save */ }
                }

                var fresh = new GameSaveData();
                Save(fresh, path);
                return fresh;
            }
        }

        public static void Save(GameSaveData data, string path = null)
        {
            if (data == null) data = new GameSaveData();
            MigrateIfNeeded(data);
            data.checksum = ComputeChecksum(data);

            if (IsMemoryOnlyTestProfile && path == null)
            {
                _memoryTestData = Clone(data);
                return;
            }

            path = path ?? GetDefaultPath();
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                string tmpPath = path + ".tmp";
                string goodBakPath = path + ".good.bak";

                // Atomic write: write temp file with flush, snapshot valid old save, then replace
                using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var sw = new StreamWriter(fs))
                {
                    sw.Write(json);
                    sw.Flush();
                    fs.Flush(true);
                }

                if (File.Exists(path))
                {
                    try
                    {
                        string oldJson = File.ReadAllText(path);
                        if (TryParseAndValidate(oldJson, requireChecksum: false, out _))
                            File.Copy(path, goodBakPath, overwrite: true);
                    }
                    catch { /* ignore backup copy failure */ }
                    File.Delete(path);
                }
                File.Move(tmpPath, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveService] Atomic save failed: {e.Message}");
            }
        }
    }
}
