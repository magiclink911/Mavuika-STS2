"""Matched add-one-in study. Run from tools/sim with python drift_experiment.py."""
import argparse
import math
import random
from multiprocessing import Pool
from statistics import mean, stdev

from analyze_cards import TrackedCombat
from bot import take_turn
from decks import DECKS
from engine import Card

CASES = (("starter", "act1_elite"), ("switch2", "act2_elite"),
         ("soul2", "act2_elite"), ("bike2", "act2_elite"),
         ("switch3", "act3_boss"), ("soul3", "act3_boss"), ("bike3", "act3_boss"))


def trial(job):
    name, arena, seed = job
    deck = DECKS[name]
    base = [card for card in deck.cards if card.rstrip("+") != "Drift"]
    # Preserve the order of every other card, enemy rolls and initial combat RNG.
    out = []
    for version in (None, 0, 1):
        s = TrackedCombat(base, arena, seed, deck.energy, deck.relics)
        if version is not None:
            insert_at = random.Random(seed ^ 0xD12F7).randrange(len(base) + 1)
            s.drawpile.insert(insert_at, Card("Drift", version))
        while s.hp and not s.won and s.turn < 50:
            s.start()
            take_turn(s)
            if s.won or not s.hp:
                break
            s.end_player()
            if s.won or not s.hp:
                break
            s.enemy_turn()
        out.append((int(s.won), s.hp, s.stats["Drift"]["plays"], s.stats["Drift"]["seen"]))
    return out


def main():
    cli = argparse.ArgumentParser()
    cli.add_argument("--seeds", type=int, default=96)
    cli.add_argument("--workers", type=int, default=8)
    args = cli.parse_args()
    with Pool(args.workers) as pool:
        for name, arena in CASES:
            runs = pool.map(trial, [(name, arena, seed) for seed in range(73000, 73000 + args.seeds)])
            print(name, arena, "base wins", sum(r[0][0] for r in runs), "/", len(runs), flush=True)
            for i in (1, 2):
                win = [100 * (r[i][0] - r[0][0]) for r in runs]
                hp = [r[i][1] - r[0][1] for r in runs]
                print("  ", ("Drift", "Drift+")[i-1],
                      "win pp %.2f; hp %.2f +/- %.2f; wins gained/lost %d/%d; plays/seen %d/%d"
                      % (mean(win), mean(hp), 1.96*stdev(hp)/math.sqrt(len(hp)),
                         win.count(100), win.count(-100),
                         sum(r[i][2] for r in runs), sum(r[i][3] for r in runs)), flush=True)


if __name__ == "__main__":
    main()
