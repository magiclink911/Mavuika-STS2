# -*- coding: utf-8 -*-
"""给首批 9 张里的先古核心牌 08_the_named_moment 补做方案 A (denoise 0.65) 原生点睛并重拼接触表"""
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
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/09_首批9张核心牌_v1")
BRAIN_SHEET = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/core9_batch_v1.png"
)

POS = (
    "Use the exact Mavuika solar-sunburst eye iris pattern shown in Picture 1 — "
    "deep dark-crimson upper iris fading into bright golden-yellow lower iris, "
    "with a small dark-red center pupil dot surrounded by a crisp golden inner ring and 8 sharp radiating golden sunbeams — "
    "painted natively in clean flat matte pop-anime cel style with colored warm-brown lineart, "
    "preserving the exact anime eye shape, upward gaze direction, eyelashes, clean pale-cream flat skin, and surrounding hair strands."
)
NEG = (
    "worst quality, low quality, blurry, deformed, 3d, photorealistic, glossy, "
    "star-shaped pupil, 4-point star pupil, diamond pupil, hollow target ring, "
    "thick black outlines, cross-eyed, extra eyes"
)


def post(path, payload):
    req = urllib.request.Request(
        HOST + path,
        data=json.dumps(payload).encode("utf-8"),
        headers={"Content-Type": "application/json"},
    )
    return json.loads(urllib.request.urlopen(req, timeout=60).read())


def get(path):
    return json.loads(urllib.request.urlopen(HOST + path, timeout=60).read())


def run_eye_inpaint(ref_name, target_name, seed, tag):
    graph = {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": "moss_image_base_bf16.safetensors", "weight_dtype": "default"}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen3.5_9b_bf16.safetensors", "type": "moss_image", "device": "default"}},
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "flux2-vae.safetensors"}},
        "10": {
            "class_type": "LoraLoader",
            "inputs": {"model": ["1", 0], "clip": ["2", 0], "lora_name": r"moss\Munji_MOSSV1.safetensors", "strength_model": 0.85, "strength_clip": 0.85},
        },
        "11": {
            "class_type": "LoraLoader",
            "inputs": {"model": ["10", 0], "clip": ["10", 1], "lora_name": r"moss\moss-masterpieces-moss-timestep.safetensors", "strength_model": 0.35, "strength_clip": 0.35},
        },
        "30": {"class_type": "LoadImage", "inputs": {"image": ref_name}},
        "20": {
            "class_type": "TextEncodeMOSSImageEdit",
            "inputs": {"clip": ["11", 1], "prompt": POS, "edit_format": "ai-toolkit", "image_strength": 1.0, "images.image_0": ["30", 0]},
        },
        "21": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": NEG}},
        "31": {"class_type": "LoadImage", "inputs": {"image": target_name}},
        "32": {"class_type": "VAEEncode", "inputs": {"pixels": ["31", 0], "vae": ["3", 0]}},
        "23": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["11", 0], "shift": 5.0}},
        "25": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["23", 0], "positive": ["20", 0], "negative": ["21", 0], "latent_image": ["32", 0],
                "seed": seed, "steps": 28, "cfg": 4.0, "sampler_name": "er_sde", "scheduler": "beta", "denoise": 0.65,
            },
        },
        "26": {"class_type": "VAEDecode", "inputs": {"samples": ["25", 0], "vae": ["3", 0]}},
        "27": {"class_type": "SaveImage", "inputs": {"images": ["26", 0], "filename_prefix": f"core9_polish/{tag}"}},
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
            raise RuntimeError(f"Failed {tag}: {st}")
        time.sleep(1.0)
    raise TimeoutError(f"Timed out {tag}")


def main():
    p_big = OUT_DIR / "08_the_named_moment_606x852.png"
    p_small = OUT_DIR / "08_the_named_moment_250x350.png"
    orig = Image.open(p_big).convert("RGB")
    cur = orig.copy()

    eyes = [
        {"side": "right", "cx": 283, "cy": 459, "rx": 16, "ry": 11, "half": 54},
        {"side": "left", "cx": 333, "cy": 456, "rx": 18, "ry": 12, "half": 54},
    ]

    for idx, eye in enumerate(eyes):
        cx, cy, rx, ry, half = eye["cx"], eye["cy"], eye["rx"], eye["ry"], eye["half"]
        box = (cx - half, cy - half, cx + half, cy + half)
        crop_512 = orig.crop(box).resize((512, 512), Image.Resampling.LANCZOS)
        t_name = f"core9_08_e{idx}.png"
        crop_512.save(COMFY_IN / t_name)
        ref_name = "ref_solo13_right_eye.png" if eye["side"] == "right" else "ref_solo13_left_eye.png"

        raw_512, dt = run_eye_inpaint(ref_name, t_name, 991100 + idx, f"08_e{idx}")
        patch = raw_512.resize((half * 2, half * 2), Image.Resampling.LANCZOS)
        mask = Image.new("L", cur.size, 0)
        ImageDraw.Draw(mask).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=255)
        mask = mask.filter(ImageFilter.GaussianBlur(2.5))
        cand = cur.copy()
        cand.paste(patch, (box[0], box[1]))
        cur = Image.composite(cand, cur, mask)
        print(f"DONE 08 eye {idx} in {dt:.1f}s", flush=True)

    cur.save(p_big)
    cur.resize((250, 350), Image.Resampling.LANCZOS).save(p_small)

    # Rebuild 3x3 contact sheet using updated 08
    from gen_core9_batch_v1 import REUSED_CARDS, NEW_JOBS, build_contact_sheet

    cards = []
    for rc in REUSED_CARDS:
        cards.append({
            "id": rc["id"], "label": rc["label"], "kind": rc["kind"],
            "big": OUT_DIR / f"{rc['id']}_1000x760.png",
            "small": OUT_DIR / f"{rc['id']}_250x190.png", "dt": 0.0,
        })
    for j in NEW_JOBS:
        jid, kind = j["id"], j["kind"]
        if kind == "ancient":
            big = OUT_DIR / f"{jid}_606x852.png"
            small = OUT_DIR / f"{jid}_250x350.png"
        else:
            big = OUT_DIR / f"{jid}_1000x760.png"
            small = OUT_DIR / f"{jid}_250x190.png"
        cards.append({"id": jid, "label": j["label"], "kind": kind, "big": big, "small": small, "dt": 0.0})

    sheet_path = build_contact_sheet(cards)
    print("REBUILT SHEET:", sheet_path)


if __name__ == "__main__":
    main()
