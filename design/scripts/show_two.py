import io
buf = io.StringIO()
for path, ln in ((r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs", 100),
                 (r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SurgeBatch.cs", 24)):
    lines = open(path, encoding="utf-8").read().splitlines()
    buf.write(f"### {path}\n")
    for i in range(ln, min(ln + 20, len(lines))):
        buf.write(f"{i+1}: {lines[i]}\n")
open(r"E:\桃乐丝1\projects\Mavuika\design\_two.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
