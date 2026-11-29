# -*- coding: utf-8 -*-
"""玛薇卡专武「焚曜千阳」本地 ComfyUI 三方案对比测试 (MOSS-Base vs MOSS-SFT vs MOSS-SFT+VLM Ref)"""
import json
import shutil
import time
import urllib.error
import urllib.request
import uuid
from pathlib import Path
from PIL import Image, ImageDraw, ImageOps

HOST = "http://127.0.0.1:8188"
COMFY_OUT = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/output")
REF_IMG = Path("E:/桃乐丝1/projects/Mavuika/ref/tcg_style_master/weapon_a_thousand_blazing_suns.jpg")
DST_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/weapon_test_v1")
PREVIEW_PROJECT = Path("E:/桃乐丝1/projects/Mavuika/design/preview/weapon_test_v1.png")
PREVIEW_BRAIN = Path(
    "C:/Users/admin/.gemini/antigravity/brain/3afee6d5-f948-491c-9874-a7bbeb569c64/weapon_test_v1.png"
)

W, H = 1152, 864
SEED = 990201

COMMON_NEG = (
    "worst quality, low quality, score_1, score_2, score_3, blurry, jpeg artifacts, "
    "bad anatomy, bad hands, extra digits, fewer digits, extra limbs, deformed, "
    "watermark, signature, logo, text, card frame, border, rounded corners, "
    "3d, photorealistic, glossy, oily skin, western comic, thick black outlines, "
    "cluttered background, rocks, mountains, stone ruins, multiple views, split screen, "
    "black sword, dark metal blade, generic medieval sword, excessive cyan, blue flames, cyan flames dominating, occluded weapon"
)

SHARED_POS = (
    'masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), '
    'cute playful anime face, clean pale-cream flat skin, bright golden sun-ring eyes, confident lively smile, '
    'long wavy fiery red hair with golden-yellow tips, matte charcoal-black biker bodysuit with gold zipper and crimson flame trim, '
    'leaping diagonally mid-air holding the entire claymore clearly visible across the foreground, '
    'wielding her signature claymore "A Thousand Blazing Suns" (焚曜千阳), '
    'a fiery molten crimson-red to blazing solar-gold gradient broad greatsword with glowing golden-yellow blade edges, '
    'large jagged sunburst star-shaped golden-orange crossguard radiating sharp sunray spikes, '
    'two linked circular sun-ring cutouts in the center of the fiery red blade with glowing tribal solar engravings, '
    'dark crimson-brown wrapped hilt and glowing 4-point diamond star pommel, '
    'one sleek flat graphic crescent slash arc of warm vermilion-orange and bright lemon-gold flame with retro circular halftone dots, '
    'accented with only a small spark and 3 tiny 4-point electric mint-cyan diamond stars, '
    'minimal warm burnt-orange to deep terracotta-umber gradient background with a pale golden solar disc, '
    'flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, '
    'clean 3-element Genshin Genius Invokation TCG card art.'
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


def wait_server(timeout=60):
    t0 = time.time()
    while time.time() - t0 < timeout:
        try:
            get("/system_stats")
            return True
        except Exception:
            time.sleep(2)
    return False


def build_moss_prompt(unet_name, pos, neg, seed, prefix):
    return {
        "1": {
            "class_type": "UNETLoader",
            "inputs": {"unet_name": unet_name, "weight_dtype": "default"},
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


def build_moss_vlm_ref(pos, neg, seed, prefix, autogrow_key="images.image_0"):
    g = build_moss_prompt("moss_image_sft_bf16.safetensors", pos, neg, seed, prefix)
    vlm_pos = (
        "Use the exact fiery crimson-and-gold sunburst claymore greatsword design shown in Picture 1 "
        "(sunburst star crossguard, dual circular blade cutouts, golden edges, diamond star pommel) "
        "as the weapon Mavuika is wielding. " + pos
    )
    g["30"] = {
        "class_type": "LoadImage",
        "inputs": {"image": "weapon_a_thousand_blazing_suns.jpg"},
    }
    g["20"] = {
        "class_type": "TextEncodeMOSSImageEdit",
        "inputs": {
            "clip": ["11", 1],
            "prompt": vlm_pos,
            "edit_format": "ai-toolkit",
            "image_strength": 1.2,
            autogrow_key: ["30", 0],
        },
    }
    return g


def submit_and_wait(name, graph):
    t0 = time.time()
    pid = post("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
    print(f"Queued {name}: {pid}", flush=True)
    while time.time() - t0 < 600:
        hist = get(f"/history/{pid}")
        if pid in hist:
            st = hist[pid].get("status", {})
            if st.get("status_str") == "success":
                for out in hist[pid].get("outputs", {}).values():
                    for img in out.get("images", []):
                        src = COMFY_OUT / img.get("subfolder", "") / img["filename"]
                        dst = DST_DIR / f"{name}.png"
                        shutil.copy2(src, dst)
                        return time.time() - t0, dst
            raise RuntimeError(f"Failed {name}: {json.dumps(st, ensure_ascii=False)}")
        time.sleep(1.5)
    raise TimeoutError(f"Timed out waiting for {name}")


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
    if not wait_server(60):
        raise RuntimeError("ComfyUI is offline at " + HOST)
    DST_DIR.mkdir(parents=True, exist_ok=True)
    PREVIEW_PROJECT.parent.mkdir(parents=True, exist_ok=True)

    jobs = [
        ("01_base_prompt", "A: MOSS-Base + Weapon Prompt", "base"),
        ("02_sft_prompt", "B: MOSS-SFT + Weapon Prompt", "sft"),
        ("03_sft_vlm_ref", "C: MOSS-SFT + VLM Ref Image", "vlm"),
    ]

    results = []
    for name, label, mode in jobs:
        prefix = f"weapon_test_v1/{name}"
        cached = DST_DIR / f"{name}.png"
        if cached.exists() and mode != "vlm":
            dt = 0.0
            dst = cached
            print(f"REUSE {name} -> {dst}", flush=True)
        elif mode == "base":
            dt, dst = submit_and_wait(name, build_moss_prompt("moss_image_base_bf16.safetensors", SHARED_POS, COMMON_NEG, SEED, prefix))
        elif mode == "sft":
            dt, dst = submit_and_wait(name, build_moss_prompt("moss_image_sft_bf16.safetensors", SHARED_POS, COMMON_NEG, SEED, prefix))
        else:
            dt, dst = submit_and_wait(name, build_moss_vlm_ref(SHARED_POS, COMMON_NEG, SEED, prefix, "images.image_0"))
        print(f"DONE {name} in {dt:.1f}s -> {dst}", flush=True)
        results.append((name, label, dt, dst))

    cols, rows = 2, 2
    cell_w, cell_h = 840, 480
    sheet = Image.new("RGB", (cols * cell_w + 60, rows * cell_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    for idx, (name, label, dt, src) in enumerate(results):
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
        pdraw.polygon([(20, 15), (480, 15), (480, 330), (250, 365), (20, 330)], outline=(255, 190, 90), width=3)
        sheet.paste(prev, (x0 + 18, y0 + 48))
        sheet.paste(small, (x0 + 540, y0 + 110))
        draw.text((x0 + 540, y0 + 84), "In-Hand 250x190:", fill=(210, 200, 195))

    # Cell 4: Original Reference Image
    x0, y0 = 30 + cell_w, 30 + cell_h
    draw.rectangle([x0, y0, x0 + cell_w - 20, y0 + cell_h - 20], fill=(34, 28, 30), outline=(140, 100, 65), width=2)
    draw.text((x0 + 18, y0 + 14), "Reference: A Thousand Blazing Suns (焚曜千阳)", fill=(255, 220, 170))
    ref_im = Image.open(REF_IMG).convert("RGB")
    ref_fit = ImageOps.contain(ref_im, (420, 380), Image.Resampling.LANCZOS)
    px = x0 + (cell_w - 20 - ref_fit.width) // 2
    py = y0 + 52 + (380 - ref_fit.height) // 2
    sheet.paste(ref_fit, (px, py))

    sheet.save(PREVIEW_PROJECT)
    shutil.copy2(PREVIEW_PROJECT, PREVIEW_BRAIN)
    print("ALL DONE:", PREVIEW_PROJECT)


if __name__ == "__main__":
    main()
