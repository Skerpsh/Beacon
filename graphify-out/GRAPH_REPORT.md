# Graph Report - Beacon  (2026-12-14)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 1428 nodes · 3395 edges · 112 communities (53 shown, 59 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 284 edges (avg confidence: 0.84)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `e50e223a`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Project Files & Design
- Scene Builder Geometry
- UI & Retro Screen Setup
- Interaction & Input
- Towers & Beacon Lights
- Procedural Art Library
- Player Movement & Ladders
- Player Rig & Lights
- Blink Pattern Tests
- Post-Processing Volume
- Project Setup Entry
- Wind Ambience Audio
- RetroLit Shader Doc
- Hut Screenshot
- dependencies
- DayNightCycle
- com.unity.modules.audio
- PrototypeSceneBuilder
- Dispatcher
- com.unity.test-framework@1.4.6
- packages-lock.json
- .BuildHut
- MonoBehaviour
- com.unity.render-pipelines.core
- SaveGame
- Transform
- com.unity.mathematics@1.2.1
- .SurfaceHeight
- Vector2
- Road
- com.unity.modules.uielements@1.0.0
- Fatigue
- .Button
- PhoneMap
- DispatchPhone
- HeldCompass
- Flashlight
- com.unity.modules.imageconversion
- .BuildWater
- RetroCamera
- Page
- com.unity.modules.imgui@1.0.0
- List
- com.unity.modules.ui@1.0.0
- .Draw
- com.unity.modules.androidjni
- com.unity.modules.animation
- com.unity.modules.physics2d
- .BuildTerrain
- com.unity.nuget.mono-cecil@1.11.6
- com.unity.searcher
- .Load
- com.unity.ide.rider
- District 7: Design Notes
- com.unity.modules.ai
- com.unity.modules.wind
- MarkKind
- Fyrdata FD 520
- Kestrel K6
- Signage: HALCREST T-03 OBEHÖRIGA ÄGA EJ TILLTRÄDE
- Signage: Halcrest T-10 Unauthorized Access Prohibited
- Signage: HALCREST T-02 OBEHÖRIGA ÄGA EJ TILLTRÄDE
- Signage Plate T-05: HALCREST T-05 OBEHÖRIGA ÄGA EJ TILLTRÄDE
- Signage: Halcrest T-08 Unauthorized Access Prohibited
- LILLSELA Sign Sprite
- Per Ersson
- com.unity.modules.physics2d
- com.unity.modules.terrainphysics@1.0.0
- com.unity.modules.unitywebrequest
- com.unity.modules.unitywebrequestaudio
- com.unity.render-pipelines.universal@17.3.0
- com.unity.ugui
- District 7 README
- Signage: HALCREST T-04 OBEHÖRIGA ÄGA EJ TILLTRÄDE
- Service Sheet
- Pixel art sign for 'RÖDÅN'
- Service Sheet Sprite
- Concrete Texture
- Grass Texture
- Ground Mask Texture
- Game Icon
- Metal Texture
- Needles Texture
- Planks Texture
- Ripples Texture
- RockFace Texture
- BeaconGlow
- RetroLit
- Stormyren Bog
- Rödån Bridge
- Tower Deck View
- Hut Desk
- Keeper's Hut and Tower
- Mörkvattnet Lake
- Lillsela Village
- Forest Road
- Social Preview / Title
- Relay Tower
- Lillsela Village
- Forest Road
- Social Preview / Title
- Relay Tower

## God Nodes (most connected - your core abstractions)
1. `HeldPhone` - 84 edges
2. `HutComputer` - 78 edges
3. `PrototypeSceneBuilder` - 77 edges
4. `Valley` - 73 edges
5. `Phone` - 58 edges
6. `PlayerInputReader` - 55 edges
7. `Beacon.World` - 46 edges
8. `DayNightCycle` - 40 edges
9. `PaperMap` - 39 edges
10. `Fatigue` - 36 edges

## Surprising Connections (you probably didn't know these)
- `District 7: Design Notes` --references--> `Project Version`  [INFERRED]
  docs/DESIGN.md → ProjectSettings/ProjectVersion.txt
- `Hut Computer Screen` --references--> `Fyrdata FD 520`  [EXTRACTED]
  docs/images/hut-computer.png → docs/DESIGN.md
- `Phone Home Screen` --references--> `Kestrel K6`  [EXTRACTED]
  docs/images/phone-home.png → docs/DESIGN.md
- `Phone Text Messages` --references--> `Kestrel K6`  [EXTRACTED]
  docs/images/phone-texts.png → docs/DESIGN.md
- `Contact` --references--> `WorkOrder`  [EXTRACTED]
  Assets/_Project/Scripts/Runtime/World/HutComputer.Text.cs → Assets/_Project/Scripts/Runtime/World/Dispatcher.cs

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Game Endings** — docs_design_oskar_berg, docs_design_t_unknown, docs_design_dispatch [EXTRACTED 0.90]
- **The Mystery of Per Ersson** — docs_design_per_ersson, docs_design_t_unknown, docs_design_hut_computer [EXTRACTED 0.95]
- **Retro Rendering Pipeline** — assets_project_scripts_runtime_rendering_retrocamera, assets_project_shaders_retrolit, assets_project_shaders_retroscreen, assets_project_shaders_pixelscreen, assets_project_shaders_beaconglow [EXTRACTED 1.00]
- **World Generation Flow** — assets_project_scripts_runtime_world_valley, assets_project_scripts_runtime_world_forest, assets_project_scripts_editor_mapbaker, assets_project_scripts_editor_prototypescenebuilder [EXTRACTED 1.00]

## Communities (112 total, 59 thin omitted)

### Community 0 - "Project Files & Design"
Cohesion: 0.07
Nodes (13): Compass Card, District 7 Survey Map, PixelScreen, RetroScreen, Beacon.EditorTools, Beacon.Player, Beacon.Rendering, Beacon.UI (+5 more)

### Community 1 - "Scene Builder Geometry"
Cohesion: 0.07
Nodes (17): Busy, CanInteract, HoldDuration, Powered, Prompt, Contact, HutComputer, Inbox (+9 more)

### Community 2 - "UI & Retro Screen Setup"
Cohesion: 0.11
Nodes (11): MapBaker, MapFont, PhoneCanvas, PhonePhotos, Home, Wallpaper, Cover, Bog (+3 more)

### Community 3 - "Interaction & Input"
Cohesion: 0.07
Nodes (19): BearingReading, HeldCompass, Heading, IsRaised, HeldMap, IsRaised, Mark, MarkKind (+11 more)

### Community 4 - "Towers & Beacon Lights"
Cohesion: 0.05
Nodes (16): DevTools, Bearing, DayNightCycle, Date, Day, Daylight, Hour, HoursPerSecond (+8 more)

### Community 5 - "Procedural Art Library"
Cohesion: 0.07
Nodes (45): dependencies, com.unity.ide.rider@3.1.0, com.unity.ide.visualstudio@2.0.26, com.unity.inputsystem@1.20.1, com.unity.modules.accessibility@1.0.0, com.unity.modules.adaptiveperformance@1.0.0, com.unity.modules.ai@1.0.0, com.unity.modules.androidjni@1.0.0 (+37 more)

### Community 6 - "Player Movement & Ladders"
Cohesion: 0.07
Nodes (23): Battery, Cold, Drain, FlightMode, FreeShots, Inbox, Now, On (+15 more)

### Community 7 - "Player Rig & Lights"
Cohesion: 0.13
Nodes (5): ArtLibrary, FlatMeshBuilder, PlayerBuilds, ProjectSetup, Kind

### Community 8 - "Blink Pattern Tests"
Cohesion: 0.07
Nodes (25): PlayerInputReader, All, Blocked, CompassPressed, CursorLocked, FlashlightPressed, InteractHeld, Live (+17 more)

### Community 9 - "Post-Processing Volume"
Cohesion: 0.13
Nodes (6): HeldPhone, SyncedDay, Threads, Dialog, HasFix, IsRaised

### Community 10 - "Project Setup Entry"
Cohesion: 0.12
Nodes (9): Valley, Bridge, BridgeAxis, BridgeDeck, IndexSize, MainRoad, PowerPoles, Roads (+1 more)

### Community 11 - "Wind Ambience Audio"
Cohesion: 0.08
Nodes (26): dependencies, depth, source, version, dependencies, depth, source, version (+18 more)

### Community 12 - "RetroLit Shader Doc"
Cohesion: 0.09
Nodes (26): dependencies, depth, source, version, dependencies, depth, source, version (+18 more)

### Community 13 - "Hut Screenshot"
Cohesion: 0.09
Nodes (25): dependencies, depth, source, version, dependencies, depth, source, version (+17 more)

### Community 14 - "dependencies"
Cohesion: 0.21
Nodes (4): MapFeatures, HutPosition, PrototypeSceneBuilder, Systems

### Community 15 - "DayNightCycle"
Cohesion: 0.09
Nodes (24): dependencies, depth, source, url, version, dependencies, depth, source (+16 more)

### Community 16 - "com.unity.modules.audio"
Cohesion: 0.09
Nodes (22): com.unity.modules.animation@1.0.0, com.unity.modules.assetbundle@1.0.0, com.unity.modules.audio@1.0.0, com.unity.modules.imageconversion@1.0.0, com.unity.modules.imgui@1.0.0, com.unity.modules.jsonserialize@1.0.0, com.unity.modules.physics@1.0.0, com.unity.modules.terrain@1.0.0 (+14 more)

### Community 17 - "PrototypeSceneBuilder"
Cohesion: 0.10
Nodes (22): depth, source, version, dependencies, depth, source, version, dependencies (+14 more)

### Community 18 - "Dispatcher"
Cohesion: 0.14
Nodes (9): FirstPersonController, IsClimbing, Noclip, NoclipSpeed, Slowdown, Weariness, Ladder, Outward (+1 more)

### Community 20 - "packages-lock.json"
Cohesion: 0.16
Nodes (8): Road, Flat, Heights, Length, RoadKind, Main, Track, Village

### Community 21 - ".BuildHut"
Cohesion: 0.12
Nodes (13): IInteractable, CanInteract, HoldDuration, Prompt, PlayerInteractor, Focus, HoldProgress, SupplyCache (+5 more)

### Community 22 - "MonoBehaviour"
Cohesion: 0.16
Nodes (9): Assignment, Dispatcher, CallDue, HasVoicemail, LineBusy, Open, Ringing, State (+1 more)

### Community 23 - "com.unity.render-pipelines.core"
Cohesion: 0.11
Nodes (19): dependencies, depth, source, url, version, dependencies, depth, source (+11 more)

### Community 25 - "SaveGame"
Cohesion: 0.15
Nodes (8): Bed, Alarm, CanInteract, HoldDuration, Prompt, SaveGame, FilePath, OldFilePath

### Community 27 - "com.unity.mathematics@1.2.1"
Cohesion: 0.12
Nodes (17): dependencies, depth, source, url, version, dependencies, depth, source (+9 more)

### Community 31 - "Road"
Cohesion: 0.16
Nodes (8): Fatigue, Blacked, IsAsleep, Level, Stage, StageName, Tremor, Wear

### Community 32 - "com.unity.modules.uielements@1.0.0"
Cohesion: 0.15
Nodes (10): Tower, All, Climbable, DeckY, Id, Listed, State, TowerState (+2 more)

### Community 34 - ".Button"
Cohesion: 0.19
Nodes (4): RetroCamera, ExtraVignette, Focus, Native

### Community 35 - "PhoneMap"
Cohesion: 0.20
Nodes (7): Flashlight, Charge, IsOn, Item, Battery, SpareLamp, PlayerInventory

### Community 38 - "HeldCompass"
Cohesion: 0.13
Nodes (15): dependencies, depth, source, version, dependencies, depth, source, version (+7 more)

### Community 39 - "Flashlight"
Cohesion: 0.13
Nodes (15): dependencies, depth, source, version, dependencies, depth, source, version (+7 more)

### Community 40 - "com.unity.modules.imageconversion"
Cohesion: 0.14
Nodes (13): runs-on, steps, jobs, checks, name, name, run, uses (+5 more)

### Community 43 - ".BuildWater"
Cohesion: 0.17
Nodes (12): Page, Camera, Home, Lock, Maps, Photos, Recents, Settings (+4 more)

### Community 44 - "RetroCamera"
Cohesion: 0.17
Nodes (12): dependencies, depth, source, version, dependencies, depth, source, version (+4 more)

### Community 46 - "Page"
Cohesion: 0.22
Nodes (6): AlarmClock, CanInteract, HoldDuration, Hour, IsSet, Prompt

### Community 47 - "com.unity.modules.imgui@1.0.0"
Cohesion: 0.18
Nodes (11): dependencies, depth, source, version, dependencies, depth, source, version (+3 more)

### Community 48 - "List"
Cohesion: 0.18
Nodes (10): dependencies, depth, source, version, dependencies, depth, source, version (+2 more)

### Community 49 - "com.unity.modules.ui@1.0.0"
Cohesion: 0.20
Nodes (10): dependencies, depth, source, version, dependencies, depth, source, version (+2 more)

### Community 50 - ".Draw"
Cohesion: 0.20
Nodes (10): dependencies, depth, source, version, dependencies, depth, source, version (+2 more)

### Community 51 - "com.unity.modules.androidjni"
Cohesion: 0.22
Nodes (5): LightFlicker, Note, CanInteract, HoldDuration, Prompt

### Community 52 - "com.unity.modules.animation"
Cohesion: 0.28
Nodes (5): TowerControlPanel, CanInteract, HasLamp, HoldDuration, Prompt

### Community 53 - "com.unity.modules.physics2d"
Cohesion: 0.25
Nodes (8): Signage: Halcrest T-07 - Obehöriga äga ej tillträde, Signage: HALCREST T-01 OBEHÖRIGA ÄGA EJ TILLTRÄDE, Halcrest Facility, Signage: Halcrest T-06, Signage: Halcrest T-09, Location T-06, Sector T-07, Sector T-09

### Community 55 - ".BuildTerrain"
Cohesion: 0.29
Nodes (4): DispatchPhone, CanInteract, HoldDuration, Prompt

### Community 60 - "com.unity.ide.rider"
Cohesion: 0.29
Nodes (7): dependencies, depth, source, url, version, com.unity.nuget.mono-cecil@1.11.6, com.unity.nuget.mono-cecil

### Community 61 - "District 7: Design Notes"
Cohesion: 0.29
Nodes (7): dependencies, depth, source, url, version, com.unity.searcher, com.unity.searcher

### Community 63 - "com.unity.modules.ai"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, url, version, com.unity.ide.rider

### Community 66 - "MarkKind"
Cohesion: 0.50
Nodes (5): District 7: Design Notes, Dispatch, Halcrest Infrastructure, Oskar Berg, Project Version

### Community 67 - "Fyrdata FD 520"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.accessibility

### Community 68 - "Kestrel K6"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.ai

### Community 69 - "Signage: HALCREST T-03 OBEHÖRIGA ÄGA EJ TILLTRÄDE"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.particlesystem

### Community 70 - "Signage: Halcrest T-10 Unauthorized Access Prohibited"
Cohesion: 0.40
Nodes (5): dependencies, depth, source, version, com.unity.modules.wind

### Community 71 - "Signage: HALCREST T-02 OBEHÖRIGA ÄGA EJ TILLTRÄDE"
Cohesion: 0.67
Nodes (3): FYR/OS, Fyrdata FD 520, Hut Computer Screen

### Community 72 - "Signage Plate T-05: HALCREST T-05 OBEHÖRIGA ÄGA EJ TILLTRÄDE"
Cohesion: 0.67
Nodes (3): Kestrel K6, Phone Home Screen, Phone Text Messages

## Knowledge Gaps
- **231 isolated node(s):** `Busy`, `CanInteract`, `HoldDuration`, `Powered`, `Prompt` (+226 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 496 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **59 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `HeldPhone` connect `Post-Processing Volume` to `Project Files & Design`, `Scene Builder Geometry`, `UI & Retro Screen Setup`, `Interaction & Input`, `Towers & Beacon Lights`, `Player Movement & Ladders`, `Player Rig & Lights`, `Blink Pattern Tests`, `.Format`, `.SurfaceHeight`, `Vector2`, `Fatigue`, `.Button`, `Forest`, `.BuildWater`, `.BuildInterface`, `com.unity.modules.androidjni`, `Halcrest Facility`, `com.unity.modules.particlesystem`?**
  _High betweenness centrality (0.113) - this node is a cross-community bridge._
- **What connects `Busy`, `CanInteract`, `HoldDuration` to the rest of the system?**
  _231 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Project Files & Design` be split into smaller, more focused modules?**
  _Cohesion score 0.0713064713064713 - nodes in this community are weakly interconnected._
- **Why does `HutComputer` connect `Scene Builder Geometry` to `Project Files & Design`, `Fatigue`, `UI & Retro Screen Setup`, `Towers & Beacon Lights`, `Player Rig & Lights`, `Blink Pattern Tests`, `Dispatcher`, `com.unity.modules.androidjni`, `.BuildHut`, `MonoBehaviour`, `.Format`, `com.unity.searcher`, `.SurfaceHeight`, `Vector2`?**
  _High betweenness centrality (0.063) - this node is a cross-community bridge._
- **Should `Scene Builder Geometry` be split into smaller, more focused modules?**
  _Cohesion score 0.07075873827791987 - nodes in this community are weakly interconnected._
- **Why does `Phone` connect `Player Movement & Ladders` to `Project Files & Design`, `Scene Builder Geometry`, `com.unity.modules.uielements@1.0.0`, `Fatigue`, `Forest`, `Towers & Beacon Lights`, `com.unity.modules.unitywebrequest@1.0.0`, `Post-Processing Volume`, `com.unity.modules.androidjni`, `SaveGame`, `Transform`, `.Load`, `.SurfaceHeight`, `Vector2`, `Road`?**
  _High betweenness centrality (0.058) - this node is a cross-community bridge._
- **Should `UI & Retro Screen Setup` be split into smaller, more focused modules?**
  _Cohesion score 0.11394230769230769 - nodes in this community are weakly interconnected._