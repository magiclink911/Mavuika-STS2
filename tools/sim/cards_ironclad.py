"""STS2 0.111.x Ironclad benchmark & drafting pool (29 draftable + 3 basic)."""
from cards_mavuika import catalogue

CARDS = catalogue("""
StrikeIronclad 打击 A 1 r:Basic
DefendIronclad 防御 S 1 r:Basic
Bash 痛击 A 2 r:Basic
PommelStrike 剑柄打击 A 1 r:Common
ShrugItOff 耸肩无视 S 1 r:Common
TwinStrike 双重打击 A 1 r:Common
Anger 愤怒 A 0 r:Common
Thunderclap 雷霆一击 M 1 r:Common
Breakthrough 突破 M 1 r:Common
IronWave 铁斩波 A 1 r:Common
SwordBoomerang 飞剑回旋 M 1 r:Common
BodySlam 全身撞击 A 1/0 r:Common
TrueGrit 坚守阵地 S 1 r:Common
Inflame 燃烧 P 1 r:Uncommon
Uppercut 上勾拳 A 2 r:Uncommon
FlameBarrier 火焰屏障 S 2 r:Uncommon
Bludgeon 重锤 A 3 r:Uncommon
BattleTrance 战斗专注 S 0 r:Uncommon
Bloodletting 放血 S 0 r:Uncommon
Rupture 撕裂 P 1 r:Uncommon
Whirlwind 旋风斩 M 0 xcost r:Uncommon
Hemokinesis 御血术 A 1 r:Uncommon
FightMe 来战 A 2 r:Uncommon
BloodWall 血墙 S 2 r:Common
FeelNoPain 无惧疼痛 P 1 r:Uncommon
Offering 祭品 S 0 exhaust r:Rare
Impervious 岿然不动 S 2 exhaust r:Rare
DemonForm 恶魔形态 P 3 r:Rare
Barricade 壁垒 P 3/2 r:Rare
Dominate 支配 S 1 aimed exhaust r:Rare
Brand 烙印 S 0 r:Rare
Feed 狂宴 A 1 exhaust r:Rare
""")

DRAFT_POOLS = {
    r: tuple(k for k, v in CARDS.items() if v.rarity == r)
    for r in ("Common", "Uncommon", "Rare")
}


def exhaust_priority(card):
    if card.name in ("Dazed", "Burn", "Wither", "Wound"):
        return 0
    return 1 if card.name in ("StrikeIronclad", "DefendIronclad") else 5


def resolve(s, c, target, x_val=0, auto=False):
    u = c.up
    match c.name:
        case "StrikeIronclad": s.hit(target, 6 + 3*u)
        case "DefendIronclad": s.guard(5 + 3*u)
        case "Bash":
            s.hit(target, 8 + 2*u)
            s.debuff(target, "vulnerable", 2 + u)
        case "PommelStrike":
            s.hit(target, 9 + u)
            s.draw(1 + u)
        case "ShrugItOff":
            s.guard(8 + 3*u)
            s.draw(1)
        case "TwinStrike":
            for _ in range(2):
                s.hit(target, 5 + 2*u)
        case "Anger":
            s.hit(target, 6 + 2*u)
            s.discard.append(c.clean())
        case "Thunderclap":
            s.area(4 + 3*u)
            for i, enemy in enumerate(s.enemies):
                if enemy.hp:
                    s.debuff(i, "vulnerable", 1)
        case "Breakthrough":
            s.lose(1)
            s.area(9 + 4*u)
        case "IronWave":
            s.guard(5 + 2*u)
            s.hit(target, 5 + 2*u)
        case "SwordBoomerang":
            for _ in range(3 + u):
                s.random_hit(3)
        case "BodySlam":
            s.hit(target, s.block)
        case "TrueGrit":
            s.guard(7 + 2*u)
            if s.hand:
                idx = min(range(len(s.hand)), key=lambda i: exhaust_priority(s.hand[i]))
                if not u and len(set(s.hand)) > 1:
                    s.reveals += 1
                    s.random_choices += 1
                if not u and not s.imagined:
                    idx = s.rng.randrange(len(s.hand))
                ex = s.hand.pop(idx)
                s.exhaust.append(ex.clean())
                fnp = s.p.get("FeelNoPain", 0)
                if fnp:
                    s.block += fnp
        case "Inflame": s.strength += 2 + u
        case "Uppercut":
            s.hit(target, 13)
            for key in ("weak", "vulnerable"):
                s.debuff(target, key, 1 + u)
        case "FlameBarrier":
            s.guard(12 + 4*u)
            s.thorns += 4 + 2*u
        case "Bludgeon": s.hit(target, 32 + 10*u)
        case "BattleTrance":
            s.draw(3 + u)
            s.no_draw = True
        case "Offering":
            s.lose(6)
            s.energy += 2
            s.draw(3 + 2*u)
        case "Impervious": s.guard(30 + 10*u)
        case "DemonForm": s.power(c.name, 3 + u)
        case "Bloodletting":
            s.lose(3)
            s.energy += 2 + u
        case "Rupture": s.power(c.name, 1 + u)
        case "Whirlwind":
            for _ in range(x_val):
                s.area(5 + 3*u)
        case "Hemokinesis":
            s.lose(2)
            s.hit(target, 15 + 5*u)
        case "FightMe":
            for _ in range(2):
                s.hit(target, 5 + u)
            s.strength += 3 + u
            s.enemies[target].strength += 1
        case "BloodWall":
            s.lose(2)
            s.guard(16 + 4*u)
        case "FeelNoPain": s.power("FeelNoPain", 3 + u)
        case "Barricade": s.p["Barricade"] = 1
        case "Dominate":
            s.debuff(target, "vulnerable", 1 + u)
            s.strength += s.enemies[target].vulnerable
        case "Brand":
            s.lose(1)
            if s.hand:
                idx = min(range(len(s.hand)), key=lambda i: exhaust_priority(s.hand[i]))
                s.exhaust.append(s.hand.pop(idx).clean())
                s.block += s.p.get("FeelNoPain", 0)
            s.strength += 1 + u
        case "Feed":
            e = s.enemies[target]
            was_alive = e.hp > 0
            s.hit(target, 10 + 2*u)
            if was_alive and e.hp == 0:
                bonus = 3 + u
                s.max_hp += bonus
                s.heal(bonus)
        case _:
            raise KeyError(c.name)
