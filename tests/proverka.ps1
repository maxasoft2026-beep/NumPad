$ErrorActionPreference = 'Stop'
$dir = Split-Path $PSScriptRoot
[string]$setup = [IO.Path]::Combine($dir, 'NumPad-Setup.exe')
foreach ($f in $setup, (Join-Path $dir 'build\NumPad.exe')) {
    $s = Get-AuthenticodeSignature $f
    "{0}: {1}, timestamp: {2}, {3} B, v{4}" -f (Split-Path $f -Leaf), $s.Status, [bool]$s.TimeStamperCertificate, (Get-Item $f).Length, (Get-Item $f).VersionInfo.ProductVersion
}
$asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($setup))
$bf = [Reflection.BindingFlags]'Static,Public,NonPublic'
function M($t, $m) { $asm.GetType($t).GetMethod($m, $bf) }
function Check($name, $ok) { "{0}  {1}" -f $(if ($ok) { 'OK  ' } else { 'FAIL' }), $name }

$j = '{"apps":{"NumPad":{"version":"9.9.9","url":"https://x/y.exe","sha256":"AB","size":5}}}'
$p = M 'Updater' 'Parse'
Check 'newer version is found' ($p.Invoke($null, @($j, '2.5.0')).Version -eq '9.9.9')
Check 'same version is ignored' ($null -eq $p.Invoke($null, @($j, '9.9.9')))
Check 'http address is refused' ($null -eq $p.Invoke($null, @($j.Replace('https', 'http'), '2.5.0')))
Check 'missing NumPad entry is fine' ($null -eq $p.Invoke($null, @('{"apps":{}}', '2.5.0')))
Check 'live versions.json reads, nothing newer' ($null -eq (M 'Updater' 'Look').Invoke($null, @()))

$sig = M 'Signature' 'IsOurs'
Check 'our signature is accepted' ($sig.Invoke($null, [object[]]@([string]$setup.ToString())))
Check 'foreign signature is refused' (-not $sig.Invoke($null, [object[]]@([string]"$env:WINDIR\explorer.exe")))
New-Item -ItemType Directory -Force (Join-Path $env:TEMP 'npw') | Out-Null
[string]$bad = [IO.Path]::Combine($env:TEMP, 'npw', 'bad.exe')
$b = [IO.File]::ReadAllBytes($setup); $b[200000] = $b[200000] -bxor 255; [IO.File]::WriteAllBytes($bad, $b)
Check 'changed file is refused' (-not $sig.Invoke($null, [object[]]@([string]$bad.ToString())))

$inside = (M 'SystemInstall' 'Payload').Invoke($null, @())
Check 'installer holds the signed NumPad.exe' ([Convert]::ToBase64String($inside) -eq [Convert]::ToBase64String([IO.File]::ReadAllBytes((Join-Path $dir 'build\NumPad.exe'))))

$raise = M 'Signals' 'Raise'; $is = M 'Signals' 'IsRaised'
$h = $raise.Invoke($null, @('Global\MaxaSoft.NumPad.Test'))
$a = $is.Invoke($null, @('Global\MaxaSoft.NumPad.Test')); $h.Dispose()
$z = $is.Invoke($null, @('Global\MaxaSoft.NumPad.Test'))
Check 'signals raise and clear' ($a -and -not $z)

$kl = $asm.GetType('KeyLayouts')
foreach ($l in 'En', 'Bg') {
    $hkl = $kl.GetProperty($l, $bf).GetValue($null, $null)
    $chars = if ($l -eq 'En') { 'aZ1!.' } else { [string][char]0x0430 + [char]0x042F + [char]0x0449 + '1' }
    $miss = @()
    foreach ($c in $chars.ToCharArray()) {
        $args2 = [object[]]@($c, $hkl, [uint16]0, $false, $false)
        if (-not (M 'KeyLayouts' 'ScanFor').Invoke($null, $args2)) { $miss += $c }
    }
    Check "real keys: $l letters have a physical key" ($miss.Count -eq 0)
}
