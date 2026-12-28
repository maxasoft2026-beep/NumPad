# data written by the real old versions (source from git) is read by the current source; everything in -Out, nothing is installed
param([string]$Out = (Join-Path $env:TEMP 'npw\stari'))
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$dir = Split-Path $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs = '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Web.Extensions.dll', '/r:System.Core.dll', '/r:Microsoft.CSharp.dll'
$enc = New-Object Text.UTF8Encoding $true
if (Test-Path $Out) { Remove-Item -Recurse -Force $Out }
New-Item -ItemType Directory -Force "$Out\new" | Out-Null
& (Join-Path $PSScriptRoot 'kopie.ps1') -To "$Out\new\src"
& $csc /nologo /target:exe /main:Nova /codepage:65001 "/resource:$dir\NumPad.ico,NumPad.ico" "/resource:$dir\build\words.pak,words.pak" "/resource:$dir\texts.txt,texts.txt" $refs "/out:$Out\new\Nova.exe" "$Out\new\src\*.cs" "$PSScriptRoot\NovaVersia.cs"
if ($LASTEXITCODE) { exit 1 }
$fail = 0
foreach ($v in @('2.4.0', '300a9b0'), @('2.4.1', '0bb588b'), @('2.4.2', '990ffee'), @('2.5.0', '571f082'), @('2.6.0', 'efaec61')) {
    $d = "$Out\$($v[0])"; New-Item -ItemType Directory -Force "$d\src" | Out-Null
    $res = @()
    foreach ($f in (git -C $dir ls-tree --name-only $v[1])) {
        if ($f -notlike '*.cs') { continue }
        cmd /c "git -C `"$dir`" show $($v[1]):$f > `"$d\src\$f`""
        $s = [IO.File]::ReadAllText("$d\src\$f", [Text.Encoding]::UTF8)
        $s = $s.Replace('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NumPad")', 'Path.Combine(Application.StartupPath, "NumPad-proba-data")').Replace('"NumPad_ozdravkov_', '"NumPad_proba_')
        if ($f -eq 'NumPad.cs' -and -not $s.Contains('NumPad-proba-data')) { throw "$f $($v[0]): data folder not replaced" }
        [IO.File]::WriteAllText("$d\src\$f", $s, $enc)
    }
    & $csc /nologo /target:exe /main:Stara /codepage:65001 $refs "/out:$d\Stara.exe" "$d\src\*.cs" "$PSScriptRoot\StaraVersia.cs"
    if ($LASTEXITCODE) { $fail++; continue }
    "--- " + (& "$d\Stara.exe")
    if (Test-Path "$Out\new\NumPad-proba-data") { Remove-Item -Recurse -Force "$Out\new\NumPad-proba-data" }
    Copy-Item -Recurse "$d\NumPad-proba-data" "$Out\new\NumPad-proba-data"
    & "$Out\new\Nova.exe"; $fail += $LASTEXITCODE
}
"FAILED: $fail"
