# Performance Lab for .NET: BenchmarkDotNet, regression gates and benchmarks in CI

Reproducible BenchmarkDotNet benchmarks for .NET 10. The lab answers concrete questions such as dictionary vs list lookup, EF Core vs Dapper vs ADO.NET, and offset vs keyset pagination, and it includes a runner and a regression gate that fail a pull request when a benchmark gets more than 10% slower.

[![CI](https://github.com/almas-codes/dotnet-performance-lab/actions/workflows/ci.yml/badge.svg)](https://github.com/almas-codes/dotnet-performance-lab/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)
![Benchmarks: 6](https://img.shields.io/badge/benchmarks-6-blue)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

Every benchmark ships with its source, a stated hypothesis, and methodology notes. This repository tells you how to measure a question, not what to optimize.

## Why it's the right choice

- **A slowdown fails the pull request.** `runner gate` fails when a benchmark's mean is more than 10% above its baseline, and CI runs it on every pull request. You learn about a regression during review, not after release. ([`RegressionGate.cs`](src/PerformanceLab.Analysis/RegressionGate.cs), [`ci.yml`](.github/workflows/ci.yml))
- **Baselines are kept per machine.** Each baseline lives in `reports/baseline/<os>-<arch>/`, so a Windows run is never compared with a Linux baseline. You avoid failures that come from hardware differences rather than from your change.
- **Each run records its environment.** `environment.json` stores the OS, architecture, runtime version and JIT for every run. You can see what hardware and .NET version produced a number before you trust it.
- **Each question states a hypothesis and a baseline.** The catalog validator rejects a scenario with fewer than two `[Benchmark]` methods, no `Baseline = true` method, or no methodology README. Every comparison therefore starts from a stated reference point.
- **A results page shows the latest run.** `/results` reads `reports/latest/` and shows the summary and environment next to each other, so you do not have to open JSON files to see the most recent numbers.

## How it compares

| Tool | What it is | Pick it instead when |
|---|---|---|
| **BenchmarkDotNet** (this project's measuring tool) | A .NET library for micro-benchmarks. It runs a method many times in one process and reports mean, error and allocations. | You want to measure a method or a small piece of code. This project uses BenchmarkDotNet directly, so the lab and BenchmarkDotNet work together. Use the lab if you also want a catalog, a runner, a baseline gate and reports. |
| **ASP.NET Core Crank** (`dotnet/crank`) | Microsoft's benchmark tool for ASP.NET Core applications. It deploys an app and a load generator, runs a job defined in a configuration file, and collects throughput and latency. | You want to measure a whole web application over HTTP, including the framework, the server and the network path, rather than one method. |
| **k6 or wrk** (generic load-testing tools) | Command-line load generators. They send HTTP traffic to any running service and report requests per second and latency percentiles. | You want to load-test a running service that may use any stack, and you care about its behaviour under concurrent traffic rather than the cost of code inside .NET. |

This lab does not replace any of these tools. It covers the in-process, micro-level questions that BenchmarkDotNet answers, and adds the catalog, gate and reports around them.

## Key facts

| Item | Value |
|---|---|
| .NET version | .NET 10 (`net10.0`). `global.json` pins SDK `10.0.100` with `rollForward: latestFeature`. |
| Tests | 32 tests passed (0 failed) on `dotnet test dotnet-performance-lab.slnx`, run on Windows 10 with .NET 10.0.12. The three PostgreSQL integration tests return early when no database is reachable, so they pass without it. |
| License | MIT. See [LICENSE](LICENSE). |
| CI | GitHub Actions workflow [`.github/workflows/ci.yml`](.github/workflows/ci.yml). It builds and tests every push and pull request to `main`, and runs the quick benchmark and gate on pull requests. |

**Not run in this environment:** the three database scenarios (`efcore-vs-dapper-vs-adonet`, `tracking-vs-no-tracking`, `offset-vs-keyset`). They need Docker or a reachable PostgreSQL server, and no numbers for them are reported here. The CI pull-request job also runs them against a PostgreSQL service container, but this README reports no numbers from that job.

## Who it is for

- **.NET engineers** who want to check a performance claim, such as "dictionary lookups beat list scans", before they change production code.
- **Teams** that want a regression check on benchmark timings in pull requests, and who accept that quick-mode numbers are noisy (see [Known limit](#known-limit-noise-in-quick-mode)).
- **Authors** who want to add a benchmark that is reviewed against a written hypothesis and methodology, following [CONTRIBUTING.md](CONTRIBUTING.md).

## Features

- **Benchmark runner.** [`src/PerformanceLab.Runner`](src/PerformanceLab.Runner/Program.cs) runs the catalog through BenchmarkDotNet and writes Markdown, JSON and environment reports to [`reports/latest/`](reports/latest/).
- **Regression gate.** `runner gate` compares timings with a baseline recorded on the same kind of machine. See [Regression gate](#regression-gate).
- **Catalog validation.** Catalog validation tests reject a scenario with missing metadata, fewer than two benchmark methods, no baseline method, or no methodology README.
- **PostgreSQL lab.** [Docker Compose](infrastructure/docker/docker-compose.yml) for database scenarios. Those scenarios are skipped when the database is not reachable.
- **Results page.** A Blazor Server page at `/results` shows the latest run.
- **GitHub Actions.** [CI](.github/workflows/ci.yml) builds and tests every push and pull request, and runs the quick benchmark and gate on pull requests.

## What it measures

| ID | Category | Question | Verified here |
|---|---|---|---|
| [`dictionary-vs-list`](benchmarks/Collections/dictionary-vs-list/README.md) | Collections | When does dictionary lookup beat a list scan? | Yes, quick run |
| [`reflection-vs-source-generated-json`](benchmarks/Serialization/reflection-vs-source-generated-json/README.md) | Serialization | Does System.Text.Json source generation reduce cost? | Yes, quick run |
| [`channel-vs-concurrent-queue`](benchmarks/Concurrency/channel-vs-concurrent-queue/README.md) | Concurrency | How do queue primitives compare for single-producer, single-consumer throughput? | Yes, quick run |
| [`efcore-vs-dapper-vs-adonet`](benchmarks/DataAccess/efcore-vs-dapper-vs-adonet/README.md) | DataAccess | How do EF Core, Dapper and ADO.NET compare for an equivalent read? | **No** (needs PostgreSQL) |
| [`tracking-vs-no-tracking`](benchmarks/EfCore/tracking-vs-no-tracking/README.md) | EfCore | What is EF Core change-tracking overhead for read-only queries? | **No** (needs PostgreSQL) |
| [`offset-vs-keyset`](benchmarks/Pagination/offset-vs-keyset/README.md) | Pagination | How does page depth affect offset vs keyset pagination? | **No** (needs PostgreSQL) |

The method rules are in [`docs/methodology/fair-comparison.md`](docs/methodology/fair-comparison.md).

## Quick start

Prerequisites: the [.NET 10 SDK](https://dotnet.microsoft.com/download). `global.json` pins the SDK line. Docker is optional and needed only for the database scenarios.

Verified on Windows 10 (x64) with .NET 10.0.12, run from the repository root:

```powershell
dotnet build dotnet-performance-lab.slnx
dotnet test dotnet-performance-lab.slnx

# Quick benchmark run for all scenarios that do not need PostgreSQL (a few minutes)
dotnet run -c Release --project src/PerformanceLab.Runner -- --quick

# One scenario
dotnet run -c Release --project src/PerformanceLab.Runner -- --quick --benchmark dictionary-vs-list

# Regression gate against the baseline for this machine
dotnet run -c Release --project src/PerformanceLab.Runner -- gate --allow-missing-baseline

# Dashboard, then open http://localhost:5207/results
dotnet run --project src/PerformanceLab.Web --urls http://localhost:5207
```

Not verified here:

- `infrastructure/scripts/start-databases.ps1` and `qa.ps1`, because Docker was not available.
- The runner without `--quick`. Without that flag the runner uses Standard mode (3 warm-ups, 10 iterations). Deep mode (`--deep`) was not run either.

Use `-c Release`. BenchmarkDotNet results from Debug builds are not meaningful.

## Regression gate

The gate compares two `summary.json` files: the latest run and a baseline.

- **Key.** Each measurement is keyed by `Benchmark | Method | Parameters`. The mean is averaged when a key repeats.
- **Rule.** A benchmark regresses when `current / baseline - 1` is greater than the threshold. The default threshold is `0.10` (10%). Change it with `--threshold`.
- **Missing.** A benchmark in the baseline but absent from the run fails the gate.
- **New.** A benchmark only in the run is reported and does not fail.
- **Exit codes.** `0` pass, `1` regression or missing benchmark, `2` usage or missing input.

**Baselines are per machine.** The default baseline is `reports/baseline/<os>-<arch>/summary.json`, for example `reports/baseline/windows-x64/summary.json`. Timings from different machines are not comparable, so the lab does not compare Linux runs with a Windows baseline.

| Machine class | Baseline file | Status |
|---|---|---|
| Windows x64 (development machine) | [`reports/baseline/windows-x64/summary.json`](reports/baseline/windows-x64/summary.json) | Recorded 2026-12-04, quick mode, 3 non-database scenarios |
| Linux x64 (GitHub Actions `ubuntu-latest`) | `reports/baseline/linux-x64/summary.json` | **Not recorded yet.** Until it exists, the PR gate prints `NOT ENFORCED` and passes. |

### How to record or update a baseline

1. Run the runner on the machine that will compare against the baseline, in the same mode you will use for the gate: `dotnet run -c Release --project src/PerformanceLab.Runner -- --quick`.
2. Copy `reports/latest/summary.json` to `reports/baseline/<os>-<arch>/summary.json`.
3. Commit it, and say in the commit message which machine and mode produced it.

For Linux, use the manual workflow in [CI integration](#ci-integration) instead of a local run. It uploads the file as an artifact, and you commit it yourself.

### Known limit: noise in quick mode

Two quick runs on the same Windows machine, 35 minutes apart, differed a lot. Some rows moved by +146% and others by −23% (see [Results](#results)). Quick mode uses only 3 iterations, so a 10% threshold will often fire on noise. Treat a gate failure as a reason to re-run, not as proof of a regression. A more reliable gate needs repeated runs, a longer mode, or a statistical comparison. That is on the [Roadmap](#roadmap).

## Results

These are the only numbers in this README. They come from two quick-mode runs made in this repository. Hardware: Windows 10.0.26200, AMD64 family 25 model 80 (AuthenticAMD), 16 logical cores, .NET 10.0.12, default Windows power settings. Both runs used the three non-database scenarios. The database scenarios were not run.

Run A is the recorded Windows baseline, from 2026-12-04 18:04 UTC. Run B is the current `reports/latest`, from 2026-12-04 18:39 UTC.

| Benchmark | Method | Parameters | Run A mean (ns) | Run B mean (ns) | Change |
|---|---|---|---:|---:|---:|
| Dictionary vs list | `Dictionary.TryGetValue` | ItemCount=100000 | 6.42 | 7.90 | +23% |
| Dictionary vs list | `List.FirstOrDefault` | ItemCount=10 | 9.80 | 10.13 | +3% |
| Dictionary vs list | `List.FirstOrDefault` | ItemCount=1000 | 431.96 | 432.18 | +0.1% |
| Dictionary vs list | `List.FirstOrDefault` | ItemCount=100000 | 69,297 | 92,352 | +33% |
| JSON | `Serialize (reflection)` | | 398.34 | 717.83 | +80% |
| JSON | `Serialize (source generated)` | | 238.35 | 441.13 | +85% |
| JSON | `Deserialize (reflection)` | | 768.86 | 1,010.01 | +31% |
| JSON | `Deserialize (source generated)` | | 847.02 | 909.66 | +7% |
| Concurrency | `Channel (unbounded)` | | 540,982 | 609,905 | +13% |
| Concurrency | `ConcurrentQueue` | | 116,706 | 90,184 | −23% |

What the runs show, and do not show:

- In both runs, `List.FirstOrDefault` at 1,000 items took about 430 ns and at 100,000 items about 70,000 to 92,000 ns, while `Dictionary.TryGetValue` stayed between 3 and 8 ns across sizes. The scan cost grows with size, as expected.
- Source generation made serialization faster in both runs. It made deserialization slower in run A (847 ns vs 769 ns, with the source-generated variant slower), and within noise in run B. So the hypothesis that source generation reduces cost is not confirmed for deserialization in this quick run.
- Differences of 20% or more between runs on the same machine are normal here. Do not use these numbers to decide anything without a longer run on your own hardware.

Full output: [`reports/latest/summary.md`](reports/latest/summary.md), [`reports/latest/summary.json`](reports/latest/summary.json) and [`reports/latest/environment.json`](reports/latest/environment.json). The run A data is in [`reports/baseline/windows-x64/summary.json`](reports/baseline/windows-x64/summary.json). Raw BenchmarkDotNet output is in `reports/latest/raw/` and is not committed.

## CI integration

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) has two jobs:

- **`build-test-validate`** (every push and pull request to `main`). Restores, builds in Release, runs all tests, including catalog validation.
- **`benchmark-smoke`** (after the first job). Starts PostgreSQL 16 as a service container, runs the integration tests, and then:
  - On pull requests: runs `--quick` (including the database scenarios, since PostgreSQL is available in CI), then `gate --threshold 0.10 --allow-missing-baseline`. The gate fails the job on a regression or a missing benchmark. It passes with `NOT ENFORCED` while the Linux baseline is missing.
  - On a manual run (`workflow_dispatch`): runs `--quick` and uploads `reports/latest/summary.json` as the artifact `baseline-linux-x64`. CI never commits to `main`.

### Record the Linux baseline

1. In GitHub, open **Actions → CI → Run workflow** on `main`.
2. When the run finishes, download the `baseline-linux-x64` artifact.
3. Save it as `reports/baseline/linux-x64/summary.json`, commit it, and push.

This path is **not yet run**. The workflow edit has not been executed on GitHub, so treat the first manual run as the test.

## FAQ

**How do I run BenchmarkDotNet regression tests in CI?**
Run the benchmarks in Release on the CI machine, then compare their means with a baseline recorded on that same kind of machine. This repository does that with `runner gate` on pull requests. See [Regression gate](#regression-gate) and [CI integration](#ci-integration).

**How do I benchmark .NET performance over time?**
Keep a summary file for each recorded run, and compare each new run with a baseline from the same machine class. The runner writes `reports/latest/summary.json`. Copy it to a dated or per-machine path when you want to keep a history.

**Why does the gate use a per-machine baseline instead of one shared file?**
Timings from a laptop, a desktop and a CI runner differ by more than 10% for the same code. A shared baseline would fail for reasons unrelated to your change.

**Why is my benchmark result slower on a second run?**
Shared or laptop machines change speed with thermal state, background work and power settings. In this repository, two quick runs differed by up to 146% on the same machine. Use a longer run, close other work, and compare runs taken close together.

**Can I run the EF Core and Dapper benchmarks without Docker?**
The code expects PostgreSQL, so any reachable server should work. Set `PERFLAB_POSTGRES` to a connection string. The default is `Host=localhost;Port=5432;Database=perf_lab;Username=postgres;Password=perf_lab_dev`, which is for local development only. This is not verified in this repository yet: the database scenarios have not been run here.

**Why does the runner skip some benchmarks?**
Benchmarks marked `[RequiresDatabase]` are skipped when PostgreSQL does not accept the connection. The runner prints which ones it skipped and why.

**How do I add a benchmark?**
Follow [CONTRIBUTING.md](CONTRIBUTING.md). Each scenario needs an id, a hypothesis, at least two `[Benchmark]` methods, one baseline, and a README under `benchmarks/<Category>/<id>/`.

**Is BenchmarkDotNet accurate in Debug builds?**
No. Build and run in Release (`-c Release`), as the commands above do.

## Roadmap

- Record and commit the `linux-x64` baseline from the manual CI run.
- Replace the single quick run in the gate with repeated runs or a statistical comparison, then measure the noise on GitHub-hosted runners.
- Verify the database scenarios on a machine with Docker or a reachable PostgreSQL, and record their numbers.
- Add an ADO.NET implementation to `src/PerformanceLab.Data.AdoNet`. It is currently a package-reference shell.
- Add more scenarios, following the catalog rules.

## Architecture

```text
PerformanceLab.Runner        runs scenarios, writes reports, runs the gate
        ↓
PerformanceLab.Benchmarks    BenchmarkDotNet scenarios
        ↓
PerformanceLab.Core          catalog, configuration, validation, environment
        ↓
PerformanceLab.Abstractions  IBenchmarkScenario, result records
```

Supporting libraries: `PerformanceLab.Data.*` (entities and database adapters), `PerformanceLab.Analysis` (`RegressionGate`), `PerformanceLab.Reporting` (Markdown and JSON summaries), `PerformanceLab.Web` (dashboard). `PerformanceLab.Data.Dapper` is used by the EF Core / Dapper / ADO.NET benchmark. `PerformanceLab.Data.AdoNet` has no code yet, and `dotnet-tools.json` pins `dotnet-ef`, which no script uses yet. Both are kept on purpose.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Security issues: see [SECURITY.md](SECURITY.md).

## License

MIT. See [LICENSE](LICENSE).
