# builds src\PbzSaveCrypto\Native\ooz.dll (Oodle/Kraken decompressor) from https://github.com/powzix/ooz
# needs git and g++ (MinGW-w64) on PATH
$ErrorActionPreference = "Stop"
$commit = "05038060aa68f9187ae9923b2388ca8db40e58d1"
$work = Join-Path $PSScriptRoot "build"
$out = Join-Path $PSScriptRoot "..\src\PbzSaveCrypto\Native\ooz.dll"

if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory $work | Out-Null
git clone https://github.com/powzix/ooz.git (Join-Path $work "ooz")
git -C (Join-Path $work "ooz") checkout $commit
Copy-Item (Join-Path $PSScriptRoot "expo.cpp") $work

Push-Location $work
g++ -O2 -shared -o ooz.dll expo.cpp -I. -static -static-libgcc -static-libstdc++
if ($LASTEXITCODE -ne 0) { throw "g++ failed" }
Pop-Location

New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
Copy-Item (Join-Path $work "ooz.dll") $out -Force
Remove-Item $work -Recurse -Force
Write-Host "built $out"
