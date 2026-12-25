# build\words.pak: all dictionaries (words\words_<lang>.gz) in one resource; format - see WordsPak in Languages.cs
$ErrorActionPreference = 'Stop'
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ms = New-Object IO.MemoryStream
$index = @()
foreach ($f in Get-ChildItem (Join-Path $dir 'words\words_*.gz') | Sort-Object Name) {
    $b = [IO.File]::ReadAllBytes($f.FullName)
    $index += '{0}:{1}:{2}' -f ($f.BaseName -replace '^words_', ''), $ms.Length, $b.Length
    $ms.Write($b, 0, $b.Length)
}
if ($index.Count -lt 32) { throw "only $($index.Count) dictionaries" }
$list = [Text.Encoding]::ASCII.GetBytes($index -join ';')
$out = New-Object IO.MemoryStream
foreach ($p in [Text.Encoding]::ASCII.GetBytes('NUMPAD-WORDS-PAK'), [BitConverter]::GetBytes([int]$list.Length), $list, $ms.ToArray()) { $out.Write($p, 0, $p.Length) }
[IO.File]::WriteAllBytes((Join-Path $dir 'build\words.pak'), $out.ToArray())
"words.pak: $($index.Count) dictionaries, $([int]($out.Length / 1024)) KB"
