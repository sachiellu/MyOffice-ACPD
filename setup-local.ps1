# 本機環境：初始化資料庫並設定 user-secrets（請依需求調整連線字串）
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$conn = "Server=localhost;Database=Myoffice_ACPD;Trusted_Connection=True;TrustServerCertificate=True;"

Write-Host "Running sql/init.sql..."
sqlcmd -S localhost -E -i (Join-Path $root "sql\init.sql") | Out-Null

Write-Host "Setting user-secrets connection string..."
Push-Location (Join-Path $root "MyOfficeAcpd")
dotnet user-secrets init | Out-Null
dotnet user-secrets set "ConnectionStrings:MyofficeAcpd" $conn
Pop-Location

Write-Host "Done. Run API: cd MyOfficeAcpd; dotnet run"