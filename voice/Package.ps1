param([string]$Destination = 'artifacts/Darling/Voice')
$ErrorActionPreference='Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Push-Location -LiteralPath $root
try {
    & (Join-Path $PSScriptRoot 'Prepare.ps1')
    $target = [System.IO.Path]::GetFullPath($Destination)
    if (!$target.StartsWith($root+'\') -or [IO.Path]::GetFileName($target) -ne 'Voice') { throw 'Use a project Voice directory' }
    dotnet publish Darling.Voice -c Release --no-restore --no-self-contained -o $target
    if ($LASTEXITCODE -ne 0) { throw 'Voice build failed' }
    & (Join-Path $target 'Darling.Voice.exe') --cues
    if ($LASTEXITCODE -ne 0) { throw 'Voice prompt generation failed' }
    $files = Get-ChildItem -LiteralPath $target -File -Recurse | Where-Object {$_.Name -notin @('checksums.txt') -and $_.Extension -ne '.pdb'}
    $hashes = foreach ($item in $files) {
        $short = $item.FullName.Substring($target.Length+1)
        (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash + ' ' + $short
    }
    [IO.File]::WriteAllLines((Join-Path $target 'checksums.txt'),[string[]]$hashes)
} finally { Pop-Location }
