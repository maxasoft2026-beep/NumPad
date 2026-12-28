# separate copy of the source for tests: own data folder, own names of signals and mutex, own autostart value - never touches the installed NumPad
# -Hooks: only for Proba.cs - keys are recorded instead of sent, the list of installed layouts can be pretended, the user's layouts are never unloaded
param([Parameter(Mandatory = $true)][string]$To, [switch]$Hooks)
$ErrorActionPreference = 'Stop'
$dir = Split-Path $PSScriptRoot
New-Item -ItemType Directory -Force $To | Out-Null
$enc = New-Object Text.UTF8Encoding $true
function Patch([string]$file, [object[]]$pairs) {
    $s = [IO.File]::ReadAllText((Join-Path $dir $file), [Text.Encoding]::UTF8)
    foreach ($p in $pairs) { if (-not $s.Contains($p[0])) { throw "not found in ${file}: $($p[0])" }; $s = $s.Replace($p[0], $p[1]) }
    [IO.File]::WriteAllText((Join-Path $To $file), $s, $enc)
}
$app = @(
    , @('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NumPad")', 'Path.Combine(Application.StartupPath, "NumPad-proba-data")')
    , @('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"MaxaSoft\NumPad")', 'Path.Combine(Application.StartupPath, "NumPad-proba-inst")')
    , @('string RunValue = "NumPad"', 'string RunValue = "NumPad_proba"')
    , @('RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run"', 'RunKey = @"Software\NumPad_proba\Run"')
    , @('ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"', 'ApprovedKey = @"Software\NumPad_proba\Approved"')
    , @('"NumPad_ozdravkov_', '"NumPad_proba_'))
if ($Hooks) { $app += @(
    , @('SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));', 'foreach (INPUT x in a) Proba.Sent.Add(new[] { x.U.ki.wVk, x.U.ki.wScan, (int)x.U.ki.dwFlags });')
    , @('IntPtr[] a = new IntPtr[64];', 'if (Proba.Pretend != null) return new List<IntPtr>(Proba.Pretend); IntPtr[] a = new IntPtr[64];')
    , @('try { UnloadKeyboardLayout(h); }', 'if (!Proba.Keep.Contains(h)) try { UnloadKeyboardLayout(h); }')) }
Patch 'NumPad.cs' $app
Patch 'Update.cs' @(, @('Global\MaxaSoft.NumPad.', 'Local\Proba.NumPad.'))
Copy-Item (Join-Path $dir 'Languages.cs'), (Join-Path $dir 'Windows.cs') $To
