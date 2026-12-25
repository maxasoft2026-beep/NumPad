# compiles the program together with tests\Proba.cs and runs it on a separate hidden desktop; pictures and log.txt go to -Out
param([string]$Out = (Join-Path $env:TEMP 'npw\ui'))
$dir = Split-Path $PSScriptRoot
New-Item -ItemType Directory -Force $Out | Out-Null
Remove-Item (Join-Path $Out 'log.txt') -ErrorAction SilentlyContinue
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Set-Location $dir
& $csc /nologo /target:exe /main:Proba /codepage:65001 /resource:NumPad.ico,NumPad.ico /resource:build\words.pak,words.pak /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll /r:Microsoft.CSharp.dll "/out:$Out\Proba.exe" NumPad.cs Languages.cs Update.cs tests\Proba.cs
if ($LASTEXITCODE) { exit 1 }
& "$Out\Proba.exe" $Out; "exit $LASTEXITCODE"
[Console]::OutputEncoding = [Text.Encoding]::UTF8
Get-Content (Join-Path $Out 'log.txt') -Encoding UTF8
