param([switch]$Download)
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$dir = Join-Path $PSScriptRoot '../artifacts/voice-cache'
[System.IO.Directory]::CreateDirectory($dir) | Out-Null
$disk = [System.IO.DriveInfo]::new([System.IO.Path]::GetPathRoot($dir))
if (![Environment]::Is64BitOperatingSystem -or !$IsWindows -or $disk.AvailableFreeSpace -lt 750MB) { throw 'Windows x64, PowerShell 7 and 750 MiB free space required.' }
$items=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'manifest.json') | ConvertFrom-Json
foreach ($item in $items) {
    if ($item.file -notmatch '^[a-z]+\.(zip|bin|onnx|json)$') { throw 'Invalid asset name' }
    $path=Join-Path $dir $item.file
    if (!(Test-Path -LiteralPath $path)) {
        if (!$Download) { throw "Missing offline asset $($item.file)" }
        Write-Output "Fetching $($item.file) · $($item.bytes) bytes"
        & curl.exe --disable --fail --location --proto '=https' --proto-redir '=https' --connect-timeout 15 --max-time 300 --retry 2 --silent --show-error --continue-at - --output "$path.part" $item.url
        if ($LASTEXITCODE -ne 0) { throw 'Download failed. Rerun to resume.' }
        $path="$path.part"
    }
    $valid=(Get-Item -LiteralPath $path).Length -eq $item.bytes
    if ($item.file -eq 'managed.zip') {
        $valid=$valid -and ((Get-FileHash -Algorithm SHA512 -LiteralPath $path).Hash -eq [Convert]::ToHexString([Convert]::FromBase64String($item.digest)))
    } else {
        $valid=$valid -and ((Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash -eq $item.digest)
    }
    if (!$valid) { throw "Unverified asset $path. Discard the bad file and try again." }
    if ($path.EndsWith('.part')) { Rename-Item -LiteralPath $path -NewName $item.file }
    Write-Output "Verified $($item.file)"
}
