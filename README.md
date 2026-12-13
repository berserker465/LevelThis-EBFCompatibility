# Level This! - EBF Compatibility Patch

A standalone compatibility patch for RimWorld 1.7 that fixes incorrect body-part HP when **Level This! (Continued)** and **Elite Bionics Framework** are used together.

## What it fixes

When the two mods are enabled together, a bionic body part can display less current HP than its maximum even when it has no remaining injuries. This occurs because Level This! calculates current body-part health without using EBF's adjusted maximum HP.

This patch redirects that maximum-HP lookup to EBF's public API. The original health levelling, damage and injury calculations remain unchanged.

Neither required mod is bundled or modified.

## Configurable XP Ceiling

An optional maximum XP requirement per level can be configured through the compatibility patch's own mod settings.

- Applies to both Simple and Compound Levelling.
- Uses an absolute ceiling regardless of species or base health scale.
- Does not affect HP growth.
- Set to 0 to disable the ceiling and retain the original behaviour.

## Requirements

- RimWorld 1.7
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
- [Elite Bionics Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=1665403571)
- [Level This! (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=3443626025)

The patch targets Level This! (Continued) v1.0.4 and EBF v6.0.12. Other versions of Level This! and RimWorld versions earlier than 1.7 are not currently supported.

## Installation

1. Install the three required mods.
2. Place the compiled compatibility mod folder in RimWorld's `Mods` directory.
3. Enable **Level This! - EBF Compatibility Patch** below all three dependencies.
4. Restart RimWorld.

If you previously modified Level This! to fix this issue, restore the original mod before enabling this patch.

## How to compile

### Prerequisites

- .NET 10 SDK
- RimWorld 1.7 installed locally
- Harmony for RimWorld 1.7 installed locally

Open PowerShell in the repository's `Source` directory and run:

```powershell
dotnet build -c Release
```

The project defaults to the standard Steam installation paths on Windows. If your installation uses different paths, set the following environment variables before building:

```powershell
$env:LT_RIMWORLD = "C:\Path\To\RimWorld"
$env:LT_HARMONY = "C:\Path\To\0Harmony.dll"
```

The compiled assembly will be generated at:

```text
1.7/Assemblies/LevelThisEbfCompatibility.dll
```

The build references the locally installed game and Harmony assemblies without copying them into the mod.

## Troubleshooting

The RimWorld 1.7 log is located at:

```text
%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Logs\Player.log
```

After launching the game, you can check the patch log with PowerShell:

```powershell
Select-String -LiteralPath "$env:USERPROFILE\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Logs\Player.log" -Pattern "\[Level This! EBF Compatibility\]"
```

Successful initialization:

```text
[Level This! EBF Compatibility] EBF integration enabled.
```

If the patch reports a warning instead, verify that the required mods are enabled and that Level This! has not been manually modified.

## Credits

- Jdalt40 — original [Level This!](https://steamcommunity.com/sharedfiles/filedetails/?id=1703452618)
- [♫LP](https://steamcommunity.com/sharedfiles/filedetails/?id=2574042900), [garfu](https://steamcommunity.com/sharedfiles/filedetails/?id=2913407722), [Zaljerem](https://steamcommunity.com/sharedfiles/filedetails/?id=3263017689) and the [current maintainer](https://steamcommunity.com/sharedfiles/filedetails/?id=3443626025) — continued versions
- Vectorial1024 — Elite Bionics Framework
- berserker465 — standalone compatibility patch

This is an independent compatibility mod and is not affiliated with the authors of the required mods.

## License

The compatibility patch is licensed under the [MIT License](LICENSE). The license applies only to this project's own code and files, not to the required mods or game.

## AI Disclosure

This mod was developed with the assistance of ChatGPT, which contributed to troubleshooting, implementation and documentation.

The patch was compiled and tested by the maintainer in RimWorld 1.7.
