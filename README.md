# DragonHoard

A 3D dragon flight game, made as an individual project for a university computer graphics course.

You fly a textured dragon over a volcanic landscape of lava fields and erupting volcanoes, under a smoky red sky. Collect **15 gold coins within 3 minutes** to win. Guard dragons protect some of the gold: they chase you and breathe fire. The volcanoes and lava pools launch lava bombs at you. Pick up energy orbs to breathe fire and knock out the guards. If your health or your time runs out, the game is over.

## Features

- Free flight with banking turns, climbing, diving and speed control; the dragon slides up the volcano slopes instead of passing through them.
- Two switchable cameras: a smooth third-person follow camera and a first-person view from the dragon's head.
- A textured dragon model loaded from a COLLADA (`.dae`) file with a custom reader. The same model is used for the guards, with a second UV set and texture.
- A volcanic world: a skybox, a tiled rock ground, four volcanoes, and flowing, glowing lava pools and craters.
- Collectibles: floating, spinning gold coins and pulsing energy orbs.
- Guard dragons driven by a state machine (patrol → chase → return, and stunned when hit). They shoot purple fireballs while chasing.
- Lava bombs from craters and lava pools that follow ballistic arcs. They aim at the player when the player is close, and they also knock out guard dragons (NPC–NPC interaction).
- Fire breath: animated, camera-facing fire sprites with additive blending.
- ImGui HUD showing gold, health, energy, time and a lava warning, plus win and lose screens and restart.

## Controls

| Key | Action |
|---|---|
| A / D | Turn left / right (the dragon banks) |
| W / S | Climb / dive |
| Left Shift / Left Ctrl | Speed up / slow down |
| Space | Breathe fire (costs 1 energy) |
| C | Switch camera (follow / first-person) |
| F1 | Show or hide the controls and debug window |
| R | Play again (after the game ends) |

## Rules

| | |
|---|---|
| Goal | 15 gold (out of 25 on the map) within 180 s |
| Health | 100. Lava costs 25/s when flying lower than 4 units above it. A lava bomb costs 25, an enemy fireball 15, and touching a guard 20 (at most once per 1.5 s). |
| Energy | Up to 3, one per orb. Each fireball knocks a guard out for 6 s. |
| Guards | Detect you within 35 units, chase you up to 70 units from the coin they guard, and shoot within 30 units |
| Lava bombs | Every 3–6 s from each crater and every 4–8 s from each lava pool. They aim at you within 120 units. |

## Building and running

Requirements: the .NET 11 SDK and a GPU with OpenGL 3.3. The game was developed on Windows with Visual Studio 2026.

```bash
# run the game
dotnet run --project DragonHoard/DragonHoard.csproj

# run the unit tests (131 tests)
dotnet test DragonHoard.Tests/DragonHoard.Tests.csproj
```

Or open `DragonHoard/DragonHoard.slnx` in Visual Studio and start the `DragonHoard` project. All shaders, models and textures are embedded resources, so no extra files need to be copied next to the executable.

## Tech stack

- C# / .NET 11
- OpenGL 3.3 via Silk.NET 2.23 (windowing, input, math)
- Dear ImGui via Silk.NET.OpenGL.Extensions.ImGui for the HUD
- StbImageSharp for loading textures
- xUnit for the tests

## Project structure

| Folder | Contents |
|---|---|
| `DragonHoard/Core` | `Game`: window events, update and render loop, wiring |
| `DragonHoard/Assets` | `ResourceLoader` (embedded resources), `ColladaReader` |
| `DragonHoard/Rendering` | `Mesh`, `ShaderProgram`, `Texture`, `Skybox`, `SpriteRenderer`, procedural `Primitives`, `MeshTools` |
| `DragonHoard/Rendering/Cameras` | follow, first-person and orbit cameras |
| `DragonHoard/Gameplay` | flight model, world layout and bounds, game state, pickups, lava, guard dragons, projectiles, volcano launchers, combat |
| `DragonHoard/UI` | ImGui HUD and text formatting |
| `DragonHoard/Shaders` | GLSL: `lit` (Phong), `glow` (emissive, flowing lava), `skybox`, `sprite` (billboards) |
| `DragonHoard/Resources` | model, textures, skyboxes |
| `DragonHoard.Tests` | unit tests for all GL-independent logic |

The game rules live in plain C# classes with no OpenGL dependency, so they are covered by unit tests. `Game` only connects them and draws the scene.

## Graphics techniques

- Phong lighting with a normal matrix, plus two-sided lighting for the dragon's single-sided wing membranes
- Textures with mipmaps, repeat or clamp-to-edge wrapping, and texture tinting
- Skybox from a 4×3 cross image, using the `.xyww` depth trick and a view matrix with the translation removed
- COLLADA loading: scene node transforms, skinned meshes in bind pose (`instance_controller` with `bind_shape_matrix`), Z-up to Y-up conversion, UV set selection
- Procedural meshes: sphere, cylinder, frustum (the volcanoes), disk, quad
- Emissive shader with time-based UV scrolling and pulsing for the lava; polygon offset against z-fighting
- Camera-facing billboard sprites with sprite-sheet animation and additive blending, drawn after the skybox with depth writes disabled

## Assets and credits

- Dragon model and fire sprites: "Black Dragon Rigged and Game Ready" from [free3d.com](https://free3d.com)
- Rock texture: [Rock 035 by ambientCG](https://ambientcg.com/a/Rock035) (CC0)
- Lava texture: "Lava 13" from [ShareTextures](https://www.sharetextures.com) (CC0)
- Skybox: _source to be added_
