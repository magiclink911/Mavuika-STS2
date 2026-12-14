using MavuikaSim.Core.Rng;
using MavuikaSim.Core.Cards.Mavuika;

namespace MavuikaSim.Core.Model;

public enum Power
{
    Strength, Weak, Vulnerable, Dexterity, Frail, Artifact, Thorns, Plating, Minion, Sandpit,
    PersonalHive, Stun, ScorchedEarthDebuff, DrawNextTurn, BlockNextTurn, TemporaryStrength,
    AncientNameRelease, BlazeAmbition, BurningHeart, CrucibleOfLife, Dragonheart, EndlessTrack,
    GatheringSpark, HeroesPilgrimage, Kiongozi, LeyLineCommunion, MoltenFlame, MotorViolence,
    NameOfHumanity, NatlanOath, NightLordPact, NightLordsEdict, NightWarden, NingningXiuxiu,
    ObsidianTome, UpgradedObsidianTome, PyroArchonForm, ResurrectionPoem, SacredFlameArena,
    ScorchedEarth, SelfImmolation, ShatterDespair, SpeedUp, UndyingEmbers,
    Aggression, Barricade, NoDraw, Colossus, Corruption, CrimsonMantle, Cruelty, DarkEmbrace,
    DemonForm, FeelNoPain, FlameBarrier, Hellraiser, Inferno, Juggernaut, Juggling, Mangle,
    OneTwoPunch, Pyre, Rage, Rupture, Stampede, Unmovable, FreeAttack, Vicious,
    CurlUp, Slow, Territorial, Infested, Slippery, Plow, Ringing, Shrink, Tangled, Burrowed,
    HardToKill, Tender, Slumber, Reattach, VitalSpark, Tainted, MindRot, Sloth, WasteAway,
    Disintegration, CrabRage, Ritual, PaperCuts, Galvanic, Hex, Dampen, ChainsOfBinding,
    Adaptable, Enrage, PainfulStabs, Intangible, WitheringPresence, Regen, Count
}

// Dense enum-indexed map. Registration order matters for concurrent turn-start effects.
public sealed class PowerMap
{
    int[] amounts = new int[(int)Power.Count];
    List<Power> order = [];
    public IReadOnlyList<Power> Order => order;
    internal int IndexOf(Power power) => order.IndexOf(power);
    public int this[Power p]
    {
        get => amounts[(int)p];
        set
        {
            if (value == 0 && this[p] != 0) order.Remove(p);
            if (value != 0 && this[p] == 0) order.Add(p);
            amounts[(int)p] = value;
        }
    }
    public int Take(Power p)
    {
        int amount = this[p];
        this[p] = 0;
        return amount;
    }
    public PowerMap Clone()
    {
        var copy = (PowerMap)MemberwiseClone();
        copy.amounts = (int[])amounts.Clone();
        copy.order = new(order);
        return copy;
    }
}

public sealed class EnemyState(string id, int hp)
{
    public string Id { get; } = id;
    public int Hp = hp, MaxHp = hp, Block, Move;
    public int Stage, Counter, ReviveIn, PreviousMove = -1;
    public bool Untargetable;
    public string? LastSpawn;
    public PowerMap Powers = new();
    public bool Alive => Hp > 0;
    public bool Hittable => Alive && !Untargetable;
    public bool ShouldOwnerDeathTriggerFatal => Powers[Power.Minion] == 0 && Powers[Power.Adaptable] == 0 && Powers[Power.Infested] == 0;
    public EnemyState Clone()
    {
        var copy = (EnemyState)MemberwiseClone();
        copy.Powers = Powers.Clone();
        return copy;
    }
}

public struct CombatHistory
{
    public int Skills, Exhausted, BlockCards, AttacksStarted, Finished, Attacks, Vehicles, Phlogiston, DamageEvents, HpLossEvents, SelfDamage;
    public int Entered, Exited, NightsoulGained, Hits, DamageDealt, Shuffles, Drawn;
    public bool HasEnteredAndExitedBlessedThisTurn => Entered > 0 && Exited > 0;
    internal void Finish(CardDef card)
    {
        Finished++;
        if (card.Type == CardType.Skill) Skills++;
        if (card.Type == CardType.Attack) Attacks++;
        if (card.IsVehicle) Vehicles++;
        if (card.Id == "Phlogiston") Phlogiston++;
    }
}

public enum Phase { Setup, Player, Enemy, Won, Lost }
public enum EventKind { TurnStart, Played, AutoPlayed, Hit, HpLoss, Nightsoul, Draw, Shuffle, Death, Revive, TurnEnd }
public readonly record struct CombatEvent(EventKind Kind, int Turn, string? Id, int Amount);
public interface ITelemetryObserver { void Observe(in CombatEvent entry); }

public readonly record struct AutoPlayRequest(int InstanceId, bool RequireDrawOrDiscard);
public sealed class CombatState(RunPersistentState run, ulong seed)
{
    public RunPersistentState Run = run;
    public CombatRngSet Rng = new(seed);
    public ITelemetryObserver? Observer;
    public Phase Phase;
    public bool Over => Phase is Phase.Won or Phase.Lost;
    public int Hp { get => Run.CurrentHp; internal set => Run.CurrentHp = value; }
    public int MaxHp => Run.MaxHp;
    public int Energy, Block, Nightsoul, RoundNumber = 1, PlayerTurnNumber;
    public int NightsoulMax => Powers[Power.NightLordsEdict] > 0 ? 120 : 80;
    public int NextInstanceId = 1, WitherLevel;
    public string? Facing;
    public bool Boss, SkullActive, BoundPlayed, ExtraTurn, ResolvingHeart;
    public CombatHistory Turn, History;
    public PowerMap Powers = new();
    public List<EnemyState> Enemies = [];
    public List<CardInstance> Hand = [], DrawPile = [], DiscardPile = [], ExhaustPile = [], PlayPile = [];
    // Stack of pending requests, reverse-inserted so nested autoplay drains before its caller.
    public List<AutoPlayRequest> AutoQueue = [];
    public int MantleLoss, InfernoLoss, PendingRupture, AutoStrikes;
    public int DriftDiscount, SpeedUsed, DragonUsed, LastScorchedRound = -1, LeyRemainder;
    public int ImmolationLoss, WardenExitBlock, UpgradedNing, EndlessPhlogistonBlock, GrantedTribes, SeenTribes;
    public List<int> BlazeFallbacks = [];
    public ulong FreshDebuffs;

    public CardInstance Create(string id, bool upgraded = false, bool generated = true, int? origin = null) =>
        new(NextInstanceId++, Catalog.Get(id), upgraded)
        {
            GeneratedInCombat = generated, OriginCardId = origin, Growth = id == "Wither" ? WitherLevel : 0
        };

    // Aeonglass raises the level for both existing and future Withers.
    public void IncreaseWitherLevel()
    {
        WitherLevel++;
        foreach (var pile in new[] { DrawPile, Hand, DiscardPile, PlayPile, ExhaustPile })
            foreach (var card in pile)
                if (card.Id == "Wither") card.Growth++;
    }

    public CombatState Clone()
    {
        var copy = (CombatState)MemberwiseClone();
        copy.Run = Run.Clone();
        copy.Rng = Rng.Clone();
        copy.Observer = null; // speculative search must never publish to the live observer
        copy.Powers = Powers.Clone();
        copy.Enemies = new(Enemies.Count);
        foreach (var e in Enemies) copy.Enemies.Add(e.Clone());
        copy.Hand = CopyPile(Hand);
        copy.DrawPile = CopyPile(DrawPile);
        copy.DiscardPile = CopyPile(DiscardPile);
        copy.ExhaustPile = CopyPile(ExhaustPile);
        copy.PlayPile = CopyPile(PlayPile);
        copy.AutoQueue = new(AutoQueue);
        copy.BlazeFallbacks = new(BlazeFallbacks);
        return copy;
    }

    static List<CardInstance> CopyPile(List<CardInstance> pile)
    {
        var result = new List<CardInstance>(pile.Count);
        foreach (var card in pile) result.Add(card.Clone());
        return result;
    }
}
