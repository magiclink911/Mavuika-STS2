# -*- coding: utf-8 -*-
"""玛薇卡卡图 · 游戏内无损压暗调色导入脚本（严禁改动 design\\定版卡图 原件）"""
import functools
import hashlib
import math
import shutil
from pathlib import Path
from PIL import Image, ImageDraw, ImageEnhance, ImageOps

SRC_DIR = Path(r"E:\桃乐丝1\projects\Mavuika\design\定版卡图")
DST_DIR = Path(r"E:\桃乐丝1\projects\Mavuika\Mavuika\images\card_portraits")
PREVIEW_PROJECT = Path(r"E:\桃乐丝1\projects\Mavuika\design\preview\ingame_tone_compare_v2.png")
PREVIEW_BRAIN = Path(
    r"C:\Users\admin\.gemini\antigravity\brain\af041300-3562-4d89-8db9-81d95f6e2a12\ingame_tone_compare_v2.png"
)

# 常规卡面调色参数（2026-12-05 按苦花主人意见提亮：轻度收暗保留鲜亮观感与线条层次）
STD_PRESET = {
    "gamma": 1.06,
    "brightness": 0.95,
    "saturation": 0.90,
    "contrast": 1.03,
    "vignette": 0.08,
}

# 先古暗夜竖版调色参数（2026-12-05 同步提亮，保留夜空细节与圣辉层次）
ANCIENT_PRESET = {
    "gamma": 1.03,
    "brightness": 0.97,
    "saturation": 0.93,
    "contrast": 1.02,
    "vignette": 0.04,
}


def sha256_file(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def build_gamma_lut(gamma: float) -> list[int]:
    return [min(255, max(0, int(round(((i / 255.0) ** gamma) * 255.0)))) for i in range(256)]


@functools.lru_cache(maxsize=16)
def make_vignette_mask(size: tuple[int, int], strength: float) -> Image.Image:
    w, h = size
    cx, cy = w * 0.5, h * 0.5
    max_r = math.hypot(cx, cy)
    mask = Image.new("L", (w, h))
    px = mask.load()
    for y in range(h):
        dy = y - cy
        for x in range(w):
            r = math.hypot(x - cx, dy) / max_r
            # 中心 45% 保持 1.0 原亮，边缘平滑压暗至 (1 - strength)
            t = max(0.0, min(1.0, (r - 0.45) / 0.55))
            smooth = t * t * (3.0 - 2.0 * t)
            factor = 1.0 - strength * smooth
            px[x, y] = int(round(factor * 255.0))
    return mask


def tone_image(im: Image.Image, preset: dict[str, float]) -> Image.Image:
    has_alpha = im.mode in ("RGBA", "LA")
    alpha = im.getchannel("A") if has_alpha else None
    rgb = im.convert("RGB")

    lut = build_gamma_lut(preset["gamma"])
    rgb = rgb.point(lut * 3)
    rgb = ImageEnhance.Color(rgb).enhance(preset["saturation"])
    rgb = ImageEnhance.Brightness(rgb).enhance(preset["brightness"])
    rgb = ImageEnhance.Contrast(rgb).enhance(preset["contrast"])

    if preset["vignette"] > 0:
        vmask = make_vignette_mask(rgb.size, preset["vignette"])
        dark = Image.new("RGB", rgb.size, (0, 0, 0))
        rgb = Image.composite(rgb, dark, vmask)

    if alpha is not None:
        rgba = rgb.convert("RGBA")
        rgba.putalpha(alpha)
        return rgba
    return rgb


def main() -> None:
    big_src_dir = SRC_DIR / "big"
    small_src_dir = SRC_DIR / "small"
    files = sorted(p.name for p in big_src_dir.glob("*.png"))
    if not files:
        raise RuntimeError(f"No PNGs found in {big_src_dir}")

    # 记录原件哈希，确保全程零改动
    master_hashes = {}
    for name in files:
        master_hashes[f"big/{name}"] = sha256_file(big_src_dir / name)
        master_hashes[f"small/{name}"] = sha256_file(small_src_dir / name)

    DST_DIR.mkdir(parents=True, exist_ok=True)
    (DST_DIR / "big").mkdir(parents=True, exist_ok=True)
    PREVIEW_PROJECT.parent.mkdir(parents=True, exist_ok=True)

    pairs: list[tuple[str, Image.Image, Image.Image]] = []
    for name in files:
        with Image.open(big_src_dir / name) as bi:
            is_ancient = bi.height > bi.width or "night_lords_edict" in name
            preset = ANCIENT_PRESET if is_ancient else STD_PRESET
            toned_big = tone_image(bi, preset)
            toned_big.save(DST_DIR / "big" / name, optimize=False)
            pairs.append((name, bi.convert("RGB"), toned_big.convert("RGB")))

        small_path = small_src_dir / name
        if small_path.exists():
            with Image.open(small_path) as si:
                toned_small = tone_image(si, preset)
                toned_small.save(DST_DIR / name, optimize=False)
        print(f"TONED {name} ({'ANCIENT' if is_ancient else 'STD'}) -> {DST_DIR / name}")

    # 校验原件哈希完全一致
    for rel, h0 in master_hashes.items():
        h1 = sha256_file(SRC_DIR / rel)
        if h0 != h1:
            raise RuntimeError(f"Master file modified unexpectedly: {rel}")
    print("MASTER_HASH_VERIFIED_UNTOUCHED")

    # 生成 2 列 × 3 组的前后对比预览图
    cols = 2
    rows = math.ceil(len(pairs) / cols)
    cell_w, cell_h = 880, 360
    sheet = Image.new("RGB", (cols * cell_w + 40, rows * cell_h + 60), (22, 18, 20))
    draw = ImageDraw.Draw(sheet)
    draw.text(
        (24, 16),
        "Mavuika In-Game Card Tone Compare (Left: Untouched Master | Right: Toned In-Game)",
        fill=(255, 220, 170),
    )

    for idx, (name, orig, toned) in enumerate(pairs):
        r, c = divmod(idx, cols)
        x0, y0 = 20 + c * cell_w, 48 + r * cell_h
        draw.rectangle([x0, y0, x0 + cell_w - 16, y0 + cell_h - 16], fill=(32, 26, 28), outline=(90, 68, 56), width=2)
        draw.text((x0 + 14, y0 + 10), f"{name}  |  Left: Master   vs   Right: In-Game Toned", fill=(245, 215, 175))

        orig_fit = ImageOps.contain(orig, (400, 290), Image.Resampling.LANCZOS)
        toned_fit = ImageOps.contain(toned, (400, 290), Image.Resampling.LANCZOS)

        ox = x0 + 18 + (400 - orig_fit.width) // 2
        oy = y0 + 42 + (290 - orig_fit.height) // 2
        tx = x0 + 444 + (400 - toned_fit.width) // 2
        ty = y0 + 42 + (290 - toned_fit.height) // 2

        sheet.paste(orig_fit, (ox, oy))
        sheet.paste(toned_fit, (tx, ty))

    sheet.save(PREVIEW_PROJECT)
    PREVIEW_BRAIN.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(PREVIEW_PROJECT, PREVIEW_BRAIN)
    print("PREVIEW_SAVED:", PREVIEW_PROJECT)


if __name__ == "__main__":
    main()
