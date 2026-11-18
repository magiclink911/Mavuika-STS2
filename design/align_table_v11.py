# -*- coding: utf-8 -*-
"""对齐表格数值：升级后加持值按「基础+固定加成」重算，并去掉牺牲关键词。"""
import glob
import os

from openpyxl import load_workbook

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
SRC = glob.glob(os.path.join(DESIGN, "*卡牌配置表_v10.xlsx"))[0]
DST = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v11.xlsx")

wb = load_workbook(SRC)
ws = wb["卡牌配置表"]

fixes = {
    "打击": ("造成 8 点伤害。", "造成 10 点伤害。"),
    "防御": ("获得 7 点格挡。", "获得 9 点格挡。"),
    "横劈": ("造成 16 点伤害。", "造成 18 点伤害。"),
}

touched = []
for r in range(4, ws.max_row + 1):
    name = ws.cell(r, 2).value
    if name in fixes:
        up, upbless = fixes[name]
        ws.cell(r, 11).value = up
        ws.cell(r, 12).value = upbless
        touched.append(f"{ws.cell(r, 1).value} {name}: {up} / {upbless}")

    # 去掉牺牲关键词
    kw = ws.cell(r, 8).value
    if isinstance(kw, str) and "牺牲" in kw:
        parts = [p.strip() for p in kw.replace("、", ",").split(",") if p.strip() and "牺牲" not in p]
        ws.cell(r, 8).value = "、".join(parts) if parts else None

# 关键词表删掉牺牲行
ws2 = wb["关键词表"]
for r in range(ws2.max_row, 1, -1):
    if ws2.cell(r, 1).value == "牺牲":
        ws2.delete_rows(r, 1)
        touched.append("关键词表：删除牺牲")
        break

wb.save(DST)
print("\n".join(touched))
print("saved:", DST)
