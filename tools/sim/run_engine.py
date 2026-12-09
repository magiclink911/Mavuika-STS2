"""3-Act Mini-Spire Run Simulator with real STS2 CardRarityOdds, cross-combat persistence,
two-pass self-calibrating drafter, and per-card pick-rate / winrate / efficiency telemetry.
"""
import argparse
import math
import os
import random
import sys
import time
from collections import Counter, defaultdict
from multiprocessing import Pool
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))

import cards_ironclad
import cards_mavuika
from analyze_cards import TrackedCombat, _zero_card_stat
from bot import take_turn
from drafter import choose_draft, choose_remove, choose_upgrade, classify_archetype
from engine import ALL, BLOOD, BURNING, HEART, NEUTRAL_RELICS, SUNS

MV_STARTER = ["StrikeMavuika"] * 4 + ["DefendMavuika"] * 4 + ["Liberation", "FateWeaverStrike"]
IC_STARTER = ["StrikeIronclad"] * 5 + ["DefendIronclad"] * 4 + ["Bash"]

# Fixed benchmark route: 14 combats, 3 chests, 6 campfires, 3 shops and 1 ancient.
ROUTE = (
    # Act 1 (3 Energy)
    (1, "combat", "act1_single", "regular"),
    (1, "combat", "act1_single", "regular"),
    (1, "combat", "act1_group", "regular"),
    (1, "campfire", "mid", None),
    (1, "combat", "act1_normal", "regular"),
    (1, "treasure", "act1", None),
    (1, "combat", "act1_elite", "elite"),
    (1, "shop", "remove", None),
    (1, "campfire", "boss", None),
    (1, "combat", "act1_boss", "boss"),
    # Act 2 (4 Energy after Act 1 Boss energy relic)
    (2, "ancient", "act2", None),
    (2, "combat", "act2_normal", "regular"),
    (2, "treasure", "act2", None),
    (2, "combat", "act2_elite", "elite"),
    (2, "campfire", "mid", None),
    (2, "shop", "remove", None),
    (2, "combat", "act2_normal", "regular"),
    (2, "campfire", "boss", None),
    (2, "combat", "act2_boss", "boss"),
    # Act 3 (4 Energy)
    (3, "combat", "act3_normal", "regular"),
    (3, "treasure", "act3", None),
    (3, "combat", "act3_elite", "elite"),
    (3, "campfire", "mid", None),
    (3, "shop", "remove", None),
    (3, "combat", "act3_normal", "regular"),
    (3, "campfire", "boss", None),
    (3, "combat", "act3_boss", "final"),
)

RELIC_LABELS = {
    "Vajra": "金刚杵(+1力)", "SmoothStone": "光滑石头(+1敏)",
    "Anchor": "船锚(T1+10挡)", "Lantern": "灯笼(T1+1费)",
    "BagOfPrep": "准备背包(T1+2抽)", "MeatOnTheBone": "带骨肉(半血战后+12血)",
}


class RarityOdds:
    """Exact STS2 A0 CardRarityOdds from sts2.dll."""

    def __init__(self, rng):
        self.rng = rng
        self.offset = -0.05

    def roll(self, source):
        rare, uncommon = {"boss": (1.0, 0.0), "regular": (0.03, 0.37),
                          "elite": (0.10, 0.40), "shop": (0.09, 0.37)}[source]
        boundary = rare + (0 if source == "boss" else self.offset)
        value = self.rng.random()
        rarity = "Rare" if value < boundary else ("Uncommon" if value < boundary + uncommon else "Common")
        if source != "shop":
            self.offset = -0.05 if rarity == "Rare" else min(0.40, self.offset + 0.01)
        return rarity


def roll_card_reward(odds, pools, rng, count=3, source="regular"):
    chosen = []
    used = set()
    for _ in range(count):
        rarity = odds.roll(source)
        pool = [c for c in pools[rarity] if c not in used]
        if not pool:
            pool = [c for r in ("Common", "Uncommon", "Rare") for c in pools[r] if c not in used]
        pick = rng.choice(pool)
        used.add(pick)
        chosen.append(pick)
    return chosen


def simulate_run(character, seed, empirical_lifts=None, temperature=0.7, beam_width=6, record_log=False):
    """Run one complete 3-Act spire run with drafting, campfires, shops, and carry-over state."""
    is_iron = character == "ironclad"
    rng = random.Random(seed * 1000003 + (7919 if is_iron else 17))
    odds = RarityOdds(rng)
    pools = cards_ironclad.DRAFT_POOLS if is_iron else cards_mavuika.DRAFT_POOLS
    deck = list(IC_STARTER if is_iron else MV_STARTER)
    relics = [BLOOD] if is_iron else [HEART]
    max_hp = 80 if is_iron else 99
    hp = max_hp
    energy = 3
    run_hp_lost = 0
    perm_strength = 0
    combats_won = 0
    act_reached = 1
    floors_cleared = 0
    rests_used = 0
    upgrades_done = 0
    strongest_triggers = 0
    challenge_fights = challenge_fast_wins = challenge_plays = 0
    reckoning_peaks = []
    log_lines = []

    # Per-run draft records: card -> [offered_count, picked_count]
    first_offers = {}
    offers = Counter()
    picks = Counter()
    # Aggregated combat card telemetry across this run
    card_stats = defaultdict(_zero_card_stat)
    total_dmg_run = 0

    for floor_idx, (act, kind, target, reward_src) in enumerate(ROUTE, 1):
        act_reached = max(act_reached, act)
        if kind == "campfire":
            thresh = 0.72 if target == "boss" else 0.58
            if hp < max_hp * thresh:
                heal = max_hp * 3 // 10  # Exact STS2 HealRestSiteOption = MaxHp * 0.3
                before = hp
                hp = min(max_hp, hp + heal)
                rests_used += 1
                if record_log:
                    log_lines.append(f"F{floor_idx:02d} 篝火回血：{before}→{hp}/{max_hp}")
            else:
                idx = choose_upgrade(deck, is_iron, empirical_lifts)
                if idx is not None:
                    old = deck[idx]
                    deck[idx] = old + "+"
                    upgrades_done += 1
                    if record_log:
                        log_lines.append(f"F{floor_idx:02d} 篝火升级：{ALL[old].label} → {ALL[old].label}+")
            floors_cleared = floor_idx
            continue

        if kind == "treasure":
            avail_r = [r for r in NEUTRAL_RELICS if r not in relics]
            if avail_r:
                got = rng.choice(avail_r)
                relics.append(got)
                if record_log:
                    log_lines.append(f"F{floor_idx:02d} 宝箱遗物：{RELIC_LABELS[got]}")
            floors_cleared = floor_idx
            continue

        if kind == "shop":
            idx = choose_remove(deck, is_iron)
            if idx is not None:
                rem = deck.pop(idx)
                if record_log:
                    log_lines.append(f"F{floor_idx:02d} 商店删牌：{ALL[rem.rstrip('+')].label}")
            # Also model buying 1 offered shop card (3 choices) if worthwhile
            shop_opts = roll_card_reward(odds, pools, rng, count=3, source="shop")
            for c in shop_opts:
                offers[c] += 1
            bought = choose_draft(shop_opts, deck, act, floor_idx, hp / max_hp, rng,
                                  is_iron, empirical_lifts, temperature, first_offers)
            if bought:
                deck.append(bought)
                picks[bought] += 1
                if record_log:
                    log_lines.append(f"  ↳ 商店购牌：买下 {ALL[bought].label}（牌组{len(deck)}张）")
            floors_cleared = floor_idx
            continue

        if kind == "ancient":
            roll = rng.random()
            if not is_iron:
                if roll < 0.25 and HEART in relics:
                    relics = [BURNING if r == HEART else r for r in relics]
                    if record_log:
                        log_lines.append(f"F{floor_idx:02d} 先古欧罗巴斯：神之心·火 → 燃烧的神之心·火")
                elif roll < 0.50:
                    ancient_opts = ["NightLordsEdict", "TheNamedMoment"]
                    for c in ancient_opts:
                        offers[c] += 1
                    chosen = choose_draft(ancient_opts, deck, act, floor_idx, hp / max_hp, rng,
                                          is_iron, empirical_lifts, temperature, first_offers)
                    if chosen:
                        deck.append(chosen)
                        picks[chosen] += 1
                        if record_log:
                            log_lines.append(f"F{floor_idx:02d} 先古赐福：抓入 {ALL[chosen].label}")
                    elif record_log:
                        log_lines.append(f"F{floor_idx:02d} 先古赐福：跳过")
                else:
                    max_hp += 10
                    hp = min(max_hp, hp + 10)
                    if record_log:
                        log_lines.append(f"F{floor_idx:02d} 先古事件：最大生命 +10（{hp}/{max_hp}）")
            else:
                if roll < 0.50:
                    idx = choose_upgrade(deck, is_iron, empirical_lifts)
                    if idx is not None:
                        deck[idx] = deck[idx] + "+"
                        upgrades_done += 1
                else:
                    max_hp += 10
                    hp = min(max_hp, hp + 10)
                if record_log:
                    log_lines.append(f"F{floor_idx:02d} 先古事件：成长强化（{hp}/{max_hp}）")
            floors_cleared = floor_idx
            continue

        # Combat node
        combat_seed = rng.randrange(1 << 30)
        s = TrackedCombat(
            deck, target, seed=combat_seed, energy=energy, relics=tuple(relics),
            start_hp=hp, max_hp=max_hp, run_hp_lost=run_hp_lost, perm_strength=perm_strength,
        )
        # Temporarily set beam width for speed if needed
        import bot as _bot
        old_w = _bot.WIDTH
        _bot.WIDTH = beam_width
        try:
            while s.hp and not s.won and s.turn < 50:
                s.start()
                take_turn(s)
                if not s.hp or s.won:
                    break
                s.end_player()
                if not s.hp or s.won:
                    break
                s.enemy_turn()
            s.reward()
        finally:
            _bot.WIDTH = old_w

        # Merge telemetry
        total_dmg_run += s.damage
        for cname, st in s.stats.items():
            dst = card_stats[cname]
            for k, v in st.items():
                dst[k] += v
        reckoning_peaks.extend(s.reckoning_bases)

        hp_before = hp
        hp = s.hp
        max_hp = s.max_hp
        run_hp_lost += s.gross_loss
        if "StrongestName" in deck or "StrongestName+" in deck:
            challenge_fights += 1
            challenge_fast_wins += int(s.won and s.turn <= 2 + ("StrongestName+" in deck))
            challenge_plays += int(bool(s.strongest_limit))
        if s.strongest_earned:
            perm_strength += s.strongest_earned
            strongest_triggers += 1

        if record_log:
            status = "胜" if s.won else "败"
            log_lines.append(
                f"F{floor_idx:02d} [{target}] {status}｜{s.turn}回合｜HP {hp_before}→{hp}/{max_hp}｜"
                f"累计失血{run_hp_lost}｜永力{perm_strength}"
            )

        if not s.won:
            break

        combats_won += 1
        floors_cleared = floor_idx

        # Elite relic drop: Mavuika 25% ThousandBlazingSuns, otherwise neutral relic for BOTH characters!
        if reward_src == "elite":
            if not is_iron and SUNS not in relics and rng.random() < 0.25:
                relics.append(SUNS)
                if record_log:
                    log_lines.append("  ↳ 精英掉落遗物：焚曜千阳")
            else:
                avail_r = [r for r in NEUTRAL_RELICS if r not in relics]
                if avail_r:
                    got = rng.choice(avail_r)
                    relics.append(got)
                    if record_log:
                        log_lines.append(f"  ↳ 精英掉落遗物：{RELIC_LABELS[got]}")

        # Card reward (3 choices) unless final boss
        if reward_src in ("regular", "elite", "boss"):
            opts = roll_card_reward(odds, pools, rng, count=3, source=reward_src)
            for c in opts:
                offers[c] += 1
            chosen = choose_draft(opts, deck, act, floor_idx, hp / max_hp, rng,
                                  is_iron, empirical_lifts, temperature, first_offers)
            if chosen:
                deck.append(chosen)
                picks[chosen] += 1
                if record_log:
                    opt_txt = "/".join(ALL[x].label for x in opts)
                    log_lines.append(f"  ↳ 抓牌 [{opt_txt}] → 选 {ALL[chosen].label}（牌组{len(deck)}张）")
            elif record_log:
                opt_txt = "/".join(ALL[x].label for x in opts)
                log_lines.append(f"  ↳ 抓牌 [{opt_txt}] → 跳过")

        # Act transition healing & Act 1 Boss +1 Energy relic
        if reward_src == "boss":
            hp = max_hp
            if act == 1:
                energy = 4
                if record_log:
                    log_lines.append("  ↳ 第一幕 Boss 通关：满血回复 + 能量遗物(3→4)")
            elif record_log:
                log_lines.append("  ↳ 第二幕 Boss 通关：满血回复")

    cleared = floors_cleared == len(ROUTE) and hp > 0
    archetype = classify_archetype(deck, is_iron)
    drafted_set = {c.rstrip("+") for c in deck if ALL[c.rstrip("+")].rarity not in ("Basic", "Token", "Status")}
    return {
        "character": character,
        "seed": seed,
        "cleared": cleared,
        "act_reached": act_reached,
        "floors": floors_cleared,
        "combats_won": combats_won,
        "final_hp": hp,
        "max_hp": max_hp,
        "deck_size": len(deck),
        "run_hp_lost": run_hp_lost,
        "perm_strength": perm_strength,
        "strongest_triggers": strongest_triggers,
        "challenge": (challenge_fights, challenge_plays, challenge_fast_wins, strongest_triggers),
        "reckoning_peaks": reckoning_peaks,
        "rests": rests_used,
        "upgrades": upgrades_done,
        "archetype": archetype,
        "relics": tuple(relics),
        "first_offers": first_offers,
        "offers": dict(offers),
        "picks": dict(picks),
        "drafted_set": drafted_set,
        "card_stats": dict(card_stats),
        "total_dmg": total_dmg_run,
        "log": log_lines,
        "deck": tuple(deck),
    }


def _run_batch(args):
    character, seeds, empirical_lifts, temperature, beam_width = args
    return [simulate_run(character, s, empirical_lifts, temperature, beam_width, record_log=False) for s in seeds]


def first_offer_effects(results):
    """Overlap-weight the first randomized choice per run, within the exact offer floor.
    Choosing another offered card or skipping belongs to the comparison policy.
    """
    groups = defaultdict(lambda: [[], []])
    for run in results:
        for card, (floor, picked, probability) in run["first_offers"].items():
            weight = 1 - probability if picked else probability
            groups[card, floor][int(picked)].append((weight, run["cleared"], run["floors"] - floor))
    totals = defaultdict(lambda: [0., 0., 0., 0])
    for (card, floor), (skips, picks) in groups.items():
        if not skips or not picks:
            continue
        sums = [sum(row[0] for row in arm) for arm in (skips, picks)]
        overlap = 2 * sums[0] * sums[1] / sum(sums)
        total = totals[card]
        total[0] += overlap
        for j in (1, 2):
            means = [sum(row[0] * row[j] for row in arm) / denom
                     for arm, denom in zip((skips, picks), sums)]
            total[j] += overlap * (means[1] - means[0])
        total[3] += 1
    return {c: (100 * win / w, floors / w, w, strata)
            for c, (w, win, floors, strata) in totals.items() if w}


def compute_empirical_lifts(results, max_boost=2.4):
    lifts = {}
    for card, (win, floors, overlap, _) in first_offer_effects(results).items():
        diff = floors / len(ROUTE) + 0.65 * win / 100
        lifts[card] = max(-max_boost, min(max_boost, 7.5 * diff * overlap / (overlap + 12)))
    return lifts


def aggregate_character(results, pool_cards):
    n = len(results)
    clears = sum(r["cleared"] for r in results)
    act2_reach = sum(r["act_reached"] >= 2 for r in results)
    act3_reach = sum(r["act_reached"] >= 3 for r in results)
    avg_floors = sum(r["floors"] for r in results) / n
    avg_deck = sum(r["deck_size"] for r in results) / n
    avg_hp_lost = sum(r["run_hp_lost"] for r in results) / n
    avg_rests = sum(r["rests"] for r in results) / n
    avg_upgs = sum(r["upgrades"] for r in results) / n

    arch_counts = Counter()
    arch_clears = Counter()
    arch_floors = defaultdict(list)
    for r in results:
        a = r["archetype"]
        arch_counts[a] += 1
        arch_clears[a] += int(r["cleared"])
        arch_floors[a].append(r["floors"])

    # Per-card draft & efficiency aggregation
    offered_tot = Counter()
    picked_tot = Counter()
    pick_runs = defaultdict(list)
    skip_runs = defaultdict(list)
    drafted_runs = defaultdict(list)
    cstats = defaultdict(_zero_card_stat)
    for r in results:
        for c, cnt in r["offers"].items():
            offered_tot[c] += cnt
            p_cnt = r["picks"].get(c, 0)
            picked_tot[c] += p_cnt
            if p_cnt > 0:
                pick_runs[c].append(r)
            else:
                skip_runs[c].append(r)
        for c in r["drafted_set"]:
            drafted_runs[c].append(r)
        for cname, st in r["card_stats"].items():
            # Roll token output back into parent card so ReigniteWill / HeroesPilgrimage reflect real output
            target_name = cname
            if cname in ("ReigniteWillBurnout", "ReigniteWillSoulflame"):
                target_name = "ReigniteWill"
            elif cname in cards_mavuika.TRIBES or cname == "UnitedFront":
                target_name = "HeroesPilgrimage"
            dst = cstats[target_name]
            for k, v in st.items():
                if target_name != cname and k in ("plays", "seen"):
                    continue
                dst[k] += v

    effects = first_offer_effects(results)
    rows = []
    for cname in pool_cards:
        off = offered_tot[cname]
        pk = picked_tot[cname]
        pick_rate = 100.0 * pk / off if off else 0.0
        pr = pick_runs[cname]
        sr = skip_runs[cname]
        p_win = 100.0 * sum(x["cleared"] for x in pr) / len(pr) if pr else 0.0
        s_win = 100.0 * sum(x["cleared"] for x in sr) / len(sr) if sr else 0.0
        d_win = p_win - s_win if (pr and sr) else 0.0
        p_flr = sum(x["floors"] for x in pr) / len(pr) if pr else 0.0
        s_flr = sum(x["floors"] for x in sr) / len(sr) if sr else 0.0
        d_flr = p_flr - s_flr if (pr and sr) else 0.0

        st = cstats[cname]
        plays = st["plays"]
        seen = st["seen"]
        play_rate = 100.0 * plays / seen if seen else 0.0
        e_spent = st["energy_spent"]
        # Use effective energy denominator >= 0.5 per play so 0-cost cards never blow up per-energy ratios
        eff_e = max(0.5 * plays, e_spent) if plays else 1.0
        tot_dmg = st["direct_dmg"] + st["passive_dmg"]
        dmg_per_play = tot_dmg / plays if plays else 0.0
        blk_per_play = st["block"] / plays if plays else 0.0
        dmg_per_e = tot_dmg / eff_e if plays else 0.0
        blk_per_e = st["block"] / eff_e if plays else 0.0
        # Resource yield per play: energy + draw*1.2 + ns*0.15 + str*3.0 + fuel*1.5 + copies*2.5 + heal*0.5
        res_score = (st["energy_gain"] + st["energy_saved"] + st["draw_gain"] * 1.2 + st["ns_gain"] * 0.15
                     + st["str_gain"] * 3.0 + st["temp_str_gain"] * 1.2
                     + st["fuel_gen"] * 1.5 + st["copies_gen"] * 2.5 + st["heal"] * 0.5)
        res_per_play = res_score / plays if plays else 0.0
        eff_index = (tot_dmg + st["block"] * 0.9 + res_score * 6.5) / eff_e if plays else 0.0
        rows.append({
            "name": cname,
            "label": ALL[cname].label,
            "rarity": ALL[cname].rarity,
            "kind": ALL[cname].kind,
            "cost": ALL[cname].cost,
            "offered": off,
            "picked": pk,
            "pick_rate": pick_rate,
            "pick_runs": len(pr),
            "p_win": p_win,
            "d_win": effects.get(cname, (float("nan"),) * 4)[0],
            "d_flr": effects.get(cname, (float("nan"),) * 4)[1],
            "raw_win": d_win, "raw_flr": d_flr,
            "overlap": effects.get(cname, (0,) * 4)[2],
            "plays": plays,
            "play_rate": play_rate,
            "dmg_per_play": dmg_per_play,
            "blk_per_play": blk_per_play,
            "dmg_per_e": dmg_per_e,
            "blk_per_e": blk_per_e,
            "res_per_play": res_per_play,
            "seen": seen, "saved_energy": st["energy_saved"],
            "eff_index": eff_index,
            "avg_cost": e_spent / plays if plays else ALL[cname].cost,
            "self_loss": st["self_hp_loss"] / plays if plays else 0.0,
            "ns_per_play": st["ns_gain"] / plays if plays else 0.0,
            "en_per_play": st["energy_gain"] / plays if plays else 0.0,
            "dr_per_play": st["draw_gain"] / plays if plays else 0.0,
            "str_per_play": st["str_gain"] / plays if plays else 0.0,
        })

    return {
        "n": n, "clears": clears, "clear_pct": 100.0 * clears / n,
        "act2_pct": 100.0 * act2_reach / n, "act3_pct": 100.0 * act3_reach / n,
        "avg_floors": avg_floors, "avg_deck": avg_deck, "avg_hp_lost": avg_hp_lost,
        "avg_rests": avg_rests, "avg_upgs": avg_upgs,
        "arch_counts": arch_counts, "arch_clears": arch_clears, "arch_floors": arch_floors,
        "rows": rows,
        "challenge": tuple(map(sum, zip(*(r["challenge"] for r in results)))),
        "strongest_runs": sum(1 for r in results if "StrongestName" in r["drafted_set"]),
        "strongest_avg_str": (sum(r["perm_strength"] for r in results if "StrongestName" in r["drafted_set"])
                              / max(1, sum(1 for r in results if "StrongestName" in r["drafted_set"]))),
        "reckoning_peaks": [x for r in results for x in r["reckoning_peaks"]],
    }


def render_report(mv_p1, mv_p2, ic_p2, lifts, elapsed, sample_logs, args, ic_p1=None):
    lines = [
        "# 玛薇卡 Mod（v0.1.9）三幕迷你爬塔抓牌构筑模拟报告（路线 B）",
        "",
        f"模式：两轮去偏置自校准爬塔（Pass 1 探索校准：{args.p1_mv} 局玛薇卡 + {args.p1_ic} 局铁甲；"
        f"Pass 2 老练实测：{args.p2_mv} 局玛薇卡 + {args.p2_ic} 局铁甲；{args.workers} 进程，总耗时 {elapsed:.1f}s）。",
        "",
        "## 一、爬塔规则与去偏置口径",
        "",
        "- 固定 27 节点含 14 战、3 宝箱、6 营火、3 商店及 1 次先古事件。营火回复最大生命的 30% 向下取整。商店免费删牌与三选一、固定幕间回血与加能、先古事件概率及遗物抽样均属路线设定。",
        "- A0 普通、精英、商店基础稀有阈值分别为 3%、10%、9%。商店读取当前补偿但不改变它，Boss 固定稀有。随机数发生器使用 Python。",
        "- 玛薇卡 87 张单人奖励牌（含 2 张专属事件先古），铁甲 29 张真实奖励牌子集。两组均跨战保存血量，玛薇卡另追踪累计失血和永久力量。",
        "- P1 温度 2.2。每局每张牌只取首次供选，按同一楼层内实际抽签概率作重叠加权，比较选此牌与选其余选项。仅双组都有样本的楼层参与，小样本反馈向零收缩。P2 温度 0.55。",
        "",
        "## 二、三幕通关率总览（玛薇卡 vs 原版铁甲战士 · 真实抓牌爬塔）",
        "",
        "|角色与轮次|样本局数|三幕通关率%|到二幕%|到三幕%|均过层数(/27)|均终局牌数|均累计失血|均篝火回血/升级|",
        "|---|---:|---:|---:|---:|---:|---:|---:|---:|",
        f"|玛薇卡 · Pass 1（探索期）|{mv_p1['n']}|**{mv_p1['clear_pct']:.1f}%**|{mv_p1['act2_pct']:.1f}%|{mv_p1['act3_pct']:.1f}%|{mv_p1['avg_floors']:.2f}|{mv_p1['avg_deck']:.1f}|{mv_p1['avg_hp_lost']:.1f}|{mv_p1['avg_rests']:.2f} / {mv_p1['avg_upgs']:.2f}|",
        f"|玛薇卡 · Pass 2（老练抓牌）|{mv_p2['n']}|**{mv_p2['clear_pct']:.1f}%**|{mv_p2['act2_pct']:.1f}%|{mv_p2['act3_pct']:.1f}%|{mv_p2['avg_floors']:.2f}|{mv_p2['avg_deck']:.1f}|{mv_p2['avg_hp_lost']:.1f}|{mv_p2['avg_rests']:.2f} / {mv_p2['avg_upgs']:.2f}|",
        f"|原版铁甲战士 · Pass 2（对照组）|{ic_p2['n']}|**{ic_p2['clear_pct']:.1f}%**|{ic_p2['act2_pct']:.1f}%|{ic_p2['act3_pct']:.1f}%|{ic_p2['avg_floors']:.2f}|{ic_p2['avg_deck']:.1f}|{ic_p2['avg_hp_lost']:.1f}|{ic_p2['avg_rests']:.2f} / {ic_p2['avg_upgs']:.2f}|",
        "",
        f"> **跨战专项**：抓到 `最强之名` 的局数 = **{mv_p2['strongest_runs']}**，单局平均攒出永久力量 **+{mv_p2['strongest_avg_str']:.2f}**；"
        f"持牌战斗/已立约/时限内胜利/发奖 {mv_p2['challenge']}。 "
        f"`炽热清算` 实战出手样本 = **{len(mv_p2['reckoning_peaks'])}** 次，"
        f"出手时平均基础伤害（累计失血÷2）= **{(sum(mv_p2['reckoning_peaks'])/len(mv_p2['reckoning_peaks'])) if mv_p2['reckoning_peaks'] else 0.0:.1f}**"
        f"（最高 **{max(mv_p2['reckoning_peaks']) if mv_p2['reckoning_peaks'] else 0}**）。",
        "",
        "## 三、自然流派成型占比与各流派通关率（玛薇卡 Pass 2）",
        "",
        "|自然成型流派|出现局数|成型占比%|三幕通关率%|均过层数(/27)|",
        "|---|---:|---:|---:|---:|",
    ]
    if ic_p1 is not None:
        row = (f"|铁甲 · Pass 1|{ic_p1['n']}|**{ic_p1['clear_pct']:.1f}%**|{ic_p1['act2_pct']:.1f}%|"
               f"{ic_p1['act3_pct']:.1f}%|{ic_p1['avg_floors']:.2f}|{ic_p1['avg_deck']:.1f}|"
               f"{ic_p1['avg_hp_lost']:.1f}|{ic_p1['avg_rests']:.2f} / {ic_p1['avg_upgs']:.2f}|")
        lines.insert(next(i for i, line in enumerate(lines) if line.startswith("|原版铁甲")), row)
    for arch, cnt in mv_p2["arch_counts"].most_common():
        cl = mv_p2["arch_clears"][arch]
        af = sum(mv_p2["arch_floors"][arch]) / cnt
        lines.append(f"|{arch}|{cnt}|{100*cnt/mv_p2['n']:.1f}%|**{100*cl/cnt:.1f}%**|{af:.2f}|")
    lines.append("")

    # Combine Pass 1 (unbiased delta) + Pass 2 (meta pick rate & efficiency)
    p1_by_name = {r["name"]: r for r in mv_p1["rows"]}
    merged = []
    for r2 in mv_p2["rows"]:
        r1 = p1_by_name[r2["name"]]
        merged.append((r2, r1))

    kind_map = {"A": "攻", "M": "群攻", "S": "技", "P": "能"}
    rar_map = {"Common": "普", "Uncommon": "罕", "Rare": "稀", "Ancient": "先古"}

    # Top 20 Highest Pick Rate & Top 20 Lowest Pick Rate
    by_pick = sorted(merged, key=lambda x: (x[0]["pick_rate"], x[0]["p_win"]), reverse=True)
    lines.append("## 四、玛薇卡抓取率 & 实战效率榜（全 87 张单人可抓牌）")
    lines.append("")
    lines.append("> 抓取率按供选次数，带牌胜率按抓过的局。P1 列为同层首次供选的重叠加权差，有限样本估计。打出率为总出牌次数／手牌曝光（回手、生成及跨回合留手均计曝光）；从牌堆自动打出可超过 100%。伤害为实际扣血，格挡为产生量。资源分按能量及实际漂移省费、抽牌、夜魂、力量、燃素、复制和治疗折算。效率分母为 max(实付能量, 0.5×出牌数)。能力跨回合计入原能力，部族及重燃衍生并入母牌，公共燃素的下游产出单列，均为启发式指标。")
    lines.append("")
    lines.append("### 4.1 综合最抢手 Top 20（按抓取率）")
    lines.append("|排名|卡牌|稀有/类|Meta抓取率%|出现/抓取|Pass2带牌通关%|去偏置Δ通关(P1)|打出率%|伤/次|挡/次|资源(能/抽/魂/力)|综合效率/费|")
    lines.append("|---:|---|---|---:|---:|---:|---:|---:|---:|---:|---|---:|")
    for idx, (r2, r1) in enumerate(by_pick[:20], 1):
        res_txt = f"{r2['en_per_play']:.1f}能/{r2['dr_per_play']:.1f}抽/{r2['ns_per_play']:.0f}魂/{r2['str_per_play']:.1f}力"
        lines.append(
            f"|{idx}|{r2['label']} (`{r2['name']}`)|{rar_map[r2['rarity']]}·{kind_map[r2['kind']]}|"
            f"**{r2['pick_rate']:.1f}%**|{r2['offered']}/{r2['picked']}|{r2['p_win']:.1f}%|"
            f"`{r1['d_win']:+.1f}pp`|{r2['play_rate']:.0f}%|{r2['dmg_per_play']:.1f}|{r2['blk_per_play']:.1f}|"
            f"{res_txt}|{r2['eff_index']:.1f}|"
        )
    lines.append("")

    lines.append("### 4.2 最低抓取率 Bottom 20")
    lines.append("|排名|卡牌|稀有/类|Meta抓取率%|出现/抓取|Pass2带牌通关%|去偏置Δ通关(P1)|打出率%|伤/次|挡/次|资源(能/抽/魂/力)|综合效率/费|")
    lines.append("|---:|---|---|---:|---:|---:|---:|---:|---:|---:|---|---:|")
    for idx, (r2, r1) in enumerate(reversed(by_pick[-20:]), 1):
        res_txt = f"{r2['en_per_play']:.1f}能/{r2['dr_per_play']:.1f}抽/{r2['ns_per_play']:.0f}魂/{r2['str_per_play']:.1f}力"
        lines.append(
            f"|{idx}|{r2['label']} (`{r2['name']}`)|{rar_map[r2['rarity']]}·{kind_map[r2['kind']]}|"
            f"**{r2['pick_rate']:.1f}%**|{r2['offered']}/{r2['picked']}|{r2['p_win']:.1f}%|"
            f"`{r1['d_win']:+.1f}pp`|{r2['play_rate']:.0f}%|{r2['dmg_per_play']:.1f}|{r2['blk_per_play']:.1f}|"
            f"{res_txt}|{r2['eff_index']:.1f}|"
        )
    lines.append("")

    # Full 87-card table grouped by Rarity
    lines.append("## 五、全量 87 张玛薇卡单人卡抓取率与单卡效率总表（按稀有度分组）")
    lines.append("")
    for rarity, title in (("Common", "普通卡（20 张）"), ("Uncommon", "罕见卡（34 张）"),
                          ("Rare", "稀有卡（31 张）"), ("Ancient", "先古卡（2 张）")):
        lines.append(f"### {title}")
        lines.append("|卡牌|费/类|Meta抓取%|出现/抓|带牌通关%|P1去偏置Δ通关|P1Δ层数|打出率%|伤/次|挡/次|伤/费|挡/费|资源分/次|综合效率/费|")
        lines.append("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|")
        sub = [(r2, r1) for (r2, r1) in merged if r2["rarity"] == rarity]
        sub.sort(key=lambda x: (x[0]["pick_rate"], x[1]["d_win"]), reverse=True)
        for r2, r1 in sub:
            lines.append(
                f"|{r2['label']}|{r2['cost']}·{kind_map[r2['kind']]}|**{r2['pick_rate']:.1f}%**|"
                f"{r2['offered']}/{r2['picked']}|{r2['p_win']:.1f}%|`{r1['d_win']:+.1f}pp`|`{r1['d_flr']:+.2f}`|"
                f"{r2['play_rate']:.0f}%|{r2['dmg_per_play']:.1f}|{r2['blk_per_play']:.1f}|"
                f"{r2['dmg_per_e']:.1f}|{r2['blk_per_e']:.1f}|{r2['res_per_play']:.2f}|{r2['eff_index']:.1f}|"
            )
        lines.append("")

    # Ironclad reference top/bottom
    lines.append("## 六、原版铁甲战士对照抓牌效率（Top 10）")
    lines.append("")
    lines.append("|卡牌|稀有/类|抓取%|出现/抓|带牌通关%|打出率%|伤/次|挡/次|综合效率/费|")
    lines.append("|---|---|---:|---:|---:|---:|---:|---:|---:|")
    ic_sorted = sorted(ic_p2["rows"], key=lambda x: (x["pick_rate"], x["p_win"]), reverse=True)
    for r in ic_sorted[:10]:
        lines.append(
            f"|{r['label']}|{rar_map[r['rarity']]}·{kind_map[r['kind']]}|{r['pick_rate']:.1f}%|"
            f"{r['offered']}/{r['picked']}|{r['p_win']:.1f}%|{r['play_rate']:.0f}%|"
            f"{r['dmg_per_play']:.1f}|{r['blk_per_play']:.1f}|{r['eff_index']:.1f}|"
        )
    lines.append("")

    # Sample full run logs
    lines.append("## 七、代表性完整三幕爬塔记录（核验抓牌与跨战逻辑）")
    lines.append("")
    for title, r in sample_logs:
        lines.append(f"### {title}（种子 {r['seed']} · {'通关' if r['cleared'] else '阵亡于F'+str(r['floors'] + 1)} · {r['archetype']} · 终局 {r['deck_size']} 张）")
        lines.append("```text")
        lines.extend(r["log"])
        deck_txt = "、".join(ALL[c.rstrip('+')].label + ("+" if c.endswith("+") else "") for c in r["deck"])
        lines.append(f"终局牌组({len(r['deck'])}): {deck_txt}")
        lines.append("```")
        lines.append("")

    drift2 = next(r for r in mv_p2["rows"] if r["name"] == "Drift")
    drift = next(r for r in mv_p1["rows"] if r["name"] == "Drift")
    lines.extend(["## 八、漂移的首次供选比较", "",
                  f"旧口径在新数据上的 Δ通关 {drift['raw_win']:+.2f}pp，Δ层数 {drift['raw_flr']:+.2f}。"
                  f"首次供选同层重叠加权后 {drift['d_win']:+.2f}pp、{drift['d_flr']:+.2f} 层，"
                  f"重叠权重 {drift['overlap']:.1f}。对照为其余供选策略，包含选别的牌。",
                  f"P2 漂移出牌 {drift2['plays']} / 手牌曝光 {drift2['seen']}，"
                  f"实际少付 {drift2['saved_energy']} 点能量。计算省费时排除了免费自动打出与死生之炉置零。"])
    return "\n".join(lines).replace("+nan", "无重叠") + "\n"


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--p1-mv", type=int, default=300)
    p.add_argument("--p1-ic", type=int, default=150)
    p.add_argument("--p2-mv", type=int, default=400)
    p.add_argument("--p2-ic", type=int, default=200)
    p.add_argument("--workers", type=int, default=min(14, os.cpu_count() or 4))
    p.add_argument("--out", type=Path, default=ROOT / "RESULTS_RUN_DRAFT.md")
    args = p.parse_args()

    t0 = time.perf_counter()
    mv_pool = [c for r in ("Common", "Uncommon", "Rare", "Ancient") for c in cards_mavuika.DRAFT_POOLS[r]]
    ic_pool = [c for r in ("Common", "Uncommon", "Rare") for c in cards_ironclad.DRAFT_POOLS[r]]

    def run_parallel(char, n, seed_offset, lifts, temp, width):
        chunk = max(4, math.ceil(n / (args.workers * 3)))
        jobs = [(char, list(range(seed_offset + i, seed_offset + min(i + chunk, n))), lifts, temp, width)
                for i in range(0, n, chunk)]
        out = []
        with Pool(args.workers) as pool:
            for batch in pool.imap_unordered(_run_batch, jobs):
                out.extend(batch)
        return sorted(out, key=lambda r: r["seed"])

    print(f"Pass 1 exploratory runs: Mavuika={args.p1_mv}, Ironclad={args.p1_ic} (workers={args.workers})...", flush=True)
    mv_p1_raw = run_parallel("mavuika", args.p1_mv, 1000, None, 2.2, 4)
    ic_p1_raw = run_parallel("ironclad", args.p1_ic, 1000, None, 2.2, 4)
    mv_lifts = compute_empirical_lifts(mv_p1_raw)
    ic_lifts = compute_empirical_lifts(ic_p1_raw)
    print(f"Pass 1 done in {time.perf_counter()-t0:.1f}s. Learned {len(mv_lifts)} Mavuika lifts, {len(ic_lifts)} Ironclad lifts.", flush=True)

    print(f"Pass 2 meta runs: Mavuika={args.p2_mv}, Ironclad={args.p2_ic}...", flush=True)
    mv_p2_raw = run_parallel("mavuika", args.p2_mv, 5000, mv_lifts, 0.55, 6)
    ic_p2_raw = run_parallel("ironclad", args.p2_ic, 5000, ic_lifts, 0.55, 6)
    elapsed = time.perf_counter() - t0
    print(f"Pass 2 done! Total elapsed: {elapsed:.1f}s.", flush=True)

    mv_p1 = aggregate_character(mv_p1_raw, mv_pool)
    mv_p2 = aggregate_character(mv_p2_raw, mv_pool)
    ic_p2 = aggregate_character(ic_p2_raw, ic_pool)

    # Generate 3 readable sample full-run logs (1 Mavuika clear, 1 Mavuika fail/mid, 1 Ironclad run)
    sample_logs = []
    clear_seed = next((r["seed"] for r in mv_p2_raw if r["cleared"]), 5000)
    fail_seed = next((r["seed"] for r in mv_p2_raw if not r["cleared"]), 5001)
    ic_seed = next((r["seed"] for r in ic_p2_raw if r["cleared"]), ic_p2_raw[0]["seed"])
    sample_logs.append(("玛薇卡通关样本", simulate_run("mavuika", clear_seed, mv_lifts, 0.55, 6, record_log=True)))
    sample_logs.append(("玛薇卡翻车样本", simulate_run("mavuika", fail_seed, mv_lifts, 0.55, 6, record_log=True)))
    sample_logs.append(("铁甲战士对照样本", simulate_run("ironclad", ic_seed, ic_lifts, 0.55, 6, record_log=True)))

    report = render_report(mv_p1, mv_p2, ic_p2, mv_lifts, elapsed, sample_logs, args, aggregate_character(ic_p1_raw, ic_pool))
    args.out.write_text(report, encoding="utf-8")
    print(f"Wrote {args.out} ({len(report.splitlines())} lines).", flush=True)


if __name__ == "__main__":
    main()
