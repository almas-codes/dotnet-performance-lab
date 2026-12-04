using System.Globalization;
using System.Reflection;
using BenchmarkDotNet.Running;
using PerformanceLab.Analysis;
using PerformanceLab.Benchmarks.Collections;
using PerformanceLab.Benchmarks.Infrastructure;
using PerformanceLab.Abstractions.Catalog;
using PerformanceLab.Core.Catalog;
using PerformanceLab.Core.Configuration;
using PerformanceLab.Core.Environment;
using PerformanceLab.Core.Repository;
using PerformanceLab.Reporting;

const string DefaultCurrent = "reports/latest/summary.json";
const double DefaultThreshold = 0.10;

var repoRoot = RepositoryLocator.TryFindRoot(AppContext.BaseDirectory)
    ?? throw new DirectoryNotFoundException(
        $"{RepositoryLocator.SolutionFileName} was not found above {AppContext.BaseDirectory}. Run the runner from inside the repository.");

return args.Length > 0 && args[0] == "gate"
    ? await RunGateAsync(repoRoot, args.Skip(1).ToArray())
    : await RunBenchmarksAsync(repoRoot, args);

static async Task<int> RunBenchmarksAsync(string repoRoot, string[] args)
{
    if (HasFlag(args, "--help") || HasFlag(args, "-h"))
    {
        PrintUsage();
        return 0;
    }

    var mode = HasFlag(args, "--quick") ? BenchmarkRunMode.Quick
        : HasFlag(args, "--deep") ? BenchmarkRunMode.Deep
        : BenchmarkRunMode.Standard;
    var filter = Option(args, "--benchmark");

    var scenarios = new ReflectionBenchmarkCatalog(typeof(ListVsDictionaryLookupScenario).Assembly)
        .GetScenarios()
        .Where(s => filter is null || string.Equals(s.Id, filter, StringComparison.OrdinalIgnoreCase))
        .ToList();

    if (scenarios.Count == 0)
    {
        Console.Error.WriteLine($"No scenario with id '{filter}'.");
        return 2;
    }

    var databaseAvailable = await PostgresBenchmarkFixture.IsAvailableAsync();
    var latestDirectory = Path.Combine(repoRoot, "reports", "latest");
    var rawDirectory = Path.Combine(latestDirectory, "raw");

    // BenchmarkDotNet resolves ArtifactsPath from the current directory, so pin it to the repository root.
    Directory.SetCurrentDirectory(repoRoot);
    if (Directory.Exists(rawDirectory))
    {
        Directory.Delete(rawDirectory, recursive: true);
    }

    var config = new PerformanceLabBenchmarkConfig(mode);
    var skipped = new List<string>();

    foreach (var scenario in scenarios)
    {
        if (scenario.BenchmarkType.GetCustomAttribute<RequiresDatabaseAttribute>() is not null && !databaseAvailable)
        {
            Console.WriteLine($"SKIP {scenario.Id}: PostgreSQL did not accept the connection (not running, or credentials differ from PERFLAB_POSTGRES). See README.");
            skipped.Add(scenario.Id);
            continue;
        }

        Console.WriteLine($"=== {scenario.Id} [{mode}] ===");
        BenchmarkRunner.Run(scenario.BenchmarkType, config);
    }

    var entries = LatestRunSummaryWriter.ReadEntries(rawDirectory);
    LatestRunSummaryWriter.WriteMarkdownSummary(repoRoot, entries);
    await BenchmarkSummaryJson.WriteAsync(
        Path.Combine(latestDirectory, "summary.json"),
        BenchmarkSummaryJson.Create(mode.ToString(), entries));
    await EnvironmentFingerprint.WriteAsync(Path.Combine(latestDirectory, "environment.json"));

    Console.WriteLine();
    Console.WriteLine($"Wrote {entries.Count} measurements to reports/latest/ (summary.md, summary.json, environment.json).");
    if (skipped.Count > 0)
    {
        Console.WriteLine($"Skipped (no database): {string.Join(", ", skipped)}. They are missing from this run.");
    }

    return 0;
}

static async Task<int> RunGateAsync(string repoRoot, string[] args)
{
    if (HasFlag(args, "--help") || HasFlag(args, "-h"))
    {
        PrintUsage();
        return 0;
    }

    // Baselines are per machine class, so the default is reports/baseline/<environment tag>/summary.json.
    var baselinePath = Resolve(repoRoot, Option(args, "--baseline")
        ?? $"reports/baseline/{EnvironmentTag.Current}/summary.json");
    var currentPath = Resolve(repoRoot, Option(args, "--current") ?? DefaultCurrent);
    var allowMissingBaseline = HasFlag(args, "--allow-missing-baseline");
    var thresholdText = Option(args, "--threshold") ?? DefaultThreshold.ToString(CultureInfo.InvariantCulture);

    if (!double.TryParse(thresholdText, NumberStyles.Float, CultureInfo.InvariantCulture, out var threshold) || threshold < 0)
    {
        Console.Error.WriteLine($"Invalid --threshold '{thresholdText}'. Use a fraction, such as 0.10 for 10%.");
        return 2;
    }

    if (!File.Exists(baselinePath) && allowMissingBaseline)
    {
        Console.WriteLine($"NOT ENFORCED: no baseline at {baselinePath}. Record one with the baseline steps in README.md, then commit it.");
        return 0;
    }

    if (!File.Exists(baselinePath) || !File.Exists(currentPath))
    {
        Console.Error.WriteLine($"Missing input. Baseline exists: {File.Exists(baselinePath)} ({baselinePath}). Current exists: {File.Exists(currentPath)} ({currentPath}).");
        return 2;
    }

    var baseline = await BenchmarkSummaryJson.ReadAsync(baselinePath);
    var current = await BenchmarkSummaryJson.ReadAsync(currentPath);
    var report = RegressionGate.Evaluate(
        baseline.Entries.Select(e => new GateSample(e.Key, e.MeanNs)),
        current.Entries.Select(e => new GateSample(e.Key, e.MeanNs)),
        threshold);

    Console.WriteLine($"Regression gate: fail if slower than baseline by more than {threshold:P0}.");
    Console.WriteLine($"Baseline: {baseline.Mode}, {baseline.GeneratedUtc:u}  |  Current: {current.Mode}, {current.GeneratedUtc:u}");
    Console.WriteLine();
    foreach (var finding in report.Findings)
    {
        var baselineText = finding.BaselineNs is { } b ? b.ToString("N2", CultureInfo.InvariantCulture) : "-";
        var currentText = finding.CurrentNs is { } c ? c.ToString("N2", CultureInfo.InvariantCulture) : "-";
        var changeText = finding.ChangeRatio is { } r ? r.ToString("+0.0%;-0.0%;0.0%", CultureInfo.InvariantCulture) : "-";
        Console.WriteLine($"{finding.Status,-10} {changeText,8}  {baselineText,12} -> {currentText,-12}  {finding.Key}");
    }

    Console.WriteLine();
    Console.WriteLine(report.Passed ? "PASS" : "FAIL: regressions or missing benchmarks found.");
    return report.Passed ? 0 : 1;
}

static string Resolve(string repoRoot, string path) =>
    Path.IsPathRooted(path) ? path : Path.Combine(repoRoot, path);

static bool HasFlag(string[] args, string flag) =>
    args.Contains(flag, StringComparer.OrdinalIgnoreCase);

static string? Option(string[] args, string name)
{
    for (var i = 0; i < args.Length - 1; i++)
    {
        if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
        {
            return args[i + 1];
        }
    }

    return null;
}

static void PrintUsage()
{
    Console.WriteLine("""
        PerformanceLab runner

        Run benchmarks (use Release):
          dotnet run -c Release --project src/PerformanceLab.Runner -- [--quick | --deep] [--benchmark <id>]
            --quick          1 warmup, 3 iterations. Default is Standard (3 warmup, 10 iterations).
            --deep           5 warmup, 20 iterations (slow).
            --benchmark id   Run one scenario, for example dictionary-vs-list.

        Regression gate (reports/latest/summary.json vs the baseline for this machine):
          dotnet run -c Release --project src/PerformanceLab.Runner -- gate [--threshold 0.10] [--baseline path] [--current path] [--allow-missing-baseline]
            Default baseline: reports/baseline/<os>-<arch>/summary.json for this machine.
            --allow-missing-baseline   exit 0 with a warning when no baseline exists for this machine.

        Exit codes: 0 ok, 1 regression or missing benchmark, 2 usage or input error.
        """);
}
