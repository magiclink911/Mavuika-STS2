using MavuikaSim.Core.Model;
using MavuikaSim.Core.Cards.Mavuika;

namespace MavuikaSim.Core.World;

public sealed record Listing(int BasePrice, DeckCard? Card = null, Relic? Relic = null, Potion? Potion = null,
    bool Removal = false, bool Sale = false)
{
    public int Price(RunPersistentState p) => p.Has(Model.Relic.MembershipCard) ? BasePrice/2 : BasePrice;
}

public sealed class Shop
{
    readonly List<Listing> items = [];
    public IReadOnlyList<Listing> Items => items.AsReadOnly();
    public static int RemovalPrice(int n) => 75 + 25*n;
    public Shop(RunState s)
    {
        var rng = s.Shops;
        int Price(int value, double spread = .05) =>
            (int)Math.Round(value * (1 + spread*(2*rng.NextDouble()-1)));
        int sale = rng.NextInt(5);
        int pos = 0;
        foreach (var card in Economy.Offer(s, Room.Shop))
        {
            int price = Price(Catalog.Get(card.Id).Rarity switch { Rarity.Rare => 150, Rarity.Uncommon => 75, _ => 50 });
            bool half = pos++ == sale;
            items.Add(new(half ? price/2 : price, Card: card, Sale: half));
        }
        for (int i = 0; i < 3; i++)
        {
            var relic = s.Personal.Take(rng, s.Player, i == 2);
            if (relic == null) continue;
            int price = Relics.Tier(relic.Value) switch
            {
                Rarity.Rare => 275, Rarity.Uncommon => 225, Rarity.Shop => 200, _ => 175
            };
            items.Add(new(Price(price, .15), Relic: relic));
        }
        for (int i = 0; i < 3; i++)
        {
            var potion = Potions.Roll(rng);
            int price = Potions.Tier(potion) switch { Rarity.Rare => 100, Rarity.Uncommon => 75, _ => 50 };
            items.Add(new(Price(price), Potion: potion));
        }
        items.Add(new(RemovalPrice(s.Player.ShopRemovals), Removal: true));
    }

    public bool Buy(RunPersistentState p, int index, int deckIndex = -1, int replacePotion = -1)
    {
        if ((uint)index >= items.Count) return false;
        var entry = items[index];
        int price = entry.Price(p);
        if (p.Gold < price) return false;
        if (entry.Removal)
        {
            if ((uint)deckIndex >= p.Deck.Count || p.Deck[deckIndex].Id == "Greed") return false;
            p.Deck.RemoveAt(deckIndex);
            p.ShopRemovals++;
        }
        if (entry.Potion is { } potion && !Potions.Add(p, potion, replacePotion)) return false;
        if (entry.Card is { } card) p.Deck.Add(card);
        p.Gold -= price;
        if (entry.Relic is { } relic) Relics.Grant(p, relic);
        items.RemoveAt(index);
        return true;
    }
}
