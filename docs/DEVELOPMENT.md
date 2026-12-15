# Development

## Build

Install .NET SDK 8 and Bun 1.4.1 or newer. Run `bun install --frozen-lockfile`
from the repository root to install the release tooling. Use your Valheim
installation and BepInEx 5 profile:

```sh
dotnet build src/LiteStack/LiteStack.csproj -c Release -t:Package \
  -p:GameDir="/path/to/Valheim" \
  -p:BepInExDir="/path/to/profile/BepInEx"
```

Output: `src/LiteStack/bin/Release/netstandard2.1/LiteStack.dll`.

`GameDir` defaults to a standard Steam installation on Linux or Windows.
`BepInExDir` defaults to `GameDir/BepInEx`; set it explicitly for r2modman.
Override `ManagedDir` for a dedicated server or another game data directory.
`Environment.props` is ignored by Git and may store local MSBuild properties:

```xml
<Project>
  <PropertyGroup>
    <GameDir>/path/to/Valheim</GameDir>
    <BepInExDir>/path/to/profile/BepInEx</BepInExDir>
  </PropertyGroup>
</Project>
```

## Check

After building, run the mod's checks with the same references:

```sh
MANAGED_DIR="/path/to/Valheim/valheim_Data/Managed" \
BEPINEX_DIR="/path/to/profile/BepInEx" bash scripts/check.sh
bun run typecheck
bun test tests/
```

The C# checks exercise the production stacking code against lightweight game doubles, including 1,000 randomized inventories. The TypeScript package checks and JavaScript version checks use Bun's test runner.

## In-game tab checks

During manual play, merge several stacks with a single click. Check for one inventory move sound and a short puff of dust around the button. Click again with no partial stacks remaining and verify that only the regular click plays without restarting the dust. Repeat on the other panel.

Open a chest with partial stacks of the same material in both panels. On each tab, check the button face, the emblem above the wood, the corners and the narrow strips of wood outside the button. Each should highlight and press the same key. The visible key stays 56 Ã— 24 UI units on both panels.

Click the exposed wood to merge stacks. Check that the other panel stays unchanged and that clicking again has no effect. Click the adjoining inventory slot and the gaps above and below the wood to verify that they never activate Stack. Repeat while dragging an item to check that the item stays on the cursor.

## Package

The Release build above includes the packaging target. The TypeScript script creates and validates
`artifacts/<PackageName>-<Version>.zip`. Import this ZIP with r2modman's
**Import local mod**. Build and package commands do not install or publish anything.

`package/manifest.json` defines the Thunderstore identity and dependencies.
Only the plugin DLL, package assets, README, changelog, and available license
notices enter the ZIP. Game, BepInEx, and NuGet dependency DLLs are excluded.
README image links use raw GitHub URLs pinned to the package version tag.
The repository and that tag must be public for Thunderstore to display images;
bundling images in the ZIP alone does not host them on the mod page.

## GitHub Actions

The **Build and publish** workflow builds on pushes to
`main`, pull requests, manual runs, and `vMAJOR.MINOR.PATCH` tags. It downloads
current public Valheim dedicated-server assemblies using anonymous SteamCMD
(app 896660), and the BepInEx version from `package/manifest.json`.
No Steam credentials or local game files are needed.

The workflow runs `scripts/check.sh`, package tests, and version tests, then
uploads the validated ZIP as `thunderstore-package`. Tag pushes additionally
create a GitHub release and publish that same ZIP with [Thunderstore CLI](https://github.com/thunderstore-io/thunderstore-cli).
The publishing token is passed only to the publish step. Branch pushes, pull requests,
and manual runs without a release tag only build and check.

Repository Actions settings:

- Variable `THUNDERSTORE_NAMESPACE`: `Swiftfingers`.
- Secret `TCLI_AUTH_TOKEN`: a service-account access token for that Thunderstore team.

## Shipping an exact playtested archive

For a build tested locally, record its SHA-256 and relative archive path in `releases/vMAJOR.MINOR.PATCH.sha256` using the format in `releases/v1.1.0.sha256`. Push the source and checksum to main, create a GitHub release draft targeting that commit and upload the tested ZIP. Then push its matching version tag. CI checks the source and validates the draft checksum before publishing those same bytes to GitHub and Thunderstore. Prepare Nexus Mods from that same DLL. A missing draft or mismatched checksum stops publication.

## Release

Keep the existing version until a release is ready. Update `CHANGELOG.md` and
commit your changes first. From a clean checkout, use Node.js 22.18+ or 24.11+:

```sh
npx bumpp@12.3.0 --release patch
# Inspect the generated commit and substitute its tag below.
git push --atomic origin HEAD:main vMAJOR.MINOR.PATCH
```

Use `--release 1.0.0` to tag an unreleased `1.0.0` without incrementing it, or
supply another explicit version. The shared bump config updates the manifest,
project version, plugin constant, and assembly versions together. Existing tags
are never overwritten. Check `git remote -v` before pushing from an old checkout
that also has an upstream remote.

Tags must match the source versions exactly. Prerelease tags are not published.
Creating a release manually on GitHub does not trigger publishing. To retry an
existing version with the current workflow, run **Build and publish** from `main`
and set `release_tag` to its existing tag (for example, `v1.0.0`). This checks out
and validates that tag before publishing; the tag is never moved.
If Thunderstore publishing fails, the ZIP remains on the GitHub release.
Correct credentials or settings and rerun the failed job. If the version is
already published on Thunderstore, release a new version.
