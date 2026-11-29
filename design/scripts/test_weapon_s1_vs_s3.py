# -*- coding: utf-8 -*-
"""专武「焚曜千阳」还原对比：方案 1（纯白底直喂整图）vs 方案 3（官方武器精准摆位 + Munji 0.95 融合）"""
import json
import math
import shutil
import time
import urllib.error
import urllib.request
import uuid
from collections import deque
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HOST = "http://127.0.0.1:8188"
COMFY_IN = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/input")
COMFY_OUT = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/output")
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/10_专武焚曜千阳_方案1vs方案3对比")
BRAIN_SHEET = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/weapon_s1_vs_s3.png"
)
WEAPON_SRC = Path("E:/桃乐丝1/projects/Mavuika/ref/tcg_style_master/weapon_a_thousand_blazing_suns.jpg")

COMMON_NEG = (
    "worst quality, low quality, score_1, score_2, score_3, blurry, jpeg artifacts, "
    "bad anatomy, bad hands, extra digits, fewer digits, extra limbs, deformed, "
    "star-shaped pupils, diamond pupils, 4-point star in eyes, sparkle pupils, cross-shaped pupils, "
    "watermark, signature, logo, text, title, typography, English letters, header text, poster title, card title, "
    "card frame, border, rounded corners, rounded card border, vertical card frame, "
    "3d, photorealistic, glossy, oily skin, western comic, thick black outlines, "
    "cluttered background, rocks, mountains, stone ruins, multiple views, split screen, "
    "black sword, dark metal blade, excessive cyan, blue flames"
)

WEAPON_ANCHOR = (
    "Use the exact claymore greatsword design shown in Picture 1 — "
    "tapered sharp triangular molten crimson-to-solar-gold blade with glowing serrated golden flame edges, "
    "six-pointed spiky red-and-gold sunburst crossguard, two hollow open circular cutouts along the upper center of the blade, "
    "dark wrapped hilt, and 4-point star pommel — as the weapon Mavuika is wielding. "
    "Do not copy the plain white background from Picture 1. "
)

MAVUIKA_EYES = (
    "fiery crimson-orange to golden-yellow gradient irises with concentric red-gold solar-ring pupils "
    "and delicate radiating sun-ray spokes"
)


def make_clean_weapon():
    """抠净 weapon_a_thousand_blazing_suns.jpg：清除顶部棕橙底角、圆盘底板与双圆镂空"""
    im = Image.open(WEAPON_SRC).convert("RGB")
    arr = np.array(im, dtype=np.float32)
    H, W, _ = arr.shape
    R, G, B = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    mx = np.maximum(np.maximum(R, G), B)
    mn = np.minimum(np.minimum(R, G), B)
    sat = np.where(mx > 1e-5, (mx - mn) / mx, 0.0)

    # 1. 四周浅灰/米白底板 + 顶部棕橙底角 (距离剑轴线较远的浅色或橙棕底板)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    # 剑主轴从 (425, 38) 到 (120, 465)
    x1, y1, x2, y2 = 425.0, 38.0, 120.0, 465.0
    dx, dy = x2 - x1, y2 - y1
    L = math.hypot(dx, dy)
    dist_axis = np.abs(dy * (xx - x1) - dx * (yy - y1)) / L

    is_bg_cand = (sat < 0.25) & (mx > 175)
    # 顶部橙棕背景角在剑轴线之外 (> 45px)
    is_top_orange_bg = (yy < H * 0.28) & (dist_axis > 48)
    is_bg_edge = is_bg_cand | is_top_orange_bg

    visited = np.zeros((H, W), dtype=bool)
    q = deque()
    for x in range(W):
        for y in (0, H - 1):
            if is_bg_edge[y, x] and not visited[y, x]:
                visited[y, x] = True
                q.append((y, x))
    for y in range(H):
        for x in (0, W - 1):
            if is_bg_edge[y, x] and not visited[y, x]:
                visited[y, x] = True
                q.append((y, x))
    while q:
        cy, cx = q.popleft()
        for ddy, ddx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            ny, nx = cy + ddy, cx + ddx
            if 0 <= ny < H and 0 <= nx < W and not visited[ny, nx] and is_bg_edge[ny, nx]:
                visited[ny, nx] = True
                q.append((ny, nx))

    # 双圆太阳镂空内部浅灰白
    inner_holes = (~visited) & (sat < 0.16) & (mx > 195)
    # 彻底剔除离剑轴线 > 95px 的任何孤立噪点
    far_noise = dist_axis > 98
    bg_mask = visited | inner_holes | far_noise

    alpha = np.where(bg_mask, 0, 255).astype(np.uint8)
    rgba = Image.fromarray(np.dstack([arr.astype(np.uint8), alpha]), "RGBA")
    rgba.save(OUT_DIR / "weapon_cutout_full_rgba.png")

    # White background 768x768 for ComfyUI VLM ref
    bbox = rgba.getbbox()
    cut = rgba.crop(bbox)
    cw, ch = cut.size
    sc = min(680 / cw, 680 / ch)
    c_fit = cut.resize((int(cw * sc), int(ch * sc)), Image.Resampling.LANCZOS)
    wbg = Image.new("RGB", (768, 768), (255, 255, 255))
    wbg.paste(c_fit, ((768 - c_fit.width) // 2, (768 - c_fit.height) // 2), c_fit)
    wbg.save(OUT_DIR / "weapon_clean_white_bg.png")
    wbg.save(COMFY_IN / "weapon_clean_white_bg.png")
    return rgba, wbg


def post(path, payload):
    req = urllib.request.Request(
        HOST + path,
        data=json.dumps(payload).encode("utf-8"),
        headers={"Content-Type": "application/json"},
    )
    try:
        return json.loads(urllib.request.urlopen(req, timeout=60).read())
    except urllib.error.HTTPError as e:
        body = e.read().decode("utf-8", errors="replace")
        raise RuntimeError(f"HTTP {e.code} on {path}: {body}") from e


def get(path):
    return json.loads(urllib.request.urlopen(HOST + path, timeout=60).read())


def wait_and_get(pid, tag):
    t0 = time.time()
    while time.time() - t0 < 300:
        hist = get(f"/history/{pid}")
        if pid in hist:
            st = hist[pid].get("status", {})
            if st.get("status_str") == "success":
                for out in hist[pid].get("outputs", {}).values():
                    for img in out.get("images", []):
                        src = COMFY_OUT / img.get("subfolder", "") / img["filename"]
                        return Image.open(src).convert("RGB"), time.time() - t0
            raise RuntimeError(f"Failed {tag}: {json.dumps(st, ensure_ascii=False)}")
        time.sleep(1.5)
    raise TimeoutError(f"Timed out {tag}")


def center_crop_resize(im, tw, th):
    w, h = im.size
    tr = tw / th
    cr = w / h
    if cr > tr:
        nw = int(round(h * tr))
        im = im.crop(((w - nw) // 2, 0, (w - nw) // 2 + nw, h))
    else:
        nh = int(round(w / tr))
        im = im.crop((0, (h - nh) // 2, w, (h - nh) // 2 + nh))
    return im.resize((tw, th), Image.Resampling.LANCZOS)


def run_scheme1(w, h, pos, seed, tag):
    graph = {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": "moss_image_base_bf16.safetensors", "weight_dtype": "default"}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen3.5_9b_bf16.safetensors", "type": "moss_image", "device": "default"}},
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "flux2-vae.safetensors"}},
        "10": {
            "class_type": "LoraLoader",
            "inputs": {"model": ["1", 0], "clip": ["2", 0], "lora_name": r"moss\Munji_MOSSV1.safetensors", "strength_model": 0.95, "strength_clip": 0.95},
        },
        "11": {
            "class_type": "LoraLoader",
            "inputs": {"model": ["10", 0], "clip": ["10", 1], "lora_name": r"moss\moss-masterpieces-moss-timestep.safetensors", "strength_model": 0.35, "strength_clip": 0.35},
        },
        "30": {"class_type": "LoadImage", "inputs": {"image": "weapon_clean_white_bg.png"}},
        "20": {
            "class_type": "TextEncodeMOSSImageEdit",
            "inputs": {"clip": ["11", 1], "prompt": WEAPON_ANCHOR + pos, "edit_format": "ai-toolkit", "image_strength": 1.10, "images.image_0": ["30", 0]},
        },
        "21": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": COMMON_NEG}},
        "22": {"class_type": "EmptyFlux2LatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}},
        "23": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["11", 0], "shift": 5.0}},
        "25": {
            "class_type": "KSampler",
            "inputs": {"model": ["23", 0], "positive": ["20", 0], "negative": ["21", 0], "latent_image": ["22", 0], "seed": seed, "steps": 36, "cfg": 4.2, "sampler_name": "er_sde", "scheduler": "beta", "denoise": 1.0},
        },
        "26": {"class_type": "VAEDecode", "inputs": {"samples": ["25", 0], "vae": ["3", 0]}},
        "27": {"class_type": "SaveImage", "inputs": {"images": ["26", 0], "filename_prefix": f"weapon_s1/{tag}"}},
    }
    pid = post("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
    return wait_and_get(pid, tag)


def place_weapon_and_mask(orig_im, weapon_rgba, hx, hy, tx, ty, fade_tip=False):
    """按官方武器 (340,145)->(120,465) 轴线对齐到目标图 (hx,hy)->(tx,ty)，生成摆位图与羽化遮罩"""
    # 源武器护手(340,145)到剑尖(120,465)
    shx, shy = 340.0, 145.0
    stx, sty = 120.0, 465.0
    svx, svy = stx - shx, sty - shy
    s_len = math.hypot(svx, svy)
    s_ang = math.atan2(svy, svx)

    tvx, tvy = tx - hx, ty - hy
    t_len = math.hypot(tvx, tvy)
    t_ang = math.atan2(tvy, tvx)

    scale = t_len / s_len
    rot_deg = -math.degrees(t_ang - s_ang)

    # 先缩放再旋转
    w_sc = weapon_rgba.resize((int(round(weapon_rgba.width * scale)), int(round(weapon_rgba.height * scale))), Image.Resampling.LANCZOS)
    # 旋转中心在图像中心，计算护手在缩放后图中的位置并映射旋转
    cx0, cy0 = w_sc.width / 2.0, w_sc.height / 2.0
    rhx, rhy = shx * scale - cx0, shy * scale - cy0
    w_rot = w_sc.rotate(rot_deg, resample=Image.Resampling.BICUBIC, expand=True)
    rad = math.radians(-rot_deg)
    nhx = rhx * math.cos(rad) - rhy * math.sin(rad) + w_rot.width / 2.0
    nhy = rhx * math.sin(rad) + rhy * math.cos(rad) + w_rot.height / 2.0

    # 如果需要剑尖渐隐（插进爆炸火焰中）
    if fade_tip:
        arr = np.array(w_rot, dtype=np.float32)
        yy, xx = np.mgrid[0:arr.shape[0], 0:arr.shape[1]].astype(np.float32)
        # 计算沿剑轴线的投影比例 t_proj (0 at hilt, 1 at tip)
        ux, uy = math.cos(t_ang), math.sin(t_ang)
        proj = ((xx - nhx) * ux + (yy - nhy) * uy) / t_len
        fade = np.clip((0.96 - proj) / 0.22, 0.0, 1.0)
        arr[:, :, 3] *= fade
        w_rot = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")

    paste_x = int(round(hx - nhx))
    paste_y = int(round(hy - nhy))
    placed = orig_im.convert("RGBA")
    placed.paste(w_rot, (paste_x, paste_y), w_rot)

    # 武器遮罩：覆盖摆位武器外扩 18px
    mask = Image.new("L", orig_im.size, 0)
    w_alpha = w_rot.split()[3]
    mask.paste(w_alpha, (paste_x, paste_y))
    mask = mask.filter(ImageFilter.MaxFilter(29)).filter(ImageFilter.GaussianBlur(8.0))
    return placed.convert("RGB"), mask


def run_scheme3(placed_im, mask_im, orig_im, pos, seed, denoise, comfy_size, tag):
    cw, ch = comfy_size
    in_name = f"s3_placed_{tag}.png"
    placed_im.resize((cw, ch), Image.Resampling.LANCZOS).save(COMFY_IN / in_name)

    graph = {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": "moss_image_base_bf16.safetensors", "weight_dtype": "default"}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen3.5_9b_bf16.safetensors", "type": "moss_image", "device": "default"}},
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "flux2-vae.safetensors"}},
        "10": {
            "class_type": "LoraLoader",
            "inputs": {"model": ["1", 0], "clip": ["2", 0], "lora_name": r"moss\Munji_MOSSV1.safetensors", "strength_model": 0.95, "strength_clip": 0.95},
        },
        "11": {
            "class_type": "LoraLoader",
            "inputs": {"model": ["10", 0], "clip": ["10", 1], "lora_name": r"moss\moss-masterpieces-moss-timestep.safetensors", "strength_model": 0.35, "strength_clip": 0.35},
        },
        "30": {"class_type": "LoadImage", "inputs": {"image": "weapon_clean_white_bg.png"}},
        "20": {
            "class_type": "TextEncodeMOSSImageEdit",
            "inputs": {"clip": ["11", 1], "prompt": WEAPON_ANCHOR + pos, "edit_format": "ai-toolkit", "image_strength": 1.0, "images.image_0": ["30", 0]},
        },
        "21": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": COMMON_NEG}},
        "31": {"class_type": "LoadImage", "inputs": {"image": in_name}},
        "32": {"class_type": "VAEEncode", "inputs": {"pixels": ["31", 0], "vae": ["3", 0]}},
        "23": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["11", 0], "shift": 5.0}},
        "25": {
            "class_type": "KSampler",
            "inputs": {"model": ["23", 0], "positive": ["20", 0], "negative": ["21", 0], "latent_image": ["32", 0], "seed": seed, "steps": 28, "cfg": 4.0, "sampler_name": "er_sde", "scheduler": "beta", "denoise": denoise},
        },
        "26": {"class_type": "VAEDecode", "inputs": {"samples": ["25", 0], "vae": ["3", 0]}},
        "27": {"class_type": "SaveImage", "inputs": {"images": ["26", 0], "filename_prefix": f"weapon_s3/{tag}"}},
    }
    pid = post("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
    out_im, dt = wait_and_get(pid, tag)
    out_resized = out_im.resize(orig_im.size, Image.Resampling.LANCZOS)
    return Image.composite(out_resized, orig_im, mask_im), dt


CARDS = [
    {
        "id": "05_strike",
        "label": "5. Strike (打击)",
        "kind": "attack",
        "orig": Path("E:/桃乐丝1/projects/Mavuika/design/preview/09_首批9张核心牌_v1/05_strike_mavuika_1000x760.png"),
        "w": 1152, "h": 864, "seed": 992005,
        "comfy_s3": (1024, 768), "hx": 850, "hy": 265, "tx": 160, "ty": 480, "fade_tip": False, "denoise": 0.54,
        "pos": (
            f"masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            f"dynamic wide action composition with Mavuika positioned on the right third leaping sideways mid-air in full athletic motion, "
            f"cute confident playful anime face, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "long wavy fiery red hair with golden-yellow tips trailing behind, matte charcoal-black biker bodysuit with crimson trim, "
            "swinging the exact claymore greatsword from Picture 1 horizontally from right to left, "
            "carving one giant sweeping crescent slash arc of bright lemon-yellow flame with a crisp electric mint-cyan inner edge "
            "and retro circular halftone dots spanning across the left two-thirds of the canvas, "
            "clean warm coral-vermilion to cream-gold gradient background with one large pale golden sun disc, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, no text."
        ),
    },
    {
        "id": "07_fate_weaver",
        "label": "7. Fate Weaver Strike (织命重击)",
        "kind": "attack",
        "orig": Path("E:/桃乐丝1/projects/Mavuika/design/preview/09_首批9张核心牌_v1/07_fate_weaver_strike_1000x760.png"),
        "w": 1152, "h": 864, "seed": 992007,
        "comfy_s3": (1024, 768), "hx": 685, "hy": 330, "tx": 440, "ty": 680, "fade_tip": True, "denoise": 0.50,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "dramatic low-angle impact composition emphasizing heavy downward weight, "
            "Mavuika gripping the hilt dynamically in the upper-right mid-ground plunging the exact claymore greatsword from Picture 1 "
            "diagonally tip-first straight into the lower-center ground impact point, "
            f"cute determined anime face, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "fiery red-gold hair whipping upward from the shockwave, matte charcoal-black biker bodysuit, "
            "the impact point exploding symmetrically outward into one giant flat graphic sunburst fan of vermilion-orange "
            "and blazing lemon-yellow flame petals with retro circular halftone dots and crisp mint-cyan spark accents, "
            "stark deep charcoal-espresso dark background with one bright lemon-yellow concentric shockwave sun ring, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, no text."
        ),
    },
    {
        "id": "08_named_moment",
        "label": "8. The Named Moment (称名之刻)",
        "kind": "ancient",
        "orig": Path("E:/桃乐丝1/projects/Mavuika/design/preview/09_首批9张核心牌_v1/08_the_named_moment_606x852.png"),
        "w": 832, "h": 1152, "seed": 992008,
        "comfy_s3": (640, 896), "hx": 235, "hy": 320, "tx": 395, "ty": 38, "fade_tip": False, "denoise": 0.50,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "vertical full-bleed textless character illustration with completely blank uncluttered sky at the very top edge and clean uncluttered bottom margin, "
            "dramatic low-angle 3/4 thigh-up heroic upward pose with Mavuika raising the exact claymore greatsword from Picture 1 diagonally skyward, "
            f"cute radiant confident anime face looking upward, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "ultra-long cascading fiery red-gold hair streaming down like silk flame ribbons, matte charcoal-black biker bodysuit with gold zipper and crimson trim, "
            "one towering vertical flat graphic pillar of blazing lemon-yellow solar light with retro circular halftone dots "
            "and subtle 10% mint-cyan diamond glints rising behind the blade, "
            "clean deep midnight-indigo to blazing solar-gold vertical gradient sky backdrop with faint geometric sun-ring motif, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, completely textless."
        ),
    },
]


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    BRAIN_SHEET.parent.mkdir(parents=True, exist_ok=True)
    weapon_rgba, weapon_white = make_clean_weapon()

    rows_data = []
    for c in CARDS:
        cid, kind = c["id"], c["kind"]
        orig_im = Image.open(c["orig"]).convert("RGB")

        # 方案 1
        s1_raw, dt1 = run_scheme1(c["w"], c["h"], c["pos"], c["seed"], cid)
        if kind == "ancient":
            s1_big = center_crop_resize(s1_raw, 606, 852)
            s1_small = s1_big.resize((250, 350), Image.Resampling.LANCZOS)
            s1_big.save(OUT_DIR / f"{cid}_S1_606x852.png")
            s1_small.save(OUT_DIR / f"{cid}_S1_250x350.png")
        else:
            s1_big = center_crop_resize(s1_raw, 1000, 760)
            s1_small = s1_big.resize((250, 190), Image.Resampling.LANCZOS)
            s1_big.save(OUT_DIR / f"{cid}_S1_1000x760.png")
            s1_small.save(OUT_DIR / f"{cid}_S1_250x190.png")
        print(f"DONE {cid} S1 in {dt1:.1f}s", flush=True)

        # 方案 3
        placed_im, mask_im = place_weapon_and_mask(orig_im, weapon_rgba, c["hx"], c["hy"], c["tx"], c["ty"], c["fade_tip"])
        s3_big, dt3 = run_scheme3(placed_im, mask_im, orig_im, c["pos"], c["seed"] + 100, c["denoise"], c["comfy_s3"], cid)
        if kind == "ancient":
            s3_small = s3_big.resize((250, 350), Image.Resampling.LANCZOS)
            s3_big.save(OUT_DIR / f"{cid}_S3_606x852.png")
            s3_small.save(OUT_DIR / f"{cid}_S3_250x350.png")
        else:
            s3_small = s3_big.resize((250, 190), Image.Resampling.LANCZOS)
            s3_big.save(OUT_DIR / f"{cid}_S3_1000x760.png")
            s3_small.save(OUT_DIR / f"{cid}_S3_250x190.png")
        print(f"DONE {cid} S3 in {dt3:.1f}s", flush=True)

        rows_data.append((c, orig_im, s1_big, s3_big, dt1, dt3))

    # Build 3x3 contact sheet
    col_w, row_h = 840, 480
    top_h = 200
    sheet = Image.new("RGB", (3 * col_w + 60, top_h + len(rows_data) * row_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    draw.text((30, 14), "Official Weapon Ref (Orig vs Clean Cutout):", fill=(255, 220, 170))
    sheet.paste(Image.open(WEAPON_SRC).convert("RGB").resize((155, 155), Image.Resampling.LANCZOS), (30, 36))
    sheet.paste(weapon_white.resize((155, 155), Image.Resampling.LANCZOS), (205, 36))

    for r_idx, (c, orig_im, s1_big, s3_big, dt1, dt3) in enumerate(rows_data):
        y0 = top_h + r_idx * row_h
        cols = [
            ("09 Original (No Weapon Ref)", orig_im),
            (f"Scheme 1: Clean Ref Whole Gen ({dt1:.1f}s)", s1_big),
            (f"Scheme 3: Placed + Munji Blend ({dt3:.1f}s)", s3_big),
        ]
        for c_idx, (cname, cim) in enumerate(cols):
            x0 = 30 + c_idx * col_w
            draw.rectangle([x0, y0, x0 + col_w - 20, y0 + row_h - 20], fill=(34, 28, 30), outline=(90, 65, 55), width=2)
            draw.text((x0 + 18, y0 + 14), f"{c['label']} | {cname}", fill=(255, 220, 170))
            if c["kind"] == "ancient":
                sheet.paste(cim.resize((270, 380), Image.Resampling.LANCZOS), (x0 + 60, y0 + 48))
                sheet.paste(cim.resize((190, 266), Image.Resampling.LANCZOS), (x0 + 420, y0 + 110))
            else:
                sheet.paste(cim.resize((500, 380), Image.Resampling.LANCZOS), (x0 + 18, y0 + 48))
                sheet.paste(cim.resize((250, 190), Image.Resampling.LANCZOS), (x0 + 540, y0 + 110))

    sheet_path = OUT_DIR / "_00_本批接触表.png"
    sheet.save(sheet_path)
    shutil.copy2(sheet_path, BRAIN_SHEET)
    print("ALL DONE:", sheet_path)


if __name__ == "__main__":
    main()
