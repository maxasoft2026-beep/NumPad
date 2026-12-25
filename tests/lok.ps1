$L="$env:TEMP\npw\lok"; $exe="$L\inst\NumPad.exe"
function Has($n){ $m=$null; $r=[Threading.Mutex]::TryOpenExisting("Local\LOK.NumPad.$n",[Security.AccessControl.MutexRights]::Synchronize,[ref]$m); if($r){$m.Dispose()}; $r }
function Mine { Get-Process NumPad* -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$L*" } }
function Swap($v){ Move-Item $exe "$exe.$([DateTime]::UtcNow.Ticks).old"; Copy-Item "$L\$v.exe" $exe }
function Show($t){ "$((Get-Date).ToString('HH:mm:ss')) $t | процеси: " + ((Mine | ForEach-Object { "$($_.Id) $(Split-Path $_.Path -Leaf) нишки=$($_.Threads.Count)" }) -join '; ') + " | работи=$(Has 'Running') вижда се=$(Has 'Visible') 2.5.0=$(Has 'Alive.2.5.0') 2.5.1=$(Has 'Alive.2.5.1')" }
function Until($sec,[scriptblock]$b){ $t=Get-Date; while(((Get-Date)-$t).TotalSeconds -lt $sec){ if(& $b){ return "$([int]((Get-Date)-$t).TotalSeconds) сек" }; Start-Sleep -Milliseconds 500 }; $false }
function Res($n,$r){ $(if($r){'OK    '}else{'FAIL  '}) + $n + " ($r)" }
Copy-Item "$L\2.5.1.exe" $exe -Force; Start-Process $exe '--tray'
Res 'тръгна скрита' (Until 40 { Has 'Alive.2.5.1' }); $old=(Mine).Id
Swap '2.5.2'; Res 'опита счупената и вече не се брои за работеща' (Until 25 { -not (Has 'Alive.2.5.1') })
Start-Sleep 4; Res 'чака връщане' ((Has 'Running') -and @(Mine).Id -contains $old); Res 'счупената не се обяви за здрава' (-not (Has 'Alive.2.5.2')); Swap '2.5.1'
Res 'върна се на 2.5.1' (Until 110 { Has 'Alive.2.5.1' }); Res 'нов процес, само един' (Until 8 { @(Mine).Count -eq 1 -and (Mine).Id -ne $old }); Show 'накрая'
Mine | Stop-Process -Force
