# САМО за чиста виртуална Windows (трие и инсталира NumPad на машината!). Пуска се като администратор, в обикновена сесия с работен плот:
#   powershell -ExecutionPolicy Bypass -File vm-proba.ps1 -New C:\proba\NumPad-Setup.exe [-Old C:\proba\2.4.0\NumPad-Setup.exe,C:\proba\2.4.2\NumPad-Setup.exe] -DaTovaEVirtualna
# Без -Old: чиста тиха инсталация -> работи -> тихо махане, докато работи -> нищо не е останало.
# С -Old: за всяка стара версия - инсталиране, данни, обновяване с новата, проверка, че данните са запазени, и махане.
param([Parameter(Mandatory = $true)][string]$New, [string[]]$Old = @(), [switch]$DaTovaEVirtualna)
$ErrorActionPreference = 'Stop'
$Old = @($Old | % { $_ -split ',' } | ? { $_ })      # с -File списъкът идва като един текст
[Console]::OutputEncoding = [Text.Encoding]::UTF8
if (-not $DaTovaEVirtualna) { throw 'Само за виртуална машина. Добави -DaTovaEVirtualna.' }
$model = (Get-CimInstance Win32_ComputerSystem).Model + ' ' + (Get-CimInstance Win32_ComputerSystem).Manufacturer
if ($model -notmatch 'Virtual|VMware|QEMU|KVM|Standard PC|Xen|Parallels') { throw "Това не прилича на виртуална машина: $model" }
if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole('Administrators')) { throw 'Пусни го като администратор.' }
$log = Join-Path $PSScriptRoot 'vm-rezultat.txt'
$script:fail = 0
function L($m) { $m; Add-Content $log $m -Encoding UTF8 }
function T($n, $ok) { if (-not $ok) { $script:fail++ }; L ($(if ($ok) { 'OK    ' } else { 'FAIL  ' }) + $n) }
function Until($sec, [scriptblock]$b) { for ($i = 0; $i -lt $sec * 2; $i++) { if (& $b) { return $true }; Start-Sleep -Milliseconds 500 }; $false }
$dir = "$env:ProgramFiles\MaxaSoft\NumPad"; $data = "$env:APPDATA\NumPad"; $run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$ver = (Get-Item $New).VersionInfo.ProductVersion
# не -Wait: той чака и клавиатурата, която инсталаторът пуска накрая
function Run1($f, $a) { $p = Start-Process $f $a -PassThru; $null = $p.Handle; if (-not $p.WaitForExit(120000)) { L '      не приключи за 2 минути' }; $p }
function Rest {
    $r = @()
    if (Get-Process NumPad, NumPad-Setup -ErrorAction SilentlyContinue) { $r += 'процес' }
    if (Get-ScheduledTask 'MaxaSoft NumPad Update' -ErrorAction SilentlyContinue) { $r += 'задача' }
    foreach ($p in $dir, "$env:ProgramFiles\MaxaSoft", "$env:LOCALAPPDATA\Programs\MaxaSoft\NumPad", "$env:LOCALAPPDATA\Programs\NumPad", "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\NumPad.lnk",
        ([Environment]::GetFolderPath('Desktop') + '\NumPad.lnk'), 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\NumPad', 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\NumPad', 'HKCU:\Software\NumPad') { if (Test-Path $p) { $r += $p } }
    foreach ($k in $run, 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run') { if ((Test-Path $k) -and (Get-Item $k).GetValue('NumPad')) { $r += "$k NumPad" } }
    if (Get-NetFirewallApplicationFilter -ErrorAction SilentlyContinue | ? { $_.Program -like '*\NumPad*.exe' }) { $r += 'защитна стена' }
    if (Get-CimInstance Win32_Service | ? { $_.PathName -like '*\NumPad*' }) { $r += 'услуга' }
    , $r
}
function InstallNew($auto = $true) {
    $p = Run1 $New '--install --quiet'
    T "тиха инсталация на $ver, код $($p.ExitCode)" ($p.ExitCode -eq 0)
    T 'файлът е новата версия' ((Test-Path "$dir\NumPad.exe") -and (Get-Item "$dir\NumPad.exe").VersionInfo.ProductVersion -eq $ver)
    T 'програмата работи от Program Files' (Until 20 { Get-Process NumPad -ErrorAction SilentlyContinue | ? { $_.Path -eq "$dir\NumPad.exe" } })
    T 'и се обажда, че е тръгнала добре' (Until 40 { $m = $null; $ok = [Threading.Mutex]::TryOpenExisting("Global\MaxaSoft.NumPad.Alive.$ver", [Security.AccessControl.MutexRights]::Synchronize, [ref]$m); if ($ok) { $m.Dispose() }; $ok })
    T 'задача за обновяване, пряк път' ((Get-ScheduledTask 'MaxaSoft NumPad Update' -ErrorAction SilentlyContinue) -and (Test-Path "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\NumPad.lnk"))
    T "старт с Windows: $auto" ([bool](Get-Item $run).GetValue('NumPad') -eq $auto)
    T 'старата папка на потребителя е махната' (-not (Test-Path "$env:LOCALAPPDATA\Programs\MaxaSoft\NumPad\NumPad.exe"))
}
function RemoveNew {
    Start-Process "$dir\NumPad.exe"; Start-Sleep 3        # показва се: маха се, докато се ползва
    $q = (Get-ItemProperty 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\NumPad').QuietUninstallString
    $exe, $a = [regex]::Match($q, '^"([^"]+)" (.*)$').Groups[1, 2].Value
    $p = Run1 $exe $a
    T "тихо махане, докато работи, код $($p.ExitCode)" ($p.ExitCode -eq 0)
    T 'нищо не е останало' (Until 40 { (Rest).Count -eq 0 }); $r = Rest; if ($r.Count) { L ('      остана: ' + ($r -join '; ')) }
}
Set-Content $log "NumPad $ver, $(Get-Date -Format 'yyyy-MM-dd HH:mm'), $model" -Encoding UTF8
$r = Rest; if ($r.Count) { throw "Машината не е чиста: $($r -join '; ')" }
L '--- чиста инсталация'
InstallNew
Remove-ItemProperty $run NumPad; L '--- изключен старт с Windows, инсталиране отгоре'; InstallNew $false; RemoveNew
T 'данните на потребителя остават при тихо махане' (Test-Path "$data\settings.json")
$ws = New-Object -ComObject WScript.Shell
foreach ($o in $Old) {
    $ov = (Get-Item $o).VersionInfo.ProductVersion; L "--- $ov -> $ver"
    if (Test-Path $data) { Remove-Item -Recurse -Force $data }
    Start-Process $o; [void](Until 15 { $ws.AppActivate('NumPad ' + $ov) }); $ws.SendKeys('{ENTER}')      # „Да“
    T "$ov е инсталирана" (Until 60 { (Test-Path "$dir\NumPad.exe") -or (Test-Path "$env:LOCALAPPDATA\Programs\MaxaSoft\NumPad\NumPad.exe") })
    Start-Sleep 3; [void]$ws.AppActivate('NumPad'); $ws.SendKeys('{ENTER}'); Start-Sleep 5                  # „Инсталиран е“
    Get-Process NumPad -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 1
    # настройки: избран език, бутон по избор и научена дума
    New-Item -ItemType Directory -Force $data | Out-Null
    [IO.File]::WriteAllText("$data\settings.json", '{"Lang":"bg","Opacity":80,"Custom":[{"Active":true,"Label":"Проба","Type":"text","Text":"текст","Vk":0,"Mods":0}]}', (New-Object Text.UTF8Encoding $false))
    [IO.File]::WriteAllText("$data\learned_bg.txt", "максимализъмче`t5`r`n", (New-Object Text.UTF8Encoding $false))
    $e = @("$dir\NumPad.exe", "$env:LOCALAPPDATA\Programs\MaxaSoft\NumPad\NumPad.exe") | ? { Test-Path $_ } | Select-Object -First 1
    # до 2.5.0 стартът с Windows беше изключен: преминаването от по-стара версия го включва веднъж, после изборът се пази
    $auto = ([version]$ov -lt [version]'2.5.0') -or [bool](Get-Item $run).GetValue('NumPad')
    Start-Process $e; Start-Sleep 4                       # обновява се, докато старата работи
    InstallNew $auto
    $n = Get-Content "$data\settings.json" -Raw -Encoding UTF8 | ConvertFrom-Json
    T 'запазени: език, прозрачност, бутон, научена дума' ($n.Lang -eq 'bg' -and $n.Opacity -eq 80 -and $n.Custom[0].Label -eq 'Проба' -and $n.Custom[0].Text -eq 'текст' -and (Get-Content "$data\learned_bg.txt" -Raw -Encoding UTF8) -like '*максимализъмче*')
    RemoveNew
}
L "FAILED: $script:fail"
