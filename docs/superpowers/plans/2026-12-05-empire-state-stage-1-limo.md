# Empire State Visit, Stage 1: Streets and Limo Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Extend the playable city three block rows south to the Empire State Building. Add a chauffeured stretch
limo that drives the player and the corgi there from the Meridian, through real traffic, and back.

**Architecture:**
- **Grid extension.** `CityGrid` gains `SouthRows`, so the city builders, road network and traffic cover rows -1 to
  -3. The new rows are generated after the original ones, so existing blocks are unchanged.
- **Limo route.** A route planner finds the limo's lanes. `TrafficSim` gains routed, pinned cars, so the limo stops
  at lights and other cars treat it as traffic.
- **Driving and ride.** A runtime `LimoDriver` animates the pull-out and pull-in, hands the middle of the trip to the
  sim, and runs the ride: seat, hidden riders, ride camera, Skip.
- **Assets.** The limo is the CC0 Quaternius black sedan, stretched in code, with a cabin built in code.

**Tech Stack:** Unity 6000.6.11f1, URP, C#, Cinemachine 3, Input System, NUnit edit-mode tests, the `unity` CLI.

## Global Constraints

- Spec: `docs/superpowers/specs/2026-12-05-empire-state-visit-design.md`. This plan is delivery stage 1, "The street
  extension, the limo and the ride there and back".
- Commit author: `Anonymous <anonymous@example.com>`. Run `git -c user.name=Anonymous -c user.email=anonymous@example.com commit ...`.
  Never put a real name anywhere.
- Never commit Editor side effects:
  - URP global settings, `ProjectSettings/*`, `.vsconfig`, `NY-Life.slnx`, `Data/Plugins/*`;
  - Awning1/2/4, Hair and Tie `.mat`;
  - `NYC_*.asset`, the TMP fallback font;
  - City/Lobby probes, `PostProcess.asset` and its meta, the belfast HDRI meta;
  - regenerated animator controllers, `QualitySettings`.

  Restore them by name (`git checkout -- <file>`), never with `git checkout -- .` or a broad clean. Keep
  `PenthouseProbe.exr` changes.
- Don't overwrite `docs/index.html` or `docs/TemplateData`.
- Don't edit Unity assets or scripts while a build runs. Run eval scripts one at a time, never in parallel.
- Assets must be CC0, MIT or CC-BY with credit. This stage adds no new third-party assets.
- No published file over 100 MB; the site stays under 1 GB. If `WebBuild.data.unityweb` passes about 90 MB, stop
  and report.
- Pushing to `main` needs the user's approval card (`request_smart_mode_approval: true`).
- Commands, all from the project root with the Editor open:
  - **Recompile:** `unity command script eval --project-path . --file Builds/agent/refresh.cs`, then wait about 40 s.
  - **Tests:** `powershell -NoProfile -File Builds\agent\run_tests.ps1`. Before this stage, 280 tests pass.
  - **Build World:** `unity command script eval --project-path . --file Builds/agent/build_world.cs`. It takes
    longer than the 30 s the call waits, so check for `[NYC] World built` in `%LOCALAPPDATA%\Unity\Editor\Editor.log`.
  - **Play mode:** `unity command script eval --project-path . --file AgentScripts/open_bootstrap.cs`, then
    `unity command editor.playmode start --project-path .`, then wait about 25 s. Stop with
    `unity command editor.playmode stop --project-path .`.
  - **Screenshot:** `unity command capture game_view --project-path . --format json -- --source screen --output-path Builds/agent/<name>.png`.
- `Builds/agent/` is git-ignored. Helper scripts written there are not committed.

## World facts used below

The layout asset is 5 × 5 blocks: blocks 130 × 100 m, avenues 30 m, cross streets 20 m, sidewalks 4.5 m.

| What | Position |
|---|---|
| Hero (Meridian) block (2,2) | x 350–480, z 260–360 |
| Meridian main door | faces south (−Z) at z = 288, x 413–417 |
| Hero block's south curb | z = 260, on cross street z 240–260 |
| Empire State block (2,−3), after this stage | x 350–480, z −340 to −240 |
| Fifth Avenue (east of the Empire State block) | x 480–510 |
| New grid bounds | x 0–830, z −360 to 620 |

Traffic keeps right:
- The westbound lane of a cross street runs 1.75 m north of the street's centre line.
- Southbound avenue lanes sit on the avenue's west half.

---

## File Structure

**Runtime (`Assets/Game/Runtime`)**
- `City/CityGrid.cs` (modify): `SouthRows`, `MinRow`, `RowCount`, `MinZ`, `Bounds`, `Contains`, `Blocks()`.
- `City/CityLayout.cs` (modify): `southRows` field.
- `Life/RoadNetwork.cs` (modify): rows over the full grid, `NearestLane`.
- `Life/RoutePlanner.cs` (create): shortest lane-to-lane drive.
- `Life/TrafficSim.cs` (modify): routed, pinned and held cars; `SpawnRouted`, `HasArrived`.
- `Life/CityLife.cs` (modify): never recycles pinned cars.
- `Limo/LimoStop.cs` (create): a serialisable curb stop.
- `Limo/LimoRoute.cs` (create): plans a stop-to-stop route.
- `Limo/CurbPath.cs` (create): the Bézier for pulling out of and into the curb.
- `Limo/RideCamera.cs` (create): pure chase-camera maths.
- `Limo/LimoCamera.cs` (create): the ride's Cinemachine camera.
- `Limo/LimoDriver.cs` (create): the ride state machine.
- `Limo/LimoDoor.cs` (create): the interactable rear door.
- `Player/GameInput.cs` (modify): ChangeView and Skip actions, taps, `RideControls`.
- `UI/TouchControls.cs` (modify): VIEW and SKIP buttons during a ride.

**Editor (`Assets/Game/Editor`)**
- `City/LandmarkBuilder.cs` (modify): `EmpireStateBlock`, validation, `EmpireStateBlockers`.
- `City/CityBuilder.cs` (modify): block order, ground and boundary from `Bounds`, the reserved Empire State block,
  no shops or plaza in the south rows, a clear sidewalk at the limo stops.
- `City/DecorPlanner.cs` (modify): block order and bounds.
- `City/SkylineRing.cs` (modify): ring rows around the extended grid.
- `Life/StreetFurnitureBuilder.cs` (modify): `InsideBlock` over all blocks.
- `Empire/EmpireStateBuilder.cs` (create): stage 1 colliders for the Empire State Building.
- `Limo/LimoLayout.cs` (create): the two curb stops.
- `Limo/LimoBuilder.cs` (create): places the limo, its camera and its wiring in the City scene.
- `Life/LifeAssetBuilder.cs` (modify): `partial`, plus `LifeAssets.limo`.
- `Life/LifeAssetBuilder.Limo.cs` (create): stretched sedan, cabin, anchors, chauffeur, prefab.
- `WorldBuilder.cs` (modify): calls `EmpireStateBuilder` and `LimoBuilder`.

**Settings:** `Assets/Game/Settings/CityLayout.asset` (modify): `southRows: 3`.

**Tests (`Assets/Game/Tests/EditMode`)**
- Modify: `CityGridTests.cs`, `RoadNetworkTests.cs`, `TrafficSimTests.cs`, `DecorPlannerTests.cs`,
  `LandmarkTests.cs`, `TouchControlsTests.cs`.
- Create: `LimoRouteTests.cs`, `LimoMathTests.cs`.

---

### Task 1: South rows on the city grid

**Files:**
- Modify: `Assets/Game/Runtime/City/CityGrid.cs`
- Modify: `Assets/Game/Runtime/City/CityLayout.cs`
- Test: `Assets/Game/Tests/EditMode/CityGridTests.cs`

**Interfaces:**
- Produces:
  - `CityGrid(int blocksX, int blocksZ, float blockX, float blockZ, float avenueWidth, float streetWidth, int southRows = 0)`.
  - Properties: `int SouthRows`, `int MinRow` (= −SouthRows), `int RowCount` (= BlocksZ + SouthRows),
    `float MinZ` (world Z of the grid's south edge), `Rect Bounds`.
  - `bool Contains(int ix, int iz)`.
  - `IEnumerable<Vector2Int> Blocks()`: the original rows 0..BlocksZ−1 first, then rows −1..MinRow.
  - Semantics: `TotalSize` now includes the south rows, `StreetRects()` spans `Bounds`, and `HeroBlock` and
    `BlockRect` are unchanged.
  - `CityLayout.southRows` (int, default 0), passed by `CreateGrid()`.

- [ ] **Step 1: Write the failing tests.** Add these to `CityGridTests` (add `using System.Linq;` if missing):

```csharp
        static CityGrid South() => new CityGrid(5, 5, 130f, 100f, 30f, 20f, 3);

        [Test]
        public void SouthRows_ExtendTheGridBelowZero_AndKeepTheOriginalBlocks()
        {
            var g = South();
            Assert.AreEqual(new Vector2(830f, 980f), g.TotalSize);
            Assert.AreEqual(new Rect(0f, -360f, 830f, 980f), g.Bounds);
            Assert.AreEqual(new CityGrid(5, 5, 130f, 100f, 30f, 20f).BlockRect(2, 2), g.BlockRect(2, 2));
            Assert.AreEqual(new Rect(30f, -340f, 130f, 100f), g.BlockRect(0, -3));
            Assert.AreEqual(new Vector2Int(2, 2), g.HeroBlock);
            Assert.AreEqual(-3, g.MinRow);
            Assert.AreEqual(8, g.RowCount);
            Assert.IsTrue(g.Contains(2, -3));
            Assert.IsFalse(g.Contains(2, -4));
            Assert.IsFalse(g.Contains(2, 5));
            Assert.IsFalse(g.Contains(-1, 0));
        }

        [Test]
        public void Blocks_ListTheOriginalRowsFirst()
        {
            var list = South().Blocks().ToList();
            Assert.AreEqual(40, list.Count);
            CollectionAssert.AreEqual(new CityGrid(5, 5, 130f, 100f, 30f, 20f).Blocks().ToList(), list.Take(25).ToList());
            Assert.AreEqual(new Vector2Int(0, 0), list[0]);
            Assert.AreEqual(new Vector2Int(4, 4), list[24]);
            Assert.AreEqual(new Vector2Int(0, -1), list[25]);
            Assert.AreEqual(new Vector2Int(4, -3), list[39]);
        }

        [Test]
        public void StreetRects_SpanTheSouthRows()
        {
            var rects = South().StreetRects().ToList();
            Assert.AreEqual(6 + 9, rects.Count);
            Assert.AreEqual(new Rect(0f, -360f, 30f, 980f), rects[0]);
            Assert.AreEqual(new Rect(0f, -360f, 830f, 20f), rects[6]);
            Assert.AreEqual(new Rect(0f, 0f, 830f, 20f), rects[9]);
        }
```

- [ ] **Step 2: Run the tests and confirm they fail to compile** (there is no seven-argument constructor yet).
  Run `powershell -NoProfile -File Builds\agent\run_tests.ps1`. Expected: "NO RESULTS" with compile errors in the
  Editor log, or the three tests failing.

- [ ] **Step 3: Implement `CityGrid`.** Replace the class body's header, constructor, `TotalSize` and
  `StreetRects` with the code below, and keep `HeroBlock`, `BlockRect`, `SubdivideBlock` and `SplitLength` as they
  are:

```csharp
    /// <summary>
    /// Street-grid math in world XZ (Rect.x = world X, Rect.y = world Z). Avenues separate blocks
    /// along X; cross streets separate them along Z. Block row 0 starts at the origin; <see cref="SouthRows"/>
    /// extra rows (-1, -2, ...) extend the grid to negative Z, so the original blocks keep their positions.
    /// </summary>
    public class CityGrid
    {
        public int BlocksX { get; }
        public int BlocksZ { get; }
        public float BlockX { get; }
        public float BlockZ { get; }
        public float AvenueWidth { get; }
        public float StreetWidth { get; }
        public int SouthRows { get; }

        public CityGrid(int blocksX, int blocksZ, float blockX, float blockZ, float avenueWidth, float streetWidth, int southRows = 0)
        {
            BlocksX = blocksX;
            BlocksZ = blocksZ;
            BlockX = blockX;
            BlockZ = blockZ;
            AvenueWidth = avenueWidth;
            StreetWidth = streetWidth;
            SouthRows = southRows;
        }

        float PitchZ => BlockZ + StreetWidth;

        /// <summary>The southernmost block row.</summary>
        public int MinRow => -SouthRows;
        public int RowCount => BlocksZ + SouthRows;
        /// <summary>World Z of the grid's south edge (the outer side of its southernmost cross street).</summary>
        public float MinZ => -SouthRows * PitchZ;

        public Vector2 TotalSize => new Vector2(
            BlocksX * BlockX + (BlocksX + 1) * AvenueWidth,
            RowCount * BlockZ + (RowCount + 1) * StreetWidth);

        public Rect Bounds => new Rect(new Vector2(0f, MinZ), TotalSize);

        public bool Contains(int ix, int iz) => ix >= 0 && ix < BlocksX && iz >= MinRow && iz < BlocksZ;

        /// <summary>
        /// Every block: the original rows first, in their original order, then the south rows from -1 down. Seeded
        /// generation that walks this order leaves the original blocks exactly as they were.
        /// </summary>
        public IEnumerable<Vector2Int> Blocks()
        {
            for (int iz = 0; iz < BlocksZ; iz++)
            for (int ix = 0; ix < BlocksX; ix++)
                yield return new Vector2Int(ix, iz);
            for (int iz = -1; iz >= MinRow; iz--)
            for (int ix = 0; ix < BlocksX; ix++)
                yield return new Vector2Int(ix, iz);
        }
```

  Then replace `StreetRects()`:

```csharp
        /// <summary>Avenues (full Z length) first, then cross streets (full X length), south to north.</summary>
        public IEnumerable<Rect> StreetRects()
        {
            var size = TotalSize;
            for (int i = 0; i <= BlocksX; i++)
                yield return new Rect(i * (BlockX + AvenueWidth), MinZ, AvenueWidth, size.y);
            for (int i = 0; i <= RowCount; i++)
                yield return new Rect(0f, MinZ + i * PitchZ, size.x, StreetWidth);
        }
```

- [ ] **Step 4: Add the layout field.** In `CityLayout.cs`, after `streetWidth`, add:

```csharp
        /// <summary>Extra block rows south of row 0 (negative Z): the streets to the Empire State Building.</summary>
        [Min(0)] public int southRows = 0;
```

  and change `CreateGrid` to:

```csharp
        public CityGrid CreateGrid() => new CityGrid(blocksX, blocksZ, blockX, blockZ, avenueWidth, streetWidth, southRows);
```

  Do **not** change `CityLayout.asset` yet. Task 4 turns the extension on.

- [ ] **Step 5: Recompile and run the tests.** Expected: 283 total, all pass.

- [ ] **Step 6: Commit.**

```bash
git add Assets/Game/Runtime/City/CityGrid.cs Assets/Game/Runtime/City/CityLayout.cs Assets/Game/Tests/EditMode/CityGridTests.cs
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "City grid: optional block rows south of the origin"
```

---

### Task 2: Road network over the south rows

**Files:**
- Modify: `Assets/Game/Runtime/Life/RoadNetwork.cs`
- Test: `Assets/Game/Tests/EditMode/RoadNetworkTests.cs`

**Interfaces:**
- Consumes: `CityGrid.RowCount`, `MinRow`, `MinZ` (Task 1).
- Produces:
  - Intersection row `j` now counts from the grid's south edge (0..RowCount), so `IntersectionRect(i, j)` and
    `IntersectionIndex(i, j)` cover the south rows. For an original row `j0`, `j = j0 + SouthRows`.
  - `GreenWaveOffsets` keeps each original intersection's phase.

- [ ] **Step 1: Write the failing tests.** Add these to `RoadNetworkTests`:

```csharp
        static RoadNetwork MakeSouth() => RoadNetwork.Build(new CityGrid(5, 5, 130f, 100f, 30f, 20f, 3), 4.5f);

        [Test]
        public void SouthRows_AddLanes_AndKeepTheOriginalIntersectionsInPlace()
        {
            var n = MakeSouth();
            Assert.AreEqual(282, n.LaneCount);
            Assert.AreEqual(54, n.IntersectionCount);
            Assert.AreEqual(160, n.nodes.Count);
            Assert.AreEqual(new Rect(0f, -360f, 30f, 20f), n.IntersectionRect(0, 0));
            Assert.AreEqual(Make().IntersectionRect(2, 2), n.IntersectionRect(2, 5));
        }

        [Test]
        public void SouthRows_KeepTheGreenWaveOfTheOriginalRows()
        {
            var old = Make();
            var south = MakeSouth();
            var before = old.GreenWaveOffsets(11f, 60f);
            var after = south.GreenWaveOffsets(11f, 60f);
            for (int j = 0; j <= 5; j++)
            for (int i = 0; i <= 5; i++)
                Assert.AreEqual(before[old.IntersectionIndex(i, j)], after[south.IntersectionIndex(i, j + 3)], 1e-3f);
        }

        [Test]
        public void SouthRows_EveryLaneReachesEverySegment()
        {
            var n = MakeSouth();
            for (int lane = 0; lane < n.LaneCount; lane++)
            {
                var seen = new HashSet<int> { lane };
                var queue = new Queue<int>();
                queue.Enqueue(lane);
                while (queue.Count > 0)
                    foreach (int next in n.segments[queue.Dequeue()].next)
                        if (seen.Add(next)) queue.Enqueue(next);
                Assert.AreEqual(n.segments.Count, seen.Count, $"lane {lane} cannot reach the whole network");
            }
        }

        [Test]
        public void SouthRows_WalkingLinesSitOnTheSouthSidewalks()
        {
            var n = MakeSouth();
            var g = n.grid;
            foreach (var node in n.nodes)
            {
                bool onABlock = false;
                foreach (var b in g.Blocks()) onABlock |= g.BlockRect(b.x, b.y).Contains(node.position);
                Assert.IsTrue(onABlock, $"walk node {node.position} is off every block");
            }
            Assert.IsTrue(n.nodes.Exists(p => p.position.y < -300f), "the southmost row has walk nodes");
        }
```

- [ ] **Step 2: Run the tests and confirm the four new ones fail** (282 ≠ 180, and so on).

- [ ] **Step 3: Implement.** In `RoadNetwork.cs`:

  Replace `IntersectionCount`:

```csharp
        public int IntersectionCount => (grid.BlocksX + 1) * (grid.RowCount + 1);
```

  Replace the `IntersectionRect(int i, int j)` overload and its comment:

```csharp
        /// <summary>Intersection in column <paramref name="i"/> and row <paramref name="j"/>, rows counted from the grid's south edge.</summary>
        public Rect IntersectionRect(int i, int j) => new Rect(i * PitchX, grid.MinZ + j * PitchZ, grid.AvenueWidth, grid.StreetWidth);
```

  Replace `GreenWaveOffsets`:

```csharp
        /// <summary>Northbound green wave: each row starts its cycle when a car at <paramref name="speed"/> arrives.
        /// Timed from world Z, so adding rows in the south leaves every existing row's phase as it was.</summary>
        public float[] GreenWaveOffsets(float speed, float cycle)
        {
            var offsets = new float[IntersectionCount];
            for (int j = 0; j <= grid.RowCount; j++)
            for (int i = 0; i <= grid.BlocksX; i++)
                offsets[IntersectionIndex(i, j)] = Mathf.Repeat((grid.MinZ + j * PitchZ) / speed, cycle);
            return offsets;
        }
```

  In `BuildLanes`, change `for (int k = 0; k < grid.BlocksZ; k++)` to `for (int k = 0; k < grid.RowCount; k++)` and
  `for (int j = 0; j <= grid.BlocksZ; j++)` to `for (int j = 0; j <= grid.RowCount; j++)`.

  Replace `NodeId` and `BuildWalkGraph` (the corner, edge and crosswalk logic is unchanged; only the row
  counting moves to `RowCount`, with block rows offset by `MinRow`):

```csharp
        /// <summary>Walk node of block column <paramref name="ix"/>, block row <paramref name="row"/> counted from the south edge.</summary>
        int NodeId(int ix, int row, int corner) => (row * grid.BlocksX + ix) * 4 + corner;

        void BuildWalkGraph()
        {
            float h = sidewalkWidth * 0.5f;
            for (int row = 0; row < grid.RowCount; row++)
            for (int ix = 0; ix < grid.BlocksX; ix++)
            {
                var r = grid.BlockRect(ix, row + grid.MinRow);
                nodes.Add(new WalkNode { position = new Vector2(r.xMin + h, r.yMin + h) });
                nodes.Add(new WalkNode { position = new Vector2(r.xMax - h, r.yMin + h) });
                nodes.Add(new WalkNode { position = new Vector2(r.xMax - h, r.yMax - h) });
                nodes.Add(new WalkNode { position = new Vector2(r.xMin + h, r.yMax - h) });
            }
            for (int row = 0; row < grid.RowCount; row++)
            for (int ix = 0; ix < grid.BlocksX; ix++)
            for (int c = 0; c < 4; c++)
                AddEdgePair(NodeId(ix, row, c), NodeId(ix, row, (c + 1) % 4), -1);

            // Corners: 0 SW, 1 SE, 2 NE, 3 NW. Sides of an intersection box: 0 N, 1 E, 2 S, 3 W.
            for (int j = 0; j <= grid.RowCount; j++)
            for (int i = 0; i <= grid.BlocksX; i++)
            {
                bool westBlocks = i >= 1, eastBlocks = i <= grid.BlocksX - 1;
                bool southBlocks = j >= 1, northBlocks = j <= grid.RowCount - 1;
                if (westBlocks && eastBlocks && northBlocks) AddCrosswalk(i, j, 0, NodeId(i - 1, j, 1), NodeId(i, j, 0), Approach.Street);
                if (westBlocks && eastBlocks && southBlocks) AddCrosswalk(i, j, 2, NodeId(i - 1, j - 1, 2), NodeId(i, j - 1, 3), Approach.Street);
                if (eastBlocks && southBlocks && northBlocks) AddCrosswalk(i, j, 1, NodeId(i, j - 1, 3), NodeId(i, j, 0), Approach.Avenue);
                if (westBlocks && southBlocks && northBlocks) AddCrosswalk(i, j, 3, NodeId(i - 1, j - 1, 2), NodeId(i - 1, j, 1), Approach.Avenue);
            }
        }
```

  Search the file for any other `grid.BlocksZ` and change it to `grid.RowCount`. After this edit
  `rg "BlocksZ" Assets/Game/Runtime/Life/RoadNetwork.cs` should find nothing.

- [ ] **Step 4: Recompile and run the tests.** Expected: 287 total, all pass. The existing `RoadNetworkTests`,
  `TrafficSimTests`, `PedestrianSimTests` and `SpawnRingTests` use grids without south rows and must still pass
  unchanged.

- [ ] **Step 5: Commit.**

```bash
git add Assets/Game/Runtime/Life/RoadNetwork.cs Assets/Game/Tests/EditMode/RoadNetworkTests.cs
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Road network covers the grid's south rows"
```

---

### Task 3: Limo stops and routes

**Files:**
- Modify: `Assets/Game/Editor/City/LandmarkBuilder.cs` (add `EmpireStateBlock` only)
- Modify: `Assets/Game/Runtime/Life/RoadNetwork.cs` (add `NearestLane`)
- Create: `Assets/Game/Runtime/Life/RoutePlanner.cs`
- Create: `Assets/Game/Runtime/Limo/LimoStop.cs`
- Create: `Assets/Game/Runtime/Limo/LimoRoute.cs`
- Create: `Assets/Game/Editor/Limo/LimoLayout.cs`
- Test: `Assets/Game/Tests/EditMode/LimoRouteTests.cs`

**Interfaces:**
- Consumes: Task 1 and Task 2.
- Produces:
  - `LandmarkBuilder.EmpireStateBlock(CityGrid) → Vector2Int`, which is (hero.x, −3).
  - `RoadNetwork.NearestLane(Vector2 p, Vector2 heading, out float distance) → int` (−1 if none).
  - `RoutePlanner.Shortest(RoadNetwork, int fromLane, int toLane) → List<int>` (both ends included; null if
    unreachable).
  - `NycGame.Limo.LimoStop` struct with fields `position`, `yaw`, `sidewalk`, `sidewalkYaw` and the property
    `Forward`.
  - `NycGame.Limo.LimoRoute` class:
    - fields `int[] segments`, `float startDistance` (the front bumper on the first lane after pulling out) and
      `float stopDistance` (the front bumper on the last lane where it pulls in);
    - `const float PullLength = 20f`;
    - `static LimoRoute Plan(RoadNetwork, LimoStop from, LimoStop to)`, which returns null when no route exists.
  - `NycGame.EditorTools.LimoLayout` static class:
    - constants `HalfWidth = 1f`, `Length = 7.6f`, `CurbGap = 0.3f`, `RearDoorBack = 1.1f`;
    - `Meridian(CityGrid)` and `Empire(CityGrid)`, each returning a `LimoStop`;
    - `KeepClear(CityGrid) → Vector2[]`, the two sidewalk spots.

- [ ] **Step 1: Write the failing tests.** Create `LimoRouteTests.cs`:

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using NycGame.Life;
using NycGame.Limo;
using UnityEngine;

namespace NycGame.Tests
{
    public class LimoRouteTests
    {
        static CityGrid Grid() => new CityGrid(5, 5, 130f, 100f, 30f, 20f, 3);
        static RoadNetwork Net() => RoadNetwork.Build(Grid(), 4.5f);

        [Test]
        public void Stops_SitAtTheCurb_WithTheirDoorOnTheSidewalk()
        {
            var g = Grid();
            var cases = new[] { (LimoLayout.Meridian(g), g.BlockRect(2, 2)), (LimoLayout.Empire(g), g.BlockRect(2, -3)) };
            foreach (var (stop, block) in cases)
            {
                var p = new Vector2(stop.position.x, stop.position.z);
                Assert.IsFalse(block.Contains(p), "the car stands in the road");
                float gap = Mathf.Min(Mathf.Min(Mathf.Abs(p.x - block.xMin), Mathf.Abs(p.x - block.xMax)),
                    Mathf.Min(Mathf.Abs(p.y - block.yMin), Mathf.Abs(p.y - block.yMax)));
                Assert.AreEqual(LimoLayout.HalfWidth + LimoLayout.CurbGap, gap, 0.01f);
                var door = new Vector2(stop.sidewalk.x, stop.sidewalk.z);
                Assert.IsTrue(block.Contains(door), "the rider steps onto the block");
                var inner = new Rect(block.xMin + 4.5f, block.yMin + 4.5f, block.width - 9f, block.height - 9f);
                Assert.IsFalse(inner.Contains(door), "and stays on its sidewalk");
                Assert.AreEqual(HeroLayout.SidewalkTop, stop.sidewalk.y, 1e-4f);
            }
        }

        [Test]
        public void Meridian_HeadsWestWithTheCrossStreet_Empire_HeadsSouthOnFifthAvenue()
        {
            var g = Grid();
            Assert.Less(Vector3.Distance(Vector3.left, LimoLayout.Meridian(g).Forward), 1e-4f);
            Assert.Less(Vector3.Distance(Vector3.back, LimoLayout.Empire(g).Forward), 1e-4f);
            Assert.AreEqual(HeroLayout.Center.x, LimoLayout.Meridian(g).sidewalk.x, 0.01f, "the rear door is in front of the Meridian's door");
        }

        [Test]
        public void NearestLane_FollowsTheHeading()
        {
            var n = Net();
            int lane = n.NearestLane(new Vector2(413.9f, 258.7f), Vector2.left, out float d);
            Assert.GreaterOrEqual(lane, 0);
            Assert.AreEqual(Vector2.left, n.segments[lane].direction);
            Assert.AreEqual(SegmentKind.Lane, n.segments[lane].kind);
            Assert.AreEqual(61.1f, d, 0.01f);
            Assert.AreEqual(-1, n.NearestLane(new Vector2(-500f, -900f), Vector2.left, out _));
        }

        [Test]
        public void Routes_RunBothWays_AlongConnectedSegments()
        {
            var g = Grid();
            var n = Net();
            var trips = new[] { (LimoLayout.Meridian(g), LimoLayout.Empire(g)), (LimoLayout.Empire(g), LimoLayout.Meridian(g)) };
            foreach (var (from, to) in trips)
            {
                var r = LimoRoute.Plan(n, from, to);
                Assert.IsNotNull(r);
                for (int i = 1; i < r.segments.Length; i++)
                    CollectionAssert.Contains(n.segments[r.segments[i - 1]].next, r.segments[i]);
                var first = n.segments[r.segments[0]];
                var last = n.segments[r.segments[r.segments.Length - 1]];
                Assert.AreEqual(SegmentKind.Lane, first.kind);
                Assert.AreEqual(SegmentKind.Lane, last.kind);
                Assert.Greater(Vector2.Dot(first.direction, new Vector2(from.Forward.x, from.Forward.z)), 0.99f);
                Assert.Greater(Vector2.Dot(last.direction, new Vector2(to.Forward.x, to.Forward.z)), 0.99f);
                Assert.That(r.startDistance, Is.InRange(LimoLayout.Length, first.length));
                Assert.That(r.stopDistance, Is.InRange(1f, last.length));
                Assert.Less(r.segments.Sum(s => n.segments[s].length), 2000f, "no detours");
            }
        }

        [Test]
        public void Shortest_FromALaneToItself_IsALoop()
        {
            var n = Net();
            var path = RoutePlanner.Shortest(n, 0, 0);
            Assert.AreEqual(0, path[0]);
            Assert.AreEqual(0, path[path.Count - 1]);
            Assert.Greater(path.Count, 2);
        }
    }
}
```

- [ ] **Step 2: Run the tests and confirm they fail to compile** (`LimoLayout`, `LimoRoute` and `RoutePlanner` are
  missing).

- [ ] **Step 3: Add `EmpireStateBlock` to `LandmarkBuilder`.** Add it below `Placements`, and make the Empire State
  entry in `Placements` use it:

```csharp
        /// <summary>The block the Empire State Building stands in: three rows south of the playable grid's original edge.</summary>
        public static Vector2Int EmpireStateBlock(CityGrid grid) => new Vector2Int(grid.HeroBlock.x, -3);
```

```csharp
                InBlock(grid, Landmark.EmpireState, EmpireStateBlock(grid).x, EmpireStateBlock(grid).y, new Vector2(129f, 57f) * 0.8f, 381f, 443f),
```

- [ ] **Step 4: Add `NearestLane` to `RoadNetwork`** (below `RightOf`):

```csharp
        /// <summary>
        /// The straight lane running along <paramref name="heading"/> whose centre line passes closest to <paramref name="p"/>,
        /// and how far along it <paramref name="p"/> lies; -1 when no such lane runs past the point.
        /// </summary>
        public int NearestLane(Vector2 p, Vector2 heading, out float distance)
        {
            int best = -1;
            float bestOffset = float.MaxValue;
            distance = 0f;
            for (int id = 0; id < LaneCount; id++)
            {
                var s = segments[id];
                if (Vector2.Dot(s.direction, heading) < 0.9f) continue;
                var a = s.points[0];
                float along = Vector2.Dot(p - a, s.direction);
                if (along < 0f || along > s.length) continue;
                float offset = Mathf.Abs(Vector2.Dot(p - a, RightOf(s.direction)));
                if (offset < bestOffset)
                {
                    bestOffset = offset;
                    best = id;
                    distance = along;
                }
            }
            return best;
        }
```

- [ ] **Step 5: Create `RoutePlanner.cs`:**

```csharp
using System.Collections.Generic;

namespace NycGame.Life
{
    /// <summary>Shortest drives over a <see cref="RoadNetwork"/> (Dijkstra on segment lengths, following each segment's turns).</summary>
    public static class RoutePlanner
    {
        /// <summary>
        /// Segment ids from lane <paramref name="from"/> to lane <paramref name="to"/>, both included. A drive from a lane to
        /// itself goes once around the block. Null when <paramref name="to"/> cannot be reached.
        /// </summary>
        public static List<int> Shortest(RoadNetwork net, int from, int to)
        {
            int n = net.segments.Count;
            var dist = new float[n];
            var prev = new int[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            var open = new SortedSet<(float d, int id)>();
            foreach (int s in net.segments[from].next)
            {
                dist[s] = net.segments[s].length;
                prev[s] = from;
                open.Add((dist[s], s));
            }
            while (open.Count > 0)
            {
                var (d, id) = open.Min;
                open.Remove(open.Min);
                if (id == to) break;
                foreach (int s in net.segments[id].next)
                {
                    float nd = d + net.segments[s].length;
                    if (nd >= dist[s]) continue;
                    if (dist[s] < float.MaxValue) open.Remove((dist[s], s));
                    dist[s] = nd;
                    prev[s] = id;
                    open.Add((nd, s));
                }
            }
            if (prev[to] < 0) return null;
            var path = new List<int> { to };
            for (int at = prev[to]; at != from; at = prev[at]) path.Add(at);
            path.Add(from);
            path.Reverse();
            return path;
        }
    }
}
```

- [ ] **Step 6: Create `LimoStop.cs`:**

```csharp
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>A curb where the limo waits: its parked pose, and the sidewalk spot beside the rear door where the rider gets in and out.</summary>
    [System.Serializable]
    public struct LimoStop
    {
        public Vector3 position;
        public float yaw;
        public Vector3 sidewalk;
        public float sidewalkYaw;

        public Vector3 Forward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
    }
}
```

- [ ] **Step 7: Create `LimoRoute.cs`:**

```csharp
using NycGame.Life;
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>
    /// A drive between two curb stops: the lane the limo pulls out into, every segment after it, and where it leaves the
    /// last lane to pull in. Distances are front-bumper distances along the first and last lane, as in <see cref="TrafficSim"/>.
    /// </summary>
    public class LimoRoute
    {
        /// <summary>How far down the lane the limo travels while pulling out of (or into) the curb.</summary>
        public const float PullLength = 20f;

        public int[] segments;
        public float startDistance, stopDistance;

        public static LimoRoute Plan(RoadNetwork net, LimoStop from, LimoStop to)
        {
            int start = net.NearestLane(Flat(from.position), Flat(from.Forward), out float s0);
            int end = net.NearestLane(Flat(to.position), Flat(to.Forward), out float s1);
            if (start < 0 || end < 0) return null;
            var path = RoutePlanner.Shortest(net, start, end);
            if (path == null) return null;
            return new LimoRoute
            {
                segments = path.ToArray(),
                startDistance = Mathf.Min(s0 + PullLength, net.segments[start].length - 1f),
                stopDistance = Mathf.Max(s1 - PullLength, 1f),
            };
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
```

- [ ] **Step 8: Create `LimoLayout.cs`** in `Assets/Game/Editor/Limo/`:

```csharp
using NycGame.City;
using NycGame.Limo;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where the limo waits: at the curb in front of the Meridian's door, heading west with the cross-street traffic, and
    /// on Fifth Avenue in front of the Empire State Building, heading south. The rear door opens onto the sidewalk.
    /// </summary>
    public static class LimoLayout
    {
        public const float HalfWidth = 1f;
        public const float Length = 7.6f;
        public const float CurbGap = 0.3f;
        /// <summary>From the car's centre back to the middle of its rear door.</summary>
        public const float RearDoorBack = 1.1f;
        const float StepOut = 1.6f;

        public static LimoStop Meridian(CityGrid grid)
        {
            var block = grid.BlockRect(grid.HeroBlock.x, grid.HeroBlock.y);
            return Stop(new Vector2(HeroLayout.Center.x - RearDoorBack, block.yMin - CurbGap - HalfWidth), Vector2.left);
        }

        public static LimoStop Empire(CityGrid grid)
        {
            var at = LandmarkBuilder.EmpireStateBlock(grid);
            var block = grid.BlockRect(at.x, at.y);
            return Stop(new Vector2(block.xMax + CurbGap + HalfWidth, block.center.y), Vector2.down);
        }

        /// <summary>The two sidewalk spots beside the rear door, kept free of lamps, trees and benches.</summary>
        public static Vector2[] KeepClear(CityGrid grid)
        {
            var a = Meridian(grid).sidewalk;
            var b = Empire(grid).sidewalk;
            return new[] { new Vector2(a.x, a.z), new Vector2(b.x, b.z) };
        }

        static LimoStop Stop(Vector2 center, Vector2 heading)
        {
            var right = new Vector2(heading.y, -heading.x);   // the curb side in right-hand traffic
            var door = center - heading * RearDoorBack + right * (HalfWidth + StepOut);
            return new LimoStop
            {
                position = new Vector3(center.x, 0f, center.y),
                yaw = Yaw(heading),
                sidewalk = new Vector3(door.x, HeroLayout.SidewalkTop, door.y),
                sidewalkYaw = Yaw(right),
            };
        }

        static float Yaw(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
    }
}
```

- [ ] **Step 9: Recompile and run the tests.** Expected: 292 total, all pass. If the Meridian `NearestLane` distance
  isn't 61.1, print the lane's points. The westbound lane between avenues 3 and 2 should run from x 475 to x 355
  at z 251.75.

- [ ] **Step 10: Commit.**

```bash
git add Assets/Game/Editor/City/LandmarkBuilder.cs Assets/Game/Runtime/Life/RoadNetwork.cs Assets/Game/Runtime/Life/RoutePlanner.cs Assets/Game/Runtime/Limo Assets/Game/Editor/Limo Assets/Game/Tests/EditMode/LimoRouteTests.cs
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Limo stops and lane routes between the Meridian and the Empire State Building"
```

  (Include the `.meta` files Unity created for the new folders and scripts. `git status` lists them.)

---

### Task 4: Build the extension into the world

**Files:**
- Modify: `Assets/Game/Editor/City/CityBuilder.cs`
- Modify: `Assets/Game/Editor/City/DecorPlanner.cs`
- Modify: `Assets/Game/Editor/City/SkylineRing.cs`
- Modify: `Assets/Game/Editor/City/LandmarkBuilder.cs`
- Modify: `Assets/Game/Editor/Life/StreetFurnitureBuilder.cs`
- Create: `Assets/Game/Editor/Empire/EmpireStateBuilder.cs`
- Modify: `Assets/Game/Editor/WorldBuilder.cs`
- Modify: `Assets/Game/Settings/CityLayout.asset`
- Test: `Assets/Game/Tests/EditMode/LandmarkTests.cs`, `Assets/Game/Tests/EditMode/DecorPlannerTests.cs`

**Interfaces:**
- Consumes:
  - `CityGrid.Blocks()`, `Contains`, `Bounds`, `MinRow` (Task 1).
  - `LandmarkBuilder.EmpireStateBlock` and `LimoLayout.KeepClear` (Task 3).
- Produces:
  - `LandmarkBuilder.EmpireStateBlockers(LandmarkPlacement) → Bounds[]`.
  - `EmpireStateBuilder.Build(CityGrid grid, Transform root) → GameObject`, the "EmpireState" object with its
    colliders.
  - In the City scene: block objects `Block_{ix}_{iz}` for iz −3..4, and the "EmpireState" object.

- [ ] **Step 1: Write the failing tests.**

  In `LandmarkTests.cs`, replace `OutsideGrid_FarFromMeridian_InsideFarPlane` with:

```csharp
        [Test]
        public void OthersOutsideGrid_AllFarFromMeridian_InsideFarPlane()
        {
            var g = Grid();
            var hero = new Vector2(415f, 310f);
            foreach (var x in LandmarkBuilder.Placements(g))
            {
                var r = new Rect(x.center - x.footprint / 2, x.footprint);
                if (x.kind != Landmark.EmpireState) Assert.IsFalse(r.Overlaps(g.Bounds), $"{x.kind} overlaps the grid");
                Assert.GreaterOrEqual(Vector2.Distance(x.center, hero), 450f, $"{x.kind} too close");
                Assert.Less(Vector2.Distance(x.center, hero), 2900f, $"{x.kind} beyond the far plane");
            }
        }

        [Test]
        public void EmpireState_StandsInItsOwnPlayableBlock()
        {
            var g = Grid();
            var esb = LandmarkBuilder.Placements(g).Find(x => x.kind == Landmark.EmpireState);
            var at = LandmarkBuilder.BlockOf(esb, g);
            Assert.AreEqual(LandmarkBuilder.EmpireStateBlock(g), at);
            Assert.IsTrue(g.Contains(at.x, at.y), "the layout's south rows reach the Empire State block");
            var blockers = LandmarkBuilder.EmpireStateBlockers(esb);
            Assert.AreEqual(2, blockers.Length);
            Assert.AreEqual(0f, blockers[0].min.y, 1e-4f);
            Assert.AreEqual(esb.footprint.x, blockers[0].size.x, 1e-4f);
        }
```

  In `DecorPlannerTests.cs`, make `Grid` and `Input` take the number of south rows, and add a test:

```csharp
        static CityGrid Grid(int southRows = 0) => new CityGrid(5, 5, 130f, 100f, 30f, 20f, southRows);
```

  In `Input`, change the signature to `static DecorInput Input(int seed = 1811, int southRows = 0)` and its first line
  to `var grid = Grid(southRows);`. Leave its block loop over rows 0..BlocksZ as it is. Then add:

```csharp
        [Test]
        public void SouthRows_LeaveTheOriginalBlocksDecorUnchanged()
        {
            var before = DecorPlanner.Plan(Input()).items.Select(i => (i.kind, i.pos, i.yaw)).ToList();
            var after = DecorPlanner.Plan(Input(southRows: 3)).items;
            CollectionAssert.AreEqual(before, after.Where(i => i.pos.y >= 0f).Select(i => (i.kind, i.pos, i.yaw)).ToList());
            Assert.Greater(after.Count(i => i.kind == DecorKind.Tree && i.pos.y < 0f), 100, "the south rows get street trees");
        }
```

  (Check the tree enum member's exact name in `DecorKind` and use it. The existing `Plan_PlacesEveryGroup` test
  counts trees.)

- [ ] **Step 2: Run the tests and confirm they fail.** `EmpireStateBlockers` doesn't exist yet, the asset has no
  south rows, and the decor test finds no south trees.

- [ ] **Step 3: Update `LandmarkBuilder`.** Replace the first part of `Validate`, up to and including the One World
  Trade early return:

```csharp
        static void Validate(LandmarkPlacement p, CityGrid grid)
        {
            var r = FootprintRect(p);
            var b = BlockOf(p, grid);
            if (p.kind == Landmark.EmpireState)
            {
                if (!grid.Contains(b.x, b.y)) Debug.LogError($"Landmark {p.kind} must stand in a playable block (layout southRows >= 3)");
            }
            else if (r.Overlaps(grid.Bounds))
                Debug.LogError($"Landmark {p.kind} overlaps the playable grid");
            float distance = Vector2.Distance(p.center, HeroLayout.Center);
            if (distance < MinDistance || distance >= MaxDistance)
                Debug.LogError($"Landmark {p.kind} is {distance:F0} m from the Meridian (allowed {MinDistance}-{MaxDistance} m)");
            if (p.kind == Landmark.OneWorldTrade) return;

            var block = grid.BlockRect(b.x, b.y);
```

  Keep the rest of the method (the inner-rect fit check) as it is, deleting the old duplicate `var b` and
  `var block` lines. Add below `Validate`:

```csharp
        /// <summary>Solid volumes of the Empire State Building's base and lowest tier, so it can't be walked or seen through.</summary>
        public static Bounds[] EmpireStateBlockers(LandmarkPlacement p)
        {
            var c = new Vector3(p.center.x, 0f, p.center.y);
            float w = p.footprint.x, d = p.footprint.y;
            return new[]
            {
                new Bounds(c + Vector3.up * 12.5f, new Vector3(w, 25f, d)),
                new Bounds(c + Vector3.up * 55f, new Vector3(w * 0.82f + 1.6f, 60f, d * 0.92f + 1.6f)),
            };
        }
```

  Update the class summary's first sentence to: "The famous towers around the playable grid (the Empire State
  Building stands in its own playable block)".

- [ ] **Step 4: Create `EmpireStateBuilder.cs`** in `Assets/Game/Editor/Empire/`:

```csharp
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State Building's playable block. Stage 1 gives the skyline model solid colliders; the close-up exterior
    /// and the lobby come later.
    /// </summary>
    public static class EmpireStateBuilder
    {
        public static GameObject Build(CityGrid grid, Transform root)
        {
            var esb = LandmarkBuilder.Placements(grid).Find(p => p.kind == Landmark.EmpireState);
            var go = new GameObject("EmpireState");
            go.transform.SetParent(root, false);
            go.isStatic = true;
            var colliders = new GameObject("Colliders");
            colliders.transform.SetParent(go.transform, false);
            foreach (var b in LandmarkBuilder.EmpireStateBlockers(esb))
            {
                var box = colliders.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            return go;
        }
    }
}
```

- [ ] **Step 5: Update `CityBuilder`.**
  1. In `Build`, replace the planning loop with:

```csharp
            foreach (var at in grid.Blocks())
            {
                var b = PlanBlock(layout, grid, at.x, at.y, rng);
                foreach (var p in b.plans) p.id = nextId++;
                blocks.Add(b);
            }
```

  2. In `PlanBlock`, reserve the Empire State block. Replace the `lots` line with:

```csharp
            bool landmark = new Vector2Int(ix, iz) == LandmarkBuilder.EmpireStateBlock(grid);
            var lots = hero ? HeroLots(inner) : landmark ? new List<Rect>() : CityGrid.SubdivideBlock(inner, rng, layout.minLotWidth, layout.maxLotWidth);
```

  and change the last line's `StreetPropSpots(rect, rng)` to `StreetPropSpots(rect, rng, LimoLayout.KeepClear(grid))`.

  3. Change `StreetPropSpots`:

```csharp
        static List<(Prop prop, Vector3 pos, float yaw)> StreetPropSpots(Rect rect, System.Random rng, Vector2[] keepClear)
        {
            const float y = HeroLayout.SidewalkTop;
            var spawn = HeroLayout.PlayerSpawn;
            var spots = new List<(Prop prop, Vector3 pos, float yaw)>();

            bool Clear(Vector3 p)
            {
                if (new Vector2(p.x - spawn.x, p.z - spawn.z).magnitude <= 6f) return false;
                foreach (var c in keepClear) if (Vector2.Distance(new Vector2(p.x, p.z), c) <= 5f) return false;
                return true;
            }
```

  (The rest of the method is unchanged. Lamps don't draw from the random stream, so skipping one doesn't move
  anything else.)

  4. In `PickShops`, skip the south rows. Inside `foreach (var b in blocks)`, directly after the
     `foreach (var s in b.props) props.Add(...)` line, add `if (b.iz < 0) continue;`. The south rows' lamps still count
     as obstacles, but their buildings never become shop candidates.

  5. In `CarvePlaza`, skip the south rows: add `if (b.iz < 0) continue;` as the first statement of the outer
  `foreach (var b in blocks)` that builds `candidates`.

  6. In `DecorInputFor`, after the steam-stack and flag obstacles, add:

```csharp
            foreach (var c in LimoLayout.KeepClear(grid)) input.obstacles.Add((c, 3f));
```

  7. Replace `BuildGround`'s centre and collider lines with ones based on `grid.Bounds`:

```csharp
        static void BuildGround(CityGrid grid, Transform root)
        {
            var bounds = grid.Bounds;
            const float extent = 3500f;
            var mm = new MatMesh();
            var c = new Vector3(bounds.center.x, 0f, bounds.center.y);
            mm.Quad(Mat.Asphalt, c + new Vector3(-extent, 0, -extent), c + new Vector3(-extent, 0, extent),
                c + new Vector3(extent, 0, extent), c + new Vector3(extent, 0, -extent), 5f);
            var go = mm.CreateObject("Asphalt", root, $"{MeshFolder}/Asphalt.asset", castShadows: false);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(c.x, -0.5f, c.z);
            box.size = new Vector3(bounds.width + 400f, 1f, bounds.height + 400f);
        }
```

  8. Replace `BuildBoundary`'s walls:

```csharp
        static void BuildBoundary(CityGrid grid, Transform root)
        {
            var b = grid.Bounds;
            var go = new GameObject("Boundary");
            go.transform.SetParent(root, false);
            void Wall(Vector3 center, Vector3 extents)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = center;
                box.size = extents;
            }
            const float h = 80f;
            Wall(new Vector3(b.xMin - 0.5f, h / 2, b.center.y), new Vector3(1f, h, b.height));
            Wall(new Vector3(b.xMax + 0.5f, h / 2, b.center.y), new Vector3(1f, h, b.height));
            Wall(new Vector3(b.center.x, h / 2, b.yMin - 0.5f), new Vector3(b.width, h, 1f));
            Wall(new Vector3(b.center.x, h / 2, b.yMax + 0.5f), new Vector3(b.width, h, 1f));
        }
```

- [ ] **Step 6: Update `DecorPlanner`.**
  1. In `Plan`, replace the block loop with:

```csharp
            foreach (var at in grid.Blocks())
            {
                var rect = grid.BlockRect(at.x, at.y);
                for (int s = 0; s < 4; s++) Trees(ctx, MakeSide(rect, s), rng);
                for (int s = 0; s < 4; s += 2) BikeRacks(ctx, MakeSide(rect, s), rng);
            }
```

  2. In the newsstand placement (around line 257), replace
     `if (b.x < 0 || b.y < 0 || b.x >= grid.BlocksX || b.y >= grid.BlocksZ) continue;`
     with `if (!grid.Contains(b.x, b.y)) continue;`.
  3. In the block search near line 391, replace the double loop with:

```csharp
            foreach (var at in grid.Blocks())
            {
                var r = grid.BlockRect(at.x, at.y);
                if (AllInside(corners, r, 0f)) { block = r; return true; }
            }
```

- [ ] **Step 7: Update `StreetFurnitureBuilder.InsideBlock`:**

```csharp
        static bool InsideBlock(RoadNetwork network, Vector2 p)
        {
            var grid = network.grid;
            foreach (var at in grid.Blocks())
                if (grid.BlockRect(at.x, at.y).Contains(p)) return true;
            return false;
        }
```

- [ ] **Step 8: Update `SkylineRing.Build`'s loop** so the ring wraps the extended grid:

```csharp
            for (int iz = grid.MinRow - Rings; iz < grid.BlocksZ + Rings; iz++)
            for (int ix = -Rings; ix < grid.BlocksX + Rings; ix++)
            {
                if (grid.Contains(ix, iz)) continue;
```

  Then change the `ring` line to:

```csharp
                int ring = Mathf.Max(Mathf.Max(-ix, ix - grid.BlocksX + 1), Mathf.Max(grid.MinRow - iz, iz - grid.BlocksZ + 1));
```

- [ ] **Step 9: Wire `EmpireStateBuilder` into `WorldBuilder.BuildCityScene`,** right after the
  `SkylineRing.Build(...)` line:

```csharp
            EmpireStateBuilder.Build(layout.CreateGrid(), world);
```

- [ ] **Step 10: Turn the extension on.** In `Assets/Game/Settings/CityLayout.asset`, add `  southRows: 3` on its
  own line after `  streetWidth: 20`, with the same two-space indent.

- [ ] **Step 11: Recompile and run the tests.** Expected: 294 total, all pass. `LandmarkTests` now load the asset
  with three south rows.

- [ ] **Step 12: Build World,** then confirm `[NYC] World built` appears in the Editor log with no `Landmark` or
  `[NYC] Only` errors near it.

- [ ] **Step 13: Check the scene.** Write `Builds/agent/south_check.cs`:

```csharp
using UnityEngine;
var blocks = GameObject.Find("Blocks").transform;
int south = 0;
foreach (Transform b in blocks) if (b.name.Contains("_-")) south++;
var esb = GameObject.Find("EmpireState");
float minZ = float.MaxValue;
foreach (var c in GameObject.Find("Boundary").GetComponents<BoxCollider>()) minZ = Mathf.Min(minZ, c.bounds.min.z);
var life = Object.FindAnyObjectByType<NycGame.Life.CityLife>();
int bulbs = new UnityEditor.SerializedObject(life).FindProperty("signalBulbs").arraySize;
var esbBlock = blocks.Find("Block_2_-3");
int esbVerts = esbBlock.Find("Detail").GetComponent<MeshFilter>().sharedMesh.vertexCount;
return $"blocks {blocks.childCount} (south {south}), empire colliders {(esb ? esb.GetComponentsInChildren<BoxCollider>().Length : -1)}, boundary south {minZ:F1}, signal slots {bulbs}, empire block detail verts {esbVerts}";
```

  Run it with `unity command script eval --project-path . --file Builds/agent/south_check.cs`. Expected:
  `blocks 40 (south 15), empire colliders 2, boundary south -361.0, signal slots 54, empire block detail verts 0`.

- [ ] **Step 14: Capture the new streets.** Write `Builds/agent/capture_south.cs`. It is `AgentScripts/capture_play.cs`
  with the views replaced, and it writes into `Temp/Captures`:

```csharp
var views = new (string name, Vector3 pos, Vector3 look)[]
{
    ("south_aerial", new Vector3(415f, 180f, -520f), new Vector3(415f, 0f, -120f)),
    ("south_fifth_ave", new Vector3(495f, 1.8f, -200f), new Vector3(470f, 25f, -300f)),
    ("south_meridian_curb", new Vector3(430f, 1.7f, 250f), new Vector3(413f, 0.8f, 259f)),
};
```

  Run it and look at the three PNGs:
  - `south_aerial` shows ordinary buildings on the three new rows, with the Empire State Building's block empty
    except for its tower.
  - `south_fifth_ave` shows the avenue, its sidewalks, trees and the tower base.
  - `south_meridian_curb` shows a sidewalk at the limo stop with no lamp or tree on it.

- [ ] **Step 15: Restore Editor side effects by name** (see Global Constraints), then commit:

```bash
git add Assets/Game/Editor/City Assets/Game/Editor/Life/StreetFurnitureBuilder.cs Assets/Game/Editor/Empire Assets/Game/Editor/WorldBuilder.cs Assets/Game/Settings/CityLayout.asset Assets/Game/Tests/EditMode/LandmarkTests.cs Assets/Game/Tests/EditMode/DecorPlannerTests.cs
git add Assets/Game/Generated Assets/Scenes
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Three playable block rows south to the Empire State Building"
```

  Before the second `git add`, run `git status` and leave out every side-effect file on the never-commit list.

---

### Task 5: Routed, pinned and held cars in the traffic sim

**Files:**
- Modify: `Assets/Game/Runtime/Life/TrafficSim.cs`
- Modify: `Assets/Game/Runtime/Life/CityLife.cs`
- Test: `Assets/Game/Tests/EditMode/TrafficSimTests.cs`

**Interfaces:**
- Consumes: `LimoRoute.Plan` and `LimoLayout` (Task 3) in the tests.
- Produces:
  - New `Car` fields: `int[] route`, `float stopAt = -1f`, `bool pinned`, `bool hold`.
  - `TrafficSim.SpawnRouted(int[] route, float distance, float length, float stopAt) → Car`.
  - `TrafficSim.HasArrived(Car) → bool`.
  - `CityLife` never despawns pinned cars.

- [ ] **Step 1: Write the failing tests.** Add these to `TrafficSimTests` (add
  `using NycGame.City; using NycGame.EditorTools; using NycGame.Limo;` if missing):

```csharp
        [Test]
        public void RoutedCar_FollowsItsRoute_AndStopsAtItsStop()
        {
            var grid = new CityGrid(5, 5, 130f, 100f, 30f, 20f, 3);
            var net = RoadNetwork.Build(grid, 4.5f);
            var lights = new SignalController(new SignalTiming(), new float[net.IntersectionCount]);
            var traffic = new TrafficSim(net, lights, 7);
            var route = LimoRoute.Plan(net, LimoLayout.Meridian(grid), LimoLayout.Empire(grid));
            var car = traffic.SpawnRouted(route.segments, route.startDistance, LimoLayout.Length, route.stopDistance);
            Assert.IsTrue(car.pinned);

            var visited = new List<int> { car.segment };
            for (int i = 0; i < 6000 && !traffic.HasArrived(car); i++)
            {
                lights.Tick(0.1f);
                traffic.Tick(0.1f);
                if (car.segment != visited[visited.Count - 1]) visited.Add(car.segment);
            }
            Assert.IsTrue(traffic.HasArrived(car), "reached its stop within ten minutes");
            CollectionAssert.AreEqual(route.segments, visited);
            Assert.AreEqual(route.stopDistance, car.distance, 1f);
        }

        [Test]
        public void HeldCar_StaysPut_AndTrafficQueuesBehindIt()
        {
            Setup(new SignalTiming { avenueGreen = 200f });
            var lane = NorthLane();
            var limo = sim.SpawnRouted(new[] { lane }, 60f, 7.6f, 90f);
            limo.hold = true;
            var follower = sim.Spawn(lane, 10f, 0, 4.6f);
            Assert.IsFalse(follower.pinned);
            follower.speed = 8f;
            for (int i = 0; i < 400; i++)
            {
                signals.Tick(0.05f);
                sim.Tick(0.05f);
            }
            Assert.AreEqual(60f, limo.distance, 1e-4f);
            Assert.Less(follower.distance, 60f - 7.6f - TrafficSim.MinGap + 0.5f);
            Assert.Less(follower.speed, 0.3f);
        }
```

  (`Setup`, `NorthLane`, `sim` and `signals` are the existing helpers in this file. If `NorthLane` is static or
  named differently, use it as the other tests do.)

- [ ] **Step 2: Run the tests and confirm they fail to compile.**

- [ ] **Step 3: Add the `Car` fields** after `public object tag;`:

```csharp
        /// <summary>A planned drive (segment ids in order, none repeated); null for ordinary traffic, which turns at random.</summary>
        public int[] route;
        /// <summary>Front-bumper distance along a routed car's last lane where it stops.</summary>
        public float stopAt = -1f;
        /// <summary>Never recycled or cleared as stuck: the player's limo.</summary>
        public bool pinned;
        /// <summary>Holds the car where it is while the limo pulls out of or into the curb; traffic still sees it.</summary>
        public bool hold;
```

- [ ] **Step 4: Implement in `TrafficSim`.**
  1. Add below `Spawn`:

```csharp
        /// <summary>Spawns a pinned car that drives <paramref name="route"/> and stops <paramref name="stopAt"/> along its last lane.</summary>
        public Car SpawnRouted(int[] route, float distance, float length, float stopAt)
        {
            var car = new Car
            {
                id = nextId++,
                model = -1,
                length = length,
                segment = route[0],
                distance = distance,
                route = route,
                stopAt = stopAt,
                pinned = true,
            };
            car.next = Following(car, car.segment);
            car.next2 = car.next >= 0 ? Following(car, car.next) : -1;
            Cars.Add(car);
            Insert(car);
            UpdatePose(car);
            return car;
        }

        /// <summary>True once a routed car stands at its stop.</summary>
        public bool HasArrived(Car car) =>
            car.route != null && car.next < 0 && car.segment == car.route[car.route.Length - 1]
            && car.distance >= car.stopAt - 0.6f && car.speed < StoppedSpeed;
```

  2. Add below `Following(int segment)`:

```csharp
        int Following(Car car, int segment)
        {
            if (car.route == null) return Following(segment);
            int i = System.Array.IndexOf(car.route, segment);
            return i >= 0 && i + 1 < car.route.Length ? car.route[i + 1] : -1;
        }
```

  3. In `SetNext`, change `car.next2 = Following(connector);` to `car.next2 = Following(car, connector);`. In
     `Advance`, change `car.next2 = car.next >= 0 ? Following(car.next) : -1;` to
     `car.next2 = car.next >= 0 ? Following(car, car.next) : -1;`.
  4. At the top of `Plan`, before `var seg = ...`:

```csharp
            if (car.hold)
            {
                car.pendingTravel = 0f;
                car.pendingSpeed = 0f;
                car.pendingBlock = BlockReason.None;
                return;
            }
```

  5. Replace the `else if (seg.kind == SegmentKind.Lane && car.next < 0)` block in `Plan` with:

```csharp
            else if (seg.kind == SegmentKind.Lane && car.next < 0)
            {
                float end = car.stopAt >= 0f ? Mathf.Min(car.stopAt, seg.length) : seg.length;
                obstacles.Add(new Obstacle { gap = end - car.distance, speed = 0f, s0 = 0.4f, timeGap = 1f, margin = 0.8f, reason = BlockReason.Leader });
            }
```

- [ ] **Step 5: Never recycle pinned cars in `CityLife.Recycle`.** Replace the first two car lines:

```csharp
            carScratch.Clear();
            foreach (var car in Traffic.Stuck) if (!car.pinned) carScratch.Add(car);
            foreach (var car in Traffic.Cars)
                if (!car.pinned && carRing.ShouldRecycle(player, car.position)) carScratch.Add(car);
```

- [ ] **Step 6: Recompile and run the tests.** Expected: 296 total, all pass.

- [ ] **Step 7: Commit.**

```bash
git add Assets/Game/Runtime/Life/TrafficSim.cs Assets/Game/Runtime/Life/CityLife.cs Assets/Game/Tests/EditMode/TrafficSimTests.cs
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Traffic sim: routed, pinned and held cars"
```

---

### Task 6: Curb paths and the chase-camera maths

**Files:**
- Create: `Assets/Game/Runtime/Limo/CurbPath.cs`
- Create: `Assets/Game/Runtime/Limo/RideCamera.cs`
- Test: `Assets/Game/Tests/EditMode/LimoMathTests.cs`

**Interfaces:**
- Produces:
  - `NycGame.Limo.CurbPath` readonly struct: constructor `(Vector3 from, Vector3 fromForward, Vector3 to, Vector3 toForward)`,
    `float Length`, `Vector3 At(float t)`, `Vector3 TangentAt(float t)`.
  - `NycGame.Limo.RideCamera` static class: constants `Back = 11f`, `Up = 4.2f`, `LookAhead = 4f`, `LookUp = 1.1f`,
    `FollowRate = 3.5f`; `ChaseEye(Vector3 car, Vector3 forward)`, `ChaseLook(Vector3 car, Vector3 forward)` and
    `Follow(Vector3 current, Vector3 target, float rate, float dt)`, each returning a `Vector3`.

- [ ] **Step 1: Write the failing tests.** Create `LimoMathTests.cs`:

```csharp
using NUnit.Framework;
using NycGame.Limo;
using UnityEngine;

namespace NycGame.Tests
{
    public class LimoMathTests
    {
        [Test]
        public void CurbPath_StartsAndEndsOnItsPoses()
        {
            var to = new Vector3(6f, 0f, 20f);
            var p = new CurbPath(Vector3.zero, Vector3.forward, to, Vector3.forward);
            Assert.Less(Vector3.Distance(p.At(0f), Vector3.zero), 1e-4f);
            Assert.Less(Vector3.Distance(p.At(1f), to), 1e-4f);
            Assert.Greater(Vector3.Dot(p.TangentAt(0f), Vector3.forward), 0.999f);
            Assert.Greater(Vector3.Dot(p.TangentAt(1f), Vector3.forward), 0.999f);
            Assert.GreaterOrEqual(p.Length, to.magnitude);
            Assert.Less(p.Length, 25f);
        }

        [Test]
        public void CurbPath_TurnsSmoothlyIntoACrossingHeading()
        {
            var p = new CurbPath(Vector3.zero, Vector3.forward, new Vector3(10f, 0f, 10f), Vector3.right);
            Assert.Greater(Vector3.Dot(p.TangentAt(1f), Vector3.right), 0.999f);
            Assert.Greater(Vector3.Dot(p.TangentAt(0.5f), new Vector3(1f, 0f, 1f).normalized), 0.9f);
        }

        [Test]
        public void ChaseCamera_SitsBehindAndAboveTheCar_LookingAhead()
        {
            var car = new Vector3(100f, 0f, 50f);
            var forward = new Vector3(0f, 0.2f, -1f);
            var eye = RideCamera.ChaseEye(car, forward);
            Assert.AreEqual(car.x, eye.x, 1e-4f);
            Assert.AreEqual(car.z + RideCamera.Back, eye.z, 1e-4f);
            Assert.AreEqual(RideCamera.Up, eye.y, 1e-4f);
            var look = RideCamera.ChaseLook(car, forward);
            Assert.AreEqual(car.z - RideCamera.LookAhead, look.z, 1e-4f);
            Assert.AreEqual(RideCamera.LookUp, look.y, 1e-4f);
        }

        [Test]
        public void Follow_ClosesHalfTheGap_InLn2OverRate()
        {
            var half = RideCamera.Follow(Vector3.zero, Vector3.right * 10f, 4f, Mathf.Log(2f) / 4f);
            Assert.AreEqual(5f, half.x, 1e-3f);
            Assert.AreEqual(Vector3.right * 10f, RideCamera.Follow(Vector3.zero, Vector3.right * 10f, 4f, 100f));
        }
    }
}
```

- [ ] **Step 2: Run the tests and confirm they fail to compile.**

- [ ] **Step 3: Create `CurbPath.cs`:**

```csharp
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>A cubic Bézier between two car poses on the ground: out of a parking spot into a lane, or back.</summary>
    public readonly struct CurbPath
    {
        readonly Vector3 p0, p1, p2, p3;
        public readonly float Length;

        public CurbPath(Vector3 from, Vector3 fromForward, Vector3 to, Vector3 toForward)
        {
            float reach = Vector3.Distance(from, to) * 0.4f;
            p0 = from;
            p1 = from + fromForward.normalized * reach;
            p2 = to - toForward.normalized * reach;
            p3 = to;
            Length = 0f;
            var previous = from;
            for (int i = 1; i <= 16; i++)
            {
                var q = Bezier(p0, p1, p2, p3, i / 16f);
                Length += Vector3.Distance(previous, q);
                previous = q;
            }
        }

        public Vector3 At(float t) => Bezier(p0, p1, p2, p3, Mathf.Clamp01(t));

        public Vector3 TangentAt(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            var d = 3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (p3 - p2);
            return d.sqrMagnitude > 1e-8f ? d.normalized : (p3 - p0).normalized;
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }
    }
}
```

- [ ] **Step 4: Create `RideCamera.cs`:**

```csharp
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>Where the limo's chase camera sits and looks: behind and above the car, aimed just ahead of its bonnet.</summary>
    public static class RideCamera
    {
        public const float Back = 11f, Up = 4.2f, LookAhead = 4f, LookUp = 1.1f, FollowRate = 3.5f;

        public static Vector3 ChaseEye(Vector3 car, Vector3 forward) => car - Flat(forward) * Back + Vector3.up * Up;

        public static Vector3 ChaseLook(Vector3 car, Vector3 forward) => car + Flat(forward) * LookAhead + Vector3.up * LookUp;

        /// <summary>Exponential smoothing toward <paramref name="target"/>: half the gap closes every ln 2 / <paramref name="rate"/> seconds.</summary>
        public static Vector3 Follow(Vector3 current, Vector3 target, float rate, float dt) =>
            Vector3.Lerp(current, target, 1f - Mathf.Exp(-rate * dt));

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }
    }
}
```

- [ ] **Step 5: Recompile and run the tests.** Expected: 300 total, all pass.

- [ ] **Step 6: Commit.**

```bash
git add Assets/Game/Runtime/Limo Assets/Game/Tests/EditMode/LimoMathTests.cs
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Limo curb paths and chase-camera maths"
```

---

### Task 7: Ride controls (keyboard, gamepad, touch)

**Files:**
- Modify: `Assets/Game/Runtime/Player/GameInput.cs`
- Modify: `Assets/Game/Runtime/UI/TouchControls.cs`
- Test: `Assets/Game/Tests/EditMode/TouchControlsTests.cs`

**Interfaces:**
- Produces:
  - `GameInput.ChangeViewPressed()` and `GameInput.SkipPressed()`, both returning `bool`.
  - `GameInput.TapChangeView()` and `GameInput.TapSkip()`.
  - `GameInput.RideControls` (static bool).
  - Input actions `ChangeView` (C, gamepad north) and `Skip` (Enter, numpad Enter, gamepad east).
  - Touch: while `RideControls` is true, VIEW and SKIP replace JUMP and RUN.

- [ ] **Step 1: Write the failing test.** In `TouchControlsTests`, add `GameInput.RideControls = false;` to
  `Reset()`, then add:

```csharp
        [Test]
        public void RideTaps_CountOnce_PerAction()
        {
            GameInput.TapChangeView();
            Assert.IsTrue(GameInput.ChangeViewPressed());
            Assert.IsFalse(GameInput.ChangeViewPressed());
            GameInput.TapSkip();
            Assert.IsFalse(GameInput.ChangeViewPressed(), "taps are per action");
            Assert.IsTrue(GameInput.SkipPressed());
            Assert.IsFalse(GameInput.SkipPressed());
        }
```

- [ ] **Step 2: Run the tests and confirm they fail to compile.**

- [ ] **Step 3: Implement in `GameInput`.**
  1. Change `static int jumpTap = -10, interactTap = -10, pauseTap = -10;` to
     `static int jumpTap = -10, interactTap = -10, pauseTap = -10, viewTap = -10, skipTap = -10;`.
  2. Below `TapPause`, add:

```csharp
        public static void TapChangeView() => viewTap = Time.frameCount;
        public static void TapSkip() => skipTap = Time.frameCount;

        /// <summary>True during a limo ride: the touch controls swap JUMP and RUN for VIEW and SKIP.</summary>
        public static bool RideControls;
```

  3. Below `PausePressed`, add:

```csharp
        public static bool ChangeViewPressed() => (ChangeView != null && ChangeView.WasPressedThisFrame()) || TakeTap(ref viewTap);
        public static bool SkipPressed() => (Skip != null && Skip.WasPressedThisFrame()) || TakeTap(ref skipTap);
```

  4. Below `public static InputAction Pause { get; private set; }`, add:

```csharp
        public static InputAction ChangeView { get; private set; }
        public static InputAction Skip { get; private set; }
```

  5. In `EnsureEnabled`, before `map.Enable();`, add:

```csharp
            ChangeView = map.AddAction("ChangeView", InputActionType.Button);
            ChangeView.AddBinding("<Keyboard>/c");
            ChangeView.AddBinding("<Gamepad>/buttonNorth");

            Skip = map.AddAction("Skip", InputActionType.Button);
            Skip.AddBinding("<Keyboard>/enter");
            Skip.AddBinding("<Keyboard>/numpadEnter");
            Skip.AddBinding("<Gamepad>/buttonEast");
```

  6. In `ResetStatics`, change the last two lines to:

```csharp
            TouchSprint = ForceTouch = RideControls = false;
            jumpTap = interactTap = pauseTap = viewTap = skipTap = -10;
```

- [ ] **Step 4: Implement in `TouchControls`.**
  1. Add fields below `Image runImage;`:

```csharp
        GameObject[] walkButtons, rideButtons;
        bool showingRide;
```

  2. In `Build`, after the pause button line (`pause.AddComponent<TapButton>()...`), add:

```csharp
            var view = RoundButton("VIEW", new Vector2(1f, 0f), new Vector2(-190f, 190f), 190f);
            view.AddComponent<TapButton>().onTap = GameInput.TapChangeView;
            var skip = RoundButton("SKIP", new Vector2(1f, 0f), new Vector2(-400f, 130f), 150f);
            skip.AddComponent<TapButton>().onTap = GameInput.TapSkip;
            walkButtons = new[] { jump, run };
            rideButtons = new[] { view, skip };
            foreach (var b in rideButtons) b.SetActive(false);
```

  3. In `Update`, before the `portraitHint` line, add:

```csharp
            if (GameInput.RideControls != showingRide)
            {
                showingRide = GameInput.RideControls;
                foreach (var b in walkButtons) b.SetActive(!showingRide);
                foreach (var b in rideButtons) b.SetActive(showingRide);
            }
```

  4. Update the class summary's second sentence to: "JUMP and RUN buttons (VIEW and SKIP during a limo ride) and a
     pause button."

- [ ] **Step 5: Recompile and run the tests.** Expected: 301 total, all pass.

- [ ] **Step 6: Commit.**

```bash
git add Assets/Game/Runtime/Player/GameInput.cs Assets/Game/Runtime/UI/TouchControls.cs Assets/Game/Tests/EditMode/TouchControlsTests.cs
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Ride controls: change view and skip on keyboard, gamepad and touch"
```

---

### Task 8: The limo prefab

**Files:**
- Modify: `Assets/Game/Editor/Life/LifeAssetBuilder.cs` (make the class `partial`, add `LifeAssets.limo`, build it in `BuildAll`)
- Create: `Assets/Game/Editor/Life/LifeAssetBuilder.Limo.cs`

**Interfaces:**
- Consumes:
  - `LimoLayout.HalfWidth`, `Length` and `RearDoorBack` (Task 3).
  - `RocketboxRig.Spawn(avatar, height, controller, parent, groundY, textureSize)`.
  - `PartyGuestBuilder.Folder + "/Anim/Men.controller"`, which `PartyGuestBuilder.BuildAll` builds before
    `BuildCityScene`.
- Produces:
  - `LifeAssetBuilder.LimoPrefabPath` and `LifeAssetBuilder.BuildLimo() → GameObject` (the prefab), plus
    `LifeAssets.limo`.
  - The prefab root "Limo" has a `MeshFilter`, `MeshRenderer` and `BoxCollider` for the body, and these children:
    - "Cabin";
    - "RearDoor" (a trigger `BoxCollider` on the curb side);
    - "Seat";
    - "BackSeatView";
    - "Chauffeur" (a Rocketbox man with an Animator).
  - Local axes: +Z forward, +X the curb side, pivot at the base centre.

- [ ] **Step 1: Make the builder partial.** In `LifeAssetBuilder.cs`:
  1. Change `public static class LifeAssetBuilder` to `public static partial class LifeAssetBuilder`.
  2. Add `public GameObject limo;` to `LifeAssets` below `pigeon`.
  3. In `BuildAll`, after `assets.pigeon = BuildPigeon();`, add `assets.limo = BuildLimo();`.

- [ ] **Step 2: Create `LifeAssetBuilder.Limo.cs`:**

```csharp
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The player's stretch limousine: the black Quaternius sedan lengthened through the middle, with a cabin inside
    /// (leather benches, walnut panels, a brass-topped bar, a smoked glass partition and a light strip along the ceiling),
    /// a rear-door trigger on the curb side, a seat for the rider, a back-seat camera spot and the chauffeur.
    /// </summary>
    public static partial class LifeAssetBuilder
    {
        public const string LimoPrefabPath = Folder + "/Cars/Limo.prefab";
        const float LimoStretch = 3f;

        public static GameObject BuildLimo()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Source}/Vehicles/Sedan_A.glb");
            var inst = Object.Instantiate(src);
            var slots = new List<Material>();
            var mesh = MergeStatic(inst, Matrix4x4.identity, slots);
            Object.DestroyImmediate(inst);

            int head = slots.FindIndex(m => m != null && m.name.Contains("Headlights"));
            if (head >= 0 && SlotCentroid(mesh, head).z < mesh.bounds.center.z) Transform(mesh, Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)));
            Normalize(mesh, new Vector3(LimoLayout.HalfWidth * 2f, float.NaN, LimoLayout.Length - LimoStretch));
            Stretch(mesh, LimoStretch);
            var band = SideWindows(mesh, slots.FindIndex(m => m != null && m.name == "Windows"));
            mesh = SaveMesh(mesh, $"{Folder}/Meshes/Limo.asset");

            var swatches = new Swatch[slots.Count];
            for (int i = 0; i < slots.Count; i++) swatches[i] = CarSwatch(slots[i], CarPaints[0].color);
            var material = SaveMaterial("Limo_Black", swatches);

            var root = new GameObject("Limo");
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = material;
            var body = root.AddComponent<BoxCollider>();
            body.center = mesh.bounds.center;
            body.size = mesh.bounds.size;

            var cabin = BuildCabin(root.transform, band);
            float half = LimoLayout.HalfWidth;

            var door = Child(root.transform, "RearDoor", new Vector3(half + 0.5f, 1f, -LimoLayout.RearDoorBack), Quaternion.identity);
            var trigger = door.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.4f, 2f, 1.6f);

            Child(root.transform, "Seat", new Vector3(0.3f, cabin.floor, cabin.back + 0.5f), Quaternion.identity);
            Child(root.transform, "BackSeatView", new Vector3(-0.2f, Mathf.Lerp(band.y0, band.y1, 0.45f), cabin.back + 0.35f), Quaternion.Euler(4f, 70f, 0f));

            var spot = Child(root.transform, "Chauffeur", new Vector3(half + LimoLayout.CurbGap + 0.6f, HeroLayout.SidewalkTop, -LimoLayout.RearDoorBack + 1.3f), Quaternion.Euler(0f, -110f, 0f));
            var men = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{PartyGuestBuilder.Folder}/Anim/Men.controller");
            RocketboxRig.Spawn("Business_Male_03", 1.80f, men, spot, 0f, 1024);

            return SavePrefab(root, LimoPrefabPath);
        }

        /// <summary>Pushes the front half forward and the back half back by half of <paramref name="by"/> each, so the roof, doors and windows that span the middle grow longer.</summary>
        static void Stretch(Mesh mesh, float by)
        {
            var v = mesh.vertices;
            float mid = mesh.bounds.center.z;
            for (int i = 0; i < v.Length; i++) v[i].z += v[i].z >= mid ? by * 0.5f : -by * 0.5f;
            mesh.vertices = v;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
        }

        struct WindowBand { public float y0, y1, z0, z1, x; }

        /// <summary>Height, length and inner half-width of the side windows (window vertices on the flanks), for the cabin's openings.</summary>
        static WindowBand SideWindows(Mesh mesh, int slot)
        {
            var b = mesh.bounds;
            var w = new WindowBand { y0 = float.MaxValue, y1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue, x = float.MaxValue };
            if (slot >= 0)
            {
                var uv = CellUV(slot);
                var uvs = mesh.uv;
                var verts = mesh.vertices;
                for (int i = 0; i < verts.Length; i++)
                {
                    if ((uvs[i] - uv).sqrMagnitude > 1e-6f) continue;
                    var p = verts[i];
                    if (Mathf.Abs(p.x) < b.extents.x * 0.6f) continue;   // windscreen and rear window centres
                    w.y0 = Mathf.Min(w.y0, p.y);
                    w.y1 = Mathf.Max(w.y1, p.y);
                    w.z0 = Mathf.Min(w.z0, p.z);
                    w.z1 = Mathf.Max(w.z1, p.z);
                    w.x = Mathf.Min(w.x, Mathf.Abs(p.x));
                }
            }
            if (w.y0 > w.y1)
            {
                w.y0 = b.size.y * 0.55f;
                w.y1 = b.size.y * 0.85f;
                w.z0 = b.min.z + b.size.z * 0.3f;
                w.z1 = b.max.z - b.size.z * 0.3f;
                w.x = b.extents.x * 0.8f;
            }
            Debug.Log($"[NYC] Limo side windows y {w.y0:F2}-{w.y1:F2}, z {w.z0:F2}-{w.z1:F2}, inner x {w.x:F2}");
            return w;
        }

        struct Cabin { public float floor, back; }

        /// <summary>
        /// Thin inward boxes lining the passenger compartment. From inside, the body's back faces are culled, so only the
        /// window band between the walnut panels and the headliner shows the street.
        /// </summary>
        static Cabin BuildCabin(Transform root, WindowBand w)
        {
            const float t = 0.03f, floor = 0.32f;
            float side = w.x - 0.06f, back = w.z0 + 0.15f, front = w.z1 - 1.5f;   // the chauffeur's bay stays outside
            float roof = w.y1 + 0.02f, sill = w.y0 - 0.02f;
            var mm = new MatMesh();
            void Panel(Mat m, float x0, float x1, float y0, float y1, float z0, float z1) =>
                mm.BoxMinMax(m, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), 2f);

            Panel(Mat.Black, -side, side, floor - t, floor, back, front);
            Panel(Mat.Black, -side, side, roof, roof + t, back, front);
            for (int s = -1; s <= 1; s += 2)
            {
                float xa = s < 0 ? -side - t : side, xb = xa + t;
                Panel(Mat.WalnutPanel, xa, xb, floor, sill, back, front);
                Panel(Mat.Black, xa, xb, w.y1 - 0.01f, roof, back, front);
                float strip = s < 0 ? -side + 0.02f : side - 0.06f;
                Panel(Mat.LampGlow, strip, strip + 0.04f, roof - 0.03f, roof - 0.005f, back + 0.1f, front - 0.1f);
            }
            Panel(Mat.WalnutPanel, -side, side, floor, roof, back - t, back);
            Panel(Mat.SmokedMirror, -side, side, floor, roof, front, front + t);

            Panel(Mat.Leather, -side + 0.05f, side - 0.05f, floor, floor + 0.42f, back, back + 0.6f);
            Panel(Mat.Leather, -side + 0.05f, side - 0.05f, floor + 0.42f, floor + 0.95f, back, back + 0.18f);
            Panel(Mat.Leather, -side, -side + 0.55f, floor, floor + 0.4f, back + 0.9f, front - 1f);
            Panel(Mat.Leather, -side, -side + 0.15f, floor + 0.4f, sill - 0.02f, back + 0.9f, front - 1f);
            Panel(Mat.WalnutPanel, side - 0.45f, side, floor, floor + 0.7f, front - 1.3f, front - 0.1f);
            Panel(Mat.Brass, side - 0.47f, side, floor + 0.7f, floor + 0.73f, front - 1.32f, front - 0.08f);

            mm.CreateObject("Cabin", root, $"{Folder}/Meshes/LimoCabin.asset", castShadows: false).isStatic = false;
            return new Cabin { floor = floor, back = back };
        }

        static Transform Child(Transform parent, string name, Vector3 local, Quaternion rotation)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetLocalPositionAndRotation(local, rotation);
            return t;
        }
    }
}
```

  Notes for the implementer:
  - `CarPaints[0]` is ("Black", …). `MergeStatic`, `SlotCentroid`, `Transform`, `Normalize`, `CellUV`, `SaveMesh`,
    `SaveMaterial`, `CarSwatch`, `SavePrefab` and `Swatch` are the existing private members of the same partial
    class.
  - Check `RocketboxRig`'s namespace and that `Spawn` parents the rig under the given transform. If it returns the
    `Animator` (as in `PartyGuestBuilder`), ignore the return value.

- [ ] **Step 3: Recompile** and fix any compile errors.

- [ ] **Step 4: Build the prefab and preview it.** Write `Builds/agent/limo_preview.cs`, modelled on
  `char_preview.cs`:
  1. Call `NycGame.EditorTools.LifeAssetBuilder.BuildLimo()`.
  2. Instantiate the result at (0, −500, 0) with its MonoBehaviours disabled.
  3. Render two 1600×900 images with a directional light:
     - `limo_side.png`: the eye at (6, −498.6, −6) relative to the origin, looking at the car's centre.
     - `limo_cabin.png`: a camera at the prefab's "BackSeatView" pose, near clip 0.05.
  4. Return the mesh bounds size and the cabin child's vertex count.

  Expected:
  - The return value is about `(2.0, 1.4–1.6, 7.6)` with more than 0 cabin vertices.
  - `limo_side.png` shows a long black limousine with unbroken stretched doors and windows, and the chauffeur
    standing on its right side.
  - `limo_cabin.png` shows leather and walnut, with the window band open to the sky colour.

  If the cabin pokes through the body or the window band is closed, adjust `SideWindows` or the `side`, `roof` and
  `sill` insets and preview again. Check the `[NYC] Limo side windows` log line.

- [ ] **Step 5: Commit** (the generated limo mesh, materials, textures and prefab under
  `Assets/Game/Generated/Life`, plus their `.meta` files):

```bash
git add Assets/Game/Editor/Life/LifeAssetBuilder.cs Assets/Game/Editor/Life/LifeAssetBuilder.Limo.cs Assets/Game/Generated/Life
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Stretch limo prefab with a cabin and a chauffeur"
```

  Before committing, run `git status` and restore any regenerated animator controllers, which are on the
  never-commit list.

---

### Task 9: The ride: driver, door, camera and scene wiring

**Files:**
- Create: `Assets/Game/Runtime/Limo/LimoDriver.cs`
- Create: `Assets/Game/Runtime/Limo/LimoDoor.cs`
- Create: `Assets/Game/Runtime/Limo/LimoCamera.cs`
- Create: `Assets/Game/Editor/Limo/LimoBuilder.cs`
- Modify: `Assets/Game/Editor/WorldBuilder.cs`

**Interfaces:**
- Consumes everything above:
  - `TrafficSim.SpawnRouted`, `HasArrived`, `Despawn`, `IsFree` and `Car.hold`/`tag`;
  - `LimoRoute.Plan`, `CurbPath` and `RideCamera`;
  - `GameInput.SkipPressed`, `ChangeViewPressed` and `RideControls`;
  - `PlayerController.BeginRide`/`EndRide`/`Teleport`/`Teleported`, `CorgiCompanion.Pet`, `Interactor.Enabled`;
  - `GameUI.Fade` and `ShowMessage`;
  - `LimoLayout` and `LifeAssets.limo`.
- Produces:
  - `LimoDriver` with `State` (a `Phase`: Parked, Boarding, PullingOut, Driving, PullingIn or Alighting),
    `int At`, `string DoorPrompt`, `bool CanBoard` and `void Board()`.
  - `LimoCamera` with `Begin(Transform)`, `End()`, `Toggle()` and `bool BackSeat`.
  - `LimoBuilder.Place(Transform world, CityGrid grid, CityLife life, PlayerController player, GameObject prefab) → LimoDriver`.

- [ ] **Step 1: Create `LimoCamera.cs`:**

```csharp
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>
    /// The ride's camera: a chase view trailing the limo, or the back seat looking out of the curb-side window. It
    /// outranks the player camera while enabled, so the Cinemachine brain hands the view over and back.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class LimoCamera : MonoBehaviour
    {
        [SerializeField] Transform backSeat;

        CinemachineCamera cam;
        Transform car;
        Vector3 eye;
        int mask;

        public bool BackSeat { get; private set; }

        void Awake()
        {
            cam = GetComponent<CinemachineCamera>();
            cam.Priority = 30;
            cam.enabled = false;
            mask = ~LayerMask.GetMask("Player", "Glass", "Ignore Raycast");
        }

        public void Begin(Transform limo)
        {
            car = limo;
            BackSeat = false;
            SetNear();
            eye = RideCamera.ChaseEye(car.position, car.forward);
            Place(0f);
            cam.enabled = true;
        }

        public void End()
        {
            cam.enabled = false;
            car = null;
        }

        public void Toggle()
        {
            BackSeat = !BackSeat;
            SetNear();
            if (!BackSeat && car != null) eye = RideCamera.ChaseEye(car.position, car.forward);
        }

        void SetNear()
        {
            var lens = cam.Lens;
            lens.NearClipPlane = BackSeat ? 0.05f : 0.2f;
            cam.Lens = lens;
        }

        void LateUpdate()
        {
            if (car != null) Place(Time.deltaTime);
        }

        void Place(float dt)
        {
            if (BackSeat && backSeat != null)
            {
                transform.SetPositionAndRotation(backSeat.position, backSeat.rotation);
                return;
            }
            var look = RideCamera.ChaseLook(car.position, car.forward);
            eye = dt > 0f ? RideCamera.Follow(eye, RideCamera.ChaseEye(car.position, car.forward), RideCamera.FollowRate, dt) : eye;
            // Cast from above the roof so the limo's own body never pulls the camera in.
            var from = car.position + Vector3.up * 3f;
            var toEye = eye - from;
            var shown = eye;
            if (Physics.SphereCast(from, 0.3f, toEye.normalized, out var hit, toEye.magnitude, mask, QueryTriggerInteraction.Ignore))
                shown = from + toEye.normalized * Mathf.Max(hit.distance - 0.2f, 1.5f);
            transform.SetPositionAndRotation(shown, Quaternion.LookRotation(look - shown));
        }
    }
}
```

- [ ] **Step 2: Create `LimoDoor.cs`:**

```csharp
using NycGame.Interaction;
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>The limo's rear door on the curb side: boards the ride while the limo waits at a stop.</summary>
    public class LimoDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] LimoDriver driver;

        public string Prompt => driver.DoorPrompt;
        public bool CanInteract => driver != null && driver.CanBoard;
        public void Interact() => driver.Board();
    }
}
```

- [ ] **Step 3: Create `LimoDriver.cs`:**

```csharp
using System.Collections;
using System.Collections.Generic;
using NycGame.Interaction;
using NycGame.Life;
using NycGame.Player;
using NycGame.UI;
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>
    /// The player's chauffeured limousine. It waits at one of two curbs (the Meridian or the Empire State Building). On
    /// boarding the rider and the corgi sit hidden inside. It pulls out into the lane, joins the traffic sim on a planned
    /// route (stopping at red lights and keeping its distance), pulls in at the other curb and lets them out on the sidewalk.
    /// </summary>
    public class LimoDriver : MonoBehaviour
    {
        public enum Phase { Parked, Boarding, PullingOut, Driving, PullingIn, Alighting }

        [SerializeField] CityLife life;
        [SerializeField] PlayerController player;
        [SerializeField] LimoCamera rideCamera;
        [SerializeField] Transform seat;
        [SerializeField] GameObject chauffeur;
        /// <summary>0 = the Meridian, 1 = the Empire State Building.</summary>
        [SerializeField] LimoStop[] stops = new LimoStop[2];
        [SerializeField] float length = 7.6f;

        const float PullSpeedMin = 1.5f, PullSpeedMax = 5f, ArriveSpeed = 0.8f, FadeSeconds = 0.35f;
        /// <summary>Clear lane needed around the pull-out point, so nothing behind is too close to stop.</summary>
        const float MergeClearance = 25f;
        static readonly string[] Prompts = { "Ride to the Empire State Building", "Ride back to the Meridian" };

        public Phase State { get; private set; }
        /// <summary>The stop it waits at, or the one it left.</summary>
        public int At { get; private set; }
        public int Destination => 1 - At;
        public string DoorPrompt => Prompts[At];
        public bool CanBoard => State == Phase.Parked && life != null && life.Traffic != null && player != null && !player.IsRiding;
        public bool Riding => State == Phase.PullingOut || State == Phase.Driving || State == Phase.PullingIn;

        LimoRoute route;
        Car car;
        CurbPath path;
        float pathT;
        bool ownTeleport;
        Interactor interactor;
        readonly List<Renderer> hidden = new List<Renderer>();

        void Start()
        {
            Park(0);
            if (player == null) return;
            player.Teleported += OnPlayerTeleported;
            interactor = player.GetComponentInChildren<Interactor>();
        }

        void OnDestroy()
        {
            if (player != null) player.Teleported -= OnPlayerTeleported;
            GameInput.RideControls = false;
        }

        public void Board()
        {
            if (CanBoard) StartCoroutine(BoardRoutine());
        }

        IEnumerator BoardRoutine()
        {
            State = Phase.Boarding;
            route = LimoRoute.Plan(life.Network, stops[At], stops[Destination]);
            if (route == null)
            {
                State = Phase.Parked;
                GameUI.Instance?.ShowMessage("The limo can't find a way there right now.");
                yield break;
            }
            while (!life.Traffic.IsFree(route.segments[0], route.startDistance, MergeClearance)) yield return null;
            car = life.Traffic.SpawnRouted(route.segments, route.startDistance, length, route.stopDistance);
            car.hold = true;   // claims the gap: traffic behind waits while the limo pulls out

            yield return Fade(1f);
            chauffeur.SetActive(false);
            player.BeginRide(seat);
            player.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Hide(true);
            if (interactor != null) interactor.Enabled = false;
            GameInput.RideControls = true;
            rideCamera.Begin(transform);
            var lane = LanePoint(route.segments[0], route.startDistance - length * 0.5f, out var laneForward);
            path = new CurbPath(transform.position, transform.forward, lane, laneForward);
            pathT = 0f;
            State = Phase.PullingOut;
            yield return Fade(0f);
            GameUI.Instance?.ShowMessage(GameInput.TouchActive
                ? "VIEW changes the camera     SKIP ends the ride"
                : "C  change the view     ENTER  skip the ride", 7f);
        }

        void Update()
        {
            switch (State)
            {
                case Phase.PullingOut:
                    if (Drive(Mathf.Lerp(PullSpeedMin, PullSpeedMax, pathT)))
                    {
                        car.hold = false;
                        car.speed = PullSpeedMax;
                        car.tag = gameObject;   // CityLife now moves the limo with the sim
                        State = Phase.Driving;
                    }
                    break;
                case Phase.Driving:
                    if (life.Traffic.HasArrived(car))
                    {
                        car.hold = true;   // keeps the lane blocked until the limo has mostly left it
                        car.tag = null;
                        var to = stops[Destination];
                        path = new CurbPath(transform.position, transform.forward, to.position, to.Forward);
                        pathT = 0f;
                        State = Phase.PullingIn;
                    }
                    break;
                case Phase.PullingIn:
                    if (car != null && pathT > 0.6f) ReleaseCar();
                    if (Drive(Mathf.Lerp(PullSpeedMax, ArriveSpeed, pathT))) StartCoroutine(AlightRoutine());
                    break;
            }
            if (!Riding) return;
            if (GameInput.ChangeViewPressed()) rideCamera.Toggle();
            if (GameInput.SkipPressed()) StartCoroutine(AlightRoutine());
        }

        /// <summary>Moves along the curb path at <paramref name="speed"/>; true when it reaches the end.</summary>
        bool Drive(float speed)
        {
            pathT = Mathf.Min(1f, pathT + speed * Time.deltaTime / Mathf.Max(path.Length, 0.1f));
            transform.SetPositionAndRotation(path.At(pathT), Quaternion.LookRotation(path.TangentAt(pathT)));
            return pathT >= 1f;
        }

        IEnumerator AlightRoutine()
        {
            State = Phase.Alighting;
            yield return Fade(1f);
            ReleaseCar();
            var to = stops[Destination];
            LetOut(to);
            Park(Destination);
            yield return Fade(0f);
        }

        void LetOut(LimoStop stop)
        {
            GameInput.RideControls = false;
            rideCamera.End();
            if (interactor != null) interactor.Enabled = true;
            Hide(false);
            player.EndRide();
            ownTeleport = true;
            player.Teleport(stop.sidewalk, stop.sidewalkYaw);
            ownTeleport = false;
        }

        void Park(int stop)
        {
            At = stop;
            var s = stops[stop];
            transform.SetPositionAndRotation(s.position, Quaternion.Euler(0f, s.yaw, 0f));
            if (chauffeur != null) chauffeur.SetActive(true);
            State = Phase.Parked;
        }

        void ReleaseCar()
        {
            if (car != null && life != null && life.Traffic != null) life.Traffic.Despawn(car);
            car = null;
        }

        /// <summary>The story moved the rider (the finale): end the ride where he is and send the limo to the curb.</summary>
        void OnPlayerTeleported()
        {
            if (ownTeleport || State == Phase.Parked) return;
            StopAllCoroutines();
            bool left = State != Phase.Boarding;
            ReleaseCar();
            GameInput.RideControls = false;
            rideCamera.End();
            if (interactor != null) interactor.Enabled = true;
            Hide(false);
            if (player.IsRiding) player.EndRide();
            Park(left ? Destination : At);
            StartCoroutine(Fade(0f));
        }

        void Hide(bool hide)
        {
            if (!hide)
            {
                foreach (var r in hidden) if (r != null) r.enabled = true;
                hidden.Clear();
                return;
            }
            hidden.Clear();
            var corgi = player.GetComponent<CorgiCompanion>();
            var roots = new Component[] { player, corgi != null ? corgi.Pet : null };
            foreach (var root in roots)
            {
                if (root == null) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; hidden.Add(r); }
            }
        }

        Vector3 LanePoint(int segment, float distance, out Vector3 forward)
        {
            var p = life.Network.segments[segment].PointAt(distance, out var t);
            forward = new Vector3(t.x, 0f, t.y).normalized;
            return new Vector3(p.x, 0f, p.y);
        }

        IEnumerator Fade(float to)
        {
            if (GameUI.Instance != null) yield return GameUI.Instance.Fade(to, FadeSeconds);
        }
    }
}
```

- [ ] **Step 4: Create `LimoBuilder.cs`** in `Assets/Game/Editor/Limo/`:

```csharp
using NycGame.City;
using NycGame.Life;
using NycGame.Limo;
using NycGame.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Puts the limo at the Meridian's curb and wires its driver, door, ride camera and stops.</summary>
    public static class LimoBuilder
    {
        public static LimoDriver Place(Transform world, CityGrid grid, CityLife life, PlayerController player, GameObject prefab)
        {
            var meridian = LimoLayout.Meridian(grid);
            var limo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, world);
            limo.transform.SetPositionAndRotation(meridian.position, Quaternion.Euler(0f, meridian.yaw, 0f));

            var camGo = new GameObject("LimoCamera");
            var vcam = camGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = 60f;
            vcam.Lens.NearClipPlane = 0.2f;
            vcam.Lens.FarClipPlane = 3000f;
            var rideCamera = camGo.AddComponent<LimoCamera>();
            SerializedTools.Set(rideCamera, "backSeat", limo.transform.Find("BackSeatView"));

            var driver = limo.AddComponent<LimoDriver>();
            SerializedTools.Set(driver, "life", life);
            SerializedTools.Set(driver, "player", player);
            SerializedTools.Set(driver, "rideCamera", rideCamera);
            SerializedTools.Set(driver, "seat", limo.transform.Find("Seat"));
            SerializedTools.Set(driver, "chauffeur", limo.transform.Find("Chauffeur").gameObject);
            SerializedTools.Set(driver, "length", LimoLayout.Length);

            var so = new SerializedObject(driver);
            var stops = so.FindProperty("stops");
            stops.arraySize = 2;
            var all = new[] { meridian, LimoLayout.Empire(grid) };
            for (int i = 0; i < 2; i++)
            {
                var e = stops.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("position").vector3Value = all[i].position;
                e.FindPropertyRelative("yaw").floatValue = all[i].yaw;
                e.FindPropertyRelative("sidewalk").vector3Value = all[i].sidewalk;
                e.FindPropertyRelative("sidewalkYaw").floatValue = all[i].sidewalkYaw;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            SerializedTools.Set(limo.transform.Find("RearDoor").gameObject.AddComponent<LimoDoor>(), "driver", driver);
            return driver;
        }
    }
}
```

- [ ] **Step 5: Wire it into `WorldBuilder.BuildCityScene`.** `BuildCityLife` creates the `CityLife` but doesn't
  return it. Change its signature to `static NycGame.Life.CityLife BuildCityLife(...)` and add `return life;` at the
  end. Then replace the call `BuildCityLife(layout, player.transform, furniture, assets);` with:

```csharp
            var life = BuildCityLife(layout, player.transform, furniture, assets);
            LimoBuilder.Place(world, layout.CreateGrid(), life, player.GetComponent<PlayerController>(), assets.limo);
```

  (Add `using NycGame.Player;` if `PlayerController` isn't already in scope; `CreateCameraRig` already uses it.)

- [ ] **Step 6: Recompile, run the tests** (301 pass), **then Build World** and confirm `[NYC] World built`.

- [ ] **Step 7: Play-mode check: the ride there.**
  1. Write `Builds/agent/limo_board.cs`. It:
     - sets GameUI to Playing with the reflection lines from `AgentScripts/play_1_boot.cs`;
     - finds the `LimoDriver` and reads its private `stops` array through
       `typeof(NycGame.Limo.LimoDriver).GetField("stops", BindingFlags.NonPublic | BindingFlags.Instance)`;
     - teleports the player to `stops[driver.At].sidewalk`;
     - calls `Board()`;
     - returns `driver.State` and `driver.DoorPrompt`.
  2. Write `Builds/agent/limo_state.cs`, which returns:
     - `State`, `At`, the limo position and yaw;
     - `player.IsRiding`, the player position, and the corgi's position and parent name;
     - `Camera.main.transform.position`;
     - the limo car's speed and segment (from `life.Traffic.Cars`, where `car.pinned`).
  3. Start play mode and wait 25 s. Run `limo_board.cs`; expected `Boarding` and "Ride to the Empire State Building".
  4. Wait 3 s and run `limo_state.cs`; expected `PullingOut` or `Driving`, `IsRiding True`, and the corgi parented
     under `Seat`. Capture `Builds/agent/limo_chase.png`; it should show the limo from behind and above, on the
     street.
  5. Run an eval `NycGame.Player.GameInput.TapChangeView(); return "view";`, wait 1 s, and capture
     `Builds/agent/limo_backseat.png`. It should show the cabin with the street passing through the side window.
  6. Toggle the view back.
  7. Poll `limo_state.cs` every 15 s, for up to 3 minutes, until `State Parked, At 1`. Expected:
     - the player at about (478.7, 0.15, −288.9), `IsRiding False`;
     - the corgi within 1.5 m of the player and unparented.
  8. Capture `Builds/agent/limo_arrived.png` with the player camera beside the limo at the Empire State Building.

  If the limo never reaches `Driving`, check `IsFree` (the traffic may never leave a 25 m gap). If it never reaches
  `PullingIn`, check `HasArrived` and the car's `blocked` reason in `limo_state.cs`.

- [ ] **Step 8: Play-mode check: the ride back with Skip.**
  1. Run `limo_board.cs` again; this time the prompt should be "Ride back to the Meridian".
  2. After 5 s run `NycGame.Player.GameInput.TapSkip(); return "skip";`.
  3. Wait 2 s and run `limo_state.cs`. Expected: `Parked, At 0`, the player at about (415, 0.15, 261.3), not riding,
     and the corgi beside him.

- [ ] **Step 9: Play-mode check: at night.**
  1. Run `Builds/agent/night_setup.cs`, then ride again.
  2. Capture `Builds/agent/limo_night.png` in the chase view. The limo should have headlights and tail lights,
     which `CarLights` attaches once the car joins the sim.
  3. Skip back and stop play mode.

- [ ] **Step 10: Check the console** with `unity command console status --project-path . --format json`. Expect no
  new errors or exceptions from `NycGame.Limo` or `TrafficSim`.

- [ ] **Step 11: Restore Editor side effects by name, then commit.**

```bash
git add Assets/Game/Runtime/Limo Assets/Game/Editor/Limo Assets/Game/Editor/WorldBuilder.cs
git add Assets/Scenes/City.unity Assets/Game/Generated
git -c user.name=Anonymous -c user.email=anonymous@example.com commit -m "Chauffeured limo ride between the Meridian and the Empire State Building"
```

  Run `git status` before the second `git add` and leave out every never-commit file.

---

### Task 10: Handoff, web build and publish

**Files:**
- Modify: `HANDOFF.md`
- Modify: `docs/Build/*` (copied from `WebBuild/Build`)

- [ ] **Step 1: Update `HANDOFF.md`.**
  1. Add item 9, "Empire State visit, stage 1: streets and limo", to section 2 and list:
     - the three south rows (`CityLayout.southRows`, `CityGrid.Blocks()` order);
     - the limo (prefab, stops, `LimoDriver` states, ride controls C/Enter and VIEW/SKIP);
     - that the far ring and the manholes reshuffled once;
     - test count and web build sizes.
  2. In "Planned next projects", mark stage 1 done and stage 2 (exterior and lobby) as next.
  3. In section 7, replace the stale resume text with: "resume the Empire State visit at stage 2".

- [ ] **Step 2: Web build.**
  1. Run `unity command build run --project-path . --target WebGL --output-path WebBuild --confirm true`, then poll
     `build status` until it finishes. Don't edit assets meanwhile.
  2. List `WebBuild/Build` file sizes. If `WebBuild.data.unityweb` is over 90 MB, stop and report.

- [ ] **Step 3: Browser check.**
  1. Serve `WebBuild` with `python -m http.server 8765` from inside `WebBuild` (in the background).
  2. Run `python Builds/agent/web_check.py http://localhost:8765/ Builds/agent/web_check.png`.
  3. Expect `errors: 0` and the title screen in the PNG.

- [ ] **Step 4: Publish.**
  1. Run `Copy-Item -Recurse -Force WebBuild/Build/* docs/Build/`. Leave `docs/index.html` and `docs/TemplateData`
     alone.
  2. Restore Editor side effects by name and run `Builds/agent/reimport_urp.cs`.
  3. Commit `HANDOFF.md` and `docs/Build` as Anonymous with the message
     "Publish web build with the Empire State streets and limo".

- [ ] **Step 5: Push.** Ask for approval through the approval card: `git push origin luxury-phase-3:main` with
  `request_smart_mode_approval: true`.

---

## Self-review notes

- **Spec coverage for stage 1:**
  - Streets to the Empire State block: Tasks 1, 2 and 4.
  - Validation that allows the Empire State Building in a playable block: Task 4.
  - The limo at the Meridian curb, with lights (`CarLights` attaches to sim cars): Tasks 8 and 9.
  - The chauffeur: Task 8. He hides when the ride starts and stands at the other curb on arrival: Task 9.
  - The prompt on the rear door: Task 9.
  - Player and corgi get in; the corgi rides with `BeginRide` on the seat: Task 9.
  - The route over the lanes and the traffic rules: Tasks 3 and 5.
  - The chase camera and the back-seat view: Tasks 6 and 9. Skip: Tasks 7 and 9.
  - Arrival, the return ride, and a single limo: Task 9.
- **Edit-mode tests in the spec:**
  - "The extended grid has roads and lanes connecting the Meridian curb to the Empire State curb": Tasks 2, 3 and 5.
  - "The limo route exists and the limo prefab is wired to it": the routes in Task 3; the wiring is checked in play
    mode in Task 9.
- **Deferred to later stages:**
  - The full-size exterior (121 × 57 m), the lobby and its loading trigger: stage 2.
  - The elevators: stage 3.
  - The altitude-aware view: stage 4.
- **Known risk:** `IsFree` with a 25 m clearance may wait a few seconds in heavy traffic. That's acceptable (the
  screen hasn't faded yet), but if the play check shows long waits, cut the clearance to 18 m.
