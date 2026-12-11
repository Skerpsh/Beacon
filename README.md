# Beacon

An atmospheric first-person game about a tower technician keeping the red obstruction lights
burning across a fog-bound valley. Retro console rendering, moody night lighting.

See [docs/DESIGN.md](docs/DESIGN.md) for the concept and roadmap.

## Requirements

- Unity **6000.3 LTS** (Universal Render Pipeline)
- Git LFS (`git lfs install`) before committing large art or audio

## Getting started

1. Open the project folder in Unity Hub.
2. Open `Assets/_Project/Scenes/Prototype.unity` and press Play.

The prototype scene is **generated from code**. To rebuild it after changing the builder, use
**Beacon → Rebuild Prototype Scene** in the editor menu. Edit
`Assets/_Project/Scripts/Editor/PrototypeSceneBuilder.cs`, not the `.unity` file.

## Controls

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Look | Mouse | Right stick |
| Sprint | Left Shift | Left stick press |
| Interact (hold) | E | A / Cross |
| Flashlight | F | Y / Triangle |
| Release cursor | Esc (click to recapture) | Start |

Ladders: walk into one and hold forward to climb. Look down while holding forward to descend.
At the top, face the tower and keep moving forward to step onto the deck.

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
      Player/       Input, first-person controller, flashlight
      Rendering/    RetroCamera (low-res target)
      UI/           HUD
      World/        Tower, BeaconLight, Ladder, TowerControlPanel, LightFlicker
    Editor/       Beacon.Editor assembly: project setup and scene builder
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
