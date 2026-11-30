# Public Development builds

Public development versions use SemVer prereleases, for example `0.0.10-dev.1`.
The Unity player is built with `BuildOptions.Development`. Script debugging,
profiler autoconnect, remote-log credentials and debug symbols are excluded.

1. Integrate scoped build changes into `main` and verify the exact commit.
2. Create a new immutable `vX.Y.Z-dev.N` tag on that commit. Never move an old tag.
3. Dispatch `public-development.yml` from current `main` with the matching version.
   Orchestration checks out the immutable player tag in a new run-specific tree.
   Existing runner source files are neither removed nor included in the player.
4. The workflow verifies main ancestry, compiles the Windows player, checks the
   actual Unity report, archives it and publishes a GitHub prerelease. It does not
   replace the stable latest release. Failed builds publish no ready manifest.

The legacy stable release and tag-build jobs ignore prerelease tags. Stable
changelog comparisons exclude prerelease tags, preserving stable release history.

Each successful release attaches the Windows ZIP and
`WitchMendokusai-vX.Y.Z-dev.N-windows.manifest.json`. Manifest schema version 1:

- `version`, `tag`, `channel: development`, `development: true`, `platform: windows-x64`
- `status: ready`, `bundleVersion`, `unityVersion`, `builtAtUtc`
- `source`: repository, full commit, immutable ref and `baseRef: main`
- `ci`: workflow event, run ID, run URL and separate orchestration commit
- `asset`: exact name, public URL, byte count and SHA-256
- `diagnostics`: explicit false flags for debugger, profiler, token and symbols
- `verification`: actual build result/options, error and warning counts, ZIP entries

The version inside the player includes the source commit as SemVer build metadata.
The manifest is produced only after artifact validation. Consumers must also check
the public release is a non-draft prerelease, its exact tag/commit, and the attached
asset metadata. A ready manifest does not claim a runtime play test.

Release notes may include a player-facing block delimited by
`<!-- wm:public-notes:start -->` and `<!-- wm:public-notes:end -->`.
Player text comes from `.github/release-notes/<version>.md`, falling back to
`development.md`. Keep these short, in Korean, and limited to verified player
changes. Build source, hashes and operational instructions stay outside the block.
After publication, the release body is the editable editorial source; never
replace immutable tags or binary assets to correct prose.

Local contract test:

```powershell
powershell -NoProfile -File .github/scripts/wm-public-artifact.test.ps1
```
