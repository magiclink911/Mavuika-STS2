p = r"E:\桃乐丝1\projects\Mavuika\MavuikaCode\MainFile.cs"
s = open(p, encoding="utf-8").read()
old = """                            description = System.Text.RegularExpressions.Regex.Replace(
                                description,
                                @"改为造成\\s*[\\d.,]+\\s*点",
                                $"改为造成 {live} 点");"""
new = """                            description = System.Text.RegularExpressions.Regex.Replace(
                                description,
                                @"改为造成.*$",
                                $"改为造成 {live} 点伤害。",
                                System.Text.RegularExpressions.RegexOptions.Singleline);"""
if old in s:
    s = s.replace(old, new)
    open(p, "w", encoding="utf-8").write(s)
    print("替换改为整段覆盖")
else:
    print("!! anchor 未命中")
