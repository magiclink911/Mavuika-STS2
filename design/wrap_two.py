p1 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs"
s = open(p1, encoding="utf-8").read()
old = """            (CardModel card, Creature? _) =>
                card.Owner is null ? 0m : Math.Floor(Nightsoul.Get(card.Owner) / 2m))"""
new = """            (CardModel card, Creature? _) => SafeCalc.Run(() =>
                card.Owner is null ? 0m : Math.Floor(Nightsoul.Get(card.Owner) / 2m)))"""
if old in s:
    s = s.replace(old, new); open(p1, "w", encoding="utf-8").write(s); print("heroic flame wrapped")

p2 = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\SurgeBatch.cs"
s2 = open(p2, encoding="utf-8").read()
old2 = """            (CardModel card, Creature? _) =>
            {
                if (card.Owner is not { } owner)
                {
                    return 0m;
                }

                var total = NightsoulLedgerPower.TotalOf(owner.Creature);
                return Nightsoul.IsBlessed(owner) ? Math.Floor(total * (1m + BlessedRatio)) : total;
            })"""
new2 = """            (CardModel card, Creature? _) => SafeCalc.Run(() =>
            {
                if (card.Owner is not { } owner)
                {
                    return 0m;
                }

                var total = NightsoulLedgerPower.TotalOf(owner.Creature);
                return Nightsoul.IsBlessed(owner) ? Math.Floor(total * (1m + BlessedRatio)) : total;
            }))"""
if old2 in s2:
    s2 = s2.replace(old2, new2); open(p2, "w", encoding="utf-8").write(s2); print("sunsfall wrapped")
