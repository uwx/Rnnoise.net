#!/usr/bin/env pwsh
# Builds vendored RNNoise for one RID into artifacts/native/RID/native/
# Usage: scripts/build-native.ps1 -Rid win-x64 [-CMakeArgs @('-A','x64')]
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Rid,
    [string]$Configuration = 'Release',
    [string[]]$CMakeArgs = @()
)
$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Shared = if ($Rid -like '*wasm*') { 'OFF' } else { 'ON' }
$BuildDir = Join-Path $Root "artifacts/build/$Rid"
$OutDir = Join-Path $Root "artifacts/native/$Rid/native"
New-Item -ItemType Directory -Force -Path $BuildDir, $OutDir | Out-Null
& cmake -S "$Root/src/native" -B "$BuildDir" -DCMAKE_BUILD_TYPE=$Configuration "-DRNNOISE_SHARED=$Shared" @CMakeArgs
if ($LASTEXITCODE -ne 0) { throw "cmake configure failed" }
& cmake --build $BuildDir --config $Configuration -j
if ($LASTEXITCODE -ne 0) { throw "cmake build failed" }
$Lib = Get-ChildItem -Path $BuildDir -Recurse -File -Include 'rnnoise.dll', 'librnnoise.dylib', 'librnnoise.so', 'librnnoise.a' |
    Where-Object { $_.FullName -notmatch 'CMakeFiles' } | Select-Object -First 1
if (-not $Lib) { throw "built rnnoise library not found under $BuildDir" }
Copy-Item $Lib.FullName -Destination (Join-Path $OutDir $Lib.Name) -Force
Write-Host "Built $($Lib.FullName) -> $OutDir/$($Lib.Name)"
