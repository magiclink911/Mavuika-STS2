# -*- coding: utf-8 -*-
"""玛薇卡卡图 · 首批 9 张核心牌（2张沿用已过关 + 7张强构图差异化新卡，Munji 0.95 黄金配方）"""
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
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/09_首批9张核心牌_v1")
BRAIN_SHEET = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/core9_batch_v1.png"
)

REUSED_CARDS = [
    {
        "id": "01_pyro_archon_form",
        "label": "1. Pyro Archon Form (Power · Reused A2)",
        "kind": "power",
        "src_big": Path("E:/桃乐丝1/projects/Mavuika/design/preview/08_方案A_多卡点睛验证/01_pyro_power_v1_A2_1000x760.png"),
        "src_small": Path("E:/桃乐丝1/projects/Mavuika/design/preview/08_方案A_多卡点睛验证/01_pyro_power_v1_A2_250x190.png"),
    },
    {
        "id": "02_defend_mavuika",
        "label": "2. Defend (Skill · Reused A2)",
        "kind": "skill",
        "src_big": Path("E:/桃乐丝1/projects/Mavuika/design/preview/08_方案A_多卡点睛验证/02_defend_v1_A2_1000x760.png"),
        "src_small": Path("E:/桃乐丝1/projects/Mavuika/design/preview/08_方案A_多卡点睛验证/02_defend_v1_A2_250x190.png"),
    },
]

COMMON_NEG = (
    "worst quality, low quality, score_1, score_2, score_3, blurry, jpeg artifacts, "
    "bad anatomy, bad hands, extra digits, fewer digits, extra limbs, deformed, "
    "star-shaped pupils, diamond pupils, 4-point star in eyes, sparkle pupils, cross-shaped pupils, "
    "watermark, signature, logo, text, title, typography, English letters, header text, poster title, card title, "
    "card frame, border, rounded corners, rounded card border, vertical card frame, "
    "3d, photorealistic, glossy, oily skin, western comic, thick black outlines, "
    "cluttered background, rocks, mountains, stone ruins, multiple views, split screen, "
    "black sword, dark metal blade, excessive cyan, blue flames"
)

MAVUIKA_EYES = (
    "fiery crimson-orange to golden-yellow gradient irises with concentric red-gold solar-ring pupils "
    "and delicate radiating sun-ray spokes"
)

NEW_JOBS = [
    {
        "id": "03_phlogiston",
        "label": "3. Phlogiston (Skill · Crystal Focus)",
        "kind": "skill",
        "w": 1152,
        "h": 864,
        "seed": 991003,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, no humans, object focus, still life game icon illustration, "
            "one large sharp-faceted translucent amber-gold and molten-orange glowing crystal energy core floating in the exact center of the frame "
            "with bright mint-cyan inner crystal refraction, wrapped dynamically by one sleek sweeping S-shaped flat graphic ribbon of bright lemon-yellow "
            "and vermilion flame with retro circular halftone dots and 2 crisp pale mint-cyan 4-point diamond stars, "
            "minimal clean deep twilight charcoal-violet to warm dusk-orange gradient backdrop with one faint cream-gold geometric sun-ring lineart centered behind the crystal, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element stylized card illustration, no text."
        ),
    },
    {
        "id": "04_engine_roar",
        "label": "4. Engine Roar (Skill · Flamestrider Ref)",
        "kind": "skill",
        "w": 1152,
        "h": 864,
        "seed": 991004,
        "ref": "tcg_04_flamestrider_dash.png",
        "pos": (
            "Single unified full-bleed horizontal widescreen illustration with no split screen, no card frame, no rounded corners, and no text. "
            "Use the exact Flamestrider dragon-prow motorcycle design, massive chunky black front tire with crimson-gold hub, "
            "sharp red-and-gold angular fairings, and helmeted rider outfit from Picture 1. "
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact) wearing her sleek black-and-red racing helmet "
            "with fiery red-gold ponytail streaming behind, natural rider-to-motorcycle scale leaning low over the handlebars "
            "as the Flamestrider charges dynamically toward the bottom-left corner in bold foreshortened perspective, "
            "huge flat graphic lemon-yellow and vermilion flame exhaust wings with retro circular halftone dots blasting backward, "
            "crisp diagonal split sky-teal (#4eb8c9) and warm ochre-yellow minimal poster background with 2 crisp pale diamond glints, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element stylized card illustration."
        ),
    },
    {
        "id": "05_strike_mavuika",
        "label": "5. Strike (Attack · Side Crescent)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 991005,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "dynamic wide action composition with Mavuika positioned on the right third leaping sideways mid-air in full athletic motion, "
            f"cute confident playful anime face, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "long wavy fiery red hair with golden-yellow tips trailing behind, matte charcoal-black biker bodysuit with crimson trim, "
            "swinging her fiery molten crimson-red to solar-gold gradient broad greatsword with jagged golden sunburst crossguard "
            "and dual circular blade cutouts horizontally from right to left, "
            "carving one giant sweeping crescent slash arc of bright lemon-yellow flame with a crisp electric mint-cyan inner edge "
            "and retro circular halftone dots spanning across the left two-thirds of the canvas, "
            "clean warm coral-vermilion to cream-gold gradient background with one large pale golden sun disc, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element stylized card illustration, no text."
        ),
    },
    {
        "id": "06_liberation",
        "label": "6. Liberation (Attack · Violet Cross Pillar)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 991006,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "dramatic heroic 3/4 back-over-shoulder side-sweeping action pose looking fiercely back over her shoulder "
            "with one gloved arm flung wide open toward the foreground, "
            f"cute confident anime profile face, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "dramatic billowing fiery red-and-gold hair and dark crimson flame-trimmed biker jacket flying dynamically, "
            "summoning one bold geometric cross-shaped solar flame shockwave pillar of brilliant lemon-yellow and crimson-orange "
            "with retro circular halftone dots and tiny mint-cyan sparks erupting across the left foreground, "
            "stark high-contrast deep night-indigo violet (#1f1738) background centered around one huge glowing pale-gold full sun disc, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element stylized card illustration, no text."
        ),
    },
    {
        "id": "07_fate_weaver_strike",
        "label": "7. Fate Weaver Strike (Attack · Slam Fan)",
        "kind": "attack",
        "w": 1152,
        "h": 864,
        "seed": 991007,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "dramatic low-angle impact composition emphasizing heavy downward weight, "
            "Mavuika gripping the hilt dynamically in the upper-right mid-ground plunging her massive fiery molten crimson-red "
            "to solar-gold gradient greatsword with jagged golden sunburst crossguard and circular blade cutouts diagonally tip-first "
            "straight into the lower-center ground impact point, "
            f"cute determined anime face, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "fiery red-gold hair whipping upward from the shockwave, matte charcoal-black biker bodysuit, "
            "the impact point exploding symmetrically outward into one giant flat graphic sunburst fan of vermilion-orange "
            "and blazing lemon-yellow flame petals with retro circular halftone dots and crisp mint-cyan spark accents, "
            "stark deep charcoal-espresso dark background with one bright lemon-yellow concentric shockwave sun ring, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, "
            "clean 3-element stylized card illustration, no text."
        ),
    },
    {
        "id": "08_the_named_moment",
        "label": "8. The Named Moment (Ancient · Skyward Pillar)",
        "kind": "ancient",
        "w": 832,
        "h": 1152,
        "seed": 991008,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "vertical full-bleed textless character illustration with completely blank uncluttered sky at the very top edge "
            "and clean uncluttered bottom margin, "
            "dramatic low-angle 3/4 thigh-up heroic upward pose with Mavuika raising her fiery molten crimson-to-gold sunburst greatsword "
            "with jagged golden crossguard and circular blade cutouts diagonally skyward, "
            f"cute radiant confident anime face looking upward, clean pale-cream flat skin, {MAVUIKA_EYES}, "
            "ultra-long cascading fiery red-gold hair streaming down like silk flame ribbons, matte charcoal-black biker bodysuit with gold zipper and crimson trim, "
            "one towering vertical flat graphic pillar of blazing lemon-yellow solar light with retro circular halftone dots "
            "and subtle 10% mint-cyan diamond glints rising behind the blade, "
            "clean deep midnight-indigo to blazing solar-gold vertical gradient sky backdrop with faint geometric sun-ring motif, "
            "flat matte pop-anime graphic design, colored warm-brown lineart, subtle Risograph paper grain texture, completely textless."
        ),
    },
    {
        "id": "09_night_lords_edict",
        "label": "9. Night Lord's Edict (Ancient · Sacred Crown)",
        "kind": "ancient",
        "w": 832,
        "h": 1152,
        "seed": 991009,
        "ref": None,
        "pos": (
            "masterpiece, best quality, @muji_style, 1girl, solo, mavuika (genshin impact), "
            "vertical full-bleed textless sacred poster illustration with clean uncluttered margins at the very top and bottom edges, "
            "symmetrical sacred vertical composition: in the upper center floats one giant luminous sacred geometric obsidian-and-gold solar crown ring totem "
            "glowing with cascading pale mint-cyan (#7cf2d4) and golden starlight ribbons and retro halftone dot aura, "
            "in the lower half Mavuika seen in a graceful side-profile silhouette looking serenely upward and lifting one gloved hand toward the floating solar crown, "
            "fiery red-gold hair illuminated by warm amber rim light, matte charcoal-black biker bodysuit, "
            "minimal deep obsidian starry midnight-black sky fading softly into warm amber-gold glow at the bottom edge, "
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


def build_scheme_a(w, h, pos, neg, seed, prefix, ref_image=None):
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
        "22": {"class_type": "EmptyFlux2LatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}},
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
    cols, rows = 3, 3
    cell_w, cell_h = 840, 480
    sheet = Image.new("RGB", (cols * cell_w + 60, rows * cell_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)

    for idx, cinfo in enumerate(cards):
        cid, label, kind = cinfo["id"], cinfo["label"], cinfo["kind"]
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
            if kind == "power":
                pdraw.ellipse([95, 35, 405, 345], outline=(100, 240, 220), width=3)
            elif kind == "attack":
                pdraw.polygon([(20, 15), (480, 15), (480, 330), (250, 365), (20, 330)], outline=(255, 190, 90), width=3)
            else:
                pdraw.rectangle([20, 15, 480, 365], outline=(255, 190, 90), width=3)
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
    for rc in REUSED_CARDS:
        big_dst = OUT_DIR / f"{rc['id']}_1000x760.png"
        small_dst = OUT_DIR / f"{rc['id']}_250x190.png"
        shutil.copy2(rc["src_big"], big_dst)
        shutil.copy2(rc["src_small"], small_dst)
        cards.append({"id": rc["id"], "label": rc["label"], "kind": rc["kind"], "big": big_dst, "small": small_dst, "dt": 0.0})
        print(f"REUSED {rc['id']} -> {big_dst}", flush=True)

    total = len(NEW_JOBS)
    for idx, job in enumerate(NEW_JOBS, 1):
        jid, kind = job["id"], job["kind"]
        raw_cached = OUT_DIR / f"{jid}_raw.png"
        if raw_cached.exists():
            dt, raw_path = 0.0, raw_cached
        else:
            g = build_scheme_a(job["w"], job["h"], job["pos"], COMMON_NEG, job["seed"], f"core9_v1/{jid}", job["ref"])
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
        print(f"[{idx}/{total}] DONE {jid} in {dt:.1f}s -> {big_dst}", flush=True)
        cards.append({"id": jid, "label": job["label"], "kind": kind, "big": big_dst, "small": small_dst, "dt": dt})

    sheet_path = build_contact_sheet(cards)
    print("ALL DONE:", sheet_path)


if __name__ == "__main__":
    main()
