# -*- coding: utf-8 -*-
"""无武器拳击重构 3 张核心牌：极速前冲直拳 / 重拳砸地 / 握日冲天先古竖版 (纯原生 Munji 0.95)"""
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
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/11_无武器拳击重构_3张核心牌")
BRAIN_SHEET = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/fist3_v1.png"
)

COMMON_NEG = (
    "worst quality, low quality, score_1, score_2, score_3, blurry, jpeg artifacts, "
    "bad anatomy, bad hands, extra digits, fewer digits, extra limbs, deformed, "
    "sword, claymore, greatsword, blade, weapon, spear, axe, knife, holding weapon, "
    "star-shaped pupils, diamond pupils, 4-point star in eyes, sparkle pupils, cross-shaped pupils, "
    "watermark, signature, logo, text, title, typography, English letters, header text, poster title, card title, "
    "white border, white margins, white bars, letterbox, card frame, border, rounded corners, vertical card frame, "
    "3d, photorealistic, glossy, oily skin, western comic, thick black outlines, "
    "cluttered background, rocks, mountains, stone ruins, multiple views, split screen, excessive cyan, blue flames"
)

MAVUIKA_EYES = (
    "fiery crimson-orange to golden-yellow gradient irises with concentric red-gold solar-ring pupils "
    "and delicate radiating sun-ray spokes"
)

JOBS = [
    {
        "id": "05_strike_fist",
        "label": "5. Strike (Fist · Dynamic Straight Punch)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 993005,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "unarmed bare-handed martial combat action, dynamic extreme foreshortened perspective with Mavuika lunging fiercely forward from the right side "
            "throwing a blistering straight punch directly toward the camera, her clenched black-and-gold biker-gloved right fist enlarged dramatically "
            "in the lower-left foreground wreathed in one sleek spiraling comet cone of blazing lemon-yellow and vermilion solar flame "
            "with retro circular halftone dots and crisp mint-cyan speed sparks, "
            f"cute fierce playful anime face with a confident battle grin, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "long wavy fiery red hair with golden-yellow tips whipping sharply backward, matte charcoal-black biker bodysuit with gold zipper and crimson flame trim, "
            "clean energetic coral-orange to sunlit peach-cream diagonal poster backdrop with one crisp pale-gold geometric sun ring, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element stylized card illustration, completely textless."
        ),
    },
    {
        "id": "07_fate_weaver_fist",
        "label": "7. Fate Weaver Strike (Fist · Meteor Slam)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 993007,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "unarmed bare-handed meteor slam action, dramatic low-angle ground-level impact composition emphasizing crushing downward power, "
            "Mavuika plunging diagonally downward in a heroic dynamic kneeling-impact pose filling the upper center cleanly "
            "as she drives her blazing flame-wreathed black-and-gold gloved right fist straight into the lower-center ground impact point, "
            f"cute determined fierce anime face, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "fiery red-gold hair exploding upward from the shockwave, matte charcoal-black biker bodysuit with crimson trim, "
            "the fist impact point shattering outward into one giant flat graphic sunburst shockwave fan of blazing lemon-yellow and vermilion-orange flame petals "
            "with retro circular halftone dots and sharp mint-cyan crackle sparks, "
            "stark high-contrast deep charcoal-espresso dark background with one bright lemon-yellow concentric shockwave sun ring, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element stylized card illustration, completely textless."
        ),
    },
    {
        "id": "08_named_moment_fist",
        "label": "8. The Named Moment (Ancient · Skyward Fist)",
        "kind": "ancient",
        "w": 832,
        "h": 1152,
        "seed": 993008,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "unarmed bare-handed heroic posture, vertical full-bleed textless character illustration with completely blank uncluttered sky at the very top edge "
            "and clean uncluttered bottom margin, "
            "dramatic low-angle 3/4 thigh-up heroic upward pose with Mavuika thrusting her blazing flame-wreathed black-and-gold gloved right fist "
            "straight up into the sky as if igniting the sun, "
            f"cute radiant triumphant anime face looking upward with a proud warm smile, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "ultra-long cascading fiery red-gold hair flowing downward like luminous silk flame ribbons, matte charcoal-black biker bodysuit with gold zipper and crimson flame trim, "
            "her raised flaming fist erupting into one towering vertical flat graphic pillar of blazing lemon-yellow solar light and radiant geometric sun halo "
            "with retro circular halftone dots and subtle 10% mint-cyan diamond glints, "
            "clean deep celestial midnight-indigo to blazing molten-gold vertical gradient sky backdrop, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, completely textless."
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
    cols = 3
    cell_w, cell_h = 840, 480
    sheet = Image.new("RGB", (cols * cell_w + 60, cell_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    for idx, cinfo in enumerate(cards):
        label, kind = cinfo["label"], cinfo["kind"]
        big = Image.open(cinfo["big"]).convert("RGB")
        small = Image.open(cinfo["small"]).convert("RGB")

        x0, y0 = 30 + idx * cell_w, 30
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

    cards = []
    for idx, job in enumerate(JOBS, 1):
        jid, kind = job["id"], job["kind"]
        raw_cached = OUT_DIR / f"{jid}_raw.png"
        if raw_cached.exists():
            dt, raw_path = 0.0, raw_cached
        else:
            g = build_scheme_a(job["w"], job["h"], job["pos"], COMMON_NEG, job["seed"], f"fist3_v1/{jid}")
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
        print(f"[{idx}/3] DONE {jid} in {dt:.1f}s -> {big_dst}", flush=True)
        cards.append({"id": jid, "label": job["label"], "kind": kind, "big": big_dst, "small": small_dst, "dt": dt})

    sheet_path = build_contact_sheet(cards)
    print("ALL DONE:", sheet_path)


if __name__ == "__main__":
    main()
