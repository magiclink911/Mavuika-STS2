import json
import shutil
import time
import urllib.request
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

COMFY_URL = "http://127.0.0.1:8188"
COMFY_OUT = Path("E:/AI/ComfyUI_windows_portable/ComfyUI/output")
OUT_DIR = Path("E:/桃乐丝1/projects/Mavuika/design/preview/16_织命重击_动态构图4选1")
ARTIFACT_COPY = Path(
    "C:/Users/admin/.gemini/antigravity/brain/af041300-3562-4d89-8db9-81d95f6e2a12/fate_weaver_dynamic4.png"
)

COMMON_NEG = (
    "worst quality, low quality, bad anatomy, bad hands, extra fingers, "
    "fused fingers, watermark, text, blurry, 3d, photorealistic, weapon, "
    "sword, white border, split screen, star-shaped pupils"
)

MAVUIKA_BASE = (
    "clean anime cel-shaded illustration, colored warm-brown lineart, "
    "clean pale-cream flat skin, vibrant Natlan Pyro Archon Mavuika, "
    "long flowing fiery crimson-to-gold gradient hair whipping dynamically, "
    "sharp crimson-gold eyes, gold aviator sunglasses pushed up on her forehead, "
    "form-fitting black leather biker bodysuit with glowing gold tribal trim "
    "and red thigh straps, fingerless black leather gloves"
)

JOBS = [
    {
        "name": "01_rising_uppercut",
        "title": "01 · 升龙破空重拳",
        "seed": 998001,
        "prompt": (
            f"{MAVUIKA_BASE}, dynamic low tilted-angle action shot, Mavuika "
            "launching a fierce rising uppercut straight upward into the air, "
            "torso twisted naturally with her right arm driving skyward in a "
            "tightly clenched fist wreathed in roaring golden fire, left arm "
            "pulled back for balance, a spiraling pillar of lemon-yellow, "
            "crimson-orange, and bright mint-cyan Nightsoul flame erupting "
            "around her ascent, scorched volcanic rock fragments and glowing "
            "embers flying upward, dramatic foreshortening, crisp cel shading, "
            "no weapons"
        ),
    },
    {
        "name": "02_blazing_kick",
        "title": "02 · 凌空烈焰劈踢",
        "seed": 998002,
        "prompt": (
            f"{MAVUIKA_BASE}, dynamic tilted-angle mid-air action shot, "
            "Mavuika suspended high in mid-air executing a powerful downward "
            "blazing heel kick, one leg extended cleanly in a sharp diagonal "
            "arc trailing a huge crescent wave of solar-gold, crimson, and "
            "mint-cyan Nightsoul flames, her other knee bent naturally and "
            "both arms spread wide for mid-air balance with open expressive "
            "hands, fiery hair streaming behind her, glowing heat shockwave "
            "and volcanic sparks below, energetic anime keyframe composition"
        ),
    },
    {
        "name": "03_charged_haymaker",
        "title": "03 · 蓄力回旋重炮",
        "seed": 998003,
        "prompt": (
            f"{MAVUIKA_BASE}, intense Dutch-angle anime action shot, Mavuika "
            "coiled like a spring in a deep athletic lunge winding up a "
            "devastating haymaker punch, her right fist pulled back near her "
            "hip gathering a blazing miniature sun of golden-white fire and "
            "crackling mint-cyan Nightsoul lightning arcs, left hand raised "
            "forward aiming toward the viewer, fierce confident grin, hair "
            "and leather straps swept sideways by wind pressure, dark obsidian "
            "ground cracked beneath her boots, high-contrast cel shading"
        ),
    },
    {
        "name": "04_fate_ring_burst",
        "title": "04 · 引爆太阳命环",
        "seed": 998004,
        "prompt": (
            f"{MAVUIKA_BASE}, dynamic tilted-angle mid-air leap, Mavuika "
            "soaring forward and slamming her glowing fist into the center of "
            "a giant hovering Natlan geometric solar fate ring woven from "
            "golden light and mint-cyan Nightsoul runes, shattering the ring "
            "into radial shockwaves of crimson-orange fire and golden sparks, "
            "athletic arched silhouette with one knee tucked and free arm "
            "sweeping back, dramatic backlit rim lighting, clean anime "
            "keyframe illustration"
        ),
    },
]


def build_workflow(prompt: str, seed: int, prefix: str) -> dict:
    return {
        "1": {
            "class_type": "UNETLoader",
            "inputs": {
                "unet_name": "moss_image_base_bf16.safetensors",
                "weight_dtype": "default",
            },
        },
        "2": {
            "class_type": "CLIPLoader",
            "inputs": {
                "clip_name": "qwen3.5_9b_bf16.safetensors",
                "type": "moss_image",
                "device": "default",
            },
        },
        "3": {
            "class_type": "VAELoader",
            "inputs": {"vae_name": "flux2-vae.safetensors"},
        },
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
        "12": {
            "class_type": "ModelSamplingAuraFlow",
            "inputs": {"model": ["11", 0], "shift": 5.0},
        },
        "4": {
            "class_type": "CLIPTextEncode",
            "inputs": {"clip": ["11", 1], "text": prompt},
        },
        "5": {
            "class_type": "CLIPTextEncode",
            "inputs": {"clip": ["11", 1], "text": COMMON_NEG},
        },
        "6": {
            "class_type": "EmptyFlux2LatentImage",
            "inputs": {"width": 1152, "height": 864, "batch_size": 1},
        },
        "7": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["12", 0],
                "positive": ["4", 0],
                "negative": ["5", 0],
                "latent_image": ["6", 0],
                "seed": seed,
                "steps": 36,
                "cfg": 3.5,
                "sampler_name": "er_sde",
                "scheduler": "beta",
                "denoise": 1.0,
            },
        },
        "8": {
            "class_type": "VAEDecode",
            "inputs": {"samples": ["7", 0], "vae": ["3", 0]},
        },
        "9": {
            "class_type": "SaveImage",
            "inputs": {"images": ["8", 0], "filename_prefix": prefix},
        },
    }


def post_prompt(workflow: dict) -> str:
    data = json.dumps({"prompt": workflow}).encode("utf-8")
    req = urllib.request.Request(
        f"{COMFY_URL}/prompt",
        data=data,
        headers={"Content-Type": "application/json"},
    )
    with urllib.request.urlopen(req, timeout=30) as resp:
        return json.loads(resp.read().decode("utf-8"))["prompt_id"]


def wait_for_history(prompt_id: str, timeout: int = 300) -> dict:
    start = time.time()
    while time.time() - start < timeout:
        with urllib.request.urlopen(
            f"{COMFY_URL}/history/{prompt_id}", timeout=15
        ) as resp:
            hist = json.loads(resp.read().decode("utf-8"))
        if prompt_id in hist:
            return hist[prompt_id]
        time.sleep(1.5)
    raise TimeoutError(f"ComfyUI prompt {prompt_id} timed out after {timeout}s")


def center_crop_resize(img: Image.Image, target_w: int, target_h: int) -> Image.Image:
    w, h = img.size
    target_ratio = target_w / target_h
    cur_ratio = w / h
    if cur_ratio > target_ratio:
        new_w = int(round(h * target_ratio))
        left = (w - new_w) // 2
        box = (left, 0, left + new_w, h)
    else:
        new_h = int(round(w / target_ratio))
        top = (h - new_h) // 2
        box = (0, top, w, top + new_h)
    return img.crop(box).resize((target_w, target_h), Image.Resampling.LANCZOS)


def draw_sts2_attack_pentagon_preview(img_250: Image.Image) -> Image.Image:
    """Overlay a translucent STS2 attack card pentagon frame around 250x190."""
    w, h = img_250.size
    canvas = img_250.convert("RGBA")
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    # Approximate STS2 attack portrait bottom-angled pentagon mask outline
    pts = [(6, 6), (w - 6, 6), (w - 6, h - 28), (w // 2, h - 6), (6, h - 28)]
    draw.polygon(pts, outline=(255, 215, 110, 200), width=2)
    return Image.alpha_composite(canvas, overlay).convert("RGB")


def make_contact_sheet(items: list[dict], out_path: Path) -> None:
    cell_w, cell_h = 680, 560
    pad = 24
    header_h = 64
    cols, rows = 2, 2
    sheet_w = pad + cols * (cell_w + pad)
    sheet_h = header_h + pad + rows * (cell_h + pad)
    sheet = Image.new("RGB", (sheet_w, sheet_h), (24, 22, 28))
    draw = ImageDraw.Draw(sheet)

    try:
        font_title = ImageFont.truetype("msyh.ttc", 26)
        font_sub = ImageFont.truetype("msyh.ttc", 18)
    except Exception:
        font_title = ImageFont.load_default()
        font_sub = ImageFont.load_default()

    draw.text(
        (pad, 16),
        "16 · 织命重击 动态构图 4 选 1 (MOSS-Image steps=36, cfg=3.5, 无修眼)",
        fill=(255, 224, 150),
        font=font_title,
    )

    for idx, item in enumerate(items):
        r, c = divmod(idx, cols)
        x = pad + c * (cell_w + pad)
        y = header_h + pad + r * (cell_h + pad)

        draw.rectangle(
            [x, y, x + cell_w, y + cell_h],
            fill=(36, 33, 42),
            outline=(90, 82, 105),
            width=2,
        )
        draw.text((x + 14, y + 10), item["title"], fill=(255, 240, 210), font=font_sub)

        big_img = Image.open(item["big_path"]).convert("RGB")
        big_thumb = big_img.resize((640, 486), Image.Resampling.LANCZOS)
        sheet.paste(big_thumb, (x + 20, y + 44))

        small_img = Image.open(item["small_path"]).convert("RGB")
        small_framed = draw_sts2_attack_pentagon_preview(small_img)
        small_preview = small_framed.resize((175, 133), Image.Resampling.LANCZOS)
        sx = x + cell_w - 175 - 28
        sy = y + cell_h - 133 - 34
        draw.rectangle(
            [sx - 3, sy - 3, sx + 175 + 3, sy + 133 + 3],
            fill=(20, 18, 24),
            outline=(255, 200, 90),
            width=2,
        )
        sheet.paste(small_preview, (sx, sy))

    sheet.save(out_path)


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    results = []

    for job in JOBS:
        prefix = f"mavuika_b16_{job['name']}"
        wf = build_workflow(job["prompt"], job["seed"], prefix)
        t0 = time.time()
        pid = post_prompt(wf)
        hist = wait_for_history(pid, timeout=300)
        elapsed = time.time() - t0

        out_info = hist["outputs"]["9"]["images"][0]
        src_path = COMFY_OUT / out_info.get("subfolder", "") / out_info["filename"]
        raw_dst = OUT_DIR / f"{job['name']}_raw.png"
        shutil.copy2(src_path, raw_dst)

        img = Image.open(raw_dst).convert("RGB")
        big_img = center_crop_resize(img, 1000, 760)
        small_img = center_crop_resize(img, 250, 190)

        big_path = OUT_DIR / f"{job['name']}_1000x760.png"
        small_path = OUT_DIR / f"{job['name']}_250x190.png"
        big_img.save(big_path)
        small_img.save(small_path)

        print(f"[OK] {job['name']} ({elapsed:.1f}s) -> {big_path.name}")
        results.append(
            {
                "name": job["name"],
                "title": job["title"],
                "big_path": big_path,
                "small_path": small_path,
            }
        )

    contact_path = OUT_DIR / "_00_本批接触表.png"
    make_contact_sheet(results, contact_path)
    ARTIFACT_COPY.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(contact_path, ARTIFACT_COPY)
    print(f"[DONE] Contact sheet -> {contact_path}")


if __name__ == "__main__":
    main()
