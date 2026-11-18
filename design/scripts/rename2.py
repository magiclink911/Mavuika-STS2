import json
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\RareBatch.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("KindledLegacy", "SacredFlameLegacy").replace("class Flawless(", "class FlawlessGuard(")
open(p, "w", encoding="utf-8").write(s)
print("classes renamed")

pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
for old, new in (("KINDLED_LEGACY", "SACRED_FLAME_LEGACY"), ("FLAWLESS", "FLAWLESS_GUARD")):
    for suffix in ("title", "description", "selectionScreenPrompt"):
        k = f"MAVUIKA-{old}.{suffix}"
        if k in d:
            d[f"MAVUIKA-{new}.{suffix}"] = d.pop(k)
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("loc keys renamed")
