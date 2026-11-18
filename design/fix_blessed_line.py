p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\BlessedText.cs"
s = open(p, encoding="utf-8").read()

s = s.replace("""        var body = Resolve(card);
        return body is null ? description : description[..idx] + Marker + "：" + body;""",
"""        // 有加持：整张牌只显示这一行（当前实际生效的效果）。
        var body = Resolve(card);
        return body is null ? description : Marker + "：" + body;""")

s = s.replace('Cards.SunsFall => "伤害增加 20%。"',
              'Cards.SunsFall => "造成等同于本场累计获得[gold]夜魂[/gold]值 120% 的伤害。"')
s = s.replace('Cards.MotorViolence => "额外将 1 张「[gold]燃素[/gold]」放入手牌。"',
              'Cards.MotorViolence => $"将 3 张「[gold]燃素[/gold]」洗入抽牌堆；本回合每打出 1 张「[gold]燃素[/gold]」获得 1 点能量；并将 1 张「[gold]燃素[/gold]」放入手牌。"')
s = s.replace('Cards.NightbreakFlame => "改为可以消耗任意类别的牌。"',
              'Cards.NightbreakFlame => $"消耗手中最多 {v[\"Count\"].IntValue} 张任意类别的牌，每消耗 1 张将 1 张「[gold]燃素[/gold]」置入手牌。"')
s = s.replace('Cards.PrairieFire => "这张牌不消耗费用。"',
              'Cards.PrairieFire => $"对所有敌人造成 {v.Damage.BaseValue} 点伤害，且这张牌不消耗费用。"')
open(p, "w", encoding="utf-8").write(s)
print("patched")
