p = r"E:\桃乐丝1\projects\Mavuika\Mavuika.csproj"
s = open(p, encoding="utf-8").read()
s = s.replace('STS2.RitsuLib.Compat.0.107.1', 'STS2.RitsuLib.Compat.0.111.0')
open(p, "w", encoding="utf-8").write(s)
print("csproj 已切到 Compat.0.111.0")
