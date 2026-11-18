p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\LiveDamage.cs"
s = open(p, encoding="utf-8").read()
old = """                case Cards.SunfallSlash:
                case Cards.BurnOut:
                {
                    var spent = Math.Min(Nightsoul.Get(owner), MainFile.MaxBurstPerTrigger);
                    return v.Damage.BaseValue + spent * v["PerNightsoul"].BaseValue;
                }"""
new = """                case Cards.SunfallSlash:
                    return v.Damage.BaseValue
                           + Nightsoul.Get(owner) * v["PerNightsoul"].BaseValue;

                case Cards.BurnOut:
                {
                    var spent = Math.Min(Nightsoul.Get(owner), MainFile.MaxBurstPerTrigger);
                    return v.Damage.BaseValue + spent * v["PerNightsoul"].BaseValue;
                }"""
if old in s:
    s = s.replace(old, new); open(p, "w", encoding="utf-8").write(s); print("手牌实时伤害同步去上限")
else:
    print("!! anchor 未命中")
