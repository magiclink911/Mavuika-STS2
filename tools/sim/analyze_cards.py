"""Per-card telemetry (damage/block/resource/brick rate) and Leave-One-Out impact analyzer."""
import argparse
import os
import sys
import time
from collections import defaultdict
from multiprocessing import Pool
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))

import cards_ironclad
import cards_mavuika
from bot import take_turn
from decks import DECKS
from engine import ALL, STATUS_NAMES, Card, Combat

BASIC_NAMES = {"StrikeMavuika", "DefendMavuika", "Liberation", "FateWeaverStrike",
               "StrikeIronclad", "DefendIronclad", "Bash"}


def _zero_card_stat():
    return {
        "plays": 0,
        "seen": 0,          # appearances in hand (start-of-turn + drawn/generated)
        "energy_spent": 0,
        "energy_saved": 0,
        "direct_dmg": 0,    # damage dealt directly by card resolution (excluding passive powers)
        "passive_dmg": 0,   # damage dealt by this power's passive triggers
        "block": 0,         # direct + passive block attributed to this card/power
        "energy_gain": 0,   # energy generated directly or passively
        "draw_gain": 0,     # cards drawn directly or passively
        "ns_gain": 0,       # effective Nightsoul gained (or extra NS from Edict 2x)
        "self_hp_loss": 0,  # self-inflicted HP lost
        "heal": 0,          # HP healed
        "str_gain": 0,      # permanent Strength gained
        "temp_str_gain": 0, # temporary Strength gained
        "fuel_gen": 0,      # Phlogiston tokens generated
        "copies_gen": 0,    # Dragonheart copies generated
    }


class TrackedCombat(Combat):
    """Non-invasive instrumentation subclass; never changes RNG or game state."""

    def __init__(self, *args, **kwargs):
        self.reckoning_bases = []
        self.stats = defaultdict(_zero_card_stat)
        self._credited = defaultdict(int)
        self._active_card = None
        self._passive_stack = []
        super().__init__(*args, **kwargs)

    def _rec(self, name, key, delta):
        if delta:
            self.stats[name][key] += delta
            self._credited[key] += delta

    def _attr_owner(self):
        return self._passive_stack[-1] if self._passive_stack else self._active_card

    def clone(self):
        # Search tree uses base Combat (no tracking overhead or contamination)
        other = Combat.clone(self)
        return other

    def start(self):
        for c in self.hand:
            self._rec(c.name, "seen", 1)
        self.turn += 1
        self.reset_turn()
        if self.turn == 1 and "Lantern" in self.relics:
            self.energy += 1
        extra_draw = self.next_turn_draw
        self.next_turn_draw = 0
        self._passive_stack.append("__turn_draw__")
        self.draw(self.normal_draw_count())
        self._passive_stack.pop()
        if extra_draw:
            self._passive_stack.append("FireWall")
            self.draw(extra_draw)
            self._passive_stack.pop()
        for n in tuple(self.p):
            a = self.p.get(n, 0)
            if n == "BlazeAmbition":
                self._passive_stack.append("BlazeAmbition")
                for fallback in self.p["ambition_gains"]:
                    if self.ns > 0:
                        if self.can_pay(5):
                            self.spend(5)
                            self.energy += 1
                            self._rec("BlazeAmbition", "energy_gain", 1)
                    else:
                        self.gain(fallback)
                self._passive_stack.pop()
            elif n == "UndyingEmbers" and not self.ns:
                self._passive_stack.append("UndyingEmbers")
                self.gain(5)
                self._passive_stack.pop()
            elif n == "PyroArchonForm":
                self._passive_stack.append("PyroArchonForm")
                self.gain(10 * a)
                blk0 = self.block
                self.guard(5 * a)
                self._rec("PyroArchonForm", "block", self.block - blk0)
                self.strength += a
                self._rec("PyroArchonForm", "str_gain", a)
                self._passive_stack.pop()
            elif n == "SelfImmolation":
                self._passive_stack.append("SelfImmolation")
                self.lose(self.p["immolation_loss"])
                self.energy += a
                self._rec("SelfImmolation", "energy_gain", a)
                self._passive_stack.pop()
            elif n == "DemonForm":
                self.strength += a
                self._rec("DemonForm", "str_gain", a)
            elif n == "NatlanOath":
                self._passive_stack.append("NatlanOath")
                if self.can_pay(5):
                    self.spend(5)
                    self.strength += a
                    self._rec("NatlanOath", "str_gain", a)
                self._passive_stack.pop()
            elif n == "ning_norm":
                self._passive_stack.append("NingningXiuxiu")
                self.add_fuel(a, 0)
                self._passive_stack.pop()
            elif n == "ning_plus":
                self._passive_stack.append("NingningXiuxiu")
                self.add_fuel(a, 1)
                self._passive_stack.pop()
            elif n == "Kiongozi":
                self._passive_stack.append("Kiongozi")
                self.draw(a)
                for _ in range(a):
                    statuses = [(pile, i) for pile in (self.hand, self.drawpile, self.discard)
                                for i, c in enumerate(pile) if c.name in STATUS_NAMES]
                    if not statuses:
                        break
                    pile, idx = statuses[0] if self.imagined else self.rng.choice(statuses)
                    if pile is self.drawpile and idx >= len(pile) - self.known_top:
                        self.known_top -= 1
                    self.exhaust.append(pile.pop(idx))
                    self.energy += 1
                    self._rec("Kiongozi", "energy_gain", 1)
                self._passive_stack.pop()
            elif n == "AshesToFlame":
                self._passive_stack.append("AshesToFlame")
                for _ in range(a):
                    if not self.hp or self.won:
                        break
                    attacks = [i for i, c in enumerate(self.discard) if ALL[c.name].kind in ("A", "M")]
                    if not attacks:
                        break
                    idx = attacks[0] if self.imagined else self.rng.choice(attacks)
                    alive = [j for j, e in enumerate(self.enemies) if e.hp]
                    if not alive:
                        break
                    tgt = alive[0] if self.imagined else self.rng.choice(alive)
                    self.play_from(self.discard, idx, target=tgt, auto=True)
                self._passive_stack.pop()
            elif n == "HeroesPilgrimage":
                avail = [t for t in cards_mavuika.TRIBES
                         if t not in self.pilgrim_witnessed and t not in self.pilgrim_granted]
                if avail:
                    picked = avail[0] if self.imagined else self.rng.choice(avail)
                    self.pilgrim_granted.add(picked)
                    self.to_hand(Card(picked))
                    self._rec("HeroesPilgrimage", "copies_gen", 1)


    def to_hand(self, c):
        before = len(self.hand)
        super().to_hand(c)
        if len(self.hand) > before:
            self._rec(c.name, "seen", 1)

    def add_fuel(self, count, up=0, where="random"):
        owner = self._attr_owner()
        if owner and count > 0 and not owner.startswith("__"):
            self._rec(owner, "fuel_gen", count)
        super().add_fuel(count, up, where)

    def draw(self, count):
        if self.no_draw:
            return
        owner = self._attr_owner()
        for _ in range(count):
            if len(self.hand) >= 10:
                break
            if not self.drawpile:
                if not self.discard:
                    break
                self.drawpile, self.discard = self.discard, []
                if not self.imagined:
                    self.rng.shuffle(self.drawpile)
                et = self.p.get("EndlessTrack", 0)
                if et:
                    self._passive_stack.append("EndlessTrack")
                    self.add_fuel(et)
                    self._passive_stack.pop()
            c = self.drawpile.pop()
            if self.known_top:
                self.known_top -= 1
            else:
                self.reveals += 1
            self.hand.append(c)
            self._rec(c.name, "seen", 1)
            if owner and not owner.startswith("__"):
                self._rec(owner, "draw_gain", 1)

    def transition(self, entered):
        if entered:
            self.entered += 1
            self.ignited = True
        else:
            self.exited += 1
            self.extinguished = True
        for pile in self.piles():
            for i, c in enumerate(pile):
                if c.name == "FlameBlossom":
                    pile[i] = c._replace(temporary=0)
        humanity = self.p.get("NameOfHumanity", 0)
        if entered:
            if humanity:
                self._passive_stack.append("NameOfHumanity")
                self.draw(humanity)
                self._passive_stack.pop()
        else:
            if humanity:
                self.energy += humanity
                self._rec("NameOfHumanity", "energy_gain", humanity)
            if "UndyingEmbers" in self.p:
                self._passive_stack.append("UndyingEmbers")
                self.area(self.p["UndyingEmbers"], False)
                self._passive_stack.pop()
        molten = self.p.get("MoltenFlame", 0)
        if molten:
            self.strength += molten
            self._rec("MoltenFlame", "str_gain", molten)
        if not entered:
            eb = self.p.get("exit_block", 0)
            if eb:
                self.block += eb
                self._rec("NightWarden", "block", eb)
            t0 = self.p.get("tome", 0)
            t1 = self.p.get("tome_plus", 0)
            if t0 or t1:
                self._passive_stack.append("ObsidianTome")
                if t0:
                    self.add_fuel(t0)
                if t1:
                    self.add_fuel(t1, 1)
                self._passive_stack.pop()
        spark = self.p.pop("GatheringSpark", 0)
        if spark:
            self.energy += spark
            self._rec("GatheringSpark", "energy_gain", spark)
        if entered:
            for pile in (self.drawpile, self.discard):
                for i in reversed(range(len(pile))):
                    if len(self.hand) < 10 and pile[i].name == "RekindledFlame":
                        if pile is self.drawpile and i >= len(pile) - self.known_top:
                            self.known_top -= 1
                        self.hand.append(pile.pop(i)._replace(temporary=0))
                        self._rec("RekindledFlame", "seen", 1)

    def gain(self, amount):
        before = self.ns
        edict = "NightLordsEdict" in self.p
        cap = 120 if edict else 80
        raw_add = amount * (1 + edict)
        self.ns = min(cap, before + raw_add)
        gained = self.ns - before
        self.gained += gained
        owner = self._attr_owner()
        if gained:
            if edict:
                base_gained = min(cap, before + amount) - before
                extra = gained - base_gained
                if owner and not owner.startswith("__"):
                    self._rec(owner, "ns_gain", base_gained)
                self._rec("NightLordsEdict", "ns_gain", extra)
            else:
                if owner and not owner.startswith("__"):
                    self._rec(owner, "ns_gain", gained)
        nw = self.p.get("NightWarden", 0)
        if nw:
            self.block += nw
            self._rec("NightWarden", "block", nw)
        if gained and "LeyLineCommunion" in self.p:
            cycles, self.remainder = divmod(self.remainder + gained, 30)
            if cycles:
                reward = cycles * 2 * self.p["LeyLineCommunion"]
                self.energy += reward
                self._rec("LeyLineCommunion", "energy_gain", reward)
                self._passive_stack.append("LeyLineCommunion")
                self.draw(reward)
                self._passive_stack.pop()
        if not before and self.ns:
            self.transition(True)

    def spend(self, amount):
        paid = min(amount, self.ns)
        if paid:
            self.ns -= paid
            nw = self.p.get("NightWarden", 0)
            if nw:
                self.block += nw
                self._rec("NightWarden", "block", nw)
            if self.ns == 0:
                self.transition(False)
        return paid

    def damage_enemy(self, enemy, amount, powered):
        before = self.damage
        super().damage_enemy(enemy, amount, powered)
        dealt = self.damage - before
        if dealt:
            if self._passive_stack and not self._passive_stack[-1].startswith("__"):
                self._rec(self._passive_stack[-1], "passive_dmg", dealt)
            elif self._active_card:
                self._rec(self._active_card, "direct_dmg", dealt)

    def heal(self, amount):
        before = self.hp
        super().heal(amount)
        healed = self.hp - before
        owner = self._attr_owner()
        if healed and owner and not owner.startswith("__"):
            self._rec(owner, "heal", healed)

    def lose(self, amount, source="self"):
        lost = min(self.hp, amount)
        if not lost:
            return
        self.hp -= lost
        self.losses += 1
        self.turn_losses += 1
        self.gross_loss += lost
        if source == "self":
            self.self_loss += lost
            owner = self._attr_owner()
            if owner and not owner.startswith("__"):
                self._rec(owner, "self_hp_loss", lost)
        if not self.hp:
            if self.p.pop("ResurrectionPoem", 0):
                self.hp = (self.max_hp + 2) // 3
                self._rec("ResurrectionPoem", "heal", self.hp)
            else:
                self.suicide = source == "self"
                return
        if source == "self" and self.rupture_pending is not None:
            self.rupture_pending += self.p.get("Rupture", 0)
        elif source in ("self", "status"):
            rup = self.p.get("Rupture", 0)
            if rup:
                self.strength += rup
                self._rec("Rupture", "str_gain", rup)
        if "NightLordPact" in self.p:
            self._passive_stack.append("NightLordPact")
            self.gain(self.p["NightLordPact"])
            self._passive_stack.pop()
        if "BurningHeart" in self.p:
            self._passive_stack.append("BurningHeart")
            self.area(self.p["BurningHeart"], card_source=False)
            self._passive_stack.pop()

    def bike_finished(self, c):
        self.drift = 0
        options = [(self.cost(x), i) for i, x in enumerate(self.hand)
                   if "bike" in ALL[x.name].flags and self.cost(x) > 0]
        if options:
            highest = max(options)[0]
            tied = [i for cost, i in options if cost == highest]
            if len(tied) > 1 and len({self.hand[i] for i in tied}) > 1:
                self.reveals += 1
                self.random_choices += 1
            i = tied[0] if self.imagined or len(tied) == 1 else self.rng.choice(tied)
            self.hand[i] = self.hand[i]._replace(temporary=highest - 1)
        if c.name != "SpeedUp" and self.speed_used < self.p.get("SpeedUp", 0):
            self.speed_used += 1
            self.energy += 1
            self._rec("SpeedUp", "energy_gain", 1)
        if self.dragon_used < self.p.get("Dragonheart", 0):
            self.dragon_used += 1
            self._rec("Dragonheart", "copies_gen", 1)
            self.to_hand(c._replace(temporary=0))
        if c.name != "AncientNameRelease" and self.ancient:
            self.strength += self.ancient
            self.temp_strength += self.ancient
            self._rec("AncientNameRelease", "temp_str_gain", self.ancient)
        self.bikes += 1

    def play_from(self, pile, index, target=0, auto=False):
        if self.truncated or not self.hp or self.won:
            return
        if self.steps >= 60:
            self.loop_alert = self.truncated = True
            return
        c = pile[index]
        if auto and (c.name == "NightsoulForging" and not self.can_pay(5)
                     or c.name == "ObsidianPulse" and not self.turn_losses):
            return
        if not auto and not self.legal(c):
            raise ValueError(f"非法出牌 {c}")
        if pile is self.drawpile and index >= len(pile) - self.known_top:
            self.known_top -= 1
        pile.pop(index)
        d = ALL[c.name]
        is_x = "xcost" in d.flags
        x_val = self.energy if is_x else 0
        hp_cost = self.cost(c, prezero=True) if (
            not auto and not is_x and d.kind in ("A", "M") and "CrucibleOfLife" in self.p) else 0
        if c.name == "BlazingReckoning":
            self.reckoning_bases.append((self.run_hp_lost + self.gross_loss) // 2)
        if not auto and "bike" in d.flags:
            self._rec("Drift", "energy_saved", self.cost(c, before_drift=True) - self.cost(c))
        cost_paid = 0 if auto else (x_val if is_x else self.cost(c))
        if not auto:
            if is_x:
                self.energy = 0
            else:
                self.energy -= cost_paid
        self.steps += 1
        self._rec(c.name, "plays", 1)
        self._rec(c.name, "energy_spent", cost_paid)

        prev_active = self._active_card
        self._active_card = c.name
        passive, self._passive_stack = self._passive_stack, []
        previous, self.snapshot = self.snapshot, self.ns

        # Snapshot pre-resolve metrics for direct card attribution
        blk0 = self.block
        ntb0 = self.next_turn_block
        en0 = self.energy
        str0 = self.strength
        tstr0 = self.temp_strength
        credit0 = self._credited.copy()
        hand0 = len(self.hand)
        fuel_discards = sum(card.name == "Phlogiston" for card in self.discard) if c.name == "NightbreakFlame" else 0

        module = cards_ironclad if c.name in cards_ironclad.CARDS else cards_mavuika
        parent_rupture, self.rupture_pending = self.rupture_pending, 0
        if c.name == "FranticEscape":
            self.enemies[0].sandpit += 1
        else:
            module.resolve(self, c, target, x_val=x_val, auto=auto)
        if d.kind in ("A", "M"):
            self.attacks_played += 1

        # Attribute direct block/energy/strength (net of passive powers already tracked)
        def uncredited(key, amount):
            self._rec(c.name, key, max(0, amount - (self._credited[key] - credit0[key])))

        uncredited("block", self.block - blk0 + self.next_turn_block - ntb0)
        if c.name == "Phlogiston" and self.motor:
            self._rec("MotorViolence", "energy_gain", self.motor)
        uncredited("energy_gain", self.energy - en0)
        temp_gain = self.temp_strength - tstr0
        uncredited("temp_str_gain", temp_gain)
        uncredited("str_gain", self.strength - str0 - temp_gain)
        if c.name == "SacredFlameLegacy" and len(self.hand) > hand0:
            self._rec(c.name, "draw_gain", 1)
        if c.name == "NightbreakFlame":
            self._rec(c.name, "fuel_gen", sum(card.name == "Phlogiston" for card in self.discard) - fuel_discards)

        if hp_cost:
            self._passive_stack.append("CrucibleOfLife")
            self._rec("CrucibleOfLife", "energy_saved", hp_cost)
            self.lose(hp_cost)
            self._passive_stack.pop()
        self.strength += self.rupture_pending
        self._rec("Rupture", "str_gain", self.rupture_pending)
        self.rupture_pending = parent_rupture
        if "bike" in d.flags and self.hp and not self.won:
            self.bike_finished(c)
        if c.name == "Phlogiston":
            self.fuel += 1
        if self.tender:
            self.strength -= 1
            self.dex -= 1
            self.tender_debuff += 1
        for e in self.enemies:
            if e.hp and e.name == "BygoneEffigy":
                e.slow += 1
            if e.hp and e.name == "Aeonglass":
                e.clock = (e.clock + 1) % 6
                if not e.clock:
                    self.to_hand(Card("Wither", e.wither_level))
        if "return" in d.flags:
            self.to_hand(c.clean())
        elif "exhaust" in d.flags:
            self.exhaust.append(c.clean())
            fnp = self.p.get("FeelNoPain", 0)
            if fnp:
                self.block += fnp
                self._rec("FeelNoPain", "block", fnp)
        elif d.kind != "P":
            self.discard.append(c.clean()._replace(growth=c.growth + (c.name == "FranticEscape")))
        self.snapshot = previous
        self._active_card = prev_active
        self._passive_stack = passive

    def end_player(self):
        self._passive_stack.append("__decay__")
        self.spend(5)
        self._passive_stack.pop()
        if self.ignited and self.extinguished:
            sfa = self.p.get("SacredFlameArena", 0)
            if sfa:
                self.strength += sfa
                self._rec("SacredFlameArena", "str_gain", sfa)
        if self.self_loss and "ScorchedEarth" in self.p:
            self._passive_stack.append("ScorchedEarth")
            self.area(self.self_loss * self.p["ScorchedEarth"], False)
            self._passive_stack.pop()
        met = self.p.get("Metallicize", 0)
        if met:
            self.block += met
            self._rec("Metallicize", "block", met)
        for c in self.hand.copy():
            if self.won or not self.hp:
                break
            if c.name == "Burn":
                self.receive(2, "status")
            elif c.name == "Wither":
                self.receive(3 + 3 * c.up, "status")
        retained = []
        for c in self.hand:
            flags = ALL[c.name].flags
            if "ethereal" in flags:
                self.exhaust.append(c)
                fnp = self.p.get("FeelNoPain", 0)
                if fnp:
                    self.block += fnp
                    self._rec("FeelNoPain", "block", fnp)
            elif c.up and "retain+" in flags:
                retained.append(c)
            else:
                self.discard.append(c)
        self.hand = retained
        for pile in self.piles():
            for i, c in enumerate(pile):
                if c.temporary >= 0:
                    pile[i] = c.clean()
        self.strength -= self.temp_strength
        self.temp_strength = 0
        if self.tender_debuff:
            self.strength += self.tender_debuff
            self.dex += self.tender_debuff
            self.tender_debuff = 0
        if self.doomed_turn:
            self.doomed_turn = False
            if not self.won and self.hp:
                self.hp = 0
                self.suicide = True
        elif self.extra_turn_pending:
            self.extra_turn_pending = False
            self.extra_turn_granted = True
            self.doomed_turn = True
            self.skip_enemy_turn = True


def play_tracked(deck_cards, energy, relics, arena, seed):
    s = TrackedCombat(deck_cards, arena, seed, energy, relics)
    limit = int(arena.split("_")[1][:-1]) if arena.startswith("dummy_") else 60
    while s.hp and not s.won and s.turn < limit:
        s.start()
        take_turn(s)
        if not s.hp or s.won:
            break
        s.end_player()
        if not s.hp or s.won:
            break
        s.enemy_turn()
    s.reward()
    return s


def play_plain(deck_cards, energy, relics, arena, seed):
    s = Combat(deck_cards, arena, seed, energy, relics)
    limit = int(arena.split("_")[1][:-1]) if arena.startswith("dummy_") else 60
    while s.hp and not s.won and s.turn < limit:
        s.start()
        take_turn(s)
        if not s.hp or s.won:
            break
        s.end_player()
        if not s.hp or s.won:
            break
        s.enemy_turn()
    s.reward()
    return s


def combat_state(s):
    state = {key: getattr(s, key) for key in vars(s) if key not in
             {"stats", "reckoning_bases", "_active_card", "_passive_stack", "_credited"}}
    state["enemies"] = [vars(enemy) for enemy in s.enemies]
    state["rng"] = s.rng.getstate()
    return state


def verify_parity():
    for name in (*cards_mavuika.CARDS, *cards_ironclad.CARDS):
        for up in (0, 1):
            for soul in (0, 5, 30):
                pair = [cls(["FateWeaverStrike", "Phlogiston", "EngineRoar", "Wound"] * 2,
                            "act1_group", 31, 6, (), run_hp_lost=31)
                        for cls in (Combat, TrackedCombat)]
                for s in pair:
                    s.start()
                    s.ns = soul
                    s.turn_losses = 1
                    s.hand.append(Card(name, up))
                    if s.legal(s.hand[-1]):
                        s.play_from(s.hand, len(s.hand) - 1)
                def check(phase):
                    left, right = map(combat_state, pair)
                    assert left == right, (name, up, soul, phase,
                                           [key for key in left if left[key] != right[key]])
                check("play")
                for phase in ("end_player", "enemy_turn", "start", "reward"):
                    for s in pair:
                        if s.hp and not s.won or phase == "reward":
                            getattr(s, phase)()
                    check(phase)
    for dname, arena in (("soul3", "act3_boss"), ("switch3", "act3_elite"),
                         ("bike3", "act3_elite"), ("blood3", "act3_boss")):
        d = DECKS[dname]
        for seed in range(3):
            a = play_plain(d.cards, d.energy, d.relics, arena, seed)
            b = play_tracked(d.cards, d.energy, d.relics, arena, seed)
            assert combat_state(a) == combat_state(b), (dname, arena, seed)


def _telemetry_job(job):
    dname, arena, seeds = job
    d = DECKS[dname]
    agg = defaultdict(_zero_card_stat)
    meta = {"games": 0, "wins": 0, "dmg": 0, "turns": 0, "hp_lost": 0}
    for seed in seeds:
        s = play_tracked(d.cards, d.energy, d.relics, arena, seed)
        meta["games"] += 1
        meta["wins"] += int(s.won)
        meta["dmg"] += s.damage
        meta["turns"] += s.turn
        meta["hp_lost"] += s.max_hp - s.hp
        for cname, st in s.stats.items():
            dst = agg[cname]
            for k, v in st.items():
                dst[k] += v
    return dname, arena, meta, dict(agg)


def _ablation_job(job):
    dname, arena, removed_card, cards_tuple, energy, relics, seeds = job
    wins = turns = hp_lost = dmg = 0
    for seed in seeds:
        s = play_plain(cards_tuple, energy, relics, arena, seed)
        wins += int(s.won)
        turns += s.turn
        hp_lost += s.max_hp - s.hp
        dmg += s.damage
    return dname, arena, removed_card, len(seeds), wins, turns, hp_lost, dmg


def fmt_label(name):
    return ALL[name].label if name in ALL else name


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--tele-games", type=int, default=200)
    p.add_argument("--abl-games", type=int, default=120)
    p.add_argument("--workers", type=int, default=min(14, os.cpu_count() or 4))
    p.add_argument("--out", type=Path, default=ROOT / "CARD_ANALYSIS_MVP.md")
    args = p.parse_args()

    t0 = time.perf_counter()
    verify_parity()
    print("Parity check PASSED (TrackedCombat == Combat 100%).", flush=True)

    # 1. Per-card Telemetry jobs
    tele_targets = [
        ("soul2", "act2_elite"), ("switch2", "act2_elite"),
        ("bike2", "act2_elite"), ("blood2", "act2_elite"),
        ("soul3", "act3_boss"), ("switch3", "act3_boss"),
        ("bike3", "act3_boss"), ("blood3", "act3_boss"),
        ("soul3", "act3_elite"), ("switch3", "act3_elite"),
        ("bike3", "act3_elite"), ("blood3", "act3_elite"),
    ]
    chunk = 25
    tele_jobs = []
    for dname, arena in tele_targets:
        for s0 in range(0, args.tele_games, chunk):
            tele_jobs.append((dname, arena, list(range(s0, min(s0 + chunk, args.tele_games)))))

    # 2. Leave-One-Out Ablation jobs (Act 2 on act2_elite + Act 3 on act3_boss)
    abl_targets = [
        ("soul2", "act2_elite"), ("switch2", "act2_elite"),
        ("bike2", "act2_elite"), ("blood2", "act2_elite"),
        ("soul3", "act3_boss"), ("switch3", "act3_boss"),
        ("bike3", "act3_boss"), ("blood3", "act3_boss"),
    ]
    abl_jobs = []
    abl_cards_order = {}
    for dname, arena in abl_targets:
        d = DECKS[dname]
        # Baseline (removed_card = None)
        for s0 in range(0, args.abl_games, 20):
            abl_jobs.append((dname, arena, None, d.cards, d.energy, d.relics,
                             list(range(s0, min(s0 + 20, args.abl_games)))))
        # Unique non-basic card specs in this deck
        seen_specs = []
        for idx, spec in enumerate(d.cards):
            base = spec.rstrip("+")
            if base in BASIC_NAMES or spec in seen_specs:
                continue
            seen_specs.append(spec)
            reduced = d.cards[:idx] + d.cards[idx + 1:]
            for s0 in range(0, args.abl_games, 20):
                abl_jobs.append((dname, arena, spec, reduced, d.energy, d.relics,
                                 list(range(s0, min(s0 + 20, args.abl_games)))))
        abl_cards_order[(dname, arena)] = seen_specs

    print(f"Running {len(tele_jobs)} telemetry chunks + {len(abl_jobs)} ablation chunks on {args.workers} workers...", flush=True)

    tele_meta = defaultdict(lambda: {"games": 0, "wins": 0, "dmg": 0, "turns": 0, "hp_lost": 0})
    tele_stats = defaultdict(lambda: defaultdict(_zero_card_stat))
    abl_res = defaultdict(lambda: [0, 0, 0, 0, 0])  # games, wins, turns, hp_lost, dmg

    with Pool(args.workers) as pool:
        for dname, arena, meta, agg in pool.imap_unordered(_telemetry_job, tele_jobs):
            m = tele_meta[(dname, arena)]
            for k, v in meta.items():
                m[k] += v
            ds = tele_stats[(dname, arena)]
            for cname, st in agg.items():
                dst = ds[cname]
                for k, v in st.items():
                    dst[k] += v
        print(f"Telemetry done in {time.perf_counter() - t0:.1f}s. Running ablations...", flush=True)
        for dname, arena, rem, n, w, tr, hl, dm in pool.imap_unordered(_ablation_job, abl_jobs):
            r = abl_res[(dname, arena, rem)]
            r[0] += n
            r[1] += w
            r[2] += tr
            r[3] += hl
            r[4] += dm

    elapsed = time.perf_counter() - t0
    print(f"All jobs done in {elapsed:.1f}s.", flush=True)

    # Render Markdown report
    lines = [
        "# 玛薇卡 MVP 单卡贡献遥测与移除边际影响（Leave-One-Out）报告",
        "",
        f"遥测样本：每配置 {args.tele_games} 局（同种子 0–{args.tele_games-1}）；"
        f"单卡移除对照：每卡 {args.abl_games} 局配对种子（0–{args.abl_games-1}）。"
        f"总耗时 {elapsed:.1f} 秒。",
        "",
        "> **读表指南**：",
        "> - **打出率** = `打出次数 / 进手次数`（越高越顺手，越低越卡手；`余烬求生` 因回手可超过 100%）。",
        "> - **伤害占比%** = `(直伤 + 能力被动伤) / 全卡组总有效伤害`。",
        "> - **移除影响（Leave-One-Out）**：从卡组中**拿掉 1 张该牌**后的变化。`Δ胜率` 为**负**（或 `Δ净失血`/`Δ回合` 为**正**）说明该牌是**正向贡献大腿**（负得越狠越强）；若 `Δ胜率 > 0` 且 `Δ净失血 < 0`，说明**拿掉它卡组反而变强**（偏弱/拖后腿/卡手）！",
        "",
    ]

    # Section 1: Telemetry per Act 3 archetype on act3_boss (and Act 2 on act2_elite)
    lines.append("## 一、Act 3 成型流派逐卡贡献表（考场：永世沙漏 `act3_boss`）")
    lines.append("")
    for dname in ("soul3", "switch3", "bike3", "blood3"):
        arena = "act3_boss"
        m = tele_meta[(dname, arena)]
        g = m["games"]
        tot_dmg = max(1, m["dmg"])
        lines.append(f"### {DECKS[dname].label}（`{dname}` · 胜率 {100*m['wins']/g:.1f}% · 均总伤 {m['dmg']/g:.1f} · 均回合 {m['turns']/g:.2f}）")
        lines.append("")
        lines.append("|卡牌|类型|均打出/局|打出率%|直伤/局|被动伤/局|总伤占比%|格挡/局|产魂/局|回能/局|抽牌/局|力量/临力/局|燃素或复制/局|自伤/回血|")
        lines.append("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|")
        entries = []
        for cname, st in tele_stats[(dname, arena)].items():
            if cname in ("Dazed", "Burn", "Wither", "Unknown"):
                continue
            tot_c_dmg = st["direct_dmg"] + st["passive_dmg"]
            score_sort = (tot_c_dmg / g) + (st["block"] / g) * 0.8 + (st["energy_gain"] / g) * 12 + (st["draw_gain"] / g) * 8 + (st["ns_gain"] / g) * 0.6 + (st["str_gain"] / g) * 10
            entries.append((score_sort, cname, st))
        entries.sort(reverse=True)
        kind_map = {"A": "攻", "M": "群攻", "S": "技", "P": "能"}
        for _, cname, st in entries:
            tot_c_dmg = st["direct_dmg"] + st["passive_dmg"]
            play_rate = 100.0 * st["plays"] / st["seen"] if st["seen"] else 0.0
            gen = st["fuel_gen"] + st["copies_gen"]
            lines.append(
                f"|{fmt_label(cname)} (`{cname}`)|{kind_map.get(ALL[cname].kind, '?')}|"
                f"{st['plays']/g:.2f}|{play_rate:.0f}%|"
                f"{st['direct_dmg']/g:.1f}|{st['passive_dmg']/g:.1f}|{100*tot_c_dmg/tot_dmg:.1f}%|"
                f"{st['block']/g:.1f}|{st['ns_gain']/g:.1f}|{st['energy_gain']/g:.2f}|"
                f"{st['draw_gain']/g:.2f}|{st['str_gain']/g:.1f}/{st['temp_str_gain']/g:.1f}|"
                f"{gen/g:.2f}|-{st['self_hp_loss']/g:.1f}/+{st['heal']/g:.1f}|"
            )
        lines.append("")

    # Section 2: Act 2 Midgame Telemetry on act2_elite
    lines.append("## 二、Act 2 中期流派逐卡贡献表（考场：虫师 `act2_elite`）")
    lines.append("")
    for dname in ("soul2", "switch2", "bike2", "blood2"):
        arena = "act2_elite"
        m = tele_meta[(dname, arena)]
        g = m["games"]
        tot_dmg = max(1, m["dmg"])
        lines.append(f"### {DECKS[dname].label}（`{dname}` · 胜率 {100*m['wins']/g:.1f}% · 均总伤 {m['dmg']/g:.1f} · 均回合 {m['turns']/g:.2f}）")
        lines.append("")
        lines.append("|卡牌|类型|均打出/局|打出率%|总伤/局|总伤占比%|格挡/局|产魂/局|回能/局|抽牌/局|燃素/局|自伤/回血|")
        lines.append("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|")
        entries = []
        for cname, st in tele_stats[(dname, arena)].items():
            if cname in ("Dazed", "Burn", "Wither", "Unknown"):
                continue
            tot_c_dmg = st["direct_dmg"] + st["passive_dmg"]
            score_sort = (tot_c_dmg / g) + (st["block"] / g) * 0.8 + (st["energy_gain"] / g) * 10 + (st["draw_gain"] / g) * 7 + (st["ns_gain"] / g) * 0.5
            entries.append((score_sort, cname, st))
        entries.sort(reverse=True)
        kind_map = {"A": "攻", "M": "群攻", "S": "技", "P": "能"}
        for _, cname, st in entries:
            tot_c_dmg = st["direct_dmg"] + st["passive_dmg"]
            play_rate = 100.0 * st["plays"] / st["seen"] if st["seen"] else 0.0
            lines.append(
                f"|{fmt_label(cname)} (`{cname}`)|{kind_map.get(ALL[cname].kind, '?')}|"
                f"{st['plays']/g:.2f}|{play_rate:.0f}%|"
                f"{tot_c_dmg/g:.1f}|{100*tot_c_dmg/tot_dmg:.1f}%|"
                f"{st['block']/g:.1f}|{st['ns_gain']/g:.1f}|{st['energy_gain']/g:.2f}|"
                f"{st['draw_gain']/g:.2f}|{st['fuel_gen']/g:.2f}|-{st['self_hp_loss']/g:.1f}/+{st['heal']/g:.1f}|"
            )
        lines.append("")

    # Section 3: Leave-One-Out Ablation tables
    lines.append("## 三、单卡移除边际影响榜（Leave-One-Out · 配对种子）")
    lines.append("")
    lines.append("> 越靠前表示**移除后卡组掉点越惨（越强/越核心）**；越靠后（甚至 `Δ胜率 > 0` 或 `Δ净失血 < 0`）表示**移除后卡组反而变顺或几乎无损失（偏弱/卡手/边际低）**。")
    lines.append("")

    all_impact_rows = []
    for dname, arena in abl_targets:
        bn, bw, bt, bhl, bdm = abl_res[(dname, arena, None)]
        b_win = 100.0 * bw / bn
        b_trn = bt / bn
        b_hl = bhl / bn
        lines.append(f"### {DECKS[dname].label} × `{arena}`（基线：胜率 {b_win:.1f}% · 均净失血 {b_hl:.1f} · 均回合 {b_trn:.2f}）")
        lines.append("")
        lines.append("|移除卡牌|移除后胜率%|Δ胜率(pp)|Δ净失血|Δ回合|诊断标签|")
        lines.append("|---|---:|---:|---:|---:|---|")
        rows = []
        for spec in abl_cards_order[(dname, arena)]:
            rn, rw, rt, rhl, rdm = abl_res[(dname, arena, spec)]
            r_win = 100.0 * rw / rn
            r_trn = rt / rn
            r_hl = rhl / rn
            dw = r_win - b_win
            dhl = r_hl - b_hl
            dt = r_trn - b_trn
            # Importance index: positive = card is strong/valuable (removing hurts win% or raises hp_lost/turns)
            imp = (-dw) * 2.0 + dhl * 0.7 + dt * 5.0
            if dw <= -10.0 or (dw <= -3.0 and dhl >= 6.0) or dhl >= 10.0:
                tag = "🔴 核心大腿 / 极强"
            elif dw <= -3.0 or dhl >= 3.0 or dt >= 0.25:
                tag = "🟠 稳定主力"
            elif dw >= 2.0 or (dw >= 0.0 and dhl <= -2.0 and dt <= -0.10):
                tag = "🔵 偏弱 / 移除反升"
            else:
                tag = "⚪ 边际平庸 / 可替代"
            rows.append((imp, spec, r_win, dw, dhl, dt, tag))
            all_impact_rows.append((imp, dname, arena, spec, dw, dhl, dt, tag))
        rows.sort(reverse=True)
        for imp, spec, r_win, dw, dhl, dt, tag in rows:
            base = spec.rstrip("+")
            lbl = fmt_label(base) + ("+" if spec.endswith("+") else "")
            lines.append(f"|{lbl} (`{spec}`)|{r_win:.1f}%|{dw:+.1f}|{dhl:+.1f}|{dt:+.2f}|{tag}|")
        lines.append("")

    # Global Top Strongest & Weakest Summary
    all_impact_rows.sort(reverse=True)
    lines.append("## 四、全局最强 Top 12 vs 最弱/最易拖后腿 Bottom 12（按移除边际影响排序）")
    lines.append("")
    lines.append("### 最强 Top 12（移除后卡组伤筋动骨）")
    lines.append("|排名|流派/考场|卡牌|移除后Δ胜率|移除后Δ净失血|移除后Δ回合|")
    lines.append("|---:|---|---|---:|---:|---:|")
    for rank, (imp, dname, arena, spec, dw, dhl, dt, tag) in enumerate(all_impact_rows[:12], 1):
        base = spec.rstrip("+")
        lbl = fmt_label(base) + ("+" if spec.endswith("+") else "")
        lines.append(f"|{rank}|{DECKS[dname].label} / `{arena}`|{lbl}|`{dw:+.1f}pp`|`{dhl:+.1f}`|`{dt:+.2f}`|")
    lines.append("")
    lines.append("### 最弱 / 移除反而变顺 Bottom 12")
    lines.append("|排名|流派/考场|卡牌|移除后Δ胜率|移除后Δ净失血|移除后Δ回合|")
    lines.append("|---:|---|---|---:|---:|---:|")
    for rank, (imp, dname, arena, spec, dw, dhl, dt, tag) in enumerate(reversed(all_impact_rows[-12:]), 1):
        base = spec.rstrip("+")
        lbl = fmt_label(base) + ("+" if spec.endswith("+") else "")
        lines.append(f"|{rank}|{DECKS[dname].label} / `{arena}`|{lbl}|`{dw:+.1f}pp`|`{dhl:+.1f}`|`{dt:+.2f}`|")

    args.out.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"Wrote {args.out} ({len(lines)} lines).", flush=True)


if __name__ == "__main__":
    main()
