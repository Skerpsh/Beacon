# Graph Report - Beacon  (2026-12-11)

## Corpus Check
- Corpus is ~9,127 words - fits in a single context window. You may not need a graph.

## Summary
- 247 nodes · 546 edges · 14 communities (4 shown, 10 thin omitted)
- Extraction: 99% EXTRACTED · 1% INFERRED · 0% AMBIGUOUS · INFERRED: 7 edges (avg confidence: 0.85)
- Token cost: 4,843 input · 1,799 output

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
- Project Setup Entry
- Wind Ambience Audio
- RetroLit Shader Doc
- Hut Screenshot

## God Nodes (most connected - your core abstractions)
1. `PrototypeSceneBuilder` - 42 edges
2. `PlayerInputReader` - 26 edges
3. `FirstPersonController` - 17 edges
4. `Tower` - 16 edges
5. `TowerControlPanel` - 16 edges
6. `ArtLibrary` - 15 edges
7. `RetroCamera` - 14 edges
8. `BeaconLight` - 13 edges
9. `PlayerInteractor` - 12 edges
10. `Hud` - 10 edges

## Surprising Connections (you probably didn't know these)
- `Tower Screenshot` --references--> `BeaconGlow Shader`  [INFERRED]
  docs/images/tower.png → README.md
- `Beacon README` --references--> `Beacon Design Notes`  [EXTRACTED]
  README.md → docs/DESIGN.md
- `PrototypeSceneBuilder` --references--> `ArtLibrary`  [EXTRACTED]
  Assets/_Project/Scripts/Editor/PrototypeSceneBuilder.cs → Assets/_Project/Scripts/Editor/ArtLibrary.cs
- `TowerControlPanel` --implements--> `IInteractable`  [EXTRACTED]
  Assets/_Project/Scripts/Runtime/World/TowerControlPanel.cs → Assets/_Project/Scripts/Runtime/Interaction/IInteractable.cs
- `Hud` --references--> `PlayerInteractor`  [EXTRACTED]
  Assets/_Project/Scripts/Runtime/UI/Hud.cs → Assets/_Project/Scripts/Runtime/Interaction/PlayerInteractor.cs

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Retro Rendering Pipeline** — assets_project_scripts_runtime_rendering_retrocamera, assets_project_shaders_retroscreen, assets_project_shaders_retrolit [EXTRACTED 1.00]
- **Decoupled Gameplay State** — assets_project_scripts_runtime_world_tower, assets_project_scripts_runtime_world_beaconlight [EXTRACTED 0.90]

## Communities (14 total, 10 thin omitted)

### Community 0 - "Project Files & Design"
Cohesion: 0.09
Nodes (12): BeaconGlow Shader, RetroScreen Shader, Beacon.EditorTools, Beacon.Player, Beacon.Rendering, Beacon.UI, Beacon.World, Beacon.Interaction (+4 more)

### Community 3 - "Interaction & Input"
Cohesion: 0.09
Nodes (16): IInteractable, CanInteract, HoldDuration, Prompt, PlayerInteractor, Focus, HoldProgress, PlayerInputReader (+8 more)

### Community 4 - "Towers & Beacon Lights"
Cohesion: 0.12
Nodes (13): BeaconLight, Powered, Tower, Id, Listed, State, TowerState, Failed (+5 more)

### Community 6 - "Player Movement & Ladders"
Cohesion: 0.18
Nodes (5): FirstPersonController, IsClimbing, Ladder, Outward, TopY

## Knowledge Gaps
- **29 isolated node(s):** `Prompt`, `CanInteract`, `HoldDuration`, `Focus`, `HoldProgress` (+24 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 73 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **10 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `PrototypeSceneBuilder` connect `Scene Builder Geometry` to `Project Files & Design`, `UI & Retro Screen Setup`, `Procedural Art Library`, `Player Rig & Lights`, `Post-Processing Volume`, `Wind Ambience Audio`?**
  _High betweenness centrality (0.244) - this node is a cross-community bridge._
- **What connects `Prompt`, `CanInteract`, `HoldDuration` to the rest of the system?**
  _29 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Project Files & Design` be split into smaller, more focused modules?**
  _Cohesion score 0.09246088193456614 - nodes in this community are weakly interconnected._
- **Why does `PlayerInputReader` connect `Interaction & Input` to `Project Files & Design`, `UI & Retro Screen Setup`, `Player Movement & Ladders`, `Player Rig & Lights`?**
  _High betweenness centrality (0.154) - this node is a cross-community bridge._
- **Should `UI & Retro Screen Setup` be split into smaller, more focused modules?**
  _Cohesion score 0.08143939393939394 - nodes in this community are weakly interconnected._
- **Why does `BeaconLight` connect `Towers & Beacon Lights` to `Project Files & Design`, `Scene Builder Geometry`, `Blink Pattern Tests`, `Player Rig & Lights`?**
  _High betweenness centrality (0.104) - this node is a cross-community bridge._
- **Should `Interaction & Input` be split into smaller, more focused modules?**
  _Cohesion score 0.08866995073891626 - nodes in this community are weakly interconnected._