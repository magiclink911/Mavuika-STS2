import glob, os, io
from openpyxl import load_workbook
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\FlamestriderCards.cs"
s = open(p, encoding="utf-8").read()
i = s.index("public class EngineRoar")
j = s.index("public class ", i + 10)
buf = io.StringIO()
buf.write(s[i:j])
buf.write("\n=== 表格 ===\n")
t = [x for x in glob.glob(r"E:\桃乐丝1\projects\Mavuika\design\*_v15.xlsx") if not os.path.basename(x).startswith("~$")][0]
ws = load_workbook(t)["卡牌配置表"]
for r in range(3, ws.max_row+1):
    if ws.cell(r,2).value == "引擎轰鸣":
        buf.write(f"平时: {ws.cell(r,9).value}\n升级: {ws.cell(r,11).value}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_roar.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
