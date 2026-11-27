# Extraction Prototype Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox syntax for tracking.

**Goal:** Deliver a playable Windows prototype with anime character menu, hideout orbit/FPS views, and test-map round trip.
**Architecture:** Three Unity scenes share a persistent navigation controller. UI overlays 3D environments; scene-local movement and camera controls are destroyed on transition. An editor builder assembles and saves reproducible scene content from imported assets.
**Tech Stack:** Unity 6000.3.28f1, C#, URP, uGUI, Unity Test Framework.
**Spec:** ../specs/2026-11-15-extraction-prototype-design.md (approved 2026-11-15).

## Global Constraints
- Windows single player; Chinese labels “藏身处” and “进入”.
- Free anime character and stylized weapon assets with source/license records.
- Hideout orbit view switches to FPS; gameplay systems excluded.
- Reuse the current new workspace; no existing project to isolate.

## Review Focus
- Double clicking Start cannot create overlapping loads (Task 2).
- Esc and scene changes restore appropriate cursor and input state (Task 3).
- Repeated round trips leave one player and Audio Listener (Task 4).
- Camera switch near furniture must not move the player into colliders (Task 3).
- Chinese glyphs and menus remain readable at 1280×720 (Task 4).

### Task 1: Editor, project and licensed art
Files: Nightfall/Packages/manifest.json, Nightfall/ProjectSettings/*, Nightfall/Assets/Art/*, Nightfall/Assets/Fonts/*, docs/asset-sources.md, .gitignore.
Produces: importable URP project and source/license records; character and weapon prefab paths recorded after import.
- [ ] Install editor and create URP project, add CLI Pipeline package, open and verify readiness.
- [ ] Fetch free anime character, stylized rifle and open-license Chinese font; inspect package licenses and formats.
- [ ] Import and inspect materials, rig and pose; replace incompatible Blender shaders with Unity materials.
- [ ] Initialize local Git branch codex/first-prototype and verify generated folders ignored.

### Task 2: Menu and navigation
Files: Assets/Scripts/Flow/NavigationState.cs, SceneFlow.cs, Assets/Scripts/UI/MenuView.cs, Assets/Editor/PrototypeBuilder.cs, Assets/Tests/EditMode/NavigationTests.cs.
Interfaces: NavigationState.TryBegin(string scene): bool; Complete(): void; SceneFlow.Load(string scene): void.
- [ ] Test duplicate transition rejection and transition release before implementation; confirm failing result.
- [ ] Implement state gate, async loading overlay, menu/map-selection UI and builder entry point PrototypeBuilder.BuildAll().
- [ ] Create MainMenu, Hideout and TestMap scenes; main menu includes posed character and weapon.
- [ ] Run EditMode tests; verify two menu entries and visible loading progress.

### Task 3: Hideout and map controls
Files: Assets/Scripts/Player/FirstPersonMotor.cs, Assets/Scripts/Player/HideoutCamera.cs, Assets/Scripts/UI/PauseMenu.cs, Assets/Scripts/World/ReturnPoint.cs.
Interfaces: FirstPersonMotor.SetInputEnabled(bool); HideoutCamera.SetFirstPerson(bool); ReturnPoint invokes SceneFlow.Load("MainMenu").
- [ ] Build room shell, colliding furniture and camera bounds. Add FPS movement and orbit camera without teleporting player on view changes.
- [ ] Add V/view button, Esc pause, return menu, map return zone with E interaction.
- [ ] Verify repeated camera switching, furniture collisions, pause and focus/cursor recovery in Play mode.

### Task 4: Integration and Windows build
Files: Assets/Tests/PlayMode/FlowSmokeTests.cs, Assets/Editor/BuildPlayer.cs, README.md, docs/verification.md.
- [ ] Run automated two-round scene transitions asserting active scene, one player and one Audio Listener; inspect live Play mode advancing frames.
- [ ] Inspect menu, room and map screenshots at 1280×720; verify Chinese font rendering and character/weapon visual style.
- [ ] Build Windows executable, launch and verify main menu and round trip; report anything not actually tested.
- [ ] Fresh final code review, fix material findings, run relevant tests and commit local result.
