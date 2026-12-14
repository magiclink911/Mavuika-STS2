using MavuikaSim.Core.Model;
using MavuikaSim.Core.Cards.Ironclad;
using MavuikaSim.Core.Cards.Mavuika;
using MavuikaSim.Core.Rng;

namespace MavuikaSim.Core.World;

public struct PotionRewardOdds()
{
    public double Current = .4;
    public bool Roll(double sample, bool elite = false)
    {
        bool drop = sample < Current + (elite ? .125 : 0);
        Current = Math.Round(Current + (drop ? -.1 : .1), 3);
        return drop;
    }
}

public struct UnknownMapPointOdds()
{
    public double Monster = .10, Chest = .02, Shop = .03;
    public Room Roll(double sample)
    {
        var result = sample < Monster ? Room.Monster : sample < Monster + Chest ? Room.Chest :
            sample < Monster + Chest + Shop ? Room.Shop : Room.Event;
        Monster = result == Room.Monster ? .1 : Monster + .1;
        Chest = result == Room.Chest ? .02 : Chest + .02;
        Shop = result == Room.Shop ? .03 : Shop + .03;
        return result;
    }
}

public struct RarityOdds()
{
    public double Offset = -.05;
    public Rarity Roll(Room room, double sample)
    {
        double rare = room == Room.Boss ? 1 : Offset + (room == Room.Elite ? .10 : room == Room.Shop ? .09 : .03);
        var rarity = sample < rare ? Rarity.Rare :
            sample < rare + (room == Room.Elite ? .4 : .37) ? Rarity.Uncommon : Rarity.Common;
        if (room != Room.Shop) Offset = rarity == Rarity.Rare ? -.05 : Math.Min(.4, Math.Round(Offset+.01, 3));
        return rarity;
    }
}

public static class Economy
{
    public static int Gold(Room room, Xoshiro256StarStar rng) => room switch
    {
        Room.Monster => 10 + rng.NextInt(11), Room.Elite => 35 + rng.NextInt(11),
        Room.Chest => 42 + rng.NextInt(11), Room.Boss => 100, _ => 0
    };
    public static IReadOnlyList<CardDef> Pool(RunPersistentState p) =>
        p.Ironclad ? IroncladCatalog.RewardPool : Catalog.RewardPool;

    public static DeckCard[] Offer(RunState s, Room room)
    {
        var rng = room == Room.Shop ? s.Shops : s.Rewards;
        var list = Pool(s.Player).ToList();
        var options = new DeckCard[room == Room.Shop ? 5 : 3];
        for (int i = 0; i < options.Length; ++i)
        {
            var type = i < 2 ? CardType.Attack : i < 4 ? CardType.Skill : CardType.Power;
            var tier = s.Rarity.Roll(room, rng.NextDouble());
            var valid = list.FindAll(c => room != Room.Shop || c.Type == type);
            var choices = valid.FindAll(c => c.Rarity == tier);
            if (choices.Count == 0)
            {
                choices = valid.FindAll(c => c.Rarity == Rarity.Uncommon);
                if (choices.Count == 0) choices = valid;
            }
            var chosen = choices[rng.NextInt(choices.Count)];
            list.Remove(chosen);
            options[i] = new(chosen.Id, room != Room.Shop && chosen.Rarity != Rarity.Rare &&
                rng.NextDouble() < (s.Act-1)*.25);
        }
        return options;
    }
}
