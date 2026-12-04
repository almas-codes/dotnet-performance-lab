using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PerformanceLab.Reporting;

/// <summary>One benchmark measurement in the machine-readable summary.</summary>
public sealed record BenchmarkSummaryEntry(
    string Benchmark,
    string Method,
    string Parameters,
    double MeanNs,
    double AllocatedBytes,
    double StdDevNs)
{
    [JsonIgnore]
    public string Key => $"{Benchmark} | {Method} | {Parameters}";
}

/// <summary>The machine-readable result of one runner invocation (reports/latest/summary.json).</summary>
public sealed record BenchmarkSummaryDocument(
    DateTimeOffset GeneratedUtc,
    string Mode,
    string Runtime,
    IReadOnlyList<BenchmarkSummaryEntry> Entries);

public static class BenchmarkSummaryJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static BenchmarkSummaryDocument Create(string mode, IEnumerable<BenchmarkRunEntry> entries)
    {
        var rows = entries
            .OrderBy(e => e.Benchmark, StringComparer.Ordinal)
            .ThenBy(e => e.Method, StringComparer.Ordinal)
            .ThenBy(e => e.Parameters, StringComparer.Ordinal)
            .Select(e => new BenchmarkSummaryEntry(e.Benchmark, e.Method, e.Parameters, e.MeanNs, e.AllocatedBytes, e.StandardDeviationNs))
            .ToList();

        return new BenchmarkSummaryDocument(
            DateTimeOffset.UtcNow,
            mode,
            RuntimeInformation.FrameworkDescription,
            rows);
    }

    public static async Task WriteAsync(string path, BenchmarkSummaryDocument document, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, document, Options, cancellationToken);
    }

    public static async Task<BenchmarkSummaryDocument> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<BenchmarkSummaryDocument>(stream, Options, cancellationToken)
            ?? throw new InvalidDataException($"Empty benchmark summary: {path}");
    }
}
