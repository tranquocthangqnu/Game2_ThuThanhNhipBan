# BÁO CÁO NGHIỆM THU NGUYÊN MẪU — GAME 2 THỦ THÀNH NHỊP BẮN (V2)

## 1. Thông tin dự án & Git
- **Đường dẫn project:** `D:\Projects\Game2_ThuThanhNhipBan` (tạo mới độc lập, **không đụng SquadZero**)
- **Phiên bản Unity:** `6000.7.0f1` (Unity 6.7 LTS), template **URP 2D offline** (`com.unity.template.2d-cross-platform-8.0.4.tgz`)
- **Nền tảng cấu hình:** Android dọc (`9:16`, hỗ trợ `9:19.5` & `9:20` bằng `SafeAreaFitter`). **Chưa build APK/AAB** theo đúng yêu cầu.
- **GitHub repo riêng:** `https://github.com/tranquocthangqnu/Game2_ThuThanhNhipBan`
- **Branch làm việc:** `feat/game2-prototype-v1` (chỉ push branch này, **không merge `main`**, **không push SquadZero**)

## 2. File chính đã tạo
- **Xử lý sprite & báo cáo:** `Tools/process_sprites.py`, `Docs/SPRITE_REPORT.md`, `Docs/sprite_manifest.json`, `Docs/SpriteChecks/*` (kiểm tra nền sáng/tối cho cả 6 nhóm, 95 PNG đã chuẩn hóa).
- **Atlas & cấu hình:** `Assets/Art/Atlases/{UIAtlas,GameplayAtlas,FXAtlas}.spriteatlas`, `Assets/Resources/Config/game2_config.json`, `Assets/Resources/Game2SpriteCatalog.asset`.
- **Core C# (`Assets/Scripts/Core/`):**
  - `GameConfigData.cs` (số liệu đúng Mục 14.2)
  - `RhythmJudge.cs` (thời gian thực độc lập FPS, Great ≤90ms, Good 91–210ms, Miss >210ms, input buffer 45ms, chống spam 1 phát/chu kỳ, quá nhiệt 0.4s)
  - `ChainSystem.cs` (Miss trừ 3 chuỗi, 3 Miss liên tiếp hạ 1 bậc mốc, mốc 10/25/50/100 có thời hạn, mốc 10 không tăng tốc vòng nhịp, Ultimate tiêu 50 chuỗi / 40 khi nâng cấp)
  - `CombatRules.cs` (khiên chỉ Great phá, giáp giảm 35% sát thương tháp, quái nổ chỉ Great giết nổ dây chuyền, Boss điểm yếu x2 Great & 3 Great choáng 2s)
  - `SaveService.cs` (JSON cục bộ, tự đổi file hỏng sang `.bak` và tạo mới an toàn)
- **Gameplay & 2.5D (`Assets/Scripts/Gameplay/`):**
  - `Game2Battlefield.cs` (cảnh 2.5D nhiều lớp, mặt thành kín hoàn toàn, hero giữa thành, 2 ô tháp cố định, quái đi sân đá rồi leo mặt thành, pool quái/đạn/FX/popup sát thương gộp)
  - `Game2GameManager.cs` (6 đợt quái, đợt 1 ra ngay <1s, tự chọn mục tiêu, tháp tự bắn độc lập, nghỉ nâng cấp 8s giữa đợt, nâng cấp ngoài trận, theo dõi FPS/P95)
  - `Game2UIController.cs` (đầy đủ 8 màn hình tiếng Việt sắc nét bằng `ScreenSpaceCamera` + `SafeAreaFitter`, không `x2`, không 4 nút kỹ năng phụ, không tiền ngoài trận trong HUD trận)
  - `VietnameseFontHelper.cs`, `ProceduralAudioService.cs` (âm tổng hợp gốc giới hạn 6 giọng đồng thời), `SafeAreaFitter.cs`, `Game2CaptureBootstrap.cs` (`#if UNITY_EDITOR` RenderTexture capturer)
- **Editor Tools (`Assets/Editor/`):** `Game2AssetSetup.cs`, `Game2SceneBuilder.cs`, `Game2EvidenceCapturer.cs`.
- **Scene:** `Assets/Scenes/Main.unity` (sử dụng `InputSystemUIInputModule`).
- **Kiểm thử (`Assets/Tests/EditMode/`):** `Game2CoreTests.cs` + kết quả `Docs/test_results_editmode.xml`.

## 3. Kết quả kiểm thử (EditMode)
- **Tổng:** `12` | **Đạt:** `12` | **Lỗi:** `0` (`Docs/test_results_editmode.xml`)
  - `RhythmJudge_Grades_Exact_Milliseconds` ✅
  - `RhythmJudge_AntiSpam_OneShotPerCycle` ✅
  - `Chain_Miss_SubtractsThree_NotThirtyPercent` ✅
  - `Chain_ThreeConsecutiveMisses_DemotesTier_WithoutWipingChain` ✅
  - `Chain_Milestones_Expire_And_Milestone10_DoesNotSpeedUpCycle` ✅
  - `Chain_Ultimate_ConsumesFifty_OrBlockedIfLower` ✅
  - `ShieldEnemy_OnlyGreatBreaksShield` ✅
  - `ExplosiveEnemy_OnlyGreatKillTriggersChainExplosion` ✅
  - `BossWeakpoint_ThreeGreatHits_TriggerStun` ✅
  - `Gold_BuyTower_ExactChecks` ✅
  - `WinLoss_Conditions` ✅
  - `SaveService_RoundTrip_And_CorruptRecovery` ✅

## 4. Số liệu hiệu năng đo thực tế (trong phiên capture GPU)
- **Lần đo 1 (không bật UI TMP):** `FPS = 60.0`, `P95 = 16.60 ms`, `MaxE = 10`, `MaxB = 74`, `MaxFX = 25`
- **Lần đo 2 (đầy đủ UI 8 màn hình + ghi 693 PNG đồng thời trên Editor):** `FPS = 49.4`, `P95 = 87.53 ms` (do chi phí `ReadPixels` + ghi đĩa PNG mỗi 125ms ngay trên main thread; chưa đo trên thiết bị Android thật). `MaxE = 10`, `MaxB = 7`, `MaxFX = 12`.
- **Giới hạn pool:** Quái sống tối đa `30`, đạn `120`, FX `25`, popup sát thương gộp `16`.

## 5. Bằng chứng hình ảnh & video (`Docs/Evidence/`)
- Đã chụp đủ **16 ảnh 720×1280** + **2 ảnh kiểm tra tỉ lệ màn hình** (`17_Aspect_9_19_5.png`, `18_Aspect_9_20.png`).
- **Video liên tục không cắt:** `Docs/Evidence/Game2_Gameplay_Uncut.mp4` (~96 giây, `libx264`, `< 50 MB`).
- **Ghi chú trung thực khi xem lại ảnh chụp tự động:**
  1. `09_Shield_Break.png` chụp đúng lúc Đợt 1 vừa tự clear nên hiển thị màn hình **Nâng cấp giữa đợt** thực tế (`NÂNG CẤP GIỮA ĐỢT`, 3 thẻ nâng cấp, sửa thành mờ vì máu đầy, nâng tháp súng máy / xây tháp pháo, đếm ngược `04s`, nút `Bắt đầu`).
  2. `12_Between_Wave_Upgrade.png` chụp sau khi đếm ngược tự chuyển sang Đợt 3 (trận đấu đang diễn ra, chữ `GREAT`, `Chuỗi x44`).
  3. `15_Victory.png` do script test nhảy thẳng `SetScreen(Victory)` không gọi `FinishVictory()` nên hiển thị 0 sao / `+0 Xanh` (logic cộng sao/thưởng thật nằm trong `FinishVictory()`).

## 6. Mục chưa làm / khóa mờ đúng phạm vi nguyên mẫu
- Online, đăng nhập, lưu đám mây, bảng xếp hạng thật, cửa hàng tiền thật, gacha, quảng cáo thật, battle pass.
- Các màn 2–10 trong Bản đồ chương, đổi súng, Tháp Băng (mở Lv.15), Tháp Sét (mở Lv.20), Nhiệm vụ, Cửa hàng, Sự kiện, Xếp hạng đều **khóa mờ rõ điều kiện mở**.
- Âm thanh hiện dùng **âm tổng hợp gốc (`ProceduralAudioService`)**, chưa có file SFX/nhạc thu âm ngoài.
- Chưa chơi thử tay trên điện thoại Android thật / chưa build APK-AAB.

## 7. Tự chấm (CHỜ MUSE XEM ẢNH/VIDEO CHẤM — không tự duyệt đạt)
| Hạng mục | Tự đánh giá | Ghi chú |
|---|---|---|
| Hình ảnh 2.5D & mặt thành kín | Tốt | Bám sát ảnh mẫu, thành kín hoàn toàn, hero nổi bật, crystal gọn hai bên |
| 8 màn hình UI & tiếng Việt | Tốt | Hiển thị đầy đủ dấu tiếng Việt, nút lớn dễ đọc, vừa vặn 9:16 / 9:19.5 / 9:20 |
| Cơ chế nhịp / chuỗi / quái / tháp | Đạt test đơn vị | 12/12 EditMode tests pass |
| Hiệu năng | Chưa chốt máy thật | 60 FPS trên Editor khi không ghi đĩa PNG; cần đo thêm trên máy Android yếu |
| Bằng chứng ảnh/video | Cần lưu ý thứ tự 09/12 & sao ở 15 | Đã ghi rõ ở Mục 5; dừng chờ Muse xem chấm |
