# 2.6.0: layouts, accents, dictionaries and suggestions for every language (run alone, in a normal desktop session, not over SSH)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$dir = Split-Path $PSScriptRoot
$asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $dir 'NumPad-Setup.exe')))
$bf = [Reflection.BindingFlags]'Static,Public,NonPublic,Instance'
function M($t, $m) { $asm.GetType($t).GetMethod($m, $bf) }
$script:fail = 0
function Check($name, $ok) { if (-not $ok) { $script:fail++ }; "{0}  {1}" -f $(if ($ok) { 'OK  ' } else { 'FAIL' }), $name }
$kl = $asm.GetType('KeyLayouts')
$installed = $kl.GetMethod('InstalledLangs', $bf)
$before = ($installed.Invoke($null, @()) | Sort-Object) -join ','
$char = M 'KeyLayouts' 'CharFor'; $for = M 'KeyLayouts' 'For'; $comp = M 'KeyLayouts' 'Compose'
$sug = M 'Predictor' 'Suggest'; $rudeF = $asm.GetType('Predictor').GetField('AllowRude', $bf)
$getD = M 'Predictor' 'Get'
$keys = @(0xC0) + (0x30..0x39) + @(0xBD, 0xBB) + ('QWERTYUIOP'.ToCharArray() | % { [int]$_ }) + @(0xDB, 0xDD, 0xDC) + ('ASDFGHJKL'.ToCharArray() | % { [int]$_ }) + @(0xBA, 0xDE, 0xE2) + ('ZXCVBNM'.ToCharArray() | % { [int]$_ }) + @(0xBC, 0xBE, 0xBF)
function Ch($vk, $sh, $gr, $h) { $a = [object[]]@([uint16]$vk, [bool]$sh, $false, [bool]$gr, $h, $false); $c = $char.Invoke($null, $a); , @($c, $a[5]) }
foreach ($d in $asm.GetType('Langs').GetField('All', $bf).GetValue($null)) {
    $t = $d.GetType(); $id = $t.GetField('Id').GetValue($d)
    $h = $for.Invoke($null, @($id))
    $have = New-Object 'Collections.Generic.HashSet[char]'; $dead = @()
    foreach ($vk in $keys) { foreach ($gr in $false, $true) {
        $r = Ch $vk $false $gr $h
        if ($r[0]) { [void]$have.Add($r[0][0]) }
        if ($r[1]) { $dead += , @($vk, $false, $gr) }
        if ($r[0]) { $r2 = Ch $vk $true $gr $h; if ($r2[1]) { $dead += , @($vk, $true, $gr) } } } }
    # accents reachable with a dead key
    foreach ($k in $dead) { foreach ($vk in $keys) {
        $c = $comp.Invoke($null, [object[]]@([uint16]$k[0], [bool]$k[1], [bool]$k[2], [uint16]$vk, $false, $false, $false, $h))
        if ($c -and $c.Length -eq 1) { [void]$have.Add($c[0]) } } }
    $dict = $getD.Invoke($null, @($id)); $dt = $dict.GetType()
    $words = $dt.GetField('Words').GetValue($dict); $rude = $dt.GetField('Rude').GetValue($dict)
    $count = @{}; $total = 0
    foreach ($w in $words[0..9999]) { foreach ($c in $w.ToCharArray()) { $count[$c]++; $total++ } }
    $miss = @($count.Keys | ? { -not $have.Contains($_) }); $lost = ($miss | % { $count[$_] } | Measure-Object -Sum).Sum
    $w5 = $words | ? { $_.Length -ge 6 -and -not $rude.Contains($_) } | Select-Object -First 1
    $rudeF.SetValue($null, $false); $s = $sug.Invoke($null, @($id, $w5.Substring(0, 4), $null, 3))
    $bad = @($rude | Select-Object -First 1)[0]; $p = $bad.Substring(0, $bad.Length - 1)
    $off = $sug.Invoke($null, @($id, $p, $null, 40)) -contains $bad
    $rudeF.SetValue($null, $true); $on = $sug.Invoke($null, @($id, $p, $null, 40)) -contains $bad
    Check ('{0,-8} hkl={1:X8} words={2} dead={3} missing=[{4}] {5:P2}; {6} -> {7}; swear off/on {8}/{9}' -f $id, ([int64]$h -band 0xFFFFFFFFL), $words.Length, $dead.Count, ($miss -join ''), ($lost / $total), $w5.Substring(0, 4), ($s -join ', '), $off, $on) `
        ([int64]$h -ne 0 -and $words.Length -ge 29000 -and $lost / $total -lt 0.002 -and $s.Count -gt 0 -and -not $off -and $on)
}
$mc = M 'Predictor' 'MatchCase'
Check 'Turkish capitals' ($mc.Invoke($null, @('istanbul', 'IST'.Replace('I', [string][char]0x130), 'tr')) -ceq ([string][char]0x130 + 'STANBUL'))
(M 'KeyLayouts' 'UnloadAll').Invoke($null, @())
$after = ($installed.Invoke($null, @()) | Sort-Object) -join ','
Check "layouts are removed on exit" ($before -eq $after)
"FAILED: $script:fail"
