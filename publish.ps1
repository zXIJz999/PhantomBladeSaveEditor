# builds publish\PhantomBladeSaveEditor.exe, one self-contained file
$ErrorActionPreference = "Stop"
$dll = "$PSScriptRoot\lib\PbzSaveCrypto\src\PbzSaveCrypto\Native\ooz.dll"
if (-not (Test-Path $dll)) { & "$PSScriptRoot\lib\PbzSaveCrypto\native\build.ps1" }
dotnet publish "$PSScriptRoot\src\PhantomBladeSaveEditor" -c Release -o "$PSScriptRoot\publish"
