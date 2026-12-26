<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-TaxmanContracts/main/icon.png" alt="" width="160">
</p>

# Taxman Contracts

**Adds side jobs to every level: deliver a valuable without a scratch, keep quiet near a monster, bring everyone home. The Taxman pays cash.**

Every level, the Taxman hands your team a few optional **contracts**. Fulfil them and the bonus goes straight into the run's money. Fail them and you simply miss out on the bonus.

Works in solo and multiplayer. **Only the host needs the mod** for the contracts to work; players who also install it get the contract sheet on their map and the announcements.

## The contracts

By default, the Taxman draws 3 contracts each level out of 10 possible jobs, worth $2K to $10K each. One asks for a marked valuable without a scratch, another for 30 seconds of silence near a monster. Five of them only show up when the matching Sokenzane mod is installed.

<details>
<summary>The 11 contracts: objectives, failures and rewards</summary>

| Contract | Objective | Fails when | Default reward |
|---|---|---|---|
| **Intact Delivery** | Extract one marked valuable (it glows gold) without it losing a single dollar. | The marked valuable takes any damage or is destroyed. | $2K |
| **Radio Silence** | Stay silent on voice chat for 30 seconds while a monster is within 12 m of a living player. Talking near a monster resets the timer. Text-to-speech counts as talking. | Never fails, but the timer resets. Multiplayer only by default. | $2K |
| **All or Nothing** | Extract every valuable that was on the map when the level started. | A single valuable is broken or lost. | $5K |
| **The Hunter** | Extract the orb a monster drops when it dies. | The level ends without one. | $3K |
| **No Casualties** | Complete every extraction point without anyone dying. Paid the moment the last extraction point is done. | Any player dies, even if revived later. | $3K |
| **Cursed Cargo** | Extract a cursed valuable. Only drawn when [Cursed Valuables](https://thunderstore.io/c/repo/p/Sokenzane/CursedValuables/) is installed too, and the level has at least one cursed valuable. | Every cursed valuable is broken or lost before enough are extracted. | $4K |
| **Safe Breaker** | Crack a safe open. Only drawn when [Safe Cracking](https://thunderstore.io/c/repo/p/Sokenzane/SafeCracking/) is installed too, and the level has a safe. | The level ends before enough safes are cracked. | $4K |
| **Bait & Kill** | Kill a monster while it is lured by a bait robot, or in the few seconds after. Only drawn when [Monster Bait](https://thunderstore.io/c/repo/p/Sokenzane/MonsterBait/) is installed too, and the team owns a bait. | The level ends before the kill. | $5K |
| **Jackpot** | Land on **Resurrection** on a real [Death Lottery](https://thunderstore.io/c/repo/p/Sokenzane/DeathLottery/) spin. Offered only when the wheel is enabled, Resurrection is on it and a spin is available. | The level ends without that result. | $25K |
| **Good Dog** | Do every extraction and end with a very happy dog (food at 80 or more). Only offered when [Company Pet](https://thunderstore.io/c/repo/p/Sokenzane/CompanyPet/) is installed and the crew has a dog. | The dog breaks, or the truck leaves with a hungry dog. | $4K |
| **Vending Spree** | Buy three products as a team from the vending machines of the same level. Only offered when [Vending Machines](https://thunderstore.io/c/repo/p/Sokenzane/VendingMachines/) is enabled and the machines have enough products in stock. | The level ends before the team buys enough products. | $4K |

</details>

<details>
<summary>How contracts are drawn and paid</summary>

Paying with loot does not count as breaking or extracting it. All or Nothing adjusts its target. If you spend the marked valuable, Intact Delivery moves the mark to another undamaged valuable when one is available. You still need a real extraction to get paid.

By default, the Taxman draws 3 contracts each level. There are 11 possible jobs. Six of them come from other Sokenzane mods: a sheet holds one of those at most, in about half of the levels. **Jackpot** is the rare one, offered in 5% of the levels where it can be played. You can change all of this in the settings. **Jackpot** and **No Casualties** never appear together. Everyone needs Death Lottery to play the wheel. Test spins and direct effects do not count. Rewards grow by 10% for every level already cleared in the run. Contracts are not offered in the shop, the lobby, the arena or the tutorial.

</details>

## On screen

Hold up your **map (Tab)** to read the contract sheet: each job, its progress and its reward. Press **F8** to turn the sheet off or on.

<details>
<summary>The sheet, the announcements and the golden light</summary>

- Hold up your **map (Tab)** and a **contract sheet** slides in next to it: an old tax form from the Taxman listing each contract, its progress and its reward. Completed contracts get a green **PAID** stamp, failed ones are crossed out and stamped **VOID**, and the footer adds up what was paid and what is still on offer. The sheet stays out of the way the rest of the time.
- Prefer it always on screen? Set `ShowWith = Always`. Press **F8** to turn the sheet off or on. A short message confirms it, and the choice is kept for your next games.
- A **big announcement** pops up when the Taxman hands out the contracts and when one is completed or failed.
- The Intact Delivery target carries a **pulsing golden light**, and the sheet tells you how far away it is.
- Aim at that valuable or hold it, and a **small yellow form** appears under the crosshair with its name. A twin of the same object shows nothing: only the marked one counts. Each player needs the mod to see it.

</details>

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager): it also installs BepInEx. By hand, copy `TaxmanContracts.dll` into `BepInEx/plugins/`.

## Configuration

All settings live in `BepInEx/config/Sokenzane.TaxmanContracts.cfg`. With [REPOConfig](https://thunderstore.io/c/repo/p/nickklmao/REPOConfig/) installed you can change them from the in-game menu.

Contract rules (which contracts, how many, rewards, timers) are read **from the host**. HUD settings are personal.

<details>
<summary>All settings</summary>

| Section | Setting | Default | What it does |
|---|---|---|---|
| General | `Enabled` | `true` | Turns contracts on or off. |
| General | `ContractsPerLevel` | `3` | Contracts offered per level (1 to 9). |
| General | `RewardBonusPerLevelPercent` | `10` | Reward increase per level already cleared. |
| General | `MaxModContracts` | `1` | Most contracts from other Sokenzane mods on one sheet, Jackpot included (0 to 5). |
| General | `ModContractChancePercent` | `50` | Chance of a contract from another mod, rolled once for each one allowed. |
| Each contract | `Enabled` | `true` | Removes the contract from the draw. |
| Each contract | `RewardK` | 2 to 5 | Reward in thousands of dollars. Jackpot uses `JackpotRewardK`. |
| Intact Delivery | `ShowHalo` | `true` | Golden light on the target. |
| Intact Delivery | `ShowSymbol` | `true` | Symbol and name under the crosshair when you aim at the target or hold it. |
| Radio Silence | `SilenceSeconds` | `30` | Silence needed near monsters. |
| Radio Silence | `DangerRadius` | `12` | Distance in meters at which a monster counts as close. |
| Radio Silence | `MultiplayerOnly` | `true` | Skips this contract in solo. |
| All or Nothing | `RequiredPercent` | `100` | Lower it to allow a few losses. |
| The Hunter | `OrbsRequired` | `1` | Monster orbs needed. |
| Cursed Cargo | `CursedRequired` | `1` | Cursed valuables needed (never more than the map holds). |
| Safe Breaker | `SafesRequired` | `1` | Safes to crack (never more than the level holds). |
| Jackpot (13) | `ChancePercent` | `5` | Chance of Jackpot in a level where it can be played. |
| Jackpot (13) | `Enabled`, `JackpotRewardK` | `true`, `25` | Pay once when a real spin lands on Resurrection, even if the player already came back. |
| Vending Spree | `PurchasesRequired` | `3` | Products the team must buy. The contract needs at least this much stock at the draw. |
| Bait & Kill | `KillsRequired` | `1` | Lured monsters to kill. |
| Bait & Kill | `OnlyIfTeamOwnsBait` | `true` | Only offer it when the team has a bait robot to use. |
| HUD | `ShowWith` | `Map` | `Map`: the sheet only shows while the map is open. `Always`: it stays on screen. |
| HUD | `Visible`, `ToggleKey` | `true`, `F8` | Turns the sheet on or off. |
| HUD | `SheetAnchorX`, `SheetAnchorY`, `Scale` | `0.985`, `0.02`, `1` | Where and how big the sheet is (top right corner by default, clear of the upgrade list and the LEVEL number). |
| HUD | `Announcements` | `true` | Big on-screen messages. |
| Developer | `DevMenuEnabled` | `false` | Enables the dev / test menu (see below). |
| Developer | `DevMenuKey` | `F6` | Opens or closes the dev menu. |

Keys are picked from a list (F1-F12, Insert, Home, numpad...), so REPOConfig shows them as a selector. The sheet key (`ToggleKey`, F8) and the dev menu key are separate.

</details>

<details>
<summary>Language: English and French</summary>

The mod's texts come in English and French. Set `Language` in the "1. General" section of the config (or in REPOConfig): `Auto`, the default, follows the game's own language setting; `English` and `French` force one. It only changes your screen, so each player can pick their own, and it applies right away. In French, the option names in REPOConfig and the descriptions in the config file (what r2modman shows) are translated too; the keys in the file stay the same, so your settings carry over.

</details>

<details>
<summary>Developer / test menu (off by default)</summary>

For mod testers and server hosts who want to try every contract quickly. It is **off by default**: set `DevMenuEnabled = true` in the `8. Developer` section of the config (or in REPOConfig).

Then, as the host, in a level:

- **F6** opens or closes the menu (key configurable with `DevMenuKey`). With the optional [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) 1.8.0 or later, the same commands are in its **F9** menu, next to those of the other Sokenzane mods.
- **Left / Right** chooses a contract (Cursed Cargo included), **Up / Down** chooses an action, **Enter** runs it.

| Action | Effect |
|---|---|
| Complete | Completes the contract and pays its reward, as if the team had done it. |
| Fail | Fails the contract. |
| Give again from scratch | Resets the contract to active with fresh progress, or adds it if it was not drawn this level. Intact Delivery marks a new undamaged valuable. |
| Redraw this level's contracts | Throws away this level's contracts and draws new ones. |
| Redraw with every available contract | Same, with every contract that can be drawn at once. |

The menu also shows live debug info: valuables tracked, extracted, lost and in the extractor, monster orbs extracted, cursed valuables left and extracted, the marked valuable's value, whether a monster is close and someone is talking, the silence timer, machines, remaining stock, purchases, spins left, jackpots, wheel eligibility and players alive or dead. Every action is written to `BepInEx/LogOutput.log` with a `[Dev]` tag.

Clients see the menu too, but only the host can use it. The menu is driven by the keyboard so it never takes the mouse away from the game.

</details>

## Compatibility

Taxman Contracts only **reads** the game: it adds no items, no enemies and no levels, and none of its patches can block another mod.

<details>
<summary>Mods reviewed one by one</summary>

Reviewed against the code of these mods, with the fixes needed already in place:

- **REPOLib, MenuLib, REPOConfig**: compatible, no dependency. REPOConfig shows all the settings in game.
- **LateJoinNow**: late joiners receive the contract sheet within 2 seconds, and a player who joins as a dead head does not fail No Casualties.
- **Shop Items Spawn in Level**: compatible. A valuable only counts as extracted once the extractor has really consumed it.
- **Return to Lobby**: leaving a level this way before every extraction point is done is not a clear, so No Casualties is not paid.
- **NajRoles**: valuables stored as cargo are not counted as lost.
- **MapVote, MapVotePlusPlus, RetrievePlayerUpgrades, RobeStalker, EmberWords, BoobeesValuables**: no shared hooks, and their network event codes do not collide with this mod's.

Expected to work, by design, but not reviewed one by one:

- **More players mods** (MorePlayers, MorePlayersSimple...): every player in the lobby is handled.
- **Custom valuables and levels** (Wesley's, LethalCompanyValuables, custom levels...): custom valuables count like vanilla ones.
- **Other extraction mods** (ExtractionPointConfirmButton, ZeroGravityExtraction...): the mod only watches what the extractor consumes.

Networking uses its own Photon event (code 156) with a tagged payload, so a collision with another mod would be ignored rather than crash.

</details>

<details>
<summary>Known limits</summary>

- Players without the mod do not see the contract sheet, but they still earn the rewards.
- If the host leaves mid-level, that level's contracts are lost (the game ends the session anyway).

</details>

## Feedback

Found a bug or have an idea for a new contract? Contact Sokenzane, and attach your `BepInEx/LogOutput.log` if something broke.

## AI disclosure

This mod was made with the help of generative AI. The code, the icon and this README were made with **Claude**, Anthropic's AI model, following Sokenzane's ideas and direction. The Vending Spree and Jackpot integrations and their texts were made with OpenAI GPT-6.3 Astra. Sokenzane designed the mod and decides what goes into each release.

## Source and license

Download on Thunderstore: https://thunderstore.io/c/repo/p/Sokenzane/TaxmanContracts/

Source code: https://github.com/Sokenzane/REPO-TaxmanContracts

Released under the MIT License (see LICENSE).
