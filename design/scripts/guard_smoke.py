p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\TribeBatch.cs"
s = open(p, encoding="utf-8").read()
old = """        var picked = await CardSelectCmd.FromCombatPile(
            choiceContext,
            PileType.Discard.GetPile(Owner),
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, 99));

        foreach (var card in picked.ToList())"""
new = """        var picked = cardPlay.IsAutoPlay
            ? PileType.Discard.GetPile(Owner).Cards.Take(3).ToList()
            : (await CardSelectCmd.FromCombatPile(
                choiceContext,
                PileType.Discard.GetPile(Owner),
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 0, 99))).ToList();

        foreach (var card in picked)"""
if old in s:
    s = s.replace(old, new); open(p, "w", encoding="utf-8").write(s); print("烟谜主 加了自动打出保护")
else:
    print("!! anchor 未命中")
