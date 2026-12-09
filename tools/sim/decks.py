"""Fixed full-health benchmark loadouts. '+' marks an upgraded physical card."""
from dataclasses import dataclass
from engine import HEART, BURNING, SUNS, BLOOD


@dataclass(frozen=True)
class Deck:
    cards: tuple
    energy: int
    relics: tuple
    label: str
    act: int


DECKS = {}
MV = ["StrikeMavuika"]*4 + ["DefendMavuika"]*4 + ["Liberation", "FateWeaverStrike"]
IC = ["StrikeIronclad"]*5 + ["DefendIronclad"]*4 + ["Bash"]
DECKS["starter"] = Deck(tuple(MV), 3, (HEART,), "玛薇卡初始", 1)
DECKS["iron1"] = Deck(tuple(IC), 3, (BLOOD,), "铁甲初始", 1)

# Midgame: remove one Strike. Late: remove one more Strike and one Defend,
# upgrade two existing cards, then add six rewards. Same removal budget for iron.
BUILDS = {
    "soul": ("蓄魂", "SideSlash BladeWard EmberGathering+ PhlogistonCondense GodNameRelease NightsoulWard BlazingSun CrouchGuard SunfallSlash+",
             "PhlogistonCondense Liberation", "PyroArchonForm LeyLineCommunion+ BladeWard BurningSky NightLordsEdict GatheringSpark"),
    "switch": ("熄燃", "BlazingSun+ FlameBlossom CrouchGuard NightsoulForging EmberGathering+ GodNameRelease NightWarden UndyingEmbers SideSlash",
               "Liberation FlameBlossom", "SacredFlameArena+ NameOfHumanity MoltenFlame PrairieFire RekindledFlame SoulBurst"),
    "bike": ("驰轮车", "EngineRoar FlamestriderRush+ Drift TailFlame CrouchGuard AncientNameRelease GatheringSpark Overload+ Accelerate",
             "Liberation Drift", "FullThrottle+ SpeedUp Dragonheart FlamestriderCharge MotorViolence EndlessTrack"),
    "blood": ("自残", "BurningStrike Scarred+ SoulBurn EmberSurvival BurnOut CompleteCombustion CrouchGuard DeathsThreshold+ ObsidianPulse",
              "Liberation EmberSurvival", "BurningHeart+ NightLordPact ScorchedEarth ScorchingSoul CrucibleOfLife TemperedBody"),
    "iron": ("铁甲", "PommelStrike+ ShrugItOff TwinStrike Anger Inflame+ Uppercut FlameBarrier BattleTrance Bloodletting",
             "Bash FlameBarrier", "DemonForm Offering Impervious Bludgeon+ Rupture ShrugItOff")
}

for key, (label, mid, upgrades, late) in BUILDS.items():
    iron = key == "iron"
    strike = "StrikeIronclad" if iron else "StrikeMavuika"
    defend = "DefendIronclad" if iron else "DefendMavuika"
    cards = list(IC if iron else MV)
    cards.remove(strike)
    cards.extend(mid.split())
    relics = (BLOOD,) if iron else (HEART,)
    DECKS[key+"2"] = Deck(tuple(cards), 3, relics, label+"中期", 2)
    cards.remove(strike)
    cards.remove(defend)
    for name in upgrades.split():
        cards[cards.index(name)] = name+"+"
    cards.extend(late.split())
    DECKS[key+"3"] = Deck(tuple(cards), 4, relics, label+"成型", 3)
    if not iron:
        DECKS[key+"3_fire"] = Deck(tuple(cards), 4, (BURNING,), label+"·燃烧神心", 3)
        DECKS[key+"3_suns"] = Deck(tuple(cards), 4, (HEART, SUNS), label+"·焚曜千阳", 3)


def cases():
    for name, deck in DECKS.items():
        arenas = {1: ("act1_single", "act1_group", "act1_elite"),
                  2: ("act2_elite",), 3: ("act3_elite", "act3_boss", "dummy_5t")}[deck.act]
        for arena in arenas:
            yield name, arena

