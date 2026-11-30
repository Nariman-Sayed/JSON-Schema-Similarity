# Blaze Build and Canonicalization Guide

## Tested Environment

- OS: Ubuntu 22.04 (WSL2)
- Compiler: GCC 13
- Build system: CMake
- Blaze commit: 4ae44feca874fa8476f52fbbbb07dd787bf17d9f
- Core commit: 1c153cc82673bba03db0965f43b6e9c19c846106

## Prerequisites

Install build tools:

    sudo apt update
    sudo apt install -y build-essential cmake git gcc-13 g++-13

## Blaze Source

The recommended setup is to use Blaze as a Git submodule
at `third_party/blaze`.

From the JSON-Schema-Similarity repository root, initialize it:

    git submodule update --init --recursive

Verify the pinned revision:

    git -C third_party/blaze rev-parse HEAD

Expected revision:

    4ae44feca874fa8476f52fbbbb07dd787bf17d9f

Alternatively, Blaze can be cloned separately:

    git clone https://github.com/sourcemeta/blaze.git
    cd blaze
    git checkout --detach 4ae44feca874fa8476f52fbbbb07dd787bf17d9f

In the following build instructions, run commands from the
Blaze repository root.

## Core Dependency

The tested build used Sourcemeta Core commit:

    1c153cc82673bba03db0965f43b6e9c19c846106

The Core source is vendored under `vendor/core`. Make sure it matches
the pinned commit before configuring Blaze.

If the normal dependency download does not complete, the following
manual preparation was used successfully:

    rm -rf /tmp/core-partial
    git clone --filter=blob:none --no-checkout https://github.com/sourcemeta/core.git /tmp/core-partial
    git -C /tmp/core-partial checkout --detach 1c153cc82673bba03db0965f43b6e9c19c846106
    rm -rf vendor/core
    mkdir -p vendor/core
    cp -a /tmp/core-partial/. vendor/core/
    rm -rf vendor/core/.git

Run these commands from the Blaze repository root. They replace the
vendored Core directory with the exact tested source revision.

## Configure

From the Blaze repository root:

    cmake -S . -B build -DBLAZE_CONTRIB=ON -DBLAZE_CANONICALIZER=ON -DSOURCEMETA_CORE_HTML=ON -DCMAKE_C_COMPILER=gcc-13 -DCMAKE_CXX_COMPILER=g++-13 -DCMAKE_BUILD_TYPE=Release

## Build

    cmake --build build --target sourcemeta_blaze_contrib_canonicalize -j2

## Executable

    build/contrib/sourcemeta_blaze_contrib_canonicalize

## Canonicalize a Schema

    ./build/contrib/sourcemeta_blaze_contrib_canonicalize path/to/schema.json

Save output:

    ./build/contrib/sourcemeta_blaze_contrib_canonicalize path/to/schema.json > canonical.json

## Reproduce Sample Experiments

After building Blaze, set the `BLAZE` variable to the executable path.

When using the submodule, run from the JSON-Schema-Similarity
repository root:

    export BLAZE="$PWD/third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize"
    cd docs/research/blaze-canonicalization
    bash run_all.sh

When using a separate Blaze clone, set `BLAZE` to that clone's
executable path instead.

## Notes

- The canonicalizer accepts exactly one input file path.
- The tested executable does not support a `--help` option.
- The Core dependency must be pinned to the commit listed above.
- SchemaStore results and observed limitations are documented in
  `SCHEMASTORE_REPORT.md`.
- The tested Blaze and Core revisions are also recorded in
  `BLAZE_COMMIT.txt`.
