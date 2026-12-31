# BÁO CÁO GAME 2 — TỰ TEST TRỌN TRẬN TRÊN POCO X7 (AUTOTEST)

## 1. Bước 0 — Kiểm kê trước khi sửa
- **Project duy nhất:** `D:\Projects\Game2_ThuThanhNhipBan` (không đụng `D:\gamebnsung\SquadZero`)
- **Scene chính:** `Assets/Scenes/Main.unity` (duy nhất được bật trong `EditorBuildSettings.asset`)
- **Repo / Branch:** `https://github.com/tranquocthangqnu/Game2_ThuThanhNhipBan` / `feat/game2-prototype-v1` (không merge `main`)
- **Commit bắt đầu:** `09cf629` (`09cf629a7f5fca91d1049c7fbf22e87ff4cea53d`, local HEAD = remote HEAD, `git status --porcelain` sạch)
- **APK vòng 7 (giữ nguyên đối chiếu):** `Builds\Game2_ThuThanhNhipBan_Vong7_Release.apk`
  - Dung lượng: `34.762.887` bytes (`33,15 MB`)
  - SHA-256: `FDA52FB9B1DA64DD97213D7D496B7C175771D4A7A360208A030E9535DE582BED`
  - Package / Version: `com.game2.thuthanhnhipban` / `0.7.0` (`versionCode 7`)
- **Thiết bị thật (ADB):** `OVFQOFKZYHDEWKON` (`device`, 1 thiết bị duy nhất)
  - Model: `24095PCADG` (**POCO X7**), Android `17` (SDK `37`)
  - Độ phân giải: `1220×2712`, density vật lý `520` (override `365`), tần số quét đang dùng `120.00001 Hz` (`mActiveModeId=1`)
  - Cutout: `DisplayCutout{insets=Rect(0, 130 - 0, 0), Bounds=[Rect(577, 0 - 643, 130)]}` (safeInsetTop `130 px`)
  - Pin / nhiệt trước test vòng này: `75%` / `31,0°C` (khi bắt đầu cài APK: `77%` / `32,0°C`), bộ nhớ trống `/data`: `317G`
- **Bối cảnh vòng 7:** đợt 1 đạt `61,06 FPS`, `P95 = 16,40 ms`, `P99 = 16,43 ms`, `PSS ~392 MB`, 0 crash/ANR/exception Game 2; chưa đo nâng cấp/đông quái/ultimate/boss vì chạm ADB không qua được đợt 1.
- **Unity / Build tools:** `6000.7.0f1`, URP 2D, Android portrait, `ARM64`, `IL2CPP`.
- **Save thật trước test (`game2_save.json`):**
  - Đường dẫn: `/sdcard/Android/data/com.game2.thuthanhnhipban/files/game2_save.json`
  - SHA-256: `5a6dbba0ecc6ca5f641614329083b54878a27f45e9af1c6d1c85d687e3ddb053`
  - Giá trị: `goldBlue=1200, diamond=120, heroLevel=1, gunLevel=1, towerMachineLevel=1, towerCannonLevel=1, wallLevel=1, stage1Stars=0, bestChain=0`

## 2. Sửa 3 lỗi máy thật vòng 7 (giữ nguyên luật chơi & chất lượng hình)
1. **Camera đục lỗ đè thanh trên:**
   - **Nguyên nhân:** `Game2UIController.BuildUI()` gọi `StretchFull(_safeRoot)` ngay sau khi thêm `SafeAreaFitter`, ghi đè anchor về `(0,0)..(1,1)` trên Android; đồng thời `SafeAreaFitter` chưa xét thêm `Screen.cutouts`.
   - **Đã sửa:**
     - Tạo `Assets/Scripts/Core/SafeAreaMath.cs` tính anchor chuẩn hóa từ `Screen.safeArea` **và** `Screen.cutouts` (cộng sàn tối thiểu cho màn dài portrait), không hard-code riêng POCO X7.
     - Cập nhật `Assets/Scripts/Gameplay/SafeAreaFitter.cs` áp anchor trong `Awake/OnEnable/Start/OnRectTransformDimensionsChange/Update`, có log `[SafeAreaFitter]` một lần mỗi khi đổi anchor.
     - Trong `Assets/Scripts/Gameplay/Game2UIController.cs`, bỏ `StretchFull(_safeRoot)` và gọi `safeGo.GetComponent<SafeAreaFitter>().Apply();`.
   - **Chứng minh máy thật POCO X7:** log `[SafeAreaFitter] Screen=1220x2712 Safe=(x:0.00, y:0.00, width:1220.00, height:2582.00) Cutouts=1 Anchors=(0,000,0,026)..(1,000,0,952)` (`2712 - 2582 = 130 px`, đáy `0,026 ≈ 70,5 px > 46 px` thanh cử chỉ). Ảnh `01_Lobby_Normal_SafeArea.png`, `13_Replay_NoStuckDangerBanner.png`, `12_Lobby_Handoff_Normal.png` xác nhận nền vẫn tràn toàn màn hình, thanh tài nguyên/HP/Pause lùi gọn dưới camera đục lỗ.
2. **Banner `⚠ THÀNH NGUY HIỂM!` kẹt bật sau Chơi lại:**
   - **Nguyên nhân:** cảnh báo trước đó ghép `lowHp || GM.WallHitAlertTimer > 0f`, và `WallHitAlertTimer` / cache dirty HUD (`_prevWallHpInt`) không được xóa sạch khi đổi màn / chơi lại; phép so `wallHp / wallMaxHp <= 0.35f` còn có sai số biên IEEE-754 tại đúng `1750/5000`.
   - **Đã sửa:**
     - `Assets/Scripts/Core/CombatRules.cs`: thêm `IsWallDangerActive(wallHp, wallMaxHp)` dùng `(double)wallHp * 100.0 <= (double)wallMaxHp * 35.0` (chính xác tuyệt đối ở ngưỡng 35%).
     - `Assets/Scripts/Gameplay/Game2GameManager.cs`: reset `WallHitAlertTimer = 0f` khi rời `Battle` (`SetScreen`) và trong `ShowLobbyDemoStand()`; thêm property `IsWallDangerActive`.
     - `Assets/Scripts/Gameplay/Game2Battlefield.cs`: dọn thêm `BossStunRoot` trong `ClearAllDynamicEntities()`.
     - `Assets/Scripts/Gameplay/Game2UIController.cs`: dùng `CombatRules.IsWallDangerActive(GM.WallHp, GM.WallMaxHp)` và reset `_prevWallHpInt = -1; _prevWallMaxInt = -1;` trong `OnStateChanged`.
   - **Chứng minh:** EditMode test `WallDangerWarning_OnlyActiveBelowThreshold_AndResetsOnReplay` (kiểm tra cả Defeat → Chơi lại và Pause → Chơi lại) + ảnh máy thật `13_Replay_NoStuckDangerBanner.png` (`THÀNH 5000 / 5000`, không banner/viền đỏ).
3. **Nhãn `CHƯƠNG MAP` không nhận chạm:**
   - **Nguyên nhân:** biểu tượng `BtnChapter` và nhãn `LblChapter` là 2 GameObject tách rời, chỉ biểu tượng có `Button`.
   - **Đã sửa:** Trong `Assets/Scripts/Gameplay/Game2UIController.cs`, gộp biểu tượng + nhãn vào một `Button` `BtnChapter` duy nhất (`anchor (0.018, 0.390)..(0.268, 0.548)`), đặt `raycastTarget = false` trên `ChapterIcon`, `LblChapter_Bg` và text để toàn bộ vùng icon + khoảng giữa + chữ mở Bản đồ chương; không chồng `BtnGift` (`yMax=0.378`) hay `BtnPlay` (`yMax=0.265`).
   - **Chứng minh:** EditMode test `ChapterMapButton_UnifiedHitbox_CoversIconAndLabelWithoutOverlappingPlay` + thao tác chạm máy thật trực tiếp vào nhãn chữ (`x=174, y=1600`) mở đúng `02_ChapterMap_FromLabelTap.png`.

## 3. Chế độ Autoplay nội bộ (chỉ bật bằng cờ test)
- **Cách bật (Android intent extra):**
  ```bash
  adb shell am start -W -n com.game2.thuthanhnhipban/com.unity3d.player.UnityPlayerActivity \
    --ez game2_autoplay true \
    --es game2_autoplay_profile realistic \
    --ei game2_autoplay_seed 20260417
  ```
- **Mặc định tắt:** mở từ biểu tượng hoặc `am start` không kèm extra thì `IsAutoplayEnabled = false`, không gắn `Game2AutoplayDriver`, ẩn nhãn `AUTO TEST`, giữ nguyên UI người chơi.
- **Tách dữ liệu save thật:** `Assets/Scripts/Core/SaveService.cs` thêm chế độ hồ sơ chỉ-trong-bộ-nhớ (`EnableMemoryOnlyTestProfile` / `DisableMemoryOnlyTestProfile`), không đọc/ghi `game2_save.json` thật trên đĩa khi autoplay chạy.
  - Bằng chứng thực tế trên POCO X7:
    - Trong phiên autoplay sau khi Thắng: `03_Lobby_AutoTest.png` hiện tiền xanh **`1500`**, kim cương **`150`**, kèm nhãn `AUTO TEST`.
    - Mở lại bình thường sau test: `12_Lobby_Handoff_Normal.png` hiện lại **`1200`** / **`120`**, không có `AUTO TEST`, `HANDOFF_AUTOPLAY_LOGS=0`.
    - SHA-256 `game2_save.json` **trước và sau giống hệt từng byte**: `5a6dbba0ecc6ca5f641614329083b54878a27f45e9af1c6d1c85d687e3ddb053`.
- **Cấu hình bot (`Assets/Scripts/Core/AutoplayPolicy.cs` & `Assets/Scripts/Gameplay/Game2AutoplayDriver.cs`):**
  - Hạt giống cố định: **`20260417`**, hồ sơ **`realistic`**.
  - Dùng hai RNG độc lập (chấm điểm nhịp & độ lệch mili-giây trong cửa sổ), tâm phân bố mục tiêu thường: `84% Great / 13% Good / 3% Miss` (khóa khiên/điểm yếu boss: `92% / 7% / 1%`), gọi thẳng `GM.OnRhythmTap()` theo `GM.BattleRealtime` thật — **không cheat vàng/HP/sát thương, không chạm ADB trong trận**.
  - Nhật ký `[AUTOPLAY]` ghi song song qua `Debug.Log` và `/sdcard/Android/data/com.game2.thuthanhnhipban/files/game2_autoplay_last.log` (không chứa dữ liệu cá nhân).

## 4. Thay đổi file chính
- Mới: `Assets/Scripts/Core/SafeAreaMath.cs`, `Assets/Scripts/Core/AutoplayPolicy.cs`, `Assets/Scripts/Gameplay/Game2AutoplayDriver.cs`, `Assets/Scripts/Gameplay/Game2.Gameplay.asmdef` (kèm `.meta`).
- Sửa: `Assets/Scripts/Core/CombatRules.cs`, `Assets/Scripts/Core/SaveService.cs`, `Assets/Scripts/Gameplay/SafeAreaFitter.cs`, `Assets/Scripts/Gameplay/Game2Battlefield.cs`, `Assets/Scripts/Gameplay/Game2GameManager.cs`, `Assets/Scripts/Gameplay/Game2UIController.cs`, `Assets/Editor/Game2AndroidBuilder.cs`, `Assets/Tests/EditMode/Game2CoreTests.cs`, `Assets/Tests/EditMode/Game2.Tests.EditMode.asmdef`, `Packages/manifest.json` (bật built-in `com.unity.modules.androidjni: 1.0.0` cho `AndroidJavaClass`).
- Build/evidence: `Docs/test_results_editmode.xml`, `Docs/AUTOTEST_REPORT.md`, `Docs/Evidence/AutoTest/*`.

## 5. Kết quả EditMode tests
- Lệnh: Unity `6000.7.0f1` batchmode `-runTests -testPlatform EditMode`
- Kết quả: **`27/27 Passed, 0 Failed, 0 Skipped`** (`Docs/test_results_editmode.xml`, `TESTS_EXIT=0`).
- Gồm đủ 20 test vòng 7 + 7 test mới:
  1. `SafeAreaMath_CutoutAndGestureBar_KeepsTopAndBottomUiInsideSafeRegion`
  2. `WallDangerWarning_OnlyActiveBelowThreshold_AndResetsOnReplay`
  3. `ChapterMapButton_UnifiedHitbox_CoversIconAndLabelWithoutOverlappingPlay`
  4. `Autoplay_DisabledByDefault_WhenNoFlagProvided`
  5. `Autoplay_MemoryOnlySaveIsolation_DoesNotOverwriteRealSaveFile`
  6. `Autoplay_SeededRealisticBot_IsDeterministic_AndMatchesGradeRates`
  7. `Autoplay_UpgradeSelection_NeverExceedsGold_AndPrioritizesMissingTower`

## 6. APK Release mới
- **Đường dẫn:** `D:\Projects\Game2_ThuThanhNhipBan\Builds\Game2_ThuThanhNhipBan_AutoTest_Release.apk` *(giữ nguyên `Builds\Game2_ThuThanhNhipBan_Vong7_Release.apk`)*
- **Dung lượng:** `34.789.399` bytes (`33,18 MB`)
- **Thời gian sửa:** `2026-12-31 23:34:09`
- **SHA-256:** `604A45A496F4C861426B6DC54D901E828BC8C94DF9523B3CD12AC294114E869B`
- **Package / Version:** `com.game2.thuthanhnhipban` / `0.8.0` (`versionCode 8`), `arm64-v8a`, `IL2CPP`, `Development = false`.
- **Cài đặt:** `adb install -r` → `Success` (không gỡ app, không xóa dữ liệu).
- **Thời gian khởi động lạnh tới sảnh:** chế độ thường `324 ms` (handoff `334 ms`), autoplay recorded `535 ms` / clean `420 ms`.
- **Lưu ý build:** lần gọi build đầu lỗi thiếu module built-in `com.unity.modules.androidjni` cho `AndroidJavaClass`; sau khi thêm vào `Packages/manifest.json`, build APK thành công một lần duy nhất (`BUILD_EXIT=0`).

## 7. Kết quả trận Autoplay trên POCO X7 (hạt giống `20260417`, `realistic`)

### Tổng kết 2 lượt chạy trọn trận (lượt quay video & lượt đo sạch)
| Chỉ số | Lượt quay video (`recorded`) | Lượt đo sạch (`clean`) |
| --- | ---: | ---: |
| Kết quả | **Victory (6/6)** | **Victory (6/6)** |
| Thời gian trận | **73,79 s** | **76,81 s** |
| HP thành cuối / thấp nhất | `4700 / 5000` (min `4700`) | `4700 / 5000` (min `4700`) |
| Vàng trận cuối | `932` | `932` |
| Chuỗi cao nhất | `x81` | `x84` |
| Great / Good / Miss | `88 / 14 / 2` (**84,6% / 13,5% / 1,9%**) | `93 / 12 / 3` (**86,1% / 11,1% / 2,8%**) |
| Thẻ nâng cấp đã mua | `10` | `10` |
| Ultimate đã dùng | `3` | `3` |
| Phá khiên | `18` | `18` |
| Nổ dây chuyền | `6` | `8` |
| Boss choáng / chết | `3` / `True` | `3` / `True` |
| Pin / nhiệt độ trước → sau | `77% / 32,0°C` → `77% / 33,0°C` | `77% / 33,0°C` → `77% / 33,0°C` |

### Chi tiết từng đợt & mua nâng cấp (lượt quay video `recorded`)
| Đợt | Thời lượng | Quái đỉnh | Vàng đầu → cuối | HP thành (lượt đánh thành) | Mua sau đợt (giá, vàng trước → sau) |
| --- | ---: | ---: | ---: | --- | --- |
| 1/6 | `13,7 s` | `10` | `150 → 374` | `4700/5000` (`4` hit) | `Xây Tháp Pháo Nổ` (`260g`, `374 → 114`) |
| 2/6 | `11,7 s` | `8` | `154 → 526` | `4700/5000` (`0` hit) | `Nâng Tháp Súng Máy` (`180g`, `526 → 346`), `Nâng Tháp Súng Máy` (`300g`, `346 → 46`) |
| 3/6 | `9,7 s` | `10` | `86 → 613` | `4700/5000` (`0` hit) | `Nâng Tháp Pháo Nổ` (`260g`, `613 → 353`), `Sát thương +20%` (`240g`, `353 → 113`) |
| 4/6 | `9,4 s` | `7` | `153 → 752` | `4700/5000` (`0` hit) | `Nâng Tháp Pháo Nổ` (`420g`, `752 → 332`), `Sát thương +20%` (`240g`, `332 → 92`) |
| 5/6 | `14,1 s` | `13` | `132 → 1033` | `4700/5000` (`0` hit) | `Tháp +25%` (`280g`, `1033 → 753`), `Tháp +25%` (`280g`, `753 → 473`), `Chuỗi bền` (`300g`, `473 → 173`) |
| 6/6 (Boss) | `15,0 s` | `12` | `213 → 932` | `4700/5000` (`0` hit) | Thắng (Boss `7500 HP`, 3 lần choáng ở `5624 / 3608 / 1925 HP`) |

- **Các lần Ultimate (`recorded`):**
  - Đợt 3 (`t=33,57s`): chuỗi `81 → 31`, `alive=9` (`engage=6`, `boss=False`).
  - Đợt 5 (`t=51,50s`): chuỗi `80 → 30`, `alive=12` (`engage=6`, `boss=False`).
  - Đợt 6 (`t=59,05s`): chuỗi `50 → 0`, `alive=4` (`engage=1`, `boss=True`).

## 8. Hiệu năng Android thật trên POCO X7
- **Công cụ:** `dumpsys SurfaceFlinger --latency '<BLAST SurfaceView layer>'` (quét `refresh_ns = 16.666.667 ns`, gom mẫu mỗi `0,8 s`, khử trùng timestamp present).

### Lượt quay video (`recorded`, có `screenrecord 720×1600` + `screencap`)
| Cảnh | Số khung | FPS TB | Mean (ms) | P50 (ms) | P95 (ms) | P99 (ms) | Max (ms) | >16,67 | >18,33 | >33,34 | Quái sống (TB/Max) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Đợt 1 | 1.118 | 57,39 | 17,42 | 16,38 | **32,74** | 32,77 | 65,52 | 72 | 67 | 3 | *(khởi động)* |
| Đông quái (đợt 2–5) | 3.933 | **60,97** | 16,40 | 16,38 | **16,48** | 16,58 | 32,82 | 14 | 6 | 0 | 9,1 / 13 |
| Ultimate | 566 | **61,06** | 16,38 | 16,37 | **16,48** | 16,60 | 16,80 | 2 | 0 | 0 | 7,7 / 12 |
| Boss đợt 6 | 801 | **61,06** | 16,38 | 16,38 | **16,51** | 16,62 | 16,80 | 4 | 0 | 0 | 4,0 / 4 |
| Toàn trận | 5.852 | **60,27** | 16,59 | 16,38 | **16,50** | 32,74 | 65,52 | 90 | 73 | 3 | 8,2 / 13 |

### Lượt đo sạch (`clean`, không `screenrecord`, không `screencap`)
| Cảnh | Số khung | FPS TB | Mean (ms) | P50 (ms) | P95 (ms) | P99 (ms) | Max (ms) | >16,67 | >18,33 | >33,34 | Quái sống (TB/Max) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Đợt 1 | 1.148 | 56,56 | 17,68 | 16,38 | **32,75** | 32,78 | 245,72 | 74 | 72 | 4 | *(khởi động)* |
| Đông quái (đợt 2–5) | 4.181 | **60,90** | 16,42 | 16,38 | **16,42** | 16,48 | 49,09 | 12 | 10 | 1 | 9,4 / 13 |
| Ultimate | 545 | **60,95** | 16,41 | 16,38 | **16,40** | 16,44 | 32,74 | 1 | 1 | 0 | 7,0 / 11 |
| Boss đợt 6 | 920 | **60,87** | 16,43 | 16,38 | **16,41** | 16,47 | 32,80 | 3 | 3 | 0 | 4,0 / 4 |
| Toàn trận | 6.249 | **60,05** | 16,65 | 16,38 | **16,44** | 32,75 | 245,72 | 89 | 85 | 5 | 8,4 / 13 |

- **Nhận xét hiệu năng:**
  - Đông quái (đợt 2–5), Ultimate, Boss đợt 6 và Toàn trận đều đạt mục tiêu **`60 FPS, P95 ≤ 16,67 ms`** cả khi quay video lẫn đo sạch (`P95 = 16,40–16,51 ms`).
  - **Đợt 1 chưa đạt P95 ≤ 16,67 ms** (`P95 = 32,74–32,75 ms`, `max = 245,72 ms` ở lượt sạch) — nghi ngờ do cold-start / nạp shader Vulkan + chuyển ngay vào đợt 1 ngay ở frame đầu.
- **Bộ nhớ (`dumpsys meminfo com.game2.thuthanhnhipban`):**
  - Recorded: đỉnh `PSS 393,29 MB` / `RSS 541,17 MB`; sau trận `PSS 391,01 MB` / `RSS 539,85 MB`.
  - Clean: đỉnh `PSS 389,73 MB` / `RSS 538,80 MB`; sau trận `PSS 390,71 MB` / `RSS 532,78 MB`.
- **CPU (`top -n 1 -b`):** recorded `36,6% – 107,0%` (1 nhân); clean `31,0% – 110,0%` (1 nhân).
- **GPU:** **chưa đo** (thiết bị non-root không cho đọc tải GPU trực tiếp; không bịa số).
- **Âm thanh (`dumpsys media.audio_flinger`):** xác nhận AudioTrack `48000 Hz` của `com.game2.thuthanhnhipban` hoạt động (`active`, `Standby: no` trong gameplay: `Track-12672` lượt recorded, `Track-12673` lượt clean). Chất lượng nghe bằng tai chờ người dùng tự nhận xét.
- **Crash / ANR / Exception Game 2:** **`0`** lỗi Game 2 / Unity trong cả hai lượt (`game2_errors = []`). Các dòng log lỗi khác trong logcat đầu phiên (vd. `WindowManager EXITING`, `DexFile.finalize`, `DynamicIslandEventCoordinator`) thuộc hệ thống/vendor, không thuộc Game 2.

## 9. Danh sách bằng chứng
### Trong repo (`Docs/Evidence/AutoTest/`)
1. `01_Lobby_Normal_SafeArea.png` — sảnh thường, camera đục lỗ không đè thanh tài nguyên.
2. `02_ChapterMap_FromLabelTap.png` — mở Bản đồ chương từ thao tác chạm thẳng vào nhãn `CHƯƠNG MAP`.
3. `03_Lobby_AutoTest.png` — sảnh autoplay có nhãn `AUTO TEST` (chụp sau khi bấm `Về sảnh` từ màn Thắng của lượt `clean`, hiện `1500/150` tách biệt save thật).
4. `04_Wave1_MidCourtyard.png` — đợt 1 giữa sân.
5. `05a_Upgrade_Wave1_BeforeBuy.png` — nâng cấp sau đợt 1 trước mua (`374` vàng).
6. `05b_Upgrade_Wave1_AfterBuy.png` — sau mua Pháo (`114` vàng, 3 nút mờ thiếu vàng).
7. `06_DenseHorde_Wave2_5.png` — cảnh đông quái đợt 5 (10+ quái, khiên/nổ/sét chuỗi).
8. `07_WallClimb_Pressure.png` — đợt 5 đa loại quái áp sát (HP thành `4700/5000`).
9. `08_Ultimate.png` — khoảnh khắc Ultimate đợt 3.
10. `09_Boss_Weakpoint.png` — Boss đợt 6 + thanh máu/điểm yếu `1/3`.
11. `10_Boss_Stunned.png` — Boss choáng (`CHOÁNG 1,2s`).
12. `11_Match_Result.png` — màn `CHIẾN THẮNG!` (`3` sao, `6/6`, `x81`, `88/14/2`).
13. `12_Lobby_Handoff_Normal.png` — sảnh bàn giao sau test, autoplay tắt, save thật `1200/120` nguyên vẹn.
14. `13_Replay_NoStuckDangerBanner.png` — Pause → `Chơi lại`, `THÀNH 5000 / 5000` không kẹt banner đỏ.
15. `Video_Keyframes_ContactSheet.jpg` — ảnh 16 khung hình đại diện trích từ video trọn trận.

### Ngoài repo (không commit vào Git)
- Video trọn trận không cắt: `D:\Projects\Game2_ThuThanhNhipBan\Logs\Game2_AutoTest_POCOX7_FullMatch.mp4` (`44.115.948` bytes / `42,07 MB`, `720×1600`, `89,62 s`, `5.312` khung hình `screenrecord` VFR ~`59,3 FPS`).
- Logcat đầy đủ: `Logs\pocox7_autotest_recorded_logcat.txt`, `Logs\pocox7_autotest_clean_logcat.txt`.

## 10. Chưa đo / Chưa chứng minh được & lưu ý nhỏ
- **GPU%:** chưa đo (POCO X7 non-root).
- **Cảm giác tay, độ trễ nhịp cảm nhận & chất lượng âm thanh:** chờ người dùng tự chơi/nghe trên POCO X7 (game đã để sẵn ở sảnh).
- **Đợt 1 P95:** còn `32,74–32,75 ms` do khởi động/shader lần đầu; chưa tối ưu warm-up shader trong lượt này.
- **Lưu ý nhỏ không chặn:**
  - Icon bản đồ trong nút `BtnChapter` lệch trái nhẹ trong khung pill ở `01_Lobby_Normal_SafeArea.png` (vẫn nhận chạm tốt cả icon và nhãn).
  - Do `unscaledDeltaTime` frame đầu vượt `2,0 s`, bot vào trận ngay khi sảnh hiện; vì vậy `03_Lobby_AutoTest.png` được chụp sau khi kết thúc trận và bấm `Về sảnh`.
  - Lượt chạy `recorded` đầu tiên dùng `adb logcat` bị HyperOS cắt dòng nên đã đổi collector sang đọc trực tiếp `game2_autoplay_last.log` và chạy lại trọn vẹn một lượt mới.
  - Không tự cân bằng lại kinh tế hay sát thương; không tự tuyên bố đạt 9/10 — chờ người dùng chơi thử và duyệt.
