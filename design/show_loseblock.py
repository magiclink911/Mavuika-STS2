import io
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\RareBatch.cs"
lines = open(p, encoding="utf-8").read().splitlines()
buf = io.StringIO()
for i in range(244, min(266, len(lines))):
    buf.write(f"{i+1}: {lines[i]}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_lb.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
