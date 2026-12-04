using PerformanceLab.Analysis;

namespace PerformanceLab.Analysis.Tests;

public class RegressionGateTests
{
    [Fact]
    public void Evaluate_Passes_When_Current_Is_Within_Threshold()
    {
        var report = RegressionGate.Evaluate(
            [new GateSample("a", 100)],
            [new GateSample("a", 105)],
            threshold: 0.10);

        Assert.True(report.Passed);
        Assert.Equal(GateStatus.Ok, Assert.Single(report.Findings).Status);
    }

    [Fact]
    public void Evaluate_Passes_Exactly_At_Threshold()
    {
        var report = RegressionGate.Evaluate(
            [new GateSample("a", 100)],
            [new GateSample("a", 110)],
            threshold: 0.10);

        Assert.True(report.Passed);
    }

    [Fact]
    public void Evaluate_Fails_When_Slower_Than_Threshold()
    {
        var report = RegressionGate.Evaluate(
            [new GateSample("a", 100)],
            [new GateSample("a", 111)],
            threshold: 0.10);

        Assert.False(report.Passed);
        var finding = Assert.Single(report.Findings);
        Assert.Equal(GateStatus.Regressed, finding.Status);
        Assert.Equal(0.11, finding.ChangeRatio!.Value, precision: 6);
    }

    [Fact]
    public void Evaluate_Passes_When_Faster()
    {
        var report = RegressionGate.Evaluate(
            [new GateSample("a", 100)],
            [new GateSample("a", 40)],
            threshold: 0.10);

        Assert.True(report.Passed);
    }

    [Fact]
    public void Evaluate_Fails_When_Baseline_Benchmark_Is_Missing_From_Current()
    {
        var report = RegressionGate.Evaluate(
            [new GateSample("a", 100), new GateSample("b", 50)],
            [new GateSample("a", 100)],
            threshold: 0.10);

        Assert.False(report.Passed);
        Assert.Contains(report.Findings, f => f.Key == "b" && f.Status == GateStatus.Missing);
    }

    [Fact]
    public void Evaluate_Reports_New_Benchmarks_Without_Failing()
    {
        var report = RegressionGate.Evaluate(
            [new GateSample("a", 100)],
            [new GateSample("a", 100), new GateSample("c", 10)],
            threshold: 0.10);

        Assert.True(report.Passed);
        Assert.Contains(report.Findings, f => f.Key == "c" && f.Status == GateStatus.New);
    }

    [Fact]
    public void Evaluate_Throws_For_Negative_Threshold()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RegressionGate.Evaluate([], [], threshold: -0.1));
    }
}
