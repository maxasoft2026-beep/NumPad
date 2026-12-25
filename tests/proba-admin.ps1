# Проба на тихото обновяване на NumPad: 2.5.0 -> 2.5.1 (добра) -> 2.5.2 (нарочно счупена, трябва да се върне 2.5.1) -> пак 2.5.0
param([string]$Work)
$ErrorActionPreference='Stop'; $dir='C:\Program Files\MaxaSoft\NumPad'; $log="$Work\rezultat.txt"; $key='HKLM:\SOFTWARE\MaxaSoft\NumPad'
function L($m){ Add-Content -Path $log -Value ((Get-Date -Format 'HH:mm:ss ')+$m) -Encoding UTF8 }
function Disk { (Get-Item "$dir\NumPad.exe").VersionInfo.ProductVersion }
function Has($n){ $m=$null; $r=[Threading.Mutex]::TryOpenExisting("Global\MaxaSoft.NumPad.$n",[Security.AccessControl.MutexRights]::Synchronize,[ref]$m); if($r){$m.Dispose()}; $r }
function Until($sec,[scriptblock]$b){ for($i=0;$i -lt $sec;$i++){ if(& $b){return $true}; Start-Sleep 1 }; $false }
function Free { (Get-ScheduledTask 'MaxaSoft NumPad Update').State -eq 'Ready' }
function T($n,$ok){ L ($(if($ok){'OK    '}else{'FAIL  '})+$n) }
$shared=[hashtable]::Synchronized(@{json='{}';hits=0;ua=''})
$ls=New-Object Net.HttpListener; $ls.Prefixes.Add('http://127.0.0.1:8499/'); $ls.Start()
$rs=[PowerShell]::Create().AddScript({ param($ls,$s) while($ls.IsListening){ try{ $c=$ls.GetContext(); $s.hits++; $s.ua=$c.Request.UserAgent; $b=[Text.Encoding]::UTF8.GetBytes($s.json); $c.Response.OutputStream.Write($b,0,$b.Length); $c.Response.Close() }catch{} } }).AddArgument($ls).AddArgument($shared); [void]$rs.BeginInvoke()
function Offer($v){ $src="$Work\$v\NumPad-Setup.exe"; New-Item -ItemType Directory -Force "$dir\update" | Out-Null; Copy-Item $src "$dir\update\NumPad-Setup-$v.exe" -Force
  $shared.json=@{apps=@{NumPad=@{version=$v;url="https://maxasoft.app/proba/$v.exe";sha256=(Get-FileHash $src).Hash;size=(Get-Item $src).Length}}}|ConvertTo-Json -Depth 5
  $now=New-Object Threading.Mutex($false,'Global\MaxaSoft.NumPad.CheckNow'); Start-ScheduledTask 'MaxaSoft NumPad Update'; Start-Sleep 12; $now.Dispose() }
try {
  if(-not (Until 330 { Free })){ throw 'обновяването е заето' }
  $p=Start-Process "$Work\2.5.0\NumPad-Setup.exe" '--install-machine --quiet' -Wait -PassThru
  $same=(Get-FileHash "$dir\NumPad-Setup.exe").Hash -eq (Get-FileHash "$Work\2.5.0\NumPad-Setup.exe").Hash
  T "инсталирана е новата сборка 2.5.0 (код $($p.ExitCode))" $same; if(-not $same){ throw 'новата сборка не се инсталира' }
  Remove-Item "$dir\update\state.json" -ErrorAction SilentlyContinue
  New-Item $key -Force | Out-Null; Set-ItemProperty $key VersionsUrl 'http://127.0.0.1:8499/versions.json'
  Get-Process NumPad -ErrorAction SilentlyContinue | Stop-Process -Force; Set-Content "$Work\pusni" x
  T 'NumPad тръгна скрита' (Until 60 { Has 'Alive.2.5.0' })
  $vis=New-Object Threading.Mutex($false,'Global\MaxaSoft.NumPad.Visible'); Offer '2.5.1'; Start-Sleep 15
  T 'докато клавиатурата се ползва, не се обновява' ((Disk) -eq '2.5.0'); $vis.Dispose()
  T 'после минава на 2.5.1' (Until 90 { (Disk) -eq '2.5.1' })
  T '2.5.1 тръгна сама' (Until 90 { Has 'Alive.2.5.1' }); T "заявката е само име и версия: $($shared.ua)" ($shared.ua -eq 'NumPad/2.5.0')
  if(-not (Until 360 { Free })){ throw 'обновяването до 2.5.1 не приключи' }
  if((Disk) -ne '2.5.1'){ throw "преди счупената версия на диска е $(Disk), а не 2.5.1" }
  Offer '2.5.2'; T 'счупената 2.5.2 се слага' (Until 90 { (Disk) -eq '2.5.2' })
  T 'и се връща 2.5.1' (Until 380 { (Disk) -eq '2.5.1' }); T '2.5.1 пак работи' (Until 60 { Has 'Alive.2.5.1' })
  [void](Until 30 { (Get-ScheduledTask 'MaxaSoft NumPad Update').State -eq 'Ready' })
} catch { L "FAIL  $($_.Exception.Message)" }
finally {
  Remove-ItemProperty $key VersionsUrl -ErrorAction SilentlyContinue
  if((Disk) -ne '2.5.0'){ $p=Start-Process "$Work\2.5.0\NumPad-Setup.exe" '--install-machine --quiet' -Wait -PassThru; T "върната е истинската 2.5.0 (код $($p.ExitCode))" ((Disk) -eq '2.5.0'); T '2.5.0 работи' (Until 100 { Has 'Alive.2.5.0' }) }
  $ls.Stop(); if(Test-Path "$dir\update\update.log"){ Copy-Item "$dir\update\update.log" "$Work\update.log" -Force }
  Get-ChildItem "$dir\update" -Filter 'NumPad-Setup-2.5.*' | Remove-Item -Force; Remove-Item "$dir\update\state.json" -ErrorAction SilentlyContinue
  L 'КРАЙ'
}
