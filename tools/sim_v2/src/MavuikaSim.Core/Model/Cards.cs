namespace MavuikaSim.Core.Model;

public enum CardType { Attack, Skill, Power, Status, Curse }
public enum Rarity { Basic, Common, Uncommon, Rare, Ancient, Token, Status, Curse, Shop, Event }
public enum TargetType { None, SingleEnemy, AllEnemies, RandomEnemy, Self }

[Flags]
public enum Keyword
{
    None = 0, Exhaust = 1, Innate = 2, Retain = 4, Ethereal = 8, Flamestrider = 16, Unplayable = 32
}

public sealed record CardDef(string Id, string Name, CardType Type, Rarity Rarity,
    int BaseCost, int UpgradedCost, TargetType Target, Keyword Keywords = Keyword.None,
    Keyword UpgradeAdds = Keyword.None, bool CostsX = false, bool CanBeGeneratedInCombat = true,
    bool MultiplayerOnly = false, string Character = "Mavuika")
{
    public bool IsVehicle => (Keywords & Keyword.Flamestrider) != 0;
}

public sealed class CardInstance(int instanceId, CardDef def, bool upgraded = false)
{
    public int InstanceId { get; } = instanceId;
    public CardDef Def { get; } = def;
    public string Id => Def.Id;
    public bool Upgraded = upgraded;
    public int? TempCostThisTurn, TempCostUntilPlayed;
    public int CombatCostDelta, Growth;
    public bool ForceExhaust, Bound, Dampened;
    public bool TempRetain, GeneratedInCombat;
    public int? OriginCardId;
    public Keyword Keywords => Def.Keywords | (Upgraded ? Def.UpgradeAdds : Keyword.None);
    public bool Has(Keyword keyword) => (Keywords & keyword) != 0;
    public int LocalCost => TempCostUntilPlayed ?? TempCostThisTurn ??
        Math.Max(0, (Upgraded ? Def.UpgradedCost : Def.BaseCost) + CombatCostDelta +
            (Id == "FranticEscape" ? Growth : 0));

    // Mod uses SetThisTurnOrUntilPlayed, expiring on the FIRST of these two events.
    public void FreeOnce()
    {
        if (!Def.CostsX) TempCostUntilPlayed = 0;
    }

    public CardInstance Clone() => (CardInstance)MemberwiseClone();
}

public readonly record struct DeckCard(string Id, bool Upgraded = false);
public enum Relic
{
    HeartOfFire, BurningHeartOfFire, ThousandBlazingSuns, BlackBlood,
    Anchor, BagOfPreparation, Lantern, Vajra, OddlySmoothStone, BloodVial,
    BronzeScales, CentennialPuzzle, BagOfMarbles, Orichalcum, Strawberry, RegalPillow,
    PotionBelt, HappyFlower, HornCleat, Kunai, Shuriken, OrnamentalFan,
    LetterOpener, MeatOnTheBone, MercuryHourglass, Pantograph, Mango, OldCoin,
    IceCream, TungstenRod, WhiteBeastStatue, MembershipCard, ChemicalX, LeesWaffle,
    BurningBlood, CharonsAshes, PaperPhrog, RedSkull, SelfFormingClay, Brimstone,
    PhilosophersStone, VelvetChoker, Sozu, Ectoplasm, EmptyCage, DustyTome, TouchOfOrobas,
    ArchaicTooth, GoldenPearl, CursedPearl, NutritiousOyster, Pomander, PreciseScissors,
    NewLeaf, PhialHolster, SmallCapsule, RadiantPearl, PollinousCore, BigMushroom
}
public enum Potion
{
    FirePotion, BlockPotion, EnergyPotion, SwiftPotion, StrengthPotion, DexterityPotion,
    WeakPotion, VulnerablePotion, FairyInABottle, RegenPotion, ExplosiveAmpoule, BlessingOfTheForge,
    AttackPotion, SkillPotion, PowerPotion, LiquidMemories, FlexPotion, FruitJuice
}

public sealed class RunPersistentState
{
    public bool Ironclad;
    // Optional ablation flags (all false in standard v0.2.04+hookfix rules)
    public bool AblateNoTurn1Ignite;
    public bool AblateNoNaturalDecayArena;
    public int PotionSlots = 3, ShopRemovals, FlowerTurns, PollinousTurns, CombatsSinceGuilty;
    public bool Has(Relic relic) => Relics.Contains(relic);
    public void GainGold(int amount) { if (!Has(Relic.Ectoplasm)) Gold += amount; }
    public void Grow(int amount) { MaxHp += amount; CurrentHp += amount; }
    public void Heal(int amount) => CurrentHp = Math.Min(MaxHp, CurrentHp + amount);
    public int CurrentHp = 99, MaxHp = 99, Gold = 99, MaxEnergy = 3;
    public int MavuikaPermanentStrength, MavuikaRunSelfDamage;
    public List<DeckCard> Deck = [];
    public List<Relic> Relics = [];
    public List<Potion> Potions = [];

    public static RunPersistentState Starter() => new()
    {
        Relics = [Relic.HeartOfFire],
        Deck = [new("StrikeMavuika"), new("StrikeMavuika"), new("StrikeMavuika"), new("StrikeMavuika"),
            new("DefendMavuika"), new("DefendMavuika"), new("DefendMavuika"), new("DefendMavuika"),
            new("Liberation"), new("FateWeaverStrike")]
    };

    public static RunPersistentState IroncladStarter() => new()
    {
        Ironclad = true, CurrentHp = 80, MaxHp = 80, Relics = [Relic.BurningBlood],
        Deck = [.. Enumerable.Repeat(new DeckCard("StrikeIronclad"), 5),
                .. Enumerable.Repeat(new DeckCard("DefendIronclad"), 4), new("Bash")]
    };

    public RunPersistentState Clone()
    {
        var copy = (RunPersistentState)MemberwiseClone();
        copy.Deck = new(Deck);
        copy.Relics = new(Relics);
        copy.Potions = new(Potions);
        return copy;
    }
}
