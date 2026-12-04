# Contributing

1. Add a BenchmarkDotNet class under `src/PerformanceLab.Benchmarks/<Category>/`.
2. Implement `IBenchmarkScenario` in the same file. Add `[RequiresDatabase]` if the benchmark needs PostgreSQL.
3. Add a README under `benchmarks/<Category>/<benchmark-id>/`.
4. Run `dotnet test dotnet-performance-lab.slnx` (`BenchmarkValidationTests` validates the catalog).
5. Run a quick benchmark: `dotnet run -c Release --project src/PerformanceLab.Runner -- --quick --benchmark <id>`.

Database benchmarks should use `PostgresBenchmarkFixture` and document Docker setup in the benchmark README.

Pull requests run a quick benchmark and the regression gate in CI. If your change is intentionally slower, explain why in the PR and update your machine's baseline in `reports/baseline/<os>-<arch>/` on the machine the gate compares against.
