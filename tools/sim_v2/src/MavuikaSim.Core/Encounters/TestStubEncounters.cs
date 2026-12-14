using MavuikaSim.Core.Model;

namespace MavuikaSim.Core.Encounters;

public static class TestStubEncounters
{
    public static EnemyState[] Dummy() => [new("Dummy", 9999)];
    public static EnemyState[] ToadpolesWeak() =>
        [new("Toadpole", 21), new("Toadpole", 21) { Move = 2 }];
    public static EnemyState[] SpinyToad() => [new("SpinyToad", 116)];
    public static EnemyState[] Fabricator() => [new("Fabricator", 150)];
    public static EnemyState[] Entomancer() =>
        [new("Entomancer", 145) { Powers = { [Power.PersonalHive] = 1 } }];
    public static EnemyState[] TheInsatiable() => [new("TheInsatiable", 321)];
}
