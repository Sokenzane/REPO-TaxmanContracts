# Changelog

[1.10.3](#1103---2026-12-26) · [1.10.2](#1102---2026-12-25) · [1.10.1](#1101---2026-12-25) · [1.10.0](#1100---2026-12-24) · [1.9.1](#191---2026-12-24) · [1.9.0](#190---2026-12-23) · [1.8.0](#180---2026-12-22) · [1.7.1](#171---2026-12-22) · [1.7.0](#170---2026-12-22) · [1.6.0](#160---2026-12-21) · [1.5.0](#150---2026-12-21) · [1.4.0](#140---2026-12-20) · [1.3.2](#132---2026-12-18) · [1.3.1](#131---2026-12-16) · [1.3.0](#130---2026-12-15) · [1.2.0](#120---2026-12-15) · [1.1.0](#110---2026-12-15) · [1.0.0](#100---2026-12-15)

All notable changes to this mod are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the mod uses [Semantic Versioning](https://semver.org/).

## [1.10.3] - 2026-12-26

### Added
- Intact Delivery: aim at the marked valuable or hold it, and a small yellow form appears under the crosshair with its name. The same symbol is next to the contract on the sheet. Turn it off with `ShowSymbol`.

### Changed
- Radio Silence asks for 30 seconds of silence instead of 60. If you had set another number, it is kept. The setting is now called `SilenceSeconds`.
- Vending Spree says where to buy: "Buy from the level's vending machines" instead of "Buy products".

## [1.10.2] - 2026-12-25

### Changed
- With [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) 1.8.0, the test commands are lines of its **F9** menu. Without it, the mod's own test menu works as before.

## [1.10.1] - 2026-12-25

### Changed
- New first line and introduction on the mod page. The mod itself is the same as 1.10.0.

## [1.10.0] - 2026-12-24

### Added
- Good Dog, a contract for [Company Pet](https://thunderstore.io/c/repo/p/Sokenzane/CompanyPet/): finish the level with a very happy dog and get $4K. It is only offered when the crew has a dog. It is paid once every extraction point is done, so you can still feed the dog at the last minute. It fails if the dog breaks.

## [1.9.1] - 2026-12-24

### Changed
- The message shown when you hide or show the contract sheet uses the game's own font, without the paper slip. The sheet itself has not changed.

## [1.9.0] - 2026-12-23

### Added
- `MaxModContracts` (1) and `ModContractChancePercent` (50) in "1. General" control how often contracts from the other Sokenzane mods show up. `ChancePercent` (5) in "13. Jackpot" does the same for Jackpot.

### Changed
- A level now offers one contract from another Sokenzane mod at most, and only about every other level. With all the mods installed, nearly every level had one and some had three.
- Jackpot is much rarer, 5% of the levels where it can be played, and pays $25K instead of $10K. The setting is now called `JackpotRewardK`. If you had changed the old reward, your value is kept.
- If you turned off all the standard contracts, raise both general settings to keep getting contracts every level.

## [1.8.0] - 2026-12-22

### Added
- Jackpot pays $10K by default when a Death Lottery spin lands on Resurrection. The wheel must be enabled with a Resurrection wedge and a spin left at the draw. Test spins do not count.
- Jackpot and No Casualties never share a sheet. The test menu shows spins left, jackpots and eligibility. Section 13 controls the offer and reward.
- F8 now shows a short message saying whether the contract sheet is hidden or shown, and which key brings it back.

## [1.7.1] - 2026-12-22

### Added
- The test menu lists the last commands used, across all the Sokenzane test menus.

### Changed
- The test menu has the same look as the other Sokenzane mods: same place, same layout, only the accent colour changes. Values and ON / OFF states line up on the right, and the panel scales with the screen height.

## [1.7.0] - 2026-12-22

### Added
- **Vending Spree** pays $4K for buying three products as a team in one level. The draw requires [Vending Machines](https://thunderstore.io/c/repo/p/Sokenzane/VendingMachines/) and sufficient stock. Configure Enabled, RewardK and PurchasesRequired in “12. Vending Spree”.
- Added English and French progress, stock and purchase counts in the test menu. ContractsPerLevel now goes up to 9.

### Changed
- Spending a valuable at a vending machine no longer counts as losing it. All or Nothing adjusts the number required, and Intact Delivery marks another undamaged valuable if possible.

## [1.6.0] - 2026-12-21

### Added
- French translation. New `Language` setting (Auto, English, French) in "1. General": Auto follows the game's language. Local to each player and applied right away.
- In French, the option names in REPOConfig and the option descriptions in the config file are translated too.
- **Bait & Kill** contract: kill a monster while it is lured by a bait robot, or in the few seconds after. Only drawn when the [Monster Bait](https://thunderstore.io/c/repo/p/Sokenzane/MonsterBait/) mod is installed and the team owns a bait. Settings in "11. Bait & Kill" (Enabled, RewardK 5, KillsRequired 1, OnlyIfTeamOwnsBait).
- `ContractsPerLevel` now goes up to 8.

## [1.5.0] - 2026-12-21

### Added
- **Safe Breaker** contract: crack a safe open. Only drawn when the [Safe Cracking](https://thunderstore.io/c/repo/p/Sokenzane/SafeCracking/) mod is installed and the level has a safe. Settings in "10. Safe Breaker" (Enabled, RewardK 4, SafesRequired 1).
- `ContractsPerLevel` now goes up to 7.

## [1.4.0] - 2026-12-20

### Changed
- The contract sheet now sits in the **top right corner** while you hold the map. On the left it covered the game's upgrade list. It shrinks a little when there are many contracts so it stays above the LEVEL number.
- The position settings are renamed `SheetAnchorX` / `SheetAnchorY` so everyone gets the new spot. The old `SheetPositionX` / `SheetPositionY` values are no longer read.

## [1.3.2] - 2026-12-18

### Fixed
- **No Casualties** is now completed as soon as the last extraction point is done with nobody dead: the green check, the "contract complete" banner and the money show up right away. It used to be settled only when the truck left, while the level was unloading, so nobody saw it succeed.

## [1.3.1] - 2026-12-16

### Changed
- New icon, in the shared look of the Sokenzane mods (3D render on a hazard-striped plinth, with the (S) stamp).
- The README links to the [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/), now released (it was called Dev Hub).

No gameplay change.

## [1.3.0] - 2026-12-15

### Notes

- AI disclosure added to the README and to the assembly metadata, as Thunderstore asks. The README no longer links to Dev Hub, which is not released yet.

### Changed
- The contract board is now a **contract sheet** shown only while you hold the map open (Tab). It slides in on the left of the screen, styled as an old stamped tax form: ledger lines, check boxes, green **PAID** stamps on completed contracts, crossed-out **VOID** contracts, and a footer with the money paid and still on offer.
- New `ShowWith` setting (`Map` by default, `Always` to keep the sheet on screen like before). `Visible` and the **F8** `ToggleKey` still turn the sheet on or off.
- The sheet position uses new settings `SheetPositionX` / `SheetPositionY` (left middle by default). The old `PositionX` / `PositionY` values are no longer read.

## [1.2.0] - 2026-12-15

### Added
- **Cursed Cargo** contract: extract a cursed valuable. Only drawn when the Cursed Valuables mod is installed and turned on, and the level has a cursed valuable (soft dependency: nothing changes without it). New `9. Cursed Cargo` config section (`Enabled`, `RewardK` 4, `CursedRequired` 1).
- Dev menu listed in the optional Sokenzane Dev Hub (public `DevHubEntry` class).

### Changed
- Dev menu key is now **F6** by default (F9 belongs to the Dev Hub). Keys (`DevMenuKey`, board `ToggleKey`) are picked from a list, shown as a selector in REPOConfig.
- `ContractsPerLevel` goes up to 6. The dev menu's "Redraw with all five" becomes "Redraw with every available contract".

## [1.1.0] - 2026-12-15

### Added
- Developer / test menu (off by default, host only, F9): complete, fail, reset or add any contract, redraw the level's contracts or draw all five, with live debug info.
- `8. Developer` config section with `DevMenuEnabled` and `DevMenuKey`.

### Changed
- The mod is now signed by its author, Sokenzane: plugin GUID `Sokenzane.TaxmanContracts`, Thunderstore package `Sokenzane-TaxmanContracts`. The settings file becomes `BepInEx/config/Sokenzane.TaxmanContracts.cfg`; settings saved under the old `asghans.TaxmanContracts.cfg` name are not read anymore.
- A contract given again mid-level only counts what happens from then on (extracted valuables, lost valuables, monster orbs, deaths).
- The Intact Delivery target is always picked among undamaged valuables.

## [1.0.0] - 2026-12-15

### Added
- Five contracts offered by the Taxman at the start of each level: Intact Delivery, Radio Silence, All or Nothing, The Hunter and No Casualties.
- Cash rewards paid into the run's money as soon as a contract is completed, scaling with the number of levels cleared.
- On-screen contract board with progress and rewards, toggled with F8.
- Big announcements when contracts are handed out, completed or failed.
- Golden light on the Intact Delivery target, with its distance on the board.
- Host-authoritative multiplayer sync through a Photon event; only the host needs the mod.
- Configuration for every contract, reward and HUD option, editable in game with REPOConfig.
