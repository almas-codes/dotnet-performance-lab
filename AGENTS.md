# AGENTS.md

## Purpose
`dotnet-performance-lab` is a catalog of reproducible BenchmarkDotNet experiments that answer concrete .NET engineering questions, such as dictionary vs list lookup, EF Core vs Dapper vs ADO.NET, and offset vs keyset pagination. Every scenario carries an id, category, description, hypothesis, a benchmark class with a baseline, and a methodology README. Database scenarios run against a local PostgreSQL started with Docker Compose. A Blazor Server dashboard lists the catalog.

## Known repo state (read first)
- `src/PerformanceLab.Runner` (console app) runs the benchmarks: `dotnet run -c Release --project src/PerformanceLab.Runner -- --quick [--benchmark <id>]`. It writes `reports/latest/` and has a `gate` subcommand that compares with the per-machine baseline `reports/baseline/<os>-<arch>/summary.json`.
- Benchmarks marked `[RequiresDatabase]` are skipped by the runner when PostgreSQL is unreachable.
- `RepositoryLocator` (Core) finds the repo root by walking up to `dotnet-performance-lab.slnx`. The runner and the Web results page use it.
- `global.json` pins SDK `10.0.100` with `rollForward: latestFeature`. CI's `setup-dotnet` reads it.
- These projects contain only a `.csproj`, no sources: `PerformanceLab.Data.Dapper`, `PerformanceLab.Data.AdoNet`, and the projects that are not in the solution (`AspNetCore`, `Caching`, `Concurrency`, `Runtime`, `Serialization`).
- Do not "fix" any of this unless the task asks you to. Work around it with the per-project commands below.

## Tech stack
- .NET 10 (`net10.0`), C# 13 (`LangVersion` 13.0), nullable and implicit usings enabled. Settings live in `Directory.Build.props`, which also turns on `EnforceCodeStyleInBuild` and `GenerateDocumentationFile` and suppresses warnings 1591 and NU1903.
- Central package management in `Directory.Packages.props`, with transitive pinning on: BenchmarkDotNet 0.14.0, EF Core 10.0.0, Npgsql / Npgsql.EFCore 10.0.0, Dapper 2.1.66, System.CommandLine 2.0.0-beta4 (no project uses it yet), and xunit 2.9.3 with Microsoft.AspNetCore.Mvc.Testing 10.0.0 for tests.
- PostgreSQL 16.4 (`infrastructure/docker/docker-compose.yml`). Blazor Server for the web dashboard. Local tool: `dotnet-ef` 10.0.12 (`dotnet-tools.json`).

## Repo map
| Path | Responsibility |
|---|---|
| `src/PerformanceLab.Abstractions` | `IBenchmarkScenario` and `IBenchmarkCatalog` (`Catalog/`), plus result and environment records (`Models/BenchmarkModels.cs`). No dependencies. |
| `src/PerformanceLab.Core` | `ReflectionBenchmarkCatalog`, `PerformanceLabBenchmarkConfig` (Quick/Standard/Deep jobs), `BenchmarkCatalogValidator`, `EnvironmentFingerprint`. |
| `src/PerformanceLab.Benchmarks` | The 6 scenarios, one file per scenario in `<Category>/`, plus `Infrastructure/PostgresBenchmarkFixture.cs`. |
| `src/PerformanceLab.Data` | POCO entities `Customer` and `Order` (`Entities.cs`). |
| `src/PerformanceLab.Data.EfCore` | `PerformanceDbContext` (Npgsql). There are no migrations: the schema comes from `EnsureCreatedAsync`. |
| `src/PerformanceLab.Data.Dapper`, `.Data.AdoNet` | Package-reference shells only, with no code. |
| `src/PerformanceLab.Analysis` | `BenchmarkResultAnalyzer` (stability check, percent difference). |
| `src/PerformanceLab.Reporting` | `LatestRunSummaryWriter`: reads BDN `*-report-full.json` and writes `reports/latest/summary.md`. `BenchmarkSummaryJson`: reads and writes `summary.json` (the gate input). |
| `src/PerformanceLab.Runner` | Console entry point. Runs scenarios through BenchmarkDotNet, writes `reports/latest/`, and runs `gate`. |
| `src/PerformanceLab.Web` | Blazor Server dashboard. `Home.razor` renders the catalog. `Results.razor` (`/results`) shows `reports/latest/summary.json`. |
| `tests/*` | xunit projects: `Analysis.Tests`, `Core.Tests`, `Reporting.Tests`, `BenchmarkValidationTests`, `IntegrationTests` (Web + Postgres). |
| `benchmarks/<Category>/<id>/README.md` | Per-scenario methodology. The validator requires this file. |
| `docs/methodology/fair-comparison.md` | Benchmarking rules. |
| `infrastructure/` | Docker Compose for Postgres, plus `start-databases.ps1`, `stop-databases.ps1` and `qa.ps1`. |
| `reports/latest/` | `summary.md`, `summary.json` and `environment.json` are tracked. `raw/` (BDN artifacts) is gitignored and deleted at the start of each runner run. |
| `reports/baseline/<os>-<arch>/` | `summary.json` per machine class, the committed reference for the regression gate. `windows-x64` exists. `linux-x64` is recorded from the manual CI run. |

Dependency direction: `Web -> Benchmarks, Core, Analysis, Reporting -> Abstractions`. `Benchmarks -> Core, Data.EfCore, Data.Dapper, Data.AdoNet`. `Data.* -> Data -> Abstractions`. `Core -> Abstractions` (+BenchmarkDotNet). `Abstractions` has no references. Keep dependencies pointing downward.

## Commands (run from repo root)
| Task | Command | Status |
|---|---|---|
| Test (per project) | `dotnet test tests/PerformanceLab.Core.Tests/PerformanceLab.Core.Tests.csproj` (repeat for each `tests/*/*.csproj`) | verified, all pass. Postgres tests no-op when the DB is down |
| Build a project | `dotnet build src/PerformanceLab.Web/PerformanceLab.Web.csproj` (pulls in all used libraries) | verified through the test builds |
| Build / test solution | `dotnet build dotnet-performance-lab.slnx` / `dotnet test dotnet-performance-lab.slnx` | verified, all pass |
| Run dashboard | `dotnet run --project src/PerformanceLab.Web` | unverified. `IntegrationTests` checks that `/` renders |
| Start / stop Postgres | `./infrastructure/scripts/start-databases.ps1` / `stop-databases.ps1` | unverified |
| Full QA | `./infrastructure/scripts/qa.ps1` (restore, build, test, check committed reports) | unverified |
| Quick benchmark run | `dotnet run -c Release --project src/PerformanceLab.Runner -- --quick` (add `--benchmark <id>` for one) | verified for the non-database scenarios on Windows. Database scenarios need Postgres |
| Full benchmark run | `dotnet run -c Release --project src/PerformanceLab.Runner --` (Standard) | unverified and slow. Do not use as a check |
| Regression gate | `dotnet run -c Release --project src/PerformanceLab.Runner -- gate --threshold 0.10` | compares `reports/latest` with the baseline for this machine. Runs on PRs in CI with `--allow-missing-baseline` |
| Format | `dotnet format <project>.csproj --verify-no-changes` | unverified. There is no `.editorconfig` |

Postgres connection: `PERFLAB_POSTGRES` env var. If it is unset, the default is `Host=localhost;Port=5432;Database=perf_lab;Username=postgres;Password=perf_lab_dev` (dev-only credentials).

## Architecture and flow
1. A scenario is a class implementing `IBenchmarkScenario` (`Id`, `Name`, `Category`, `Description`, `Hypothesis`, `BenchmarkType`). It sits next to its BDN class `<Name>Benchmark` in the same file.
2. `ReflectionBenchmarkCatalog(Assembly)` discovers scenarios by reflection (`Activator.CreateInstance`, so it needs a parameterless constructor) and sorts them by `Category`, then `Name`.
3. `BenchmarkCatalogValidator.Validate(assembly, repoRoot)` returns `BenchmarkValidationIssue(Code, Message)` for: an empty catalog, a missing or duplicate id, missing metadata, fewer than 2 `[Benchmark]` methods, no `Baseline = true` method, or a missing `benchmarks/<Category>/<Id>/README.md`.
4. `PerformanceLabBenchmarkConfig(BenchmarkRunMode)` adds MemoryDiagnoser and the GitHub Markdown and full JSON exporters, and sets `ArtifactsPath` to `<cwd>/reports/latest/raw`. Quick runs 1 warmup and 3 iterations, Standard 3/10, Deep 5/20.
5. The runner (`PerformanceLab.Runner/Program.cs`) runs each scenario's `BenchmarkType` with `BenchmarkRunner.Run`. Then `LatestRunSummaryWriter.ReadEntries(rawDir)` reads the artifacts, `WriteMarkdownSummary` writes `summary.md`, `BenchmarkSummaryJson.WriteAsync` writes `summary.json`, and `EnvironmentFingerprint.WriteAsync` writes `environment.json`.
6. The gate: `RegressionGate.Evaluate` (Analysis) takes baseline and current means keyed by `Benchmark | Method | Parameters`. It fails on a ratio above the threshold, or on a baseline key missing from the current run. New keys are informational.
6. Web registers `IBenchmarkCatalog` as a singleton built from the Benchmarks assembly (`src/PerformanceLab.Web/Program.cs`). `Program.Partial.cs` exposes `Program` for `WebApplicationFactory`.

## Conventions
- File-scoped namespaces matching the folder (`PerformanceLab.Benchmarks.<Category>`). PascalCase types, `_camelCase` private fields.
- Scenario ids are kebab-case (`tracking-vs-no-tracking`). Categories are PascalCase and must match the `benchmarks/` folder name.
- Benchmarks: `[MemoryDiagnoser]`, `[Params(...)]` for sizes, deterministic data (`new Random(42)`), setup in `[GlobalSetup]` and disposal in `[GlobalCleanup]`, `[Benchmark(Baseline = true, Description = "...")]`, and methods that return their result so the JIT can't eliminate the work.
- DB benchmarks: call `PostgresBenchmarkFixture.EnsureCustomersSeededAsync`/`EnsureOrdersSeededAsync` in an async `GlobalSetup`, and build `PerformanceDbContext` from `PostgresBenchmarkFixture.ConnectionString`.
- No DI container outside Web. Core helpers are static classes or plain constructors. Use async/await for all I/O. Validation returns issue lists instead of throwing, and the fixture throws `InvalidOperationException` with remediation text.
- Tests: xunit `[Fact]`/`[Theory]` named `Subject_Behavior_Outcome`. The repo root is resolved as `AppContext.BaseDirectory/../../../../..`. Tests that need Postgres return early when it is unavailable.

## Where to change X
- **Add a benchmark:** create `src/PerformanceLab.Benchmarks/<Category>/<Name>.cs` with a `<Name>Scenario : IBenchmarkScenario` and a `<Name>Benchmark` class (2+ `[Benchmark]` methods, one baseline). Add `benchmarks/<Category>/<id>/README.md` (hypothesis, methodology, setup). Update the count of 6 and the id list in `tests/PerformanceLab.BenchmarkValidationTests/BenchmarkCatalogTests.cs`, plus the catalog table and badge in `README.md`.
- **Add a DB entity or query shape:** edit `src/PerformanceLab.Data/Entities.cs` and `src/PerformanceLab.Data.EfCore/PerformanceDbContext.cs`, and add seeding in `PostgresBenchmarkFixture`. `EnsureCreated` won't alter an existing schema, so recreate the Docker volume.
- **Change run modes or exporters:** `src/PerformanceLab.Core/Configuration/PerformanceLabBenchmarkConfig.cs`.
- **Add a validation rule:** `src/PerformanceLab.Core/Validation/BenchmarkCatalogValidator.cs`, plus a test in `tests/PerformanceLab.Core.Tests`.
- **Change the summary report:** `src/PerformanceLab.Reporting/LatestRunSummaryWriter.cs`, plus `tests/PerformanceLab.Reporting.Tests`.
- **Dashboard UI:** `src/PerformanceLab.Web/Components/Pages/Home.razor`. `IntegrationTests/WebDashboardTests.cs` asserts on its text. Results page: `Components/Pages/Results.razor`.
- **Runner options or gate logic:** `src/PerformanceLab.Runner/Program.cs` (wiring; default baseline path is per machine), `src/PerformanceLab.Analysis/RegressionGate.cs` (logic, tested in `tests/PerformanceLab.Analysis.Tests`).
- **Summary JSON shape:** `src/PerformanceLab.Reporting/BenchmarkSummaryJson.cs`. Changing it invalidates the baselines in `reports/baseline/`.

## Guardrails
- Do not edit `src/PerformanceLab.Web/wwwroot/lib/bootstrap/` (vendored), `bin/`, `obj/`, `reports/latest/raw/` or `BenchmarkDotNet.Artifacts/`. Don't commit machine-specific timings.
- Add package versions only in `Directory.Packages.props`. Don't put a `Version` on a `PackageReference`.
- Treat scenario ids and `benchmarks/<Category>/<id>/` paths as public: README, CI and reports refer to them.
- Keep `IBenchmarkScenario` stable. Every scenario and the validator depend on it.
- Don't run full (non-`--quick`) benchmark suites as a check, because they are slow.
- Baselines are machine-specific (`reports/baseline/<os>-<arch>/`). Refresh one only on the machine it describes, and say so in the commit message.
- Mark new database-backed benchmark classes with `[RequiresDatabase]`, or the runner will try to run them without PostgreSQL.
- Before finishing, run `dotnet test` on every affected `tests/*/*.csproj`. If you touch the catalog or a scenario, also run `BenchmarkValidationTests` and `Core.Tests`, which run the validator against the real repo.
