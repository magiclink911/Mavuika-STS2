# -*- coding: utf-8 -*-
"""校验生成的配置表。"""
from openpyxl import load_workbook

PATH = r"E:\桃乐丝1\projects\Mavuika\design\玛薇卡_卡牌配置表_v1.xlsx"
wb = load_workbook(PATH)
print("sheets:", wb.sheetnames)

ws = wb["卡牌配置表"]
print("dims:", ws.dimensions, "freeze:", ws.freeze_panes, "filter:", ws.auto_filter.ref)
print("header:", [c.value for c in ws[3]])
for r in range(4, 8):
    print("row", r, [ws.cell(row=r, column=i).value for i in (1, 2, 3, 4, 6, 11)])
print("validations:", [(dv.sqref, dv.formula1) for dv in ws.data_validations.dataValidation])

ws4 = wb["进度统计"]
print("progress rows:")
for r in range(1, 9):
    print(" ", [ws4.cell(row=r, column=i).value for i in range(1, 5)])

ws2 = wb["关键词表"]
print("kw header:", [c.value for c in ws2[1]], "rows:", ws2.max_row)
ws3 = wb["填写规则"]
print("rules rows:", ws3.max_row)
