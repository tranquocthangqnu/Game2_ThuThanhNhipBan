# BÁO CÁO GAME 2 — THỦ THÀNH NHỊP BẮN — VÒNG 7

## 1. Project, branch, commit và link GitHub
- **Project:** `D:\Projects\Game2_ThuThanhNhipBan` (game thứ hai độc lập, không đụng SquadZero)
- **Repo:** `https://github.com/tranquocthangqnu/Game2_ThuThanhNhipBan`
- **Branch:** `feat/game2-prototype-v1` (chưa merge `main`)
- **Commit bắt đầu vòng 7:** `7749c50` (`fix(game2): round 6 rhythm scale ultimate boss readability`)
- **Commit kết thúc vòng 7:** *(ghi chính xác trong tin nhắn phản hồi sau khi commit/push cùng link GitHub commit)*
- **Scene chính:** `Assets/Scenes/Main.unity` (`SampleScene.unity` giữ nguyên không sửa)
- **Unity / Package:** `6000.7.0f1`, URP 2D, Android portrait, `com.game2.thuthanhnhipban`

## 2. Kết quả kiểm kê và cấu hình trước khi sửa
- Đã kiểm tra khớp đầy đủ trước khi sửa: project `D:\Projects\Game2_ThuThanhNhipBan`, branch `feat/game2-prototype-v1`, HEAD `7749c50bab39e5e98d19e24ca261544023986095`, cây làm việc sạch, `Assets/Scenes/Main.unity` tồn tại.
- Đã giải nén và đọc đủ gói `GAME2_VONG7_GUI_ANTIGRAVITY.zip` gồm `PROMPT_ANTI_GAME2_VONG7.md`, `DANH_GIA_GEMINI_VONG6.md`, 2 ảnh ghép đánh giá vòng 6 (`ANH_DANH_GIA_VONG6_1.jpg`, `ANH_DANH_GIA_VONG6_2.jpg`), `ANH_KHUNG_HINH_VIDEO_VONG6.jpg` và 3 ảnh mẫu (`ANH_MAU_GAME2_THANH_HOAN_CHINH.webp`, `ANH_MAU_GAME2_THANH_KIN_QUAI_LEO.webp`, `ANH_MAU_SANH_GAME2.webp`).
- Nguyên nhân gốc phát hiện qua kiểm kê vòng 6:
  1. `SpawnY = -7.0f`, `PickPriorityTarget()` không lọc vùng giao tranh → ở 9:16 (mép trên HUD đáy ≈ `-5.03` world Y), quái bị khóa và bắn chết ngay phía sau HUD đáy, làm đợt 2–5 trống sân và vòng nhịp/chữ `GREAT` đè lên HUD đáy.
  2. `Game2UIController.RefreshCurrentView()` không gọi `RollUpgradeOffers()` sau khi mua, kết hợp giá thẻ `300/300/250` (Pháo `300`) khiến hết đợt 1 video vòng 6 còn `66` vàng và màn nâng cấp không mua được thẻ.
  3. `Game2GameManager` không dọn chữ nổi khi chuyển sang `Upgrade`, khiến `+2 CHUỖI GREAT` lọt phía sau modal nâng cấp.
  4. `SafeAreaFitter` chỉ dựa vào `Screen.safeArea` với đệm đáy tối thiểu `16px` và đệm đỉnh `0px`, nên sảnh `9:19.5`/`9:20` bị sát mép.
  5. `CreateLockChainBadgeSprite()` vẽ hai đường xích chéo góc tạo dấu X lớn như lỗi tài nguyên.
  6. `CLEAN_PERF` vòng 6 trong Unity Editor: `57,1 FPS`, `P95 = 16,82 ms` do `new List<float>(_frameTimesMs)` mỗi frame, `GetActiveEnemies()` cấp phát list mới mỗi lần gọi, cập nhật text UI cả ở màn ẩn, gọi `CreateBeveledPillSprite()` trong `RefreshCurrentView()` và `RecountActive()` lặp toàn pool mỗi khi sinh hạt.
  7. `ProjectSettings.asset` trước đó là Mono (`scriptingBackend: Android = 0`) và ARMv7 (`AndroidTargetArchitectures = 1`).
- Toàn bộ cơ chế khóa cứng được giữ nguyên: tự ngắm, 1 hành động nhịp chính, Great `≤90 ms` (150%, +2), Good `91–210 ms` (100%, +1), Miss `>210 ms` (50%, −3 chuỗi, quá nhiệt `0.4s`), mốc `10/25/50/100`, Ultimate tiêu `50` chuỗi (giảm còn `40` nếu mua thẻ), 6 đợt, 5 loại quái + 1 boss nhỏ, 2 ô tháp cố định, 3 loại tiền tách biệt, thành kín mặt dưới.

## 3. Từng lỗi vòng 6 đã sửa trong vòng 7
1. **Vùng giao tranh, mật độ đợt 2–5 và áp lực lên thành (`CombatRules.cs`, `Game2Battlefield.cs`, `Game2GameManager.cs`):**
   - Thêm `CombatRules.IsTargetInEngageZone(enemyY, engageMinY)` và `Game2Battlefield.GetEffectiveEngageMinY()` (`Max(EngageMinY = -3.75f, hudTopWorldY + 1.15f)`).
   - Hero, 2 tháp, Ricochet, Sét chuỗi, Cannon AoE, Pierce, Ultimate và nổ dây chuyền đều chỉ khóa/gây sát thương khi quái đã tiến vào sân rõ ràng phía trên HUD đáy. Không phạt Miss/quá nhiệt nếu chưa có mục tiêu hợp lệ.
   - Đợt 1–6 dùng **mảng 5 làn xáo trộn** (`-2.70, -1.35, 0.0, +1.35, +2.70` + jitter `±0.22`) và **cụm mở đầu** ngay đầu mỗi đợt (đợt 6: Boss giữa sân + 3 hộ vệ hai bên). Quái mới xuất hiện tiến nhanh vào sân (`max(moveSpeed×1.45, 1.65)`), sau đó đi tốc độ chiến đấu thường.
   - Sinh quái **theo đợt dâng/tràn** (`2–3` quái/nhịp ở giữa và cuối đợt từ đợt 2–5) và nâng máu/tốc độ/số lượng quái (chi tiết ở mục 4).
   - Trong trận thật 103,33s, **máu thành giảm thật từ `5000 → 4925` (đợt 1) → `4700` (đợt 3) → `4515` (đợt 5)**; đỉnh quái đồng thời đợt 1–6 đạt **`10 / 7 / 15 / 10 / 17 / 12`**, không còn trống sân đợt 2–5.
2. **Kinh tế vàng đợt 1 và các đợt sau (`GameConfigData.cs`, `game2_config.json`, `Game2UIController.cs`):**
   - Đồng bộ 100% giữa `GameConfigData.CreateDefault()` và `Assets/Resources/Config/game2_config.json`.
   - Đợt 1 có `14` quái thường (`150 + 14×16 = 374` vàng thật khi kết thúc đợt 1). 3 thẻ mở màn có giá `240 / 260 / 220` — người chơi mua được ngay ít nhất 1 thẻ (trận thật mua `Xây Tháp Pháo Nổ 260`, còn `114` vàng, không thể mua hết cả 3 thẻ `720` vàng).
   - Sửa lỗi thẻ nâng cấp cũ không cập nhật sau khi mua: gọi `RollUpgradeOffers()` ngay trong `RefreshCurrentView()` khi đang ở `Upgrade`, và gọi `RefreshCurrentView()` ngay sau `TryBuyBetweenWaveOffer()`. Ảnh `09b_Upgrade_AfterBuy_LowGold_9x16.png` chứng minh thẻ giữa chuyển sang `Nâng Tháp Súng Máy (Lv.1 → Lv.2, 180 Vàng)` và cả 3 nút mờ kèm `Thiếu 126 / 66 / 106 Vàng`.
3. **Dọn popup chữ nổi khi mở modal (`Game2Battlefield.cs`, `Game2GameManager.cs`):**
   - Thêm `ClearFloatingFeedback()` tắt toàn bộ `JudgmentPopup`, `ChainDeltaCallout`, `OverheatWorldBar` và `_popupPool`; tự gọi khi chuyển sang `Upgrade`, `Victory`, `Defeat`, `Lobby`.
   - Xác minh trực tiếp trong trận thật: `UPGRADE_POPUPS_CLEAN=TRUE wave1Gold=374` (ảnh `09_Upgrade_AfterWave1_RealGold_CleanBg_9x16.png` sạch hoàn toàn).
4. **Đàn quái sạch hơn, tách mềm, quái leo, Boss telegraph & Ultimate (`CombatRules.cs`, `Game2Battlefield.cs`):**
   - Thêm `CombatRules.ComputeSoftSeparationDelta(...)` và `ApplySoftSeparation(dt)` (`minDistX = 0.78`, `minDistY = 0.62`, `maxStep = 1.85×dt`) ưu tiên tách ngang để giảm chồng đè mà không gây rung/xuyên thành.
   - Thu gọn khiên lục giác (`0.48 → 0.36`, alpha `0.62`), thu gọn dấu `!` quái leo (`0.72/0.86 → 0.48/0.58`), thêm viền bóng tối + bóng tiếp xúc đậm hơn khi quái bám mặt thành (`alpha 0.84`).
   - Đặt elip vùng đập thành Boss gọn sát chân tường (`WallFootY + 0.12f`, `fw 1.0..3.0`, `rw 3.10`, tỉ lệ dọc `0.24`), thêm vòng tương phản tối dưới lõi nổ Ultimate và xếp lệch số sát thương đồng thời (`AddDamagePopup`) để tránh chồng số.
5. **Safe area sảnh, bỏ dấu X lớn, tăng tương phản nút & dọn toast (`SafeAreaFitter.cs`, `Game2UIController.cs`):**
   - `SafeAreaFitter` đảm bảo đệm tối thiểu `top 3,6% / bottom 2,6%` cho màn hình dài (`height/width ≥ 1,95`, gồm `9:19.5` và `9:20`), `top 0,8% / bottom 1,0%` cho `9:16`; bổ sung override độ phân giải cho capture PNG để ảnh `9:19.5`/`9:20` phản ánh đúng đệm safe area thật.
   - Viết lại `CreateLockChainBadgeSprite()`: **bỏ hoàn toàn dấu X chéo góc**, thay bằng xích ngang kim loại + nền tròn tối + ổ khóa vàng có lỗ khóa rõ ràng.
   - Tăng kích thước & tương phản nhãn phụ hai bên sảnh (`CHƯƠNG MAP`, `QUÀ NGÀY`, `SỰ KIỆN (Khóa)`, `XẾP HẠNG (Khóa)`); đổi nút **`Cài đặt`** trong Pause sang màu cam vàng nổi bật `(0.88, 0.56, 0.12)`; tăng cỡ chữ mô tả/giá/cấp trên thẻ nâng cấp và ô thống kê kết quả.
   - Thêm `HideToast()` trong `OnStateChanged()` để toast khóa không tràn sang màn `Nhân vật & Súng`/`Tháp & Thành`; dời `_perfMiniText` sang góc trên phải dưới nút `ĐỢT` để không chồng lên cảnh báo `THÀNH NGUY HIỂM!`.
6. **Chụp bổ sung 3 màn con ở 9:19.5:** `05_Character_Gun_9x19_5.png`, `06_Tower_Wall_9x19_5.png`, `07_Chapter_Map_9x19_5.png` — đều sạch toast, đồng bộ khung vàng xanh, chữ rõ không cắt dấu, mục khóa mờ + khóa/xích.
7. **Video trận thật liên tục đủ 6 đợt + Boss + Victory:**
   - Sửa vòng lặp quay video trong `Game2CaptureBootstrap.cs`: đưa `ApplySafeAreasForSize(W, H)` ra ngoài vòng lặp, dùng `yield return null;` kết hợp `_cam.Render()` và log `VIDEO_PROGRESS` mỗi `300` frame.
   - Quay **1 video duy nhất liên tục không cắt** `Game2_Vong7_RealMatch_6Waves_Boss_30fps_9x16.mp4`: `103,33s` (`3.100` frame, `720×1280`, `30 FPS`, `40.563.876` bytes), đi trọn từ sảnh → CHƠI → đợt 1 → nâng cấp mua thật → đợt 2–5 → đợt 6 Boss (điểm yếu/choáng) → Victory.
8. **Tối ưu không cấp phát & build APK Android không Development (`Game2AndroidBuilder.cs`):**
   - Dùng `EnemyPool` trực tiếp trong hot loops (`TickBattle`, `FireHeroShot`, `TryCastUltimate`, `ResolveProjectileImpact`, nổ dây chuyền), `_activeEnemiesCache`, `_frameTimesScratch`, dirty-check cho text HUD trận, cache sprite header Victory/Defeat, bỏ gọi `RecountActive()` lặp trong từng lần sinh hạt.
   - Build thành công 1 APK Release (**IL2CPP + ARM64, Development = false**). Không tự cài lên điện thoại.

## 4. Bảng số trước/sau (Vòng 6 → Vòng 7)

### Chỉ số quái
| Loại quái | HP (cũ → mới) | Tốc độ (cũ → mới) | Sát thương thành (cũ → mới) | Vàng rơi (cũ → mới) | Ghi chú |
| --- | ---: | ---: | ---: | ---: | --- |
| Quái thường | 220 → **280** | 1,00 → **1,15** | 65 → **75** | 18 → **16** | Đợt 1–3, 5–6 |
| Quái nhanh | 130 → **180** | 1,70 → **1,95** | 55 → **65** | 20 → **18** | Áp lực leo thành nhanh |
| Quái giáp | 650 → **820** | 0,65 → **0,78** | 110 → **120** | 35 → **32** | Tháp gây 65% ST |
| Quái khiên | 380 → **460** | 0,80 → **0,95** | 95 → **105** | 38 → **35** | Chỉ Great phá khiên |
| Quái nổ | 180 → **240** | 1,10 → **1,25** | 160 → **160** | 28 → **26** | Nổ: 180→**240** ST, bán kính 0,14→**0,18** |
| Boss Rồng Tối | 4500 → **7500** | 0,45 → **0,52** | 260 → **280** | 250 → **250** | 3 Great điểm yếu → choáng 2,0s |

### Giá tháp & thẻ nâng cấp (Vàng trong trận)
| Hạng mục | Giá cũ | Giá mới | Ghi chú |
| --- | ---: | ---: | --- |
| Xây Tháp Pháo Nổ (Lv.0 → Lv.1) | 300 | **260** | Vàng sau đợt 1: `374` (mua được, còn `114`) |
| Tháp Súng Máy (xây / Lv.2 / Lv.3) | 200 / 180 / 300 | **200 / 180 / 300** | Không đổi |
| Tháp Pháo Nổ (Lv.2 / Lv.3) | 260 / 420 | **260 / 420** | Không đổi |
| Sát thương +20% (Hero) | 300 | **240** | Mua tối đa 2 lần |
| Tháp +25% | 300 | **280** | Mua tối đa 2 lần |
| Máu thành +500 | 250 | **220** | Mua tối đa 2 lần |
| Chuỗi bền | 350 | **300** | Miss −2 chuỗi thay −3 |
| Tối đa nhanh | 400 | **340** | Ultimate tiêu 40 chuỗi |

### Từng đợt (cấu hình & số liệu trận thật vòng 7)
| Đợt | Số quái (cũ → mới) | Spawn interval (cũ → mới) | Peak đồng thời | Thời lượng | Quái chết TB (Y) | Lượt đánh thành | HP thành cuối đợt | Vàng trước / sau mua | Nổ dây chuyền |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- | ---: |
| 1 | 12 → **14** (14T) | 0,80–1,15 → **0,65–0,95** | 10 | 12,9s | +1,20 | 1 | 4925/5000 | 374 / **114** (mua 1) | 0 |
| 2 | 18 → **22** (12T, 10N) | 0,75–1,10 → **0,55–0,82** | 7 | 11,3s | −2,35 | 0 | 4925/5000 | 526 / **346** (mua 1) | 0 |
| 3 | 15 → **21** (10T, 6G, 5K) | 0,80–1,15 → **0,58–0,85** | 15 | 13,6s | +1,37 | 2 | 4700/5000 | — / **613** (mua 1) | 0 |
| 4 | 19 → **25** (12N, 8No, 5K) | 0,75–1,10 → **0,52–0,80** | 10 | 11,2s | −2,00 | 0 | 4700/5000 | 1252 / **992** (mua 1) | 4 |
| 5 | 34 → **40** (14T, 10N, 6G, 5K, 5No) | 0,70–0,95 → **0,45–0,70** | 17 | 17,3s | −0,72 | 2 | 4515/5000 | 1933 / **1513** (mua 1) | 4 |
| 6 | 13 → **23** (1B, 10T, 6N, 3G, 3K) | 0,80–1,20 → **0,60–0,90** | 12 | 18,5s | −2,02 | 0 | 4515/5000 | — / **2272** (thắng) | 0 |

*(Vòng 6 không có bảng số trận thật tương ứng từng đợt; video vòng 6 chỉ ghi nhận `66` vàng sau đợt 1, không mất HP thành trong `74,07s` và dừng ở đợt 5/6.)*

## 5. File chính đã thay đổi
- `Assets/Scripts/Core/CombatRules.cs` — thêm `IsTargetInEngageZone` và `ComputeSoftSeparationDelta`.
- `Assets/Scripts/Core/GameConfigData.cs` & `Assets/Resources/Config/game2_config.json` — cân bằng máu/tốc/sát thương/vàng quái, mật độ đợt 1–6, giá thẻ nâng cấp & Pháo.
- `Assets/Scripts/Gameplay/Game2Battlefield.cs` — thêm `EngageMinY` / `GetEffectiveEngageMinY()`, `EnemyPool`, `_activeEnemiesCache`, `ApplySoftSeparation`, `ClearFloatingFeedback`, thu gọn khiên/`!`, tối ưu bóng bám quái leo, chỉnh elip telegraph Boss sát chân tường, vòng tối tương phản Ultimate, chống chồng số sát thương.
- `Assets/Scripts/Gameplay/Game2GameManager.cs` — cụm mở đầu mọi đợt, xáo trộn 5 làn, spawn dâng/tràn, tốc độ tiếp cận nhanh vào sân, lọc vùng giao tranh cho toàn bộ kỹ năng, dọn popup khi mở modal, zero-GC frame time scratch, telemetry `WAVE_STAT`.
- `Assets/Scripts/Gameplay/SafeAreaFitter.cs` — đệm safe area tối thiểu cho 9:19.5/9:20 và override capture độ phân giải.
- `Assets/Scripts/Gameplay/Game2UIController.cs` — bỏ dấu X thay bằng ổ khóa + xích ngang, đệm safe area sảnh, tăng cỡ/tương phản nút phụ và nút `Cài đặt` Pause, cập nhật thẻ nâng cấp ngay sau khi mua, `HideToast()` khi chuyển màn, dời `_perfMiniText` góc phải, dirty-check UI & cache sprite header kết quả.
- `Assets/Scripts/Gameplay/Game2CaptureBootstrap.cs` — capture `Docs/Evidence/Vong7/` (`28` ảnh PNG) và quay `1` video liên tục `6` đợt + Boss + Victory.
- `Assets/Editor/Game2AndroidBuilder.cs` — script mới build APK Android Release (`IL2CPP + ARM64`, `Development = false`).
- `Assets/Tests/EditMode/Game2CoreTests.cs` — thêm 4 test mới (`16/16 → 20/20`).
- `Docs/test_results_editmode.xml` — kết quả EditMode `20/20`.
- `Docs/FINAL_REPORT.md` — báo cáo vòng 7 này.
- `Docs/Evidence/Vong7/*` — `28` ảnh PNG + `1` video MP4 vòng 7.
- Asset ngoài: **không thêm asset bên ngoài**.

## 6. Kiểm thử, Console, FPS/P95 & APK
- **EditMode tests:** **20/20 đạt, 0 fail** (`Docs/test_results_editmode.xml`, `Logs/tests_v7.log`, `TESTS_EXIT=0`).
- **PlayMode test suite:** **Chưa có** test suite PlayMode chính thức trong repo (được kiểm tra qua kịch bản tự động `Game2CaptureBootstrap`).
- **Console / log `capture_v7b.log`:** `CAPTURE_EXIT=0`; **0 lỗi đỏ Game2, 0 compile error, 0 exception**.
- **Kịch bản xác định qua `RhythmJudge` thật:**
  - `DET_GOOD`: `accepted=True, grade=Good, deltaMs=140.0, chain=7`
  - `DET_GREAT`: `accepted=True, grade=Great, deltaMs=20.0, chain=26`
  - `DET_MISS`: `accepted=True, grade=Miss, deltaMs=260.0, chain=12, overheat=True`
  - `PAUSE_FREEZE_VERIFIED=TRUE` (`dt=0.0000, dy=0.0000`)
  - `UPGRADE_POPUPS_CLEAN=TRUE` (`wave1Gold=374`, sau mua Pháo còn `114`)
- **Tổng kết trận thật trong video (`103,33s`):** `WavesReached=6 | WallHpFinal=4515/5000 | RealGreat=119 | RealGood=3 | RealMiss=2 | BestChain=51 | RealShieldBreaks=18 | RealUpgradesBought=5 | RealUltCasts=4 | FinalState=Victory`.
- **Hiệu năng Unity Editor (Windows, cảnh 24 quái + Boss + 2 tháp Lv.3 + 1 Ultimate, KHÔNG ghi PNG, KHÔNG `captureFramerate`, KHÔNG `ffmpeg`):**
  - `CLEAN_PERF`: **`57,2 FPS` | `P95 = 16,86 ms` | `Avg = 17,48 ms`** (`287` mẫu, `BenchPeakE=25`, `MaxE=25`, `MaxB=4`, `MaxFX=25`, `MaxP=110`).
  - **Chưa đạt trần `≤16,67 ms` trên Unity Editor** (vượt `0,19 ms`, nghi ngờ do tải editor + vsync/frame pacing Windows ~60Hz khi kết hợp Boss + 24 quái + Ultimate). **Số Android thật (POCO X7): chưa đo** — chờ người dùng chơi thử APK.
- **APK Android Release (không Development, KHÔNG tự cài lên điện thoại):**
  - **Đường dẫn:** `D:\Projects\Game2_ThuThanhNhipBan\Builds\Game2_ThuThanhNhipBan_Vong7_Release.apk`
  - **Dung lượng:** `34.762.887` bytes (`33,15 MB`)
  - **Package / Version:** `com.game2.thuthanhnhipban` / `0.7.0` (`versionCode 7`)
  - **Kiến trúc / Backend / Development:** `ARM64` / `IL2CPP` / `false`
  - **Thời gian build:** `581,2s` (`APK_BUILD_EXIT=0`, log `Logs/build_apk_v7.log`).
  - *(APK nằm trong `Builds/` bị `.gitignore` bỏ qua, không commit vào Git.)*

## 7. Danh sách bằng chứng (`Docs/Evidence/Vong7/`)
### 28 ảnh PNG
1. `01_Lobby_SafeArea_9x16.png`
2. `02_Lobby_SafeArea_9x19_5.png`
3. `03_Lobby_SafeArea_9x20.png`
4. `04_Lobby_LockedItem_Toast_9x19_5.png`
5. `05_Character_Gun_9x19_5.png`
6. `06_Tower_Wall_9x19_5.png`
7. `07_Chapter_Map_9x19_5.png`
8. `08_Wave1_MidCourtyard_NoHudOverlap_9x16.png` *(ảnh trận thật)*
9. `09_Upgrade_AfterWave1_RealGold_CleanBg_9x16.png` *(ảnh trận thật, 374 vàng, nền sạch)*
10. `09b_Upgrade_AfterBuy_LowGold_9x16.png` *(ảnh trận thật, sau mua Pháo còn 114 vàng)*
11. `10_Wave2_3_RealDensity_MultiLane_9x16.png` *(ảnh trận thật)*
12. `10b_Gameplay_BothTowers_9x19_5.png`
13. `10c_Gameplay_BothTowers_9x20.png`
14. `11_Wave4_5_WallPressure_Climbing_9x16.png` *(ảnh trận thật đợt 5, 16 quái)*
15. `12_Good_Plus1Chain_9x16.png`
16. `13_Great_Plus2Chain_9x16.png`
17. `14_Miss_Minus3Chain_Overheat_9x16.png`
18. `15_ShieldBreak_Great_9x16.png`
19. `16_Explosive_ChainReaction_9x16.png`
20. `17_Ultimate_RealMatch_9x16.png` *(ảnh trận thật)*
21. `18_Wall_LowHP_Warning_9x16.png`
22. `19_Boss_Appear_FullBody_9x16.png`
23. `20_Boss_Telegraph_Weakpoint_9x16.png`
24. `21_Boss_Stunned_3Great_9x16.png`
25. `22_Pause_9x19_5.png`
26. `23_Settings_9x19_5.png`
27. `24_Victory_9x19_5.png`
28. `25_Defeat_9x19_5.png`

### Video trận thật liên tục đủ 6 đợt + Boss + Victory
- **File:** `Docs/Evidence/Vong7/Game2_Vong7_RealMatch_6Waves_Boss_30fps_9x16.mp4`
- **Kiểm chứng `ffprobe`:** `720×1280`, `30/1 FPS` (FPS ghi hình, không phải FPS gameplay), `3.100` frame, `103,33s`, `40.563.876` bytes.
- Đã trích xuất contact sheet 16 khung hình và kiểm tra trực tiếp bằng mắt: đủ đợt 1–6, không trống sân, nâng cấp thật sau mỗi đợt, Boss xuất hiện/điểm yếu/choáng và Ultimate thật.

## 8. Rủi ro còn lại và điểm cần người dùng quyết định / chơi thử
- **Hiệu năng Android thật:** Chưa đo trên POCO X7 (người dùng tự cài APK và đánh giá FPS/cảm giác tay/độ trễ nhịp).
- **Kinh tế giữa-cuối trận:** Ở kịch bản bot chơi gần hoàn hảo (`119 Great / 3 Good / 2 Miss`), cuối đợt 5 người chơi dư nhiều vàng (`1.933` vàng trước mua) và thành còn `4.515/5.000` HP (chỉ mất ~10% HP dù đã chịu áp lực ở đợt 1, 3, 5). Nếu người dùng chơi thử thấy hơi dễ hoặc dư vàng cuối trận, cần chỉnh thêm tốc độ/máu quái hoặc vàng rơi đợt 3–5.
- **Độ dài trận:** Tổng thời gian trận bot chơi chuẩn là ~`103s` (thấp hơn mục tiêu ~2,5–3 phút vì bot đánh gần như toàn Great + 4 lần Ultimate). Người chơi thật có thể dài hơn, cần kiểm tra thực tế trên điện thoại.
- **PlayMode test:** Chưa có test suite PlayMode chính thức trong Unity Test Runner.
- **Asset cũ chưa dùng:** `wall_damaged` vẫn giữ trong repo (không xóa) vì gameplay khóa mặt thành kín bằng `bg_wall_front`.

## 9. Trạng thái
Chờ người dùng duyệt và chơi thử APK; chưa merge main.
