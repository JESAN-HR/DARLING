param([switch]$Download)
$ErrorActionPreference='Stop'
if (!$IsWindows -or [Runtime.InteropServices.RuntimeInformation]::OSArchitecture -ne 'X64') { throw 'Requires 64-bit Windows and PowerShell 7.' }
$root=Join-Path $PSScriptRoot '../artifacts'
$cache=Join-Path $root 'ocr-inputs'
$output=Join-Path $root 'Darling/Ocr'
$null=New-Item -ItemType Directory -Path $cache,$output -Force
function Get-OcrInput([string]$name,[string]$hash,[string]$url) {
    $path=Join-Path $cache $name
    if (!(Test-Path -LiteralPath $path)) {
        if (!$Download) {throw "Missing $name. Supply it in artifacts/ocr-inputs or use -Download."}
        Invoke-WebRequest -Uri $url -OutFile $path -TimeoutSec 120
    }
    if ((Get-FileHash -LiteralPath $path).Hash -cne $hash) {throw "Failed checksum for $name."}
    return $path
}
$zip=Get-OcrInput 'tesseract.zip' '202D82FC7C7D8384DF7DA57206D5E1F456CCDABD648C46E67CDFAA3A911D4795' 'https://api.nuget.org/v3-flatcontainer/tesseract/5.2.0/tesseract.5.2.0.nupkg'
$url='https://raw.githubusercontent.com/tesseract-ocr/tessdata_fast/4.1.0'
$english=Get-OcrInput 'eng.traineddata' '7D4322BD2A7749724879683FC3912CB542F19906C83BCC1A52132556427170B2' "$url/eng.traineddata"
$bangla=Get-OcrInput 'ben.traineddata' '31163084C279AAEBD376216F0C3D5C17AD4B5FEE8DB49DAE79C20000B5DE5964' "$url/ben.traineddata"
$archive=[IO.Compression.ZipFile]::OpenRead($zip)
try {
    foreach($dll in 'leptonica-1.82.0.dll','tesseract50.dll'){
        [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry("x64/$dll"),(Join-Path $output $dll),$true)
    }
} finally { $archive.Dispose() }
Copy-Item -LiteralPath $english,$bangla -Destination $output -Force
Write-Output "Installed local OCR in $output"
