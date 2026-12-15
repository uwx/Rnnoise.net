# Regenerates src/Rnnoise/Native/NativeMethods.cs from the vendored rnnoise.h.
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
dotnet tool restore
if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed' }
dotnet tool run ClangSharpPInvokeGenerator @tools/rnnoise.rsp
if ($LASTEXITCODE -ne 0) { throw 'ClangSharpPInvokeGenerator failed' }
