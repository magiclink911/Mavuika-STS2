import os, re, json

D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"

# 1) 圣火相传：自动打出时改为直接拿最前面 N 张
p = os.path.join(D, "RareBatch.cs")
s = open(p, encoding="utf-8").read()
old = """        var picked = await CardSelectCmd.FromCombatPile(
            choiceContext,
            PileType.Draw.GetPile(Owner),
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, DynamicVars.Cards.IntValue),
            c => c != this);"""
new = """        var picked = cardPlay.IsAutoPlay
            ? PileType.Draw.GetPile(Owner).Cards
                .Where(c => c != this)
                .Take(DynamicVars.Cards.IntValue)
                .ToList()
            : (await CardSelectCmd.FromCombatPile(
                choiceContext,
                PileType.Draw.GetPile(Owner),
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, DynamicVars.Cards.IntValue),
                c => c != this)).ToList();"""
if old in s:
    s = s.replace(old, new); open(p, "w", encoding="utf-8").write(s); print("圣火相传 guarded")
else:
    print("!! 圣火相传 anchor 未命中")
