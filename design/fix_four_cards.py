import re

# ---------- 1) 漂移：改为「下一张驰轮车牌 -1」 ----------
p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\Drift.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("        FlamestriderHandler.DiscountBestInHand(Owner);",
              "        FlamestriderHandler.NextCardDiscount = 1;")
open(p, "w", encoding="utf-8").write(s)
print("漂移 改为下一张 -1")

# ---------- 2) FlamestriderHandler：加计数与费用钩子 ----------
p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\FlamestriderHandler.cs"
s2 = open(p2, encoding="utf-8").read()
s2 = s2.replace("""public class FlamestriderHandler() : CustomSingletonModel(HookType.Combat)
{""",
"""public class FlamestriderHandler() : CustomSingletonModel(HookType.Combat)
{
    /// <summary>「漂移」给的下一张驰轮车牌减费次数。</summary>
    public static int NextCardDiscount;

    /// <summary>回合开始时清掉上一回合留下的漂移减费。</summary>
    public override Task AfterSideTurnStart(
        MegaCrit.Sts2.Core.Combat.CombatSide side,
        IReadOnlyList<MegaCrit.Sts2.Core.Entities.Creatures.Creature> participants,
        MegaCrit.Sts2.Core.Combat.ICombatState combatState)
    {
        if (side == MegaCrit.Sts2.Core.Combat.CombatSide.Player)
        {
            NextCardDiscount = 0;
        }

        return Task.CompletedTask;
    }

    /// <summary>漂移：本回合下一张驰轮车牌费用 -1。</summary>
    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        if (NextCardDiscount <= 0 || originalCost <= 0m || !HasFlamestrider(card))
        {
            return false;
        }

        modifiedCost = originalCost - 1m;
        return true;
    }""")
# 打出驰轮车牌后消耗一次漂移减费
s2 = s2.replace("""        var player = played.Owner;
        if (player is null)
        {
            return;
        }""",
"""        var player = played.Owner;
        if (player is null)
        {
            return;
        }

        if (NextCardDiscount > 0)
        {
            NextCardDiscount--;
        }""")
open(p2, "w", encoding="utf-8").write(s2)
print("FlamestriderHandler 加漂移钩子")

# ---------- 3) 燎原：改为被加持时费用为 0 ----------
p3 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\EasyBatch.cs"
s3 = open(p3, encoding="utf-8").read()
s3 = s3.replace("""    protected override int CanonicalEnergyCost =>
        Owner is not null && Nightsoul.IsBlessed(Owner) ? 0 : 2;""",
"""    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;

        if (card != this || Owner is null || !Nightsoul.IsBlessed(Owner))
        {
            return false;
        }

        modifiedCost = 0m;
        return true;
    }""")
open(p3, "w", encoding="utf-8").write(s3)
print("燎原 改为加持时 0 费")

# ---------- 4) 坠日斩：去掉迸发上限 ----------
p4 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Nightsoul.cs"
s4 = open(p4, encoding="utf-8").read()
if "PayAllUncapped" not in s4:
    s4 = s4.replace("""    /// <summary>扣掉全部夜魂，返回实际扣掉的数量。</summary>""",
"""    /// <summary>扣掉全部夜魂，不受单次迸发上限限制（坠日斩用）。</summary>
    public static async Task<int> PayAllUncapped(Player player, AbstractModel? source = null)
    {
        var spend = Nightsoul.Get(player);
        if (spend <= 0)
        {
            return 0;
        }

        await SecondaryResourceCmd.Lose(player, MainFile.Nightsoul.Id, spend, source);
        await Powers.CrucibleOfLifePower.OnNightsoulSpent(player, spend);
        await Cards.NightWardenPower.OnNightsoulTouched(player);
        Cards.NightsoulLedgerPower.Record(player, spend);
        await Cards.LeyLineCommunionPower.OnGained(player, spend);
        await Cards.MoltenFlamePower.OnNightsoulSpent(player, spend);
        return spend;
    }

    /// <summary>扣掉全部夜魂，返回实际扣掉的数量。</summary>""")
    open(p4, "w", encoding="utf-8").write(s4)
print("Burst 加无上限版本")

p5 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SunfallSlash.cs"
s5 = open(p5, encoding="utf-8").read()
s5 = s5.replace("var spent = await Burst.PayAll(Owner, this);",
                "var spent = await Burst.PayAllUncapped(Owner, this);")
open(p5, "w", encoding="utf-8").write(s5)
print("坠日斩 去掉上限")

# ---------- 5) 英杰巡礼：升级获得固有 + OnPlay 更稳 ----------
p6 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\TribeBatch.cs"
s6 = open(p6, encoding="utf-8").read()
s6 = s6.replace("""public class HeroesPilgrimage() : MavuikaCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<PilgrimPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        if (power is not null)
        {
            power.Auto = true;
            await power.GrantNext(choiceContext);
        }
    }
}""",
"""public class HeroesPilgrimage() : MavuikaCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<PilgrimPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        if (Owner.Creature.GetPower<PilgrimPower>() is not { } power)
        {
            return;
        }

        power.Auto = true;
        await power.GrantNext(choiceContext);
    }
}""")
open(p6, "w", encoding="utf-8").write(s6)
print("英杰巡礼 升级加固有")
