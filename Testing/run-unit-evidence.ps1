<#
Chạy trên Windows PowerShell 5.1 / PowerShell 7, có .NET 10 SDK.
LƯU Ý: Chỉ xuất kết quả build + xUnit. Đây KHÔNG phải IPN thật từ VNPAY.
Không tự ghi Pass khi dotnet chưa chạy.
Usage: powershell -ExecutionPolicy Bypass -File .\Testing\run-unit-evidence.ps1
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $root 'VnPayMvc.slnx'
$target = Join-Path $PSScriptRoot 'TestResults'
New-Item -ItemType Directory -Force -Path $target | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$session = Join-Path $target $stamp
New-Item -ItemType Directory -Force -Path $session | Out-Null

function Invoke-DotnetLogged([string]$title, [string[]]$arguments, [string]$filename) {
    Write-Host "`n== $title ==" -ForegroundColor Cyan
    $log = Join-Path $session $filename
    $output = & dotnet @arguments 2>&1
    $code = $LASTEXITCODE
    ($output | Out-String) | Set-Content -Encoding UTF8 -Path $log
    $output | Out-Host
    if ($code -ne 0) {
        throw "$title failed (exit=$code). Xem $log."
    }
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Chưa cài .NET SDK. Cần .NET 10.' }
$gitSha = ''
if (Get-Command git -ErrorAction SilentlyContinue) {
    $gitSha = (& git -C $root rev-parse HEAD 2>$null | Select-Object -First 1)
}
@(
    "Date: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz')",
    "Machine: $env:COMPUTERNAME",
    "Commit: $gitSha",
    "Source: $root",
    "Verification: local build and xUnit only (no VNPAY IPN)",
    "SDK: $(& dotnet --version)"
) | Set-Content -Encoding UTF8 (Join-Path $session 'session-info.txt')

Invoke-DotnetLogged 'Restore' @('restore', $solution) 'restore.log'
Invoke-DotnetLogged 'Build' @('build', $solution, '--configuration', $Configuration, '--no-restore') 'build.log'
Invoke-DotnetLogged 'Full unit test suite' @('test', $solution, '--configuration', $Configuration, '--no-build', '--logger', 'trx;LogFileName=all-unit-tests.trx', '--results-directory', $session) 'all-unit-tests.log'

foreach ($tc in @('TC03','TC04','TC05','TC06','TC07','TC08')) {
    $tcPath = Join-Path $session $tc
    New-Item -ItemType Directory -Force -Path $tcPath | Out-Null
    Invoke-DotnetLogged "Filter $tc" @('test', $solution, '--configuration', $Configuration, '--no-build', '--filter', "FullyQualifiedName~$tc", '--logger', "trx;LogFileName=$tc.trx", '--results-directory', $tcPath) "$tc-unit-tests.log"
}
Write-Host "`nCác file log/TRX đã tạo tại: $session" -ForegroundColor Green
Write-Host 'Ảnh các kết quả Pass/Fail phải chụp từ lần chạy thật này và chèn vào Word. Không gửi HashSecret.'
