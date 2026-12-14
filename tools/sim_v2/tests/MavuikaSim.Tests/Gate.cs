public static class Gate
{
    public static int Total, Failed;
    public static void Test(string name, Action body)
    {
        Total++;
        try { body(); }
        catch (Exception error)
        {
            Failed++;
            Console.Error.WriteLine($"FAIL {name}\n{error}");
        }
    }

    public static void Eq<T>(T expected, T actual, string? context = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"{context} expected [{expected}], got [{actual}]");
    }

    public static void Check(bool value, string? context = null) => Eq(true, value, context);
}

sealed class Probe : ITelemetryObserver
{
    public List<CombatEvent> Events = [];
    public void Observe(in CombatEvent entry) => Events.Add(entry);
}

sealed class Fixture
{
    public readonly CombatState S;
    public readonly CombatEngine E;
    public PowerMap P => S.Powers;
    public EnemyState Enemy => S.Enemies[0];
    public int Damage => S.History.DamageDealt;
    public Fixture(int ns = 0, EnemyState[]? enemies = null, ulong seed = 42, RunPersistentState? run = null,
        ICombatChoiceProvider? choices = null, ITelemetryObserver? observer = null)
    {
        S = new(run ?? new(), seed) { Observer = observer };
        E = new(S, choices);
        E.StartCombat(enemies ?? Dummy());
        if (ns != 0) S.Nightsoul = ns;
        if (run == null) S.Energy = 20;
    }

    public CardInstance Add(string id, bool up = false)
    {
        var c = S.Create(id, up);
        S.Hand.Add(c);
        return c;
    }

    public CardInstance Play(string id, bool up = false, bool auto = false, EnemyState? target = null)
    {
        var c = auto ? S.Create(id, up) : Add(id, up);
        Check(E.Play(c, target, auto), id);
        return c;
    }

    public void Stack(int n, string id = "Wound")
    {
        for (int i = 0; i < n; i++) S.DrawPile.Add(S.Create(id));
    }

    public void Turn() => E.EndTurn();
    public void Smoke(CardDef def, bool up)
    {
        if (def.Id == "ObsidianPulse") E.SelfDamage(1);
        var card = Add(def.Id, up);
        if (def.Id == "NightsoulForging" && S.Nightsoul == 0)
        {
            Check(!E.Play(card));
            E.GainNightsoul(5);
        }
        Check(E.Play(card), def.Id);
        Check(S.History.Finished > 0 && S.PlayPile.Count == 0 && S.AutoQueue.Count == 0);
        Turn();
        var ids = S.Hand.Concat(S.DrawPile).Concat(S.DiscardPile).Concat(S.ExhaustPile).Select(c => c.InstanceId).ToArray();
        Eq(ids.Length, ids.Distinct().Count());
        Check(S.Hand.Count <= 10 && S.Nightsoul >= 0 && S.Nightsoul <= S.NightsoulMax);
    }
}
