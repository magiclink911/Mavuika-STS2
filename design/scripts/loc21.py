import json
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d.update({
 "MAVUIKA-KINDLED_LEGACY.title": "圣火相传",
 "MAVUIKA-KINDLED_LEGACY.description": "从抽牌堆中选择 {Cards:diff()} 张牌置入手牌，本回合它们的费用 -1。",
 "MAVUIKA-KINDLED_LEGACY.selectionScreenPrompt": "选择要拿到的牌",
 "MAVUIKA-FLAWLESS.title": "毫无破绽",
 "MAVUIKA-FLAWLESS.description": "获得 {Block:diff()} 点[gold]格挡[/gold]；若本回合打出过攻击牌，额外获得 4 点。\n[gold]夜魂加持[/gold]：额外获得 3 点[gold]格挡[/gold]。",
 "MAVUIKA-FUEL_DRAW.title": "燃素汲取",
 "MAVUIKA-FUEL_DRAW.description": "获得 {Nightsoul:diff()} 点[gold]夜魂[/gold]，抽 1 张牌。",
 "MAVUIKA-DUEL_STANCE.title": "决斗架势",
 "MAVUIKA-DUEL_STANCE.description": "获得 {Block:diff()} 点[gold]格挡[/gold]。\n[gold]夜魂加持[/gold]：额外获得 3 点[gold]格挡[/gold]。",
 "MAVUIKA-FLAME_DANCE.title": "焰舞",
 "MAVUIKA-FLAME_DANCE.description": "本回合内每打出 1 张攻击牌，这张牌的费用 -1。获得 {Block:diff()} 点[gold]格挡[/gold]与 {Nightsoul:diff()} 点[gold]夜魂[/gold]。",
 "MAVUIKA-ASHEN_PRICE.title": "灰烬的代价",
 "MAVUIKA-ASHEN_PRICE.description": "将弃牌堆洗回抽牌堆，恢复 {Heal:diff()} 点生命，然后抽 5 张牌。\n[gold]夜魂加持[/gold]：额外恢复 1 点生命。",
 "MAVUIKA-NATLAN_OATH.title": "纳塔之誓",
 "MAVUIKA-NATLAN_OATH.description": "[gold]迸发[/gold] 30 点[gold]夜魂[/gold]：每 10 点获得 1 点能量与 1 点[gold]力量[/gold]。",
 "MAVUIKA-UNQUENCHED_EMBER.title": "不熄火种",
 "MAVUIKA-UNQUENCHED_EMBER.description": "造成 {Damage:diff()} 点伤害，然后将这张牌放回手中。\n[gold]夜魂加持[/gold]：额外造成 1 点伤害。",
 "MAVUIKA-FLINT_STRIKE.title": "燧石突刺",
 "MAVUIKA-FLINT_STRIKE.description": "造成 {Damage:diff()} 点伤害 2 次；对[gold]格挡[/gold]造成的伤害翻倍。",
 "MAVUIKA-OBSIDIAN_TOME.title": "黑曜秘典",
 "MAVUIKA-OBSIDIAN_TOME.description": "每当你打出技能牌，将一张随机攻击牌置入你的抽牌堆。",
})
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
pp = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\powers.json"
p = json.load(open(pp, encoding="utf-8"))
for k, t, s in [
 ("MAVUIKA-OBSIDIAN_TOME_POWER", "黑曜秘典", "每当你打出技能牌，将一张随机攻击牌置入你的抽牌堆。"),
 ("MAVUIKA-ATTACK_TRACKER_POWER", "本回合攻击牌", "记录本回合打出过几张攻击牌。"),
]:
    p[f"{k}.title"] = t; p[f"{k}.description"] = s; p[f"{k}.smartDescription"] = s
json.dump(p, open(pp, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("ok")
