"""Numeric oracles rather than seeded win-rate snapshots. stdlib unittest."""
import random
import sys
import unittest
from fractions import Fraction
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from bot import plan, take_turn
from cards_mavuika import CARDS
from decks import DECKS
from engine import ALL, BLOOD, BURNING, HEART, SUNS, Card, Combat
from enemies import encounter


def state(ns=0, arena="dummy_10t", relics=(HEART,)):
    s = Combat([], arena, relics=relics)
    s.start()
    s.energy = 10
    s.ns = ns
    s.hand.clear()
    s.drawpile.clear()
    return s


def play(s, name, up=0, auto=False):
    s.hand.append(Card(name, up))
    s.play_from(s.hand, len(s.hand)-1, auto=auto)


class Math(unittest.TestCase):
    def test_fraction_reference_across_modifier_combinations(self):
        for relic in (HEART, BURNING):
            s = state(relics=(relic,))
            e = s.enemies[0]
            for ns in (0, 1, 5, 10, 15, 79, 80, 120):
                for weak in (0, 1):
                    for vulnerable in (0, 1):
                        for slow in (0, 1, 3, 12):
                            s.ns, s.weak, e.vulnerable, e.slow = ns, weak, vulnerable, slow
                            e.hp, s.strength = 9999, 4
                            rate = Fraction(3 if relic == BURNING else 2, 200)
                            oracle = (21 * (1+ns*rate) * (Fraction(3,4) if weak else 1)
                                      * (Fraction(3,2) if vulnerable else 1) * (1+Fraction(slow,10)))
                            s.hit(0, 17)
                            self.assertEqual(9999-e.hp, int(oracle))

    def test_start_powers_totals_and_energy_reset(self):
        s = state()
        play(s, "PyroArchonForm")
        play(s, "SelfImmolation", 1)
        s.block = s.energy = 30
        s.start()
        self.assertEqual((s.block, s.ns, s.strength, s.hp, s.energy), (5, 10, 1, 97, 4))

    def test_token_scaling_and_edict_does_not_create_sky_chunks(self):
        s = state(4)
        s.p["NightLordsEdict"] = 1
        play(s, "BurningSky", 1)
        self.assertEqual((s.ns, s.damage), (4, 13))

    def test_soul_burst_counts_entries_not_starting_relic(self):
        s = state(10)
        play(s, "SoulBurst")
        s.spend(10)
        s.gain(10)
        play(s, "SoulBurst", 1)
        self.assertEqual((s.entered, s.damage), (1, 8+11+11))

    def test_prairie_free_until_turn_boundary(self):
        s = state(5)
        s.spend(5)
        self.assertEqual(s.cost(Card("PrairieFire")), 0)
        s.end_player()
        s.start()
        self.assertEqual(s.cost(Card("PrairieFire")), 2)

    def test_non_blessed_crouch_uses_one_dex_and_frail(self):
        s = state()
        s.dex, s.frail = 3, 1
        play(s, "CrouchGuard", 1)
        self.assertEqual((s.block, s.ns), (15, 5))

    def test_fuel_limit_does_not_disable_motor_energy(self):
        s = state()
        s.fuel, s.motor = 9, 2
        play(s, "Phlogiston")
        self.assertEqual((s.ns, s.energy, s.fuel, s.capped), (5, 12, 10, 1))

    def test_initial_relic_is_not_ignition(self):
        s = Combat([], "dummy_5t")
        self.assertEqual((s.ns, s.gained, s.entered), (10, 10, 0))

    def test_suns_extra_card_and_cap(self):
        s = Combat([], "dummy_5t", relics=(SUNS,))
        self.assertEqual((s.ns, s.drawpile, s.fuel_limit), (0, [Card("Phlogiston")], 18))

    def test_powered_floors_once(self):
        s = state(20)
        s.strength, s.weak = 3, 1
        e = s.enemies[0]
        e.vulnerable, e.slow = 1, 2
        s.hit(0, 10)
        self.assertEqual(s.damage, 21)  # 13 * .75 * 1.5 * 1.2 * 1.2

    def test_decimal_boundary_exact(self):
        s = state(15)
        s.hit(0, 100)
        self.assertEqual(s.damage, 115)

    def test_burning_heart_relic(self):
        s = state(80, relics=(BURNING,))
        s.hit(0, 100)
        self.assertEqual(s.damage, 220)

    def test_unpowered_damage_and_enemy_block(self):
        s = state(80)
        s.weak = s.strength = s.enemies[0].slow = s.enemies[0].vulnerable = 9
        s.enemies[0].block = 3
        s.hit(0, 8, powered=False)
        self.assertEqual((s.damage, s.enemies[0].block), (5, 0))

    def test_guard_floor_and_unpowered_warden(self):
        s = state()
        s.dex, s.frail = 3, 1
        s.guard(8)
        play(s, "NightWarden", 1)
        s.gain(5)
        s.spend(5)
        self.assertEqual(s.block, 8+2+2+7)

    def test_fate_spend_uses_snapshot(self):
        s = state(10)
        play(s, "FateWeaverStrike")
        self.assertEqual((s.damage, s.ns, s.snapshot), (22, 5, 0))

    def test_blazing_sun_second_hit_sees_new_ns(self):
        s = state()
        s.strength = 12
        play(s, "BlazingSun")
        self.assertEqual((s.damage, s.ns, s.entered), (20+21, 5, 1))

    def test_blazing_already_blessed_one_hit(self):
        s = state(10)
        play(s, "BlazingSun", 1)
        self.assertEqual((s.damage, s.ns), (12, 15))

    def test_sunfall_316(self):
        s = state(80)
        play(s, "SunfallSlash", 1)
        self.assertEqual((s.damage, s.ns, s.exited), (316, 0, 1))

    def test_god_name_triple_snapshot(self):
        s = state(10)
        play(s, "GodNameRelease", 1)
        self.assertEqual((s.damage, s.exited), (36, 1))

    def test_burning_sky_chunks(self):
        s = state(24)
        play(s, "BurningSky")
        self.assertEqual((s.ns, s.damage), (4, 60))

    def test_edict_order_cap_and_low_balance(self):
        s = state()
        play(s, "NightLordsEdict")
        self.assertEqual(s.ns, 10)
        s.gain(100)
        self.assertEqual(s.ns, 120)
        s.ns = 1
        self.assertTrue(s.can_pay(10))
        play(s, "FateWeaverStrike")
        self.assertEqual((s.ns, s.damage, s.can_pay(5)), (0, 20, False))

    def test_condense_through_edict(self):
        s = state(20)
        s.p["NightLordsEdict"] = 1
        play(s, "PhlogistonCondense", 1)
        self.assertEqual(s.ns, 60)

    def test_touched_at_cap_without_ley_overcount(self):
        s = state(78)
        s.p.update(NightWarden=2, LeyLineCommunion=2)
        s.remainder = 29
        s.drawpile = [Card("Burn")]*8
        s.gain(100)
        s.gain(100)
        self.assertEqual((s.energy, s.remainder, len(s.hand), s.block, s.ns), (14, 1, 4, 4, 80))

    def test_multi_ley_cycles(self):
        s = state()
        s.p["LeyLineCommunion"] = 1
        s.gain(71)
        self.assertEqual((s.remainder, s.energy), (11, 14))

    def test_ignition_draw_then_recall_room(self):
        s = state()
        s.hand = [Card("Burn")]*9
        s.discard = [Card("RekindledFlame")]
        s.drawpile = [Card("FlameBlossom")]
        s.p.update(NameOfHumanity=1, MoltenFlame=2, GatheringSpark=2)
        s.gain(5)
        self.assertEqual((s.hand[-1], s.discard, s.strength, s.energy),
                         (Card("FlameBlossom", 0, 0), [Card("RekindledFlame")], 2, 12))
        self.assertNotIn("GatheringSpark", s.p)

    def test_recall_from_both_piles_until_played(self):
        s = state()
        s.drawpile, s.discard = [Card("RekindledFlame")], [Card("RekindledFlame", 1)]
        s.gain(5)
        self.assertEqual([s.cost(c) for c in s.hand], [0, 0])
        s.play_from(s.hand, 0)
        self.assertEqual(s.cost(s.discard[0]), 1)

    def test_exit_chain_and_decay_arena(self):
        s = state()
        s.p.update(NightWarden=1, exit_block=5, UndyingEmbers=8, SacredFlameArena=3,
                   MoltenFlame=2, tome_plus=1, GatheringSpark=1, NameOfHumanity=1)
        s.gain(5)
        s.end_player()
        self.assertEqual((s.ns, s.exited, s.damage, s.strength, s.block, s.energy),
                         (0, 1, 8, 7, 7, 12))
        self.assertEqual(s.drawpile, [Card("Phlogiston", 1)])

    def test_start_hook_consuming_spark(self):
        s = state(5)
        play(s, "BlazeAmbition")
        s.p["GatheringSpark"] = 2
        s.start()
        self.assertEqual((s.energy, s.ns), (6, 0))

    def test_forging_requires_payment(self):
        s = state(4)
        self.assertFalse(s.legal(Card("NightsoulForging")))
        s.p["NightLordsEdict"] = 1
        play(s, "NightsoulForging")
        self.assertEqual((s.ns, s.energy), (0, 11))

    def test_ambition_low_balance_matches_csharp(self):
        s = state(3)
        play(s, "BlazeAmbition", 1)
        s.start()
        self.assertEqual((s.ns, s.energy), (3, 3))
        s.p["NightLordsEdict"] = 1
        s.start()
        self.assertEqual((s.ns, s.energy), (0, 4))

    def test_second_ancient_name_release_triggers_existing_stack(self):
        s = state()
        play(s, "AncientNameRelease")
        self.assertEqual((s.ancient, s.strength), (2, 0))
        play(s, "AncientNameRelease", 1)
        self.assertEqual((s.ancient, s.strength, s.temp_strength), (5, 2, 2))
        play(s, "TailFlame")
        self.assertEqual((s.strength, s.temp_strength), (7, 7))
        s.end_player()
        self.assertEqual((s.strength, s.temp_strength), (0, 0))

    def test_blossom_free_in_all_piles_then_clean(self):
        s = state()
        for pile in s.piles():
            pile.append(Card("FlameBlossom"))
        s.gain(5)
        self.assertTrue(all(s.cost(p[0]) == 0 for p in s.piles()))
        s.play_from(s.hand, 0)
        self.assertEqual(s.cost(s.discard[-1]), 2)

    def test_phlogiston_charge_uses_completed_fuel(self):
        s = state()
        s.no_draw = True
        play(s, "MotorViolence", 1)
        play(s, "Phlogiston")
        play(s, "Phlogiston")
        play(s, "FlamestriderCharge", 1)
        self.assertEqual((s.damage, s.energy, s.fuel), (39, 7, 2))

    def test_self_harm_before_attack_draws_and_unlocks(self):
        s = state()
        s.p.update(NightLordPact=10, BurningHeart=5)
        s.drawpile = [Card("Burn")]*5
        self.assertFalse(s.legal(Card("ObsidianPulse")))
        play(s, "ScorchingSoul", 1)
        self.assertEqual((s.hp, s.damage, len(s.hand)), (93, 31, 4))
        self.assertTrue(s.legal(Card("ObsidianPulse")))

    def test_noncard_heart_uses_current_not_unrelated_snapshot(self):
        s = state(5)
        s.snapshot = 80
        s.p["BurningHeart"] = 20
        s.lose(1)
        self.assertEqual(s.damage, 21)

    def test_hand_cap_and_innate_retain(self):
        d = DECKS["soul3"]
        s = Combat(d.cards, "act3_boss", 81)
        s.start()
        self.assertIn(Card("NightLordsEdict"), s.hand)
        s.hand = [Card("Burn")]*8
        s.draw(5)
        before = len(s.drawpile)
        s.draw(1)
        self.assertEqual((len(s.hand), len(s.drawpile)), (10, before))

    def test_all_current_status_damage_block_and_expiry(self):
        s = state()
        s.block, s.weak, s.frail, s.vulnerable = 5, 2, 1, 1
        s.hand = [Card("Dazed"), Card("Burn"), Card("Wither", 2)]
        s.end_player()
        self.assertEqual((s.hp, s.block, s.weak, s.frail, s.vulnerable, s.self_loss),
                         (93, 0, 2, 1, 1, 0))
        s.enemy_turn()
        self.assertEqual((s.weak, s.frail, s.vulnerable), (1, 0, 0))
        self.assertEqual((len(s.exhaust), len(s.discard)), (1, 2))

    def test_fuel_boundary_for_both_relics(self):
        for relic, limit in ((HEART, 9), (SUNS, 18)):
            with self.subTest(limit=limit):
                s = state(relics=(relic,))
                s.hp, s.fuel = 70, limit-1
                s.drawpile = [Card("Burn")]*3
                play(s, "Phlogiston", 1)
                play(s, "Phlogiston", 1)
                self.assertEqual((s.hp, s.ns, len(s.hand), len(s.exhaust), s.capped),
                                 (72, 10, 1, 2, 1))

    def test_highest_positive_bike_only_then_expires(self):
        s = state()
        s.hand = [Card("TailFlame"), Card("FullThrottle"), Card("Overload", 1), Card("Bludgeon")]
        play(s, "EngineRoar")
        self.assertEqual([s.cost(c) for c in s.hand], [2, 2, 0, 3])
        s.end_player()
        self.assertTrue(all(c.temporary == -1 for c in s.discard))

    def test_drift_stack_and_expiry(self):
        s = state()
        play(s, "Drift")
        play(s, "Drift")
        self.assertEqual(s.cost(Card("FullThrottle")), 1)
        play(s, "FullThrottle")
        self.assertEqual((s.energy, s.drift, s.damage), (9, 0, 14))
        play(s, "Drift")
        s.start()
        self.assertEqual(s.drift, 0)

    def test_completed_bike_counts(self):
        s = state()
        play(s, "TailFlame")
        play(s, "TailFlame")
        play(s, "FullThrottle")
        self.assertEqual((s.damage, s.bikes), (16+22+42, 3))

    def test_bike_passives_exclude_installer(self):
        s = state()
        play(s, "SpeedUp")
        play(s, "Dragonheart")
        play(s, "AncientNameRelease")
        self.assertEqual((s.speed_used, s.dragon_used, s.strength), (1, 1, 0))
        self.assertIn(Card("AncientNameRelease", 0, 0), s.hand)
        play(s, "TailFlame")
        self.assertEqual(s.strength, 2)
        s.end_player()
        self.assertEqual(s.strength, 0)

    def test_overload_queue_identity_including_drawn_fuel(self):
        s = state()
        s.drawpile = [Card("Phlogiston") for _ in range(3)]
        s.fuel = 8
        play(s, "Overload", 1)
        self.assertEqual((s.fuel, s.capped, s.ns, s.drawpile),
                         (11, 2, 15, [Card("Phlogiston", 1)]))

    def test_overload_removes_known_top(self):
        s = state()
        s.drawpile = [Card("TailFlame"), Card("StrikeMavuika")]
        s.add_fuel(1, where="top")
        before = s.reveals
        play(s, "Overload")
        self.assertEqual((s.known_top, s.reveals-before), (0, 1))

    def test_shuffle_hook_and_retain(self):
        s = state()
        s.p["EndlessTrack"] = 5
        s.hand = [Card("Drift", 1, 0), Card("Dazed"), Card("Burn")]
        s.end_player()
        self.assertEqual((s.hp, s.hand, s.exhaust), (97, [Card("Drift", 1)], [Card("Dazed")]))
        s.draw(1)
        self.assertEqual((len(s.drawpile), len(s.hand)), (5, 2))

    def test_crucible_prezero_cost_and_autoplay(self):
        s = state()
        s.p["CrucibleOfLife"] = 1
        s.drift = 1
        play(s, "FullThrottle")
        play(s, "FateWeaverStrike", auto=True)
        self.assertEqual((s.hp, s.energy, s.self_loss), (97, 10, 2))

    def test_burnout_reduced_to_zero(self):
        s = state()
        s.p["CrucibleOfLife"] = 1
        for _ in range(3):
            s.receive(1, "enemy")
        play(s, "BurnOut")
        self.assertEqual((s.hp, s.self_loss, s.losses), (96, 0, 3))

    def test_scorched_self_only_block_ignored(self):
        s = state(80)
        s.p["ScorchedEarth"] = 2
        s.strength, s.block = 10, 10
        s.lose(3)
        s.receive(15, "enemy")
        s.receive(2, "status")
        s.end_player()
        self.assertEqual((s.damage, s.hp, s.self_loss, s.losses), (6, 89, 3, 3))

    def test_pact_before_powered_heart(self):
        s = state(10)
        s.p.update(NightLordPact=10, BurningHeart=5)
        s.strength = 5
        s.lose(3)
        self.assertEqual((s.ns, s.damage), (20, 12))

    def test_blocked_hit_does_not_trigger_loss(self):
        s = state()
        s.p.update(NightLordPact=10, BurningHeart=5)
        s.block = 9
        s.receive(9, "enemy")
        self.assertEqual((s.ns, s.damage, s.losses), (0, 0, 0))

    def test_death_thresholds_at_half(self):
        s = state(0, relics=(BLOOD,))
        s.hp = 40
        play(s, "DeathbedBlaze")
        play(s, "DeathsThreshold", 1)
        self.assertEqual((s.damage, s.hp), (24, 50))
        s.hp = 39
        play(s, "DeathbedBlaze")
        self.assertEqual(s.damage, 72)

    def test_resurrection_once(self):
        s = state()
        s.p["ResurrectionPoem"] = 1
        s.lose(100)
        self.assertEqual(s.hp, 33)
        s.lose(33)
        self.assertTrue(s.suicide)
        self.assertEqual(s.hp, 0)

    def test_survival_returns_and_61st_attempt_flags(self):
        s = state()
        s.hp = s.max_hp = 250
        s.hand = [Card("EmberSurvival")]
        for _ in range(61):
            s.play_from(s.hand, 0)
        self.assertEqual((s.steps, s.hp, s.block, s.hand, s.loop_alert),
                         (60, 70, 360, [Card("EmberSurvival")], True))

    def test_iron_blood_heals_only_victory(self):
        s = state(relics=(BLOOD,))
        s.hp = 60
        s.reward()
        self.assertEqual(s.hp, 60)
        s.enemies[0].hp = 0
        s.reward()
        self.assertEqual(s.hp, 66)

    def test_iron_passives_and_draw_lock(self):
        s = state(relics=(BLOOD,))
        play(s, "DemonForm")
        play(s, "Rupture", 1)
        play(s, "Bloodletting")
        self.assertEqual(s.strength, 2)
        s.start()
        self.assertEqual(s.strength, 5)
        s.hand.clear()
        s.drawpile = [Card("Anger")]*10
        play(s, "BattleTrance")
        s.draw(5)
        self.assertEqual(len(s.hand), 3)


class Enemies(unittest.TestCase):
    def test_hive_cap_and_overcap_strength(self):
        s = state(arena="act2_elite")
        e = s.enemies[0]
        for _ in range(3):
            e.phase = 2
            s.enemy_turn()
        self.assertEqual((e.hive, e.strength), (3, 4))
    def test_nibbit_cycles_and_ranges(self):
        s = state(arena="act1_group")
        self.assertEqual([e.intent[0] for e in s.enemies], ["切割", "嘶吼"])
        s.enemy_turn()
        self.assertEqual((s.hp, s.enemies[0].block, s.enemies[1].strength), (93, 5, 2))
        s.enemy_turn()
        self.assertEqual(s.hp, 79)
        self.assertEqual({encounter("act1_single", random.Random(i))[0].hp for i in range(50)},
                         set(range(42, 47)))

    def test_slow_works_after_each_play_and_resets(self):
        s = state(arena="act1_elite")
        play(s, "DefendIronclad")
        play(s, "Bludgeon")
        self.assertEqual(s.damage, 35)
        s.enemy_turn()
        self.assertEqual(s.enemies[0].slow, 0)
        s.enemy_turn()
        self.assertEqual(s.enemies[0].attack(), (23, 1))

    def test_hive_per_hit_not_unpowered(self):
        s = state(arena="act2_elite")
        play(s, "TwinStrike")
        s.area(8, False)
        self.assertEqual(s.drawpile, [Card("Dazed")]*2)
        for _ in range(3):
            s.enemy_turn()
        self.assertEqual((s.hp, s.enemies[0].hive, s.enemies[0].attack()), (60, 2, (4, 7)))

    def test_artifact_per_debuff(self):
        s = state(arena="act3_elite")
        play(s, "Uppercut", 1)
        play(s, "Uppercut", 1)
        e = s.enemies[0]
        self.assertEqual((e.artifact, e.weak, e.vulnerable), (0, 0, 2))
        s.enemy_turn()
        self.assertEqual(e.vulnerable, 1)

    def test_mecha_burns_and_loop(self):
        s = state(arena="act3_elite")
        s.enemy_turn()
        s.enemy_turn()
        self.assertEqual((s.hp, s.hand), (66, [Card("Burn")]*4))
        s.block = 5
        s.end_player()
        self.assertEqual(s.hp, 63)
        s.enemy_turn()
        self.assertEqual((s.enemies[0].block, s.enemies[0].attack()), (15, (40, 1)))
        s.enemy_turn()
        self.assertEqual(s.enemies[0].phase, 1)

    def test_aeonglass_clock_and_every_pile(self):
        s = state(arena="act3_boss")
        for _ in range(5):
            play(s, "Anger")
        self.assertFalse(s.hand)
        play(s, "Anger")
        self.assertEqual(s.hand, [Card("Wither")])
        for pile in (s.drawpile, s.exhaust, s.discard):
            pile.append(Card("Wither"))
        e = s.enemies[0]
        e.phase = 2
        s.enemy_turn()
        self.assertEqual([c.up for pile in s.piles() for c in pile if c.name=="Wither"], [1]*5)
        self.assertEqual((e.strength, e.wither_level), (3, 1))
        s.end_player()
        self.assertEqual(s.hp, 93)
        for _ in range(6):
            play(s, "Anger")
        self.assertEqual(s.hand, [Card("Wither", 1)])
        e.phase = 2
        s.enemy_turn()
        self.assertEqual(e.strength, 7)

    def test_stun_and_weak_expiry(self):
        s = state(arena="act1_single")
        e = s.enemies[0]
        e.stunned = e.weak = 1
        s.enemy_turn()
        self.assertEqual((s.hp, e.stunned, e.weak), (99, 0, 0))

    def test_flame_barrier_per_bee(self):
        s = state(arena="act2_elite")
        play(s, "FlameBarrier", 1)
        s.enemy_turn()
        self.assertEqual((s.hp, s.damage, s.drawpile), (94, 42, []))

    def test_ascension_not_fabricated(self):
        with self.assertRaises(ValueError):
            encounter("act1_single", random.Random(1), 1)


class Strategy(unittest.TestCase):
    def test_terminal_health_includes_burning_blood_and_dummy_timeout(self):
        from run_sim import fight
        r = fight("iron1", "act1_single", 42)
        self.assertEqual(r["net"], max(0, r["pre"] - (6 if r["win"] else 0)))
        r = fight("starter", "dummy_10t", 3)
        self.assertEqual((r["turns"], r["timeout"], r["win"], r["suicide"]), (10,1,0,0))

    def test_sleep_no_wasted_block(self):
        s = state(arena="act1_elite")
        s.hand = [Card("DefendIronclad"), Card("StrikeIronclad"), Card("Inflame")]
        s.energy = 2
        take_turn(s)
        self.assertEqual((s.damage, s.strength, s.block), (8, 2, 0))

    def test_no_defensive_play_before_lethal(self):
        s = state(arena="act1_single")
        s.enemies[0].hp = 5
        s.hand = [Card("DefendIronclad"), Card("StrikeIronclad")]
        take_turn(s)
        self.assertEqual((s.won, s.steps, s.block), (True, 1, 0))

    def test_not_suicidal(self):
        s = state(arena="act1_single")
        s.hp = 3
        s.hand = [Card("EmberSurvival"), Card("BurningStrike")]
        take_turn(s)
        self.assertEqual((s.hp, s.steps), (3, 0))

    def test_sufficient_block_no_more_survival(self):
        s = state(arena="act1_single")
        s.hand = [Card("EmberSurvival")]
        take_turn(s)
        self.assertEqual((s.hp, s.block), (93, 12))

    def test_drift_then_full_throttle(self):
        s = state()
        s.energy = 2
        s.hand = [Card("FullThrottle"), Card("Drift")]
        self.assertEqual([c.name for c,t in plan(s)], ["Drift", "FullThrottle"])

    def test_liberate_before_fate(self):
        s = state(arena="act1_single")
        s.energy = 3
        s.enemies[0].hp = 23
        s.hand = [Card("FateWeaverStrike"), Card("Liberation")]
        self.assertEqual([c.name for c,t in plan(s)], ["Liberation", "FateWeaverStrike"])

    def test_focus_wounded_nibbit(self):
        s = state(arena="act1_group")
        s.enemies[1].hp = 6
        s.hand = [Card("StrikeIronclad")]
        take_turn(s)
        self.assertEqual(s.enemies[1].hp, 0)
        self.assertGreaterEqual(s.enemies[0].hp, 42)

    def test_public_plan_independent_of_hidden_order_and_seed(self):
        s = state()
        s.hand = [Card("Offering"), Card("Bludgeon"), Card("Inflame")]
        s.drawpile = [Card("Anger"), Card("Rupture"), Card("TwinStrike")]
        initial = s.rng.getstate()
        first = plan(s)
        self.assertEqual(s.rng.getstate(), initial)
        s.rng.seed(392)
        s.drawpile.reverse()
        self.assertEqual(first, plan(s))

    def test_lethal_outside_width_one(self):
        # Immediate hit scores ahead of the first setup, but spends the energy
        # needed for the lethal burn/burst line. A rank-1 greedy policy misses it.
        s = state()
        s.energy = 2
        s.enemies[0].hp = 43
        s.hand = [Card("Bludgeon", 0, 2), Card("Inflame"), Card("TwinStrike"),
                  Card("Liberation", 1), Card("PhlogistonCondense", 1), Card("SunfallSlash", 1)]
        path = plan(s, width=1)
        for card, target in path:
            s.play_from(s.hand, s.hand.index(card), target)
        self.assertTrue(s.won)

    def test_pact_line_respects_unavoidable_incoming(self):
        s = state(arena="act1_single")
        s.hp = 7
        s.enemies[0].hp = 46
        s.p["BurningHeart"] = 5
        s.hand = [Card("EmberSurvival", 1)]
        take_turn(s)
        s.end_player()
        s.enemy_turn()
        self.assertGreater(s.hp, 0)

    def test_hp_reserve_despite_profitable_damage_loop(self):
        s = state()
        s.hp = 22
        s.p["BurningHeart"] = 20
        s.hand = [Card("EmberSurvival")]
        take_turn(s)
        self.assertEqual((s.hp, s.damage, s.steps), (19, 20, 1))

    def test_self_damage_below_reserve_secures_lethal(self):
        s = state()
        s.hp = 6
        s.p["BurningHeart"] = 20
        s.enemies[0].hp = 20
        s.hand = [Card("EmberSurvival")]
        take_turn(s)
        self.assertEqual((s.hp, s.won), (3, True))

    def test_wither_heart_endstep_lethal_no_need_to_spend_hp(self):
        s = state()
        s.hp = 20
        s.p["BurningHeart"] = 6
        s.enemies[0].hp = 6
        s.hand = [Card("Wither"), Card("EmberSurvival")]
        take_turn(s)
        s.end_player()
        self.assertEqual((s.steps, s.won, s.hp), (0, True, 17))

    def test_secret_draw_order_does_not_change_initial_discount_line(self):
        s = state()
        s.hand = [Card("EngineRoar"), Card("FullThrottle"), Card("MotorViolence")]
        s.energy = 3
        result = plan(s)
        s.rng.seed(98)
        self.assertEqual(result, plan(s))

    def test_dummy_bound_preserves_decisions_against_exhaustive_search(self):
        from unittest.mock import patch
        from bot import cannot_kill
        hands = [
            ["BlazingSun", "PhlogistonCondense", "SunfallSlash", "Liberation", "SideSlash"],
            ["EngineRoar", "Drift", "MotorViolence", "FlamestriderCharge", "FullThrottle"],
            ["SoulBurn", "BurningStrike", "BurnOut", "DefendMavuika", "CompleteCombustion"],
        ]
        for hand in hands:
            s = state(10)
            s.hand = [Card(n) for n in hand]
            s.energy = 3
            self.assertTrue(cannot_kill(s))
            quick = plan(s, width=1)
            with patch("bot.cannot_kill", return_value=False):
                self.assertEqual(quick, plan(s, width=1))

    def test_end_step_lethal_retains_hp(self):
        s = state()
        s.enemies[0].hp = 6
        s.p["ScorchedEarth"] = 2
        s.self_loss = 3
        s.hand = [Card("EmberSurvival")]
        take_turn(s)
        self.assertEqual(s.steps, 0)
        s.end_player()
        self.assertTrue(s.won)

    def test_all_catalogued_effects_dispatch_both_versions(self):
        self.assertEqual(len(CARDS), 101)
        for n,d in ALL.items():
            if d.kind == "X":
                continue
            for up in (0, 1):
                with self.subTest(n=n, up=up):
                    s = state(10)
                    s.turn_losses = 1
                    play(s, n, up)
                    self.assertGreaterEqual(s.steps, 1)

    def test_fair_deck_sizes_and_upgrades(self):
        for d in DECKS.values():
            expected = {1: (10,0), 2: (18,2), 3: (22,5)}[d.act]
            self.assertEqual((len(d.cards), sum(c.endswith("+") for c in d.cards)), expected)
            self.assertTrue(all(c.rstrip("+") in ALL for c in d.cards))


if __name__ == "__main__":
    unittest.main()

