import json, glob, os
from openpyxl import load_workbook

REP = [
 ("己方回合开始时", "回合开始时"),
 ("你的回合开始时", "回合开始时"),
 ("己方回合结束时", "回合结束时"),
 ("回合开始时：", "回合开始时，"),
 ("回合结束时：", "回合结束时，"),
]

for p in glob.glob(r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\*.json"):
    d = json.load(open(p, encoding="utf-8"))
    n = 0
    for k, v in list(d.items()):
        if isinstance(v, str):
            nv = v
            for a, b in REP:
                nv = nv.replace(a, b)
            if nv != v:
                d[k] = nv; n += 1
    if n:
        json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
    print(os.path.basename(p), "改了", n)

tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
m = 0
for r in range(3, ws.max_row+1):
    for c in (9, 10, 11, 12):
        v = ws.cell(r, c).value
        if isinstance(v, str):
            nv = v
            for a, b in REP:
                nv = nv.replace(a, b)
            if nv != v:
                ws.cell(r, c).value = nv; m += 1
wb.save(tbl)
print("表格改了", m, "格")
