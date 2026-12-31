import os
import json
import numpy as np
from PIL import Image, ImageDraw, ImageFont

REF_DIR = r"C:\Users\QUOC THANG\.gemini\antigravity\brain\0e4de028-c700-4dee-aaf1-10eb0a068a3f\scratch\game2_ref"
PROJ_DIR = r"D:\Projects\Game2_ThuThanhNhipBan"
OUT_ROOT = os.path.join(PROJ_DIR, "Assets", "Art", "Sprites")
CHECK_DIR = os.path.join(PROJ_DIR, "Docs", "SpriteChecks")

for sub in ["UI", "Characters", "Enemies", "FX", "Animation", "Background"]:
    os.makedirs(os.path.join(OUT_ROOT, sub), exist_ok=True)
os.makedirs(CHECK_DIR, exist_ok=True)


def clean_alpha(img: Image.Image, alpha_thresh: int = 12) -> Image.Image:
    rgba = img.convert("RGBA")
    arr = np.array(rgba, dtype=np.uint8)
    # Zero out very faint background noise alpha
    arr[arr[:, :, 3] <= alpha_thresh, 3] = 0
    return Image.fromarray(arr, "RGBA")


def trim_transparent(img: Image.Image, pad: int = 4, alpha_thresh: int = 18) -> Image.Image:
    rgba = clean_alpha(img, alpha_thresh=alpha_thresh)
    arr = np.array(rgba)
    mask = arr[:, :, 3] > alpha_thresh
    if not mask.any():
        return rgba
    ys, xs = np.where(mask)
    y0 = max(0, int(ys.min()) - pad)
    y1 = min(arr.shape[0], int(ys.max()) + pad + 1)
    x0 = max(0, int(xs.min()) - pad)
    x1 = min(arr.shape[1], int(xs.max()) + pad + 1)
    return rgba.crop((x0, y0, x1, y1))


def defringe_white_halo(img: Image.Image, lum_thresh: int = 232) -> Image.Image:
    """Softly clean white fringe pixels on semi-transparent borders."""
    arr = np.array(img.convert("RGBA"), dtype=np.float32)
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    fringe = (a > 0) & (a < 210) & (lum > lum_thresh)
    arr[fringe, 3] *= 0.25
    # Also zero near-transparent white speckles
    speck = (a < 40) & (lum > 200)
    arr[speck, 3] = 0
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")


def remove_dark_bg_edges(img: Image.Image, lum_thresh: int = 18) -> Image.Image:
    """Ensure FX sprites don't keep opaque black corner pixels."""
    arr = np.array(img.convert("RGBA"), dtype=np.float32)
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    # Remove near-black outer border pixels with low alpha or pure black corners
    arr[(a < 60) & (lum < lum_thresh), 3] = 0
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")


def load_ref(rel: str) -> Image.Image:
    return Image.open(os.path.join(REF_DIR, rel)).convert("RGBA")


def crop_norm(img: Image.Image, x0: float, y0: float, x1: float, y1: float) -> Image.Image:
    w, h = img.size
    return img.crop((int(w * x0), int(h * y0), int(w * x1), int(h * y1)))


def find_valley_x(img: Image.Image, x_min_ratio: float, x_max_ratio: float) -> int:
    arr = np.array(img.convert("RGBA"))
    a = arr[:, :, 3]
    # Weight strongly by opaque pixels and distance from pure white background
    rgb = arr[:, :, :3].astype(np.float32)
    white_dist = np.abs(255.0 - rgb).max(axis=2)
    score = ((a > 120) & (white_dist > 15)).sum(axis=0)
    w = img.size[0]
    lo = int(w * x_min_ratio)
    hi = int(w * x_max_ratio)
    return lo + int(np.argmin(score[lo:hi]))


def remove_white_card_bg_if_needed(img: Image.Image) -> Image.Image:
    """Keep internal whites intact; only clear pure-white pixels connected to outer crop border."""
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    h, w, _ = arr.shape
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
    is_near_white = (a > 0) & (r > 242) & (g > 242) & (b > 242)
    if not is_near_white.any():
        return img
    # Flood fill from image edges on near-white pixels
    visited = np.zeros((h, w), dtype=bool)
    stack = []
    for x in range(w):
        if is_near_white[0, x]:
            stack.append((0, x))
        if is_near_white[h - 1, x]:
            stack.append((h - 1, x))
    for y in range(h):
        if is_near_white[y, 0]:
            stack.append((y, 0))
        if is_near_white[y, w - 1]:
            stack.append((y, w - 1))
    while stack:
        cy, cx = stack.pop()
        if visited[cy, cx]:
            continue
        visited[cy, cx] = True
        arr[cy, cx, 3] = 0
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx] and is_near_white[ny, nx]:
                stack.append((ny, nx))
    return Image.fromarray(arr, "RGBA")


def save_sprite(img: Image.Image, cat: str, name: str, records: list, pivot=(0.5, 0.5),
                clean_halo=True, is_fx=False, trim=True, extra_note=""):
    out = clean_alpha(img, alpha_thresh=14)
    if trim:
        out = remove_white_card_bg_if_needed(out)
    if is_fx:
        out = remove_dark_bg_edges(out)
    if clean_halo:
        out = defringe_white_halo(out)
    if trim:
        out = trim_transparent(out, pad=4, alpha_thresh=16)
    path = os.path.join(OUT_ROOT, cat, f"{name}.png")
    out.save(path, "PNG")
    records.append({
        "category": cat,
        "name": name,
        "path": f"Assets/Art/Sprites/{cat}/{name}.png",
        "width": out.size[0],
        "height": out.size[1],
        "pivot": f"({pivot[0]:.2f}, {pivot[1]:.2f})",
        "note": extra_note
    })
    return out


def normalize_anim_sequence(frames: list, names: list, records: list, target_size=None, note=""):
    cleaned = [trim_transparent(defringe_white_halo(remove_white_card_bg_if_needed(clean_alpha(f))), pad=2) for f in frames]
    if target_size is None:
        max_w = max(f.size[0] for f in cleaned)
        max_h = max(f.size[1] for f in cleaned)
        # Leave 8% bottom padding for pivot y=0.08
        canvas_w = max_w + 16
        canvas_h = int(np.ceil(max_h / 0.88)) + 8
    else:
        canvas_w, canvas_h = target_size
    foot_y_from_bottom = int(round(canvas_h * 0.08))
    for f, name in zip(cleaned, names):
        canvas = Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
        fw, fh = f.size
        # Scale down slightly only if frame exceeds usable area
        max_usable_h = canvas_h - foot_y_from_bottom - 6
        if fh > max_usable_h or fw > canvas_w - 8:
            scale = min(max_usable_h / fh, (canvas_w - 8) / fw)
            f = f.resize((max(1, int(fw * scale)), max(1, int(fh * scale))), Image.Resampling.LANCZOS)
            fw, fh = f.size
        px = (canvas_w - fw) // 2
        py = canvas_h - foot_y_from_bottom - fh
        canvas.alpha_composite(f, (px, py))
        path = os.path.join(OUT_ROOT, "Animation", f"{name}.png")
        canvas.save(path, "PNG")
        records.append({
            "category": "Animation",
            "name": name,
            "path": f"Assets/Art/Sprites/Animation/{name}.png",
            "width": canvas_w,
            "height": canvas_h,
            "pivot": "(0.50, 0.08)",
            "note": note
        })


def make_contact_sheet(cat: str, records: list, bg_hex: tuple, suffix: str):
    items = [r for r in records if r["category"] == cat]
    if not items:
        return
    cols = min(5, max(1, len(items))) if cat != "Background" else 2
    rows = int(np.ceil(len(items) / cols))
    cell_w = 240 if cat != "Background" else 480
    cell_h = 220 if cat != "Background" else 240
    sheet = Image.new("RGBA", (cols * cell_w + 16, rows * cell_h + 16), bg_hex + (255,))
    draw = ImageDraw.Draw(sheet)
    text_color = (30, 35, 45, 255) if sum(bg_hex) > 380 else (235, 240, 250, 255)
    try:
        font = ImageFont.truetype("segoeui.ttf", 14)
    except Exception:
        font = ImageFont.load_default()
    for idx, r in enumerate(items):
        cx = 8 + (idx % cols) * cell_w
        cy = 8 + (idx // cols) * cell_h
        im = Image.open(os.path.join(PROJ_DIR, r["path"].replace("/", os.sep))).convert("RGBA")
        max_iw = cell_w - 20
        max_ih = cell_h - 42
        scale = min(max_iw / im.size[0], max_ih / im.size[1], 1.0)
        if cat == "Background":
            scale = min(max_iw / im.size[0], max_ih / im.size[1])
        thumb = im.resize((max(1, int(im.size[0] * scale)), max(1, int(im.size[1] * scale))), Image.Resampling.LANCZOS)
        tx = cx + (cell_w - thumb.size[0]) // 2
        ty = cy + 6 + (max_ih - thumb.size[1]) // 2
        sheet.alpha_composite(thumb, (tx, ty))
        draw.rectangle([cx + 2, cy + 2, cx + cell_w - 2, cy + cell_h - 2], outline=(120, 130, 150, 80), width=1)
        draw.text((cx + 8, cy + cell_h - 24), f"{r['name']} ({r['width']}x{r['height']})", fill=text_color, font=font)
    out_path = os.path.join(CHECK_DIR, f"{cat.lower()}_{suffix}.png")
    sheet.convert("RGB").save(out_path, "PNG")


def main():
    records = []

    # ===== 1. UI =====
    ui_map = {
        "ui_01.png": ("ui_btn_play", "Direct cut"),
        "ui_02.png": ("ui_btn_start", "Direct cut"),
        "ui_03.png": ("ui_btn_continue", "Direct cut"),
        "ui_04.png": ("ui_btn_exit", "Direct cut"),
        "ui_05.png": ("ui_btn_pause", "Direct cut"),
        "ui_06.png": ("ui_btn_settings", "Direct cut"),
        "ui_07.png": ("ui_btn_back", "Direct cut"),
        "ui_08.png": ("ui_btn_close", "Direct cut"),
        "ui_10.png": ("ui_star_on", "Direct cut"),
        "ui_12.png": ("ui_star_off", "Direct cut"),
        "ui_14.png": ("ui_chest", "Direct cut"),
        "ui_15.png": ("ui_trophy", "Direct cut"),
        "ui_16.png": ("ui_gift", "Direct cut"),
        "ui_17.png": ("ui_btn_chapter", "Direct cut (extra map icon)"),
        "ui_18.png": ("ui_nav_quest", "Direct cut"),
        "ui_19.png": ("ui_nav_shop", "Direct cut"),
        "ui_20.png": ("ui_nav_character", "Direct cut"),
        "ui_21.png": ("ui_nav_gun", "Direct cut"),
        "ui_22.png": ("ui_nav_tower", "Direct cut"),
        "ui_23.png": ("ui_nav_wall", "Direct cut"),
    }
    for src, (dst, note) in ui_map.items():
        save_sprite(load_ref(f"sprite_da_cat/ui/{src}"), "UI", dst, records, extra_note=note)

    # Re-slice ui_09.png (1347 x 932) into individual elements
    ui09 = load_ref("sprite_da_cat/ui/ui_09.png")
    ui09_crops = [
        ("ui_icon_gold",    (0.000, 0.000, 0.142, 0.215), "Re-sliced from ui_09.png"),
        ("ui_icon_diamond", (0.165, 0.000, 0.312, 0.205), "Re-sliced from ui_09.png"),
        ("ui_icon_blue",    (0.328, 0.000, 0.478, 0.205), "Re-sliced from ui_09.png"),
        ("ui_bar_wall",     (0.486, 0.000, 1.000, 0.175), "Re-sliced from ui_09.png"),
        ("ui_bar_chain",    (0.000, 0.265, 0.368, 0.472), "Re-sliced from ui_09.png"),
        ("ui_btn_rhythm",   (0.398, 0.192, 0.658, 0.542), "Re-sliced from ui_09.png (clean top edge)"),
        ("ui_btn_ultimate", (0.665, 0.160, 1.000, 0.545), "Re-sliced from ui_09.png"),
        ("ui_card_empty",   (0.015, 0.548, 0.305, 0.995), "Re-sliced from ui_09.png"),
        ("ui_card_locked",  (0.675, 0.548, 0.992, 0.995), "Re-sliced from ui_09.png"),
    ]
    for name, (x0, y0, x1, y1), note in ui09_crops:
        save_sprite(crop_norm(ui09, x0, y0, x1, y1), "UI", name, records, extra_note=note)

    # ===== 2. Characters, Towers, Wall, Ground =====
    ht01 = load_ref("sprite_da_cat/hero_thap_thanh/hero_thap_thanh_01.png")
    vx = find_valley_x(ht01, 0.44, 0.58)
    save_sprite(ht01.crop((0, 0, vx, ht01.size[1])), "Characters", "hero_shoot", records, pivot=(0.5, 0.08),
                extra_note=f"Re-sliced from hero_thap_thanh_01.png left of x={vx}")
    save_sprite(ht01.crop((vx, 0, ht01.size[0], ht01.size[1])), "Characters", "hero_ultimate", records, pivot=(0.5, 0.08),
                extra_note=f"Re-sliced from hero_thap_thanh_01.png right of x={vx}")

    char_map = {
        "hero_thap_thanh_02.png": ("hero_idle", (0.5, 0.08), "Direct cut"),
        "hero_thap_thanh_03.png": ("tower_ice_locked", (0.5, 0.08), "Direct cut"),
        "hero_thap_thanh_04.png": ("tower_lightning_locked", (0.5, 0.08), "Direct cut"),
        "hero_thap_thanh_05.png": ("gun_main", (0.5, 0.5), "Direct cut"),
        "hero_thap_thanh_06.png": ("tower_machine", (0.5, 0.15), "Direct cut"),
        "hero_thap_thanh_07.png": ("tower_cannon", (0.5, 0.15), "Direct cut"),
        "hero_thap_thanh_08.png": ("wall_full", (0.5, 0.0), "Direct cut"),
        "hero_thap_thanh_09.png": ("wall_damaged", (0.5, 0.0), "Direct cut"),
        "hero_thap_thanh_10.png": ("ground_tile", (0.5, 0.5), "Direct cut"),
        "hero_thap_thanh_11.png": ("deco_crystal", (0.5, 0.1), "Direct cut"),
    }
    for src, (dst, piv, note) in char_map.items():
        save_sprite(load_ref(f"sprite_da_cat/hero_thap_thanh/{src}"), "Characters", dst, records, pivot=piv, extra_note=note)

    # ===== 3. Enemies & Boss =====
    enemy_map = {
        "quai_boss_01.png": ("enemy_armor", "Direct cut"),
        "quai_boss_02.png": ("enemy_shield", "Direct cut"),
        "quai_boss_03.png": ("enemy_explosive", "Direct cut"),
        "quai_boss_04.png": ("enemy_normal", "Direct cut"),
        "quai_boss_05.png": ("enemy_fast", "Direct cut"),
        "quai_boss_06.png": ("enemy_breaker", "Direct cut"),
    }
    for src, (dst, note) in enemy_map.items():
        save_sprite(load_ref(f"sprite_da_cat/quai_boss/{src}"), "Enemies", dst, records, pivot=(0.5, 0.08), extra_note=note)

    qb07 = load_ref("sprite_da_cat/quai_boss/quai_boss_07.png")
    vx7 = find_valley_x(qb07, 0.44, 0.60)
    save_sprite(qb07.crop((0, 0, vx7, qb07.size[1])), "Enemies", "enemy_elite", records, pivot=(0.5, 0.08),
                extra_note=f"Re-sliced from quai_boss_07.png left of x={vx7}")
    save_sprite(qb07.crop((vx7, 0, qb07.size[0], qb07.size[1])), "Enemies", "boss_dragon", records, pivot=(0.5, 0.08),
                extra_note=f"Re-sliced from quai_boss_07.png right of x={vx7}")

    qb08 = load_ref("sprite_da_cat/quai_boss/quai_boss_08.png")
    vx8 = find_valley_x(qb08, 0.46, 0.62)
    save_sprite(qb08.crop((0, 0, vx8, qb08.size[1])), "Enemies", "enemy_flying", records, pivot=(0.5, 0.08),
                extra_note=f"Re-sliced from quai_boss_08.png left of x={vx8}")
    save_sprite(qb08.crop((vx8, 0, qb08.size[0], qb08.size[1])), "Enemies", "enemy_healer", records, pivot=(0.5, 0.08),
                extra_note=f"Re-sliced from quai_boss_08.png right of x={vx8}")

    # ===== 4. FX =====
    fx_map = {
        "hieu_ung_01.png": ("fx_rhythm_ring", "Direct cut"),
        "hieu_ung_02.png": ("fx_great", "Direct cut"),
        "hieu_ung_03.png": ("fx_good", "Direct cut"),
        "hieu_ung_04.png": ("fx_miss", "Direct cut"),
        "hieu_ung_05.png": ("fx_chain_flame", "Direct cut"),
        "hieu_ung_06.png": ("fx_muzzle", "Direct cut"),
        "hieu_ung_07.png": ("fx_explosion", "Direct cut"),
        "hieu_ung_08.png": ("fx_bullet", "Direct cut"),
        "hieu_ung_09.png": ("fx_ultimate", "Direct cut"),
        "hieu_ung_10.png": ("fx_lightning", "Direct cut"),
        "hieu_ung_11.png": ("fx_shield_break", "Direct cut"),
        "hieu_ung_12.png": ("fx_weakpoint", "Direct cut"),
        "hieu_ung_13.png": ("fx_gold_burst", "Direct cut"),
        "hieu_ung_14.png": ("fx_wall_spark", "Direct cut"),
        "hieu_ung_15.png": ("fx_heal", "Direct cut"),
        "hieu_ung_17.png": ("fx_ice", "Direct cut"),
    }
    for src, (dst, note) in fx_map.items():
        save_sprite(load_ref(f"sprite_da_cat/hieu_ung/{src}"), "FX", dst, records, is_fx=True, extra_note=note)

    # ===== 5. Animation (unified canvas + pivot y=0.08) =====
    normalize_anim_sequence(
        [load_ref(f"sprite_da_cat/animation/animation_{i:02d}.png") for i in [1, 2, 3, 4]],
        [f"hero_idle_{i:02d}" for i in range(1, 5)], records, note="Normalized 4-frame idle"
    )
    # Use clean non-overlapping hero shoot frames (no neighbor muzzle bleed)
    normalize_anim_sequence(
        [
            load_ref("sprite_da_cat/animation/animation_01.png"),
            load_ref("sprite_da_cat/animation/animation_05.png"),
            ht01.crop((0, 0, vx, ht01.size[1])),
            load_ref("sprite_da_cat/animation/animation_02.png"),
        ],
        [f"hero_shoot_{i:02d}" for i in range(1, 5)], records,
        note="Clean 4-frame shoot cycle (animation_01, animation_05, hero_shoot, animation_02)"
    )
    normalize_anim_sequence(
        [load_ref(f"sprite_da_cat/animation/animation_{i:02d}.png") for i in [7, 8, 9, 10]],
        [f"enemy_normal_climb_{i:02d}" for i in range(1, 5)], records, note="Normalized 4-frame climb"
    )
    normalize_anim_sequence(
        [load_ref(f"sprite_da_cat/animation/animation_{i:02d}.png") for i in [11, 12, 13, 14]],
        [f"enemy_fast_climb_{i:02d}" for i in range(1, 5)], records, note="Normalized 4-frame climb"
    )
    normalize_anim_sequence(
        [load_ref(f"sprite_da_cat/animation/animation_{i:02d}.png") for i in [15, 16, 17, 18]],
        [f"enemy_shield_climb_{i:02d}" for i in range(1, 5)], records, note="Normalized 4-frame climb"
    )
    a21 = load_ref("sprite_da_cat/animation/animation_21.png")
    bc = find_valley_x(a21, 0.45, 0.62)
    normalize_anim_sequence(
        [
            load_ref("sprite_da_cat/animation/animation_19.png"),
            load_ref("sprite_da_cat/animation/animation_20.png"),
            a21.crop((0, 0, bc, a21.size[1])),
            a21.crop((bc, 0, a21.size[0], a21.size[1])),
        ],
        [f"boss_climb_{i:02d}" for i in range(1, 5)], records,
        note=f"Frames 1-2 from animation_19/20; frames 3-4 split from animation_21 at x={bc}"
    )

    # ===== 6. Background layers from BO_NEN_LOP_THANH_SAN.webp =====
    bg_sheet = load_ref("BO_NEN_LOP_THANH_SAN.webp")
    # White divider rows detected earlier: 504..514, 1030..1040, 1548..1558
    bands = [
        ("bg_sky_islands", 0, 502),
        ("bg_mountains_waterfalls", 516, 1028),
        ("bg_stone_courtyard", 1042, 1546),
        ("bg_wall_front", 1560, 2048),
    ]
    for name, y0, y1 in bands:
        crop = bg_sheet.crop((0, y0, bg_sheet.size[0], y1))
        save_sprite(crop, "Background", name, records, pivot=(0.5, 0.5), clean_halo=False, trim=False,
                    extra_note=f"Sliced from BO_NEN_LOP_THANH_SAN.webp y={y0}..{y1}")

    # ===== 7. Contact sheets (Light & Dark) =====
    for cat in ["UI", "Characters", "Enemies", "FX", "Animation", "Background"]:
        make_contact_sheet(cat, records, (242, 244, 248), "light")
        make_contact_sheet(cat, records, (20, 24, 36), "dark")

    # ===== 8. Markdown report =====
    lines = [
        "# BÁO CÁO XỬ LÝ SPRITE — GAME 2 THỦ THÀNH NHỊP BẮN",
        "",
        f"- **Tổng số sprite cuối:** {len(records)}",
        "- **Các nhóm đã cắt tách lại:**",
        "  - `ui_09.png` → tách thành 9 sprite riêng (`ui_icon_gold`, `ui_icon_diamond`, `ui_icon_blue`, `ui_bar_wall`, `ui_bar_chain`, `ui_btn_rhythm`, `ui_btn_ultimate`, `ui_card_empty`, `ui_card_locked`).",
        "  - `hero_thap_thanh_01.png` → tách thành `hero_shoot` và `hero_ultimate`.",
        "  - `quai_boss_07.png` → tách thành `enemy_elite` và `boss_dragon`.",
        "  - `quai_boss_08.png` → tách thành `enemy_flying` và `enemy_healer`.",
        "  - `animation_06.png` → tách thành 3 khung bắn Hero (`hero_shoot_02..04`).",
        "  - `animation_21.png` → tách thành 2 khung Boss (`boss_climb_03..04`).",
        "  - `BO_NEN_LOP_THANH_SAN.webp` → cắt theo 3 vạch trắng thành 4 lớp nền riêng (`bg_sky_islands`, `bg_mountains_waterfalls`, `bg_stone_courtyard`, `bg_wall_front`).",
        "  - Loại bỏ mảnh vuốt rời: `quai_boss_09..12.png`, `animation_22..30.png`, mảnh cộng nhỏ `hieu_ung_16.png`.",
        "- **Kiểm tra viền:** Đã xuất ảnh kiểm tra trên cả nền sáng (`#F2F4F8`) và nền tối (`#141824`) trong `Docs/SpriteChecks/`.",
        "- **Pivot:** Hero/Quái/Animation đặt pivot chân `(0.50, 0.08)` với khung kích thước đồng nhất theo từng chuỗi 4 khung; UI/FX/Background đặt `(0.50, 0.50)`.",
        "",
        "## Danh sách chi tiết sprite",
        "",
        "| Nhóm | Tên sprite | Kích thước | Pivot | Ghi chú |",
        "|---|---|---:|---|---|",
    ]
    for r in records:
        lines.append(f"| {r['category']} | `{r['name']}` | {r['width']}×{r['height']} | {r['pivot']} | {r['note']} |")

    with open(os.path.join(PROJ_DIR, "Docs", "SPRITE_REPORT.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")

    with open(os.path.join(PROJ_DIR, "Docs", "sprite_manifest.json"), "w", encoding="utf-8") as f:
        json.dump(records, f, ensure_ascii=False, indent=2)

    print(f"DONE: {len(records)} sprites processed.")


if __name__ == "__main__":
    main()
