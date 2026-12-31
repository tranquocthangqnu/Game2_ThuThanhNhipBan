# BÁO CÁO NGHIỆM THU NGUYÊN MẪU — GAME 2 THỦ THÀNH NHỊP BẮN (VÒNG 4 CHỐT)

## 1. Thông tin dự án & Git
- **Đường dẫn project:** `D:\Projects\Game2_ThuThanhNhipBan` (độc lập, **không đụng SquadZero**)
- **Phiên bản Unity:** `6000.7.0f1` (Unity 6.7 LTS), template **URP 2D offline**
- **Nền tảng cấu hình:** Android dọc (`9:16`, hỗ trợ `9:19.5` & `9:20` bằng `FitCameraToAspect` + `SafeAreaFitter`). **Không build APK/AAB**.
- **GitHub repo riêng:** https://github.com/tranquocthangqnu/Game2_ThuThanhNhipBan
- **Branch làm việc:** `feat/game2-prototype-v1` (chỉ push branch này, **không merge `main`**, **không push SquadZero**)
- **Nền commit trước:** `6fd986854dbe305af9dec1f7cd6d04eadeca36c8`

## 2. Các hạng mục hoàn thiện ở Vòng 4 CHỐT
*(Khóa nguyên Core Great/Good/Miss, 6 đợt, tháp, SaveService, 12/12 tests, sprite/atlas, Boss 1.70× + điểm yếu ngực, Safe Area 9:16/9:19.5/9:20)*
1. **Quái leo thành sạch sẽ (`11_Enemies_Climbing_Wall.png`):** Tắt hoàn toàn băng đỏ ngang che quái; đưa dấu **`!`** đỏ/vàng viền đen nổi bật lên ngay trên đầu từng quái leo thành.
2. **Đọc nhịp & phản hồi chiến đấu (`06b_Miss.png`, `09_Shield_Break.png`, `10_Explosive_Chain.png`):**
   - Bổ sung ảnh **`06b_Miss.png`** thể hiện rõ chữ **`MISS`** trên vòng nhịp tương phản cao và chuỗi giảm (`Chuỗi x9`).
   - Phóng to chữ `GREAT`/`GOOD`/`MISS` ngay trên vòng nhịp; số sát thương viền đen đậm (`fontSize 5.4f`, gộp sát thương rõ nét `601`, `350`, `98`).
   - Thêm callout **`VỠ KHIÊN!`** khi phá khiên bằng `GREAT`.
   - **Nổ dây chuyền 3 lớp** (lõi sáng + sóng xung kích + tia mảnh) cho quái nổ.
3. **Bản đồ Chương 1 (`04_Chapter_Map.png`):** Thay toàn bộ huy hiệu `||` ở màn 2–9 bằng **huy hiệu tròn glossy viền kim loại (`CreateMedallionSprite`)** rõ số màn trên đường cong Bezier đá bước chân tự nhiên.
4. **Đồng bộ Modal & Nâng cấp (`12_Between_Wave_Upgrade.png`, `14_Pause.png`, `15_Victory.png`):**
   - Màn Nâng cấp hiển thị rõ **`Vàng trận: 450 • Máu thành: 3500/5000`**, 3 thẻ lớn có icon sprite, nút viền vàng glossy.
   - Đồng bộ khung viền vàng + tiêu đề pill cho `Pause`, `Settings`, `Victory`/`Defeat`.

## 3. Kết quả kiểm thử (EditMode)
- **Tổng:** `12` | **Đạt:** `12` | **Lỗi:** `0` (`Docs/test_results_editmode.xml`) — **100% PASSED**.

## 4. Hiệu năng đo sạch (KHÔNG ghi PNG đĩa)
- **Phiên `CLEAN_PERF` (4s giao tranh dày: 20 quái hỗn hợp + 2 tháp Lv.3 + Hero auto-shoot):**
  - **FPS trung bình:** `56.3 FPS`
  - **P95 frame time:** `16.81 ms` (`Avg 17.77 ms` — gần khóa 60 FPS)
  - **Peak thực thể đo được:** `MaxE = 20` | `MaxB = 3` | `MaxFX = 3`

## 5. Bằng chứng hình ảnh & video (`Docs/Evidence/`)
- **19 ảnh PNG** (`01_Lobby.png` → `16_Defeat.png`, thêm **`06b_Miss.png`**, `17_Aspect_9_19_5.png` Sảnh, `18_Aspect_9_20.png` Trận).
- **Video liên tục không cắt:** `Docs/Evidence/Game2_Gameplay_Uncut.mp4` (**~97.1 giây**, `< 50 MB`, 680 frame gốc).
- Dừng tại đây chờ Muse duyệt chốt Vòng 4.
