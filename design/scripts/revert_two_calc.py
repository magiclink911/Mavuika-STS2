import os, re, json

def replace_class(path, cls, new_text):
    s = open(path, encoding="utf-8").read()
    m = re.search(rf"public class {cls}\(", s)
    brace = s.index("{", m.end()); depth, i = 1, brace + 1
    while i < len(s) and depth > 0:
        if s[i] == "{": depth += 1
        elif s[i] == "}": depth -= 1
        i += 1
    head = s.rfind("/// <summary>", 0, m.start())
    start = head if head != -1 else m.start()
    s = s[:start] + new_text + s[i:]
    open(path, "w", encoding="utf-8").write(s)
    print("reverted", cls)

SUN = '''/// <summary>落日：伤害等于本场战斗累计获得的夜魂值。</summary>
public class SunsFall() : MavuikaCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public const decimal BlessedRatio = 0.2m;

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips =>
        [MegaCrit.Sts2.Core.HoverTips.HoverTipFactory.FromKeyword(MavuikaKeywords.NightsoulBlessed)];

    protected override bool ShouldGlowGoldInternal => Nightsoul.IsBlessed(Owner);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var total = NightsoulLedgerPower.TotalOf(Owner.Creature);
        var amount = Nightsoul.IsBlessed(Owner) ? Math.Floor(total * (1m + BlessedRatio)) : total;

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
'''

HERO = '''/// <summary>英杰之焰：伤害等于当前夜魂的一半，不消耗夜魂。</summary>
public class HeroicFlame() : MavuikaCard(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override bool ShouldGlowGoldInternal => Nightsoul.Get(Owner) > 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = Math.Floor(Nightsoul.Get(Owner) / 2m);

        await DamageCmd.Attack(amount)
            .FromCard(this)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }
}
'''
replace_class(r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SurgeBatch.cs", "SunsFall", SUN)
replace_class(r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs", "HeroicFlame", HERO)

pd = r"E:\桃乐丝1\projects\Mavuika\Mavuika\localization\eng\cards.json"
d = json.load(open(pd, encoding="utf-8"))
d["MAVUIKA-SUNS_FALL.description"] = "造成等同于本场战斗累计获得的[gold]夜魂[/gold]值的伤害。\n[gold]夜魂加持[/gold]：伤害增加 20%。"
d["MAVUIKA-HEROIC_FLAME.description"] = "对所有敌人造成等同于当前[gold]夜魂[/gold]值一半的伤害。"
json.dump(d, open(pd, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("两张描述已改为文字描述")
