# Empire State Visit, Stage 4: The 102nd Floor and the View to the Horizon — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** From the 86th-floor observatory, the player (and the corgi) rides a small elevator to the 102nd floor: a narrow glass room with floor-to-ceiling windows on every side, at the top of the crown. From up high the haze thins and the view reaches the horizon: the Hudson with New Jersey to the west, the East River with Brooklyn and Queens to the east, Central Park to the north, and downtown with One World Trade and the harbour to the south. It works by day and by night.

**Architecture:** A third car, `SkyElevator`, on the existing two-stop `Elevator`, lives in the City scene beside the shuttle. It runs from the pavilion core's north face (86) to the `Empire102` scene, which is built in code like `Empire80`/`Empire86`. The crown's top tier gets a close-up exterior with a window band (detail level of detail) and stays a plain block in the distant levels, following the pavilion's pattern. `AltitudeView` is a pure function of camera height. `AltitudeLook` (on the Main Camera) raises the far clip just before rendering, after Cinemachine has pushed its lens. `DayCycle.Sample` takes the height, so its fog thins with altitude and still blends through sunset and night. The horizon is a cheap ring built in the editor:
- `HorizonPlan` (pure, testable) decides where land, water and park lie;
- `HorizonBuilder` lays the ground as east-west strips cut at the shores, plus low-detail `FarFacade` masses;
- the city's asphalt shrinks to exactly the skyline ring, so no two ground surfaces overlap (that would z-fight at distance).

**Tech Stack:** Unity 6000.6.11f1, URP, WebGL, Cinemachine 3, NUnit edit-mode tests, the `unity` CLI.

**Deliberate deviation from the spec:** the spec says the far clip grows to 8 km and the ring reaches about 8 km. With fog at a third of its density, 12% of the ground's colour still shows at 8 km. From 380 m up, that leaves a visible edge where the ground ends against the sky. This plan grows the far clip to **12 km** and lays the ground (just flat strips, almost free) out to 12 km, where only 4% shows. Buildings still stop at about 7 km. The fog still falls to a third.

**Geography note:** the map is squeezed (One World Trade already stands 1.8 km south of the Empire State, not 4.5 km). The horizon follows the same squeeze: the Hudson starts 40 m past the skyline ring's west edge, the East River 40 m past its east edge, and Manhattan's tip is 2.1 km south of the ring.

## Global Constraints

- Commit author is **Anonymous <anonymous@example.com>**: `git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "..."`. No real name anywhere.
- Stage files by explicit path. Never `git checkout -- .` or a broad clean.
- Never commit Editor side effects. Restore each by name:
  - the animator controllers (Corgi, `Life/Anim/*`, `Guests/Anim/*`, and `Player/PlayerAnimator.controller`);
  - the Awning1/2/4, Hair and Tie `.mat` files;
  - the `City_*` probes and `LobbyProbe`;
  - `PostProcess.asset` and its meta;
  - the TMP fallback font;
  - the belfast HDRI meta;
  - `ProjectSettings/*`, except the wanted `EditorBuildSettings` change;
  - `NYC_*.asset`, the URP global settings, `.vsconfig` and `NY-Life.slnx`.
- Keep the `PenthouseProbe`, `EmpireLobby`/`Gallery`/`Deck` probes and the new `EmpireTopProbe`.
- Don't overwrite `docs/index.html` or `docs/TemplateData`. Pushing to `main` needs the approval card. Run `Builds/agent/reimport_urp.cs` after publishing.
- Assets must be CC0, MIT or CC-BY with credit. This stage builds everything in code and adds only solid-colour materials.
- No file over 100 MB; the site stays under 1 GB. Stop and report if `WebBuild.data.unityweb` passes 90 MB (it was 69.7 MB; this stage should add about 2–3 MB).
- The evening story, its clock and the party are unchanged. The street-level look is unchanged: below 100 m the far clip stays 3 km and the fog keeps its density.
- URP lights: at most 4 additional lights per object, so the 102nd floor has 4 point lights.
- Don't edit Unity assets or scripts while a build runs; run eval scripts one at a time; run compound shell commands as separate calls.

**Commands** (from the project root):
- Recompile: `unity command script eval --project-path . --file Builds/agent/refresh.cs`, then wait 40 s.
- Tests: `powershell -NoProfile -File Builds\agent\run_tests.ps1` (360 pass before this stage).
- Build World: `unity command script eval --project-path . --file Builds/agent/build_world.cs --timeout 600` (about 40 s; check `$env:LOCALAPPDATA\Unity\Editor\Editor.log` for `[NYC] World built`).

**Key numbers:**
- Tower centre c = (415, −290). `Roof` 381; the deck walking surface (`DeckTop`) is 320.2.
- The crown tiers are 33.9 × 27.4 m (to 327.4), 28.2 × 23.9 m (to 360) and 21.2 × 18.8 m (to 381).
- The pavilion core is x c.x−2 … c.x+8, z c.y−4 … c.y+1. The shuttle's pocket is x c.x+1.53 … c.x+4.47, z c.y−4 … c.y−1.06.
- The skyline ring covers x −640 … 1470 and z −840 … 1100.
- One World Trade stands at (265, −2090).

---

## File map

| File | Responsibility |
|---|---|
| `Runtime/Look/AltitudeView.cs` (new) | Pure: height factor, far clip, fog scale |
| `Runtime/Look/AltitudeLook.cs` (new) | Raises the Main Camera's far clip before it renders |
| `Runtime/Look/DayCycle.cs` (modify) | `Sample(day, base, height)`; fog follows the camera's height |
| `Runtime/Elevator/Elevator.cs` (modify) | Summary mentions the third car |
| `Editor/Empire/EmpireTopLayout.cs` (modify) | `TopFloor`, the 102nd-floor room, its core and windows, the `Sky` car's stops |
| `Editor/Empire/EmpireElevatorBuilder.cs` (modify) | Third car 86 ↔ 102 |
| `Editor/Empire/EmpireDeckBuilder.cs`, `EmpireDeckPlan.cs` (modify) | The sky car's doorway, frame, sign and pocket at 86 |
| `Editor/Empire/EmpireTopFloorPlan.cs`, `EmpireTopFloorBuilder.cs` (new) | The `Empire102` scene |
| `Editor/Empire/EmpireTopFloorExterior.cs` (new) | The top tier's close-up shell with its window band |
| `Editor/City/LandmarkBuilder.cs` (modify) | Crown without the top tier; plain top tier; `Piers` public |
| `Editor/Empire/EmpireStateBuilder.cs` (modify) | Top-floor LOD parts |
| `Editor/Look/MaterialLibrary.cs` (modify) | `Mat.FarWater`, `FarLand`, `FarPark` |
| `Editor/City/HorizonPlan.cs`, `HorizonBuilder.cs` (new) | The horizon ring |
| `Editor/City/SkylineRing.cs` (modify) | `Tint` public |
| `Editor/City/CityBuilder.cs` (modify) | Asphalt covers exactly `HorizonPlan.CityRect` |
| `Editor/WorldBuilder.cs` (modify) | Builds, lists and bakes `Empire102`; builds the horizon; adds `AltitudeLook` |
| `HANDOFF.md` (modify) | Stage 4 and the run fix |

---

## Task 1: The view grows with height

**Files:**
- Create: `Assets/Game/Runtime/Look/AltitudeView.cs`, `Assets/Game/Runtime/Look/AltitudeLook.cs`
- Modify: `Assets/Game/Runtime/Look/DayCycle.cs`, `Assets/Game/Editor/WorldBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/AltitudeViewTests.cs`

**Interfaces:**
- Produces: `AltitudeView.Factor(float)`, `FarClip(float)`, `FogScale(float)`, plus the constants `Low` 100, `High` 380, `StreetFar` 3000, `TopFar` 12000 and `TopFog` 1/3.
- Produces: `DayCycle.Sample(float day, DayBase b, float height = 0f)` and an `AltitudeLook` component.

- [ ] **Step 1: Write the failing test**

```csharp
using NUnit.Framework;
using NycGame.Look;

namespace NycGame.Tests
{
    public class AltitudeViewTests
    {
        [Test]
        public void FarClip_IsThreeKilometres_UpTo100m_ThenReachesTheHorizonAtTheTop()
        {
            Assert.AreEqual(3000f, AltitudeView.FarClip(0f), 0.01f);
            Assert.AreEqual(3000f, AltitudeView.FarClip(100f), 0.01f);
            Assert.AreEqual(12000f, AltitudeView.FarClip(380f), 0.01f);
            Assert.Greater(AltitudeView.FarClip(320f), AltitudeView.FarClip(200f), "keeps growing on the way up");
        }

        [Test]
        public void Fog_KeepsItsDensity_UpTo100m_AndFallsToAThirdAtTheTop()
        {
            Assert.AreEqual(1f, AltitudeView.FogScale(0f), 1e-4f);
            Assert.AreEqual(1f, AltitudeView.FogScale(100f), 1e-4f);
            Assert.AreEqual(1f / 3f, AltitudeView.FogScale(380f), 1e-4f);
        }

        [Test]
        public void DayCycleFog_ThinsWithHeight_AtSunsetAndAtNight()
        {
            foreach (float day in new[] { 0f, DayCycle.SunsetDay, 1f })
            {
                float street = DayCycle.Sample(day, DayBase.Default, 0f).fogDensity;
                Assert.AreEqual(DayCycle.Sample(day).fogDensity, street, 1e-7f, "the street is unchanged");
                Assert.AreEqual(street, DayCycle.Sample(day, DayBase.Default, 100f).fogDensity, 1e-7f);
                Assert.AreEqual(street / 3f, DayCycle.Sample(day, DayBase.Default, 380f).fogDensity, 1e-7f);
            }
        }
    }
}
```

- [ ] **Step 2: Recompile and run the tests; expect compile errors (no `AltitudeView`)**

- [ ] **Step 3: Implement**

`Assets/Game/Runtime/Look/AltitudeView.cs`:

```csharp
using UnityEngine;

namespace NycGame.Look
{
    /// <summary>
    /// How far the view reaches with height: from the street the haze closes in at 3 km; from the Empire State's top the
    /// camera sees four times as far through a third of the haze. Nothing changes below <see cref="Low"/>.
    /// </summary>
    public static class AltitudeView
    {
        public const float Low = 100f, High = 380f;
        public const float StreetFar = 3000f, TopFar = 12000f;
        public const float TopFog = 1f / 3f;

        /// <summary>0 at or below <see cref="Low"/>, easing to 1 at <see cref="High"/> and above.</summary>
        public static float Factor(float height) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Low, High, height));

        public static float FarClip(float height) => Mathf.Lerp(StreetFar, TopFar, Factor(height));

        public static float FogScale(float height) => Mathf.Lerp(1f, TopFog, Factor(height));
    }
}
```

`Assets/Game/Runtime/Look/AltitudeLook.cs`:

```csharp
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.Look
{
    /// <summary>
    /// Lengthens the camera's far clip with its height (<see cref="AltitudeView"/>). Cinemachine pushes its lens every
    /// frame, so this runs just before the camera renders, never lowering a far clip that was already longer.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class AltitudeLook : MonoBehaviour
    {
        Camera cam;
        float baseFar, lastSet = -1f;

        void Awake()
        {
            cam = GetComponent<Camera>();
            baseFar = cam.farClipPlane;
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += BeforeRender;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= BeforeRender;

        void BeforeRender(ScriptableRenderContext context, Camera c)
        {
            if (c != cam) return;
            if (!Mathf.Approximately(cam.farClipPlane, lastSet)) baseFar = cam.farClipPlane;
            lastSet = Mathf.Max(baseFar, AltitudeView.FarClip(cam.transform.position.y));
            cam.farClipPlane = lastSet;
        }
    }
}
```

`DayCycle.cs`:
- Replace the `Sample(float day, DayBase b)` signature and its fog line:

```csharp
        public static DaySample Sample(float day, DayBase b, float height = 0f)
```

```csharp
                fogDensity = b.fogDensity * Eval(FogDensityKeys, day) * AltitudeView.FogScale(height),
```

- Add a field next to `appliedDay`:

```csharp
        float appliedFog = 1f;
```

- Replace `LateUpdate` and the first lines of `Apply`:

```csharp
        void LateUpdate()
        {
            if (!started) return;
            bool animating = Ignited && (!igniteFinished || Dousing);
            if (animating || !Mathf.Approximately(day, appliedDay)) Apply();
            else if (Mathf.Abs(AltitudeView.FogScale(ViewHeight()) - appliedFog) > 0.002f) ApplyFog();
        }

        /// <summary>The fog alone, when only the camera's height has changed (riding up the tower).</summary>
        void ApplyFog()
        {
            float height = ViewHeight();
            appliedFog = AltitudeView.FogScale(height);
            RenderSettings.fogDensity = Sample(day, dayBase, height).fogDensity;
        }

        static float ViewHeight()
        {
            var cam = Camera.main;
            return cam != null ? cam.transform.position.y : 0f;
        }

        void Apply()
        {
            appliedDay = day;
            float height = ViewHeight();
            appliedFog = AltitudeView.FogScale(height);
            var s = Sample(day, dayBase, height);
```

`WorldBuilder.CreateCameraRig`, after `camGo.AddComponent<CinemachineBrain>();`:

```csharp
            camGo.AddComponent<AltitudeLook>();
```

- [ ] **Step 4: Recompile and run the tests; expect all pass (363)**

- [ ] **Step 5: Commit**

```
git add Assets/Game/Runtime/Look/AltitudeView.cs Assets/Game/Runtime/Look/AltitudeView.cs.meta Assets/Game/Runtime/Look/AltitudeLook.cs Assets/Game/Runtime/Look/AltitudeLook.cs.meta Assets/Game/Runtime/Look/DayCycle.cs Assets/Game/Editor/WorldBuilder.cs Assets/Game/Tests/EditMode/AltitudeViewTests.cs Assets/Game/Tests/EditMode/AltitudeViewTests.cs.meta
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Altitude-aware view: far clip and fog follow the camera's height"
```

---

## Task 2: Where the 102nd floor and its car are

**Files:**
- Modify: `Assets/Game/Editor/Empire/EmpireTopLayout.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireTopLayoutTests.cs` (add tests)

**Interfaces:**
- Produces: `L.TopFloor` (102), `TopFloorY`, `TopCeiling`, `TopBay`, `TopMullion`, `TopTier(g)`, `TopRoom(g)`, `TopCore(g)`, `Sky(g)` (`Stop[2]`) and `TopWindows(float length)`.

- [ ] **Step 1: Write the failing tests** (add to `EmpireTopLayoutTests`)

```csharp
        [Test]
        public void TheSkyCar_FitsBothCores_ClearOfTheShuttle()
        {
            var g = Grid();
            var sky = EmpireTopLayout.Sky(g);
            Assert.IsTrue(Inside(EmpireTopLayout.PavilionCore(g), sky[0].Pocket), "in the 86th-floor core");
            Assert.IsTrue(Inside(EmpireTopLayout.TopCore(g), sky[1].Pocket), "in the 102nd-floor core");
            Assert.IsFalse(sky[0].Pocket.Overlaps(EmpireTopLayout.Shuttle(g)[1].Pocket), "clear of the shuttle");
            Assert.AreEqual(EmpireTopLayout.PavilionCore(g).yMax, sky[0].Doorway.z, 1e-3f, "opens on the core's north face");
            Assert.AreEqual(EmpireTopLayout.TopCore(g).yMax, sky[1].Doorway.z, 1e-3f);
            Assert.AreEqual(sky[0].car.x, sky[1].car.x, 1e-4f, "straight up");
        }

        [Test]
        public void TheTopRoom_SitsUnderTheRoof_WithRoomToWalkRoundItsCore()
        {
            var g = Grid();
            Assert.Greater(EmpireTopLayout.TopFloorY, EmpireLayout.Crown[1].top + 3f, "inside the top tier");
            Assert.Less(EmpireTopLayout.TopCeiling, EmpireLayout.Roof);
            Assert.GreaterOrEqual(EmpireTopLayout.TopCeiling - EmpireTopLayout.TopFloorY, EmpireTopLayout.CarHeight + 0.5f);
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            Assert.GreaterOrEqual(Mathf.Min(core.xMin - room.xMin, room.xMax - core.xMax, core.yMin - room.yMin, room.yMax - core.yMax), 2f);
        }

        [Test]
        public void TopWindows_GlazeEveryFace_FloorToCeiling()
        {
            var g = Grid();
            foreach (var side in EmpireWalls.Outward(EmpireTopLayout.TopTier(g)))
            {
                var w = EmpireTopLayout.TopWindows(side.length);
                float glass = 0f, prev = 0f;
                foreach (var o in w)
                {
                    Assert.GreaterOrEqual(o.a, prev, "in order, not overlapping");
                    prev = o.b;
                    glass += o.b - o.a;
                    Assert.LessOrEqual(o.lo, EmpireTopLayout.TopFloorY + 0.1f);
                    Assert.GreaterOrEqual(o.hi, EmpireTopLayout.TopCeiling - 0.01f);
                }
                Assert.LessOrEqual(prev, side.length);
                Assert.Greater(glass / side.length, 0.9f, "a slim frame");
            }
        }

        static bool Inside(Rect outer, Rect r) =>
            r.xMin >= outer.xMin - 1e-3f && r.xMax <= outer.xMax + 1e-3f && r.yMin >= outer.yMin - 1e-3f && r.yMax <= outer.yMax + 1e-3f;
```

(If `EmpireTopLayoutTests` has no `Grid()` helper, add `static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();`.)

- [ ] **Step 2: Recompile and run the tests; expect compile errors**

- [ ] **Step 3: Implement** (in `EmpireTopLayout`)

Change the class summary's first sentence:

```csharp
    /// The visit above the lobby: the 80th-floor gallery filling the 72nd-81st floor tier, the 86th-floor observatory
    /// pavilion and the open deck round it, the 102nd-floor glass room at the top of the crown, and the three elevators
    /// that reach them (the express from the lobby to the 80th, the shuttle from the 80th to the 86th and the sky car from
    /// the 86th to the 102nd). Cars are built with their door on local -Z.
```

Add after `GalleryFloor`/`DeckFloor`:

```csharp
        public const int TopFloor = 102;
        /// <summary>The 102nd floor's glazing: bays this wide with a steel mullion this thick between panes.</summary>
        public const float TopBay = 1.6f, TopMullion = 0.12f;
```

Add after `PavilionCeiling`:

```csharp
        /// <summary>The 102nd floor fills the top of the crown's last tier, under a 0.8 m cornice.</summary>
        public static float TopFloorY => EmpireLayout.Roof - 5.2f;
        public static float TopCeiling => EmpireLayout.Roof - 0.8f;
```

Add after `PavilionCore`:

```csharp
        public static Rect TopTier(CityGrid g)
        {
            var c = C(g);
            var t = EmpireLayout.Crown[EmpireLayout.Crown.Length - 1];
            float w = EmpireLayout.Width * t.w, d = EmpireLayout.Depth * t.d;
            return new Rect(c.x - w * 0.5f, c.y - d * 0.5f, w, d);
        }

        public static Rect TopRoom(CityGrid g) => Shrink(TopTier(g), WallInset);
        public static Rect TopCore(CityGrid g) { var c = C(g); return Rect.MinMaxRect(c.x + 2f, c.y - 3f, c.x + 8f, c.y + 1f); }
```

Add after `Shuttle`:

```csharp
        /// <summary>The pavilion core's north face, east of the shuttle, straight up to the 102nd floor.</summary>
        public static Stop[] Sky(CityGrid g)
        {
            var c = C(g);
            float z = PavilionCore(g).yMax - (CarOuter + CarGap);
            return new[]
            {
                new Stop { car = new Vector3(c.x + 6.4f, DeckTop + 0.01f, z), doorYaw = 0f },
                new Stop { car = new Vector3(c.x + 6.4f, TopFloorY + 0.01f, z), doorYaw = 0f },
            };
        }
```

Add after `PavilionPiers`:

```csharp
        /// <summary>The 102nd floor's panes along a face <paramref name="length"/> long: floor to ceiling, edge to edge, a mullion between each.</summary>
        public static List<Opening> TopWindows(float length)
        {
            int bays = Mathf.Max(1, Mathf.FloorToInt(length / TopBay));
            float bay = length / bays, half = TopMullion * 0.5f;
            var list = new List<Opening>();
            for (int i = 0; i < bays; i++)
                list.Add(new Opening { a = i * bay + half, b = (i + 1) * bay - half, lo = TopFloorY + 0.05f, hi = TopCeiling });
            return list;
        }
```

- [ ] **Step 4: Recompile and run the tests; expect all pass (366)**

- [ ] **Step 5: Commit**

```
git add Assets/Game/Editor/Empire/EmpireTopLayout.cs Assets/Game/Tests/EditMode/EmpireTopLayoutTests.cs
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Empire top layout: the 102nd-floor room, its core and windows, and the sky car's stops"
```

---

## Task 3: The sky car from the 86th to the 102nd

**Files:**
- Modify: `Assets/Game/Editor/Empire/EmpireElevatorBuilder.cs`, `Assets/Game/Editor/Empire/EmpireDeckBuilder.cs`, `Assets/Game/Editor/Empire/EmpireDeckPlan.cs`, `Assets/Game/Runtime/Elevator/Elevator.cs`
- Create: `Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs` (only `SceneName` for now; Task 4 fills it in)
- Test: `Assets/Game/Tests/EditMode/EmpireElevatorTests.cs`, `Assets/Game/Tests/EditMode/EmpireDeckTests.cs`

**Interfaces:**
- Consumes: `L.Sky(g)`, `L.TopFloor`.
- Produces: `EmpireElevatorBuilder.Build` returns `(Elevator express, Elevator shuttle, Elevator sky)`; `EmpireTopFloorPlan.SceneName` = `"Empire102"`; the `SkyElevator` rig.

- [ ] **Step 1: Write the failing tests**

In `EmpireElevatorTests`, replace the test:

```csharp
        [Test]
        public void EveryCar_IsWired_ToItsStopsScenesAndFloors()
        {
            var g = Grid();
            var root = new GameObject("test");
            try
            {
                var (express, shuttle, sky) = EmpireElevatorBuilder.Build(g, root.transform);
                Check(express, EmpireTopLayout.Express(g), new[] { 1, 80 }, new[] { "EmpireLobby", "Empire80" });
                Check(shuttle, EmpireTopLayout.Shuttle(g), new[] { 80, 86 }, new[] { "", "Empire86" });
                Check(sky, EmpireTopLayout.Sky(g), new[] { 86, 102 }, new[] { "", "Empire102" });
                Assert.AreEqual(3, express.GetComponentsInChildren<ElevatorButton>().Length, "a call button at each landing, plus the panel");
                Assert.AreEqual(LayerMask.NameToLayer("Elevator"), sky.transform.Find("Car").gameObject.layer);
            }
            finally { Object.DestroyImmediate(root); }
        }
```

In `EmpireDeckTests`, add:

```csharp
        [Test]
        public void TheSkyCar_OpensIntoThePavilion()
        {
            var g = Grid();
            var c = EmpireDeckPlan.Colliders(g);
            var s = EmpireTopLayout.Sky(g)[0];
            var front = s.Doorway + s.DoorNormal * 1.2f + Vector3.up;
            Assert.IsFalse(Solid(c, front));
            Assert.IsFalse(Solid(c, s.car + Vector3.up), "the car's pocket is open");
            Assert.IsTrue(EmpireTopLayout.PavilionRoom(g).Contains(new Vector2(front.x, front.z)));
            Assert.IsTrue(Solid(c, s.Doorway + Vector3.up + Vector3.right * 1.5f), "core wall beside the door");
        }
```

- [ ] **Step 2: Recompile and run the tests; expect compile errors**

- [ ] **Step 3: Implement**

`Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs`:

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where things stand on the Empire State's 102nd floor: a narrow glass room round the sky car's core, windows floor to
    /// ceiling on every side with a brass rail along them, and four lights.
    /// </summary>
    public static class EmpireTopFloorPlan
    {
        public const string SceneName = "Empire102";
    }
}
```

`EmpireElevatorBuilder`:
- Class summary: replace "two working elevators" with "three working elevators", and "and the shuttle from the 80th to the 86th" with ", the shuttle from the 80th to the 86th and the sky car from the 86th to the 102nd".
- Replace `Build`:

```csharp
        public static (Elevator express, Elevator shuttle, Elevator sky) Build(CityGrid grid, Transform parent)
        {
            var express = Rig("ExpressElevator", parent, L.Express(grid), new[] { 1, L.GalleryFloor },
                new[] { EmpireLobbyPlan.SceneName, EmpireGalleryPlan.SceneName }, new[] { "Ride up to the 80th floor", "Ride down to the lobby" }, 16f);
            var shuttle = Rig("ShuttleElevator", parent, L.Shuttle(grid), new[] { L.GalleryFloor, L.DeckFloor },
                new[] { "", EmpireDeckPlan.SceneName }, new[] { "Ride up to the 86th floor", "Ride down to the 80th floor" }, 6f);
            var sky = Rig("SkyElevator", parent, L.Sky(grid), new[] { L.DeckFloor, L.TopFloor },
                new[] { "", EmpireTopFloorPlan.SceneName }, new[] { "Ride up to the 102nd floor", "Ride down to the 86th floor" }, 8f);
            return (express, shuttle, sky);
        }
```

`Elevator.cs` summary: change "the Empire State's run from the lobby to the 80th floor and from the 80th to the 86th." to "the Empire State's run from the lobby to the 80th floor, from the 80th to the 86th and from the 86th to the 102nd."

`EmpireDeckBuilder.Build`:
- After `var shuttle = L.Shuttle(grid)[1];`, add `var sky = L.Sky(grid)[0];`.
- Replace the core lines:

```csharp
            EmpireTopPieces.Core(mm, core, y0, top, shuttle.Doorway, sky.Doorway);
            EmpireLobbyPieces.ElevatorFrame(mm, shuttle.Doorway, shuttle.doorYaw, true);
            EmpireLobbyPieces.ElevatorFrame(mm, sky.Doorway, sky.doorYaw, true);
```

- After the `"86TH FLOOR OBSERVATORY"` sign:

```csharp
            Sign(root, "102ND FLOOR", new Vector3(sky.Doorway.x, y0 + 3.4f, core.yMax + 0.03f), 180f, 0.25f, 3f);
```

- Summary: "round the shuttle's core" becomes "round the core of the shuttle and the sky car".

`EmpireDeckPlan.Colliders`: subtract both pockets.

```csharp
            foreach (var r in L.Subtract(L.PavilionCore(g), new[] { L.Shuttle(g)[1].Pocket, L.Sky(g)[0].Pocket }))
```

- [ ] **Step 4: Recompile and run the tests; expect all pass (367)**

- [ ] **Step 5: Commit**

```
git add Assets/Game/Editor/Empire/EmpireElevatorBuilder.cs Assets/Game/Editor/Empire/EmpireDeckBuilder.cs Assets/Game/Editor/Empire/EmpireDeckPlan.cs Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs.meta Assets/Game/Runtime/Elevator/Elevator.cs Assets/Game/Tests/EditMode/EmpireElevatorTests.cs Assets/Game/Tests/EditMode/EmpireDeckTests.cs
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Sky elevator from the 86th floor to the 102nd"
```

---

## Task 4: The 102nd floor (`Empire102`)

**Files:**
- Modify: `Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs`, `Assets/Game/Editor/WorldBuilder.cs`
- Create: `Assets/Game/Editor/Empire/EmpireTopFloorBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireTopFloorTests.cs`

**Interfaces:**
- Produces: `EmpireTopFloorPlan.InnerWindows(float outerLength)`, `Lights(g)`, `Colliders(g)`; `EmpireTopFloorBuilder.Build(CityGrid, Transform)`; `WorldBuilder.EmpireTopScene`.

- [ ] **Step 1: Write the failing test**

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireTopFloorTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();
        static bool Solid(Bounds[] c, Vector3 p) => c.Any(b => b.Contains(p));

        [Test]
        public void TheGlass_ClosesTheRoom_AllRound()
        {
            var g = Grid();
            var c = EmpireTopFloorPlan.Colliders(g);
            var mid = EmpireTopLayout.Shrink(EmpireTopLayout.TopTier(g), EmpireTopLayout.WallInset * 0.5f);
            foreach (float h in new[] { 0.3f, 1.2f, 2.5f, 4f })
            foreach (var side in EmpireWalls.Outward(mid))
                for (float s = 0f; s <= side.length; s += 0.5f)
                    Assert.IsTrue(Solid(c, side.P(s, EmpireTopLayout.TopFloorY + h)), $"gap at {side.P(s, 0f)} height {h}");
        }

        [Test]
        public void TheSkyCar_OpensIntoTheRoom()
        {
            var g = Grid();
            var c = EmpireTopFloorPlan.Colliders(g);
            var s = EmpireTopLayout.Sky(g)[1];
            var front = s.Doorway + s.DoorNormal * 1.2f + Vector3.up;
            Assert.IsFalse(Solid(c, front));
            Assert.IsFalse(Solid(c, s.car + Vector3.up), "the car's pocket is open");
            Assert.IsTrue(EmpireTopLayout.TopRoom(g).Contains(new Vector2(front.x, front.z)));
            Assert.IsTrue(Solid(c, s.car + Vector3.down * 0.2f), "there's a floor");
            Assert.IsTrue(Solid(c, s.Doorway + Vector3.up + Vector3.left * 1.5f), "core wall beside the door");
        }

        [Test]
        public void YouCanWalkRoundTheCore()
        {
            var g = Grid();
            var c = EmpireTopFloorPlan.Colliders(g);
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            float y = EmpireTopLayout.TopFloorY + 1f;
            foreach (var p in new[]
            {
                new Vector3(core.center.x, y, (core.yMin + room.yMin) * 0.5f), new Vector3(core.center.x, y, (core.yMax + room.yMax) * 0.5f),
                new Vector3((core.xMin + room.xMin) * 0.5f, y, core.center.y), new Vector3((core.xMax + room.xMax) * 0.5f, y, core.center.y),
            })
                Assert.IsFalse(Solid(c, p), p.ToString());
        }

        [Test]
        public void InnerWindows_LineUpWithTheShell_InsideTheRoomsWalls()
        {
            var g = Grid();
            var outer = EmpireWalls.Outward(EmpireTopLayout.TopTier(g));
            var inner = EmpireWalls.Outward(EmpireTopLayout.TopRoom(g));
            for (int i = 0; i < 4; i++)
            {
                var holes = EmpireTopFloorPlan.InnerWindows(outer[i].length);
                var shell = EmpireTopLayout.TopWindows(outer[i].length);
                Assert.AreEqual(shell.Count, holes.Count);
                Assert.GreaterOrEqual(holes[0].a, 0f);
                Assert.LessOrEqual(holes[holes.Count - 1].b, inner[i].length);
                Assert.AreEqual(shell[1].a - EmpireTopLayout.WallInset, holes[1].a, 1e-4f, "the frames line up");
            }
        }

        [Test]
        public void AtMostFourLights_InTheRoom()
        {
            var g = Grid();
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            var lights = EmpireTopFloorPlan.Lights(g);
            Assert.LessOrEqual(lights.Length, 4);
            foreach (var l in lights)
            {
                var p = new Vector2(l.x, l.z);
                Assert.IsTrue(room.Contains(p) && !core.Contains(p) && l.y < EmpireTopLayout.TopCeiling && l.y > EmpireTopLayout.TopFloorY);
            }
        }

        [Test]
        public void SceneName_MatchesTheBuiltScene()
        {
            Assert.AreEqual(EmpireTopFloorPlan.SceneName, System.IO.Path.GetFileNameWithoutExtension(WorldBuilder.EmpireTopScene));
        }
    }
}
```

- [ ] **Step 2: Recompile and run the tests; expect compile errors**

- [ ] **Step 3: Implement**

Add to `EmpireTopFloorPlan`:

```csharp
        /// <summary>
        /// The shell's panes (<see cref="L.TopWindows"/>) measured along the room's own wall, which stands
        /// <see cref="L.WallInset"/> inside the shell at each end, so the inner frames line up with the outer mullions.
        /// </summary>
        public static List<EmpireWalls.Hole> InnerWindows(float outerLength)
        {
            float inner = outerLength - 2f * L.WallInset;
            var list = new List<EmpireWalls.Hole>();
            foreach (var o in L.TopWindows(outerLength))
                list.Add(new EmpireWalls.Hole { a = Mathf.Max(0.03f, o.a - L.WallInset), b = Mathf.Min(inner - 0.03f, o.b - L.WallInset), lo = o.lo, hi = o.hi });
            return list;
        }

        public static Vector3[] Lights(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            float y = L.TopCeiling - 0.4f;
            return new[]
            {
                new Vector3(c.x - 6f, y, c.y - 5.5f), new Vector3(c.x + 6f, y, c.y - 5.5f),
                new Vector3(c.x - 6f, y, c.y + 5.5f), new Vector3(c.x + 6f, y, c.y + 5.5f),
            };
        }

        public static Bounds[] Colliders(CityGrid g)
        {
            var room = L.TopRoom(g);
            var tier = L.TopTier(g);
            float y0 = L.TopFloorY, top = L.TopCeiling;
            var list = new List<Bounds>
            {
                L.Box(tier.xMin, y0 - 0.4f, tier.yMin, tier.xMax, y0, tier.yMax),
                L.Box(tier.xMin, top, tier.yMin, tier.xMax, top + 0.3f, tier.yMax),
                L.Box(tier.xMin - 0.3f, y0, tier.yMin - 0.3f, tier.xMax + 0.3f, top, room.yMin),
                L.Box(tier.xMin - 0.3f, y0, room.yMax, tier.xMax + 0.3f, top, tier.yMax + 0.3f),
                L.Box(tier.xMin - 0.3f, y0, room.yMin, room.xMin, top, room.yMax),
                L.Box(room.xMax, y0, room.yMin, tier.xMax + 0.3f, top, room.yMax),
            };
            foreach (var r in L.Subtract(L.TopCore(g), new[] { L.Sky(g)[1].Pocket }))
                list.Add(L.Box(r.xMin, y0, r.yMin, r.xMax, top, r.yMax));
            return list.ToArray();
        }
```

`Assets/Game/Editor/Empire/EmpireTopFloorBuilder.cs`:

```csharp
using NycGame.City;
using NycGame.World;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The 102nd floor, its own scene loaded by the sky car: white marble underfoot, panes floor to ceiling on every side
    /// between slim steel frames, a brass rail along the glass and a cove of warm light, round the sky car's marble core.
    /// The window band in the tower's shell (City scene) lines up with these frames.
    /// </summary>
    public static class EmpireTopFloorBuilder
    {
        public static void Build(CityGrid grid, Transform root)
        {
            var room = L.TopRoom(grid);
            var tier = L.TopTier(grid);
            var core = L.TopCore(grid);
            float y0 = L.TopFloorY, top = L.TopCeiling;
            var sky = L.Sky(grid)[1];

            var mm = new MatMesh();
            Horizontal(mm, Mat.MarbleWhite, room.xMin, room.yMin, room.xMax, room.yMax, y0 + 0.01f, true, 1f);
            Horizontal(mm, Mat.Plaster, room.xMin, room.yMin, room.xMax, room.yMax, top, false, 2f);
            var inner = EmpireWalls.Outward(room);
            var outer = EmpireWalls.Outward(tier);
            for (int i = 0; i < 4; i++)
            {
                var side = inner[i].Flipped;
                var holes = EmpireWalls.Mirror(EmpireTopFloorPlan.InnerWindows(outer[i].length), side.length);
                EmpireWalls.Wall(mm, Mat.Steel, side, y0, top, holes, 1f);
                EmpireWalls.Panes(mm, Mat.ClearGlass, side, holes, 0.02f);
                mm[Mat.Brass].AddOrientedBox(side.P(side.length * 0.5f, y0 + 1f) + side.normal * 0.25f, side.along, Vector3.up, side.normal, new Vector3(side.length - 0.6f, 0.05f, 0.05f), 0, 1f);
                mm[Mat.WarmLight].AddOrientedBox(side.P(side.length * 0.5f, top - 0.1f) + side.normal * 0.06f, side.along, Vector3.up, side.normal, new Vector3(side.length, 0.03f, 0.06f), 0, 1f);
            }
            EmpireTopPieces.Core(mm, core, y0, top, sky.Doorway);
            EmpireLobbyPieces.ElevatorFrame(mm, sky.Doorway, sky.doorYaw, true);
            mm.CreateObject("TopFloorRoom", root, $"{EmpireStateBuilder.MeshFolder}/TopFloorRoom.asset");

            var solids = new GameObject("Colliders");
            solids.transform.SetParent(root, false);
            solids.isStatic = true;
            foreach (var b in EmpireTopFloorPlan.Colliders(grid))
            {
                var box = solids.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }

            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            foreach (var p in EmpireTopFloorPlan.Lights(grid)) PointLight(lights, p, 12f, 5f);
            Probe(root, "EmpireTopProbe", new Vector3(room.center.x, (y0 + top) * 0.5f, room.center.y), new Vector3(room.width, top - y0, room.height));
            var zone = Zone(root, "EmpireTopZone", Area.EmpireFloor, 2, new Vector3(room.xMin, y0 - 0.5f, room.yMin), new Vector3(room.xMax, top, room.yMax));
            zone.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            Sign(root, "102ND FLOOR", new Vector3(sky.Doorway.x, y0 + 3.4f, core.yMax + 0.03f), 180f, 0.3f, 3f);
        }
    }
}
```

`WorldBuilder`:
- Add `public const string EmpireTopScene = ScenesFolder + "/Empire102.unity";` after `EmpireDeckScene`.
- In `BuildAll`, add `BuildEmpireTopScene();` after `BuildEmpireDeckScene();`.
- Add the method after `BuildEmpireDeckScene`:

```csharp
        static void BuildEmpireTopScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Empire102").transform;
            EmpireTopFloorBuilder.Build(Layout.CreateGrid(), root);
            EditorSceneManager.SaveScene(scene, EmpireTopScene);
        }
```

- In `SetBuildScenes`, add `new EditorBuildSettingsScene(EmpireTopScene, true),` after the deck line.
- In `BakeReflections`:
  - its summary becomes "…lobby, 80th, 86th and 102nd floors open together";
  - after `var deck = …`, add `var topFloor = EditorSceneManager.OpenScene(EmpireTopScene, OpenSceneMode.Additive);`;
  - add `EditorSceneManager.SaveScene(topFloor);` after the deck save;
  - add `EditorSceneManager.CloseScene(topFloor, true);` after the deck close.

- [ ] **Step 4: Recompile and run the tests; expect all pass (373)**

- [ ] **Step 5: Commit**

```
git add Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs Assets/Game/Editor/Empire/EmpireTopFloorBuilder.cs Assets/Game/Editor/Empire/EmpireTopFloorBuilder.cs.meta Assets/Game/Editor/WorldBuilder.cs Assets/Game/Tests/EditMode/EmpireTopFloorTests.cs Assets/Game/Tests/EditMode/EmpireTopFloorTests.cs.meta
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "The 102nd floor: a glass room round the sky car's core"
```

---

## Task 5: The crown's top tier, close up

**Files:**
- Create: `Assets/Game/Editor/Empire/EmpireTopFloorExterior.cs`
- Modify: `Assets/Game/Editor/City/LandmarkBuilder.cs`, `Assets/Game/Editor/Empire/EmpireStateBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireTopFloorTests.cs` (add one)

**Interfaces:**
- Produces: `LandmarkBuilder.EmpireCrown(mm, c, bool pavilion = true, bool topFloor = true)`, `EmpireTopTierPlain(mm, c)`, public `Piers(...)`; `EmpireTopFloorExterior.Build(MatMesh, CityGrid)`.

- [ ] **Step 1: Write the failing test** (add to `EmpireTopFloorTests`)

```csharp
        [Test]
        public void TheShell_ReplacesTheCrownsTopTier_UpClose()
        {
            var g = Grid();
            var c2 = EmpireLayout.Center(g);
            var c = new Vector3(c2.x, 0f, c2.y);
            var whole = new MatMesh();
            LandmarkBuilder.EmpireCrown(whole, c, false, true);
            var open = new MatMesh();
            LandmarkBuilder.EmpireCrown(open, c, false, false);
            var plain = new MatMesh();
            LandmarkBuilder.EmpireTopTierPlain(plain, c);
            Assert.AreEqual(whole.VertexCount, open.VertexCount + plain.VertexCount, "the crown without its top tier, plus the plain tier, is the whole crown");
            var shell = new MatMesh();
            EmpireTopFloorExterior.Build(shell, g);
            Assert.Greater(shell.VertexCount, plain.VertexCount, "the close-up shell has its windows and mullions");
        }
```

- [ ] **Step 2: Recompile and run the tests; expect compile errors**

- [ ] **Step 3: Implement**

`LandmarkBuilder`:
- Replace the `EmpireCrown` signature and loop:

```csharp
        public static void EmpireCrown(MatMesh mm, Vector3 c, bool pavilion = true, bool topFloor = true)
        {
            var tiers = EmpireLayout.Tiers();
            var deck = tiers[tiers.Length - 1];
            mm.Mass(Mat.LimestoneWash, Mat.Sidewalk, Centered(c, deck.width + 2f, deck.depth + 2f), EmpireLayout.DeckY - 1.2f, EmpireLayout.DeckY + 0.2f, 1f, 4f);
            float y0 = EmpireLayout.DeckY;
            int last = EmpireLayout.Crown.Length - 1;
            for (int i = 0; i <= last; i++)
            {
                var t = EmpireLayout.Crown[i];
                if ((i > 0 || pavilion) && (i < last || topFloor)) CrownTier(mm, c, t, y0);
                y0 = t.top;
            }
```

(the mast and beacon lines that follow are unchanged).

- After `EmpirePavilionPlain`, add:

```csharp
        /// <summary>The crown's top tier (the 102nd floor) as a plain floodlit block, for the tower's distant levels of detail.</summary>
        public static void EmpireTopTierPlain(MatMesh mm, Vector3 c)
        {
            int last = EmpireLayout.Crown.Length - 1;
            CrownTier(mm, c, EmpireLayout.Crown[last], EmpireLayout.Crown[last - 1].top);
        }
```

- Change `static void Piers(` to `public static void Piers(`.

`Assets/Game/Editor/Empire/EmpireTopFloorExterior.cs`:

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The crown's top tier close up: floodlit limestone with the crown's piers below a band of smoked glass that wraps
    /// all four faces between slim steel mullions (the 102nd floor), under a stone cornice. Single-sided, so from inside
    /// (the Empire102 scene builds its own walls) you look straight out.
    /// </summary>
    public static class EmpireTopFloorExterior
    {
        const float PaneInset = 0.1f, MullionDepth = 0.08f, BandProud = 0.3f;

        public static void Build(MatMesh mm, CityGrid grid)
        {
            var r = EmpireTopLayout.TopTier(grid);
            var c2 = EmpireLayout.Center(grid);
            float y0 = EmpireLayout.Crown[EmpireLayout.Crown.Length - 2].top, top = EmpireLayout.Roof;
            float lo = EmpireTopLayout.TopFloorY, hi = EmpireTopLayout.TopCeiling;
            foreach (var side in EmpireWalls.Outward(r))
            {
                var holes = new List<EmpireWalls.Hole>();
                foreach (var o in EmpireTopLayout.TopWindows(side.length)) holes.Add(o.Hole);
                EmpireWalls.Wall(mm, Mat.LimestoneFlood, side, y0, top, holes, 2f);
                EmpireWalls.Panes(mm, Mat.SmokedMirror, side, holes, PaneInset);
                float bay = side.length / holes.Count;
                for (int i = 0; i <= holes.Count; i++)
                    mm[Mat.Steel].AddOrientedBox(side.P(i * bay, (lo + hi) * 0.5f) + side.normal * (MullionDepth * 0.5f),
                        side.along, Vector3.up, side.normal, new Vector3(EmpireTopLayout.TopMullion, hi - lo, MullionDepth), 0, 1f);
                foreach (float y in new[] { lo - 0.2f, top - 0.3f })
                    mm[Mat.LimestoneWash].AddOrientedBox(side.P(side.length * 0.5f, y) + side.normal * (BandProud * 0.5f),
                        side.along, Vector3.up, side.normal, new Vector3(side.length + 2f * BandProud, y < hi ? 0.4f : 0.6f, BandProud), 0, 2f);
            }
            LandmarkBuilder.Piers(mm, Mat.LimestoneWash, new Vector3(c2.x, 0f, c2.y), r.width, r.height, y0, lo - 0.4f);
            mm.Quad(Mat.Roof, new Vector3(r.xMin, top, r.yMin), new Vector3(r.xMin, top, r.yMax), new Vector3(r.xMax, top, r.yMax), new Vector3(r.xMax, top, r.yMin), 4f);
        }
    }
}
```

`EmpireStateBuilder.BuildTower`: replace the crown line and the LOD wiring:

```csharp
            var crown = Part(tower.transform, "Crown", mm => LandmarkBuilder.EmpireCrown(mm, c, false, false));
            var pavilion = Part(tower.transform, "Pavilion", mm => EmpirePavilion.Exterior(mm, grid));
            var plain = Part(tower.transform, "PavilionPlain", mm => LandmarkBuilder.EmpirePavilionPlain(mm, c));
            var topFloor = Part(tower.transform, "TopFloor", mm => EmpireTopFloorExterior.Build(mm, grid));
            var topPlain = Part(tower.transform, "TopFloorPlain", mm => LandmarkBuilder.EmpireTopTierPlain(mm, c));
            var mid = Part(tower.transform, "Mid", mm => LandmarkBuilder.EmpireTiers(mm, c, true));
            var far = Part(tower.transform, "Far", mm => LandmarkBuilder.EmpireTiers(mm, c, false));
            detail.Add(crown);
            detail.Add(pavilion);
            detail.Add(topFloor);

            var lod = tower.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(LodDetail, detail.ToArray()),
                new LOD(LodMid, new[] { mid, crown, plain, topPlain }),
                new LOD(0f, new[] { far, crown, plain, topPlain }),
            });
```

- [ ] **Step 4: Recompile and run the tests; expect all pass (374)**

- [ ] **Step 5: Commit**

```
git add Assets/Game/Editor/Empire/EmpireTopFloorExterior.cs Assets/Game/Editor/Empire/EmpireTopFloorExterior.cs.meta Assets/Game/Editor/City/LandmarkBuilder.cs Assets/Game/Editor/Empire/EmpireStateBuilder.cs Assets/Game/Tests/EditMode/EmpireTopFloorTests.cs
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Empire crown: the 102nd floor's window band up close"
```

---

## Task 6: The horizon ring

**Files:**
- Create: `Assets/Game/Editor/City/HorizonPlan.cs`, `Assets/Game/Editor/City/HorizonBuilder.cs`
- Modify: `Assets/Game/Editor/Look/MaterialLibrary.cs`, `Assets/Game/Editor/City/SkylineRing.cs`, `Assets/Game/Editor/City/CityBuilder.cs`, `Assets/Game/Editor/WorldBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/HorizonTests.cs`

**Interfaces:**
- Produces: `HorizonPlan.Surface`, `Reach`, `BuildingReach`, `Hudson`, `EastRiver`, `Quay`, `TipDistance`, plus `Empire(g)`, `CityRect(g)`, `TipZ(g)`, `WestShore`, `EastShore`, `JerseyShore`, `BrooklynShore`, `Park(g)`, `Reservoir(g)`, `At(g, p)`, `Ground(g)` (`List<Patch>`) and `Buildings(g, seed)` (`List<Block>`).
- Produces: `HorizonBuilder.Build(CityGrid, int, Transform)`; `Mat.FarWater`, `Mat.FarLand`, `Mat.FarPark`; public `SkylineRing.Tint`.

- [ ] **Step 1: Write the failing test**

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;
using S = NycGame.EditorTools.HorizonPlan.Surface;

namespace NycGame.Tests
{
    public class HorizonTests
    {
        static CityLayout Layout() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset");
        static CityGrid Grid() => Layout().CreateGrid();

        [Test]
        public void TheRivers_FlankManhattan_WithLandBeyond()
        {
            var g = Grid();
            var r = HorizonPlan.CityRect(g);
            float z = HorizonPlan.Empire(g).y;
            Assert.AreEqual(S.Water, HorizonPlan.At(g, new Vector2(r.xMin - HorizonPlan.Quay - 300f, z)), "the Hudson");
            Assert.AreEqual(S.Land, HorizonPlan.At(g, new Vector2(r.xMin - HorizonPlan.Quay - HorizonPlan.Hudson - 300f, z)), "New Jersey");
            Assert.AreEqual(S.Water, HorizonPlan.At(g, new Vector2(r.xMax + HorizonPlan.Quay + 200f, z)), "the East River");
            Assert.AreEqual(S.Land, HorizonPlan.At(g, new Vector2(r.xMax + HorizonPlan.Quay + HorizonPlan.EastRiver + 300f, z)), "Brooklyn and Queens");
            Assert.AreEqual(S.City, HorizonPlan.At(g, HorizonPlan.Empire(g)));
        }

        [Test]
        public void CentralPark_LiesNorth_TheHarbourSouth_AndOneWorldTradeOnLand()
        {
            var g = Grid();
            var r = HorizonPlan.CityRect(g);
            var park = HorizonPlan.Park(g);
            Assert.Greater(park.yMin, r.yMax, "north of the skyline ring");
            Assert.AreEqual(S.Park, HorizonPlan.At(g, new Vector2(park.center.x, park.yMin + 300f)));
            Assert.AreEqual(S.Water, HorizonPlan.At(g, HorizonPlan.Reservoir(g).center), "the reservoir");
            Assert.AreEqual(S.Water, HorizonPlan.At(g, new Vector2(HorizonPlan.Empire(g).x, HorizonPlan.TipZ(g) - 500f)), "the harbour");
            var wtc = LandmarkBuilder.Placements(g).First(p => p.kind == Landmark.OneWorldTrade);
            Assert.AreEqual(S.Land, HorizonPlan.At(g, wtc.center));
        }

        [Test]
        public void TheGround_CoversEverythingOutsideTheCity_Once()
        {
            var g = Grid();
            var r = HorizonPlan.CityRect(g);
            double area = 0;
            foreach (var p in HorizonPlan.Ground(g))
            {
                Assert.AreNotEqual(S.City, p.surface);
                Assert.GreaterOrEqual(p.se.x, p.sw.x - 1e-3f);
                Assert.GreaterOrEqual(p.ne.x, p.nw.x - 1e-3f);
                var mid = (p.sw + p.nw + p.ne + p.se) * 0.25f;
                Assert.IsFalse(r.Contains(mid), "never under the city's asphalt");
                area += ((p.se.x - p.sw.x) + (p.ne.x - p.nw.x)) * 0.5 * (p.nw.y - p.sw.y);
            }
            double expected = 4.0 * HorizonPlan.Reach * HorizonPlan.Reach - r.width * r.height;
            Assert.AreEqual(expected, area, expected * 1e-4);
        }

        [Test]
        public void Buildings_StandOnLand_AndStayCheap()
        {
            var g = Grid();
            var list = HorizonPlan.Buildings(g, Layout().seed);
            Assert.That(list.Count, Is.InRange(1500, 4500));
            var e = HorizonPlan.Empire(g);
            foreach (var b in list)
            {
                foreach (var corner in new[] { b.rect.min, b.rect.max, new Vector2(b.rect.xMin, b.rect.yMax), new Vector2(b.rect.xMax, b.rect.yMin) })
                    Assert.AreEqual(S.Land, HorizonPlan.At(g, corner), b.rect.ToString());
                Assert.LessOrEqual(Vector2.Distance(b.rect.center, e), HorizonPlan.BuildingReach);
                Assert.That(b.height, Is.InRange(8f, 240f));
            }
        }

        [Test]
        public void Towers_RiseDowntown_AndAcrossTheHudson()
        {
            var g = Grid();
            var list = HorizonPlan.Buildings(g, Layout().seed);
            var wtc = LandmarkBuilder.Placements(g).First(p => p.kind == Landmark.OneWorldTrade).center;
            Assert.GreaterOrEqual(list.Count(b => b.height >= 90f && Vector2.Distance(b.rect.center, wtc) < 800f), 10, "downtown");
            Assert.GreaterOrEqual(list.Count(b => b.height >= 70f && b.rect.center.x < HorizonPlan.JerseyShore(g, b.rect.center.y)), 5, "Jersey City");
        }
    }
}
```

- [ ] **Step 2: Recompile and run the tests; expect compile errors**

- [ ] **Step 3: Implement**

`MaterialLibrary`:
- Append to the end of the `Mat` enum:

```csharp
        // The horizon: rivers and harbour, far land, Central Park
        FarWater, FarLand, FarPark,
```

- Add these cases before `default:`:

```csharp
                case Mat.FarWater: m = Solid(new Color(0.07f, 0.11f, 0.13f), 0.9f); break;
                case Mat.FarLand: m = Solid(new Color(0.27f, 0.27f, 0.26f), 0.1f); break;
                case Mat.FarPark: m = Solid(new Color(0.15f, 0.25f, 0.09f), 0.05f); break;
```

`SkylineRing`: change `static Color Tint(` to `public static Color Tint(`.

`Assets/Game/Editor/City/HorizonPlan.cs`:

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The land and water round the city out to the horizon (+X east, +Z north), squeezed like the rest of the map:
    /// Manhattan between the Hudson (New Jersey beyond) and the East River (Brooklyn and Queens beyond), narrowing to its
    /// tip past One World Trade with the harbour south of it, and Central Park north of the skyline ring.
    /// </summary>
    public static class HorizonPlan
    {
        public enum Surface { City, Land, Water, Park }

        public struct Patch { public Surface surface; public Vector2 sw, nw, ne, se; }
        public struct Block { public Rect rect; public float height; public bool stone; }

        /// <summary>The ground reaches this far from the Empire State each way; buildings stop at <see cref="BuildingReach"/>.</summary>
        public const float Reach = 12000f, BuildingReach = 7000f;
        public const float Hudson = 1200f, EastRiver = 450f, Quay = 40f, TipDistance = 2100f;
        const float Band = 40f, Pitch = 110f;

        public static Vector2 Empire(CityGrid g) => EmpireLayout.Center(g);

        /// <summary>The skyline ring's blocks and their outer streets: the city's asphalt covers exactly this.</summary>
        public static Rect CityRect(CityGrid g)
        {
            var lo = g.BlockRect(-SkylineRing.Rings, g.MinRow - SkylineRing.Rings);
            var hi = g.BlockRect(g.BlocksX + SkylineRing.Rings - 1, g.BlocksZ + SkylineRing.Rings - 1);
            return Rect.MinMaxRect(lo.xMin - g.AvenueWidth, lo.yMin - g.StreetWidth, hi.xMax + g.AvenueWidth, hi.yMax + g.StreetWidth);
        }

        public static float TipZ(CityGrid g) => CityRect(g).yMin - TipDistance;

        /// <summary>0 alongside the ring, 1 at the tip and south of it; Manhattan keeps its width until downtown.</summary>
        static float Narrowing(CityGrid g, float z)
        {
            float t = Mathf.InverseLerp(CityRect(g).yMin, TipZ(g), z);
            return t * t;
        }

        public static float WestShore(CityGrid g, float z) => Mathf.Lerp(CityRect(g).xMin - Quay, Empire(g).x - 250f, Narrowing(g, z));
        public static float EastShore(CityGrid g, float z) => Mathf.Lerp(CityRect(g).xMax + Quay, Empire(g).x + 150f, Narrowing(g, z));
        /// <summary>South of the tip the far shores fall back, opening the harbour.</summary>
        public static float JerseyShore(CityGrid g, float z) => WestShore(g, z) - Hudson - Mathf.Max(0f, TipZ(g) - z) * 0.3f;
        public static float BrooklynShore(CityGrid g, float z) => EastShore(g, z) + EastRiver + Mathf.Max(0f, TipZ(g) - z) * 0.3f;

        /// <summary>West of the Empire State's avenue (Fifth), from just north of the ring.</summary>
        public static Rect Park(CityGrid g)
        {
            var r = CityRect(g);
            float east = Empire(g).x - 20f;
            return Rect.MinMaxRect(east - 780f, r.yMax + 20f, east, r.yMax + 3320f);
        }

        public static Rect Reservoir(CityGrid g)
        {
            var p = Park(g);
            return Rect.MinMaxRect(p.xMin + 160f, p.yMin + 1900f, p.xMax - 160f, p.yMin + 2500f);
        }

        static bool InManhattan(CityGrid g, Vector2 p) => p.y >= TipZ(g) && p.x > WestShore(g, p.y) && p.x < EastShore(g, p.y);

        public static Surface At(CityGrid g, Vector2 p)
        {
            if (CityRect(g).Contains(p)) return Surface.City;
            if (InManhattan(g, p))
                return Reservoir(g).Contains(p) ? Surface.Water : Park(g).Contains(p) ? Surface.Park : Surface.Land;
            return p.x < JerseyShore(g, p.y) || p.x > BrooklynShore(g, p.y) ? Surface.Land : Surface.Water;
        }

        /// <summary>Everything outside <see cref="CityRect"/> out to <see cref="Reach"/>, as east-west strips cut at the shores and park edges.</summary>
        public static List<Patch> Ground(CityGrid g)
        {
            var e = Empire(g);
            var r = CityRect(g);
            var park = Park(g);
            var res = Reservoir(g);
            var keys = new List<float> { e.y - Reach, e.y + Reach, r.yMin, r.yMax, park.yMin, park.yMax, res.yMin, res.yMax, TipZ(g) };
            keys.Sort();
            var list = new List<Patch>();
            for (int k = 0; k + 1 < keys.Count; k++)
            {
                float z0 = keys[k], z1 = keys[k + 1];
                if (z1 - z0 < 0.01f) continue;
                int n = Mathf.CeilToInt((z1 - z0) / Band);
                for (int i = 0; i < n; i++)
                    Strip(g, Mathf.Lerp(z0, z1, i / (float)n), Mathf.Lerp(z0, z1, (i + 1) / (float)n), list);
            }
            return list;
        }

        static void Strip(CityGrid g, float z0, float z1, List<Patch> list)
        {
            var e = Empire(g);
            var r = CityRect(g);
            var park = Park(g);
            var res = Reservoir(g);
            float zm = (z0 + z1) * 0.5f;
            var edges = new List<System.Func<float, float>> { _ => e.x - Reach, z => JerseyShore(g, z), z => WestShore(g, z) };
            if (zm > r.yMin && zm < r.yMax) { edges.Add(_ => r.xMin); edges.Add(_ => r.xMax); }
            if (zm > park.yMin && zm < park.yMax)
            {
                edges.Add(_ => park.xMin);
                if (zm > res.yMin && zm < res.yMax) { edges.Add(_ => res.xMin); edges.Add(_ => res.xMax); }
                edges.Add(_ => park.xMax);
            }
            edges.Add(z => EastShore(g, z));
            edges.Add(z => BrooklynShore(g, z));
            edges.Add(_ => e.x + Reach);
            for (int i = 0; i + 1 < edges.Count; i++)
            {
                float w0 = edges[i](z0), w1 = edges[i](z1), e0 = edges[i + 1](z0), e1 = edges[i + 1](z1);
                if (Mathf.Max(e0 - w0, e1 - w1) < 0.01f) continue;
                var s = At(g, new Vector2((w0 + w1 + e0 + e1) * 0.25f, zm));
                if (s == Surface.City) continue;
                list.Add(new Patch { surface = s, sw = new Vector2(w0, z0), nw = new Vector2(w1, z1), ne = new Vector2(e1, z1), se = new Vector2(e0, z0) });
            }
        }

        /// <summary>
        /// Low-detail blocks on the land within <see cref="BuildingReach"/>: Manhattan's every block (towers downtown), and
        /// sparser low-rise across the rivers with tower clusters at Jersey City, Long Island City and Downtown Brooklyn.
        /// </summary>
        public static List<Block> Buildings(CityGrid g, int seed)
        {
            var rng = new System.Random(seed * 13 + 5);
            var e = Empire(g);
            var keepOut = new List<Rect> { Grow(CityRect(g), 30f) };
            var wtc = Vector2.zero;
            foreach (var p in LandmarkBuilder.Placements(g))
                if (p.kind == Landmark.OneWorldTrade)
                {
                    wtc = p.center;
                    keepOut.Add(Grow(new Rect(p.center - p.footprint * 0.5f, p.footprint), 40f));
                }
            var clusters = new[]
            {
                new Vector2(JerseyShore(g, wtc.y) - 450f, wtc.y),
                new Vector2(BrooklynShore(g, e.y + 700f) + 500f, e.y + 700f),
                new Vector2(BrooklynShore(g, wtc.y - 200f) + 500f, wtc.y - 200f),
            };

            var list = new List<Block>();
            int n = Mathf.CeilToInt(BuildingReach / Pitch);
            for (int iz = -n; iz <= n; iz++)
            for (int ix = -n; ix <= n; ix++)
            {
                double keep = rng.NextDouble(), sizeRoll = rng.NextDouble(), heightRoll = rng.NextDouble(), jx = rng.NextDouble(), jz = rng.NextDouble();
                var centre = e + new Vector2(ix, iz) * Pitch + new Vector2((float)jx - 0.5f, (float)jz - 0.5f) * (Pitch * 0.2f);
                float distance = Vector2.Distance(centre, e);
                bool manhattan = InManhattan(g, centre);
                if (!manhattan && keep > (distance < 4000f ? 0.55 : 0.2)) continue;
                float size = Pitch * Mathf.Lerp(0.45f, manhattan ? 0.8f : 0.65f, (float)sizeRoll);
                var rect = new Rect(centre - Vector2.one * (size * 0.5f), Vector2.one * size);
                if (distance + size > BuildingReach || !AllLand(g, rect)) continue;
                bool blocked = false;
                foreach (var k in keepOut) blocked |= k.Overlaps(rect);
                if (blocked) continue;

                float lo, hi;
                if (manhattan) (lo, hi) = Vector2.Distance(centre, wtc) < 700f ? (90f, 240f) : (30f, 110f);
                else
                {
                    bool cluster = false;
                    foreach (var c in clusters) cluster |= Vector2.Distance(centre, c) < 550f;
                    float shore = centre.x < e.x ? JerseyShore(g, centre.y) - centre.x : centre.x - BrooklynShore(g, centre.y);
                    (lo, hi) = cluster ? (70f, 200f) : shore < 900f ? (15f, 45f) : (8f, 24f);
                }
                list.Add(new Block { rect = rect, height = Mathf.Lerp(lo, hi, (float)(heightRoll * heightRoll)), stone = ((ix * 7 + iz * 3) & 3) != 0 });
            }
            return list;
        }

        static bool AllLand(CityGrid g, Rect r) =>
            At(g, r.min) == Surface.Land && At(g, r.max) == Surface.Land &&
            At(g, new Vector2(r.xMin, r.yMax)) == Surface.Land && At(g, new Vector2(r.xMax, r.yMin)) == Surface.Land;

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + 2f * by, r.height + 2f * by);
    }
}
```

`Towers_RiseDowntown` needs at least ten 90 m+ blocks near One World Trade. The 700 m downtown circle holds about 120 Manhattan cells. With `heightRoll²`, about 40% of them reach 90 m+. If the Jersey City count misses (that cluster has only about 30 cells at the 0.55 keep rate), raise the cluster keep rate to 1 rather than lowering the assertion.

`Assets/Game/Editor/City/HorizonBuilder.cs`:

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The cheap ring past the skyline out to the horizon (<see cref="HorizonPlan"/>): flat land, rivers, harbour and park
    /// as one ground mesh, and the far blocks as FarFacade masses in eight sectors so the camera culls most of them. No
    /// colliders, no shadows.
    /// </summary>
    public static class HorizonBuilder
    {
        public static void Build(CityGrid grid, int seed, Transform root)
        {
            var parent = new GameObject("Horizon").transform;
            parent.SetParent(root, false);
            parent.gameObject.isStatic = true;

            var ground = new MatMesh();
            foreach (var p in HorizonPlan.Ground(grid))
                ground.Quad(Surface(p.surface), V(p.sw), V(p.nw), V(p.ne), V(p.se), 50f);
            ground.CreateObject("Ground", parent, $"{CityBuilder.MeshFolder}/HorizonGround.asset", castShadows: false);

            var palette = MaterialLibrary.Palette;
            var e = HorizonPlan.Empire(grid);
            var rng = new System.Random(seed * 17 + 9);
            var chunks = new Dictionary<int, MatMesh>();
            foreach (var b in HorizonPlan.Buildings(grid, seed))
            {
                var d = b.rect.center - e;
                int key = Mathf.RoundToInt((Mathf.Atan2(d.y, d.x) + Mathf.PI) / (Mathf.PI / 4f)) % 8;
                if (!chunks.TryGetValue(key, out var mm)) chunks[key] = mm = new MatMesh();
                var tint = SkylineRing.Tint(rng, b.stone ? palette.farStone : palette.farBrick);
                mm.Mass(Mat.FarFacade, Mat.FarFacade, b.rect, 0f, b.height, 1f, 4f, tint);
            }
            foreach (var kv in chunks)
                kv.Value.CreateObject($"Horizon_{kv.Key}", parent, $"{CityBuilder.MeshFolder}/Horizon_{kv.Key}.asset", castShadows: false);
        }

        static Vector3 V(Vector2 p) => new Vector3(p.x, 0f, p.y);

        static Mat Surface(HorizonPlan.Surface s) =>
            s == HorizonPlan.Surface.Water ? Mat.FarWater : s == HorizonPlan.Surface.Park ? Mat.FarPark : Mat.FarLand;
    }
}
```

`CityBuilder.BuildGround`: replace the quad (the collider stays as it is).

```csharp
        static void BuildGround(CityGrid grid, Transform root)
        {
            var bounds = grid.Bounds;
            var r = HorizonPlan.CityRect(grid);
            var mm = new MatMesh();
            mm.Quad(Mat.Asphalt, new Vector3(r.xMin, 0f, r.yMin), new Vector3(r.xMin, 0f, r.yMax),
                new Vector3(r.xMax, 0f, r.yMax), new Vector3(r.xMax, 0f, r.yMin), 5f);
            var go = mm.CreateObject("Asphalt", root, $"{MeshFolder}/Asphalt.asset", castShadows: false);
            var c = new Vector3(bounds.center.x, 0f, bounds.center.y);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(c.x, -0.5f, c.z);
            box.size = new Vector3(bounds.width + 400f, 1f, bounds.height + 400f);
        }
```

Before changing it, grep the editor and runtime for anything that relied on the old 7 km asphalt extent (`"Asphalt"`, `3500`). The ground's UV scale stays 5, so the asphalt texture tiles the same.

`WorldBuilder.BuildCityScene`, after `SkylineRing.Build(...)`:

```csharp
            HorizonBuilder.Build(layout.CreateGrid(), layout.seed, world);
```

- [ ] **Step 4: Recompile and run the tests; expect all pass (379)**

- [ ] **Step 5: Commit**

```
git add Assets/Game/Editor/City/HorizonPlan.cs Assets/Game/Editor/City/HorizonPlan.cs.meta Assets/Game/Editor/City/HorizonBuilder.cs Assets/Game/Editor/City/HorizonBuilder.cs.meta Assets/Game/Editor/City/SkylineRing.cs Assets/Game/Editor/City/CityBuilder.cs Assets/Game/Editor/Look/MaterialLibrary.cs Assets/Game/Editor/WorldBuilder.cs Assets/Game/Tests/EditMode/HorizonTests.cs Assets/Game/Tests/EditMode/HorizonTests.cs.meta
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Horizon ring: the Hudson and New Jersey, the East River and Brooklyn, Central Park, downtown and the harbour"
```

---

## Task 7: Build World and play checks

- [ ] **Step 1: Build World.** Expect `[NYC] World built` and no new errors in the Editor log. Check that `Assets/Scenes/Empire102.unity`, `Generated/Probes/EmpireTopProbe.exr`, `Generated/Meshes/City/HorizonGround.asset` and `Horizon_*.asset` exist. Log the horizon's vertex count (`Debug.Log` from a throwaway eval). Stop and rethink if the meshes together pass about 150k vertices.
- [ ] **Step 2: Edit-mode previews** (extend `Builds/agent/esb_top_preview.cs` to open `Empire102` additively). Take captures from the 102nd-floor room looking north, south, east and west, at day 0 and day 1 (set through `DayCycle`'s day and `Apply` by reflection, as before). Look for:
  - water on both sides of Manhattan;
  - the park;
  - downtown and One World Trade;
  - no visible edge where the ground ends;
  - steel frames lined up with the shell's mullions.
- [ ] **Step 3: Play mode.** Start: `open_bootstrap`, `editor.playmode start`, wait 25 s, `play_1_boot`, `release_keys`. With `esb_ride`:
  - `board:ExpressElevator` → `go` → `board:ShuttleElevator` → `go` → walk to the sky car's landing → `board:SkyElevator` → `go`;
  - `report` must show the player in `Empire102`, the area `EmpireFloor`, the camera far clip near 12 000 and `RenderSettings.fogDensity` about a third of the street value;
  - capture all four views by day;
  - check the corgi arrives in the car with the player and steps out with him;
  - ride down to 86: `Empire102` unloads; then down to 80 and to the lobby;
  - back on the street, far clip 3000 and fog density back to its street value.
- [ ] **Step 4: Night.** Repeat the 102nd-floor captures with the evening story fast-forwarded to after ignition (`esb_play_capture` with the night prefix). The far blocks' windows must be lit and the rivers dark with sky reflections.
- [ ] **Step 5: The street and the penthouse are unchanged.** Capture from the Meridian's door and the usual street spot (compare with Stage 3's captures) and from the penthouse terrace. The penthouse now sees further (it's at about 224 m); note this.
- [ ] **Step 6: Restore Editor side effects by name** (Global Constraints list). Commit the rebuild, staging by explicit path:
  - the scenes (City, Empire86, the new Empire102 and its meta);
  - `EditorBuildSettings`;
  - the new and changed Empire and City meshes;
  - the new probes and the EmpireDeck/Gallery/Lobby/Penthouse probes if they changed;
  - the new `FarWater`/`FarLand`/`FarPark` materials and their metas;
  - NightGlow if it changed.

```
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Rebuild the world: the 102nd floor and the horizon"
```

---

## Task 8: Handoff, web build, publish

- [ ] **Step 1: HANDOFF.md.**
  - Add item 12 (Stage 4): what was built, the 12 km deviation and why, the squeezed geography, known limits, the web build size and the test count.
  - Add the run-animation fix (16ea8de):
    - the run plays at the stride's speed (4.17 m/s);
    - the hips are grounded from the toes and ankles, keeping 35% of the flight;
    - `Footsteps.runStride` is 1.09.
  - Update the status note: the Empire State visit is complete.
  - Update section 7 (next steps) to what's left.
- [ ] **Step 2: Web build.** `unity command build run --project-path . --target WebGL --output-path WebBuild --confirm true`. Poll the `WebBuild\Build` timestamps until the log says `Build Finished, Result: Success.` Check `WebBuild.data.unityweb` stays under 90 MB.
- [ ] **Step 3: Check.** `python -m http.server 8765 --directory WebBuild` in the background, then `python Builds/agent/web_check.py http://localhost:8765/ Builds/agent/web_check.png`. Look at the capture. Stop the server.
- [ ] **Step 4: Restore Editor side effects again.** Copy `WebBuild/Build/*` into `docs/Build/`. Commit `HANDOFF.md` and `docs/Build`:

```
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Stage 4 handoff and web build"
```

- [ ] **Step 5: Push** `git push origin luxury-phase-3:main` (with the approval card), then run `Builds/agent/reimport_urp.cs`.

---

## Self-review

**Spec coverage:**
- **102nd-floor observatory, narrow room with floor-to-ceiling windows on every side and a slim metal frame:** Tasks 2, 4 and 5. The room is a ring 2.5–8 m wide round the core. The panes run from 5 cm above the floor to the ceiling, with 12 cm steel mullions every 1.6 m inside and out.
- **A separate small elevator 86 → 102 on the existing `Elevator`, scene `Empire102`:** Task 3 (the `SkyElevator`; the `Empire102` scene is built in Task 4).
- **Altitude look:** Task 1. The far clip grows from 3 km (to 12 km, see the deviation) and the fog falls to a third above 100 m. Both return below 100 m. The height feeds `DayCycle.Sample`, so sunset and night still blend; the test covers days 0, 0.6 and 1.
- **Horizon ring:** Task 6.
  - West: the Hudson and the New Jersey shore.
  - East: the East River with Brooklyn and Queens.
  - North: Central Park as a green rectangle (plus its reservoir).
  - South: downtown round the existing One World Trade, and the harbour.
  - The ground uses solid materials and the buildings use `FarFacade`.
- **Tests:**
  - elevator stops lobby/80/86/102 with their scene names (`EmpireElevatorTests`);
  - far clip and fog at 0, 100 and 380 m (`AltitudeViewTests`);
  - plus the layout, room, shell and horizon tests.
- **Play checks** (102 by day and by night, the corgi follows) and **the web build:** Tasks 7 and 8.

**Placeholder scan:** every code step has full code. Task 7 extends git-ignored agent scripts already used in Stage 3 (`esb_top_preview.cs`, `esb_ride.cs`, `esb_play_capture.cs`); those changes are capture plumbing, not shipped code.

**Type consistency:**
- `Stop`, `Opening`, `EmpireWalls.Hole`/`Side`, `L.Box` and `L.Subtract` are used as defined in `EmpireTopLayout`/`EmpireWalls`.
- `EmpireElevatorBuilder.Build` now returns three cars. Its only other caller, `EmpireStateBuilder.Build`, ignores the result.
- `MatMesh.Mass(..., Color)` and `SkylineRing.Tint(System.Random, Color)` match their signatures.
- `Mat` values are appended at the end of the enum, so existing material asset names don't shift.
- The two `TopFloor` mesh assets are kept apart (the scene's mesh is `TopFloorRoom`).

**Risks to watch while executing:**
1. **When the far clip takes effect.** `AltitudeLook` relies on URP raising `beginCameraRendering` before culling. If play mode shows the far ring clipped at 3 km, set the far clip from a `LateUpdate` with `[DefaultExecutionOrder(10000)]` (after `CinemachineBrain`) instead.
2. **Expected test counts** assume the existing suites are unchanged (360 + 3 + 3 + 1 + 6 + 1 + 5 = 379).
3. **Download size** (about 3,300 masses plus the ground).
4. **A far-away ring under the sky.** If the sky's lower half shows at the ground's edge at night, lower the night fog scale less (keep `TopFog` for day and lift it toward 0.5 at night) rather than adding geometry.
