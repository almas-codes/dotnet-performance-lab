# dotnet-performance-lab

> Reproducible .NET performance benchmarks for real engineering decisions.

[![CI](https://github.com/almas-codes/dotnet-performance-lab/actions/workflows/ci.yml/badge.svg)](https://github.com/almas-codes/dotnet-performance-lab/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![Benchmarks](https://img.shields.io/badge/benchmarks-6-blue)

This repository does not tell you what to optimize. It shows you how to measure.

Every benchmark includes source code, a stated hypothesis, methodology notes, and reproducible BenchmarkDotNet artifacts.

## Highlights

- **6 production-quality benchmark scenarios** across collections, serialization, concurrency, EF Core, pagination, and data access
- **Runner** that executes the BenchmarkDotNet scenarios and writes `reports/latest/` (Markdown and JSON)
- **Regression gate** that fails a pull request when a benchmark is more than 10% slower than `reports/baseline/`
- **PostgreSQL lab** via Docker Compose for realistic database benchmarks
- **Automated QA** (`infrastructure/scripts/qa.ps1`) and GitHub Actions CI
- **Blazor dashboard** for browsing the benchmark catalog

## Quick start

### Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download) (`global.json` pins the SDK)
- [Docker](https://www.docker.com/) for PostgreSQL database benchmarks

### Build and test

```bash
git clone https://github.com/almas-codes/dotnet-performance-lab.git
cd dotnet-performance-lab
dotnet restore
dotnet build
dotnet test   # BenchmarkValidationTests validates the benchmark catalog
```

### Full production QA

```powershell
./infrastructure/scripts/start-databases.ps1
./infrastructure/scripts/qa.ps1
```

## Running benchmarks

Run from the repository root. Use Release, because BenchmarkDotNet refuses to produce reliable numbers from Debug builds.

```bash
# Quick pass (about 1 warmup and 3 iterations per benchmark). Good for a sanity check.
dotnet run -c Release --project src/PerformanceLab.Runner -- --quick

# Full pass (default Standard: 3 warmup and 10 iterations). Slow.
dotnet run -c Release --project src/PerformanceLab.Runner

# One scenario
dotnet run -c Release --project src/PerformanceLab.Runner -- --quick --benchmark dictionary-vs-list
```

Database scenarios (`EfCore`, `DataAccess`, `Pagination`) need PostgreSQL. Without it the runner skips them and says so. Start it with `./infrastructure/scripts/start-databases.ps1`.

Each run writes `reports/latest/summary.md`, `summary.json` and `environment.json`. Raw BenchmarkDotNet output goes to `reports/latest/raw/` (gitignored).

### Regression gate

```bash
dotnet run -c Release --project src/PerformanceLab.Runner -- gate --threshold 0.10
```

The gate compares the mean time of each benchmark in `reports/latest/summary.json` with `reports/baseline/summary.json`. It exits with 1 if a benchmark is more than the threshold slower, or if a baseline benchmark is missing from the run. New benchmarks are reported but do not fail the gate. Pull requests run it in CI after a quick run.

Timings depend on the machine. Record the baseline on the machine that will compare against it.

The benchmark catalog is also validated by `dotnet test`, and the dashboard lists it (`dotnet run --project src/PerformanceLab.Web`).

## Benchmark catalog

| ID | Category | Question |
|---|---|---|
| `dictionary-vs-list` | Collections | When does dictionary lookup beat list scan? |
| `reflection-vs-source-generated-json` | Serialization | Does source generation reduce JSON cost? |
| `channel-vs-concurrent-queue` | Concurrency | How do queue primitives compare for SPSC throughput? |
| `efcore-vs-dapper-vs-adonet` | DataAccess | How do ORM and micro-ORM compare for equivalent reads? |
| `tracking-vs-no-tracking` | EfCore | What is tracking overhead for read-only queries? |
| `offset-vs-keyset` | Pagination | How does page depth affect offset vs keyset pagination? |

Methodology: [`docs/methodology/fair-comparison.md`](docs/methodology/fair-comparison.md)

Per-benchmark README files: [`benchmarks/`](benchmarks/)

## Architecture

```text
PerformanceLab.Runner       (runs benchmarks, regression gate)
        ↓
PerformanceLab.Benchmarks   (BenchmarkDotNet scenarios)
        ↓
PerformanceLab.Core         (catalog, config, validation, environment)
        ↓
PerformanceLab.Abstractions
```

Supporting libraries:

- `PerformanceLab.Data.*` — entities and database adapters. `Data.Dapper` is used by the EF Core / Dapper / ADO.NET benchmark. `Data.AdoNet` is a package-reference shell with no code yet, kept on purpose for that comparison. `dotnet-tools.json` pins `dotnet-ef`, which no script uses yet; it was left as is
- `PerformanceLab.Analysis` — result interpretation helpers
- `PerformanceLab.Reporting` — markdown summary generation
- `PerformanceLab.Web` — benchmark catalog dashboard

## Database lab

```powershell
./infrastructure/scripts/start-databases.ps1
```

Default connection:

```text
Host=localhost;Port=5432;Database=perf_lab;Username=postgres;Password=perf_lab_dev
```

Override with `PERFLAB_POSTGRES`.

## Results

```text
reports/latest/environment.json
reports/latest/summary.md
reports/latest/summary.json
reports/latest/raw/
reports/baseline/summary.json
```

`reports/latest/` is rewritten by every runner invocation. `reports/baseline/` is the committed reference used by the regression gate. Timings from other machines are not comparable.

## Web dashboard

```bash
dotnet run --project src/PerformanceLab.Web
```

The home page lists the catalog. `/results` shows the latest run from `reports/latest/`.

## Contributing

See [`CONTRIBUTING.md`](CONTRIBUTING.md).

## Security

See [`SECURITY.md`](SECURITY.md).

## License

MIT — see [`LICENSE`](LICENSE).
