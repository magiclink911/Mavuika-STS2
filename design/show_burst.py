import re
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Nightsoul.cs"
s = open(p, encoding="utf-8").read()
m = re.search(r"public static class Burst", s)
if m:
    brace = s.index("{", m.end()); depth, i = 1, brace + 1
    while i < len(s) and depth > 0:
        if s[i] == "{": depth += 1
        elif s[i] == "}": depth -= 1
        i += 1
    open(r"E:\桃乐丝1\projects\Mavuika\design\_burst.txt","w",encoding="utf-8").write(s[m.start():i])
    print("ok")
else:
    print("no Burst class")
