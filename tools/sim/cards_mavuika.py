"""v0.1.9 full single-player card catalogue (87 draftable + 4 basic + 10 tokens).
Kind: A = aimed attack, M = all/random attack, S = skill, P = power, X = unplayable.
"""
from typing import NamedTuple


class Definition(NamedTuple):
    label: str
    kind: str
    cost: int
    upgraded_cost: int
    flags: frozenset
    rarity: str = "Common"


def catalogue(rows, default_rarity="Common"):
    result = {}
    for line in rows.strip().splitlines():
        parts = line.split()
        name, label, kind, costs = parts[:4]
        rest = parts[4:]
        rarity = default_rarity
        flags = []
        for token in rest:
            if token.startswith("r:"):
                rarity = token[2:]
            else:
                flags.append(token)
        base, *up = map(int, costs.split("/"))
        result[name] = Definition(label, kind, base, up[0] if up else base, frozenset(flags), rarity)
    return result


CARDS = catalogue("""
StrikeMavuika 打击 A 1 r:Basic
DefendMavuika 防御 S 1 r:Basic
Liberation 解放 M 1/0 r:Basic
FateWeaverStrike 织命重击 A 2 r:Basic
BlazingSun 焚曜 A 1 r:Common
SideSlash 横劈 A 1 r:Common
FlameBlossom 炎花 M 2 r:Common
BladeWard 横刀 S 2 r:Common
CrouchGuard 蹲防 S 1 r:Common
GatheringSpark 积蓄火花 S 1 r:Common
EmberGathering 火种收集 S 0 r:Common
PhlogistonCondense 燃素凝练 S 1/0 exhaust r:Common
EngineRoar 引擎轰鸣 S 1 bike r:Common
FlamestriderRush 驰轮 A 1 bike r:Common
BurningStrike 燃烧猛击 A 1 r:Common
Scarred 留下伤口 S 1 r:Common
ObsidianMight 黑曜之力 S 0 r:Common
GodNameRelease 神名解放 M 1 r:Common
FireWall 火墙 S 1 r:Common
TwinFlame 双生之火 A 1 r:Common
Drift 漂移 S 0 retain+ r:Common
TailFlame 尾焰 A 2 bike r:Common
SoulBurn 焚魂 A 1 r:Common
EmberSurvival 余烬求生 S 0 return r:Common
SacredFlameArena 圣火竞技 P 0 innate+ r:Uncommon
NightsoulWard 夜魂防御 S 1 r:Uncommon
CompleteCombustion 完全燃烧 S 0 r:Uncommon
AncientNameRelease 古名解放 S 1 bike r:Uncommon
BlazeAmbition 焚天之志 P 1 r:Uncommon
BurningSky 燔天 M 2 r:Uncommon
UndyingEmbers 余烬不熄 P 1 r:Uncommon
BurnOut 燃尽 A 3 r:Uncommon
Accelerate 加速 S 2 bike r:Uncommon
FlamestriderCharge 驰轮车冲刺 A 2 bike r:Uncommon
Overload 过载 S 1/0 bike r:Uncommon
NightLordPact 夜神契约 P 2/1 r:Uncommon
SelfImmolation 焚身 P 1 r:Uncommon
AllFlameArmament 诸火武装 S 0 exhaust xcost r:Uncommon
TemperedBody 百炼之躯 P 1 r:Uncommon
StrifeFlame 争斗之焰 A 1 exhaust r:Uncommon
NightWarden 夜巡者 P 1 r:Uncommon
NightsoulForging 夜魂熔铸 S 0 r:Uncommon
SpeedUp 要加速了 P 1 bike r:Uncommon
ObsidianPulse 黑曜鼓动 A 1 r:Uncommon
DeathsThreshold 死境 S 1 exhaust r:Uncommon
SacredFlameLegacy 圣火相传 S 1 r:Uncommon
FlawlessGuard 毫无破绽 S 1 r:Uncommon
FuelDraw 燃素汲取 S 1 r:Uncommon
LeyLineCommunion 沟通地脉 P 2/1 r:Uncommon
DuelStance 决斗架势 S 1 r:Uncommon
FlameDance 焰舞 S 1 r:Uncommon
AshenPrice 灰烬的代价 S 2/1 r:Uncommon
NatlanOath 纳塔之誓 P 0 r:Uncommon
UnquenchedEmber 不熄火种 A 1 return r:Uncommon
FlintStrike 燧石突刺 A 1 r:Uncommon
ObsidianTome 黑曜秘典 P 1 r:Uncommon
RekindledFlame 复燃 A 1 r:Uncommon
CrucibleOfLife 死生之炉 P 3/2 r:Rare
SunfallSlash 坠日斩 M 2 r:Rare
PyroArchonForm 火神形态 P 3/2 r:Rare
NameOfHumanity 人之名 P 1/0 r:Rare
HeroicFlame 英杰之焰 M 1/0 r:Rare
FullThrottle 狂飙 M 3 bike r:Rare
WhoDaresStop 谁要阻拦 S 4/3 bike exhaust r:Rare
ScorchingSoul 炙魂斩 A 1 r:Rare
NingningXiuxiu 宁宁修修 P 2 r:Rare
DeathbedBlaze 濒死燃烧 A 2 r:Rare
MoltenFlame 熔火 P 1 r:Rare
PrairieFire 燎原 M 2 r:Rare
MotorViolence 暴力摩托 S 3 bike r:Rare
ScorchedEarth 焦土 P 1/0 r:Rare
StrongestName 最强之名 P 1 innate r:Rare
NightbreakFlame 破夜的焰光 S 0 exhaust r:Rare
NightLordsGift 夜神之赐 S 1 exhaust r:Rare
PhlogistonSurge 燃素洪流 S 3 exhaust r:Rare
UnstableBurning 不稳定燃烧 S 0 r:Rare
ShatterDespair 击碎绝望 S 0 retain+ r:Rare
ReigniteWill 重燃战意 S 3 exhaust r:Rare
Kiongozi 基扬戈兹 P 1/0 r:Rare
AshesToFlame 化灰成焰 P 2/1 r:Rare
Dragonheart 龙族之心 P 2 r:Rare
EndlessTrack 无尽赛道 P 1 bike r:Rare
BurningHeart 焚心 P 1 r:Rare
ResurrectionPoem 还魂诗 P 3 r:Rare
HeroesPilgrimage 归火圣夜巡礼 P 3 innate+ r:Rare
StubbornStruggle 强硬奋战 A 1 r:Rare
SunsFall 落日 A 3/2 r:Rare
SoulBurst 灵魂迸发 A 1 r:Rare
BlazingReckoning 炽热清算 A 2/1 exhaust r:Rare
TheNamedMoment 称名之刻 M 1/0 r:Ancient
NightLordsEdict 夜主的授记 P 1 innate r:Ancient
Phlogiston 燃素 S 0 exhaust r:Token
TribeOfSprings 流泉之众 P 2 r:Token
ChildrenOfEcho 回声之子 P 2/1 r:Token
LordOfSmoke 烟谜主 P 2 r:Token
HangingWoods 悬木人 P 2 r:Token
NationOfWolu 沃陆之邦 P 2 r:Token
FeatherFlowerGuild 花羽会 P 2 r:Token
UnitedFront 众志成城 P 0 r:Token
ReigniteWillBurnout 焚尽 S 0 r:Token
ReigniteWillSoulflame 炙魂祭 A 0 r:Token
""")

TRIBES = (
    "TribeOfSprings", "ChildrenOfEcho", "LordOfSmoke",
    "HangingWoods", "NationOfWolu", "FeatherFlowerGuild",
)

DRAFT_POOLS = {
    r: tuple(k for k, v in CARDS.items() if v.rarity == r)
    for r in ("Common", "Uncommon", "Rare", "Ancient")
}

POWER_AMOUNTS = {
    "LeyLineCommunion": (1, 1), "PyroArchonForm": (1, 1),
    "SacredFlameArena": (2, 3), "UndyingEmbers": (8, 12),
    "NameOfHumanity": (1, 1), "MoltenFlame": (1, 2),
    "SpeedUp": (1, 2), "Dragonheart": (1, 2), "EndlessTrack": (3, 5),
    "NightLordPact": (10, 10), "ScorchedEarth": (2, 2), "BurningHeart": (5, 7),
    "NatlanOath": (1, 2), "Kiongozi": (1, 1), "AshesToFlame": (1, 1),
}


def _card_pick_priority(s, c):
    """Heuristic for player-chosen draw/discard/exhaust selection inside a card effect."""
    d = CARDS.get(c.name)
    if d is None:
        return -100  # Status card
    base = {"P": 35, "A": 22, "M": 26, "S": 18}.get(d.kind, 0)
    if c.name in ("StrikeMavuika", "DefendMavuika"):
        base = 5
    elif c.name in ("SunfallSlash", "NightLordsEdict", "BurningHeart", "FullThrottle",
                    "Dragonheart", "NameOfHumanity", "MoltenFlame", "PyroArchonForm",
                    "BlazingReckoning", "SunsFall", "SoulBurst", "MotorViolence"):
        base += 20
    return base + 5 * c.up


def _witness_tribe(s, name):
    if "HeroesPilgrimage" in s.p and name not in s.pilgrim_witnessed:
        s.pilgrim_witnessed.add(name)
        if len(s.pilgrim_witnessed) >= 6 and not s.pilgrim_united:
            s.pilgrim_united = True
            s.play_from([s.card("UnitedFront")], 0, auto=True)


def resolve(s, c, target, x_val=0, auto=False):
    from engine import ALL, STATUS_NAMES
    n, u = c.name, c.up
    blessed = s.ns > 0

    def hit(base, times=1):
        for _ in range(times):
            s.hit(target, base)

    if n in POWER_AMOUNTS:
        s.power(n, POWER_AMOUNTS[n][u])
        return
    match n:
        case "StrikeMavuika": hit(5 + 3*u + 2*blessed)
        case "DefendMavuika": s.guard(4 + 3*u + 2*blessed)
        case "Liberation":
            s.area(1)
            s.gain(10)
        case "FateWeaverStrike":
            burst = s.can_pay(5)
            if burst:
                s.spend(5)
            hit(12 + 4*u + 8*burst)
        case "SideSlash":
            hit(10 + 3*u)
            if s.can_pay(10):
                s.spend(10)
                s.energy += 1 + u
        case "BladeWard":
            s.guard(13 + 5*u)
            s.gain(5 + 5*u)
        case "PhlogistonCondense":
            if blessed:
                s.gain(s.ns)
        case "GodNameRelease":
            s.area(8 + 3*u)
            if s.can_pay(10):
                s.spend(10)
                s.area(8 + 3*u)
                if not s.ns:
                    s.area(8 + 3*u)
        case "NightsoulWard": s.guard(5 + 3*u + s.spend(s.ns))
        case "BlazeAmbition":
            s.power(n, 1)
            s.p["ambition_gains"] = s.p.get("ambition_gains", ()) + (5 + 5*u,)
        case "BurningSky":
            chunks = min(s.ns // 5, 4)
            s.spend(chunks * 5)
            for _ in range(1 + chunks):
                s.random_hit(10 + 3*u)
        case "SunfallSlash": s.area(12 + 4*u + s.spend(s.ns)*(1 + u))
        case "NightLordsEdict":
            s.p[n] = 1
            s.gain(5)
        case "BlazingSun":
            hit(8 + 3*u)
            s.gain(5)
            if not blessed:
                hit(8 + 3*u)
        case "FlameBlossom":
            s.random_hit(13 + 5*u)
            s.draw(2)
        case "CrouchGuard":
            s.guard(8 + 3*u + (0 if blessed else 5 + 2*u))
            if not blessed:
                s.gain(5)
        case "GatheringSpark":
            s.guard(8 + 3*u)
            s.power(n, 1 + u)
        case "EmberGathering":
            s.gain(5 + 5*u)
            if not blessed:
                s.draw(1 + u)
        case "NightWarden":
            s.power(n, 1 + u)
            s.power("exit_block", 5 + 2*u)
        case "NightsoulForging":
            s.spend(5)
            s.draw(2 + u)
            if not s.ns:
                s.energy += 1
        case "ObsidianTome": s.power("tome_plus" if u else "tome", 1)
        case "PrairieFire": s.area(20 + 6*u)
        case "RekindledFlame": hit(8 + 3*u)
        case "SoulBurst": hit(8 + 2*u, 1 + s.entered)
        case "Phlogiston":
            s.gain(5)
            if s.fuel < s.fuel_limit:
                s.draw(1)
                s.heal(1 + u)
            else:
                s.capped += 1
            s.energy += s.motor
        case "EngineRoar": s.add_fuel(2, u)
        case "FlamestriderRush":
            hit(9 + 4*u)
            s.add_fuel(1, u, "top")
        case "Drift":
            s.drift += 1
            if s.can_pay(5):
                s.spend(5)
                s.draw(1)
        case "AncientNameRelease":
            s.add_fuel(1, u, "hand")
            if s.ancient:
                s.strength += s.ancient
                s.temp_strength += s.ancient
            s.ancient += 2 + u
        case "TailFlame": hit(16 + 4*u + 6*(s.bikes > 0))
        case "Accelerate": s.draw(3 + u)
        case "FlamestriderCharge": hit(16 + 4*u + (6 + 2*u)*s.fuel)
        case "Overload":
            for card in [card for card in s.drawpile if card.name == "Phlogiston"]:
                for pile in (s.drawpile, s.hand):
                    index = next((i for i, x in enumerate(pile) if x is card), None)
                    if index is not None:
                        s.play_from(pile, index, auto=True)
                        break
            s.add_fuel(1, u)
        case "FullThrottle":
            for _ in range(1 + s.bikes):
                s.area(14 + 4*u)
        case "MotorViolence":
            s.add_fuel(3, u)
            s.motor += 1
            if blessed:
                s.add_fuel(1, u, "hand")
        case "BurningStrike":
            s.lose(3 - blessed)
            hit(15 + 4*u)
        case "CompleteCombustion":
            s.lose(3)
            s.draw(2 + u + (s.ns > 0))
        case "Scarred":
            s.lose(3)
            s.guard(17 + 5*u)
        case "SoulBurn":
            s.lose(4)
            hit(10 + 3*u, 2)
        case "EmberSurvival":
            s.lose(3)
            s.guard(6 + 2*u)
        case "BurnOut": hit(20 + 6*u)
        case "SelfImmolation":
            s.power(n, 1)
            s.power("immolation_loss", 3 - u)
        case "TemperedBody":
            s.lose(5)
            s.strength += 4 + 2*u
        case "ObsidianPulse":
            hit(12 + 3*u)
            s.guard(12 + 3*u)
        case "DeathsThreshold":
            s.heal((4 + u) * (1 + (2*s.hp <= s.max_hp)) + 3*blessed)
        case "CrucibleOfLife" | "ResurrectionPoem": s.p[n] = 1
        case "ScorchingSoul":
            s.lose(6)
            hit(20 + 4*u)
            s.draw(2 + u + (s.ns > 0))
        case "DeathbedBlaze": hit((24 + 6*u)*(1 + (2*s.hp < s.max_hp)))

        # === Remaining 30 single-player draftable cards & tokens ===
        case "ObsidianMight":
            amt = (4 + 2*u) * (2 if s.ns >= 20 else 1)
            s.strength += amt
            s.temp_strength += amt
        case "FireWall":
            s.guard(7 + 3*u + (3 if blessed else 0))
            s.next_turn_draw += 2
        case "TwinFlame":
            hit(6 + 2*u, 3 if blessed else 2)
        case "AllFlameArmament":
            eff_x = x_val + u
            if eff_x > 0:
                s.add_fuel(2 * eff_x, 0)
                s.gain(5 * eff_x)
        case "StrifeFlame":
            hit(10 + 4*u)
            if s.ignited and s.extinguished and s.enemies[target].hp:
                s.enemies[target].stunned += 1
        case "SacredFlameLegacy":
            if s.drawpile:
                if s.imagined:
                    s.reveals += 1
                    s.to_hand(s.card("Unknown"))
                else:
                    idx = 0 if auto else max(range(len(s.drawpile)), key=lambda i: _card_pick_priority(s, s.drawpile[i]))
                    if idx >= len(s.drawpile) - s.known_top:
                        s.known_top -= 1
                    picked = s.drawpile.pop(idx)
                    if u and not picked.up and ALL[picked.name].rarity != "Status":
                        picked = picked._replace(up=1)
                    base_c = picked.temporary if picked.temporary >= 0 else (
                        ALL[picked.name].upgraded_cost if picked.up else ALL[picked.name].cost) + picked.growth
                    picked = picked._replace(temporary=max(0, base_c - 1))
                    s.to_hand(picked)
        case "FlawlessGuard":
            bonus = ((4 + u) if s.attacks_played > 0 else 0) + (3 if blessed else 0)
            s.guard(8 + 3*u + bonus)
        case "FuelDraw":
            s.draw(1 + u)
            if s.can_pay(10):
                s.spend(10)
                s.energy += 2
            else:
                s.gain(10)
        case "DuelStance":
            if blessed:
                s.guard(14 + 4*u)
            else:
                s.gain(5)
                s.draw(2 + u)
        case "FlameDance":
            b0 = s.block
            s.guard(10 + 4*u)
            gained = s.block - b0
            if s.can_pay(10):
                s.spend(10)
                if gained > 0:
                    s.next_turn_block += gained
        case "AshenPrice":
            if s.hand:
                moved = s.hand[:]
                s.hand.clear()
                for card in moved:
                    s.insert(card)
            if s.discard:
                s.drawpile.extend(s.discard)
                s.discard.clear()
                if not s.imagined:
                    s.rng.shuffle(s.drawpile)
                s.known_top = 0
                et = s.p.get("EndlessTrack", 0)
                if et:
                    s.add_fuel(et)
            s.heal(5)
            s.draw(5)
        case "UnquenchedEmber":
            hit(7 + 2*u + (1 if blessed else 0))
        case "FlintStrike":
            hits = 3 if s.extinguished else 2
            dmg = 6 + 2*u
            e = s.enemies[target]
            for _ in range(hits):
                if not e.hp or not s.hp:
                    break
                blk_before = e.block
                s.hit(target, dmg)
                blocked = blk_before - e.block
                if blocked > 0 and e.hp and s.hp:
                    extra_blk = min(e.block, blocked)
                    e.block -= extra_blk
                    overflow = (blocked - extra_blk) // 2
                    if overflow > 0:
                        s.damage_enemy(e, overflow, powered=False)
        case "HeroicFlame":
            s.area(s.ns // 2)
        case "WhoDaresStop":
            queued = [card for pile in (s.drawpile, s.discard) for card in pile
                      if card.name != "WhoDaresStop" and "bike" in CARDS.get(card.name, Definition("", "", 0, 0, frozenset())).flags]
            for card in queued:
                if not s.hp or s.won:
                    break
                for pile in (s.drawpile, s.discard):
                    idx = next((i for i, x in enumerate(pile) if x is card), None)
                    if idx is not None:
                        tgt = s.auto_target(card)
                        s.play_from(pile, idx, target=tgt, auto=True)
                        break
        case "NingningXiuxiu":
            s.power("ning_plus" if u else "ning_norm", 2)
        case "StrongestName":
            limit = 2 + u
            if s.turn <= limit:
                s.strongest_limit = max(s.strongest_limit, limit)
                s.strongest_gain = max(s.strongest_gain, 2)
        case "NightbreakFlame":
            non_skills = [i for i, x in enumerate(s.drawpile)
                          if x.name not in CARDS or CARDS[x.name].kind != "S"]
            if not auto:
                non_skills.sort(key=lambda i: _card_pick_priority(s, s.drawpile[i]))
                non_skills = [i for i in non_skills if _card_pick_priority(s, s.drawpile[i]) <= 5]
            for idx in sorted(non_skills[:3], reverse=True):
                if idx >= len(s.drawpile) - s.known_top:
                    s.known_top -= 1
                s.exhaust.append(s.drawpile.pop(idx))
                s.discard.append(s.card("Phlogiston", u))
        case "NightLordsGift":
            s.gain(30 + 10*u)
        case "PhlogistonSurge":
            s.draw(3 + 2*u)
            s.energy += 3
            if s.can_pay(20):
                s.spend(20)
                s.draw(3 + 2*u)
                s.energy += 3
        case "UnstableBurning":
            s.lose(2)
            s.heal(1)
            s.draw(2 + u)
        case "ShatterDespair":
            if not auto and not s.extra_turn_granted:
                s.extra_turn_pending = True
        case "ReigniteWill":
            s.to_hand(s.card("ReigniteWillBurnout", u))
            s.to_hand(s.card("ReigniteWillSoulflame", u))
        case "ReigniteWillBurnout":
            for pile in (s.drawpile, s.hand, s.discard):
                for i in reversed(range(len(pile))):
                    if pile[i].name in STATUS_NAMES:
                        if pile is s.drawpile and i >= len(pile) - s.known_top:
                            s.known_top -= 1
                        s.exhaust.append(pile.pop(i))
                        s.guard(12 + 4*u)
        case "ReigniteWillSoulflame":
            s.lose(3)
            hit(30 + 6*u)
        case "HeroesPilgrimage":
            s.p["HeroesPilgrimage"] = 1
        case "TribeOfSprings":
            s.heal(10 + 3*u)
            s.draw(2 + u)
            _witness_tribe(s, n)
        case "ChildrenOfEcho":
            for pile in (s.hand, s.drawpile, s.discard):
                for i, x in enumerate(pile):
                    if not x.up and ALL[x.name].rarity != "Status":
                        pile[i] = x._replace(up=1)
            _witness_tribe(s, n)
        case "LordOfSmoke":
            playable = [i for i, x in enumerate(s.discard) if ALL[x.name].kind != "X"]
            if not auto:
                playable.sort(key=lambda i: _card_pick_priority(s, s.discard[i]), reverse=True)
            picked = [s.discard[i] for i in playable[:3 + u]]
            for card in picked:
                if not s.hp or s.won:
                    break
                idx = next((i for i, x in enumerate(s.discard) if x is card), None)
                if idx is not None:
                    tgt = s.auto_target(card)
                    s.play_from(s.discard, idx, target=tgt, auto=True)
            _witness_tribe(s, n)
        case "HangingWoods":
            s.dex += 5
            skills = [k for k, v in CARDS.items() if v.kind == "S" and v.rarity in ("Common", "Uncommon", "Rare") and k not in ("DeathsThreshold", "AshenPrice", "ShatterDespair")]
            for _ in range(3):
                if s.imagined:
                    s.reveals += 1
                    s.to_hand(s.card("Unknown"))
                else:
                    s.to_hand(s.card(s.rng.choice(skills), u, 0))
            _witness_tribe(s, n)
        case "NationOfWolu":
            s.strength += 5
            attacks = [k for k, v in CARDS.items() if v.kind in ("A", "M") and v.rarity in ("Common", "Uncommon", "Rare")]
            for _ in range(3):
                if s.imagined:
                    s.reveals += 1
                    s.to_hand(s.card("Unknown"))
                else:
                    s.to_hand(s.card(s.rng.choice(attacks), u, 0))
            _witness_tribe(s, n)
        case "FeatherFlowerGuild":
            s.add_fuel(3, u, "hand")
            s.add_fuel(3, u, "random")
            s.gain(25 + 5*u)
            _witness_tribe(s, n)
        case "UnitedFront":
            powers = [k for k, v in CARDS.items()
                      if v.kind == "P" and v.rarity in ("Common", "Uncommon", "Rare")
                      and k not in ("HeroesPilgrimage", "StrongestName")]
            for pname in powers:
                if not s.hp or s.won:
                    break
                s.play_from([s.card(pname, u)], 0, auto=True)
        case "StubbornStruggle":
            has_status = any(x.name in STATUS_NAMES for x in s.hand)
            base = (36 + 4*u) if has_status else (9 + 3*u)
            hit(base + (4 if blessed else 0))
        case "SunsFall":
            hit(s.gained)
        case "BlazingReckoning":
            hit((s.run_hp_lost + s.gross_loss) // 2)
        case "TheNamedMoment":
            s.area(20)
            s.gain(20)
        case _:
            raise KeyError(n)
