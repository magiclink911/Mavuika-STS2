global using MavuikaSim.Core.Engine;
global using MavuikaSim.Core.Model;
global using MavuikaSim.Core.Cards.Mavuika;
global using static MavuikaSim.Core.Encounters.TestStubEncounters;
global using static MavuikaSim.Core.Model.Power;
global using static Gate;
using System.Diagnostics;

var timer = Stopwatch.StartNew();
var suites = new (string Name, Action Run)[]
{
    ("A Catalog", Suites.A), ("B Nightsoul", Suites.B), ("C Vehicles", Suites.C),
    ("D Damage", Suites.D), ("E Discovery", Suites.E), ("F Invariants", Suites.F),
    ("G Ironclad", Suites.G), ("H Encounters", Suites.H), ("I World", Suites.I),
    ("J Gate2", Suites.J)
};
foreach (var suite in suites)
{
    if (args.Length != 0 && !args.Contains(suite.Name[..1])) continue;
    int prev = Total, failures = Failed;
    suite.Run();
    Console.WriteLine($"{suite.Name}: {Total - prev - Failed + failures}/{Total - prev} passed");
}
Console.WriteLine($"Gate-1: {Total - Failed}/{Total} passed, {Failed} failed ({timer.Elapsed.TotalMilliseconds:F1} ms)");
return Failed == 0 && Total > 0 ? 0 : 1;
