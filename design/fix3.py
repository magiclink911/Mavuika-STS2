import re

# 1) 引擎轰鸣：升级后文案加「升级后的」
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
anchor = "                    if (card.Type != MegaCrit.Sts2.Core.Entities.Cards.CardType.Attack)"
if "EngineRoar" not in s:
    inject = '''                    if (card is Cards.EngineRoar && card.IsUpgraded)
                    {
                        description = description.Replace("「[gold]燃素[/gold]」", "升级后的「[gold]燃素[/gold]」");
                    }

'''
    s = s.replace(anchor, inject + anchor, 1)
    open(p, "w", encoding="utf-8").write(s)
    print("engine roar desc fixed")

# 2) 重燃战意：预览两张衍生牌
p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\ReigniteWill.cs"
s2 = open(p2, encoding="utf-8").read()
if "FromCard<ReigniteWillBurnout>" not in s2:
    s2 = s2.replace("""public class ReigniteWill() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.Self)
{""",
"""public class ReigniteWill() : MavuikaCard(2, CardType.Attack, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromCard<ReigniteWillBurnout>(IsUpgraded),
        HoverTipFactory.FromCard<ReigniteWillSoulflame>(IsUpgraded)
    ];
""")
    if "using MegaCrit.Sts2.Core.HoverTips;" not in s2:
        s2 = s2.replace("using MegaCrit.Sts2.Core.GameActions.Multiplayer;",
                        "using MegaCrit.Sts2.Core.GameActions.Multiplayer;\nusing MegaCrit.Sts2.Core.HoverTips;", 1)
    open(p2, "w", encoding="utf-8").write(s2)
    print("reignite preview added")

# 3) 沟通地脉 + 熔火：改成 Counter 让数字显示，卡牌重复施加则跳过
p3 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SurgeBatch.cs"
s3 = open(p3, encoding="utf-8").read()
s3 = s3.replace("""    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>图标上显示累计获得的夜魂。</summary>
    public override int DisplayAmount => _accumulated;""",
"""    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>图标上显示累计获得的夜魂。</summary>
    public override int DisplayAmount => _accumulated;""")
s3 = s3.replace("""    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<LeyLineCommunionPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }""",
"""    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.GetPower<LeyLineCommunionPower>() is not null)
        {
            return;
        }

        await PowerCmd.Apply<LeyLineCommunionPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }""")
open(p3, "w", encoding="utf-8").write(s3)
print("leyline counter")

p4 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\WatchBatch.cs"
s4 = open(p4, encoding="utf-8").read()
s4 = s4.replace("""    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>图标上显示累计的夜魂消耗进度。</summary>
    public override int DisplayAmount => _accumulated;""",
"""    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>图标上显示累计的夜魂消耗进度。</summary>
    public override int DisplayAmount => _accumulated;""")
s4 = s4.replace("""    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<MoltenFlamePower>(
            choiceContext, Owner.Creature, DynamicVars["StrengthGain"].BaseValue, Owner.Creature, this);
    }""",
"""    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.GetPower<MoltenFlamePower>() is not null)
        {
            return;
        }

        await PowerCmd.Apply<MoltenFlamePower>(
            choiceContext, Owner.Creature, DynamicVars["StrengthGain"].BaseValue, Owner.Creature, this);
    }""")
open(p4, "w", encoding="utf-8").write(s4)
print("molten counter")
