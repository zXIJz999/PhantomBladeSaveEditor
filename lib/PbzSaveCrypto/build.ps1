# builds dist\pbz.exe (single file, no .NET install needed). builds ooz.dll first if missing
$ErrorActionPreference = "Stop"
if (-not (Test-Path "$PSScriptRoot\src\PbzSaveCrypto\Native\ooz.dll")) { & "$PSScriptRoot\native\build.ps1" }
dotnet publish "$PSScriptRoot\src\pbz" -c Release -o "$PSScriptRoot\dist"
