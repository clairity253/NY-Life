# Empire State Building — Stage 2: Full-Size Exterior and Lobby — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the 80%-scale skyline model with a full-size, walk-up Empire State Building: a close-up limestone-and-steel facade with every window, real setbacks, a decorated street level with the Fifth Avenue entrance, and a separate, streamed lobby scene that the player and the corgi can walk into from the limo stop.

**Architecture:** A pure `EmpireLayout` defines every dimension (tiers, setbacks, entrance, lobby, colliders) and is unit-tested. The tower becomes its own object in the City scene with a three-step `LODGroup`: detailed tiers built by `EmpireFacade`, then the existing skyline massing, then plain masses, all sharing the floodlit crown. `EmpireStreetBuilder` adds the ground storey (shopfronts, portal, revolving doors, marquee, flags) under its own `LODGroup`. The lobby is a new `EmpireLobby` scene built by `EmpireLobbyBuilder` (pieces from `EmpireLobbyPieces`, positions from the pure `EmpireLobbyPlan`). `EmpireLobbyStreamer` loads it additively within 60 m of the doors, unloads it beyond 80 m, and keeps a pair of closed doors with a collider in the doorway while it isn't loaded. A new `Area.EmpireLobby` drives the hall ambience, the footstep echoes, the camera zoom cap and the traffic level.

**Tech Stack:** Unity 6000.6.11f1, URP, WebGL, C#, NUnit edit-mode tests, the `unity` CLI.

**Spec:** `docs/superpowers/specs/2026-12-05-empire-state-visit-design.md` (Stage 2).

---

## Global constraints (apply to every task)

- Commit author is `Anonymous <anonymous@example.com>`. Never put a real name anywhere.
- Never commit Editor side effects. Before every commit, restore by name: URP global settings, `ProjectSettings/*`, `.vsconfig`, `NY-Life.slnx`, `Data/Plugins/*`, the Awning1/2/4, Hair and Tie `.mat` files, `NYC_*.asset`, the TMP fallback font, the City and Lobby probes, `PostProcess.asset` and its meta, the belfast HDRI meta, the regenerated animator controllers and `QualitySettings`. Keep `PenthouseProbe.exr` changes. Never use `git checkout -- .` or a broad clean. Stage files by explicit path.
- Run compound shell commands as separate Shell calls (PowerShell).
- Put eval code in files under `Builds/agent/` (git-ignored); inline `--code` loses quotes.
- Recompile: `unity command script eval --project-path . --file Builds/agent/refresh.cs`, then wait about 40 s.
- Tests: `powershell -NoProfile -File Builds\agent\run_tests.ps1`. 302 pass at the start; every task ends with all tests green.
- Don't edit Unity assets or scripts while a build runs. Run eval scripts one at a time.
- New `Mat` and `Area` enum values are appended at the end (serialized by index).
- Text signs: a TMP sign's +Z points away from the viewer; yaw = atan2(−n.x, −n.z) for a face with outward normal n (east face: −90).
- Quad winding: `MatMesh.Quad(a, b, c, d)` faces the viewer when a is bottom-right, b bottom-left, c top-left, d top-right as seen from the front.
- URP allows at most 4 additional lights per renderer: split interiors into renderers by area.
- Web budget: stop and report if `WebBuild.data.unityweb` passes 90 MB. No file over 100 MB.
- Keep `HANDOFF.md` current.

## Deviations from the spec (flag to the user before executing)

1. The turnstiles, queue stanchions, elevator doors, security desk and aluminium relief are built in code (`EmpireLobbyPieces`) rather than downloaded: no CC0 models of these exist at the triangle budget, and code-built pieces match the existing Art Deco kit.
2. The revolving doors are static; the player walks in through the centre pair of swing doors, which stand open.
3. The 17 m strips between the tower and the cross-street sidewalks become paved plazas with trees and benches (the real building fills its lot; ours is 57 m deep in a 91 m block).
4. The entrance portal is one storey (6.2 m) tall instead of the real three-storey frame, to keep the shopfront rhythm and the marquee at street scale.

## File structure

| File | Responsibility |
|---|---|
| `Assets/Game/Editor/Empire/EmpireLayout.cs` (new) | Every dimension: tiers, setbacks, entrance, lobby, colliders. Pure. |
| `Assets/Game/Editor/Empire/EmpireFacade.cs` (new) | Close-up tier skin: piers, mullions, windows, spandrels, parapet, deck railing. |
| `Assets/Game/Editor/Empire/EmpireStreetBuilder.cs` (new) | Ground storey: shopfronts, portal, door screen, revolving doors, marquee, flags. |
| `Assets/Game/Editor/Empire/EmpireStateBuilder.cs` (rewrite) | Tower LOD, street LOD, colliders, door blocker, plazas, streamer wiring. |
| `Assets/Game/Editor/Empire/EmpireLobbyPlan.cs` (new) | Lobby positions: lights, doors, turnstiles, ropes, desk, solids. Pure. |
| `Assets/Game/Editor/Empire/EmpireLobbyPieces.cs` (new) | Code-built lobby props. |
| `Assets/Game/Editor/Empire/EmpireLobbyBuilder.cs` (new) | Builds the lobby scene contents. |
| `Assets/Game/Runtime/World/EmpireLobbyStreamer.cs` (new) | Additive load/unload with hysteresis; toggles the closed doors. |
| `Assets/Game/Editor/City/LandmarkBuilder.cs` | Full-size placement, public `EmpireTiers`/`EmpireCrown`, blockers removed. |
| `Assets/Game/Editor/City/SkylineRing.cs` | Skips the Empire State (it has its own object now). |
| `Assets/Game/Editor/City/CityBuilder.cs` | Decor doorway at the entrance. |
| `Assets/Game/Editor/Limo/LimoLayout.cs` | Keep-clear spots under the marquee ends. |
| `Assets/Game/Editor/Hero/HeroTowerBuilder.cs` | `WallZ`, `WallX`, `Horizontal` become `internal`. |
| `Assets/Game/Editor/Look/MaterialLibrary.cs`, `ProceduralTextures.cs` | `MarbleRose`, `DecoMural`, `Flag`. |
| `Assets/Game/Editor/WorldBuilder.cs` | Lobby scene, build list, probe bake, streamer wiring. |
| `Assets/Game/Runtime/World/AreaZone.cs` | `Area.EmpireLobby`. |
| `Assets/Game/Runtime/Audio/*`, `Runtime/Player/CameraZoom.cs` | Hall murmur, footstep echoes, zoom cap, traffic level. |
| Tests in `Assets/Game/Tests/EditMode/` | `EmpireLayoutTests`, `EmpireFacadeTests`, `EmpireStreetTests`, `EmpireLobbyTests`, `EmpireLobbyStreamerTests`, `FootstepsEchoTests`, `LandmarkTests` and `MaterialLibraryTests` updates. |

---

## Task 1: Layout and the full-size footprint

**Files:**
- Create: `Assets/Game/Editor/Empire/EmpireLayout.cs`
- Modify: `Assets/Game/Editor/City/LandmarkBuilder.cs`, `Assets/Game/Editor/Empire/EmpireStateBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireLayoutTests.cs` (new), `Assets/Game/Tests/EditMode/LandmarkTests.cs`

- [ ] **Step 1: Write the failing tests**

`Assets/Game/Tests/EditMode/EmpireLayoutTests.cs`:

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireLayoutTests
    {
        static CityLayout Layout() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset");
        static CityGrid Grid() => Layout().CreateGrid();

        [Test]
        public void Footprint_IsFullSize_AndFitsBetweenTheSidewalks()
        {
            var g = Grid();
            var f = EmpireLayout.Footprint(g);
            Assert.AreEqual(121f, f.width, 1e-3f);
            Assert.AreEqual(57f, f.height, 1e-3f);
            var b = LandmarkBuilder.EmpireStateBlock(g);
            var block = g.BlockRect(b.x, b.y);
            float sw = Layout().sidewalkWidth;
            Assert.GreaterOrEqual(f.xMin, block.xMin + sw - 0.01f);
            Assert.LessOrEqual(f.xMax, block.xMax - sw + 0.01f);
            Assert.Greater(f.yMin, block.yMin + sw);
            Assert.Less(f.yMax, block.yMax - sw);
            var p = LandmarkBuilder.Placements(g).Find(x => x.kind == Landmark.EmpireState);
            Assert.AreEqual(f.center, p.center);
            Assert.AreEqual(new Vector2(121f, 57f), p.footprint);
        }

        [Test]
        public void Setbacks_AtTheRealFloors()
        {
            var t = EmpireLayout.Tiers();
            Assert.AreEqual(6, t.Length);
            Assert.AreEqual(HeroLayout.SidewalkTop, t[0].y0, 1e-4f);
            Assert.AreEqual(25f, t[0].y1, 1e-3f);
            Assert.AreEqual(EmpireLayout.DeckY, t[5].y1, 1e-3f);
            for (int i = 1; i < t.Length; i++)
            {
                Assert.AreEqual(t[i - 1].y1, t[i].y0, 1e-4f, $"tier {i} sits on tier {i - 1}");
                Assert.AreEqual(EmpireLayout.FloorY(EmpireLayout.SetbackFloors[i]), t[i].y1, 1e-3f);
                Assert.Less(t[i].width, t[i - 1].width);
                Assert.Less(t[i].depth, t[i - 1].depth);
            }
            Assert.AreEqual(80, t.Skip(1).Sum(x => x.floors), "floors 6 to 85 above the base");
            Assert.AreEqual(EmpireLayout.Roof, EmpireLayout.Crown[EmpireLayout.Crown.Length - 1].top, 1e-3f);
            Assert.IsTrue(EmpireLayout.Floodlit(t[4]) && !EmpireLayout.Floodlit(t[3]), "floodlit from the 72nd floor");
        }

        [Test]
        public void Entrance_IsOnFifthAvenue_ByTheLimoStop()
        {
            var g = Grid();
            var f = EmpireLayout.Footprint(g);
            var e = EmpireLayout.Entrance(g);
            Assert.AreEqual(f.xMax - EmpireLayout.PortalDepth, e.x, 1e-4f);
            Assert.AreEqual(f.center.y, e.z, 1e-4f);
            var stop = LimoLayout.Empire(g).sidewalk;
            Assert.Less(Vector2.Distance(new Vector2(stop.x, stop.z), new Vector2(e.x, e.z)), 6f);
        }

        [Test]
        public void Lobby_SitsInsideTheBase()
        {
            var g = Grid();
            var f = EmpireLayout.Footprint(g);
            var l = EmpireLayout.Lobby(g);
            Assert.IsTrue(f.Contains(l.min) && f.Contains(l.max));
            Assert.Less(EmpireLayout.LobbyTop, EmpireLayout.BaseTop);
            Assert.AreEqual(EmpireLayout.Entrance(g).x, l.xMax, 1e-4f);
        }

        static bool Solid(Bounds[] colliders, Vector3 p) => colliders.Any(b => b.Contains(p));

        [Test]
        public void Colliders_LeaveTheWayIn_Open()
        {
            var g = Grid();
            var c = EmpireLayout.Colliders(g);
            var f = EmpireLayout.Footprint(g);
            var e = EmpireLayout.Entrance(g);
            var l = EmpireLayout.Lobby(g);
            for (float x = f.xMax + 2f; x > l.xMin + 0.5f; x -= 0.25f)
            for (float dz = -1.5f; dz <= 1.5f; dz += 0.5f)
                Assert.IsFalse(Solid(c, new Vector3(x, 1f, e.z + dz)), $"blocked at x {x}, dz {dz}");
            for (float x = l.xMin + 0.5f; x < l.xMax; x += 1f)
            for (float z = l.yMin + 0.5f; z < l.yMax; z += 1f)
                Assert.IsFalse(Solid(c, new Vector3(x, 6f, z)), $"lobby blocked at {x},{z}");
            Assert.IsTrue(EmpireLayout.DoorBlocker(g).Contains(new Vector3(e.x - 0.1f, 1f, e.z)));
        }

        [Test]
        public void Colliders_SealTheBase()
        {
            var g = Grid();
            var c = EmpireLayout.Colliders(g);
            var f = EmpireLayout.Footprint(g);
            var l = EmpireLayout.Lobby(g);
            for (float x = f.xMin + 0.5f; x < f.xMax; x += 2f)
            for (float z = f.yMin + 0.5f; z < f.yMax; z += 2f)
            {
                bool inLobby = l.Contains(new Vector2(x, z));
                bool inPortal = x > l.xMax && Mathf.Abs(z - f.center.y) < EmpireLayout.PortalWidth * 0.5f;
                if (!inLobby && !inPortal) Assert.IsTrue(Solid(c, new Vector3(x, 1f, z)), $"open base at {x},{z}");
                Assert.IsTrue(Solid(c, new Vector3(x, EmpireLayout.LobbyTop + 1f, z)), $"open above at {x},{z}");
            }
            foreach (float z in EmpireLayout.RevolvingDoors(g))
                Assert.IsTrue(Solid(c, new Vector3(EmpireLayout.Entrance(g).x, 1f, z)), "revolving door is solid");
        }
    }
}
```

In `LandmarkTests.EmpireState_StandsInItsOwnPlayableBlock`, delete the four `blockers` lines (lines 60–63) so it ends after the `g.Contains` assert.

- [ ] **Step 2: Run the tests to verify they fail**

Recompile, then run the tests. Expected: compile errors (`EmpireLayout` doesn't exist).

- [ ] **Step 3: Write `EmpireLayout`**

`Assets/Game/Editor/Empire/EmpireLayout.cs`:

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The full-size Empire State Building in its playable block: 121 x 57 m (the real 129 m is cut to the 121 m between
    /// the block's sidewalks), long side on the cross streets, main entrance on Fifth Avenue (east). Setbacks at the 6th,
    /// 25th, 30th, 72nd and 81st floors, the 86th-floor deck at 320 m, roof 381 m, tip 443 m.
    /// </summary>
    public static class EmpireLayout
    {
        public const float Width = 121f, Depth = 57f;
        public const float Roof = 381f, Tip = 443f;
        public const float GroundTop = 7.15f, BaseTop = 25f, DeckY = 320f;
        /// <summary>Storey height from the 6th floor (25 m) to the 86th (320 m).</summary>
        public const float FloorHeight = (DeckY - BaseTop) / 80f;
        /// <summary>How far the limestone piers stand in front of the walls.</summary>
        public const float PierProud = 0.3f;
        /// <summary>The floor each tier ends at; the first is the top of the base and the last is the 86th-floor deck.</summary>
        public static readonly int[] SetbackFloors = { 6, 25, 30, 72, 81, 86 };

        public struct Tier
        {
            public float y0, y1, width, depth;
            public int firstFloor, floors;
            public Rect RectAt(Vector2 center) => new Rect(center.x - width * 0.5f, center.y - depth * 0.5f, width, depth);
        }

        /// <summary>Plan size of each tier as a share of the base (width along X, depth along Z).</summary>
        static readonly Vector2[] Shares =
        {
            new Vector2(1f, 1f), new Vector2(0.87f, 0.9f), new Vector2(0.72f, 0.84f),
            new Vector2(0.56f, 0.79f), new Vector2(0.45f, 0.7f), new Vector2(0.37f, 0.62f),
        };

        /// <summary>Above the deck: the observatory pavilion, then the two tiers up to the roof (shares of the base, top Y).</summary>
        public static readonly (float w, float d, float top)[] Crown = { (0.3f, 0.53f, 327.4f), (0.233f, 0.42f, 360f), (0.175f, 0.33f, Roof) };

        /// <summary>The base (floors 1-5) and the five tiers above it, bottom to top; the last tier's roof is the deck.</summary>
        public static Tier[] Tiers()
        {
            var tiers = new Tier[Shares.Length];
            for (int i = 0; i < tiers.Length; i++)
            {
                int first = i == 0 ? 1 : SetbackFloors[i - 1];
                tiers[i] = new Tier
                {
                    y0 = FloorY(first), y1 = FloorY(SetbackFloors[i]),
                    width = Width * Shares[i].x, depth = Depth * Shares[i].y,
                    firstFloor = first, floors = SetbackFloors[i] - first,
                };
            }
            return tiers;
        }

        /// <summary>Tiers from the 72nd floor up are floodlit at night, like the real building.</summary>
        public static bool Floodlit(Tier t) => t.firstFloor >= 72;

        /// <summary>
        /// World Y of a floor's slab: the tall ground floor (shops and the lobby), floors 2-5 sharing the rest of the base,
        /// then one <see cref="FloorHeight"/> storey each.
        /// </summary>
        public static float FloorY(int floor)
        {
            if (floor <= 1) return HeroLayout.SidewalkTop;
            if (floor < 6) return GroundTop + (floor - 2) * (BaseTop - GroundTop) / 4f;
            return BaseTop + (floor - 6) * FloorHeight;
        }

        public static Vector2 Center(CityGrid grid)
        {
            var b = LandmarkBuilder.EmpireStateBlock(grid);
            return grid.BlockRect(b.x, b.y).center;
        }

        public static Rect Footprint(CityGrid grid)
        {
            var c = Center(grid);
            return new Rect(c.x - Width * 0.5f, c.y - Depth * 0.5f, Width, Depth);
        }

        // ---------- the Fifth Avenue entrance and the lobby ----------

        public const float PortalWidth = 10f, PortalHeight = 6.2f, PortalDepth = 1.5f;
        public const float DoorwayWidth = 4f, DoorHeight = 3.2f, RevolvingDiameter = 2.6f;
        public const float LobbyWidth = 12f, LobbyDepth = 32.5f, LobbyHeight = 12f;
        public const float LobbyTop = HeroLayout.SidewalkTop + LobbyHeight;

        /// <summary>Centre of the doorway at the back of the portal, at sidewalk level.</summary>
        public static Vector3 Entrance(CityGrid grid)
        {
            var f = Footprint(grid);
            return new Vector3(f.xMax - PortalDepth, HeroLayout.SidewalkTop, f.center.y);
        }

        /// <summary>World Z of the two revolving doors either side of the open doorway.</summary>
        public static float[] RevolvingDoors(CityGrid grid)
        {
            float z = Entrance(grid).z, offset = DoorwayWidth * 0.5f + 0.3f + RevolvingDiameter * 0.5f;
            return new[] { z - offset, z + offset };
        }

        /// <summary>The lobby's floor plan: from the doors west along the building's centre line.</summary>
        public static Rect Lobby(CityGrid grid)
        {
            var e = Entrance(grid);
            return new Rect(e.x - LobbyDepth, e.z - LobbyWidth * 0.5f, LobbyDepth, LobbyWidth);
        }

        /// <summary>
        /// Solid volumes: the base and the first tier, leaving the lobby, the portal and its doorway open; the revolving
        /// doors are solid drums. The base's outer faces sit on the piers' fronts.
        /// </summary>
        public static Bounds[] Colliders(CityGrid grid)
        {
            var f = Grow(Footprint(grid), PierProud);
            var l = Lobby(grid);
            var e = Entrance(grid);
            float y0 = HeroLayout.SidewalkTop;
            float p0 = e.z - PortalWidth * 0.5f, p1 = e.z + PortalWidth * 0.5f;
            var list = new List<Bounds>
            {
                MinMax(f.xMin, y0, f.yMin, l.xMin, BaseTop, f.yMax),
                MinMax(l.xMin, y0, f.yMin, f.xMax, BaseTop, l.yMin),
                MinMax(l.xMin, y0, l.yMax, f.xMax, BaseTop, f.yMax),
                MinMax(l.xMin, LobbyTop, l.yMin, e.x, BaseTop, l.yMax),
                MinMax(e.x, y0, l.yMin, f.xMax, BaseTop, p0),
                MinMax(e.x, y0, p1, f.xMax, BaseTop, l.yMax),
                MinMax(e.x, y0 + PortalHeight, p0, f.xMax, BaseTop, p1),
            };
            var drums = RevolvingDoors(grid);
            float r = RevolvingDiameter * 0.5f, half = DoorwayWidth * 0.5f;
            foreach (var (z0, z1) in new[] { (p0, drums[0] - r), (drums[0] + r, e.z - half), (e.z + half, drums[1] - r), (drums[1] + r, p1) })
                list.Add(MinMax(e.x - 0.2f, y0, z0, e.x, y0 + PortalHeight, z1));
            foreach (float z in drums)
                list.Add(MinMax(e.x - r, y0, z - r, e.x + r, y0 + DoorHeight, z + r));
            var tier = Tiers()[1];
            var c = Center(grid);
            list.Add(MinMax(c.x - tier.width * 0.5f - PierProud, BaseTop, c.y - tier.depth * 0.5f - PierProud,
                c.x + tier.width * 0.5f + PierProud, tier.y1, c.y + tier.depth * 0.5f + PierProud));
            return list.ToArray();
        }

        /// <summary>Closes the doorway while the lobby isn't loaded.</summary>
        public static Bounds DoorBlocker(CityGrid grid)
        {
            var e = Entrance(grid);
            return new Bounds(new Vector3(e.x - 0.1f, e.y + DoorHeight * 0.5f, e.z), new Vector3(0.2f, DoorHeight, DoorwayWidth));
        }

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + 2f * by, r.height + 2f * by);

        static Bounds MinMax(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }
    }
}
```

- [ ] **Step 4: Update `LandmarkBuilder`**

1. In `Placements`, replace the Empire State line with:
```csharp
                InBlock(grid, Landmark.EmpireState, EmpireStateBlock(grid).x, EmpireStateBlock(grid).y, new Vector2(EmpireLayout.Width, EmpireLayout.Depth), EmpireLayout.Roof, EmpireLayout.Tip),
```
2. In `Validate`, allow the footprint to touch the sidewalk inset (the Empire State fills the block's width exactly):
```csharp
            const float tolerance = 0.01f;
            if (r.xMin < inner.xMin - tolerance || r.xMax > inner.xMax + tolerance || r.yMin < inner.yMin - tolerance || r.yMax > inner.yMax + tolerance)
```
3. Delete `EmpireStateBlockers`.
4. In `Build`, replace the Empire State case with `case Landmark.EmpireState: EmpireTiers(mm, c, true); EmpireCrown(mm, c); break;`
5. Replace the `EmpireState` method with:

```csharp
        /// <summary>
        /// The Empire State's tiers as masses (the base and the five setbacks of <see cref="EmpireLayout"/>), with proud
        /// piers on the setbacks when <paramref name="piers"/> is set: floodlit ones from the 72nd floor up.
        /// </summary>
        public static void EmpireTiers(MatMesh mm, Vector3 c, bool piers)
        {
            var tiers = EmpireLayout.Tiers();
            for (int i = 0; i < tiers.Length; i++)
            {
                var t = tiers[i];
                mm.Mass(Mat.FarStone, Mat.Roof, Centered(c, t.width, t.depth), t.y0, t.y1, 1f, 4f);
                if (piers && i > 0) Piers(mm, EmpireLayout.Floodlit(t) ? Mat.LimestoneWash : Mat.Limestone, c, t.width, t.depth, t.y0, t.y1 - 0.6f);
            }
        }

        /// <summary>
        /// Lit like the real one: one slim ring at the 86th-floor observatory, softly washed crown tiers with floodlit
        /// piers, the mast brightest, and a red beacon on the antenna. Shared by every level of detail.
        /// </summary>
        public static void EmpireCrown(MatMesh mm, Vector3 c)
        {
            var tiers = EmpireLayout.Tiers();
            var deck = tiers[tiers.Length - 1];
            mm.Mass(Mat.LimestoneWash, Mat.Roof, Centered(c, deck.width + 2f, deck.depth + 2f), EmpireLayout.DeckY - 1.2f, EmpireLayout.DeckY + 0.2f, 1f, 4f);
            float y0 = EmpireLayout.DeckY;
            foreach (var t in EmpireLayout.Crown)
            {
                float tw = EmpireLayout.Width * t.w, td = EmpireLayout.Depth * t.d;
                mm.Mass(Mat.LimestoneFlood, Mat.Roof, Centered(c, tw, td), y0, t.top, 2f, 4f);
                Piers(mm, Mat.LimestoneWash, c, tw, td, y0, t.top - 0.6f);
                y0 = t.top;
            }

            float roof = EmpireLayout.Roof, mastTop = roof + 39f;
            mm[Mat.LimestoneWash].AddCylinder(new Vector3(c.x, roof, c.z), 6f, 24f, 16, 0, 2f);
            mm[Mat.LimestoneFlood].AddCylinder(new Vector3(c.x, roof + 24f, c.z), 4.8f, 7f, 16, 0, 2f);
            mm[Mat.LimestoneWash].AddCylinder(new Vector3(c.x, roof + 31f, c.z), 3.6f, 6f, 16, 0, 2f, mastTop - (roof + 37f));
            mm[Mat.Steel].AddCylinder(new Vector3(c.x, mastTop - 2f, c.z), 0.9f, EmpireLayout.Tip - BeaconSize - (mastTop - 2f), 8, 0, 1f);
            Beacon(mm, new Vector3(c.x, EmpireLayout.Tip - BeaconSize * 0.5f, c.z), 0.37f);
        }
```

Also update the class summary's first line to say the Empire State's silhouettes are public for its own level-of-detail object.

- [ ] **Step 5: Point `EmpireStateBuilder` at the new colliders**

Replace the body of `EmpireStateBuilder.Build` so it no longer uses the deleted blockers:

```csharp
        public static GameObject Build(CityGrid grid, Transform root)
        {
            var go = new GameObject("EmpireState");
            go.transform.SetParent(root, false);
            go.isStatic = true;
            var colliders = new GameObject("Colliders");
            colliders.transform.SetParent(go.transform, false);
            colliders.isStatic = true;
            foreach (var b in EmpireLayout.Colliders(grid))
            {
                var box = colliders.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            return go;
        }
```

- [ ] **Step 6: Run the tests to verify they pass**

Recompile, run the tests. Expected: all pass (302 + 6 new). `MeshesBuild_WithValidNormals` and `EmpireStateCrown_IsFloodlit` still pass through `Build`.

- [ ] **Step 7: Commit**

```
git add Assets/Game/Editor/Empire/EmpireLayout.cs Assets/Game/Editor/Empire/EmpireLayout.cs.meta Assets/Game/Editor/City/LandmarkBuilder.cs Assets/Game/Editor/Empire/EmpireStateBuilder.cs Assets/Game/Tests/EditMode/EmpireLayoutTests.cs Assets/Game/Tests/EditMode/EmpireLayoutTests.cs.meta Assets/Game/Tests/EditMode/LandmarkTests.cs
git commit -m "Full-size Empire State layout with real setbacks, entrance and lobby volumes"
```

---

## Task 2: Lobby materials

**Files:**
- Modify: `Assets/Game/Editor/Look/MaterialLibrary.cs`, `Assets/Game/Editor/Look/ProceduralTextures.cs`
- Test: `Assets/Game/Tests/EditMode/MaterialLibraryTests.cs`

- [ ] **Step 1: Write the failing test**

Append to `MaterialLibraryTests`:

```csharp
        [Test]
        public void EmpireMaterials_HaveTheirRecipes_AndStayWithin512OnTheWeb()
        {
            foreach (var id in new[] { Mat.MarbleRose, Mat.DecoMural, Mat.Flag })
            {
                var m = MaterialLibrary.Get(id);
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name, id.ToString());
                Assert.IsNotNull(m.GetTexture("_BaseMap"), $"{id} has its texture");
                Assert.AreEqual(0f, m.GetColor("_EmissionColor").maxColorComponent, $"{id} doesn't glow");
            }
            Assert.AreEqual(0f, MaterialLibrary.Get(Mat.Flag).GetFloat("_Cull"), "flags show both sides");
            foreach (var name in new[] { "marble_rose", "deco_mural", "flag" })
            {
                var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath($"{ProceduralTextures.Folder}/{name}.png");
                Assert.IsNotNull(importer, name);
                Assert.LessOrEqual(importer.GetPlatformTextureSettings("WebGL").maxTextureSize, 512, name);
            }
        }
```

- [ ] **Step 2: Run to verify it fails** — compile error (`Mat.MarbleRose` missing).

- [ ] **Step 3: Add the enum values, recipes and textures**

Append to the `Mat` enum after `FoliageLight, CofferCeiling,`:
```csharp
        // Empire State lobby and entrance
        MarbleRose, DecoMural, Flag,
```

Add to the recipe switch (next to `Mat.MarbleWhite`):
```csharp
                case Mat.MarbleRose: m = Tiled(ProceduralTextures.Marble("marble_rose", ProceduralTextures.RoseStone, ProceduralTextures.RoseVein, 0.85f, 37), 1.5f, 1.5f); break;
                case Mat.DecoMural: m = AlbedoSmooth(ProceduralTextures.DecoMural(), Color.white, 0.6f); break;
                case Mat.Flag:
                    m = AlbedoSmooth(ProceduralTextures.Flag(), Color.white, 0f);
                    m.SetFloat("_Cull", 0f);
                    break;
```

In `ProceduralTextures`, after the `WhiteStone` line:
```csharp
        public static readonly Color RoseStone = new Color(0.52f, 0.3f, 0.22f), RoseVein = new Color(0.86f, 0.74f, 0.62f);
```

and after `DecoFan()`:

```csharp
        /// <summary>
        /// One panel of the lobby's machine-age ceiling: a gold sun with rays and gear rings on deep blue, a gold border.
        /// Repeats along the hall; alpha is smoothness.
        /// </summary>
        public static Texture2D DecoMural()
        {
            const int s = 512;
            var gold = new Color(0.8f, 0.62f, 0.3f, 0.75f);
            var blue = new Color(0.05f, 0.09f, 0.16f, 0.35f);
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float px = (x + 0.5f) / s * 2f - 1f, py = (y + 0.5f) / s * 2f - 1f;
                float r = Mathf.Sqrt(px * px + py * py), a = Mathf.Atan2(py, px) / Mathf.PI;
                bool sun = r < 0.16f;
                bool rays = Mathf.Repeat(a * 16f, 1f) < 0.22f && r > 0.22f && r < 0.62f;
                bool teeth = Mathf.Abs(r - 0.74f) < 0.035f && Mathf.Repeat(a * 36f, 1f) < 0.5f;
                bool rings = Mathf.Abs(r - 0.19f) < 0.01f || Mathf.Abs(r - 0.68f) < 0.008f || Mathf.Abs(r - 0.8f) < 0.008f;
                float edge = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                bool border = edge < 10 || (edge > 18 && edge < 22);
                float n = (Fbm(px * 3f + 5f, py * 3f) - 0.5f) * 0.05f;
                color[y * s + x] = sun || rays || teeth || rings || border ? gold : blue + new Color(n, n, n, 0f);
            }
            return TextureTools.Save(color, s, s, $"{Folder}/deco_mural.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>The Stars and Stripes, 2:1: thirteen stripes and a blue canton with rows of white stars, hoist on the left.</summary>
        public static Texture2D Flag()
        {
            const int w = 256, h = 128;
            var red = new Color(0.62f, 0.08f, 0.12f, 0.1f);
            var white = new Color(0.92f, 0.92f, 0.9f, 0.1f);
            var blue = new Color(0.1f, 0.14f, 0.34f, 0.1f);
            var color = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int stripe = (h - 1 - y) * 13 / h;
                var c = stripe % 2 == 0 ? red : white;
                bool canton = x < w * 0.4f && y >= h - h * 7 / 13;
                if (canton)
                {
                    float cx = x / (w * 0.4f) * 6f, cy = (y - (h - h * 7 / 13f)) / (h * 7 / 13f) * 5f;
                    float dx = Mathf.Repeat(cx, 1f) - 0.5f, dy = Mathf.Repeat(cy, 1f) - 0.5f;
                    c = dx * dx + dy * dy < 0.045f ? white : blue;
                }
                color[y * w + x] = c;
            }
            return TextureTools.Save(color, w, h, $"{Folder}/flag.png", TextureTools.Kind.Color, 256, 256);
        }
```

- [ ] **Step 4: Run the tests** — all pass.

- [ ] **Step 5: Commit**

```
git add Assets/Game/Editor/Look/MaterialLibrary.cs Assets/Game/Editor/Look/ProceduralTextures.cs Assets/Game/Tests/EditMode/MaterialLibraryTests.cs
git commit -m "Rose marble, Deco ceiling mural and flag materials"
```

(Generated textures and materials live under `Assets/Game/Generated` and are rebuilt by Build World; commit them with Task 8 if that folder is tracked, matching earlier stages.)

---

## Task 3: The close-up tower

**Files:**
- Create: `Assets/Game/Editor/Empire/EmpireFacade.cs`
- Modify: `Assets/Game/Editor/Empire/EmpireStateBuilder.cs`, `Assets/Game/Editor/City/SkylineRing.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireFacadeTests.cs` (new)

- [ ] **Step 1: Write the failing tests**

```csharp
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireFacadeTests
    {
        [Test]
        public void Columns_FillEachFaceExactly()
        {
            foreach (float width in new[] { 121f, 57f, 105.27f, 41.6f, 21.2f })
            {
                var c = EmpireFacade.Layout(width);
                Assert.Greater(c.modules, 0, width.ToString());
                Assert.GreaterOrEqual(c.margin, 0f);
                Assert.Less(c.margin, EmpireFacade.Module);
                Assert.AreEqual(width, c.PierStart(c.modules) + EmpireFacade.Pier + c.margin, 1e-3f);
            }
        }

        [Test]
        public void Windows_SitBetweenPiers_EitherSideOfTheMullion()
        {
            var c = EmpireFacade.Layout(57f);
            for (int m = 0; m < c.modules; m++)
            {
                Assert.AreEqual(c.PierStart(m) + EmpireFacade.Pier, c.WindowStart(m, 0), 1e-4f);
                Assert.AreEqual(c.MullionStart(m) + EmpireFacade.Mullion, c.WindowStart(m, 1), 1e-4f);
                Assert.AreEqual(c.PierStart(m + 1), c.WindowStart(m, 1) + EmpireFacade.Window, 1e-4f);
            }
        }

        [Test]
        public void DetailedTower_HasEveryWindow_WithinTheTriangleBudget()
        {
            int windows = 0, vertices = 0;
            var tiers = EmpireLayout.Tiers();
            for (int i = 0; i < tiers.Length; i++)
            {
                var mm = new MatMesh();
                EmpireFacade.Tier(mm, tiers[i].RectAt(Vector2.zero), tiers[i], i == 0 ? EmpireLayout.GroundTop : tiers[i].y0, Mat.Limestone, i);
                windows += mm[Mat.InteriorWindow].VertexCount / 4;
                foreach (Mat id in System.Enum.GetValues(typeof(Mat))) vertices += mm[id].VertexCount;
            }
            Assert.That(windows, Is.InRange(8000, 14000), "about 6,500 real windows, two per bay here");
            Assert.Less(vertices / 4 * 2, 150000, "triangles");
        }

        [Test]
        public void DeckTier_HasARailing()
        {
            var tiers = EmpireLayout.Tiers();
            var deck = tiers[tiers.Length - 1];
            var mm = new MatMesh();
            EmpireFacade.Tier(mm, deck.RectAt(Vector2.zero), deck, deck.y0, Mat.LimestoneWash, 0);
            Assert.Greater(mm[Mat.Steel].VertexCount, 0);
            var below = new MatMesh();
            EmpireFacade.Tier(below, tiers[2].RectAt(Vector2.zero), tiers[2], tiers[2].y0, Mat.Limestone, 0);
            Assert.AreEqual(0, below[Mat.Steel].VertexCount);
        }
    }
}
```

`MatMesh`'s indexer creates builders lazily; if iterating all `Mat` values adds empty builders that break other code, count only the materials the facade uses (`Limestone`, `LimestoneWash`, `StainlessCrown`, `DarkTrim`, `InteriorWindow`, `Roof`, `Steel`).

- [ ] **Step 2: Run to verify it fails** — compile error.

- [ ] **Step 3: Write `EmpireFacade`**

```csharp
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The close-up skin of an Empire State tier: limestone piers 0.3 m proud every 3.85 m, and between each pair two
    /// window columns split by a stainless-steel mullion. Every storey is a window over a dark aluminium spandrel, so the
    /// facade reads as unbroken vertical stripes like the real one.
    /// </summary>
    public static class EmpireFacade
    {
        public const float Pier = 1.1f, Window = 1.25f, Mullion = 0.25f, Module = Pier + 2f * Window + Mullion;
        public const float MullionProud = 0.12f, Sill = 0.5f, Head = 0.9f;
        const float LitShare = 0.17f, RoomDepth = 3.5f;

        /// <summary>Where the piers and windows go across one face, measured along it.</summary>
        public struct Columns
        {
            public int modules;
            /// <summary>Plain stone at each end of the face.</summary>
            public float margin;
            public float PierStart(int i) => margin + i * Module;
            public float WindowStart(int module, int side) => PierStart(module) + Pier + side * (Window + Mullion);
            public float MullionStart(int module) => PierStart(module) + Pier + Window;
        }

        public static Columns Layout(float width)
        {
            int n = Mathf.Max(0, Mathf.FloorToInt((width - Pier) / Module));
            return new Columns { modules = n, margin = (width - n * Module - Pier) * 0.5f };
        }

        /// <summary>
        /// All four faces of a tier from <paramref name="bottom"/> up (the base starts above its shopfronts), the roof and a
        /// parapet; the tier under the 86th-floor deck also gets the deck's safety fence.
        /// </summary>
        public static void Tier(MatMesh mm, Rect rect, EmpireLayout.Tier t, float bottom, Mat stone, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < 4; i++) Face(mm, BuildingBuilder.GetFace(rect, i), t, bottom, stone, rng);
            float p = EmpireLayout.PierProud;
            var outer = new Rect(rect.xMin - p, rect.yMin - p, rect.width + 2f * p, rect.height + 2f * p);
            mm.Quad(Mat.Roof, new Vector3(outer.xMin, t.y1, outer.yMin), new Vector3(outer.xMin, t.y1, outer.yMax),
                new Vector3(outer.xMax, t.y1, outer.yMax), new Vector3(outer.xMax, t.y1, outer.yMin), 4f);
            Parapet(mm, stone, outer, t.y1);
            int deck = EmpireLayout.SetbackFloors[EmpireLayout.SetbackFloors.Length - 1];
            if (t.firstFloor + t.floors == deck) Railing(mm, outer, t.y1 + ParapetHeight);
        }

        static void Face(MatMesh mm, BuildingBuilder.Face f, EmpireLayout.Tier t, float bottom, Mat stone, System.Random rng)
        {
            var c = Layout(f.width);
            float proud = EmpireLayout.PierProud;
            BuildingBuilder.Band(mm, stone, f, -proud, c.margin, bottom, t.y1, proud);
            BuildingBuilder.Band(mm, stone, f, f.width - c.margin, f.width, bottom, t.y1, proud);
            for (int i = 0; i <= c.modules; i++) BuildingBuilder.Band(mm, stone, f, c.PierStart(i), c.PierStart(i) + Pier, bottom, t.y1, proud);
            for (int m = 0; m < c.modules; m++) BuildingBuilder.Band(mm, Mat.StainlessCrown, f, c.MullionStart(m), c.MullionStart(m) + Mullion, bottom, t.y1, MullionProud);

            for (int floor = Mathf.Max(t.firstFloor, 2); floor < t.firstFloor + t.floors; floor++)
            {
                float a = EmpireLayout.FloorY(floor), b = EmpireLayout.FloorY(floor + 1);
                float w0 = a + Sill, w1 = b - Head;
                for (int m = 0; m < c.modules; m++)
                for (int side = 0; side < 2; side++)
                {
                    float s = c.WindowStart(m, side);
                    BuildingBuilder.Wall(mm, Mat.DarkTrim, f, s, s + Window, a, w0, 0f, 1f);
                    BuildingBuilder.Wall(mm, Mat.DarkTrim, f, s, s + Window, w1, b, 0f, 1f);
                    mm.Quad(Mat.InteriorWindow, f.P(s, w0), f.P(s + Window, w0), f.P(s + Window, w1), f.P(s, w1), Vector2.zero, Vector2.one, Office(rng));
                }
            }
        }

        /// <summary>Window data for the interior shader: an office room (atlas cells 8-11), mostly warm when lit, with a blind.</summary>
        static Vector4 Office(System.Random rng)
        {
            int room = 8 + rng.Next(4);
            float lit = rng.NextDouble() < LitShare ? (rng.NextDouble() < 0.75 ? 1f : 2f) : 0f;
            return new Vector4(room, lit, (float)rng.NextDouble() * 0.7f, RoomDepth);
        }

        const float ParapetHeight = 1.1f;

        static void Parapet(MatMesh mm, Mat stone, Rect r, float y)
        {
            const float t = 0.4f;
            float top = y + ParapetHeight;
            mm.BoxMinMax(stone, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, top, r.yMin + t), 2f);
            mm.BoxMinMax(stone, new Vector3(r.xMin, y, r.yMax - t), new Vector3(r.xMax, top, r.yMax), 2f);
            mm.BoxMinMax(stone, new Vector3(r.xMin, y, r.yMin + t), new Vector3(r.xMin + t, top, r.yMax - t), 2f);
            mm.BoxMinMax(stone, new Vector3(r.xMax - t, y, r.yMin + t), new Vector3(r.xMax, top, r.yMax - t), 2f);
        }

        /// <summary>The deck's safety fence on the parapet: steel posts every 1.5 m with three rails.</summary>
        static void Railing(MatMesh mm, Rect r, float y)
        {
            const float h = 2.2f, inset = 0.2f;
            var g = new Rect(r.xMin + inset, r.yMin + inset, r.width - 2f * inset, r.height - 2f * inset);
            var corners = new[] { new Vector3(g.xMin, y, g.yMin), new Vector3(g.xMax, y, g.yMin), new Vector3(g.xMax, y, g.yMax), new Vector3(g.xMin, y, g.yMax) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % 4];
                float len = Vector3.Distance(a, b);
                int posts = Mathf.CeilToInt(len / 1.5f);
                for (int p = 0; p < posts; p++)
                    mm.Box(Mat.Steel, Vector3.Lerp(a, b, p / (float)posts) + Vector3.up * (h * 0.5f), new Vector3(0.08f, h, 0.08f), 1f);
                var along = (b - a) / len;
                foreach (float ry in new[] { 0.5f, 1.3f, h })
                    mm[Mat.Steel].AddOrientedBox((a + b) * 0.5f + Vector3.up * ry, along, Vector3.up, Vector3.Cross(along, Vector3.up), new Vector3(len, 0.05f, 0.05f), 0, 1f);
            }
        }
    }
}
```

- [ ] **Step 4: Build the tower with its levels of detail**

Rewrite `EmpireStateBuilder.cs`:

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State Building in its playable block: the close-up tower (every window, pier and mullion) for near
    /// views, the skyline massing with piers for the middle distance and plain masses far away, all sharing the floodlit
    /// crown and mast; solid colliders around the lobby.
    /// </summary>
    public static class EmpireStateBuilder
    {
        public const string MeshFolder = MaterialLibrary.GeneratedRoot + "/Meshes/Empire";
        /// <summary>LOD switches as a share of screen height (the tower is 443 m tall, so the detail shows within ~750 m).</summary>
        public const float LodDetail = 0.45f, LodMid = 0.1f;

        public static GameObject Build(CityGrid grid, Transform root)
        {
            var go = new GameObject("EmpireState");
            go.transform.SetParent(root, false);
            go.isStatic = true;
            BuildTower(grid, go.transform);
            var colliders = new GameObject("Colliders");
            colliders.transform.SetParent(go.transform, false);
            colliders.isStatic = true;
            foreach (var b in EmpireLayout.Colliders(grid))
            {
                var box = colliders.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            return go;
        }

        static void BuildTower(CityGrid grid, Transform parent)
        {
            var tower = new GameObject("Tower");
            tower.transform.SetParent(parent, false);
            tower.isStatic = true;
            var c2 = EmpireLayout.Center(grid);
            var c = new Vector3(c2.x, 0f, c2.y);

            var detail = new List<Renderer>();
            var tiers = EmpireLayout.Tiers();
            for (int i = 0; i < tiers.Length; i++)
            {
                var t = tiers[i];
                var mm = new MatMesh();
                EmpireFacade.Tier(mm, t.RectAt(c2), t, i == 0 ? EmpireLayout.GroundTop : t.y0, EmpireLayout.Floodlit(t) ? Mat.LimestoneWash : Mat.Limestone, 1811 + i);
                detail.Add(mm.CreateObject($"Tier_{i}", tower.transform, $"{MeshFolder}/Tier_{i}.asset").GetComponent<Renderer>());
            }
            var crown = Part(tower.transform, "Crown", mm => LandmarkBuilder.EmpireCrown(mm, c));
            var mid = Part(tower.transform, "Mid", mm => LandmarkBuilder.EmpireTiers(mm, c, true));
            var far = Part(tower.transform, "Far", mm => LandmarkBuilder.EmpireTiers(mm, c, false));
            detail.Add(crown);

            var lod = tower.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(LodDetail, detail.ToArray()),
                new LOD(LodMid, new[] { mid, crown }),
                new LOD(0f, new[] { far, crown }),
            });
            lod.RecalculateBounds();
        }

        static Renderer Part(Transform parent, string name, System.Action<MatMesh> build)
        {
            var mm = new MatMesh();
            build(mm);
            return mm.CreateObject(name, parent, $"{MeshFolder}/{name}.asset").GetComponent<Renderer>();
        }
    }
}
```

- [ ] **Step 5: Take the Empire State out of the skyline mesh**

In `SkylineRing.Build`, change the landmark loop body so the Empire State is still recorded but not meshed:

```csharp
                if (p.kind != Landmark.OneWorldTrade) landmarkBlocks.Add(LandmarkBuilder.BlockOf(p, grid));
                if (p.kind != Landmark.EmpireState) LandmarkBuilder.Build(p, landmarkMesh);
```

- [ ] **Step 6: Run the tests** — all pass.

- [ ] **Step 7: Commit**

```
git add Assets/Game/Editor/Empire/EmpireFacade.cs Assets/Game/Editor/Empire/EmpireFacade.cs.meta Assets/Game/Editor/Empire/EmpireStateBuilder.cs Assets/Game/Editor/City/SkylineRing.cs Assets/Game/Tests/EditMode/EmpireFacadeTests.cs Assets/Game/Tests/EditMode/EmpireFacadeTests.cs.meta
git commit -m "Close-up Empire State tower with every window, in three levels of detail"
```

---

## Task 4: Street level and the way in

**Files:**
- Create: `Assets/Game/Editor/Empire/EmpireStreetBuilder.cs`
- Modify: `Assets/Game/Editor/Empire/EmpireStateBuilder.cs`, `Assets/Game/Editor/WorldBuilder.cs`, `Assets/Game/Editor/City/CityBuilder.cs`, `Assets/Game/Editor/Limo/LimoLayout.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireStreetTests.cs` (new)

- [ ] **Step 1: Write the failing tests**

```csharp
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireStreetTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void StreetLevel_HasShops_ThePortal_AndFlags()
        {
            var parent = new GameObject("test");
            try
            {
                var mm = new MatMesh();
                EmpireStreetBuilder.Build(mm, Grid(), parent.transform);
                Assert.Greater(mm[Mat.InteriorWindow].VertexCount / 4, 40, "shopfronts all round");
                Assert.Greater(mm[Mat.ClearGlass].VertexCount, 0, "revolving doors");
                Assert.Greater(mm[Mat.Flag].VertexCount, 0, "flags");
                Assert.Greater(mm[Mat.Gold].VertexCount, 0, "portal soffit");
                Assert.AreEqual(2, parent.GetComponentsInChildren<TMPro.TextMeshPro>().Length, "marquee and address");
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void TheMarqueeEnds_AreKeptClearOfStreetFurniture()
        {
            var g = Grid();
            var f = EmpireLayout.Footprint(g);
            var keep = LimoLayout.KeepClear(g);
            foreach (float dz in new[] { -5.5f, 5.5f })
            {
                var corner = new Vector2(f.xMax + 2.8f, f.center.y + dz);
                float nearest = float.MaxValue;
                foreach (var k in keep) nearest = Mathf.Min(nearest, Vector2.Distance(k, corner));
                Assert.Less(nearest, 2f, $"marquee end at {dz}");
            }
        }
    }
}
```

- [ ] **Step 2: Run to verify it fails** — compile error.

- [ ] **Step 3: Write `EmpireStreetBuilder`**

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;
using static NycGame.EditorTools.BuildingBuilder;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State Building's street level: bronze shopfronts between the limestone piers on every side, and on
    /// Fifth Avenue the entrance portal (polished black granite, a gold soffit, the door screen with two revolving doors
    /// and a pair of open swing doors), the steel marquee with the name in brass, flagpoles and lanterns.
    /// </summary>
    public static class EmpireStreetBuilder
    {
        const float Y0 = HeroLayout.SidewalkTop;
        const float Riser = 0.85f, ShopHead = 4.6f, SignTop = 5.6f;
        const float MarqueeOut = 2.8f, MarqueeHalf = 5.5f;

        public static void Build(MatMesh mm, CityGrid grid, Transform parent)
        {
            var rect = EmpireLayout.Footprint(grid);
            var rng = new System.Random(1931);
            for (int i = 0; i < 4; i++)
            {
                var f = GetFace(rect, i);
                Vector2? portal = i == 1
                    ? new Vector2(f.width * 0.5f - EmpireLayout.PortalWidth * 0.5f, f.width * 0.5f + EmpireLayout.PortalWidth * 0.5f)
                    : (Vector2?)null;
                GroundStorey(mm, f, portal, rng);
                if (portal.HasValue) Entrance(mm, f, portal.Value, parent);
            }
        }

        /// <summary>Piers on the tower's grid (every other one), with a shopfront in each two-module bay.</summary>
        static void GroundStorey(MatMesh mm, Face f, Vector2? portal, System.Random rng)
        {
            float top = EmpireLayout.GroundTop, proud = EmpireLayout.PierProud;
            var c = EmpireFacade.Layout(f.width);
            Band(mm, Mat.Limestone, f, -proud, c.margin, Y0, top, proud);
            Band(mm, Mat.Limestone, f, f.width - c.margin, f.width, Y0, top, proud);
            var piers = new List<int>();
            for (int m = 0; m < c.modules; m += 2) piers.Add(m);
            if (piers[piers.Count - 1] != c.modules) piers.Add(c.modules);
            for (int k = 0; k < piers.Count; k++)
            {
                float s = c.PierStart(piers[k]);
                bool inPortal = portal.HasValue && Overlaps(s - proud, s + EmpireFacade.Pier + proud, portal.Value);
                Band(mm, Mat.Limestone, f, s, s + EmpireFacade.Pier, inPortal ? Y0 + EmpireLayout.PortalHeight : Y0, top, proud);
                if (!inPortal) Band(mm, Mat.MarbleBlack, f, s - 0.04f, s + EmpireFacade.Pier + 0.04f, Y0, Y0 + Riser, proud + 0.04f);
                if (k + 1 == piers.Count) break;
                float s0 = s + EmpireFacade.Pier, s1 = c.PierStart(piers[k + 1]);
                if (portal.HasValue && Overlaps(s0, s1, portal.Value)) PortalBay(mm, f, s0, s1, portal.Value);
                else Shopfront(mm, f, s0, s1, rng);
            }
        }

        static bool Overlaps(float a, float b, Vector2 span) => b > span.x && a < span.y;

        /// <summary>Plain stone around the portal opening within one bay.</summary>
        static void PortalBay(MatMesh mm, Face f, float s0, float s1, Vector2 portal)
        {
            float top = EmpireLayout.GroundTop, lintel = Y0 + EmpireLayout.PortalHeight;
            Wall(mm, Mat.Limestone, f, s0, Mathf.Min(s1, portal.x), Y0, top, 0f, 2f);
            Wall(mm, Mat.Limestone, f, Mathf.Max(s0, portal.y), s1, Y0, top, 0f, 2f);
            Wall(mm, Mat.Limestone, f, Mathf.Max(s0, portal.x), Mathf.Min(s1, portal.y), lintel, top, 0f, 2f);
        }

        /// <summary>A bronze shopfront: granite stall riser, a lit display window, a lit sign trough, stone above.</summary>
        static void Shopfront(MatMesh mm, Face f, float s0, float s1, System.Random rng)
        {
            const float bar = 0.09f, frameProud = 0.06f;
            Wall(mm, Mat.MarbleBlack, f, s0, s1, Y0, Y0 + Riser, 0f, 1.2f);
            var shop = new Vector4(12 + rng.Next(4), 1f, (float)rng.NextDouble() * 0.3f, 6f);
            mm.Quad(Mat.InteriorWindow, f.P(s0, Y0 + Riser), f.P(s1, Y0 + Riser), f.P(s1, Y0 + ShopHead), f.P(s0, Y0 + ShopHead), Vector2.zero, Vector2.one, shop);
            Band(mm, Mat.Bronze, f, s0, s0 + bar, Y0 + Riser, Y0 + ShopHead, frameProud);
            Band(mm, Mat.Bronze, f, s1 - bar, s1, Y0 + Riser, Y0 + ShopHead, frameProud);
            Band(mm, Mat.Bronze, f, s0, s1, Y0 + Riser, Y0 + Riser + bar, frameProud);
            Band(mm, Mat.Bronze, f, s0, s1, Y0 + 3.6f, Y0 + 3.6f + bar, frameProud);
            float mid = (s0 + s1) * 0.5f;
            if (s1 - s0 > 4f) Band(mm, Mat.Bronze, f, mid - bar * 0.5f, mid + bar * 0.5f, Y0 + Riser, Y0 + ShopHead, frameProud);
            Wall(mm, Mat.Bronze, f, s0, s1, Y0 + ShopHead, Y0 + SignTop, 0f, 1f);
            Band(mm, Mat.WarmLight, f, s0 + 0.3f, s1 - 0.3f, Y0 + ShopHead + 0.12f, Y0 + ShopHead + 0.24f, 0.1f);
            Wall(mm, Mat.Limestone, f, s0, s1, Y0 + SignTop, EmpireLayout.GroundTop, 0f, 2f);
        }

        static void Entrance(MatMesh mm, Face f, Vector2 portal, Transform parent)
        {
            float p0 = portal.x, p1 = portal.y, c = (p0 + p1) * 0.5f, d = EmpireLayout.PortalDepth;
            float lintel = Y0 + EmpireLayout.PortalHeight, doorTop = Y0 + EmpireLayout.DoorHeight, proud = EmpireLayout.PierProud;

            // Polished black granite reveals and a gold soffit with three lanterns.
            mm.Quad(Mat.MarbleBlack, f.P(p0, Y0, 0f), f.P(p0, Y0, d), f.P(p0, lintel, d), f.P(p0, lintel, 0f), 1.2f);
            mm.Quad(Mat.MarbleBlack, f.P(p1, Y0, d), f.P(p1, Y0, 0f), f.P(p1, lintel, 0f), f.P(p1, lintel, d), 1.2f);
            mm.Quad(Mat.Gold, f.P(p1, lintel, 0f), f.P(p0, lintel, 0f), f.P(p0, lintel, d), f.P(p1, lintel, d), 1f);
            foreach (float s in new[] { c - 3.5f, c, c + 3.5f })
                mm.Box(Mat.LanternGlow, f.P(s, lintel - 0.04f, d * 0.5f), new Vector3(0.45f, 0.08f, 0.45f), 1f);

            // The door screen at the back: bronze between the openings (solid, seen from the lobby too), a smoked transom.
            float half = EmpireLayout.DoorwayWidth * 0.5f, r = EmpireLayout.RevolvingDiameter * 0.5f, drum = half + 0.3f + r;
            float[] edges = { p0, c - drum - r, c - drum + r, c - half, c + half, c + drum - r, c + drum + r, p1 };
            for (int i = 0; i < edges.Length; i += 2) Bar(mm, Mat.Bronze, f, edges[i], edges[i + 1], Y0, doorTop, d + 0.2f, 0.2f);
            Wall(mm, Mat.SmokedMirror, f, p0, p1, doorTop, lintel, d, 1f);
            Bar(mm, Mat.Bronze, f, p0, p1, doorTop - 0.1f, doorTop + 0.1f, d, 0.12f);
            for (float s = p0 + 1.25f; s < p1 - 0.5f; s += 1.25f) Bar(mm, Mat.Bronze, f, s - 0.04f, s + 0.04f, doorTop, lintel, d, 0.08f);

            // Revolving doors: glass drums under bronze canopies, with glazed wings.
            foreach (float s in new[] { c - drum, c + drum })
            {
                var centre = f.P(s, Y0, d);
                mm[Mat.ClearGlass].AddCylinder(centre, r, EmpireLayout.DoorHeight, 18, 0, 1f);
                mm[Mat.Bronze].AddCylinder(centre + Vector3.up * EmpireLayout.DoorHeight, r + 0.06f, 0.32f, 18, 0, 1f, 0.02f);
                mm[Mat.Bronze].AddCylinder(centre, 0.07f, EmpireLayout.DoorHeight, 8, 0, 1f);
                for (int w = 0; w < 2; w++)
                {
                    var along = Quaternion.Euler(0f, 45f + 90f * w, 0f) * f.r;
                    mm[Mat.Bronze].AddOrientedBox(centre + Vector3.up * (EmpireLayout.DoorHeight * 0.5f), along, Vector3.up, Vector3.Cross(along, Vector3.up),
                        new Vector3(2f * r - 0.1f, EmpireLayout.DoorHeight - 0.15f, 0.05f), 0, 1f);
                }
            }

            // The swing doors stand open against the doorway's sides.
            foreach (float s in new[] { c - half + 0.04f, c + half - 0.04f })
                Bar(mm, Mat.Bronze, f, s - 0.03f, s + 0.03f, Y0, doorTop - 0.12f, d, 1f);

            // The marquee: polished steel, lit underneath, with the name along its front.
            Bar(mm, Mat.StainlessCrown, f, c - MarqueeHalf, c + MarqueeHalf, lintel - 0.45f, lintel, 0f, MarqueeOut);
            for (float s = c - MarqueeHalf + 0.8f; s < c + MarqueeHalf; s += 1.6f)
                mm.Box(Mat.LanternGlow, f.P(s, lintel - 0.47f, -1.6f), new Vector3(0.35f, 0.05f, 0.35f), 1f);
            float yaw = Mathf.Atan2(-f.n.x, -f.n.z) * Mathf.Rad2Deg;
            HeroTowerBuilder.Sign(parent, "EMPIRE STATE BUILDING", f.P(c, lintel - 0.22f, -MarqueeOut - 0.02f), yaw, 0.3f, 2f * MarqueeHalf);
            HeroTowerBuilder.Sign(parent, "350 FIFTH AVENUE", f.P(c, lintel + 0.4f, -proud - 0.02f), yaw, 0.28f, EmpireLayout.PortalWidth);

            // Three flags on raked poles above the marquee, and a lantern either side of the portal.
            var rake = (f.n * 0.82f + Vector3.up * 0.57f).normalized;
            foreach (float s in new[] { c - 3.2f, c, c + 3.2f })
            {
                var foot = f.P(s, Y0 + 9.2f, -proud);
                mm[Mat.Steel].AddOrientedBox(foot + rake * 2.3f, rake, f.r, Vector3.Cross(rake, f.r), new Vector3(4.6f, 0.08f, 0.08f), 0, 1f);
                mm.Box(Mat.Gold, foot + rake * 4.65f, Vector3.one * 0.16f, 1f);
                Vector3 a = foot + rake * 1.9f, b = foot + rake * 4.4f;
                mm.Quad(Mat.Flag, a, b, b + Vector3.down * 1.4f, a + Vector3.down * 1.4f, new Vector2(0f, 1f), new Vector2(1f, 0f));
            }
            StreetPieces.Sconce(mm, f.P(p0 - 0.7f, Y0 + 3.4f, -proud), yaw + 180f);
            StreetPieces.Sconce(mm, f.P(p1 + 0.7f, Y0 + 3.4f, -proud), yaw + 180f);
        }

        /// <summary>A box behind the face plane at <paramref name="depth"/>, standing <paramref name="thick"/> towards the street.</summary>
        static void Bar(MatMesh mm, Mat mat, Face f, float s0, float s1, float y0, float y1, float depth, float thick)
        {
            float len = s1 - s0;
            var size = new Vector3(Mathf.Abs(f.r.x) * len + Mathf.Abs(f.n.x) * thick, y1 - y0, Mathf.Abs(f.r.z) * len + Mathf.Abs(f.n.z) * thick);
            mm.Box(mat, f.P((s0 + s1) * 0.5f, (y0 + y1) * 0.5f, depth - thick * 0.5f), size, 1f);
        }
    }
}
```

- [ ] **Step 4: Add the street, the closed doors and the plazas to `EmpireStateBuilder`**

Change `Build`'s signature to `Build(CityGrid grid, float sidewalk, Transform root)` and, after `BuildTower(grid, go.transform);`, add:

```csharp
            var street = new MatMesh();
            EmpireStreetBuilder.Build(street, grid, go.transform);
            var streetGo = street.CreateObject("Street", go.transform, $"{MeshFolder}/Street.asset");
            var streetLod = streetGo.AddComponent<LODGroup>();
            streetLod.SetLODs(new[] { new LOD(LodStreet, new[] { streetGo.GetComponent<Renderer>() }) });
            streetLod.RecalculateBounds();
            Blocker(grid, go.transform);
            Plaza(grid, go.transform, sidewalk);
```

with `public const float LodStreet = 0.08f;` next to the other LOD constants, and these methods:

```csharp
        /// <summary>Closed bronze-framed smoked-glass doors across the doorway, solid, for while the lobby isn't loaded.</summary>
        static void Blocker(CityGrid grid, Transform parent)
        {
            var e = EmpireLayout.Entrance(grid);
            float half = EmpireLayout.DoorwayWidth * 0.5f, top = e.y + EmpireLayout.DoorHeight, x = e.x - 0.02f;
            var mm = new MatMesh();
            mm.Quad(Mat.SmokedMirror, new Vector3(x, e.y, e.z + half), new Vector3(x, e.y, e.z - half), new Vector3(x, top, e.z - half), new Vector3(x, top, e.z + half), 1f);
            for (int i = 0; i <= 4; i++)
                mm.Box(Mat.Bronze, new Vector3(x, e.y + EmpireLayout.DoorHeight * 0.5f, e.z - half + i * half * 0.5f), new Vector3(0.06f, EmpireLayout.DoorHeight, 0.08f), 1f);
            mm.Box(Mat.Bronze, new Vector3(x, e.y + 1.05f, e.z), new Vector3(0.06f, 0.06f, 2f * half), 1f);
            var go = mm.CreateObject("DoorBlocker", parent, $"{MeshFolder}/DoorBlocker.asset", false);
            go.isStatic = false;
            var b = EmpireLayout.DoorBlocker(grid);
            var box = go.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = b.size;
        }

        /// <summary>Paved forecourts on the cross-street sides: a row of trees with benches between them facing the tower.</summary>
        static void Plaza(CityGrid grid, Transform parent, float sidewalk)
        {
            var root = new GameObject("Plaza").transform;
            root.SetParent(parent, false);
            var b = LandmarkBuilder.EmpireStateBlock(grid);
            var block = grid.BlockRect(b.x, b.y);
            var f = EmpireLayout.Footprint(grid);
            float y = HeroLayout.SidewalkTop;
            foreach (var (z, yaw) in new[] { (block.yMin + sidewalk + 4f, 0f), (block.yMax - sidewalk - 4f, 180f) })
                for (float x = f.xMin + 8f; x < f.xMax - 6f; x += 13f)
                {
                    DecorBuilder.PlaceTree(root, new Vector3(x, y, z), 0f);
                    if (x + 6.5f < f.xMax - 6f) DecorBuilder.PlaceBench(root, new Vector3(x + 6.5f, y, z), yaw);
                }
        }
```

Check `MatMesh.CreateObject`'s parameter name for shadows (`castShadows`) and pass it positionally as above. If benches face away from the tower in the Task 8 screenshots, swap the two yaws.

In `WorldBuilder.BuildCityScene`, change the call to `var empire = EmpireStateBuilder.Build(layout.CreateGrid(), layout.sidewalkWidth, world);`.

- [ ] **Step 5: Keep the entrance clear of street furniture**

`LimoLayout.KeepClear`:

```csharp
        /// <summary>
        /// Sidewalk spots kept free of lamps, trees and benches: beside each rear door, and under the ends of the Empire
        /// State Building's marquee.
        /// </summary>
        public static Vector2[] KeepClear(CityGrid grid)
        {
            var a = Meridian(grid).sidewalk;
            var b = Empire(grid).sidewalk;
            var esb = EmpireLayout.Footprint(grid);
            return new[]
            {
                new Vector2(a.x, a.z), new Vector2(b.x, b.z),
                new Vector2(esb.xMax + 2.5f, esb.center.y - 4.5f), new Vector2(esb.xMax + 2.5f, esb.center.y + 4.5f),
            };
        }
```

In `CityBuilder`, after the Meridian doorway line:

```csharp
            var esb = EmpireLayout.Footprint(grid);
            input.doorways.Add(new Doorway { center = new Vector2(esb.xMax, esb.center.y), outward = Vector2.right, width = EmpireLayout.PortalWidth });
```

(`grid` must be in scope in that method; if it isn't, pass it in the same way `LimoLayout.KeepClear(grid)` gets it a few lines above.)

- [ ] **Step 6: Run the tests** — all pass.

- [ ] **Step 7: Build World and look at the exterior**

Run Build World (`unity command script eval --project-path . --file Builds/agent/build_world.cs`, or the menu item the earlier stages used), wait for it to finish, then copy `Builds/agent/capture_south.cs` to `Builds/agent/capture_esb.cs` with these views and run it:

```csharp
    ("esb_aerial", new Vector3(650f, 420f, -600f), new Vector3(415f, 180f, -290f)),
    ("esb_fifth_ave", new Vector3(500f, 1.7f, -330f), new Vector3(470f, 60f, -290f)),
    ("esb_entrance", new Vector3(490f, 1.7f, -290f), new Vector3(474f, 4f, -290f)),
    ("esb_plaza", new Vector3(430f, 1.7f, -338f), new Vector3(415f, 30f, -300f)),
    ("esb_deck", new Vector3(440f, 330f, -330f), new Vector3(415f, 321f, -290f)),
```

Read each PNG from `Temp/Captures`. Check: the tower reads as a full-size setback building with vertical stripes; the marquee text reads correctly (not mirrored); the shopfronts glow; the flags hang outward; the doorway shows closed doors; benches face the tower.

- [ ] **Step 8: Commit**

```
git add Assets/Game/Editor/Empire/EmpireStreetBuilder.cs Assets/Game/Editor/Empire/EmpireStreetBuilder.cs.meta Assets/Game/Editor/Empire/EmpireStateBuilder.cs Assets/Game/Editor/WorldBuilder.cs Assets/Game/Editor/City/CityBuilder.cs Assets/Game/Editor/Limo/LimoLayout.cs Assets/Game/Tests/EditMode/EmpireStreetTests.cs Assets/Game/Tests/EditMode/EmpireStreetTests.cs.meta
git commit -m "Empire State street level: shopfronts, Fifth Avenue portal, marquee, flags and plazas"
```

---

## Task 5: The lobby scene

**Files:**
- Create: `Assets/Game/Editor/Empire/EmpireLobbyPlan.cs`, `EmpireLobbyPieces.cs`, `EmpireLobbyBuilder.cs`
- Modify: `Assets/Game/Editor/Hero/HeroTowerBuilder.cs`, `Assets/Game/Editor/WorldBuilder.cs`, `Assets/Game/Runtime/World/AreaZone.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireLobbyTests.cs` (new)

- [ ] **Step 1: Write the failing tests**

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireLobbyTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void AtMostEightLights_AllInsideTheHall()
        {
            var g = Grid();
            var hall = EmpireLobbyPlan.Hall(g);
            var lights = EmpireLobbyPlan.Lights(g);
            Assert.LessOrEqual(lights.Length, 8);
            foreach (var l in lights)
            {
                Assert.IsTrue(hall.Contains(new Vector2(l.position.x, l.position.z)), l.position.ToString());
                Assert.Less(l.position.y, EmpireLayout.LobbyTop);
            }
        }

        [Test]
        public void SixElevatorDoors_OnTheLongWalls_PastTheTurnstiles()
        {
            var g = Grid();
            var hall = EmpireLobbyPlan.Hall(g);
            var doors = EmpireLobbyPlan.ElevatorDoors(g);
            Assert.AreEqual(6, doors.Length);
            foreach (var (p, yaw) in doors)
            {
                Assert.IsTrue(Mathf.Approximately(p.z, hall.yMin) || Mathf.Approximately(p.z, hall.yMax));
                Assert.Less(p.x, EmpireLobbyPlan.TurnstileX(g) - 2f);
                var facing = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Assert.Greater(Vector3.Dot(facing, new Vector3(0f, 0f, hall.center.y - p.z)), 0f, "faces into the hall");
            }
        }

        [Test]
        public void TheAisleFromTheDoorsToTheRelief_IsClear()
        {
            var g = Grid();
            var hall = EmpireLobbyPlan.Hall(g);
            var solids = EmpireLobbyPlan.Solids(g);
            for (float x = hall.xMax; x > hall.xMin + 1f; x -= 0.2f)
            for (float dz = -0.6f; dz <= 0.6f; dz += 0.2f)
                Assert.IsFalse(solids.Any(s => s.Contains(new Vector2(x, hall.center.y + dz))), $"blocked at {x}");
        }

        [Test]
        public void TheTurnstilesCloseTheHall_ExceptTheGate()
        {
            var g = Grid();
            var hall = EmpireLobbyPlan.Hall(g);
            var solids = EmpireLobbyPlan.Solids(g);
            float x = EmpireLobbyPlan.TurnstileX(g);
            for (float z = hall.yMin + 0.05f; z < hall.yMax; z += 0.1f)
            {
                bool gate = Mathf.Abs(z - hall.center.y) < EmpireLobbyPlan.GateWidth * 0.5f;
                Assert.AreEqual(!gate, solids.Any(s => s.Contains(new Vector2(x, z))), $"z {z}");
            }
        }

        [Test]
        public void SceneName_MatchesTheBuiltScene()
        {
            Assert.AreEqual(EmpireLobbyPlan.SceneName, System.IO.Path.GetFileNameWithoutExtension(WorldBuilder.EmpireLobbyScene));
        }

        [Test]
        public void Pieces_BuildSmallValidMeshes()
        {
            var pieces = new System.Action<MatMesh>[]
            {
                mm => EmpireLobbyPieces.ElevatorDoor(mm, Vector3.zero, 0f),
                mm => EmpireLobbyPieces.Turnstile(mm, Vector3.zero, 0f),
                mm => EmpireLobbyPieces.RopeLine(mm, Vector3.zero, new Vector3(6f, 0f, 0f)),
                mm => EmpireLobbyPieces.Desk(mm, Vector3.zero, 0f, 3.6f),
                mm => EmpireLobbyPieces.Relief(mm, Vector3.zero),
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

- [ ] **Step 2: Run to verify it fails** — compile errors.

- [ ] **Step 3: Add the area**

`AreaZone.cs`: `public enum Area { Street, Lobby, Elevator, Penthouse, Terrace, Shop, EmpireLobby }`.

- [ ] **Step 4: Write `EmpireLobbyPlan`**

```csharp
using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where things stand in the Empire State lobby (world coordinates in <see cref="EmpireLayout.Lobby"/>): the queue
    /// from the doors to the turnstiles, the security desk, the elevator banks, the chandeliers and the lights.
    /// </summary>
    public static class EmpireLobbyPlan
    {
        public const string SceneName = "EmpireLobby";
        public const float TurnstileOffset = 11f, GateWidth = 4f, RopeHalf = 2.4f;

        public struct LightSpot
        {
            public Vector3 position;
            public float range, intensity;
        }

        public static Rect Hall(CityGrid g) => EmpireLayout.Lobby(g);

        public static float TurnstileX(CityGrid g) => Hall(g).xMax - TurnstileOffset;

        public static float[] Chandeliers(CityGrid g)
        {
            var r = Hall(g);
            return new[] { r.xMax - 5f, r.xMax - 16f, r.xMax - 26f };
        }

        public static float[] ElevatorX(CityGrid g)
        {
            var r = Hall(g);
            return new[] { r.xMin + 7f, r.xMin + 12f, r.xMin + 17f };
        }

        public static LightSpot[] Lights(CityGrid g)
        {
            var r = Hall(g);
            float y0 = HeroLayout.SidewalkTop, cz = r.center.y, bank = ElevatorX(g)[1];
            var list = new List<LightSpot>();
            foreach (float x in Chandeliers(g)) list.Add(new LightSpot { position = new Vector3(x, y0 + 9.6f, cz), range = 14f, intensity = 9f });
            list.Add(new LightSpot { position = new Vector3(r.xMin + 3.5f, y0 + 6f, cz), range = 9f, intensity = 7f });
            list.Add(new LightSpot { position = new Vector3(bank, y0 + 3.5f, r.yMin + 2f), range = 7f, intensity = 4f });
            list.Add(new LightSpot { position = new Vector3(bank, y0 + 3.5f, r.yMax - 2f), range = 7f, intensity = 4f });
            list.Add(new LightSpot { position = new Vector3(r.xMax - 2f, y0 + 3f, cz), range = 7f, intensity = 4f });
            return list.ToArray();
        }

        /// <summary>Elevator doors on both long walls: the floor-level centre on the wall and the yaw facing into the hall.</summary>
        public static (Vector3 position, float yaw)[] ElevatorDoors(CityGrid g)
        {
            var r = Hall(g);
            float y0 = HeroLayout.SidewalkTop;
            var list = new List<(Vector3, float)>();
            foreach (float x in ElevatorX(g))
            {
                list.Add((new Vector3(x, y0, r.yMin), 0f));
                list.Add((new Vector3(x, y0, r.yMax), 180f));
            }
            return list.ToArray();
        }

        public static Rect Desk(CityGrid g)
        {
            var r = Hall(g);
            float x = r.xMax - 5.5f;
            return Rect.MinMaxRect(x - 1.8f, r.yMin + 0.9f, x + 1.8f, r.yMin + 1.9f);
        }

        /// <summary>Floor areas that are solid: the turnstile banks either side of the gate, the queue ropes, the security desk.</summary>
        public static Rect[] Solids(CityGrid g)
        {
            var r = Hall(g);
            float cz = r.center.y, tx = TurnstileX(g), half = GateWidth * 0.5f;
            return new[]
            {
                Rect.MinMaxRect(tx - 0.6f, r.yMin, tx + 0.6f, cz - half),
                Rect.MinMaxRect(tx - 0.6f, cz + half, tx + 0.6f, r.yMax),
                Rect.MinMaxRect(tx + 1.4f, cz - RopeHalf - 0.05f, r.xMax - 1.6f, cz - RopeHalf + 0.05f),
                Rect.MinMaxRect(tx + 1.4f, cz + RopeHalf - 0.05f, r.xMax - 1.6f, cz + RopeHalf + 0.05f),
                Desk(g),
            };
        }
    }
}
```

- [ ] **Step 5: Write `EmpireLobbyPieces`**

```csharp
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Code-built pieces for the Empire State lobby (no CC0 models of these exist under the triangle budget). Each stands
    /// on <c>pos</c>, turned by <c>yaw</c> degrees about Y, with its front facing local +Z.
    /// </summary>
    public static class EmpireLobbyPieces
    {
        readonly struct Frame
        {
            readonly Vector3 origin;
            readonly Quaternion turn;

            public Frame(Vector3 origin, float yaw)
            {
                this.origin = origin;
                turn = Quaternion.Euler(0f, yaw, 0f);
            }

            public Vector3 Forward => turn * Vector3.forward;
            public Vector3 Rotate(Vector3 v) => turn * v;
            public Vector3 P(float x, float y, float z) => origin + turn * new Vector3(x, y, z);

            public void Box(MatMesh mm, Mat mat, float x, float y, float z, float sx, float sy, float sz) =>
                mm[mat].AddOrientedBox(P(x, y, z), turn * Vector3.right, Vector3.up, turn * Vector3.forward, new Vector3(sx, sy, sz), 0, 1f);
        }

        /// <summary>A quad facing <paramref name="normal"/> with its texture upright to someone looking at it.</summary>
        public static void Panel(MatMesh mm, Mat mat, Vector3 center, Vector3 normal, float width, float height)
        {
            var right = Vector3.Cross(normal, Vector3.up).normalized * (width * 0.5f);
            var up = Vector3.up * (height * 0.5f);
            mm.Quad(mat, center + right - up, center - right - up, center - right + up, center + right + up, new Vector2(1f, 0f), new Vector2(0f, 1f));
        }

        /// <summary>Brass elevator doors 1.5 x 2.8 m in a brass frame, with bronze inlay lines and a sunburst dial above.</summary>
        public static void ElevatorDoor(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            const float w = 1.5f, h = 2.8f;
            f.Box(mm, Mat.Brass, -w * 0.5f - 0.12f, h * 0.5f + 0.08f, 0.06f, 0.24f, h + 0.16f, 0.12f);
            f.Box(mm, Mat.Brass, w * 0.5f + 0.12f, h * 0.5f + 0.08f, 0.06f, 0.24f, h + 0.16f, 0.12f);
            f.Box(mm, Mat.Brass, 0f, h + 0.3f, 0.06f, w + 0.48f, 0.3f, 0.12f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * w * 0.25f;
                f.Box(mm, Mat.Brass, x, h * 0.5f, 0.03f, w * 0.5f - 0.01f, h, 0.04f);
                f.Box(mm, Mat.Bronze, x, h * 0.55f, 0.055f, 0.04f, h * 0.7f, 0.012f);
                foreach (float y in new[] { 0.45f, h - 0.4f }) f.Box(mm, Mat.Bronze, x, y, 0.055f, w * 0.5f - 0.2f, 0.04f, 0.012f);
            }
            Panel(mm, Mat.DecoFan, f.P(0f, h + 0.85f, 0.04f), f.Forward, 1.4f, 0.7f);
            f.Box(mm, Mat.LanternGlow, 0f, h + 0.62f, 0.05f, 0.06f, 0.06f, 0.02f);
        }

        /// <summary>A brushed-steel turnstile pedestal (long along local X) with a black top, a green arrow lamp and three arms.</summary>
        public static void Turnstile(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            f.Box(mm, Mat.BrushedSteel, 0f, 0.5f, 0f, 1.1f, 1f, 0.22f);
            f.Box(mm, Mat.Black, 0f, 1.02f, 0f, 1.16f, 0.04f, 0.26f);
            f.Box(mm, Mat.LanternGlow, 0.5f, 1.06f, 0f, 0.08f, 0.03f, 0.08f);
            var hub = f.P(0.15f, 0.9f, 0.13f);
            var side = f.Rotate(Vector3.right);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                var dir = f.Rotate(new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)));
                mm[Mat.Steel].AddOrientedBox(hub + dir * 0.25f, side, Vector3.Cross(dir, side), dir, new Vector3(0.03f, 0.03f, 0.5f), 0, 1f);
            }
        }

        /// <summary>Brass posts on weighted bases from <paramref name="a"/> to <paramref name="b"/>, with a sagging velvet rope between each pair.</summary>
        public static void RopeLine(MatMesh mm, Vector3 a, Vector3 b)
        {
            int spans = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 1.6f));
            for (int i = 0; i <= spans; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)spans);
                mm[Mat.Brass].AddCylinder(p, 0.17f, 0.03f, 12, 0, 1f, 0.02f);
                mm[Mat.Brass].AddCylinder(p, 0.028f, 0.95f, 8, 0, 1f);
                DecoPieces.Sphere(mm, Mat.Brass, p + Vector3.up * 0.98f, 0.05f, 4, 6);
                if (i == spans) break;
                var q = Vector3.Lerp(a, b, (i + 1) / (float)spans);
                Vector3 Sag(float t) => Vector3.Lerp(p, q, t) + Vector3.up * (0.88f - 0.72f * t * (1f - t));
                const int links = 6;
                for (int k = 0; k < links; k++)
                {
                    Vector3 s0 = Sag(k / (float)links), s1 = Sag((k + 1) / (float)links);
                    var along = (s1 - s0).normalized;
                    var across = Vector3.Cross(Vector3.up, along).normalized;
                    mm[Mat.VelvetWine].AddOrientedBox((s0 + s1) * 0.5f, along, Vector3.Cross(across, along), across,
                        new Vector3(Vector3.Distance(s0, s1) + 0.01f, 0.045f, 0.045f), 0, 1f);
                }
            }
        }

        /// <summary>Security desk: black marble body, rose marble front panel, brass-edged top and a lamp; the front faces local +Z.</summary>
        public static void Desk(MatMesh mm, Vector3 pos, float yaw, float width)
        {
            var f = new Frame(pos, yaw);
            f.Box(mm, Mat.MarbleBlack, 0f, 0.5f, 0f, width, 1f, 0.9f);
            f.Box(mm, Mat.MarbleRose, 0f, 0.55f, 0.46f, width - 0.3f, 0.7f, 0.03f);
            f.Box(mm, Mat.Brass, 0f, 1.03f, 0.05f, width + 0.06f, 0.06f, 1.02f);
            DecoPieces.Lantern(mm, f.P(width * 0.5f - 0.3f, 1.06f, -0.15f));
        }

        /// <summary>
        /// The end wall's aluminium relief: the tower in brushed metal on a black marble panel in a brass frame, with a
        /// gold sun at its spire and rays fanning out behind. <paramref name="wall"/> is the wall's foot at the panel's
        /// centre; the relief faces +X.
        /// </summary>
        public static void Relief(MatMesh mm, Vector3 wall)
        {
            const float half = 4.2f, bottom = 1.2f, top = 10.4f, frame = 0.15f;
            float x = wall.x, cz = wall.z, y0 = wall.y;
            mm.BoxMinMax(Mat.MarbleBlack, new Vector3(x, y0 + bottom, cz - half), new Vector3(x + 0.08f, y0 + top, cz + half), 1.2f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x, y0 + bottom - frame, cz - half - frame), new Vector3(x + 0.14f, y0 + bottom, cz + half + frame), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x, y0 + top, cz - half - frame), new Vector3(x + 0.14f, y0 + top + frame, cz + half + frame), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x, y0 + bottom, cz - half - frame), new Vector3(x + 0.14f, y0 + top, cz - half), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x, y0 + bottom, cz + half), new Vector3(x + 0.14f, y0 + top, cz + half + frame), 1f);

            const float scale = 6f / EmpireLayout.Tip, wide = 2.2f;
            float foot = y0 + bottom + 0.3f;
            var sun = new Vector3(x + 0.1f, foot + EmpireLayout.Tip * scale, cz);
            for (int i = 0; i < 25; i++)
            {
                float a = Mathf.Lerp(-80f, 80f, i / 24f) * Mathf.Deg2Rad;
                var dir = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                float len = i % 2 == 0 ? 2f : 1.3f;
                mm[Mat.Gold].AddOrientedBox(sun + dir * (0.45f + len * 0.5f), dir, Vector3.right, Vector3.Cross(dir, Vector3.right), new Vector3(len, 0.03f, 0.07f), 0, 1f);
            }
            var diagonal = (Vector3.up + Vector3.forward).normalized;
            mm[Mat.Gold].AddOrientedBox(sun + Vector3.right * 0.05f, Vector3.right, diagonal, Vector3.Cross(Vector3.right, diagonal), new Vector3(0.06f, 0.6f, 0.6f), 0, 1f);

            foreach (var t in EmpireLayout.Tiers())
            {
                float hw = t.depth / EmpireLayout.Depth * wide * 0.5f;
                mm.BoxMinMax(Mat.BrushedSteel, new Vector3(x + 0.08f, foot + t.y0 * scale, cz - hw), new Vector3(x + 0.2f, foot + t.y1 * scale, cz + hw), 1f);
            }
            float yb = EmpireLayout.DeckY;
            foreach (var cr in EmpireLayout.Crown)
            {
                float hw = cr.d * wide * 0.5f;
                mm.BoxMinMax(Mat.BrushedSteel, new Vector3(x + 0.1f, foot + yb * scale, cz - hw), new Vector3(x + 0.22f, foot + cr.top * scale, cz + hw), 1f);
                yb = cr.top;
            }
            mm[Mat.BrushedSteel].AddCylinder(new Vector3(x + 0.16f, foot + EmpireLayout.Roof * scale, cz), 0.06f, (EmpireLayout.Tip - EmpireLayout.Roof) * scale, 8, 0, 1f);
            for (int i = -2; i <= 2; i++)
                mm.BoxMinMax(Mat.Gold, new Vector3(x + 0.2f, foot + EmpireLayout.BaseTop * scale, cz + i * 0.14f - 0.01f), new Vector3(x + 0.21f, foot + 268f * scale, cz + i * 0.14f + 0.01f), 1f);
        }
    }
}
```

- [ ] **Step 6: Make the hero tower's wall helpers shareable**

In `HeroTowerBuilder`, change `static void WallZ`, `static void WallX` and `static void Horizontal` to `internal static void`.

- [ ] **Step 7: Write `EmpireLobbyBuilder`**

```csharp
using NycGame.City;
using NycGame.World;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State Building's Fifth Avenue lobby, its own scene loaded as the player nears the doors: a three-storey
    /// hall of rose marble over black marble wainscots, brass pilasters and a gold cornice with cove light under the
    /// machine-age ceiling mural; the aluminium relief on the end wall; brass elevator doors; the security desk, queue
    /// ropes and turnstiles; three chandeliers. Split in three renderers along the hall so each gets its nearest lights.
    /// </summary>
    public static class EmpireLobbyBuilder
    {
        const float Y0 = HeroLayout.SidewalkTop, Top = EmpireLayout.LobbyTop;
        const float Wainscot = 1f, Cornice = Y0 + 9f, MuralPanel = EmpireLayout.LobbyDepth / 4f;

        public static void Build(CityGrid grid, Transform root)
        {
            var r = EmpireLobbyPlan.Hall(grid);
            var e = EmpireLayout.Entrance(grid);
            float cz = r.center.y, tx = EmpireLobbyPlan.TurnstileX(grid);
            float[] cuts = { r.xMin, r.xMin + 11f, r.xMin + 22f, r.xMax };
            var parts = new[] { new MatMesh(), new MatMesh(), new MatMesh() };
            MatMesh At(float x) => parts[x < cuts[1] ? 0 : x < cuts[2] ? 1 : 2];

            var elevators = EmpireLobbyPlan.ElevatorX(grid);
            for (int i = 0; i < 3; i++) Shell(parts[i], r, cuts[i], cuts[i + 1], elevators);
            WestWall(parts[0], r);
            EastWall(parts[2], r, e);
            EmpireLobbyPieces.Relief(parts[0], new Vector3(r.xMin, Y0, cz));
            foreach (var (p, yaw) in EmpireLobbyPlan.ElevatorDoors(grid)) EmpireLobbyPieces.ElevatorDoor(At(p.x), p, yaw);
            var desk = EmpireLobbyPlan.Desk(grid);
            EmpireLobbyPieces.Desk(At(desk.center.x), new Vector3(desk.center.x, Y0, desk.center.y), 0f, desk.width);
            Turnstiles(At(tx), r, tx);
            foreach (float side in new[] { -1f, 1f })
                EmpireLobbyPieces.RopeLine(At(r.xMax - 2f), new Vector3(tx + 1.4f, Y0, cz + side * EmpireLobbyPlan.RopeHalf), new Vector3(r.xMax - 1.6f, Y0, cz + side * EmpireLobbyPlan.RopeHalf));
            foreach (float x in EmpireLobbyPlan.Chandeliers(grid)) DecoPieces.Chandelier(At(x), new Vector3(x, Top - 0.45f, cz), 0.9f);

            string[] names = { "Hall_West", "Hall_Middle", "Hall_East" };
            for (int i = 0; i < 3; i++) parts[i].CreateObject(names[i], root, $"{EmpireStateBuilder.MeshFolder}/{names[i]}.asset");

            var solids = new GameObject("Colliders");
            solids.transform.SetParent(root, false);
            solids.isStatic = true;
            foreach (var s in EmpireLobbyPlan.Solids(grid))
            {
                var box = solids.AddComponent<BoxCollider>();
                box.center = new Vector3(s.center.x, Y0 + 0.55f, s.center.y);
                box.size = new Vector3(s.width, 1.1f, s.height);
            }

            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            foreach (var l in EmpireLobbyPlan.Lights(grid)) PointLight(lights, l.position, l.range, l.intensity);
            Probe(root, "EmpireLobbyProbe", new Vector3(r.center.x, Y0 + EmpireLayout.LobbyHeight * 0.5f, cz), new Vector3(r.width, EmpireLayout.LobbyHeight, r.height));
            var zone = Zone(root, "EmpireLobbyZone", Area.EmpireLobby, 2, new Vector3(r.xMin, Y0, r.yMin), new Vector3(r.xMax, Top, r.yMax));
            zone.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            Sign(root, "OBSERVATORY  ·  86  ·  102", new Vector3(tx + 0.06f, Y0 + 4.2f, cz), -90f, 0.32f, 4.2f);
            Sign(root, "EMPIRE STATE BUILDING", new Vector3(r.xMin + 0.25f, Y0 + 0.62f, cz), -90f, 0.26f, 8f);
        }

        /// <summary>Floor, long walls and ceiling between <paramref name="x0"/> and <paramref name="x1"/>.</summary>
        static void Shell(MatMesh mm, Rect r, float x0, float x1, float[] elevators)
        {
            float z0 = r.yMin, z1 = r.yMax, cz = r.center.y, y = Y0 + 0.01f;
            Horizontal(mm, Mat.MarbleBlack, x0, z0, x1, z0 + 1f, y, true, 1f);
            Horizontal(mm, Mat.MarbleBlack, x0, z1 - 1f, x1, z1, y, true, 1f);
            Horizontal(mm, Mat.MarbleWhite, x0, z0 + 1f, x1, cz - 1.5f, y, true, 1f);
            Horizontal(mm, Mat.MarbleWhite, x0, cz + 1.5f, x1, z1 - 1f, y, true, 1f);
            Horizontal(mm, Mat.MarbleRose, x0, cz - 1.5f, x1, cz + 1.5f, y, true, 1f);
            foreach (float z in new[] { z0 + 1f, cz - 1.5f, cz + 1.5f, z1 - 1f })
                mm.BoxMinMax(Mat.Brass, new Vector3(x0, y, z - 0.04f), new Vector3(x1, y + 0.005f, z + 0.04f), 1f);

            foreach (var (z, facingNegZ) in new[] { (z0, false), (z1, true) })
            {
                float inward = facingNegZ ? -1f : 1f;
                WallZ(mm, Mat.MarbleBlack, x0, x1, Y0, Y0 + Wainscot, z, facingNegZ, 1f);
                WallZ(mm, Mat.MarbleRose, x0, x1, Y0 + Wainscot, Cornice, z, facingNegZ, 1f);
                WallZ(mm, Mat.MarbleRose, x0, x1, Cornice + 0.4f, Top, z, facingNegZ, 1f);
                Strip(mm, Mat.Gold, x0, x1, Cornice, Cornice + 0.4f, z, inward * 0.3f);
                Strip(mm, Mat.WarmLight, x0, x1, Cornice + 0.4f, Cornice + 0.43f, z + inward * 0.1f, inward * 0.15f);
                Strip(mm, Mat.MarbleBlack, x0, x1, Y0 + Wainscot - 0.04f, Y0 + Wainscot + 0.04f, z, inward * 0.05f);
                Strip(mm, Mat.Brass, x0, x1, Top - 0.3f, Top, z, inward * 0.3f);
                for (float px = r.xMin + 3f * Mathf.Ceil((x0 - r.xMin) / 3f); px < x1; px += 3f)
                {
                    if (px < r.xMin + 0.5f || px > r.xMax - 0.5f || NearAny(px, elevators, 1.2f)) continue;
                    Strip(mm, Mat.Brass, px - 0.06f, px + 0.06f, Y0 + Wainscot, Cornice, z, inward * 0.05f);
                }
            }

            mm.Quad(Mat.DecoMural, new Vector3(x0, Top, z0), new Vector3(x1, Top, z0), new Vector3(x1, Top, z1), new Vector3(x0, Top, z1),
                new Vector2((x0 - r.xMin) / MuralPanel, 0f), new Vector2((x1 - r.xMin) / MuralPanel, 1f));
            for (int k = 1; k < 4; k++)
            {
                float bx = r.xMin + k * MuralPanel;
                if (bx >= x0 && bx < x1) mm.BoxMinMax(Mat.Brass, new Vector3(bx - 0.2f, Top - 0.45f, z0), new Vector3(bx + 0.2f, Top, z1), 1f);
            }
        }

        /// <summary>A box along X from the wall at <paramref name="z"/> reaching <paramref name="out"/> into the room (sign gives the side).</summary>
        static void Strip(MatMesh mm, Mat mat, float x0, float x1, float y0, float y1, float z, float @out) =>
            mm.BoxMinMax(mat, new Vector3(x0, y0, Mathf.Min(z, z + @out)), new Vector3(x1, y1, Mathf.Max(z, z + @out)), 1f);

        static bool NearAny(float x, float[] xs, float distance)
        {
            foreach (float v in xs) if (Mathf.Abs(v - x) < distance) return true;
            return false;
        }

        static void WestWall(MatMesh mm, Rect r)
        {
            float cz = r.center.y;
            WallX(mm, Mat.MarbleBlack, r.yMin, r.yMax, Y0, Y0 + Wainscot, r.xMin, true, 1f);
            WallX(mm, Mat.MarbleRose, r.yMin, r.yMax, Y0 + Wainscot, Top, r.xMin, true, 1f);
            foreach (var (a, b) in new[] { (r.yMin, cz - 4.4f), (cz + 4.4f, r.yMax) })
                mm.BoxMinMax(Mat.Gold, new Vector3(r.xMin, Cornice, a), new Vector3(r.xMin + 0.3f, Cornice + 0.4f, b), 1f);
        }

        /// <summary>The wall round the door screen (the City scene's bronze screen and revolving doors fill the opening).</summary>
        static void EastWall(MatMesh mm, Rect r, Vector3 e)
        {
            float x = r.xMax, open = EmpireLayout.DoorwayWidth * 0.5f + 0.3f + EmpireLayout.RevolvingDiameter;
            float doorTop = Y0 + EmpireLayout.DoorHeight;
            foreach (var (a, b) in new[] { (r.yMin, e.z - open), (e.z + open, r.yMax) })
            {
                WallX(mm, Mat.MarbleBlack, a, b, Y0, Y0 + Wainscot, x, false, 1f);
                WallX(mm, Mat.MarbleRose, a, b, Y0 + Wainscot, Top, x, false, 1f);
            }
            WallX(mm, Mat.MarbleRose, e.z - open, e.z + open, doorTop, Top, x, false, 1f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(x - 0.12f, doorTop, e.z - open), new Vector3(x, doorTop + 0.25f, e.z + open), 1f);
            EmpireLobbyPieces.Panel(mm, Mat.DecoFan, new Vector3(x - 0.02f, Y0 + 6.2f, e.z), Vector3.left, 8f, 4f);
            mm.BoxMinMax(Mat.Gold, new Vector3(x - 0.3f, Cornice, r.yMin), new Vector3(x, Cornice + 0.4f, r.yMax), 1f);
        }

        static void Turnstiles(MatMesh mm, Rect r, float tx)
        {
            float cz = r.center.y, half = EmpireLobbyPlan.GateWidth * 0.5f;
            for (float z = r.yMin + 0.45f; z < cz - half - 0.1f; z += 0.95f) EmpireLobbyPieces.Turnstile(mm, new Vector3(tx, Y0, z), 0f);
            for (float z = r.yMax - 0.45f; z > cz + half + 0.1f; z -= 0.95f) EmpireLobbyPieces.Turnstile(mm, new Vector3(tx, Y0, z), 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                float z = cz + side * half;
                mm.BoxMinMax(Mat.BrushedSteel, new Vector3(tx - 0.12f, Y0, z - 0.12f), new Vector3(tx + 0.12f, Y0 + 1.05f, z + 0.12f), 1f);
                float leaf = cz + side * (half - 0.06f);
                mm.BoxMinMax(Mat.ClearGlass, new Vector3(tx + 0.1f, Y0 + 0.2f, leaf - 0.015f), new Vector3(tx + 1f, Y0 + 1f, leaf + 0.015f), 1f);
            }
            // The observatory sign hangs over the gate on brass rods.
            mm.Box(Mat.DarkTrim, new Vector3(tx, Y0 + 4.2f, cz), new Vector3(0.06f, 0.62f, 4.4f), 1f);
            foreach (float side in new[] { -1.8f, 1.8f })
                mm.BoxMinMax(Mat.Brass, new Vector3(tx - 0.015f, Y0 + 4.51f, cz + side - 0.015f), new Vector3(tx + 0.015f, Top - 0.45f, cz + side + 0.015f), 1f);
        }
    }
}
```

- [ ] **Step 8: Add the scene to `WorldBuilder`**

1. Constant: `public const string EmpireLobbyScene = ScenesFolder + "/EmpireLobby.unity";`
2. In `BuildAll`, call `BuildEmpireLobbyScene();` right after `BuildPenthouseScene();`.
3. New method next to `BuildPenthouseScene`:

```csharp
        static void BuildEmpireLobbyScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("EmpireLobby").transform;
            EmpireLobbyBuilder.Build(Layout.CreateGrid(), root);
            EditorSceneManager.SaveScene(scene, EmpireLobbyScene);
        }
```

4. `SetBuildScenes`: add `new EditorBuildSettingsScene(EmpireLobbyScene, true),` after the Penthouse entry.
5. `BakeReflections`: open the lobby too, and save and close it:

```csharp
            var penthouse = EditorSceneManager.OpenScene(PenthouseScene, OpenSceneMode.Additive);
            var lobby = EditorSceneManager.OpenScene(EmpireLobbyScene, OpenSceneMode.Additive);
            ...
            EditorSceneManager.SaveScene(penthouse);
            EditorSceneManager.SaveScene(lobby);
            EditorSceneManager.CloseScene(penthouse, true);
            EditorSceneManager.CloseScene(lobby, true);
```

Update that method's summary to "with City, Penthouse and the Empire State lobby open together".

- [ ] **Step 9: Run the tests** — all pass.

- [ ] **Step 10: Commit**

```
git add Assets/Game/Editor/Empire/EmpireLobbyPlan.cs Assets/Game/Editor/Empire/EmpireLobbyPlan.cs.meta Assets/Game/Editor/Empire/EmpireLobbyPieces.cs Assets/Game/Editor/Empire/EmpireLobbyPieces.cs.meta Assets/Game/Editor/Empire/EmpireLobbyBuilder.cs Assets/Game/Editor/Empire/EmpireLobbyBuilder.cs.meta Assets/Game/Editor/Hero/HeroTowerBuilder.cs Assets/Game/Editor/WorldBuilder.cs Assets/Game/Runtime/World/AreaZone.cs Assets/Game/Tests/EditMode/EmpireLobbyTests.cs Assets/Game/Tests/EditMode/EmpireLobbyTests.cs.meta
git commit -m "Empire State lobby scene: rose marble hall, relief, brass elevators, turnstiles and chandeliers"
```

---

## Task 6: Streaming the lobby

**Files:**
- Create: `Assets/Game/Runtime/World/EmpireLobbyStreamer.cs`
- Modify: `Assets/Game/Editor/Empire/EmpireStateBuilder.cs`, `Assets/Game/Editor/WorldBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireLobbyStreamerTests.cs` (new)

- [ ] **Step 1: Write the failing test**

```csharp
using NUnit.Framework;
using NycGame.World;

namespace NycGame.Tests
{
    public class EmpireLobbyStreamerTests
    {
        [Test]
        public void LoadsNearTheDoors_UnloadsFarAway_WithHysteresis()
        {
            Assert.IsTrue(EmpireLobbyStreamer.WantLoaded(false, 59.9f));
            Assert.IsFalse(EmpireLobbyStreamer.WantLoaded(false, 60.1f));
            Assert.IsTrue(EmpireLobbyStreamer.WantLoaded(true, 79.9f), "stays loaded between the thresholds");
            Assert.IsFalse(EmpireLobbyStreamer.WantLoaded(true, 80.1f));
            Assert.Greater(EmpireLobbyStreamer.UnloadDistance, EmpireLobbyStreamer.LoadDistance + 10f);
        }
    }
}
```

Check the test assembly references the runtime assembly that holds `NycGame.World` (other tests already use `AreaZone`, so it does).

- [ ] **Step 2: Run to verify it fails** — compile error.

- [ ] **Step 3: Write the streamer**

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.World
{
    /// <summary>
    /// Loads the Empire State lobby scene additively when the player comes within <see cref="LoadDistance"/> of its doors
    /// and unloads it beyond <see cref="UnloadDistance"/>. The doorway stays shut (closed doors with a collider) while the
    /// lobby isn't loaded.
    /// </summary>
    public class EmpireLobbyStreamer : MonoBehaviour
    {
        public const float LoadDistance = 60f, UnloadDistance = 80f;
        const float CheckInterval = 0.25f;

        public Transform player;
        public string sceneName = "EmpireLobby";
        public Vector3 entrance;
        public GameObject closedDoors;

        bool loaded, busy;
        float timer;

        /// <summary>Whether the lobby should be loaded, with hysteresis so walking along the edge doesn't thrash.</summary>
        public static bool WantLoaded(bool loaded, float distance) => loaded ? distance <= UnloadDistance : distance < LoadDistance;

        void Start()
        {
            loaded = SceneManager.GetSceneByName(sceneName).isLoaded;
            if (closedDoors != null) closedDoors.SetActive(!loaded);
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || busy || player == null) return;
            timer = CheckInterval;
            bool want = WantLoaded(loaded, Vector3.Distance(player.position, entrance));
            if (want != loaded) StartCoroutine(want ? Load() : Unload());
        }

        IEnumerator Load()
        {
            busy = true;
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (op == null)
            {
                Debug.LogWarning($"[NYC] Couldn't load {sceneName}; the doors stay closed.");
                enabled = false;
                yield break;
            }
            yield return op;
            loaded = true;
            if (closedDoors != null) closedDoors.SetActive(false);
            busy = false;
        }

        IEnumerator Unload()
        {
            busy = true;
            if (closedDoors != null) closedDoors.SetActive(true);
            var op = SceneManager.UnloadSceneAsync(sceneName);
            if (op != null) yield return op;
            loaded = false;
            busy = false;
        }
    }
}
```

- [ ] **Step 4: Wire it up**

In `EmpireStateBuilder` (add `using NycGame.World;`):

```csharp
        /// <summary>Streams the lobby in around <paramref name="player"/>; called once the player exists.</summary>
        public static void AddStreamer(GameObject empire, CityGrid grid, Transform player)
        {
            var s = empire.AddComponent<EmpireLobbyStreamer>();
            s.player = player;
            s.sceneName = EmpireLobbyPlan.SceneName;
            s.entrance = EmpireLayout.Entrance(grid);
            s.closedDoors = empire.transform.Find("DoorBlocker").gameObject;
        }
```

In `WorldBuilder.BuildCityScene`, after the `ShopInteriorStreamer` lines: `EmpireStateBuilder.AddStreamer(empire, layout.CreateGrid(), player.transform);`

- [ ] **Step 5: Run the tests** — all pass.

- [ ] **Step 6: Commit**

```
git add Assets/Game/Runtime/World/EmpireLobbyStreamer.cs Assets/Game/Runtime/World/EmpireLobbyStreamer.cs.meta Assets/Game/Editor/Empire/EmpireStateBuilder.cs Assets/Game/Editor/WorldBuilder.cs Assets/Game/Tests/EditMode/EmpireLobbyStreamerTests.cs Assets/Game/Tests/EditMode/EmpireLobbyStreamerTests.cs.meta
git commit -m "Stream the Empire State lobby in near its doors"
```

---

## Task 7: Lobby sound and camera

**Files:**
- Modify: `Assets/Game/Runtime/Audio/ProceduralAudio.cs`, `AmbientAudio.cs`, `Footsteps.cs`, `TrafficAudio.cs`, `Assets/Game/Runtime/Player/CameraZoom.cs`
- Test: `Assets/Game/Tests/EditMode/FootstepsEchoTests.cs` (new)

- [ ] **Step 1: Write the failing tests**

```csharp
using NUnit.Framework;
using NycGame.Audio;
using NycGame.World;

namespace NycGame.Tests
{
    public class FootstepsEchoTests
    {
        [Test]
        public void MarbleHall_EchoesEachStep_FadingOut()
        {
            var echoes = Footsteps.Echoes(Area.EmpireLobby);
            Assert.GreaterOrEqual(echoes.Length, 2);
            for (int i = 1; i < echoes.Length; i++)
            {
                Assert.Greater(echoes[i].delay, echoes[i - 1].delay);
                Assert.Less(echoes[i].gain, echoes[i - 1].gain);
            }
            Assert.Less(echoes[0].gain, 0.5f);
        }

        [Test]
        public void Outdoors_NoEchoes()
        {
            Assert.AreEqual(0, Footsteps.Echoes(Area.Street).Length);
            Assert.AreEqual(0, Footsteps.Echoes(Area.Penthouse).Length);
        }

        [Test]
        public void LobbyMurmur_IsAQuietSeamlessLoop()
        {
            var clip = ProceduralAudio.LobbyMurmur();
            Assert.AreEqual(10f, clip.length, 0.1f);
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            float peak = 0f;
            foreach (float s in data) peak = UnityEngine.Mathf.Max(peak, UnityEngine.Mathf.Abs(s));
            Assert.LessOrEqual(peak, 1f);
            Assert.Greater(peak, 0.05f);
            UnityEngine.Object.DestroyImmediate(clip);
        }
    }
}
```

- [ ] **Step 2: Run to verify they fail** — compile errors.

- [ ] **Step 3: The hall murmur**

Add to `ProceduralAudio` (next to `CafeChatter`, reusing its `Rate` and `Finish`):

```csharp
        /// <summary>A big marble hall: a low murmur of many distant voices, soft room tone and the odd far-off heel click with a tail.</summary>
        public static AudioClip LobbyMurmur(float seconds = 10f)
        {
            var rng = new System.Random(31);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            const int voices = 9;
            var a = new float[voices];
            var b = new float[voices];
            var rate = new float[voices];
            var phase = new float[voices];
            for (int v = 0; v < voices; v++)
            {
                rate[v] = 2f + (float)rng.NextDouble() * 2.5f;
                phase[v] = (float)rng.NextDouble() * 20f;
            }
            float room = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, sum = 0f;
                for (int v = 0; v < voices; v++)
                {
                    float white = (float)(rng.NextDouble() * 2 - 1), cut = 0.035f + 0.008f * v;
                    a[v] += (white - a[v]) * cut;
                    b[v] += (a[v] - b[v]) * cut * 0.5f;
                    float syllable = Mathf.Max(0f, Mathf.Sin(t * rate[v] * Mathf.PI + phase[v]));
                    float phrase = Mathf.Clamp01(Mathf.Sin(t * 0.35f + phase[v]) * 1.5f + 0.4f);
                    sum += (a[v] - b[v]) * syllable * phrase;
                }
                room += ((float)(rng.NextDouble() * 2 - 1) - room) * 0.004f;
                data[i] = sum * 0.8f + room * 0.6f;
            }
            foreach (float at in new[] { 0.7f, 1.25f, 3.4f, 3.95f, 6.2f, 8.1f })
            {
                int start = (int)(at * Rate);
                for (int i = 0; i < Rate && start + i < n; i++)
                {
                    float t = (float)i / Rate;
                    float click = Mathf.Exp(-t * 90f) + 0.35f * Mathf.Exp(-t * 6f) * Mathf.Exp(-Mathf.Repeat(t, 0.11f) * 40f);
                    data[start + i] += click * (float)(rng.NextDouble() * 2 - 1) * 0.08f;
                }
            }
            return Finish("LobbyMurmur", data);
        }
```

(Match `Rate`'s actual name and `Finish`'s signature in the file; `CafeChatter` shows both.)

- [ ] **Step 4: Ambience**

In `AmbientAudio`: add `[SerializeField] float hallVolume = 0.32f;`, add `hall` to the sources line, create it in `Awake` with `hall = MakeLoop(ProceduralAudio.LobbyMurmur());`, and change `Update`'s fades to:

```csharp
            Fade(street, StreetLevel(area), k);
            Fade(interior, area == Area.Lobby || area == Area.Penthouse ? interiorVolume : area == Area.Elevator ? interiorVolume * 0.4f : area == Area.EmpireLobby ? interiorVolume * 0.5f : 0f, k);
            Fade(wind, area == Area.Terrace ? windVolume : area == Area.Penthouse ? windVolume * 0.15f : 0f, k);
            Fade(elevator, area == Area.Elevator ? elevatorVolume : 0f, k);
            Fade(hall, area == Area.EmpireLobby ? hallVolume : 0f, k);
```

with:

```csharp
        float StreetLevel(Area area)
        {
            switch (area)
            {
                case Area.Street: return streetVolume;
                case Area.Lobby:
                case Area.Shop: return streetVolume * 0.25f;
                case Area.Terrace: return streetVolume * 0.2f;
                case Area.EmpireLobby: return streetVolume * 0.12f;
                default: return 0f;
            }
        }
```

Update the class summary to mention the Empire State lobby's hall.

- [ ] **Step 5: Footstep echoes**

In `Footsteps` (add `using System.Collections;` and `using NycGame.World;`):

```csharp
        static readonly (float delay, float gain)[] HallEchoes = { (0.09f, 0.32f), (0.21f, 0.16f), (0.37f, 0.07f) };
        static readonly (float delay, float gain)[] NoEchoes = new (float, float)[0];

        /// <summary>Echoes of each step: none outdoors, three fading repeats off the Empire State lobby's marble (WebGL has no reverb).</summary>
        public static (float delay, float gain)[] Echoes(Area area) => area == Area.EmpireLobby ? HallEchoes : NoEchoes;
```

Add fields `AudioSource echo; AreaTracker tracker;`. In `Awake`, after the main source is set up: `tracker = GetComponent<AreaTracker>();` and a second child source `echo` configured like `source` but with `spatialBlend = 0f`. At the end of `Step`:

```csharp
            var area = tracker != null ? tracker.Current : Area.Street;
            foreach (var (delay, gain) in Echoes(area)) StartCoroutine(Echo(clips[index], volume * gain, delay));
```

and:

```csharp
        IEnumerator Echo(AudioClip clip, float volume, float delay)
        {
            yield return new WaitForSeconds(delay);
            echo.pitch = source.pitch * 0.96f;
            echo.PlayOneShot(clip, volume);
        }
```

- [ ] **Step 6: Camera and traffic**

`CameraZoom`'s area switch: add `case Area.EmpireLobby: target = Mathf.Min(target, 3.5f); break;`.
`TrafficAudio.AreaVolume`'s switch: add `case Area.EmpireLobby: return 0.15f;`.

- [ ] **Step 7: Run the tests** — all pass.

- [ ] **Step 8: Commit**

```
git add Assets/Game/Runtime/Audio/ProceduralAudio.cs Assets/Game/Runtime/Audio/AmbientAudio.cs Assets/Game/Runtime/Audio/Footsteps.cs Assets/Game/Runtime/Audio/TrafficAudio.cs Assets/Game/Runtime/Player/CameraZoom.cs Assets/Game/Tests/EditMode/FootstepsEchoTests.cs Assets/Game/Tests/EditMode/FootstepsEchoTests.cs.meta
git commit -m "Lobby murmur, marble footstep echoes and camera limits in the Empire State lobby"
```

---

## Task 8: Build World and play-mode checks

- [ ] **Step 1: Build World** and wait for it to finish. Check the Editor log for `[NYC]` warnings (probe bakes, landmark validation). Expected: none new.

- [ ] **Step 2: Exterior screenshots** — rerun `Builds/agent/capture_esb.cs` (from Task 4) and read each image. Fix anything wrong (mirrored text, inside-out quads, z-fighting at the deck ring, benches facing the wrong way) before going on.

- [ ] **Step 3: Ride and walk in**

1. Open Bootstrap (`AgentScripts/open_bootstrap.cs`), start play mode, wait 25 s.
2. Run `Builds/agent/limo_board.cs`, then `tap_skip.cs`, so the ride arrives at the Empire State stop.
3. Write `Builds/agent/esb_walk.cs`: teleport the player to the entrance (`EmpireLayout.Entrance` + 3 m east, facing west) with `PlayerController.Teleport`, wait 2 s, and report: whether the `EmpireLobby` scene is loaded, whether `DoorBlocker` is inactive, the player's `AreaTracker.Current` and the corgi's position.
4. Write `Builds/agent/esb_inside.cs`: teleport into the hall (x = Turnstile + 3, z = centre, facing west) and report the area (expected `EmpireLobby`), then capture three views with the capture pattern: the hall from the doors, the relief wall, an elevator bank.
5. Teleport back to the Meridian stop and confirm the lobby unloads and `DoorBlocker` is active again.
6. Night check: run `night_setup.cs`, recapture the aerial and the entrance. Expected: floodlit tiers from the 72nd floor, lit shopfronts, the marquee glow.
7. Read the console: no new exceptions (websockify port-in-use noise is known).

- [ ] **Step 4: Stop play mode, restore the Editor side effects by name, and commit the rebuilt world**

Stage the changed scenes (`Assets/Scenes/City.unity`, `Assets/Scenes/EmpireLobby.unity` and its meta, `ProjectSettings/EditorBuildSettings.asset` — this one is a wanted change, the build list), and the generated meshes, materials, textures and probes under `Assets/Game/Generated` that this stage created or changed, matching what earlier stages committed. Leave the usual side effects out.

```
git commit -m "Rebuild the world with the full-size Empire State Building and its lobby"
```

---

## Task 9: Handoff, web build and publish

- [ ] **Step 1: Update `HANDOFF.md`** — a new numbered item for Stage 2 (what was built, the new files, the lobby scene and streamer, the deviations above), mark Stage 2 done under "Planned next projects", and point section 7 at Stage 3 (express elevator to the 80th floor and the 86th-floor deck).

- [ ] **Step 2: Web build** — `unity command build run --project-path . --target WebGL --output-path WebBuild --confirm true` (about 20+ minutes; wait for `##utp ... PlayerBuildInfo` in the Editor log or `build status` Succeeded). Check `WebBuild/Build/WebBuild.data.unityweb`: stop and report if it's over 90 MB.

- [ ] **Step 3: Browser check** — serve `WebBuild` with `python -m http.server 8765` and run `python Builds/agent/web_check.py http://localhost:8765/ Builds/agent/web_check.png`. Expected: 0 errors.

- [ ] **Step 4: Publish** — copy `WebBuild/Build/*` into `docs/Build/` (never touch `docs/index.html` or `docs/TemplateData`), restore side effects, commit `HANDOFF.md` and `docs/Build`, and push to `main` (the push needs the approval card). Then run `Builds/agent/reimport_urp.cs`.

---

## Self-review

- **Spec coverage (Stage 2):** full-size exterior with real setbacks (Tasks 1, 3); every window, piers and mullions close up, three levels of detail (Task 3); a decorated street level with the Fifth Avenue entrance, marquee, flags (Task 4); the lobby with rose marble, the relief, the ceiling mural, brass elevators, security and turnstiles (Task 5); streamed in and out (Task 6); the hall sound and echoes (Task 7); verified in play mode and the browser, published (Tasks 8, 9). Stage 3 (the elevator ride and the deck) is out of scope; the lobby's elevator doors are decorative until then.
- **Type consistency:** `EmpireLayout.Tier` fields (`y0, y1, width, depth, firstFloor, floors`) are used the same way in `EmpireFacade`, `LandmarkBuilder.EmpireTiers` and the relief. `EmpireStateBuilder.Build(grid, sidewalk, root)` returns the `GameObject` that `AddStreamer` takes. `EmpireLobbyPlan.Hall` (not `Rect`, which would hide `UnityEngine.Rect`) is used everywhere. `Area.EmpireLobby` is added in Task 5, before the builder (Task 5) and the audio (Task 7) use it.
- **Known risks:** the detailed tiers are about 70k triangles at LOD0, shown only within about 750 m; if the frame rate drops on the web, raise `LodDetail`. The lobby's east wall leaves the door opening to the City scene's bronze screen, which is now built from solid boxes so it shows from both sides. The probe bake opens three scenes at once; if it runs out of memory, bake the lobby probe in its own pass.
