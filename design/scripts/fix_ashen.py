p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\RareBatch.cs"
s = open(p, encoding="utf-8").read()
old = """        var discard = PileType.Discard.GetPile(Owner).Cards.ToList();
        foreach (var card in discard)
        {
            await CardPileCmd.Add(card, PileType.Draw);
        }"""
new = """        var discard = PileType.Discard.GetPile(Owner).Cards.ToList();
        foreach (var card in discard)
        {
            var result = await CardPileCmd.Add(card, PileType.Draw);
            CardCmd.PreviewCardPileAdd(result, 0.6f);
        }"""
if old in s:
    s = s.replace(old, new)
    open(p, "w", encoding="utf-8").write(s)
    print("ashen price preview added")
else:
    print("anchor missing")
