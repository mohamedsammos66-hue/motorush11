# Moto Rush 3D

A third-person 3D motorcycle racing game made in **Unity (C#)** for **CSC 317 Computer Graphics & Visualization, EJUST**.

**Team:** Mohamed Sameh (320240003), Youssef Wael (320240038)

Race 3 laps around the circuit before the timer runs out and beat 3 AI rivals. Grab blue nitro crystals and dodge the swinging barriers and rolling barrels. Banners all around the track remind you: **IN DR. HATABA WE TRUST**.

---

## How to run

1. Install **Unity Hub** and **Unity 6** (the project was made with Unity 6000.7, URP).
2. Download this repository: **Code → Download ZIP** and extract it, or `git clone` it.
3. In Unity Hub, click **Add → Add project from disk** and select the extracted folder.
4. Open the project, open `Assets/Scenes/SampleScene`, and press **Play** ▶.

The game code is in `Assets/MotoRush/`. To use it in another Unity project, copy that folder into the project's `Assets` folder.

You don't need to set up the scene. `GameBootstrap` starts the game automatically, and `GameManager` builds the whole world from code: track, lights, bikes, camera and HUD.

> The hand-written **Blinn-Phong shader** for the bike paint is used with the Built-in Render Pipeline. In URP the bike uses URP/Lit, which looks similar.

**To build an .exe:** go to File → Build Settings, click *Add Open Scenes*, then *Build*.

---

## Controls

| Key / mouse | Action |
|---|---|
| W / ↑ | Throttle |
| S / ↓ | Brake / reverse |
| A / D or ← / → | Steer (the bike leans) |
| Mouse | Look around / orbit the camera |
| Space | Nitro boost |
| C | Switch camera: chase ↔ helmet (first-person) |
| R | Respawn at the last checkpoint |
| Left click | Horn |
| Esc / P | Pause |
| Mouse click on buttons / Enter | Menus |

---

## How the course requirements are covered

| Requirement | Where in the game | Code |
|---|---|---|
| 3D world | Circuit with road, curbs, walls, grandstand with crowd, trees, lamps, banners, ramps | `TrackBuilder.cs` |
| Geometric objects | Primitive shapes (cube, sphere, cylinder, capsule, quad) plus **custom meshes** for the road, curbs and walls | `TrackBuilder.Strip()` |
| Transformations | Translate / rotate / scale for every part of the bikes and the world; model hierarchy (bike → lean pivot → wheels) | `BikeVisual.cs` |
| Camera system | Third-person chase camera with mouse orbit, first-person helmet camera, smooth follow | `BikeCamera.cs` |
| Projection | Perspective camera; the field of view widens with speed and nitro | `BikeCamera.LateUpdate()` |
| Lighting | Directional sun with soft shadows, point lights on lamp posts, spot-light headlight, trilight ambient, fog | `GameManager.SetupLighting()` |
| Shading | Hand-written **Blinn-Phong** per-pixel shader; PBR materials with different metallic/smoothness (chrome, rubber, paint); emissive glow | `MotoRushBlinnPhong.shader`, `MaterialFactory.cs` |
| Textures | Asphalt with lane lines, grass, curbs, walls, hazard stripes, checkered start line, Dr. Hataba banners, all generated in code with UV mapping | `TextureFactory.cs` |
| User interaction | Keyboard driving, mouse look, mouse clicks (menus, horn), nitro, respawn, camera switch, pause | `GameInput.cs` |
| Animation | Spinning wheels, leaning into turns, rotating and bobbing pickups, swinging pendulum barriers, rolling barrels, AI riders, crash fall, particles | `BikeVisual.cs`, `BoostPickup.cs`, `SwingingBarrier.cs`, `RollingBarrel.cs` |
| Physics | Rigidbody sphere: gravity, ramp jumps, wall collisions, tyre grip, triggers | `BikeController.cs` |
| Game mechanics | 3 laps, countdown timer, checkpoints, race position, score, saved best time, win/lose screens | `GameManager.cs` |
| Extra features | AI rivals, nitro, particle smoke and dust, synthesized engine sound (pitch follows speed), mini-map, crash camera shake | `AIRider.cs`, `BikeEffects.cs`, `GameAudio.cs`, `RaceHUD.cs` |

---

## Project structure

```
Assets/MotoRush/
├── Resources/
│   └── MotoRushBlinnPhong.shader   Blinn-Phong lighting shader
└── Scripts/
    ├── Core/          GameBootstrap, GameManager (states & rules), GameInput, UnityCompat
    ├── Track/         TrackPath (Catmull-Rom spline), TrackBuilder (world generation)
    ├── Vehicle/       BikeController (player physics), BikeVisual (model + animation), AIRider
    ├── Gameplay/      BoostPickup, Hazard, SwingingBarrier, RollingBarrel
    ├── CameraSystem/  BikeCamera
    ├── Visuals/       TextureFactory, MaterialFactory, BikeEffects (particles)
    ├── Audio/         GameAudio (procedural sounds)
    └── UI/            RaceHUD (menus, HUD, mini-map)
```

## Tuning

- Track shape: `GameManager.ControlPoints` and `TrackScale`.
- Number of laps and the timer: `GameManager.Laps` and `TimeLimit`.
- Bike handling: the public fields at the top of `BikeController`.
- Rival speeds: the `AddRival(...)` calls in `GameManager.Awake()`.
- Banner texts: `TrackBuilder.BannerTexts`.
