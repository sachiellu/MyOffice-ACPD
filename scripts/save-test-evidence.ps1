$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent

$verDir = Join-Path $root "docs\verification"
$logsDir = Join-Path $verDir "logs"
$runsDir = Join-Path $verDir "runs"
$screensDir = Join-Path $verDir "screenshots"
@($logsDir, $runsDir, $screensDir) | ForEach-Object { New-Item -ItemType Directory -Force -Path $_ | Out-Null }

$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$runDir = Join-Path $runsDir $stamp
New-Item -ItemType Directory -Force -Path $runDir | Out-Null

$latestLog = Join-Path $logsDir "test-run-log.txt"
$runTestLog = Join-Path $runDir "test-run.txt"
$dbLog = Join-Path $runDir "db-state.txt"

Write-Host "Project root: $root"
Write-Host "Running dotnet test..."

Push-Location $root
try {
    dotnet test "MyOfficeAcpd.Tests\MyOfficeAcpd.Tests.csproj" --logger "console;verbosity=normal" 2>&1 |
        Tee-Object -FilePath $runTestLog
    Copy-Item -Path $runTestLog -Destination $latestLog -Force
    $testExit = $LASTEXITCODE
}
finally {
    Pop-Location
}

@"
Database evidence snapshot
Generated: $(Get-Date -Format o)
Database: Myoffice_ACPD (localhost, credentials omitted)

"@ | Set-Content -Path $dbLog -Encoding UTF8

$sql = @"
SET NOCOUNT ON;
USE Myoffice_ACPD;
SELECT 'MyOffice_ACPD' AS [Table], COUNT(*) AS Cnt FROM dbo.MyOffice_ACPD;
SELECT 'AccountAuditLogs' AS [Table], COUNT(*) AS Cnt FROM dbo.AccountAuditLogs;
SELECT 'IdempotencyRecords' AS [Table], COUNT(*) AS Cnt FROM dbo.IdempotencyRecords;
SELECT TOP 5 ACPD_SID, ACPD_Cname, ACPD_Email, IsDeleted FROM dbo.MyOffice_ACPD ORDER BY CreatedAt DESC;
SELECT TOP 5 RequestKey, RequestName, RequestEmail, AccountId FROM dbo.IdempotencyRecords ORDER BY CreatedAt DESC;
"@

sqlcmd -S localhost -E -Q $sql 2>&1 | Add-Content -Path $dbLog -Encoding UTF8

Write-Host ""
Write-Host "Latest log : $latestLog"
Write-Host "Run folder : $runDir"
if ($testExit -ne 0) {
    Write-Host "dotnet test failed (exit $testExit)" -ForegroundColor Red
    exit $testExit
}
Write-Host "Done. Optional screenshot: docs/verification/screenshots/MT-FINAL-dotnet-test.png" -ForegroundColor Green