# -*- coding: utf-8 -*-
"""修正 织命重击 拳面垂直朝下砸地物理逻辑 (2版对照旧图)"""
import json
import shutil
import time
import urllib.error
import urllib.request
import uuid
from pathlib import Path
from PIL import Image, ImageDraw

HOST = "http://127.0.0.1:8188"
COMFY_OUT = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/output")
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/14_织命重击_拳面朝下砸地修正")
BRAIN_SHEET = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/slam_knuckle_down.png"
)
OLD_REF_BIG = Path("E:/桃乐丝1/projects/Mavuika/design/preview/13_清爽自然语言_织命重击拳砸地板/01_slam_front_1000x760.png")
OLD_REF_SMALL = Path("E:/桃乐丝1/projects/Mavuika/design/preview/13_清爽自然语言_织命重击拳砸地板/01_slam_front_250x190.png")

COMMON_NEG = (
    "worst quality, low quality, bad anatomy, bad hands, extra fingers, fused fingers, "
    "watermark, text, blurry, 3d, photorealistic, weapon, sword, white border, split screen, star-shaped pupils"
)

JOBS = [
    {
        "id": "01_slam_knuckle_down_v1",
        "label": "1. Knuckle-Down Slam v1",
        "seed": 996001,
        "pos": (
            "@muji_style, mavuika (genshin impact). A dynamic low-angle front illustration of Mavuika in a classic superhero "
            "three-point ground slam pose, crouching low on one knee with her torso angled boldly forward. Her right arm extends "
            "steeply straight downward from her shoulder to the floor, driving her tightly clenched black-and-gold biker-gloved "
            "right fist vertically knuckle-first down into the ground so the front striking knuckles press flat against the floor "
            "surface, her wrist aligns vertically directly above the fist, and the back of her gloved hand faces forward. "
            "Her left arm extends back naturally for balance, her wavy fiery red hair with golden tips flares upward from the shockwave, "
            "and her cute fiercely determined anime face looks ahead with clean pale-cream flat skin and fiery crimson-to-gold solar-ring eyes. "
            "She wears her matte charcoal-black biker bodysuit with gold zipper and crimson trim. Directly beneath her downward-planted fist, "
            "a glowing impact ring and symmetrical flat graphic fan of bright lemon-yellow, vermilion-orange, and electric mint-cyan flames "
            "erupt outward with retro circular halftone dots. The background is a clean high-contrast deep charcoal-espresso gradient "
            "with one glowing crimson-gold concentric sun ring. Flat matte pop-anime graphic design with colored warm-brown lineart "
            "and subtle Risograph paper grain texture."
        ),
    },
    {
        "id": "02_slam_knuckle_down_v2",
        "label": "2. Knuckle-Down Slam v2 (Wide)",
        "seed": 996002,
        "pos": (
            "@muji_style, mavuika (genshin impact). A dramatic wide low-angle front three-quarter action illustration of Mavuika "
            "landing in a heavy kneeling superhero ground-pound pose. Her upright athletic body kneels low on one bent knee while "
            "her right arm thrusts straight vertically downward from her shoulder into the floor in front of her, planting her "
            "tightly clenched black-and-gold biker-gloved right fist knuckle-down flat onto the ground with the striking face of "
            "the fist pressed firmly into the floor and the back of her hand facing outward. Her left arm sweeps back for counterweight, "
            "her long wavy fiery red-and-gold hair billows upward behind her, and her cute fiercely confident anime face glares forward "
            "with clean pale-cream flat skin and fiery crimson-to-gold solar-ring eyes. She wears her matte charcoal-black biker bodysuit "
            "with gold zipper and crimson trim. Around the downward-planted fist, a bold flat graphic impact crater ring and twin wings "
            "of blazing lemon-yellow, molten crimson-orange, and crisp mint-cyan Nightsoul flames blast sideways and upward with retro "
            "circular halftone dots. Clean deep charcoal-espresso background featuring a large glowing crimson-gold concentric sun halo. "
            "Flat matte pop-anime graphic design with colored warm-brown lineart and subtle Risograph paper grain texture."
        ),
    },
]


def post(path, payload):
    req = urllib.request.Request(
        HOST + path,
        data=json.dumps(payload).encode("utf-8"),
        headers={"Content-Type": "application/json"},
    )
    return json.loads(urllib.request.urlopen(req, timeout=60).read())


def get(path):
    return json.loads(urllib.request.urlopen(HOST + path, timeout=60).read())


def build_scheme_a(pos, neg, seed, prefix):
    return {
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
        "22": {"class_type": "EmptyFlux2LatentImage", "inputs": {"width": 1152, "height": 864, "batch_size": 1}},
        "23": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["11", 0], "shift": 5.0}},
        "25": {
            "class_type": "KSampler",
            "inputs": {"model": ["23", 0], "positive": ["20", 0], "negative": ["21", 0], "latent_image": ["22", 0], "seed": seed, "steps": 36, "cfg": 4.2, "sampler_name": "er_sde", "scheduler": "beta", "denoise": 1.0},
        },
        "26": {"class_type": "VAEDecode", "inputs": {"samples": ["25", 0], "vae": ["3", 0]}},
        "27": {"class_type": "SaveImage", "inputs": {"images": ["26", 0], "filename_prefix": prefix}},
    }


def submit_and_wait(name, graph):
    t0 = time.time()
    pid = post("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
    print(f"Queued {name}: {pid}", flush=True)
    while time.time() - t0 < 300:
        hist = get(f"/history/{pid}")
        if pid in hist:
            st = hist[pid].get("status", {})
            if st.get("status_str") == "success":
                for out in hist[pid].get("outputs", {}).values():
                    for img in out.get("images", []):
                        src = COMFY_OUT / img.get("subfolder", "") / img["filename"]
                        dst = OUT_DIR / f"{name}_raw.png"
                        shutil.copy2(src, dst)
                        return time.time() - t0, dst
            raise RuntimeError(f"Failed {name}: {st}")
        time.sleep(1.5)
    raise TimeoutError(f"Timed out {name}")


def center_crop_resize(im, tw=1000, th=760):
    w, h = im.size
    tr, cr = tw / th, w / h
    if cr > tr:
        nw = int(round(h * tr))
        im = im.crop(((w - nw) // 2, 0, (w - nw) // 2 + nw, h))
    else:
        nh = int(round(w / tr))
        im = im.crop((0, (h - nh) // 2, w, (h - nh) // 2 + nh))
    return im.resize((tw, th), Image.Resampling.LANCZOS)


def build_contact_sheet(cards):
    cell_w, cell_h = 840, 480
    sheet = Image.new("RGB", (3 * cell_w + 60, cell_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)
    for idx, cinfo in enumerate(cards):
        x0, y0 = 30 + idx * cell_w, 30
        draw.rectangle([x0, y0, x0 + cell_w - 20, y0 + cell_h - 20], fill=(34, 28, 30), outline=(90, 65, 55), width=2)
        draw.text((x0 + 18, y0 + 14), f"{cinfo['label']} ({cinfo['dt']:.1f}s)", fill=(255, 220, 170))
        big = Image.open(cinfo["big"]).convert("RGB")
        small = Image.open(cinfo["small"]).convert("RGB")
        prev = big.resize((500, 380), Image.Resampling.LANCZOS)
        ImageDraw.Draw(prev).polygon([(20, 15), (480, 15), (480, 330), (250, 365), (20, 330)], outline=(255, 190, 90), width=3)
        sheet.paste(prev, (x0 + 18, y0 + 48))
        sheet.paste(small, (x0 + 540, y0 + 110))
        draw.text((x0 + 540, y0 + 84), "In-Hand 250x190:", fill=(210, 200, 195))
    sheet_path = OUT_DIR / "_00_本批接触表.png"
    sheet.save(sheet_path)
    shutil.copy2(sheet_path, BRAIN_SHEET)
    return sheet_path


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    BRAIN_SHEET.parent.mkdir(parents=True, exist_ok=True)

    cards = [{"label": "0. Old 13_v1 (Sideways Slap)", "big": OLD_REF_BIG, "small": OLD_REF_SMALL, "dt": 0.0}]
    for job in JOBS:
        jid = job["id"]
        g = build_scheme_a(job["pos"], COMMON_NEG, job["seed"], f"slam_knuckle/{jid}")
        dt, raw_path = submit_and_wait(jid, g)
        big = center_crop_resize(Image.open(raw_path).convert("RGB"), 1000, 760)
        small = big.resize((250, 190), Image.Resampling.LANCZOS)
        big_p = OUT_DIR / f"{jid}_1000x760.png"
        small_p = OUT_DIR / f"{jid}_250x190.png"
        big.save(big_p)
        small.save(small_p)
        print(f"DONE {jid} in {dt:.1f}s -> {big_p}", flush=True)
        cards.append({"label": job["label"], "big": big_p, "small": small_p, "dt": dt})

    print("ALL DONE:", build_contact_sheet(cards))


if __name__ == "__main__":
    main()
