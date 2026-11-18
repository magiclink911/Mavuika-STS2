# -*- coding: utf-8 -*-
"""画两个夜魂图标（小火苗）：大的和小的。"""
import os

from PIL import Image, ImageDraw

OUT = r"E:\桃乐丝1\projects\Mavuika\Mavuika\images\ui"
os.makedirs(OUT, exist_ok=True)

SIZE = 512
img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
d = ImageDraw.Draw(img)

cx = SIZE / 2

def flame_pts(scale, ox=0.0, oy=0.0):
    """以中心为基准的火焰轮廓。"""
    pts = [
        (0.50, 0.02), (0.62, 0.26), (0.74, 0.30), (0.72, 0.48),
        (0.86, 0.62), (0.80, 0.82), (0.50, 0.98), (0.20, 0.82),
        (0.14, 0.62), (0.28, 0.48), (0.26, 0.30), (0.38, 0.26),
    ]
    return [((x * scale + ox), (y * scale + oy)) for x, y in pts]

# 外焰（深橙）
d.polygon(flame_pts(SIZE * 0.94, SIZE * 0.03), fill=(255, 106, 0, 255))
# 内焰（亮橙）
d.polygon(flame_pts(SIZE * 0.72, SIZE * 0.14, SIZE * 0.06), fill=(255, 158, 30, 255))
# 焰心（浅黄）
d.polygon(flame_pts(SIZE * 0.46, SIZE * 0.27, SIZE * 0.20), fill=(255, 226, 130, 255))

big = img.resize((128, 128), Image.LANCZOS)
big.save(os.path.join(OUT, "nightsoul_large.png"))
small = img.resize((48, 48), Image.LANCZOS)
small.save(os.path.join(OUT, "nightsoul_small.png"))
print("saved:", os.path.join(OUT, "nightsoul_large.png"), os.path.join(OUT, "nightsoul_small.png"))
