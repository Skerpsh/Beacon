<div align="center">

# DISTRICT 7

**Keep the lights burning.**

An atmospheric first-person game about a tower technician in a fog-bound Swedish valley, winter 2019.
Paper map, compass, pencil and a ladder. No GPS, no minimap, no "you are here".

![Unity](https://img.shields.io/badge/Unity-6000.3_LTS-black?logo=unity)
![URP](https://img.shields.io/badge/Render-URP_Forward-8a1c1c)
![Status](https://img.shields.io/badge/status-prototype_v0.3-orange)
![Platform](https://img.shields.io/badge/platform-PC-lightgrey)

<img src="docs/images/keepers-hut.png" width="49%" alt="The keeper's hut under its mast at dusk"> <img src="docs/images/tower.png" width="49%" alt="A relay mast with red obstruction lights at dusk">

</div>

---

## About

Norrland, Sweden, November 2019. Oskar Berg, a fresh engineering graduate from Gothenburg with no
job offers, takes a one-winter contract: keep the red obstruction lights burning on an old 1970s
radio-relay network deep in the forest until it is torn down in spring.

He lives alone in a keeper's hut. The only voice is dispatch on a copper landline that is itself
about to be cut. You plan routes on a printed survey map, walk out into the fog, climb, repair and
take bearings from the decks, where a phone finally gets one bar of signal. Then you head back
before the short day ends, report in and sleep until the next call.

Somewhere past the charted masts a red light blinks where the map shows nothing, and the man who
held this job last winter left more behind than he should have.

- **Lights and paper are the map.** Read contours and the grid, draw on the map, cross bearings to find what is not charted.
- **Height is the thrill.** Slow, exposed climbs; the view from the top is the reward.
- **Quiet dread, no jump scares.** What you cannot see in the fog does the work.
- **Hands-on work.** Lamps, batteries, a pencil and a phone instead of menus.

Retro console rendering (low resolution, vertex wobble, dithering) with moody night lighting,
tuned to run on integrated GPUs.

<div align="center">
<img src="docs/images/lillsela.png" width="49%" alt="Lillsela, an empty village of Falu-red houses"> <img src="docs/images/bridge.png" width="49%" alt="The bridge over Rödån and the rock cutting beyond it">
<img src="docs/images/lake.png" width="49%" alt="The shore of Mörkvattnet below the cliffs of Gråberget"> <img src="docs/images/bog.png" width="49%" alt="A pool on the Stormyren bog, a red light far off in the fog">
<img src="docs/images/road.png" width="49%" alt="A forest road and its power line in the fog"> <img src="docs/images/deck-lights.png" width="49%" alt="The network's red lights seen from a tower deck at dusk">
<br><sub>Rödådalen: Lillsela, the only road out over Rödån, Mörkvattnet below Gråberget, Stormyren, a forest road, and the network from a deck at dusk.</sub>
</div>

<div align="center">
<img src="Assets/_Project/Art/Map/DistrictMap.png" width="420" alt="District 7 survey map">
<br><sub>The in-game survey map, printed by code from the same data that builds the world.</sub>
</div>

See [docs/DESIGN.md](docs/DESIGN.md) for the full concept.

## Roadmap

| Version | Scope | |
|---|---|---|
| 0.1 | One failed tower at night in fog: walk, flashlight, climb, repair the beacon. | ✅ |
| 0.2 | Paper map with pencil, compass and bearings, four serviceable towers, day/night, hut base (phone dispatcher, bed), spare lamps and torch batteries. | ✅ |
| 0.3 | **The valley.** Norrland basin, 2 × 2 km: dense forest cheap enough for an iGPU, cliffs and boulder fields, river with the bridge and road out, bog and lake. ~10 towers, Swedish signage, map re-baked from the new world. | ✅ |
| 0.4 | **Act 1 slice.** Calendar from November to Christmas with shrinking daylight, dispatch work orders on most days, the hut computer (order sheets with grid references, alarm board, SMHI forecast, mail, dial-up on the phone line), sleep that fast-forwards the clock, fatigue, save/load, phone signal and texts on tower decks, service sheets with Per's signatures, first sighting of `T-??`. | ⏳ |
| 0.5 | **Act 2.** Snow and worse weather, Per's traces (panel notes, hut items, his map, his account on the hut computer, the empty village), triangulating `T-??`, the bunker, the controller, Morse and its log. | |
| 0.6 | **Act 3 and endings.** Switching towers off, Per's camp and phone photos, the last call and the dead line, driving out by the road, all four endings. | |
| 1.0 | **Polish.** Sound and the dispatch voice, Swedish signage pass, localization, performance on target hardware. | |

## Requirements

- Unity **6000.3 LTS** (Universal Render Pipeline)
- Git LFS (`git lfs install`) before committing large art or audio

## Getting started

To play without Unity, take a development build for Windows or Linux from
[Releases](https://github.com/Skerpsh/District7/releases). To work on it:

1. Open the project folder in Unity Hub.
2. Open `Assets/_Project/Scenes/Prototype.unity` and press Play.
3. **District 7 → Build Development Players** makes the Windows and Linux builds in `Builds/<version>/`.

The prototype scene is **generated from code**. To rebuild it after changing the builder, use
**District 7 → Rebuild Prototype Scene** in the editor menu. Edit the
`Assets/_Project/Scripts/Editor/PrototypeSceneBuilder*.cs` files, not the `.unity` file.
The valley's shape lives in `Valley.cs` (runtime): the builder makes the terrain from it, `Forest`
grows the trees from it at load, and `MapBaker` prints the survey map and compass card in `Art/Map/`
from it, so the map always matches the world.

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
| Phone (take out / put away) | P | |
| Phone: pointer / tap / back | Mouse / LMB / RMB | |
| Phone: scroll, swipe / scroll, zoom | Drag with LMB / mouse wheel | |
| Satchel (watch, supplies) | Tab (hold) | |
| Map: draw / cross / undo | LMB drag / RMB / Z | |
| Map: hold closer or farther | Mouse wheel | |
| Compass: take bearing | LMB | |
| Hut computer: sit / stand up | E (hold) at the desk / Esc | |
| Hut computer: menus / commands | 0–9 / type, Enter | |
| Release cursor | Esc (click to recapture) | Start |
| Quit | Shift+Esc | |

In the editor and development builds there are shortcuts for testing: **F1** help, **F2** fly through
everything, **F3** day/night, **F4** next day (Shift: a week), **F5** new game (deletes the save),
**F6** more tired (Shift: rested), **1–9** jump to places (bridge, Lillsela, bog, cliffs, `T-??`…), **0** next
tower deck. A status line shows FPS, the date and time, fatigue and the map cell you are in.

Dispatch calls the hut at 07:30 with the work orders raised by the night's faults; a missed call
waits as a voicemail (the phone's lamp blinks), and on a calm night nothing breaks and the phone
stays silent. An order closes once its tower is lit again; open ones are listed in the satchel.
Each tower's lamp box carries a service sheet: last winter's work there, signed by Per Ersson.

The computer on the hut desk (FYR/OS 4.2, login FIELD) dials the network's gateway for the order
sheet with grid squares and access notes, the alarm board, the SMHI forecast and Halcrest's mail.
Printed orders show their grid square in the satchel. While it is online the phone line is busy,
and a dispatch call goes straight to voicemail.

<img src="docs/images/hut-computer.png" width="49%" alt="The hut computer's FYR/OS menu in amber on a dark morning"> <img src="docs/images/hut-desk.png" width="49%" alt="The hut desk at night: the computer, the printer and the table map">

Oskar's phone (P) has no coverage in the valley. On the tower decks a weak signal gets through and
the texts from home that piled up arrive at once; he can only send a heart back. The battery runs
down, dies early in the night cold and charges while he sleeps in the hut. The mouse moves a pointer
over its screen: a lock screen to swipe open, app icons, the camera (once a photo from home is
deleted to make room), a gallery of his Gothenburg summer, and offline maps of the trip north that
stop short of the valley, where the GPS only finds him on a tower deck.

<img src="docs/images/phone-home.png" width="49%" alt="Oskar's phone on a tower deck at dusk, the home screen over a photo of the Älvsborg Bridge"> <img src="docs/images/phone-texts.png" width="49%" alt="Mamma's texts on the phone at night, red tower lights in the fog behind">

Days run from Monday 4 November 2019, an hour of real time each, with the daylight of that date near
Östersund. Sleep in the hut's bed: the clock runs fast until you are rested, until the alarm clock by
the bed rings (press E on it to set it), or until you press E. Lying down saves the game, and the next
start puts you back in that bed. Tiredness grows while you are awake, faster on ladders, running, in
water and up in the wind; the satchel (Tab) shows how tired you are. The game was called *Beacon*
until 0.4; the first start under the new name copies a save from the old folder and leaves the old
one where it was.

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
  Shaders/        RetroLit (vertex-snapped lit), BeaconGlow (fog-piercing halo), RetroScreen (dither + quantize),
                  PixelScreen (crisp texels on the phone's screen)
  Scripts/
    Runtime/      Beacon.Runtime assembly
      Audio/        Procedural wind
      Dev/          DevTools (editor and development builds: fly, day/night, days, jumps to places)
      Interaction/  IInteractable, PlayerInteractor (hold-to-use)
      Navigation/   PaperMap (pencil marks), HeldMap, HeldCompass, Bearing, MapFont
      Player/       Input, first-person controller, fatigue, flashlight with battery, inventory,
                    Phone (signal, battery, texts, photos), HeldPhone (its screen and apps),
                    PhonePhotos, PhoneMap, PhoneCanvas
      Rendering/    RetroCamera (low-res target, sharper while reading, native with the phone up)
      UI/           HUD (prompts, notices, dispatch subtitles, satchel)
      World/        Valley (terrain, water, roads and forest as math), Forest (instanced trees),
                    Tower, BeaconLight, Ladder, TowerControlPanel, DayNightCycle (clock and calendar),
                    Dispatcher + DispatchPhone, HutComputer (FYR/OS terminal), Note, Bed + AlarmClock,
                    SaveGame, SupplyCache, LightFlicker
    Editor/       Beacon.Editor assembly: project setup, scene builder, map baker, player builds
  Tests/EditMode/ Unit tests
```

## How the retro look works

- `RetroCamera` renders the world into a ~270-line render texture and presents it full screen
  through the `RetroScreen` material (Bayer dithering and color quantization).
- `RetroLit` snaps vertices to that low-resolution grid for the PS1-style wobble. Surfaces with
  something lying flat on them (the monitor under its screen, the table under the map) turn the
  snapping off, or the wobble would push them through it.
- The hut computer's screen is a texture drawn with the map's pixel font, 80 × 25 characters, with
  mipmaps so that from across the room the text blurs into a glow instead of crawling.
- The phone's screen is a 144 × 256 texture. While the phone is up the world renders at the
  display's own resolution, and `PixelScreen` keeps every texel a hard-edged square at any tilt,
  blending only the one screen pixel along each border, so the small print stays crisp. The torch
  skips the phone's `Held` layer, which would otherwise burn white a hand's width from the lamp.
- `BeaconGlow` draws obstruction lights as camera-facing halos that grow with distance and cut
  through fog, so far towers read as blinking red points.
- Fog, a dim moon, warm practical lights and URP post-processing (bloom, grain, vignette) set the mood.

The URP renderer runs in the **Forward** path: `RetroLit` loops additional lights the forward way.
