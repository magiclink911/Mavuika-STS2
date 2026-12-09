"""Run from any directory: python run_sim.py --help."""
import argparse
import math
import multiprocessing as mp
import os
from pathlib import Path
import time

from bot import incoming, take_turn
from decks import DECKS, cases
from engine import Combat
from enemies import ENCOUNTERS

ROOT = Path(__file__).resolve().parent
REPS = [("starter", "act1_group", 3), ("iron1", "act1_elite", 11),
        ("soul3", "act3_boss", 7), ("switch3", "act3_elite", 8),
        ("bike3", "act3_elite", 9), ("blood3", "act3_boss", 10),
        ("iron3", "act3_boss", 11)]


def fight(name, arena, seed, log=None):
    d = DECKS[name]
    s = Combat(d.cards, arena, seed, d.energy, d.relics)
    limit = {"dummy_5t": 5, "dummy_10t": 10}.get(arena, 100)
    ns_sum = 0
    while s.hp and not s.won and s.turn < limit:
        s.start()
        actions = [] if log is not None else None
        if log is not None:
            foes = "、".join(f"{i+1}号{e.hp}血/{e.block}挡·{e.intent[0]}" for i,e in enumerate(s.enemies) if e.hp)
            hand = "、".join(c.label for c in s.hand)
            log.append(f"T{s.turn}　{foes}。来袭{incoming(s)}，血{s.hp}，魂{s.ns}，能量{s.energy}。手牌：{hand}")
        take_turn(s, actions)
        if s.hp and not s.won:
            s.end_player()
        ns_sum += s.ns
        if s.hp and not s.won:
            s.enemy_turn()
        s.peak = max(s.peak, s.turn_damage)
        if log is not None:
            log.append("　" + (" → ".join(actions) if actions else "结束出牌"))
            log.append(f"　回合结算：敌余血{'/'.join(str(e.hp) for e in s.enemies)}，"
                       f"本回合有效伤害{s.turn_damage}，自身余血{s.hp}。")
    pre = s.max_hp - s.hp
    s.reward()
    return dict(win=int(s.won), turns=s.turn, gross=s.gross_loss, pre=pre, net=s.max_hp-s.hp,
                peak=s.peak, damage=s.damage, t1=int(s.won and s.turn==1),
                t2=int(s.won and s.turn<=2), suicide=int(s.suicide), ns=ns_sum,
                exits=s.exited, cap=int(s.capped>0), loop=int(s.loop_alert),
                timeout=int(not s.won and s.hp>0), seed=seed)


def batch(job):
    name, arena, start, stop = job
    totals = {}
    max_peak = 0
    peak_seed = start
    alerts = []
    for seed in range(start, stop):
        r = fight(name, arena, seed)
        if r["peak"] > max_peak:
            max_peak, peak_seed = r["peak"], seed
        if r["loop"] or r["suicide"] or (r["timeout"] and not arena.startswith("dummy")):
            alerts.append(seed)
        for k, v in r.items():
            if k != "seed":
                totals[k] = totals.get(k, 0) + v
    return name, arena, stop-start, totals, max_peak, alerts, peak_seed


def replay(name, arena, seed):
    log = [f"{DECKS[name].label}（{name}） / {arena} / 种子 {seed}"]
    r = fight(name, arena, seed, log)
    result = "胜利" if r["win"] else ("限时结束" if r["timeout"] else "战败")
    log.append(f"{result}，用时{r['turns']}回合，累计失血{r['gross']}，战后净掉血{r['net']}。")
    return "\n".join(log)


def audit_notes():
    return [
        "### 可复核的强弱来源", "",
        "- **蓄魂的爆发集中在授记、凝练与坠日斩+。** 沙漏种子 61 的首回合，先挂沟通地脉，"
        "再以授记和解放+累积夜魂。燃素凝练+把 35 魂推到 105，火种收集+补到 120。"
        "坠日斩+的理论单体伤为 563，战报只记沙漏剩余的 487 HP。复现命令为 `--replay soul3 act3_boss 61`。",
        "- **中期驰轮车怕虫巢污染。** 虫师种子 0 的第 5 回合抽到四张晕眩和一张燃素+；"
        "第 9 回合再次四晕眩，唯一的防御正遇到零伤意图。这个考场会压低依赖抽牌和多段打击的构筑。"
        "复现命令为 `--replay bike2 act2_elite 0`。",
        "- **自残成型的回合伤害要连同血量代价读取。** 沙漏种子 10 第 4 回合，焚心+、"
        "夜神契约和焦土已能让余烬求生+反复贡献直伤与回合末伤害；本回合打掉剩余 333 血，战后只剩 24 HP。"
        "满血单场的胜率无法直接推算连续爬塔的续航。",
        "- **铁甲是固定标尺。** 初始最大 HP 为 80，玛薇卡为 99。成型卡组固定投入恶魔形态、重锤等牌。"
        "沙漏的 Artifact、塞牌和持续加力会影响这套构筑；其他铁甲构筑需要另测。",
        "", "十二场完整录像覆盖两套初始、五套中期和五套基础遗物成型卡组。[逐回合中文战报](REPLAYS_MVP.md)",
        "另有 13 套成型配置的十回合长轴专项，复现时加 `--long-dummy`。[十回合木桩报告](RESULTS_10T.md)",
    ]


def report(rows, games, first, workers, elapsed):
    long_dummy = all(arena == "dummy_10t" for _, arena in rows)
    parts = ["# 玛薇卡 Phase 1 MVP 平衡性实测", "",
             f"v0.1.9 / STS2 0.111.x / A0。每种配置 {games} 局，共 {games*len(rows):,} 局。"
             f"各配置使用相同种子 {first}–{first+games-1}。{workers} 个进程，墙钟耗时 {elapsed:.1f} 秒。",
             "", "每局满血起步。实际扣过的 HP 累计为毛失血，战前 HP 减去战后 HP 为净掉血（含治疗与胜利时燃烧之血的 6 点回复）。"
             "均回合与掉血包含败局。峰伤取该配置全部样本中最高的单回合实际扣敌 HP，含敌方回合反伤，排除过量伤害与格挡。"
             "DPT、均魂、熄火/回合均以总回合数作分母，夜魂取玩家回合结束后的读数，斩杀回合取停战读数。"
             "T1/T2 分别是第 1 回合和前 2 回合累计胜率。自杀只计自残致死。燃素撞限指至少一次燃素抽牌回血被上限阻止的战斗比例。"
             "循环列为触发第 61 次出牌保护的战斗比例。木桩限时存活不算胜利。", "",
             f"单项胜率最保守的近似 95% 误差为 ±{98/math.sqrt(games):.1f} 个百分点。不同考场、构筑与遗物分开统计。"]
    for act in (1, 2, 3):
        if not any(DECKS[name].act == act for name, _ in rows):
            continue
        parts.extend(["", f"## Act {act}", "",
          "|卡组|考场|胜率%|均回合|毛失血|结算前净失血|战后净失血|峰伤（种子）|DPT|T1%|≤T2%|自杀%|均魂|熄火/回合|燃素撞限%|循环%|",
          "|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|"])
        for (name, arena), (n, tot, peak, _, peak_seed) in rows.items():
            if DECKS[name].act != act:
                continue
            turns = tot["turns"]
            values = [100*tot["win"]/n, turns/n, tot["gross"]/n, tot["pre"]/n, tot["net"]/n,
                      f"{peak}（{peak_seed}）", tot["damage"]/turns, 100*tot["t1"]/n, 100*tot["t2"]/n,
                      100*tot["suicide"]/n, tot["ns"]/turns, tot["exits"]/turns,
                      100*tot["cap"]/n, 100*tot["loop"]/n]
            parts.append("|"+ "|".join([DECKS[name].label, arena]+[v if isinstance(v,str) else f"{v:.2f}" for v in values])+"|")
    parts.extend(["", "## 构筑与操作口径", "",
        "两套初始均为 10 张。中期均为 18 张、2 张升级、3 能量。成型均为 22 张、5 张升级、4 能量。"
        "千阳按额外非常见遗物与初始神心共存；燃烧神心替换初始神心。逐张牌表见 decks.py。"
        "同一构筑的三个遗物实验仅改遗物。样本是固定单场快照，未模拟爬塔选牌、商店、药水、前序失血或其他遗物。",
        "", "搜索以可见手牌计算伤害、费用、来袭与回合末伤害，宽度 8。对被束宽淘汰的可见分支补做斩杀搜索。"
        "未知抽牌在搜索中占用手牌位；实际翻牌或随机分歧后重新决策。"
        "打分中 1 点当前 HP 约值 2 点伤害，漏防 1 点约值 2.15 点伤害。主动卖血的非斩杀路线保留至少 18% 最大 HP，"
        "已挂还魂诗或必须自残叠甲才能活过当前意图时放宽。能力价值随敌方剩余血量和木桩剩余回合调整。",
        "", "规格留白采用玩家回合末先衰减、后圣火竞技、焦土、手中状态牌的顺序。仅提供 A0 原始敌人数值。"
        "乱数为 Python 的种子乱数，录像可在本模拟器复现。焚天之志在 1–4 魂且没有授记时按规格补魂；"
        "本地 NightsoulStreamCards.cs 在这个分支不动作。基准牌组从 0 或 10 魂起步，所有变动均为 5 的倍数。",
        "", "初始单怪/群怪为单、双尼比特；三个精英依次为遗迹雕像、虫师与机甲骑士；三幕 Boss 为永世沙漏。"
        "木桩 DPT 含限时全部回合。四种卡组都可单独以 dummy_10t 录像测长轴。",
        "", "复现命令（从 tools/sim 目录使用指定 Python 3.12）：",
        "", "```text", "python -m unittest discover -s tests -v",
        f"python run_sim.py --games {games} --seed {first} --workers {workers}"
        + (" --long-dummy --out RESULTS_10T.md" if long_dummy else " --out RESULTS_MVP.md"),
        "python run_sim.py --replay bike3 act3_elite 9", "```"])
    parts.extend(["", "## 代表对局", ""])
    examples = [("bike3_suns", "dummy_10t", 2)] if long_dummy else REPS
    for name, arena, seed in examples:
        lines = replay(name, arena, seed).splitlines()
        turns = {"bike3": 2, "soul3": 4, "switch3": 4, "blood3": 4}.get(name, 1)
        pos = min(1+3*(turns-1), len(lines)-4)
        parts.extend(["**"+lines[0]+"**", "", *["> "+line+"  " for line in lines[pos:pos+3]], "", lines[-1], ""])
    parts.extend(["## 异常种子", ""])
    alerts = [(name, arena, seed) for (name, arena), row in rows.items() for seed in row[3]]
    parts.append(f"共 {len(alerts)} 局触发循环、自残致死或真实考场超时。")
    for name, arena, seed in alerts:
        parts.extend(["", f"<details><summary>异常录像 · --replay {name} {arena} {seed}</summary>",
                      "", "```text", replay(name, arena, seed), "```", "", "</details>"])
    parts.extend(["", "## 平衡性初诊", ""])
    if long_dummy:
        parts.extend(["驰轮车三套同卡表各打 10 回合，撞限按局计。", ""])
        for name in ("bike3", "bike3_fire", "bike3_suns"):
            count, total, peak, _, seed = rows[name, "dummy_10t"]
            parts.append(f"- {DECKS[name].label}：DPT {total['damage']/total['turns']:.1f}，"
                         f"撞限 {total['cap']}/{count} 局，峰值 {peak}（种子 {seed}）。")
        return "\n".join(parts)+"\n"
    for arena in ("act2_elite", "act3_boss", "dummy_5t"):
        base = [(name, row) for (name, a), row in rows.items() if a==arena and "_" not in name]
        if not base:
            continue
        base.sort(key=lambda item: (item[1][1]["damage"]/item[1][1]["turns"] if "dummy" in arena
                  else item[1][1]["win"]/item[1][0], -item[1][1]["net"]/item[1][0]), reverse=True)
        for name, (n, t, peak, _, _) in [base[0], base[-1]]:
            parts.append(f"- {arena} · {DECKS[name].label}，胜率 {100*t['win']/n:.1f}%，"
                         f"战后净掉血 {t['net']/n:.1f}，DPT {t['damage']/t['turns']:.1f}，峰伤 {peak}。")
    parts.append("\n坠日斩+ 在 80 魂的单次全体伤害为 316；织命重击在 10 魂为 22。"
                 "熔火的双向触发和复燃的免费回手增加熄燃构筑的出牌密度。"
                 "余烬求生每次 3 HP 换 6/8 挡，还可重复触发焚心与焦土。"
                 "构筑间差异包含牌序、抽牌污染与防御质量，单卡归因仍需同卡组替换实验。")
    parts.extend(["", "### 同构筑遗物差值", "",
                  "相对同卡表初始神心，胜率差以百分点计，战后净失血差为正表示多掉血。", "",
                  "|成型构筑|遗物|沙漏胜率差|沙漏战后净失血差|5 回合木桩 DPT 差|",
                  "|---|---|---:|---:|---:|"])
    for base in ("soul3", "switch3", "bike3", "blood3"):
        for suffix, label in (("_fire", "燃烧神心"), ("_suns", "焚曜千阳")):
            a, b = (rows[name,"act3_boss"][1] for name in (base,base+suffix))
            x, y = (rows[name,"dummy_5t"][1] for name in (base,base+suffix))
            parts.append(f"|{DECKS[base].label}|{label}|{100*(b['win']-a['win'])/games:+.1f}|"
                         f"{(b['net']-a['net'])/games:+.1f}|{y['damage']/y['turns']-x['damage']/x['turns']:+.1f}|")
    parts.extend(["", *audit_notes()])
    return "\n".join(parts)+"\n"


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--games", type=int, default=500)
    p.add_argument("--workers", type=int, default=min(12, os.cpu_count() or 1))
    p.add_argument("--seed", type=int, default=0)
    p.add_argument("--long-dummy", action="store_true", help="13 套成型配置的十回合长轴专项")
    p.add_argument("--replay", nargs=3, metavar=("DECK", "ENCOUNTER", "SEED"))
    p.add_argument("--out", type=Path)
    args = p.parse_args()
    if args.replay:
        name, arena, seed = args.replay
        if name not in DECKS or arena not in ENCOUNTERS:
            p.error(f"卡组 {', '.join(DECKS)}；考场 {', '.join(ENCOUNTERS)}")
        result = replay(name, arena, int(seed))
        if args.out:
            args.out.write_text(result+"\n", encoding="utf-8")
        else:
            print(result)
        return
    if args.games < 1 or args.workers < 1:
        p.error("games 和 workers 须为正数")
    matrix = ([(n, "dummy_10t") for n, d in DECKS.items() if d.act == 3]
              if args.long_dummy else list(cases()))
    jobs = [(n, a, i, min(i+10, args.seed+args.games)) for n, a in matrix
            for i in range(args.seed, args.seed+args.games, 10)]
    rows = {case: [0, {}, -1, [], args.seed] for case in matrix}
    start = time.perf_counter()
    with mp.Pool(args.workers) as pool:
        for j, (name, arena, count, totals, peak, alerts, peak_seed) in enumerate(pool.imap_unordered(batch, jobs), 1):
            row = rows[name, arena]
            row[0] += count
            for k,v in totals.items():
                row[1][k] = row[1].get(k, 0) + v
            if peak > row[2] or (peak == row[2] and peak_seed < row[4]):
                row[2], row[4] = peak, peak_seed
            row[3].extend(alerts)
            if j%100 == 0:
                print(f"{j}/{len(jobs)}", flush=True)
    for row in rows.values():
        row[3].sort()
    elapsed = time.perf_counter()-start
    result = report(rows, args.games, args.seed, args.workers, elapsed)
    default_name = "RESULTS_10T.md" if args.long_dummy else "RESULTS_MVP.md"
    (args.out or ROOT/default_name).write_text(result, encoding="utf-8")
    print(f"{sum(r[0] for r in rows.values())} 局完成，{elapsed:.1f}s")


if __name__ == "__main__":
    main()

