import json
pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-ASHES_TO_FLAME.description"] = "你的回合开始时，随机打出一张弃牌堆的攻击牌。"
d["MAVUIKA-ASHES_TO_FLAME_POWER.selectionScreenPrompt"] = ""
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
pp = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\powers.json"
p = json.load(open(pp, encoding="utf-8"))
p["MAVUIKA-ASHES_TO_FLAME_POWER.description"] = "回合开始时，随机打出一张弃牌堆的攻击牌。"
p["MAVUIKA-ASHES_TO_FLAME_POWER.smartDescription"] = "回合开始时，随机打出一张弃牌堆的攻击牌。"
json.dump(p, open(pp, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("描述已改")
