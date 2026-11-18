import os

D = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards"

# 破夜的焰光
p = os.path.join(D, "NightBatch.cs")
s = open(p, encoding="utf-8").read()
old = """        var picked = await CardSelectCmd.FromCombatPile(
            choiceContext,
            PileType.Hand.GetPile(Owner),
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, limit),
            c => blessed ? c != this : c.Type != CardType.Skill && c != this);

        var cards = picked.ToList();"""
new = """        var cards = cardPlay.IsAutoPlay
            ? PileType.Hand.GetPile(Owner).Cards
                .Where(c => blessed ? c != this : c.Type != CardType.Skill && c != this)
                .Take(limit)
                .ToList()
            : (await CardSelectCmd.FromCombatPile(
                choiceContext,
                PileType.Hand.GetPile(Owner),
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 0, limit),
                c => blessed ? c != this : c.Type != CardType.Skill && c != this)).ToList();"""
if old in s:
    s = s.replace(old, new); open(p, "w", encoding="utf-8").write(s); print("破夜的焰光 guarded")
else:
    print("!! 破夜 anchor 未命中")

# 击碎绝望：自动打出时直接不生效（换回合不能被动触发）
p2 = os.path.join(D, "DespairBatch.cs")
s2 = open(p2, encoding="utf-8").read()
old2 = """    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ShatterDespairPower>("""
new2 = """    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.IsAutoPlay)
        {
            return;
        }

        await PowerCmd.Apply<ShatterDespairPower>("""
if old2 in s2:
    s2 = s2.replace(old2, new2); open(p2, "w", encoding="utf-8").write(s2); print("击碎绝望 guarded")
else:
    print("!! 击碎绝望 anchor 未命中")

# 众志成城：自动打出时只打前一张，避免一次打二十张能力
p3 = os.path.join(D, "TribeBatch.cs")
s3 = open(p3, encoding="utf-8").read()
old3 = """        foreach (var model in powers)
        {
            var card = combat.CreateCard(model, Owner);
            if (IsUpgraded)"""
new3 = """        foreach (var model in cardPlay.IsAutoPlay ? powers.Take(1) : powers)
        {
            var card = combat.CreateCard(model, Owner);
            if (IsUpgraded)"""
if old3 in s3:
    s3 = s3.replace(old3, new3); open(p3, "w", encoding="utf-8").write(s3); print("众志成城 guarded")
else:
    print("!! 众志成城 anchor 未命中")
