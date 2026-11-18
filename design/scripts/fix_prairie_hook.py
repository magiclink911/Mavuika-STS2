p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\FlamestriderHandler.cs"
s = open(p, encoding="utf-8").read()
old = """        if (NextCardDiscount <= 0 || originalCost <= 0m || !HasFlamestrider(card))
        {
            return false;
        }

        modifiedCost = originalCost - 1m;
        return true;"""
new = """        // 燎原：被夜魂加持时费用变 0。
        if (card is Cards.PrairieFire prairie && prairie.Owner is { } prairieOwner
            && Nightsoul.IsBlessed(prairieOwner) && originalCost != 0m)
        {
            modifiedCost = 0m;
            return true;
        }

        if (NextCardDiscount <= 0 || originalCost <= 0m || !HasFlamestrider(card))
        {
            return false;
        }

        modifiedCost = originalCost - 1m;
        return true;"""
if old in s:
    s = s.replace(old, new); open(p, "w", encoding="utf-8").write(s); print("燎原 费用钩子并入统一入口")
else:
    print("!! anchor 未命中")
