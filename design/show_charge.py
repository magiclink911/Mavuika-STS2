p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\FlamestriderBatch2.cs"
s = open(p, encoding="utf-8").read()
i = s.index("public class FlamestriderCharge")
j = s.index("public class ", i + 10)
print(s[i:j])
