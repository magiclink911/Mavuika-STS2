p = r"E:\桃乐丝1\projects\Mavuika\publish\安装说明.txt"
s = open(p, encoding="utf-8").read()
s = s.replace("主线版本 0.107.x", "主线版本 0.111.x")
s = s.replace("· BaseLib       创意工坊 ID：3737335127\n   · RitsuLib      创意工坊 ID：3747602295",
              "· BaseLib       创意工坊 ID：3737335127（需要 3.4.8 以上）\n   · RitsuLib      创意工坊 ID：3747602295（需要 0.6.14 以上）")
open(p, "w", encoding="utf-8").write(s)
print("安装说明已更新到 0.111")
