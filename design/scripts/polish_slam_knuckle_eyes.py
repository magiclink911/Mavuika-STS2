# -*- coding: utf-8 -*-
"""给 14_织命重击_拳面朝下砸地修正 补做方案 A (denoise 0.65) 原生太阳瞳点睛并重拼接触表"""
import json
import time
import urllib.request
import uuid
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

HOST = "http://127.0.0.1:8188"
COMFY_IN = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/input")
COMFY_OUT = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/output")
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/14_织命重击_拳面朝下砸地修正")

POS = (
    "Use the exact Mavuika solar-sunburst eye iris pattern shown in Picture 1 — "
    "deep dark-crimson upper iris fading into bright golden-yellow lower iris, "
    "with a small dark-red center pupil dot surrounded by a crisp golden inner ring and 8 sharp radiating golden sunbeams — "
    "painted natively in clean flat matte pop-anime cel style with colored warm-brown lineart, "
    "preserving the exact anime eye shape, gaze direction, eyelashes, clean pale-cream flat skin, and surrounding hair strands."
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
        "27": {"class_type": "SaveImage", "inputs": {"images": ["26", 0], "filename_prefix": f"slam_knuckle_polish/{tag}"}},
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


TASKS = [
    {
        "id": "01_slam_knuckle_down_v1",
        "label": "1. Knuckle-Down Slam v1 + A2",
        "big": OUT_DIR / "01_slam_knuckle_down_v1_1000x760.png",
        "small": OUT_DIR / "01_slam_knuckle_down_v1_250x190.png",
        "eyes": [
            {"side": "right", "cx": 526, "cy": 257, "rx": 18, "ry": 11, "half": 54},
            {"side": "left", "cx": 588, "cy": 256, "rx": 18, "ry": 11, "half": 54},
        ],
    },
    {
        "id": "02_slam_knuckle_down_v2",
        "label": "2. Knuckle-Down Slam v2 (Wide) + A2",
        "big": OUT_DIR / "02_slam_knuckle_down_v2_1000x760.png",
        "small": OUT_DIR / "02_slam_knuckle_down_v2_250x190.png",
        "eyes": [
            {"side": "right", "cx": 468, "cy": 248, "rx": 16, "ry": 10, "half": 50},
            {"side": "left", "cx": 534, "cy": 246, "rx": 18, "ry": 11, "half": 50},
        ],
    },
]


def main():
    for t_idx, task in enumerate(TASKS):
        orig = Image.open(task["big"]).convert("RGB")
        cur = orig.copy()
        for e_idx, eye in enumerate(task["eyes"]):
            cx, cy, rx, ry, half = eye["cx"], eye["cy"], eye["rx"], eye["ry"], eye["half"]
            box = (cx - half, cy - half, cx + half, cy + half)
            crop_512 = orig.crop(box).resize((512, 512), Image.Resampling.LANCZOS)
            t_name = f"knuckle_{task['id']}_e{e_idx}.png"
            crop_512.save(COMFY_IN / t_name)
            ref_name = "ref_solo13_right_eye.png" if eye["side"] == "right" else "ref_solo13_left_eye.png"

            raw_512, dt = run_eye_inpaint(ref_name, t_name, 996200 + t_idx * 10 + e_idx, f"{task['id']}_e{e_idx}")
            patch = raw_512.resize((half * 2, half * 2), Image.Resampling.LANCZOS)
            mask = Image.new("L", cur.size, 0)
            ImageDraw.Draw(mask).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=255)
            mask = mask.filter(ImageFilter.GaussianBlur(2.4))
            cand = cur.copy()
            cand.paste(patch, (box[0], box[1]))
            cur = Image.composite(cand, cur, mask)

        cur.save(task["big"])
        cur.resize((250, 190), Image.Resampling.LANCZOS).save(task["small"])
        print(f"DONE {task['id']}", flush=True)

    from fix_slam_knuckle_down import OLD_REF_BIG, OLD_REF_SMALL, build_contact_sheet
    cards = [{"label": "0. Old 13_v1 (Sideways Slap)", "big": OLD_REF_BIG, "small": OLD_REF_SMALL, "dt": 0.0}]
    for t in TASKS:
        cards.append({"label": t["label"], "big": t["big"], "small": t["small"], "dt": 0.0})
    print("REBUILT SHEET:", build_contact_sheet(cards))


if __name__ == "__main__":
    main()
