# Beacon: design notes

## Pitch

You are a tower technician. A network of old masts, TV towers and fire lookouts is scattered across a
valley that never loses its fog. Every tower must keep its red obstruction lights burning, and the
valley only seems to hold together while they do.

## Pillars

1. **Lights are the map.** No GPS, no minimap. You navigate by the blinking red points on the horizon.
2. **Height is the thrill.** Climbing is slow, exposed and windy. The view from the top is the reward.
3. **Quiet dread, no jump scares.** What you cannot see in the fog is scarier than anything you can.
4. **Hands-on work.** Ladders, fuses, lamps and tools, not computers and menus.

## Core loop (target)

1. At dusk, scan the horizon: which beacons are dark?
2. Travel through the fog to a failed tower.
3. Climb it.
4. Diagnose and repair the lamps, fuses and power at the top.
5. Watch the light come back and the fog draw back from that district.
6. Unserviced towers fail again over time, so routing matters.

## Mystery threads

- Towers blinking on the horizon that are not on the maintenance list (`T-??` in the prototype).
- Some lights blink out of rhythm, as if signalling.
- Belongings of earlier technicians left on top platforms.

## Roadmap

| Version | Scope |
|---|---|
| **0.1** | One failed tower at night in fog: walk, flashlight, climb, repair the beacon. Distant towers on the horizon. *(current)* |
| 0.2 | Several serviceable towers, walking between them, fog pulls back from lit towers |
| 0.3 | Pickup truck, tools and spare parts as resources |
| 0.4 | Night cycle, towers failing over time, weather and wind |
| 0.5+ | Unlisted towers, the missing technicians' story, a larger valley, endings |

## Technical direction

- Unity 6 LTS, URP Forward, custom retro shaders. Target hardware: integrated GPUs (Radeon 780M class).
- Keep lighting cheap: few realtime shadowed lights, fog does the heavy lifting, bake GI when levels settle.
- Gameplay state lives on components (`Tower`, `BeaconLight`) and is broadcast with C# events, so
  systems (HUD, audio, save data, fog volumes) can subscribe without coupling to each other.
