# Changelog

## Unreleased

### Added
- Benchmark runner (`src/PerformanceLab.Runner`) that writes `reports/latest/` (Markdown, JSON, environment)
- Regression gate (`runner gate`) comparing against a per-machine baseline in `reports/baseline/`
- Six flagship benchmark scenarios with methodology README files
- Docker Compose PostgreSQL infrastructure
- Automated QA script and GitHub Actions CI
- Environment fingerprint and latest run summary generation

### Changed
- Aligned package versions to .NET 10 stable stack
- Removed empty placeholder projects from the solution
