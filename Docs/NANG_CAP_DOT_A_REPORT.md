# BÁO CÁO NGHIỆM THU — GAME 2 NÂNG CẤP ĐỢT A (LÕI NHỊP + CẢM GIÁC + THÁP BĂNG/SÉT + P0)

> Lưu ý: Báo cáo này ghi nhận số liệu thực đo trong **Unity Editor / Game View**, **KHÔNG** phải số đo Android thật. Không build APK/AAB, không cài điện thoại, không dùng ADB, không merge `main`, không đụng `SquadZero`, và **không tự tuyên bố 9/10 hay đã duyệt**.

## 1. Bước 0 — Kiểm kê trước khi làm
- **Project duy nhất:** `D:\Projects\Game2_ThuThanhNhipBan`
- **Scene chính:** `Assets\Scenes\Main.unity` (scene duy nhất bật trong `EditorBuildSettings.asset`)
- **Repo / Branch:** `tranquocthangqnu/Game2_ThuThanhNhipBan` / `feat/game2-prototype-v1`
- **Commit gốc bắt đầu:** `f946a4bd62362f48cf3f38907bbc5f914408e211` (`f946a4b`)
- **Unity version:** `6000.7.0f1 (ea2b73bb28cf)`
- **EditMode ban đầu:** 27 test (`Game2CoreTests.cs`)
- **Autoplay ban đầu:** 1 hồ sơ (`realistic`)
- **Asset sẵn có:** Đầy đủ sprite giàu chi tiết (`tower_ice_locked`, `tower_lightning_locked`, `enemy_breaker`, `enemy_elite`, `enemy_flying`, `enemy_healer`, `fx_ice`, `fx_lightning`, 4-frame climb animations...) — không dùng box/capsule.
- **Trạng thái Git ban đầu:** 8 file Unity 6000.7 auto-serialized (`Assets/Scenes/Main.unity` asmdef identifiers, `Assets/Settings/*`, `ProjectSettings/*`, `Game2_ThuThanhNhipBan.slnx`) + `ProjectSettings/Packages/` (đã khôi phục các file settings không liên quan trước khi commit Đợt A).
- **Save Editor thật (`AppData\LocalLow\Game2Studio\Thủ Thành Nhịp Bắn\game2_save.json`):** tồn tại (không in nội dung riêng tư).
  - SHA-256 trước Đợt A: `60FF5883537D8A45D30D16E4B9EFCD03298AC565E5137969E857926DA31B2001`
  - **Sự cố phát hiện & đã sửa:** Trong lần chạy Round 1–3, `Game2GameManager.Awake()` gọi `SaveService.DisableMemoryOnlyTestProfile()` khi không có cờ CLI autoplay, làm vô hiệu hóa chế độ cách ly bộ nhớ mà `Game2DotACaptureBootstrap.CheckBeforeLoad()` bật trước đó — khiến file save Editor local bị ghi cập nhật lên `schemaVersion: 2` (`SHA-256: 8D913DD65A5D8BD3237AE2DFC54BDC2C28CCB3EEAF3C64B2D4B9D324B354E2AC`).
  - **Khắc phục:** Đã bỏ dòng `DisableMemoryOnlyTestProfile()` trong `Game2GameManager.Awake()`, bổ sung regression test `MemoryOnlyProfile_StaysEnabled_AcrossGameManagerAwake`, và xác minh lần quay video cách ly + chạy 39 EditMode test cuối cùng giữ nguyên hash `8D913DD65A5D8BD3237AE2DFC54BDC2C28CCB3EEAF3C64B2D4B9D324B354E2AC` (`Same=True`). Không tự ghi đè/bịa lại file save cũ.

## 2. Danh sách file tạo / sửa chính
### Core (`Assets/Scripts/Core/`)
- `RhythmJudge.cs` — `RhythmDspClock` (`AudioSettings.dspTime` chống trôi FPS), `TimingPreset` (`Default_90_210` mặc định, `Tight_75_180` debug/autoplay), tách `AudioOffsetMs`/`InputOffsetMs` (`-200..+200ms`, bước `5ms`), `RhythmCalibrationMath` (median 8 phách).
- `RhythmMechanics.cs` *(mới)* — `RhythmBeatScheduler` (Phách Cấm, Phách Giữ–Thả chừa ≥1 phách đệm, Parry Beat đơn, Last Stand vàng), `FeverTracker`, `WeaponHeatSystem` (vùng nhiệt ngọt `70–95%` `+35%` ST, xả nhiệt `100%` hồi chiêu `18s`), `UltimateEnergySystem` (tách năng lượng khỏi chuỗi; chạm = Ult thường, giữ `≥0.4s` + `≥50` chuỗi = True Ult), `LastStandController` (40%/15%, tối đa 2 lần).
- `TowerSynergy.cs` *(mới)* — Cộng hưởng Băng+Sét (`SIÊU DẪN`), Băng+Pháo (`MẢNH VỠ`), Sét+Pháo (`ĐẠN QUÁ TẢI`), validate không lắp trùng, cường hóa tháp đồng bộ phách lẻ/chẵn.
- `GameConfigData.cs` — Bổ sung 5 quái mới (`Webber`, `Jammer`, `RhythmArmor`, `Drummer`, `CountdownBomb`), `EnemyAffix`, `CardTag`, thẻ bẻ luật & giao kèo đỏ, cấu trúc ID ổn định **10 chương × 12 màn = 120 màn** (`ch01_s01`..`ch10_s12`).
- `CombatRules.cs` — `ScoreTargetForGrade` (tự ngắm thông minh theo Great/Good/Miss) và `ResolveHeroHitEx`.
- `UpgradeOfferRules.cs` — Giữ nguyên `BuildThreeOffers` cũ; thêm `BuildDotAOffers` (tag, trọng số cùng tag, tối đa 2 thẻ bẻ luật, thẻ giao kèo `0g`, reroll tăng dần `50/90/130/...`).
- `SaveService.cs` — `schemaVersion = 2`, migration từ v1, ghi nguyên tử (`.tmp` → `.good.bak` → replace), checksum FNV-1a 64-bit và khôi phục `.bak`/`.good.bak`.
- `ConfigValidator.cs` *(mới)* — Validator kiểm tra 10×12 màn, ID duy nhất, BPM, vàng, quái/tháp/thẻ.
- `ChallengeCodeService.cs` *(mới)* — Mã thách đấu offline kèm checksum FNV-16.
- `LocalizationService.cs` *(mới)* — Bảng chuỗi Việt–Anh (VI/EN).
- `OfflineAnalyticsService.cs` *(mới)* — Ghi JSONL offline (`match_end`, `onboarding_step`, `share_card_export`, `challenge_*`), định dạng `InvariantCulture`, không gửi mạng.
- `AutoplayPolicy.cs` — 3 hồ sơ `casual`/`realistic`/`perfect`, `TimingPreset`, helper Phách Cấm/Giữ–Thả/Parry/True Ult/Reroll.

### Gameplay, Audio & Editor
- `Game2WarmupService.cs` *(mới)* — Pre-warm sprite/shader/material/UI/audio trước khi mở sảnh.
- `ProceduralAudioService.cs` — Nhạc nền 3 lớp đồng bộ `AudioSettings.dspTime` `PlayScheduled` (lớp 2 từ chuỗi 10, lớp 3 khi Fever/Boss), SFX cắt lặng đầu, Miss xì hơi nhẹ không buzzer, âm Tạch–Bùm.
- `Game2Entities.cs` & `Game2Battlefield.cs` — Chớp trắng `0.06s`, knockback quái leo, rung thế giới không rung UI/vòng nhịp, nhún BPM, nứt thành 3 mốc HP + bụi đá, chữ GREAT/GOOD/MISS ghim 1 vị trí `≤0.25s` kèm hình ký hiệu trợ năng (`★/●/✕`), lọc số sát thương nhỏ, tâm ngắm vàng khóa mục tiêu, tối nền cục bộ + hit-stop Ultimate, tháp Băng/Sét mở khóa, badge Elite/Thủ lĩnh/Tơ/Bom.
- `Game2GameManager.cs` & `Game2UIController.cs` — Tích hợp toàn bộ cơ chế Đợt A, vùng chạm nửa dưới mở rộng (`LowerHalfRhythmZone`), màn Chọn 2/3 tháp & cộng hưởng, màn Hiệu chỉnh 8 phách + 2 thanh kéo, bản đồ `10×12` (chỉ mở Chương 1 Màn 1), onboarding 60s slow-mo + 2 bong bóng thoại ngắn, thẻ nâng cấp có nhãn/bất lợi đỏ/reroll, mã thách đấu + xuất thẻ kỷ lục 9:16.
- `Game2AutoplayDriver.cs`, `Game2ConfigValidator.cs`, `Game2DotARunner.cs`, `Game2DotACaptureBootstrap.cs`, `Game2AssetSetup.cs` (pivot `tower_ice`/`tower_lightning` + Android `ASTC_6x6`).
- Sprite mới: `Assets/Art/Sprites/Characters/tower_ice.png`, `tower_lightning.png` (gỡ khóa sạch sẽ, giữ nguyên art gốc).
- Tài liệu: `Docs/LICENSES.csv`.

## 3. Kết quả kiểm thử EditMode & Config Validator
- **`ConfigValidator` (10×12):** `PASSED` — 10 chương × 12 màn (120 màn), không trùng ID, BPM/vàng/quái/tháp/thẻ/sprite hợp lệ.
- **EditMode Test Suite (`Docs/test_results_dota_editmode.xml`):** **`39 / 39 PASSED` (`0 failed`, `0 skipped`, `ExitCode=0`)**
  - Giữ nguyên toàn bộ **27 test cũ** (`Game2CoreTests.cs`).
  - Bổ sung **12 test mới** (`Game2DotATests.cs`): calibration median/step5, DSP clock không trôi khi pause, preset `90/210` & `75/180`, phách cấm/giữ–thả/parry, Fever/nhiệt ngọt/Last Stand/Ultimate tách chuỗi & hiến tế, cộng hưởng tháp & đồng bộ phách, thẻ/reroll/giao kèo, save migration/atomic/checksum, validator 10×12, mã thách đấu/localization/analytics, bot 3 hồ sơ & tight window, và regression cách ly bộ nhớ `Game2GameManager.Awake`.

## 4. Số liệu Autoplay 3 hồ sơ + so sánh `75/180` (Round 3 — clock không nhảy, seed `20260417`)
Nguồn: `Docs/Evidence/NangCapDotA/autoplay_summary.json` (tập tháp `Băng + Sét`, cộng hưởng `SIÊU DẪN`).

| Hồ sơ | Cửa sổ | Kết quả | Thời lượng | Đợt | HP cuối/tối đa | Vàng dư | Mua/Reroll | Great / Good / Miss (%Great) | Chuỗi max | Fever | Ult thường / True | Peak Q | Áp lực | Boss Stun / Parry | Nhịn cấm / Giữ-Thả |
|---|---|---|---:|---:|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|
| `casual` | `90/210` | Victory | `187.6s` | 6 | `1808 / 5000` | `844` | `10 / 0` | `140 / 61 / 23` (`62.5%`) | `333` | `2` | `9 / 0` | `25` | `2` | `2 / 0` | `15 / 9` |
| `realistic` | `90/210` | Victory | `179.8s` | 6 | `2217 / 5000` | `987` | `9 / 1` | `167 / 28 / 6` (`83.1%`) | `325` | `3` | `7 / 3` | `23` | `1` | `1 / 0` | `16 / 10` |
| `perfect` | `90/210` | Victory | `177.8s` | 6 | `2786 / 4000` | `1036` | `11 / 2` | `180 / 8 / 0` (`95.7%`) | `391` | `6` | `8 / 1` | `17` | `1` | `1 / 0` | `18 / 11` |
| `realistic_tight` | `75/180` | Victory | `184.4s` | 6 | `2550 / 5600` | `993` | `9 / 1` | `173 / 29 / 7` (`82.8%`) | `375` | `3` | `8 / 2` | `22` | `1` | `2 / 0` | `18 / 11` |

**Thời lượng từng đợt (giây):**
- `casual`: `[21.8, 30.0, 31.6, 34.6, 37.4, 32.4]`
- `realistic`: `[20.0, 28.5, 30.5, 33.8, 35.6, 31.6]`
- `perfect`: `[20.3, 28.2, 29.9, 32.6, 34.9, 32.1]`
- `realistic_tight`: `[20.5, 27.4, 31.8, 34.4, 37.3, 33.2]`

**Ghi nhận cân bằng trung thực (chưa giấu số):**
- `perfect` đạt `95.7% Great`, thắng `177.8s` (`≥120s`), HP cuối `2786/4000` (không đầy tuyệt đối) — **đạt**.
- `casual` đạt `62.5% Great`, qua đợt 1–5 an toàn, thắng sát nút đợt 6 (`1808 HP`) — **đạt vùng chấp nhận**.
- `realistic` đạt `83.1% Great`, thắng `179.8s` (hơi dài hơn mục tiêu `140–170s` ~`9.8s`), HP cuối `2217/5000` (hơi thấp hơn `2500–4000`), vàng dư `987` (cao hơn `<400`, do tổng ~300 quái + Fever `+35%` vàng sau khi 2 tháp đã tối đa Lv3), `pressureWaves=1` (đợt 1–5 bị giữ sạch bởi Băng+Sét + Giữ–Thả), và `bossParries=0` (Boss chết sớm bởi stun 3 Great + True Ult trước khi khớp phách Parry tự nhiên; ảnh `11_Boss_ParryBeat_9x16.png` chứng minh luồng Parry đã hiển thị/nối dây đầy đủ). Cần 1 vòng tinh chỉnh kinh tế đợt 4–6 & HP/cản quái tiếp ở đợt sau nếu người dùng muốn siết chặt hơn.
- Lưu ý: Mặc định cửa sổ nhịp **vẫn giữ `90/210ms`**; `75/180ms` chỉ bật thử nghiệm ở debug/autoplay.

## 5. Hiệu năng & Warm-up (**Unity Editor / Game View — KHÔNG phải Android thật**)
Nguồn: `Docs/Evidence/NangCapDotA/editor_perf_summary.json` (Unity `6000.7.0f1`).
- **Warm-up shader/PSO/atlas/audio/UI:** `289.83 ms`
- **Play → Sảnh:** `626.30 ms`
- **CHƠI → Quái đầu:** `11.16 ms`
- **Đợt 1 (5s đầu):** `55.7 FPS`, `Avg = 17.94 ms`, `P95 = 16.76 ms`, `Max = 256.73 ms` (khung spike khởi tạo đầu tiên trong Editor)
- **Cảnh nặng (26 quái + Boss + Băng/Sét + True Ultimate):** `58.3 FPS`, `Avg = 17.15 ms`, `P95 = 16.73 ms`, `Max = 103.99 ms` (trong lúc hit-stop/chụp mẫu GC Editor), `gcDelta = 1584.0 KB` (cả chuỗi khởi tạo + Ultimate), `MaxEnemies = 28`, `MaxParticles = 110 (≤ 150)`.

## 6. Bằng chứng hình ảnh & video (`Docs/Evidence/NangCapDotA/`)
- Contact sheet: `ContactSheet_DotA_Boss_Victory.jpg` (`1460×2740`, 16 ô gồm Boss + True Ult + Thắng + Thẻ 9:16 + Calibration + Cộng hưởng + Phách Cấm/Giữ–Thả/Parry + Quái mới + Nứt thành + Thẻ/Reroll).
- 16 ảnh PNG độ phân giải `1080×1920` (riêng `14_RecordCard_9x16.png` `720×1280` viền vàng).
- Video liên tục không cắt: `Game2_DotA_RealMatch_30fps_9x16.mp4` (`720×1280`, **`30/1 FPS`**, **`5820 frame`**, **`194.000s`**, **`32.8 MB`**, `finalState=Victory`, `wave=6`).
- Analytics offline mẫu: `analytics_offline.jsonl`.

## 7. Xác nhận phạm vi & Danh sách kiểm tra Android để dành (khi người dùng yêu cầu build sau)
- **KHÔNG** build APK/AAB, **KHÔNG** cài lên điện thoại, **KHÔNG** chạy ADB.
- **KHÔNG** đụng `SquadZero`, **KHÔNG** merge `main`.
- **Save thật:** đã khắc phục lỗi rò cách ly ở `Game2GameManager.Awake()` và có regression test; giữ nguyên trạng thái bàn giao sạch ở sảnh (`Assets/Scenes/Main.unity`).
- **Danh sách kiểm tra Android để dành sau:**
  1. Đo FPS/P95/PSS/nhiệt thực tế trên POCO X7 (đợt 1, đông quái, Boss, True Ultimate).
  2. Kiểm tra độ trễ âm thanh/chạm thực tế với màn Calibration 8 phách (`AudioSettings.dspTime` trên loa ngoài & tai nghe Bluetooth).
  3. Kiểm tra ASTC_6x6 texture quality & kích thước AAB/APK thực tế.
  4. Kiểm tra rung (`Handheld`/haptics), gián đoạn cuộc gọi/chuyển app nền (pause DSP clock đúng), và save atomic khi kill tiến trình.
  5. Chơi tay trọn vẹn 1–2 trận nghiệm thu cảm giác tay, Phách Cấm/Giữ–Thả/Parry, và chốt tinh chỉnh vàng dư `<400` / thời lượng `140–170s` / `bossParries > 0`.
