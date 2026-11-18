import glob, os, json

D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"
PARAM = "(CardModel card, Creature? _) => "
count = 0
for p in glob.glob(os.path.join(D, "*.cs")):
    s = open(p, encoding="utf-8").read()
    if PARAM not in s:
        continue
    out = []; i = 0
    while True:
        k = s.find("WithMultiplier(", i)
        if k == -1:
            out.append(s[i:]); break
        out.append(s[i:k])
        op = k + len("WithMultiplier(")
        depth = 1; j = op
        while j < len(s) and depth > 0:
            if s[j] == "(": depth += 1
            elif s[j] == ")": depth -= 1
            j += 1
        inner = s[op:j-1]
        if PARAM in inner and "SafeCalc.Run" not in inner:
            expr = inner.split(PARAM, 1)[1]
            out.append("WithMultiplier(" + PARAM + "SafeCalc.Run(() => " + expr + "))")
            count += 1
        else:
            out.append("WithMultiplier(" + inner + ")")
        i = j
    s2 = "".join(out)
    if s2 != s:
        open(p, "w", encoding="utf-8").write(s2)
print("再包装", count, "个")

pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-FATE_WEAVER_STRIKE.description"] = "造成 {CalculatedDamage} 点伤害。\n[gold]迸发[/gold] 10 点[gold]夜魂[/gold]：伤害翻倍。"
d["MAVUIKA-DEATHBED_BLAZE.description"] = "造成 {CalculatedDamage} 点伤害。\n若你的生命低于一半，伤害翻倍。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("两张描述已改")

p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\BlessedText.cs"
s2 = open(p2, encoding="utf-8").read()
s2 = s2.replace('            Cards.FateWeaverStrike => $"造成 {v.Damage.BaseValue + 12} 点伤害。",\n', "")
s2 = s2.replace('            Cards.DeathbedBlaze => $"造成 {v["LowHpDamage"].BaseValue} 点伤害。",\n', "")
open(p2, "w", encoding="utf-8").write(s2)
print("BlessedText 清理")
