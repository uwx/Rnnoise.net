# Rnnoise for .NET

.NET bindings for [RNNoise](https://github.com/xiph/rnnoise) (Xiph.Org),
a real-time speech noise suppression library. The P/Invoke bindings are
generated with [ClangSharpPInvokeGenerator](https://github.com/dotnet/ClangSharp);
the native libraries are built from the vendored C sources in CI for every
supported RID and shipped inside the NuGet package.

## Usage

```bash
dotnet add package Rnnoise
```

```csharp
using Rnnoise;

using var denoiser = new Denoiser();
float[] frame = new float[Denoiser.FrameSize]; // 480 samples at 48 kHz
float voiceProbability = denoiser.ProcessFrameInPlace(frame); // 0..1
```

`Denoiser` is a thin safe wrapper over the generated `Rnnoise.Native.NativeMethods`
bindings. One instance per thread (the native state is not thread-safe).
Dispose denoisers created from a custom `RnnoiseModel` before the model.

## Package contents

| RID | Native asset | Built on |
| --- | --- | --- |
| win-x64 | runtimes/win-x64/native/rnnoise.dll | windows-latest |
| win-arm64 | runtimes/win-arm64/native/rnnoise.dll | windows-11-arm |
| osx-x64 | runtimes/osx-x64/native/librnnoise.dylib | macos-latest (cross-compiled) |
| osx-arm64 | runtimes/osx-arm64/native/librnnoise.dylib | macos-latest |
| linux-x64 | runtimes/linux-x64/native/librnnoise.so | ubuntu-latest |
| linux-arm64 | runtimes/linux-arm64/native/librnnoise.so | ubuntu-24.04-arm |
| browser-wasm | runtimes/browser-wasm/nativeassets/librnnoise.a | Emscripten 3.1.64 container |
| wasi-wasm | runtimes/wasi-wasm/nativeassets/librnnoise.a | wasi-sdk 22 |

The managed assembly is `Rnnoise.Net` (targeting net8.0), shipped as
`ref/net8.0/` + `runtimes/any/lib/net8.0/`. It is deliberately not named
`Rnnoise.dll`: on Windows and default macOS filesystems that would collide
with the native `rnnoise.dll` when assets are flattened into an app output
directory.

WebAssembly works by static linking: `buildTransitive/net8.0/Rnnoise.targets`
adds a `NativeFileReference` for the `.a` archive when the consuming app
targets browser-wasm or wasi-wasm, and a DllImport resolver maps the
`rnnoise` import to `__Internal`.

Notes and limitations:

- Only the portable upstream sources are built. The optional x86 RTCD
  dispatch (runtime SSE4.1/AVX2 variants) is not compiled in; the portable
  (and NEON, where upstream selects it) path is used on all RIDs.
- `rnnoise_model_from_file` (C `FILE*`) is excluded from the generated
  bindings: a C stdio handle is CRT-specific and cannot be marshalled
  safely from .NET. Use `RnnoiseModel.FromFile` (filename) or `FromBuffer`.
- Upstream `rnnoise_model_from_buffer` does not validate the buffer and
  `rnnoise_model_from_filename` dereferences a NULL `FILE*` for missing
  files. The managed `FromFile` checks existence first and throws
  `FileNotFoundException`; buffers are passed through unchecked, so only
  feed it models produced by a matching RNNoise version.

## Building locally

Prerequisites: .NET 8+ SDK, CMake 3.20+, and a C compiler
(MSVC via Visual Studio, or gcc/clang).

```bash
# Windows (PowerShell):  scripts/build-native.ps1 -Rid win-x64
# Linux/macOS/WSL:       scripts/build-native.sh linux-x64
bash scripts/build-native.sh win-x64   # example, output in artifacts/native/
dotnet test tests/Rnnoise.Tests -c Release
```

The native build downloads the RNNoise model weights
(`src/native/rnnoise/src/rnnoise_data.c`, ~75 MB) from media.xiph.org on
first configure and verifies their SHA-256 against
`src/native/rnnoise/model_version`, mirroring upstream `download_model.sh`.
Cross-compiling works by passing CMake arguments, e.g.
`-DCMAKE_OSX_ARCHITECTURES=x86_64` for osx-x64 on an Apple Silicon Mac
(see the `cmake-args` inputs in `.github/workflows/build.yml`).

### Regenerating the bindings

```bash
dotnet tool restore
dotnet tool run ClangSharpPInvokeGenerator @tools/rnnoise.rsp
# or: tools/generate-bindings.ps1 / tools/generate-bindings.sh
```

The generator version is pinned in `.config/dotnet-tools.json`
(ClangSharpPInvokeGenerator 23.1.5). Generation options live in
`tools/rnnoise.rsp`; `tools/NativeTypeNameAttribute.cs` stubs the
annotation attribute the generator emits.

### Updating the vendored RNNoise

See `src/native/rnnoise/VENDORED.md` (pinned commit and update procedure).

## CI, publishing, and Trusted Publishing

`.github/workflows/build.yml`:

1. Eight native jobs (one per RID in the table above) build via
   `.github/actions/build-native` and upload artifacts.
2. The `pack` job assembles `artifacts/native/{rid}/native/`, packs with
   `dotnet pack`, and fails if any expected file is missing from the
   `.nupkg` (contents are verified against an explicit list).
3. Three smoke jobs create a throwaway consumer app referencing the packed
   package from a local source and run it on Linux/Windows/macOS.
4. On a `v*` tag (or manual dispatch with publish enabled), the `publish`
   job pushes to nuget.org using
   [Trusted Publishing](https://aka.ms/nuget/trusted-publishing): the
   `NuGet/login@v1` action exchanges the workflow OIDC token
   (`id-token: write`) for a short-lived API key. No long-lived API key
   secret is stored in the repository.

One-time setup on nuget.org before the first tagged release:

1. Create a Trusted Publishing policy (nuget.org account settings):
   owner = your nuget.org username, repository = this repo's name,
   workflow file = `build.yml`.
2. Set the repository variable `NUGET_ORG_USER` (Settings, Variables) to
   that username; the publish job reads it via `vars.NUGET_ORG_USER`.
3. Push a tag such as `v0.1.0`; the package version is the tag without `v`.

## Validating CI locally with act

The Linux pipeline runs under [act](https://github.com/nektos/act)
(`.actrc` maps `ubuntu-latest`/`ubuntu-24.04-arm` to the catthehacker
act images). From WSL2 Ubuntu (Docker must be running):

```bash
wsl -d Ubuntu -- bash -lc 'cd /mnt/w/projects/rnnoise && act -j native-linux-x64 --artifact-server-path .act-artifacts'
```

The explicit `--artifact-server-path` is required for
`actions/upload-artifact@v4` to work under act (passing it only via
`.actrc` was not sufficient in testing). The `pack`, smoke, and publish
jobs need the full per-RID artifact set (or real GitHub runners), so they
are not expected to run end-to-end under act; the pack job's assembly and
contents-verification steps are plain bash/`dotnet pack` and can be run
locally once `artifacts/native/{rid}/native/` exists for the RIDs built
on the host.

Windows/macOS/ARM/wasm jobs require real GitHub-hosted runners and are not
expected to run under act.

## License

BSD-3-Clause. The vendored RNNoise C sources and model weights are
Copyright their respective authors (Xiph.Org Foundation, Jean-Marc Valin,
Mozilla contributors; see `LICENSE` and `src/native/rnnoise/COPYING`).
