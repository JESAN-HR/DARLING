param(
    [switch]$Download,
    [switch]$Chat,
    [switch]$Light,
    [ValidateSet('Base','Small','None')][string]$Speech = 'Base',
    [string]$Destination = 'artifacts/Darling'
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$target = [IO.Path]::GetFullPath($Destination, $root)
if (!$target.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)) {throw 'Choose a build directory inside this project.'}
if (!$IsWindows -or [Runtime.InteropServices.RuntimeInformation]::OSArchitecture -ne 'X64' -or !$PSVersionTable.PSVersion.Major.Equals(7)) {throw 'Use PowerShell 7 on x64 Windows.'}
if ($Light) { $Chat = $true }
$chatFile = if ($Light) {'quick.gguf'} else {'qwen.gguf'}
if (!$Chat -and $Speech -eq 'None') {throw 'Select a speech or chat pack.'}
$cache = Join-Path $root 'artifacts/model-cache'
$null = New-Item -ItemType Directory -Path $cache -Force
$inventory = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot manifest.json) | ConvertFrom-Json
$needed = @()
if ($Speech -ne 'None') { $needed += 'whisper.zip', ($Speech.ToLowerInvariant()+'.bin') }
if ($Chat) { $needed += 'llama.zip',$chatFile }
$items = @($inventory | Where-Object { $_.file -cin $needed })
if ($items.Count -ne $needed.Count) {throw 'Missing model manifest entries.'}
$total = ($items | Measure-Object -Property bytes -Sum).Sum
$disk = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($cache))
if ($disk.AvailableFreeSpace -lt (2*$total+256MB)) {throw 'Insufficient disk space for models and setup cache.'}
foreach ($item in $items) {
    $path = Join-Path $cache $item.file
    if (!(Test-Path -LiteralPath $path)) {
        if (!$Download) {throw "Missing $path. Copy a verified cache here or explicitly specify -Download."}
        Write-Output "Fetching $($item.file) ($($item.bytes) bytes)"
        & curl.exe --disable --fail --location --proto '=https' --proto-redir '=https' --silent --show-error --connect-timeout 20 --max-time 1800 --retry 2 --continue-at - --output "$path.part" $item.url
        if ($LASTEXITCODE -ne 0) {throw 'Transfer failed. Repeat to resume.'}
        $path += '.part'
    }
    if ((Get-Item -LiteralPath $path).Length -ne $item.bytes -or (Get-FileHash -LiteralPath $path).Hash -ne $item.sha256) {
        throw "Verification failed. Remove only the damaged file and retry: $path"
    }
    if ($path.EndsWith('.part')) { Rename-Item -LiteralPath $path -NewName $item.file }
    Write-Output "Verified $($item.file)"
}

function Install-WorkerPack([string]$name,[string]$archive,[string]$model,[string]$pattern) {
    $folder = Join-Path $target $name
    $null = New-Item -ItemType Directory -Force -Path $folder
    $hashes = @()
    $zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $cache $archive))
    try {
        foreach ($entry in $zip.Entries) {
            if ($entry.Name -cnotmatch $pattern) {continue}
            $output = Join-Path $folder $entry.Name
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $output, $true)
            $hashes += (Get-FileHash -LiteralPath $output).Hash + ' ' + $entry.Name
        }
    } finally { $zip.Dispose() }
    $file = if ($name -eq 'Chat') {'qwen.gguf'} else {'speech.bin'}
    $output = Join-Path $folder $file
    Copy-Item -LiteralPath (Join-Path $cache $model) -Destination $output -Force
    $hash = (Get-FileHash -LiteralPath $output).Hash
    if ($hash -ne ($inventory | Where-Object file -EQ $model).sha256) {throw 'Model copy failed verification.'}
    $hashes += "$hash $file"
    [IO.File]::WriteAllLines((Join-Path $folder 'checksums.txt'), [string[]]$hashes)
    Write-Output "Installed $model under $folder"
}
if ($Speech -ne 'None') {
    Install-WorkerPack 'Hearing' 'whisper.zip' ($Speech.ToLowerInvariant()+'.bin') '^(whisper-cli\.exe|whisper\.dll|ggml(-base|-cpu-[a-z0-9]+)?\.dll)$'
}
if ($Chat) {
    Install-WorkerPack 'Chat' 'llama.zip' $chatFile '^(llama-completion\.exe|llama(-common|-completion-impl)?\.dll|ggml(-base|-cpu-[a-z0-9]+)?\.dll|libomp\.dll|LICENSE-LLVM-OpenMP|mtmd\.dll)$'
}
