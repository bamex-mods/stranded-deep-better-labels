![Better Labels](media/better-labels-banner.jpg)

# Stranded Deep Better Labels

A standalone Label Maker overhaul designed for two-player local split-screen on Windows PC. Organize a shared island or raft base without changing how storage works.

## Features

- Separate label editors and controller input for both local players. Either player can continue playing while the other edits a label.
- Manual names with a physical keyboard (one owner at a time) or an on-screen keyboard with English, Russian and German layouts.
- Category and template-based labels for supported ordinary wooden crates.
- Auto suggests names from readable crate contents; you choose and confirm the name. It does not continuously rename crates or move items.
- Uses the game's native rename action. No changes to slot counts, stack sizes, loot or physical storage.
- Optional integration with Stranded Deep Mod Settings. An optional input-capture API is available for other mods.

## Requirements and scope

- Windows PC, Steam edition of Stranded Deep, with a working BepInEx 5 installation and its Harmony runtime.
- Designed and field-tested for **two local players on one PC**. The custom editor activates only in this mode after both players are ready; other modes retain native behavior. Online multiplayer has not been validated.
- Tested against the Stranded Deep 1.0.38-era Windows assemblies; other game builds are not guaranteed compatible.
- Do not load legacy BetterStoragePreview (the historical combined Better Storage/Label Maker plugin) or another copy of Better Labels alongside this mod. Back up your game and remove the old plugin from the scanned plugin tree first. If you have used expanded storage, review its migration/rollback separately before saving. This mod does not repair or migrate expanded storage.
- Mods that read controller hardware directly can bypass native action blocking. Split Map B518-IC01 was tested with this version; older public Split Map releases may still react while a label editor is open. No Split Map DLL is included.

## Installation

1. Close the game. Back up your save profile and mod configuration.
2. Install BepInEx 5 separately if necessary. Do not overwrite its core files with unrelated mods.
3. Download `StrandedDeepBetterLabels-1.0.1.zip` from Releases (or the matching Nexus file).
4. Copy the included `BepInEx` folder into the Stranded Deep game folder, merging folders. The DLL belongs at `BepInEx/plugins/StrandedDeepBetterLabels/StrandedDeepBetterLabels.dll`.
5. Start the game, load a local two-player co-op world, equip the native Label Maker and use its normal rename action. Confirm a name to commit it, or cancel to leave it unchanged. Save the game normally to preserve native names.

## Auto and categories

Auto and categories are limited to positively identified ordinary native wooden crates. If a target is another supported native renameable object, manual naming is available. If contents cannot be safely read, Auto does not guess. Not every crate hierarchy, modded container or lazy-loaded state has been field-tested.

## Configuration and persistence

Configuration is generated at `BepInEx/config/com.bamex.strandeddeep.betterlabels.cfg`. The default editor is enabled. Restart the game after changing the master enable setting. UI language follows the game where supported; keyboard layout is independent per player.

Native labels are stored by the game. Optional semantic metadata (category/template bindings) is separate. To persist it, close the game and set `[Persistence] WorldKey` to a unique, stable key for the specific saved world (3–64 letters, digits, underscores or hyphens). Leave it blank if you do not need durable bindings. Do not reuse the same key across different worlds; change it before loading a different world and restart. Metadata lives under `BepInEx/config/StrandedDeepBetterLabels/Worlds/`. A custom `templates.json` may be placed under `BepInEx/config/StrandedDeepBetterLabels/` if you have a compatible schema-v1 template catalog; no personal templates are distributed.

Semantic metadata is written separately from the native game save; cancelling/exiting without saving the game does not roll back a confirmed metadata write. Back up matching native save and config together. Native names remain authoritative. This is not a storage expansion or a save manager.

## Uninstall

Close the game and remove only `BepInEx/plugins/StrandedDeepBetterLabels/`. Preserve the configuration and WorldKey sidecars if you may reinstall. Native names already saved by the game remain ordinary game data. Do not reinstall the historical combined storage plugin as a rollback without reviewing storage safety.

## Developer notes

See `BUILD.md` for a standalone source build and `docs/API.md` for optional input integration. The release binary is the field-tested installed artifact, not a new rebuild. AI-generated code was developed under human direction with automated checks and local gameplay testing.

Unofficial community mod; not affiliated with Beam Team Games.
