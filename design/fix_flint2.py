import re
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\RareBatch.cs"
s = open(p, encoding="utf-8").read()
start = s.index("/// <summary>燧石突刺")
end = s.index("/// <summary>黑曜秘典")
new = '''/// <summary>燧石突刺：两段伤害，打在有格挡的目标身上更疼（对护甲双倍）。</summary>
public class FlintStrike() : MavuikaCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6m, ValueProp.Move)];

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = DynamicVars.Damage.BaseValue;

        for (var i = 0; i < 2; i++)
        {
            var target = cardPlay.Target;
            if (target.IsDead)
            {
                break;
            }

            // 对护甲的部分双倍：1 点格挡只吃 0.5 点伤害，溢出的部分照常打生命。
            var blockLoss = Math.Min(target.Block, amount * 2m);
            if (blockLoss > 0)
            {
                await CreatureCmd.LoseBlock(target, blockLoss);
            }

            var toHp = amount - blockLoss / 2m;
            if (toHp > 0)
            {
                await CreatureCmd.Damage(
                    choiceContext, target, toHp,
                    ValueProp.Unpowered | ValueProp.Move, Owner.Creature);
            }
        }
    }
}

'''
s = s[:start] + new + s[end:]
open(p, "w", encoding="utf-8").write(s)
print("flint replaced cleanly")
