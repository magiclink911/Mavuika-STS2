using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Mavuika.MavuikaCode.Powers;

/// <summary>
/// 圣火竞技：己方回合结束时所有存活玩家（自己与所有队友）获得 Amount 点力量；敌方每两个回合结束时，所有可击中存活敌人获得 Amount 点力量。
/// </summary>
public class SacredFlameArenaPower : MavuikaPower
{
    public const int EnemyTriggerInterval = 2;

    private int _enemyTurnsElapsed;

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _enemyTurnsElapsed = 0;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("TurnsRemaining", EnemyTriggerInterval)];

    private void SyncCountdownVar()
    {
        DynamicVars["TurnsRemaining"].BaseValue = Math.Max(1, EnemyTriggerInterval - _enemyTurnsElapsed);
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!CombatManager.Instance.IsInProgress || CombatManager.Instance.IsOverOrEnding || Owner.IsDead)
        {
            return;
        }

        if (side == CombatSide.Player)
        {
            if (!participants.Contains(Owner) || Owner.CombatState is not { } playerCombat)
            {
                return;
            }

            var allies = playerCombat.Players
                .Select(p => p.Creature)
                .Where(c => c.IsAlive)
                .ToList();
            if (allies.Count == 0)
            {
                return;
            }

            Flash();
            foreach (var ally in allies)
            {
                if (CombatManager.Instance.IsOverOrEnding || ally.IsDead)
                {
                    continue;
                }

                await PowerCmd.Apply<StrengthPower>(choiceContext, ally, Amount, Owner, null);
            }

            return;
        }

        if (side != CombatSide.Enemy || Owner.CombatState is not { } combatState)
        {
            return;
        }

        _enemyTurnsElapsed++;
        if (_enemyTurnsElapsed < EnemyTriggerInterval)
        {
            SyncCountdownVar();
            return;
        }

        _enemyTurnsElapsed = 0;
        SyncCountdownVar();

        var targets = combatState.HittableEnemies.Where(e => e.IsAlive).ToList();
        if (targets.Count == 0)
        {
            return;
        }

        Flash();
        foreach (var enemy in targets)
        {
            if (CombatManager.Instance.IsOverOrEnding || enemy.IsDead)
            {
                continue;
            }

            await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, Amount, Owner, null);
        }
    }
}
