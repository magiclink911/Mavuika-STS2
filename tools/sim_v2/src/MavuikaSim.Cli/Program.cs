using System.Text.Json;
using MavuikaSim.Core.Ai;
using MavuikaSim.Core.Experiments;

if (args.Length == 0)
{
    Console.WriteLine("Usage: MavuikaSim.Cli <calibrate|replay|natural|paired> [options]");
    return 0;
}

string cmd = args[0].ToLowerInvariant();
int GetInt(string flag, int def)
{
    int idx = Array.IndexOf(args, flag);
    return idx >= 0 && idx + 1 < args.Length && int.TryParse(args[idx + 1], out int v) ? v : def;
}
string GetStr(string flag, string def)
{
    int idx = Array.IndexOf(args, flag);
    return idx >= 0 && idx + 1 < args.Length ? args[idx + 1] : def;
}

static void PrintSummary(CalibrationSummary s)
{
    Console.WriteLine($"\n=== {s.Label} (N={s.Runs}, {s.MsPerRun:F1} ms/run) ===");
    Console.WriteLine($"  Act 2: {s.Act2Pct:F1}% | Act 3: {s.Act3Pct:F1}% | Win: {s.WinPct:F1}% (±{s.Ci95Half:F1}pp) | Win(No-SL): {s.WinNoSlPct:F1}%");
    Console.WriteLine($"  AvgFloor: {s.AvgFloor:F2}/48 | WinDeck: {s.WinDeckSize:F1} | WinElites: {s.WinElites:F1} | SL Triggers/Run: {s.AvgSlTriggers:F2} | SL Rescues/Run: {s.AvgSlRescues:F2}");
    Console.WriteLine("  Top Deaths: " + string.Join(", ", s.TopDeaths.Take(8).Select(d => $"{d.Encounter}:{d.Deaths}")));
}

if (cmd == "calibrate")
{
    int runs = GetInt("--runs", 200);
    int threads = GetInt("--threads", 8);
    var (icSl, _) = ExperimentRunner.RunBatch("Ironclad A0 (SL=1)", true, runs, 1, threads, 1001);
    PrintSummary(icSl);
    var (icNoSl, _) = ExperimentRunner.RunBatch("Ironclad A0 (SL=0)", true, runs, 0, threads, 1001);
    PrintSummary(icNoSl);
    var (mvSl, _) = ExperimentRunner.RunBatch("Mavuika v0.2.04 A0 (SL=1)", false, runs, 1, threads, 1001);
    PrintSummary(mvSl);
    return 0;
}

if (cmd == "replay")
{
    bool ic = GetStr("--char", "mavuika").Equals("ironclad", StringComparison.OrdinalIgnoreCase);
    ulong seed = (ulong)GetInt("--seed", 1001);
    int sl = GetInt("--sl", 1);
    var buf = new ReplayBuffer();
    var rec = ExperimentRunner.RunSingle(seed, ic, sl, buf);
    Console.WriteLine($"=== Replay: {rec.Character} seed={seed} SL={sl} -> {(rec.Won ? "WIN" : $"DEAD F{rec.Floor} ({rec.DeathEncounter})")} | Deck={rec.DeckSize} | Elites={rec.ElitesFought} | SL={rec.SlTriggers}/{rec.SlRescues} ===");
    Console.WriteLine("Relics: " + string.Join(", ", rec.FinalRelics));
    Console.WriteLine("Deck: " + string.Join(", ", rec.FinalDeck));
    Console.WriteLine("\n--- Sample Key Turns (Last 25 turns) ---");
    foreach (var step in buf.Steps.TakeLast(25))
    {
        Console.WriteLine($"F{step.Floor:D2} [{step.Encounter}] (试#{step.Attempt + 1}) T{step.Turn} | HP {step.HpBefore}/{step.MaxHp} E{step.EnergyBefore} NS{step.NsBefore} | 敌:{step.EnemiesSummary}");
        Console.WriteLine($"   出牌: {step.ActionsSummary} -> HP {step.HpAfter} (分 {step.ChosenScore} / 次 {step.RunnerUpScore}{(step.PickedRunnerUp ? " [微误判]" : "")})");
    }
    return 0;
}

if (cmd == "natural")
{
    int mvRuns = GetInt("--mv", 2000);
    int icRuns = GetInt("--ic", 1000);
    int noSlRuns = GetInt("--nosl", 500);
    int threads = GetInt("--threads", 8);
    string outDir = GetStr("--out", "results");
    Directory.CreateDirectory(outDir);

    var (icSlSum, icSlRecs) = ExperimentRunner.RunBatch("Ironclad A0 (SL=1)", true, icRuns, 1, threads, 10001);
    PrintSummary(icSlSum);
    ExperimentRunner.SaveJsonl(Path.Combine(outDir, "ironclad_sl1.jsonl"), icSlRecs);

    var (icNoSlSum, icNoSlRecs) = ExperimentRunner.RunBatch("Ironclad A0 (SL=0)", true, noSlRuns, 0, threads, 10001);
    PrintSummary(icNoSlSum);
    ExperimentRunner.SaveJsonl(Path.Combine(outDir, "ironclad_sl0.jsonl"), icNoSlRecs);

    var (mvSlSum, mvSlRecs) = ExperimentRunner.RunBatch("Mavuika v0.2.04 A0 (SL=1)", false, mvRuns, 1, threads, 20001);
    PrintSummary(mvSlSum);
    ExperimentRunner.SaveJsonl(Path.Combine(outDir, "mavuika_sl1.jsonl"), mvSlRecs);

    var (mvNoSlSum, mvNoSlRecs) = ExperimentRunner.RunBatch("Mavuika v0.2.04 A0 (SL=0)", false, noSlRuns, 0, threads, 20001);
    PrintSummary(mvNoSlSum);
    ExperimentRunner.SaveJsonl(Path.Combine(outDir, "mavuika_sl0.jsonl"), mvNoSlRecs);

    File.WriteAllText(Path.Combine(outDir, "summaries.json"),
        JsonSerializer.Serialize(new[] { icSlSum, icNoSlSum, mvSlSum, mvNoSlSum }, new JsonSerializerOptions { WriteIndented = true }));
    return 0;
}

if (cmd == "paired")
{
    int pairs = GetInt("--pairs", 240);
    int threads = GetInt("--threads", 8);
    string outDir = GetStr("--out", "results");
    string cardsArg = GetStr("--cards", "");
    Directory.CreateDirectory(outDir);
    string[] focusCards = string.IsNullOrWhiteSpace(cardsArg)
        ? [
            "StrongestName", "NightbreakFlame", "SacredFlameLegacy", "BlazingReckoning",
            "ScorchedEarth", "SunsFall", "SunfallSlash", "SelfImmolation",
            "DeathsThreshold", "FuelDraw", "UndyingEmbers", "EmergencyBrake",
            "Fishtail", "RazorOvertake", "Drift", "HeroesPilgrimage",
            "ShatterDespair", "BurningHeart"
        ]
        : cardsArg.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    Console.WriteLine($"Running Paired Counterfactual Add-One-In for {focusCards.Length} cards × {pairs} pairs (SL=1, {threads} threads)...");
    var res = ExperimentRunner.RunPairedCounterfactuals(focusCards, pairs, 1, threads, 50_000);
    foreach (var r in res)
        Console.WriteLine($"  {r.CardName,-8} ({r.CardId,-20}) | ΔWin: {r.DeltaWinPp:+0.0;-0.0;0.0}pp (±{r.Ci95HalfPp:F1}pp) | Take {r.TakeWins}/{r.Pairs} vs Skip {r.SkipWins}/{r.Pairs} | ΔFloor: {r.DeltaFloor:+0.00;-0.00;0.00}");
    File.WriteAllText(Path.Combine(outDir, "paired_counterfactual.json"),
        JsonSerializer.Serialize(res, new JsonSerializerOptions { WriteIndented = true }));
    return 0;
}

if (cmd == "mavuika-only")
{
    int mvRuns = GetInt("--mv", 1000);
    int threads = GetInt("--threads", 8);
    string outDir = GetStr("--out", "results_rework5");
    Directory.CreateDirectory(outDir);
    var (mvSlSum, mvSlRecs) = ExperimentRunner.RunBatch("Mavuika v0.2.05-draft (SL=1)", false, mvRuns, 1, threads, 20001);
    PrintSummary(mvSlSum);
    ExperimentRunner.SaveJsonl(Path.Combine(outDir, "mavuika_sl1.jsonl"), mvSlRecs);
    File.WriteAllText(Path.Combine(outDir, "summaries.json"),
        JsonSerializer.Serialize(new[] { mvSlSum }, new JsonSerializerOptions { WriteIndented = true }));
    return 0;
}

if (cmd == "ablation")
{
    int runs = GetInt("--runs", 600);
    int threads = GetInt("--threads", 8);
    string outDir = GetStr("--out", "results");
    Directory.CreateDirectory(outDir);

    var (baseSum, _) = ExperimentRunner.RunBatch("Baseline v0.2.04+hookfix (99HP, T1Ignite=ON, DecayArena=ON, SL=1)", false, runs, 1, threads, 80_001);
    PrintSummary(baseSum);
    var (noT1Sum, _) = ExperimentRunner.RunBatch("Ablation A: Turn-1 Ignite OFF (keep +10 NS)", false, runs, 1, threads, 80_001, p => p.AblateNoTurn1Ignite = true);
    PrintSummary(noT1Sum);
    var (noDecayArenaSum, _) = ExperimentRunner.RunBatch("Ablation B: Natural-Decay SacredFlameArena OFF (pre-hookfix)", false, runs, 1, threads, 80_001, p => p.AblateNoNaturalDecayArena = true);
    PrintSummary(noDecayArenaSum);
    var (hp80Sum, _) = ExperimentRunner.RunBatch("Ablation C: Mavuika 80 MaxHP (Ironclad HP parity diagnostic)", false, runs, 1, threads, 80_001, p => { p.MaxHp = 80; p.CurrentHp = 80; });
    PrintSummary(hp80Sum);

    File.WriteAllText(Path.Combine(outDir, "ablations.json"),
        JsonSerializer.Serialize(new[] { baseSum, noT1Sum, noDecayArenaSum, hp80Sum }, new JsonSerializerOptions { WriteIndented = true }));
    return 0;
}

Console.WriteLine($"Unknown command: {cmd}");
return 1;
