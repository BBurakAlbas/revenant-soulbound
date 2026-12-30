# Revenant: Soulbound

An isometric dark-fantasy **action roguelite** built with **Unity 6 (URP)**.

You are a revenant whose soul is bound to a cursed axe. Throw it, ricochet it off walls to charge it up,
recall it through crowds of skeletons, and blink to wherever it lands. Clear eight crypt chambers and defeat the Grave Lord.
Every death feeds permanent progression.

> Final project for a Game Programming course. In-game text is Turkish.
> The full design document (Turkish) is in [`TASARIM.md`](TASARIM.md).

**Combat design** · [Why aim at the wall?](docs/ricochet.md) A look at shield angles, ricochets and the 180 ms perfect catch.

## Features

- **Ricochet combat.** The axe is thrown with `Rigidbody.AddForce` and bounces off walls via a `PhysicsMaterial`.
  Every bounce charges it: more damage, a brighter color, a higher score multiplier. A trajectory preview shows the
  upcoming bounces, and the axe pierces through enemies.
- **Recall.** A kinematic, curved return path that cuts everything it crosses and drags soul pickups along with it.
  Clicking at the moment of the catch triggers a charged **perfect-catch** re-throw.
- **Skills.**
  - Dash with charges and i-frames.
  - **Soul Leap:** teleport to the axe and release a shockwave.
  - **Soul Storm:** an ultimate where the axe orbits you and shreds everything nearby.
- **Roguelite run.**
  - 8 rooms across 2 biomes (Bone Crypt, Cursed Graveyard) plus a boss throne room.
  - After each room you pick between two reward doors: boon, healing spring or bone dust. Elite rooms are tougher and drop extra boons.
- **18 boons** defined as ScriptableObjects, offered with rarity weighting.
  - Effects include burn, frost, chain lightning, homing soul shards, vortex recall, a homecoming nova, lifesteal and dash damage.
- **Enemies** driven by NavMesh AI:
  - Minion swarms.
  - Shield warriors that deflect frontal hits: hit them from behind with a ricochet, or break the shield with a 3-charge throw.
  - Mages that fire homing orbs.
  - Lunging assassins.
  - Bombers whose blast also hurts other skeletons.
  - Elite variants.
  - A two-phase **Grave Lord** boss with telegraphed slams, summons and bone rain.
- **Traps and breakables.** Spike tiles damage everyone standing on them. Barrels and crates drop souls.
- **Meta progression.** The Ancestors' Altar sells permanent upgrades bought with bone dust: max health, starting soul,
  dash recharge, rarity luck, a starting boon, and a once-per-run resurrection.
- **Complete game shell.**
  - Main menu with a 3D diorama.
  - Interactive tutorial room (10 guided steps).
  - Illustrated how-to-play pages.
  - Pause menu with a run summary.
  - Settings: volume, screen shake, fullscreen.
  - End-of-run screen.
- **Game feel.** Hit-stop, trauma-based camera shake, bloom-lit particles and lights, a pulsing low-health vignette,
  fog and lighting that change per room, and music crossfades.

## Controls

| Input | Action |
|---|---|
| `WASD` | Move (camera-relative) |
| Mouse | Aim |
| Left click | Throw the axe / perfect catch |
| Right click | Recall the axe |
| `Space` / `Shift` | Dash |
| `E` | Soul Leap (teleport to the axe) |
| `Q` | Soul Storm (when wrath is full) |
| `1` `2` `3` | Pick a boon |
| `Esc` | Pause |

## Tech

- Unity **6000.2.2f1** with the Universal Render Pipeline: Bloom, ACES tonemapping, Vignette, Film Grain and Lift/Gamma/Gain
- **Input System** only (no legacy input)
- **AI Navigation**: every room has its own baked `NavMeshSurface`
- uGUI with persistent listeners, so every button is wired visibly in the Inspector

### Code layout (`Assets/Scripts`, `Revenant` namespace, asmdef)

| Folder | Contents |
|---|---|
| `Core` | `GameManager` (score, combo, hit-stop, pause, end of run), `GameSession` (scene flow), `SaveData`, `MetaUpgrades`, `AudioManager` |
| `Rooms` | `RunDirector` (room sequence, waves, rewards, doors), `Room`, `RewardPortal`, `SpikeTrap`, `Breakable` |
| `Player` | `PlayerController`, `SoulBlade` (throw, bounce, recall and storm state machine) |
| `Boons` | `BoonDefinition` (ScriptableObject), `BoonSystem`, `BoonEffects` (event hooks) |
| `Enemies` | `Enemy` base class (statuses, elite variants, shields) plus Mage, Rogue, Bomber, Boss and Dummy |
| `FX` | `FxLibrary` (shared particle systems in the scene), `CameraRig`, effect prefab scripts |
| `UI` | HUD, boon cards, pause, settings, how-to-play pages, main menu, meta shop, interactive tutorial |

### Editor pipeline

The menu item **`Revenant > Her Şeyi Kur`** (`Assets/Editor/RevenantBuilder*.cs`) regenerates the whole project from the raw assets:

- Model import settings and unit-scale fixing
- Materials and UI sprites
- Boon data assets and prefabs
- Character portraits rendered from the models
- The 7 rooms with their NavMeshes
- The `MainMenu` and `Revenant` scenes

Everything it produces is a regular, inspectable scene object. A PlayMode smoke test lives in `Assets/Tests/PlayMode`.

## Running the project

1. Install Unity **6000.2.2f1** (Unity Hub).
2. Open this folder as a project.
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.

## Credits

- **Design and programming:** Burak Albaş
- **3D models and animations:** [KayKit](https://kaylousberg.com) by Kay Lousberg (CC0): Adventurers, Skeletons, Dungeon Remastered, Halloween Bits
- **Sound effects:** Kenney "50 RPG Sound Effects" (CC0) and "80 CC0 RPG SFX" (CC0), via OpenGameArt
- **Music:**
  - "Dark Ambience Loop" by Iwan Gabovitch (CC-BY 3.0)
  - "Prepare Your Swords" by bojidar-bg (CC0)
  - "Dark Descent" by Matthew Pablo (CC-BY 3.0)
  - "Heroic Demise" by Matthew Pablo (CC-BY 3.0)
  - "Epic Boss Battle" by Juhani Junkala / SubspaceAudio (CC0)
  - "Dungeon Ambience" by yd (CC0)
- **Fonts:** Cinzel and Cinzel Decorative by Natanael Gama; EB Garamond (SIL OFL)
