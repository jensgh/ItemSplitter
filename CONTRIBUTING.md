# Contributing to ItemSplitter

Thanks for helping out! Bug fixes, features and gamepad support are all welcome.

## Building

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer.

```sh
dotnet build src/ItemSplitter -c Release
```

By default the project compiles against the public `Valheim.GameLibs` reference package from the
BepInEx NuGet feed, so it builds anywhere (including CI) without the game installed. That
package is from an older Valheim version, so for real testing compile against your own game:

1. Copy `Environment.props.example` to `Environment.props` (git-ignored).
2. Set `ValheimDir` to your Valheim install folder.
3. Build. The project then uses your game's assemblies, publicized at build time, and copies
   `ItemSplitter.dll` into `<ValheimDir>/BepInEx/plugins/ItemSplitter/`.

If you use r2modman, copy the DLL into your profile's `BepInEx/plugins/ItemSplitter/` folder instead.

## Code layout

| File | What it does |
|---|---|
| `Plugin.cs` | BepInEx entry point and config |
| `Patches.cs` | Harmony patches on `InventoryGrid` clicks (opens the split menu) |
| `SplitLogic.cs` | Stack splitting math and inventory moves |
| `ShareLogic.cs` | "Take 1/N of chest" logic |
| `TakeShareButton.cs` | Adds the *Take 1/N* button to the chest panel |
| `SplitMenu.cs` | The IMGUI number picker shared by both features |
| `InputHelper.cs` | Modifier key checks |

## Pull requests

- Keep PRs focused on one change.
- Test in game if you can, and say how you tested in the PR.
- Add a line to `CHANGELOG.md` under an `## Unreleased` heading.
- CI must build.

## Releasing (maintainers)

1. Bump `versionNumber` in `thunderstore.toml`, `<Version>` in the `.csproj`, and `PluginVersion` in `Plugin.cs`.
2. Move the "Unreleased" changelog entries under the new version.
3. Tag and push: `git tag -a v0.2.0 -m v0.2.0 && git push origin v0.2.0`.
   The Release workflow builds the zip and creates a GitHub **pre-release**. Nothing goes to Thunderstore yet.
4. Test the zip (r2modman: Settings > Import local mod).
5. On GitHub, edit the release, untick "Set as a pre-release" and save. The
   "Publish to Thunderstore" workflow then publishes that zip. It needs the
   `THUNDERSTORE_TOKEN` repository secret. You can also run that workflow by hand for a tag.
