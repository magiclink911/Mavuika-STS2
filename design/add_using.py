p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\Cards\BraveBatch.cs"
s = open(p, encoding="utf-8").read()
if "using MegaCrit.Sts2.Core.Models;" not in s:
    s = s.replace("using MegaCrit.Sts2.Core.Localization.DynamicVars;",
                  "using MegaCrit.Sts2.Core.Localization.DynamicVars;\nusing MegaCrit.Sts2.Core.Models;", 1)
    open(p, "w", encoding="utf-8").write(s)
    print("using added")
