![Better Labels](media/better-labels-banner.jpg)

# Stranded Deep Better Labels

**Name it. Find it.**

Give every crate a purpose. Better Labels improves the original Label Maker, making it easier to organize supplies on your island or raft. Name objects yourself, choose from ready-made categories or let the mod suggest a name based on what is inside a wooden crate.

Designed for two players sharing one PC, it lets both survivors organize their base without interrupting each other's game.

## Features

### Improved Label Maker

- A dedicated editing interface with manual text entry.
- Physical keyboard support and a controller-friendly on-screen keyboard.
- English, Russian and German keyboard layouts, selected independently by each player. The editor follows the game's language for EN/RU/DE and uses English for other explicitly selected languages.
- Manual naming for supported objects that can be renamed in the original game.

### Smart storage organization

- Ready-made categories and subcategories for materials, food, tools, weapons, medicine, equipment and more.
- Reusable label templates and content-based naming suggestions for supported wooden crates.
- Press **Auto** to get a suggestion. Choose a name and confirm it; mixed contents can offer several choices. If contents cannot be read, use a category or type a name yourself.
- Crates are never renamed automatically in the background. The mod does not sort, move or restrict items, change capacity or increase stack sizes.

### Independent split-screen editors

- Both players can edit different objects at the same time.
- Each player has their own editor and keyboard preferences.
- Game controls are suspended for the player editing a label, while the other can keep playing. The shared physical keyboard serves one editor at a time; both players can use their own controllers.
- Normal gameplay controls resume when the editor closes.

## Requirements and installation

**[BepInEx 5 (Windows x64)](https://github.com/BepInEx/BepInEx/releases) is required.** Install a 5.x build compatible with the game, not BepInEx 6.

1. Close the game and back up your saves and mod settings.
2. Install BepInEx if needed. Start the game once to initialize it, then close the game.
3. Download `StrandedDeepBetterLabels-1.0.2.zip` from [Releases](https://github.com/bamex-mods/stranded-deep-better-labels/releases). Use the install ZIP, not the automatically generated source archive.
4. Extract the archive into the game directory, merging the included `BepInEx` folder. The plugin should be at `BepInEx/plugins/StrandedDeepBetterLabels/StrandedDeepBetterLabels.dll`.
5. Launch the game normally through Steam.

Already installed? Close the game, back up your configuration and replace the old Better Labels plugin with the new one. Keep only one copy of the plugin installed.

## How to use

Start or load a two-player local split-screen game. Equip the original Label Maker, aim at a renameable object and use the normal rename action. Type a name, open the on-screen keyboard or (on supported crates) choose **Categories** or **Auto**. Confirm to apply the name or cancel to leave it unchanged. Names can contain up to 20 UTF-16 code units (20 ordinary Latin or Cyrillic letters). Save the game normally to keep the names.

## Settings and saved labels

[Stranded Deep Mod Settings](https://www.nexusmods.com/strandeddeep/mods/293) is optional. It adds a Better Labels on/off switch to the in-game Mods settings menu; restart the game after changing it. The editor works without this additional mod.

Object names are saved by the game. Built-in categories and naming suggestions do not require extra setup. If you also want the mod to remember category/template associations between sessions, configure the optional per-world setting described in [Advanced configuration](docs/ADVANCED_CONFIGURATION.md). Back up your game and mod settings together.

## Compatibility

- Windows PC / Steam; developed against Stranded Deep 1.0.38.
- The enhanced editor is currently available **only in two-player local split-screen**. Single-player mode retains the original Label Maker behavior. Online multiplayer has not been tested.
- DualShock 4 and XInput controllers have been tested.
- Auto and categories are limited to supported ordinary wooden crates; other supported renameable objects use manual naming. Some crate placements or contents may not support Auto.
- Other mods that read controller buttons directly may still react while the editor is open. If using Split Map or another controller-based overlay, check that its release explicitly supports Better Labels input ownership. No additional map mod is required.

## Uninstalling

Close the game and remove only `BepInEx/plugins/StrandedDeepBetterLabels/`. Names already saved by the game remain in the save. Keep the mod configuration if you plan to reinstall.

## About BamEx Mods

Part of the BamEx Mods collection for Stranded Deep, focused on exploration, survival, immersion and quality-of-life improvements while preserving the original gameplay experience.

Developed with AI-assisted programming under the author's direction. Promotional artwork is AI-generated. Unofficial community mod; not affiliated with Beam Team Games.

[Russian / Русский](README_RU.md) · [Advanced configuration](docs/ADVANCED_CONFIGURATION.md) · [Source build](BUILD.md) · [Developer API](docs/API.md) · [Report an issue](https://github.com/bamex-mods/stranded-deep-better-labels/issues)
