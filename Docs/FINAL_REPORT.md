# BÁO CÁO NGHIỆM THU NGUYÊN MẪU — GAME 2 THỦ THÀNH NHỊP BẮN (VÒNG 2)

## 1. Thông tin dự án & Git
- **Đường dẫn project:** `D:\Projects\Game2_ThuThanhNhipBan` (tạo mới độc lập, **không đụng SquadZero**)
- **Phiên bản Unity:** `6000.7.0f1` (Unity 6.7 LTS), template **URP 2D offline**
- **Nền tảng cấu hình:** Android dọc (`9:16`, hỗ trợ `9:19.5` & `9:20` bằng `FitCameraToAspect` + `SafeAreaFitter`). **Không build APK/AAB**.
- **GitHub repo riêng:** https://github.com/tranquocthangqnu/Game2_ThuThanhNhipBan
- **Branch làm việc:** `feat/game2-prototype-v1` (chỉ push branch này, **không merge `main`**, **không push SquadZero**)
- **Nền commit trước:** `d914c3c432fcf98134a99addb554233aed743f03`

## 2. Các hạng mục đã sửa & hoàn thiện ở Vòng 2
*(Khóa nguyên Core Great/Good/Miss, 6 đợt, tháp, SaveService, 12/12 tests, sprite/atlas)*
1. **Camera & Safe Area (`9:16`, `9:19.5`, `9:20`):**
   - Thêm `Game2Battlefield.FitCameraToAspect()` và dời 2 ô tháp vào `x = ±2.55f`. Kiểm tra trực quan `17_Aspect_9_19_5.png` (Sảnh) & `18_Aspect_9_20.png` (Trận): **cả 2 tháp súng và 2 tháp canh đều nằm gọn trong khung, không bị cắt**.
2. **Hero / Quái / Boss / Nhịp:**
   - Giảm Hero `-14%` (`0.96f → 0.82f`), không che tháp.
   - Tăng nhịp xuất hiện quái dày hơn (`0.42–0.85s`, tối đa `30` sống). Bóng chân quái đậm/rộng hơn, đồng bộ tốc độ animation theo `moveSpeed` kèm độ nhún nhẹ chống trượt chân, thêm cảnh báo `!` đỏ khi leo thành và nháy đỏ đỉnh thành khi bị đánh.
   - Phóng **Boss Rồng Tối** lên `1.85f` (~1.95×) giữa sân kèm vòng điểm yếu phát sáng và halo cảnh báo đỏ.
   - Thu nhỏ `GREAT`/`GOOD`/`MISS` (`0.34f`/`0.28f`) đặt ngay phía trên vòng nhịp; giảm độ đục vòng nhịp để không che quái.
3. **Nâng cấp UI bằng sprite & khung vát 9-slice (`Game2UIController.cs`):**
   - Thay thanh máu thành/boss/chuỗi phẳng bằng khung sprite `ui_bar_wall` & `ui_bar_chain`.
   - Thay nút phẳng bằng sprite vát góc bo tròn có viền & gradient (`CreateBeveledPillSprite`).
   - **Sảnh (`01_Lobby.png`):** Thêm nền pill đậm rõ cho nhãn `CHƯƠNG MAP`, `QUÀ NGÀY`, `SỰ KIỆN (Khóa)`, `XẾP HẠNG (Khóa)`, `CHƯƠNG 1 • ĐỢT 1–6`.
   - **Bản đồ Chương 1 (`04_Chapter_Map.png`):** Vẽ đường nối giữa 10 màn, thay ô vuông trống bằng huy hiệu tròn, biểu tượng `boss_dragon` màn 10, thanh tiến trình `1/10 màn`, độ khó, tổng sao.
   - **Nâng cấp giữa đợt (`12_Between_Wave_Upgrade.png`):** 3 thẻ lớn có icon sprite rõ ràng (`wall_full`, `fx_chain_flame`, `ui_btn_ultimate`), chữ lớn, nút mua/sửa/xây tháp rõ giá.
   - **Thắng (`15_Victory.png`):** Đi qua `FinishVictory()` thật — hiển thị **3 sao vàng tô đầy**, icon thưởng (Xanh, Kim cương, Rương), `+300 Xanh +30 Kim cương`.
   - **Thua (`16_Defeat.png`):** Bổ sung nút **`Nâng cấp Súng & Tháp`** nổi bật bên cạnh `Chơi lại` / `Về sảnh`.
4. **Sửa bằng chứng chụp đúng nội dung:**
   - `09_Shield_Break.png`: Chụp đúng khoảnh khắc phá khiên xanh bằng `GREAT` (`fx_shield_break` giữa sân, Đợt 3 đang diễn ra).
   - `12_Between_Wave_Upgrade.png`: Chụp đúng màn hình Nâng cấp giữa đợt (3 thẻ lớn có icon, sửa thành + nâng/xây tháp đủ vàng).
   - `15_Victory.png`: Chụp đúng màn hình Thắng qua `FinishVictory()` có 3 sao vàng và phần thưởng thật.

## 3. Kết quả kiểm thử (EditMode)
- **Tổng:** `12` | **Đạt:** `12` | **Lỗi:** `0` (`Docs/test_results_editmode.xml`) — **100% PASSED**.

## 4. Hiệu năng đo sạch (KHÔNG ghi PNG đĩa)
- **Phiên `CLEAN_PERF` (4s giao tranh dày: 18+ quái hỗn hợp + 2 tháp Lv.3 + Hero auto-shoot):**
  - **FPS trung bình:** `52.7 FPS`
  - **P95 frame time:** `26.09 ms` (Avg `18.97 ms`)
  - **Peak thực thể đo được:** `MaxE = 19` | `MaxB = 7` | `MaxFX = 11`

## 5. Bằng chứng hình ảnh & video (`Docs/Evidence/`)
- **18 ảnh PNG** (đầy đủ `01_Lobby.png` → `16_Defeat.png` + `17_Aspect_9_19_5.png` Sảnh + `18_Aspect_9_20.png` Trận).
- **Video liên tục không cắt:** `Docs/Evidence/Game2_Gameplay_Uncut.mp4` (**96.13 giây**, **17.56 MB**, `libx264`, `< 50 MB`, 641 frame gốc).

## 6. Ghi chú trung thực còn lại
- Trong `13_Boss_Weakpoint.png`, vòng điểm yếu đỏ (`WeakpointOverlay`) thừa hưởng scale `1.85f` của Boss nên hơi lớn che mặt rồng — nếu Muse yêu cầu Vòng 3 có thể hạ `WeakpointOverlay` từ `0.58f` xuống `0.28f` cho gọn mắt hơn.
- Vẫn cần đo FPS/P95 trên thiết bị Android yếu thật khi build APK sau này.
- Các mục ngoài phạm vi nguyên mẫu (online, BXH, cửa hàng tiền thật, gacha, quảng cáo, màn 2–10, đổi súng, Tháp Băng/Sét) giữ trạng thái khóa mờ rõ điều kiện mở.
- Dừng tại đây chờ Muse xem ảnh/video chấm điểm Vòng 2.
