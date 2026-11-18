import json, re
assets = open(r"E:\桃乐丝1\projects\Mavuika\.godot\mono\temp\obj\project.assets.json", encoding="utf-8").read()
base_lib = re.search(r"Alchyr\.Sts2\.BaseLib/([\d.]+)", assets)
ritsu = re.search(r"STS2\.RitsuLib\.Compat\.0\.111\.0/([\d.]+)", assets)
print("BaseLib:", base_lib.group(1) if base_lib else "?")
print("RitsuLib:", ritsu.group(1) if ritsu else "?")

p = r"E:\桃乐丝1\projects\Mavuika\Mavuika.json"
d = json.load(open(p, encoding="utf-8"))
d["min_game_version"] = "0.111.0"
if base_lib:
    d["dependencies"][0]["min_version"] = base_lib.group(1)
if ritsu:
    d["dependencies"][1]["min_version"] = ritsu.group(1)
json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("manifest:", d["min_game_version"], d["dependencies"])
