import json
p = r"E:\桃乐丝1\projects\Mavuika\Mavuika.json"
raw = open(p, encoding="utf-8-sig").read()
d = json.loads(raw)
d["min_game_version"] = "0.111.0"
d["dependencies"][0]["min_version"] = "3.4.8"
d["dependencies"][1]["min_version"] = "0.6.14"
open(p, "w", encoding="utf-8-sig").write(json.dumps(d, ensure_ascii=False, indent=2))
print("已写回:", d["min_game_version"], d["dependencies"])
