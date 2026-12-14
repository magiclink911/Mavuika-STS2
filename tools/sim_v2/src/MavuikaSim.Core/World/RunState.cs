using MavuikaSim.Core.Encounters;
using MavuikaSim.Core.Model;
using MavuikaSim.Core.Rng;

namespace MavuikaSim.Core.World;

public enum RunPhase { Route, Reward, Won, Lost }
public sealed record BattleResult(int Floor, string Encounter, ulong Seed, int Attempts,
    bool FirstWon, bool Won, int BeforeHp, int AfterHp, int Turns);
public sealed record Visit(int Floor, int Act, int Row, int Col, Room Room, string? Detail);

public sealed class RunState
{
    public ulong Seed { get; }
    public RunPersistentState Player { get; internal set; }
    public int Act { get; internal set; } = 1;
    public int Floor { get; internal set; }
    public int OrdinaryFights { get; internal set; }
    public ActMap Map => Maps[Act-1];
    public IReadOnlyList<ActMap> Maps { get; }
    public Point? Location { get; internal set; }
    public RunPhase Phase { get; internal set; }
    public bool Over => Phase is RunPhase.Won or RunPhase.Lost;
    public IReadOnlyList<DeckCard> Pending { get; internal set; } = [];
    public RelicBag Shared { get; private set; } = new();
    public RelicBag Personal { get; private set; }
    public RarityOdds Rarity = new();
    public PotionRewardOdds PotionOdds = new();
    public UnknownMapPointOdds Unknown = new();
    public int SlTriggers { get; internal set; }
    public int SlRescues { get; internal set; }
    public bool WonWithoutSl => Phase == RunPhase.Won && SlTriggers == 0;
    public bool WonWithSl => Phase == RunPhase.Won && SlTriggers > 0;
    public List<Visit> Visits { get; private set; } = [];
    public List<BattleResult> Battles { get; private set; } = [];
    public List<string> SeenEvents { get; private set; } = [];
    public Xoshiro256StarStar Rewards { get; private set; }
    public Xoshiro256StarStar Shops { get; private set; }
    public Xoshiro256StarStar Events { get; private set; }
    public Xoshiro256StarStar Scenarios { get; private set; }
    Dictionary<(int, EncounterKind), List<Encounter>> bags = [];
    string? lastEncounter;

    public RunState(ulong seed, bool ironclad = false)
    {
        Seed = seed;
        Player = ironclad ? RunPersistentState.IroncladStarter() : RunPersistentState.Starter();
        Personal = new(ironclad);
        Maps = Array.AsReadOnly<ActMap>([new(1, seed), new(2, seed), new(3, seed)]);
        Rewards = new(Xoshiro256StarStar.Derive(seed, "rewards"));
        Shops = new(Xoshiro256StarStar.Derive(seed, "shops"));
        Events = new(Xoshiro256StarStar.Derive(seed, "events"));
        Scenarios = new(Xoshiro256StarStar.Derive(seed, "scenarios"));
    }

    public RunState Clone()
    {
        var copy = (RunState)MemberwiseClone();
        copy.Player = Player.Clone();
        copy.Shared = Shared.Clone();
        copy.Personal = Personal.Clone();
        copy.bags = bags.ToDictionary(k => k.Key, k => k.Value.ToList());
        copy.Visits = new(Visits);
        copy.Battles = new(Battles);
        copy.SeenEvents = new(SeenEvents);
        copy.Rewards = Rewards.Clone();
        copy.Shops = Shops.Clone();
        copy.Events = Events.Clone();
        copy.Scenarios = Scenarios.Clone();
        return copy;
    }

    public Encounter DrawEncounter(Room room)
    {
        var kind = room switch
        {
            Room.Boss => EncounterKind.Boss, Room.Elite => EncounterKind.Elite,
            Room.Monster => OrdinaryFights++ < (Act == 1 ? 3 : 2) ? EncounterKind.Weak : EncounterKind.Normal,
            _ => throw new ArgumentOutOfRangeException(nameof(room))
        };
        if (!bags.TryGetValue((Act,kind), out var bag) || bag.Count == 0)
        {
            bag = EncounterPool.All.Where(e => e.Act == Act && e.Kind == kind).ToList();
            Scenarios.Shuffle(bag);
            if (bag.Count > 1 && bag[^1].Id == lastEncounter) (bag[0],bag[^1]) = (bag[^1],bag[0]);
            bags[(Act,kind)] = bag;
        }
        var result = bag[^1];
        bag.RemoveAt(bag.Count-1);
        lastEncounter = result.Id;
        return result;
    }
}
