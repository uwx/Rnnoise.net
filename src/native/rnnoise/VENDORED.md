# Vendored RNNoise sources

This directory is a vendored copy of the C sources from
https://github.com/xiph/rnnoise at commit
70f1d256acd4b34a572f999a05c87bf00b67730d (master, 2025).

Included: include/, src/, COPYING, README, model_version.
Excluded: .git/, training/, torch/, doc/, examples/, scripts/, m4/,
Makefile.am and configure.ac (the build here is CMake, see ../CMakeLists.txt).

Not vendored on purpose: src/rnnoise_data.c and src/rnnoise_data.h
(the trained model weights, ~75 MB of generated C). They are downloaded
from media.xiph.org and SHA-256 verified against model_version by
../CMakeLists.txt on first configure, mirroring upstream download_model.sh.

To update to a newer upstream commit:

1. Clone https://github.com/xiph/rnnoise at the wanted commit.
2. Copy include/, src/, COPYING, README, model_version over this directory.
3. Delete src/rnnoise_data.c/.h if present (they are build-time downloads).
4. Update the commit hash above, regenerate bindings with
   tools/generate-bindings.ps1 or tools/generate-bindings.sh, and rebuild.
