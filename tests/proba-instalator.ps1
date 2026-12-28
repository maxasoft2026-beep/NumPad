# trial installer: the keyboard inside is without uiAccess, so it also starts when the certificate is not trusted by Windows
# (it does not type into programs running as administrator). Run build.bat first (it makes build\words.pak).
# -Sign: a script that signs the file given as its argument; without it the files stay unsigned
param([string]$Sign)
$ErrorActionPreference = 'Stop'
$dir = Split-Path $PSScriptRoot
Set-Location $dir
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$v = [regex]::Match([IO.File]::ReadAllText("$dir\NumPad.cs"), 'const string Version = "([\d.]+)"').Groups[1].Value
$opt = '/nologo', '/target:winexe', '/optimize+', '/codepage:65001', '/win32icon:NumPad.ico', '/win32manifest:NumPad.manifest', '/resource:NumPad.ico,NumPad.ico', '/resource:texts.txt,texts.txt', '/resource:MaxaSoft-logo.png,MaxaSoft.png',
    '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Web.Extensions.dll', '/r:System.Core.dll', '/r:Microsoft.CSharp.dll'
$src = 'NumPad.cs', 'Languages.cs', 'Update.cs', 'Windows.cs'
New-Item -ItemType Directory -Force build\proba | Out-Null
$app = "$dir\build\proba\NumPad.exe"; $out = "$dir\NumPad-Setup-$v-proba.exe"
& $csc $opt '/resource:build\words.pak,words.pak' "/out:$app" $src; if ($LASTEXITCODE) { exit 1 }
if ($Sign) { & powershell -NoProfile -ExecutionPolicy Bypass -File $Sign $app; if ($LASTEXITCODE) { exit 1 } }
& $csc $opt "/resource:$app,NumPad.app.exe" "/out:$out" $src; if ($LASTEXITCODE) { exit 1 }
if ($Sign) { & powershell -NoProfile -ExecutionPolicy Bypass -File $Sign $out; if ($LASTEXITCODE) { exit 1 } }
"[OK] $out"
