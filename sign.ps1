# Подписва exe файл с подписа „MaxaSoft“ (общ за всички програми на MaxaSoft и за двата компютъра).
# Сертификатът CN=MaxaSoft трябва да е в Cert:\CurrentUser\My (импортиран от .pfx файла на автора).
# Скриптът НЕ създава нов сертификат, за да имат всички програми един и същ подпис.
# При собствен build без сертификат: пропуснете подписването - програмата работи и без подпис.
param([Parameter(Mandatory=$true)][string]$Path)

$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
    Where-Object { $_.Subject -eq "CN=MaxaSoft" -and $_.NotAfter -gt (Get-Date) } |
    Sort-Object NotAfter -Descending | Select-Object -First 1
if (-not $cert) {
    Write-Host "[X] Няма сертификат CN=MaxaSoft. Импортирайте MaxaSoft-codesign.pfx (виж README в Drive)." -ForegroundColor Red
    exit 1
}

$sig = $null
foreach ($ts in "http://timestamp.digicert.com", "http://timestamp.sectigo.com", "http://time.certum.pl") {
    $sig = Set-AuthenticodeSignature -FilePath $Path -Certificate $cert -HashAlgorithm SHA256 -TimestampServer $ts -ErrorAction SilentlyContinue
    if ($sig -and $sig.SignerCertificate -and $sig.SignerCertificate.Thumbprint -eq $cert.Thumbprint) { break }
}
if (-not $sig -or -not $sig.SignerCertificate -or $sig.SignerCertificate.Thumbprint -ne $cert.Thumbprint) {
    # без интернет: подпис без времеви печат
    $sig = Set-AuthenticodeSignature -FilePath $Path -Certificate $cert -HashAlgorithm SHA256
}
if ($sig.SignerCertificate -and $sig.SignerCertificate.Thumbprint -eq $cert.Thumbprint) {
    Write-Host "[OK] Подписан с MaxaSoft: $Path" -ForegroundColor Green
} else {
    Write-Host "[X] Подписването не успя: $($sig.StatusMessage)" -ForegroundColor Red
    exit 1
}
