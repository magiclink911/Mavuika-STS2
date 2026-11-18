import json
p = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\characters.json"
d = json.load(open(p, encoding="utf-8"))
d["MAVUIKA-MAVUIKA.description"] = "原神玛薇卡测试版by苦瓜"
json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("description:", d["MAVUIKA-MAVUIKA.description"])
print("title:", d["MAVUIKA-MAVUIKA.title"])
