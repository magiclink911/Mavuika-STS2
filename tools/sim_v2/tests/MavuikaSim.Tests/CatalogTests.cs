static partial class Suites
{
    public static void A()
    {
        Test("100 unique", () => Eq(100, Catalog.All.Select(c => c.Id).Distinct().Count()));
        Test("basic, ancient, token", () =>
        {
            Eq(4, Catalog.All.Count(c => c.Rarity == Rarity.Basic));
            Eq(2, Catalog.All.Count(c => c.Rarity == Rarity.Ancient));
            Eq(10, Catalog.All.Count(c => c.Rarity == Rarity.Token));
        });
        Test("84 rewards", () =>
        {
            Eq(84, Catalog.RewardPool.Count);
            Eq(20, Catalog.RewardPool.Count(c => c.Rarity == Rarity.Common));
            Eq(34, Catalog.RewardPool.Count(c => c.Rarity == Rarity.Uncommon));
            Eq(30, Catalog.RewardPool.Count(c => c.Rarity == Rarity.Rare));
        });
        Test("79 generatable", () =>
        {
            Eq(79, Catalog.GeneralCombatGenPool.Count);
            Eq("AshenPrice DeathsThreshold ResurrectionPoem ShatterDespair StrongestName",
                string.Join(' ', Catalog.RewardPool.Except(Catalog.GeneralCombatGenPool).Select(c => c.Id).Order()));
        });
        Test("77 discoveries", () =>
        {
            Eq(77, Catalog.SacredFlameLegacyPool.Count);
            Check(Catalog.SacredFlameLegacyPool.All(c => c.Id is not ("UnstableBurning" or "SacredFlameLegacy")));
        });
        Test("21 powers", () =>
        {
            Eq(21, Catalog.UnitedFrontPowerPool.Count);
            Check(Catalog.UnitedFrontPowerPool.All(c => c.Type == CardType.Power && c.Id is not ("HeroesPilgrimage" or "ResurrectionPoem")));
        });
        Test("16 vehicles", () =>
        {
            Eq(16, Catalog.FlamestriderCards.Count);
            Eq("Accelerate AncientNameRelease EmergencyBrake EndlessTrack EngineRoar Fishtail FlamestriderCharge FlamestriderRush FullThrottle MotorViolence NingningXiuxiu Overload RazorOvertake SpeedUp TailFlame WhoDaresStop",
                string.Join(' ', Catalog.FlamestriderCards.Select(c => c.Id).Order()));
        });
        Test("removed and multiplayer", () =>
        {
            string[] excluded = ["AshesToFlame", "StubbornStruggle", "FlintStrike", "FlawlessGuard", "BlossomOffering",
                "RingOfSearingRadiance", "NightsoulTransmission", "BlazingMarch", "LeaderAwakening"];
            Check(Catalog.All.All(c => !c.MultiplayerOnly && !excluded.Contains(c.Id)));
        });
        Test("metadata", () =>
        {
            Eq("AllFlameArmament", Catalog.All.Single(c => c.CostsX).Id);
            Eq(5, Catalog.Status.Count);
            Check(Catalog.All.All(c => c.Name.Length > 0 && c.Name != "?" && c.Character == "Mavuika"));
        });
        Test("starter", () =>
        {
            var f = new Fixture(run: RunPersistentState.Starter());
            Eq((99, 3, 5, 5, 10), (f.S.Hp, f.S.Energy, f.S.Hand.Count, f.S.DrawPile.Count, f.S.Nightsoul));
        });
        foreach (var d in Catalog.All)
            foreach (bool up in new[] { false, true })
                foreach (int ns in new[] { 0, 5, 30 })
                    Test($"Smoke {d.Id} up={up} NS={ns}", () => new Fixture(ns).Smoke(d, up));
    }
}
