using MavuikaSim.Core.Model;
using MavuikaSim.Core.Rng;
using static MavuikaSim.Core.Model.Potion;

namespace MavuikaSim.Core.World;

public static class Potions
{
    public static readonly IReadOnlyList<Potion> All = Array.AsReadOnly(Enum.GetValues<Potion>());
    public static Rarity Tier(Potion p) => p switch
    {
        FirePotion or BlockPotion or EnergyPotion or SwiftPotion or StrengthPotion or DexterityPotion or WeakPotion or VulnerablePotion or ExplosiveAmpoule or AttackPotion or SkillPotion or PowerPotion or FlexPotion => Rarity.Common,
        FairyInABottle or LiquidMemories or FruitJuice => Rarity.Rare,
        RegenPotion or BlessingOfTheForge => Rarity.Uncommon,
        _ => throw new ArgumentOutOfRangeException(nameof(p))
    };
    public static Potion Roll(Xoshiro256StarStar rng)
    {
        var roll = rng.NextDouble();
        var rarity = roll <= .10 ? Rarity.Rare : roll <= .35 ? Rarity.Uncommon : Rarity.Common;
        var options = All.Where(p => Tier(p) == rarity).ToArray();
        return options[rng.NextInt(options.Length)];
    }

    public static bool Add(RunPersistentState p, Potion potion, int replace = -1)
    {
        if (p.Has(Relic.Sozu)) return false;
        if (p.Potions.Count < p.PotionSlots) p.Potions.Add(potion);
        else if ((uint)replace < p.Potions.Count) p.Potions[replace] = potion;
        else return false;
        return true;
    }
}
