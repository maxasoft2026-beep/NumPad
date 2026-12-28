# start with Windows: compiles a separate copy (own registry keys, data folder and signals) and checks it on a hidden desktop; nothing is installed
param([string]$Out = (Join-Path $env:TEMP 'npw\start'))
$ErrorActionPreference = 'Stop'
$dir = Split-Path $PSScriptRoot
Set-Location $dir
if (Test-Path $Out) { Remove-Item -Recurse -Force $Out }
New-Item -ItemType Directory -Force $Out | Out-Null
& (Join-Path $PSScriptRoot 'kopie.ps1') -To "$Out\src"
# here the program thinks that it is installed in its own folder
$enc = New-Object Text.UTF8Encoding $true
$s = [IO.File]::ReadAllText("$Out\src\NumPad.cs"); $a = 'Path.Combine(Application.StartupPath, "NumPad-proba-inst")'
if (-not $s.Contains($a)) { throw 'install folder not found' }
[IO.File]::WriteAllText("$Out\src\NumPad.cs", $s.Replace($a, 'Application.StartupPath'), $enc)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$opt = '/nologo', '/target:winexe', '/codepage:65001', '/win32manifest:NumPad.manifest', '/resource:NumPad.ico,NumPad.ico', '/resource:build\words.pak,words.pak', '/resource:texts.txt,texts.txt', '/resource:MaxaSoft-logo.png,MaxaSoft.png',
    '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Web.Extensions.dll', '/r:System.Core.dll', '/r:Microsoft.CSharp.dll'
& $csc $opt /main:Program "/out:$Out\NumPad.exe" "$Out\src\*.cs"; if ($LASTEXITCODE) { exit 1 }
& $csc $opt /main:StartProba "/out:$Out\StartProba.exe" "$Out\src\*.cs" tests\Start.cs; if ($LASTEXITCODE) { exit 1 }
$p = Start-Process "$Out\StartProba.exe" -Wait -PassThru; "exit $($p.ExitCode)"
[Console]::OutputEncoding = [Text.Encoding]::UTF8
Get-Content "$Out\log.txt" -Encoding UTF8
