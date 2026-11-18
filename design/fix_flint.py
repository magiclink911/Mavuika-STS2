p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\RareBatch.cs"
s = open(p, encoding="utf-8").read()
old_start = s.index("    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)\n    {\n        ArgumentNullException.ThrowIfNull(cardPlay.Target);\n\n        var amount = DynamicVars.Damage.BaseValue;\n        if (cardPlay.Target.Block > 0)")
old_end = s.index("}", s.index("            .Execute(choiceContext);\n        }\n    }", old_start)) + 1
new = '''    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var amount = DynamicVars.Damage.BaseValue;

        // 对护甲的部分双倍：每 1 点格挡只吃 0.5 点伤害，溢出的部分照常打生命。
        for (var i = 0; i < 2; i++)
        {
            var target = cardPlay.Target;
            if (target.IsDead)
            {
                break;
            }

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
'''
s = s[:old_start] + new + s[old_end:]
open(p, "w", encoding="utf-8").write(s)
print("flint rewritten")
