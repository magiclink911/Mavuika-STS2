import io
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\FlamestriderCards.cs"
s = open(p, encoding="utf-8").read()
i = s.index("public static class PhlogistonFactory")
buf = io.StringIO()
buf.write(s[i:i+2600])
open(r"E:\桃乐丝1\projects\Mavuika\design\_fac.txt","w",encoding="utf-8").write(buf.getvalue())
print("ok")
