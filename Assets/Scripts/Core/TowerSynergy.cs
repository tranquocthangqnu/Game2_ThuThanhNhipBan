namespace Game2.Core
{
    public enum TowerSynergyKind
    {
        None = 0,
        Superconduct = 1,      // Băng + Sét
        ShatterShrapnel = 2,   // Băng + Pháo/Máy
        OverchargedRounds = 3  // Sét + Pháo/Máy
    }

    public readonly struct TowerVisualTheme
    {
        public readonly float PrimaryR, PrimaryG, PrimaryB;
        public readonly float RimR, RimG, RimB;
        public readonly string Symbol;
        public readonly string BadgeLabel;

        public TowerVisualTheme(
            float primaryR, float primaryG, float primaryB,
            float rimR, float rimG, float rimB,
            string symbol, string badgeLabel)
        {
            PrimaryR = primaryR;
            PrimaryG = primaryG;
            PrimaryB = primaryB;
            RimR = rimR;
            RimG = rimG;
            RimB = rimB;
            Symbol = symbol;
            BadgeLabel = badgeLabel;
        }
    }

    public readonly struct TowerSynergyInfo
    {
        public readonly TowerSynergyKind Kind;
        public readonly string Title;
        public readonly string ShortDesc;

        public TowerSynergyInfo(TowerSynergyKind kind, string title, string shortDesc)
        {
            Kind = kind;
            Title = title;
            ShortDesc = shortDesc;
        }
    }

    public static class TowerSynergyRules
    {
        public static bool IsSelectableTower(TowerKind kind)
        {
            return kind == TowerKind.Cannon || kind == TowerKind.Ice || kind == TowerKind.Lightning;
        }

        public static void ValidateLoadout(ref TowerKind left, ref TowerKind right)
        {
            if (!IsSelectableTower(left)) left = TowerKind.Cannon;
            if (!IsSelectableTower(right)) right = TowerKind.Ice;
            if (left == right)
            {
                right = left == TowerKind.Cannon ? TowerKind.Ice : (left == TowerKind.Ice ? TowerKind.Lightning : TowerKind.Cannon);
            }
        }

        public static TowerSynergyInfo Resolve(TowerKind left, TowerKind right)
        {
            bool hasIce = left == TowerKind.Ice || right == TowerKind.Ice;
            bool hasLight = left == TowerKind.Lightning || right == TowerKind.Lightning;
            bool hasCannon = left == TowerKind.Cannon || right == TowerKind.Cannon || left == TowerKind.MachineGun || right == TowerKind.MachineGun;

            if (hasIce && hasLight)
                return new TowerSynergyInfo(TowerSynergyKind.Superconduct, "SIÊU DẪN", "Giảm 25% giáp + Nổ điện lan");
            if (hasIce && hasCannon)
                return new TowerSynergyInfo(TowerSynergyKind.ShatterShrapnel, "MẢNH VỠ", "Pháo tách 3 mảnh băng");
            if (hasLight && hasCannon)
                return new TowerSynergyInfo(TowerSynergyKind.OverchargedRounds, "ĐẠN QUÁ TẢI", "+25% tốc bắn + Tê liệt ngắt cắn");

            return new TowerSynergyInfo(TowerSynergyKind.None, "CHƯA CÓ", "Chọn 2 tháp khác loại");
        }

        /// <summary>
        /// Beat-synced tower empowerment: Left slot empowered on odd cycles, Right slot on even cycles when player lands Great.
        /// </summary>
        public static bool IsBeatEmpowered(int slotIndex, int cycleIndex, RhythmGrade grade)
        {
            if (grade != RhythmGrade.Great) return false;
            int parity = cycleIndex & 1;
            return (slotIndex == 0 && parity == 1) || (slotIndex == 1 && parity == 0);
        }

        public static TowerVisualTheme GetVisualTheme(TowerKind kind)
        {
            return kind switch
            {
                TowerKind.Ice => new TowerVisualTheme(0.25f, 0.92f, 1.00f, 0.78f, 0.98f, 1.00f, "❄", "BĂNG"),
                TowerKind.Lightning => new TowerVisualTheme(0.74f, 0.36f, 1.00f, 1.00f, 0.86f, 0.24f, "⚡", "SÉT"),
                TowerKind.Cannon => new TowerVisualTheme(1.00f, 0.58f, 0.16f, 1.00f, 0.84f, 0.26f, "●", "PHÁO"),
                _ => new TowerVisualTheme(0.70f, 0.78f, 0.90f, 0.85f, 0.90f, 0.95f, "•", "THÁP")
            };
        }
    }
}
