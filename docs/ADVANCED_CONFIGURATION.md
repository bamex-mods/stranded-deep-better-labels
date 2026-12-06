# Advanced configuration

Better Labels works with its built-in catalog without editing any files. This guide is for players who want to customize the catalog or keep extra label associations between sessions.

## Configuration file

Close the game before editing `BepInEx/config/com.bamex.strandeddeep.betterlabels.cfg`. BepInEx generates this file when the plugin runs. Keep other settings intact.

| Section | Key | Default | Purpose |
|---|---|---|---|
| Activation | Enabled | true | Master enable; restart required |
| Activation | AutoArm | true | Enable editor when both local players are ready |
| Player 1 UI / Player 2 UI | KeyboardExpanded | false | Remember on-screen keyboard visibility independently |
| Player 1 UI / Player 2 UI | KeyboardLanguage | RU | RU, EN or DE; independent of game language |
| Persistence | WorldKey | empty | Optional unique key for the saved world |

## Keeping category and template associations

Normal object names are part of the game save. Save the game normally to preserve them. WorldKey is not required for naming, categories or Auto during play; it enables the separate persistent associations that Better Labels can reuse when suggesting names later.

1. Close the game and back up both the save and the mod configuration.
2. In the config, find the `[Persistence]` section and set `WorldKey = island_home_01` for a world you want to track. Use a unique key for each world (3–64 letters, digits, underscores or hyphens).
3. Launch the game and load only the corresponding world. Keep the same key on subsequent visits.
4. Before loading a different world, close the game and set that world's own key, or clear the setting if you do not need persistent associations.

Never share a key across different saves or unrelated worlds. It is manually assigned; the mod does not automatically detect which saved world the key belongs to. Blank or invalid keys disable persistent associations, not native names.

The extra records are kept in `BepInEx/config/StrandedDeepBetterLabels/Worlds/island_home_01.json` (with a `.bak` backup after replacement writes). Do not edit these records while the game is running. Existing names remain authoritative; a stored association is not reused as a matching rule when the crate's name no longer matches the recorded name.

**Important:** confirming a label can write its extra record immediately, separately from the native game Save. Exiting without saving the game does not undo that record write. Restoring an older save may leave mismatched records if its matching configuration is not restored too. Back up and restore both together. The game save and extra record are not one atomic transaction. If a record write fails, the native name may still have changed.

## Custom templates and categories

Optional file: `BepInEx/config/StrandedDeepBetterLabels/templates.json` (UTF-8 JSON).

The built-in catalog is always available. An external catalog can override entries by their IDs or add new entries. Missing or invalid JSON falls back to the built-in catalog. Close and restart the game after editing. Back up an existing custom catalog before making changes.

The following example uses a built-in cloth category and template ID, with actual supported game type symbols. It illustrates the accepted format and overrides these entries without replacing the entire catalog:

```json
{
  "Categories": [
    {"Id": "materials/textiles", "RU": "Ткань", "EN": "Cloth", "DE": "Stoff"}
  ],
  "Templates": [
    {
      "Id": "cloth_materials",
      "Category": "materials/textiles",
      "RU": "Ткань",
      "EN": "Cloth",
      "DE": "Stoff",
      "InteractiveTypes": ["CRAFTING_CLOTH"],
      "AttributeTypes": []
    }
  ]
}
```

Category IDs are slash-separated paths. Use stable IDs and unique entries within each collection. `RU`, `EN`, `DE` are display names. `InteractiveTypes` and `AttributeTypes` contain game enum names, not translated names. Both arrays may be supplied; use actual game identifiers when changing them. Do not insert a schema version or other unknown keys into this catalog. Keep proposed labels within the editor's length limit. A category/template is a naming aid, not a filter or a sorting rule.

## Removing the mod

Saved native names remain after removing the plugin. Retain the `.cfg` and the `StrandedDeepBetterLabels` configuration directory if you intend to reinstall.

[Back to the mod](../README.md)
