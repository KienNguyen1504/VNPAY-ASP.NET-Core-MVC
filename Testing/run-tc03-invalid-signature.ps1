<#
TC03: gửi chữ ký SAI tới endpoint IPN local và nhận response 97, không cần HashSecret.
YÊU CẦU: web chạy localhost bằng profile HTTPS. Chỉ thực hiện trên MÁY NHÓM.
Usage: powershell -ExecutionPolicy Bypass -File .\Testing\run-tc03-invalid-signature.ps1
#>
[CmdletBinding()]
param([string]$BaseUrl = 'https://localhost:7017')
$ErrorActionPreference = 'Stop'
if (-not (Get-Command curl.exe -ErrorAction SilentlyContinue)) { throw 'Không tìm thấy curl.exe.' }
$uri = $BaseUrl.TrimEnd('/') + '/Payment/VnPayIpn?vnp_TxnRef=TC03_UNKNOWN&vnp_Amount=15000000&vnp_ResponseCode=00&vnp_TransactionStatus=00&vnp_SecureHash=INVALID_SIGNATURE'
# -k chỉ phù hợp local dev certificate; tuyệt đối không áp dụng bỏ qua SSL ở production.
$response = & curl.exe --silent --show-error --insecure --max-time 20 $uri
if ($LASTEXITCODE -ne 0) { throw "Không gọi được endpoint (curl exit $LASTEXITCODE)." }
$obj = $response | ConvertFrom-Json
if ($obj.RspCode -ne '97') { throw "Không đạt kỳ vọng RspCode=97; nhận: $response" }
$folder = Join-Path $PSScriptRoot 'Evidence/TC03'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
@("Time: $(Get-Date -Format o)","Endpoint: $($BaseUrl.TrimEnd('/'))/Payment/VnPayIpn",'Scenario: wrong signature with dummy TxnRef',"Response: $response",'Expected: RspCode=97', 'Database before/after MUST be checked separately in SSMS.') |
 Set-Content -Encoding UTF8 (Join-Path $folder 'TC03_local_invalid_signature_result.txt')
Write-Host "TC03: expected response received: $response" -ForegroundColor Green
Write-Host "Log: $folder\TC03_local_invalid_signature_result.txt"
Write-Host 'Chưa chứng minh DB giữ nguyên: chạy SQL và chụp before/after riêng.'
