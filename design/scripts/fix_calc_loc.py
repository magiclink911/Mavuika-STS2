import json
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-SUNS_FALL.description"] = "造成 {CalculatedDamage} 点伤害。\n[gold]夜魂加持[/gold]：伤害增加 20%。"
d["MAVUIKA-HEROIC_FLAME.description"] = "对所有敌人造成 {CalculatedDamage} 点伤害。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("loc updated")

p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\BlessedText.cs"
s = open(p, encoding="utf-8").read()
s = s.replace('            Cards.SunsFall => "造成等同于本场累计获得[gold]夜魂[/gold]值 120% 的伤害。",\n', "")
s = s.replace('            Cards.HeroicFlame => $"对所有敌人造成 {v.Damage.BaseValue} 点伤害。",\n', "")
open(p, "w", encoding="utf-8").write(s)
print("blessed text cleaned")
