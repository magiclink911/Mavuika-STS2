p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("if (card is MavuikaCard mavuikaCard)", "if (card is Cards.MavuikaCard mavuikaCard)")
s = s.replace("&& Nightsoul.IsBlessed(mavuikaCard.Owner);", "&& Mavuika.MavuikaCode.Nightsoul.IsBlessed(mavuikaCard.Owner);")
open(p, "w", encoding="utf-8").write(s)
print("fixed")
