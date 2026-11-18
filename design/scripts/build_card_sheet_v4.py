# -*- coding: utf-8 -*-
"""v3 -> v4：删掉「升级改动」一列，保留其他全部内容与样式。"""
import glob
import os
from openpyxl import load_workbook
from openpyxl.utils import get_column_letter

DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
SRC = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v3.xlsx")
DST = os.path.join(DESIGN, "玛薇卡_卡牌配置表_v4.xlsx")

wb = load_workbook(SRC)
ws = wb["卡牌配置表"]

# 找到「升级改动」所在列，删掉
target_idx = None
for i in range(1, ws.max_column + 1):
    if ws.cell(row=3, column=i).value == "升级改动":
        target_idx = i
        break
assert target_idx is not None, "没找到升级改动列"
ws.delete_cols(target_idx, 1)
print("deleted column", target_idx)

# 清掉删除后残留的带样式空列
while ws.max_column > 13:
    ws.delete_cols(ws.max_column, 1)
print("max_column now:", ws.max_column)

# 合并单元格也要缩回 13 列，否则 max_column 会被撑回 14
ws.merged_cells.ranges = [r for r in ws.merged_cells.ranges if r.max_col <= 13]
ws.merge_cells(start_row=1, start_column=1, end_row=1, end_column=13)
ws.merge_cells(start_row=2, start_column=1, end_row=2, end_column=13)

ws["A1"] = "玛薇卡 Mod · 卡牌配置表 v4　　填完把文件发给桃乐丝，人家照着写代码"
ws["A2"] = ("只写文字，不用填数字列。四段效果分开填：未升级平时 / 未升级加持 / 升级后平时 / 升级后加持。"
            "没有加持版本或升级不改的那几格留空。数字直接写在句子里，桃乐丝会自己读出来。")

# 「填写规则」表里也把升级改动那行去掉
rules = wb["填写规则"]
for r in range(rules.max_row, 1, -1):
    if rules.cell(row=r, column=1).value == "升级改动":
        rules.delete_rows(r, 1)
        print("deleted rules row", r)
        break

last_col = ws.max_column
ws.auto_filter.ref = f"A3:{get_column_letter(last_col)}160"

wb.save(DST)
print("saved:", DST)

# 校验
wb2 = load_workbook(DST)
w = wb2["卡牌配置表"]
print("cols:", w.max_column)
print("header:", [c.value for c in w[3]])
print("M001:", [w.cell(row=4, column=i).value for i in range(1, w.max_column + 1)])
print("sheets:", wb2.sheetnames)
