using PerformanceLab.Reporting;

namespace PerformanceLab.Reporting.Tests;

public class BenchmarkSummaryJsonTests
{
    [Fact]
    public async Task WriteAsync_Then_ReadAsync_Round_Trips_Entries()
    {
        var root = Path.Combine(Path.GetTempPath(), "perflab-summary-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(root, "summary.json");

        try
        {
            var document = BenchmarkSummaryJson.Create("Quick",
            [
                new BenchmarkRunEntry("DemoBenchmark", "MethodA", "Size=10", 12.5, 64, 1.2)
            ]);

            await BenchmarkSummaryJson.WriteAsync(path, document);
            var read = await BenchmarkSummaryJson.ReadAsync(path);

            Assert.Equal("Quick", read.Mode);
            var entry = Assert.Single(read.Entries);
            Assert.Equal("DemoBenchmark | MethodA | Size=10", entry.Key);
            Assert.Equal(12.5, entry.MeanNs);
            Assert.Equal(64, entry.AllocatedBytes);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
