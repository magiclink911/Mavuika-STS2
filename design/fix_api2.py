import glob, os
D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode"
n = 0
for p in glob.glob(os.path.join(D, "**", "*.cs"), recursive=True):
    s = open(p, encoding="utf-8").read()
    o = s
    # 自伤：dealer 改成卡牌来源 + cardPlay
    s = s.replace("ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, Owner.Creature, cardPlay);",
                  "ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);")
    # LoseBlock 新签名
    s = s.replace("await CreatureCmd.LoseBlock(target, blockLoss);",
                  "await CreatureCmd.LoseBlock(choiceContext, target, blockLoss, Owner.Creature);")
    if s != o:
        open(p, "w", encoding="utf-8").write(s); n += 1
print("再修文件:", n)
