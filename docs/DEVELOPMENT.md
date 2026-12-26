# Development notes

## Layout

```
TaxmanContracts/
├── src/                 C# sources (BepInEx 5 plugin, netstandard2.1)
│   ├── Plugin.cs        Entry point, creates the persistent runtime object
│   ├── ModConfig.cs     All BepInEx config entries
│   ├── Contract.cs      Contract model and English texts
│   ├── ContractManager.cs  Host rules, rewards, client view, announcements
│   ├── Net.cs           Photon custom event (host -> clients snapshot)
│   ├── Patches.cs       Harmony prefixes (read-only hooks)
│   ├── ContractHud.cs   IMGUI contract sheet, shown while MapToolController.instance.Active
│   ├── DevMenu.cs       Keyboard-driven dev / test menu (host only, off by default)
│   ├── ContractIcon.cs  The form symbol of the marked valuable (crosshair and sheet)
│   └── TargetHalo.cs    Golden light on the Intact Delivery target
├── scripts/             build.ps1 (build + install to r2modman), package.ps1 (Thunderstore zip)
├── assets/icon.png      256x256 Thunderstore icon
├── manifest.json        Thunderstore manifest
├── README.md            Thunderstore page
└── CHANGELOG.md
```

## Building

Requires the .NET SDK (6.0 or newer). From PowerShell, in the project folder:

```powershell
.\scripts\build.ps1                 # builds and copies the DLL into the "Taxman Dev" r2modman profile
.\scripts\build.ps1 -Profile "Mod Asghans"   # or into another profile
.\scripts\package.ps1               # builds and writes dist\TaxmanContracts-<version>.zip
```

The project references the game DLLs in `H:\Games\Steam\steamapps\common\REPO\REPO_Data\Managed` and BepInEx from the
`Taxman Dev` r2modman profile. Override with `-p:REPOManagedDir=...` and `-p:BepInExCoreDir=...` when calling `dotnet build`.

`Krafs.Publicizer` (NuGet) gives compile-time access to the game's internal fields; no game file is modified or shipped.

## How it works

- **Host only decides.** `ContractManager` runs the rules on the host (or in solo). When a level is generated it waits ~4 s
  so every valuable has its price, snapshots the valuables on the map, draws N contracts and picks the Intact Delivery target
  among the more valuable half.
- **Draw.** `ContractDraw` rolls Jackpot first (`ChancePercent`), then each remaining mod place (`MaxModContracts`,
  `ModContractChancePercent`), and fills the sheet with the standard contracts. The test menu's full redraw skips the rolls.
- **Extraction tracking.** A prefix on `ExtractionPoint.DestroyAllPhysObjectsInHaulList` (and `DestroyTheFirstPhysObjectsInHaulList`)
  records what the extractor is about to consume. An object only counts as extracted once it is actually destroyed, so a mod that
  cancels the extraction does not create false successes. A tracked valuable that disappears without being extracted is "lost".
- **Deaths.** `PlayerAvatar.deadSet` is polled 5 times per second; only a player first seen alive can fail No Casualties.
- **Radio Silence.** Uses `PlayerVoiceChat.isTalking` (synced by the game for every player) and the distance from living
  players to spawned enemies (`EnemyDirector.enemiesSpawned`).
- **No Casualties.** Completed (and paid) as soon as `RoundDirector.allExtractionPointsCompleted` is true with nobody dead,
  so players see the check while still in the level.
- **Level end.** A prefix on `RunManager.ChangeLevel` settles what is left: active contracts fail, except No Casualties on a
  real clear (normal change, all extractions completed) as a fallback.
- **Rewards.** `SemiFunc.StatSetRunCurrency`, which the game already syncs to every client.
- **Sync.** The host sends a full snapshot (Photon event 156, payload tagged `"TXC"` + protocol version) on every change and every
  2 seconds, which also covers late joiners. Clients only accept it from the master client.
- **Safety.** Every hook is wrapped in try/catch and patched individually; a renamed game method disables only that hook and logs a warning.

## Dev menu

Enable it with `DevMenuEnabled = true` (section `8. Developer`); it is already enabled in the `Taxman Dev` r2modman profile.
F6 opens it (F9 = Dev Hub); Left/Right picks a contract, Up/Down an action, Enter runs it. Actions call the `Dev*` methods of
`ContractManager`, which go through the normal `Complete`/`Fail`/`Publish` paths, so rewards, announcements and client
sync behave exactly as in a real game. "Give again" stores per-contract baselines (`BaseCount`, `BaseLost`, `Pool`,
host only, never synced) so counters restart from the moment the contract is given.

Quick test loop: enter a level, F6, "Redraw with every available contract", then hold Tab and complete or fail each one while watching the sheet,
the banners and the money.

## Testing checklist

Solo:
1. Start a run, enter a level: the "THE TAXMAN HAS N CONTRACTS" banner appears. Hold Tab: the contract sheet slides in on the left, and slides out when the map is put away.
2. F8 turns the sheet off and on; with `ShowWith = Always` it stays visible without the map.
3. Intact Delivery: drop the glowing item once, the contract fails. On another level, extract it clean, the money goes up.
4. All or Nothing: break any valuable, the contract fails.
5. The Hunter: kill a monster, extract its orb.
6. No Casualties: finish the last extraction point without dying, the check and the reward appear right away.

Multiplayer (host with the mod, one friend with it, one without):
1. Both modded players see the same sheet; the unmodded friend plays normally.
2. Radio Silence: stand near a monster without talking, the timer climbs; say something, it resets.
3. A player dies: No Casualties fails for everybody.
4. Late join (with a late join mod): the newcomer gets the sheet within 2 seconds.

Logs: `BepInEx/LogOutput.log` in the profile folder; every contract start, completion and failure is logged.

## Dev Hub

`src/DevHubEntry.cs` is the public static class the optional Sokenzane Dev Hub looks for (by name, through reflection). Keep its property names (`Title`, `Key`, `Enabled`, `Open`). `DevMenu.Instance` / `DevMenu.IsOpen` back it. Keys come from `src/KeyChoices.cs` (`AcceptableValueList<string>`, a selector in REPOConfig).

## Cursed Valuables link

`src/CursedLink.cs` finds `CursedValuables.CursedApi` through `Chainloader.PluginInfos["Sokenzane.CursedValuables"]` and binds `IsEnabled`, `CursedCount`, `IsCursed(GameObject)` as delegates. Without it, `CursedCargo` (ContractType 5) is never drawn. At level start the host waits up to 12 s for the curses to be rolled (`CursedCount() >= 0`). A valuable counts when it is cursed at the moment it enters the extractor haul. The contract fails after `done + cursed left < goal` holds for 1.5 s.
