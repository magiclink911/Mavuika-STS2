"""Statistical analysis & designer balance report generator for MavuikaSim v2 (v0.2.04+hookfix)."""
import json
import math
import re
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RESULTS = ROOT / "results"
CATALOG_CS = ROOT / "src" / "MavuikaSim.Core" / "Cards" / "Mavuika" / "Catalog.cs"


def load_catalog():
    txt = CATALOG_CS.read_text(encoding="utf-8-sig")
    cards = {}
    # Match C("Id", "Name", CardType.X, Rarity.Y, ...) or new("Id", "Name", ...)
    for m in re.finditer(r'(?:C|new)\("(\w+)",\s*"([^"]+)",\s*CardType\.(\w+),\s*Rarity\.(\w+)', txt):
        cid, cname, ctype, crar = m.groups()
        cards[cid] = {"id": cid, "name": cname, "type": ctype, "rarity": crar}
    return cards


def load_jsonl(path):
    rows = []
    with open(path, "r", encoding="utf-8") as f:
        for line in f:
            if line.strip():
                rows.append(json.loads(line))
    return rows


def act_bucket(floor):
    if floor <= 8:
        return "A1_early"
    if floor <= 17:
        return "A1_late"
    if floor <= 25:
        return "A2_early"
    if floor <= 33:
        return "A2_late"
    return "A3"


def overlap_weighted_first_offer(records, card_id):
    """Stratified overlap-weighted ATT/ATO estimate on first-offer floor buckets."""
    # Group first-offer observations by floor bucket to compute local propensity e_b
    buckets = defaultdict(list)
    for r in records:
        fmap = r.get("FirstOfferFloor", {})
        pmap = r.get("FirstOfferPicked", {})
        if card_id in fmap:
            b = act_bucket(fmap[card_id])
            a = 1 if pmap.get(card_id, False) else 0
            y = 1.0 if r["Won"] else 0.0
            fl = float(r["Floor"])
            buckets[b].append((a, y, fl))

    w1_sum = w0_sum = 0.0
    w1_y = w0_y = 0.0
    w1_fl = w0_fl = 0.0
    w1_sq = w0_sq = 0.0
    n_obs = 0
    for b, obs in buckets.items():
        n_b = len(obs)
        n1_b = sum(a for a, _, _ in obs)
        if n1_b == 0 or n1_b == n_b:
            continue  # no overlap in this bucket
        e_b = n1_b / n_b
        for a, y, fl in obs:
            n_obs += 1
            if a == 1:
                w = 1.0 - e_b
                w1_sum += w
                w1_sq += w * w
                w1_y += w * y
                w1_fl += w * fl
            else:
                w = e_b
                w0_sum += w
                w0_sq += w * w
                w0_y += w * y
                w0_fl += w * fl

    if w1_sum <= 1e-9 or w0_sum <= 1e-9:
        return None
    mu1 = w1_y / w1_sum
    mu0 = w0_y / w0_sum
    fl1 = w1_fl / w1_sum
    fl0 = w0_fl / w0_sum
    ess1 = (w1_sum * w1_sum) / w1_sq if w1_sq > 0 else 0.0
    ess0 = (w0_sum * w0_sum) / w0_sq if w0_sq > 0 else 0.0
    ess = min(ess1, ess0) * 2.0  # total effective balanced sample
    se = math.sqrt(max(1e-9, mu1 * (1 - mu1) / max(1.0, ess1) + mu0 * (1 - mu0) / max(1.0, ess0)))
    return {
        "delta_pp": (mu1 - mu0) * 100.0,
        "ci95_pp": 1.96 * se * 100.0,
        "delta_floor": fl1 - fl0,
        "ess": ess,
        "ess1": ess1,
        "ess0": ess0,
        "n_obs": n_obs,
    }


def classify_evidence(ow):
    if ow is None or ow["ess"] < 35:
        return "数据不足"
    d, ci = ow["delta_pp"], ow["ci95_pp"]
    if d - ci > 0:
        return "强正向证据"
    if d + ci < 0:
        return "疑似偏弱"
    if abs(d) >= 4.0:
        return "正向倾向" if d > 0 else "偏弱倾向"
    return "中性/平衡"


def main():
    catalog = load_catalog()
    summaries = json.loads((RESULTS / "summaries.json").read_text(encoding="utf-8"))
    paired = json.loads((RESULTS / "paired_counterfactual.json").read_text(encoding="utf-8"))
    ablations = json.loads((RESULTS / "ablations.json").read_text(encoding="utf-8"))
    mv_sl1 = load_jsonl(RESULTS / "mavuika_sl1.jsonl")
    ic_sl1 = load_jsonl(RESULTS / "ironclad_sl1.jsonl")

    # 1. Archetype breakdown for Mavuika SL=1
    arch_groups = defaultdict(list)
    for r in mv_sl1:
        arch_groups[r["Archetype"]].append(r)

    arch_rows = []
    for arch, rows in sorted(arch_groups.items(), key=lambda kv: -len(kv[1])):
        n = len(rows)
        w = sum(1 for r in rows if r["Won"])
        p = w / n
        ci = 1.96 * math.sqrt(p * (1 - p) / n) * 100.0
        avg_fl = sum(r["Floor"] for r in rows) / n
        avg_dk = sum(r["DeckSize"] for r in rows) / n
        deaths = Counter(r["DeathEncounter"] for r in rows if r["DeathEncounter"])
        top_d = ", ".join(f"{k}({v})" for k, v in deaths.most_common(3)) or "无"
        arch_rows.append({
            "archetype": arch, "runs": n, "share_pct": n * 100.0 / len(mv_sl1),
            "win_pct": p * 100.0, "ci95": ci, "avg_floor": avg_fl,
            "avg_deck": avg_dk, "top_deaths": top_d
        })

    # 2. Full 84-card Mavuika dashboard
    reward_ids = [cid for cid, meta in catalog.items()
                  if meta["rarity"] in ("Common", "Uncommon", "Rare")
                  and cid not in ("BlossomOffering", "RingOfSearingRadiance", "NightsoulTransmission", "BlazingMarch", "LeaderAwakening")]

    card_rows = []
    for cid in reward_ids:
        meta = catalog[cid]
        offers = sum(r["Offered"].get(cid, 0) for r in mv_sl1)
        picks = sum(r["Picked"].get(cid, 0) for r in mv_sl1)
        held_runs = [r for r in mv_sl1 if any(c.rstrip("+") == cid for c in r["FinalDeck"])]
        held_n = len(held_runs)
        held_win = (sum(1 for r in held_runs if r["Won"]) * 100.0 / held_n) if held_n else 0.0
        played = sum(r["Played"].get(cid, 0) for r in mv_sl1)
        autoplayed = sum(r["AutoPlayed"].get(cid, 0) for r in mv_sl1)
        drawn = sum(r["Drawn"].get(cid, 0) for r in mv_sl1)
        play_rate = ((played + autoplayed) * 100.0 / drawn) if drawn > 0 else 0.0
        ow = overlap_weighted_first_offer(mv_sl1, cid)
        card_rows.append({
            "id": cid, "name": meta["name"], "rarity": meta["rarity"], "type": meta["type"],
            "offers": offers, "picks": picks,
            "pick_pct": (picks * 100.0 / offers) if offers else 0.0,
            "held_runs": held_n, "held_win_pct": held_win,
            "played": played, "autoplayed": autoplayed, "drawn": drawn,
            "play_rate_pct": play_rate,
            "ow": ow,
            "evidence": classify_evidence(ow),
        })

    # 3. Special v0.2.04 mechanic diagnostics
    strongest_runs = [r for r in mv_sl1 if any(c.rstrip("+") == "StrongestName" for c in r["FinalDeck"])]
    reckoning_runs = [r for r in mv_sl1 if any(c.rstrip("+") == "BlazingReckoning" for c in r["FinalDeck"])]
    despair_runs = [r for r in mv_sl1 if any(c.rstrip("+") == "ShatterDespair" for c in r["FinalDeck"])]
    pilgrim_runs = [r for r in mv_sl1 if any(c.rstrip("+") == "HeroesPilgrimage" for c in r["FinalDeck"])]
    drift_runs = [r for r in mv_sl1 if any(c.rstrip("+") == "Drift" for c in r["FinalDeck"])]

    special = {
        "StrongestName": {
            "runs": len(strongest_runs),
            "avg_perm_str": (sum(r["PermStrength"] for r in strongest_runs) / len(strongest_runs)) if strongest_runs else 0,
            "max_perm_str": max((r["PermStrength"] for r in strongest_runs), default=0),
            "win_pct": (sum(1 for r in strongest_runs if r["Won"]) * 100.0 / len(strongest_runs)) if strongest_runs else 0,
        },
        "BlazingReckoning": {
            "runs": len(reckoning_runs),
            "avg_run_self_dmg": (sum(r["RunSelfDamage"] for r in reckoning_runs) / len(reckoning_runs)) if reckoning_runs else 0,
            "p90_run_self_dmg": sorted(r["RunSelfDamage"] for r in reckoning_runs)[int(0.9 * len(reckoning_runs))] if reckoning_runs else 0,
            "max_run_self_dmg": max((r["RunSelfDamage"] for r in reckoning_runs), default=0),
            "win_pct": (sum(1 for r in reckoning_runs if r["Won"]) * 100.0 / len(reckoning_runs)) if reckoning_runs else 0,
        },
        "ShatterDespair": {
            "runs": len(despair_runs),
            "win_pct": (sum(1 for r in despair_runs if r["Won"]) * 100.0 / len(despair_runs)) if despair_runs else 0,
            "avg_sl_triggers": (sum(r["SlTriggers"] for r in despair_runs) / len(despair_runs)) if despair_runs else 0,
            "avg_sl_rescues": (sum(r["SlRescues"] for r in despair_runs) / len(despair_runs)) if despair_runs else 0,
        },
        "HeroesPilgrimage": {
            "runs": len(pilgrim_runs),
            "win_pct": (sum(1 for r in pilgrim_runs if r["Won"]) * 100.0 / len(pilgrim_runs)) if pilgrim_runs else 0,
        },
        "Drift": {
            "runs": len(drift_runs),
            "win_pct": (sum(1 for r in drift_runs if r["Won"]) * 100.0 / len(drift_runs)) if drift_runs else 0,
        },
    }

    # Save structured summary JSON for easy inspection & markdown report generation
    report_data = {
        "summaries": summaries,
        "ablations": ablations,
        "archetypes": arch_rows,
        "paired": paired,
        "special": special,
        "cards": card_rows,
    }
    (RESULTS / "analysis_summary.json").write_text(json.dumps(report_data, ensure_ascii=False, indent=2), encoding="utf-8")

    # Print crisp console digest
    print("=== GLOBAL SUMMARIES ===")
    for s in summaries:
        print(f"  {s['Label']:30s} | A2 {s['Act2Pct']:5.1f}% | A3 {s['Act3Pct']:5.1f}% | Win {s['WinPct']:5.1f}% (±{s['Ci95Half']:.1f}pp) | NoSL {s['WinNoSlPct']:5.1f}% | Floor {s['AvgFloor']:.2f} | SL {s['AvgSlTriggers']:.2f}/{s['AvgSlRescues']:.2f}")

    print("\n=== ABLATIONS (N=600 paired seeds) ===")
    base_w = ablations[0]["WinPct"]
    for a in ablations:
        print(f"  {a['Label']:62s} | Win {a['WinPct']:5.1f}% ({a['WinPct']-base_w:+5.1f}pp) | NoSL {a['WinNoSlPct']:5.1f}% | A2 {a['Act2Pct']:5.1f}% | Floor {a['AvgFloor']:.2f}")

    print("\n=== MAVUIKA ARCHETYPES (N=2000, SL=1) ===")
    for ar in arch_rows:
        print(f"  {ar['archetype']:8s} | {ar['runs']:4d}局 ({ar['share_pct']:5.1f}%) | Win {ar['win_pct']:5.1f}% (±{ar['ci95']:.1f}pp) | Floor {ar['avg_floor']:.2f} | Deck {ar['avg_deck']:.1f}")

    print("\n=== 18-CARD PAIRED COUNTERFACTUAL (Take vs Skip, N=240 pairs) ===")
    for p in paired:
        print(f"  {p['CardName']:8s} ({p['CardId']:18s}) | ΔWin {p['DeltaWinPp']:+5.1f}pp (±{p['Ci95HalfPp']:4.1f}pp) | Take {p['TakeWins']:3d} vs Skip {p['SkipWins']:3d} | ΔFloor {p['DeltaFloor']:+5.2f}")

    print("\n=== SPECIAL v0.2.04 DIAGNOSTICS ===")
    print(json.dumps(special, ensure_ascii=False, indent=2))

    print("\n=== TOP 15 HIGHEST PICK-RATE CARDS ===")
    for c in sorted(card_rows, key=lambda x: -x["pick_pct"])[:15]:
        ow = c["ow"]
        ow_s = f"{ow['delta_pp']:+5.1f}±{ow['ci95_pp']:4.1f}pp (ESS {ow['ess']:.0f})" if ow else "N/A"
        print(f"  {c['name']:8s} [{c['rarity'][0]}] | Pick {c['pick_pct']:5.1f}% ({c['picks']:4d}/{c['offers']:4d}) | Play/Draw {c['play_rate_pct']:5.1f}% | HeldWin {c['held_win_pct']:5.1f}% | OW {ow_s} | {c['evidence']}")

    print("\n=== BOTTOM 15 LOWEST PICK-RATE CARDS ===")
    for c in sorted(card_rows, key=lambda x: x["pick_pct"])[:15]:
        ow = c["ow"]
        ow_s = f"{ow['delta_pp']:+5.1f}±{ow['ci95_pp']:4.1f}pp (ESS {ow['ess']:.0f})" if ow else "N/A"
        print(f"  {c['name']:8s} [{c['rarity'][0]}] | Pick {c['pick_pct']:5.1f}% ({c['picks']:4d}/{c['offers']:4d}) | Play/Draw {c['play_rate_pct']:5.1f}% | HeldWin {c['held_win_pct']:5.1f}% | OW {ow_s} | {c['evidence']}")

    print("\n=== TOP 12 OVERLAP-WEIGHTED ΔWIN (ESS >= 35) ===")
    valid_ow = [c for c in card_rows if c["ow"] and c["ow"]["ess"] >= 35]
    for c in sorted(valid_ow, key=lambda x: -x["ow"]["delta_pp"])[:12]:
        ow = c["ow"]
        print(f"  {c['name']:8s} [{c['rarity'][0]}] | OW {ow['delta_pp']:+5.1f}±{ow['ci95_pp']:4.1f}pp (ESS {ow['ess']:4.0f}) | Pick {c['pick_pct']:5.1f}% | Play/Draw {c['play_rate_pct']:5.1f}% | {c['evidence']}")

    print("\n=== BOTTOM 12 OVERLAP-WEIGHTED ΔWIN (ESS >= 35) ===")
    for c in sorted(valid_ow, key=lambda x: x["ow"]["delta_pp"])[:12]:
        ow = c["ow"]
        print(f"  {c['name']:8s} [{c['rarity'][0]}] | OW {ow['delta_pp']:+5.1f}±{ow['ci95_pp']:4.1f}pp (ESS {ow['ess']:4.0f}) | Pick {c['pick_pct']:5.1f}% | Play/Draw {c['play_rate_pct']:5.1f}% | {c['evidence']}")


if __name__ == "__main__":
    main()
