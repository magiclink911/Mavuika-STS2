"""A0 intent machines extracted from STS2 sts2.dll. Intent amounts are per hit, before Strength and Weak."""
from dataclasses import dataclass

ENCOUNTERS = (
    "act1_single", "act1_group", "act1_normal", "act1_elite", "act1_boss",
    "act2_normal", "act2_elite", "act2_boss",
    "act3_normal", "act3_elite", "act3_boss",
    "dummy_5t", "dummy_10t",
)

MOVES = {
    "Nibbit": (("猛撞", 12, 1), ("切割", 6, 1), ("嘶吼", 0, 0)),
    "Mawler": (("抓挠", 4, 2), ("撕裂", 14, 1), ("咆哮", 0, 0)),
    "BygoneEffigy": (("沉睡", 0, 0), ("苏醒", 0, 0), ("斩击", 13, 1)),
    "Vantom": (("墨渍", 7, 1), ("墨枪", 6, 2), ("肢解", 26, 1), ("蓄势", 0, 0)),
    "HunterKiller": (("软化黏液", 0, 0), ("撕咬", 17, 1), ("三连穿刺", 7, 3)),
    "Entomancer": (("蜂群", 3, 7), ("长矛", 18, 1), ("信息素", 0, 0)),
    "TheInsatiable": (("流沙化", 0, 0), ("甩击", 8, 2), ("扑咬", 28, 1), ("垂涎", 0, 0), ("甩击", 8, 2)),
    "FrogKnight": (("舌鞭", 13, 1), ("制裁", 21, 1), ("为了女王", 0, 0), ("甲虫冲锋", 35, 1)),
    "MechaKnight": (("冲锋", 25, 1), ("火焰喷射", 8, 1), ("蓄力", 0, 0), ("重劈", 35, 1)),
    "Aeonglass": (("退潮", 22, 1), ("眼部激光", 11, 2), ("烈度递增", 0, 0)),
    "Dummy": (("静止", 0, 0),),
}


@dataclass
class Enemy:
    name: str
    hp: int
    max_hp: int = 0
    phase: int = 0
    block: int = 0
    strength: int = 0
    weak: int = 0
    vulnerable: int = 0
    slow: int = 0
    hive: int = 0
    artifact: int = 0
    stunned: int = 0
    wither_level: int = 0
    clock: int = 0
    slippery: int = 0
    plating: int = 0
    sandpit: int = 0
    consecutive: int = 1
    roared: bool = False
    charged: bool = False

    def __post_init__(self):
        if not self.max_hp:
            self.max_hp = self.hp
        if self.plating:
            self.block = self.plating

    @property
    def intent(self):
        return MOVES[self.name][self.phase]

    def attack(self, vulnerable=0):
        _, base, count = self.intent
        if self.stunned or not self.hp:
            return 0, 0
        return max(0, base + self.strength)*(3 if self.weak else 4)*(3 if vulnerable else 2)//8, count

    def act(self, s):
        move, _, _ = self.intent
        if self.stunned:
            self.stunned -= 1
        else:
            amount, count = self.attack(s.vulnerable)
            for _ in range(count):
                if not self.hp or not s.hp:
                    return
                s.receive(amount, "enemy")
                if s.thorns:
                    s.damage_enemy(self, s.thorns, False)
            if not self.hp or not s.hp:
                return
            match move:
                case "切割": self.block += 5
                case "嘶吼": self.strength += 2
                case "咆哮":
                    s.vulnerable += 3
                    self.roared = True
                case "苏醒": self.strength += 10
                case "肢解":
                    for _ in range(3):
                        s.discard.append(s.card("Wound"))
                case "蓄势": self.strength += 2
                case "软化黏液": s.tender = True
                case "信息素":
                    self.strength += 1 if self.hive < 3 else 2
                    self.hive = min(3, self.hive + 1)
                case "流沙化":
                    self.sandpit = 4
                    for _ in range(3):
                        s.insert(s.card("FranticEscape"))
                        s.discard.insert(s.rng.randrange(len(s.discard) + 1), s.card("FranticEscape"))
                case "垂涎": self.strength += 2
                case "舌鞭": s.frail += 2
                case "为了女王": self.strength += 5
                case "甲虫冲锋": self.charged = True
                case "火焰喷射":
                    for _ in range(4):
                        s.to_hand(s.card("Burn"))
                case "蓄力":
                    self.block += 15
                    self.strength += 5
                case "退潮": self.block += 33
                case "烈度递增":
                    self.strength += 3 + self.wither_level
                    self.wither_level += 1
                    for pile in s.piles():
                        for i, c in enumerate(pile):
                            if c.name == "Wither":
                                pile[i] = c._replace(up=c.up + 1)
                    s.discard.append(s.card("Wither", self.wither_level))
        if self.plating:
            self.block += self.plating
        self.weak = max(0, self.weak - 1)
        self.vulnerable = max(0, self.vulnerable - 1)

        if self.name == "Mawler":
            options = [i for i in (0, 1, 2) if i != self.phase and (i != 2 or not self.roared)]
            self.phase = s.rng.choice(options)
        elif self.name == "HunterKiller":
            options = [i for i in (1, 2)
                       if i != self.phase or (i == 2 and self.consecutive < 2)]
            phase = s.rng.choice(options)
            self.consecutive = self.consecutive + 1 if self.phase == phase else 1
            self.phase = phase
        elif self.name == "FrogKnight":
            if self.phase == 0:
                self.phase = 1
            elif self.phase == 1:
                self.phase = 2
            elif self.phase == 2:
                self.phase = 3 if (not self.charged and self.hp < self.max_hp // 2) else 0
            else:
                self.phase = 0
        else:
            self.phase += 1
            if self.phase == len(MOVES[self.name]):
                self.phase = {"BygoneEffigy": 2, "MechaKnight": 1, "TheInsatiable": 1}.get(self.name, 0)


def encounter(name, rng, ascension=0):
    if ascension != 0:
        raise ValueError("规格仅提供 A0，未校准其他进阶数值")
    if name in ("act1_single", "act1_group"):
        return [Enemy("Nibbit", rng.randrange(5) + 42, phase=phase)
                for phase in ((0,) if name == "act1_single" else (1, 2))]
    if name in ("dummy_5t", "dummy_10t"):
        return [Enemy("Dummy", 9999)]
    table = {
        "act1_normal": ("Mawler", 72, {}),
        "act1_elite": ("BygoneEffigy", 127, {}),
        "act1_boss": ("Vantom", 173, {"slippery": 8}),
        "act2_normal": ("HunterKiller", 121, {}),
        "act2_elite": ("Entomancer", 145, {"hive": 1}),
        "act2_boss": ("TheInsatiable", 321, {}),
        "act3_normal": ("FrogKnight", 191, {"plating": 15}),
        "act3_elite": ("MechaKnight", 300, {"artifact": 3}),
        "act3_boss": ("Aeonglass", 512, {"artifact": 3}),
    }
    key, hp, extra = table[name]
    return [Enemy(key, hp, **extra)]
