[CmdletBinding()]
param(
    [ValidateSet("Check","Register","Unregister")] [string]$Mode="Check",
    [string]$Desktop
)
$ErrorActionPreference="Stop"
$id="dmpoajpndcabmeaoanjmdkogmhpnjkod"
$name="local.darling.tab"
$key="HKCU:\Software\Google\Chrome\NativeMessagingHosts\$name"
$folder=Join-Path $env:LOCALAPPDATA 'Darling\ChromeHost'
$path=Join-Path $folder 'host.json'
$registered=if(Test-Path -LiteralPath $key){(Get-Item -LiteralPath $key).GetValue('')}
if($registered -and $registered -ne $path){throw 'A different host is already registered. Leaving it unchanged.'}
if($Mode -eq 'Unregister'){
    if($registered -eq $path){Remove-Item -LiteralPath $key}
    if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path}
    return
}
if(!$Desktop){
    $Desktop=Join-Path $PSScriptRoot '..\Darling.Desktop.exe'
    if(!(Test-Path -LiteralPath $Desktop)){$Desktop=Join-Path $PSScriptRoot '..\artifacts\Darling\Darling.Desktop.exe'}
}
$exe=(Get-Item -LiteralPath $Desktop).FullName
if([IO.Path]::GetFileName($exe) -ne 'Darling.Desktop.exe' -or $exe.StartsWith('\\')){throw 'Select the published local DARLING executable.'}
$manifest=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'extension\manifest.json') -Raw | ConvertFrom-Json
$hash=[Security.Cryptography.SHA256]::Create()
try{$bytes=$hash.ComputeHash([Convert]::FromBase64String($manifest.key))}finally{$hash.Dispose()}
$actual=-join ($bytes[0..15] | ForEach-Object { [char](97+($_ -shr 4)); [char](97+($_ -band 15)) })
if($actual -cne $id){throw 'Unexpected unpacked extension identity.'}
$hostData=@{name=$name;description="DARLING single tab adapter";path=$exe;type="stdio";allowed_origins=@("chrome-extension://$id/")}
if($Mode -eq 'Register'){
    [void][IO.Directory]::CreateDirectory($folder)
    [IO.File]::WriteAllText($path,($hostData | ConvertTo-Json),[Text.UTF8Encoding]::new($false))
    if(!(Test-Path -LiteralPath $key)){[void](New-Item -Path $key -Force)}
    Set-Item -LiteralPath $key -Value $path
}
Write-Output "Extension $id | executable $exe"
Write-Output "Extension directory: $(Join-Path $PSScriptRoot 'extension')"
Write-Output "Host registered: $(Test-Path -LiteralPath $key)"
