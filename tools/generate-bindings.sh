#!/usr/bin/env bash
# Regenerates src/Rnnoise/Native/NativeMethods.cs from the vendored rnnoise.h
# using ClangSharpPInvokeGenerator (pinned in .config/dotnet-tools.json).
# Requires a Clang/libclang matched to the tool version on PATH or bundled
# with it; see tools/rnnoise.rsp for the generation options.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"
dotnet tool restore
dotnet tool run ClangSharpPInvokeGenerator @tools/rnnoise.rsp
