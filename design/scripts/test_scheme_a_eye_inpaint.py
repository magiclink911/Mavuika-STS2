# -*- coding: utf-8 -*-
"""方案 A 单张试验：纯原生 AI 裁眼放大到 512x512 + 对照 solo_13 官图眼部局部重绘 (denoise 0.50/0.65/0.80)"""
import json
import shutil
import time
import urllib.error
import urllib.request
import uuid
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

HOST = "http://127.0.0.1:8188"
COMFY_IN = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/input")
COMFY_OUT = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/output")
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/07_方案A_原生AI裁眼重绘测试")
BRAIN_SHEET = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/scheme_a_eye_redraw.png"
)

REF_13 = Path("E:/桃乐丝1/projects/Mavuika/ref/mavuika_solo/solo_13.png")
TARGET_SRC = Path(
    "E:/桃乐丝1/projects/Mavuika/design/preview/05_黄金配方修瞳首测_Munji095_v3/02_defend_skill_eyefix_1000x760.png"
)

EYE_CX, EYE_CY = 549, 216
CROP_BOX = (477, 144, 621, 288)  # 144x144 square around right eye

POS = (
    "Use the exact Mavuika solar-sunburst eye iris pattern shown in Picture 1 — "
    "deep dark-crimson upper iris fading into bright golden-yellow lower iris, "
    "with a small dark-red center pupil dot surrounded by a crisp golden inner ring and 8 sharp radiating golden sunbeams — "
    "painted natively in clean flat matte pop-anime cel style with colored warm-brown lineart, "
    "preserving the exact anime eye shape, gaze direction, eyelashes, clean pale-cream flat skin, and amber-gold sunglasses above."
)
NEG = (
    "worst quality, low quality, blurry, deformed, 3d, photorealistic, glossy, "
    "star-shaped pupil, 4-point star pupil, hollow target ring, thick black outlines, cross-eyed, extra eyes"
)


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


def run_eye_inpaint(ref_name, target_name, denoise, tag):
    prefix = f"scheme_a_eye_redraw/{tag}"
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
                "strength_model": 0.85,
                "strength_clip": 0.85,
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
        "30": {"class_type": "LoadImage", "inputs": {"image": ref_name}},
        "20": {
            "class_type": "TextEncodeMOSSImageEdit",
            "inputs": {
                "clip": ["11", 1],
                "prompt": POS,
                "edit_format": "ai-toolkit",
                "image_strength": 1.0,
                "images.image_0": ["30", 0],
            },
        },
        "21": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": NEG}},
        "31": {"class_type": "LoadImage", "inputs": {"image": target_name}},
        "32": {"class_type": "VAEEncode", "inputs": {"pixels": ["31", 0], "vae": ["3", 0]}},
        "23": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["11", 0], "shift": 5.0}},
        "25": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["23", 0],
                "positive": ["20", 0],
                "negative": ["21", 0],
                "latent_image": ["32", 0],
                "seed": 990701,
                "steps": 28,
                "cfg": 4.0,
                "sampler_name": "er_sde",
                "scheduler": "beta",
                "denoise": denoise,
            },
        },
        "26": {"class_type": "VAEDecode", "inputs": {"samples": ["25", 0], "vae": ["3", 0]}},
        "27": {"class_type": "SaveImage", "inputs": {"images": ["26", 0], "filename_prefix": prefix}},
    }

    t0 = time.time()
    pid = post("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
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
        time.sleep(1.0)
    raise TimeoutError(f"Timed out {tag}")


def zoom_eye(im, scale=4):
    c = im.crop((EYE_CX - 36, EYE_CY - 28, EYE_CX + 36, EYE_CY + 28))
    return c.resize((c.width * scale, c.height * scale), Image.Resampling.NEAREST)


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    BRAIN_SHEET.parent.mkdir(parents=True, exist_ok=True)

    # 1. Prepare 512x512 solo_13 right eye reference
    ref_im = Image.open(REF_13).convert("RGB").crop((735, 385, 875, 525)).resize((512, 512), Image.Resampling.LANCZOS)
    ref_name = "ref_solo13_right_eye.png"
    ref_im.save(COMFY_IN / ref_name)
    ref_im.save(OUT_DIR / "_ref_solo13_eye.png")

    # 2. Prepare 512x512 target eye crop
    orig = Image.open(TARGET_SRC).convert("RGB")
    x0, y0, x1, y1 = CROP_BOX
    cw, ch = x1 - x0, y1 - y0
    target_crop = orig.crop(CROP_BOX).resize((512, 512), Image.Resampling.LANCZOS)
    target_name = "target_02_defend_eye_512.png"
    target_crop.save(COMFY_IN / target_name)

    # Soft ellipse mask for pasting back only the eye socket
    mask_full = Image.new("L", orig.size, 0)
    ImageDraw.Draw(mask_full).ellipse(
        [EYE_CX - 26, EYE_CY - 17, EYE_CX + 26, EYE_CY + 17],
        fill=255,
    )
    mask_full = mask_full.filter(ImageFilter.GaussianBlur(3.5))

    variants = [
        ("A1_d50", "A1 (denoise 0.50)", 0.50),
        ("A2_d65", "A2 (denoise 0.65)", 0.65),
        ("A3_d80", "A3 (denoise 0.80)", 0.80),
    ]

    cols = [("Original", orig, target_crop, 0.0)]
    for tag, label, den in variants:
        raw_512, dt = run_eye_inpaint(ref_name, target_name, den, tag)
        raw_512.save(OUT_DIR / f"_raw_512_{tag.split('_')[1]}.png")

        patch_144 = raw_512.resize((cw, ch), Image.Resampling.LANCZOS)
        full_cand = orig.copy()
        full_cand.paste(patch_144, (x0, y0))
        blended = Image.composite(full_cand, orig, mask_full)

        blended.save(OUT_DIR / f"02_defend_{tag}_1000x760.png")
        blended.resize((250, 190), Image.Resampling.LANCZOS).save(OUT_DIR / f"02_defend_{tag}_250x190.png")
        print(f"DONE {tag} in {dt:.1f}s", flush=True)
        cols.append((f"{label} ({dt:.1f}s)", blended, raw_512, dt))

    # Build 4-column comparison contact sheet
    col_w = 560
    top_h = 180
    body_h = 760
    sheet = Image.new("RGB", (4 * col_w + 40, top_h + body_h + 40), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    draw.text((20, 12), "Official Reference Eye (solo_13 cropped & 512x512):", fill=(255, 220, 170))
    sheet.paste(ref_im.resize((140, 140), Image.Resampling.LANCZOS), (20, 34))

    for idx, (title, cim, raw512, _) in enumerate(cols):
        cx0 = 20 + idx * col_w
        cy0 = top_h
        draw.rectangle([cx0, cy0, cx0 + col_w - 16, cy0 + body_h - 16], fill=(34, 28, 30), outline=(90, 65, 55), width=2)
        draw.text((cx0 + 14, cy0 + 10), title, fill=(255, 220, 170))

        # Full card preview 516x392
        sheet.paste(cim.resize((516, 392), Image.Resampling.LANCZOS), (cx0 + 14, cy0 + 36))

        # 250x190 hand thumb
        sheet.paste(cim.resize((250, 190), Image.Resampling.LANCZOS), (cx0 + 14, cy0 + 440))

        # 4x eye zoom
        ez = zoom_eye(cim, scale=4)
        ez.thumbnail((250, 190), Image.Resampling.NEAREST)
        sheet.paste(ez, (cx0 + 280, cy0 + 440))

        # Raw 512 crop preview
        draw.text((cx0 + 14, cy0 + 640), "Raw 512x512 Eye Output:", fill=(200, 190, 185))
        sheet.paste(raw512.resize((96, 96), Image.Resampling.LANCZOS), (cx0 + 210, cy0 + 638))

    sheet_path = OUT_DIR / "_00_本批接触表.png"
    sheet.save(sheet_path)
    shutil.copy2(sheet_path, BRAIN_SHEET)
    print("ALL DONE:", sheet_path)


if __name__ == "__main__":
    main()
