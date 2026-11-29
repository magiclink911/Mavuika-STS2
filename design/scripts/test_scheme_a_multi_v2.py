# -*- coding: utf-8 -*-
"""方案 A (denoise 0.65) 多卡点睛验证：火神形态 / 原版防御 / 夜魂 / 大剑重击"""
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
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/08_方案A_多卡点睛验证")
BRAIN_SHEET = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/scheme_a_multi_v2.png"
)
REF_13 = Path("E:/桃乐丝1/projects/Mavuika/ref/mavuika_solo/solo_13.png")

NEG = (
    "worst quality, low quality, blurry, deformed, 3d, photorealistic, glossy, "
    "star-shaped pupil, 4-point star pupil, diamond pupil, hollow target ring, "
    "thick black outlines, cross-eyed, extra eyes"
)

JOBS = [
    {
        "id": "01_pyro_power_v1",
        "label": "1. Pyro Archon Form (v1 · Front Both Eyes)",
        "src": Path("E:/桃乐丝1/projects/Mavuika/design/preview/03_原版黄金配方_Munji095_v1/02_pyro_power_1000x760.png"),
        "denoise": 0.65,
        "sunglasses": False,
        "eyes": [
            {"side": "right", "cx": 438, "cy": 348, "rx": 26, "ry": 16, "half": 72},
            {"side": "left", "cx": 565, "cy": 348, "rx": 26, "ry": 16, "half": 72},
        ],
    },
    {
        "id": "02_defend_v1",
        "label": "2. Defend (v1 · Wink Right Eye)",
        "src": Path("E:/桃乐丝1/projects/Mavuika/design/preview/03_原版黄金配方_Munji095_v1/01_defend_skill_1000x760.png"),
        "denoise": 0.65,
        "sunglasses": True,
        "eyes": [
            {"side": "right", "cx": 487, "cy": 260, "rx": 25, "ry": 16, "half": 72},
        ],
    },
    {
        "id": "03_nightsoul_burst",
        "label": "3. Phlogiston Surge (3/4 Both Eyes)",
        "src": Path("E:/桃乐丝1/projects/Mavuika/design/preview/05_黄金配方修瞳首测_Munji095_v3/05_nightsoul_burst_1000x760.png"),
        "denoise": 0.65,
        "sunglasses": False,
        "eyes": [
            {"side": "right", "cx": 524, "cy": 277, "rx": 26, "ry": 17, "half": 72},
            {"side": "left", "cx": 665, "cy": 270, "rx": 26, "ry": 17, "half": 72},
        ],
    },
    {
        "id": "04_strike_claymore",
        "label": "4. Blazing Strike (Attack Both Eyes)",
        "src": Path("E:/桃乐丝1/projects/Mavuika/design/preview/05_黄金配方修瞳首测_Munji095_v3/03_strike_claymore_1000x760.png"),
        "denoise": 0.65,
        "sunglasses": False,
        "eyes": [
            {"side": "right", "cx": 296, "cy": 260, "rx": 24, "ry": 15, "half": 72},
            {"side": "left", "cx": 431, "cy": 250, "rx": 26, "ry": 16, "half": 72},
        ],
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


def build_pos(has_sunglasses):
    tail = (
        "preserving the exact anime eye shape, gaze direction, eyelashes, clean pale-cream flat skin, and amber-gold sunglasses above."
        if has_sunglasses
        else "preserving the exact anime eye shape, gaze direction, eyelashes, clean pale-cream flat skin, and surrounding hair strands."
    )
    return (
        "Use the exact Mavuika solar-sunburst eye iris pattern shown in Picture 1 — "
        "deep dark-crimson upper iris fading into bright golden-yellow lower iris, "
        "with a small dark-red center pupil dot surrounded by a crisp golden inner ring and 8 sharp radiating golden sunbeams — "
        "painted natively in clean flat matte pop-anime cel style with colored warm-brown lineart, "
        + tail
    )


def run_eye_inpaint(ref_name, target_name, pos, denoise, seed, tag):
    prefix = f"scheme_a_multi_v2/{tag}"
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
                "prompt": pos,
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
                "seed": seed,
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


def zoom_eyes(im, eyes, scale=4):
    xs = [e["cx"] - e["rx"] * 1.6 for e in eyes] + [e["cx"] + e["rx"] * 1.6 for e in eyes]
    ys = [e["cy"] - e["ry"] * 1.8 for e in eyes] + [e["cy"] + e["ry"] * 1.8 for e in eyes]
    c = im.crop((int(min(xs)), int(min(ys)), int(max(xs)), int(max(ys))))
    return c.resize((c.width * scale, c.height * scale), Image.Resampling.NEAREST)


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    BRAIN_SHEET.parent.mkdir(parents=True, exist_ok=True)

    # Prepare both solo_13 eye references (512x512)
    ref_full = Image.open(REF_13).convert("RGB")
    ref_r = ref_full.crop((735, 385, 875, 525)).resize((512, 512), Image.Resampling.LANCZOS)
    ref_l = ref_full.crop((970, 385, 1110, 525)).resize((512, 512), Image.Resampling.LANCZOS)
    ref_r.save(COMFY_IN / "ref_solo13_right_eye.png")
    ref_l.save(COMFY_IN / "ref_solo13_left_eye.png")

    rows_data = []
    for j_idx, job in enumerate(JOBS):
        jid = job["id"]
        orig = Image.open(job["src"]).convert("RGB")
        cur = orig.copy()
        pos = build_pos(job["sunglasses"])
        total_dt = 0.0

        for e_idx, eye in enumerate(job["eyes"]):
            cx, cy, rx, ry, half = eye["cx"], eye["cy"], eye["rx"], eye["ry"], eye["half"]
            box = (cx - half, cy - half, cx + half, cy + half)
            crop_512 = orig.crop(box).resize((512, 512), Image.Resampling.LANCZOS)
            t_name = f"multi_v2_{jid}_e{e_idx}.png"
            crop_512.save(COMFY_IN / t_name)

            ref_name = "ref_solo13_right_eye.png" if eye["side"] == "right" else "ref_solo13_left_eye.png"
            raw_512, dt = run_eye_inpaint(ref_name, t_name, pos, job["denoise"], 990801 + j_idx * 10 + e_idx, f"{jid}_e{e_idx}")
            total_dt += dt

            patch = raw_512.resize((half * 2, half * 2), Image.Resampling.LANCZOS)
            mask = Image.new("L", cur.size, 0)
            ImageDraw.Draw(mask).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=255)
            mask = mask.filter(ImageFilter.GaussianBlur(3.2))

            cand = cur.copy()
            cand.paste(patch, (box[0], box[1]))
            cur = Image.composite(cand, cur, mask)

        out_big = OUT_DIR / f"{jid}_A2_1000x760.png"
        out_small = OUT_DIR / f"{jid}_A2_250x190.png"
        cur.save(out_big)
        cur.resize((250, 190), Image.Resampling.LANCZOS).save(out_small)
        print(f"DONE {jid} ({len(job['eyes'])} eyes in {total_dt:.1f}s) -> {out_big}", flush=True)
        rows_data.append((job, orig, cur, total_dt))

    # Build 4 rows x 2 cols comparison sheet
    col_w, row_h = 840, 440
    sheet = Image.new("RGB", (2 * col_w + 40, len(rows_data) * row_h + 40), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    for r_idx, (job, orig, fixed, total_dt) in enumerate(rows_data):
        y0 = 20 + r_idx * row_h
        for c_idx, (tag, cim) in enumerate([("Original", orig), (f"Scheme A (denoise {job['denoise']:.2f}, {total_dt:.1f}s)", fixed)]):
            x0 = 20 + c_idx * col_w
            draw.rectangle([x0, y0, x0 + col_w - 16, y0 + row_h - 16], fill=(34, 28, 30), outline=(90, 65, 55), width=2)
            draw.text((x0 + 14, y0 + 10), f"{job['label']} | {tag}", fill=(255, 220, 170))

            sheet.paste(cim.resize((480, 365), Image.Resampling.LANCZOS), (x0 + 14, y0 + 38))
            sheet.paste(cim.resize((250, 190), Image.Resampling.LANCZOS), (x0 + 510, y0 + 38))

            ez = zoom_eyes(cim, job["eyes"], scale=4)
            ez.thumbnail((300, 160), Image.Resampling.NEAREST)
            sheet.paste(ez, (x0 + 510, y0 + 242))

    sheet_path = OUT_DIR / "_00_本批接触表.png"
    sheet.save(sheet_path)
    shutil.copy2(sheet_path, BRAIN_SHEET)
    print("ALL DONE:", sheet_path)


if __name__ == "__main__":
    main()
