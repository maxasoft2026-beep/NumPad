# Подписва exe файл със сертификата Certum Open Source Code Signing на автора (от 2.4.2, 12.12.2026).
# Сертификатът е в облака: нужни са SimplySign Desktop и вход в него (код от телефона на автора).
# При собствен build без сертификат: пропуснете подписването - програмата работи и без подпис.
param([Parameter(Mandatory=$true)][string]$Path)

$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
    Where-Object { $_.Issuer -match 'Certum' -and $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) } |
    Sort-Object NotAfter -Descending | Select-Object -First 1
if (-not $cert) {
    Write-Host "[X] Няма сертификат Certum. Влезте в SimplySign Desktop (код от телефона)." -ForegroundColor Red
    exit 1
}

$ok = $false
foreach ($ts in "http://time.certum.pl", "http://timestamp.digicert.com", "http://timestamp.sectigo.com") {
    $sig = Set-AuthenticodeSignature -FilePath $Path -Certificate $cert -HashAlgorithm SHA256 -TimestampServer $ts -ErrorAction SilentlyContinue
    if ($sig -and $sig.Status -eq 'Valid' -and $sig.SignerCertificate.Thumbprint -eq $cert.Thumbprint) { $ok = $true; break }
}
if ($ok) {
    Write-Host "[OK] Подписан с Certum: $Path" -ForegroundColor Green
} else {
    # без времеви печат не се подписва: подписът би изтекъл заедно със сертификата
    Write-Host "[X] Подписването не успя (няма времеви печат или вход в SimplySign)." -ForegroundColor Red
    exit 1
}
