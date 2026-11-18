import glob, os, re
from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
DESIGN = r"E:\桃乐丝1\projects\Mavuika\design"
p = [x for x in glob.glob(os.path.join(DESIGN, "*_v14.xlsx")) if not os.path.basename(x).startswith("~$")][0]
wb = load_workbook(p); ws = wb["卡牌配置表"]

# 找最大编号
mx = 0
for r in range(4, ws.max_row+1):
    v = ws.cell(r,1).value
    if isinstance(v, str) and re.fullmatch(r"M\d+", v):
        mx = max(mx, int(v[1:]))
print("最大编号 M%d" % mx)

thin = Side(style="thin", color="D9D9D9")
edge = Border(left=thin, right=thin, top=thin, bottom=thin)

# 加「多人」列
col = ws.max_column + 1
h = ws.cell(3, col, "多人")
h.font = Font(bold=True, color="FFFFFF"); h.fill = PatternFill("solid", fgColor="FF7A1A")
h.alignment = Alignment(horizontal="center", vertical="center"); h.border = edge
ws.column_dimensions[h.column_letter].width = 8
for r in range(4, ws.max_row+1):
    if ws.cell(r,2).value:
        c = ws.cell(r, col, None); c.border = edge

# 追加三行空位
start = ws.max_row + 1
for i in range(3):
    r = start + i
    ws.cell(r,1).value = f"M{mx+1+i:03d}"
    ws.cell(r,5).value = "技能"
    ws.cell(r,6).value = "罕见"
    ws.cell(r,15).value = "待做"
    ws.cell(r,16).value = "是"
    for cc in range(1, col+1):
        cell = ws.cell(r, cc)
        cell.border = edge
        cell.font = Font(size=10)
        cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
    print("新增行", r, ws.cell(r,1).value)

try:
    wb.save(p); out = p
except PermissionError:
    out = p.replace("_v14","_v15"); wb.save(out)
print("saved:", os.path.basename(out))
