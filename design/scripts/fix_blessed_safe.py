import os
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\BlessedText.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("        var body = Resolve(card);", "        var body = SafeResolve(card);")
if "private static string? SafeResolve" not in s:
    idx = s.rindex("}")
    s = s[:idx] + '''
    /// <summary>描述渲染绝不能抛异常，否则整个界面会卡住。</summary>
    private static string? SafeResolve(CardModel card)
    {
        try
        {
            return Resolve(card);
        }
        catch
        {
            return null;
        }
    }
''' + s[idx:]
open(p, "w", encoding="utf-8").write(s)
print("BlessedText 加安全壳")

# 众志成城 / 击碎绝望 不被随机打出
for path, cls in ((r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\TribeBatch.cs", "UnitedFront"),
                  (r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\DespairBatch.cs", "ShatterDespair")):
    s2 = open(path, encoding="utf-8").read()
    m = s2.find(f"public class {cls}(")
    if m == -1:
        print("!! 找不到", cls); continue
    brace = s2.index("{", m) + 1
    prop = "\n    /// <summary>不让随机效果把它打出来。</summary>\n    public override bool CanBeGeneratedInCombat => false;\n"
    if "CanBeGeneratedInCombat" not in s2[m:m+800]:
        s2 = s2[:brace] + prop + s2[brace:]
        open(path, "w", encoding="utf-8").write(s2)
        print("标记不可随机生成:", cls)
