$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..\..")

Write-Host "=== dotnet-performance-lab Production QA ===" -ForegroundColor Cyan

Write-Host "`n[1/3] Restore & build (Release)" -ForegroundColor Yellow
dotnet restore
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet build --no-restore -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Catalog validation runs inside BenchmarkValidationTests. Benchmark runs are not part of QA
# (too slow). Run the runner with --quick manually and use the regression gate to compare.
Write-Host "`n[2/3] Unit & integration tests (includes catalog validation)" -ForegroundColor Yellow
dotnet test -c Release --no-build --verbosity minimal
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "`n[3/3] Verify committed reports" -ForegroundColor Yellow
$summaryPath = Join-Path (Get-Location) "reports\latest\summary.md"
$environmentPath = Join-Path (Get-Location) "reports\latest\environment.json"
if (-not (Test-Path $summaryPath)) { throw "Missing reports/latest/summary.md" }
if (-not (Test-Path $environmentPath)) { throw "Missing reports/latest/environment.json" }
Write-Host "  reports/latest/summary.md" -ForegroundColor Green
Write-Host "  reports/latest/environment.json" -ForegroundColor Green

Write-Host "`nProduction QA complete. All checks passed." -ForegroundColor Green
