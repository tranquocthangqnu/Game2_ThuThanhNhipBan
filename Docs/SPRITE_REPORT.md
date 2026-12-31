# BÁO CÁO XỬ LÝ SPRITE — GAME 2 THỦ THÀNH NHỊP BẮN

- **Tổng số sprite cuối:** 95
- **Các nhóm đã cắt tách lại:**
  - `ui_09.png` → tách thành 9 sprite riêng (`ui_icon_gold`, `ui_icon_diamond`, `ui_icon_blue`, `ui_bar_wall`, `ui_bar_chain`, `ui_btn_rhythm`, `ui_btn_ultimate`, `ui_card_empty`, `ui_card_locked`).
  - `hero_thap_thanh_01.png` → tách thành `hero_shoot` và `hero_ultimate`.
  - `quai_boss_07.png` → tách thành `enemy_elite` và `boss_dragon`.
  - `quai_boss_08.png` → tách thành `enemy_flying` và `enemy_healer`.
  - `animation_06.png` → tách thành 3 khung bắn Hero (`hero_shoot_02..04`).
  - `animation_21.png` → tách thành 2 khung Boss (`boss_climb_03..04`).
  - `BO_NEN_LOP_THANH_SAN.webp` → cắt theo 3 vạch trắng thành 4 lớp nền riêng (`bg_sky_islands`, `bg_mountains_waterfalls`, `bg_stone_courtyard`, `bg_wall_front`).
  - Loại bỏ mảnh vuốt rời: `quai_boss_09..12.png`, `animation_22..30.png`, mảnh cộng nhỏ `hieu_ung_16.png`.
- **Kiểm tra viền:** Đã xuất ảnh kiểm tra trên cả nền sáng (`#F2F4F8`) và nền tối (`#141824`) trong `Docs/SpriteChecks/`.
- **Pivot:** Hero/Quái/Animation đặt pivot chân `(0.50, 0.08)` với khung kích thước đồng nhất theo từng chuỗi 4 khung; UI/FX/Background đặt `(0.50, 0.50)`.

## Danh sách chi tiết sprite

| Nhóm | Tên sprite | Kích thước | Pivot | Ghi chú |
|---|---|---:|---|---|
| UI | `ui_btn_play` | 413×203 | (0.50, 0.50) | Direct cut |
| UI | `ui_btn_start` | 314×148 | (0.50, 0.50) | Direct cut |
| UI | `ui_btn_continue` | 311×148 | (0.50, 0.50) | Direct cut |
| UI | `ui_btn_exit` | 307×149 | (0.50, 0.50) | Direct cut |
| UI | `ui_btn_pause` | 189×199 | (0.50, 0.50) | Direct cut |
| UI | `ui_btn_settings` | 190×199 | (0.50, 0.50) | Direct cut |
| UI | `ui_btn_back` | 189×199 | (0.50, 0.50) | Direct cut |
| UI | `ui_btn_close` | 187×199 | (0.50, 0.50) | Direct cut |
| UI | `ui_star_on` | 116×115 | (0.50, 0.50) | Direct cut |
| UI | `ui_star_off` | 111×110 | (0.50, 0.50) | Direct cut |
| UI | `ui_chest` | 196×174 | (0.50, 0.50) | Direct cut |
| UI | `ui_trophy` | 192×173 | (0.50, 0.50) | Direct cut |
| UI | `ui_gift` | 170×172 | (0.50, 0.50) | Direct cut |
| UI | `ui_btn_chapter` | 174×177 | (0.50, 0.50) | Direct cut (extra map icon) |
| UI | `ui_nav_quest` | 176×178 | (0.50, 0.50) | Direct cut |
| UI | `ui_nav_shop` | 174×176 | (0.50, 0.50) | Direct cut |
| UI | `ui_nav_character` | 174×181 | (0.50, 0.50) | Direct cut |
| UI | `ui_nav_gun` | 174×177 | (0.50, 0.50) | Direct cut |
| UI | `ui_nav_tower` | 177×178 | (0.50, 0.50) | Direct cut |
| UI | `ui_nav_wall` | 177×179 | (0.50, 0.50) | Direct cut |
| UI | `ui_icon_gold` | 188×193 | (0.50, 0.50) | Re-sliced from ui_09.png |
| UI | `ui_icon_diamond` | 162×168 | (0.50, 0.50) | Re-sliced from ui_09.png |
| UI | `ui_icon_blue` | 195×184 | (0.50, 0.50) | Re-sliced from ui_09.png |
| UI | `ui_bar_wall` | 687×162 | (0.50, 0.50) | Re-sliced from ui_09.png |
| UI | `ui_bar_chain` | 492×170 | (0.50, 0.50) | Re-sliced from ui_09.png |
| UI | `ui_btn_rhythm` | 336×327 | (0.50, 0.50) | Re-sliced from ui_09.png (clean top edge) |
| UI | `ui_btn_ultimate` | 418×358 | (0.50, 0.50) | Re-sliced from ui_09.png |
| UI | `ui_card_empty` | 346×417 | (0.50, 0.50) | Re-sliced from ui_09.png |
| UI | `ui_card_locked` | 368×417 | (0.50, 0.50) | Re-sliced from ui_09.png |
| Characters | `hero_shoot` | 390×312 | (0.50, 0.08) | Re-sliced from hero_thap_thanh_01.png left of x=391 |
| Characters | `hero_ultimate` | 331×427 | (0.50, 0.08) | Re-sliced from hero_thap_thanh_01.png right of x=391 |
| Characters | `hero_idle` | 337×308 | (0.50, 0.08) | Direct cut |
| Characters | `tower_ice_locked` | 213×382 | (0.50, 0.08) | Direct cut |
| Characters | `tower_lightning_locked` | 213×382 | (0.50, 0.08) | Direct cut |
| Characters | `gun_main` | 242×116 | (0.50, 0.50) | Direct cut |
| Characters | `tower_machine` | 214×209 | (0.50, 0.15) | Direct cut |
| Characters | `tower_cannon` | 226×238 | (0.50, 0.15) | Direct cut |
| Characters | `wall_full` | 569×495 | (0.50, 0.00) | Direct cut |
| Characters | `wall_damaged` | 583×516 | (0.50, 0.00) | Direct cut |
| Characters | `ground_tile` | 537×321 | (0.50, 0.50) | Direct cut |
| Characters | `deco_crystal` | 405×306 | (0.50, 0.10) | Direct cut |
| Enemies | `enemy_armor` | 215×207 | (0.50, 0.08) | Direct cut |
| Enemies | `enemy_shield` | 264×266 | (0.50, 0.08) | Direct cut |
| Enemies | `enemy_explosive` | 213×269 | (0.50, 0.08) | Direct cut |
| Enemies | `enemy_normal` | 218×176 | (0.50, 0.08) | Direct cut |
| Enemies | `enemy_fast` | 177×172 | (0.50, 0.08) | Direct cut |
| Enemies | `enemy_breaker` | 221×290 | (0.50, 0.08) | Direct cut |
| Enemies | `enemy_elite` | 266×305 | (0.50, 0.08) | Re-sliced from quai_boss_07.png left of x=266 |
| Enemies | `boss_dragon` | 252×243 | (0.50, 0.08) | Re-sliced from quai_boss_07.png right of x=266 |
| Enemies | `enemy_flying` | 245×253 | (0.50, 0.08) | Re-sliced from quai_boss_08.png left of x=245 |
| Enemies | `enemy_healer` | 193×241 | (0.50, 0.08) | Re-sliced from quai_boss_08.png right of x=245 |
| FX | `fx_rhythm_ring` | 325×316 | (0.50, 0.50) | Direct cut |
| FX | `fx_great` | 361×168 | (0.50, 0.50) | Direct cut |
| FX | `fx_good` | 358×159 | (0.50, 0.50) | Direct cut |
| FX | `fx_miss` | 355×148 | (0.50, 0.50) | Direct cut |
| FX | `fx_chain_flame` | 312×338 | (0.50, 0.50) | Direct cut |
| FX | `fx_muzzle` | 348×273 | (0.50, 0.50) | Direct cut |
| FX | `fx_explosion` | 356×331 | (0.50, 0.50) | Direct cut |
| FX | `fx_bullet` | 400×141 | (0.50, 0.50) | Direct cut |
| FX | `fx_ultimate` | 388×399 | (0.50, 0.50) | Direct cut |
| FX | `fx_lightning` | 309×319 | (0.50, 0.50) | Direct cut |
| FX | `fx_shield_break` | 331×323 | (0.50, 0.50) | Direct cut |
| FX | `fx_weakpoint` | 318×312 | (0.50, 0.50) | Direct cut |
| FX | `fx_gold_burst` | 335×335 | (0.50, 0.50) | Direct cut |
| FX | `fx_wall_spark` | 339×314 | (0.50, 0.50) | Direct cut |
| FX | `fx_heal` | 308×286 | (0.50, 0.50) | Direct cut |
| FX | `fx_ice` | 335×292 | (0.50, 0.50) | Direct cut |
| Animation | `hero_idle_01` | 317×318 | (0.50, 0.08) | Normalized 4-frame idle |
| Animation | `hero_idle_02` | 317×318 | (0.50, 0.08) | Normalized 4-frame idle |
| Animation | `hero_idle_03` | 317×318 | (0.50, 0.08) | Normalized 4-frame idle |
| Animation | `hero_idle_04` | 317×318 | (0.50, 0.08) | Normalized 4-frame idle |
| Animation | `hero_shoot_01` | 404×358 | (0.50, 0.08) | Clean 4-frame shoot cycle (animation_01, animation_05, hero_shoot, animation_02) |
| Animation | `hero_shoot_02` | 404×358 | (0.50, 0.08) | Clean 4-frame shoot cycle (animation_01, animation_05, hero_shoot, animation_02) |
| Animation | `hero_shoot_03` | 404×358 | (0.50, 0.08) | Clean 4-frame shoot cycle (animation_01, animation_05, hero_shoot, animation_02) |
| Animation | `hero_shoot_04` | 404×358 | (0.50, 0.08) | Clean 4-frame shoot cycle (animation_01, animation_05, hero_shoot, animation_02) |
| Animation | `enemy_normal_climb_01` | 202×205 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_normal_climb_02` | 202×205 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_normal_climb_03` | 202×205 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_normal_climb_04` | 202×205 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_fast_climb_01` | 208×203 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_fast_climb_02` | 208×203 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_fast_climb_03` | 208×203 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_fast_climb_04` | 208×203 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_shield_climb_01` | 280×310 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_shield_climb_02` | 280×310 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_shield_climb_03` | 280×310 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `enemy_shield_climb_04` | 280×310 | (0.50, 0.08) | Normalized 4-frame climb |
| Animation | `boss_climb_01` | 336×307 | (0.50, 0.08) | Frames 1-2 from animation_19/20; frames 3-4 split from animation_21 at x=320 |
| Animation | `boss_climb_02` | 336×307 | (0.50, 0.08) | Frames 1-2 from animation_19/20; frames 3-4 split from animation_21 at x=320 |
| Animation | `boss_climb_03` | 336×307 | (0.50, 0.08) | Frames 1-2 from animation_19/20; frames 3-4 split from animation_21 at x=320 |
| Animation | `boss_climb_04` | 336×307 | (0.50, 0.08) | Frames 1-2 from animation_19/20; frames 3-4 split from animation_21 at x=320 |
| Background | `bg_sky_islands` | 1152×502 | (0.50, 0.50) | Sliced from BO_NEN_LOP_THANH_SAN.webp y=0..502 |
| Background | `bg_mountains_waterfalls` | 1152×512 | (0.50, 0.50) | Sliced from BO_NEN_LOP_THANH_SAN.webp y=516..1028 |
| Background | `bg_stone_courtyard` | 1152×504 | (0.50, 0.50) | Sliced from BO_NEN_LOP_THANH_SAN.webp y=1042..1546 |
| Background | `bg_wall_front` | 1152×488 | (0.50, 0.50) | Sliced from BO_NEN_LOP_THANH_SAN.webp y=1560..2048 |
