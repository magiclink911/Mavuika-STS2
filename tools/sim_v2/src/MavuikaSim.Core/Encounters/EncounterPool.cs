using MavuikaSim.Core.Model;
using MavuikaSim.Core.Rng;
using static MavuikaSim.Core.Model.Power;

namespace MavuikaSim.Core.Encounters;

public enum EncounterKind { Weak, Normal, Elite, Boss }
public sealed record Encounter(string Id, int Act, EncounterKind Kind, string Formation)
{
    public EnemyState[] Create(ulong seed)
    {
        var rng = new Xoshiro256StarStar(seed);
        int offset = Id == "DecimillipedeElite" ? rng.NextInt(3) : 0;
        return Formation.Split(' ').Select((name, i) =>
        {
            var (lo, hi) = Range(name);
            int hp = lo + rng.NextInt(hi - lo + 1);
            var e = new EnemyState(name, hp);
            var p = e.Powers;
            switch (name)
            {
                case "Toadpole": e.Move = i * 2; break;
                case "Nibbit": if (Id == "NibbitsNormal") e.Move = i; break;
                case "LouseProgenitor": p[CurlUp] = 14; break;
                case "BygoneEffigy": p[Slow] = 1; break;
                case "Byrdonis": p[Territorial] = 1; break;
                case "PhrogParasite": p[Infested] = 4; break;
                case "Vantom": p[Slippery] = 8; break;
                case "KinFollower": p[Minion] = 1; e.Move = 2*i; break;
                case "Exoskeleton": p[HardToKill] = 9; e.Move = i; break;
                case "SlumberingBeetle": p[Plating] = 15; p[Slumber] = 3; break;
                case "DecimillipedeSegmentFront": case "DecimillipedeSegmentMiddle": case "DecimillipedeSegmentBack":
                    e.Hp = e.MaxHp = hp + hp%2;
                    e.Move = (3 - (offset+i)%3)%3;
                    p[Reattach] = 25;
                    break;
                case "Entomancer": p[PersonalHive] = 1; break;
                case "InfestedPrism": p[VitalSpark] = 2; break;
                case "Crusher": case "Rocket": p[CrabRage] = 1; break;
                case "ScrollOfBiting": p[PaperCuts] = 2; e.Move = (3-i)%3; break;
                case "FrogKnight": p[Plating] = 15; break;
                case "GlobeHead": p[Galvanic] = 6; break;
                case "MechaKnight": p[Artifact] = 3; break;
                case "TorchHeadAmalgam": p[Minion] = 1; break;
                case "TestSubject": p[Adaptable] = 1; p[Enrage] = 2; break;
                case "Aeonglass": p[Artifact] = 3; p[WitheringPresence] = 6; break;
            }
            return e;
        }).ToArray();
    }

    public static (int Min, int Max) Range(string id) => id switch
    {
        "Toadpole" => (21, 25),
        "Nibbit" => (42, 46),
        "ShrinkerBeetle" => (38, 40),
        "Mawler" => (72, 72),
        "LouseProgenitor" => (134, 136),
        "Fogmog" => (74, 74),
        "EyeWithTeeth" => (6, 6),
        "VineShambler" => (61, 61),
        "BygoneEffigy" => (127, 127),
        "Byrdonis" => (81, 84),
        "PhrogParasite" => (61, 64),
        "Wriggler" => (17, 21),
        "Vantom" => (173, 173),
        "CeremonialBeast" => (252, 252),
        "KinFollower" => (58, 59),
        "KinPriest" => (190, 190),
        "Tunneler" => (87, 87),
        "Exoskeleton" => (24, 28),
        "HunterKiller" => (121, 121),
        "SpinyToad" => (116, 119),
        "BowlbugRock" => (45, 48),
        "BowlbugSilk" => (40, 43),
        "SlumberingBeetle" => (86, 86),
        "DecimillipedeSegmentFront" => (40, 46),
        "DecimillipedeSegmentMiddle" => (40, 46),
        "DecimillipedeSegmentBack" => (40, 46),
        "Entomancer" => (145, 145),
        "InfestedPrism" => (161, 161),
        "TheInsatiable" => (321, 321),
        "KnowledgeDemon" => (379, 379),
        "Crusher" => (209, 209),
        "Rocket" => (199, 199),
        "DevotedSculptor" => (162, 162),
        "ScrollOfBiting" => (30, 37),
        "FrogKnight" => (191, 191),
        "Fabricator" => (150, 150),
        "GlobeHead" => (148, 148),
        "FlailKnight" => (101, 101),
        "SpectralKnight" => (93, 93),
        "MagiKnight" => (82, 82),
        "MechaKnight" => (300, 300),
        "SoulNexus" => (234, 234),
        "TorchHeadAmalgam" => (199, 199),
        "Queen" => (400, 400),
        "TestSubject" => (100, 100),
        "Aeonglass" => (512, 512),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };
}

public static class EncounterPool
{
    public static readonly IReadOnlyList<Encounter> All = Array.AsReadOnly<Encounter>(
    [
        new("ToadpolesWeak", 1, EncounterKind.Weak, "Toadpole Toadpole"),
        new("NibbitsWeak", 1, EncounterKind.Weak, "Nibbit"),
        new("ShrinkerBeetleWeak", 1, EncounterKind.Weak, "ShrinkerBeetle"),
        new("MawlerNormal", 1, EncounterKind.Normal, "Mawler"),
        new("NibbitsNormal", 1, EncounterKind.Normal, "Nibbit Nibbit"),
        new("FogmogNormal", 1, EncounterKind.Normal, "Fogmog"),
        new("VineShamblerNormal", 1, EncounterKind.Normal, "VineShambler"),
        new("BygoneEffigyElite", 1, EncounterKind.Elite, "BygoneEffigy"),
        new("ByrdonisElite", 1, EncounterKind.Elite, "Byrdonis"),
        new("PhrogParasiteElite", 1, EncounterKind.Elite, "PhrogParasite"),
        new("VantomBoss", 1, EncounterKind.Boss, "Vantom"),
        new("CeremonialBeastBoss", 1, EncounterKind.Boss, "CeremonialBeast"),
        new("TheKinBoss", 1, EncounterKind.Boss, "KinFollower KinFollower KinPriest"),
        new("TunnelerWeak", 2, EncounterKind.Weak, "Tunneler"),
        new("ExoskeletonsWeak", 2, EncounterKind.Weak, "Exoskeleton Exoskeleton Exoskeleton"),
        new("HunterKillerNormal", 2, EncounterKind.Normal, "HunterKiller"),
        new("LouseProgenitorNormal", 2, EncounterKind.Normal, "LouseProgenitor"),
        new("SpinyToadNormal", 2, EncounterKind.Normal, "SpinyToad"),
        new("SlumberingBeetleNormal", 2, EncounterKind.Normal, "BowlbugRock BowlbugSilk SlumberingBeetle"),
        new("DecimillipedeElite", 2, EncounterKind.Elite, "DecimillipedeSegmentFront DecimillipedeSegmentMiddle DecimillipedeSegmentBack"),
        new("EntomancerElite", 2, EncounterKind.Elite, "Entomancer"),
        new("InfestedPrismsElite", 2, EncounterKind.Elite, "InfestedPrism"),
        new("TheInsatiableBoss", 2, EncounterKind.Boss, "TheInsatiable"),
        new("KnowledgeDemonBoss", 2, EncounterKind.Boss, "KnowledgeDemon"),
        new("KaiserCrabBoss", 2, EncounterKind.Boss, "Crusher Rocket"),
        new("DevotedSculptorWeak", 3, EncounterKind.Weak, "DevotedSculptor"),
        new("ScrollsOfBitingWeak", 3, EncounterKind.Weak, "ScrollOfBiting ScrollOfBiting ScrollOfBiting"),
        new("FrogKnightNormal", 3, EncounterKind.Normal, "FrogKnight"),
        new("FabricatorNormal", 3, EncounterKind.Normal, "Fabricator"),
        new("GlobeHeadNormal", 3, EncounterKind.Normal, "GlobeHead"),
        new("KnightsElite", 3, EncounterKind.Elite, "FlailKnight SpectralKnight MagiKnight"),
        new("MechaKnightElite", 3, EncounterKind.Elite, "MechaKnight"),
        new("SoulNexusElite", 3, EncounterKind.Elite, "SoulNexus"),
        new("QueenBoss", 3, EncounterKind.Boss, "TorchHeadAmalgam Queen"),
        new("TestSubjectBoss", 3, EncounterKind.Boss, "TestSubject"),
        new("AeonglassBoss", 3, EncounterKind.Boss, "Aeonglass"),
    ]);
    public static Encounter Get(string id) => All.Single(e => e.Id == id);
}
