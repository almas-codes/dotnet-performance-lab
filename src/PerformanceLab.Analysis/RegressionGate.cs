namespace PerformanceLab.Analysis;

/// <summary>A single mean measurement keyed by benchmark identity.</summary>
public sealed record GateSample(string Key, double MeanNs);

public enum GateStatus
{
    /// <summary>Present in both runs and within the threshold.</summary>
    Ok,
    /// <summary>Present in both runs and slower than the baseline by more than the threshold.</summary>
    Regressed,
    /// <summary>Present in the baseline but absent from the current run. Counts as a failure.</summary>
    Missing,
    /// <summary>Present only in the current run. Informational.</summary>
    New
}

public sealed record GateFinding(string Key, GateStatus Status, double? BaselineNs, double? CurrentNs, double? ChangeRatio);

public sealed record GateReport(IReadOnlyList<GateFinding> Findings, double Threshold)
{
    public bool Passed => !Findings.Any(f => f.Status is GateStatus.Regressed or GateStatus.Missing);
}

public static class RegressionGate
{
    private const double Tolerance = 1e-9;

    /// <summary>
    /// Compares current means against baseline means. A benchmark regresses when
    /// current / baseline - 1 is greater than <paramref name="threshold"/> (0.10 = 10% slower).
    /// </summary>
    public static GateReport Evaluate(IEnumerable<GateSample> baseline, IEnumerable<GateSample> current, double threshold)
    {
        if (threshold < 0 || double.IsNaN(threshold))
        {
            throw new ArgumentOutOfRangeException(nameof(threshold), "Threshold must be zero or positive.");
        }

        var baselineByKey = Collapse(baseline);
        var currentByKey = Collapse(current);
        var findings = new List<GateFinding>();

        foreach (var (key, baselineNs) in baselineByKey.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (!currentByKey.TryGetValue(key, out var currentNs))
            {
                findings.Add(new GateFinding(key, GateStatus.Missing, baselineNs, null, null));
                continue;
            }

            if (baselineNs <= 0)
            {
                findings.Add(new GateFinding(key, GateStatus.Ok, baselineNs, currentNs, null));
                continue;
            }

            var ratio = currentNs / baselineNs - 1.0;
            var status = ratio > threshold + Tolerance ? GateStatus.Regressed : GateStatus.Ok;
            findings.Add(new GateFinding(key, status, baselineNs, currentNs, ratio));
        }

        foreach (var (key, currentNs) in currentByKey.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (!baselineByKey.ContainsKey(key))
            {
                findings.Add(new GateFinding(key, GateStatus.New, null, currentNs, null));
            }
        }

        return new GateReport(findings, threshold);
    }

    private static Dictionary<string, double> Collapse(IEnumerable<GateSample> samples)
    {
        return samples
            .GroupBy(s => s.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Average(s => s.MeanNs), StringComparer.Ordinal);
    }
}
