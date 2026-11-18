import glob, os, re

D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode"
files = glob.glob(os.path.join(D, "**", "*.cs"), recursive=True)
n_from = n_dmg = 0
for p in files:
    s = open(p, encoding="utf-8").read()
    orig = s
    # 1) FromCard(this) -> FromCard(this, cardPlay)
    s = s.replace(".FromCard(this)", ".FromCard(this, cardPlay)")
    # 2) FromCard(SourceCard) -> 非 OnPlay 场合传 null
    s = s.replace(".FromCard(SourceCard)", ".FromCard(SourceCard, null)")
    # 3) 自伤类 Damage 补 cardPlay
    s = s.replace("ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, Owner.Creature);",
                  "ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, Owner.Creature, cardPlay);")
    s = s.replace("ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, (CardModel?)null);",
                  "ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, (CardModel?)null, cardPlay);")
    s = s.replace("ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this);",
                  "ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);")
    if s != orig:
        open(p, "w", encoding="utf-8").write(s)
        n_from += 1
print("改动文件数:", n_from)
