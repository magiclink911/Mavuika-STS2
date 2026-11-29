# -*- coding: utf-8 -*-
"""方案 B 试验：高精火神太阳瞳矢量模板精准贴合 (B1) + 本地 ComfyUI 极低幅轻融 (B2)"""
import json
import math
import shutil
import time
import urllib.error
import urllib.request
import uuid
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HOST = "http://127.0.0.1:8188"
COMFY_IN = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/input")
COMFY_OUT = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/output")
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/06_方案B_火神太阳瞳精修测试")
BRAIN_SHEET = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/scheme_b_eye_test.png"
)

REF_13 = Path("E:/桃乐丝1/projects/Mavuika/ref/mavuika_solo/solo_13.png")
REF_07 = Path("E:/桃乐丝1/projects/Mavuika/ref/mavuika_solo/solo_07.jpg")

TARGETS = [
    {
        "id": "02_defend_skill",
        "label": "02_defend_skill (Wink · Right Eye)",
        "src": Path(
            "E:/桃乐丝1/projects/Mavuika/design/preview/05_黄金配方修瞳首测_Munji095_v3/02_defend_skill_eyefix_1000x760.png"
        ),
        "eyes": [(549, 216, 16, 14)],
        "crop_box": (460, 140, 640, 320),  # 180x180 square around eye
        "hl_side": "right",
    },
    {
        "id": "01_pyro_power",
        "label": "01_pyro_power (Front · Both Eyes)",
        "src": Path(
            "E:/桃乐丝1/projects/Mavuika/design/preview/05_黄金配方修瞳首测_Munji095_v3/01_pyro_power_eyefix_1000x760.png"
        ),
        "eyes": [(435, 382, 17, 16), (569, 381, 17, 16)],
        "crop_box": (370, 250, 630, 510),  # 260x260 square around both eyes
        "hl_side": "right",
    },
    {
        "id": "05_nightsoul_burst",
        "label": "05_nightsoul_burst (3/4 · Both Eyes)",
        "src": Path(
            "E:/桃乐丝1/projects/Mavuika/design/preview/05_黄金配方修瞳首测_Munji095_v3/05_nightsoul_burst_1000x760.png"
        ),
        "eyes": [(524, 277, 18, 17), (665, 270, 18, 17)],
        "crop_box": (450, 150, 730, 430),  # 280x280 square around both eyes
        "hl_side": "right",
    },
]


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


def render_mavuika_sun_iris(size=512, hl_side="right"):
    """按 solo_13.png 官图构造 4x 超采样火神太阳瞳：上半深酒红、下半炽橙明黄 + 8道尖锐金芒 + 细金环 + 中心暗红实心圆核"""
    S = size
    cx = cy = S / 2.0
    R = S * 0.48

    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    dx = xx - cx
    dy = yy - cy
    dist = np.sqrt(dx * dx + dy * dy)
    r_norm = dist / R
    # y_norm: -1 at top, +1 at bottom
    y_norm = np.clip(dy / R, -1.0, 1.0)

    # 虹膜垂直渐变：上深暗酒红 -> 中赤橙 -> 下亮金黄
    # t from 0 (top) to 1 (bottom)
    t = np.clip((y_norm + 0.85) / 1.70, 0.0, 1.0)
    # Piecewise RGB stops
    # 0.00: (92, 14, 20)   deep wine red
    # 0.42: (168, 32, 22)  rich crimson
    # 0.68: (232, 92, 20)  fiery orange
    # 1.00: (255, 224, 58) bright solar yellow
    stops = np.array([0.0, 0.42, 0.68, 1.0], dtype=np.float32)
    cols = np.array(
        [
            [92, 14, 20],
            [168, 32, 22],
            [232, 92, 20],
            [255, 224, 58],
        ],
        dtype=np.float32,
    )
    iris_rgb = np.zeros((S, S, 3), dtype=np.float32)
    for c in range(3):
        iris_rgb[:, :, c] = np.interp(t, stops, cols[:, c])

    # 顶部上睫毛柔和投影阴影
    top_shadow = np.clip((y_norm + 0.55) / 0.55, 0.0, 1.0)
    shadow_factor = 0.72 + 0.28 * top_shadow
    iris_rgb *= shadow_factor[:, :, None]

    # 细暗棕红虹膜外圈轮廓
    rim_mask = np.clip((r_norm - 0.86) / 0.14, 0.0, 1.0)
    rim_col = np.array([62, 16, 18], dtype=np.float32)
    iris_rgb = iris_rgb * (1.0 - rim_mask[:, :, None] * 0.75) + rim_col * (rim_mask[:, :, None] * 0.75)

    # Alpha mask for circle
    alpha = np.clip((1.0 - r_norm) * R * 0.5 + 0.5, 0.0, 1.0) * 255.0
    rgba = np.dstack([np.clip(iris_rgb, 0, 255), alpha]).astype(np.uint8)
    base_im = Image.fromarray(rgba, "RGBA")

    # 绘制核心 8 道尖锐太阳芒 + 细金环 + 中心暗红实心圆核
    sun_layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    draw = ImageDraw.Draw(sun_layer)

    # 8 rays extending from r=0.22R to r=0.86R
    n_rays = 8
    r_inner = R * 0.20
    r_outer = R * 0.86
    half_base_ang = math.radians(12.5)
    for k in range(n_rays):
        ang = k * (2.0 * math.pi / n_rays)
        tip = (cx + r_outer * math.cos(ang), cy + r_outer * math.sin(ang))
        p1 = (cx + r_inner * math.cos(ang - half_base_ang), cy + r_inner * math.sin(ang - half_base_ang))
        p2 = (cx + r_inner * math.cos(ang + half_base_ang), cy + r_inner * math.sin(ang + half_base_ang))
        draw.polygon([p1, tip, p2], fill=(255, 224, 52, 245))

    # 细亮金环
    r_ring = R * 0.34
    draw.ellipse(
        [cx - r_ring, cy - r_ring, cx + r_ring, cy + r_ring],
        fill=(255, 218, 46, 255),
    )
    # 中心深暗红实心小圆核
    r_core = R * 0.17
    draw.ellipse(
        [cx - r_core, cy - r_core, cx + r_core, cy + r_core],
        fill=(104, 16, 22, 255),
    )

    # 叠加太阳纹到虹膜
    base_im = Image.alpha_composite(base_im, sun_layer)

    # 洁白高光点（小巧锐利，不遮挡太阳中心）
    hl_layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    hdraw = ImageDraw.Draw(hl_layer)
    hx = cx + (R * 0.36 if hl_side == "right" else -R * 0.36)
    hy = cy - R * 0.34
    hr = R * 0.14
    hdraw.ellipse([hx - hr, hy - hr * 0.88, hx + hr, hy + hr * 0.88], fill=(255, 253, 248, 245))
    # 微小次高光
    hx2 = cx - (R * 0.32 if hl_side == "right" else -R * 0.32)
    hy2 = cy + R * 0.42
    hr2 = R * 0.06
    hdraw.ellipse([hx2 - hr2, hy2 - hr2, hx2 + hr2, hy2 + hr2], fill=(255, 248, 220, 170))

    base_im = Image.alpha_composite(base_im, hl_layer)
    return base_im


def extract_iris_mask(im_rgb, cx, cy, rx, ry):
    """提取原图眼眶内的真实虹膜可见区域，自动避开眼白、深色睫毛线稿与皮肤/刘海"""
    arr = np.array(im_rgb, dtype=np.float32)
    H, W, _ = arr.shape
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    ell = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
    inside_ell = ell <= 1.0

    R, G, B = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    mx = np.maximum(np.maximum(R, G), B)
    mn = np.minimum(np.minimum(R, G), B)
    sat = np.where(mx > 1e-5, (mx - mn) / mx, 0.0)

    # 虹膜像素特征：非暗黑睫毛(mx > 78)、且为暖色高饱和像素(sat > 0.28 且 R >= B + 18)
    # 或者落在中心小椭圆内的高亮白高光/中心环(ell <= 0.48 且 mx > 95)
    is_not_lash = mx > 78
    is_warm_iris = (sat > 0.28) & ((R - B) > 18) & is_not_lash
    is_inner_pupil = (ell <= 0.48) & is_not_lash
    # 排除最外圈白色眼白（低饱和高亮度且在偏外围）
    is_sclera = (sat < 0.16) & (mx > 215) & (ell > 0.42)

    raw_mask = inside_ell & (is_warm_iris | is_inner_pupil) & (~is_sclera)
    mask_im = Image.fromarray((raw_mask.astype(np.uint8) * 255), "L")
    # 轻微闭运算(MaxFilter->MinFilter)填平高光小孔，再做0.7px抗锯齿羽化
    mask_im = mask_im.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
    mask_im = mask_im.filter(ImageFilter.GaussianBlur(0.75))
    return mask_im


def apply_scheme_b1(src_path, eyes, hl_side="right"):
    im = Image.open(src_path).convert("RGBA")
    iris_hd = render_mavuika_sun_iris(size=512, hl_side=hl_side)
    rgb_for_mask = im.convert("RGB")

    for (cx, cy, rx, ry) in eyes:
        mask = extract_iris_mask(rgb_for_mask, cx, cy, rx, ry)
        w, h = int(round(rx * 2.08)), int(round(ry * 2.08))
        iris_scaled = iris_hd.resize((w, h), Image.Resampling.LANCZOS)

        patch = Image.new("RGBA", im.size, (0, 0, 0, 0))
        patch.paste(iris_scaled, (int(round(cx - w / 2.0)), int(round(cy - h / 2.0))), iris_scaled)

        # 用提取的眼眶虹膜遮罩裁切 patch alpha
        p_arr = np.array(patch, dtype=np.float32)
        m_arr = np.array(mask, dtype=np.float32) / 255.0
        p_arr[:, :, 3] *= m_arr
        patch_masked = Image.fromarray(np.clip(p_arr, 0, 255).astype(np.uint8), "RGBA")
        im = Image.alpha_composite(im, patch_masked)

    return im.convert("RGB")


def run_comfy_eye_blend(b1_im, crop_box, target_id, eyes):
    """B2：将 B1 眼部正方形裁切放大到 512x512 送本地 ComfyUI 做 denoise=0.22 极低幅轻融，再仅贴回眼眶周围"""
    x0, y0, x1, y1 = crop_box
    crop = b1_im.crop((x0, y0, x1, y1))
    cw, ch = crop.size
    crop_512 = crop.resize((512, 512), Image.Resampling.LANCZOS)

    in_name = f"scheme_b_eye_{target_id}.png"
    crop_512.save(COMFY_IN / in_name)

    pos = (
        "masterpiece, best quality, @muji_style, mavuika (genshin impact), close-up anime eyes, "
        "clean pale-cream flat skin, colored warm-brown lineart, fiery red-gold sun-burst solar pupils, "
        "flat matte pop-anime graphic design, subtle Risograph paper grain texture"
    )
    neg = "worst quality, low quality, blurry, deformed, 3d, photorealistic, glossy, thick black outlines"
    prefix = f"scheme_b_eye_test/{target_id}_b2"

    graph = {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": "moss_image_base_bf16.safetensors", "weight_dtype": "default"}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen3.5_9b_bf16.safetensors", "type": "moss_image", "device": "default"}},
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "flux2-vae.safetensors"}},
        "10": {
            "class_type": "LoraLoader",
            "inputs": {
                "model": ["1", 0],
                "clip": ["2", 0],
                "lora_name": r"moss\Munji_MOSSV1.safetensors",
                "strength_model": 0.95,
                "strength_clip": 0.95,
            },
        },
        "11": {
            "class_type": "LoraLoader",
            "inputs": {
                "model": ["10", 0],
                "clip": ["10", 1],
                "lora_name": r"moss\moss-masterpieces-moss-timestep.safetensors",
                "strength_model": 0.35,
                "strength_clip": 0.35,
            },
        },
        "20": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": pos}},
        "21": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": neg}},
        "30": {"class_type": "LoadImage", "inputs": {"image": in_name}},
        "31": {"class_type": "VAEEncode", "inputs": {"pixels": ["30", 0], "vae": ["3", 0]}},
        "23": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["11", 0], "shift": 5.0}},
        "25": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["23", 0],
                "positive": ["20", 0],
                "negative": ["21", 0],
                "latent_image": ["31", 0],
                "seed": 990601,
                "steps": 24,
                "cfg": 3.5,
                "sampler_name": "er_sde",
                "scheduler": "beta",
                "denoise": 0.22,
            },
        },
        "26": {"class_type": "VAEDecode", "inputs": {"samples": ["25", 0], "vae": ["3", 0]}},
        "27": {"class_type": "SaveImage", "inputs": {"images": ["26", 0], "filename_prefix": prefix}},
    }

    t0 = time.time()
    pid = post("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
    blended_512 = None
    while time.time() - t0 < 300:
        hist = get(f"/history/{pid}")
        if pid in hist:
            st = hist[pid].get("status", {})
            if st.get("status_str") == "success":
                for out in hist[pid].get("outputs", {}).values():
                    for img in out.get("images", []):
                        src = COMFY_OUT / img.get("subfolder", "") / img["filename"]
                        blended_512 = Image.open(src).convert("RGB")
                        break
                break
            raise RuntimeError(f"Failed B2 {target_id}: {json.dumps(st, ensure_ascii=False)}")
        time.sleep(1.0)
    if blended_512 is None:
        raise TimeoutError(f"Timed out B2 {target_id}")

    blended_crop = blended_512.resize((cw, ch), Image.Resampling.LANCZOS)
    # 只在每只眼睛稍外扩的局部软椭圆区域贴回 B1（保护刘海与整体皮肤）
    out_im = b1_im.copy()
    mask_full = Image.new("L", out_im.size, 0)
    mdraw = ImageDraw.Draw(mask_full)
    for (cx, cy, rx, ry) in eyes:
        mdraw.ellipse([cx - rx * 1.45, cy - ry * 1.45, cx + rx * 1.45, cy + ry * 1.45], fill=255)
    mask_full = mask_full.filter(ImageFilter.GaussianBlur(4.0))

    full_blend = out_im.copy()
    full_blend.paste(blended_crop, (x0, y0))
    return Image.composite(full_blend, out_im, mask_full), time.time() - t0


def zoom_eyes(im, eyes, scale=4):
    xs = [cx - rx * 2.2 for cx, _, rx, _ in eyes] + [cx + rx * 2.2 for cx, _, rx, _ in eyes]
    ys = [cy - ry * 2.0 for _, cy, _, ry in eyes] + [cy + ry * 2.0 for _, cy, _, ry in eyes]
    x0, y0, x1, y1 = int(min(xs)), int(min(ys)), int(max(xs)), int(max(ys))
    c = im.crop((x0, y0, x1, y1))
    return c.resize((c.width * scale, c.height * scale), Image.Resampling.NEAREST)


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    BRAIN_SHEET.parent.mkdir(parents=True, exist_ok=True)

    # Save standalone iris preview
    iris_sample = render_mavuika_sun_iris(512, "right")
    iris_sample.save(OUT_DIR / "_iris_template_512.png")

    rows_data = []
    for t in TARGETS:
        tid = t["id"]
        orig = Image.open(t["src"]).convert("RGB")
        b1 = apply_scheme_b1(t["src"], t["eyes"], t["hl_side"])
        b1_path = OUT_DIR / f"{tid}_B1_1000x760.png"
        b1.save(b1_path)
        b1.resize((250, 190), Image.Resampling.LANCZOS).save(OUT_DIR / f"{tid}_B1_250x190.png")

        b2, dt = run_comfy_eye_blend(b1, t["crop_box"], tid, t["eyes"])
        b2_path = OUT_DIR / f"{tid}_B2_1000x760.png"
        b2.save(b2_path)
        b2.resize((250, 190), Image.Resampling.LANCZOS).save(OUT_DIR / f"{tid}_B2_250x190.png")
        print(f"DONE {tid}: B1 + B2 ({dt:.1f}s)", flush=True)
        rows_data.append((t, orig, b1, b2))

    # Build comparison sheet
    col_w, row_h = 660, 420
    top_h = 190
    sheet = Image.new("RGB", (3 * col_w + 40, top_h + len(rows_data) * row_h + 40), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    # Top bar: Official solo_13 eye ref + solo_07 + Template 512
    draw.text((20, 12), "Official Reference (solo_13 / solo_07) & Vector Sun Iris Template:", fill=(255, 220, 170))
    r13 = Image.open(REF_13).convert("RGB").crop((740, 390, 1080, 500)).resize((460, 148), Image.Resampling.LANCZOS)
    r07 = Image.open(REF_07).convert("RGB").crop((380, 390, 680, 530)).resize((310, 148), Image.Resampling.LANCZOS)
    tpl = Image.new("RGB", (148, 148), (34, 28, 30))
    tpl_fg = iris_sample.resize((148, 148), Image.Resampling.LANCZOS)
    tpl.paste(tpl_fg, (0, 0), tpl_fg)
    sheet.paste(r13, (20, 34))
    sheet.paste(r07, (500, 34))
    sheet.paste(tpl, (830, 34))

    for r_idx, (t, orig, b1, b2) in enumerate(rows_data):
        y0 = top_h + r_idx * row_h
        cols = [
            ("Original", orig),
            ("B1: Vector Sun Iris (Exact)", b1),
            ("B2: B1 + ComfyUI Soft Blend (0.22)", b2),
        ]
        for c_idx, (cname, cim) in enumerate(cols):
            x0 = 20 + c_idx * col_w
            draw.rectangle([x0, y0, x0 + col_w - 16, y0 + row_h - 16], fill=(34, 28, 30), outline=(90, 65, 55), width=2)
            draw.text((x0 + 14, y0 + 10), f"{t['label']} | {cname}", fill=(255, 220, 170))

            # Main preview 360x274
            main_prev = cim.resize((360, 274), Image.Resampling.LANCZOS)
            sheet.paste(main_prev, (x0 + 14, y0 + 36))

            # Hand thumbnail 250x190
            hand = cim.resize((250, 190), Image.Resampling.LANCZOS)
            sheet.paste(hand, (x0 + 386, y0 + 36))

            # 4x Eye zoom
            ez = zoom_eyes(cim, t["eyes"], scale=4)
            ez.thumbnail((250, 150), Image.Resampling.NEAREST)
            sheet.paste(ez, (x0 + 386, y0 + 236))

    sheet_path = OUT_DIR / "_00_本批接触表.png"
    sheet.save(sheet_path)
    shutil.copy2(sheet_path, BRAIN_SHEET)
    print("ALL DONE:", sheet_path)


if __name__ == "__main__":
    main()
