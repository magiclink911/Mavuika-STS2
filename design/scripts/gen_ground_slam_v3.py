# -*- coding: utf-8 -*-
"""全新清爽 MOSS-Image 自然语言写法：3版 织命重击(拳头砸地板) + 1版 称名之刻"""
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
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/13_清爽自然语言_织命重击拳砸地板")
BRAIN_SHEET = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/ground_slam_v3.png"
)
STRIKE_REF_BIG = Path("E:/桃乐丝1/projects/Mavuika/design/preview/12_无武器拳击重构_v2/07_fate_weaver_fist_v2_1000x760.png")
STRIKE_REF_SMALL = Path("E:/桃乐丝1/projects/Mavuika/design/preview/12_无武器拳击重构_v2/07_fate_weaver_fist_v2_250x190.png")

COMMON_NEG = (
    "worst quality, low quality, bad anatomy, bad hands, extra fingers, fused fingers, "
    "watermark, text, blurry, 3d, photorealistic, weapon, sword, white border, split screen, star-shaped pupils"
)

JOBS = [
    {
        "id": "01_slam_front",
        "label": "1. Fate Weaver Slam (Front 3-Point)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 995001,
        "pos": (
            "@muji_style, mavuika (genshin impact). A dynamic low-angle front illustration of Mavuika in a classic superhero "
            "three-point landing pose, kneeling on one knee with her upright torso leaning forward as she slams her tightly "
            "clenched black-and-gold biker-gloved right fist straight down onto the ground in the lower center. Her left arm "
            "extends back naturally for balance, her wavy fiery red hair with golden tips streams upward from the impact, "
            "and her cute fiercely determined anime face looks straight ahead with clean pale-cream flat skin and fiery "
            "crimson-to-gold solar-ring eyes. She wears her matte charcoal-black biker bodysuit with gold zipper and crimson trim. "
            "Where her flaming fist strikes the floor, a bold flat graphic shockwave ring and symmetrical sunburst fan of bright "
            "lemon-yellow, vermilion-orange, and crisp electric mint-cyan flames burst outward with retro circular halftone dots. "
            "The background is a clean high-contrast deep charcoal-espresso gradient with one glowing crimson-gold concentric sun ring. "
            "Flat matte pop-anime graphic design with colored warm-brown lineart and subtle Risograph paper grain texture."
        ),
    },
    {
        "id": "02_slam_side",
        "label": "2. Fate Weaver Slam (3/4 Side Diagonal)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 995002,
        "pos": (
            "@muji_style, mavuika (genshin impact). A dramatic low-angle three-quarter side view of Mavuika crouching powerfully "
            "on the right side of the frame, driving her tightly clenched black-and-gold biker-gloved right fist diagonally down "
            "into the ground in the lower-left foreground. Her body stays upright and athletic in a grounded kneeling slam stance, "
            "her left gloved hand poised back, her long fiery red-and-gold hair whipping across the motion, and her cute confident "
            "fierce anime face gazing intensely at the impact with clean pale-cream flat skin and fiery crimson-to-gold solar-ring eyes. "
            "She wears her matte charcoal-black biker bodysuit with crimson trim. The impact point erupts diagonally upward from "
            "lower-left to upper-right in a sweeping flat graphic wave of blazing lemon-yellow, molten crimson, and sharp mint-cyan "
            "Nightsoul flame arcs with retro circular halftone dots. The minimal backdrop is a deep twilight obsidian-violet gradient "
            "featuring one large pale golden sun disc. Flat matte pop-anime graphic design with colored warm-brown lineart and "
            "subtle Risograph paper grain texture."
        ),
    },
    {
        "id": "03_slam_closeup",
        "label": "3. Fate Weaver Slam (Ground Closeup)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 995003,
        "pos": (
            "@muji_style, mavuika (genshin impact). An intense ground-level close-up action shot looking slightly upward across the floor. "
            "In the lower foreground, Mavuika's tightly clenched black-and-gold biker-gloved right fist presses heavily down onto a "
            "glowing geometric solar sigil on the ground, sending crisp flat graphic lemon-yellow, vermilion-orange, and mint-cyan "
            "flame shockwaves radiating outward across the bottom edge with retro circular halftone dots. Directly behind her punching arm, "
            "Mavuika's poised crouched upper body and cute fiercely confident anime face fill the center of the frame, with clean "
            "pale-cream flat skin, fiery crimson-to-gold solar-ring eyes, flowing fiery red-gold hair, and her matte charcoal-black "
            "biker bodysuit. Minimal deep espresso-umber background with a glowing lemon-yellow sun halo. Flat matte pop-anime graphic "
            "design with colored warm-brown lineart and subtle Risograph paper grain texture."
        ),
    },
    {
        "id": "04_named_moment_clean",
        "label": "4. The Named Moment (Clean Natural)",
        "kind": "ancient",
        "w": 832,
        "h": 1152,
        "seed": 995004,
        "pos": (
            "@muji_style, mavuika (genshin impact). A vertical full-bleed heroic character illustration designed with an uncluttered "
            "deep midnight-indigo sky at the top edge and soft warm golden glow at the bottom edge. Positioned cleanly in the "
            "upper-middle center of the frame is a confident waist-up portrait of Mavuika wearing her matte charcoal-black biker "
            "bodysuit with gold zipper and crimson trim. She looks slightly upward with a cute radiant triumphant smile, clean "
            "pale-cream flat skin, and fiery crimson-to-gold solar-ring eyes. Both arms are complete and natural: her right gloved "
            "hand lifts near shoulder height to ignite a bright geometric golden solar ring with subtle mint-cyan glints, while her "
            "left hand rests poised at her waist. Her ultra-long wavy red-and-gold hair cascades gracefully down through the lower "
            "third of the composition, blending smoothly with retro circular halftone dots into the warm amber bottom gradient. "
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


def build_scheme_a(w, h, pos, neg, seed, prefix):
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
        "22": {"class_type": "EmptyFlux2LatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}},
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
    while time.time() - t0 < 600:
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
            raise RuntimeError(f"Failed {name}: {json.dumps(st, ensure_ascii=False)}")
        time.sleep(1.5)
    raise TimeoutError(f"Timed out waiting for {name}")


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


def build_contact_sheet(cards):
    cols, rows = 3, 2
    cell_w, cell_h = 840, 480
    sheet = Image.new("RGB", (cols * cell_w + 60, rows * cell_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    for idx, cinfo in enumerate(cards):
        label, kind = cinfo["label"], cinfo["kind"]
        big = Image.open(cinfo["big"]).convert("RGB")
        small = Image.open(cinfo["small"]).convert("RGB")

        r, c = divmod(idx, cols)
        x0, y0 = 30 + c * cell_w, 30 + r * cell_h
        draw.rectangle([x0, y0, x0 + cell_w - 20, y0 + cell_h - 20], fill=(34, 28, 30), outline=(90, 65, 55), width=2)
        draw.text((x0 + 18, y0 + 14), f"{label} ({cinfo['dt']:.1f}s)", fill=(255, 220, 170))

        if kind == "ancient":
            prev = big.resize((270, 380), Image.Resampling.LANCZOS)
            pdraw = ImageDraw.Draw(prev)
            pdraw.rectangle([10, 10, 260, 56], outline=(255, 210, 120), width=2)
            pdraw.rectangle([10, 265, 260, 370], outline=(255, 210, 120), width=2)
            sheet.paste(prev, (x0 + 60, y0 + 48))
            thumb = small.resize((190, 266), Image.Resampling.LANCZOS)
            sheet.paste(thumb, (x0 + 420, y0 + 110))
            draw.text((x0 + 420, y0 + 84), "Ancient 250x350 (scaled):", fill=(210, 200, 195))
        else:
            prev = big.resize((500, 380), Image.Resampling.LANCZOS)
            pdraw = ImageDraw.Draw(prev)
            pdraw.polygon([(20, 15), (480, 15), (480, 330), (250, 365), (20, 330)], outline=(255, 190, 90), width=3)
            sheet.paste(prev, (x0 + 18, y0 + 48))
            sheet.paste(small, (x0 + 540, y0 + 110))
            draw.text((x0 + 540, y0 + 84), "In-Hand 250x190:", fill=(210, 200, 195))

    sheet_path = OUT_DIR / "_00_本批接触表.png"
    sheet.save(sheet_path)
    shutil.copy2(sheet_path, BRAIN_SHEET)
    return sheet_path


def main():
    if not wait_server(60):
        raise RuntimeError("ComfyUI is offline at " + HOST)
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    BRAIN_SHEET.parent.mkdir(parents=True, exist_ok=True)

    cards = [
        {
            "id": "00_strike_ref",
            "label": "0. Strike Ref (from 12_v2)",
            "kind": "attack",
            "big": STRIKE_REF_BIG,
            "small": STRIKE_REF_SMALL,
            "dt": 0.0,
        }
    ]
    for idx, job in enumerate(JOBS, 1):
        jid, kind = job["id"], job["kind"]
        raw_cached = OUT_DIR / f"{jid}_raw.png"
        if raw_cached.exists():
            dt, raw_path = 0.0, raw_cached
        else:
            g = build_scheme_a(job["w"], job["h"], job["pos"], COMMON_NEG, job["seed"], f"ground_slam_v3/{jid}")
            dt, raw_path = submit_and_wait(jid, g)

        im = Image.open(raw_path).convert("RGB")
        if kind == "ancient":
            big = center_crop_resize(im, 606, 852)
            small = big.resize((250, 350), Image.Resampling.LANCZOS)
            big_dst = OUT_DIR / f"{jid}_606x852.png"
            small_dst = OUT_DIR / f"{jid}_250x350.png"
        else:
            big = center_crop_resize(im, 1000, 760)
            small = big.resize((250, 190), Image.Resampling.LANCZOS)
            big_dst = OUT_DIR / f"{jid}_1000x760.png"
            small_dst = OUT_DIR / f"{jid}_250x190.png"

        big.save(big_dst)
        small.save(small_dst)
        print(f"[{idx}/4] DONE {jid} in {dt:.1f}s -> {big_dst}", flush=True)
        cards.append({"id": jid, "label": job["label"], "kind": kind, "big": big_dst, "small": small_dst, "dt": dt})

    sheet_path = build_contact_sheet(cards)
    print("ALL DONE:", sheet_path)


if __name__ == "__main__":
    main()
