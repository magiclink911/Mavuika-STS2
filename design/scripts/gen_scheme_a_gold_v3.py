# -*- coding: utf-8 -*-
"""玛薇卡卡图 · 方案 1（锁死 Munji 0.95 黄金配方 + 精准修火神太阳瞳）代表性 6 卡"""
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
DST_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/scheme_a_gold_v3")
PREVIEW_PROJECT = Path("E:/桃乐丝1/projects/Mavuika/design/preview/scheme_a_gold_v3.png")
PREVIEW_BRAIN = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/scheme_a_gold_v3.png"
)

COMMON_NEG = (
    "worst quality, low quality, score_1, score_2, score_3, blurry, jpeg artifacts, "
    "bad anatomy, bad hands, extra digits, fewer digits, extra limbs, deformed, "
    "star-shaped pupils, diamond pupils, 4-point star in eyes, sparkle pupils, cross-shaped pupils, "
    "watermark, signature, logo, text, card frame, border, rounded corners, rounded card border, "
    "vertical card frame, 3d, photorealistic, glossy, oily skin, western comic, thick black outlines, "
    "cluttered background, rocks, mountains, stone ruins, multiple views, split screen, "
    "black sword, dark metal blade, excessive cyan, blue flames"
)

MAVUIKA_EYES = (
    "fiery crimson-orange to golden-yellow gradient irises with Mavuika's signature "
    "concentric red-gold solar-ring pupils and delicate radiating sun-ray spokes"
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


def build_scheme_a(w, h, pos, neg, seed, prefix, ref_image=None):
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


JOBS = [
    {
        "name": "01_pyro_power_eyefix",
        "label": "1. Pyro Archon Form (Power · Eye Fix A/B)",
        "kind": "power",
        "w": 1152,
        "h": 864,
        "seed": 990302,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "medium waist-up shot zoomed out with generous empty breathing room around all four edges "
            "so head and halo stay well centered inside a circular frame, "
            f"cute serene playful smile, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "hair transformed into flowing pale-gold, coral-pink, and subtle 10% mint-cyan flat graphic flames, "
            "matte black-and-gold high-collar biker bodysuit, gently holding one tiny glowing mint-cyan flame wisp in her open palm, "
            "compact minimal geometric golden solar halo with retro halftone dot glow behind her head "
            "and tiny distant golden glint accents in the background, "
            "clean deep crimson-to-warm-gold gradient backdrop, flat matte pop-anime graphic design, "
            "colored warm-brown lineart, subtle Risograph paper grain texture, clean 3-element Genshin Genius Invokation TCG card art."
        ),
    },
    {
        "name": "02_defend_skill_eyefix",
        "label": "2. Defend (Skill · Eye Fix A/B)",
        "kind": "skill",
        "w": 1152,
        "h": 864,
        "seed": 990301,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            f"cute playful anime face, clean pale-cream flat skin, {MAVUIKA_EYES}, cheeky confident wink and smile, "
            "long wavy fiery red hair with golden-yellow tips, matte charcoal-black biker bodysuit with gold zipper and crimson flame trim, "
            "half-crouching playfully while pushing her amber-gold sunglasses up onto her forehead with one hand and extending the other hand forward, "
            "summoning a sleek translucent geometric hexagonal solar flame shield floating in front of her, "
            "crisp lemon-yellow rim with retro circular halftone dots and 2 tiny distant mint-cyan glint accents on the left background, "
            "minimal warm terracotta-orange to deep espresso-brown gradient background with a faint geometric sun ring, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element Genshin Genius Invokation TCG card art."
        ),
    },
    {
        "name": "03_strike_claymore",
        "label": "3. Blazing Strike (Attack · Claymore)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 990503,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            f"cute confident playful anime face, clean pale-cream flat skin, {MAVUIKA_EYES}, lively confident battle grin, "
            "dynamic 3/4 medium waist-up close-up filling the foreground boldly, "
            "long wavy fiery red hair with golden-yellow tips flowing dynamically, "
            "matte charcoal-black biker bodysuit with gold zipper and crimson flame trim, "
            'swinging her signature claymore "A Thousand Blazing Suns" — a fiery molten crimson-red to solar-gold gradient broad greatsword '
            "with jagged sunburst golden crossguard and two circular sun-ring cutouts — diagonally across the foreground, "
            "one clean sleek flat graphic crescent flame slash of vermilion-orange and bright lemon-yellow with retro circular halftone dots "
            "and subtle 10% mint-cyan edge highlights, "
            "minimal warm burnt-orange to deep espresso-brown gradient background with a crisp pale-gold geometric sun ring, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element Genshin Genius Invokation TCG card art."
        ),
    },
    {
        "name": "04_bike_soar",
        "label": "4. Flamestrider Soar (Bike · Single Ref)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 990504,
        "ref": "tcg_02_flamestrider_soar.png",
        "pos": (
            "Single unified full-bleed horizontal widescreen illustration with no split screen, no card frame, and no rounded corners. "
            "Use the exact Flamestrider dragon-prow motorcycle design, twin rear flame jet thrusters, chunky sculpted black tires with crimson-gold hubs, "
            "red-and-gold angular fairings, and Mavuika's sleek black-and-red racing helmet rider outfit from Picture 1. "
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact) wearing her sleek black-and-red racing helmet "
            "with fiery red-gold ponytail streaming behind, natural rider-to-motorcycle proportions leaning forward gripping the handlebars cleanly, "
            "soaring mid-air in a dramatic diagonal wheelie leap across the single frame on the Flamestrider motorcycle, "
            "sleek flat graphic golden-orange flame wings erupting from the rear thrusters with retro circular halftone dots and subtle 10% mint-cyan highlights, "
            "minimal burnt-crimson to deep espresso gradient background with one large pale cream-gold full sun disc, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element Genshin Genius Invokation TCG card art."
        ),
    },
    {
        "name": "05_nightsoul_burst",
        "label": "5. Phlogiston Surge (Skill · Open Eyes)",
        "kind": "skill",
        "w": 1152,
        "h": 864,
        "seed": 990505,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            f"cute lively confident anime face with both eyes open clearly visible, clean pale-cream flat skin, {MAVUIKA_EYES}, bright spirited smile, "
            "dynamic 3/4 medium close-up portrait, holding her amber-gold sunglasses lightly at her collar with one hand "
            "while raising her other gloved hand forward to ignite a crisp spinning geometric solar ring of lemon-yellow and vermilion flame "
            "with retro circular halftone dots and subtle 10% mint-cyan accents, "
            "long wavy fiery red hair with golden-yellow tips floating gently, matte charcoal-black biker bodysuit with gold zipper and crimson trim, "
            "minimal warm apricot-coral to deep espresso-brown gradient background with a delicate halftone sun arc, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element Genshin Genius Invokation TCG card art."
        ),
    },
    {
        "name": "06_ancient_vertical",
        "label": "6. The Named Moment (Ancient Vertical)",
        "kind": "ancient",
        "w": 832,
        "h": 1152,
        "seed": 990506,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            f"cute radiant confident anime face with both eyes clearly visible, clean pale-cream flat skin, {MAVUIKA_EYES}, warm heroic smile, "
            "dramatic low-angle 3/4 thigh-up vertical poster composition with large well-proportioned figure centered cleanly below the top title margin "
            "while leaving uncluttered breathing room at the very top and bottom edges for card text overlays, "
            "long cascading fiery red-to-solar-gold hair flowing behind her, matte charcoal-black biker bodysuit with gold zipper and crimson trim, "
            'resting her signature claymore "A Thousand Blazing Suns" (molten crimson-to-gold gradient greatsword with jagged sunburst golden crossguard '
            "and dual circular sun-ring cutouts) heroically across her shoulder, "
            "one clean sweeping vertical flat graphic solar flame arc of lemon-yellow and vermilion with retro circular halftone dots and subtle 10% mint-cyan edge glints, "
            "minimal deep midnight-indigo to warm solar-gold vertical gradient background with faint geometric sun ring, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element Genshin Genius Invokation TCG style."
        ),
    },
]


def main():
    if not wait_server(60):
        raise RuntimeError("ComfyUI is offline at " + HOST)
    DST_DIR.mkdir(parents=True, exist_ok=True)
    PREVIEW_PROJECT.parent.mkdir(parents=True, exist_ok=True)
    PREVIEW_BRAIN.parent.mkdir(parents=True, exist_ok=True)

    results = []
    total = len(JOBS)
    for idx, job in enumerate(JOBS, 1):
        name = job["name"]
        prefix = f"scheme_a_gold_v3/{name}"
        cached = DST_DIR / f"{name}.png"
        if cached.exists():
            dt, dst = 0.0, cached
            print(f"REUSE {name} -> {dst}", flush=True)
        else:
            g = build_scheme_a(job["w"], job["h"], job["pos"], COMMON_NEG, job["seed"], prefix, job["ref"])
            dt, dst = submit_and_wait(name, g)
        print(f"[{idx}/{total}] DONE {name} in {dt:.1f}s -> {dst}", flush=True)
        results.append((job, dt, dst))

    cols, rows = 3, 2
    cell_w, cell_h = 840, 480
    sheet = Image.new("RGB", (cols * cell_w + 60, rows * cell_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    for idx, (job, dt, src) in enumerate(results):
        name, label, kind = job["name"], job["label"], job["kind"]
        im = Image.open(src).convert("RGB")
        r, c = divmod(idx, cols)
        x0, y0 = 30 + c * cell_w, 30 + r * cell_h
        draw.rectangle([x0, y0, x0 + cell_w - 20, y0 + cell_h - 20], fill=(34, 28, 30), outline=(90, 65, 55), width=2)
        draw.text((x0 + 18, y0 + 14), f"{label} ({dt:.1f}s) | {name}.png", fill=(255, 220, 170))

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
