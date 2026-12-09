"""Public-information turn planner. See RESULTS_MVP for the scoring units."""
from engine import ALL

WIDTH = 8
# Utility in damage-equivalent points per effective stack, scaled by fight horizon.
POWER_VALUE = {
    "BlazeAmbition": 8, "LeyLineCommunion": 15, "PyroArchonForm": 19,
    "NightLordsEdict": 15, "NightWarden": 8, "UndyingEmbers": 1.1,
    "SacredFlameArena": 2, "NameOfHumanity": 11, "MoltenFlame": 7,
    "tome": 5, "tome_plus": 6, "SpeedUp": 12, "Dragonheart": 12,
    "EndlessTrack": 1.8, "NightLordPact": 1.6, "ScorchedEarth": 10,
    "BurningHeart": 2.8, "CrucibleOfLife": 15, "ResurrectionPoem": 18,
    "DemonForm": 12, "SelfImmolation": 5, "Rupture": 5,
    "NatlanOath": 7, "ning_norm": 4, "ning_plus": 5, "Kiongozi": 10,
    "AshesToFlame": 12, "HeroesPilgrimage": 16,
    "Metallicize": 3.5, "FeelNoPain": 3.0, "Barricade": 14,
}
# Relaxed damage ceilings for the public hand: ignore costs/block/weak and
# allow every visible attack to enjoy the strongest possible buffs. Only use
# the shortcuts in the audited card domains below; other hands use full DFS.
BIKE_DOMAIN = frozenset("""StrikeMavuika DefendMavuika Liberation FateWeaverStrike
CrouchGuard GatheringSpark EngineRoar FlamestriderRush Drift TailFlame
AncientNameRelease Overload Accelerate FullThrottle SpeedUp Dragonheart
FlamestriderCharge MotorViolence EndlessTrack Phlogiston Burn Dazed Wither Unknown""".split())
BIKE_POWERS = {"SpeedUp", "Dragonheart", "EndlessTrack", "GatheringSpark"}

SOUL_DOMAIN = frozenset("""StrikeMavuika DefendMavuika Liberation FateWeaverStrike
SideSlash BladeWard PhlogistonCondense GodNameRelease NightsoulWard BlazeAmbition BurningSky
LeyLineCommunion SunfallSlash PyroArchonForm NightLordsEdict BlazingSun FlameBlossom
CrouchGuard GatheringSpark EmberGathering SacredFlameArena UndyingEmbers NightWarden
NightsoulForging ObsidianTome NameOfHumanity MoltenFlame PrairieFire RekindledFlame
SoulBurst Phlogiston Unknown Dazed Burn Wither""".split())
SOUL_POWERS = {n for n in SOUL_DOMAIN if ALL[n].kind == "P"} | {
    "ambition_gains", "exit_block", "GatheringSpark", "tome", "tome_plus"}


def soul_damage_ceiling(s, visible):
    """One visible non-recalled card can change blessing at most once. A recalled
    Rekindled Flame itself cannot change blessing. Ignore energy and assume all
    moves receive 120 soul, Burning Heart of Fire, and maximum future Strength."""
    changes = len(visible) + 1  # includes natural decay
    molten = s.p.get("MoltenFlame", 0) + 2*sum(c.name=="MoltenFlame" for c in visible)
    strength = max(0, s.strength) + molten*changes
    hits = max(5, 1+s.entered+changes)  # covers Burning Sky, Soul Burst, God Name
    single = max(256 + strength, (26+strength)*hits)
    attacks = sum(ALL[c.name].kind in ("A","M") for c in visible)
    recalls = sum(c.name == "RekindledFlame" for pile in (s.hand,s.drawpile,s.discard)
                  for c in pile)
    embers = s.p.get("UndyingEmbers", 0) + 12*sum(c.name=="UndyingEmbers" for c in visible)
    return 3*(attacks*single + recalls*changes*(11+strength)) + changes*embers


def cannot_kill(s):
    if len(s.enemies) != 1 or s.enemies[0].name == "BygoneEffigy":
        return False
    enemy = s.enemies[0]
    if s.known_top:
        visible = s.hand + s.drawpile[-s.known_top:]
    else:
        visible = s.hand
    if (enemy.name == "Dummy" and not enemy.vulnerable and enemy.hp > 3000
            and s.p.keys() <= SOUL_POWERS and all(c.name in SOUL_DOMAIN for c in visible)):
        return soul_damage_ceiling(s, visible) < enemy.hp
    if any(c.name == "RekindledFlame" for pile in (s.drawpile, s.discard) for c in pile):
        return False
    if not (s.p.keys() <= BIKE_POWERS and all(c.name in BIKE_DOMAIN for c in visible)):
        # A 9999-HP dummy cannot die to normal single-hand self-harm combos:
        # even granting each of 60 plays the maximum HP-loss proc, plus all
        # visible attacks and damage equal to all HP available for Scorched Earth.
        if enemy.name != "Dummy" or enemy.hp < 4000:
            return False
        if not s.p.keys() <= BLOOD_POWERS or any(c.name not in BLOOD_DOMAIN for c in visible):
            return False
        strength = max(0, s.strength) + sum(6 for c in visible if c.name=="TemperedBody")
        burning = s.p.get("BurningHeart", 0) + sum(7 for c in visible if c.name=="BurningHeart")
        # Attack self-cost and Crucible can each trigger once per play.
        hooks = 2*(60-s.steps)*((burning+strength)*3 if burning else 0)
        direct = sum(2*(60+strength)*3 for c in visible if ALL[c.name].kind in ("A","M"))
        heals = sum(13 for c in visible if c.name in ("DeathsThreshold","Phlogiston"))
        hp_budget = s.self_loss + s.hp + heals + s.max_hp
        earth = s.p.get("ScorchedEarth", 0) + sum(2 for c in visible if c.name=="ScorchedEarth")
        return hooks + direct + hp_budget*earth < enemy.hp
    bike_cards = [c for c in visible if "bike" in ALL[c.name].flags]
    copies = max(0, s.p.get("Dragonheart", 0)-s.dragon_used)
    copies += sum(1+c.up for c in visible if c.name=="Dragonheart")
    bike_count = len(bike_cards) + copies
    ancient = s.ancient + sum(2+c.up for c in bike_cards if c.name=="AncientNameRelease")
    if any(c.name=="AncientNameRelease" for c in bike_cards):
        ancient += 3*copies
    strength = max(0, s.strength) + ancient*bike_count
    max_fuel = s.fuel + sum(c.name=="Phlogiston" for c in visible)
    if any(c.name=="Overload" for c in bike_cards):
        max_fuel += sum(c.name=="Phlogiston" for c in s.drawpile)
        max_fuel += (3*bike_count + 5*(s.p.get("EndlessTrack", 0)+5*bike_count))
    else:
        max_fuel += 2*bike_count  # hand generation + known Rush tops
    def base(c):
        v = {"StrikeMavuika": 10, "Liberation": 1, "FateWeaverStrike": 24,
             "FlamestriderRush": 13, "TailFlame": 26,
             "FlamestriderCharge": 20 + 8*max_fuel}.get(c.name, 0)
        if c.name == "FullThrottle":
            return (18+strength)*(1+s.bikes+bike_count)
        return v+strength if v else 0
    ceiling = sum(base(c) for c in visible)
    ceiling += copies*max((base(c) for c in bike_cards), default=0)
    # Maximum 80 soul in this domain. Burning relic is 2.2x; vulnerability 1.5x.
    return ceiling*22*(3 if enemy.vulnerable else 2) < enemy.hp*20


BLOOD_DOMAIN = frozenset("""StrikeMavuika DefendMavuika Liberation FateWeaverStrike
BurningStrike Scarred SoulBurn EmberSurvival BurnOut CompleteCombustion CrouchGuard
DeathsThreshold ObsidianPulse BurningHeart NightLordPact ScorchedEarth ScorchingSoul
CrucibleOfLife TemperedBody Phlogiston Burn Dazed Wither Unknown""".split())
BLOOD_POWERS = {"BurningHeart", "NightLordPact", "ScorchedEarth", "CrucibleOfLife"}


def incoming(s):
    amount = sum(2 if c.name == "Burn" else 3 + 3*c.up for c in s.hand
                 if c.name in ("Burn", "Wither"))
    for e in s.enemies:
        hit, count = e.attack(s.vulnerable)
        amount += hit*count
    return amount


def end_damage(s):
    return (s.self_loss*s.p.get("ScorchedEarth", 0)
            + (s.p.get("UndyingEmbers", 0) if 0 < s.ns <= 5 else 0))


def end_kills(s):
    dot = end_damage(s)
    if dot > 0 and all(e.hp == 0 or dot >= e.hp + e.block for e in s.enemies):
        return True
    if "BurningHeart" in s.p and any(c.name in ("Wither", "Burn") for c in s.hand):
        # A hand status can trigger Pact, then a powered Burning Heart hit.
        # Resolve that whole end step, including block and potential player death.
        probe = s.clone()
        probe.end_player()
        return probe.won
    return False


def score(s):
    if not s.hp:
        return -1e8
    if s.won or end_kills(s):
        earned = s.strongest_gain if s.turn <= s.strongest_limit else 0
        return 1e6 + 2*s.hp + 20*earned - 0.1*s.steps
    dot = end_damage(s)
    live = [e for e in s.enemies if e.hp]
    danger = max(0, incoming(s) - s.block)
    effective_hp = s.hp - danger
    revive = "ResurrectionPoem" in s.p
    if (s.self_loss > s.guard_start_loss and not (s.guard_poem or revive)
            and s.hp < (s.max_hp*18+99)//100
            and not (s.guard_pass_hp <= 0 < effective_hp)):
        # A lethal path may cross this reserve; never end a voluntary
        # nonlethal HP trade here. Emergency block can still avert certain death.
        return -1e7 + effective_hp
    sand = s.enemies[0].sandpit
    sand_risk = {1: 1000, 2: 14, 3: 4}.get(sand, 0)
    health = -sand_risk + 2.0*s.hp - 2.15*danger - (0 if revive else 4*max(0, 22-effective_hp))
    if effective_hp <= 0 and not revive:
        health -= 500
    remaining = sum(max(0, e.hp - max(0, dot-e.block)) for e in live)
    # Weight future setup by how much combat remains. Dummy time is finite.
    if s.arena.startswith("dummy"):
        horizon = min(1.5, (int(s.arena.split("_")[1][:-1])-s.turn)*0.55)
    else:
        horizon = min(1.6, remaining/55)
    future = sum(POWER_VALUE.get(k, 0)*v for k, v in s.p.items() if k in POWER_VALUE)
    future += s.remainder*s.p.get("LeyLineCommunion", 0)*0.24
    future += 1.4*s.p.get("GatheringSpark", 0)
    future += 3.4*(s.strength-s.temp_strength) + 2.8*s.dex + 0.30*max(0, s.ns-5)
    future += 0.8*sum(c.name == "Phlogiston" for c in s.drawpile)
    future += 0.65*sum(c.name == "Phlogiston" for c in s.discard)
    future += 2.2*s.next_turn_draw + 0.75*s.next_turn_block
    if s.strongest_limit and s.turn <= s.strongest_limit and remaining <= 130:
        future += 28.0
    if s.extra_turn_pending:
        # Only worth taking the lethal extra-turn gamble if enemies are low or player faces lethal now.
        if remaining <= 120 or (effective_hp <= 0 and not revive):
            future += 30.0
        else:
            future -= 400.0
    future -= sum(c.name in ("Dazed", "Burn", "Wither", "Wound") for c in s.drawpile)*0.45
    # Concentrate on the first removal in group encounters; value debuffs only
    # while the target lives. An unknown draw has option value if energy remains.
    focus = -0.28*min(e.hp for e in live) if len(live) > 1 else 0
    options = sum(c.name == "Unknown" for c in s.hand)
    draw_value = options*(0.35 + min(3, s.energy)*1.7)
    retained = sum(c.name == "Drift" and c.up for c in s.hand)
    future += min(retained, 2) * 1.4
    discount = 0
    if s.drift:
        discount = max((s.cost(c, before_drift=True) - s.cost(c) for c in s.hand), default=0)
    debuffs = sum(min(2, e.vulnerable)*2.3 + min(2, e.weak)*1.4 + (16 if e.stunned else 0) for e in live)
    retaliation = sum(min(e.hp, s.thorns*e.attack()[1]) for e in live)
    # Once the effigy wakes its fixed 23-damage clock rewards racing it.
    race = 1.85 if s.arena == "act1_elite" else 1
    return (health - race*remaining + retaliation - 9*len(live)
            + focus + future*horizon + draw_value + debuffs + s.energy*0.16
            + discount*0.65 - s.steps*0.08)


def actions(s, exact=False):
    if s.truncated or s.won or not s.hp or s.steps >= 60:
        return
    seen = set()
    for i, c in enumerate(s.hand):
        if c in seen or not s.legal(c):
            continue
        seen.add(c)
        # In a full hand even an unneeded block card may free a slot for a
        # generated card. Include it in the search; terminal scoring charges
        # for both energy and actions, so gratuitous block cannot win a tie.
        if c.name == "AllFlameArmament" and s.energy == 0 and not c.up:
            continue
        if c.name == "Whirlwind" and s.energy == 0:
            continue
        if c.name == "StrongestName" and (s.turn > 2 + c.up or s.strongest_limit >= 2 + c.up):
            continue
        if c.name == "ShatterDespair" and (s.extra_turn_granted or s.extra_turn_pending):
            continue
        if c.name == "EmberSurvival" and s.block >= incoming(s) and not (
            {"BurningHeart", "ScorchedEarth", "NightLordPact", "Rupture"} & s.p.keys()
            or any(x.name in ("ObsidianPulse", "BurnOut", "DeathbedBlaze", "DeathsThreshold")
                   for x in s.hand) or any(e.name == "BygoneEffigy" for e in s.enemies)
        ):
            continue
        if ALL[c.name].kind == "A" or "aimed" in ALL[c.name].flags:
            for target, e in enumerate(s.enemies):
                if e.hp:
                    yield i, c, target
        else:
            yield i, c, 0


def signature(s):
    # Include quantities affecting future draws, hooks, cost, legality and score.
    return (tuple(sorted(s.hand)), tuple(s.drawpile), tuple(sorted(s.discard)), s.known_top,
            tuple(s.p.items()), tuple(tuple(vars(e).values()) for e in s.enemies),
            s.hp, s.block, s.energy, s.strength, s.temp_strength, s.dex, s.ns, s.remainder,
            s.entered, s.ignited, s.extinguished, s.losses, s.turn_losses, s.self_loss,
            s.ancient, s.motor, s.bikes, s.fuel, s.drift, s.speed_used, s.dragon_used,
            s.thorns, s.no_draw, s.steps, s.random_choices, s.attacks_played,
            s.next_turn_draw, s.next_turn_block, s.strongest_limit, s.extra_turn_pending,
            s.max_hp, s.gross_loss, s.gained, frozenset(s.pilgrim_witnessed),
            frozenset(s.pilgrim_granted), s.pilgrim_united)


def exact_finish(s, path, visited):
    """Resolve unexpanded beam branches by DFS for a visible win; no node budget.
    Unknown draws are unplayable. Do not claim a particular random target/discount
    as a guaranteed kill. Live play replans whenever information is revealed.
    """
    if s.won or end_kills(s):
        return path if s.hp else None
    if cannot_kill(s):
        return None
    key = signature(s)
    if key in visited:
        return None
    visited.add(key)
    for i, c, t in actions(s, exact=True):
        child = s.clone()
        child.play_from(child.hand, i, t)
        if not child.hp or child.random_choices != s.random_choices:
            continue
        result = exact_finish(child, path + ((c, t),), visited)
        if result is not None:
            return result
    return None


def plan(live, width=None):
    if width is None:
        width = WIDTH
    root = live.clone()
    root.imagined = True
    root.guard_start_loss = root.self_loss
    root.guard_pass_hp = root.hp - max(0, incoming(root)-root.block)
    root.guard_poem = "ResurrectionPoem" in root.p
    # Discard hidden order. Known Rush top cards retain their order.
    boundary = len(root.drawpile) - root.known_top
    root.drawpile[:boundary] = sorted(root.drawpile[:boundary])
    best, best_path = score(root), ()
    challenge = any(c.name == "StrongestName" and root.turn <= 2 + c.up and root.legal(c) for c in root.hand)
    if root.won or (end_kills(root) and not challenge):
        return ()
    frontier = [(best, (), root)]
    deferred = []
    speculative_win = ()
    while frontier:
        children = []
        seen = set()
        for _, path, state in frontier:
            for i, c, target in actions(state):
                child = state.clone()
                child.play_from(child.hand, i, target)
                if not child.hp:
                    continue
                value = score(child)
                sequence = path + ((c, target),)
                if (child.won or end_kills(child)) and child.random_choices != root.random_choices:
                    if not speculative_win:
                        speculative_win = sequence
                    continue
                if value > best:
                    best, best_path = value, sequence
                if child.won or (end_kills(child) and not challenge):
                    continue
                key = signature(child)
                if key not in seen:
                    seen.add(key)
                    children.append((value, sequence, child))
        if best >= 1e6 and not challenge:
            return best_path
        if len(children) > width:
            children.sort(key=lambda node: node[0], reverse=True)
            deferred.extend(children[width:])
            children = children[:width]
        frontier = children
    # Full-width proof for the visible-hand abstraction. States discarded by
    # beam ranking are revisited with exact mechanics until a lethal is found.
    if best >= 1e6:
        return best_path
    if not deferred or cannot_kill(root):
        return speculative_win or best_path
    visited = set()
    for _, path, state in reversed(deferred):
        if state.random_choices != root.random_choices:
            continue
        result = exact_finish(state, path, visited)
        if result is not None:
            return result
    return speculative_win or best_path


def take_turn(s, log=None):
    while s.hp and not s.won:
        if s.steps >= 60:
            # Only flag if another beneficial action would actually be attempted.
            probe = s.clone()
            probe.steps = 0
            if plan(probe):
                s.loop_alert = s.truncated = True
            break
        sequence = plan(s)
        if not sequence:
            break
        for c, target in sequence:
            if s.truncated or not s.hp or s.won:
                return
            aimed = ALL[c.name].kind == "A" or "aimed" in ALL[c.name].flags
            if c not in s.hand or not s.legal(c) or (aimed and not s.enemies[target].hp):
                break  # An observed outcome invalidated the remaining public line.
            i = s.hand.index(c)
            before = s.reveals
            cost = s.cost(c)
            old_hp, old_ns, old_damage, old_fuel = s.hp, s.ns, s.damage, s.fuel
            s.play_from(s.hand, i, target)
            if log is not None:
                aim = f"→{target+1}号" if ALL[c.name].kind == "A" and len(s.enemies)>1 else ""
                extra = f"，燃素×{s.fuel-old_fuel}" if s.fuel-old_fuel > 1 else ""
                log.append(f"{c.label}{aim}〔{cost}费，伤{s.damage-old_damage}，"
                           f"魂{old_ns}→{s.ns}，血{s.hp-old_hp:+}，挡{s.block}{extra}〕")
            if s.reveals != before or s.steps >= 60:
                break
        else:
            # Best terminal evaluation already compared with every continuation.
            break

