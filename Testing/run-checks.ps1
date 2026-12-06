# PowerShell trên Windows (có .NET 10 SDK); chỉ chạy UNIT TEST + BUILD, KHÔNG giao dịch VNPAY thật.
$ErrorActionPreference = "Stop"
$solution = Join-Path (Split-Path -Parent $PSScriptRoot) "VnPayMvc.slnx"
$results = Join-Path $PSScriptRoot "TestResults"
New-Item -ItemType Directory -Force -Path $results | Out-Null

Write-Host "== DOTNET VERSION =="
dotnet --version
if ($LASTEXITCODE -ne 0) { throw "Không tìm thấy .NET SDK phù hợp." }
Write-Host "== RESTORE =="
dotnet restore $solution
if ($LASTEXITCODE -ne 0) { throw "Restore failed" }
Write-Host "== BUILD =="
dotnet build $solution --configuration Release --no-restore
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
Write-Host "== UNIT TESTS =="
dotnet test $solution --configuration Release --no-build --logger "trx;LogFileName=UnitTests.trx" --results-directory $results
if ($LASTEXITCODE -ne 0) { throw "Unit tests failed" }
Write-Host "DONE: Unit tests chạy thành công. Đây KHÔNG phải TC01/TC02 Sandbox thật."
Write-Host "TRX: $results"
