# Builds RNNoise (vendored under ./rnnoise) as a shared library for
# desktop/mobile RIDs, or as a static library for WebAssembly.
#
# The upstream model weights (src/rnnoise_data.c, ~75 MB of generated C)
# are not vendored: they are downloaded and SHA-256 verified the first
# time this project is configured, mirroring upstream download_model.sh.
cmake_minimum_required(VERSION 3.20)
project(rnnoise C)

set(CMAKE_C_STANDARD 11)
set(CMAKE_C_STANDARD_REQUIRED ON)

option(RNNOISE_SHARED "Build a shared library (OFF for WebAssembly static archives)" ON)

set(RNNOISE_DIR "${CMAKE_CURRENT_SOURCE_DIR}/rnnoise")
set(RNNOISE_MODEL_VERSION_FILE "${RNNOISE_DIR}/model_version")

if(NOT EXISTS "${RNNOISE_DIR}/src/rnnoise_data.c" OR NOT EXISTS "${RNNOISE_DIR}/src/rnnoise_data.h")
    file(READ "${RNNOISE_MODEL_VERSION_FILE}" RNNOISE_MODEL_HASH)
    string(STRIP "${RNNOISE_MODEL_HASH}" RNNOISE_MODEL_HASH)
    set(RNNOISE_MODEL_TARBALL "${CMAKE_BINARY_DIR}/rnnoise_data-${RNNOISE_MODEL_HASH}.tar.gz")
    if(NOT EXISTS "${RNNOISE_MODEL_TARBALL}")
        message(STATUS "Downloading RNNoise model ${RNNOISE_MODEL_HASH} from media.xiph.org")
        file(DOWNLOAD
            "https://media.xiph.org/rnnoise/models/rnnoise_data-${RNNOISE_MODEL_HASH}.tar.gz"
            "${RNNOISE_MODEL_TARBALL}"
            EXPECTED_HASH "SHA256=${RNNOISE_MODEL_HASH}"
            SHOW_PROGRESS
            STATUS RNNOISE_DOWNLOAD_STATUS
            TIMEOUT 600)
        list(GET RNNOISE_DOWNLOAD_STATUS 0 RNNOISE_DOWNLOAD_CODE)
        if(NOT RNNOISE_DOWNLOAD_CODE EQUAL 0)
            message(FATAL_ERROR "RNNoise model download failed: ${RNNOISE_DOWNLOAD_STATUS}")
        endif()
    endif()
    file(ARCHIVE_EXTRACT
        INPUT "${RNNOISE_MODEL_TARBALL}"
        DESTINATION "${RNNOISE_DIR}")
endif()

# Base (portable) sources from upstream Makefile.am RNNOISE_SOURCES.
# The optional x86 RTCD variants (SSE4.1/AVX2 dispatched at runtime) are
# intentionally not built: the portable/NEON path is correct everywhere,
# including ARM and WebAssembly.
set(RNNOISE_SOURCES
    "${RNNOISE_DIR}/src/denoise.c"
    "${RNNOISE_DIR}/src/rnn.c"
    "${RNNOISE_DIR}/src/pitch.c"
    "${RNNOISE_DIR}/src/kiss_fft.c"
    "${RNNOISE_DIR}/src/celt_lpc.c"
    "${RNNOISE_DIR}/src/nnet.c"
    "${RNNOISE_DIR}/src/nnet_default.c"
    "${RNNOISE_DIR}/src/parse_lpcnet_weights.c"
    "${RNNOISE_DIR}/src/rnnoise_data.c"
    "${RNNOISE_DIR}/src/rnnoise_tables.c")

if(RNNOISE_SHARED)
    add_library(rnnoise SHARED ${RNNOISE_SOURCES})
    # RNNOISE_BUILD + DLL_EXPORT make RNNOISE_EXPORT expand to dllexport on Windows;
    # on ELF/Mach-O they give the symbols default visibility.
    target_compile_definitions(rnnoise PRIVATE RNNOISE_BUILD DLL_EXPORT)
    # rnnoise.h gates dllexport on the WIN32 macro, which MSVC does not
    # predefine (only _WIN32); define it so symbols are actually exported.
    if(WIN32)
        target_compile_definitions(rnnoise PRIVATE WIN32)
    endif()
else()
    add_library(rnnoise STATIC ${RNNOISE_SOURCES})
    target_compile_definitions(rnnoise PRIVATE RNNOISE_BUILD)
endif()

target_include_directories(rnnoise PRIVATE "${RNNOISE_DIR}/include" "${RNNOISE_DIR}/src")
set_target_properties(rnnoise PROPERTIES OUTPUT_NAME rnnoise)

if(NOT MSVC)
    target_compile_options(rnnoise PRIVATE -O2 -Wall -Wno-unused-function)
else()
    # /wd4305: the generated model data truncates double literals to float everywhere.
    target_compile_options(rnnoise PRIVATE /O2 /W3 /wd4305)
endif()

if(CMAKE_SYSTEM_NAME STREQUAL "Linux")
    target_link_libraries(rnnoise PRIVATE m)
endif()

# Strip release binaries where the toolchain supports it cheaply.
if(NOT MSVC AND CMAKE_BUILD_TYPE STREQUAL "Release")
    target_link_options(rnnoise PRIVATE -s)
endif()
