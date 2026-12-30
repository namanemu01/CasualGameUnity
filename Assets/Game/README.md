# Casual Game Project Notes

This document records the current project direction and implementation status. It is the project's memory for future conversations. Game requirements are still being refined, so newer confirmed requirements should update this document instead of being treated as fixed assumptions.

## Project Goal

Create a casual mobile game that can be completed, packaged, and eventually published on Douyin. The long-term business direction is IAA, but advertising, stamina economy, publishing integration, and final art are not part of the current prototype stage.

The player helps an OC return home. The player solves each level by rotating pipe tiles until a route connects the starting side to the home side. When the route stays connected for two seconds, the system confirms success and the OC walks home.

The game is intended for portrait mobile screens. The current reference resolution is 1080 x 1920. The project uses Unity 2022.3.55f1c1 LTS, a 3D Built-in project, and an orthographic camera for 2D-style gameplay.

## Confirmed Gameplay Direction

- The main board is made from pipe tiles arranged in a grid.
- The player clicks a tile to rotate it 90 degrees clockwise.
- Each tile currently allows at most three rotations per attempt.
- A route must connect the entrance cell to the home exit cell. Both are configured per board, so the route is not restricted to a straight line.
- The route must remain connected for two seconds before success is triggered.
- After success, the OC follows the solved route and reaches home.
- A level is expected to take about 30 seconds to 3 minutes, with later levels becoming more difficult.
- Board size should not be permanently limited to 3 x 3. Later levels may use more rows and columns.
- The rotation limit per tile is provisional and it belongs to the level data, not to the tile code. It currently defaults to three rotations, and a later level may allow a different number.
- The first content batch targets 20 levels. Levels must be produced and checked with an automated solvability tool instead of being hand-verified, because manual checking does not scale and silently ships unsolvable levels.
- Art direction is 2D style. Final visuals will be sprites. The current 3D primitives are temporary scaffolding.
- Board size grows with progress inside the first batch. Read here as: levels 1 to 8 use 3 x 3, levels 9 to 18 use 4 x 4, and levels 19 to 20 use 5 x 5. The user described the switches as "after level 8" and "after level 18", so confirm the exact switch points before treating the content as final.
- Long-term content plan (confirmed 2026-11-03): about 1000 levels in total. Levels 1 to 50 use 3 x 3, levels 51 to 200 use 4 x 4, and from level 201 onward the board grows by one row and one column every 100 levels (201-300 is 5 x 5, 301-400 is 6 x 6, and so on, reaching about 12 x 12 near level 1000). Open question to revisit when production reaches large boards: whether 10+ columns are still playable on a phone screen, since tiles become very small; the curve may need a cap or a different growth scheme.
- Even-sized boards have no single middle row, so entrance and exit placement must be chosen deliberately per level instead of falling back to a middle row.
- Each attempt is expected to consume stamina, with stamina recovering over time. This is a later system, not part of the current prototype.
- Reference direction: the pipe-rotation puzzle feeling of `Where's My Water?`, plus the character progression feeling of `Slime - Isekai Learning`.

## Current Prototype Scope

The core interaction is verified and playable. The project is now being transformed into a standard commercial casual-game framework: level layout stays data-driven (JSON), the board is still assembled at runtime, but every visual is rendered from SpriteRenderers fed by art slots (prefab fields), never from hard-coded primitive meshes. Formal UI, final art, OC design, effects, audio, advertising, and publishing features will be replaced or added later.

### Commercial framework status (this transformation, in progress)

- `PipeCell` renders via SpriteRenderer children (`TileBackground`, `Arm_Up/Down/Left/Right`, `Arm_Center`). The three sprite fields on the component are the art slots: drop a real image into each slot and the placeholder is replaced without touching code. The default and connected pipe colors are serialized Color fields, adjustable in the Inspector.
- `PlaceholderSpriteFactory` generates simple placeholder textures at runtime only when a slot is empty, so the game is always playable before final art exists. Placeholders are never written to disk and never override assigned art.
- `BoardGenerator` has three prefab slots: `Entrance Marker Prefab`, `Home Marker Prefab`, `Character Prefab`. When a slot is empty the generator builds a sprite-based placeholder; when a prefab is assigned it is instantiated instead. Marker prefabs should face local +X toward the board interior (the generator rotates the root for you). The character prefab should carry the `OCCharacter` script and a child named `Visual` holding its sprites.
- `OCCharacter` reuses a child named `Visual` from its prefab when present, so a real character prefab fully replaces the placeholder.
- Levels load from `Resources/Levels/levels.json` at runtime; the twenty built-in levels remain in `LevelLibrary` as a fallback if the JSON is missing or broken. Note `Data/Levels/levels.json` is currently an identical duplicate of the Resources copy - keep one source of truth later.
- UGUI screen controllers exist (`ScreenController`, `StartScreenController`, `HudController`, `LevelSelectScreenController`, `VictoryScreenController`, `GameSaveSystem`) but the scene has no Canvas yet. Building the Canvas and wiring the screens is the next editor task.

Implemented now:

- `MainScene` contains `GameRoot` and `PuzzleBoard`.
- `BoardGenerator` creates the board at runtime from one `PipeCell` prefab.
- Board size, entrance, exit, tile shapes, initial rotations, and the rotation budget all come from level data. Cell size, gap, and the tile prefab stay on `BoardGenerator` because they are the same for every level.
- `LevelDefinition` holds one level: its size, every tile's shape and starting rotation, the entrance and exit, and the rotation budget. `LevelLibrary` supplies the built-in levels.
- A level is authored as text: one string per row for shapes (`S` straight, `C` corner, `T` tee, `X` cross) and one parallel string per row for starting rotations (`0` to `3`). The first text line is the top row of the board.
- `LevelDefinition.TryCreate` validates the text and reports a readable reason instead of failing silently.
- `PipeDefinitions` holds the direction and shape enums plus shared direction math such as opposite direction, grid offset, and marker angle.
- `PipeCell` supports straight, corner, tee, and cross pipe definitions.
- Clicking a pipe rotates it clockwise and stops once the level's rotation budget is used up.
- Resetting a level returns every tile to the level's starting rotations, not to a hard-coded zero degrees.
- Twenty built-in levels exist: levels 1 to 8 are 3 x 3, levels 9 to 18 are 4 x 4, and levels 19 to 20 are 5 x 5. Levels 1 and 2 are the original teaching pair; levels 3 to 20 were produced by an offline generator script and then confirmed by the real C# `LevelValidator` run through Unity's Mono outside the editor. Verified minimum rotations rise monotonically from 3 clicks on level 1 to 21 clicks on level 20.
- `LevelValidator` answers whether a level can be solved at all and reports the minimum number of tile rotations it takes. It searches over "cell plus entry direction" states rather than plain cells, because "can this be solved" is a different question from "is it connected right now".
- `LevelLibrary` runs the validator over every level as soon as the library loads and logs one summary line, so an unsolvable level shows up as a red error instead of silently shipping.
- `PipeShapeUtility` is the single source of truth for which openings each shape has. Both `PipeCell` and `LevelValidator` call it, so the tile logic and the validator can never disagree.
- `BoardPathChecker` runs a breadth-first search from the entrance cell to the exit cell every frame, walking only through pipe openings that match on both sides of a seam.
- Only the tiles that actually take part in the route are highlighted in green while the two-second timer is running.
- The search is not limited to one row: it follows turns, so irregular routes work as soon as corner or tee pipes are used.
- `OCCharacter` is a temporary generated placeholder that follows the solved route from the entrance to the home marker after success.
- `GameStateController` supports playing and level-complete states.
- The prototype has a restart path for replaying the current level.
- The HUD title shows the current level number and name, and the victory dialog offers a next-level button when another level exists.
- A temporary start screen is shown in `MainMenu` state. Its button enters the current test level and unlocks the board.
- All newly written or modified C# scripts include detailed Chinese comments for learning.

## Known Prototype Limitations

- Levels load from `Resources/Levels/levels.json`; a built-in copy in `LevelLibrary` is only a fallback for a missing or broken file.
- The validator proves solvability but does not measure how hard a level feels. Minimum rotation count is only a rough proxy, so the difficulty curve is still a judgement call.
- The current pipe, marker, and OC visuals are runtime placeholder sprites from `PlaceholderSpriteFactory`, not final art. Replace them by assigning real sprites to the prefab slots.
- The current HUD is only a prototype and is not final UI.
- The UGUI screens are written but not wired into the scene yet; there is no Canvas in `MainScene`.
- Failure detection, dead-end/solution analysis, stamina recovery, level selection, save data, IAA advertising, analytics, and publishing configuration are not finished.

## Development Order

Work in small playable steps and verify each step in Unity before adding the next one:

Already done: tile rotation and route detection, general path traversal for irregular routes and variable board sizes, level data, and the first batch of twenty validator-checked levels.

Next up:

1. Add failure rules and a reliable restart flow.
2. Add a proper route animation, entrance, home, and OC presentation.
3. Replace placeholder geometry with final 2D art and UI. Reminder: R2 and R3 apply, read them before writing any UI code.
4. Add level progression, stamina, save data, audio, effects, and mobile performance checks. Reminder: R1 is due here, teach backend and database decisions before writing any server code.
5. Add IAA advertising and publishing integration only after the core game loop is stable. Reminder: R1 may be due again for server-side ad verification.

Level production recipe for future batches: mirror `PipeShapeUtility` plus `LevelValidator` in a throwaway script, generate a random self-avoiding walk from entrance to exit, assign shapes that cover the path's openings, scatter decoy tiles, scramble rotations, and keep candidates whose verified minimum click count lands in the target range for that difficulty slot. Always re-check the final C# data with the real `LevelValidator` (the Mono shim probe) because the generator's mirror can drift from the real rules.

Play-mode confirmation is still pending for the whole chain: the solved-route search on a level that turns, and the level-to-level switching.

## Requirements Backlog and Reminders

These are user-confirmed requirements that are not implemented yet. They are recorded here so a later session picks them up, and the user must be reminded when the matching step starts. The step names below match the Development Order list, not fixed numbers.

### R1. Backend and database teaching (due at "level progression and save data" and again at "publishing integration")

The user is weak in backend and database work and explicitly asked to be taught configuration and implementation details when those steps arrive. Do not silently build a server. Teach first, then build it together with the user.

Subjects to cover when this item comes up:

- Whether this game needs a backend at all. Most of it can stay offline: saves are local, level data is static JSON on a CDN, analytics come from the mini-game platform, and login uses the platform account. A hand-written server plus database is probably unnecessary and should be argued for before being added.
- The difference between hosting static files and running a backend service. Hosting a JSON file is not a backend.
- HTTP basics: request, response, status codes, timeout, retry, and idempotency.
- Why the client cannot be trusted, and why rewarded-ad grants are safer when verified server-side.
- Database basics: relational versus document versus key-value stores, when each fits, primary keys, indexes, unique constraints, and idempotency keys.
- Managed cloud services versus a self-hosted server, including the real cost of operations.
- Secrets must live on the server and never inside the client build.

Reminder marker: when starting "level progression and save data", tell the user that R1 is due before any server code is written.

### R2. Replaceable UI and art (applies from "replace placeholder geometry with final art and UI" onward)

The user will produce their own UI art and insert it later. Every interface must therefore be built so that art can be swapped without touching code.

Rules to follow:

- Build UI with UGUI plus TextMeshPro, one prefab per screen under `UI/Screens`, reusable parts under `UI/Widgets`.
- Logic scripts only hold control references through `[SerializeField]`. No hard-coded colors, sizes, positions, or sprite names in code.
- Panel backgrounds must use 9-slice (Sprite Border) sprites so they stretch without distortion.
- Layout must rely on anchors, Layout Groups, and Content Size Fitters so replacing an image does not break the layout.
- Replacing art must mean "swap the Sprite field on an Image", nothing more.
- Deliver an art hand-off checklist per screen: which images are needed, their sizes, whether each needs 9-slice borders, and which button states are required (normal, pressed, disabled).

Reminder marker: when starting "replace placeholder geometry with final art and UI", produce the art hand-off checklist and agree on naming before writing UI code.

### R3. Login screen, login scene, and its art are user-made (coordinate before "replace placeholder geometry with final art and UI")

The user will build the login screen, its scene, and its art personally. Coordinate instead of inventing it. Points that affect their design:

- Mini-games normally expose a single entry scene. Recommended approach: one scene plus screen prefabs that are activated and deactivated, instead of multiple Unity scenes.
- Chinese mini-game compliance expects a visible privacy policy and user agreement entry, usually a checkbox before entering the game. Their layout must reserve room for it.
- Confirm the agreed reference resolution (1080 x 1920), safe-area handling for notched and rounded screens, and the exact image list before they start drawing.

Reminder marker: when starting "replace placeholder geometry with final art and UI", open a coordination round with the user about the login screen before implementing anything there.

### R4. Lua evaluation (decision record, not planned work)

Some Unity games use Lua for hot updates. Decision for this project: do not introduce Lua. Levels are data rather than code, so new content ships as data without a code update. Mini-game platforms also push new versions quickly, which removes most of the pressure that makes code hot-update valuable. Revisit only if this becomes a long-running online service with frequent logic changes.

Reminder marker: none. This is recorded so the question does not need to be re-argued later.

Do not make final gameplay decisions that have not been confirmed. When a requirement changes, update this README and the relevant implementation together.

## Folder Layout

- `Scripts/Runtime`: reusable game flow and systems
- `Scripts/Gameplay`: pipe puzzle mechanics and character gameplay
- `Scripts/UI`: screen-level UI controllers such as the start menu
- `Scripts/Systems`: reusable systems that are not tied to one specific puzzle
- `Prefabs`: reusable scene objects
- `Prefabs/Characters`: reusable character prefabs
- `Prefabs/Gameplay`: reusable puzzle gameplay prefabs
- `Prefabs/UI`: reusable UI prefabs
- `Art`: sprites, models, materials, and visual effects
- `Art/Characters`: character art and animations
- `Art/Environment`: background and environment art
- `Art/Materials`: shared materials and shaders
- `Art/VFX`: particles and visual effects
- `UI`: menus and HUD assets
- `UI/Screens`: screen-level UI layout assets
- `UI/Widgets`: reusable UI components
- `Audio`: music and sound effects
- `Audio/Music`: background music
- `Audio/SFX`: interaction and feedback sound effects
- `Data`: level and balance data
- `Data/Levels`: level definitions and progression data
- `Data/Configs`: global tuning and configuration data

## Important Files

- `Assets/Scenes/MainScene.unity`: current prototype scene
- `Assets/Game/Prefabs/PipeCell.prefab`: reusable pipe tile prefab
- `Assets/Game/Scripts/Gameplay/BoardGenerator.cs`: runtime board creation
- `Assets/Game/Scripts/Gameplay/PipeCell.cs`: pipe shape, rotation, and connection data
- `Assets/Game/Scripts/Gameplay/PipeDefinitions.cs`: direction and shape enums plus shared direction math
- `Assets/Game/Scripts/Gameplay/BoardPathChecker.cs`: route checking and success flow
- `Assets/Game/Scripts/Gameplay/OCCharacter.cs`: temporary OC movement and celebration
- `Assets/Game/Scripts/Runtime/GameState.cs`: global game state
- `Assets/Game/Scripts/Runtime/GameUI.cs`: temporary prototype HUD
- `Assets/Game/Scripts/UI/StartMenuUI.cs`: temporary start screen and MainMenu-to-Playing transition
