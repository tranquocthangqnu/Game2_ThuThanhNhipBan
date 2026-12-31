namespace Game2.Core
{
    public enum TowerSynergyKind
    {
        None = 0,
        Superconduct = 1,      // Băng + Sét
        ShatterShrapnel = 2,   // Băng + Pháo/Máy
        OverchargedRounds = 3  // Sét + Pháo/Máy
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
                return new TowerSynergyInfo(TowerSynergyKind.Superconduct, "SIÊU DẪN", "Giảm 30% giáp + Nổ điện lan");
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
    }
}
