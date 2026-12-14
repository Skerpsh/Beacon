# District 7

**Keep the red lights burning.** A first-person game about maintaining relay towers in northern Sweden, November 2019.

[![Red obstruction lights across the valley, seen from a tower deck at dusk](docs/images/deck-lights.png)](docs/images/deck-lights.png)

Oskar Berg has one winter to keep a chain of obstruction lights working before the demolition crews arrive. From the hut the next tower looks close. Down among the trees you lose sight of it, and the grid square on your order sheet starts to matter. The last technician signed the service sheets inside the lamp boxes. Some of his dates are hard to explain.

**[Download a Windows or Linux development build](https://github.com/Skerpsh/District7/releases)** · [Design notes and full roadmap](docs/DESIGN.md#roadmap) *(story spoilers)*

The current source is the **Act 1 / 0.4 prototype**. The work PDA and Sones are newer than the published `v0.4.0-dev.2` build; open the project in Unity to try them.

## Field notebook

| Before the climb | At the keeper's desk |
|:---|:---|
| [![The handheld Halcrest PDA showing three tower tickets in the Sones field inbox](docs/images/work-pda.png)](docs/images/work-pda.png) | [![The amber FYR/OS terminal on the hut computer](docs/images/hut-computer.png)](docs/images/hut-computer.png) |
| **Halcrest field receiver.** Three tickets waiting. T-01 is just outside the hut; the other two mean a walk. | **Fyrdata FD 520.** Dial the gateway and print the grid references before setting out. |

| The road across Rödån | Mörkvattnet below Gråberget |
|:---|:---|
| [![The bridge across Rödån, with the road cut into the rock beyond](docs/images/bridge.png)](docs/images/bridge.png) | [![The shore of Mörkvattnet under the cliffs of Gråberget](docs/images/lake.png)](docs/images/lake.png) |
| The bridge carries the only road out of the district. | The lake and the cliff line give you two landmarks to check against the paper map. |

## A shift in District 7

- **Pick up the work PDA from its charging cradle.** Sones, Halcrest's synthetic voice assistant, announces field bulletins. The first arrives on Oskar's first evening; subsequent notices arrive at 07:30 on days with work. You can hear Sones from the cradle, your pocket or your hand. Open the inbox for the site, ticket and deadline.
- **Print the sheet and plan the route.** The hut computer dials the gateway for grid references, access notes, weather and mail. Follow roads, contours and beacons on a paper survey map. A bearing taken from a tower deck goes straight onto the paper; two bearings can locate a light you cannot reach by sight.
- **Climb and repair.** Carry a spare lamp and torch batteries. Walk into a ladder and hold forward to climb; look down and move forward to descend. Restoring the beacon closes its work order.
- **Check the other handset.** Oskar's personal **Kestrel K6** carries texts from home, photographs and a camera. On the ground there is no signal. On a tower deck the waiting messages can finally come through.
- **Get back before dark.** Return the PDA to its cradle. Set the alarm and sleep in the hut to save. Daylight shortens as the calendar moves towards Christmas.

## Controls

| Action | Keyboard / mouse |
|---|---|
| Move, look, sprint | WASD, mouse, Left Shift |
| Interact / take or dock the PDA | E (hold for longer interactions) |
| Work PDA: raise / pocket | J (gamepad: D-pad right) |
| PDA: point, open, back, scroll orders | Mouse, LMB, RMB, wheel |
| Personal Kestrel: raise / pocket | P |
| Kestrel: tap, swipe, back, scroll / zoom | LMB, drag, RMB, wheel |
| Paper map: raise, draw, mark a cross, undo, zoom | M, LMB drag, RMB, Z, wheel |
| Compass: raise / take bearing | C / LMB |
| Torch / change battery | F / R |
| Check watch, supplies and orders | Hold Tab |
| Hut computer: sit / stand, select / enter command | Hold E / Esc, number keys / Enter |
| Release mouse / quit | Esc / Shift+Esc |

## Run from source

1. Install Git LFS and open the project in **Unity 6000.3.30f1** (URP, Forward).
2. Open [`Prototype.unity`](Assets/_Project/Scenes/Prototype.unity) and press **Play**.
3. To make Windows and Linux builds, choose **District 7 → Build Development Players**. Output goes to `Builds/<version>/`.

The scene is generated. Edit the builders in [`Scripts/Editor`](Assets/_Project/Scripts/Editor), then use **District 7 → Rebuild Prototype Scene**. The terrain, compass card and printed map share the same valley data. [Runtime scripts](Assets/_Project/Scripts/Runtime) handle the simulation and held devices; [shaders](Assets/_Project/Shaders) give the landscape its low-resolution, dithered look while keeping the handheld screens readable. In development builds, **F1** lists test shortcuts; **F5 deletes the save**.

## Roadmap

| Milestone | Scope |
|---|---|
| 0.1–0.3 · Foundation | Beacon repair, navigation and the 2 × 2 km valley. |
| 0.4 · Act 1, in development | The first week on the job: Sones and the work PDA, printed orders, fatigue, sleep, personal messages and Per's service sheets. |
| 0.5 · Planned | Winter weather, survey work and the trail left by the previous technician. |
| 0.6 · Planned | Decommissioning, the final field bulletin and four endings. |
| 1.0 · Planned | Sound, signage, localization and performance. |
