# Empire State Visit, Stage 3: Elevators, the 80th Floor and the 86th-Floor Deck — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** From the Empire State lobby, the player (and the corgi) rides an express elevator to the 80th-floor exhibit gallery, changes to a shuttle up to the 86th floor, walks through the indoor observatory onto the open-air deck, looks out over the city, uses the coin-operated binoculars, and rides back down.

**Architecture:** The game's `Elevator` becomes a general two-stop car: a position, floor number, scene and prompt per stop, and a ride area. Two Empire State cars live in the City scene under `EmpireState` (so they outlive the floor scenes): the express (lobby ↔ 80) and the shuttle (80 ↔ 86). Only the car is drawn during a ride, so the express can move sideways as well as up (the lobby lies east of the narrow upper tower). The 80th floor (`Empire80`) and the 86th floor (`Empire86`) are new additively loaded scenes, built in code and loaded by the elevators before they leave. The tower's facade is single-sided, so from inside a room built with its own window walls you see the real city. The 86th-floor pavilion gets a close-up exterior with windows and four doorways onto the deck.

**Tech Stack:** Unity 6000.6.11f1, URP, WebGL, Cinemachine 3, NUnit edit-mode tests, the `unity` CLI.

## Global Constraints

- Commit author is **Anonymous <anonymous@example.com>**: `git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "..."`. No real name anywhere.
- Stage files by explicit path. Never `git checkout -- .` or a broad clean. Never commit Editor side effects (HANDOFF section 5 list: URP global settings, `ProjectSettings/*` except a wanted `EditorBuildSettings` change, `.vsconfig`, `NY-Life.slnx`, Awning1/2/4, Hair and Tie `.mat`, `NYC_*.asset`, the TMP fallback font, City and Lobby probes, `PostProcess.asset` and its meta, the belfast HDRI meta, regenerated animator controllers). Keep `PenthouseProbe.exr` changes.
- Don't overwrite `docs/index.html` or `docs/TemplateData`. Pushing to `main` needs the approval card.
- Assets must be CC0, MIT or CC-BY with credit; this stage builds everything in code and generates its textures.
- No file over 100 MB; the site under 1 GB; stop and report if `WebBuild.data.unityweb` passes 90 MB.
- The evening story, its clock and the party are unchanged (spec). Riding an Empire State car must not count as heading to the penthouse.
- URP lights: at most 4 additional lights affect one object (`m_AdditionalLightsPerObjectLimit: 4`), so each new room has at most 4 point lights on one renderer.
- Don't edit Unity assets or scripts while a build runs; run eval scripts one at a time.

**Commands** (from the project root):
- Recompile: `unity command script eval --project-path . --file Builds/agent/refresh.cs`, then wait 40 s.
- Tests: `powershell -NoProfile -File Builds\agent\run_tests.ps1` (325 pass before this stage).
- Build World: `unity command script eval --project-path . --file Builds/agent/build_world.cs --timeout 600` (about 40 s; check `$env:LOCALAPPDATA\Unity\Editor\Editor.log` for `[NYC] World built`).

**Key numbers:** block (2,−3); tower centre c = (415, −290); `FloorHeight` 3.6875; `FloorY(80)` = 297.875, `FloorY(81)` = 301.5625; tier 4 (floors 72–81) is 54.45 × 39.9 m; tier 5 (81–86) 44.77 × 35.34 m, roof (deck) at 320; the crown's deck slab top is 320.2; lobby hall x 441.5–474, z −296 to −284; turnstiles at x 463.

---

## File map

| File | Responsibility |
|---|---|
| `Runtime/World/AreaZone.cs` (modify) | `Area` gains `EmpireFloor`, `EmpireDeck`, `EmpireElevator` |
| `Runtime/Elevator/ElevatorRoute.cs` (new) | Pure maths: car position between stops, floor counter, scenes to load/unload |
| `Runtime/Elevator/Elevator.cs` (modify) | General two-stop car |
| `Editor/SerializedTools.cs` (modify) | Assigns `Vector3` values |
| `Editor/Hero/HeroTowerBuilder.cs` (modify) | Meridian car on the new fields; `Button` internal |
| `Editor/Empire/EmpireTopLayout.cs` (new) | Where the gallery, pavilion, deck and both cars are; openings; rect subtraction |
| `Editor/Empire/EmpireWalls.cs` (new) | Walls with openings on any face, panes |
| `Editor/Empire/EmpireLayout.cs` (modify) | Smaller pavilion; express car pocket in the base colliders |
| `Editor/City/LandmarkBuilder.cs` (modify) | Crown without the pavilion; plain pavilion; paved deck slab |
| `Editor/Empire/EmpirePavilion.cs` (new) | The pavilion's close-up exterior |
| `Editor/Empire/EmpireElevatorBuilder.cs` (new) | The two cars, their landings and buttons |
| `Editor/Empire/EmpireStateBuilder.cs` (modify) | Pavilion LOD parts; builds the elevators |
| `Editor/Empire/EmpireLobbyPlan.cs`, `EmpireLobbyPieces.cs`, `EmpireLobbyBuilder.cs` (modify) | The working express door in the lobby |
| `Runtime/World/EmpireLobbyStreamer.cs` (modify) | Doesn't load/unload mid-ride; follows loads made by the elevator |
| `Editor/Look/MaterialLibrary.cs`, `ProceduralTextures.cs` (modify) | `Mat.SepiaPhoto` |
| `Editor/Empire/EmpireTopPieces.cs` (new) | Photo wall, model case, bench, binoculars, door frame, core walls |
| `Editor/Empire/EmpireGalleryPlan.cs`, `EmpireGalleryBuilder.cs` (new) | The `Empire80` scene |
| `Editor/Empire/EmpireDeckPlan.cs`, `EmpireDeckBuilder.cs` (new) | The `Empire86` scene |
| `Runtime/World/BinocularMath.cs`, `Binoculars.cs` (new) | Coin-operated binoculars |
| `Runtime/Audio/AmbientAudio.cs`, `TrafficAudio.cs`, `Runtime/Player/CameraZoom.cs` (modify) | Sound and camera for the new areas |
| `Editor/WorldBuilder.cs` (modify) | Builds, lists and bakes the two new scenes |

---

## Task 1: A general two-stop elevator

**Files:**
- Modify: `Assets/Game/Runtime/World/AreaZone.cs`, `Assets/Game/Runtime/Elevator/Elevator.cs`, `Assets/Game/Editor/SerializedTools.cs`, `Assets/Game/Editor/Hero/HeroTowerBuilder.cs`
- Create: `Assets/Game/Runtime/Elevator/ElevatorRoute.cs`
- Test: `Assets/Game/Tests/EditMode/ElevatorRouteTests.cs`

**Interfaces:**
- Produces: `Area.EmpireFloor`, `Area.EmpireDeck`, `Area.EmpireElevator`; `ElevatorRoute.CarPosition(Vector3, Vector3, float)`, `FloorShown(int, int, float)`, `SceneFor(string[], int)`, `SceneToUnload(string[], int)`; `Elevator` serialized fields `stopPositions` (Vector3[2]), `floorNumbers` (int[2]), `stopScenes` (string[2]), `panelPrompts` (string[2]), `rideArea` (Area); `HeroTowerBuilder.Button(...)` internal.

- [ ] **Step 1: Write the failing test**

```csharp
using NUnit.Framework;
using NycGame.Elevators;
using UnityEngine;

namespace NycGame.Tests
{
    public class ElevatorRouteTests
    {
        [Test]
        public void Car_StartsAndEndsAtItsStops_EvenWhenTheyDifferSideways()
        {
            var a = new Vector3(453.5f, 0.16f, -297.47f);
            var b = new Vector3(412f, 297.885f, -287.47f);
            Assert.AreEqual(a, ElevatorRoute.CarPosition(a, b, 0f));
            Assert.AreEqual(b, ElevatorRoute.CarPosition(a, b, 1f));
            Assert.AreEqual((a.y + b.y) * 0.5f, ElevatorRoute.CarPosition(a, b, 0.5f).y, 1e-3f);
            Assert.Less(ElevatorRoute.CarPosition(a, b, 0.1f).y - a.y, (b.y - a.y) * 0.1f, "eases out of the stop");
        }

        [Test]
        public void FloorCounter_CountsBetweenTheStopsFloors()
        {
            Assert.AreEqual(1, ElevatorRoute.FloorShown(1, 80, 0f));
            Assert.AreEqual(80, ElevatorRoute.FloorShown(1, 80, 1f));
            Assert.AreEqual(83, ElevatorRoute.FloorShown(80, 86, 0.5f));
            Assert.AreEqual(80, ElevatorRoute.FloorShown(86, 80, 1f));
        }

        [Test]
        public void Scenes_LoadBeforeLeaving_AndTheTopOneUnloadsAtTheBottom()
        {
            var express = new[] { "EmpireLobby", "Empire80" };
            Assert.AreEqual("Empire80", ElevatorRoute.SceneFor(express, 1));
            Assert.AreEqual("EmpireLobby", ElevatorRoute.SceneFor(express, 0));
            Assert.AreEqual("Empire80", ElevatorRoute.SceneToUnload(express, 0));
            Assert.IsNull(ElevatorRoute.SceneToUnload(express, 1));
            var penthouse = new[] { "", "Penthouse" };
            Assert.IsNull(ElevatorRoute.SceneFor(penthouse, 0));
            Assert.AreEqual("Penthouse", ElevatorRoute.SceneToUnload(penthouse, 0));
        }
    }
}
```

- [ ] **Step 2: Run to verify it fails** — compile error (`ElevatorRoute` missing).

- [ ] **Step 3: The areas.** In `AreaZone.cs`:

```csharp
    public enum Area { Street, Lobby, Elevator, Penthouse, Terrace, Shop, EmpireLobby, EmpireFloor, EmpireDeck, EmpireElevator }
```

- [ ] **Step 4: `ElevatorRoute.cs`**

```csharp
using UnityEngine;

namespace NycGame.Elevators
{
    /// <summary>Where a two-stop car is on its way, which floor its counter shows, and which scenes its stops need.</summary>
    public static class ElevatorRoute
    {
        public static float Ease(float travel01) => Mathf.SmoothStep(0f, 1f, travel01);

        /// <summary>The car's position on the way; the stops can differ sideways as well as in height (only the car is drawn during a ride).</summary>
        public static Vector3 CarPosition(Vector3 from, Vector3 to, float travel01) => Vector3.Lerp(from, to, Ease(travel01));

        public static int FloorShown(int fromFloor, int toFloor, float travel01) => Mathf.RoundToInt(Mathf.Lerp(fromFloor, toFloor, Ease(travel01)));

        /// <summary>The scene a stop needs loaded before the car leaves for it, or null.</summary>
        public static string SceneFor(string[] scenes, int stop) =>
            scenes != null && stop >= 0 && stop < scenes.Length && !string.IsNullOrEmpty(scenes[stop]) ? scenes[stop] : null;

        /// <summary>Back at the bottom stop, the top stop's scene is no longer needed.</summary>
        public static string SceneToUnload(string[] scenes, int arrivedAt) => arrivedAt == 0 ? SceneFor(scenes, 1) : null;
    }
}
```

- [ ] **Step 5: Generalise `Elevator`.** Replace the fields `stopHeights`, `topFloorNumber` and `penthouseScene` with:

```csharp
        [SerializeField] Vector3[] stopPositions = { Vector3.zero, new Vector3(0f, 224f, 0f) };
        [SerializeField] int[] floorNumbers = { 1, 57 };
        [SerializeField] string[] stopScenes = { "", "Penthouse" };
        [SerializeField] string[] panelPrompts = { "Go to the penthouse", "Go down to the lobby" };
        [SerializeField] Area rideArea = Area.Elevator;
```

Change the class summary to: "Drives a two-stop elevator car (stop 0 at the bottom). Loads the scene a stop needs before leaving for it, unloads the top stop's scene once back at the bottom, and never leaves the player stranded. The Meridian's car runs from the lobby to the penthouse; the Empire State's run from the lobby to the 80th floor and from the 80th to the 86th."

Then:
- `Awake`: `SetCarHeight(stopHeights[0]);` → `SetCarPosition(stopPositions[0]);`
- `PanelPrompt => panelPrompts[machine.CurrentFloor];`
- In `Update`'s moving branch:

```csharp
            if (machine.State == ElevatorState.Moving)
            {
                int from = machine.CurrentFloor, to = machine.TargetFloor;
                SetCarPosition(ElevatorRoute.CarPosition(stopPositions[from], stopPositions[to], machine.Travel01));
                // The camera's wall check runs in LateUpdate; without this it tests the car where physics last left it.
                Physics.SyncTransforms();
                if (rider != null)
                    GameUI.Instance?.ShowFloor(ElevatorRoute.FloorShown(floorNumbers[from], floorNumbers[to], machine.Travel01), to > from);
            }
```

- `OnDestinationRequested`:

```csharp
        void OnDestinationRequested(int floor)
        {
            string scene = ElevatorRoute.SceneFor(stopScenes, floor);
            if (scene != null && !SceneManager.GetSceneByName(scene).isLoaded)
            {
                AsyncOperation op = null;
                try { op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive); }
                catch (System.Exception e) { Debug.LogException(e); }

                if (op == null) { machine.NotifyDestinationReady(false); return; }
                op.completed += _ => machine.NotifyDestinationReady(SceneManager.GetSceneByName(scene).isLoaded);
                return;
            }
            machine.NotifyDestinationReady(true);
        }
```

- `OnDeparted`: `SetOverride(Area.Elevator)` → `SetOverride(rideArea)`.
- `OnArrived`: first line `SetCarPosition(stopPositions[floor]);` (keep its comment); replace the penthouse unload with:

```csharp
            string unload = ElevatorRoute.SceneToUnload(stopScenes, floor);
            if (unload != null && SceneManager.GetSceneByName(unload).isLoaded)
                SceneManager.UnloadSceneAsync(unload);
```

- Replace `SetCarHeight` with `void SetCarPosition(Vector3 p) => car.position = p;`

- [ ] **Step 6: `SerializedTools`** — add before `case System.Collections.IList list:`

```csharp
                case Vector3 v: prop.vector3Value = v; break;
```

- [ ] **Step 7: The Meridian car.** In `HeroTowerBuilder.BuildElevator`, replace the `stopHeights`, `topFloorNumber` and `penthouseScene` lines with:

```csharp
            SerializedTools.Set(elevator, "stopPositions", new List<Vector3> { new Vector3(cx, carStops[0], carZ), new Vector3(cx, carStops[1], carZ) });
            SerializedTools.Set(elevator, "floorNumbers", new List<int> { 1, L.PenthouseFloorNumber });
            SerializedTools.Set(elevator, "stopScenes", new List<string> { "", "Penthouse" });
            SerializedTools.Set(elevator, "panelPrompts", new List<string> { "Go to the penthouse", "Go down to the lobby" });
            SerializedTools.Set(elevator, "rideArea", Area.Elevator);
```

and change `static void Button(` to `internal static void Button(`.

- [ ] **Step 8: Recompile and run the tests** — all pass (328).

- [ ] **Step 9: Commit**

```
git add Assets/Game/Runtime/World/AreaZone.cs Assets/Game/Runtime/Elevator/ElevatorRoute.cs Assets/Game/Runtime/Elevator/ElevatorRoute.cs.meta Assets/Game/Runtime/Elevator/Elevator.cs Assets/Game/Editor/SerializedTools.cs Assets/Game/Editor/Hero/HeroTowerBuilder.cs Assets/Game/Tests/EditMode/ElevatorRouteTests.cs Assets/Game/Tests/EditMode/ElevatorRouteTests.cs.meta
git commit -m "General two-stop elevator: per-stop positions, floors, scenes and prompts"
```

---

## Task 2: Upper-floor layout, walls with openings, the express car's pocket

**Files:**
- Create: `Assets/Game/Editor/Empire/EmpireTopLayout.cs`, `Assets/Game/Editor/Empire/EmpireWalls.cs`
- Modify: `Assets/Game/Editor/Empire/EmpireLayout.cs`, `Assets/Game/Editor/Empire/EmpireLobbyPlan.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireTopLayoutTests.cs` (new), `Assets/Game/Tests/EditMode/EmpireLayoutTests.cs` (modify)

**Interfaces:**
- Consumes: `EmpireLayout.*`, `EmpireFacade.Layout/Sill/Head/Window`, `EmpireLobbyPlan.Hall/ElevatorX/TurnstileX`.
- Produces: everything in `EmpireTopLayout` and `EmpireWalls` below; `EmpireLobbyPlan.ExpressX(g)`, `ExpressDoor(g)`, `IsExpress(g, p)`.

- [ ] **Step 1: Write the failing tests** — new `EmpireTopLayoutTests.cs`:

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireTopLayoutTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();
        static bool Inside(Rect outer, Rect r) =>
            r.xMin >= outer.xMin - 1e-4f && r.xMax <= outer.xMax + 1e-4f && r.yMin >= outer.yMin - 1e-4f && r.yMax <= outer.yMax + 1e-4f;

        [Test]
        public void TheGallery_IsOnThe80thFloor_InsideItsTier()
        {
            var g = Grid();
            var t = EmpireLayout.Tiers()[4];
            Assert.LessOrEqual(t.firstFloor, EmpireTopLayout.GalleryFloor);
            Assert.Greater(t.firstFloor + t.floors, EmpireTopLayout.GalleryFloor);
            Assert.IsTrue(Inside(EmpireTopLayout.GalleryTier(g), EmpireTopLayout.Gallery(g)));
            Assert.IsTrue(Inside(EmpireTopLayout.Gallery(g), EmpireTopLayout.Core(g)));
            Assert.Greater(EmpireTopLayout.GalleryCeiling - EmpireTopLayout.GalleryY, 3f);
        }

        [Test]
        public void GalleryWindows_MatchTheFacade_AndFitTheStorey()
        {
            var tier = EmpireTopLayout.GalleryTier(Grid());
            foreach (float len in new[] { tier.width, tier.height })
            {
                var w = EmpireTopLayout.GalleryWindows(len);
                Assert.AreEqual(2 * EmpireFacade.Layout(len).modules, w.Count);
                foreach (var o in w)
                {
                    Assert.Greater(o.a, EmpireTopLayout.WallInset);
                    Assert.Less(o.b, len - EmpireTopLayout.WallInset);
                    Assert.Greater(o.lo, EmpireTopLayout.GalleryY);
                    Assert.Less(o.hi, EmpireTopLayout.GalleryCeiling);
                }
            }
        }

        [Test]
        public void Elevators_RunLobbyTo80_And80To86_WithTheirDoorsOnTheWalls()
        {
            var g = Grid();
            var ex = EmpireTopLayout.Express(g);
            var sh = EmpireTopLayout.Shuttle(g);
            var hall = EmpireLobbyPlan.Hall(g);
            var core = EmpireTopLayout.Core(g);
            Assert.AreEqual(hall.yMin, ex[0].Doorway.z, 1e-4f);
            Assert.AreEqual(EmpireLobbyPlan.ExpressX(g), ex[0].Doorway.x, 1e-4f);
            Assert.Less(ex[0].Doorway.x, EmpireLobbyPlan.TurnstileX(g) - 2f, "past the turnstiles");
            Assert.AreEqual(core.yMax, ex[1].Doorway.z, 1e-4f);
            Assert.AreEqual(core.yMin, sh[0].Doorway.z, 1e-4f);
            Assert.AreEqual(EmpireTopLayout.PavilionCore(g).yMin, sh[1].Doorway.z, 1e-4f);
            Assert.AreEqual(EmpireTopLayout.GalleryY, ex[1].car.y, 0.02f);
            Assert.AreEqual(EmpireTopLayout.DeckTop, sh[1].car.y, 0.02f);
            Assert.AreEqual(ex[0].doorYaw, ex[1].doorYaw, "the express car doesn't turn on the way");
            Assert.AreEqual(sh[0].car.x, sh[1].car.x, 1e-4f);
            Assert.AreEqual(sh[0].car.z, sh[1].car.z, 1e-4f);
            Assert.IsTrue(Inside(core, ex[1].Pocket) && Inside(core, sh[0].Pocket), "80th-floor cars sit in the core");
            Assert.IsTrue(Inside(EmpireTopLayout.PavilionCore(g), sh[1].Pocket));
            Assert.IsFalse(ex[1].Pocket.Overlaps(sh[0].Pocket));
            foreach (var s in ex.Concat(sh))
                Assert.AreEqual(1f, Vector3.Dot(s.DoorNormal, (s.Doorway - s.car).normalized), 1e-4f);
        }

        [Test]
        public void TheDeck_HasRoomToWalk_RoundThePavilion()
        {
            var g = Grid();
            var inner = EmpireTopLayout.DeckInner(g);
            var pav = EmpireTopLayout.Pavilion(g);
            const float piers = 0.3f;
            Assert.GreaterOrEqual(pav.xMin - piers - inner.xMin, 3f);
            Assert.GreaterOrEqual(inner.xMax - pav.xMax - piers, 3f);
            Assert.GreaterOrEqual(pav.yMin - piers - inner.yMin, 3f);
            Assert.GreaterOrEqual(inner.yMax - pav.yMax - piers, 3f);
            Assert.AreEqual(EmpireLayout.Crown[0].top, EmpireTopLayout.PavilionTop, 1e-4f);
        }

        [Test]
        public void PavilionOpenings_AreSymmetric_WithOneDoorInTheMiddle()
        {
            var pav = EmpireTopLayout.Pavilion(Grid());
            foreach (float len in new[] { pav.width, pav.height })
            {
                var o = EmpireTopLayout.PavilionOpenings(len);
                Assert.AreEqual(1, o.Count(x => x.door));
                var d = o.First(x => x.door);
                Assert.AreEqual(len * 0.5f, (d.a + d.b) * 0.5f, 1e-3f);
                Assert.AreEqual(EmpireTopLayout.DeckTop, d.lo, 1e-4f);
                for (int i = 0; i < o.Count; i++)
                {
                    Assert.AreEqual(len - o[i].b, o[o.Count - 1 - i].a, 1e-3f, "symmetric");
                    if (i > 0) Assert.Greater(o[i].a, o[i - 1].b + 0.5f, "a pier between openings");
                }
                Assert.Less(o.Max(x => x.hi), EmpireTopLayout.PavilionCeiling);
            }
        }

        [Test]
        public void Subtract_CoversTheRect_ExceptTheHoles()
        {
            var outer = new Rect(0f, 0f, 14f, 8f);
            var holes = new[] { new Rect(1.53f, 5.06f, 2.94f, 2.94f), new Rect(8.53f, 0f, 2.94f, 2.94f) };
            var parts = EmpireTopLayout.Subtract(outer, holes);
            for (float x = 0.05f; x < 14f; x += 0.1f)
            for (float z = 0.05f; z < 8f; z += 0.1f)
            {
                var p = new Vector2(x, z);
                Assert.AreEqual(holes.Any(h => h.Contains(p)) ? 0 : 1, parts.Count(r => r.Contains(p)), $"{x},{z}");
            }
        }

        [Test]
        public void Walls_LeaveTheirHolesOpen_AndFaceTheirNormal()
        {
            var side = EmpireWalls.Outward(new Rect(0f, 0f, 10f, 4f))[0];
            var holes = new[] { new EmpireWalls.Hole { a = 2f, b = 3f, lo = 1f, hi = 2f } };
            var mm = new MatMesh();
            EmpireWalls.Wall(mm, Mat.Plaster, side, 0f, 3f, holes, 1f);
            var (mesh, _) = mm.Build("wall");
            float area = 0f;
            var v = mesh.vertices;
            var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                var n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                area += n.magnitude * 0.5f;
                Assert.Greater(Vector3.Dot(n, side.normal), 0f, "faces the normal");
            }
            Assert.AreEqual(10f * 3f - 1f, area, 1e-3f);
            Object.DestroyImmediate(mesh);
            var flipped = side.Flipped;
            Assert.AreEqual(side.P(10f, 0f), flipped.P(0f, 0f));
            Assert.AreEqual(-side.normal, flipped.normal);
        }
    }
}
```

In `EmpireLayoutTests.Colliders_SealTheBase`, change the solid-base check to skip the express car's pocket:

```csharp
                bool inCar = EmpireTopLayout.Express(g)[0].Pocket.Contains(new Vector2(x, z));
                if (!inLobby && !inPortal && !inCar) Assert.IsTrue(Solid(c, new Vector3(x, 1f, z)), $"open base at {x},{z}");
```

and add:

```csharp
        [Test]
        public void Colliders_LeaveTheExpressCarItsPocket()
        {
            var g = Grid();
            var c = EmpireLayout.Colliders(g);
            var s = EmpireTopLayout.Express(g)[0];
            Assert.IsFalse(Solid(c, s.car + Vector3.up * 1.5f));
            Assert.IsFalse(Solid(c, s.Doorway + Vector3.up * 1.5f - s.DoorNormal * 0.02f));
            Assert.IsTrue(Solid(c, s.car + Vector3.up * (EmpireTopLayout.CarHeight + 1f)));
        }
```

The triangle winding check in `Walls_…` matches the project's quads: `MatMesh.Quad(a, b, c, d)` takes bottom-right, bottom-left, top-left, top-right as seen from the front, and Unity's front faces are clockwise as seen, so `Cross(b - a, c - a)` points away from the viewer. **If the dot test fails with every triangle negative, flip the assertion to `Less` rather than the geometry** — the area check is what matters, and Step 7's screenshots confirm the facing.

- [ ] **Step 2: Run to verify they fail** — compile errors.

- [ ] **Step 3: `EmpireWalls.cs`**

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Flat walls with rectangular openings on any face of a rectangle, seen from outside or from inside.</summary>
    public static class EmpireWalls
    {
        public struct Side
        {
            /// <summary>The face's left end as seen from the side it faces (Y ignored).</summary>
            public Vector3 start;
            /// <summary>Unit vector to the viewer's right; the face's normal, towards the viewer.</summary>
            public Vector3 along, normal;
            public float length;

            public Vector3 P(float s, float y) => new Vector3(start.x + along.x * s, y, start.z + along.z * s);

            /// <summary>The same face seen from behind: a point at s here is at length - s there.</summary>
            public Side Flipped => new Side { start = P(length, 0f), along = -along, normal = -normal, length = length };

            /// <summary>How far along the face a point lies.</summary>
            public float S(Vector3 p) => Vector3.Dot(new Vector3(p.x - start.x, 0f, p.z - start.z), along);

            /// <summary>Whether a point lies in the face's plane.</summary>
            public bool OnPlane(Vector3 p) => Mathf.Abs(Vector3.Dot(new Vector3(p.x - start.x, 0f, p.z - start.z), normal)) < 0.01f;
        }

        public struct Hole
        {
            public float a, b, lo, hi;
        }

        /// <summary>The four faces of <paramref name="r"/> facing out: south (-Z), east, north, west.</summary>
        public static Side[] Outward(Rect r) => new[]
        {
            new Side { start = new Vector3(r.xMin, 0f, r.yMin), along = Vector3.right, normal = Vector3.back, length = r.width },
            new Side { start = new Vector3(r.xMax, 0f, r.yMin), along = Vector3.forward, normal = Vector3.right, length = r.height },
            new Side { start = new Vector3(r.xMax, 0f, r.yMax), along = Vector3.left, normal = Vector3.forward, length = r.width },
            new Side { start = new Vector3(r.xMin, 0f, r.yMax), along = Vector3.back, normal = Vector3.left, length = r.height },
        };

        /// <summary>Holes measured along a face, measured instead from its back (in order along the flipped face).</summary>
        public static List<Hole> Mirror(IList<Hole> holes, float length)
        {
            var list = new List<Hole>();
            for (int i = holes.Count - 1; i >= 0; i--)
            {
                var h = holes[i];
                list.Add(new Hole { a = length - h.b, b = length - h.a, lo = h.lo, hi = h.hi });
            }
            return list;
        }

        /// <summary>
        /// The wall on <paramref name="side"/> from <paramref name="y0"/> to <paramref name="y1"/>, facing its normal, with
        /// <paramref name="holes"/> (in order along the face, not overlapping) left open.
        /// </summary>
        public static void Wall(MatMesh mm, Mat mat, Side side, float y0, float y1, IList<Hole> holes, float uv = 2f)
        {
            float prev = 0f;
            foreach (var h in holes)
            {
                Piece(mm, mat, side, prev, h.a, y0, y1, uv);
                Piece(mm, mat, side, h.a, h.b, y0, Mathf.Max(y0, h.lo), uv);
                Piece(mm, mat, side, h.a, h.b, Mathf.Min(y1, h.hi), y1, uv);
                prev = h.b;
            }
            Piece(mm, mat, side, prev, side.length, y0, y1, uv);
        }

        /// <summary>A pane in every hole, facing the side's normal, <paramref name="inset"/> behind the face.</summary>
        public static void Panes(MatMesh mm, Mat glass, Side side, IList<Hole> holes, float inset)
        {
            var back = -side.normal * inset;
            foreach (var h in holes)
                mm.Quad(glass, side.P(h.b, h.lo) + back, side.P(h.a, h.lo) + back, side.P(h.a, h.hi) + back, side.P(h.b, h.hi) + back, 1f);
        }

        public static void Piece(MatMesh mm, Mat mat, Side side, float a, float b, float y0, float y1, float uv)
        {
            if (b - a < 0.001f || y1 - y0 < 0.001f) return;
            mm.Quad(mat, side.P(b, y0), side.P(a, y0), side.P(a, y1), side.P(b, y1), uv);
        }
    }
}
```

- [ ] **Step 4: `EmpireTopLayout.cs`**

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The visit above the lobby: the 80th-floor gallery filling the 72nd-81st floor tier, the 86th-floor observatory
    /// pavilion and the open deck round it, and the two elevators that reach them (the express from the lobby to the
    /// 80th, the shuttle from the 80th to the 86th). Cars are built with their door on local -Z.
    /// </summary>
    public static class EmpireTopLayout
    {
        public const int GalleryFloor = 80, DeckFloor = 86;
        /// <summary>How far the rooms' own walls stand inside the facade.</summary>
        public const float WallInset = 0.15f;
        public const float CarHalf = 1.3f, CarOuter = 1.42f, CarHeight = 3f, DoorWidth = 1.5f, DoorHeight = 2.8f;
        /// <summary>Gap between a car's front and its landing wall; the landing doors run in it.</summary>
        public const float CarGap = 0.05f;
        /// <summary>The deck's walking surface: the top of the crown's deck slab.</summary>
        public const float DeckTop = EmpireLayout.DeckY + 0.2f;
        public const float FenceHeight = 3.6f, ParapetThickness = 0.4f;
        public const float PavilionBay = 3.2f, PavilionWindow = 2.2f, PavilionSill = 0.5f, PavilionWindowTop = 4.6f, PavilionDoor = 2.4f;

        public static float GalleryY => EmpireLayout.FloorY(GalleryFloor);
        public static float GalleryCeiling => EmpireLayout.FloorY(GalleryFloor + 1) - 0.35f;
        public static float PavilionTop => EmpireLayout.Crown[0].top;
        public static float PavilionCeiling => PavilionTop - 0.8f;

        static Vector2 C(CityGrid g) => EmpireLayout.Center(g);

        public static Rect GalleryTier(CityGrid g) => EmpireLayout.Tiers()[4].RectAt(C(g));
        public static Rect Gallery(CityGrid g) => Shrink(GalleryTier(g), WallInset);
        public static Rect Core(CityGrid g) { var c = C(g); return new Rect(c.x - 7f, c.y - 4f, 14f, 8f); }

        public static Rect Pavilion(CityGrid g)
        {
            var c = C(g);
            var p = EmpireLayout.Crown[0];
            float w = EmpireLayout.Width * p.w, d = EmpireLayout.Depth * p.d;
            return new Rect(c.x - w * 0.5f, c.y - d * 0.5f, w, d);
        }

        public static Rect PavilionRoom(CityGrid g) => Shrink(Pavilion(g), WallInset);
        public static Rect PavilionCore(CityGrid g) { var c = C(g); return Rect.MinMaxRect(c.x - 2f, c.y - 4f, c.x + 8f, c.y + 1f); }
        /// <summary>Outer edge of the deck's parapet: the 81st-86th floor tier with its piers.</summary>
        public static Rect DeckOuter(CityGrid g) => Grow(EmpireLayout.Tiers()[5].RectAt(C(g)), EmpireLayout.PierProud);
        /// <summary>Where you can walk on the deck: inside the parapet.</summary>
        public static Rect DeckInner(CityGrid g) => Shrink(DeckOuter(g), ParapetThickness);

        public struct Stop
        {
            /// <summary>Car centre at floor level.</summary>
            public Vector3 car;
            /// <summary>The way the door faces, out onto the landing (0 = +Z).</summary>
            public float doorYaw;
            public Vector3 DoorNormal => Quaternion.Euler(0f, doorYaw, 0f) * Vector3.forward;
            /// <summary>The car's rotation: its local -Z door turned to face <see cref="doorYaw"/>.</summary>
            public Quaternion CarRotation => Quaternion.Euler(0f, doorYaw + 180f, 0f);
            /// <summary>Centre of the doorway in the landing wall, at floor level.</summary>
            public Vector3 Doorway => car + DoorNormal * (CarOuter + CarGap);
            /// <summary>The room the car needs in walls and colliders.</summary>
            public Rect Pocket
            {
                get
                {
                    const float h = CarOuter + CarGap;
                    return new Rect(car.x - h, car.z - h, 2f * h, 2f * h);
                }
            }
        }

        /// <summary>Lobby (behind the middle door of the south wall) to the 80th floor (the core's north face).</summary>
        public static Stop[] Express(CityGrid g)
        {
            var hall = EmpireLobbyPlan.Hall(g);
            var c = C(g);
            const float back = CarOuter + CarGap;
            return new[]
            {
                new Stop { car = new Vector3(EmpireLobbyPlan.ExpressX(g), HeroLayout.SidewalkTop + 0.01f, hall.yMin - back), doorYaw = 0f },
                new Stop { car = new Vector3(c.x - 3f, GalleryY + 0.01f, Core(g).yMax - back), doorYaw = 0f },
            };
        }

        /// <summary>The 80th floor (the core's south face) straight up to the 86th-floor pavilion.</summary>
        public static Stop[] Shuttle(CityGrid g)
        {
            var c = C(g);
            float z = Core(g).yMin + CarOuter + CarGap;
            return new[]
            {
                new Stop { car = new Vector3(c.x + 3f, GalleryY + 0.01f, z), doorYaw = 180f },
                new Stop { car = new Vector3(c.x + 3f, DeckTop + 0.01f, z), doorYaw = 180f },
            };
        }

        public struct Opening
        {
            public float a, b, lo, hi;
            public bool door;
            public EmpireWalls.Hole Hole => new EmpireWalls.Hole { a = a, b = b, lo = lo, hi = hi };
        }

        /// <summary>Gallery windows along a tier face <paramref name="length"/> long, matching the facade's; heights are world Y.</summary>
        public static List<Opening> GalleryWindows(float length)
        {
            var cols = EmpireFacade.Layout(length);
            float lo = GalleryY + EmpireFacade.Sill, hi = EmpireLayout.FloorY(GalleryFloor + 1) - EmpireFacade.Head;
            var list = new List<Opening>();
            for (int m = 0; m < cols.modules; m++)
            for (int side = 0; side < 2; side++)
            {
                float s = cols.WindowStart(m, side);
                list.Add(new Opening { a = s, b = s + EmpireFacade.Window, lo = lo, hi = hi });
            }
            return list;
        }

        /// <summary>
        /// Openings along a pavilion face <paramref name="length"/> long (symmetric, so either end works): a tall window in
        /// every bay and a door in the middle one. Heights are world Y.
        /// </summary>
        public static List<Opening> PavilionOpenings(float length)
        {
            int bays = Mathf.Max(1, Mathf.FloorToInt(length / PavilionBay));
            if (bays % 2 == 0) bays--;
            float margin = (length - bays * PavilionBay) * 0.5f;
            var list = new List<Opening>();
            for (int i = 0; i < bays; i++)
            {
                float mid = margin + (i + 0.5f) * PavilionBay;
                bool door = i == bays / 2;
                float half = (door ? PavilionDoor : PavilionWindow) * 0.5f;
                list.Add(new Opening
                {
                    a = mid - half, b = mid + half, door = door,
                    lo = DeckTop + (door ? 0f : PavilionSill), hi = DeckTop + (door ? DoorHeight : PavilionWindowTop),
                });
            }
            return list;
        }

        /// <summary>Where the pavilion's piers stand along a face: at the bay edges.</summary>
        public static List<float> PavilionPiers(float length)
        {
            var o = PavilionOpenings(length);
            float margin = (length - o.Count * PavilionBay) * 0.5f;
            var list = new List<float>();
            for (int i = 0; i <= o.Count; i++) list.Add(margin + i * PavilionBay);
            return list;
        }

        /// <summary><paramref name="outer"/> less <paramref name="holes"/>, as non-overlapping rects (columns split at the holes' edges).</summary>
        public static List<Rect> Subtract(Rect outer, IList<Rect> holes)
        {
            var xs = new List<float> { outer.xMin, outer.xMax };
            foreach (var h in holes)
            {
                xs.Add(Mathf.Clamp(h.xMin, outer.xMin, outer.xMax));
                xs.Add(Mathf.Clamp(h.xMax, outer.xMin, outer.xMax));
            }
            xs.Sort();
            var result = new List<Rect>();
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                float x0 = xs[i], x1 = xs[i + 1];
                if (x1 - x0 < 0.001f) continue;
                float mid = (x0 + x1) * 0.5f, z = outer.yMin;
                var cuts = new List<Rect>();
                foreach (var h in holes) if (mid > h.xMin && mid < h.xMax) cuts.Add(h);
                cuts.Sort((p, q) => p.yMin.CompareTo(q.yMin));
                foreach (var h in cuts)
                {
                    float z0 = Mathf.Clamp(h.yMin, outer.yMin, outer.yMax), z1 = Mathf.Clamp(h.yMax, outer.yMin, outer.yMax);
                    if (z0 - z > 0.001f) result.Add(Rect.MinMaxRect(x0, z, x1, z0));
                    z = Mathf.Max(z, z1);
                }
                if (outer.yMax - z > 0.001f) result.Add(Rect.MinMaxRect(x0, z, x1, outer.yMax));
            }
            return result;
        }

        /// <summary>Plan footprint of something <paramref name="length"/> long and <paramref name="depth"/> deep turned by a multiple of 90 degrees.</summary>
        public static Rect Footprint(Vector3 foot, float yaw, float length, float depth)
        {
            bool alongX = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) < 0.5f;
            float w = alongX ? length : depth, d = alongX ? depth : length;
            return new Rect(foot.x - w * 0.5f, foot.z - d * 0.5f, w, d);
        }

        public static Bounds Box(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }

        public static Rect Shrink(Rect r, float by) => new Rect(r.xMin + by, r.yMin + by, r.width - 2f * by, r.height - 2f * by);
        public static Rect Grow(Rect r, float by) => Shrink(r, -by);
    }
}
```

- [ ] **Step 5: The lobby's express door.** In `EmpireLobbyPlan` add:

```csharp
        /// <summary>The working door (the express to the 80th floor): the middle one on the south wall.</summary>
        public static float ExpressX(CityGrid g) => ElevatorX(g)[1];
        public static Vector3 ExpressDoor(CityGrid g) => new Vector3(ExpressX(g), HeroLayout.SidewalkTop, Hall(g).yMin);
        public static bool IsExpress(CityGrid g, Vector3 door) => Vector3.Distance(door, ExpressDoor(g)) < 0.01f;
```

- [ ] **Step 6: The smaller pavilion and the express pocket.** In `EmpireLayout`:
  - `Crown`'s first entry `(0.3f, 0.53f, 327.4f)` → `(0.28f, 0.48f, 327.4f)` (33.9 × 27.4 m, leaving a deck walkway of 5 m on the short sides and 3.6 m on the long ones).
  - In `Colliders`, replace the line `MinMax(l.xMin, y0, f.yMin, f.xMax, BaseTop, l.yMin),` with nothing and, after the list initialiser, add:

```csharp
            // South of the hall the base stays solid round the express car's pocket behind its door.
            var pocket = EmpireTopLayout.Express(grid)[0].Pocket;
            float pocketTop = y0 + EmpireTopLayout.CarHeight + 0.3f;
            list.Add(MinMax(l.xMin, y0, f.yMin, pocket.xMin, BaseTop, l.yMin));
            list.Add(MinMax(pocket.xMax, y0, f.yMin, f.xMax, BaseTop, l.yMin));
            list.Add(MinMax(pocket.xMin, y0, f.yMin, pocket.xMax, BaseTop, pocket.yMin));
            list.Add(MinMax(pocket.xMin, pocketTop, pocket.yMin, pocket.xMax, BaseTop, l.yMin));
```

  Update `Colliders`' summary: "…leaving the lobby, the portal and its doorway open, and the express elevator's pocket behind the lobby's south wall…".

- [ ] **Step 7: Recompile and run the tests** — all pass. If `Walls_…`'s facing assertion fails for every triangle, see the note under Step 1.

- [ ] **Step 8: Commit**

```
git add Assets/Game/Editor/Empire/EmpireTopLayout.cs Assets/Game/Editor/Empire/EmpireTopLayout.cs.meta Assets/Game/Editor/Empire/EmpireWalls.cs Assets/Game/Editor/Empire/EmpireWalls.cs.meta Assets/Game/Editor/Empire/EmpireLayout.cs Assets/Game/Editor/Empire/EmpireLobbyPlan.cs Assets/Game/Tests/EditMode/EmpireTopLayoutTests.cs Assets/Game/Tests/EditMode/EmpireTopLayoutTests.cs.meta Assets/Game/Tests/EditMode/EmpireLayoutTests.cs
git commit -m "Empire State upper-floor layout: gallery, pavilion, deck, elevator stops and walls with openings"
```

---

## Task 3: The pavilion close up

**Files:**
- Create: `Assets/Game/Editor/Empire/EmpirePavilion.cs`
- Modify: `Assets/Game/Editor/City/LandmarkBuilder.cs`, `Assets/Game/Editor/Empire/EmpireStateBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/EmpirePavilionTests.cs` (new)

**Interfaces:**
- Consumes: `EmpireTopLayout.Pavilion/PavilionOpenings/PavilionPiers/PavilionTop/DeckTop`, `EmpireWalls`.
- Produces: `LandmarkBuilder.EmpireCrown(MatMesh, Vector3, bool pavilion = true)`, `LandmarkBuilder.EmpirePavilionPlain(MatMesh, Vector3)`, `EmpirePavilion.Exterior(MatMesh, CityGrid)`; Tower children `Pavilion` (detail LOD) and `PavilionPlain` (mid and far LODs).

- [ ] **Step 1: Write the failing test**

```csharp
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpirePavilionTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void Exterior_HasItsDoorwaysOpen_AndStaysInsideTheDeck()
        {
            var g = Grid();
            var mm = new MatMesh();
            EmpirePavilion.Exterior(mm, g);
            var (mesh, _) = mm.Build("pavilion");
            Assert.Less(mesh.triangles.Length / 3, 6000);
            var inner = EmpireTopLayout.DeckInner(g);
            var b = mesh.bounds;
            Assert.Greater(b.min.x, inner.xMin);
            Assert.Less(b.max.x, inner.xMax);
            Assert.Greater(b.min.z, inner.yMin);
            Assert.Less(b.max.z, inner.yMax);
            Assert.AreEqual(EmpireTopLayout.PavilionTop, b.max.y, 0.05f);

            var col = mesh.vertices;
            var tris = mesh.triangles;
            foreach (var side in EmpireWalls.Outward(EmpireTopLayout.Pavilion(g)))
            {
                var door = EmpireTopLayout.PavilionOpenings(side.length).Find(o => o.door);
                var through = side.P((door.a + door.b) * 0.5f, EmpireTopLayout.DeckTop + 1.4f);
                var ray = new Ray(through + side.normal * 2f, -side.normal);
                for (int i = 0; i < tris.Length; i += 3)
                    Assert.IsFalse(Hit(ray, col[tris[i]], col[tris[i + 1]], col[tris[i + 2]], 2.4f), "the doorway is open");
            }
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Crown_LeavesThePavilionToItsOwnParts()
        {
            var with = new MatMesh();
            LandmarkBuilder.EmpireCrown(with, Vector3.zero, true);
            var without = new MatMesh();
            LandmarkBuilder.EmpireCrown(without, Vector3.zero, false);
            var plain = new MatMesh();
            LandmarkBuilder.EmpirePavilionPlain(plain, Vector3.zero);
            Assert.AreEqual(with[Mat.LimestoneFlood].VertexCount, without[Mat.LimestoneFlood].VertexCount + plain[Mat.LimestoneFlood].VertexCount);
            Assert.Greater(without[Mat.Sidewalk].VertexCount, 0, "the deck is paved");
        }

        /// <summary>Möller–Trumbore, front or back, within <paramref name="max"/>.</summary>
        static bool Hit(Ray r, Vector3 a, Vector3 b, Vector3 c, float max)
        {
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(r.direction, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-7f) return false;
            float inv = 1f / det;
            var t0 = r.origin - a;
            float u = Vector3.Dot(t0, p) * inv;
            if (u < 0f || u > 1f) return false;
            var q = Vector3.Cross(t0, e1);
            float v = Vector3.Dot(r.direction, q) * inv;
            if (v < 0f || u + v > 1f) return false;
            float t = Vector3.Dot(e2, q) * inv;
            return t > 0f && t < max;
        }
    }
}
```

(`MatMesh`'s indexer returns a sub-mesh builder with a `VertexCount`, as `SkylineRingTests` uses.)

- [ ] **Step 2: Run to verify it fails** — compile errors.

- [ ] **Step 3: Split the crown.** In `LandmarkBuilder`, change `EmpireCrown` to:

```csharp
        public static void EmpireCrown(MatMesh mm, Vector3 c, bool pavilion = true)
        {
            var tiers = EmpireLayout.Tiers();
            var deck = tiers[tiers.Length - 1];
            mm.Mass(Mat.LimestoneWash, Mat.Sidewalk, Centered(c, deck.width + 2f, deck.depth + 2f), EmpireLayout.DeckY - 1.2f, EmpireLayout.DeckY + 0.2f, 1f, 4f);
            float y0 = EmpireLayout.DeckY;
            for (int i = 0; i < EmpireLayout.Crown.Length; i++)
            {
                var t = EmpireLayout.Crown[i];
                if (i > 0 || pavilion) CrownTier(mm, c, t, y0);
                y0 = t.top;
            }
            // (mast and beacon lines unchanged)
        }

        /// <summary>The 86th-floor pavilion as a plain floodlit block, for the tower's distant levels of detail.</summary>
        public static void EmpirePavilionPlain(MatMesh mm, Vector3 c) => CrownTier(mm, c, EmpireLayout.Crown[0], EmpireLayout.DeckY);

        static void CrownTier(MatMesh mm, Vector3 c, (float w, float d, float top) t, float y0)
        {
            float tw = EmpireLayout.Width * t.w, td = EmpireLayout.Depth * t.d;
            mm.Mass(Mat.LimestoneFlood, Mat.Roof, Centered(c, tw, td), y0, t.top, 2f, 4f);
            Piers(mm, Mat.LimestoneWash, c, tw, td, y0, t.top - 0.6f);
        }
```

Keep the mast and beacon lines exactly as they are. (The deck slab's top is now `Mat.Sidewalk`: pale paving for the walkway.)

- [ ] **Step 4: `EmpirePavilion.cs`**

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The 86th-floor observatory pavilion close up: floodlit limestone between tall smoked-glass windows, slim piers at
    /// the bay edges, and an open bronze-framed doorway onto the deck in the middle of each face. Single-sided, so from
    /// inside (the Empire86 scene builds its own walls) you look straight out.
    /// </summary>
    public static class EmpirePavilion
    {
        const float PierWidth = 0.6f, PierProud = 0.3f, PaneInset = 0.12f;

        public static void Exterior(MatMesh mm, CityGrid grid)
        {
            var r = EmpireTopLayout.Pavilion(grid);
            float y0 = EmpireLayout.DeckY, top = EmpireTopLayout.PavilionTop;
            foreach (var side in EmpireWalls.Outward(r))
            {
                var openings = EmpireTopLayout.PavilionOpenings(side.length);
                var holes = new List<EmpireWalls.Hole>();
                var panes = new List<EmpireWalls.Hole>();
                foreach (var o in openings)
                {
                    holes.Add(o.Hole);
                    if (!o.door) panes.Add(o.Hole);
                }
                EmpireWalls.Wall(mm, Mat.LimestoneFlood, side, y0, top, holes, 2f);
                EmpireWalls.Panes(mm, Mat.SmokedMirror, side, panes, PaneInset);
                foreach (var o in openings)
                    if (o.door) EmpireTopPieces.DoorFrame(mm, side, o.a, o.b, o.lo, o.hi);
                float h = top - 0.6f - y0;
                foreach (float s in EmpireTopLayout.PavilionPiers(side.length))
                    mm[Mat.LimestoneWash].AddOrientedBox(side.P(s, y0 + h * 0.5f) + side.normal * (PierProud * 0.5f),
                        side.along, Vector3.up, side.normal, new Vector3(PierWidth, h, PierProud), 0, 2f);
                mm[Mat.LimestoneWash].AddOrientedBox(side.P(side.length * 0.5f, top - 0.3f) + side.normal * (PierProud * 0.5f),
                    side.along, Vector3.up, side.normal, new Vector3(side.length + 2f * PierProud, 0.6f, PierProud), 0, 2f);
            }
            var roof = EmpireTopLayout.Grow(r, PierProud);
            mm.Quad(Mat.Roof, new Vector3(roof.xMin, top, roof.yMin), new Vector3(roof.xMin, top, roof.yMax),
                new Vector3(roof.xMax, top, roof.yMax), new Vector3(roof.xMax, top, roof.yMin), 4f);
        }
    }
}
```

`EmpireTopPieces.DoorFrame` is written in Task 5; to keep this task compiling, create `EmpireTopPieces.cs` now with just that method:

```csharp
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Code-built pieces for the Empire State's 80th and 86th floors.</summary>
    public static class EmpireTopPieces
    {
        /// <summary>
        /// A bronze frame round a doorway in a face, deep enough to line the opening through to the room's own wall behind
        /// (<see cref="EmpireTopLayout.WallInset"/>), so it reads from the deck and from inside.
        /// </summary>
        public static void DoorFrame(MatMesh mm, EmpireWalls.Side side, float a, float b, float lo, float hi)
        {
            const float t = 0.12f, inside = 0.25f, outside = 0.2f;
            var shift = side.normal * ((outside - inside) * 0.5f);
            float depth = inside + outside;
            foreach (float s in new[] { a - t * 0.5f, b + t * 0.5f })
                mm[Mat.Bronze].AddOrientedBox(side.P(s, (lo + hi) * 0.5f) + shift, side.along, Vector3.up, side.normal, new Vector3(t, hi - lo, depth), 0, 1f);
            mm[Mat.Bronze].AddOrientedBox(side.P((a + b) * 0.5f, hi + t * 0.5f) + shift, side.along, Vector3.up, side.normal, new Vector3(b - a + 2f * t, t, depth), 0, 1f);
        }
    }
}
```

- [ ] **Step 5: Wire the parts into the tower's LODs.** In `EmpireStateBuilder.BuildTower`, replace the crown/mid/far lines and the LOD array with:

```csharp
            var crown = Part(tower.transform, "Crown", mm => LandmarkBuilder.EmpireCrown(mm, c, false));
            var pavilion = Part(tower.transform, "Pavilion", mm => EmpirePavilion.Exterior(mm, grid));
            var plain = Part(tower.transform, "PavilionPlain", mm => LandmarkBuilder.EmpirePavilionPlain(mm, c));
            var mid = Part(tower.transform, "Mid", mm => LandmarkBuilder.EmpireTiers(mm, c, true));
            var far = Part(tower.transform, "Far", mm => LandmarkBuilder.EmpireTiers(mm, c, false));
            detail.Add(crown);
            detail.Add(pavilion);

            var lod = tower.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(LodDetail, detail.ToArray()),
                new LOD(LodMid, new[] { mid, crown, plain }),
                new LOD(0f, new[] { far, crown, plain }),
            });
            lod.RecalculateBounds();
```

If an existing test counts the Tower's children or renderers, add the two new parts to its expectation.

- [ ] **Step 6: Recompile and run the tests** — all pass.

- [ ] **Step 7: Commit**

```
git add Assets/Game/Editor/Empire/EmpirePavilion.cs Assets/Game/Editor/Empire/EmpirePavilion.cs.meta Assets/Game/Editor/Empire/EmpireTopPieces.cs Assets/Game/Editor/Empire/EmpireTopPieces.cs.meta Assets/Game/Editor/City/LandmarkBuilder.cs Assets/Game/Editor/Empire/EmpireStateBuilder.cs Assets/Game/Tests/EditMode/EmpirePavilionTests.cs Assets/Game/Tests/EditMode/EmpirePavilionTests.cs.meta
git commit -m "86th-floor pavilion close up: windows, piers and open doorways onto a paved deck"
```

---

## Task 4: The two Empire State elevators and the lobby's working door

**Files:**
- Create: `Assets/Game/Editor/Empire/EmpireElevatorBuilder.cs`, `Assets/Game/Editor/Empire/EmpireGalleryPlan.cs` (scene name only for now), `Assets/Game/Editor/Empire/EmpireDeckPlan.cs` (scene name only for now)
- Modify: `Assets/Game/Editor/Empire/EmpireStateBuilder.cs`, `Assets/Game/Editor/Empire/EmpireLobbyPieces.cs`, `Assets/Game/Editor/Empire/EmpireLobbyBuilder.cs`, `Assets/Game/Runtime/World/EmpireLobbyStreamer.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireElevatorTests.cs` (new), `Assets/Game/Tests/EditMode/EmpireLobbyStreamerTests.cs` (modify), `Assets/Game/Tests/EditMode/EmpireLobbyTests.cs` (modify)

**Interfaces:**
- Consumes: `EmpireTopLayout.Express/Shuttle/Car*/Door*`, `HeroTowerBuilder.Button/PointLight/WallZ/WallX/Horizontal`, `ElevatorButton.Kind`.
- Produces: `EmpireElevatorBuilder.Build(CityGrid, Transform)` returning `(Elevator express, Elevator shuttle)`; GameObjects `ExpressElevator`, `ShuttleElevator` under `EmpireState`; `EmpireGalleryPlan.SceneName = "Empire80"`, `EmpireDeckPlan.SceneName = "Empire86"`; `EmpireLobbyPieces.ElevatorFrame(MatMesh, Vector3, float, bool dial)`; `EmpireLobbyStreamer.WantLoaded(bool, float, bool riding)`.

- [ ] **Step 1: Write the failing tests**

`EmpireElevatorTests.cs`:

```csharp
using NUnit.Framework;
using NycGame.City;
using NycGame.Elevators;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireElevatorTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void BothCars_AreWired_ToTheirStopsScenesAndFloors()
        {
            var g = Grid();
            var root = new GameObject("test");
            try
            {
                var (express, shuttle) = EmpireElevatorBuilder.Build(g, root.transform);
                Check(express, EmpireTopLayout.Express(g), new[] { 1, 80 }, new[] { "EmpireLobby", "Empire80" });
                Check(shuttle, EmpireTopLayout.Shuttle(g), new[] { 80, 86 }, new[] { "", "Empire86" });
                Assert.AreEqual(2, express.GetComponentsInChildren<ElevatorButton>().Length - 1, "a call button at each landing, plus the panel");
                Assert.AreEqual(LayerMask.NameToLayer("Elevator"), express.transform.Find("Car").gameObject.layer);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void Check(Elevator e, EmpireTopLayout.Stop[] stops, int[] floors, string[] scenes)
        {
            var so = new UnityEditor.SerializedObject(e);
            var positions = so.FindProperty("stopPositions");
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(stops[i].car, positions.GetArrayElementAtIndex(i).vector3Value);
                Assert.AreEqual(floors[i], so.FindProperty("floorNumbers").GetArrayElementAtIndex(i).intValue);
                Assert.AreEqual(scenes[i], so.FindProperty("stopScenes").GetArrayElementAtIndex(i).stringValue);
            }
            Assert.AreEqual((int)NycGame.World.Area.EmpireElevator, so.FindProperty("rideArea").intValue);
            var car = e.transform.Find("Car");
            Assert.AreEqual(stops[0].car, car.position);
            Assert.Less(Quaternion.Angle(stops[0].CarRotation, car.rotation), 0.1f);
            Assert.AreEqual(1f, Vector3.Dot(car.forward * -1f, stops[0].DoorNormal), 1e-4f, "the car's door faces the landing");
        }
    }
}
```

In `EmpireLobbyStreamerTests` add to the test body:

```csharp
            Assert.IsTrue(EmpireLobbyStreamer.WantLoaded(true, 300f, true), "stays put while the player rides");
            Assert.IsFalse(EmpireLobbyStreamer.WantLoaded(false, 10f, true), "doesn't start loading mid-ride");
            Assert.IsFalse(EmpireLobbyStreamer.WantLoaded(true, 300f, false));
```

In `EmpireLobbyTests` add:

```csharp
        [Test]
        public void TheExpressDoor_IsOneOfTheSix_OnTheSouthWall()
        {
            var g = Grid();
            Assert.AreEqual(1, EmpireLobbyPlan.ElevatorDoors(g).Count(d => EmpireLobbyPlan.IsExpress(g, d.position)));
            Assert.AreEqual(EmpireLobbyPlan.Hall(g).yMin, EmpireLobbyPlan.ExpressDoor(g).z, 1e-4f);
        }
```

- [ ] **Step 2: Run to verify they fail** — compile errors.

- [ ] **Step 3: Scene names.** `EmpireGalleryPlan.cs`:

```csharp
namespace NycGame.EditorTools
{
    /// <summary>Where things stand on the Empire State's 80th floor: the exhibit gallery round the elevator core.</summary>
    public static class EmpireGalleryPlan
    {
        public const string SceneName = "Empire80";
    }
}
```

`EmpireDeckPlan.cs`:

```csharp
namespace NycGame.EditorTools
{
    /// <summary>Where things stand on the Empire State's 86th floor: the indoor observatory and the open deck round it.</summary>
    public static class EmpireDeckPlan
    {
        public const string SceneName = "Empire86";
    }
}
```

- [ ] **Step 4: The frame without doors.** In `EmpireLobbyPieces`, split `ElevatorDoor`:

```csharp
        /// <summary>The brass frame round an elevator doorway 1.5 x 2.8 m, with the sunburst dial above when there's headroom.</summary>
        public static void ElevatorFrame(MatMesh mm, Vector3 pos, float yaw, bool dial)
        {
            var f = new Frame(pos, yaw);
            const float w = 1.5f, h = 2.8f;
            f.Box(mm, Mat.Brass, -w * 0.5f - 0.12f, h * 0.5f + 0.08f, 0.06f, 0.24f, h + 0.16f, 0.12f);
            f.Box(mm, Mat.Brass, w * 0.5f + 0.12f, h * 0.5f + 0.08f, 0.06f, 0.24f, h + 0.16f, 0.12f);
            f.Box(mm, Mat.Brass, 0f, h + 0.3f, 0.06f, w + 0.48f, 0.3f, 0.12f);
            if (!dial) return;
            Panel(mm, Mat.DecoFan, f.P(0f, h + 0.85f, 0.04f), f.Forward, 1.4f, 0.7f);
            f.Box(mm, Mat.LanternGlow, 0f, h + 0.62f, 0.05f, 0.06f, 0.06f, 0.02f);
        }

        /// <summary>Brass elevator doors 1.5 x 2.8 m in a brass frame, with bronze inlay lines and a sunburst dial above.</summary>
        public static void ElevatorDoor(MatMesh mm, Vector3 pos, float yaw)
        {
            ElevatorFrame(mm, pos, yaw, true);
            var f = new Frame(pos, yaw);
            const float w = 1.5f, h = 2.8f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * w * 0.25f;
                f.Box(mm, Mat.Brass, x, h * 0.5f, 0.03f, w * 0.5f - 0.01f, h, 0.04f);
                f.Box(mm, Mat.Bronze, x, h * 0.55f, 0.055f, 0.04f, h * 0.7f, 0.012f);
                foreach (float y in new[] { 0.45f, h - 0.4f }) f.Box(mm, Mat.Bronze, x, y, 0.055f, w * 0.5f - 0.2f, 0.04f, 0.012f);
            }
        }
```

- [ ] **Step 5: The lobby's open doorway.** In `EmpireLobbyBuilder`:
  - Add constants: `const float DoorHalf = EmpireTopLayout.DoorWidth * 0.5f, DoorTop = Y0 + EmpireTopLayout.DoorHeight;`
  - In `Build`, pass the express door to `Shell`: `for (int i = 0; i < 3; i++) Shell(parts[i], r, cuts[i], cuts[i + 1], elevators, EmpireLobbyPlan.ExpressDoor(grid));`
  - Replace the elevator-door loop with:

```csharp
            foreach (var (p, yaw) in EmpireLobbyPlan.ElevatorDoors(grid))
            {
                if (EmpireLobbyPlan.IsExpress(grid, p)) EmpireLobbyPieces.ElevatorFrame(At(p.x), p, yaw, true);
                else EmpireLobbyPieces.ElevatorDoor(At(p.x), p, yaw);
            }
```

  - `Shell` gains a parameter `Vector3 express`. In its long-wall loop, the south wall (`facingNegZ == false`) leaves the doorway open:

```csharp
            foreach (var (z, facingNegZ) in new[] { (z0, false), (z1, true) })
            {
                float inward = facingNegZ ? -1f : 1f;
                float? door = facingNegZ ? (float?)null : express.x;
                WallAround(mm, Mat.MarbleBlack, x0, x1, Y0, Y0 + Wainscot, z, facingNegZ, door);
                WallAround(mm, Mat.MarbleRose, x0, x1, Y0 + Wainscot, Cornice, z, facingNegZ, door);
                WallZ(mm, Mat.MarbleRose, x0, x1, Cornice + 0.4f, Top, z, facingNegZ, 1f);
                Strip(mm, Mat.Gold, x0, x1, Cornice, Cornice + 0.4f, z, inward * 0.3f);
                Strip(mm, Mat.WarmLight, x0, x1, Cornice + 0.4f, Cornice + 0.43f, z + inward * 0.1f, inward * 0.15f);
                foreach (var (a, b) in Around(x0, x1, door))
                    Strip(mm, Mat.MarbleBlack, a, b, Y0 + Wainscot - 0.04f, Y0 + Wainscot + 0.04f, z, inward * 0.05f);
                Strip(mm, Mat.Brass, x0, x1, Top - 0.3f, Top, z, inward * 0.3f);
                // (the brass pilaster loop stays as it is)
            }
```

  - Add the helpers:

```csharp
        /// <summary>The stretches of [x0, x1] either side of a doorway centred at <paramref name="door"/> (all of it when there's none).</summary>
        static (float a, float b)[] Around(float x0, float x1, float? door)
        {
            if (door == null || door.Value + DoorHalf <= x0 || door.Value - DoorHalf >= x1) return new[] { (x0, x1) };
            return new[] { (x0, Mathf.Max(x0, door.Value - DoorHalf)), (Mathf.Min(x1, door.Value + DoorHalf), x1) };
        }

        /// <summary>A wall along X with the express doorway left open (the City scene's landing doors close it).</summary>
        static void WallAround(MatMesh mm, Mat mat, float x0, float x1, float y0, float y1, float z, bool facingNegZ, float? door)
        {
            foreach (var (a, b) in Around(x0, x1, door)) WallZ(mm, mat, a, b, y0, y1, z, facingNegZ, 1f);
            if (door == null) return;
            float da = Mathf.Max(x0, door.Value - DoorHalf), db = Mathf.Min(x1, door.Value + DoorHalf);
            if (db > da) WallZ(mm, mat, da, db, Mathf.Max(y0, DoorTop), y1, z, facingNegZ, 1f);
        }
```

- [ ] **Step 6: `EmpireElevatorBuilder.cs`**

```csharp
using System.Collections.Generic;
using NycGame.City;
using NycGame.Elevators;
using NycGame.World;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State's two working elevators, in the City scene so they outlive the floor scenes they carry the player
    /// between: the express from the lobby to the 80th floor and the shuttle from the 80th to the 86th. Art Deco cabs of
    /// walnut and brass on a checkered marble floor, brass doors with bronze inlay, a call button by each landing and a
    /// panel inside.
    /// </summary>
    public static class EmpireElevatorBuilder
    {
        public static (Elevator express, Elevator shuttle) Build(CityGrid grid, Transform parent)
        {
            var express = Rig("ExpressElevator", parent, L.Express(grid), new[] { 1, L.GalleryFloor },
                new[] { EmpireLobbyPlan.SceneName, EmpireGalleryPlan.SceneName }, new[] { "Ride up to the 80th floor", "Ride down to the lobby" }, 16f);
            var shuttle = Rig("ShuttleElevator", parent, L.Shuttle(grid), new[] { L.GalleryFloor, L.DeckFloor },
                new[] { "", EmpireDeckPlan.SceneName }, new[] { "Ride up to the 86th floor", "Ride down to the 80th floor" }, 6f);
            return (express, shuttle);
        }

        static Elevator Rig(string name, Transform parent, L.Stop[] stops, int[] floors, string[] scenes, string[] prompts, float travelSeconds)
        {
            var rig = new GameObject(name).transform;
            rig.SetParent(parent, false);
            var elevator = rig.gameObject.AddComponent<Elevator>();

            var car = new GameObject("Car").transform;
            car.SetParent(rig, false);
            car.SetPositionAndRotation(stops[0].car, stops[0].CarRotation);
            var body = car.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            Cab(car, name);

            float half = L.DoorWidth * 0.5f, doorZ = -(L.CarHalf + L.CarOuter) * 0.5f;
            var leaf = Leaf(name);
            var carDoorL = Panel("CarDoorL", car, new Vector3(-half * 0.5f, L.DoorHeight * 0.5f, doorZ), leaf);
            var carDoorR = Panel("CarDoorR", car, new Vector3(half * 0.5f, L.DoorHeight * 0.5f, doorZ), leaf);

            var interior = new GameObject("CarInterior");
            interior.transform.SetParent(car, false);
            var interiorBox = interior.AddComponent<BoxCollider>();
            interiorBox.isTrigger = true;
            interiorBox.center = new Vector3(0f, L.CarHeight * 0.5f, 0f);
            interiorBox.size = new Vector3(2f * L.CarHalf, L.CarHeight, 2f * L.CarHalf);
            var zone = interior.AddComponent<AreaZone>();
            zone.area = Area.EmpireElevator;
            zone.priority = 10;

            var light = PointLight(car, Vector3.zero, 5f, 3.5f);
            light.transform.localPosition = new Vector3(0f, L.CarHeight - 0.3f, 0f);
            Button(car, "CarPanel", ElevatorButton.Kind.Panel, 0, elevator, new Vector3(L.CarHalf - 0.25f, 1.2f, -0.75f), new Vector3(L.CarHalf - 0.045f, 1.2f, -0.75f), local: true);
            int carLayer = LayerMask.NameToLayer("Elevator");
            foreach (var part in car.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = carLayer;

            var left = new Transform[2];
            var right = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var s = stops[i];
                var landing = new GameObject($"Landing_{i}").transform;
                landing.SetParent(rig, false);
                landing.SetPositionAndRotation(s.Doorway, s.CarRotation);
                left[i] = Panel($"LandingDoorL_{i}", landing, new Vector3(-half * 0.5f, L.DoorHeight * 0.5f, L.CarGap * 0.5f), leaf);
                right[i] = Panel($"LandingDoorR_{i}", landing, new Vector3(half * 0.5f, L.DoorHeight * 0.5f, L.CarGap * 0.5f), leaf);

                var n = s.DoorNormal;
                var across = Vector3.Cross(n, Vector3.up);
                var plateAt = s.Doorway + across * (half + 0.5f) + Vector3.up * 1.2f;
                Button(landing, $"CallButton_{i}", ElevatorButton.Kind.Call, i, elevator, plateAt + n * 0.35f, plateAt + n * 0.03f, local: false);
                var plate = new MatMesh();
                plate[Mat.Brass].AddOrientedBox(plateAt + n * 0.01f, across, Vector3.up, n, new Vector3(0.14f, 0.26f, 0.02f), 0, 1f);
                plate.CreateObject($"CallPlate_{i}", landing, $"{EmpireStateBuilder.MeshFolder}/{name}_Plate_{i}.asset");
            }

            SerializedTools.Set(elevator, "car", car);
            SerializedTools.Set(elevator, "carInterior", interiorBox);
            SerializedTools.Set(elevator, "carDoorLeft", carDoorL);
            SerializedTools.Set(elevator, "carDoorRight", carDoorR);
            SerializedTools.Set(elevator, "landingDoorLeft", left);
            SerializedTools.Set(elevator, "landingDoorRight", right);
            SerializedTools.Set(elevator, "stopPositions", new List<Vector3> { stops[0].car, stops[1].car });
            SerializedTools.Set(elevator, "floorNumbers", new List<int>(floors));
            SerializedTools.Set(elevator, "stopScenes", new List<string>(scenes));
            SerializedTools.Set(elevator, "panelPrompts", new List<string>(prompts));
            SerializedTools.Set(elevator, "rideArea", Area.EmpireElevator);
            SerializedTools.Set(elevator, "doorTravel", half + 0.01f);
            SerializedTools.Set(elevator, "doorSeconds", 1.3f);
            SerializedTools.Set(elevator, "travelSeconds", travelSeconds);
            return elevator;
        }

        /// <summary>The cab in car space: floor at y 0, door on -Z.</summary>
        static void Cab(Transform car, string name)
        {
            const float w = L.CarHalf, outer = L.CarOuter, h = L.CarHeight, frontIn = -L.CarHalf;
            const float half = L.DoorWidth * 0.5f, door = L.DoorHeight;
            var mm = new MatMesh();
            Horizontal(mm, Mat.MarbleChecker, -w, -w, w, w, 0f, true, 1f);
            Horizontal(mm, Mat.WalnutPanel, -w, -w, w, w, h, false, 1f);
            Horizontal(mm, Mat.WarmLight, -0.7f, -0.7f, 0.7f, 0.7f, h - 0.01f, false, 1f);
            WallZ(mm, Mat.WalnutPanel, -w, w, 0f, h, w, true, 1f);
            WallX(mm, Mat.WalnutPanel, -w, w, 0f, h, -w, true, 1f);
            WallX(mm, Mat.WalnutPanel, -w, w, 0f, h, w, false, 1f);
            WallZ(mm, Mat.Brass, -w, -half, 0f, h, frontIn, false, 1f);
            WallZ(mm, Mat.Brass, half, w, 0f, h, frontIn, false, 1f);
            WallZ(mm, Mat.Brass, -half, half, door, h, frontIn, false, 1f);
            WallZ(mm, Mat.Brass, -outer, -half, 0f, h, -outer, true, 1f);
            WallZ(mm, Mat.Brass, half, outer, 0f, h, -outer, true, 1f);
            WallZ(mm, Mat.Brass, -half, half, door, h, -outer, true, 1f);
            WallX(mm, Mat.Brass, -outer, frontIn, 0f, door, -half, true, 1f);
            WallX(mm, Mat.Brass, -outer, frontIn, 0f, door, half, false, 1f);
            Horizontal(mm, Mat.Brass, -half, -outer, half, frontIn, door, false, 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(-w + 0.02f, 0.92f, w - 0.1f), new Vector3(w - 0.02f, 0.97f, w - 0.05f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(-w + 0.05f, 0.92f, -w + 0.3f), new Vector3(-w + 0.1f, 0.97f, w - 0.05f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(w - 0.1f, 0.92f, -w + 0.3f), new Vector3(w - 0.05f, 0.97f, w - 0.05f), 1f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(-w + 0.01f, 2.2f, w - 0.02f), new Vector3(w - 0.01f, 2.24f, w - 0.01f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(w - 0.04f, 0.9f, -1.0f), new Vector3(w, 1.5f, -0.5f), 1f);
            var go = mm.CreateObject("Cab", car, $"{EmpireStateBuilder.MeshFolder}/{name}_Cab.asset");
            go.isStatic = false;

            Solid(car, new Vector3(-outer, -0.12f, -outer), new Vector3(outer, 0f, outer));
            Solid(car, new Vector3(-outer, 0f, w), new Vector3(outer, h, outer));
            Solid(car, new Vector3(-outer, 0f, -outer), new Vector3(-w, h, outer));
            Solid(car, new Vector3(w, 0f, -outer), new Vector3(outer, h, outer));
            Solid(car, new Vector3(-outer, 0f, -outer), new Vector3(-half, h, frontIn));
            Solid(car, new Vector3(half, 0f, -outer), new Vector3(outer, h, frontIn));
            Solid(car, new Vector3(-half, door, -outer), new Vector3(half, h, frontIn));
            Solid(car, new Vector3(-outer, h, -outer), new Vector3(outer, h + 0.1f, outer));
        }

        static void Solid(Transform car, Vector3 min, Vector3 max)
        {
            var go = new GameObject("Collider");
            go.transform.SetParent(car, false);
            var box = go.AddComponent<BoxCollider>();
            box.center = (min + max) * 0.5f;
            box.size = max - min;
        }

        /// <summary>One brass door leaf (half the doorway) with bronze inlay on both faces.</summary>
        static (Mesh mesh, Material[] materials) Leaf(string name)
        {
            var mm = new MatMesh();
            float hw = L.DoorWidth * 0.25f, hh = L.DoorHeight * 0.5f;
            mm.BoxMinMax(Mat.Brass, new Vector3(-hw, -hh, -0.02f), new Vector3(hw, hh, 0.02f), 1f);
            foreach (float z in new[] { -0.024f, 0.024f })
            {
                mm.BoxMinMax(Mat.Bronze, new Vector3(-0.02f, -hh * 0.7f, z - 0.003f), new Vector3(0.02f, hh * 0.7f, z + 0.003f), 1f);
                foreach (float y in new[] { -hh + 0.45f, hh - 0.4f })
                    mm.BoxMinMax(Mat.Bronze, new Vector3(-hw + 0.1f, y - 0.02f, z - 0.003f), new Vector3(hw - 0.1f, y + 0.02f, z + 0.003f), 1f);
            }
            var (mesh, materials) = mm.Build($"{name}_Leaf");
            return (PropLibrary.SaveMesh(mesh, $"{EmpireStateBuilder.MeshFolder}/{name}_Leaf.asset"), materials);
        }

        static Transform Panel(string name, Transform parent, Vector3 local, (Mesh mesh, Material[] materials) leaf)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.AddComponent<MeshFilter>().sharedMesh = leaf.mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = leaf.materials;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(L.DoorWidth * 0.5f, L.DoorHeight, 0.05f);
            return go.transform;
        }
    }
}
```

Note the express car's `Panel` children on the car are re-layered by the loop above; the landing leaves keep the default layer (as the Meridian's do).

- [ ] **Step 7: Build them with the tower.** In `EmpireStateBuilder.Build`, after `Blocker(grid, go.transform);` add `EmpireElevatorBuilder.Build(grid, go.transform);`.

- [ ] **Step 8: The streamer and the elevator share the lobby.** In `EmpireLobbyStreamer` (add `using NycGame.Player;`):

```csharp
        PlayerController rider;

        /// <summary>Mid-ride nothing changes: the express loads the lobby itself before coming down.</summary>
        public static bool WantLoaded(bool loaded, float distance, bool riding) => riding ? loaded : WantLoaded(loaded, distance);
```

`Start` additionally caches `rider = player != null ? player.GetComponent<PlayerController>() : null;`. `Update` becomes:

```csharp
        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || busy || player == null) return;
            timer = CheckInterval;
            bool actual = SceneManager.GetSceneByName(sceneName).isLoaded;
            if (actual != loaded)
            {
                loaded = actual;
                if (closedDoors != null) closedDoors.SetActive(!loaded);
            }
            bool want = WantLoaded(loaded, Vector3.Distance(player.position, entrance), rider != null && rider.IsRiding);
            if (want != loaded) StartCoroutine(want ? Load() : Unload());
        }
```

Extend the class summary: "It doesn't load or unload while the player rides, and follows a load made by the express elevator coming down."

- [ ] **Step 9: Recompile and run the tests** — all pass.

- [ ] **Step 10: Commit**

```
git add Assets/Game/Editor/Empire/EmpireElevatorBuilder.cs Assets/Game/Editor/Empire/EmpireElevatorBuilder.cs.meta Assets/Game/Editor/Empire/EmpireGalleryPlan.cs Assets/Game/Editor/Empire/EmpireGalleryPlan.cs.meta Assets/Game/Editor/Empire/EmpireDeckPlan.cs Assets/Game/Editor/Empire/EmpireDeckPlan.cs.meta Assets/Game/Editor/Empire/EmpireStateBuilder.cs Assets/Game/Editor/Empire/EmpireLobbyPieces.cs Assets/Game/Editor/Empire/EmpireLobbyBuilder.cs Assets/Game/Runtime/World/EmpireLobbyStreamer.cs Assets/Game/Tests/EditMode/EmpireElevatorTests.cs Assets/Game/Tests/EditMode/EmpireElevatorTests.cs.meta Assets/Game/Tests/EditMode/EmpireLobbyStreamerTests.cs Assets/Game/Tests/EditMode/EmpireLobbyTests.cs
git commit -m "Empire State express and shuttle elevators, and the lobby's working door"
```

---

## Task 5: The 80th-floor gallery

**Files:**
- Modify: `Assets/Game/Editor/Look/MaterialLibrary.cs`, `Assets/Game/Editor/Look/ProceduralTextures.cs`, `Assets/Game/Editor/Empire/EmpireTopPieces.cs`, `Assets/Game/Editor/Empire/EmpireGalleryPlan.cs`, `Assets/Game/Editor/WorldBuilder.cs`
- Create: `Assets/Game/Editor/Empire/EmpireGalleryBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireGalleryTests.cs` (new), `Assets/Game/Tests/EditMode/MaterialLibraryTests.cs` (modify)

**Interfaces:**
- Consumes: Tasks 2–4.
- Produces: `Mat.SepiaPhoto`; `EmpireTopPieces.PhotoWall/Picture/ModelCase/Bench/Core` and constants `PhotoWallLength`, `PlinthHeight`, `CaseHeight`; `EmpireGalleryPlan.PhotoWalls/ModelCase/Benches/Lights/Solids/Colliders`; `EmpireGalleryBuilder.Build(CityGrid, Transform)`; `WorldBuilder.EmpireGalleryScene`.

- [ ] **Step 1: Write the failing tests** — `EmpireGalleryTests.cs`:

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireGalleryTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();
        static bool Solid(Bounds[] c, Vector3 p) => c.Any(b => b.Contains(p));

        [Test]
        public void AtMostFourLights_InsideTheRoom()
        {
            var g = Grid();
            var room = EmpireTopLayout.Gallery(g);
            var lights = EmpireGalleryPlan.Lights(g);
            Assert.LessOrEqual(lights.Length, 4);
            foreach (var l in lights)
            {
                Assert.IsTrue(room.Contains(new Vector2(l.x, l.z)));
                Assert.Less(l.y, EmpireTopLayout.GalleryCeiling);
                Assert.Greater(l.y, EmpireTopLayout.GalleryY);
            }
        }

        [Test]
        public void TheLandings_AndTheWayRoundTheCore_AreClear()
        {
            var g = Grid();
            var c = EmpireGalleryPlan.Colliders(g);
            var core = EmpireTopLayout.Core(g);
            float y = EmpireTopLayout.GalleryY + 1f;
            var ring = EmpireTopLayout.Grow(core, 1.6f);
            for (float x = ring.xMin; x <= ring.xMax; x += 0.25f)
            {
                Assert.IsFalse(Solid(c, new Vector3(x, y, ring.yMin)), $"south at {x}");
                Assert.IsFalse(Solid(c, new Vector3(x, y, ring.yMax)), $"north at {x}");
            }
            for (float z = ring.yMin; z <= ring.yMax; z += 0.25f)
            {
                Assert.IsFalse(Solid(c, new Vector3(ring.xMin, y, z)), $"west at {z}");
                Assert.IsFalse(Solid(c, new Vector3(ring.xMax, y, z)), $"east at {z}");
            }
            foreach (var s in new[] { EmpireTopLayout.Express(g)[1], EmpireTopLayout.Shuttle(g)[0] })
            {
                Assert.IsFalse(Solid(c, s.Doorway + s.DoorNormal * 1.2f + Vector3.up), "in front of the doors");
                Assert.IsFalse(Solid(c, s.car + Vector3.up), "the car's pocket is open");
            }
            Assert.IsTrue(Solid(c, new Vector3(core.center.x, y, core.center.y)), "the core is solid");
            Assert.IsTrue(Solid(c, new Vector3(core.center.x, EmpireTopLayout.GalleryY - 0.1f, core.yMax + 3f)), "there's a floor");
        }

        [Test]
        public void TheExhibits_StandInsideTheRoom_ClearOfTheWindows()
        {
            var g = Grid();
            var room = EmpireTopLayout.Shrink(EmpireTopLayout.Gallery(g), 1.5f);
            foreach (var w in EmpireGalleryPlan.PhotoWalls(g))
            {
                var r = EmpireTopLayout.Footprint(w.foot, w.yaw, EmpireTopPieces.PhotoWallLength, 0.2f);
                Assert.IsTrue(room.Contains(r.min) && room.Contains(r.max), w.foot.ToString());
            }
            var m = EmpireGalleryPlan.ModelCase(g);
            Assert.IsTrue(room.Contains(new Vector2(m.x, m.z)));
            Assert.Less(EmpireTopPieces.PlinthHeight + EmpireTopPieces.CaseHeight, EmpireTopLayout.GalleryCeiling - EmpireTopLayout.GalleryY);
            Assert.Less(EmpireLayout.Tip * EmpireGalleryBuilder.ModelScale, EmpireTopPieces.CaseHeight - 0.05f, "the model fits its case");
        }

        [Test]
        public void SceneName_MatchesTheBuiltScene()
        {
            Assert.AreEqual(EmpireGalleryPlan.SceneName, System.IO.Path.GetFileNameWithoutExtension(WorldBuilder.EmpireGalleryScene));
        }

        [Test]
        public void Pieces_BuildSmallValidMeshes()
        {
            var pieces = new System.Action<MatMesh>[]
            {
                mm => EmpireTopPieces.PhotoWall(mm, Vector3.zero, 0f, 0, 1),
                mm => EmpireTopPieces.ModelCase(mm, Vector3.zero),
                mm => EmpireTopPieces.Bench(mm, Vector3.zero, 90f),
                mm => EmpireTopPieces.Binoculars(mm, Vector3.zero, 180f),
                mm => EmpireLobbyPieces.ElevatorFrame(mm, Vector3.zero, 0f, false),
            };
            foreach (var build in pieces)
            {
                var mm = new MatMesh();
                build(mm);
                var (mesh, _) = mm.Build("piece");
                Assert.Greater(mesh.vertexCount, 0);
                Assert.Less(mesh.triangles.Length / 3, 6000);
                foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
```

In `MaterialLibraryTests.EmpireMaterials_…` add `Mat.SepiaPhoto` to the id list and `"sepia_photos"` to the texture names.

- [ ] **Step 2: Run to verify they fail** — compile errors.

- [ ] **Step 3: The photographs.** In `MaterialLibrary`'s enum, after `MarbleRose, DecoMural, Flag,` add a line:

```csharp
        // Empire State 80th floor
        SepiaPhoto,
```

and in the recipe switch: `case Mat.SepiaPhoto: m = AlbedoSmooth(ProceduralTextures.SepiaPhotos(), Color.white, 0.25f); break;`

In `ProceduralTextures` add:

```csharp
        /// <summary>
        /// Four sepia photographs of the building going up, 2 x 2 in one texture (cell = column + 2 x row, from the bottom
        /// left): steelworkers resting on a girder high over the city, the steel frame with a derrick, the finished tower
        /// and its mast, and a riveter on a sloping beam. Each has a cream border; alpha is smoothness.
        /// </summary>
        public static Texture2D SepiaPhotos()
        {
            const int s = 512, cell = s / 2;
            var dark = new Color(0.2f, 0.14f, 0.09f);
            var light = new Color(0.86f, 0.77f, 0.6f);
            var cream = new Color(0.93f, 0.9f, 0.82f);
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int k = (y / cell) * 2 + x / cell;
                float u = (x % cell + 0.5f) / cell, v = (y % cell + 0.5f) / cell;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                Color c;
                if (edge < 0.05f) c = cream;
                else
                {
                    float pu = (u - 0.05f) / 0.9f, pv = (v - 0.05f) / 0.9f;
                    float d = Vector2.Distance(new Vector2(pu, pv), new Vector2(0.5f, 0.5f)) * 1.4f;
                    float grain = (Fbm(x * 0.35f, y * 0.35f) - 0.5f) * 0.12f;
                    c = Color.Lerp(dark, light, Mathf.Clamp01(Photo(k, pu, pv) * (1f - 0.5f * d * d) + grain));
                }
                c.a = 0.25f;
                color[y * s + x] = c;
            }
            return TextureTools.Save(color, s, s, $"{Folder}/sepia_photos.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>Brightness of photograph <paramref name="k"/> at (u, v), v up: 0 is the darkest print tone.</summary>
        static float Photo(int k, float u, float v)
        {
            float sky = 0.55f + 0.4f * v + (Fbm(u * 4f + k, v * 2f) - 0.5f) * 0.15f;
            var p = new Vector2(u, v);
            switch (k)
            {
                case 0:
                {
                    if (v < PhotoSkyline(u, 0.2f, 3)) return 0.4f + 0.1f * (Mathf.Repeat(u * 50f, 1f) < 0.3f ? 1f : 0f);
                    if (PhotoBox(p, 0f, 0.42f, 1f, 0.47f)) return 0.12f;
                    for (int i = 0; i < 7; i++)
                    {
                        float cu = 0.12f + i * 0.125f;
                        if (PhotoBox(p, cu - 0.025f, 0.47f, cu + 0.025f, 0.56f) || PhotoBox(p, cu - 0.02f, 0.36f, cu + 0.02f, 0.47f)
                            || (p - new Vector2(cu, 0.585f)).sqrMagnitude < 0.022f * 0.022f) return 0.1f;
                    }
                    return sky;
                }
                case 1:
                {
                    if (v < 0.12f) return 0.3f;
                    bool column = u > 0.18f && u < 0.82f && v < 0.85f && Mathf.Repeat((u - 0.18f) / 0.12f, 1f) < 0.1f;
                    bool beam = u > 0.18f && u < 0.82f && v < 0.85f && Mathf.Repeat((v - 0.12f) / 0.08f, 1f) < 0.12f;
                    bool derrick = PhotoSegment(p, new Vector2(0.72f, 0.85f), new Vector2(0.95f, 0.62f)) < 0.007f
                        || PhotoSegment(p, new Vector2(0.72f, 0.85f), new Vector2(0.72f, 0.7f)) < 0.006f;
                    return column || beam || derrick ? 0.14f : sky;
                }
                case 2:
                {
                    float half = v < 0.15f ? 0.2f : v < 0.55f ? 0.15f : v < 0.7f ? 0.11f : v < 0.78f ? 0.08f : v < 0.88f ? 0.025f : v < 0.95f ? 0.006f : 0f;
                    if (Mathf.Abs(u - 0.5f) < half) return Mathf.Repeat(u * 60f, 1f) < 0.3f ? 0.42f : 0.3f;
                    return sky;
                }
                default:
                {
                    if (v < PhotoSkyline(u, 0.15f, 11)) return 0.38f;
                    float beamV = Mathf.Lerp(0.3f, 0.5f, u);
                    if (PhotoSegment(p, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.5f)) < 0.025f) return 0.12f;
                    float at = Mathf.Lerp(0.3f, 0.5f, 0.55f) + 0.025f;
                    if (PhotoBox(p, 0.53f, at, 0.57f, at + 0.14f) || (p - new Vector2(0.55f, at + 0.17f)).sqrMagnitude < 0.02f * 0.02f) return 0.1f;
                    if (Mathf.Abs(u - 0.62f) < 0.003f && v > beamV) return 0.2f;
                    return sky;
                }
            }
        }

        static bool PhotoBox(Vector2 p, float u0, float v0, float u1, float v1) => p.x >= u0 && p.x <= u1 && p.y >= v0 && p.y <= v1;

        static float PhotoSkyline(float u, float height, int seed)
        {
            int i = Mathf.FloorToInt(u * 18f);
            return height + Mathf.Repeat(Mathf.Sin((i + seed) * 12.9898f) * 43758.5453f, 1f) * 0.18f;
        }

        static float PhotoSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
```

- [ ] **Step 4: The pieces.** Add to `EmpireTopPieces`:

```csharp
        public const float PhotoWallLength = 4f, PhotoWallHeight = 2.6f;
        public const float PlinthHeight = 0.9f, CaseSize = 1.3f, CaseHeight = 2.15f;
        public const float EyeHeight = 1.45f;

        /// <summary>A quad facing <paramref name="normal"/> showing cell <paramref name="cell"/> of a 2 x 2 atlas, upright to a viewer.</summary>
        public static void Picture(MatMesh mm, Mat mat, Vector3 centre, Vector3 normal, float width, float height, int cell)
        {
            var right = Vector3.Cross(normal, Vector3.up).normalized * (width * 0.5f);
            var up = Vector3.up * (height * 0.5f);
            float u0 = (cell % 2) * 0.5f, v0 = (cell / 2) * 0.5f;
            mm.Quad(mat, centre + right - up, centre - right - up, centre - right + up, centre + right + up, new Vector2(u0 + 0.5f, v0), new Vector2(u0, v0 + 0.5f));
        }

        /// <summary>A freestanding walnut exhibit wall along local X, a framed sepia photograph on each face under a light strip.</summary>
        public static void PhotoWall(MatMesh mm, Vector3 foot, float yaw, int front, int back)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 right = turn * Vector3.right, fwd = turn * Vector3.forward;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + Vector3.up * (PhotoWallHeight * 0.5f), right, Vector3.up, fwd, new Vector3(PhotoWallLength, PhotoWallHeight, 0.2f), 0, 1f);
            foreach (var (n, cell) in new[] { (fwd, front), (-fwd, back) })
            {
                var centre = foot + Vector3.up * 1.45f;
                mm[Mat.Brass].AddOrientedBox(centre + n * 0.104f, right, Vector3.up, fwd, new Vector3(3.5f, 1.95f, 0.008f), 0, 1f);
                Picture(mm, Mat.SepiaPhoto, centre + n * 0.11f, n, 3.3f, 1.8f, cell);
                mm[Mat.WarmLight].AddOrientedBox(foot + Vector3.up * 2.5f + n * 0.16f, right, Vector3.up, fwd, new Vector3(3.4f, 0.03f, 0.08f), 0, 1f);
            }
        }

        /// <summary>A black marble plinth with a brass-edged glass case on it (the scale model goes inside).</summary>
        public static void ModelCase(MatMesh mm, Vector3 foot)
        {
            mm.Box(Mat.MarbleBlack, foot + Vector3.up * (PlinthHeight * 0.5f), new Vector3(1.4f, PlinthHeight, 1.4f), 1f);
            mm.Box(Mat.Brass, foot + Vector3.up * (PlinthHeight + 0.02f), new Vector3(1.42f, 0.04f, 1.42f), 1f);
            mm.Box(Mat.ClearGlass, foot + Vector3.up * (PlinthHeight + 0.04f + CaseHeight * 0.5f), new Vector3(CaseSize, CaseHeight, CaseSize), 1f);
            mm.Box(Mat.Brass, foot + Vector3.up * (PlinthHeight + 0.06f + CaseHeight), new Vector3(CaseSize + 0.04f, 0.04f, CaseSize + 0.04f), 1f);
        }

        /// <summary>A backless walnut bench with a leather pad on brass legs, 1.8 m along local X, sat on facing local +Z.</summary>
        public static void Bench(MatMesh mm, Vector3 foot, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + Vector3.up * 0.44f, r, Vector3.up, f, new Vector3(1.8f, 0.07f, 0.5f), 0, 1f);
            mm[Mat.Leather].AddOrientedBox(foot + Vector3.up * 0.495f, r, Vector3.up, f, new Vector3(1.7f, 0.04f, 0.44f), 0, 1f);
            foreach (float x in new[] { -0.75f, 0.75f })
                mm[Mat.Brass].AddOrientedBox(foot + r * x + Vector3.up * 0.2f, r, Vector3.up, f, new Vector3(0.06f, 0.4f, 0.4f), 0, 1f);
        }

        /// <summary>A coin-operated tower viewer on a post, looking along local +Z; the eyepieces are on its back at <see cref="EyeHeight"/>.</summary>
        public static void Binoculars(MatMesh mm, Vector3 foot, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward;
            mm[Mat.KioskGreen].AddCylinder(foot, 0.22f, 0.08f, 12, 0, 1f);
            mm[Mat.KioskGreen].AddCylinder(foot, 0.07f, EyeHeight - 0.15f, 10, 0, 1f);
            var head = foot + Vector3.up * EyeHeight;
            mm[Mat.KioskGreen].AddOrientedBox(head, r, Vector3.up, f, new Vector3(0.42f, 0.26f, 0.32f), 0, 1f);
            foreach (float x in new[] { -0.11f, 0.11f })
            {
                mm[Mat.Black].AddOrientedBox(head + r * x + f * 0.25f, r, Vector3.up, f, new Vector3(0.12f, 0.12f, 0.2f), 0, 1f);
                mm[Mat.Black].AddOrientedBox(head + r * x - f * 0.19f, r, Vector3.up, f, new Vector3(0.06f, 0.06f, 0.06f), 0, 1f);
            }
            mm[Mat.Brass].AddOrientedBox(head + Vector3.up * 0.16f, r, Vector3.up, f, new Vector3(0.12f, 0.05f, 0.1f), 0, 1f);
        }

        /// <summary>The elevator core's walls: black marble to 1 m, rose marble above, with the landing doorways left open.</summary>
        public static void Core(MatMesh mm, Rect core, float y0, float top, params Vector3[] doorways)
        {
            foreach (var side in EmpireWalls.Outward(core))
            {
                var holes = new System.Collections.Generic.List<EmpireWalls.Hole>();
                foreach (var d in doorways)
                {
                    if (!side.OnPlane(d)) continue;
                    float s = side.S(d);
                    holes.Add(new EmpireWalls.Hole { a = s - EmpireTopLayout.DoorWidth * 0.5f, b = s + EmpireTopLayout.DoorWidth * 0.5f, lo = y0, hi = y0 + EmpireTopLayout.DoorHeight });
                }
                holes.Sort((p, q) => p.a.CompareTo(q.a));
                EmpireWalls.Wall(mm, Mat.MarbleBlack, side, y0, y0 + 1f, holes, 1f);
                EmpireWalls.Wall(mm, Mat.MarbleRose, side, y0 + 1f, top, holes, 1.5f);
                mm[Mat.Brass].AddOrientedBox(side.P(side.length * 0.5f, y0 + 1f) + side.normal * 0.02f, side.along, Vector3.up, side.normal, new Vector3(side.length, 0.05f, 0.04f), 0, 1f);
            }
        }
```

(The brass strip at 1 m runs across the doorways; it sits in front of the landing doors at waist height. If a screenshot shows it crossing an open doorway, split it with `side.S` like the walls.)

- [ ] **Step 5: The plan.** Replace `EmpireGalleryPlan.cs` with:

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where things stand on the Empire State's 80th floor: the elevator core in the middle (the express lands on its north
    /// face, the shuttle leaves from its south face), freestanding photo walls round it, the scale model in its case,
    /// benches facing the windows, and four lights.
    /// </summary>
    public static class EmpireGalleryPlan
    {
        public const string SceneName = "Empire80";

        public struct Wall
        {
            public Vector3 foot;
            public float yaw;
            public int front, back;
        }

        public static Wall[] PhotoWalls(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            float y = L.GalleryY;
            return new[]
            {
                new Wall { foot = new Vector3(c.x - 10f, y, c.y + 11f), yaw = 0f, front = 0, back = 1 },
                new Wall { foot = new Vector3(c.x + 10f, y, c.y + 11f), yaw = 0f, front = 2, back = 3 },
                new Wall { foot = new Vector3(c.x - 10f, y, c.y - 11f), yaw = 0f, front = 1, back = 2 },
                new Wall { foot = new Vector3(c.x + 10f, y, c.y - 11f), yaw = 0f, front = 3, back = 0 },
                new Wall { foot = new Vector3(c.x - 20f, y, c.y), yaw = 90f, front = 2, back = 0 },
                new Wall { foot = new Vector3(c.x + 20f, y, c.y), yaw = 90f, front = 1, back = 3 },
            };
        }

        public static Vector3 ModelCase(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            return new Vector3(c.x + 12f, L.GalleryY, c.y);
        }

        /// <summary>Benches by the long walls, facing out of the windows.</summary>
        public static (Vector3 foot, float yaw)[] Benches(CityGrid g)
        {
            var r = L.Gallery(g);
            var c = EmpireLayout.Center(g);
            float y = L.GalleryY;
            var list = new List<(Vector3, float)>();
            foreach (float dx in new[] { -15f, 0f, 15f })
            {
                list.Add((new Vector3(c.x + dx, y, r.yMax - 2.5f), 0f));
                list.Add((new Vector3(c.x + dx, y, r.yMin + 2.5f), 180f));
            }
            return list.ToArray();
        }

        public static Vector3[] Lights(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            float y = L.GalleryCeiling - 0.3f;
            return new[]
            {
                new Vector3(c.x - 12f, y, c.y - 9f), new Vector3(c.x + 12f, y, c.y - 9f),
                new Vector3(c.x - 12f, y, c.y + 9f), new Vector3(c.x + 12f, y, c.y + 9f),
            };
        }

        /// <summary>Floor areas taken up and how tall: the core (less the two car pockets), the photo walls, the model case, the benches.</summary>
        public static (Rect rect, float height)[] Solids(CityGrid g)
        {
            var list = new List<(Rect, float)>();
            float storey = L.GalleryCeiling - L.GalleryY;
            foreach (var r in L.Subtract(L.Core(g), new[] { L.Express(g)[1].Pocket, L.Shuttle(g)[0].Pocket })) list.Add((r, storey));
            foreach (var w in PhotoWalls(g)) list.Add((L.Footprint(w.foot, w.yaw, EmpireTopPieces.PhotoWallLength, 0.2f), EmpireTopPieces.PhotoWallHeight));
            list.Add((L.Footprint(ModelCase(g), 0f, 1.4f, 1.4f), EmpireTopPieces.PlinthHeight + EmpireTopPieces.CaseHeight + 0.08f));
            foreach (var (foot, yaw) in Benches(g)) list.Add((L.Footprint(foot, yaw, 1.8f, 0.5f), 0.5f));
            return list.ToArray();
        }

        public static Bounds[] Colliders(CityGrid g)
        {
            var room = L.Gallery(g);
            float y0 = L.GalleryY, top = L.GalleryCeiling;
            var list = new List<Bounds>
            {
                L.Box(room.xMin, y0 - 0.4f, room.yMin, room.xMax, y0, room.yMax),
                L.Box(room.xMin, top, room.yMin, room.xMax, top + 0.3f, room.yMax),
                L.Box(room.xMin - 0.3f, y0, room.yMin - 0.3f, room.xMax + 0.3f, top, room.yMin),
                L.Box(room.xMin - 0.3f, y0, room.yMax, room.xMax + 0.3f, top, room.yMax + 0.3f),
                L.Box(room.xMin - 0.3f, y0, room.yMin, room.xMin, top, room.yMax),
                L.Box(room.xMax, y0, room.yMin, room.xMax + 0.3f, top, room.yMax),
            };
            foreach (var (r, h) in Solids(g)) list.Add(L.Box(r.xMin, y0, r.yMin, r.xMax, y0 + h, r.yMax));
            return list.ToArray();
        }
    }
}
```

- [ ] **Step 6: The builder.** `EmpireGalleryBuilder.cs`:

```csharp
using System.Collections.Generic;
using NycGame.City;
using NycGame.World;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The 80th floor, its own scene loaded by the express elevator: a gallery about the building going up. A walnut
    /// floor, plaster walls with a window in every facade bay (so the city shows through), the marble elevator core with
    /// its two brass landings, sepia photographs on freestanding walls, a scale model of the tower in a glass case, and
    /// benches at the windows.
    /// </summary>
    public static class EmpireGalleryBuilder
    {
        public const float ModelScale = 1f / 220f;

        public static void Build(CityGrid grid, Transform root)
        {
            var room = L.Gallery(grid);
            var tier = L.GalleryTier(grid);
            var core = L.Core(grid);
            var c = EmpireLayout.Center(grid);
            float y0 = L.GalleryY, top = L.GalleryCeiling;
            var express = L.Express(grid)[1];
            var shuttle = L.Shuttle(grid)[0];

            var mm = new MatMesh();
            Horizontal(mm, Mat.WalnutParquet, room.xMin, room.yMin, room.xMax, room.yMax, y0 + 0.005f, true, 1f);
            Horizontal(mm, Mat.Plaster, room.xMin, room.yMin, room.xMax, room.yMax, top, false, 2f);
            var cove = L.Shrink(room, 1f);
            foreach (var side in EmpireWalls.Outward(cove))
                mm[Mat.WarmLight].AddOrientedBox(side.P(side.length * 0.5f, top - 0.02f), side.along, Vector3.up, side.normal, new Vector3(side.length, 0.02f, 0.15f), 0, 1f);

            var inner = EmpireWalls.Outward(room);
            var outer = EmpireWalls.Outward(tier);
            for (int i = 0; i < 4; i++)
            {
                var side = inner[i].Flipped;
                var holes = new List<EmpireWalls.Hole>();
                foreach (var o in L.GalleryWindows(outer[i].length))
                    holes.Add(new EmpireWalls.Hole { a = o.a - L.WallInset, b = o.b - L.WallInset, lo = o.lo, hi = o.hi });
                var mirrored = EmpireWalls.Mirror(holes, side.length);
                EmpireWalls.Wall(mm, Mat.Plaster, side, y0, top, mirrored, 2f);
                EmpireWalls.Panes(mm, Mat.ClearGlass, side, mirrored, 0.02f);
                foreach (var h in mirrored)
                    mm[Mat.WalnutPanel].AddOrientedBox(side.P((h.a + h.b) * 0.5f, h.lo - 0.03f) + side.normal * 0.1f,
                        side.along, Vector3.up, side.normal, new Vector3(h.b - h.a + 0.1f, 0.06f, 0.2f), 0, 1f);
            }

            EmpireTopPieces.Core(mm, core, y0, top, express.Doorway, shuttle.Doorway);
            EmpireLobbyPieces.ElevatorFrame(mm, express.Doorway, express.doorYaw, false);
            EmpireLobbyPieces.ElevatorFrame(mm, shuttle.Doorway, shuttle.doorYaw, false);
            foreach (var w in EmpireGalleryPlan.PhotoWalls(grid)) EmpireTopPieces.PhotoWall(mm, w.foot, w.yaw, w.front, w.back);
            var model = EmpireGalleryPlan.ModelCase(grid);
            EmpireTopPieces.ModelCase(mm, model);
            foreach (var (foot, yaw) in EmpireGalleryPlan.Benches(grid)) EmpireTopPieces.Bench(mm, foot, yaw);
            mm.CreateObject("Gallery", root, $"{EmpireStateBuilder.MeshFolder}/Gallery.asset");
            ScaleModel(root, model);

            var solids = new GameObject("Colliders");
            solids.transform.SetParent(root, false);
            solids.isStatic = true;
            foreach (var b in EmpireGalleryPlan.Colliders(grid))
            {
                var box = solids.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }

            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            foreach (var p in EmpireGalleryPlan.Lights(grid)) PointLight(lights, p, 20f, 8f);
            Probe(root, "EmpireGalleryProbe", new Vector3(room.center.x, (y0 + top) * 0.5f, room.center.y), new Vector3(room.width, top - y0, room.height));
            var zone = Zone(root, "EmpireGalleryZone", Area.EmpireFloor, 2, new Vector3(room.xMin, y0 - 0.5f, room.yMin), new Vector3(room.xMax, top, room.yMax));
            zone.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            float signY = y0 + 2.3f;
            Sign(root, "86TH FLOOR OBSERVATORY", new Vector3(c.x - 2.5f, signY, core.yMin - 0.03f), 0f, 0.16f, 3.6f);
            Sign(root, "LOBBY · FIFTH AVENUE", new Vector3(c.x + 2.5f, signY, core.yMax + 0.03f), 180f, 0.16f, 3.6f);
            Sign(root, "BUILT IN 410 DAYS · 1930 - 1931", new Vector3(core.xMin - 0.03f, signY, c.y), 90f, 0.16f, 6f);
            Sign(root, "1,454 FEET TO THE TIP", new Vector3(core.xMax + 0.03f, signY, c.y), -90f, 0.16f, 6f);
        }

        /// <summary>The tower at 1:220 standing in the case, built from the same code as the real one.</summary>
        static void ScaleModel(Transform root, Vector3 foot)
        {
            var mm = new MatMesh();
            LandmarkBuilder.EmpireTiers(mm, Vector3.zero, true);
            LandmarkBuilder.EmpireCrown(mm, Vector3.zero);
            var go = mm.CreateObject("ScaleModel", root, $"{EmpireStateBuilder.MeshFolder}/ScaleModel.asset");
            go.transform.position = foot + Vector3.up * (EmpireTopPieces.PlinthHeight + 0.04f);
            go.transform.localScale = Vector3.one * ModelScale;
        }
    }
}
```

- [ ] **Step 7: Build the scene.** In `WorldBuilder`:
  - `public const string EmpireGalleryScene = ScenesFolder + "/Empire80.unity";` and `public const string EmpireDeckScene = ScenesFolder + "/Empire86.unity";` next to `EmpireLobbyScene`.
  - After `BuildEmpireLobbyScene();` call `BuildEmpireGalleryScene();`, with:

```csharp
        static void BuildEmpireGalleryScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Empire80").transform;
            EmpireGalleryBuilder.Build(Layout.CreateGrid(), root);
            EditorSceneManager.SaveScene(scene, EmpireGalleryScene);
        }
```

  - `SetBuildScenes`: add `new EditorBuildSettingsScene(EmpireGalleryScene, true),`.
  - `BakeReflections`: open it additively after the lobby (`var gallery = EditorSceneManager.OpenScene(EmpireGalleryScene, OpenSceneMode.Additive);`), save it after the lobby and close it; update the summary to "…the Empire State lobby and 80th floor open together."

- [ ] **Step 8: Recompile and run the tests** — all pass.

- [ ] **Step 9: Commit**

```
git add Assets/Game/Editor/Look/MaterialLibrary.cs Assets/Game/Editor/Look/ProceduralTextures.cs Assets/Game/Editor/Empire/EmpireTopPieces.cs Assets/Game/Editor/Empire/EmpireGalleryPlan.cs Assets/Game/Editor/Empire/EmpireGalleryBuilder.cs Assets/Game/Editor/Empire/EmpireGalleryBuilder.cs.meta Assets/Game/Editor/WorldBuilder.cs Assets/Game/Tests/EditMode/EmpireGalleryTests.cs Assets/Game/Tests/EditMode/EmpireGalleryTests.cs.meta Assets/Game/Tests/EditMode/MaterialLibraryTests.cs Assets/Game/Generated/Materials/SepiaPhoto.mat Assets/Game/Generated/Materials/SepiaPhoto.mat.meta Assets/Game/Generated/Textures/sepia_photos.png Assets/Game/Generated/Textures/sepia_photos.png.meta
git commit -m "Empire State 80th-floor gallery: window walls, photo exhibits, scale model and the elevator core"
```

(Check `git status` for the generated material and texture paths; `ProceduralTextures.Folder` decides the texture's folder.)

---

## Task 6: The 86th floor: the indoor observatory and the open deck

**Files:**
- Modify: `Assets/Game/Editor/Empire/EmpireDeckPlan.cs`, `Assets/Game/Editor/WorldBuilder.cs`
- Create: `Assets/Game/Editor/Empire/EmpireDeckBuilder.cs`, `Assets/Game/Runtime/World/BinocularMath.cs`, `Assets/Game/Runtime/World/Binoculars.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireDeckTests.cs`, `Assets/Game/Tests/EditMode/BinocularMathTests.cs` (new)

**Interfaces:**
- Consumes: Tasks 2–5.
- Produces: `EmpireDeckPlan.Binoculars/Benches/Lights/Colliders`; `EmpireDeckBuilder.Build(CityGrid, Transform)`; `BinocularMath` constants `WideFov`, `ZoomFov`, `ZoomSeconds`, `MaxYaw`, `MaxPitch`, `LeaveDistance` and methods `Fov(float)`, `Pan(Vector2, Vector2, float)`, `ShouldLeave(float)`; `Binoculars` (IInteractable) with a serialized `view` (`CinemachineCamera`).

- [ ] **Step 1: Write the failing tests**

`BinocularMathTests.cs`:

```csharp
using NUnit.Framework;
using NycGame.World;
using UnityEngine;

namespace NycGame.Tests
{
    public class BinocularMathTests
    {
        [Test]
        public void Zooms_FromWideToNarrow_ThenHolds()
        {
            Assert.AreEqual(BinocularMath.WideFov, BinocularMath.Fov(0f), 1e-4f);
            Assert.AreEqual(BinocularMath.ZoomFov, BinocularMath.Fov(BinocularMath.ZoomSeconds), 1e-4f);
            Assert.AreEqual(BinocularMath.ZoomFov, BinocularMath.Fov(30f), 1e-4f);
            float last = float.MaxValue;
            for (float t = 0f; t <= BinocularMath.ZoomSeconds; t += 0.05f)
            {
                float f = BinocularMath.Fov(t);
                Assert.LessOrEqual(f, last);
                last = f;
            }
        }

        [Test]
        public void Pan_IsClamped_AndSlowerWhenZoomedIn()
        {
            var far = BinocularMath.Pan(Vector2.zero, new Vector2(1000f, -1000f), BinocularMath.WideFov);
            Assert.AreEqual(BinocularMath.MaxYaw, far.x, 1e-4f);
            Assert.AreEqual(BinocularMath.MaxPitch, far.y, 1e-4f);
            Assert.Less(BinocularMath.Pan(Vector2.zero, Vector2.right, BinocularMath.ZoomFov).x, BinocularMath.Pan(Vector2.zero, Vector2.right, BinocularMath.WideFov).x);
            Assert.Less(BinocularMath.Pan(Vector2.zero, Vector2.up, BinocularMath.WideFov).y, 0f, "moving the mouse up looks up");
        }

        [Test]
        public void StepsAway_EndTheLook()
        {
            Assert.IsTrue(BinocularMath.ShouldLeave(BinocularMath.LeaveDistance + 0.01f));
            Assert.IsFalse(BinocularMath.ShouldLeave(0.8f));
        }
    }
}
```

`EmpireDeckTests.cs`:

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireDeckTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();
        static bool Solid(Bounds[] c, Vector3 p) => c.Any(b => b.Contains(p));

        [Test]
        public void TheFence_ClosesTheDeck_AllRound()
        {
            var g = Grid();
            var c = EmpireDeckPlan.Colliders(g);
            var mid = EmpireTopLayout.Shrink(EmpireTopLayout.DeckOuter(g), EmpireTopLayout.ParapetThickness * 0.5f);
            foreach (float h in new[] { 0.5f, 1.5f, EmpireTopLayout.FenceHeight - 0.1f })
            foreach (var side in EmpireWalls.Outward(mid))
                for (float s = 0f; s <= side.length; s += 0.5f)
                    Assert.IsTrue(Solid(c, side.P(s, EmpireTopLayout.DeckTop + h)), $"gap at {side.P(s, 0f)} height {h}");
        }

        [Test]
        public void TheDoors_LeadFromThePavilionOntoTheDeck_BetweenSolidWalls()
        {
            var g = Grid();
            var c = EmpireDeckPlan.Colliders(g);
            float y = EmpireTopLayout.DeckTop + 1f;
            foreach (var side in EmpireWalls.Outward(EmpireTopLayout.Pavilion(g)))
            {
                var door = EmpireTopLayout.PavilionOpenings(side.length).First(o => o.door);
                float s = (door.a + door.b) * 0.5f;
                foreach (float out_ in new[] { -1f, 0f, 1f })
                    Assert.IsFalse(Solid(c, side.P(s, y) + side.normal * out_), $"doorway blocked, {out_} m out");
                Assert.IsTrue(Solid(c, side.P(door.a - 1f, y)), "wall beside the door");
                Assert.IsTrue(Solid(c, side.P(door.b + 1f, y)), "wall beside the door");
            }
        }

        [Test]
        public void TheShuttle_OpensIntoThePavilion()
        {
            var g = Grid();
            var c = EmpireDeckPlan.Colliders(g);
            var s = EmpireTopLayout.Shuttle(g)[1];
            var front = s.Doorway + s.DoorNormal * 1.2f + Vector3.up;
            Assert.IsFalse(Solid(c, front));
            Assert.IsFalse(Solid(c, s.car + Vector3.up), "the car's pocket is open");
            Assert.IsTrue(EmpireTopLayout.PavilionRoom(g).Contains(new Vector2(front.x, front.z)));
            Assert.IsTrue(Solid(c, s.car + Vector3.down * 0.2f), "there's a floor");
        }

        [Test]
        public void Binoculars_StandOnTheWalkway_LookingOut()
        {
            var g = Grid();
            var inner = EmpireTopLayout.DeckInner(g);
            var pav = EmpireTopLayout.Grow(EmpireTopLayout.Pavilion(g), 0.6f);
            var list = EmpireDeckPlan.Binoculars(g);
            Assert.AreEqual(8, list.Length);
            foreach (var (foot, yaw) in list)
            {
                var p = new Vector2(foot.x, foot.z);
                Assert.IsTrue(inner.Contains(p) && !pav.Contains(p), foot.ToString());
                var look = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float toEdge = Mathf.Min(Mathf.Min(p.x - inner.xMin, inner.xMax - p.x), Mathf.Min(p.y - inner.yMin, inner.yMax - p.y));
                Assert.Less(toEdge, 1f, "at the fence");
                var ahead = p + new Vector2(look.x, look.z) * 2f;
                Assert.IsFalse(inner.Contains(ahead), "looking out over the fence");
            }
        }

        [Test]
        public void AtMostFourLights_InThePavilion()
        {
            var g = Grid();
            var room = EmpireTopLayout.PavilionRoom(g);
            var lights = EmpireDeckPlan.Lights(g);
            Assert.LessOrEqual(lights.Length, 4);
            foreach (var l in lights) Assert.IsTrue(room.Contains(new Vector2(l.x, l.z)) && l.y < EmpireTopLayout.PavilionCeiling);
        }

        [Test]
        public void SceneName_MatchesTheBuiltScene()
        {
            Assert.AreEqual(EmpireDeckPlan.SceneName, System.IO.Path.GetFileNameWithoutExtension(WorldBuilder.EmpireDeckScene));
        }
    }
}
```

- [ ] **Step 2: Run to verify they fail** — compile errors.

- [ ] **Step 3: `BinocularMath.cs`**

```csharp
using UnityEngine;

namespace NycGame.World
{
    /// <summary>How the deck's binoculars zoom and pan: a quick zoom-in, a little room to look about, slower the closer the zoom.</summary>
    public static class BinocularMath
    {
        public const float WideFov = 40f, ZoomFov = 12f, ZoomSeconds = 1.2f, MaxYaw = 35f, MaxPitch = 18f, LeaveDistance = 1.4f;

        public static float Fov(float seconds) => Mathf.Lerp(WideFov, ZoomFov, Mathf.SmoothStep(0f, 1f, seconds / ZoomSeconds));

        /// <summary>Yaw and pitch (degrees; negative pitch looks up) after a look input, scaled by the zoom and clamped.</summary>
        public static Vector2 Pan(Vector2 yawPitch, Vector2 lookDelta, float fov)
        {
            float k = fov / WideFov;
            var p = yawPitch + new Vector2(lookDelta.x, -lookDelta.y) * k;
            return new Vector2(Mathf.Clamp(p.x, -MaxYaw, MaxYaw), Mathf.Clamp(p.y, -MaxPitch, MaxPitch));
        }

        public static bool ShouldLeave(float playerDistance) => playerDistance > LeaveDistance;
    }
}
```

- [ ] **Step 4: `Binoculars.cs`**

```csharp
using NycGame.Interaction;
using NycGame.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.World
{
    /// <summary>
    /// A coin-operated tower viewer on the 86th-floor deck. Looking through it hands the view to its own camera, which
    /// zooms in and can be panned a little with the mouse, until the player steps away or presses the interact key again.
    /// </summary>
    public class Binoculars : MonoBehaviour, IInteractable
    {
        const float LookSensitivity = 0.08f;

        [SerializeField] CinemachineCamera view;

        PlayerController player;
        Quaternion straight;
        Vector2 aim;
        float looking = -1f;

        public bool InUse => looking >= 0f;
        public string Prompt => InUse ? "Step back from the binoculars" : "Look through the binoculars";
        public bool CanInteract => view != null;

        void Awake()
        {
            if (view == null) return;
            straight = view.transform.localRotation;
            view.Priority = 40;
            view.enabled = false;
        }

        public void Interact()
        {
            if (InUse) Stop();
            else Begin();
        }

        void Begin()
        {
            player = FindAnyObjectByType<PlayerController>();
            looking = 0f;
            aim = Vector2.zero;
            Apply();
            view.enabled = true;
        }

        void Stop()
        {
            looking = -1f;
            if (view != null) view.enabled = false;
        }

        void OnDisable() => Stop();

        void Update()
        {
            if (!InUse) return;
            if (player == null || player.IsRiding || BinocularMath.ShouldLeave(Planar(player.transform.position - transform.position)))
            {
                Stop();
                return;
            }
            looking += Time.deltaTime;
            var delta = (GameInput.Look != null ? GameInput.Look.ReadValue<Vector2>() : Vector2.zero) * LookSensitivity;
            aim = BinocularMath.Pan(aim, delta, view.Lens.FieldOfView);
            Apply();
        }

        void Apply()
        {
            var lens = view.Lens;
            lens.FieldOfView = BinocularMath.Fov(Mathf.Max(0f, looking));
            view.Lens = lens;
            view.transform.localRotation = straight * Quaternion.Euler(aim.y, aim.x, 0f);
        }

        static float Planar(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }
    }
}
```

- [ ] **Step 5: The plan.** Replace `EmpireDeckPlan.cs` with:

```csharp
using System.Collections.Generic;
using System.Linq;
using NycGame.City;
using UnityEngine;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where things stand on the Empire State's 86th floor: the indoor observatory in the pavilion (the shuttle lands on
    /// its core's south face, benches by the windows, four lights) and the open deck round it inside the safety fence,
    /// with eight coin-operated binoculars at the fence.
    /// </summary>
    public static class EmpireDeckPlan
    {
        public const string SceneName = "Empire86";

        public static (Vector3 foot, float yaw)[] Binoculars(CityGrid g)
        {
            var d = L.DeckInner(g);
            var c = EmpireLayout.Center(g);
            float y = L.DeckTop;
            const float off = 0.55f;
            return new[]
            {
                (new Vector3(c.x - 8f, y, d.yMin + off), 180f), (new Vector3(c.x + 8f, y, d.yMin + off), 180f),
                (new Vector3(c.x - 8f, y, d.yMax - off), 0f), (new Vector3(c.x + 8f, y, d.yMax - off), 0f),
                (new Vector3(d.xMax - off, y, c.y - 6f), 90f), (new Vector3(d.xMax - off, y, c.y + 6f), 90f),
                (new Vector3(d.xMin + off, y, c.y - 6f), 270f), (new Vector3(d.xMin + off, y, c.y + 6f), 270f),
            };
        }

        /// <summary>Benches by the pavilion's east and west windows, facing out.</summary>
        public static (Vector3 foot, float yaw)[] Benches(CityGrid g)
        {
            var r = L.PavilionRoom(g);
            var c = EmpireLayout.Center(g);
            float y = L.DeckTop;
            return new[]
            {
                (new Vector3(r.xMax - 2f, y, c.y - 6f), 90f), (new Vector3(r.xMax - 2f, y, c.y + 6f), 90f),
                (new Vector3(r.xMin + 2f, y, c.y - 6f), 270f), (new Vector3(r.xMin + 2f, y, c.y + 6f), 270f),
            };
        }

        public static Vector3[] Lights(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            float y = L.PavilionCeiling - 0.4f;
            return new[]
            {
                new Vector3(c.x - 8f, y, c.y - 6f), new Vector3(c.x + 8f, y, c.y - 6f),
                new Vector3(c.x - 8f, y, c.y + 6f), new Vector3(c.x + 8f, y, c.y + 6f),
            };
        }

        public static Bounds[] Colliders(CityGrid g)
        {
            var outer = L.DeckOuter(g);
            var inner = L.DeckInner(g);
            var pav = L.Pavilion(g);
            float y0 = L.DeckTop, fence = y0 + L.FenceHeight, top = L.PavilionTop;
            var list = new List<Bounds>
            {
                L.Box(outer.xMin, y0 - 0.5f, outer.yMin, outer.xMax, y0, outer.yMax),
                L.Box(outer.xMin, y0, outer.yMin, outer.xMax, fence, inner.yMin),
                L.Box(outer.xMin, y0, inner.yMax, outer.xMax, fence, outer.yMax),
                L.Box(outer.xMin, y0, inner.yMin, inner.xMin, fence, inner.yMax),
                L.Box(inner.xMax, y0, inner.yMin, outer.xMax, fence, inner.yMax),
                L.Box(pav.xMin, L.PavilionCeiling, pav.yMin, pav.xMax, top, pav.yMax),
            };
            foreach (var side in EmpireWalls.Outward(pav))
            {
                var door = L.PavilionOpenings(side.length).First(o => o.door);
                list.Add(WallBox(side, 0f, door.a, y0, top));
                list.Add(WallBox(side, door.b, side.length, y0, top));
                list.Add(WallBox(side, door.a, door.b, door.hi, top));
            }
            foreach (var r in L.Subtract(L.PavilionCore(g), new[] { L.Shuttle(g)[1].Pocket }))
                list.Add(L.Box(r.xMin, y0, r.yMin, r.xMax, L.PavilionCeiling, r.yMax));
            foreach (var (foot, yaw) in Benches(g))
            {
                var r = L.Footprint(foot, yaw, 1.8f, 0.5f);
                list.Add(L.Box(r.xMin, y0, r.yMin, r.xMax, y0 + 0.5f, r.yMax));
            }
            return list.ToArray();
        }

        /// <summary>A stretch of pavilion wall from the room's inner face out to the piers' fronts.</summary>
        static Bounds WallBox(EmpireWalls.Side side, float a, float b, float y0, float y1)
        {
            var bounds = new Bounds(side.P(a, y0) - side.normal * L.WallInset, Vector3.zero);
            bounds.Encapsulate(side.P(b, y1) + side.normal * 0.3f);
            return bounds;
        }
    }
}
```

- [ ] **Step 6: The builder.** `EmpireDeckBuilder.cs`:

```csharp
using System.Collections.Generic;
using NycGame.City;
using NycGame.World;
using Unity.Cinemachine;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The 86th floor, its own scene loaded by the shuttle: the indoor observatory (white marble floor, black marble
    /// sills, tall windows on every side and four open doorways) round the shuttle's core, and on the open deck the
    /// coin-operated binoculars at the fence. The deck's paving, parapet and fence are the tower's own (City scene); this
    /// scene adds the floor and fence colliders and the deck's area.
    /// </summary>
    public static class EmpireDeckBuilder
    {
        public static void Build(CityGrid grid, Transform root)
        {
            var room = L.PavilionRoom(grid);
            var pav = L.Pavilion(grid);
            var core = L.PavilionCore(grid);
            var c = EmpireLayout.Center(grid);
            float y0 = L.DeckTop, top = L.PavilionCeiling;
            var shuttle = L.Shuttle(grid)[1];

            var mm = new MatMesh();
            Horizontal(mm, Mat.MarbleWhite, room.xMin, room.yMin, room.xMax, room.yMax, y0 + 0.01f, true, 1f);
            Horizontal(mm, Mat.Plaster, room.xMin, room.yMin, room.xMax, room.yMax, top, false, 2f);
            var inner = EmpireWalls.Outward(room);
            var outer = EmpireWalls.Outward(pav);
            for (int i = 0; i < 4; i++)
            {
                var side = inner[i].Flipped;
                var holes = new List<EmpireWalls.Hole>();
                var panes = new List<EmpireWalls.Hole>();
                foreach (var o in L.PavilionOpenings(outer[i].length))
                {
                    var h = new EmpireWalls.Hole { a = o.a - L.WallInset, b = o.b - L.WallInset, lo = o.lo, hi = o.hi };
                    holes.Add(h);
                    if (!o.door) panes.Add(h);
                }
                var mh = EmpireWalls.Mirror(holes, side.length);
                EmpireWalls.Wall(mm, Mat.MarbleBlack, side, y0, y0 + L.PavilionSill, mh, 1f);
                EmpireWalls.Wall(mm, Mat.Plaster, side, y0 + L.PavilionSill, top, mh, 2f);
                EmpireWalls.Panes(mm, Mat.ClearGlass, side, EmpireWalls.Mirror(panes, side.length), 0.02f);
                mm[Mat.Brass].AddOrientedBox(side.P(side.length * 0.5f, top - 0.2f) + side.normal * 0.05f, side.along, Vector3.up, side.normal, new Vector3(side.length, 0.08f, 0.1f), 0, 1f);
                mm[Mat.WarmLight].AddOrientedBox(side.P(side.length * 0.5f, top - 0.26f) + side.normal * 0.08f, side.along, Vector3.up, side.normal, new Vector3(side.length, 0.03f, 0.06f), 0, 1f);
            }
            EmpireTopPieces.Core(mm, core, y0, top, shuttle.Doorway);
            Horizontal(mm, Mat.Plaster, core.xMin, core.yMin, core.xMax, core.yMax, top - 0.01f, true, 2f);
            EmpireLobbyPieces.ElevatorFrame(mm, shuttle.Doorway, shuttle.doorYaw, true);
            foreach (var (foot, yaw) in EmpireDeckPlan.Benches(grid)) EmpireTopPieces.Bench(mm, foot, yaw);
            mm.CreateObject("Observatory", root, $"{EmpireStateBuilder.MeshFolder}/Observatory.asset");

            var deck = new MatMesh();
            var viewers = new GameObject("Binoculars").transform;
            viewers.SetParent(root, false);
            int n = 0;
            foreach (var (foot, yaw) in EmpireDeckPlan.Binoculars(grid))
            {
                EmpireTopPieces.Binoculars(deck, foot, yaw);
                Viewer(viewers, $"Binoculars_{n++}", foot, yaw);
            }
            deck.CreateObject("DeckFurniture", root, $"{EmpireStateBuilder.MeshFolder}/DeckFurniture.asset");

            var solids = new GameObject("Colliders");
            solids.transform.SetParent(root, false);
            solids.isStatic = true;
            foreach (var b in EmpireDeckPlan.Colliders(grid))
            {
                var box = solids.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }

            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            foreach (var p in EmpireDeckPlan.Lights(grid)) PointLight(lights, p, 14f, 6f);
            Probe(root, "EmpireDeckProbe", new Vector3(room.center.x, (y0 + top) * 0.5f, room.center.y), new Vector3(room.width, top - y0, room.height));
            var outside = L.DeckOuter(grid);
            var deckZone = Zone(root, "EmpireDeckZone", Area.EmpireDeck, 1, new Vector3(outside.xMin, y0 - 0.5f, outside.yMin), new Vector3(outside.xMax, y0 + 5f, outside.yMax));
            deckZone.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            var indoors = Zone(root, "EmpireObservatoryZone", Area.EmpireFloor, 2, new Vector3(room.xMin, y0 - 0.5f, room.yMin), new Vector3(room.xMax, top, room.yMax));
            indoors.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            Sign(root, "86TH FLOOR OBSERVATORY", new Vector3(c.x + 3f, y0 + 4.6f, core.yMin - 0.03f), 0f, 0.3f, 7f);
        }

        /// <summary>The binoculars' interaction trigger, its post's collider and its camera at the eyepieces.</summary>
        static void Viewer(Transform parent, string name, Vector3 foot, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.2f, -0.4f);
            trigger.size = new Vector3(0.9f, 1.2f, 1f);
            var post = go.AddComponent<BoxCollider>();
            post.center = new Vector3(0f, 0.8f, 0f);
            post.size = new Vector3(0.3f, 1.6f, 0.3f);

            var eye = new GameObject("View");
            eye.transform.SetParent(go.transform, false);
            eye.transform.localPosition = new Vector3(0f, EmpireTopPieces.EyeHeight + 0.03f, 0.1f);
            eye.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            var cam = eye.AddComponent<CinemachineCamera>();
            cam.Lens.FieldOfView = BinocularMath.WideFov;
            cam.Lens.NearClipPlane = 0.3f;
            cam.Lens.FarClipPlane = 3000f;
            cam.enabled = false;
            SerializedTools.Set(go.AddComponent<Binoculars>(), "view", cam);
        }
    }
}
```

- [ ] **Step 7: Build the scene.** In `WorldBuilder`: after `BuildEmpireGalleryScene();` call `BuildEmpireDeckScene();` (same shape, root `"Empire86"`, `EmpireDeckBuilder.Build`, saved to `EmpireDeckScene`); add it to `SetBuildScenes`; in `BakeReflections` open it additively, save and close it like the gallery, and update the summary ("…lobby, 80th and 86th floors open together").

- [ ] **Step 8: Recompile and run the tests** — all pass.

- [ ] **Step 9: Commit**

```
git add Assets/Game/Editor/Empire/EmpireDeckPlan.cs Assets/Game/Editor/Empire/EmpireDeckBuilder.cs Assets/Game/Editor/Empire/EmpireDeckBuilder.cs.meta Assets/Game/Runtime/World/BinocularMath.cs Assets/Game/Runtime/World/BinocularMath.cs.meta Assets/Game/Runtime/World/Binoculars.cs Assets/Game/Runtime/World/Binoculars.cs.meta Assets/Game/Editor/WorldBuilder.cs Assets/Game/Tests/EditMode/EmpireDeckTests.cs Assets/Game/Tests/EditMode/EmpireDeckTests.cs.meta Assets/Game/Tests/EditMode/BinocularMathTests.cs Assets/Game/Tests/EditMode/BinocularMathTests.cs.meta
git commit -m "Empire State 86th floor: the indoor observatory, the open deck and coin-operated binoculars"
```

---

## Task 7: Sound and camera up top

**Files:**
- Modify: `Assets/Game/Runtime/Audio/AmbientAudio.cs`, `Assets/Game/Runtime/Audio/TrafficAudio.cs`, `Assets/Game/Runtime/Player/CameraZoom.cs`
- Test: `Assets/Game/Tests/EditMode/AreaSoundTests.cs` (new)

**Interfaces:**
- Produces: `AmbientAudio.StreetShare/InteriorShare/WindShare(Area)`, `AmbientAudio.InCar(Area)`; `TrafficAudio.AreaVolume(Area)` public; `CameraZoom.Limit(Area, float)`.

- [ ] **Step 1: Write the failing test**

```csharp
using NUnit.Framework;
using NycGame.Audio;
using NycGame.Player;
using NycGame.World;

namespace NycGame.Tests
{
    public class AreaSoundTests
    {
        [Test]
        public void TheDeck_IsWindy_WithTheCityFarBelow()
        {
            Assert.AreEqual(1f, AmbientAudio.WindShare(Area.EmpireDeck));
            Assert.That(AmbientAudio.StreetShare(Area.EmpireDeck), Is.InRange(0.2f, 0.5f));
            Assert.Less(TrafficAudio.AreaVolume(Area.EmpireDeck), 0.5f);
            Assert.AreEqual(0f, AmbientAudio.StreetShare(Area.EmpireFloor));
            Assert.Greater(AmbientAudio.InteriorShare(Area.EmpireFloor), 0f);
        }

        [Test]
        public void TheEmpireCars_SoundLikeElevators()
        {
            Assert.IsTrue(AmbientAudio.InCar(Area.EmpireElevator));
            Assert.IsTrue(AmbientAudio.InCar(Area.Elevator));
            Assert.IsFalse(AmbientAudio.InCar(Area.EmpireFloor));
            Assert.AreEqual(AmbientAudio.InteriorShare(Area.Elevator), AmbientAudio.InteriorShare(Area.EmpireElevator));
        }

        [Test]
        public void Camera_TightIndoors_AndOnTheNarrowDeck()
        {
            Assert.LessOrEqual(CameraZoom.Limit(Area.EmpireFloor, 6f), 3.5f);
            Assert.LessOrEqual(CameraZoom.Limit(Area.EmpireDeck, 6f), 3f);
            Assert.LessOrEqual(CameraZoom.Limit(Area.EmpireElevator, 6f), 1.9f);
            Assert.AreEqual(6f, CameraZoom.Limit(Area.Street, 6f));
            Assert.AreEqual(4.5f, CameraZoom.Limit(Area.Terrace, 2f));
        }
    }
}
```

- [ ] **Step 2: Run to verify it fails** — compile errors.

- [ ] **Step 3: `AmbientAudio`.** Replace the `StreetLevel` method with:

```csharp
        public static float StreetShare(Area area)
        {
            switch (area)
            {
                case Area.Street: return 1f;
                case Area.Lobby:
                case Area.Shop: return 0.25f;
                case Area.Terrace: return 0.2f;
                case Area.EmpireDeck: return 0.35f;
                case Area.EmpireLobby: return 0.12f;
                default: return 0f;
            }
        }

        public static float InteriorShare(Area area)
        {
            switch (area)
            {
                case Area.Lobby:
                case Area.Penthouse: return 1f;
                case Area.EmpireFloor: return 0.6f;
                case Area.EmpireLobby: return 0.5f;
                case Area.Elevator:
                case Area.EmpireElevator: return 0.4f;
                default: return 0f;
            }
        }

        public static float WindShare(Area area)
        {
            switch (area)
            {
                case Area.Terrace:
                case Area.EmpireDeck: return 1f;
                case Area.Penthouse: return 0.15f;
                case Area.EmpireFloor: return 0.12f;
                default: return 0f;
            }
        }

        public static bool InCar(Area area) => area == Area.Elevator || area == Area.EmpireElevator;
```

and `Update`'s first four fades with:

```csharp
            Fade(street, streetVolume * StreetShare(area), k);
            Fade(interior, interiorVolume * InteriorShare(area), k);
            Fade(wind, windVolume * WindShare(area), k);
            Fade(elevator, InCar(area) ? elevatorVolume : 0f, k);
```

Update the class summary: "…shop and Empire State ambience (the lobby's hall, the wind on the 86th-floor deck)…".

- [ ] **Step 4: `TrafficAudio.AreaVolume`** becomes `public static`, with three more cases:

```csharp
                case Area.EmpireElevator: return 0.1f;
                case Area.EmpireFloor: return 0.05f;
                case Area.EmpireDeck: return 0.3f;
```

- [ ] **Step 5: `CameraZoom`.** Add:

```csharp
        /// <summary>The camera distance allowed in an area, given the one the player chose.</summary>
        public static float Limit(Area area, float chosen)
        {
            switch (area)
            {
                case Area.Elevator:
                case Area.EmpireElevator: return Mathf.Min(chosen, 1.9f);
                case Area.Lobby:
                case Area.Penthouse: return Mathf.Min(chosen, 3f);
                case Area.Terrace: return Mathf.Max(chosen, 4.5f);
                case Area.EmpireLobby:
                case Area.EmpireFloor: return Mathf.Min(chosen, 3.5f);
                case Area.EmpireDeck: return Mathf.Min(chosen, 3f);
                default: return chosen;
            }
        }
```

In `Update`: `bool inCar = area == Area.Elevator || area == Area.EmpireElevator;`, and replace the `switch (area) { … }` block with `target = Limit(area, target);`.

- [ ] **Step 6: Recompile and run the tests** — all pass.

- [ ] **Step 7: Commit**

```
git add Assets/Game/Runtime/Audio/AmbientAudio.cs Assets/Game/Runtime/Audio/TrafficAudio.cs Assets/Game/Runtime/Player/CameraZoom.cs Assets/Game/Tests/EditMode/AreaSoundTests.cs Assets/Game/Tests/EditMode/AreaSoundTests.cs.meta
git commit -m "Wind on the 86th-floor deck, quiet galleries and elevator sound in the Empire State cars"
```

---

## Task 8: Build World and play-mode checks

- [ ] **Step 1: Build World**, then check the Editor log for `[NYC]` warnings and exceptions (expected: none new; probe bakes for `EmpireGalleryProbe` and `EmpireDeckProbe` succeed).

- [ ] **Step 2: Edit-mode previews.** Write `Builds/agent/esb_top_preview.cs` on the pattern of `esb_lobby_preview.cs`: open `Empire80` and `Empire86` additively, capture to `Temp/Captures`, close them. Views:
  - `top_gallery_core`: from (430, 299.6, −300) looking at (415, 299.4, −290);
  - `top_gallery_window`: from (415, 299.6, −300) looking at (415, 299.2, −312) (the city through the south windows);
  - `top_gallery_model`: from (424, 299.5, −292) looking at (427, 299.2, −290);
  - `top_pavilion`: from (424, 321.9, −300) looking at (415, 322, −290);
  - `top_deck`: from (415, 321.9, −305.6) looking at (395, 321.6, −305.6) (along the south walkway);
  - `top_view`: from (415, 321.9, −306.5) looking at (415, 250, −700) (out over the city);
  - `top_exterior`: from (470, 340, −360) looking at (415, 322, −290) (the pavilion from outside).
  Read each image. Fix inside-out walls, mirrored signs, light leaks or z-fighting before going on.

- [ ] **Step 3: Ride up and back in play mode.**
  1. `AgentScripts/open_bootstrap.cs`, `unity command editor.playmode start --project-path .`, wait 25 s, run `play_1_boot.cs` then `Builds/agent/release_keys.cs`.
  2. Write `Builds/agent/esb_ride.cs`, driven by `Builds/agent/esb_mode.txt`:
     - `express`: teleport the player into the express car at the lobby (`Elevator` named `ExpressElevator`; car position + 0.1 up, facing the door), call `Call(0)` then, once the doors are open, `SelectOther()`;
     - `shuttle`: the same for `ShuttleElevator` from the 80th floor;
     - `down` / `down86`: ride back;
     - `deck`: teleport onto the south walkway (415, 320.3, −305.6) facing south;
     - `bino`: call `Interact()` on the nearest `Binoculars`;
     - `report`: loaded scenes, the player's area, position, `IsRiding`, the corgi's position, `Evening.Instance.State`, and which camera is live.
  3. Check, with captures from `esb_play_capture.cs` (extend its fixed views with the gallery and deck):
     - the express ride shows the floor counter 1→80, takes about 16 s, and arrives with `Empire80` loaded, area `EmpireFloor`, the lobby unloaded;
     - the shuttle arrives at 86 with `Empire86` loaded; walking out through the south door gives `EmpireDeck`;
     - the binoculars zoom in and end when the player walks 1.5 m away;
     - riding down unloads `Empire86` (at 80) and then `Empire80` (at the lobby), the lobby is loaded and the door blocker is off;
     - the corgi arrives with the player each time;
     - `Evening.State` is unchanged by the rides (still `Exploring` if it was);
     - the console has no new exceptions.

- [ ] **Step 4: Stop play mode, restore the Editor side effects by name, and commit the rebuilt world** — the scenes (City, Bootstrap, Penthouse, EmpireLobby, Empire80, Empire86 and the new metas), `ProjectSettings/EditorBuildSettings.asset`, new and changed meshes under `Assets/Game/Generated/Meshes/Empire`, `Landmarks.asset`/`NightGlow.asset` if changed, the new probes `EmpireGalleryProbe.exr`/`EmpireDeckProbe.exr` and their metas, `EmpireLobbyProbe.exr` and `PenthouseProbe.exr` if changed:

```
git commit -m "Rebuild the world with the Empire State elevators, the 80th floor and the 86th-floor deck"
```

---

## Task 9: Handoff, web build and publish

- [ ] **Step 1: `HANDOFF.md`** — item 11 for Stage 3 (what was built, the new files and scenes, the general elevator and its fields, the ride areas and why `EmpireElevator` exists, the deviations), mark Stage 3 done under "Planned next projects", point section 7 at Stage 4 (the 102nd-floor observatory, the altitude-aware look, the horizon ring) and update the "Where things stand" note.
- [ ] **Step 2: Web build** — `unity command build run --project-path . --target WebGL --output-path WebBuild --confirm true`; wait for `Build Finished, Result: Success.` in the Editor log. Stop and report if `WebBuild.data.unityweb` is over 90 MB.
- [ ] **Step 3: Browser check** — `python -m http.server 8765 --directory WebBuild` in the background, then `python Builds/agent/web_check.py http://localhost:8765/ Builds/agent/web_check.png`. Expected: `errors: 0`.
- [ ] **Step 4: Publish** — copy `WebBuild/Build/*` into `docs/Build/` (never touch `docs/index.html` or `docs/TemplateData`), restore side effects, commit `HANDOFF.md` and `docs/Build`, push `git push origin luxury-phase-3:main` (approval card), then run `Builds/agent/reimport_urp.cs`.

---

## Deviations from the spec

- The binoculars and other props are built in code (no CC0 models that suit the triangle budget), like the lobby's.
- The 80th floor's exhibit photographs are generated sepia scenes, not the historical photographs (those aren't clearly redistributable).
- The pavilion is a little smaller than before (28 % × 48 % of the base) so the deck walkway is 3.6–5 m wide.
- The express car moves sideways as well as up during its ride (unseen: only the car is drawn), because the lobby lies east of the narrow upper tower.

## Self-review

- **Spec coverage (Stage 3):** the elevators follow the real route (lobby → 80, 80 → 86) on the existing elevator system with its ride and floor counter (Tasks 1, 4); `Empire80` and `Empire86` load before the doors open and unload on the way down (Tasks 1, 5, 6); the 80th-floor gallery with photo panels, the scale model in a glass case and benches (Task 5); the 86th-floor deck with the safety fence, the binoculars that narrow the field of view until the player steps away, the mast overhead (the existing crown) and wind (Tasks 3, 6, 7); the corgi rides along (it follows any ride; checked in Task 8); the story is unchanged (`Area.EmpireElevator`, Task 1); tests for the elevator stops and scene names (Tasks 2, 4, 5, 6). The 102nd floor, the altitude-aware look and the horizon ring are Stage 4.
- **Type consistency:** `EmpireTopLayout.Stop` (`car`, `doorYaw`, `DoorNormal`, `CarRotation`, `Doorway`, `Pocket`) is used the same way in the layout tests, the colliders, the elevator builder, both floor plans and both builders. `EmpireWalls.Side`/`Hole` and `EmpireTopLayout.Opening.Hole` connect the openings to the walls. `ElevatorRoute.SceneFor/SceneToUnload` match `Elevator`'s use. `EmpireTopPieces` constants are referenced by the plans and the tests.
- **Known risks:** the gallery's 92 window openings and panes add some draw cost on the 80th floor only. The Cinemachine brain blends to the binocular camera with the default blend; if that looks wrong, cut as `LimoCamera` does. If `Walls_LeaveTheirHolesOpen_AndFaceTheirNormal`'s winding check disagrees with `MatMesh`'s convention, trust the screenshots in Task 8 and fix the test.
