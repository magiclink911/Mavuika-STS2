p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
start = s.index("        // 死生之炉在场时")
end = s.index("            };\n    }\n}")
new = '''        // 手牌里把「夜魂加持」换成当前数值；顺便给死生之炉期间的攻击牌补一行代价提示。
        BaseLib.Patches.Localization.DescriptionOverrides.CustomizeDescriptionPost +=
            (MegaCrit.Sts2.Core.Models.CardModel card, MegaCrit.Sts2.Core.Entities.Creatures.Creature? target, ref string description) =>
            {
                try
                {
                    if (card is Cards.MavuikaCard mavuika && mavuika.Owner is not null)
                    {
                        var pile = card.Pile?.Type;
                        var blessed = Mavuika.MavuikaCode.Nightsoul.IsBlessed(mavuika.Owner);

                        if (pile == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand)
                        {
                            description = BlessedText.Apply(card, description, blessed);
                        }

                        if (DescLog.Add(card.Id.Entry + ":" + pile))
                        {
                            Logger.Info($"[Mavuika] desc {card.Id.Entry} pile={pile} blessed={blessed}");
                        }
                    }

                    if (card.Type != MegaCrit.Sts2.Core.Entities.Cards.CardType.Attack)
                    {
                        return;
                    }

                    var owner = card.Owner;
                    if (owner is null)
                    {
                        return;
                    }

                    if (owner.Creature.GetPower<Powers.CrucibleOfLifePower>() is null)
                    {
                        return;
                    }

                    var cost = card.EnergyCost.Canonical;
                    if (cost <= 0)
                    {
                        return;
                    }

                    description += $"\\n[gold]死生之炉[/gold]：打出时失去 {cost} 点生命。";
                }
                catch (Exception e)
                {
                    Logger.Info($"[Mavuika] description override failed: {e}");
                }
'''
s = s[:start] + new + s[end:]
# 加日志去重集合
s = s.replace("        Harmony harmony = new(ModId);", "        Harmony harmony = new(ModId);")
if "static readonly HashSet<string> DescLog" not in s:
    idx = s.rindex("}")
    s = s[:idx] + "\n    private static readonly HashSet<string> DescLog = new();\n" + s[idx:]
open(p, "w", encoding="utf-8").write(s)
print("rewritten")
