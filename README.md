# Madlurelic2: Madlu Relic

A transforming magical weapon mod for **Blade & Sorcery: Nomad** (Quest).

Madlu Relic is one weapon with five forms. Hold it and press **A** (right hand) or **X** (left hand) to cycle through the forms you've unlocked:

| Form    | Element         | Look (planned)                                   |
|---------|-----------------|--------------------------------------------------|
| Hilt    | Lightning       | Bare hilt                                        |
| Sword   | Fire            | Straight, slim red blade                         |
| Staff   | Gravity         | Dark silver and blue, ring-shaped gravity core   |
| Spear   | Shadow          | Long, thin and black, with glowing blue details  |
| Trident | Water / Storm   | Blue, Greek-style, three prongs                  |

## Current status: test build 0.1.0

This build checks the basics on a real Quest:

- **Madlu Relic** appears in the spawn book in the Sword category. Its shape is copied from a game sword for now.
- Pressing **A** (or **X**) while holding it cycles Hilt → Sword → Staff → Spear → Trident → Hilt. Each change plays a colour shift, a glow flash, an expanding ring and a sound.
- All five forms are unlocked in this build.

Still to do: custom shapes for each form, the elemental magic for each form, and unlocking forms at the Obelisk.

## Installing

1. Download `MadluRelic.zip` and extract it. You'll get a folder called `MadluRelic` containing `MadluRelic.dll` and `manifest.json`.
2. Copy the whole `MadluRelic` folder into the game's `Mods` folder on your Quest, next to your other mods:
   `Android/data/com.Warpfrog.BladeAndSorcery/files/Mods/`
3. Start the game, open the spawn book, and look in the Sword category for **Madlu Relic**.

## What to report after testing

- Does **Madlu Relic** show up in the spawn book? Which category is it in?
- When you hold it and press **A**, does it change colour and make a sound?
- Does the game crash or show any error?

## Building from source

Requires the .NET 8 SDK.

```
./build.sh
```

This writes `dist/MadluRelic.zip`.

The mod compiles against `src/ThunderRoadStubs`, a small stand-in for the game's `ThunderRoad.dll` with members copied from the official B&S SDK source. It is never shipped: in the game, the real `ThunderRoad.dll` is used. Game features that aren't in the SDK source are looked up while the game runs.
