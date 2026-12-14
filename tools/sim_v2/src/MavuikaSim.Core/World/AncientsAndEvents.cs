using MavuikaSim.Core.Cards.Mavuika;
using MavuikaSim.Core.Encounters;
using MavuikaSim.Core.Model;
using static MavuikaSim.Core.Model.Relic;

namespace MavuikaSim.Core.World;

public sealed partial class RunEngine
{
    public static readonly IReadOnlyList<string> EventIds = Array.AsReadOnly(
    [
        "MorphicGrove", "SpiritGrafter", "ZenWeaver", "ColossalFlower",
        "Wellspring", "RelicTrader", "BattlewornDummy", "SapphireSeed",
        "WhisperingHollow", "SunkenStatue", "WoodCarvings", "LuminousChoir",
        "AromaOfChaos", "UnrestSite"
    ]);

    bool DeckChange(DeckAction action)
    {
        var eligible = new List<int>();
        for (int i = 0; i < P.Deck.Count; i++)
        {
            var card = P.Deck[i];
            var def = Catalog.Get(card.Id);
            bool ok = action switch
            {
                DeckAction.Upgrade => !card.Upgraded && def.Type <= CardType.Power,
                DeckAction.Remove or DeckAction.Transform => card.Id != "Greed",
                _ => false
            };
            if (ok) eligible.Add(i);
        }
        if (eligible.Count == 0) return false;
        int picked = decisions.SelectDeck(S, action, eligible);
        if (!eligible.Contains(picked)) picked = eligible[0];
        switch (action)
        {
            case DeckAction.Upgrade:
                P.Deck[picked] = P.Deck[picked] with { Upgraded = true };
                break;
            case DeckAction.Remove:
                P.Deck.RemoveAt(picked);
                break;
            case DeckAction.Transform:
                string oldId = P.Deck[picked].Id;
                P.Deck.RemoveAt(picked);
                var pool = Economy.Pool(P).Where(c => c.Id != oldId).ToList();
                var next = pool[S.Events.NextInt(pool.Count)];
                P.Deck.Add(new(next.Id));
                break;
        }
        return true;
    }

    string VisitAncient()
    {
        if (S.Act == 1)
        {
            var positives = new List<Relic>
            {
                GoldenPearl, NutritiousOyster, Pomander, PreciseScissors,
                NewLeaf, PhialHolster, SmallCapsule, RadiantPearl, PollinousCore
            };
            S.Events.Shuffle(positives);
            Relic[] costly = [CursedPearl, BigMushroom];
            Relic[] options = [positives[0], positives[1], costly[S.Events.NextInt(costly.Length)]];
            int idx = decisions.Ancient(S, "Neow", options);
            if ((uint)idx >= options.Length) idx = 0;
            ApplyAncientRelic(options[idx]);
            return $"Neow:{options[idx]}";
        }

        string ancient = PickActAncient();
        S.SeenEvents.Add(ancient);
        Relic[] offers = ancient == "Orobas" ? BuildOrobasOptions() : BuildDarvOptions();
        int chosen = decisions.Ancient(S, ancient, offers);
        if ((uint)chosen >= offers.Length) chosen = 0;
        ApplyAncientRelic(offers[chosen]);
        return $"{ancient}:{offers[chosen]}";
    }

    string PickActAncient()
    {
        bool seenOrobas = S.SeenEvents.Contains("Orobas");
        bool seenDarv = S.SeenEvents.Contains("Darv");
        if (seenOrobas && !seenDarv) return "Darv";
        if (seenDarv && !seenOrobas) return "Orobas";
        return S.Events.NextInt(2) == 0 ? "Orobas" : "Darv";
    }

    Relic[] BuildOrobasOptions()
    {
        var opts = new List<Relic>(3);
        bool canRefine = P.Has(HeartOfFire) || P.Has(BurningBlood);
        opts.Add(canRefine ? TouchOfOrobas : SmallCapsule);

        string transcendFrom = P.Ironclad ? "Bash" : "Liberation";
        bool canTranscend = P.Deck.Any(c => c.Id == transcendFrom);
        opts.Add(canTranscend ? ArchaicTooth : Pomander);

        opts.Add(!P.Has(DustyTome) ? DustyTome : EmptyCage);
        return opts.ToArray();
    }

    Relic[] BuildDarvOptions()
    {
        var energyPool = S.Act == 2
            ? new List<Relic> { PhilosophersStone, VelvetChoker, Sozu, Ectoplasm }
            : new List<Relic> { PhilosophersStone, VelvetChoker };
        energyPool.RemoveAll(P.Has);
        S.Events.Shuffle(energyPool);

        var opts = new List<Relic>(3);
        foreach (var r in energyPool.Take(2)) opts.Add(r);
        if (!P.Has(EmptyCage) && opts.Count < 3) opts.Add(EmptyCage);
        if (!P.Has(DustyTome) && opts.Count < 3) opts.Add(DustyTome);
        if (opts.Count < 3) opts.Add(GoldenPearl);
        return opts.ToArray();
    }

    void ApplyAncientRelic(Relic relic)
    {
        switch (relic)
        {
            case GoldenPearl:
                Relics.Grant(P, GoldenPearl);
                P.GainGold(150);
                break;
            case CursedPearl:
                Relics.Grant(P, CursedPearl);
                P.GainGold(333);
                P.Deck.Add(new("Greed"));
                break;
            case NutritiousOyster:
                Relics.Grant(P, NutritiousOyster);
                P.Grow(11);
                break;
            case BigMushroom:
                Relics.Grant(P, BigMushroom);
                P.Grow(20);
                break;
            case Pomander:
                Relics.Grant(P, Pomander);
                DeckChange(DeckAction.Upgrade);
                break;
            case PreciseScissors:
                Relics.Grant(P, PreciseScissors);
                DeckChange(DeckAction.Remove);
                break;
            case NewLeaf:
                Relics.Grant(P, NewLeaf);
                DeckChange(DeckAction.Transform);
                break;
            case PhialHolster:
                Relics.Grant(P, PhialHolster);
                GivePotion(Potions.Roll(S.Rewards));
                GivePotion(Potions.Roll(S.Rewards));
                break;
            case SmallCapsule:
                Relics.Grant(P, SmallCapsule);
                GiveRelic(S.Shared);
                break;
            case TouchOfOrobas:
                Relics.Grant(P, TouchOfOrobas);
                if (P.Relics.Remove(HeartOfFire)) Relics.Grant(P, BurningHeartOfFire);
                else if (P.Relics.Remove(BurningBlood)) Relics.Grant(P, BlackBlood);
                break;
            case ArchaicTooth:
                Relics.Grant(P, ArchaicTooth);
                string fromId = P.Ironclad ? "Bash" : "Liberation";
                string toId = P.Ironclad ? "Break" : "TheNamedMoment";
                int idx = P.Deck.FindIndex(c => c.Id == fromId);
                if (idx >= 0) P.Deck[idx] = new(toId, P.Deck[idx].Upgraded);
                break;
            case DustyTome:
                Relics.Grant(P, DustyTome);
                P.Deck.Add(new(P.Ironclad ? "Corruption" : "NightLordsEdict", Upgraded: true));
                break;
            case EmptyCage:
                Relics.Grant(P, EmptyCage);
                DeckChange(DeckAction.Remove);
                DeckChange(DeckAction.Remove);
                break;
            default:
                Relics.Grant(P, relic);
                break;
        }
    }

    string VisitEvent()
    {
        var candidates = EventIds.Where(id => EventAllowedInAct(id, S.Act) && !S.SeenEvents.Contains(id)).ToList();
        if (candidates.Count == 0)
            candidates = EventIds.Where(id => EventAllowedInAct(id, S.Act)).ToList();
        string ev = candidates[S.Events.NextInt(candidates.Count)];
        S.SeenEvents.Add(ev);
        return ResolveEvent(ev);
    }

    static bool EventAllowedInAct(string id, int act) => id switch
    {
        "SapphireSeed" or "WoodCarvings" => act == 1,
        "Wellspring" or "WhisperingHollow" or "SunkenStatue" => act <= 2,
        "RelicTrader" or "AromaOfChaos" or "UnrestSite" => act >= 2,
        _ => true
    };

    string ResolveEvent(string id)
    {
        string[] options = id switch
        {
            "MorphicGrove" => ["Grow5", "GoldToTransform2"],
            "SpiritGrafter" => ["Heal25Metamorphosis", "UpgradeLose10"],
            "ZenWeaver" => ["Remove1_125g", "Remove2_250g", "Enlightenment_50g", "Leave"],
            "ColossalFlower" => ["Take35g", "Lose5Hp_75g", "Lose11Hp_Relic"],
            "Wellspring" => ["PotionAndRemove_Guilty", "Heal15", "Leave"],
            "RelicTrader" => ["SwapRelic", "Leave"],
            "BattlewornDummy" => ["FightDummy75_Upgrade", "FightDummy150_Relic", "Leave"],
            "SapphireSeed" => ["UpgradeAndHeal10", "Grow6"],
            "WhisperingHollow" => ["Gain50g", "Lose9Hp_Remove1", "Leave"],
            "SunkenStatue" => ["Lose7Hp_Gain111g", "Leave"],
            "WoodCarvings" => ["Upgrade2_Clumsy", "Transform1", "Leave"],
            "LuminousChoir" => ["Lose10Hp_Relic", "Upgrade1", "Leave"],
            "AromaOfChaos" => ["Transform2_Lose8Hp", "Upgrade2_Clumsy", "Leave"],
            "UnrestSite" => ["Heal30Pct", "Lose8Hp_120g_Potion", "Leave"],
            _ => ["Leave"]
        };

        int choice = decisions.Event(S, id, options);
        if ((uint)choice >= options.Length) choice = options.Length - 1;
        string picked = options[choice];

        switch (id, picked)
        {
            case ("MorphicGrove", "Grow5"):
                P.Grow(5);
                break;
            case ("MorphicGrove", "GoldToTransform2"):
                P.Gold = 0;
                DeckChange(DeckAction.Transform);
                DeckChange(DeckAction.Transform);
                break;
            case ("SpiritGrafter", "Heal25Metamorphosis"):
                P.Heal(25);
                P.Deck.Add(new("Metamorphosis"));
                break;
            case ("SpiritGrafter", "UpgradeLose10"):
                DeckChange(DeckAction.Upgrade);
                LoseEventHp(10);
                break;
            case ("ZenWeaver", "Remove1_125g"):
                if (P.Gold >= 125 && DeckChange(DeckAction.Remove)) P.Gold -= 125;
                break;
            case ("ZenWeaver", "Remove2_250g"):
                if (P.Gold >= 250 && DeckChange(DeckAction.Remove))
                {
                    DeckChange(DeckAction.Remove);
                    P.Gold -= 250;
                }
                break;
            case ("ZenWeaver", "Enlightenment_50g"):
                if (P.Gold >= 50)
                {
                    P.Gold -= 50;
                    P.Deck.Add(new("Enlightenment"));
                }
                break;
            case ("ColossalFlower", "Take35g"):
                P.GainGold(35);
                break;
            case ("ColossalFlower", "Lose5Hp_75g"):
                LoseEventHp(5);
                if (P.CurrentHp > 0) P.GainGold(75);
                break;
            case ("ColossalFlower", "Lose11Hp_Relic"):
                LoseEventHp(11);
                if (P.CurrentHp > 0) GiveRelic(S.Shared);
                break;
            case ("Wellspring", "PotionAndRemove_Guilty"):
                GivePotion(Potions.Roll(S.Rewards));
                DeckChange(DeckAction.Remove);
                P.Deck.Add(new("Guilty"));
                P.CombatsSinceGuilty = 0;
                break;
            case ("Wellspring", "Heal15"):
                P.Heal(15);
                break;
            case ("RelicTrader", "SwapRelic"):
                var swappable = P.Relics.FindAll(r => Relics.Shared.Contains(r));
                if (swappable.Count > 0)
                {
                    P.Relics.Remove(swappable[S.Events.NextInt(swappable.Count)]);
                    GiveRelic(S.Personal);
                }
                break;
            case ("BattlewornDummy", "FightDummy75_Upgrade"):
                if (Fight(EncounterPool.Get("NibbitsWeak"), dummyHp: 75)) DeckChange(DeckAction.Upgrade);
                break;
            case ("BattlewornDummy", "FightDummy150_Relic"):
                if (Fight(EncounterPool.Get("NibbitsWeak"), dummyHp: 150)) GiveRelic(S.Shared);
                break;
            case ("SapphireSeed", "UpgradeAndHeal10"):
                DeckChange(DeckAction.Upgrade);
                P.Heal(10);
                break;
            case ("SapphireSeed", "Grow6"):
                P.Grow(6);
                break;
            case ("WhisperingHollow", "Gain50g"):
                P.GainGold(50);
                break;
            case ("WhisperingHollow", "Lose9Hp_Remove1"):
                LoseEventHp(9);
                if (P.CurrentHp > 0) DeckChange(DeckAction.Remove);
                break;
            case ("SunkenStatue", "Lose7Hp_Gain111g"):
                LoseEventHp(7);
                if (P.CurrentHp > 0) P.GainGold(111);
                break;
            case ("WoodCarvings", "Upgrade2_Clumsy"):
                DeckChange(DeckAction.Upgrade);
                DeckChange(DeckAction.Upgrade);
                P.Deck.Add(new("Clumsy"));
                break;
            case ("WoodCarvings", "Transform1"):
                DeckChange(DeckAction.Transform);
                break;
            case ("LuminousChoir", "Lose10Hp_Relic"):
                LoseEventHp(10);
                if (P.CurrentHp > 0) GiveRelic(S.Shared);
                break;
            case ("LuminousChoir", "Upgrade1"):
                DeckChange(DeckAction.Upgrade);
                break;
            case ("AromaOfChaos", "Transform2_Lose8Hp"):
                LoseEventHp(8);
                if (P.CurrentHp > 0)
                {
                    DeckChange(DeckAction.Transform);
                    DeckChange(DeckAction.Transform);
                }
                break;
            case ("AromaOfChaos", "Upgrade2_Clumsy"):
                DeckChange(DeckAction.Upgrade);
                DeckChange(DeckAction.Upgrade);
                P.Deck.Add(new("Clumsy"));
                break;
            case ("UnrestSite", "Heal30Pct"):
                P.Heal(P.MaxHp * 3 / 10);
                break;
            case ("UnrestSite", "Lose8Hp_120g_Potion"):
                LoseEventHp(8);
                if (P.CurrentHp > 0)
                {
                    P.GainGold(120);
                    GivePotion(Potions.Roll(S.Rewards));
                }
                break;
        }
        return $"{id}:{picked}";
    }

    void LoseEventHp(int amount) => P.CurrentHp = Math.Max(0, P.CurrentHp - amount);
}
