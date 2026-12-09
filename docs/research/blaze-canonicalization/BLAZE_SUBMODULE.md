# Blaze Git Submodule Setup

## Repository

Blaze repository: https://github.com/sourcemeta/blaze.git

## Pinned Revision

The Blaze version used in the experiments:

    4ae44feca874fa8476f52fbbbb07dd787bf17d9f

Core dependency revision used during the tested build:

    1c153cc82673bba03db0965f43b6e9c19c846106

## Add Blaze as a Git Submodule

From the root of the JSON-Schema-Similarity repository:

    git submodule add https://github.com/sourcemeta/blaze.git third_party/blaze

Checkout the tested Blaze revision:

    cd third_party/blaze
    git checkout --detach 4ae44feca874fa8476f52fbbbb07dd787bf17d9f
    cd ../..

Stage and commit the submodule:

    git add .gitmodules third_party/blaze
    git commit -m "Add Blaze as pinned submodule"

## Clone the Project with the Submodule

For a fresh clone:

    git clone --recurse-submodules <project-repository-url>

For an existing clone:

    git submodule update --init --recursive

## Verify the Pinned Revision

Run from the project root:

    git -C third_party/blaze rev-parse HEAD

Expected output:

    4ae44feca874fa8476f52fbbbb07dd787bf17d9f

## Build Instructions

After initializing the submodule, follow BLAZE_BUILD.md
for the tested build environment and canonicalizer build instructions.

Expected canonicalizer executable:

    third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize

## Important Notes

- A Git submodule records a reference to a specific commit in another repository.
- The parent repository must commit both .gitmodules and the submodule gitlink.
- The pinned revision should remain unchanged when reproducing the experiments.
- The Core dependency revision is documented separately because it was used in the tested Blaze build.
