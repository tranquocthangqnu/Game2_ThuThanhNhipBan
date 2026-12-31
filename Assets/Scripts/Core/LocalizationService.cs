using System.Collections.Generic;

namespace Game2.Core
{
    /// <summary>
    /// Lightweight table-driven VI/EN localization service (no external packages needed).
    /// Falls back gracefully to Vietnamese then raw key.
    /// </summary>
    public static class LocalizationService
    {
        public static string CurrentLanguage { get; private set; } = "vi";

        private static readonly Dictionary<string, string> Vi = new Dictionary<string, string>
        {
            ["lobby.chapter_map"] = "CHƯƠNG MAP",
            ["lobby.daily_gift"] = "QUÀ NGÀY",
            ["lobby.event_locked"] = "SỰ KIỆN (Khóa)",
            ["lobby.rank_locked"] = "XẾP HẠNG (Khóa)",
            ["lobby.play_sub"] = "CHƯƠNG 1 • ĐỢT 1–6",
            ["nav.character"] = "Nhân vật",
            ["nav.gun"] = "Súng",
            ["nav.tower"] = "Tháp",
            ["nav.wall"] = "Thành",
            ["nav.quest"] = "Nhiệm vụ",
            ["nav.shop"] = "Cửa hàng",
            ["hud.wall"] = "THÀNH {0} / {1}",
            ["hud.wave"] = "ĐỢT {0}/{1}",
            ["hud.chain"] = "Chuỗi x{0}",
            ["hud.gold"] = "Vàng: {0}",
            ["hud.wall_danger"] = "⚠ THÀNH NGUY HIỂM!",
            ["hud.tap_rhythm"] = "NHỊP",
            ["hud.ult_ready"] = "SẴN SÀNG!",
            ["hud.ult_true_hint"] = "GIỮ 0.4s: TRUE",
            ["hud.fever"] = "FEVER! +{0}% VÀNG",
            ["hud.sweet_spot"] = "NHIỆT NGỌT +35%",
            ["hud.forbidden"] = "CẤM BẤM! (NHỊN)",
            ["hud.hold"] = "GIỮ → THẢ!",
            ["hud.parry"] = "PHẢN ĐÒN!",
            ["hud.last_stand"] = "PHÁCH VÀNG {0}/3!",
            ["cal.title"] = "HIỆU CHỈNH ĐỘ TRỄ",
            ["cal.auto_start"] = "Tự đo 8 phách",
            ["cal.auto_prog"] = "Gõ theo phách: {0}/8",
            ["cal.audio_off"] = "Độ trễ âm thanh: {0}ms",
            ["cal.input_off"] = "Độ trễ chạm: {0}ms",
            ["cal.save_close"] = "Lưu & Đóng",
            ["set.title"] = "CÀI ĐẶT",
            ["set.music"] = "Nhạc nền",
            ["set.sfx"] = "Hiệu ứng âm",
            ["set.vib"] = "Rung nhẹ",
            ["set.reduce_fx"] = "Giảm rung/hạt",
            ["set.lang"] = "Ngôn ngữ",
            ["set.calibrate"] = "Hiệu chỉnh nhịp",
            ["pause.title"] = "TẠM DỪNG",
            ["pause.resume"] = "▶  Tiếp tục",
            ["pause.restart"] = "Chơi lại",
            ["pause.calibrate"] = "Hiệu chỉnh nhịp",
            ["pause.settings"] = "Cài đặt",
            ["pause.exit"] = "Thoát về sảnh",
            ["upg.title"] = "NÂNG CẤP GIỮA ĐỢT",
            ["upg.reroll"] = "Đổi thẻ ({0} Vàng)",
            ["upg.start_next"] = "▶  Bắt đầu đợt tiếp (+{0} Vàng)",
            ["res.victory"] = "CHIẾN THẮNG!",
            ["res.defeat"] = "THẤT BẠI",
            ["res.export_card"] = "Xuất thẻ 9:16",
            ["res.challenge_code"] = "Mã thách đấu: {0}",
            ["onb.bubble1"] = "Lyra: Lũ Tĩnh Lặng đang leo thành! Chạm nửa dưới đúng vòng nhịp!",
            ["onb.bubble2"] = "Metra: Canh lúc vòng vàng khớp — Great đầu sẽ xuyên giáp & sạc Fever!"
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            ["lobby.chapter_map"] = "CHAPTER MAP",
            ["lobby.daily_gift"] = "DAILY GIFT",
            ["lobby.event_locked"] = "EVENTS (Locked)",
            ["lobby.rank_locked"] = "RANK (Locked)",
            ["lobby.play_sub"] = "CH 1 • WAVES 1–6",
            ["nav.character"] = "Hero",
            ["nav.gun"] = "Gun",
            ["nav.tower"] = "Tower",
            ["nav.wall"] = "Wall",
            ["nav.quest"] = "Quests",
            ["nav.shop"] = "Shop",
            ["hud.wall"] = "WALL {0} / {1}",
            ["hud.wave"] = "WAVE {0}/{1}",
            ["hud.chain"] = "Chain x{0}",
            ["hud.gold"] = "Gold: {0}",
            ["hud.wall_danger"] = "⚠ WALL CRITICAL!",
            ["hud.tap_rhythm"] = "BEAT",
            ["hud.ult_ready"] = "READY!",
            ["hud.ult_true_hint"] = "HOLD 0.4s: TRUE",
            ["hud.fever"] = "FEVER! +{0}% GOLD",
            ["hud.sweet_spot"] = "SWEET HEAT +35%",
            ["hud.forbidden"] = "FORBIDDEN! HOLD OFF",
            ["hud.hold"] = "HOLD → RELEASE!",
            ["hud.parry"] = "PARRY!",
            ["hud.last_stand"] = "GOLD BEAT {0}/3!",
            ["cal.title"] = "LATENCY CALIBRATION",
            ["cal.auto_start"] = "Auto 8-Beat Measure",
            ["cal.auto_prog"] = "Tap on beat: {0}/8",
            ["cal.audio_off"] = "Audio Offset: {0}ms",
            ["cal.input_off"] = "Input Offset: {0}ms",
            ["cal.save_close"] = "Save & Close",
            ["set.title"] = "SETTINGS",
            ["set.music"] = "Music",
            ["set.sfx"] = "SFX",
            ["set.vib"] = "Vibration",
            ["set.reduce_fx"] = "Reduce Motion/FX",
            ["set.lang"] = "Language",
            ["set.calibrate"] = "Calibrate Beat",
            ["pause.title"] = "PAUSED",
            ["pause.resume"] = "▶  Resume",
            ["pause.restart"] = "Restart",
            ["pause.calibrate"] = "Calibrate Beat",
            ["pause.settings"] = "Settings",
            ["pause.exit"] = "Exit to Lobby",
            ["upg.title"] = "BETWEEN-WAVE UPGRADE",
            ["upg.reroll"] = "Reroll ({0} Gold)",
            ["upg.start_next"] = "▶  Next Wave (+{0} Gold)",
            ["res.victory"] = "VICTORY!",
            ["res.defeat"] = "DEFEAT",
            ["res.export_card"] = "Export 9:16 Card",
            ["res.challenge_code"] = "Challenge Code: {0}",
            ["onb.bubble1"] = "Lyra: Silence foes are climbing! Tap lower screen on beat!",
            ["onb.bubble2"] = "Metra: Match the gold ring — Great pierces armor & charges Fever!"
        };

        public static void SetLanguage(string code)
        {
            CurrentLanguage = (code == "en") ? "en" : "vi";
        }

        public static string T(string key, params object[] args)
        {
            string raw;
            if (CurrentLanguage == "en" && En.TryGetValue(key, out var enVal)) raw = enVal;
            else if (Vi.TryGetValue(key, out var viVal)) raw = viVal;
            else raw = key;

            return (args != null && args.Length > 0) ? string.Format(raw, args) : raw;
        }
    }
}
