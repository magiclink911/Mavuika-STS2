# -*- coding: utf-8 -*-
"""玛薇卡卡图 · 本地 ComfyUI (RTX 5090 D) MOSS-Image vs Anima 盲测脚本"""
import json
import shutil
import time
import urllib.request
import uuid
from pathlib import Path
from PIL import Image, ImageDraw

HOST = "http://127.0.0.1:8188"
COMFY_OUT = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/output")
DST_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/local_test_v1")
PREVIEW_PROJECT = Path("E:/桃乐丝1/projects/Mavuika/design/preview/local_comfy_test_v1.png")
PREVIEW_BRAIN = Path(
    "C:/Users/admin/.gemini/antigravity/brain/3afee6d5-f948-491c-9874-a7bbeb569c64/local_comfy_test_v1.png"
)

W, H = 1152, 864

COMMON_NEG = (
    "worst quality, low quality, score_1, score_2, score_3, blurry, jpeg artifacts, "
    "bad anatomy, bad hands, extra digits, fewer digits, extra limbs, deformed, "
    "watermark, signature, logo, text, card frame, border, rounded corners, "
    "3d, photorealistic, glossy, oily skin, western comic, thick black outlines, "
    "cluttered background, rocks, mountains, stone ruins, multiple views, split screen"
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


def wait_server(timeout=120):
    t0 = time.time()
    while time.time() - t0 < timeout:
        try:
            get("/system_stats")
            return True
        except Exception:
            time.sleep(2)
    return False


def build_moss(pos, neg, seed, prefix):
    return {
        "1": {
            "class_type": "UNETLoader",
            "inputs": {"unet_name": "moss_image_base_bf16.safetensors", "weight_dtype": "default"},
        },
        "2": {
            "class_type": "CLIPLoader",
            "inputs": {"clip_name": "qwen3.5_9b_bf16.safetensors", "type": "moss_image", "device": "default"},
        },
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
        "22": {
            "class_type": "EmptyFlux2LatentImage",
            "inputs": {"width": W, "height": H, "batch_size": 1},
        },
        "23": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["11", 0], "shift": 5.0}},
        "25": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["23", 0],
                "positive": ["20", 0],
                "negative": ["21", 0],
                "latent_image": ["22", 0],
                "seed": seed,
                "steps": 36,
                "cfg": 4.2,
                "sampler_name": "er_sde",
                "scheduler": "beta",
                "denoise": 1.0,
            },
        },
        "26": {"class_type": "VAEDecode", "inputs": {"samples": ["25", 0], "vae": ["3", 0]}},
        "27": {"class_type": "SaveImage", "inputs": {"images": ["26", 0], "filename_prefix": prefix}},
    }


def build_anima(pos, neg, seed, prefix):
    return {
        "1": {
            "class_type": "UNETLoader",
            "inputs": {"unet_name": "anima-base-v1.0.safetensors", "weight_dtype": "default"},
        },
        "2": {
            "class_type": "CLIPLoader",
            "inputs": {"clip_name": "qwen_3_06b_base.safetensors", "type": "stable_diffusion", "device": "default"},
        },
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "qwen_image_vae.safetensors"}},
        "10": {
            "class_type": "LoraLoaderModelOnly",
            "inputs": {"model": ["1", 0], "lora_name": "munji-style-anima.safetensors", "strength_model": 0.65},
        },
        "11": {
            "class_type": "LoraLoaderModelOnly",
            "inputs": {"model": ["10", 0], "lora_name": "anima-highres-aesthetic-boost.safetensors", "strength_model": 1.0},
        },
        "5": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": pos}},
        "6": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": neg}},
        "7": {"class_type": "EmptyLatentImage", "inputs": {"width": W, "height": H, "batch_size": 1}},
        "8": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["11", 0],
                "positive": ["5", 0],
                "negative": ["6", 0],
                "latent_image": ["7", 0],
                "seed": seed,
                "steps": 30,
                "cfg": 4.5,
                "sampler_name": "er_sde",
                "scheduler": "beta",
                "denoise": 1.0,
            },
        },
        "9": {"class_type": "VAEDecode", "inputs": {"samples": ["8", 0], "vae": ["3", 0]}},
        "100": {"class_type": "SaveImage", "inputs": {"images": ["9", 0], "filename_prefix": prefix}},
    }


JOBS = [
    (
        "01_moss_strike",
        "MOSS Strike (Attack)",
        "attack",
        "moss",
        990101,
        "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
        "cute playful anime face, clean pale cream flat skin, bright golden eyes, confident smile, "
        "long wavy fiery red hair with golden-yellow tips, matte charcoal-black biker bodysuit with gold zipper and red flame trim, "
        "leaping diagonally mid-air swinging a simplified geometric black-and-gold claymore greatsword, "
        "one giant flat graphic crescent arc of lemon-yellow and electric mint-cyan flame with retro circular halftone dots, "
        "minimal burnt-orange to warm-umber gradient background with a single pale solar circle and 3 crisp 4-point diamond stars, "
        "flat matte pop-anime graphic design, colored warm-brown lineart, subtle paper grain texture. "
        "Clean 3-element Genshin Genius Invokation TCG style card art with light cute anime proportions and zero rocky scenery.",
        COMMON_NEG,
    ),
    (
        "02_moss_phlogiston",
        "MOSS Phlogiston (Token)",
        "skill",
        "moss",
        990102,
        "masterpiece, best quality, @muji_style, no humans, object focus, still life, "
        "single sharp faceted translucent golden-amber crystal core with electric mint-cyan highlight floating in the center, "
        "wrapped by one sleek S-shaped flat graphic golden-orange flame ribbon with retro circular halftone dots and 3 crisp 4-point mint-cyan diamond stars, "
        "minimal deep charcoal-purple to warm sunset-amber gradient background with a faint geometric sun ring, "
        "flat matte pop-anime graphic design, colored warm-brown lineart, subtle paper grain texture, clean 3-element composition.",
        COMMON_NEG + ", 1girl, 1boy, person, character, face, hands, stone altar",
    ),
    (
        "03_moss_pyro_form",
        "MOSS Pyro Form (Power)",
        "power",
        "moss",
        990103,
        "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
        "symmetrical bust-up portrait centered tightly in the middle, cute serene playful smile, "
        "clean pale-cream flat skin, bright golden sun-ring eyes, hair transformed into flowing pale-gold, coral-pink, and mint-cyan flat graphic flames, "
        "matte black-and-gold high-collar bodysuit, minimal geometric solar halo and retro halftone dot glow behind head, "
        "clean deep crimson-to-warm-gold gradient backdrop, generous breathing room around edges, "
        "flat matte pop-anime graphic design, colored warm-brown lineart, subtle paper grain texture.",
        COMMON_NEG,
    ),
    (
        "04_anima_strike",
        "Anima Strike (Attack)",
        "attack",
        "anima",
        990104,
        "masterpiece, best quality, score_7, safe, highres, @muji_style, 1girl, solo, mavuika (genshin impact), "
        "cute playful anime face, clean pale-cream flat skin, bright golden eyes, confident smile, "
        "long wavy fiery red hair with golden tips, matte charcoal-black biker bodysuit with gold zipper and red flame trim, "
        "leaping diagonally swinging a geometric black-and-gold claymore greatsword, "
        "one giant flat graphic crescent arc of lemon-yellow and mint-cyan flame with halftone dots, "
        "minimal burnt-orange gradient background with a pale solar disc and 3 crisp 4-point stars, "
        "flat color, colored warm-brown lineart, pop-anime graphic design, simple background.",
        COMMON_NEG,
    ),
]


def center_crop_resize(im, tw=1000, th=760):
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


def main():
    if not wait_server(120):
        raise RuntimeError("ComfyUI did not start within 120s at " + HOST)
    DST_DIR.mkdir(parents=True, exist_ok=True)
    PREVIEW_PROJECT.parent.mkdir(parents=True, exist_ok=True)

    results = []
    for name, label, kind, engine, seed, pos, neg in JOBS:
        prefix = f"mavuika_local_v1/{name}"
        graph = build_moss(pos, neg, seed, prefix) if engine == "moss" else build_anima(pos, neg, seed, prefix)
        t0 = time.time()
        pid = post("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
        print(f"Queued {name} ({engine}): {pid}", flush=True)

        saved_path = None
        while time.time() - t0 < 600:
            hist = get(f"/history/{pid}")
            if pid in hist:
                st = hist[pid].get("status", {})
                if st.get("status_str") == "success":
                    for out in hist[pid].get("outputs", {}).values():
                        for img in out.get("images", []):
                            src = COMFY_OUT / img.get("subfolder", "") / img["filename"]
                            saved_path = DST_DIR / f"{name}.png"
                            shutil.copy2(src, saved_path)
                            break
                    break
                raise RuntimeError(f"Failed {name}: {st}")
            time.sleep(1.5)

        dt = time.time() - t0
        print(f"DONE {name} in {dt:.1f}s -> {saved_path}", flush=True)
        results.append((name, label, kind, dt, saved_path))

    cols, rows = 2, 2
    cell_w, cell_h = 840, 480
    sheet = Image.new("RGB", (cols * cell_w + 60, rows * cell_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    for idx, (name, label, kind, dt, src) in enumerate(results):
        im = Image.open(src).convert("RGB")
        big = center_crop_resize(im, 1000, 760)
        small = big.resize((250, 190), Image.Resampling.LANCZOS)
        big.save(DST_DIR / f"{name}_1000x760.png")
        small.save(DST_DIR / f"{name}_250x190.png")

        r, c = divmod(idx, cols)
        x0, y0 = 30 + c * cell_w, 30 + r * cell_h
        draw.rectangle([x0, y0, x0 + cell_w - 20, y0 + cell_h - 20], fill=(34, 28, 30), outline=(90, 65, 55), width=2)
        draw.text((x0 + 18, y0 + 14), f"{label} ({dt:.1f}s) | {name}.png", fill=(255, 220, 170))

        prev = big.resize((500, 380), Image.Resampling.LANCZOS)
        pdraw = ImageDraw.Draw(prev)
        if kind == "power":
            pdraw.ellipse([95, 35, 405, 345], outline=(100, 240, 220), width=3)
        elif kind == "attack":
            pdraw.polygon([(20, 15), (480, 15), (480, 330), (250, 365), (20, 330)], outline=(255, 190, 90), width=3)
        else:
            pdraw.rectangle([20, 15, 480, 365], outline=(255, 190, 90), width=3)
        sheet.paste(prev, (x0 + 18, y0 + 48))
        sheet.paste(small, (x0 + 540, y0 + 110))
        draw.text((x0 + 540, y0 + 84), "In-Hand 250x190:", fill=(210, 200, 195))

    sheet.save(PREVIEW_PROJECT)
    shutil.copy2(PREVIEW_PROJECT, PREVIEW_BRAIN)
    print("ALL DONE:", PREVIEW_PROJECT)


if __name__ == "__main__":
    main()
