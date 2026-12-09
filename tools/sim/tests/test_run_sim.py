"""Unit tests for the 30 newly added Mavuika cards, new STS2 run enemies,
cross-combat persistence (BlazingReckoning / StrongestName), TrackedCombat parity,
STS2 CardRarityOdds, and full 3-Act run simulation.
"""
import random
import re
from unittest.mock import Mock, patch
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

import cards_mavuika
import cards_ironclad
import bot
from analyze_cards import TrackedCombat, verify_parity
from drafter import choose_draft, score_card_offer
from bot import take_turn
from engine import ALL, BLOOD, HEART, Card, Combat
from run_engine import MV_STARTER, first_offer_effects, RarityOdds, roll_card_reward, simulate_run


def make_state(ns=0, arena="dummy_5t", **kw):
    s = Combat([], arena, seed=0, relics=(), **kw)
    s.ns = s.gained = ns
    s.energy = 10
    s.turn = 1
    return s


def play(s, name, up=0, target=0):
    s.hand.append(Card(name, up))
    s.play_from(s.hand, len(s.hand) - 1, target)


class NewCardsAndCrossCombat(unittest.TestCase):
    def test_blazing_reckoning_half_run_hp_lost(self):
        s = make_state(10, run_hp_lost=41)
        s.lose(4)  # total run HP lost = 45 -> floor(45 / 2) = 22; * 1.10 = floor(24.2) = 24
        play(s, "BlazingReckoning")
        self.assertEqual(s.damage, 24)
        self.assertIn(Card("BlazingReckoning"), s.exhaust)

    def test_strongest_name_win_window_and_timeout(self):
        s = make_state(0, arena="act1_single")
        s.turn = 2
        play(s, "StrongestName", 0)  # limit = 2
        s.enemies[0].hp = 0
        s.reward()
        self.assertEqual(s.strongest_earned, 2)

        # Turn 3 with unupgraded StrongestName fails (no reward)
        s2 = make_state(0, arena="act1_single")
        s2.turn = 3
        play(s2, "StrongestName", 0)
        s2.enemies[0].hp = 0
        s2.reward()
        self.assertEqual(s2.strongest_earned, 0)

        # Turn 3 with upgraded StrongestName+ succeeds (limit = 3)
        s3 = make_state(0, arena="act1_single")
        s3.turn = 3
        play(s3, "StrongestName", 1)
        s3.enemies[0].hp = 0
        s3.reward()
        self.assertEqual(s3.strongest_earned, 2)

    def test_flint_strike_double_block_and_overflow(self):
        s = make_state(0)
        s.enemies[0].block = 9
        # 2 hits of 6:
        # Hit 1: deals 6 to block (block 9->3), extra_blk = min(3, 6) = 3 (block 3->0),
        # overflow = (6 - 3) // 2 = 1 HP damage!
        # Hit 2: block is 0 -> 6 HP damage. Total HP damage = 7.
        play(s, "FlintStrike", 0)
        self.assertEqual((s.enemies[0].block, s.damage), (0, 7))

    def test_firewall_and_flamedance_next_turn_carry(self):
        s = make_state(10)
        play(s, "FireWall")  # 7 + 3 blessed = 10 blk, next_turn_draw = 2
        play(s, "FlameDance")  # 10 blk, burst 10 -> next_turn_block = 10
        self.assertEqual((s.block, s.ns, s.next_turn_draw, s.next_turn_block), (20, 0, 2, 10))
        s.drawpile = [Card("StrikeMavuika") for _ in range(10)]
        s.end_player()
        s.start()
        self.assertEqual((s.block, len(s.hand)), (10, 7))

    def test_all_flame_armament_x_cost_and_upgrade(self):
        s = make_state(0)
        s.energy = 2
        play(s, "AllFlameArmament", 1)  # eff_x = 2 + 1 = 3 -> 6 Phlogiston, +15 NS
        self.assertEqual((s.energy, s.ns, sum(c.name == "Phlogiston" for c in s.drawpile)), (0, 15, 6))

    def test_strife_flame_stuns_on_ignite_and_extinguish(self):
        s = make_state(0, arena="act1_single")
        s.gain(5)
        s.spend(5)
        play(s, "StrifeFlame")
        self.assertEqual(s.enemies[0].stunned, 1)

    def test_shatter_despair_extra_turn_then_doom(self):
        s = make_state(0, arena="act1_single")
        play(s, "ShatterDespair")
        s.end_player()
        self.assertTrue(s.skip_enemy_turn)
        self.assertTrue(s.doomed_turn)
        hp_before = s.hp
        s.enemy_turn()  # skipped!
        self.assertEqual(s.hp, hp_before)
        s.end_player()  # enemy still alive -> player dies
        self.assertEqual((s.hp, s.suicide), (0, True))

    def test_vantom_slippery_and_frog_knight_plating(self):
        s = make_state(0, arena="act1_boss")
        self.assertEqual((s.enemies[0].hp, s.enemies[0].slippery), (173, 8))
        play(s, "TheNamedMoment")  # 20 dmg capped to 1 by Slippery!
        self.assertEqual((s.enemies[0].hp, s.enemies[0].slippery, s.ns), (172, 7, 20))

        f = make_state(0, arena="act3_normal")
        self.assertEqual((f.enemies[0].block, f.enemies[0].plating), (15, 15))
        f.turn = 2
        f.enemy_turn()
        self.assertEqual(f.enemies[0].plating, 14)

    def test_kiongozi_exhausts_status_and_gains_energy(self):
        s = make_state(0)
        s.drawpile = [Card("StrikeMavuika") for _ in range(7)]
        s.discard = [Card("Wound")]
        play(s, "Kiongozi")
        s.start()
        self.assertEqual(s.energy, 4)
        self.assertIn(Card("Wound"), s.exhaust)

    def test_pilgrimage_six_tribes_creates_united_front(self):
        s = make_state(0)
        s.energy = 20
        play(s, "HeroesPilgrimage")
        for tribe in cards_mavuika.TRIBES:
            play(s, tribe)
        self.assertTrue(s.pilgrim_united)
        self.assertIn("MoltenFlame", s.p)
        self.assertFalse(any(c.name == "UnitedFront" for pile in s.piles() for c in pile))


class RunEngineAndParity(unittest.TestCase):
    def test_sts2_rarity_odds_growth_and_reset(self):
        rng = random.Random(42)
        odds = RarityOdds(rng)
        self.assertAlmostEqual(odds.offset, -0.05)
        self.assertEqual(odds.roll("boss"), "Rare")
        self.assertAlmostEqual(odds.offset, -0.05)
        # Force non-rare growth up to cap 0.40
        odds.offset = 0.395
        r = odds.roll("regular")
        if r != "Rare":
            self.assertAlmostEqual(odds.offset, 0.40)

    def test_reward_has_three_unique_cards(self):
        rng = random.Random(7)
        odds = RarityOdds(rng)
        opts = roll_card_reward(odds, cards_mavuika.DRAFT_POOLS, rng, 3, "regular")
        self.assertEqual(len(opts), 3)
        self.assertEqual(len(set(opts)), 3)

    def test_tracked_combat_matches_base_combat_on_new_cards_and_enemies(self):
        deck = ["StrikeMavuika", "DefendMavuika", "Liberation", "FireWall", "FlameDance",
                "TwinFlame", "FlintStrike", "FlawlessGuard", "FuelDraw", "ObsidianMight",
                "AllFlameArmament", "NingningXiuxiu", "NatlanOath", "BlazingReckoning", "TheNamedMoment"]
        for arena in ("act1_boss", "act2_normal", "act3_normal"):
            a = Combat(deck, arena, seed=11, energy=3, relics=(HEART,), run_hp_lost=40, perm_strength=2)
            b = TrackedCombat(deck, arena, seed=11, energy=3, relics=(HEART,), run_hp_lost=40, perm_strength=2)
            for s in (a, b):
                for _ in range(4):
                    if not s.hp or s.won:
                        break
                    s.start()
                    take_turn(s)
                    if not s.hp or s.won:
                        break
                    s.end_player()
                    if not s.hp or s.won:
                        break
                    s.enemy_turn()
            self.assertEqual((a.hp, a.ns, a.damage, a.gross_loss, a.enemies[0].hp),
                             (b.hp, b.ns, b.damage, b.gross_loss, b.enemies[0].hp))

    def test_deterministic_full_3act_run_smoke(self):
        r1 = simulate_run("mavuika", seed=123, temperature=0.6, beam_width=4, record_log=True)
        r2 = simulate_run("mavuika", seed=123, temperature=0.6, beam_width=4, record_log=True)
        self.assertEqual((r1["floors"], r1["cleared"], r1["final_hp"], r1["deck"]),
                         (r2["floors"], r2["cleared"], r2["final_hp"], r2["deck"]))
        self.assertGreater(len(r1["offers"]), 0)
        ic = simulate_run("ironclad", seed=123, temperature=0.6, beam_width=4)
        self.assertGreater(ic["floors"], 0)


class RapunzelAuditRegressions(unittest.TestCase):
    def test_drift_stacks_discount_and_tracks_energy_saved(self):
        s = TrackedCombat([], "dummy_5t", seed=0, energy=5, relics=())
        s.turn = 1
        s.hand = [Card("Drift"), Card("Drift"), Card("FullThrottle")]  # 3-cost bike AoE
        s.play_from(s.hand, 0)
        s.play_from(s.hand, 0)
        self.assertEqual(s.drift, 2)
        self.assertEqual(s.cost(s.hand[0]), 1)
        s.play_from(s.hand, 0)
        self.assertEqual(s.drift, 0)
        self.assertEqual(s.stats["Drift"]["energy_saved"], 2)

    def test_bot_values_retained_drift_plus_over_blank_discard(self):
        s = Combat([], "act2_elite", seed=0, energy=0, relics=())
        s.turn = 1
        s.hand = [Card("Drift", 1)]  # 0-cost Retain+, 0 NS, no bike in hand -> keep in hand!
        s.drawpile = [Card("TailFlame"), Card("StrikeMavuika")]
        s.ns = 0
        seq = bot.plan(s)
        self.assertEqual(seq, ())  # Should retain Drift+ instead of wasting it for nothing

    def test_insatiable_sandpit_and_frantic_escape_cost_growth(self):
        s = Combat(["StrikeMavuika"] * 5, "act2_boss", seed=0, energy=5, relics=())
        s.start()
        s.end_player()
        s.enemy_turn()  # Turn 1 LiquefyGround -> sandpit=4 and inserts 3+3 FranticEscape
        self.assertEqual(s.enemies[0].sandpit, 4)
        escapes = [c for pile in s.piles() for c in pile if c.name == "FranticEscape"]
        self.assertEqual(len(escapes), 6)
        s.hand = [Card("FranticEscape")]
        s.energy = 5
        self.assertEqual(s.cost(s.hand[0]), 1)
        s.play_from(s.hand, 0)
        self.assertEqual(s.enemies[0].sandpit, 5)
        self.assertEqual(s.discard[-1].growth, 1)
        self.assertEqual(s.cost(s.discard[-1]), 2)

    def test_strongest_name_played_by_bot_before_lethal(self):
        s = Combat([], "act1_single", seed=0, energy=3, relics=())
        s.turn = 1
        s.enemies[0].hp = 5
        s.hand = [Card("StrongestName"), Card("StrikeMavuika")]
        take_turn(s)
        s.reward()
        self.assertTrue(s.won)
        self.assertEqual(s.strongest_earned, 2)

    def test_anchor_and_meat_before_burning_blood_and_rupture_deferred(self):
        s = Combat(["StrikeIronclad"] * 5, "act1_single", seed=0, energy=3,
                   relics=("Anchor", "BurningBlood", "MeatOnTheBone"), start_hp=38, max_hp=80)
        s.start()
        self.assertEqual(s.block, 10)  # Anchor survives reset_turn
        s.enemies[0].hp = 0
        s.reward()
        # Meat triggers at 38 <= 40 (+12 -> 50), then BurningBlood (+6 -> 56)
        self.assertEqual(s.hp, 56)

        r = Combat([], "dummy_5t", seed=0, energy=5, relics=())
        r.turn = 1
        r.p["Rupture"] = 2
        r.hand = [Card("Hemokinesis")]  # loses 2 HP, deals 15 dmg BEFORE Rupture adds +2 Str
        r.play_from(r.hand, 0, 0)
        self.assertEqual((r.damage, r.strength), (15, 2))

    def test_sts2_ironclad_replacement_cards_resolve(self):
        s = make_state(0, arena="act1_group")
        s.hand = [Card("StrikeIronclad"), Card("DefendIronclad")]
        for cname in ("Thunderclap", "Breakthrough", "Hemokinesis", "FightMe", "BloodWall", "Dominate", "Brand"):
            self.assertIn(cname, cards_ironclad.CARDS)
            play(s, cname, 0, 0)
        self.assertGreater(s.strength, 0)

    def test_first_offer_effects_exact_floor_overlap_weighting(self):
        # 2 runs at floor 5 (1 pick p=0.5 won, 1 skip p=0.5 lost) -> +100pp exact overlap effect
        fake = [
            {"cleared": True, "floors": 27, "first_offers": {"Drift": (5, True, 0.5)}},
            {"cleared": False, "floors": 10, "first_offers": {"Drift": (5, False, 0.5)}},
            # Floor 20 only picked (no skip arm) -> must NOT contaminate overlap estimate!
            {"cleared": True, "floors": 27, "first_offers": {"Drift": (20, True, 0.5)}},
        ]
        eff = first_offer_effects(fake)
        win_pp, d_floors, overlap, strata = eff["Drift"]
        self.assertEqual(strata, 1)
        self.assertAlmostEqual(win_pp, 100.0)
        self.assertAlmostEqual(d_floors, 17.0)
        self.assertGreater(overlap, 0.0)

    def test_drift_drafter_not_penalized_in_non_bike_deck(self):
        non_bike_deck = list(MV_STARTER) + ["BlazingSun", "SideSlash", "FlameBlossom", "EmberGathering"]
        sc_drift = score_card_offer("Drift", non_bike_deck, act=1, floor_idx=5, hp_ratio=0.9)
        self.assertGreater(sc_drift, 2.0)

    def test_full_133_card_tracked_combat_parity(self):
        verify_parity()


if __name__ == "__main__":
    unittest.main()
