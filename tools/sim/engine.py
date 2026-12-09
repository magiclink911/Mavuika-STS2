"""Single-combat engine with cross-combat state support. Integer ratios keep STS2's decimal floors exact."""
from typing import NamedTuple
import random

import cards_ironclad
import cards_mavuika
from enemies import encounter

STATUS = cards_mavuika.catalogue("""
Dazed 晕眩 X 0 ethereal r:Status
Burn 灼伤 X 0 r:Status
Wither 枯萎 X 0 r:Status
Wound 伤口 X 0 r:Status
FranticEscape 慌忙逃生 T 1 r:Status
Unknown 未知抽牌 X 0 r:Status
""")
ALL = cards_mavuika.CARDS | cards_ironclad.CARDS | STATUS
HEART = "HeartOfFire"
BURNING = "BurningHeartOfFire"
SUNS = "ThousandBlazingSuns"
BLOOD = "BurningBlood"
# Neutral STS2 chest relics (shared equally by Mavuika & Ironclad in 3-Act runs)
VAJRA = "Vajra"              # +1 Strength
SMOOTH_STONE = "SmoothStone" # +1 Dexterity
ANCHOR = "Anchor"            # +10 Block on Turn 1
LANTERN = "Lantern"          # +1 Energy on Turn 1
BAG_PREP = "BagOfPrep"       # +2 Draw on Turn 1
MEAT_BONE = "MeatOnTheBone"  # Heal 12 after combat if HP <= 50% MaxHP
NEUTRAL_RELICS = (VAJRA, SMOOTH_STONE, ANCHOR, LANTERN, BAG_PREP, MEAT_BONE)
STATUS_NAMES = frozenset(("Dazed", "Burn", "Wither", "Wound", "FranticEscape"))


class Card(NamedTuple):
    name: str
    up: int = 0
    temporary: int = -1

    growth: int = 0  # Frantic Escape adds one energy to this physical copy per play.

    def clean(self):
        return self._replace(temporary=-1) if self.temporary >= 0 else self

    @property
    def label(self):
        return ALL[self.name].label + ("+" * self.up)


class Combat:
    card = Card

    def __init__(self, deck, arena, seed=0, energy=3, relics=(HEART,), ascension=0,
                 start_hp=None, max_hp=None, run_hp_lost=0, perm_strength=0):
        self.arena = arena
        self.rng = random.Random(seed)
        self.enemies = encounter(arena, self.rng, ascension)
        self.relics = tuple(relics)
        self.max_hp = max_hp if max_hp is not None else (80 if BLOOD in relics else 99)
        self.hp = min(self.max_hp, start_hp) if start_hp is not None else self.max_hp
        self.run_hp_lost = run_hp_lost
        self.ns = self.gained = 10 if HEART in relics or BURNING in relics else 0
        self.fuel_limit = 18 if SUNS in relics else 9
        self.base_energy = energy
        self.drawpile = [Card(x.rstrip("+"), int(x.endswith("+"))) for x in deck]
        if SUNS in relics:
            self.drawpile.append(Card("Phlogiston"))
        self.rng.shuffle(self.drawpile)
        self.drawpile.sort(key=lambda c: "innate" in ALL[c.name].flags or
                           (c.up and "innate+" in ALL[c.name].flags))
        self.hand, self.discard, self.exhaust = [], [], []
        self.p = {}
        self.turn = self.entered = self.exited = self.remainder = 0
        self.strength = perm_strength + (1 if VAJRA in relics else 0)
        self.dex = 1 if SMOOTH_STONE in relics else 0
        self.weak = self.frail = self.vulnerable = 0
        self.losses = self.gross_loss = self.capped = self.peak = self.damage = 0
        self.loop_alert = self.suicide = self.imagined = False
        self.known_top = self.reveals = self.random_choices = self.snapshot = 0
        self.next_turn_draw = 2 if BAG_PREP in relics else 0
        self.next_turn_block = 0
        self.strongest_limit = self.strongest_gain = self.strongest_earned = 0
        self.extra_turn_pending = self.extra_turn_granted = self.doomed_turn = self.skip_enemy_turn = False
        self.tender = False
        self.tender_debuff = 0
        self.pilgrim_granted = set()
        self.pilgrim_witnessed = set()
        self.pilgrim_united = False
        self.block = 0
        self.rupture_pending = None
        self.reset_turn()
        self.next_turn_block = 10 if ANCHOR in relics else 0

    def clone(self):
        other = object.__new__(Combat)
        other.__dict__ = self.__dict__.copy()
        other.hand, other.drawpile, other.discard, other.exhaust = [p.copy() for p in self.piles()]
        other.p = self.p.copy()
        other.pilgrim_granted = self.pilgrim_granted.copy()
        other.pilgrim_witnessed = self.pilgrim_witnessed.copy()
        other.enemies = []
        for e in self.enemies:
            copy = object.__new__(type(e))
            copy.__dict__ = e.__dict__.copy()
            other.enemies.append(copy)
        if not self.imagined:
            other.rng = random.Random(0)
            other.rng.setstate(self.rng.getstate())
        return other

    def piles(self):
        return self.hand, self.drawpile, self.discard, self.exhaust

    def reset_turn(self):
        self.energy = self.base_energy
        if "Barricade" not in self.p:
            self.block = 0
        if self.next_turn_block:
            self.block += self.next_turn_block
            self.next_turn_block = 0
        self.fuel = self.bikes = self.drift = self.motor = self.ancient = 0
        self.temp_strength = self.speed_used = self.dragon_used = self.thorns = 0
        self.self_loss = self.turn_losses = self.turn_damage = self.steps = self.attacks_played = 0
        self.tender_debuff = 0
        self.ignited = self.extinguished = self.no_draw = self.truncated = False

    def start(self):
        self.turn += 1
        self.reset_turn()
        if self.turn == 1 and LANTERN in self.relics:
            self.energy += 1
        extra_draw = self.next_turn_draw
        self.next_turn_draw = 0
        self.draw(self.normal_draw_count() + extra_draw)
        for n in tuple(self.p):
            a = self.p.get(n, 0)
            if not a:
                continue
            if n == "BlazeAmbition":
                for fallback in self.p["ambition_gains"]:
                    if self.ns > 0:
                        if self.can_pay(5):
                            self.spend(5)
                            self.energy += 1
                    else:
                        self.gain(fallback)
            elif n == "UndyingEmbers" and not self.ns:
                self.gain(5)
            elif n == "PyroArchonForm":
                self.gain(10 * a)
                self.guard(5 * a)
                self.strength += a
            elif n == "SelfImmolation":
                self.lose(self.p["immolation_loss"])
                self.energy += a
            elif n == "DemonForm":
                self.strength += a
            elif n == "NatlanOath":
                if self.can_pay(5):
                    self.spend(5)
                    self.strength += a
            elif n == "ning_norm":
                self.add_fuel(a, 0)
            elif n == "ning_plus":
                self.add_fuel(a, 1)
            elif n == "Kiongozi":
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
            elif n == "AshesToFlame":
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
            elif n == "HeroesPilgrimage":
                avail = [t for t in cards_mavuika.TRIBES
                         if t not in self.pilgrim_witnessed and t not in self.pilgrim_granted]
                if avail:
                    picked = avail[0] if self.imagined else self.rng.choice(avail)
                    self.pilgrim_granted.add(picked)
                    self.to_hand(Card(picked))


    def normal_draw_count(self):
        if self.turn != 1:
            return 5
        innate = sum("innate" in ALL[c.name].flags or bool(c.up and "innate+" in ALL[c.name].flags)
                     for c in self.drawpile)
        return max(5 + 2 * (BAG_PREP in self.relics), innate)

    def power(self, name, amount):
        self.p[name] = self.p.get(name, 0) + amount

    def to_hand(self, c):
        if len(self.hand) < 10:
            self.hand.append(c)
        else:
            self.discard.append(c)

    def insert(self, c):
        if self.imagined:
            self.drawpile.insert(0, c)
        else:
            self.drawpile.insert(self.rng.randrange(len(self.drawpile) + 1), c)
        self.known_top = 0

    def add_fuel(self, count, up=0, where="random"):
        for _ in range(count):
            c = Card("Phlogiston", up)
            if where == "top":
                self.drawpile.append(c)
                self.known_top += 1
            elif where == "hand":
                self.to_hand(c)
            else:
                self.insert(c)

    def draw(self, count):
        if self.no_draw:
            return
        for _ in range(count):
            if len(self.hand) >= 10:
                break
            if not self.drawpile:
                if not self.discard:
                    break
                self.drawpile, self.discard = self.discard, []
                if not self.imagined:
                    self.rng.shuffle(self.drawpile)
                self.add_fuel(self.p.get("EndlessTrack", 0))
            c = self.drawpile.pop()
            if self.known_top:
                self.known_top -= 1
            else:
                self.reveals += 1
                if self.imagined:
                    c = Card("Unknown")
            self.hand.append(c)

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
            self.draw(humanity)
        else:
            self.energy += humanity
            if "UndyingEmbers" in self.p:
                self.area(self.p["UndyingEmbers"], False)
        self.strength += self.p.get("MoltenFlame", 0)
        if not entered:
            self.block += self.p.get("exit_block", 0)
            self.add_fuel(self.p.get("tome", 0))
            self.add_fuel(self.p.get("tome_plus", 0), 1)
        self.energy += self.p.pop("GatheringSpark", 0)
        if entered:
            for pile in (self.drawpile, self.discard):
                for i in reversed(range(len(pile))):
                    if len(self.hand) < 10 and pile[i].name == "RekindledFlame":
                        if pile is self.drawpile and i >= len(pile) - self.known_top:
                            self.known_top -= 1
                        self.hand.append(pile.pop(i)._replace(temporary=0))

    def gain(self, amount):
        before = self.ns
        edict = "NightLordsEdict" in self.p
        self.ns = min(120 if edict else 80, before + amount * (1 + edict))
        gained = self.ns - before
        self.gained += gained
        self.block += self.p.get("NightWarden", 0)
        if gained and "LeyLineCommunion" in self.p:
            cycles, self.remainder = divmod(self.remainder + gained, 30)
            reward = cycles * 2 * self.p["LeyLineCommunion"]
            self.energy += reward
            self.draw(reward)
        if not before and self.ns:
            self.transition(True)

    def can_pay(self, n):
        return self.ns >= n or (self.ns > 0 and "NightLordsEdict" in self.p)

    def spend(self, amount):
        paid = min(amount, self.ns)
        if paid:
            self.ns -= paid
            self.block += self.p.get("NightWarden", 0)
            if self.ns == 0:
                self.transition(False)
        return paid

    def guard(self, amount):
        self.block += max(0, amount + self.dex) * (3 if self.frail else 4) // 4

    def damage_enemy(self, enemy, amount, powered):
        if not enemy.hp or not self.hp:
            return
        blocked = min(enemy.block, amount)
        enemy.block -= blocked
        unblocked = amount - blocked
        if unblocked > 0 and enemy.slippery > 0:
            unblocked = 1
            enemy.slippery -= 1
        dealt = min(enemy.hp, unblocked)
        enemy.hp -= dealt
        self.turn_damage += dealt
        self.damage += dealt
        if powered:
            for _ in range(enemy.hive):
                self.insert(Card("Dazed"))

    def hit(self, target, base, powered=True, *, card_source=True):
        e = self.enemies[target]
        if powered:
            ns = max(self.snapshot, self.ns) if card_source else self.ns
            ns_factor = 200 + ns * (3 if BURNING in self.relics else 2)
            base = (max(0, base + self.strength) * (3 if self.weak else 4)
                    * (3 if e.vulnerable else 2) * ns_factor * (10 + e.slow)) // 16000
        self.damage_enemy(e, base, powered)

    def area(self, amount, powered=True, *, card_source=True):
        for i in range(len(self.enemies)):
            self.hit(i, amount, powered, card_source=card_source)

    def auto_target(self, card):
        alive = [i for i, enemy in enumerate(self.enemies) if enemy.hp]
        if ALL[card.name].kind != "A" or len(alive) <= 1:
            return alive[0] if alive else 0
        self.reveals += 1
        self.random_choices += 1
        return alive[0] if self.imagined else self.rng.choice(alive)

    def random_hit(self, amount):
        alive = [i for i, e in enumerate(self.enemies) if e.hp]
        if alive:
            if len(alive) > 1:
                self.reveals += 1
                self.random_choices += 1
            self.hit(alive[0] if self.imagined or len(alive) == 1 else self.rng.choice(alive), amount)

    def debuff(self, target, key, amount):
        e = self.enemies[target]
        if e.artifact:
            e.artifact -= 1
        else:
            setattr(e, key, getattr(e, key) + amount)

    def heal(self, amount):
        if self.hp:
            self.hp = min(self.max_hp, self.hp + amount)

    def receive(self, amount, source):
        blocked = min(self.block, amount)
        self.block -= blocked
        self.lose(amount - blocked, source)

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
        if not self.hp:
            if self.p.pop("ResurrectionPoem", 0):
                self.hp = (self.max_hp + 2) // 3
            else:
                self.suicide = source == "self"
                return
        if source == "self" and self.rupture_pending is not None:
            self.rupture_pending += self.p.get("Rupture", 0)
        elif source in ("self", "status"):
            self.strength += self.p.get("Rupture", 0)
        if "NightLordPact" in self.p:
            self.gain(self.p["NightLordPact"])
        if "BurningHeart" in self.p:
            self.area(self.p["BurningHeart"], card_source=False)

    @property
    def won(self):
        return self.hp > 0 and all(e.hp == 0 for e in self.enemies)

    def cost(self, c, prezero=False, before_drift=False):
        d = ALL[c.name]
        if "xcost" in d.flags:
            return 0
        if not prezero and d.kind in ("A", "M") and "CrucibleOfLife" in self.p:
            return 0
        value = c.temporary if c.temporary >= 0 else ((d.upgraded_cost if c.up else d.cost) + c.growth)
        if c.name == "BurnOut":
            value -= self.losses
        if c.name == "PrairieFire" and self.extinguished:
            return 0
        return max(0, value - (self.drift if not before_drift and "bike" in d.flags else 0))

    def legal(self, c):
        return (ALL[c.name].kind != "X" and self.cost(c) <= self.energy
                and (c.name != "NightsoulForging" or self.can_pay(5))
                and (c.name != "ObsidianPulse" or self.turn_losses > 0))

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
        if self.dragon_used < self.p.get("Dragonheart", 0):
            self.dragon_used += 1
            self.to_hand(c._replace(temporary=0))
        if c.name != "AncientNameRelease":
            self.strength += self.ancient
            self.temp_strength += self.ancient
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
        if not auto:
            if is_x:
                self.energy = 0
            else:
                self.energy -= self.cost(c)
        self.steps += 1
        previous, self.snapshot = self.snapshot, self.ns
        module = cards_ironclad if c.name in cards_ironclad.CARDS else cards_mavuika
        parent_rupture, self.rupture_pending = self.rupture_pending, 0
        if c.name == "FranticEscape":
            self.enemies[0].sandpit += 1
        else:
            module.resolve(self, c, target, x_val=x_val, auto=auto)
        if d.kind in ("A", "M"):
            self.attacks_played += 1
        if hp_cost:
            self.lose(hp_cost)
        self.strength += self.rupture_pending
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
        elif d.kind != "P":
            self.discard.append(c.clean()._replace(growth=c.growth + (c.name == "FranticEscape")))
        self.snapshot = previous

    def end_player(self):
        self.spend(5)
        if self.ignited and self.extinguished:
            self.strength += self.p.get("SacredFlameArena", 0)
        if self.self_loss and "ScorchedEarth" in self.p:
            self.area(self.self_loss * self.p["ScorchedEarth"], False)
        met = self.p.get("Metallicize", 0)
        if met:
            self.block += met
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

    def enemy_turn(self):
        if self.skip_enemy_turn:
            self.skip_enemy_turn = False
            return
        for e in self.enemies:
            if e.hp and e.sandpit:
                e.sandpit -= 1
                if e.sandpit == 0:
                    self.hp = 0
                    return
            e.block = e.slow = 0
            if e.plating > 0 and self.turn >= 2:
                e.plating = max(0, e.plating - 1)
        durations = (self.weak, self.frail, self.vulnerable)
        for e in self.enemies:
            if e.hp and self.hp:
                e.act(self)
        # Fresh player debuffs skip their first enemy-end tick.
        self.weak -= int(durations[0] > 0)
        self.frail -= int(durations[1] > 0)
        self.vulnerable -= int(durations[2] > 0)

    def reward(self):
        if self.won and self.strongest_limit and self.turn <= self.strongest_limit:
            self.strongest_earned = self.strongest_gain
        if self.won and MEAT_BONE in self.relics and self.hp * 2 <= self.max_hp:
            self.heal(12)
        if self.won and BLOOD in self.relics:
            self.heal(6)
