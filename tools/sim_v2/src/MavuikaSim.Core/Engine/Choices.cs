using MavuikaSim.Core.Model;

namespace MavuikaSim.Core.Engine;

public interface ICombatChoiceProvider
{
    EnemyState? ChooseTarget(CombatState state, CardInstance card) =>
        state.Enemies.Find(e => e.Hittable);

    int ChoosePotionCard(CombatState state, Potion potion, IReadOnlyList<CardInstance> cards) => 0;
    int ChooseKnowledge(CombatState state, int damage, Power alternative) => 1;

    int ChooseLegacy(CombatState state, IReadOnlyList<CardInstance> options) => 0;

    IReadOnlyList<CardInstance> ChooseCards(CombatState state, CardInstance source,
        IReadOnlyList<CardInstance> options, int min, int max) => options.Take(max).ToArray();

    IReadOnlyList<CardInstance> ChooseSmoke(CombatState state, CardInstance source,
        IReadOnlyList<CardInstance> discard, int max) => ChooseCards(state, source, discard, 0, max);
}

public sealed class FirstChoice : ICombatChoiceProvider
{
    public static readonly FirstChoice Instance = new();
}

[Flags]
public enum ValueProp { None = 0, Move = 1, Unpowered = 2, Unblockable = 4 }
public static class ValueProps
{
    public static bool IsPoweredAttack(this ValueProp props) =>
        (props & (ValueProp.Move | ValueProp.Unpowered)) == ValueProp.Move;
}
