# -*- coding: utf-8 -*-
"""玛薇卡卡图 · 方案 A 成女比例与 Munji 权重校准测试 (0.65 vs 0.75, 4题材×2权重=8张)"""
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
DST_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/scheme_a_calib_v2")
PREVIEW_PROJECT = Path("E:/桃乐丝1/projects/Mavuika/design/preview/scheme_a_calib_v2.png")
PREVIEW_BRAIN = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/scheme_a_calib_v2.png"
)

COMMON_NEG = (
    "worst quality, low quality, score_1, score_2, score_3, blurry, jpeg artifacts, "
    "bad anatomy, bad hands, extra digits, fewer digits, extra limbs, deformed, "
    "chibi, childlike, baby face, round cheeks, loli, big head, disproportionate head, "
    "overly thin legs, spindly limbs, stiff front view, symmetrical mugshot, "
    "watermark, signature, logo, text, card frame, border, rounded corners, rounded card border, "
    "vertical card frame, 3d, photorealistic, glossy, oily skin, western comic, thick black outlines, "
    "cluttered background, rocks, mountains, stone ruins, multiple views, split screen, "
    "black sword, dark metal blade, excessive cyan, blue flames"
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


def build_scheme_a(w, h, pos, neg, seed, prefix, munji_w, ref_image=None):
    graph = {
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
                "strength_model": munji_w,
                "strength_clip": munji_w,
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
        "21": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": neg}},
        "22": {
            "class_type": "EmptyFlux2LatentImage",
            "inputs": {"width": w, "height": h, "batch_size": 1},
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

    if ref_image:
        graph["30"] = {"class_type": "LoadImage", "inputs": {"image": ref_image}}
        graph["20"] = {
            "class_type": "TextEncodeMOSSImageEdit",
            "inputs": {
                "clip": ["11", 1],
                "prompt": pos,
                "edit_format": "ai-toolkit",
                "image_strength": 0.90,
                "images.image_0": ["30", 0],
            },
        }
    else:
        graph["20"] = {"class_type": "CLIPTextEncode", "inputs": {"clip": ["11", 1], "text": pos}}

    return graph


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


TOPICS = [
    {
        "base": "01_pyro_power",
        "label": "1. Pyro Archon Form (Power)",
        "kind": "power",
        "w": 1152,
        "h": 864,
        "seed": 990401,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "mature tall athletic woman, sharp confident almond-shaped golden sun-ring eyes, sleek narrow eyebrows, "
            "defined pointed chin, poised confident Archon smirk, "
            "3/4 angled waist-up portrait zoomed slightly out with generous clean breathing room around all four edges "
            "so head and halo fit cleanly inside a circular card frame, head tilted slightly with charismatic poise, "
            "hair transformed into flowing pale-gold and fiery coral-red flat graphic flame ribbons with subtle 10% mint-cyan tips, "
            "matte charcoal-black and gold high-collar biker bodysuit with crisp crimson trim, "
            "gracefully raising one gloved hand forward holding a small flickering golden-orange flame wisp with a tiny mint-cyan spark core, "
            "compact minimal geometric golden solar halo with retro circular halftone dot glow behind her and 3 tiny 4-point electric mint-cyan diamond stars, "
            "clean deep crimson-to-warm-gold gradient backdrop, flat matte pop-anime graphic design, colored warm-brown lineart, "
            "subtle Risograph paper grain texture, clean 3-element Genshin Genius Invokation TCG card art."
        ),
    },
    {
        "base": "02_heavy_attack",
        "label": "2. Fate Weaver Strike (Heavy Attack)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 990402,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "mature tall athletic woman, sharp narrowed golden sun-ring eyes, sleek eyebrows, defined pointed chin, fierce confident battle smirk, "
            "dynamic 3/4 medium waist-up action close-up filling the canvas boldly, "
            "long wavy fiery red hair with golden-yellow tips whipping across the motion, "
            "matte charcoal-black biker bodysuit with gold zipper and crimson flame trim, "
            'lunging diagonally forward swinging her signature claymore "A Thousand Blazing Suns" — '
            "a fiery molten crimson-red to solar-gold gradient broad greatsword with jagged sunburst star-shaped golden crossguard, "
            "two circular sun-ring cutouts in the blade, and glowing 4-point diamond star pommel — diagonally across the foreground, "
            "unleashing one bold flat graphic sunburst slash arc of vermilion-orange and bright lemon-yellow flames "
            "with retro circular halftone dots and 2 tiny electric mint-cyan 4-point diamond stars, "
            "minimal deep charcoal-umber background with a glowing pale-gold sun ring, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element Genshin Genius Invokation TCG card art."
        ),
    },
    {
        "base": "03_bike_soar",
        "label": "3. Flamestrider Soar (Bike + Single Ref)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 990403,
        "ref": "tcg_02_flamestrider_soar.png",
        "pos": (
            "Single unified full-bleed horizontal widescreen illustration with no split screen, no card frame, and no rounded corners. "
            "Use the exact Flamestrider dragon-prow motorcycle design, twin rear flame jet thrusters, chunky sculpted black tires with crimson-gold hubs, "
            "sharp red-and-gold armor fairings, and Mavuika's sleek black-and-red racing helmet rider outfit from Picture 1. "
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "mature tall athletic rider with natural human-to-motorcycle scale and proportions clearly visible leaning forward gripping the handlebars naturally, "
            "blazing fiery red-gold ponytail streaming behind her helmet, soaring mid-air in a dramatic diagonal wheelie leap across the single frame on the Flamestrider motorcycle, "
            "sweeping flat graphic golden-orange flame wings erupting cleanly from the rear thrusters with retro circular halftone dots and 3 crisp 4-point electric mint-cyan diamond stars, "
            "minimal burnt-crimson to deep espresso gradient sky backdrop with one bold pale cream-gold full sun disc, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element Genshin Genius Invokation TCG card art."
        ),
    },
    {
        "base": "04_ancient_vertical",
        "label": "4. The Named Moment (Ancient Vertical)",
        "kind": "ancient",
        "w": 832,
        "h": 1152,
        "seed": 990404,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "mature tall athletic woman, sharp radiant almond-shaped golden sun-ring eyes, sleek dark-red eyebrows, defined pointed chin, charismatic triumphant Archon smile, "
            "dramatic low-angle 3/4 thigh-up heroic vertical poster composition like an official Genshin TCG character card "
            "with large well-proportioned adult figure anchoring the center while keeping clean uncluttered breathing space at the very top and bottom edges for card text overlays, "
            "wearing her matte charcoal-black biker bodysuit with gold zipper and crimson trim, long cascading fiery red-to-solar-gold hair sweeping gracefully behind her, "
            'gripping her signature claymore "A Thousand Blazing Suns" (molten crimson-to-gold gradient greatsword with jagged golden sunburst crossguard and dual circular sun-ring cutouts) '
            "angled dramatically beside her shoulder, one sleek sweeping vertical flat graphic solar flame arc of lemon-yellow and vermilion "
            "with retro circular halftone dots and subtle 10% mint-cyan 4-point diamond star highlights, "
            "minimal deep midnight-indigo to warm blazing solar-gold vertical gradient backdrop with faint geometric Natlan sun ring motif, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "Genshin Genius Invokation TCG style."
        ),
    },
]

WEIGHTS = [0.65, 0.75]


def main():
    if not wait_server(60):
        raise RuntimeError("ComfyUI is offline at " + HOST)
    DST_DIR.mkdir(parents=True, exist_ok=True)
    PREVIEW_PROJECT.parent.mkdir(parents=True, exist_ok=True)
    PREVIEW_BRAIN.parent.mkdir(parents=True, exist_ok=True)

    results = []
    total = len(TOPICS) * len(WEIGHTS)
    done_cnt = 0
    for topic in TOPICS:
        for mw in WEIGHTS:
            wtag = f"w{int(round(mw * 100))}"
            name = f"{topic['base']}_{wtag}"
            prefix = f"scheme_a_calib_v2/{name}"
            cached = DST_DIR / f"{name}.png"
            if cached.exists():
                dt, dst = 0.0, cached
                print(f"REUSE {name} -> {dst}", flush=True)
            else:
                g = build_scheme_a(
                    topic["w"],
                    topic["h"],
                    topic["pos"],
                    COMMON_NEG,
                    topic["seed"],
                    prefix,
                    mw,
                    topic["ref"],
                )
                dt, dst = submit_and_wait(name, g)
            done_cnt += 1
            print(f"[{done_cnt}/{total}] DONE {name} in {dt:.1f}s -> {dst}", flush=True)
            results.append((topic, mw, name, dt, dst))

    cols, rows = 2, 4
    cell_w, cell_h = 840, 480
    sheet = Image.new("RGB", (cols * cell_w + 60, rows * cell_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    for idx, (topic, mw, name, dt, src) in enumerate(results):
        kind, label = topic["kind"], topic["label"]
        im = Image.open(src).convert("RGB")
        r, c = divmod(idx, cols)
        x0, y0 = 30 + c * cell_w, 30 + r * cell_h
        draw.rectangle([x0, y0, x0 + cell_w - 20, y0 + cell_h - 20], fill=(34, 28, 30), outline=(90, 65, 55), width=2)
        draw.text((x0 + 18, y0 + 14), f"{label} | Munji {mw:.2f} ({dt:.1f}s) | {name}.png", fill=(255, 220, 170))

        if kind == "ancient":
            big = center_crop_resize(im, 606, 852)
            small = big.resize((250, 350), Image.Resampling.LANCZOS)
            big.save(DST_DIR / f"{name}_606x852.png")
            small.save(DST_DIR / f"{name}_250x350.png")

            prev = big.resize((270, 380), Image.Resampling.LANCZOS)
            pdraw = ImageDraw.Draw(prev)
            pdraw.rectangle([10, 10, 260, 56], outline=(255, 210, 120), width=2)
            pdraw.rectangle([10, 265, 260, 370], outline=(255, 210, 120), width=2)
            sheet.paste(prev, (x0 + 60, y0 + 48))
            thumb = small.resize((190, 266), Image.Resampling.LANCZOS)
            sheet.paste(thumb, (x0 + 420, y0 + 110))
            draw.text((x0 + 420, y0 + 84), "Ancient 250x350 (scaled):", fill=(210, 200, 195))
        else:
            big = center_crop_resize(im, 1000, 760)
            small = big.resize((250, 190), Image.Resampling.LANCZOS)
            big.save(DST_DIR / f"{name}_1000x760.png")
            small.save(DST_DIR / f"{name}_250x190.png")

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
