import glob, os, re

D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"

# 1) 安全壳类
helper = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\SafeCalc.cs"
open(helper, "w", encoding="utf-8").write('''using System;

namespace Mavuika.MavuikaCode;

/// <summary>伤害预览用的安全壳：非战斗场合（牌库/奖励）取不到数据时返回 0，不抛异常。</summary>
public static class SafeCalc
{
    public static decimal Run(Func<decimal> body)
    {
        try
        {
            return body();
        }
        catch
        {
            return 0m;
        }
    }
}
''')
print("SafeCalc 写入")

PARAM = "(CardModel card, Creature? target) => "
count = 0
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    if "WithMultiplier(" not in s or PARAM not in s:
        continue
    out = []
    i = 0
    while True:
        k = s.find("WithMultiplier(", i)
        if k == -1:
            out.append(s[i:]); break
        out.append(s[i:k])
        open_paren = k + len("WithMultiplier(")
        # 找匹配的右括号
        depth = 1; j = open_paren
        while j < len(s) and depth > 0:
            if s[j] == "(": depth += 1
            elif s[j] == ")": depth -= 1
            j += 1
        inner = s[open_paren:j-1]
        if PARAM in inner and "SafeCalc.Run" not in inner:
            expr = inner.split(PARAM, 1)[1]
            new_inner = PARAM + "SafeCalc.Run(() => " + expr + ")"
            out.append("WithMultiplier(" + new_inner + ")")
            count += 1
        else:
            out.append("WithMultiplier(" + inner + ")")
        i = j
    s2 = "".join(out)
    if s2 != s:
        open(p, "w", encoding="utf-8").write(s2)
print("包装了", count, "个 multiplier")
