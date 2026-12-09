"""Objective structural + two-pass empirical card drafter and campfire/shop AI."""
import math
from collections import Counter

import cards_ironclad
import cards_mavuika
from engine import ALL

# Objective structural tags per card (mechanical roles + synergy families, NOT hand-tuned tier scores).
# Families: soul, switch, bike, blood, generic
# Roles: dmg, aoe, blk, draw, energy, scaling, ns_gen, extinguish, fuel_gen, hp_loss, heal
MAVUIKA_META = {
    # Common (20)
    "BlazingSun": ("switch", ("dmg", "ns_gen")),
    "SideSlash": ("switch", ("dmg", "extinguish", "energy")),
    "FlameBlossom": ("switch", ("aoe", "draw")),
    "BladeWard": ("soul", ("blk", "ns_gen")),
    "CrouchGuard": ("switch", ("blk", "ns_gen")),
    "GatheringSpark": ("switch", ("blk", "energy")),
    "EmberGathering": ("switch", ("ns_gen", "draw")),
    "PhlogistonCondense": ("soul", ("ns_gen", "scaling")),
    "EngineRoar": ("bike", ("fuel_gen",)),
    "FlamestriderRush": ("bike", ("dmg", "fuel_gen")),
    "BurningStrike": ("blood", ("dmg", "hp_loss")),
    "Scarred": ("blood", ("blk", "hp_loss")),
    "ObsidianMight": ("soul", ("scaling",)),
    "GodNameRelease": ("switch", ("aoe", "extinguish")),
    "FireWall": ("generic", ("blk", "draw")),
    "TwinFlame": ("soul", ("dmg",)),
    "Drift": ("generic", ("draw", "extinguish")),
    "TailFlame": ("bike", ("dmg",)),
    "SoulBurn": ("blood", ("dmg", "hp_loss")),
    "EmberSurvival": ("blood", ("blk", "hp_loss")),
    # Uncommon (34)
    "SacredFlameArena": ("switch", ("scaling",)),
    "NightsoulWard": ("soul", ("blk", "extinguish")),
    "CompleteCombustion": ("blood", ("draw", "hp_loss")),
    "AncientNameRelease": ("bike", ("fuel_gen", "scaling")),
    "BlazeAmbition": ("soul", ("energy", "ns_gen", "scaling")),
    "BurningSky": ("soul", ("dmg", "extinguish")),
    "UndyingEmbers": ("switch", ("aoe", "ns_gen", "scaling")),
    "BurnOut": ("blood", ("dmg",)),
    "Accelerate": ("bike", ("draw",)),
    "FlamestriderCharge": ("bike", ("dmg",)),
    "Overload": ("bike", ("fuel_gen", "draw", "ns_gen")),
    "NightLordPact": ("blood", ("ns_gen", "scaling")),
    "SelfImmolation": ("blood", ("energy", "hp_loss", "scaling")),
    "AllFlameArmament": ("bike", ("fuel_gen", "ns_gen")),
    "TemperedBody": ("blood", ("scaling", "hp_loss")),
    "StrifeFlame": ("switch", ("dmg", "blk")),
    "NightWarden": ("switch", ("blk", "scaling")),
    "NightsoulForging": ("switch", ("draw", "energy", "extinguish")),
    "SpeedUp": ("bike", ("energy", "scaling")),
    "ObsidianPulse": ("blood", ("dmg", "blk")),
    "DeathsThreshold": ("blood", ("heal",)),
    "SacredFlameLegacy": ("generic", ("draw", "energy")),
    "FlawlessGuard": ("generic", ("blk",)),
    "FuelDraw": ("soul", ("draw", "energy", "ns_gen", "extinguish")),
    "LeyLineCommunion": ("soul", ("draw", "energy", "scaling")),
    "DuelStance": ("switch", ("blk", "draw", "ns_gen")),
    "FlameDance": ("soul", ("blk", "extinguish")),
    "AshenPrice": ("generic", ("heal", "draw")),
    "NatlanOath": ("soul", ("scaling", "extinguish")),
    "UnquenchedEmber": ("generic", ("dmg",)),
    "FlintStrike": ("switch", ("dmg",)),
    "ObsidianTome": ("switch", ("fuel_gen", "scaling")),
    "RekindledFlame": ("switch", ("dmg",)),
    # Rare (31)
    "CrucibleOfLife": ("blood", ("energy", "hp_loss", "scaling")),
    "SunfallSlash": ("soul", ("aoe", "extinguish", "scaling")),
    "PyroArchonForm": ("soul", ("blk", "ns_gen", "scaling")),
    "NameOfHumanity": ("switch", ("draw", "energy", "scaling")),
    "HeroicFlame": ("soul", ("aoe",)),
    "FullThrottle": ("bike", ("aoe", "scaling")),
    "WhoDaresStop": ("bike", ("scaling", "dmg")),
    "ScorchingSoul": ("blood", ("dmg", "draw", "hp_loss")),
    "NingningXiuxiu": ("bike", ("fuel_gen", "scaling")),
    "DeathbedBlaze": ("blood", ("dmg",)),
    "MoltenFlame": ("switch", ("scaling",)),
    "PrairieFire": ("switch", ("aoe",)),
    "MotorViolence": ("bike", ("fuel_gen", "energy")),
    "ScorchedEarth": ("blood", ("aoe", "scaling")),
    "StrongestName": ("generic", ("scaling",)),
    "NightbreakFlame": ("bike", ("fuel_gen",)),
    "NightLordsGift": ("soul", ("ns_gen",)),
    "PhlogistonSurge": ("soul", ("draw", "energy")),
    "UnstableBurning": ("blood", ("draw", "hp_loss", "heal")),
    "ShatterDespair": ("generic", ("energy",)),
    "ReigniteWill": ("generic", ("dmg", "blk")),
    "Kiongozi": ("generic", ("draw", "energy", "scaling")),
    "AshesToFlame": ("generic", ("dmg", "scaling")),
    "Dragonheart": ("bike", ("scaling", "energy")),
    "EndlessTrack": ("bike", ("fuel_gen", "scaling")),
    "BurningHeart": ("blood", ("aoe", "scaling")),
    "ResurrectionPoem": ("blood", ("heal", "scaling")),
    "HeroesPilgrimage": ("generic", ("scaling",)),
    "StubbornStruggle": ("generic", ("dmg",)),
    "SunsFall": ("soul", ("dmg", "scaling")),
    "SoulBurst": ("switch", ("dmg", "scaling")),
    "BlazingReckoning": ("blood", ("dmg", "scaling")),
    # Ancient (2)
    "TheNamedMoment": ("soul", ("aoe", "ns_gen")),
    "NightLordsEdict": ("soul", ("ns_gen", "scaling")),
}

IRONCLAD_META = {
    "PommelStrike": ("generic", ("dmg", "draw")),
    "ShrugItOff": ("generic", ("blk", "draw")),
    "TwinStrike": ("str", ("dmg",)),
    "Anger": ("generic", ("dmg",)),
    "Thunderclap": ("generic", ("aoe",)),
    "Breakthrough": ("blood", ("aoe", "hp_loss")),
    "IronWave": ("generic", ("dmg", "blk")),
    "SwordBoomerang": ("str", ("dmg",)),
    "BodySlam": ("blk", ("dmg",)),
    "TrueGrit": ("blk", ("blk",)),
    "Inflame": ("str", ("scaling",)),
    "Uppercut": ("generic", ("dmg", "blk")),
    "FlameBarrier": ("blk", ("blk", "dmg")),
    "Bludgeon": ("generic", ("dmg",)),
    "BattleTrance": ("generic", ("draw",)),
    "Bloodletting": ("blood", ("energy", "hp_loss")),
    "Rupture": ("blood", ("scaling",)),
    "Whirlwind": ("str", ("aoe",)),
    "Hemokinesis": ("blood", ("dmg", "hp_loss")),
    "FightMe": ("str", ("dmg", "scaling")),
    "BloodWall": ("blood", ("blk", "hp_loss")),
    "FeelNoPain": ("blk", ("blk", "scaling")),
    "Offering": ("blood", ("energy", "draw", "hp_loss")),
    "Impervious": ("blk", ("blk",)),
    "DemonForm": ("str", ("scaling",)),
    "Barricade": ("blk", ("blk", "scaling")),
    "Dominate": ("str", ("scaling",)),
    "Brand": ("blood", ("scaling", "hp_loss")),
    "Feed": ("generic", ("dmg", "heal")),
}


def deck_profile(deck, is_ironclad=False):
    meta = IRONCLAD_META if is_ironclad else MAVUIKA_META
    families = Counter()
    roles = Counter()
    counts = Counter()
    for spec in deck:
        base = spec.rstrip("+")
        counts[base] += 1
        if base in meta:
            fam, rlist = meta[base]
            if fam != "generic":
                families[fam] += 1
            for r in rlist:
                roles[r] += 1
        elif base in ("StrikeMavuika", "StrikeIronclad"):
            roles["basic_atk"] += 1
        elif base in ("DefendMavuika", "DefendIronclad"):
            roles["basic_blk"] += 1
        elif base == "Liberation":
            roles["ns_gen"] += 1
        elif base == "FateWeaverStrike":
            roles["dmg"] += 1
            roles["extinguish"] += 1
    return families, roles, counts


def classify_archetype(deck, is_ironclad=False):
    families, _, _ = deck_profile(deck, is_ironclad)
    if not families:
        return "铁甲混搭" if is_ironclad else "混搭万金油"
    top_fam, top_cnt = families.most_common(1)[0]
    second_cnt = families.most_common(2)[1][1] if len(families) > 1 else 0
    if top_cnt < 3 or (second_cnt >= 3 and top_cnt - second_cnt <= 1):
        return "铁甲混搭" if is_ironclad else "混搭万金油"
    labels = {
        "soul": "蓄魂流", "switch": "熄燃流", "bike": "驰轮车流", "blood": "自残流",
        "str": "力量战", "blk": "防战",
    }
    return labels.get(top_fam, "混搭万金油")


def score_card_offer(card_name, deck, act, floor_idx, hp_ratio, is_ironclad=False, empirical_lifts=None):
    """Score a card offer using purely structural deck needs + synergy + optional Pass-1 empirical lift."""
    meta = IRONCLAD_META if is_ironclad else MAVUIKA_META
    d = ALL[card_name]
    fam, roles = meta.get(card_name, ("generic", ()))
    families, deck_roles, counts = deck_profile(deck, is_ironclad)
    deck_size = len(deck)
    score = 0.0

    # 1. Base role needs by Act — take MAX primary role + small 0.25x secondary bonus
    #    to eliminate multi-tag score inflation!
    role_scores = []
    if act == 1:
        if "dmg" in roles or "aoe" in roles:
            need = max(0.0, 5 - deck_roles["dmg"] - deck_roles["aoe"])
            role_scores.append(2.4 + 0.50 * need)
        if "blk" in roles:
            need = max(0.0, 4 - deck_roles["blk"])
            role_scores.append(2.0 + 0.45 * need)
        if "draw" in roles or "energy" in roles:
            role_scores.append(2.0)
        if "scaling" in roles:
            role_scores.append(2.2 if floor_idx >= 3 else 1.2)
        if "ns_gen" in roles or "fuel_gen" in roles:
            role_scores.append(1.8)
    elif act == 2:
        if "scaling" in roles:
            role_scores.append(2.8)
        if "blk" in roles:
            need = max(0.0, 6 - deck_roles["blk"])
            role_scores.append(2.2 + 0.35 * need)
        if "draw" in roles or "energy" in roles:
            role_scores.append(2.5)
        if "aoe" in roles:
            role_scores.append(1.9)
        if "dmg" in roles:
            role_scores.append(1.6)
        if "ns_gen" in roles or "fuel_gen" in roles:
            role_scores.append(1.8)
    else:  # Act 3
        if "scaling" in roles:
            role_scores.append(2.6)
        if "draw" in roles or "energy" in roles:
            role_scores.append(2.7)
        if "blk" in roles:
            role_scores.append(2.4)
        if "dmg" in roles or "aoe" in roles:
            role_scores.append(1.5)
    if role_scores:
        role_scores.sort(reverse=True)
        score += role_scores[0] + 0.25 * sum(role_scores[1:])

    if card_name == "FlamestriderCharge" and not deck_roles["fuel_gen"]:
        score -= 0.7  # Still deals 16 damage without fuel.
    if "heal" in roles:
        score += 2.2 if hp_ratio < 0.65 else 0.9
    if hp_ratio < 0.55 and "blk" in roles:
        score += 1.0
    if d.cost >= 3 and act == 1 and floor_idx <= 4:
        score -= 1.0  # 3-cost slows early Act 1 on 3 energy

    # Condition-gated cards MUST check their prerequisites so decks don't draft dead bricks!
    if card_name == "ObsidianPulse" and deck_roles["hp_loss"] < 2:
        score -= 3.5
    bike_targets = sum(count for name, count in counts.items() if "bike" in ALL[name].flags)
    if card_name == "Drift":
        # Discount and burst are separate uses. Count actual keyword targets.
        score += min(2, bike_targets) * 0.75
        score += min(2, deck_roles["ns_gen"]) * 0.35
    if card_name in ("WhoDaresStop", "FullThrottle") and bike_targets < 2:
        score -= 2.2
    if card_name == "BurnOut" and deck_roles["hp_loss"] < 1:
        score -= 1.8
    if card_name == "BodySlam" and deck_roles["blk"] < 3:
        score -= 2.0
    if card_name == "Rupture" and deck_roles["hp_loss"] < 1:
        score -= 2.5

    # 2. Archetype & loop-completion synergy
    if fam != "generic":
        same = families[fam]
        total_non_gen = sum(families.values())
        if same >= 1:
            score += min(3.2, 0.75 * same)
        elif total_non_gen >= 4:
            score -= 0.7  # Don't dilute an already committed archetype

    if not is_ironclad:
        # Loop-half completion bonuses
        if "extinguish" in roles and deck_roles["ns_gen"] >= 3 and deck_roles["extinguish"] < 3:
            score += 1.5
        if "ns_gen" in roles and deck_roles["extinguish"] >= 2 and deck_roles["ns_gen"] < 4:
            score += 1.4
        if "bike" in d.flags and families["bike"] >= 2:
            score += 1.2
        if card_name in ("FlamestriderCharge", "Overload", "MotorViolence") and deck_roles["fuel_gen"] >= 2:
            score += 1.6
        if "hp_loss" in roles and (counts["BurningHeart"] or counts["NightLordPact"] or counts["ScorchedEarth"]):
            score += 1.5
        if card_name in ("BurningHeart", "NightLordPact", "ScorchedEarth") and deck_roles["hp_loss"] >= 2:
            score += 1.8
        if card_name == "BlazingReckoning" and act >= 2:
            score += 1.5
        if card_name == "StrongestName" and act == 1:
            score += 1.4
        elif card_name == "StrongestName" and act == 3:
            score -= 1.8  # Too late in Act 3 to farm permanent Strength
        if card_name == "ShatterDespair":
            score -= 1.5  # High-risk gamble card

    # 3. Diminishing returns on duplicates
    owned = counts[card_name]
    if owned > 0:
        if d.kind == "P" or card_name in ("NightLordsEdict", "CrucibleOfLife", "ResurrectionPoem",
                                          "HeroesPilgrimage", "StrongestName", "Barricade", "DemonForm"):
            score -= 2.8 * owned
        else:
            score -= 1.1 * owned

    # 4. Empirical winrate/progress lift from Pass 1 (only active in Pass 2)
    if empirical_lifts and card_name in empirical_lifts:
        score += empirical_lifts[card_name]

    return score


def choose_draft(options, deck, act, floor_idx, hp_ratio, rng, is_ironclad=False,
                 empirical_lifts=None, temperature=0.7, first_offers=None):
    """Choose one of the offered cards or None (Skip) via softmax over structural + empirical utility."""
    deck_size = len(deck)
    # Dynamic skip threshold rises as deck gets thicker (human deck-thinning discipline)
    skip_score = 1.6 + max(0, deck_size - 13) * 0.28 + (0.6 if act == 3 else 0.0)
    scored = [(None, skip_score)]
    for cname in options:
        sc = score_card_offer(cname, deck, act, floor_idx, hp_ratio, is_ironclad, empirical_lifts)
        scored.append((cname, sc))
    if temperature <= 0.05:
        return max(scored, key=lambda x: x[1])[0]
    m = max(x[1] for x in scored)
    weights = [math.exp((x[1] - m) / temperature) for x in scored]
    total = sum(weights)
    r = rng.random() * total
    acc = 0.0
    choice = scored[-1][0]
    for (candidate, _), w in zip(scored, weights):
        acc += w
        if r <= acc:
            choice = candidate
            break
    if first_offers is not None:
        for (card, _), weight in zip(scored[1:], weights[1:]):
            first_offers.setdefault(card, (floor_idx, card == choice, weight / total))
    return choice


def choose_upgrade(deck, is_ironclad=False, empirical_lifts=None):
    """Pick the best unupgraded card in deck to Smith at a campfire."""
    candidates = [i for i, spec in enumerate(deck) if not spec.endswith("+")]
    if not candidates:
        return None
    best_idx = None
    best_val = -1e9
    for i in candidates:
        base = deck[i]
        d = ALL[base]
        val = 0.0
        if d.upgraded_cost < d.cost:
            val += 4.5  # Cost-reduction upgrades are top priority
        if base in ("SunfallSlash", "BurningHeart", "FullThrottle", "FlameBlossom",
                    "EmberGathering", "BlazingSun", "FlamestriderRush", "Dragonheart",
                    "MoltenFlame", "NightWarden", "UndyingEmbers", "DeathsThreshold",
                    "Scarred", "Bludgeon", "Inflame", "DemonForm", "Bash", "PommelStrike"):
            val += 3.5
        if d.rarity == "Rare":
            val += 2.0
        elif d.rarity == "Uncommon":
            val += 1.2
        elif d.rarity == "Basic":
            val -= 2.5 if base in ("StrikeMavuika", "DefendMavuika", "StrikeIronclad", "DefendIronclad") else 0.0
        if empirical_lifts and base in empirical_lifts:
            val += 0.4 * empirical_lifts[base]
        if val > best_val:
            best_val = val
            best_idx = i
    return best_idx


def choose_remove(deck, is_ironclad=False):
    """Remove basic Strike first (or Defend if strikes are low) at a shop."""
    strike = "StrikeIronclad" if is_ironclad else "StrikeMavuika"
    defend = "DefendIronclad" if is_ironclad else "DefendMavuika"
    strikes = [i for i, s in enumerate(deck) if s == strike]
    defends = [i for i, s in enumerate(deck) if s == defend]
    if len(strikes) >= 2:
        return strikes[0]
    if defends:
        return defends[0]
    if strikes:
        return strikes[0]
    return None
