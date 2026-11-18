import io
buf = io.StringIO()
for p, ln in ((r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\NightBatch.cs", 195),
              (r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BurnStreamCards.cs", 165)):
    lines = open(p, encoding="utf-8").read().splitlines()
    buf.write(f"### {p}\n")
    for i in range(ln, min(ln + 30, len(lines))):
        buf.write(f"{i+1}: {lines[i]}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_two_p.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
