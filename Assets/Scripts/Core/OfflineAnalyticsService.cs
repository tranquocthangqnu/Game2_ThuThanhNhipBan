using System;
using System.IO;
using UnityEngine;

namespace Game2.Core
{
    /// <summary>
    /// Strictly offline JSONL analytics writer. Zero network requests.
    /// Redirects to memory or caller-supplied path during autoplay/tests so real saves stay untouched.
    /// </summary>
    public static class OfflineAnalyticsService
    {
        public static string CustomOutputPath { get; set; }
        public static bool SuppressDiskWrite { get; set; }
        private static int _writtenCount;

        public static int WrittenCount => _writtenCount;

        public static string GetTargetPath()
        {
            if (!string.IsNullOrEmpty(CustomOutputPath)) return CustomOutputPath;
            return Path.Combine(Application.persistentDataPath, "game2_analytics_offline.jsonl");
        }

        public static void ResetCounter() => _writtenCount = 0;

        public static void LogEvent(string eventName, string jsonFieldsBody)
        {
            string ts = DateTime.UtcNow.ToString("o");
            string line = $"{{\"event\":\"{eventName}\",\"ts\":\"{ts}\"{(string.IsNullOrEmpty(jsonFieldsBody) ? "" : "," + jsonFieldsBody)}}}";
            _writtenCount++;

            if (SuppressDiskWrite) return;
            try
            {
                string path = GetTargetPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.AppendAllText(path, line + "\n");
            }
            catch { /* analytics must never crash gameplay */ }
        }

        public static void LogMatchEnd(
            bool isBot, string profile, int seed, string result,
            float durationSec, int waveReached, int hpFinal, int hpMax, int hpMin,
            int goldFinal, int great, int good, int miss, int bestChain,
            int feverCount, int normalUlts, int trueUlts, int bossStuns, int bossParries,
            float p95Ms, string timingPreset)
        {
            string body =
                $"\"bot\":{(isBot ? "true" : "false")}," +
                $"\"profile\":\"{profile}\"," +
                $"\"seed\":{seed}," +
                $"\"timingPreset\":\"{timingPreset}\"," +
                $"\"result\":\"{result}\"," +
                $"\"durationSec\":{durationSec.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"waveReached\":{waveReached}," +
                $"\"hpFinal\":{hpFinal},\"hpMax\":{hpMax},\"hpMin\":{hpMin}," +
                $"\"goldFinal\":{goldFinal}," +
                $"\"great\":{great},\"good\":{good},\"miss\":{miss}," +
                $"\"bestChain\":{bestChain}," +
                $"\"feverCount\":{feverCount}," +
                $"\"normalUlts\":{normalUlts},\"trueUlts\":{trueUlts}," +
                $"\"bossStuns\":{bossStuns},\"bossParries\":{bossParries}," +
                $"\"p95Ms\":{p95Ms.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}";
            LogEvent("match_end", body);
        }

        public static void LogOnboardingStep(string stepId, bool completed)
        {
            LogEvent("onboarding_step", $"\"step\":\"{stepId}\",\"completed\":{(completed ? "true" : "false")}");
        }

        public static void LogShareCardExport(string stageId, int score, int bestChain)
        {
            LogEvent("share_card_export", $"\"stageId\":\"{stageId}\",\"score\":{score},\"bestChain\":{bestChain}");
        }

        public static void LogChallengeCode(string action, string code)
        {
            LogEvent($"challenge_{action}", $"\"code\":\"{code}\"");
        }
    }
}
