p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\RareBatch.cs"
s = open(p, encoding="utf-8").read()
old = "        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, player);"
new = """        var added = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, player);
        CardCmd.PreviewCardPileAdd(added, 0.9f);"""
if old in s:
    s = s.replace(old, new)
    open(p, "w", encoding="utf-8").write(s)
    print("obsidian tome preview added")
else:
    print("anchor missing")
