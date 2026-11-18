p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\LiveDamage.cs"
s = open(p, encoding="utf-8").read()
s = s.replace("using MegaCrit.Sts2.Core.Entities.Cards;",
              "using MegaCrit.Sts2.Core.Entities.Cards;\nusing MegaCrit.Sts2.Core.Models;")
open(p, "w", encoding="utf-8").write(s)
print("using 已补")
