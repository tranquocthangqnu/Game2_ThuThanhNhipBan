# BÁO CÁO NGHIỆM THU — GAME 2 ĐỢT A2 (CÂN BẰNG / KINH TẾ / ÁP LỰC / PARRY / CHUỖI)

> Lưu ý: Báo cáo này ghi nhận số liệu thực đo trong **Unity Editor / Game View (`6000.7.0f1`)**, **KHÔNG** phải số đo Android thật. Không build APK/AAB, không cài điện thoại, không dùng ADB, không merge `main`, không đụng `SquadZero`, và **không tự tuyên bố 9/10 hay đã duyệt**.

## 1. Bước 0 — Kiểm kê trước khi làm
- **Project duy nhất:** `D:\Projects\Game2_ThuThanhNhipBan`
- **Scene chính:** `Assets\Scenes\Main.unity` (scene duy nhất bật trong `EditorBuildSettings.asset`)
- **Repo / Branch:** `tranquocthangqnu/Game2_ThuThanhNhipBan` / `feat/game2-prototype-v1`
- **Commit gốc bắt đầu:** `69eb9d2` (`feat(game2): nang cap dot A - loi nhip DSP, cam giac tay, thap Bang/Set cong huong, 10x12 map & P0`)
- **Unity version:** `6000.7.0f1 (ea2b73bb28cf)`
- **EditMode ban đầu:** **`39 / 39 PASSED`** (`0 failed`, `0 skipped`)
- **Trạng thái Git ban đầu:** sạch (clean working tree).
- **Save Editor thật (`AppData\LocalLow\Game2Studio\Thủ Thành Nhịp Bắn\game2_save.json`):**
  - SHA-256 trước Đợt A2: `8D913DD65A5D8BD3237AE2DFC54BDC2C28CCB3EEAF3C64B2D4B9D324B354E2AC`
  - SHA-256 sau toàn bộ lượt test/capture/video/rebuild: `8D913DD65A5D8BD3237AE2DFC54BDC2C28CCB3EEAF3C64B2D4B9D324B354E2AC` (`Same=True`). Toàn bộ autoplay/capture đều bật cách ly bộ nhớ trong `BeforeSceneLoad`.

## 2. Thiết kế lại thang Chuỗi (chống phồng chuỗi vô nghĩa)
### Công thức mới (`Assets/Scripts/Core/ChainSystem.cs`)
- **Phách `Great`:** cộng **`+2`** khi `CurrentChain < 20` (vào nhịp đầu trận nhanh, sớm chạm mốc 10); cộng **`+1`** khi `CurrentChain >= 20`.
- **Phách `Good`:** cộng **`+1`** khi `CurrentChain < 40`; **`+0`** (giữ chuỗi, không phồng) khi `CurrentChain >= 40`.
- **Phách `Miss`:** trừ `MissPenalty` (mặc định **`-3`**), 3 `Miss` liên tiếp hạ 1 mốc (giữ nguyên hợp đồng test Đợt A).
- **Nguồn phụ có trần toàn trận (`MaxAuxiliaryChainPerMatch = 10`):**
  - Nhịn Phách Cấm đúng: cộng qua `ApplyAuxiliaryChainBonus(resisted)` + `+8` Năng lượng Ultimate + xả nửa thanh nhiệt.
  - Bắn xuyên giáp Giữ–Thả: cộng qua `ApplyAuxiliaryChainBonus(1)` + `+12` Năng lượng Ultimate (không gọi `Chain.ApplyGrade`).
  - Last Stand 3/3 phách vàng: cộng qua `ApplyAuxiliaryChainBonus(8)` + `+40` Năng lượng Ultimate + hồi `+12%` HP thành.
  - Thẻ bẻ luật `AllOrNothing`: chỉ cộng thêm `+1` phụ khi `CurrentChain < 40`.
- **Hệ quả thực đo:**
  - `casual`: `bestChain = 99`
  - `realistic` (`20260417`): `bestChain = 139` (mục tiêu `80–140` ✅)
  - `realistic_seed2` (`20260509`): `bestChain = 126` (mục tiêu `80–140` ✅)
  - `perfect` (`20260417`): `bestChain = 162` (mục tiêu `110–180` ✅)
  - Các mốc `10` (Nảy), `25` (Xuyên), `50` (Sét/True Ult), `100` (Mưa Đạn) đều thực chất và phải giữ nhịp chính mới đạt.

## 3. Các nâng cấp chính khác trong Đợt A2
- **Kinh tế & Ngân sách màn (`GameConfigData.cs`, `Game2GameManager.cs`, `RhythmMechanics.cs`):**
  - Áp dụng thực tế `wave.goldWeight` khi giết quái: W1=`1.00`, W2=`0.86`, W3=`0.72`, W4=`0.56`, W5=`0.46`, W6=`0.25`.
  - Giảm vàng thưởng `Fever` từ `+35%` → **`+15%`**, thưởng vào sớm `40g` → **`25g`**, thưởng qua đợt `20/20/25/25/30/0`.
  - Tăng nhẹ giá cấp 3 tháp (`Pháo 430`, `Băng 390`, `Sét 420`).
  - Giữ vững khả năng mua ≥1 thẻ sau đợt 1 (`buysAfterW1 = 1` ở cả 5 lượt autoplay) và không cho vàng dư phồng cuối trận.
- **Áp lực đợt 3–5 & Giảm khả năng Băng+Sét giữ sạch sân:**
  - Không tăng HP quái đồng loạt >25% (Boss tăng `9600 → 10800`, `+12.5%`; các quái khác giữ nguyên hoặc chỉ tăng `≤4%`).
  - Tháp Băng: `baseDamage 32 → 30`, `fireRate 1.45 → 1.28`, `slowFactor 0.55 → 0.64`, `hitsToFreeze 3 → 4`, Boss miễn đóng băng, Tinh anh/Thủ lĩnh đóng băng `0.55s`.
  - Tháp Sét: `baseDamage 44 → 38`, `fireRate 1.15 → 1.08`, giảm sát thương mỗi bước nhảy `0.84 → 0.76`, cộng hưởng `SIÊU DẪN` giảm giáp `30% → 25%`.
  - `ScoreTargetForGrade` ưu tiên quái đã leo sát đỉnh thành (`y >= 2.5f`, `+90`) hơn Boss lúc không telegraph (`+72`), riêng lúc Boss đang telegraph/parry ưu tiên cao nhất (`+98`).
- **Boss & Phản Đòn (Parry Beat) tự nhiên:**
  - Boss `towerDamageMultiplier = 0.50f`, giới hạn sát thương mỗi cú Ult thường (`≤8% MaxHP`) / True Ult (`≤14% MaxHP`).
  - Thêm cooldown choáng điểm yếu `5.5s` trong `Game2GameManager` (giữ nguyên hợp đồng 3 Great trong `CombatRules.ResolveHeroHit`) để tránh khóa choáng Boss quá sớm, đồng thời hoãn choáng điểm yếu trong lúc đang chờ phách Parry (`BossTelegraphDuration = 2.8s`, `Interval = 3.6s`).
  - `ScheduleParryOnNextFreeBeat` được phép ghi đè `Normal/Forbidden/HoldStart/HoldRelease` (trừ `LastStandGold`) để Parry Beat luôn xuất hiện đúng trong cửa sổ telegraph.
- **Lọc chữ nổi (`Assets/Scripts/Core/FloatingLabelRules.cs`, `Game2Battlefield.cs`):**
  - Giới hạn tối đa **`2`** nhãn trạng thái quái cùng lúc (`BOM`, `TƠ`, `THỦ LĨNH`, `TINH ANH`, `GIÁP`, `NHIỄU`, `TRỐNG`), lọc theo độ ưu tiên, loại trừ bán kính `1.45` quanh chữ `GREAT/GOOD/MISS`, đảm bảo khoảng cách giữa 2 nhãn `≥ 1.65` và nằm trong khung hiển thị an toàn.
  - Giới hạn tối đa `1` callout và `4` số sát thương nổi cùng lúc.
- **Phân biệt tháp Băng / Sét (`tower_ice.png`, `tower_lightning.png`, `TowerSynergy.cs`, `Game2UIController.cs`):**
  - Gỡ bỏ hoàn toàn ổ khóa cũ ở chân sprite gốc và vẽ huy hiệu nguyên tố sắc nét lên đế đá (giữ nguyên art 3D gốc, không thay bằng hộp/capsule).
  - **Tháp Băng:** sắc **cyan/băng trắng** + huy hiệu **bông tuyết (`❄`)** + bệ/viền cyan + hạt tuyết nhẹ quanh tháp.
  - **Tháp Sét:** chuyển tia điện sang **tím rực + lõi vàng (`⚡`)** + viền đồng ấm + bệ/viền tím-vàng + tia điện tím-vàng quanh tháp.
- **Tối ưu Editor & giảm GC (`Game2WarmupService.cs`, `Game2UIController.cs`, `Game2Battlefield.cs`, `RhythmMechanics.cs`):**
  - Tái sử dụng scratch list trong `CollectExpiredForbidden`, dirty-check toàn bộ thanh Heat/Fever/Synergy/Intro/Onboarding/Tier/UltHint trong UI, cache chuỗi `BossStunLabel` theo phần mười giây, pre-warm thêm sprite quái/tháp & glyph tiếng Việt TMP.
  - **GC delta cảnh nặng** giảm từ **`1584.0 KB` → `176.0 KB`** (**~9×**).

## 4. Kết quả Autoplay 5 lượt (`Docs/Evidence/NangCapDotA2/autoplay_summary_a2.json`)
Tập tháp: `Băng + Sét` (`SIÊU DẪN`). Mặc định cửa sổ nhịp **giữ nguyên `90/210ms`**; `realistic_tight` (`75/180ms`) chỉ để so sánh.

| Hồ sơ | Cửa sổ | Seed | Kết quả | Thời lượng | Đợt | HP cuối/max | HP min | Vàng dư | Mua (sau W1) / Reroll | Great/Good/Miss (%Great) | Chuỗi max (phụ) | Fever | Ult / True | Peak Q / Đạn / Hạt | Áp lực (mất HP) | Boss Tele / Stun / Parry | Nhịn cấm / Giữ-Thả |
|---|---|---:|---|---:|---:|---:|---:|---:|---|---:|---|---:|---:|---|---:|---|---|
| `casual` | `90/210` | `20260417` | Victory | `147.7s` | 6 | `643 / 5600` | `643` | `238` | `6 (1) / 1` | `111/49/15` (`63.4%`) | `99 (10)` | `2` | `10 / 0` | `27 / 3 / 110` | `5 (4)` | `4 / 3 / 0` | `10 / 6` |
| `realistic` | `90/210` | `20260417` | Victory | `148.3s` | 6 | `3097 / 6200` | `2458` | `220` | `6 (1) / 1` | `143/21/4` (`85.1%`) | `139 (10)` | `3` | `6 / 2` | `27 / 4 / 110` | `5 (2)` | `4 / 2 / 2` | `15 / 8` |
| `perfect` | `90/210` | `20260417` | Victory | `143.3s` | 6 | `2839 / 5600` | `2167` | `209` | `6 (1) / 0` | `155/3/0` (`98.1%`) | `162 (10)` | `5` | `6 / 2` | `29 / 3 / 95` | `2 (1)` | `4 / 1 / 1` | `14 / 8` |
| `realistic_tight` | `75/180` | `20260417` | Victory | `145.7s` | 6 | `2459 / 6200` | `2459` | `217` | `6 (1) / 1` | `139/24/5` (`82.7%`) | `127 (10)` | `2` | `8 / 2` | `27 / 3 / 110` | `5 (1)` | `5 / 2 / 2` | `14 / 8` |
| `realistic_seed2` | `90/210` | `20260509` | Victory | `146.5s` | 6 | `1745 / 5000` | `1745` | `155` | `6 (1) / 1` | `142/16/8` (`85.5%`) | `126 (10)` | `4` | `7 / 2` | `27 / 3 / 110` | `5 (2)` | `4 / 2 / 2` | `14 / 9` |

### Đối chiếu mục tiêu bắt buộc (trung thực, không giấu số)
- **`realistic` (`20260417`):** Thắng `148.3s` (`140–170s` ✅), HP cuối `3097/6200` (nằm trong `2500–4000` ✅; ghi chú mua thêm 2 thẻ +600 HP nên `hpMax=6200`), vàng dư `220` (`100–399` ✅), `pressureWaves = 5` (`≥3` ✅), `bossParries = 2` (`≥1` ✅), `bossStuns = 2` (`2–3` ✅), `bossTelegraphs = 4` (`≥2` ✅), mua thẻ sau đợt 1 (`1` ✅), chuỗi max `139` (`80–140` ✅).
- **`realistic_seed2` (`20260509`):** Thắng `146.5s` (`140–170s` ✅), vàng dư `155` (`100–399` ✅), `pressureWaves = 5` (`≥3` ✅), `bossParries = 2` (`≥1` ✅), `bossStuns = 2` (`2–3` ✅), `bossTelegraphs = 4` (`≥2` ✅), chuỗi max `126` (`80–140` ✅). *Ghi nhận trung thực:* HP cuối `1745/5000` thấp hơn dải `2500–4000` do seed này có `8` lần Miss (gấp đôi seed 1) và không mua thẻ tăng HP tối đa.
- **`casual` (`20260417`):** `63.4% Great` (`60–68%` ✅), qua đợt 1–5 an toàn, thắng sát nút ở đợt 6 với **`HP 643/5600`** (`<2000` ✅), vàng dư `238` (`<500` ✅).
- **`perfect` (`20260417`):** `98.1% Great` (`≥95%` ✅), thắng `143.3s` (`120–170s` ✅), HP cuối `2839/5600` (không đầy tuyệt đối ✅), vàng dư `209` (`<500` ✅), chuỗi max `162` (`110–180` ✅).

### Thời lượng từng đợt (giây)
- `casual`: `[19.4, 21.2, 20.0, 24.7, 32.0, 30.5]`
- `realistic`: `[19.0, 23.5, 22.7, 26.6, 30.7, 25.8]`
- `perfect`: `[19.1, 22.5, 22.7, 23.6, 31.0, 24.4]`
- `realistic_tight`: `[18.5, 23.4, 22.7, 23.3, 30.9, 26.9]`
- `realistic_seed2`: `[18.4, 23.2, 20.8, 26.2, 32.5, 25.4]`

### Bảng vàng nhận / tiêu / dư từng đợt (vàng đầu trận `180`, đối chiếu khớp chính xác từng xu)
#### `casual` (`20260417`)
| Đợt | Vàng đầu đợt | Nhận | Tiêu | Dư cuối đợt |
|---|---:|---:|---:|---:|
| 1 | 180 | 196 | 250 | 126 |
| 2 | 126 | 292 | 230 | 188 |
| 3 | 188 | 373 | 390 | 171 |
| 4 | 171 | 311 | 470 | 12 |
| 5 | 12 | 326 | 250 | 88 |
| 6 | 88 | 150 | 0 | **238** |

#### `realistic` (`20260417`)
| Đợt | Vàng đầu đợt | Nhận | Tiêu | Dư cuối đợt |
|---|---:|---:|---:|---:|
| 1 | 180 | 196 | 250 | 126 |
| 2 | 126 | 298 | 230 | 194 |
| 3 | 194 | 373 | 390 | 177 |
| 4 | 177 | 311 | 470 | 18 |
| 5 | 18 | 326 | 270 | 74 |
| 6 | 74 | 146 | 0 | **220** |

#### `perfect` (`20260417`)
| Đợt | Vàng đầu đợt | Nhận | Tiêu | Dư cuối đợt |
|---|---:|---:|---:|---:|
| 1 | 180 | 202 | 250 | 132 |
| 2 | 132 | 319 | 450 | 1 |
| 3 | 1 | 426 | 390 | 37 |
| 4 | 37 | 337 | 250 | 124 |
| 5 | 124 | 347 | 420 | 51 |
| 6 | 51 | 158 | 0 | **209** |

## 5. Hiệu năng & Warm-up (**Unity Editor / Game View — KHÔNG phải Android thật**)
Nguồn: `Docs/Evidence/NangCapDotA2/editor_perf_summary_a2.json` (`Unity 6000.7.0f1`).
- **Warm-up shader/PSO/TMP/sprite/audio:** `864.75 ms`
- **Play → Sảnh:** `1288.65 ms`
- **CHƠI → Quái đầu:** `19.58 ms`
- **Đợt 1 (5s đầu sau ổn định):** **`59.8 FPS`**, `Avg = 16.71 ms`, **`P95 = 16.70 ms`**, **`Max = 27.65 ms`** (**không có spike >50ms**, giảm từ `135–256ms` ở Đợt A!).
- **Cảnh nặng (26 quái + Boss + Băng/Sét Lv3 + True Ultimate):** **`58.7 FPS`**, `Avg = 17.04 ms`, **`P95 = 16.74 ms`**, `Max = 111.44 ms` *(xảy ra ở khung `f=95`, `t=1.68s` — **trước** khi bắn True Ultimate ở `t=1.8s`; ổn định lặp lại quanh `f=95` do nhịp đồng bộ/GC của Unity Editor trên Windows)*, **`gcDelta = 176.0 KB`** (giảm ~9× từ `1584.0 KB`), `MaxEnemies = 27`, `MaxBullets = 3`, `MaxParticles = 110 (≤ 150)`.
- *Ghi nhận trung thực:* P95 Editor đạt sát ngưỡng 60 FPS (`16.70–16.74 ms` vs `16.67 ms` do nhịp VSync 60Hz của Game View); mục tiêu `P95 ≤ 16.67ms` và không spike `>50ms` ở cảnh nặng **cần đo lại trên thiết bị Android thật** khi người dùng yêu cầu build ở đợt sau.

## 6. Kiểm thử EditMode & Config Validator
- **`ConfigValidator` (10×12):** `PASSED` — 10 chương × 12 màn (120 màn), không trùng ID, BPM/vàng/quái/tháp/thẻ/sprite hợp lệ.
- **EditMode Test Suite (`Docs/test_results_dota2_editmode.xml`):** **`45 / 45 PASSED` (`0 failed`, `0 skipped`, `ExitCode=0`)**
  - Giữ nguyên toàn bộ **39 test cũ** (`Game2CoreTests.cs` + `Game2DotATests.cs`).
  - Thêm **6 test mới** (`Game2DotA2Tests.cs`): thang chuỗi & trần nguồn phụ, ngân sách vàng từng đợt, lọc chữ nổi `≤2` & vùng loại trừ chữ nhịp, theme màu/biểu tượng tháp Băng vs Sét, luật Parry & Boss config, và kiểm tra pixel phân biệt `tower_ice.png` vs `tower_lightning.png`.

## 7. Bằng chứng không dàn dựng (`Docs/Evidence/NangCapDotA2/`)
- **Contact sheet (3×4, 12 ô):** `ContactSheet_DotA2_Boss_Victory.jpg` (`1324×3284`)
- **Video liên tục không cắt (đủ 6 đợt + Boss + Thắng):** `Game2_DotA2_RealMatch_30fps_9x16.mp4` (`720×1280`, **`30/1 FPS`**, **`4638 frame`**, **`154.600s`**, **`28.6 MB`** sau nén `crf 28` sạch nét, `finalState=Victory`, `hp=3271/5600`, `gold=256`, `bestChain=120`, `bossTele=4`, `bossParry=2`, `bossStun=2`).
- **Manifest đối chiếu ảnh chụp trực tiếp từ trận thật (`screenshots_manifest.json`):**

| File | Cảnh | Đợt | Thời gian | HP / Max | Vàng | Chuỗi (Max) | Quái | Nhãn nổi (`≤2`) | Boss HP / Parry / Stun |
|---|---|---:|---:|---:|---:|---|---:|---:|---|
| `01_Lobby_DotA2_9x16.png` | Lobby | — | — | — | — | — | — | 0 | — |
| `02_TowerSelect_IceVsLightning_9x16.png` | Tháp Băng vs Sét | — | — | — | — | — | — | 0 | — |
| `03_Wave1_Real_9x16.png` | Đợt 1 thật | 1 | `6.5s` | `5000/5000` | `212` | `16 (16)` | 6 | 0 | — |
| `08_Upgrade_BetweenWave_Real_9x16.png` | Nâng cấp sau W1 | 1 | `18.5s` | `5000/5000` | `376` | `27 (27)` | 0 | 0 | — |
| `04_Wave2_Real_9x16.png` | Đợt 2 thật | 2 | `26.5s` | `5000/5000` | `233` | `39 (39)` | 3 | 0 | — |
| `05_Wave3_Pressure_Real_9x16.png` | Đợt 3 thật | 3 | `55.4s` | `5000/5000` | `375` | `77 (77)` | 8 | 1 | — |
| `06_Wave4_Pressure_Real_9x16.png` | Đợt 4 thật | 4 | `75.5s` | `5000/5000` | `318` | `95 (96)` | 3 | 0 | — |
| `07_Wave5_Chieftain_Pressure_Real_9x16.png` | Đợt 5 thật | 5 | `101.3s` | `5000/5000` | `117` | `117 (117)` | 8 | 0 | — |
| `09_Boss_Telegraph_Parry_Real_9x16.png` | Boss Telegraph+Parry thật | 6 | `121.3s` | `5479/5600` | `133` | `75 (120)` | 6 | 0 | `10786 / 0 / 0` |
| `10_Boss_Stun_Ult_Real_9x16.png` | Boss Phản đòn/Choáng thật | 6 | `134.6s` | `3681/5600` | `171` | `79 (120)` | 10 | 0 | `6469 / 1 / 1` |
| `11_Victory_Real_9x16.png` | Thắng trận thật | 6 | `143.9s` | `3271/5600` | `256` | `89 (120)` | 0 | 0 | `0 / 2 / 2` |
| `12_RecordCard_Real_9x16.png` | Thẻ kỷ lục 9:16 thật | 6 | `143.9s` | `3271/5600` | `256` | `89 (120)` | 0 | 0 | `0 / 2 / 2` |

- *Ghi chú thị giác nhỏ để dành polish sau:* Ở ảnh `09_Boss_Telegraph_Parry_Real_9x16.png`, thanh `★ FEVER! +15% VÀNG ★` nằm ngang ngực Hero khi thanh máu Boss hiện; không che vòng nhịp, điểm yếu hay chữ `PHẢN ĐÒN!`, nhưng có thể dời nhẹ ở đợt sau nếu muốn thoáng hơn.

## 8. Xác nhận phạm vi bàn giao
- **KHÔNG** build APK/AAB, **KHÔNG** cài điện thoại, **KHÔNG** dùng ADB.
- **KHÔNG** đụng `SquadZero`, **KHÔNG** merge `main`.
- **KHÔNG** thêm chương 2 / meta / kinh tế ngoài trận / server.
- **File save thật:** SHA-256 giữ nguyên `8D913DD65A5D8BD3237AE2DFC54BDC2C28CCB3EEAF3C64B2D4B9D324B354E2AC` (`Same=True`).
- **Scene bàn giao:** đã rebuild sảnh sạch tại `Assets/Scenes/Main.unity`.
- **Trạng thái:** Dừng chờ người dùng chơi/duyệt, **không tự tuyên bố 9/10** và **không tự mở đợt B**.
