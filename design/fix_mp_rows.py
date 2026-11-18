import glob, os, re
from openpyxl import load_workbook
from openpyxl.styles import Font, Alignment
def cid(n):
    s = re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", n)
    s = re.sub(r"(?<=[A-Z])(?=[A-Z][a-z])", "_", s)
    return s.upper()
p = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p); ws = wb["卡牌配置表"]
for r in range(3, ws.max_row+1):
    en = ws.cell(r,3).value
    if en in ("BlossomOffering", "LeaderAwakening"):
        ws.cell(r,14).value = cid(en)
        c = ws.cell(r,15, "已实现")
        c.font = Font(size=10, bold=True); c.alignment = Alignment(horizontal="center", vertical="center")
        print("更新", ws.cell(r,2).value, "->", cid(en))
wb.save(p)
