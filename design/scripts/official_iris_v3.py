# -*- coding: utf-8 -*-
"""玛薇卡官方金心太阳瞳精修引擎 v4.2（100% 全虹膜连续渐变＋零外描边黑圈＋后置上眼皮真实阴影＋零溢出＋零废弃依赖）。

核心特性：
1. 彻底删掉旧版 (v1/v2) 贴片外圈硬绘的深棕黑描边环 -> 零「裁切贴纸黑圈 / 双重轮廓」；
2. 彻底抛弃 v3 的外圈径向半透渐隐 -> 100% 完整覆盖整颗可见虹膜直至真实下睫毛线（由物理蓝通道墙 B>136 与原画外框墙 lum<118 精确截停），
   杜绝眼球底部残留原图荧光柠檬黄月牙的「两层色相割裂感」；
3. v4.2 阴影层序：上眼皮真实暗影在合成太阳芒之后施加，让上方太阳芒自然沉进上睫毛暗影里，绝不浮在睫毛外边；
4. 100% 独立模块：直接内置 ComfyUI 轻融调用（er_sde/beta, Munji 0.95, timestep 0.35, denoise=0.20），彻底脱离第 35 批旧脚本依赖。
"""
import json
import math
import sys
import time
import urllib.request
import uuid
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SCRIPTS_DIR = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
if str(SCRIPTS_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPTS_DIR))

COMFY_URL = "http://127.0.0.1:8188"
COMFY_IN = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/input")
COMFY_OUT = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/output")

LANCZOS = Image.Resampling.LANCZOS
BICUBIC = Image.Resampling.BICUBIC


def _comfy_post(path: str, payload: dict) -> dict:
    data = json.dumps(payload).encode("utf-8")
    req = urllib.request.Request(
        COMFY_URL + path,
        data=data,
        headers={"Content-Type": "application/json"},
    )
    with urllib.request.urlopen(req, timeout=30) as resp:
        return json.loads(resp.read().decode("utf-8"))


def _comfy_get(path: str) -> dict:
    with urllib.request.urlopen(COMFY_URL + path, timeout=30) as resp:
        return json.loads(resp.read().decode("utf-8"))


def render_unified_solo13_iris(size: int = 512, hl_side: str = "left") -> Image.Image:
    """绘制 100% 全虹膜统一连续渐变的官方 solo_13 金心太阳瞳：
    - 绝不画人工外圈黑描边（交由原画真实睫毛与虹膜外框自然收口）；
    - 全区域满不透明（alpha=255 覆盖至边界，由物理泛洪蒙版精确裁切贴合眼眶），彻底消灭底部残留原图亮黄断层；
    - 色相严格对照官方 ref_solo13_left_eye.png 与过审《横劈》《炎花》：上深酒红 -> 中赤红 -> 下暖炽金橙连续自然发光。
    """
    S = size
    cx = cy = S / 2.0
    R = S * 0.46  # 留出少量外延色域，确保即使虹膜略呈椭圆形也能 100% 满铺无空边

    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    dx = xx - cx
    dy = yy - cy
    y_norm = np.clip(dy / R, -1.15, 1.15)

    # 1. 全虹膜连续平滑渐变底色（上深酒红 -> 中纯正赤红 -> 中下炽橙 -> 下弧通透暖金，无任何硬折线或暗描边！）
    t = np.clip((y_norm + 0.90) / 1.85, 0.0, 1.0)
    stops = np.array([0.0, 0.34, 0.66, 0.88, 1.0], dtype=np.float32)
    cols = np.array(
        [
            [68, 14, 20],    # 上部上睫毛阴影深酒红
            [164, 24, 20],   # 中上部纯正玛薇卡赤红
            [224, 72, 20],   # 中下部炽烈朱橙
            [248, 148, 30],  # 底部暖金橙（与原画暖光和谐统一）
            [255, 186, 48],  # 最底缘柔和暖亮金弧
        ],
        dtype=np.float32,
    )
    iris_rgb = np.zeros((S, S, 3), dtype=np.float32)
    for c in range(3):
        iris_rgb[:, :, c] = np.interp(t, stops, cols[:, c])

    # 底部月牙柔光（模仿官方 solo_13 下弧柔和反光，色相完全同属暖橙金系，绝不偏荧光柠檬黄）
    crescent_dist = np.sqrt((dx / (R * 0.82)) ** 2 + ((dy - R * 0.58) / (R * 0.34)) ** 2)
    crescent = np.clip(1.0 - crescent_dist, 0.0, 1.0) ** 1.6
    glow_col = np.array([255, 172, 42], dtype=np.float32)
    iris_rgb = iris_rgb * (1.0 - crescent[:, :, None] * 0.42) + glow_col * (crescent[:, :, None] * 0.42)

    alpha = np.full((S, S), 255.0, dtype=np.float32)
    base_im = Image.fromarray(np.dstack([np.clip(iris_rgb, 0, 255), alpha]).astype(np.uint8), "RGBA")

    # 2. 官方 solo_13 核心纹样：8 道舒展暖金三角太阳芒 + 暖金星环 + 精致深酒红中环 + 亮金实心圆核
    sun_layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    draw = ImageDraw.Draw(sun_layer)

    r_inner = R * 0.30
    r_outer = R * 0.80
    half_ang = math.radians(12.2)
    for k in range(8):
        ang = k * (2.0 * math.pi / 8.0) + math.radians(22.5)
        tip = (cx + r_outer * math.cos(ang), cy + r_outer * math.sin(ang))
        p1 = (cx + r_inner * math.cos(ang - half_ang), cy + r_inner * math.sin(ang - half_ang))
        p2 = (cx + r_inner * math.cos(ang + half_ang), cy + r_inner * math.sin(ang + half_ang))
        ray_y = math.sin(ang)
        if ray_y < -0.25:
            ray_col = (205, 108, 32, 210)
        elif ray_y < 0.25:
            ray_col = (238, 152, 38, 228)
        else:
            ray_col = (255, 194, 52, 238)
        draw.polygon([p1, tip, p2], fill=ray_col)

    # 外暖金星环基底
    r_outer_ring = R * 0.40
    draw.ellipse([cx - r_outer_ring, cy - r_outer_ring, cx + r_outer_ring, cy + r_outer_ring], fill=(242, 152, 38, 240))

    # 标志性深暗酒红中环（略收精致，避免在中景眼里显得厚重）
    r_dark_ring = R * 0.305
    draw.ellipse([cx - r_dark_ring, cy - r_dark_ring, cx + r_dark_ring, cy + r_dark_ring], fill=(78, 14, 20, 255))

    # 标志性最中心亮金实心太阳圆核
    r_gold_core = R * 0.185
    draw.ellipse([cx - r_gold_core, cy - r_gold_core, cx + r_gold_core, cy + r_gold_core], fill=(255, 216, 56, 255))
    r_core_hi = R * 0.105
    draw.ellipse([cx - r_core_hi, cy - r_core_hi, cx + r_core_hi, cy + r_core_hi], fill=(255, 238, 136, 220))

    sun_layer = sun_layer.filter(ImageFilter.GaussianBlur(1.5))
    base_im = Image.alpha_composite(base_im, sun_layer)

    # 关键修复 (v4.2)：上眼皮真实投影暗部必须在合成太阳芒之后施加！让上方太阳芒自然沉进上睫毛暗影里，绝不浮在睫毛外边！
    comp_arr = np.array(base_im, dtype=np.float32)
    lid_sh = np.clip((y_norm + 0.52) / 0.56, 0.0, 1.0)
    lid_factor = (0.46 + 0.54 * (lid_sh ** 0.85))[:, :, None]
    comp_arr[:, :, :3] *= lid_factor
    base_im = Image.fromarray(np.clip(comp_arr, 0, 255).astype(np.uint8), "RGBA")

    # 3. 精致克制的眼缘白高光（贴合官方 solo_13 位置）
    hl = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    hdraw = ImageDraw.Draw(hl)
    hx = cx + (R * 0.56 if hl_side == "right" else -R * 0.56)
    hy = cy - R * 0.05
    hrx, hry = R * 0.14, R * 0.105
    hdraw.ellipse([hx - hrx, hy - hry, hx + hrx, hy + hry], fill=(255, 252, 246, 235))
    hl = hl.filter(ImageFilter.GaussianBlur(1.3))
    base_im = Image.alpha_composite(base_im, hl)

    return base_im


def extract_full_iris_mask_v4(
    im_rgb: Image.Image,
    cx: float,
    cy: float,
    rx: float,
    ry: float,
    min_x: int = 0,
    max_y: int = 9999,
) -> tuple:
    """100% 完整提取真实可见虹膜（绝不漏掉底部亮黄月牙！），严格止步于真实暗睫毛线与眼白/皮肤蓝通道墙。
    物理依据：
      - 任何红/橙/亮黄虹膜像素的蓝色通道 B 恒 < 128（即便最亮柠檬黄 RGB(255,240,65) 其 B=65！）
      - 眼白与淡桃色/腮红下眼睑皮肤的 B 通道恒 > 145
    """
    arr = np.array(im_rgb, dtype=np.float32)
    h, w, _ = arr.shape
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    mx = np.maximum(np.maximum(r, g), b)
    mn = np.minimum(np.minimum(r, g), b)
    sat = np.where(mx > 1e-5, (mx - mn) / np.maximum(mx, 1e-5), 0.0)
    lum = 0.299 * r + 0.587 * g + 0.114 * b

    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    # 包络椭圆放大至 1.18x / 1.28x，绝不人为截断底部亮黄下弧，全权交由真实像素墙精确截停！
    ell_tight = ((xx - cx) / max(rx, 1.0)) ** 2 + ((yy - cy) / max(ry, 1.0)) ** 2
    ell_bound = ((xx - cx) / max(rx * 1.18, 1.0)) ** 2 + ((yy - cy) / max(ry * 1.28, 1.0)) ** 2

    # 真实暖色虹膜像素（红、橙、亮黄）及虹膜上缘品红反光：低蓝高红或高红紫饱和，100% 放行不留残色！
    is_vivid_iris = ((r > 135) & (b < 130) & (r > b * 1.35) & (sat > 0.30)) | (
        (r > 155) & (r > g * 1.45) & (sat > 0.32) & (ell_tight <= 0.96)
    )
    # 眼白与淡桃色皮肤墙：蓝通道高 (B > 136) 或无饱和亮白 (sat < 0.25 & mx > 175)，但放行虹膜内部白高光 (ell_tight <= 0.72)
    is_skin_or_sclera = ((b > 136) | ((sat < 0.25) & (mx > 175))) & (ell_tight > 0.72) & (~is_vivid_iris)
    # 关键：保留原画自带的 1px 深暖棕手绘虹膜外描边与上下睫毛线 (lum < 118)，绝不吃掉原画外框线，同时 100% 吃掉高亮度黄月牙 (lum>170)！
    is_lash_wall = (lum < 118) & (~((r > 135) & (r > b * 1.75) & (sat > 0.50))) & (ell_tight >= 0.52)

    passable = (ell_bound <= 1.0) & (xx >= min_x) & (yy <= max_y) & (~is_skin_or_sclera) & (~is_lash_wall)

    seeds = []
    for fx, fy in [(0, 0), (0, 0.25), (0, 0.55), (-0.25, 0.15), (0.25, 0.15), (0, -0.15), (-0.20, 0.45), (0.20, 0.45)]:
        nx, ny = int(round(cx + fx * rx)), int(round(cy + fy * ry))
        if 0 <= ny < h and 0 <= nx < w and passable[ny, nx]:
            seeds.append((ny, nx))

    mask = np.zeros((h, w), dtype=np.uint8)
    q = deque()
    for pt in seeds:
        if mask[pt[0], pt[1]] == 0:
            mask[pt[0], pt[1]] = 255
            q.append(pt)
    while q:
        py, px = q.popleft()
        for ddy, ddx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            ny, nx = py + ddy, px + ddx
            if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] == 0 and passable[ny, nx]:
                mask[ny, nx] = 255
                q.append((ny, nx))

    # 填平虹膜内部单像素孤立高光孔洞（闭运算，不外扩过边界），仅做 0.55px 抗锯齿柔边并钳制在皮肤墙内
    closed = Image.fromarray(mask, "L").filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
    c_arr = np.where((~is_skin_or_sclera) & (yy <= max_y) & (xx >= min_x), np.array(closed), 0).astype(np.uint8)
    soft = np.array(Image.fromarray(c_arr, "L").filter(ImageFilter.GaussianBlur(0.55)), dtype=np.float32)
    soft = np.where((~is_skin_or_sclera) & (yy <= max_y) & (xx >= min_x), soft, 0.0)
    return Image.fromarray(np.clip(soft, 0, 255).astype(np.uint8), "L"), (c_arr > 0)


def apply_official_iris_v3(
    orig_rgb: Image.Image,
    eyes: list,
    angle_deg: float,
    hl_side: str,
) -> tuple:
    """保持函数名兼容：100% 全虹膜统一连续渐变换瞳（v4.0 核心）。"""
    im = orig_rgb.convert("RGBA")
    iris_hd = render_unified_solo13_iris(size=512, hl_side=hl_side)
    if abs(angle_deg) > 1.0:
        iris_hd = iris_hd.rotate(angle_deg, resample=BICUBIC)

    combined_mask = np.zeros((orig_rgb.height, orig_rgb.width), dtype=np.float32)
    for (cx, cy, rx, ry, min_x, max_y) in eyes:
        mask_im, _ = extract_full_iris_mask_v4(orig_rgb, cx, cy, rx, ry, min_x, max_y)
        m_arr = np.array(mask_im, dtype=np.float32) / 255.0

        # 按实测完整虹膜尺寸 2.18x 缩放满铺，让太阳芒与下弧暖光完整贴合到真实下睫毛线！
        w, h = int(round(rx * 2.18)), int(round(ry * 2.18))
        iris_scaled = iris_hd.resize((w, h), LANCZOS)

        patch = Image.new("RGBA", im.size, (0, 0, 0, 0))
        patch.paste(iris_scaled, (int(round(cx - w / 2.0)), int(round(cy - h / 2.0))), iris_scaled)

        p_arr = np.array(patch, dtype=np.float32)
        p_arr[:, :, 3] = m_arr * 255.0
        combined_mask = np.maximum(combined_mask, m_arr)

        patch_masked = Image.fromarray(np.clip(p_arr, 0, 255).astype(np.uint8), "RGBA")
        im = Image.alpha_composite(im, patch_masked)

    comb_mask_im = Image.fromarray(np.clip(combined_mask * 255.0, 0, 255).astype(np.uint8), "L")
    return im.convert("RGB"), comb_mask_im


def soft_blend_v3(
    raw_rgb: Image.Image,
    orig_rgb: Image.Image,
    iris_mask_im: Image.Image,
    crop_box: tuple,
    key: str,
    seed: int,
    denoise: float = 0.20,
) -> tuple:
    """调用本地 ComfyUI 眼内轻融（严格只贴回全虹膜蒙版内部，绝不外溢，笔触质感 100% 融入原画）。"""
    x0, y0, x1, y1 = crop_box
    crop = raw_rgb.crop((x0, y0, x1, y1))
    cw, ch = crop.size
    in_name = f"iris_v42_{key}.png"
    crop.resize((512, 512), LANCZOS).save(COMFY_IN / in_name)

    pos = (
        "@muji_style, mavuika (genshin impact), close-up anime eyes, clean pale-cream flat skin, "
        "colored warm-brown lineart, symmetrical fiery crimson-red eyes with bright solid golden-yellow center pupil, "
        "dark maroon inner ring and warm golden-orange 8-ray sunburst pattern, flat matte cel shading"
    )
    neg = "worst quality, low quality, blurry, deformed, 3d, photorealistic, glossy, thick black outlines"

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
        "20": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": pos}},
        "21": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": neg}},
        "30": {"class_type": "LoadImage", "inputs": {"image": in_name}},
        "31": {"class_type": "VAEEncode", "inputs": {"pixels": ["30", 0], "vae": ["3", 0]}},
        "23": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["11", 0], "shift": 5.0}},
        "25": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["23", 0], "positive": ["20", 0], "negative": ["21", 0], "latent_image": ["31", 0],
                "seed": seed, "steps": 24, "cfg": 3.5, "sampler_name": "er_sde", "scheduler": "beta", "denoise": denoise,
            },
        },
        "26": {"class_type": "VAEDecode", "inputs": {"samples": ["25", 0], "vae": ["3", 0]}},
        "27": {"class_type": "SaveImage", "inputs": {"images": ["26", 0], "filename_prefix": f"iris_v42/{key}"}},
    }

    t0 = time.time()
    pid = _comfy_post("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
    out_512 = None
    while time.time() - t0 < 300:
        hist = _comfy_get(f"/history/{pid}")
        if pid in hist:
            st = hist[pid].get("status", {})
            if st.get("status_str") == "success":
                for out in hist[pid].get("outputs", {}).values():
                    for img in out.get("images", []):
                        src = COMFY_OUT / img.get("subfolder", "") / img["filename"]
                        out_512 = Image.open(src).convert("RGB")
                        break
                break
            raise RuntimeError(f"Failed official blend {key}: {st}")
        time.sleep(1.0)
    if out_512 is None:
        raise TimeoutError(f"Timed out official blend {key}")

    blended_crop = out_512.resize((cw, ch), LANCZOS)
    full_blend = orig_rgb.copy()
    full_blend.paste(blended_crop, (x0, y0))
    # 严格使用全虹膜蒙版贴回原图，睫毛、眼白、眼皮、红发 100% 原封不动！
    return Image.composite(full_blend, orig_rgb, iris_mask_im), time.time() - t0
