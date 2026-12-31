using System;
using System.IO;
using UnityEngine;

namespace Game2.Core
{
    [Serializable]
    public class GameSaveData
    {
        public int version = 1;
        public int goldBlue = 1200;
        public int diamond = 120;
        public int heroLevel = 1;
        public int gunLevel = 1;
        public int towerMachineLevel = 1;
        public int towerCannonLevel = 1;
        public int wallLevel = 1;
        public int stage1Stars = 0;
        public int bestChain = 0;
        public bool music = true;
        public bool sfx = true;
        public bool vibration = true;
        public int quality = 1; // 0 = Low, 1 = High
        public int rhythmOffsetMs = 0; // -100 to +100
    }

    public static class SaveService
    {
        public const string DefaultFileName = "game2_save.json";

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

        public static GameSaveData Load(string path = null)
        {
            if (IsMemoryOnlyTestProfile && path == null)
                return Clone(_memoryTestData ?? new GameSaveData());

            path = path ?? GetDefaultPath();
            if (!File.Exists(path))
                return new GameSaveData();

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                    throw new FormatException("Empty save file");

                var data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null || data.version <= 0)
                    throw new FormatException("Invalid save structure");

                data.rhythmOffsetMs = Mathf.Clamp(data.rhythmOffsetMs, -100, 100);
                data.heroLevel = Mathf.Max(1, data.heroLevel);
                data.gunLevel = Mathf.Max(1, data.gunLevel);
                data.towerMachineLevel = Mathf.Max(1, data.towerMachineLevel);
                data.towerCannonLevel = Mathf.Max(1, data.towerCannonLevel);
                data.wallLevel = Mathf.Max(1, data.wallLevel);
                return data;
            }
            catch
            {
                try
                {
                    string bakPath = path + ".bak";
                    if (File.Exists(bakPath)) File.Delete(bakPath);
                    File.Move(path, bakPath);
                }
                catch { /* ignore backup IO error */ }

                var fresh = new GameSaveData();
                Save(fresh, path);
                return fresh;
            }
        }

        public static void Save(GameSaveData data, string path = null)
        {
            if (IsMemoryOnlyTestProfile && path == null)
            {
                _memoryTestData = Clone(data ?? new GameSaveData());
                return;
            }

            path = path ?? GetDefaultPath();
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(path, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveService] Save failed: {e.Message}");
            }
        }
    }
}
