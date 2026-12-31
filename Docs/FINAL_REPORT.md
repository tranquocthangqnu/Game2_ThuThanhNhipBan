# BÁO CÁO GAME 2 — THỦ THÀNH NHỊP BẮN — VÒNG 6

## 1. Project, branch và commit
- **Project:** `D:\Projects\Game2_ThuThanhNhipBan` (độc lập, không đụng SquadZero)
- **Repo:** `https://github.com/tranquocthangqnu/Game2_ThuThanhNhipBan`
- **Branch:** `feat/game2-prototype-v1` (không merge `main`, không build APK/AAB)
- **Commit bắt đầu vòng 6:** `3a1a258` (`fix(game2): round 5 safe area rhythm UI and telegraphs`)
- **Commit kết thúc vòng 6:** *(ghi chính xác trong tin nhắn phản hồi ngay sau khi commit/push)*
- **Scene chính:** `Assets/Scenes/Main.unity` (`SampleScene.unity` giữ nguyên không sửa)

## 2. Kết quả kiểm kê trước khi sửa
- Khớp hoàn toàn điều kiện bắt đầu: project `D:\Projects\Game2_ThuThanhNhipBan`, branch `feat/game2-prototype-v1`, HEAD `3a1a258`, cây làm việc sạch, `Assets/Scenes/Main.unity` tồn tại.
- Gói vòng 6 đủ `PROMPT_ANTI_GAME2_VONG6.md`, 2 ảnh đánh giá vòng 5 (`ANH_DANH_GIA_VONG5_1.jpg`, `ANH_DANH_GIA_VONG5_2.jpg`) và 3 ảnh mẫu (`ANH_MAU_GAME2_THANH_HOAN_CHINH.webp`, `ANH_MAU_GAME2_THANH_KIN_QUAI_LEO.webp`, `ANH_MAU_SANH_GAME2.webp`).
- Môi trường: Unity `6000.7.0f1` (`D:\unity\6000.7.0f1\Editor\Unity.exe`), URP 2D, Android portrait, `CanvasScaler = ScaleWithScreenSize (1080×1920, matchWidthOrHeight = 0.0f)`, `ffmpeg 8.1` tại `C:\Windows\System32\ffmpeg.exe`.
- Số đo kích thước vòng 5 ở 9:16 (`orthographicSize = 8.25`, bề rộng khung nhìn thế giới `9.30` đơn vị `[-4.65, +4.65]`):
  - Vòng nhịp giữa sân cũ: `_ringBackDisc = 2.05` đơn vị (`22,0%` chiều rộng), `_ringContractingHalo` tối đa `3.255` đơn vị (`35,0%` chiều rộng), kèm sprite `fx_rhythm_ring` nền mờ che quái/boss.
  - Nút `NHỊP` cũ góc dưới phải: anchor `(0.75..0.97)` = `22,0%` chiều rộng, thêm `_rhythmBtnRing` dùng cùng `fx_rhythm_ring` co giãn `1.22x` (`26,8%` chiều rộng) gây cảm giác có hai vòng nhịp.
- Asset phát hiện: `boss_climb_01..04.png` có tông xám nhạt kém uy lực so với `boss_dragon.png`; `enemy_armor.png` (quái đá xám) thiếu viền tối và điểm sáng tách khỏi nền `bg_stone_courtyard.png`; sprite `wall_damaged` vẫn được giữ trong repo nhưng gameplay khóa `bg_wall_front` kín mặt dưới. Không thiếu asset thiết yếu, không xóa asset, không cài package mới, không làm model 3D.

## 3. Từng lỗi vòng 5 đã sửa trong vòng 6
*(Khóa nguyên phần vòng 5 đã đạt: hai tháp trọn ở 9:16/9:19.5/9:20, sảnh không cắt, thành kín dưới, nâng cấp giữa đợt đúng 3 thẻ lớn, Pause/Cài đặt/Bản đồ chương rõ, Pause dừng thật, toàn bộ cơ chế nhịp Great/Good/Miss, mốc chuỗi 10/25/50/100, giá nâng cấp và phần thưởng trong `game2_config.json` không đổi.)*

1. **Thu gọn vòng nhịp & tách vai trò nút `NHỊP`:**
   - Tắt sprite nền đục `fx_rhythm_ring` trên vòng nhịp mục tiêu; chỉ giữ vòng thủ tục trong suốt sắc nét: nền tối nhẹ `0.94` (`10,1%` rộng), vòng Good `0.90` (`9,7%`), vòng Great `0.52` (`5,6%`), tâm vàng `0.13`, vòng co ngoài `1.44 → 0.46` (`15,5% → 4,9%` chiều rộng ở 9:16 — nhỏ hơn một nửa so với `35,0%` vòng 5).
   - Thu nhỏ thanh quá nhiệt thế giới dưới vòng nhịp (`width 1.45`, nhãn `3.0`).
   - Chữ `GOOD/GREAT/MISS` và `+1/+2/−3 CHUỖI` đặt gọn phía trên vòng nhịp, thời gian hiện rút ngắn (`0.46s` / `0.62s`) tránh che vòng lâu.
   - Nút `NHỊP` góc dưới phải thu gọn còn `13,5%` chiều rộng `(0.825..0.960, 0.042..0.128)`, xóa hoàn toàn `_rhythmBtnRing` cyan đồng tâm; thay bằng nút vuông bo góc xanh đậm viền vàng với biểu tượng sóng nhịp (`CreateRhythmPulseIconSprite`), nhãn `NHỊP` (chuyển thành `HỒI 0,Xs` + thanh hồi đỏ trên đầu khi quá nhiệt). Nút Ultimate xếp gọn ngay bên trái `(0.655..0.800)`.
2. **Ultimate nhiều lớp thật (bỏ cột sáng vàng phẳng):**
   - Xóa hai dải `_beamSprite` dọc khổng lồ (`width 1.45 / 2.15`) cũ.
   - Dựng chuỗi 3 pha rõ lớp qua pooling (`MaxParticlePoolSize = 110 ≤ 150`):
     - **Pha 1 (`0.00s`):** vòng nạp + `fx_muzzle` tại nòng súng Hero → 3 tia năng lượng mảnh hội tụ (`0.16 / 0.24 / 0.16`) về tâm + tia điện mảnh (`0.14`) tới tối đa 6 mục tiêu.
     - **Pha 2 (`0.07s`):** vết cháy mặt đất + lõi trắng chói + quả cầu lửa `fx_explosion` + lõi sao `fx_ultimate` + **2 vòng sóng xung kích elip phối cảnh 2.5D** (vàng cam `3.85×2.30` & cyan `5.10×3.05`) + 14 tia mảnh tỏa tròn + 8 mảnh vỡ xoay + sét tại mục tiêu.
     - **Pha 3 (`0.22s`):** vòng gợn vàng thứ ba + 6 cụm khói mềm + 8 tàn lửa bay lên.
   - Đồng bộ ngôn ngữ nổ nhiều lớp (sóng elip, tia mảnh, mảnh vỡ xoay, khói nhẹ) cho pháo nổ và quái nổ dây chuyền; tia sét dây chuyền thu gọn `0.22 / 0.42`.
3. **Boss hiện rõ thân, điểm yếu gọn & tách telegraph đập thành:**
   - Boss luôn dùng `boss_dragon.png` tím-đỏ uy lực thay cho sheet `boss_climb_01..04` nhạt màu; tỉ lệ `1.65x`, nhịp thở cánh nhẹ, bóng tiếp xúc rộng `(2.25, 0.56)` và viền tối mỏng tách nền.
   - Điểm yếu ngực thu gọn chuẩn hóa (`0.72 / spriteWidth` tại đúng tâm ngôi sao ngực `y = 0.77`), có nhịp phát sáng và nảy nhẹ khi ăn Great; không còn vòng cyan khổng lồ che boss.
   - Tách riêng **vùng nguy hiểm đập thành** (`BossSlamZoneRoot`: elip đỏ bán trong suốt + vòng xung nhịp + thanh sạc & nhãn `⚠ ĐÒN ĐẬP THÀNH!` gắn trên cổng/mặt thành phía trên đầu boss, không đồng tâm che thân boss).
   - Trạng thái choáng: giữ màu rồng tím rõ nét (chỉ ám vàng nhẹ), 3 ngôi sao vàng quay quanh vòng nhỏ trên đầu sừng cùng nhãn `⚡ CHOÁNG Xs`.
4. **Quái đá tách nền & mật độ đàn quái:**
   - `EnemyKind.Armor` (quái đá xám) thêm 3 lớp tách nền: **viền bóng tối bao quanh** (`OutlineBackdrop` `1.09x`), **bóng tiếp xúc đậm** `(1.52, 0.48, alpha 0.80)`, **lõi năng lượng vàng-cam phát sáng** giữa ngực giáp (`CoreGlow` + `CorePinpoint`) cùng sắc tím xám nhẹ (`0.96, 0.91, 1.0`).
   - Giữ dấu `!` và viền hổ phách/đỏ cho quái leo mặt thành, gọi phản hồi nổ tia lửa + `-65 THÀNH!` khi chạm thành.
   - Ảnh gameplay chính và kiểm tra hiệu năng đều chạy ở **25 quái hoạt động** (trong giới hạn 20–30): gồm 4 quái leo mặt thành + 21 quái đa làn trải khắp sân. *(Ghi rõ đây là kịch bản kiểm tra mật độ, không sửa số quái trong `game2_config.json`.)*
5. **Modal Chiến thắng / Thất bại giàu chi tiết hơn:**
   - Giữ nguyên khung/tương phản Pause và Cài đặt từ vòng 5.
   - Nâng cấp khung Chiến thắng / Thất bại: viền vàng kép + khung phụ bên trong, thanh tiêu đề riêng (xanh hoàng gia cho Thắng / đỏ thẫm cho Thua), huy hiệu đỉnh chồng viền (`ui_trophy` cho Thắng / `wall_full` cho Thua), lưới ô thống kê rõ ràng (`Đợt đạt được`, `Chuỗi cao nhất`, `GREAT` / `GOOD` / `MISS` lấy từ `GM.Chain` thật).
   - Chiến thắng có 3 sao lớn + khung `PHẦN THƯỞNG` chia 2 ô (`Tiền xanh`, `Kim cương` từ `GM.LastEarnedBlue/LastEarnedDiamond` thật). Thất bại thêm banner `THÀNH PHÁO ĐÀI ĐÃ SỤP ĐỔ!` lấp kín khoảng trống cũ + hộp mẹo + nút `Nâng cấp Súng & Tháp`.
6. **Video chơi thật liên tục 30 FPS (không nhảy cảnh):**
   - Bỏ cách ghi ảnh PNG rời 12 FPS vòng 5. Pipe trực tiếp buffer RGB24 từ Unity (`Time.captureFramerate = 30`) sang `ffmpeg` (`-vf vflip`, H.264 `yuv420p`, `+faststart`).
   - Video chính `Game2_Vong6_Gameplay_RealPlay_30fps_9x16.mp4`: **74,07 giây, 720×1280, đúng 30 FPS (2.222 frame, 21,06 MB)**, chơi liên tục không cắt/không nhảy đợt từ sảnh → bấm CHƠI → đợt 1 → nâng cấp 1 → đợt 2 → nâng cấp 2 → đợt 3 → đợt 4 → đợt 5 (dùng thật `gm.OnRhythmTap()`, `gm.TryBuyBetweenWaveOffer()`, `gm.TryCastUltimate()`).
   - Video bổ sung riêng `Game2_Vong6_Boss_Supplemental_30fps_9x16.mp4`: **19,00 giây, 720×1280, đúng 30 FPS (570 frame, 5,39 MB)** — ghi riêng là video bổ sung để chứng minh chuyển động Boss, telegraph, choáng và hạ Boss.
7. **Cập nhật báo cáo:** Viết lại `Docs/FINAL_REPORT.md` cho vòng 6 (không còn nội dung vòng 4).

## 4. File chính đã thay đổi
- `Assets/Scripts/Gameplay/Game2Entities.cs` — thêm tham chiếu `OutlineBackdrop`, `CoreGlow`, `CorePinpoint`, `BossSlamZoneRoot/Fill/Ring`, `BossStunStars`.
- `Assets/Scripts/Gameplay/Game2Battlefield.cs` — thu gọn vòng nhịp trong suốt, tăng pool hạt `64 → 110 (≤150)`, làm lại Ultimate 3 pha & nổ elip 2.5D, giữ `boss_dragon.png`, tách vùng telegraph đập thành + sao choáng, thêm tách nền cho quái đá, reset pose hero khi dọn sân.
- `Assets/Scripts/Gameplay/Game2GameManager.cs` — thêm `RealShieldBreaks` và `ResetBossTelegraphForCapture()`, gọi `Battlefield.TriggerWeakpointPunch()` khi Great trúng điểm yếu boss.
- `Assets/Scripts/Gameplay/Game2UIController.cs` — thu gọn nút `NHỊP` (`13,5%` rộng) với icon sóng nhịp riêng (bỏ vòng cyan đồng tâm), dời nút Ultimate gọn bên trái, thiết kế lại modal Chiến thắng / Thất bại giàu chi tiết và hết khoảng trống.
- `Assets/Scripts/Gameplay/Game2CaptureBootstrap.cs` — benchmark sạch 25 quái, chụp 25 ảnh vòng 6 vào `Docs/Evidence/Vong6/`, quay video chính 74,07s @ 30 FPS + video boss bổ sung 19,00s @ 30 FPS qua `ffmpeg` pipe (`-vf vflip` sau `-i -`).
- `Assets/Tests/EditMode/Game2CoreTests.cs` — thêm 1 test `Chain_ResultStats_TrackBestChainAndGradeCounts` (`15/15 → 16/16`).
- `Docs/FINAL_REPORT.md` — cập nhật báo cáo vòng 6.
- `Docs/test_results_editmode.xml` — kết quả EditMode `16/16`.
- `Docs/Evidence/Vong6/*` — 25 ảnh PNG + 2 video MP4 vòng 6.
- Asset ngoài: **không thêm asset bên ngoài**.

## 5. Kiểm thử, Console & Hiệu năng
- **EditMode tests:** **16/16 đạt, 0 fail** (`Docs/test_results_editmode.xml`, log `Logs/tests_v6b.log`, `TESTS_EXIT=0`).
- **PlayMode test suite:** **Chưa có** test suite PlayMode riêng trong repo (kịch bản tự động chạy qua `Game2CaptureBootstrap`).
- **Console / log `capture_vong6b.log`:** `CAPTURE_EXIT=0`; **0 lỗi compile, 0 exception, 0 lỗi đỏ Game2**.
- **Kịch bản xác định qua `RhythmJudge` thật:**
  - `DET_GOOD`: `accepted=True, grade=Good, deltaMs=140.0, chain=7`
  - `DET_GREAT`: `accepted=True, grade=Great, deltaMs=20.0, chain=26`
  - `DET_MISS`: `accepted=True, grade=Miss, deltaMs=260.0, chain=12, overheat=True`
  - `PAUSE_FREEZE_VERIFIED=TRUE` (`dt=0.0000, dy=0.0000`)
- **Sự kiện thật ghi nhận trong video chính 74,07s:** `WavesReached=5 | RealGreat=81 | RealGood=3 | RealMiss=2 | BestChain=75 | RealShieldBreaks=10 | RealUpgradesBought=6 | RealUltCasts=2 | FinalState=Battle`.
- **Hiệu năng Unity Editor (Windows, KHÔNG ghi PNG, KHÔNG `captureFramerate`, KHÔNG `ffmpeg` — phiên `CLEAN_PERF` 5s với 25 quái + 2 tháp Lv.3 + 1 Ultimate):**
  - **FPS trung bình:** `57,1 FPS` | **P95 frame time:** `16,82 ms` | **Avg:** `17,52 ms` (`247` mẫu).
  - **Peak thực thể (`CLEAN_PERF`):** `MaxE = 25 | MaxB = 5 | MaxFX = 25 | MaxP = 110`.
  - **Peak toàn phiên capture:** `MaxE = 25 | MaxB = 8 | MaxFX = 25 | MaxP = 110` (nằm trong giới hạn thiết kế `≤30` quái, `≤120` đạn, `≤25` FX lớn, `≤150` hạt).
  - **Lưu ý:** Đây là số đo **Unity Editor trên Windows**, KHÔNG phải số đo điện thoại Android yếu. FPS ghi hình video (`30 FPS`) là tốc độ xuất video `Time.captureFramerate`, không phải FPS gameplay.

## 6. Danh sách bằng chứng (`Docs/Evidence/Vong6/`)
### 25 ảnh PNG rõ nét
1. `01_Lobby_9x16.png` (1080×1920)
2. `02_Lobby_9x19_5.png` (1080×2340)
3. `03_Lobby_9x20.png` (1080×2400)
4. `04_Gameplay_Horde_CompactRhythm_9x16.png` (1080×1920 — 25 quái, vòng nhịp gọn)
5. `05_Gameplay_Horde_BothTowers_9x19_5.png` (1080×2340 — 25 quái, trọn 2 tháp)
6. `06_Gameplay_Horde_BothTowers_9x20.png` (1080×2400 — 25 quái, trọn 2 tháp)
7. `07_Good_Plus1Chain_9x16.png` (1080×1920)
8. `08_Great_Plus2Chain_9x16.png` (1080×1920)
9. `09_Miss_Minus3Chain_Overheat_9x16.png` (1080×1920)
10. `10_ShieldBreak_Great_9x16.png` (1080×1920)
11. `11_Explosive_ChainReaction_9x16.png` (1080×1920)
12. `12_Ultimate_ExplosionCore_9x16.png` (1080×1920 — lõi nổ + tia + sét)
13. `13_Ultimate_Shockwave_Aftermath_9x16.png` (1080×1920 — sóng elip kép + khói + tàn lửa)
14. `14_StoneEnemies_Separation_9x16.png` (1080×1920 — quái đá viền tối + bóng đậm + lõi ngực cam)
15. `15_Enemies_Climbing_WallHit_9x16.png` (1080×1920 — quái leo + tia lửa + `-65 THÀNH!`)
16. `16_Wall_LowHP_Warning_9x16.png` (1080×1920 — `1335/5000`, cảnh báo HP thành thấp)
17. `17_Upgrade_3Cards_9x16.png` (1080×1920 — đủ vàng)
18. `17b_Upgrade_3Cards_LowGold_9x16.png` (1080×1920 — thiếu vàng)
19. `18_Boss_Appear_FullBody_9x16.png` (1080×1920 — hiện rõ thân rồng, chưa telegraph)
20. `19_Boss_Telegraph_Weakpoint_9x16.png` (1080×1920 — vùng đỏ đập thành tách trên cổng + điểm yếu ngực gọn)
21. `20_Boss_Stunned_3Great_9x16.png` (1080×1920 — rõ thân rồng + 3 sao quay + `CHOÁNG 1,9s`)
22. `21_Pause_9x19_5.png` (1080×2340)
23. `22_Settings_9x19_5.png` (1080×2340)
24. `23_Victory_9x19_5.png` (1080×2340)
25. `24_Defeat_9x19_5.png` (1080×2340)

### 2 video MP4 (kiểm chứng bằng `ffprobe`, đúng chiều, 30 FPS)
- **Video chính liên tục không cắt:** `Game2_Vong6_Gameplay_RealPlay_30fps_9x16.mp4` — `74,07s` (`2.222` frame), `720×1280`, `30 FPS`, `21,06 MB` (Sảnh → CHƠI → Đợt 1 → Nâng cấp 1 → Đợt 2 → Nâng cấp 2 → Đợt 3 → Đợt 4 → Đợt 5).
- **Video Boss bổ sung riêng:** `Game2_Vong6_Boss_Supplemental_30fps_9x16.mp4` — `19,00s` (`570` frame), `720×1280`, `30 FPS`, `5,39 MB` (Boss Đợt 6 → telegraph → 3 Great choáng → hạ Boss Victory).

## 7. Rủi ro còn lại & điểm cần người dùng quyết định
- Chưa đo FPS/P95 trên thiết bị Android yếu thật (đúng phạm vi vòng 6 không build APK/AAB).
- Chưa có PlayMode test suite chính thức trong Unity Test Runner.
- Sprite `wall_damaged` vẫn nằm trong repo chưa dùng (do thiếu phần chân tường dưới); người dùng quyết định có vẽ lại hay giữ cách đổi sắc trên `bg_wall_front`.
- Trong ảnh tĩnh `20_Boss_Stunned_3Great_9x16.png`, số sát thương `900` và tia nổ chạm nhẹ vào vòng nhịp trên ngực Boss ngay frame đòn thứ 3 (chỉ thoáng qua trong gameplay thật).
- Video chính kết thúc ở Đợt 5 (`74,07s`) nên Boss được tách thành video bổ sung riêng `19,00s` thay vì kéo video chính lên ~2,5 phút.

Chờ người dùng duyệt; chưa merge main; chưa build APK.
