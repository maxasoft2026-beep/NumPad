param([string]$Work)
Add-Type -AssemblyName System.Windows.Forms
$top=New-Object Windows.Forms.Form; $top.TopMost=$true
Remove-Item "$Work\pusni","$Work\rezultat.txt","$Work\update.log" -ErrorAction SilentlyContinue
while($true){
  $r=[Windows.Forms.MessageBox]::Show($top,"Проба на тихото обновяване на NumPad (около 8 минути).`n`nNumPad ще се рестартира няколко пъти и накрая ще остане версия 2.5.0.`nСлед ДА Windows ще поиска разрешение за Windows PowerShell - натисни ДА и там.",'NumPad - проба',[Windows.Forms.MessageBoxButtons]::YesNo,[Windows.Forms.MessageBoxIcon]::Question)
  if($r -ne 'Yes'){ 'ОТКАЗАНО'; exit 1 }
  try { $p=Start-Process powershell.exe -Verb RunAs -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',"`"$Work\proba-admin.ps1`"",'-Work',"`"$Work`""; break } catch { 'разрешението не мина, питам пак' }
}
for($i=0;$i -lt 60 -and -not (Test-Path "$Work\pusni");$i++){ Start-Sleep 1 }
Start-Sleep 2; Start-Process 'C:\Program Files\MaxaSoft\NumPad\NumPad.exe' '--tray'
for($i=0;$i -lt 280;$i++){ if((Test-Path "$Work\rezultat.txt") -and (Select-String "$Work\rezultat.txt" -Pattern 'КРАЙ' -Encoding UTF8 -Quiet)){ break }; Start-Sleep 5 }
[Console]::OutputEncoding=[Text.Encoding]::UTF8; Get-Content "$Work\rezultat.txt" -Encoding UTF8; '--- дневник на обновяването'; Get-Content "$Work\update.log" -Encoding UTF8 -ErrorAction SilentlyContinue
