# Madlu Relic (Blade & Sorcery: Nomad) — v0.1.0 first pass

One weapon, five forms: Hilt (Lightning) → Sword (Fire) → Staff (Gravity) → Spear (Shadow) → Trident (Water/Storm) → Hilt.
Starts as Hilt. Press A (X on the left controller) while holding to cycle through unlocked forms; locked forms are skipped.
Rest the relic inside the Obelisk (not held, ~1.2 s) to unlock the next form (Sword, Staff, Spear, Trident in order).
Unlocks are saved per character in `<persistentDataPath>/MadluRelic/unlocks_<character>.txt`.

## IMPORTANT: untested
This was written without the game DLLs or a compiler, so it has never been built or run.
Expect to fix compile errors and a few API names. Unverified game calls are done through
reflection (so they fail quietly rather than break the build), but the build itself may still
need small fixes. Check the log for lines starting `[MADLU]`.

## Build
1. Copy ThunderRoad.dll and UnityEngine*.dll (incl. ParticleSystemModule) into `references/`.
2. `dotnet build src/MadluRelic.csproj -c Release` -> `MadluRelic.dll`.
3. Install folder `MadluRelic/` containing: `MadluRelic.dll`, `manifest.json`, `Items/Item_MadluRelic.json`.

## Must do before it spawns
- `Items/Item_MadluRelic.json` -> set `prefabAddress` to the address of a vanilla sword prefab
  (copy it from a vanilla sword's item JSON). The relic borrows that prefab's rigidbody, handles,
  collider groups and damagers, hides its meshes and draws its own.
- Confirm `"category": "Sword"` puts it in the Sword tab of the spawn book; if not, copy the
  category/slot fields from a vanilla sword JSON.

## What is real vs placeholder
Working in code: mode state, A-button cycling with skipping, retract/extend transformation animation,
flash light, haptics, synthesised transformation sounds (no audio files), procedural models for all five
forms with per-form colliders, per-form imbue, Obelisk deposit detection, persistent unlocks.

Placeholders / limits:
- Models are primitives (cylinders, boxes, torus), not authored art. Final art needs a Unity asset bundle.
- Damage is applied from code (`MadluDamage.cs`), no Unity needed: Sword = Slash, Staff/Hilt = Blunt,
  Spear/Trident = Pierce, scaled by impact speed, only while held. Tune numbers in `MadluDamage.Base`.
  The borrowed sword prefab's own damagers are still active, so hits on its (sword-shaped) collider
  can add vanilla damage. Damage goes through reflection into ThunderRoad's Creature.Damage; if the log
  shows `[MADLU] typed damage failed`, send me that line.
- Obelisk: found by object name containing "obelisk" and its renderer bounds. If your Obelisk has
  another name, change the match in `MadluObelisk.Scan`. It uses its own save file, not the game's
  spell-skill tree, because I could not verify a safe way to register new spells in the native tree.
- Shadow imbue needs a Shadow spell mod (none in vanilla); Water has no vanilla imbue, so Trident
  uses Lightning (storm). Change ids in `MadluConfig.ImbueId`. Archwhip compatibility depends on
  Hilt carrying the Lightning imbue.
- If forms point sideways, set `MadluConfig.VisualEuler` (e.g. 90,0,0).
- Test shortcut: set `MadluConfig.UnlockAll = true`.
