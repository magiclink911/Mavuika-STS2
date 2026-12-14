using MavuikaSim.Core.Model;
using MavuikaSim.Core.Cards.Mavuika;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Engine;

public sealed partial class CombatEngine
{
    // Keep the snapshot local to this play. Nested auto-plays have their own snapshot.
    void Resolve(CardInstance card, EnemyState? target, int snapshot, int x, bool auto)
    {
        bool up = card.Upgraded;
        int V(int normal, int upgraded) => up ? upgraded : normal;
        bool Attack(int amount, int hits = 1)
        {
            for (int i = 0; i < hits && !S.Over; ++i)
            {
                switch (card.Def.Target)
                {
                    case TargetType.AllEnemies:
                        foreach (var e in S.Enemies.ToArray()) if (e.Hittable) Hit(e, amount, snapshot);
                        break;
                    case TargetType.RandomEnemy:
                        if (RandomTarget() is { } random) Hit(random, amount, snapshot);
                        break;
                    default:
                        if (!target!.Hittable) return false;
                        if (Hit(target, amount, snapshot)) return true;
                        break;
                }
            }
            return false;
        }

        switch (card.Id)
        {
            case "Metamorphosis":
                var generatedPool = GeneratePool(CardType.Attack);
                for (int i = 0; i < V(3, 5); i++)
                {
                    var generated = S.Create(generatedPool[S.Rng.CombatCardGeneration.NextInt(generatedPool.Length)].Id);
                    generated.CombatCostDelta = -generated.Def.BaseCost;
                    InsertRandom(S.DrawPile, generated);
                }
                break;
            case "Enlightenment":
                foreach (var other in S.Hand)
                    if (other.LocalCost > 1 && !other.Def.CostsX)
                    {
                        if (up) other.CombatCostDelta -= other.LocalCost - 1;
                        else other.TempCostUntilPlayed = 1;
                    }
                break;
            case "Luminesce": S.Energy += V(2, 3); break;
            case "StrikeMavuika": Attack(V(5, 8) + (Blessed ? 2 : 0)); break;
            case "DefendMavuika": GainBlock(V(4, 7) + (Blessed ? 2 : 0)); break;
            case "Liberation": Attack(1); GainNightsoul(10); break;
            case "FateWeaverStrike": Attack(Burst(5) ? V(20, 24) : V(12, 16)); break;
            case "BladeWard": GainBlock(V(13, 18)); GainNightsoul(V(5, 10)); break;
            case "BlazingSun":
                Attack(V(8, 11));
                GainNightsoul(5);
                if (snapshot == 0 && Blessed) Attack(V(8, 11));
                break;
            case "CrouchGuard":
                GainBlock(V(6, 8) * (Blessed ? 1 : 2));
                if (!Blessed) GainNightsoul(5);
                break;
            case "SideSlash": Attack(V(10, 14)); if (Burst(10)) S.Energy++; break;
            case "SunfallSlash":
                int spent = SpendNightsoul(S.Nightsoul);
                Attack(V(12, 16) + (int)Math.Floor(spent * (up ? 1.5m : 1m)));
                break;
            case "GodNameRelease":
                Attack(V(7, 10));
                if (Burst(10))
                {
                    Attack(V(7, 10));
                    if (!Blessed) Attack(V(7, 10));
                }
                break;
            case "GatheringSpark": GainBlock(V(8, 11)); P[GatheringSpark] += V(1, 2); break;
            case "FlameBlossom": Attack(V(13, 18)); Draw(2); break;
            case "NightsoulWard": GainBlock(V(5, 8) + SpendNightsoul(S.Nightsoul)); break;
            case "TheNamedMoment": Attack(20); GainNightsoul(20); break;
            case "NightLordsEdict": P[NightLordsEdict] = 1; GainNightsoul(5); break;
            case "ObsidianMight": TempStrength(V(4, 6) * (S.Nightsoul >= 20 ? 2 : 1)); break;
            case "TwinFlame": Attack(V(6, 8), Blessed ? 3 : 2); break;
            case "SoulBurn": SelfDamage(4); Attack(V(10, 13), 2); break;
            case "EmberGathering": GainNightsoul(5); if (snapshot == 0) Draw(V(1, 2)); break;
            case "PhlogistonCondense": GainNightsoul(S.Nightsoul); break;
            case "BlazeAmbition": P[BlazeAmbition]++; S.BlazeFallbacks.Add(V(5, 10)); break;
            case "UndyingEmbers": P[UndyingEmbers] += V(6, 9); break;
            case "RekindledFlame": Attack(V(8, 11)); break;
            case "SoulBurst": Attack(V(8, 10), 1 + S.History.Entered); break;
            case "NightWarden": P[NightWarden] += V(1, 2); S.WardenExitBlock += V(5, 7); break;
            case "MoltenFlame": P[MoltenFlame] += V(1, 2); break;
            case "FireWall": GainBlock(V(9, 12)); if (Blessed) P[DrawNextTurn] += 2; break;
            case "TemperedBody": SelfDamage(5); P[Strength] += V(4, 6); break;
            case "NightsoulForging":
                if (Burst(5))
                {
                    Draw(V(2, 3));
                    if (!Blessed) S.Energy++;
                }
                break;
            case "PrairieFire": Attack(V(20, 26)); break;
            case "DeathsThreshold":
                int actual = Heal(S.Hp * 2 <= S.MaxHp ? V(10, 12) : V(5, 6));
                if (Blessed) GainBlock(actual, ValueProp.Unpowered);
                break;
            case "UnstableBurning": SelfDamage(2); Heal(1); Draw(V(2, 3)); break;
            case "NightLordsGift": GainNightsoul(V(30, 40)); break;
            case "HeroicFlame":
                int maxPick = V(1, 2);
                if (S.DrawPile.Count > 0 && maxPick > 0)
                {
                    var picked = auto
                        ? S.DrawPile.Take(maxPick).ToList()
                        : choices.ChooseCards(S, card, S.DrawPile, 0, maxPick).ToList();
                    foreach (var c in picked)
                        if (!S.Over && S.DrawPile.Remove(c)) ToHand(c);
                }
                if (!S.Over) GainNightsoul(5);
                break;
            case "ScorchingSoul":
                SelfDamage(6);
                Attack(V(20, 24));
                Draw(V(2, 3) + (Blessed ? 1 : 0));
                break;
            case "StrongestName":
                if (Attack(V(6, 8)) && target!.ShouldOwnerDeathTriggerFatal)
                {
                    S.Run.MavuikaPermanentStrength++;
                    if (!S.Over) P[Strength]++;
                }
                break;
            case "BurningHeart": P[BurningHeart] += V(5, 7); break;
            case "BurningStrike": SelfDamage(Blessed ? 2 : 3); Attack(V(15, 19)); break;
            case "CompleteCombustion": SelfDamage(3); Draw(V(2, 3) + (Blessed ? 1 : 0)); break;
            case "Scarred": SelfDamage(3); GainBlock(V(17, 21)); break;
            case "DeathbedBlaze":
                SelfDamage(4);
                if (!S.Over) Attack(7, V(3, 4));
                break;
            case "SelfImmolation": P[SelfImmolation]++; S.ImmolationLoss += V(2, 1); break;
            case "NightLordPact": P[NightLordPact] += 10; break;
            case "BlazingReckoning": Attack(S.Run.MavuikaRunSelfDamage); break;
            case "ResurrectionPoem": P[ResurrectionPoem] = 1; break;
            case "ShatterDespair": if (!auto) P[ShatterDespair] = 1; break;
            case "AncientNameRelease":
                ToHand(S.Create("Phlogiston", up));
                TempStrength(P[AncientNameRelease]);
                P[AncientNameRelease] += V(2, 3);
                break;
            case "StrifeFlame":
                Attack(V(10, 14));
                if (S.Turn.HasEnteredAndExitedBlessedThisTurn && target!.Alive) target.Powers[Stun] = 1;
                break;
            case "EmberSurvival": SelfDamage(3); GainBlock(V(6, 8)); break;
            case "ObsidianPulse": Attack(V(12, 15)); GainBlock(V(12, 15)); break;
            case "TailFlame": Attack(V(16, 20) + (S.Turn.Vehicles > 0 ? 6 : 0)); break;
            case "SpeedUp": P[SpeedUp] += V(1, 2); break;
            case "ScorchedEarth": P[ScorchedEarth] += V(4, 6); break;
            case "Drift": S.DriftDiscount++; if (Burst(5)) Draw(1); break;
            case "Phlogiston":
                GainNightsoul(5);
                if (S.Turn.Phlogiston < (S.Run.Relics.Contains(Relic.ThousandBlazingSuns) ? 18 : 9))
                {
                    Draw(1);
                    Heal(V(1, 2));
                }
                break;
            case "EngineRoar": Fuel(2, up); break;
            case "FlamestriderRush": Attack(V(9, 13)); S.DrawPile.Insert(0, S.Create("Phlogiston", up)); break;
            case "NingningXiuxiu": P[NingningXiuxiu]++; if (up) S.UpgradedNing++; break;
            case "BurningSky":
                int chunks = Math.Min(4, S.Nightsoul / 5);
                SpendNightsoul(chunks * 5);
                Attack(V(10, 13), chunks + 1);
                break;
            case "BurnOut": Attack(V(20, 26)); break;
            case "FlamestriderCharge": Attack(V(16, 20) + V(6, 8) * S.Turn.Phlogiston); break;
            case "Overload": AutoFromPiles(false); Fuel(1, up); break;
            case "Accelerate": Draw(V(3, 4)); break;
            case "EmergencyBrake": GainBlock(V(10, 13)); break;
            case "Fishtail": Attack(V(9, 11) + (S.Hand.Exists(c => c.Def.IsVehicle) ? 3 : 0)); break;
            case "RazorOvertake": Attack(V(9, 12)); Draw(1); S.DiscardPile.Add(S.Create("Phlogiston")); break;
            case "MotorViolence":
                Fuel(3, up);
                P[MotorViolence]++;
                if (Blessed) ToHand(S.Create("Phlogiston", up));
                break;
            case "SunsFall": Attack(V(6, 7), 1 + S.Nightsoul / 10); break;
            case "PhlogistonSurge":
                Draw(V(3, 5));
                S.Energy += 3;
                if (Burst(20)) { Draw(V(3, 5)); S.Energy += 3; }
                break;
            case "FullThrottle": Attack(V(14, 18), 1 + S.Turn.Vehicles); break;
            case "WhoDaresStop": AutoFromPiles(true); break;
            case "EndlessTrack":
                if (P[EndlessTrack] > 0) GainBlock(P[EndlessTrack], ValueProp.Unpowered);
                P[EndlessTrack] += V(3, 4);
                S.EndlessPhlogistonBlock += V(1, 2);
                break;
            case "LeyLineCommunion": P[LeyLineCommunion]++; break;
            case "NightbreakFlame":
                foreach (var enemy in S.Enemies.ToArray()) if (enemy.Hittable) Debuff(Vulnerable, 3, enemy);
                break;
            case "Kiongozi": P[Kiongozi]++; break;
            case "Dragonheart": P[Dragonheart] += V(1, 2); break;
            case "AllFlameArmament":
                if (up) x++;
                Fuel(2 * x);
                GainNightsoul(5 * x);
                break;
            case "SacredFlameLegacy": Discover(up, auto); break;
            case "FuelDraw":
                if (Burst(10)) { Draw(V(1, 2)); S.Energy += 2; }
                else GainNightsoul(10);
                break;
            case "DuelStance":
                if (Blessed) GainBlock(V(11, 14));
                else { GainNightsoul(5); Draw(V(2, 3)); }
                break;
            case "FlameDance":
                int gained = GainBlock(V(10, 14));
                if (Burst(10)) P[BlockNextTurn] += gained;
                break;
            case "AshenPrice":
                foreach (var other in S.Hand) InsertRandom(S.DrawPile, other);
                S.Hand.Clear();
                ShuffleDiscard();
                Heal(5);
                Draw(5);
                break;
            case "NatlanOath": P[NatlanOath] += V(1, 2); break;
            case "UnquenchedEmber": Attack(V(7, 9) + (Blessed ? 1 : 0)); break;
            case "ObsidianTome": P[up ? UpgradedObsidianTome : ObsidianTome]++; break;
            case "HeroesPilgrimage": P[HeroesPilgrimage] = 1; break;
            case "TribeOfSprings": Heal(V(10, 13)); Draw(V(2, 3)); Witness(card); break;
            case "ChildrenOfEcho":
                foreach (var other in AccessibleCards())
                    if (other.Def.Type is not (CardType.Status or CardType.Curse)) other.Upgraded = true;
                Witness(card);
                break;
            case "LordOfSmoke": Smoke(card, auto); Witness(card); break;
            case "HangingWoods": P[Dexterity] += 5; GiveRandom(CardType.Skill, up); Witness(card); break;
            case "NationOfWolu": P[Strength] += 5; GiveRandom(CardType.Attack, up); Witness(card); break;
            case "FeatherFlowerGuild":
                for (int i = 0; i < 3; i++) ToHand(S.Create("Phlogiston", up));
                Fuel(3, up);
                GainNightsoul(V(25, 30));
                Witness(card);
                break;
            case "UnitedFront":
                foreach (var def in Catalog.UnitedFrontPowerPool)
                {
                    if (S.Over) break;
                    Play(S.Create(def.Id, up), auto: true);
                }
                break;
            case "ReigniteWill":
                ToHand(S.Create("ReigniteWillBurnout", up));
                ToHand(S.Create("ReigniteWillSoulflame", up));
                break;
            case "ReigniteWillBurnout":
                foreach (var status in AccessibleCards().Where(c => c.Def.Type == CardType.Status).ToArray())
                {
                    Exhaust(status);
                    GainBlock(V(12, 16));
                }
                break;
            case "ReigniteWillSoulflame": SelfDamage(3); Attack(V(30, 36)); break;
            case "SacredFlameArena": P[SacredFlameArena] += V(2, 3); break;
            case "NameOfHumanity": P[NameOfHumanity]++; break;
            case "PyroArchonForm": P[PyroArchonForm]++; break;
            case "CrucibleOfLife": P[CrucibleOfLife] = 1; break;
            case "FranticEscape":
                var sand = S.Enemies.Find(e => e.Alive && e.Powers[Sandpit] > 0);
                if (sand != null) sand.Powers[Sandpit]++;
                card.Growth++;
                break;
            default: throw new NotSupportedException(card.Id);
        }
    }
}
