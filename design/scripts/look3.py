import glob, os, re
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\FlamestriderCards.cs"
s = open(p, encoding="utf-8").read()
i = s.index("public class EngineRoar")
j = s.index("public class ", i + 10)
print(s[i:j])
