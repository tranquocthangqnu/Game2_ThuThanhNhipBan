# BÁO CÁO NGHIỆM THU NGUYÊN MẪU — GAME 2 THỦ THÀNH NHỊP BẮN (VÒNG 3)

## 1. Thông tin dự án & Git
- **Đường dẫn project:** `D:\Projects\Game2_ThuThanhNhipBan` (tạo mới độc lập, **không đụng SquadZero**)
- **Phiên bản Unity:** `6000.7.0f1` (Unity 6.7 LTS), template **URP 2D offline**
- **Nền tảng cấu hình:** Android dọc (`9:16`, hỗ trợ `9:19.5` & `9:20` bằng `FitCameraToAspect` + `SafeAreaFitter`). **Không build APK/AAB**.
- **GitHub repo riêng:** https://github.com/tranquocthangqnu/Game2_ThuThanhNhipBan
- **Branch làm việc:** `feat/game2-prototype-v1` (chỉ push branch này, **không merge `main`**, **không push SquadZero**)
- **Nền commit trước:** `a86a6075e446a675b9694adc4b423b7935925b1a`

## 2. Các hạng mục đã hoàn thiện ở Vòng 3
*(Khóa nguyên Core Great/Good/Miss, 6 đợt, tháp, SaveService, 12/12 tests, sprite/atlas, Safe Area 9:16/9:19.5/9:20)*
1. **Boss Rồng Tối (`13_Boss_Weakpoint.png`):**
   - Đặt scale Boss `1.70f` (`1.6–1.8×`) giữa sân.
   - Thu gọn `WeakpointOverlay` từ `0.58f` xuống **`0.20–0.24f`** đúng trên ngực Boss — thấy trọn sừng, hàm, giáp, vuốt rồng, **không còn vòng đỏ khổng lồ che sân**.
   - Chuyển `TelegraphHalo` xuống **mặt đất dưới chân Boss** dạng elip mảnh `(1.32 × 0.42)`.
2. **Bản đồ Chương 1 (`04_Chapter_Map.png`):**
   - Thay đường zigzag thẳng màu trắng bằng **đường cong Bezier dạng đá bước chân vàng/cát tự nhiên** nối 10 huy hiệu màn, màn 1 hiện **3 sao vàng đã lưu từ `SaveService` (`Tổng sao: 3 / 30`)**, màn 10 có huy hiệu Boss Rồng.
3. **Mật độ Đợt 1 & Quái leo thành (`05_Wave1_Instant.png`, `11_Enemies_Climbing_Wall.png`):**
   - Đợt 1 spawn ngay cụm **4 quái** rải đều đầu sân (`< 0.5s`).
   - Thêm badge tròn đỏ + dấu `!` vàng trên quái leo thành + nháy đỏ đỉnh thành.
4. **Nút bấm & Tạm dừng (`14_Pause.png`, toàn bộ UI):**
   - Nâng cấp `CreateBeveledPillSprite` sang viền kim loại đậm + ánh bóng specular trên đỉnh nút (`Chơi lại`, `Cài đặt`, `Mua`, `Nâng cấp`, `Sửa thành`, `Về sảnh`).
   - Tăng tương phản nền `PauseScreen` (`0.90f`) kèm viền vàng nổi bật.

## 3. Kết quả kiểm thử (EditMode)
- **Tổng:** `12` | **Đạt:** `12` | **Lỗi:** `0` (`Docs/test_results_editmode.xml`) — **100% PASSED**.

## 4. Hiệu năng đo sạch (KHÔNG ghi PNG đĩa)
- **Phiên `CLEAN_PERF` (4s giao tranh dày: 20 quái hỗn hợp + 2 tháp Lv.3 + Hero auto-shoot):**
  - **FPS trung bình:** `54.2 FPS`
  - **P95 frame time:** `28.71 ms` (`Avg 18.45 ms`)
  - **Peak thực thể đo được:** `MaxE = 20` | `MaxB = 4` | `MaxFX = 5`

## 5. Bằng chứng hình ảnh & video (`Docs/Evidence/`)
- **18 ảnh PNG** (`01_Lobby.png` → `16_Defeat.png` + `17_Aspect_9_19_5.png` Sảnh + `18_Aspect_9_20.png` Trận).
- **Video liên tục không cắt:** `Docs/Evidence/Game2_Gameplay_Uncut.mp4` (**~96.9 giây**, `< 50 MB`, 698 frame gốc).
- Dừng tại đây chờ Muse xem ảnh/video chấm điểm Vòng 3.
