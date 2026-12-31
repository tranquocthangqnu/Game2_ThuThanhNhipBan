# BÁO CÁO GAME 2 — VÒNG 5 (SỬA LỖI SAFE AREA, NHỊP, VFX, MODAL, NÂNG CẤP 3 THẺ & TELEGRAPH)

## 1. Dự án, branch và commit
- Project: `D:\Projects\Game2_ThuThanhNhipBan` (độc lập, không đụng SquadZero)
- Repo: `https://github.com/tranquocthangqnu/Game2_ThuThanhNhipBan`
- Branch: `feat/game2-prototype-v1` (không merge `main`, không build APK)
- Commit bắt đầu vòng 5: `3300e80` (`3300e806888160508f17c0066138e8da2c0383d9`)
- Commit kết thúc: cập nhật ngay sau khi commit/push trong tin nhắn phản hồi.

## 2. Kết quả kiểm kê trước khi sửa
- Khớp hoàn toàn: đường dẫn project `D:\Projects\Game2_ThuThanhNhipBan`, branch `feat/game2-prototype-v1`, HEAD `3300e80`, cây làm việc sạch, Unity `6000.7.0f1`, URP 2D (`Assets/Settings/UniversalRP.asset`, `Renderer2D.asset`), scene chính `Assets/Scenes/Main.unity`.
- Gói tài liệu Vòng 5 đủ 3 ảnh mẫu (`ANH_MAU_GAME2_THANH_HOAN_CHINH.webp`, `ANH_MAU_GAME2_THANH_KIN_QUAI_LEO.webp`, `ANH_MAU_SANH_GAME2.webp`) và `PROMPT_ANTI_GAME2_VONG5.md`.
- Điểm khác/phát hiện khi kiểm kê & kiểm tra ảnh:
  - `CanvasScaler.matchWidthOrHeight` trước đó là `0.5f`; đổi sang `0.0f` (Match Width 1080) để nhất quán lề ngang trên 9:16, 9:19.5, 9:20.
  - Sprite `wall_damaged` thực tế thiếu phần chân thành phía dưới (chỉ còn phần đỉnh tường), gây hở nền xanh khi HP thành < 50% (phát hiện ở lần chụp Vòng 5 đầu). Vòng 5 khóa luôn `bg_wall_front` kín hoàn toàn ở mặt dưới và thể hiện hư hại bằng đổi sắc/tối nhẹ.
  - Các thanh `Image.Type.Filled` (`_wallHpFill`, `_bossHpFill`, `_chainFill`, `_rhythmOverheatBarFill`) trước đó chưa gắn `sprite` nên hiển thị nguyên khối đầy ở chuỗi x0/máu thấp; đã gắn sprite trắng `2x2` riêng.
  - 95 sprite hiện có trong `Assets/Art/Sprites` + 3 atlas (`UIAtlas`, `GameplayAtlas`, `FXAtlas`) giữ nguyên, không xóa asset, không cài package mới, không làm model 3D.

## 3. Các nhóm lỗi vòng 4 đã sửa
1. **Safe area & bố cục hai tháp (`9:16`, `9:19.5`, `9:20`):**
   - `FitCameraToAspect`: `Mathf.Max(8.25f, 4.65f / Mathf.Max(0.35f, aspect))` giữ vùng X luôn `[-4.65, +4.65]`.
   - Hai ô tháp cố định tại `(-2.45, 3.42)` và `(2.45, 3.42)` kèm bệ đá; tường thành `9.35 × 4.18` nằm gọn trong khung, không cắt nóc tháp ở cả 3 tỉ lệ.
   - Bổ sung dải sương chuyển tiếp `SkyMountainBlend` che đường cắt ngang giữa núi và bầu trời; thêm lớp sân đá lật dọc `BG_Courtyard_Ext` nối liền đáy cho tỉ lệ dài 9:19.5 và 9:20.
2. **Vòng nhịp, Great/Good/Miss & quá nhiệt:**
   - Vòng nhịp thế giới đa lớp (`TargetRhythmRingRig`, sortingOrder 44..49): đĩa tối tách nền, vòng Good xanh ngọc, vòng Great vàng + tâm ngắm, vòng ngoài co theo nhịp, luôn hiển thị trong mọi frame trận đang chạy (kể cả sau Ultimate) và ẩn khi Pause/Nâng cấp/Thắng/Thua.
   - Chữ `GREAT`/`GOOD`/`MISS` kèm `+2 CHUỖI`/`+1 CHUỖI`/`-3 CHUỖI` đặt **phía trên** banner (không chạm vòng nhịp), cộng badge delta inline cạnh `Chuỗi xN`.
   - Miss kích hoạt quá nhiệt `0.4s` qua `RhythmJudge.TriggerOverheat` + thanh hồi quá nhiệt ngay dưới vòng nhịp thế giới (`QUÁ NHIỆT!`) + phủ radial đỏ và nhãn `QUÁ NHIỆT 0,Xs` trên nút `NHỊP` + khói nhiệt tại nòng súng Hero.
   - `VỠ KHIÊN!` nâng cao `yOffset = 2.75f` tách hẳn khỏi `GREAT`/`+2 CHUỖI`; đòn bị khiên chặn hiện `CHẶN!`.
3. **Ultimate & hiệu ứng nổ nhiều lớp:**
   - Pool `ParticleUnit` riêng (`64` hạt ≤ `150` trần), tái sử dụng hoàn toàn bằng pooling, thêm `SpawnBeam`, `SpawnLayeredBlast` (lõi sáng ngắn + `fx_explosion` + vòng xung kích + tia lửa + khói mờ), `SpawnChainArc` cho quái nổ dây chuyền và chuỗi Ultimate 3 pha (tia tụ năng lượng từ Hero → lõi nổ/2 vòng xung kích/20 tia/sét → tàn dư khói).
4. **Pause & modal đồng bộ:**
   - Dừng thật khi `Pause`/`Victory`/`Defeat`/`Settings (từ trận)`: ngừng tick `_battleRealtime`, quái, vòng nhịp và FX; đã xác thực `PAUSE_FREEZE_VERIFIED=TRUE (dt=0.0000, dy=0.0000)`.
   - Đồng bộ khung xanh đậm + viền vàng kép + tiêu đề pill + nút glossy tương phản cao cho `Pause`, `Settings` (nút `BẬT`/`TẮT`, `Thấp`/`Cao`, tay nắm vàng slider độ trễ `-100..+100ms`, nút `-10`/`+10`, nút `X`), `Victory` và `Defeat` (đều hiển thị thật `Great | Good | Miss`, `Chuỗi cao nhất`, đợt đạt được).
5. **Nâng cấp giữa đợt: đúng 3 thẻ lớn:**
   - Xóa hoàn toàn 3 nút nhỏ sửa/tháp ở hàng dưới; chuyển sang đúng 3 thẻ lớn qua `Game2.Core.UpgradeOfferRules.BuildThreeOffers` phủ đủ 3 trụ: **Nhân vật/Súng/Chuỗi**, **Tháp phòng thủ**, **Thành/HP**.
   - Mỗi thẻ có biểu tượng, tên, cấp/lượt còn lại, tác dụng bằng số, giá vàng, nút mua; thiếu vàng thì thẻ làm mờ rõ nhưng vẫn đọc được giá và tác dụng.
6. **Quái leo, HP thành & boss telegraph:**
   - Quái leo mặt thành có vòng sáng hổ phách/đỏ tách khỏi đá xám, bóng tiếp xúc đậm hơn và dấu `!` đỏ-vàng nổi trên đầu.
   - Luôn giữ mặt thành kín dưới (`bg_wall_front`); cảnh báo HP thành cục bộ ngay trên thanh HP (`⚠ THÀNH NGUY HIỂM!` + viền đỏ nhấp nháy) và callout `-65 THÀNH!` tại vị trí va chạm.
   - Thanh HP Boss tách biệt rõ dưới thanh HP thành kèm dải phụ `ĐIỂM YẾU: ○ ○ ○ (x/3 Great → Choáng)` / `⚠ SẮP ĐẬP THÀNH!` / `⚡ BOSS ĐANG CHOÁNG!`. Boss có vòng đỏ dưới chân, thanh đếm `⚠ ĐÒN ĐẬP THÀNH!`, điểm yếu ngực phát sáng và trạng thái choáng `⚡ CHOÁNG 1,9s` sau 3 Great (đã dọn callout `ĐIỂM YẾU` trùng).
7. **Sảnh, Bản đồ chương, Nhân vật & Súng, Tháp & Thành:**
   - Giữ bố cục sảnh mẫu; thêm lớp xích + ổ khóa cho mục khóa (`SỰ KIỆN`, `XẾP HẠNG`, `Nhiệm vụ`, `Cửa hàng`, `Đổi súng` — dời ổ khóa sang mép phải để không che chữ).
   - Bản đồ chương: huy hiệu số `1` xanh-vàng rõ nét, đá bước chân Bezier viền đậm hơn, số `2..9` rõ trên nền xanh-đá, chữ footer tăng cỡ và độ tương phản, `BOSS 10` nằm gọn phía trên footer.

## 4. File chính đã thay đổi
- `Assets/Scripts/Core/RhythmJudge.cs` — thêm `GetOverheatProgress01` và `TriggerOverheat` (giữ nguyên cửa sổ 90/210ms và 0.4s quá nhiệt).
- `Assets/Scripts/Core/UpgradeOfferRules.cs` *(mới)* — logic chọn đúng 3 thẻ nâng cấp giữa đợt phủ đủ 3 trụ Hero/Tower/Wall.
- `Assets/Scripts/Gameplay/Game2Entities.cs` — thêm `ParticleUnit`, `ClimbHalo`, node telegraph/stun cho Boss và `Pedestal` cho ô tháp.
- `Assets/Scripts/Gameplay/Game2Battlefield.cs` — safe area 3 tỉ lệ, nền liền mạch, khóa thành kín dưới, vòng nhịp đa lớp + thanh quá nhiệt thế giới, VFX pooling nhiều lớp/Ultimate 3 pha, `ClearCalloutsContaining`.
- `Assets/Scripts/Gameplay/Game2GameManager.cs` — đóng băng thật khi Pause, `TriggerDeterministicTap`, chu kỳ Boss telegraph/stun, callout va chạm thành, handler mua 3 thẻ.
- `Assets/Scripts/Gameplay/Game2UIController.cs` — `matchWidthOrHeight=0`, sprite `2x2` cho các thanh `Filled`, xích khóa, 3 thẻ nâng cấp lớn, Ultimate không bị mờ quá mức, HUD HP thành/Boss/quá nhiệt, modal đồng bộ, slider Settings có tay nắm vàng.
- `Assets/Scripts/Gameplay/Game2CaptureBootstrap.cs` — harness chụp 26 ảnh độ phân giải cao vào `Docs/Evidence/Vong5/`, kiểm chứng `PAUSE_FREEZE_VERIFIED`, benchmark `CLEAN_PERF` và ghi khung video 12 FPS.
- `Assets/Tests/EditMode/Game2CoreTests.cs` — thêm 3 unit test (quá nhiệt 400ms, 3 thẻ nâng cấp, offset xác định Good/Great/Miss).
- Asset ngoài: không thêm asset bên ngoài.

## 5. Kết quả kiểm thử & hiệu năng
- **EditMode tests:** `15/15` đạt, `0` fail (`Docs/test_results_editmode.xml`).
- **PlayMode tests:** chưa có test suite PlayMode riêng trong repo (đã kiểm chứng kịch bản tự động qua `Game2CaptureBootstrap`).
- **Console:** không có lỗi compile, không có lỗi/exception từ code Game2. Còn 1 `ArgumentOutOfRangeException` có sẵn từ trước của Unity Editor (`UnityEditor.Search.SearchDatabase.GetDefaultSearchDatabase`) không thuộc code Game2.
- **Kịch bản xác định qua `RhythmJudge` thật:**
  - `DET_GOOD`: `accepted=True`, `grade=Good`, `deltaMs=140.0`, `chain=7`
  - `DET_GREAT`: `accepted=True`, `grade=Great`, `deltaMs=20.0`, `chain=26`
  - `DET_MISS`: `accepted=True`, `grade=Miss`, `deltaMs=260.0`, `chain=12`, `overheat=True`
  - `PAUSE_FREEZE_VERIFIED=TRUE` (`dt=0.0000`, `dy=0.0000`)
- **Hiệu năng Editor (KHÔNG ghi PNG đĩa — `CLEAN_PERF`, 4s giao tranh 20+ quái + 2 tháp Lv.3):**
  - FPS trung bình: `57.4 FPS` | P95 frame time: `16.73 ms` | Avg: `17.43 ms` *(số đo Unity Editor, không phải điện thoại yếu)*
  - Peak thực thể: `MaxE = 21` | `MaxB = 3` | `MaxFX = 7` | `MaxP = 45` (trong giới hạn `≤ 150` hạt, `≤ 30` quái, `≤ 120` đạn, `≤ 25` FX lớn).
  - Trong toàn phiên chụp video: `MaxE = 21` | `MaxB = 4` | `MaxFX = 11` | `MaxP = 45`.

## 6. Danh sách bằng chứng (`Docs/Evidence/Vong5/`)
1. `01_Lobby_9x16.png` (1080×1920)
2. `02_Lobby_9x19_5.png` (1080×2340)
3. `03_Lobby_9x20.png` (1080×2400)
4. `04_Character_Gun_9x16.png` (1080×1920)
5. `05_Tower_Wall_9x16.png` (1080×1920)
6. `06_Chapter_Map_9x16.png` (1080×1920)
7. `07_Gameplay_Wave1_Rhythm_9x16.png` (1080×1920)
8. `07b_Gameplay_BothTowers_9x16.png` (1080×1920)
9. `08_Gameplay_BothTowers_9x19_5.png` (1080×2340)
10. `09_Gameplay_BothTowers_9x20.png` (1080×2400)
11. `10_Good_Damage_Chain_9x16.png` (1080×1920)
12. `11_Great_Damage_Chain_9x16.png` (1080×1920)
13. `12_Miss_Overheat_9x16.png` (1080×1920)
14. `13_Shield_Break_Great_9x16.png` (1080×1920)
15. `14_Explosive_Chain_9x16.png` (1080×1920)
16. `15_Ultimate_MultiLayer_9x16.png` (1080×1920)
17. `16_Enemies_Climbing_Wall_9x16.png` (1080×1920)
18. `17_Wall_Hit_LowHP_Warning_9x16.png` (1080×1920)
19. `18_Upgrade_3Cards_EnoughGold_9x16.png` (1080×1920)
20. `19_Upgrade_3Cards_LowGold_9x16.png` (1080×1920)
21. `20_Boss_Telegraph_Weakpoint_9x16.png` (1080×1920)
22. `21_Boss_Stunned_3Great_9x16.png` (1080×1920)
23. `22_Pause_9x19_5.png` (1080×2340)
24. `23_Settings_9x19_5.png` (1080×2340)
25. `24_Victory_9x19_5.png` (1080×2340)
26. `25_Defeat_9x19_5.png` (1080×2340)
- Video liên tục không cắt: `Game2_Vong5_Gameplay_Uncut.mp4` (`171` frame @ 12 FPS, `~14.3s`, `3.68 MB`, `720×1280`).

## 7. Rủi ro còn lại & điểm cần người dùng quyết định
- Video `Game2_Vong5_Gameplay_Uncut.mp4` ghi liên tục toàn bộ kịch bản (~14.3s do Unity bị chậm khi readPixels mỗi frame), đủ chuyển động nhưng tốc độ thật trên máy yếu cần test ở vòng build APK.
- Chưa có PlayMode test suite riêng và chưa test trên thiết bị Android thật (đúng phạm vi Vòng 5 không build APK).
- Sprite `wall_damaged` hiện còn trong repo nhưng không dùng trong gameplay vì thiếu phần tường dưới kín; người dùng có thể quyết định vẽ lại sau hoặc giữ cách đổi sắc/hiệu ứng hư hại.
- FPS/P95 hiện là số đo Unity Editor, chưa phải điện thoại yếu.

Chờ người dùng duyệt; chưa merge main; chưa build APK.
