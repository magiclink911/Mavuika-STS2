import glob, os, re, json
from openpyxl import load_workbook

# 1) 措辞：力量
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("（可以受到攻击力加成）", "（可以被力量影响）")
open(p, "w", encoding="utf-8").write(s)
print("措辞改为「可以被力量影响」")

# 2) 以游戏内文本为准同步表格
loc = json.load(open(r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json", encoding="utf-8"))

def cid(c):
    x = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", c)
    x = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", x)
    return x.upper()

tbl = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(tbl); ws = wb["卡牌配置表"]
updated = 0
for r in range(3, ws.max_row + 1):
    cls = ws.cell(r, 3).value
    if not cls or not isinstance(cls, str):
        continue
    key = f"MAVUIKA-{cid(cls)}.description"
    text = loc.get(key)
    if not text:
        continue
    lines = [ln.strip() for ln in text.replace("\\n", "\n").split("\n") if ln.strip()]
    plain = [ln for ln in lines if "夜魂加持" not in ln]
    blessed = [ln for ln in lines if "夜魂加持" in ln]
    base = " ".join(plain)
    bles = " ".join(blessed).replace("[gold]夜魂加持[/gold]：", "").replace("[gold]夜魂加持[/gold]:", "")
    ws.cell(r, 9).value = base
    if bles:
        ws.cell(r, 10).value = bles
    updated += 1

# 升级后明确改过的三张
for r in range(3, ws.max_row + 1):
    name = ws.cell(r, 2).value
    if name == "不稳定燃烧":
        ws.cell(r, 11).value = "失去 3 点生命，然后恢复 3 点生命，抽 2 张牌。"
    elif name == "火神形态":
        ws.cell(r, 11).value = "费用降为 2。回合开始时，获得 10 点夜魂、5 点格挡和 1 点力量。"
wb.save(tbl)
print("表格同步行数:", updated)
