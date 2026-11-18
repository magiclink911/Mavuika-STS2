import json
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-STRIKE_MAVUIKA.description"] = "造成 {Damage:diff()} 点伤害。\n[gold]夜魂加持[/gold]：额外造成 2 点伤害。"
d["MAVUIKA-SIDE_SLASH.description"] = "造成 {Damage:diff()} 点伤害。\n[gold]夜魂加持[/gold]：额外造成 2 点伤害。"
d["MAVUIKA-UNQUENCHED_EMBER.description"] = "造成 {Damage:diff()} 点伤害；这张牌打出后回到手中。\n[gold]夜魂加持[/gold]：额外造成 1 点伤害。"
d["MAVUIKA-TAIL_FLAME.description"] = "造成 {Damage:diff()} 点伤害。\n若本回合打出过[gold]驰轮车[/gold]牌，额外造成 6 点伤害。"
d["MAVUIKA-DEATHBED_BLAZE.description"] = "造成 {Damage:diff()} 点伤害。\n若你的生命低于一半，改为造成 {LowHpDamage:diff()} 点伤害。"
d["MAVUIKA-FATE_WEAVER_STRIKE.description"] = "造成 {Damage:diff()} 点伤害。\n[gold]迸发[/gold] 10 点[gold]夜魂[/gold]：改为造成 {BurstDamage:diff()} 点伤害。"
d["MAVUIKA-SUNFALL_SLASH.description"] = "对所有敌人造成 {Damage:diff()} 点伤害。\n[gold]迸发[/gold] 全部[gold]夜魂[/gold]：每消耗 1 点，额外造成 {PerNightsoul:diff()} 点伤害。"
d["MAVUIKA-BURN_OUT.description"] = "造成 {Damage:diff()} 点伤害。\n[gold]迸发[/gold] 全部[gold]夜魂[/gold]：每消耗 1 点，额外造成 {PerNightsoul:diff()} 点伤害。\n若击杀目标，返还消耗的夜魂。"
d["MAVUIKA-STUBBORN_STRUGGLE.description"] = "造成 {Damage:diff()} 点伤害；若手中有状态牌，改为造成 {Smash:diff()} 点伤害。\n[gold]夜魂加持[/gold]：伤害增加 4 点。"
d["MAVUIKA-FLAMESTRIDER_CHARGE.description"] = "造成 {Damage:diff()} 点伤害，每消耗过一张[gold]燃素[/gold]，额外造成 {PerCard:diff()} 点伤害。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("描述已恢复两段式")
