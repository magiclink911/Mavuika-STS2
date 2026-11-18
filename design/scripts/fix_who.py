import json
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-WHO_DARES_STOP.description"] = "消耗抽牌堆与手中所有「[gold]燃素[/gold]」，每张对所有敌人造成 {Damage:diff()} 点伤害。\n[gold]夜魂加持[/gold]：每张额外造成 3 点伤害。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("who dares stop desc fixed")
