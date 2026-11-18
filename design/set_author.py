import json
p = r"E:\桃乐丝1\projects\Mavuika\Mavuika.json"
d = json.load(open(p, encoding="utf-8"))
d["author"] = "苦花"
d["description"] = "原神的火神玛薇卡：以生命换夜魂，以夜魂点火的角色。非官方同人作品 ｜ 制作：苦花 & 桃乐丝"
json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("author:", d["author"])
print("desc:", d["description"])
