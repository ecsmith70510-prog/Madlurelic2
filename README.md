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

## Current status: test build 0.3.0

![The five forms](docs/forms-preview.png)

- **Madlu Relic** appears in the spawn book in the Sword category. It starts in **Hilt** form.
- Press **A** (or **X**) while holding it to transform: the current form pulls back into the hilt and the next one grows out of it, with a flash, an expanding ring and a sound.
- Each form has its own shape, built in code (see the picture above). The sword's colliders and damage points are moved to match each form's length. In Hilt form the blade colliders are off.
- Elemental magic uses the game's own spells: **Hilt** = Lightning, **Sword** = Fire, **Staff** = Gravity, **Trident** = Lightning (storm). The charge stays topped up. **Spear** (Shadow) has no matching game spell, so it isn't imbued yet.
- **Unlocking forms (new in 0.3.0):** Hilt is always available. In Hilt form, the relic works like a skill crystal: put it in the **Obelisk** at home, the way you'd insert an elemental crystal, and it opens a **Madlu Relic** skill tree. Buy **Sword**, **Staff**, **Spear** and **Trident** there with cores, like normal spells. The game saves them with your character. Pressing A skips locked forms; if none are unlocked, the relic fizzles.
- **Fallback:** if the game won't accept the relic as a crystal, the four form skills appear in the **Fire** (Sword), **Gravity** (Staff), **Mind** (Spear) and **Lightning** (Trident) trees instead.
- For now, the form skills use icons borrowed from those trees.

Still to do: custom effects for Shadow and Water, and tuning after testing.

## Installing

1. Download `MadluRelic.zip` and extract it. You'll get a folder called `MadluRelic` containing `MadluRelic.dll`, `manifest.json`, and the `Skills` and `SkillTrees` folders. If you installed an older version, delete its `MadluRelic` folder first.
2. Copy the whole `MadluRelic` folder into the game's `Mods` folder on your Quest, next to your other mods:
   `Android/data/com.Warpfrog.BladeAndSorcery/files/Mods/`
3. Start the game, open the spawn book, and look in the Sword category for **Madlu Relic**.

## What to report after testing

- Does **Madlu Relic** show up in the spawn book? Which category is it in?
- Does it start as a small hilt? When you press **A**, does it change shape and play a sound?
- Do the forms show up in the right colours, or are any invisible, white or pink?
- Can you hit enemies with Sword, Staff, Spear and Trident? Does the reach feel right?
- Do Hilt, Sword, Staff and Trident show lightning, fire or gravity effects?
- At the Obelisk: does the relic go in like a crystal, and does a Madlu Relic tree appear? Or do the form skills show up in the Fire, Gravity, Mind and Lightning trees?
- After buying a form, does pressing A reach it?
- Does the game crash or show any error?

## Building from source

Requires the .NET 8 SDK.

```
./build.sh
```

This writes `dist/MadluRelic.zip`.

The mod compiles against `src/ThunderRoadStubs`, a small stand-in for the game's `ThunderRoad.dll` with members copied from the official B&S SDK source. It is never shipped: in the game, the real `ThunderRoad.dll` is used. Game features that aren't in the SDK source are looked up while the game runs.
