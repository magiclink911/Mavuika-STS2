using MavuikaSim.Core.Cards.Mavuika;
using MavuikaSim.Core.Engine;
using MavuikaSim.Core.Model;
using MavuikaSim.Core.World;
using static MavuikaSim.Core.Model.Potion;
using static MavuikaSim.Core.Model.Relic;

namespace MavuikaSim.Core.Ai;

/// <summary>
/// 11-dimensional Act-aware deck profile + normal human macro decision maker
/// for both Mavuika (84 reward cards) and Ironclad (80 reward cards).
/// Zero hard archetype exclusion: Drift, SacredFlameLegacy, EmergencyBrake all score on true marginal utility.
/// </summary>
public sealed class NormalPlayerPolicy : IRunDecisionProvider
{
    readonly CombatPlanner combat;

    public NormalPlayerPolicy(PlayerProfile profile, ReplayBuffer? replay = null)
    {
        Profile = profile;
        combat = new CombatPlanner(profile, replay);
    }

    public PlayerProfile Profile { get; }

    public static NormalPlayerPolicy CreateNormal(ReplayBuffer? replay = null) =>
        new(PlayerProfile.NormalSkilled, replay);

    public static NormalPlayerPolicy CreateDeepSl(ReplayBuffer? replay = null) =>
        new(PlayerProfile.DeepOptimal, replay);

    // --- Combat delegation ---
    public void PlayTurn(CombatEngine game, BattleContext context) => combat.PlayTurn(game, context);
    public EnemyState? ChooseTarget(CombatState state, CardInstance card) => combat.ChooseTarget(state, card);
    public int ChooseLegacy(CombatState state, IReadOnlyList<CardInstance> options) => combat.ChooseLegacy(state, options);
    public IReadOnlyList<CardInstance> ChooseSmoke(CombatState state, CardInstance source, IReadOnlyList<CardInstance> discard, int max) =>
        combat.ChooseSmoke(state, source, discard, max);
    public IReadOnlyList<CardInstance> ChooseCards(CombatState state, CardInstance source, IReadOnlyList<CardInstance> options, int min, int max) =>
        combat.ChooseCards(state, source, options, min, max);
    public int ChoosePotionCard(CombatState state, Potion potion, IReadOnlyList<CardInstance> options) =>
        combat.ChoosePotionCard(state, potion, options);

    // SL Disaster trigger: in addition to death (handled by RunEngine), real players SL if a non-boss fight
    // goes catastrophically wrong (drops below 22% HP while losing >38% MaxHP in one fight).
    public bool Disaster(CombatState combatState, BattleContext context) =>
        !combatState.Boss && combatState.Phase == Phase.Won
        && combatState.Hp * 100 < combatState.MaxHp * 22
        && combatState.History.DamageEvents >= 3;

    // --- 11-Dim Deck Profile ---
    public readonly record struct DeckProfile(
        int Size, int Attacks, int Skills, int Powers, int Basics, int Curses,
        int Frontload, int AoE, int BlockCards, int Scaling, int DrawCards, int EnergyCards,
        int NsGen, int ExtinguishPayoffs, int Vehicles, int SelfHarmPayoffs, int ExhaustPayoffs,
        int HighNsPayoffs);

    public static DeckProfile AnalyzeDeck(RunPersistentState p)
    {
        int atk = 0, skl = 0, pwr = 0, bas = 0, cur = 0;
        int front = 0, aoe = 0, blk = 0, scale = 0, draw = 0, en = 0;
        int ns = 0, ext = 0, veh = 0, self = 0, exh = 0, highNs = 0;

        foreach (var dc in p.Deck)
        {
            var d = Catalog.Get(dc.Id);
            if (d.Type == CardType.Attack) atk++;
            else if (d.Type == CardType.Skill) skl++;
            else if (d.Type == CardType.Power) pwr++;
            else if (d.Type == CardType.Curse) cur++;
            if (d.Rarity == Rarity.Basic) bas++;
            if (d.IsVehicle) veh++;
            if (d.Target == TargetType.AllEnemies && d.Type == CardType.Attack) aoe++;

            if (!p.Ironclad)
            {
                if (d.Id is "BurningStrike" or "SoulBurn" or "TwinFlame" or "BlazingSun" or "SideSlash" or "GodNameRelease"
                    or "FlameBlossom" or "FlamestriderRush" or "Fishtail" or "RazorOvertake" or "TailFlame"
                    or "ScorchingSoul" or "FateWeaverStrike" or "TheNamedMoment" or "DeathbedBlaze") front++;
                if (d.Id is "BladeWard" or "Scarred" or "CrouchGuard" or "FireWall" or "EmergencyBrake"
                    or "NightsoulWard" or "DuelStance" or "FlameDance" or "ObsidianPulse" or "DeathsThreshold"
                    or "NightWarden" or "EmberSurvival" or "GatheringSpark" or "EndlessTrack") blk++;
                if (d.Id is "PyroArchonForm" or "MoltenFlame" or "SacredFlameArena" or "NatlanOath"
                    or "TemperedBody" or "HeroesPilgrimage" or "BurningHeart" or "UndyingEmbers"
                    or "CrucibleOfLife" or "NightLordsEdict" or "LeyLineCommunion" or "StrongestName"
                    or "Dragonheart" or "EndlessTrack") scale++;
                if (d.Id is "FlameBlossom" or "Drift" or "EmberGathering" or "FireWall" or "RazorOvertake"
                    or "CompleteCombustion" or "NightsoulForging" or "Accelerate" or "FuelDraw" or "DuelStance"
                    or "ScorchingSoul" or "UnstableBurning" or "PhlogistonSurge" or "NameOfHumanity"
                    or "Kiongozi" or "LeyLineCommunion" or "HeroicFlame") draw++;
                if (d.Id is "SideSlash" or "GatheringSpark" or "NightsoulForging" or "FuelDraw"
                    or "SelfImmolation" or "SpeedUp" or "BlazeAmbition" or "LeyLineCommunion"
                    or "MotorViolence" or "PhlogistonSurge" or "NameOfHumanity" or "Kiongozi") en++;
                if (d.Id is "Liberation" or "TheNamedMoment" or "BlazingSun" or "BladeWard" or "CrouchGuard"
                    or "EmberGathering" or "PhlogistonCondense" or "AllFlameArmament" or "FuelDraw"
                    or "DuelStance" or "NightLordPact" or "BlazeAmbition" or "UndyingEmbers"
                    or "NightLordsGift" or "PyroArchonForm" or "NightLordsEdict" or "FlamestriderRush"
                    or "EngineRoar" or "NingningXiuxiu" or "HeroicFlame") ns++;
                if (d.Id is "UndyingEmbers" or "MoltenFlame" or "NightWarden" or "SacredFlameArena"
                    or "NameOfHumanity" or "ObsidianTome" or "PrairieFire" or "RekindledFlame"
                    or "FlameBlossom" or "SoulBurst" or "StrifeFlame" or "GatheringSpark") ext++;
                if (d.Id is "BurningHeart" or "NightLordPact" or "ScorchedEarth" or "BlazingReckoning"
                    or "BurnOut" or "ObsidianPulse" or "DeathsThreshold" or "DeathbedBlaze" or "SelfImmolation") self++;
                if (d.Id is "SunsFall" or "SunfallSlash" or "BurningSky" or "NightsoulWard"
                    or "NightLordsEdict" or "PhlogistonCondense") highNs++;
            }
            else
            {
                if (d.Id is "Anger" or "Bludgeon" or "Breakthrough" or "Cinder" or "Dismantle" or "FightMe"
                    or "Headbutt" or "Hemokinesis" or "IronWave" or "MoltenFist" or "PerfectedStrike"
                    or "Pillage" or "PommelStrike" or "SetupStrike" or "SwordBoomerang" or "TwinStrike"
                    or "Uppercut" or "Mangle" or "TearAsunder" or "Thrash" or "Break" or "Conflagration"
                    or "HowlFromBeyond" or "Whirlwind" or "FiendFire") front++;
                if (d.Id is "BloodWall" or "Colossus" or "EvilEye" or "ExpectAFight" or "FlameBarrier"
                    or "Impervious" or "IronWave" or "Rage" or "SecondWind" or "ShrugItOff"
                    or "StoneArmor" or "Taunt" or "TrueGrit" or "FeelNoPain" or "Barricade"
                    or "CrimsonMantle" or "Unmovable" or "NotYet") blk++;
                if (d.Id is "DemonForm" or "Inflame" or "Dominate" or "Rupture" or "FeelNoPain"
                    or "DarkEmbrace" or "Corruption" or "Barricade" or "Juggernaut" or "Brand"
                    or "CrimsonMantle" or "Cruelty" or "Aggression" or "Vicious" or "Inferno"
                    or "Hellraiser" or "Pyre" or "Stampede" or "Unmovable" or "Feed" or "Rampage") scale++;
                if (d.Id is "BattleTrance" or "BurningPact" or "DarkEmbrace" or "DrumOfBattle"
                    or "Offering" or "PommelStrike" or "ShrugItOff" or "Vicious" or "Pillage" or "Stoke") draw++;
                if (d.Id is "Bloodletting" or "Offering" or "Corruption" or "ForgottenRitual" or "Pyre") en++;
                if (d.Id is "FeelNoPain" or "DarkEmbrace" or "Corruption" or "AshenStrike" or "EvilEye"
                    or "BurningPact" or "TrueGrit" or "SecondWind" or "FiendFire" or "Brand" or "Cinder") exh++;
                if (d.Id is "Rupture" or "Bloodletting" or "Hemokinesis" or "Offering" or "BloodWall"
                    or "Breakthrough" or "Brand" or "CrimsonMantle" or "Inferno") self++;
            }
        }
        return new(p.Deck.Count, atk, skl, pwr, bas, cur, front, aoe, blk, scale, draw, en, ns, ext, veh, self, exh, highNs);
    }

    // --- Draft / Skip ---
    public int Reward(RunState state, IReadOnlyList<DeckCard> cards)
    {
        var prof = AnalyzeDeck(state.Player);
        // Natural skip threshold scales with deck size & core draw dilution
        double skipBar = prof.Size <= 14 ? 2.5
            : prof.Size <= 19 ? 5.0
            : prof.Size <= 25 ? 7.5
            : prof.Size <= 30 ? 10.5
            : 13.5;
        if (state.Act == 1 && prof.Frontload < 3) skipBar -= 2.0;

        int bestIdx = -1;
        double bestScore = skipBar;
        for (int i = 0; i < cards.Count; i++)
        {
            double s = ScoreCardForDeck(state, prof, cards[i]);
            if (s > bestScore)
            {
                bestScore = s;
                bestIdx = i;
            }
        }
        return bestIdx;
    }

    public double ScoreCardForDeck(RunState state, DeckProfile prof, DeckCard dc)
    {
        var def = Catalog.Get(dc.Id);
        int copies = state.Player.Deck.Count(c => c.Id == dc.Id);
        double score = state.Player.Ironclad
            ? ScoreIroncladCard(state, prof, def, dc.Upgraded, copies)
            : ScoreMavuikaCard(state, prof, def, dc.Upgraded, copies);

        if (dc.Upgraded) score += def.BaseCost > def.UpgradedCost ? 4.5 : 2.2;
        // Soft duplicate penalty (higher for powers & expensive cards)
        if (copies > 0)
        {
            bool multiOk = def.Id is "ShrugItOff" or "PommelStrike" or "TwinFlame" or "EmergencyBrake"
                or "Fishtail" or "RazorOvertake" or "Drift" or "RekindledFlame" or "EmberGathering" or "FlameBlossom";
            score -= copies * (def.Type == CardType.Power ? 5.5 : multiOk ? 1.8 : 3.4);
        }
        // Core-card draw dilution penalty when deck grows thick
        if (prof.Size >= 24 && def.Type != CardType.Power)
            score -= (prof.Size - 23) * 0.45;
        return score;
    }

    double ScoreMavuikaCard(RunState state, DeckProfile prof, CardDef def, bool up, int copies)
    {
        int act = state.Act;
        bool needFront = act == 1 && prof.Frontload < 4;
        bool needBlock = prof.BlockCards < (act == 1 ? 3 : act == 2 ? 5 : 6);
        bool needAoE = prof.AoE < (act == 1 ? 1 : 2);
        bool needScale = act >= 2 && prof.Scaling < 3;
        bool needDraw = prof.DrawCards < 3;

        double b = def.Id switch
        {
            // S-tier / universal strong cards
            "PyroArchonForm" => 15.0 + (act >= 2 ? 3.5 : 0) + (state.Player.MaxEnergy >= 4 ? 3.0 : 0),
            "SunfallSlash" => 11.5 + (prof.NsGen >= 3 ? 3.5 : 0) + (needAoE ? 3.0 : 0),
            "SunsFall" => 12.0 + (prof.NsGen >= 3 ? 4.0 : 0) + (prof.HighNsPayoffs >= 1 ? 1.5 : 0),
            "UndyingEmbers" => 12.5 + (prof.ExtinguishPayoffs >= 1 ? 3.5 : 1.0),
            "MoltenFlame" => 11.0 + (prof.ExtinguishPayoffs >= 2 ? 4.5 : 1.5),
            "NightWarden" => 11.5 + (needBlock ? 3.5 : 0) + (prof.ExtinguishPayoffs >= 1 ? 2.5 : 0),
            "NameOfHumanity" => 12.0 + (prof.ExtinguishPayoffs >= 1 ? 3.5 : 1.5),
            "SacredFlameLegacy" => 11.5 + (act <= 2 ? 2.0 : 0.5),
            "EmergencyBrake" => 10.5 + (needBlock ? 4.0 : 0) + Math.Min(prof.Vehicles, 3) * 1.4,
            "Fishtail" => 10.5 + (needAoE ? 4.0 : 0) + (needFront ? 2.5 : 0) + Math.Min(prof.Vehicles, 3) * 1.5,
            "RazorOvertake" => 11.0 + (needFront ? 3.0 : 0) + (needDraw ? 2.0 : 0) + Math.Min(prof.Vehicles, 3) * 1.3,
            "TwinFlame" => 10.5 + (needFront ? 4.0 : 0) + (prof.Scaling >= 2 ? 2.5 : 0),
            "GodNameRelease" => 10.5 + (needAoE ? 3.5 : 0) + (needFront ? 2.5 : 0) + (prof.ExtinguishPayoffs >= 1 ? 2.5 : 0),
            "FlameBlossom" => 11.0 + (needFront ? 2.5 : 0) + (prof.ExtinguishPayoffs >= 1 ? 3.5 : 1.0),
            "FireWall" => 10.5 + (needBlock ? 3.5 : 0) + (needDraw ? 2.0 : 0),
            "DuelStance" => 11.0 + (needBlock ? 3.0 : 0) + (needDraw ? 2.5 : 0),
            "FlameDance" => 10.5 + (needBlock ? 3.5 : 0) + (prof.NsGen >= 2 ? 2.0 : 0),
            "NightsoulWard" => 10.0 + (needBlock ? 3.5 : 0) + (prof.NsGen >= 3 ? 2.5 : 0),
            "CrouchGuard" => 9.5 + (needBlock ? 3.5 : 0) + (act == 1 ? 2.0 : -1.0),
            "BladeWard" => 9.0 + (needBlock ? 3.0 : 0) + (prof.HighNsPayoffs >= 1 ? 2.0 : 0),
            "BlazingSun" => 10.0 + (needFront ? 3.5 : 0) + (prof.ExtinguishPayoffs >= 1 ? 2.5 : 0),
            "SideSlash" => 9.5 + (needFront ? 3.0 : 0) + (prof.NsGen >= 2 ? 1.5 : 0),
            "BurningSky" => 10.5 + (prof.NsGen >= 3 ? 3.0 : 0) + (needFront ? 2.0 : 0),
            "SoulBurst" => 10.5 + (prof.ExtinguishPayoffs >= 2 ? 4.0 : 1.5),
            "RekindledFlame" => 10.5 + (prof.ExtinguishPayoffs >= 1 ? 4.0 : 1.5),
            "PrairieFire" => 9.5 + (needAoE ? 3.5 : 0) + (prof.ExtinguishPayoffs >= 2 ? 4.0 : 0),
            "NightsoulForging" => 10.5 + (needDraw ? 2.5 : 0) + (prof.ExtinguishPayoffs >= 1 ? 3.5 : 1.0),
            "EmberGathering" => 9.5 + (prof.ExtinguishPayoffs >= 1 ? 3.5 : 1.0),
            "FuelDraw" => 9.5 + (prof.NsGen >= 2 ? 3.0 : 1.0),
            "LeyLineCommunion" => 10.5 + (prof.NsGen >= 3 ? 4.0 : 0),
            "BlazeAmbition" => 10.0 + (act <= 2 ? 2.0 : 0.5),
            "SacredFlameArena" => 9.0 + (prof.ExtinguishPayoffs >= 2 ? 4.5 : 0),
            "NatlanOath" => 10.5 + (needScale ? 3.0 : 0),
            "ObsidianTome" => 8.5 + (prof.ExtinguishPayoffs >= 2 ? 3.0 : 0) + (prof.Vehicles >= 2 ? 2.5 : 0),
            "PhlogistonSurge" => 10.5 + (prof.NsGen >= 3 ? 3.0 : 0),
            "NightLordsGift" => 8.5 + (prof.HighNsPayoffs >= 1 ? 4.0 : 0),
            "PhlogistonCondense" => 7.0 + (prof.HighNsPayoffs >= 2 ? 4.5 : 0),
            "HeroicFlame" => 12.5 + (act >= 2 ? 2.0 : 0) + (prof.Scaling >= 2 ? 2.5 : 0) + (up ? 2.0 : 0),
            "Kiongozi" => 11.0 + (act >= 2 ? 3.0 : 0),
            "HeroesPilgrimage" => 10.5 + (act <= 2 ? 2.5 : 1.0) + (needScale ? 3.0 : 0),
            "StrongestName" => act == 1 ? 12.5 : act == 2 ? 9.5 : 5.5,
            "NightbreakFlame" => 8.5 + (act >= 2 ? 2.0 : 0) + (prof.Frontload >= 3 ? 2.0 : 0),
            "StrifeFlame" => 9.0 + (prof.ExtinguishPayoffs >= 2 ? 3.5 : 0),
            "GatheringSpark" => 9.5 + (needBlock ? 2.5 : 0) + (prof.ExtinguishPayoffs >= 1 ? 2.5 : 0),
            "ObsidianMight" => 8.0 + (prof.Frontload >= 3 ? 2.0 : 0),
            "ReigniteWill" => 10.0 + (act >= 2 ? 3.0 : 0),
            "AllFlameArmament" => 8.5 + (prof.Vehicles >= 2 ? 3.5 : 0) + (prof.NsGen >= 2 ? 1.5 : 0),
            "AshenPrice" => 8.5 + (state.Player.CurrentHp < state.Player.MaxHp * 0.65 ? 3.0 : 0),

            // Drift: independent double-path scoring (vehicles + extinguish/draw!)
            "Drift" => 7.5
                + Math.Min(prof.Vehicles, 4) * 1.8
                + (prof.ExtinguishPayoffs >= 1 ? 3.2 : 0)
                + (up ? 2.5 : 0)
                + (act >= 2 ? 2.0 : -1.5),

            // Vehicle cards
            "FlamestriderRush" => 10.0 + (needFront ? 3.0 : 0) + Math.Min(prof.Vehicles, 3) * 1.4,
            "TailFlame" => 8.5 + Math.Min(prof.Vehicles, 3) * 2.2,
            "FlamestriderCharge" => 9.5 + Math.Min(prof.Vehicles, 3) * 2.0,
            "EngineRoar" => 6.5 + Math.Min(prof.Vehicles, 3) * 2.4,
            "Accelerate" => 8.0 + (needDraw ? 2.5 : 0) + Math.Min(prof.Vehicles, 3) * 1.8,
            "AncientNameRelease" => 8.5 + Math.Min(prof.Vehicles, 4) * 2.4,
            "Overload" => 7.5 + Math.Min(prof.Vehicles, 4) * 2.5,
            "SpeedUp" => 8.0 + Math.Min(prof.Vehicles, 4) * 2.5,
            "Dragonheart" => 9.0 + Math.Min(prof.Vehicles, 4) * 2.8,
            "EndlessTrack" => 10.5 + Math.Min(prof.Vehicles, 4) * 2.8 + (needBlock ? 2.5 : 0),
            "NingningXiuxiu" => 11.0 + Math.Min(prof.Vehicles, 4) * 2.5 + (prof.NsGen < 3 ? 2.0 : 0),
            "MotorViolence" => 8.0 + Math.Min(prof.Vehicles, 4) * 2.5,
            "FullThrottle" => 9.0 + Math.Min(prof.Vehicles, 4) * 2.6 + (needAoE ? 2.5 : 0),
            "WhoDaresStop" => 6.5 + Math.Min(prof.Vehicles, 5) * 2.8,

            // Self-damage stream (reworked v0.2.04!)
            "Scarred" => 11.0 + (needBlock ? 3.5 : 0) + (prof.SelfHarmPayoffs >= 1 ? 3.0 : 0),
            "BurningStrike" => 10.0 + (needFront ? 3.5 : 0) + (prof.SelfHarmPayoffs >= 1 ? 2.5 : 0),
            "SoulBurn" => 10.0 + (needFront ? 3.5 : 0) + (prof.SelfHarmPayoffs >= 1 ? 2.5 : 0),
            "ScorchingSoul" => 10.5 + (needFront ? 2.5 : 0) + (prof.SelfHarmPayoffs >= 1 ? 3.0 : 0),
            "CompleteCombustion" => 10.0 + (needDraw ? 3.0 : 0) + (prof.SelfHarmPayoffs >= 1 ? 3.0 : 0),
            "UnstableBurning" => 10.0 + (needDraw ? 3.0 : 0) + (prof.SelfHarmPayoffs >= 1 ? 3.5 : 0),
            "SelfImmolation" => 12.5 + (state.Player.MaxEnergy == 3 ? 3.0 : 1.0) + (prof.SelfHarmPayoffs >= 1 ? 3.5 : 0),
            "NightLordPact" => 9.5 + (prof.SelfHarmPayoffs >= 1 ? 4.0 : 0),
            "TemperedBody" => 12.0 + (needScale ? 3.0 : 0) + (prof.SelfHarmPayoffs >= 1 ? 2.0 : 0),
            "DeathsThreshold" => 11.0 + (needBlock ? 2.0 : 0) + (prof.SelfHarmPayoffs >= 1 ? 3.5 : 1.5),
            "ScorchedEarth" => 10.5 + (act >= 2 ? 2.5 : 0) + (prof.SelfHarmPayoffs >= 1 ? 4.0 : 1.0),
            "BurningHeart" => 9.5 + (prof.SelfHarmPayoffs >= 1 ? 4.5 : 1.0),
            "BlazingReckoning" => 8.5 + (prof.SelfHarmPayoffs >= 2 ? 5.5 : prof.SelfHarmPayoffs == 1 ? 2.5 : 0) + (state.Player.MavuikaRunSelfDamage >= 15 ? 4.0 : 0),
            "BurnOut" => 9.0 + (prof.SelfHarmPayoffs >= 1 ? 3.5 : 0),
            "ObsidianPulse" => 9.5 + (prof.SelfHarmPayoffs >= 1 ? 4.0 : 0),
            "DeathbedBlaze" => 10.5 + (needAoE ? 3.5 : 0) + (prof.SelfHarmPayoffs >= 1 ? 3.5 : 0) + (prof.Scaling >= 2 ? 2.0 : 0),
            "CrucibleOfLife" => 9.0 + (prof.SelfHarmPayoffs >= 1 ? 3.5 : 0) + (state.Player.CurrentHp > 65 ? 2.0 : -2.0),
            "EmberSurvival" => 7.0 + (prof.SelfHarmPayoffs >= 2 ? 3.5 : 0),
            "ResurrectionPoem" => 8.5 + (state.Player.Deck.Any(c => c.Id == "ShatterDespair") ? 6.0 : 0),
            "ShatterDespair" => 6.5 + (state.Player.Deck.Any(c => c.Id == "ResurrectionPoem") ? 6.5 : 0) + (act >= 2 ? 2.5 : 0),
            "UnquenchedEmber" => 6.5 + (prof.Scaling >= 2 ? 2.5 : 0),
            _ => 6.5
        };
        _ = copies;
        return b;
    }

    double ScoreIroncladCard(RunState state, DeckProfile prof, CardDef def, bool up, int copies)
    {
        int act = state.Act;
        bool needFront = act == 1 && prof.Frontload < 4;
        bool needBlock = prof.BlockCards < (act == 1 ? 3 : act == 2 ? 5 : 6);
        bool needAoE = prof.AoE < (act == 1 ? 1 : 2);
        bool needScale = act >= 2 && prof.Scaling < 3;
        bool needDraw = prof.DrawCards < 3;

        double b = def.Id switch
        {
            // Ironclad top staples & scaling (STS2 v0.111.1 80-card pool)
            "Offering" => 16.5,
            "FeelNoPain" => 14.5 + (prof.ExhaustPayoffs >= 1 ? 4.0 : 1.0),
            "DarkEmbrace" => 14.0 + (prof.ExhaustPayoffs >= 1 ? 4.5 : 1.0),
            "Impervious" => 14.5 + (needBlock ? 3.0 : 0),
            "ShrugItOff" => 12.5 + (needBlock ? 3.5 : 0) + (needDraw ? 2.0 : 0),
            "BattleTrance" => 13.0 + (needDraw ? 3.5 : 0),
            "PommelStrike" => 11.5 + (needFront ? 3.0 : 0) + (needDraw ? 2.5 : 0),
            "FlameBarrier" => 12.0 + (needBlock ? 3.5 : 0) + (act >= 2 ? 2.0 : 0),
            "FiendFire" => 13.5 + (prof.ExhaustPayoffs >= 1 ? 3.0 : 0) + (needFront ? 2.5 : 0),
            "Feed" => act == 1 ? 14.5 : act == 2 ? 11.0 : 6.0,
            "Inflame" => 12.5 + (needScale ? 3.0 : 0),
            "DemonForm" => 12.0 + (act >= 2 ? 3.5 : 0) + (state.Player.MaxEnergy >= 4 ? 3.0 : 0),
            "BurningPact" => 12.5 + (needDraw ? 3.0 : 0) + (prof.ExhaustPayoffs >= 1 ? 3.5 : 0),
            "TrueGrit" => 11.0 + (needBlock ? 3.0 : 0) + (prof.ExhaustPayoffs >= 1 ? 3.0 : 0) + (up ? 2.5 : 0),
            "SecondWind" => 12.0 + (needBlock ? 3.0 : 0) + (prof.ExhaustPayoffs >= 1 ? 3.5 : 0),
            "Bloodletting" => 11.5 + (state.Player.MaxEnergy == 3 ? 2.5 : 0) + (prof.SelfHarmPayoffs >= 1 ? 2.5 : 0),
            "Hemokinesis" => 11.5 + (needFront ? 4.0 : 0) + (prof.SelfHarmPayoffs >= 1 ? 2.0 : 0),
            "Uppercut" => 11.5 + (needFront ? 3.5 : 0) + (needBlock ? 2.0 : 0),
            "Whirlwind" => 11.5 + (needAoE ? 4.5 : 0) + (prof.Scaling >= 2 ? 2.5 : 0),
            "Bludgeon" => 11.0 + (needFront ? 4.0 : 0),
            "TwinStrike" => 10.0 + (needFront ? 3.5 : 0) + (prof.Scaling >= 2 ? 2.5 : 0),
            "Anger" => act == 1 ? 10.5 + (needFront ? 3.0 : 0) : 6.5,
            "IronWave" => act == 1 ? 10.0 + (needFront ? 2.5 : 0) : 6.5,
            "Headbutt" => 10.5 + (needFront ? 2.5 : 0),
            "Armaments" => 11.0 + (act <= 2 ? 2.5 : 0) + (up ? 3.5 : 0),
            "Barricade" => 10.5 + (prof.BlockCards >= 4 ? 5.0 : 0),
            "BodySlam" => 8.0 + (prof.BlockCards >= 4 ? 5.5 : 0) + (state.Player.Deck.Any(c => c.Id == "Barricade") ? 5.0 : 0),
            "Juggernaut" => 10.0 + (prof.BlockCards >= 4 ? 4.5 : 0),
            "Rupture" => 10.0 + (prof.SelfHarmPayoffs >= 2 ? 4.5 : 0),
            "Thunderclap" => 9.5 + (needAoE ? 3.5 : 0) + (needFront ? 2.0 : 0),
            "Breakthrough" => 10.5 + (needAoE ? 4.0 : 0) + (needFront ? 2.5 : 0),
            "BloodWall" => 11.5 + (needBlock ? 3.5 : 0) + (prof.SelfHarmPayoffs >= 1 ? 2.5 : 0),
            "FightMe" => 11.0 + (needFront ? 3.5 : 0) + (needScale ? 2.5 : 0),
            "Dominate" => 11.5 + (needScale ? 3.5 : 0),
            "Brand" => 11.0 + (prof.ExhaustPayoffs >= 1 ? 3.0 : 0) + (needScale ? 2.5 : 0),
            "Dismantle" => 10.5 + (needFront ? 3.5 : 0),
            "Bully" => 10.0 + (needFront ? 2.5 : 0),
            "SwordBoomerang" => 10.0 + (needFront ? 3.0 : 0) + (prof.Scaling >= 2 ? 3.0 : 0),
            "PerfectedStrike" => act == 1 ? 10.5 + (needFront ? 3.0 : 0) : 6.0,
            "Cinder" => 10.5 + (needFront ? 3.5 : 0) + (prof.ExhaustPayoffs >= 1 ? 2.0 : 0),
            "Colossus" => 11.5 + (needBlock ? 3.5 : 0),
            "Conflagration" => 11.0 + (needAoE ? 4.0 : 0) + (prof.Scaling >= 2 ? 3.5 : 0),
            "CrimsonMantle" => 11.5 + (needBlock ? 3.5 : 0) + (prof.SelfHarmPayoffs >= 1 ? 3.0 : 0),
            "Cruelty" => 10.5 + (needScale ? 3.0 : 0),
            "DrumOfBattle" => 10.5 + (needDraw ? 3.0 : 0),
            "EvilEye" => 10.5 + (prof.ExhaustPayoffs >= 1 ? 3.5 : 0) + (needBlock ? 2.5 : 0),
            "ExpectAFight" => 10.0 + (prof.Scaling >= 2 ? 4.0 : 0),
            "AshenStrike" => 9.5 + (prof.ExhaustPayoffs >= 2 ? 4.5 : 0),
            "Aggression" => 10.5 + (needScale ? 3.0 : 0),
            "Pyre" => 12.0 + (state.Player.MaxEnergy == 3 ? 3.5 : 1.5),
            "StoneArmor" => 11.0 + (needBlock ? 3.0 : 0),
            "Unmovable" => 11.5 + (prof.BlockCards >= 4 ? 4.0 : 0),
            "Vicious" => 11.0 + (needDraw ? 3.0 : 0),
            "Rage" => 10.0 + (needBlock ? 3.0 : 0),
            "Pillage" => 10.5 + (needFront ? 3.0 : 0) + (needDraw ? 2.0 : 0),
            "OneTwoPunch" => 11.0 + (prof.Frontload >= 3 ? 3.0 : 0),
            "Stomp" => 11.0 + (needAoE ? 3.5 : 0),
            "Mangle" => 11.0 + (needFront ? 3.0 : 0),
            "TearAsunder" => 11.0 + (needFront ? 3.0 : 0),
            "Thrash" => 10.5 + (prof.ExhaustPayoffs >= 1 ? 2.5 : 0),
            "HowlFromBeyond" => 10.0 + (needAoE ? 3.5 : 0),
            "PactsEnd" => 10.5 + (needAoE ? 3.5 : 0),
            "MoltenFist" => 10.5 + (needFront ? 3.0 : 0),
            "Taunt" => 10.5 + (needBlock ? 3.0 : 0),
            "Tremble" => 9.5 + (prof.Frontload >= 3 ? 2.0 : 0),
            "InfernalBlade" => 9.5 + (act == 1 ? 2.0 : 0),
            "Inferno" => 9.5 + (prof.SelfHarmPayoffs >= 1 ? 3.0 : 0),
            "Hellraiser" => 9.5 + (prof.Basics >= 4 ? 3.0 : 0),
            "Juggling" => 10.5 + (prof.Attacks >= 6 ? 2.5 : 0),
            "Stampede" => 10.0 + (needScale ? 2.5 : 0),
            "Cascade" => 10.0 + (state.Player.MaxEnergy >= 4 ? 3.0 : 0),
            "ForgottenRitual" => 9.5 + (prof.ExhaustPayoffs >= 1 ? 3.0 : 0),
            "NotYet" => 10.0 + (needBlock ? 3.0 : 0),
            "Stoke" => 9.5 + (prof.ExhaustPayoffs >= 1 ? 3.5 : 0),
            "SetupStrike" => 9.5 + (needFront ? 2.5 : 0),
            "Spite" => 9.5 + (prof.SelfHarmPayoffs >= 1 ? 2.5 : 0),
            "Unrelenting" => 10.0 + (needFront ? 2.5 : 0),
            "PrimalForce" => 9.5,
            "Rampage" => 9.0,
            "Havoc" => 8.5 + (prof.ExhaustPayoffs >= 1 ? 2.5 : 0),
            _ => 8.0
        };
        _ = copies;
        return b;
    }

    // --- Route Selection (lookahead 4 rows) ---
    public int Route(RunState state, IReadOnlyList<Point> paths)
    {
        var p = state.Player;
        var prof = AnalyzeDeck(p);
        double hpRatio = (double)p.CurrentHp / p.MaxHp;
        bool deckStrong = prof.Frontload >= 3 && (prof.BlockCards >= 2 || state.Act == 1);

        int bestIdx = 0;
        double bestVal = double.NegativeInfinity;
        for (int i = 0; i < paths.Count; i++)
        {
            double v = EvaluateBranch(state, paths[i], hpRatio, deckStrong, depth: 4);
            if (v > bestVal) { bestVal = v; bestIdx = i; }
        }
        return bestIdx;
    }

    double EvaluateBranch(RunState state, Point node, double hpRatio, bool deckStrong, int depth)
    {
        var p = state.Player;
        double here = node.Type switch
        {
            Room.Rest => hpRatio < 0.45 ? 24.0 : hpRatio < 0.65 ? 15.0 : 11.0,
            Room.Elite => hpRatio >= 0.72 && (deckStrong || p.Potions.Count >= 1) ? 18.0
                : hpRatio >= 0.55 && deckStrong ? 8.0
                : hpRatio < 0.40 ? -35.0 : -10.0,
            Room.Shop => p.Gold >= 240 ? 17.0 : p.Gold >= 165 ? 11.0 : p.Gold >= 90 ? 5.0 : 1.0,
            Room.Unknown => hpRatio < 0.45 ? 10.0 : 7.5,
            Room.Chest => 14.0,
            Room.Monster => state.Act == 1 && p.Deck.Count < 15 ? 8.5 : 5.5,
            _ => 0.0
        };
        if (depth <= 1 || node.Children.Count == 0) return here;
        double bestNext = double.NegativeInfinity;
        foreach (var child in node.Children)
        {
            double cv = EvaluateBranch(state, child, hpRatio, deckStrong, depth - 1);
            if (cv > bestNext) bestNext = cv;
        }
        // Flexibility bonus when branch still forks
        double flex = node.Children.Count > 1 ? 1.5 : 0.0;
        return here + flex + 0.78 * bestNext;
    }

    // --- Campfire Rest vs Upgrade ---
    public bool Rest(RunState state)
    {
        var p = state.Player;
        double hpRatio = (double)p.CurrentHp / p.MaxHp;
        int distToBoss = state.Map.Boss.Row - (state.Location?.Row ?? 0);
        bool nextElite = state.Location?.Children.Any(c => c.Type == Room.Elite) == true;
        double threshold = distToBoss <= 2 ? 0.68 : nextElite ? 0.62 : 0.48;
        if (p.Has(RegalPillow) && hpRatio < 0.72) threshold += 0.08;
        return hpRatio < threshold;
    }

    // --- Deck Selection (Upgrade / Remove / Transform) ---
    public int SelectDeck(RunState state, DeckAction action, IReadOnlyList<int> eligible)
    {
        var p = state.Player;
        if (action == DeckAction.Upgrade)
        {
            return eligible.MaxBy(idx => UpgradeValue(p.Deck[idx].Id));
        }
        // Remove or Transform: Curses first -> Strikes -> Defends -> weakest
        var prof = AnalyzeDeck(p);
        return eligible.MinBy(idx =>
        {
            var d = Catalog.Get(p.Deck[idx].Id);
            if (d.Type == CardType.Curse) return -100;
            if (d.Id is "StrikeMavuika" or "StrikeIronclad") return p.Deck[idx].Upgraded ? 5 : 0;
            if (d.Id is "DefendMavuika" or "DefendIronclad") return (prof.BlockCards >= 5 ? 2 : 10) + (p.Deck[idx].Upgraded ? 5 : 0);
            return 20 + (int)d.Rarity * 10 + (p.Deck[idx].Upgraded ? 8 : 0);
        });
    }

    static double UpgradeValue(string id) => id switch
    {
        "Liberation" or "PyroArchonForm" or "CrucibleOfLife" or "SelfImmolation" or "Corruption"
            or "DarkEmbrace" or "Barricade" or "Armaments" or "BodySlam" or "SunfallSlash"
            or "SacredFlameLegacy" or "Drift" or "Bash" or "TrueGrit" or "BlazingReckoning" => 30.0,
        "UndyingEmbers" or "MoltenFlame" or "NightWarden" or "FlameBlossom" or "GodNameRelease"
            or "SunsFall" or "Fishtail" or "RazorOvertake" or "EmergencyBrake" or "FireWall"
            or "FlameDance" or "Scarred" or "TemperedBody" or "DeathsThreshold" or "ScorchedEarth"
            or "FeelNoPain" or "DemonForm" or "Inflame" or "PommelStrike" or "ShrugItOff"
            or "FlameBarrier" or "Hemokinesis" or "Uppercut" or "FiendFire" or "Offering"
            or "Whirlwind" or "Bludgeon" or "BurningPact" or "Bloodletting" or "BattleTrance" => 22.0,
        "StrikeMavuika" or "StrikeIronclad" or "DefendMavuika" or "DefendIronclad" => 3.0,
        "ResurrectionPoem" or "NightLordsEdict" => 0.1,
        _ => 12.0
    };

    // --- Shop Multi-Item Purchasing ---
    public Purchase Buy(RunState state, Shop shop)
    {
        var p = state.Player;
        var prof = AnalyzeDeck(p);
        int bestIdx = -1;
        int bestDeckIdx = -1;
        double bestValuePerGold = 0.055; // minimum ROI threshold so player saves gold for better shops

        for (int i = 0; i < shop.Items.Count; i++)
        {
            var item = shop.Items[i];
            int price = item.Price(p);
            if (price > p.Gold || price <= 0) continue;

            if (item.Removal)
            {
                var removable = Enumerable.Range(0, p.Deck.Count).Where(j => p.Deck[j].Id != "Greed").ToList();
                if (removable.Count == 0) continue;
                int target = SelectDeck(state, DeckAction.Remove, removable);
                bool isCurse = Catalog.Get(p.Deck[target].Id).Type == CardType.Curse;
                bool isBasic = Catalog.Get(p.Deck[target].Id).Rarity == Rarity.Basic;
                double val = isCurse ? 18.0 : isBasic ? 11.5 : 3.0;
                double roi = val / price;
                if (roi > bestValuePerGold) { bestValuePerGold = roi; bestIdx = i; bestDeckIdx = target; }
            }
            else if (item.Relic is { } relic)
            {
                double val = ScoreRelicValue(state, prof, relic);
                double roi = val / price;
                if (roi > bestValuePerGold) { bestValuePerGold = roi; bestIdx = i; bestDeckIdx = -1; }
            }
            else if (item.Potion is { } pot)
            {
                if (p.Has(Sozu) || p.Potions.Count >= p.PotionSlots) continue;
                bool urgent = state.Act >= 2 || p.CurrentHp < p.MaxHp * 0.65 || p.Potions.Count == 0;
                if (!urgent) continue;
                double val = ScorePotionValue(pot);
                double roi = val / price;
                if (roi > bestValuePerGold) { bestValuePerGold = roi; bestIdx = i; bestDeckIdx = -1; }
            }
            else if (item.Card is { } card)
            {
                double score = ScoreCardForDeck(state, prof, card);
                if (score < 10.5) continue;
                double roi = (score - 4.0) / price;
                if (roi > bestValuePerGold) { bestValuePerGold = roi; bestIdx = i; bestDeckIdx = -1; }
            }
        }
        return bestIdx >= 0 ? new(bestIdx, bestDeckIdx) : new(-1);
    }

    static double ScoreRelicValue(RunState state, DeckProfile prof, Relic r) => r switch
    {
        MembershipCard => state.Act <= 2 ? 32.0 : 12.0,
        BagOfPreparation or Lantern or Anchor or Vajra or OddlySmoothStone or TungstenRod or MeatOnTheBone => 20.0,
        HornCleat or Kunai or Shuriken or OrnamentalFan or Orichalcum or PaperPhrog or CharonsAshes => 18.0,
        ThousandBlazingSuns => 14.0 + Math.Min(prof.Vehicles, 4) * 3.0,
        LeesWaffle => state.Player.CurrentHp < state.Player.MaxHp * 0.6 ? 26.0 : 14.0,
        WhiteBeastStatue or Pantograph or HappyFlower or BagOfMarbles or CentennialPuzzle or Mango => 16.0,
        Brimstone => 12.0,
        _ => 11.0
    };

    static double ScorePotionValue(Potion p) => p switch
    {
        FairyInABottle => 14.0,
        FirePotion or BlockPotion or EnergyPotion or SwiftPotion or StrengthPotion or ExplosiveAmpoule or RegenPotion or BlessingOfTheForge => 7.0,
        FruitJuice => 6.0,
        _ => 5.0
    };

    public int ReplacePotion(RunState state, Potion incoming)
    {
        double inVal = ScorePotionValue(incoming);
        int worstIdx = -1;
        double worstVal = inVal - 0.5;
        for (int i = 0; i < state.Player.Potions.Count; i++)
        {
            double v = ScorePotionValue(state.Player.Potions[i]);
            if (v < worstVal) { worstVal = v; worstIdx = i; }
        }
        return worstIdx;
    }

    // --- Neow & Act 2/3 Ancients ---
    public int Ancient(RunState state, string name, IReadOnlyList<Relic> options)
    {
        var p = state.Player;
        var prof = AnalyzeDeck(p);
        int bestIdx = 0;
        double bestVal = double.NegativeInfinity;
        for (int i = 0; i < options.Count; i++)
        {
            double v = options[i] switch
            {
                TouchOfOrobas => p.Ironclad ? 24.0 : 28.0,
                ArchaicTooth => 22.0,
                DustyTome => p.Ironclad ? 26.0 : 23.0,
                PhilosophersStone => 25.0,
                Sozu => p.Potions.Count >= 2 ? 19.0 : 15.0,
                Ectoplasm => 16.0,
                VelvetChoker => (!p.Ironclad && (prof.Vehicles >= 3 || prof.ExtinguishPayoffs >= 3)) ? -5.0 : 17.0,
                EmptyCage => 18.0,
                SmallCapsule => 15.0,
                GoldenPearl => 14.5,
                NutritiousOyster => 13.5,
                Pomander => 13.0,
                PreciseScissors => 14.0,
                RadiantPearl => 14.5,
                PollinousCore => 14.0,
                PhialHolster => 12.0,
                NewLeaf => 10.5,
                CursedPearl => 9.0,
                BigMushroom => 6.0,
                _ => 8.0
            };
            if (v > bestVal) { bestVal = v; bestIdx = i; }
        }
        return bestIdx;
    }

    // --- Events ---
    public int Event(RunState state, string name, IReadOnlyList<string> options)
    {
        var p = state.Player;
        double hpRatio = (double)p.CurrentHp / p.MaxHp;
        int Pick(string key) => Math.Max(0, options.ToList().IndexOf(key));

        return name switch
        {
            "MorphicGrove" => Pick("Grow5"),
            "SpiritGrafter" => hpRatio < 0.65 ? Pick("Heal25Metamorphosis") : Pick("UpgradeLose10"),
            "ZenWeaver" => p.Gold >= 250 && p.Deck.Count >= 14 ? Pick("Remove2_250g")
                : p.Gold >= 125 ? Pick("Remove1_125g") : Pick("Leave"),
            "ColossalFlower" => hpRatio >= 0.68 ? Pick("Lose11Hp_Relic")
                : hpRatio >= 0.45 ? Pick("Lose5Hp_75g") : Pick("Take35g"),
            "Wellspring" => hpRatio < 0.65 ? Pick("Heal15") : Pick("PotionAndRemove_Guilty"),
            "RelicTrader" => Pick("Leave"),
            "BattlewornDummy" => hpRatio >= 0.55 ? Pick("FightDummy75_Upgrade") : Pick("Leave"),
            "SapphireSeed" => hpRatio < 0.80 ? Pick("UpgradeAndHeal10") : Pick("Grow6"),
            "WhisperingHollow" => hpRatio >= 0.65 ? Pick("Lose9Hp_Remove1") : Pick("Gain50g"),
            "SunkenStatue" => hpRatio >= 0.60 ? Pick("Lose7Hp_Gain111g") : Pick("Leave"),
            "WoodCarvings" => Pick("Transform1"),
            "LuminousChoir" => hpRatio >= 0.65 ? Pick("Lose10Hp_Relic") : Pick("Upgrade1"),
            "AromaOfChaos" => hpRatio >= 0.60 ? Pick("Transform2_Lose8Hp") : Pick("Leave"),
            "UnrestSite" => hpRatio < 0.72 ? Pick("Heal30Pct") : Pick("Lose8Hp_120g_Potion"),
            _ => options.Count - 1
        };
    }
}
