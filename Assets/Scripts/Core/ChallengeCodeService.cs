using System;

namespace Game2.Core
{
    public readonly struct ChallengeCodeData
    {
        public readonly int Chapter;
        public readonly int Stage;
        public readonly int Seed;
        public readonly int Score;
        public readonly int GreatPct;
        public readonly string RawCode;

        public ChallengeCodeData(int chapter, int stage, int seed, int score, int greatPct, string rawCode)
        {
            Chapter = chapter;
            Stage = stage;
            Seed = seed;
            Score = score;
            GreatPct = greatPct;
            RawCode = rawCode;
        }
    }

    /// <summary>
    /// Offline shareable challenge code with FNV-16 checksum verification.
    /// Format: G2-C01S01-20260417-018450-86-XXXX
    /// </summary>
    public static class ChallengeCodeService
    {
        public static string Encode(int chapter, int stage, int seed, int score, int greatPct)
        {
            chapter = Math.Max(1, Math.Min(10, chapter));
            stage = Math.Max(1, Math.Min(12, stage));
            seed = Math.Abs(seed) % 100000000;
            score = Math.Max(0, Math.Min(999999, score));
            greatPct = Math.Max(0, Math.Min(100, greatPct));

            string body = $"G2-C{chapter:00}S{stage:00}-{seed:00000000}-{score:000000}-{greatPct:00}";
            string chk = ComputeChecksumHex(body);
            return $"{body}-{chk}";
        }

        public static bool TryDecode(string code, out ChallengeCodeData data)
        {
            data = default;
            if (string.IsNullOrWhiteSpace(code)) return false;

            string trimmed = code.Trim().ToUpperInvariant();
            string[] parts = trimmed.Split('-');
            if (parts.Length != 6 || parts[0] != "G2") return false;
            if (parts[1].Length != 6 || parts[1][0] != 'C' || parts[1][3] != 'S') return false;

            string body = $"{parts[0]}-{parts[1]}-{parts[2]}-{parts[3]}-{parts[4]}";
            if (!string.Equals(parts[5], ComputeChecksumHex(body), StringComparison.Ordinal))
                return false;

            if (!int.TryParse(parts[1].Substring(1, 2), out int ch) || ch < 1 || ch > 10) return false;
            if (!int.TryParse(parts[1].Substring(4, 2), out int st) || st < 1 || st > 12) return false;
            if (!int.TryParse(parts[2], out int seed) || seed < 0) return false;
            if (!int.TryParse(parts[3], out int score) || score < 0) return false;
            if (!int.TryParse(parts[4], out int greatPct) || greatPct < 0 || greatPct > 100) return false;

            data = new ChallengeCodeData(ch, st, seed, score, greatPct, trimmed);
            return true;
        }

        private static string ComputeChecksumHex(string text)
        {
            uint h = 2166136261U;
            for (int i = 0; i < text.Length; i++)
            {
                h ^= text[i];
                h *= 16777619U;
            }
            ushort crc16 = (ushort)((h ^ (h >> 16)) & 0xFFFF);
            return crc16.ToString("X4");
        }
    }
}
