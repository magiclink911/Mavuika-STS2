# -*- coding: utf-8 -*-
"""玛薇卡战斗角色动作序列帧 · 预乘 Alpha 高清 WebP 压包导入脚本（严禁改动 design\\定版角色动作 原件）"""
import json
import shutil
from pathlib import Path
import numpy as np
from PIL import Image

SRC_DIR = Path(r"E:\桃乐丝1\projects\Mavuika\design\定版角色动作")
DST_DIR = Path(r"E:\桃乐丝1\projects\Mavuika\Mavuika\images\charui\combat_anim")
SCALE = 0.70
WEBP_QUALITY = 90
WEBP_METHOD = 5


def resize_rgba_premultiplied(im: Image.Image, new_w: int, new_h: int) -> Image.Image:
    """Premultiply RGB by Alpha before Lanczos resize to guarantee zero dark/green halo on fire edges."""
    rgba = im.convert("RGBA")
    arr = np.asarray(rgba, dtype=np.float32)
    alpha = arr[..., 3:4] / 255.0
    pm = arr.copy()
    pm[..., :3] *= alpha
    pm_im = Image.fromarray(np.clip(np.round(pm), 0, 255).astype(np.uint8), mode="RGBA")
    resized = pm_im.resize((new_w, new_h), Image.Resampling.LANCZOS)
    out = np.asarray(resized, dtype=np.float32)
    a = out[..., 3:4]
    mask = a > 0.5
    out[..., :3] = np.where(mask, out[..., :3] * (255.0 / np.maximum(a, 1.0)), 0.0)
    return Image.fromarray(np.clip(np.round(out), 0, 255).astype(np.uint8), mode="RGBA")


def main() -> None:
    manifest_src = SRC_DIR / "anim_manifest.json"
    manifest = json.loads(manifest_src.read_text(encoding="utf-8-sig"))

    if DST_DIR.exists():
        shutil.rmtree(DST_DIR)
    DST_DIR.mkdir(parents=True, exist_ok=True)

    out_anims = {}
    total_frames = 0
    total_src_bytes = 0
    total_dst_bytes = 0

    for anim_id, info in manifest["animations"].items():
        src_anim_dir = SRC_DIR / anim_id
        dst_anim_dir = DST_DIR / anim_id
        dst_anim_dir.mkdir(parents=True, exist_ok=True)

        orig_w = int(info["canvas_width"])
        orig_h = int(info["canvas_height"])
        new_w = max(1, int(round(orig_w * SCALE)))
        new_h = max(1, int(round(orig_h * SCALE)))
        sx = new_w / orig_w
        sy = new_h / orig_h

        out_frames = []
        for fr in info["frames"]:
            src_file = src_anim_dir / fr["file"]
            if not src_file.exists():
                raise FileNotFoundError(f"Missing frame: {src_file}")
            total_src_bytes += src_file.stat().st_size

            webp_name = Path(fr["file"]).stem + ".webp"
            dst_file = dst_anim_dir / webp_name
            with Image.open(src_file) as im:
                if im.size != (orig_w, orig_h):
                    raise RuntimeError(f"Size mismatch {src_file}: {im.size} != {(orig_w, orig_h)}")
                scaled = resize_rgba_premultiplied(im, new_w, new_h)
                scaled.save(dst_file, format="WEBP", quality=WEBP_QUALITY, method=WEBP_METHOD)
            total_dst_bytes += dst_file.stat().st_size
            total_frames += 1

            out_frames.append({
                "file": webp_name,
                "duration_ms": int(fr["duration_ms"]),
            })

        out_anims[anim_id] = {
            "slot": info["slot"],
            "state": info["state"],
            "variant": info.get("variant", ""),
            "canvas_width": new_w,
            "canvas_height": new_h,
            "pivot_x": round(float(info["pivot_x"]) * sx, 3),
            "pivot_y": round(float(info["pivot_y"]) * sy, 3),
            "idle_reference_height": round(float(info["idle_reference_height"]) * SCALE, 3),
            "loop": bool(info.get("loop", False)),
            "hold_last_frame": bool(info.get("hold_last_frame", False)),
            "frames": out_frames,
        }
        print(f"PACKED {anim_id:32s} | {len(out_frames):2d}f | {orig_w}x{orig_h} -> {new_w}x{new_h} | pivot=({out_anims[anim_id]['pivot_x']:.2f}, {out_anims[anim_id]['pivot_y']:.2f})")

    out_manifest = {
        "version": manifest.get("version", "1.0"),
        "scale": SCALE,
        "webp_quality": WEBP_QUALITY,
        "animations": out_anims,
    }
    manifest_dst = DST_DIR / "anim_manifest.json"
    manifest_dst.write_text(json.dumps(out_manifest, ensure_ascii=False, indent=2), encoding="utf-8")

    print(
        f"\nDONE! {len(out_anims)} animations, {total_frames} frames | "
        f"Master PNG: {total_src_bytes / 1048576:.2f} MB -> Game WebP: {total_dst_bytes / 1048576:.2f} MB "
        f"({100.0 * total_dst_bytes / max(1, total_src_bytes):.1f}%)"
    )


if __name__ == "__main__":
    main()
