# Beacon

An atmospheric first-person game about a tower technician keeping the red obstruction lights
burning across a fog-bound valley. You find your way with a paper map and a compass, take
bearings from tower decks, and live out of a keeper's hut with a phone line to dispatch.
Retro console rendering, moody night lighting.

See [docs/DESIGN.md](docs/DESIGN.md) for the concept and roadmap.

## Requirements

- Unity **6000.3 LTS** (Universal Render Pipeline)
- Git LFS (`git lfs install`) before committing large art or audio

## Getting started

1. Open the project folder in Unity Hub.
2. Open `Assets/_Project/Scenes/Prototype.unity` and press Play.

The prototype scene is **generated from code**. To rebuild it after changing the builder, use
**Beacon → Rebuild Prototype Scene** in the editor menu. Edit the
`Assets/_Project/Scripts/Editor/PrototypeSceneBuilder*.cs` files, not the `.unity` file.
The survey map and compass card in `Art/Map/` are printed by `MapBaker` from the same data, so the
map always matches the world.

## Controls

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Look | Mouse | Right stick |
| Sprint | Left Shift | Left stick press |
| Interact (hold) | E | A / Cross |
| Flashlight | F | Y / Triangle |
| Swap torch battery | R | |
| Map (raise / lower) | M | |
| Compass (raise / lower) | C | |
| Satchel (watch, supplies) | Tab (hold) | |
| Map: draw / cross / undo | LMB drag / RMB / Z | |
| Map: hold closer or farther | Mouse wheel | |
| Compass: take bearing | LMB | |
| Release cursor | Esc (click to recapture) | Start |

Ladders: walk into one and hold forward to climb. Look down while holding forward to descend.
At the top, face the tower and keep moving forward to step onto the deck.

The map has no "you are here" marker. Read the contours, the grid and the beacons. A bearing taken
with the compass from a listed tower's deck is drawn on the map for you; bearings from two
different towers cross at the target.

## Project layout

```
Assets/_Project/
  Art/            Generated placeholder textures, materials, meshes
  Scenes/         Prototype.unity (generated)
  Settings/       Volume profiles
  Shaders/        RetroLit (vertex-snapped lit), BeaconGlow (fog-piercing halo), RetroScreen (dither + quantize)
  Scripts/
    Runtime/      Beacon.Runtime assembly
      Audio/        Procedural wind
      Interaction/  IInteractable, PlayerInteractor (hold-to-use)
      Navigation/   PaperMap (pencil marks), HeldMap, HeldCompass, Bearing, MapFont
      Player/       Input, first-person controller, flashlight with battery, inventory
      Rendering/    RetroCamera (low-res target, sharper while reading)
      UI/           HUD (prompts, notices, dispatch subtitles, satchel)
      World/        Tower, BeaconLight, Ladder, TowerControlPanel, DayNightCycle,
                    Dispatcher + DispatchPhone, Bed, SupplyCache, LightFlicker
    Editor/       Beacon.Editor assembly: project setup, scene builder, map baker
  Tests/EditMode/ Unit tests
```

## How the retro look works

- `RetroCamera` renders the world into a ~270-line render texture and presents it full screen
  through the `RetroScreen` material (Bayer dithering and color quantization).
- `RetroLit` snaps vertices to that low-resolution grid for the PS1-style wobble.
- `BeaconGlow` draws obstruction lights as camera-facing halos that grow with distance and cut
  through fog, so far towers read as blinking red points.
- Fog, a dim moon, warm practical lights and URP post-processing (bloom, grain, vignette) set the mood.

The URP renderer runs in the **Forward** path: `RetroLit` loops additional lights the forward way.
