$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'Fetch.ps1')
$cache = Join-Path $PSScriptRoot '../artifacts/voice-cache'
$dest = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../artifacts/voice-libs'))
[System.IO.Directory]::CreateDirectory($dest) | Out-Null
foreach ($pack in @('managed.zip','ort.zip','espeak.zip')) {
    $zip = [System.IO.Compression.ZipFile]::OpenRead((Join-Path $cache $pack))
    try {
        foreach ($entry in $zip.Entries) {
            if ($entry.Name.Length -eq 0) { continue }
            $file = switch -Regex ($entry.FullName) {
                '^lib/net8.0/Microsoft.ML.OnnxRuntime.dll$' { $entry.Name }
                '^onnxruntime/capi/onnxruntime(_providers_shared)?.dll$' { $entry.Name }
                '^onnxruntime/(LICENSE|ThirdPartyNotices.txt)$' { 'ort-'+$entry.Name }
                '^espeakng_loader/(espeak-ng.dll|espeak-ng-data/.*)$' { $Matches[1] }
            }
            if (!$file) { continue }
            $path = [System.IO.Path]::GetFullPath((Join-Path $dest $file))
            if (!$path.StartsWith($dest+'\')) { throw 'Invalid archive path' }
            [System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($path)) | Out-Null
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$path,$true)
        }
    } finally { $zip.Dispose() }
}
