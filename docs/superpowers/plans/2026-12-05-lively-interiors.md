# Lively Interiors Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Furnish the Empire State's 102nd floor as a sky lounge and small observatory museum, and fill the Meridian lobby, the Empire State lobby, its 80th, 86th and 102nd floors and the eight walk-in shops with realistic Rocketbox people. Street-level shop windows and building entrances also show painted people.

**Architecture:**
- **102nd floor:** follows the existing plan/builder split. `EmpireTopFloorPlan` lists furniture (`PlanItem`) and exhibits, and `EmpireTopFloorBuilder` builds them with `DecoPieces`, `EmpireTopPieces` and the deck's telescope `Viewer`.
- **People data:** where people stand is plain data (`CrowdPlan`) owned by each interior's plan class and checked by one shared test helper. `CrowdSpawner` turns a plan into prefab instances.
- **People behaviour:** the runtime parts are a small `IndoorPerson`/`IndoorGroup` pair driven by three pure, unit-tested classes (`GroupTurns`, `LoopWalk`, `HeadTurn`).
- **Street windows:** the existing interior-mapped `InteriorWindow` shader gains a people layer sampled from a rendered `PeopleAtlas`.

**Tech Stack:** Unity 6000.6.11f1, URP, WebGL, Cinemachine 3, NUnit edit-mode tests, Microsoft Rocketbox (MIT), the `unity` CLI.

**Spec:** `docs/superpowers/specs/2026-12-05-lively-interiors-design.md`

## Global Constraints

- **Git hygiene:**
  - Commit author is `Anonymous <anonymous@example.com>`; no real name anywhere.
  - Stage by explicit path. Never `git checkout -- .` or any broad clean.
  - Never commit Editor side effects; restore each by name with `git restore <paths>`:
    - the Corgi, `Life/Anim`, `Guests/Anim` and `PlayerAnimator` controllers (unless an intended output);
    - the Awning1/2/4, Hair and Tie mats;
    - the `City_*` probes and `LobbyProbe`;
    - `PostProcess.asset` and its meta;
    - the TMP fallback font;
    - the belfast HDRI meta;
    - `ProjectSettings/*` (except a wanted `EditorBuildSettings` change);
    - `NYC_*.asset` and the URP global settings.
  - Leave `.vsconfig` and `NY-Life.slnx` untracked. Keep the `PenthouseProbe` and Empire probe changes.
- **Publishing:**
  - Don't overwrite `docs/index.html` or `docs/TemplateData`.
  - Pushing to main needs the approval card.
  - Run `Builds/agent/reimport_urp.cs` after publishing.
- **Working in Unity:**
  - Run compound shell commands as separate calls.
  - Don't edit Unity assets during a build. Run evals one at a time.
  - Eval scripts can run against stale assemblies straight after a refresh; verify before trusting results.
- **Assets and size:**
  - Assets must be CC0, MIT, or CC-BY with credit. Rocketbox is MIT; add new clips to `CREDITS.md`.
  - No file over 100 MB; the site stays under 1 GB.
  - Stop if the web data file passes 90 MB (73.7 MB now). If it passes 85 MB, shrink the people atlas to 1024×512.
- **Unchanged behaviour:**
  - The evening story, its clock and the party are unchanged.
  - Keep the 1.5 m walkway along the 102nd floor's glass (telescopes excepted) and the 2×2 m clear area at the sky car door.
  - No new point lights on the 102nd floor (four stay). URP allows at most 4 additional lights per object.
  - People never stand in the way of the story path: the Meridian aisle (x 412–418), the elevator landings, the Empire State queue, gates and express door, the gift pickup spots, and the telescope and binocular viewing spots.
- **People:**
  - Prefabs live under `Assets/Game/Generated/Life/Indoor/Person_<n>`.
  - Each has a `CapsuleCollider` (radius 0.25, height 1.75) on the Ignore Raycast layer, and its Animator uses `CullUpdateTransforms`.
  - Textures: the avatars' own at 1024; the outfit variants at 512.
- **Keep HANDOFF current.** It must also record the run fix (commit 7e01114).

### Commands (from the project root)

- **Recompile:** `unity command script eval --project-path . --file Builds/agent/refresh.cs`, then AwaitShell 40 s.
- **Tests:** `powershell -NoProfile -File Builds\agent\run_tests.ps1`. 382 pass at the start.
- **Build World:** `unity command script eval --project-path . --file Builds/agent/build_world.cs --timeout 600`, then check the Editor log for `[NYC] World built`.
- **Play mode:**
  1. `unity command script eval --project-path . --file AgentScripts/open_bootstrap.cs`
  2. `unity command editor.playmode start --project-path .`, then wait 25 s.
  3. `unity command script eval --project-path . --file AgentScripts/play_1_boot.cs`
  4. Run the scene's teleport and snapshot scripts.
  5. `unity command script eval --project-path . --file Builds/agent/release_keys.cs`
  6. `unity command editor.playmode stop --project-path .`

### Deviations from the spec (decided while planning)

- **Shop windows are already interior-mapped.** Part 3 adds a people layer to `InteriorWindow` rather than a new effect. Entrances get new interior-mapped glass.
- **Head counts:**

  | Interior | People | Spec |
  |---|---|---|
  | 102nd floor | 6 | 5 |
  | 86th floor | 10 | 8 |
  | 80th floor | 7 | — |
  | Empire State lobby | 10 | — |
  | Meridian lobby | 8 | — |
  | Shops | 1–2 each | — |

  The extra people fill the larger rooms. Every spot is tested clear.
- **No new streamer class.** The Meridian lobby's people are added to the existing `ShopInteriorStreamer`, using its 40/50 m distances, rather than an `IndoorCrowdStreamer` at 60 m. The Empire State interiors already stream as scenes.
- **102nd floor layout:**
  - The core sits east of centre, so the lounge is in the north-west and west, the exhibits are in the south strip, and the bar is on the core's west face. There is no "east half" observatory.
  - The three telescopes stand inside the walkway band at the north, east and south glass, 0.75 m from it.

---

## File Map

**102nd floor**
- Modify `Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs`: add `Items`, `Exhibits`, `Plaques`, `MapArea`, `MapPin`, `People`, `KeepClear`.
- Modify `Assets/Game/Editor/Empire/EmpireTopFloorBuilder.cs`: build furniture, exhibits, telescopes, plaques and people.
- Modify `Assets/Game/Editor/Empire/EmpireTopPieces.cs`: add `Telescope`, `MastModel`, `MapTable`, `Lectern`, `BarCounter`, `BarBack`.
- Modify `Assets/Game/Editor/Empire/EmpireTopLayout.cs`: add `Landing(Stop)` and `ViewerSpot(foot, yaw)`.
- Modify `Assets/Game/Editor/Empire/EmpireDeckBuilder.cs`: make `Viewer` internal with a noun; spawn people.
- Modify `Assets/Game/Runtime/World/Binoculars.cs`: add a `noun` field to the prompt.
- Modify `Assets/Game/Editor/Hero/PenthouseBuilder.cs`: make `Place` internal.
- Modify `Assets/Game/Editor/Look/MaterialLibrary.cs` and `ProceduralTextures.cs`: add `Mat.CityMap` and `CityMap(grid)`; give `InteriorWindow` the `_People` texture.

**People assets**
- Modify `Tools/Characters/fetch_assets.py`, `Assets/Game/Editor/Player/CharacterImport.cs` (loop words) and `CREDITS.md`.
- Modify `Assets/Game/Editor/Player/PlayerRigBuilder.cs`: make `InPlace` internal.
- Create `Assets/Game/Editor/Life/IndoorPeopleBuilder.cs`: 18 looks, outfit dyeing, two controllers.
- Create `Assets/Game/Editor/Life/PeopleAtlasBuilder.cs`: renders the 16-cell atlas.

**People at runtime**
- Create `Assets/Game/Runtime/Life/CrowdLogic.cs`: `GroupTurns`, `LoopWalk`, `HeadTurn` (pure).
- Create `Assets/Game/Runtime/Life/IndoorPerson.cs` and `Assets/Game/Runtime/Life/IndoorGroup.cs`.

**Placing people**
- Create `Assets/Game/Editor/Life/CrowdPlan.cs` and `Assets/Game/Editor/Life/CrowdSpawner.cs`.
- Modify `EmpireLobbyPlan.cs`, `EmpireGalleryPlan.cs` and `EmpireDeckPlan.cs` (`People`, `KeepClear`, deck `Doorways`), and their builders `EmpireLobbyBuilder.cs`, `EmpireGalleryBuilder.cs` and `EmpireDeckBuilder.cs` (spawn).
- Create `Assets/Game/Editor/Hero/MeridianLobbyPeople.cs`. Modify `HeroTowerBuilder.cs` (`BackWallZ` public) and `WorldBuilder.cs` (wiring).
- Create `Assets/Game/Editor/City/ShopCrowd.cs`. Modify `ShopBuilder.cs` (avoid list, customers).

**Street windows**
- Modify `Assets/Game/Shaders/InteriorWindow.shader` (people layer).
- Modify `Assets/Game/Editor/City/FacadeBuilder.cs` (shop glass flag, entrance glass) and `Assets/Game/Editor/Empire/EmpireStreetBuilder.cs` (flag).

**Tests**
- Create `CrowdLogicTests.cs`, `CrowdAsserts.cs`, `CrowdPlanTests.cs`, `InteriorPeopleTests.cs`, `IndoorPeopleAssetTests.cs`, `ShopCustomersTests.cs`, `WindowPeopleTests.cs`.
- Modify `EmpireTopFloorTests.cs` and `CharacterAssetTests.cs`.
- All under `Assets/Game/Tests/EditMode/`.

---

### Task 1: The 102nd floor's plan — furniture, exhibits, plaques, map area

**Files:**
- Modify: `Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs`
- Modify: `Assets/Game/Editor/Empire/EmpireTopLayout.cs` (add `Landing`, `ViewerSpot`)
- Test: `Assets/Game/Tests/EditMode/EmpireTopFloorTests.cs`

**Interfaces:**
- Produces:
  - `EmpireTopFloorPlan.Items(CityGrid) : PlanItem[]`
  - `enum ExhibitKind { MastCase, MapTable, Plaque, BarCounter, BarBack, Telescope }`
  - `struct Exhibit { kind, foot (world), yaw, size (local X by Z), height, text; Rect Footprint }`
  - `EmpireTopFloorPlan.Exhibits(CityGrid) : Exhibit[]`
  - `EmpireTopFloorPlan.Plaques : (string title, string body)[]`
  - `EmpireTopFloorPlan.MapArea(CityGrid) : Rect` and `MapAspect = 1.2f / 1.8f`
  - `EmpireTopFloorPlan.MapPin(CityGrid) : Vector2`
  - `EmpireTopLayout.Landing(Stop) : Rect`
  - `EmpireTopLayout.ViewerSpot(Vector3 foot, float yaw) : Rect`

Layout, relative to the centre `c` (415, −290). The room spans x c.x−10.45…c.x+10.45 and z c.y±9.25. The core spans x c.x+2…+8 and z c.y−3…+1. The sky door is at (421.4, −289), facing +Z.

- **North lounge** (facing Central Park):
  - rug centred (c.x−4.5, c.y+5), 4.6×3.6;
  - velvet sofa (c.x−4.5, c.y+3.7), yaw 0;
  - velvet armchairs at (c.x−6.5, c.y+5.4), yaw 90, and (c.x−2.5, c.y+5.4), yaw −90;
  - coffee table (c.x−4.5, c.y+5.4);
  - floor lamps at (c.x−7.6, c.y+3.6) and (c.x−1.4, c.y+3.6).
- **West window seats** (facing the Hudson):
  - leather armchairs at (c.x−7.8, c.y+0.2) and (c.x−7.8, c.y−2.2), yaw −90;
  - side table at (c.x−7.8, c.y−1);
  - lamp at (c.x−7.8, c.y+1.2).
- **Bar** on the core's west face:
  - back cabinet at (c.x+1.8, c.y−1), 3.2 long;
  - counter at (c.x+0.3, c.y−1), 3.2×0.6;
  - stools at x c.x−0.6, z c.y−2, −1 and 0.
- **Exhibits:**
  - mast case at (c.x−5, c.y−5.5);
  - map table at (c.x−1, c.y−5.5), 1.2×1.8;
  - three lecterns at (c.x+3.5/5/6.5, c.y−3.7), facing south.
- **Telescopes**, 0.75 m in from the glass:
  - north at (c.x, room.yMax−0.75);
  - east at (room.xMax−0.75, c.y−1);
  - south at (c.x, room.yMin+0.75).
- **Plants** 2.05 m in from each corner.

- [ ] **Step 1: Write the failing tests** (append to `EmpireTopFloorTests`)

```csharp
        static Rect[] Footprints(CityGrid g, bool withTelescopes)
        {
            var list = EmpireTopFloorPlan.Items(g).Where(i => i.Solid).Select(i => i.Footprint).ToList();
            list.AddRange(EmpireTopFloorPlan.Exhibits(g).Where(e => withTelescopes || e.kind != ExhibitKind.Telescope).Select(e => e.Footprint));
            return list.ToArray();
        }

        [Test]
        public void Furniture_KeepsTheWalkwayAlongTheGlass_TelescopesExcepted()
        {
            var g = Grid();
            var inside = EmpireTopLayout.Shrink(EmpireTopLayout.TopRoom(g), 1.5f);
            foreach (var f in Footprints(g, false))
                Assert.IsTrue(inside.Contains(f.min) && inside.Contains(f.max), $"{f} stands in the walkway");
            var room = EmpireTopLayout.TopRoom(g);
            foreach (var t in EmpireTopFloorPlan.Exhibits(g).Where(e => e.kind == ExhibitKind.Telescope))
            {
                var p = new Vector2(t.foot.x, t.foot.z);
                float toGlass = Mathf.Min(p.x - room.xMin, room.xMax - p.x, p.y - room.yMin, room.yMax - p.y);
                Assert.That(toGlass, Is.InRange(0.5f, 1f), "telescopes stand at the glass");
            }
        }

        [Test]
        public void Furniture_LeavesTheCore_TheSkyDoor_AndEachOther_Clear()
        {
            var g = Grid();
            var feet = Footprints(g, true);
            var core = EmpireTopLayout.TopCore(g);
            var door = EmpireTopLayout.Landing(EmpireTopLayout.Sky(g)[1]);
            Assert.GreaterOrEqual(door.width, 2f);
            Assert.GreaterOrEqual(door.height, 2f);
            for (int i = 0; i < feet.Length; i++)
            {
                Assert.IsFalse(feet[i].Overlaps(core), $"{feet[i]} is in the core");
                Assert.IsFalse(feet[i].Overlaps(door), $"{feet[i]} blocks the sky car door");
                for (int j = i + 1; j < feet.Length; j++) Assert.IsFalse(feet[i].Overlaps(feet[j]), $"{feet[i]} overlaps {feet[j]}");
            }
        }

        [Test]
        public void YouCanStillWalkRoundTheCore_PastTheFurniture()
        {
            var g = Grid();
            var feet = Footprints(g, true);
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            foreach (var p in new[]
            {
                new Vector2(core.center.x, (core.yMin + room.yMin) * 0.5f), new Vector2(core.center.x, (core.yMax + room.yMax) * 0.5f),
                new Vector2((core.xMin + room.xMin) * 0.5f, core.center.y), new Vector2((core.xMax + room.xMax) * 0.5f, core.center.y),
            })
                Assert.IsFalse(feet.Any(f => f.Contains(p)), p.ToString());
        }

        [Test]
        public void TheMuseum_HasThreePlaques_ATelescopePerView_AndAMapOfTheCity()
        {
            var g = Grid();
            var ex = EmpireTopFloorPlan.Exhibits(g);
            Assert.AreEqual(3, ex.Count(e => e.kind == ExhibitKind.Plaque));
            Assert.AreEqual(3, ex.Count(e => e.kind == ExhibitKind.Telescope));
            Assert.AreEqual(1, ex.Count(e => e.kind == ExhibitKind.MastCase));
            Assert.AreEqual(1, ex.Count(e => e.kind == ExhibitKind.MapTable));
            foreach (var e in ex.Where(e => e.kind == ExhibitKind.Plaque))
                Assert.IsFalse(string.IsNullOrEmpty(EmpireTopFloorPlan.Plaques[e.text].body));
            var map = EmpireTopFloorPlan.MapArea(g);
            Assert.AreEqual(EmpireTopFloorPlan.MapAspect, map.width / map.height, 1e-3f);
            var city = HorizonPlan.CityRect(g);
            Assert.IsTrue(map.Contains(city.min) && map.Contains(city.max), "the whole city is on the map");
            var pin = EmpireTopFloorPlan.MapPin(g);
            Assert.That(pin.x, Is.InRange(0f, 1f));
            Assert.That(pin.y, Is.InRange(0f, 1f));
        }
```

- [ ] **Step 2: Run the tests to verify they fail**

Recompile, then run the tests. Expected: compile errors for `Items`, `Exhibits`, `ExhibitKind`, `Landing` and the others.

- [ ] **Step 3: Add `Landing` and `ViewerSpot` to `EmpireTopLayout`** (next to `Footprint`)

```csharp
        /// <summary>The 2.4 x 2 m of floor outside a car's doorway that must stay clear.</summary>
        public static Rect Landing(Stop s) => Footprint(s.Doorway + s.DoorNormal * 1f, s.doorYaw, 2.4f, 2f);

        /// <summary>Where someone stands to use a viewer (binoculars or telescope) at <paramref name="foot"/> looking along <paramref name="yaw"/>.</summary>
        public static Rect ViewerSpot(Vector3 foot, float yaw) =>
            Footprint(foot - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.45f, yaw, 1f, 1f);
```

- [ ] **Step 4: Implement the plan** (add to `EmpireTopFloorPlan`; update the class summary to mention the lounge, the bar, the museum and the telescopes)

```csharp
        public enum ExhibitKind { MastCase, MapTable, Plaque, BarCounter, BarBack, Telescope }

        /// <summary>One code-built piece: <see cref="foot"/> is world space at floor level, <see cref="size"/> local X by local Z.</summary>
        public struct Exhibit
        {
            public ExhibitKind kind;
            public Vector3 foot;
            public float yaw;
            public Vector2 size;
            public float height;
            public int text;
            public Rect Footprint => L.Footprint(foot, yaw, size.x, size.y);
        }

        public static readonly (string title, string body)[] Plaques =
        {
            ("OPENED 1931", "Built in just 410 days, the Empire State Building opened on May 1, 1931, and stood as the tallest building in the world for nearly forty years."),
            ("A MAST FOR AIRSHIPS", "The spire above this room was designed as a mooring mast for dirigibles. The winds this high made docking too dangerous, and the idea was abandoned."),
            ("THE 102ND FLOOR", "This small glass room, 1,250 feet above Fifth Avenue, is the building's highest observatory. On a clear day you can see five states."),
        };

        public const float MapAspect = 1.2f / 1.8f;

        /// <summary>The world area the map table shows: Manhattan from below its tip to the top of the park, at the table's shape.</summary>
        public static Rect MapArea(CityGrid g)
        {
            var city = HorizonPlan.CityRect(g);
            float z0 = HorizonPlan.TipZ(g) - 300f, z1 = HorizonPlan.Park(g).yMax + 200f;
            float h = z1 - z0, w = h * MapAspect;
            return new Rect(city.center.x - w * 0.5f, z0, w, h);
        }

        /// <summary>Where the Empire State falls on the map, 0-1 each way.</summary>
        public static Vector2 MapPin(CityGrid g) => Rect.PointToNormalized(MapArea(g), EmpireLayout.Center(g));

        public static PlanItem[] Items(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var room = L.TopRoom(g);
            float x = c.x, z = c.y;
            var sofa = new Vector2(1.58f, 0.66f);
            var arm = new Vector2(0.85f, 0.77f);
            var lamp = new Vector2(0.4f, 0.4f);
            var stool = new Vector2(0.5f, 0.5f);
            var plant = new Vector2(0.5f, 0.5f);
            PlanItem P(Prop p, float px, float pz, float yaw, Vector2 s, float h) => new PlanItem(PieceKind.Prop, p, new Vector3(px, 0f, pz), yaw, s, h);
            PlanItem K(PieceKind k, float px, float pz, Vector2 s, float h) => new PlanItem(k, Prop.Planter, new Vector3(px, 0f, pz), 0f, s, h);
            return new[]
            {
                // North lounge, facing Central Park.
                K(PieceKind.Rug, x - 4.5f, z + 5f, new Vector2(4.6f, 3.6f), 0f),
                P(Prop.SofaVelvet, x - 4.5f, z + 3.7f, 0f, sofa, 0.8f),
                P(Prop.ArmChairVelvet, x - 6.5f, z + 5.4f, 90f, arm, 1.07f),
                P(Prop.ArmChairVelvet, x - 2.5f, z + 5.4f, -90f, arm, 1.07f),
                K(PieceKind.CoffeeTable, x - 4.5f, z + 5.4f, new Vector2(1.2f, 0.6f), 0.42f),
                K(PieceKind.FloorLamp, x - 7.6f, z + 3.6f, lamp, 1.6f),
                K(PieceKind.FloorLamp, x - 1.4f, z + 3.6f, lamp, 1.6f),
                // Window seats facing the Hudson.
                P(Prop.ArmChairLeather, x - 7.8f, z + 0.2f, -90f, arm, 1.07f),
                P(Prop.ArmChairLeather, x - 7.8f, z - 2.2f, -90f, arm, 1.07f),
                P(Prop.SideTable, x - 7.8f, z - 1f, -90f, new Vector2(0.55f, 0.45f), 0.55f),
                K(PieceKind.FloorLamp, x - 7.8f, z + 1.2f, lamp, 1.6f),
                // Stools at the bar.
                P(Prop.BarStool, x - 0.6f, z - 2f, 0f, stool, 0.78f),
                P(Prop.BarStool, x - 0.6f, z - 1f, 0f, stool, 0.78f),
                P(Prop.BarStool, x - 0.6f, z, 0f, stool, 0.78f),
                // Plants in the corners.
                P(Prop.PottedPlant, room.xMin + 2.05f, room.yMax - 2.05f, 0f, plant, 1.25f),
                P(Prop.PottedPlant, room.xMax - 2.05f, room.yMax - 2.05f, 90f, plant, 1.25f),
                P(Prop.PottedPlant, room.xMin + 2.05f, room.yMin + 2.05f, 180f, plant, 1.25f),
                P(Prop.PottedPlant, room.xMax - 2.05f, room.yMin + 2.05f, 270f, plant, 1.25f),
            };
        }

        public static Exhibit[] Exhibits(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var room = L.TopRoom(g);
            float y = L.TopFloorY;
            Exhibit E(ExhibitKind k, float x, float z, float yaw, float w, float d, float h, int text = 0) =>
                new Exhibit { kind = k, foot = new Vector3(x, y, z), yaw = yaw, size = new Vector2(w, d), height = h, text = text };
            return new[]
            {
                E(ExhibitKind.MastCase, c.x - 5f, c.y - 5.5f, 0f, 1.4f, 1.4f, EmpireTopPieces.PlinthHeight + EmpireTopPieces.CaseHeight + 0.08f),
                E(ExhibitKind.MapTable, c.x - 1f, c.y - 5.5f, 0f, 1.2f, 1.8f, 0.92f),
                E(ExhibitKind.Plaque, c.x + 3.5f, c.y - 3.7f, 180f, 0.6f, 0.4f, 1.15f, 0),
                E(ExhibitKind.Plaque, c.x + 5f, c.y - 3.7f, 180f, 0.6f, 0.4f, 1.15f, 1),
                E(ExhibitKind.Plaque, c.x + 6.5f, c.y - 3.7f, 180f, 0.6f, 0.4f, 1.15f, 2),
                E(ExhibitKind.BarBack, c.x + 1.8f, c.y - 1f, -90f, 3.2f, 0.4f, 0.95f),
                E(ExhibitKind.BarCounter, c.x + 0.3f, c.y - 1f, -90f, 3.2f, 0.6f, 1.1f),
                E(ExhibitKind.Telescope, c.x, room.yMax - 0.75f, 0f, 0.8f, 0.8f, 1.8f),
                E(ExhibitKind.Telescope, room.xMax - 0.75f, c.y - 1f, 90f, 0.8f, 0.8f, 1.8f),
                E(ExhibitKind.Telescope, c.x, room.yMin + 0.75f, 180f, 0.8f, 0.8f, 1.8f),
            };
        }
```

- [ ] **Step 5: Recompile and run the tests**

Expected: all pass, 386 tests. If an overlap or walkway assertion fails, move the named piece by the smallest amount that clears it, and keep the layout above in spirit.

- [ ] **Step 6: Commit**

```bash
git add Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs Assets/Game/Editor/Empire/EmpireTopLayout.cs Assets/Game/Tests/EditMode/EmpireTopFloorTests.cs
git commit -m "feat: plan the 102nd floor's sky lounge, bar, museum and telescopes"
```

---

### Task 2: Build the 102nd floor's furniture, exhibits and telescopes

**Files:**
- Modify: `Assets/Game/Editor/Empire/EmpireTopPieces.cs`
- Modify: `Assets/Game/Editor/Empire/EmpireTopFloorBuilder.cs`
- Modify: `Assets/Game/Editor/Empire/EmpireDeckBuilder.cs` (make `Viewer` internal, add `noun`)
- Modify: `Assets/Game/Runtime/World/Binoculars.cs`
- Modify: `Assets/Game/Editor/Hero/PenthouseBuilder.cs:141` (`static void Place` becomes `internal static void Place`)
- Modify: `Assets/Game/Editor/Look/MaterialLibrary.cs` and `Assets/Game/Editor/Look/ProceduralTextures.cs`
- Test: `Assets/Game/Tests/EditMode/EmpireTopFloorTests.cs`

**Interfaces:**
- Consumes: Task 1's `Items`, `Exhibits`, `Plaques` and `MapPin`.
- Produces:
  - `EmpireDeckBuilder.Viewer(Transform parent, string name, Vector3 foot, float yaw, string noun = "binoculars")`, internal;
  - `Mat.CityMap`;
  - `ProceduralTextures.CityMap(CityGrid)`;
  - `EmpireTopPieces.Telescope/MastModel/MapTable/Lectern/BarCounter/BarBack`.

- [ ] **Step 1: Write the failing tests** (append to `EmpireTopFloorTests`)

```csharp
        [Test]
        public void ATelescope_SaysTelescope()
        {
            var go = new GameObject("T");
            try
            {
                var b = go.AddComponent<NycGame.World.Binoculars>();
                SerializedTools.Set(b, "noun", "telescope");
                Assert.AreEqual("Look through the telescope", b.Prompt);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheMuseumPieces_AreBuilt()
        {
            var mm = new MatMesh();
            var foot = new Vector3(0f, 381f, 0f);
            EmpireTopPieces.Telescope(mm, foot, 0f);
            EmpireTopPieces.MastModel(mm, foot);
            EmpireTopPieces.MapTable(mm, foot, new Vector2(0.5f, 0.5f));
            EmpireTopPieces.Lectern(mm, foot, 180f);
            EmpireTopPieces.BarCounter(mm, foot, -90f, 3.2f, 1.1f);
            EmpireTopPieces.BarBack(mm, foot, -90f, 3.2f, 0.95f);
            Assert.Greater(mm[Mat.Brass].VertexCount, 0);
            Assert.AreEqual(4, mm[Mat.CityMap].VertexCount, "one map quad");
        }

        [Test]
        public void TheCityMap_ShowsWaterLandAndPark()
        {
            var tex = ProceduralTextures.CityMap(Grid());
            Assert.AreEqual(512, tex.width);
            Assert.AreEqual(768, tex.height);
            var colours = new System.Collections.Generic.HashSet<Color32>();
            for (int y = 0; y < tex.height; y += 16) for (int x = 0; x < tex.width; x += 16) colours.Add(tex.GetPixel(x, y));
            Assert.GreaterOrEqual(colours.Count, 4, "water, land, park, city blocks and streets");
        }
```

- [ ] **Step 2: Run the tests to verify they fail**

Expected: compile errors (`noun`, `Telescope`, `Mat.CityMap`, `CityMap`).

- [ ] **Step 3: Add the telescope noun to `Binoculars`**

Replace line 24 and add the field next to `view`:

```csharp
        [SerializeField] string noun = "binoculars";
```
```csharp
        public string Prompt => InUse ? $"Step back from the {noun}" : $"Look through the {noun}";
```

In `EmpireDeckBuilder`, change the method header to `internal static void Viewer(Transform parent, string name, Vector3 foot, float yaw, string noun = "binoculars")`. Replace its last line with:

```csharp
            var binoculars = go.AddComponent<Binoculars>();
            SerializedTools.Set(binoculars, "view", cam);
            SerializedTools.Set(binoculars, "noun", noun);
```

In `PenthouseBuilder.cs:141`, change `static void Place(` to `internal static void Place(`.

- [ ] **Step 4: Add the map material and texture**

`MaterialLibrary.cs`: in the `Mat` enum, after `FarWater, FarLand, FarPark,` add:

```csharp
        // Empire State 102nd floor
        CityMap,
```

In the material switch, next to `case Mat.SepiaPhoto:`, add:

```csharp
                case Mat.CityMap: m = AlbedoSmooth(ProceduralTextures.CityMap(WorldBuilder.Layout.CreateGrid()), Color.white, 0.7f); break;
```

`ProceduralTextures.cs` (needs `using System.Linq;` and `using NycGame.City;` if missing):

```csharp
        /// <summary>The city from above for the 102nd floor's map table, north up: water, far land, the park, blocks and streets.</summary>
        public static Texture2D CityMap(CityGrid g)
        {
            const int w = 512, h = 768;
            var area = EmpireTopFloorPlan.MapArea(g);
            var streets = g.StreetRects().ToList();
            var water = new Color(0.32f, 0.45f, 0.5f);
            var land = new Color(0.84f, 0.78f, 0.62f);
            var park = new Color(0.48f, 0.6f, 0.38f);
            var block = new Color(0.66f, 0.58f, 0.46f);
            var street = new Color(0.93f, 0.89f, 0.78f);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(area.xMin + (x + 0.5f) / w * area.width, area.yMin + (y + 0.5f) / h * area.height);
                Color c;
                switch (HorizonPlan.At(g, p))
                {
                    case HorizonPlan.Surface.Water: c = water; break;
                    case HorizonPlan.Surface.Park: c = park; break;
                    case HorizonPlan.Surface.City: c = streets.Any(r => r.Contains(p)) ? street : block; break;
                    default: c = land; break;
                }
                px[y * w + x] = c;
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "CityMap" };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
```

- [ ] **Step 5: Add the pieces to `EmpireTopPieces`** (update the class summary to "the 80th, 86th and 102nd floors")

```csharp
        /// <summary>A brass telescope on a walnut tripod looking along local +Z, its eyepiece at <see cref="EyeHeight"/>.</summary>
        public static void Telescope(MatMesh mm, Vector3 foot, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward;
            var hub = foot + Vector3.up * (EyeHeight - 0.22f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                var toe = foot + (r * Mathf.Sin(a) + f * Mathf.Cos(a)) * 0.38f;
                var along = (hub - toe).normalized;
                var side = Vector3.Cross(along, Vector3.up).normalized;
                mm[Mat.WalnutPanel].AddOrientedBox((hub + toe) * 0.5f, side, along, Vector3.Cross(side, along), new Vector3(0.04f, Vector3.Distance(hub, toe), 0.04f), 0, 1f);
            }
            mm[Mat.Brass].AddOrientedBox(hub + Vector3.up * 0.05f, r, Vector3.up, f, new Vector3(0.1f, 0.1f, 0.1f), 0, 1f);
            var tilt = Quaternion.AngleAxis(-6f, r);
            Vector3 up = tilt * Vector3.up, fwd = tilt * f;
            var mid = foot + Vector3.up * (EyeHeight - 0.08f) + fwd * 0.18f;
            mm[Mat.Brass].AddOrientedBox(mid, r, up, fwd, new Vector3(0.11f, 0.11f, 0.8f), 0, 1f);
            mm[Mat.Brass].AddOrientedBox(mid + fwd * 0.36f, r, up, fwd, new Vector3(0.15f, 0.15f, 0.12f), 0, 1f);
            mm[Mat.Black].AddOrientedBox(mid + fwd * 0.425f, r, up, fwd, new Vector3(0.13f, 0.13f, 0.01f), 0, 1f);
            mm[Mat.Black].AddOrientedBox(foot + Vector3.up * EyeHeight - f * 0.2f, r, up, fwd, new Vector3(0.04f, 0.04f, 0.1f), 0, 1f);
        }

        /// <summary>The 1931 mooring-mast scheme in miniature for <see cref="ModelCase"/>: the crown's top, the mast and an airship tied to it.</summary>
        public static void MastModel(MatMesh mm, Vector3 foot)
        {
            var b = foot + Vector3.up * (PlinthHeight + 0.04f) + Vector3.left * 0.2f;
            mm.Box(Mat.MarbleWhite, b + Vector3.up * 0.15f, new Vector3(0.5f, 0.3f, 0.36f), 1f);
            mm.Box(Mat.MarbleWhite, b + Vector3.up * 0.36f, new Vector3(0.36f, 0.12f, 0.26f), 1f);
            mm[Mat.BrushedSteel].AddCylinder(b + Vector3.up * 0.42f, 0.07f, 0.55f, 10, 0, 1f);
            mm[Mat.BrushedSteel].AddCylinder(b + Vector3.up * 0.97f, 0.03f, 0.3f, 8, 0, 1f, 0.1f);
            var nose = b + Vector3.up * 1.22f + Vector3.right * 0.03f;
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                DecoPieces.Sphere(mm, Mat.BrushedSteel, nose + Vector3.right * (0.12f + t * 0.5f), 0.02f + 0.1f * Mathf.Sin(Mathf.Lerp(0.35f, 2.9f, t)), 4, 8);
            }
            mm.Box(Mat.BrushedSteel, nose + Vector3.right * 0.66f, new Vector3(0.1f, 0.18f, 0.01f), 1f);
            mm.Box(Mat.BrushedSteel, nose + Vector3.right * 0.66f, new Vector3(0.1f, 0.01f, 0.18f), 1f);
            mm.Box(Mat.Black, nose + Vector3.right * 0.015f, new Vector3(0.05f, 0.005f, 0.005f), 1f);
        }

        /// <summary>A walnut table with the city map under glass, north along +Z, and a gold pin at <paramref name="pin"/> (0-1 across the map).</summary>
        public static void MapTable(MatMesh mm, Vector3 foot, Vector2 pin)
        {
            const float w = 1.2f, d = 1.8f, h = 0.86f;
            mm.Box(Mat.WalnutPanel, foot + Vector3.up * (h * 0.5f), new Vector3(w, h, d), 1f);
            mm.Box(Mat.Brass, foot + Vector3.up * (h + 0.015f), new Vector3(w + 0.04f, 0.03f, d + 0.04f), 1f);
            float y = foot.y + h + 0.032f, x0 = foot.x - w * 0.5f + 0.05f, x1 = foot.x + w * 0.5f - 0.05f, z0 = foot.z - d * 0.5f + 0.05f, z1 = foot.z + d * 0.5f - 0.05f;
            mm.Quad(Mat.CityMap, new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), new Vector3(x0, y, z0), new Vector2(0f, 1f), new Vector2(1f, 0f));
            mm[Mat.Gold].AddCylinder(new Vector3(Mathf.Lerp(x0, x1, pin.x), y, Mathf.Lerp(z0, z1, pin.y)), 0.012f, 0.06f, 8, 0, 1f, 0.03f);
            mm.Box(Mat.ClearGlass, foot + Vector3.up * (h + 0.045f), new Vector3(w, 0.01f, d), 1f);
        }

        /// <summary>The slope of a <see cref="Lectern"/>'s top: tilted up towards the reader standing on local +Z.</summary>
        public static Quaternion LecternTilt(float yaw) => Quaternion.AngleAxis(35f, Quaternion.Euler(0f, yaw, 0f) * Vector3.right) * Quaternion.Euler(0f, yaw, 0f);
        public const float LecternTop = 1.06f;

        /// <summary>A walnut lectern with a sloping brass plate, read from local +Z.</summary>
        public static void Lectern(MatMesh mm, Vector3 foot, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + Vector3.up * 0.5f, r, Vector3.up, f, new Vector3(0.36f, 1f, 0.22f), 0, 1f);
            var tilt = LecternTilt(yaw);
            Vector3 pu = tilt * Vector3.up, pf = tilt * Vector3.forward;
            var top = foot + Vector3.up * LecternTop;
            mm[Mat.WalnutPanel].AddOrientedBox(top, r, pu, pf, new Vector3(0.56f, 0.04f, 0.4f), 0, 1f);
            mm[Mat.Brass].AddOrientedBox(top + pu * 0.022f, r, pu, pf, new Vector3(0.5f, 0.005f, 0.34f), 0, 1f);
        }

        /// <summary>A walnut bar front with a black marble top, a brass foot rail and glasses, <paramref name="length"/> along local X, served from local -Z.</summary>
        public static void BarCounter(MatMesh mm, Vector3 foot, float yaw, float length, float height)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward, up = Vector3.up;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + up * (height * 0.5f - 0.03f), r, up, f, new Vector3(length, height - 0.06f, 0.5f), 0, 1f);
            mm[Mat.MarbleBlack].AddOrientedBox(foot + up * (height - 0.03f) + f * 0.04f, r, up, f, new Vector3(length + 0.08f, 0.06f, 0.6f), 0, 1f);
            mm[Mat.Brass].AddOrientedBox(foot + up * 0.22f + f * 0.36f, r, up, f, new Vector3(length, 0.04f, 0.04f), 0, 1f);
            for (float x = -length * 0.5f + 0.4f; x < length * 0.5f - 0.2f; x += 0.7f)
                mm[Mat.ClearGlass].AddCylinder(foot + up * height + r * x - f * 0.1f, 0.035f, 0.12f, 8, 0, 1f);
        }

        /// <summary>A back cabinet against the wall with lit bottle shelves above it, <paramref name="length"/> along local X, facing local +Z.</summary>
        public static void BarBack(MatMesh mm, Vector3 foot, float yaw, float length, float height)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 r = turn * Vector3.right, f = turn * Vector3.forward, up = Vector3.up;
            mm[Mat.WalnutPanel].AddOrientedBox(foot + up * (height * 0.5f), r, up, f, new Vector3(length, height, 0.4f), 0, 1f);
            mm[Mat.MarbleBlack].AddOrientedBox(foot + up * (height + 0.02f), r, up, f, new Vector3(length + 0.04f, 0.04f, 0.44f), 0, 1f);
            DecoPieces.BackBar(mm, foot + up * (height + 0.04f) - f * 0.05f, yaw, length, 1.6f, 11);
        }
```

- [ ] **Step 6: Build it all in `EmpireTopFloorBuilder.Build`**

Insert before the `var lights = ...` line:

```csharp
            var furniture = new GameObject("Furniture").transform;
            furniture.SetParent(root, false);
            var pieceColliders = new GameObject("FurnitureColliders").transform;
            pieceColliders.SetParent(root, false);
            pieceColliders.gameObject.isStatic = true;
            var decor = new MatMesh();
            foreach (var item in EmpireTopFloorPlan.Items(grid)) PenthouseBuilder.Place(item, decor, furniture, pieceColliders, y0, top);

            var telescopes = new GameObject("Telescopes").transform;
            telescopes.SetParent(root, false);
            int n = 0;
            foreach (var e in EmpireTopFloorPlan.Exhibits(grid))
            {
                switch (e.kind)
                {
                    case EmpireTopFloorPlan.ExhibitKind.Telescope:
                        EmpireTopPieces.Telescope(decor, e.foot, e.yaw);
                        EmpireDeckBuilder.Viewer(telescopes, $"Telescope_{n++}", e.foot, e.yaw, "telescope");
                        continue;
                    case EmpireTopFloorPlan.ExhibitKind.MastCase: EmpireTopPieces.ModelCase(decor, e.foot); EmpireTopPieces.MastModel(decor, e.foot); break;
                    case EmpireTopFloorPlan.ExhibitKind.MapTable: EmpireTopPieces.MapTable(decor, e.foot, EmpireTopFloorPlan.MapPin(grid)); break;
                    case EmpireTopFloorPlan.ExhibitKind.Plaque: EmpireTopPieces.Lectern(decor, e.foot, e.yaw); Plaque(root, e); break;
                    case EmpireTopFloorPlan.ExhibitKind.BarCounter: EmpireTopPieces.BarCounter(decor, e.foot, e.yaw, e.size.x, e.height); break;
                    case EmpireTopFloorPlan.ExhibitKind.BarBack: EmpireTopPieces.BarBack(decor, e.foot, e.yaw, e.size.x, e.height); break;
                }
                var f = e.Footprint;
                var box = pieceColliders.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(f.center.x, y0 + e.height * 0.5f, f.center.y);
                box.size = new Vector3(f.width, e.height, f.height);
            }
            decor.CreateObject("TopFloorDecor", root, $"{EmpireStateBuilder.MeshFolder}/TopFloorDecor.asset");
```

Add this method to the class (it needs `using TMPro;`):

```csharp
        /// <summary>The plaque's title and text on its lectern's brass plate, read from the lectern's front.</summary>
        static void Plaque(Transform root, EmpireTopFloorPlan.Exhibit e)
        {
            var (title, body) = EmpireTopFloorPlan.Plaques[e.text];
            var tilt = EmpireTopPieces.LecternTilt(e.yaw);
            Vector3 pu = tilt * Vector3.up, pf = tilt * Vector3.forward;
            var go = new GameObject($"Plaque_{e.text}");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(e.foot + Vector3.up * EmpireTopPieces.LecternTop + pu * 0.03f, Quaternion.LookRotation(-pu, -pf));
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = $"<b><size=140%>{title}</size></b>\n{body}";
            tmp.fontSize = 0.22f;
            tmp.alignment = TextAlignmentOptions.Top;
            tmp.color = new Color(0.16f, 0.1f, 0.05f);
            tmp.rectTransform.sizeDelta = new Vector2(0.46f, 0.3f);
        }
```

- [ ] **Step 7: Recompile and run the tests**

Expected: all pass (389).

- [ ] **Step 8: Build only the 102nd scene and look at it**

Write `Builds/agent/build_top.cs` (git-ignored) that calls the private `WorldBuilder.BuildEmpireTopScene` by reflection. Run it, open `Assets/Game/Scenes/Empire102.unity`, and take Scene-view snapshots from the sky door looking north-west and south-west. Check:
- the map quad faces up and north is up;
- the plaque text is readable from the south and sits on the plate;
- the telescope tubes stay inside the glass;
- the bar's bottle shelves sit against the core.

Fix any of these in the piece code, then rebuild.

- [ ] **Step 9: Commit**

```bash
git add Assets/Game/Editor/Empire/EmpireTopPieces.cs Assets/Game/Editor/Empire/EmpireTopFloorBuilder.cs Assets/Game/Editor/Empire/EmpireDeckBuilder.cs Assets/Game/Runtime/World/Binoculars.cs Assets/Game/Editor/Hero/PenthouseBuilder.cs Assets/Game/Editor/Look/MaterialLibrary.cs Assets/Game/Editor/Look/ProceduralTextures.cs Assets/Game/Tests/EditMode/EmpireTopFloorTests.cs
git commit -m "feat: furnish the 102nd floor with a lounge, bar, museum and telescopes"
```

Don't commit the Empire102 scene or generated meshes yet; Build World in Task 12 regenerates them.

---

### Task 3: Rocketbox clips for indoor people

**Files:**
- Modify: `Tools/Characters/fetch_assets.py:32-35`
- Modify: `Assets/Game/Editor/Player/CharacterImport.cs:18`
- Modify: `Assets/Game/Tests/EditMode/CharacterAssetTests.cs:15`
- Modify: `CREDITS.md`

**Interfaces:**
- Produces these clip FBXs at `CharacterImport.AnimationFbx(name)`, all humanoid loops:
  - `m_idle_neutral_02`, `m_gestic_talk_neutral_01`, `m_gestic_talk_neutral_02`, `m_gestic_listen_neutral_01`, `m_gestic_listen_neutral_02`, `m_cell_phone_textmessage`, `m_idle_look_around_01`, `m_drink_idle`;
  - the same eight with `f_` instead of `m_`;
  - `f_hold_bag_idle_01`, `f_walk_neutral_01`.

- [ ] **Step 1: Write the failing test.** Replace the `Loops` array in `CharacterAssetTests`:

```csharp
        static readonly string[] Loops =
        {
            "m_idle_neutral_01", "m_walk_neutral_01", "m_run_neutral_01", "m_claphands_01", "f_idle_neutral_01", "f_claphands_01",
            "m_idle_neutral_02", "m_gestic_talk_neutral_01", "m_gestic_talk_neutral_02", "m_gestic_listen_neutral_01", "m_gestic_listen_neutral_02",
            "m_cell_phone_textmessage", "m_idle_look_around_01", "m_drink_idle",
            "f_idle_neutral_02", "f_gestic_talk_neutral_01", "f_gestic_talk_neutral_02", "f_gestic_listen_neutral_01", "f_gestic_listen_neutral_02",
            "f_cell_phone_textmessage", "f_idle_look_around_01", "f_drink_idle", "f_hold_bag_idle_01", "f_walk_neutral_01",
        };
```

- [ ] **Step 2: Run the tests.** Expected: `RocketboxClips_AreHumanoidLoops` fails (null clip).

- [ ] **Step 3: Fetch the clips.** In `fetch_assets.py`:

```python
CLIPS = {
    "all_animations_max_motextr_static": [
        "m_idle_neutral_01", "m_claphands_01", "f_idle_neutral_01", "f_claphands_01",
        "m_idle_neutral_02", "m_gestic_talk_neutral_01", "m_gestic_talk_neutral_02", "m_gestic_listen_neutral_01",
        "m_gestic_listen_neutral_02", "m_cell_phone_textmessage", "m_idle_look_around_01", "m_drink_idle",
        "f_idle_neutral_02", "f_gestic_talk_neutral_01", "f_gestic_talk_neutral_02", "f_gestic_listen_neutral_01",
        "f_gestic_listen_neutral_02", "f_cell_phone_textmessage", "f_idle_look_around_01", "f_drink_idle", "f_hold_bag_idle_01",
    ],
    "all_animations_max_motextr_xy": ["m_walk_neutral_01", "m_run_neutral_01", "f_walk_neutral_01"],
}
```

Read the script's argument handling, then run it so it downloads only what is missing (for example `python Tools/Characters/fetch_assets.py`). Check that the 18 new `.fbx` files are in `Assets/ThirdParty/Rocketbox/Animations/`.

In `CharacterImport.cs:18`:

```csharp
        static readonly string[] LoopWords = { "idle", "walk", "run", "trot", "clap", "loop", "gestic", "cell_phone" };
```

- [ ] **Step 4: Import and run the tests.** Recompile (the refresh imports the FBXs through `CharacterImport`), then run the tests. Expected: all pass.

- [ ] **Step 5: Credit.** In `CREDITS.md`, under the Rocketbox entry, add a line listing the new clips: "Indoor people: idle, talk, listen, phone, look-around, drink, bag and walk clips from Microsoft Rocketbox (MIT)".

- [ ] **Step 6: Commit** the script, the import code, the test, `CREDITS.md`, and the new FBXs with their `.meta` files under `Assets/ThirdParty/Rocketbox/Animations/`.

```bash
git commit -m "feat: fetch Rocketbox talk, listen, phone and browse clips for indoor people"
```

---

### Task 4: Crowd logic and the indoor person at runtime

**Files:**
- Create: `Assets/Game/Runtime/Life/CrowdLogic.cs`
- Create: `Assets/Game/Runtime/Life/IndoorPerson.cs`
- Create: `Assets/Game/Runtime/Life/IndoorGroup.cs`
- Test: `Assets/Game/Tests/EditMode/CrowdLogicTests.cs`

**Interfaces:**
- Produces (namespace `NycGame.Life`):
  - `GroupTurns(int members, int seed)` with `int Speaker` and `bool Advance(float dt)`;
  - `LoopWalk(Vector2[] points, float[] pauses, float speed)` with `Position`, `Yaw`, `Moving`, `Step(dt, blocked)`, `static float YawTo(Vector2)` and `static bool Blocks(Vector2 pos, float yaw, Vector2 player)`;
  - `HeadTurn.Angles(Vector3 local) : Vector2` (x = pitch, y = yaw);
  - `enum IndoorRole { Single, Group, Walker }`;
  - `IndoorPerson` public fields `animator`, `walkStride`, `singleStates`, `role`, `loop`, `pauses`, `walkSpeed`, `seed`, and the method `Speak(bool)`;
  - `IndoorGroup` public fields `members` and `seed`.

- [ ] **Step 1: Write the failing tests**

```csharp
using NUnit.Framework;
using NycGame.Life;
using UnityEngine;

namespace NycGame.Tests
{
    public class CrowdLogicTests
    {
        [Test]
        public void GroupTurns_PassTheTalkRound_NeverToTheSamePersonTwice()
        {
            var turns = new GroupTurns(3, 7);
            int last = turns.Speaker, changes = 0;
            float since = 0f;
            for (int i = 0; i < 6000; i++)
            {
                since += 0.01f;
                if (!turns.Advance(0.01f)) continue;
                Assert.AreNotEqual(last, turns.Speaker);
                Assert.That(turns.Speaker, Is.InRange(0, 2));
                Assert.LessOrEqual(since, GroupTurns.MaxTurn + 0.02f);
                last = turns.Speaker;
                since = 0f;
                changes++;
            }
            Assert.Greater(changes, 6);
        }

        [Test]
        public void GroupTurns_AreRepeatable_AndALoneMemberJustListens()
        {
            var a = new GroupTurns(4, 11);
            var b = new GroupTurns(4, 11);
            for (int i = 0; i < 1000; i++) { a.Advance(0.05f); b.Advance(0.05f); Assert.AreEqual(a.Speaker, b.Speaker); }
            var one = new GroupTurns(1, 3);
            Assert.IsFalse(one.Advance(100f));
        }

        static readonly Vector2[] Square = { new Vector2(0, 0), new Vector2(4, 0), new Vector2(4, 4), new Vector2(0, 4) };

        [Test]
        public void LoopWalk_GoesRoundTheLoop_AndPausesWhereTold()
        {
            var walk = new LoopWalk(Square, new[] { 0f, 2f, 0f, 0f }, 1.2f);
            float paused = 0f;
            bool reachedFar = false;
            for (int i = 0; i < 3000; i++)
            {
                walk.Step(0.01f, false);
                if (!walk.Moving) paused += 0.01f;
                if (Vector2.Distance(walk.Position, Square[2]) < 0.05f) reachedFar = true;
                Assert.That(walk.Position.x, Is.InRange(-0.01f, 4.01f));
                Assert.That(walk.Position.y, Is.InRange(-0.01f, 4.01f));
            }
            Assert.IsTrue(reachedFar);
            Assert.GreaterOrEqual(paused, 2f, "waits at the second corner");
        }

        [Test]
        public void LoopWalk_StopsForThePlayerInFront_NotBesideOrBehind()
        {
            var walk = new LoopWalk(Square, new[] { 0f, 0f, 0f, 0f }, 1.2f);
            walk.Step(0.5f, false);
            var at = walk.Position;
            Assert.IsTrue(LoopWalk.Blocks(at, walk.Yaw, at + new Vector2(0.6f, 0f)));
            Assert.IsFalse(LoopWalk.Blocks(at, walk.Yaw, at + new Vector2(-0.6f, 0f)), "behind");
            Assert.IsFalse(LoopWalk.Blocks(at, walk.Yaw, at + new Vector2(0.4f, 1f)), "beside");
            walk.Step(1f, true);
            Assert.AreEqual(at, walk.Position);
            Assert.IsFalse(walk.Moving);
        }

        [Test]
        public void HeadTurn_LooksAtNearbyPeople_WithinItsNeck()
        {
            Assert.AreEqual(Vector2.zero, HeadTurn.Angles(new Vector3(0f, 0f, 3f)), "too far");
            Assert.AreEqual(Vector2.zero, HeadTurn.Angles(new Vector3(0f, 0f, -1.5f)), "behind");
            var right = HeadTurn.Angles(new Vector3(1f, 0f, 1f));
            Assert.AreEqual(45f, right.y, 0.5f);
            var side = HeadTurn.Angles(new Vector3(1.5f, 0f, 0.1f));
            Assert.AreEqual(HeadTurn.MaxYaw, side.y, 0.01f);
            Assert.Less(HeadTurn.Angles(new Vector3(0f, 0.6f, 1f)).x, 0f, "looks up at someone taller");
        }
    }
}
```

- [ ] **Step 2: Run the tests.** Expected: compile errors (types missing).

- [ ] **Step 3: Implement `CrowdLogic.cs`**

```csharp
using UnityEngine;

namespace NycGame.Life
{
    /// <summary>Whose turn it is to talk in a standing group: 4-8 s each, never the same person twice running.</summary>
    public sealed class GroupTurns
    {
        public const float MinTurn = 4f, MaxTurn = 8f;
        readonly int members;
        readonly System.Random rng;
        float left;

        public int Speaker { get; private set; }

        public GroupTurns(int members, int seed)
        {
            this.members = members;
            rng = new System.Random(seed);
            Speaker = members > 0 ? rng.Next(members) : -1;
            left = NextTurn();
        }

        /// <summary>Moves time on; true when someone else has started talking.</summary>
        public bool Advance(float dt)
        {
            if (members < 2) return false;
            left -= dt;
            if (left > 0f) return false;
            int next = rng.Next(members - 1);
            Speaker = next >= Speaker ? next + 1 : next;
            left = NextTurn();
            return true;
        }

        float NextTurn() => MinTurn + (float)rng.NextDouble() * (MaxTurn - MinTurn);
    }

    /// <summary>
    /// A stroll round a closed loop of floor points (X, Z) at walking pace, pausing where told and turning on the spot at
    /// corners; it waits while the player stands just ahead.
    /// </summary>
    public sealed class LoopWalk
    {
        public const float StopDistance = 0.9f, StopHalfWidth = 0.45f, TurnRate = 240f, FacingTolerance = 60f;
        readonly Vector2[] points;
        readonly float[] pauses;
        readonly float speed;
        int target = 1;
        float pause;

        public Vector2 Position { get; private set; }
        /// <summary>Degrees, 0 = +Z.</summary>
        public float Yaw { get; private set; }
        public bool Moving { get; private set; }

        public LoopWalk(Vector2[] points, float[] pauses, float speed)
        {
            this.points = points;
            this.pauses = pauses;
            this.speed = speed;
            Position = points[0];
            Yaw = YawTo(points[1] - points[0]);
        }

        public void Step(float dt, bool blocked)
        {
            Moving = false;
            if (pause > 0f) { pause -= dt; return; }
            var to = points[target] - Position;
            float wanted = YawTo(to);
            Yaw = Mathf.MoveTowardsAngle(Yaw, wanted, TurnRate * dt);
            if (blocked || Mathf.Abs(Mathf.DeltaAngle(Yaw, wanted)) > FacingTolerance) return;
            float step = speed * dt;
            if (to.magnitude <= step)
            {
                Position = points[target];
                pause = pauses[target];
                target = (target + 1) % points.Length;
            }
            else Position += to.normalized * step;
            Moving = true;
        }

        public static float YawTo(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

        /// <summary>True when <paramref name="player"/> stands within <see cref="StopDistance"/> ahead of a walker at <paramref name="position"/>.</summary>
        public static bool Blocks(Vector2 position, float yaw, Vector2 player)
        {
            var forward = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
            var d = player - position;
            float ahead = Vector2.Dot(d, forward), side = Mathf.Abs(d.x * forward.y - d.y * forward.x);
            return ahead > 0f && ahead < StopDistance && side < StopHalfWidth;
        }
    }

    /// <summary>How far a person turns their head towards someone nearby, given that someone's position in the person's own frame.</summary>
    public static class HeadTurn
    {
        public const float Range = 2.5f, MaxYaw = 55f, MaxPitch = 20f, BehindYaw = 100f;

        /// <summary>(pitch, yaw) in degrees; zero when out of range or behind.</summary>
        public static Vector2 Angles(Vector3 local)
        {
            float distance = local.magnitude;
            if (distance > Range || distance < 0.05f) return Vector2.zero;
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(yaw) > BehindYaw) return Vector2.zero;
            float pitch = -Mathf.Asin(Mathf.Clamp(local.y / distance, -1f, 1f)) * Mathf.Rad2Deg;
            return new Vector2(Mathf.Clamp(pitch, -MaxPitch, MaxPitch), Mathf.Clamp(yaw, -MaxYaw, MaxYaw));
        }
    }
}
```

- [ ] **Step 4: Implement `IndoorPerson.cs`**

```csharp
using NycGame.World;
using UnityEngine;

namespace NycGame.Life
{
    public enum IndoorRole { Single, Group, Walker }

    /// <summary>
    /// Someone in a lobby, a shop or an observatory. Singles idle, browse or check their phone, changing every 8-20 s; group
    /// members talk or listen as their <see cref="IndoorGroup"/> passes the talk round; walkers stroll a short loop and wait
    /// for the player. Everyone turns their head to look at the player passing within <see cref="HeadTurn.Range"/>.
    /// </summary>
    public class IndoorPerson : MonoBehaviour
    {
        public Animator animator;
        /// <summary>Metres a second the walk clip covers at normal speed.</summary>
        public float walkStride = 1.4f;
        public string[] singleStates = { "Idle" };
        public IndoorRole role;
        public Vector3[] loop;
        public float[] pauses;
        public float walkSpeed = 1.3f;
        public int seed;

        static readonly string[] Talk = { "Talk", "Talk2" }, Listen = { "Listen", "Listen2" };
        static readonly int WalkScale = Animator.StringToHash("WalkScale");
        Transform head, neck, player;
        System.Random rng;
        LoopWalk walk;
        string current;
        float next, still;
        Vector2 look;

        void Awake()
        {
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            rng = new System.Random(seed);
            if (role != IndoorRole.Walker || loop == null || loop.Length < 2) return;
            var points = new Vector2[loop.Length];
            for (int i = 0; i < loop.Length; i++) points[i] = new Vector2(loop[i].x, loop[i].z);
            walk = new LoopWalk(points, pauses, walkSpeed);
        }

        void OnEnable()
        {
            var tracker = FindAnyObjectByType<AreaTracker>();
            player = tracker != null ? tracker.transform : null;
            current = null;
            Play(role == IndoorRole.Walker ? "Walk" : Pick(role == IndoorRole.Group ? Listen : singleStates), (float)rng.NextDouble());
            next = Hold();
        }

        public void Speak(bool speaking) => Play(Pick(speaking ? Talk : Listen), 0f, 0.4f);

        void Update()
        {
            if (walk != null) { Walk(); return; }
            if (role != IndoorRole.Single) return;
            next -= Time.deltaTime;
            if (next > 0f) return;
            next = Hold();
            Play(Pick(singleStates), 0f, 0.5f);
        }

        void Walk()
        {
            bool blocked = player != null && Mathf.Abs(player.position.y - transform.position.y) < 1.5f
                && LoopWalk.Blocks(walk.Position, walk.Yaw, new Vector2(player.position.x, player.position.z));
            walk.Step(Time.deltaTime, blocked);
            transform.SetPositionAndRotation(new Vector3(walk.Position.x, transform.position.y, walk.Position.y), Quaternion.Euler(0f, walk.Yaw, 0f));
            still = walk.Moving ? 0f : still + Time.deltaTime;
            Play(still > 0.3f ? "Idle" : "Walk", 0f, 0.3f);
            animator.SetFloat(WalkScale, walkSpeed / walkStride);
        }

        void LateUpdate()
        {
            if (head == null || neck == null) return;
            var target = Vector2.zero;
            if (player != null)
                target = HeadTurn.Angles(transform.InverseTransformPoint(player.position + Vector3.up * 1.55f) - transform.InverseTransformPoint(head.position));
            look = Vector2.Lerp(look, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if (look.sqrMagnitude < 0.01f) return;
            var turn = Quaternion.AngleAxis(look.y, transform.up) * Quaternion.AngleAxis(look.x, transform.right);
            neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.4f) * neck.rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.6f) * head.rotation;
        }

        void Play(string state, float offset, float fade = 0f)
        {
            if (state == current) return;
            current = state;
            if (fade <= 0f) animator.Play(state, 0, offset);
            else animator.CrossFadeInFixedTime(state, fade);
        }

        float Hold() => 8f + (float)rng.NextDouble() * 12f;
        string Pick(string[] states) => states[rng.Next(states.Length)];
    }
}
```

- [ ] **Step 5: Implement `IndoorGroup.cs`**

```csharp
using UnityEngine;

namespace NycGame.Life
{
    /// <summary>A few people standing together; one talks while the others listen, and the talk passes round.</summary>
    public class IndoorGroup : MonoBehaviour
    {
        public IndoorPerson[] members;
        public int seed;
        GroupTurns turns;
        bool pending;

        void OnEnable()
        {
            turns = new GroupTurns(members.Length, seed);
            pending = true; // the members start listening in their own OnEnable, which may run after this one
        }

        void Update()
        {
            if (turns.Advance(Time.deltaTime) || pending)
            {
                pending = false;
                for (int i = 0; i < members.Length; i++) members[i].Speak(i == turns.Speaker);
            }
        }
    }
}
```

- [ ] **Step 6: Recompile and run the tests.** Expected: all pass.

- [ ] **Step 7: Commit**

```bash
git add Assets/Game/Runtime/Life/CrowdLogic.cs Assets/Game/Runtime/Life/IndoorPerson.cs Assets/Game/Runtime/Life/IndoorGroup.cs Assets/Game/Tests/EditMode/CrowdLogicTests.cs
git commit -m "feat: indoor people who chat in groups, browse, stroll and look up as you pass"
```

Also stage the new `.meta` files.

---

### Task 5: The indoor people prefabs — 18 looks and two controllers

**Files:**
- Create: `Assets/Game/Editor/Life/IndoorPeopleBuilder.cs`
- Modify: `Assets/Game/Editor/Player/PlayerRigBuilder.cs` (`static AnimationClip InPlace` becomes `internal static`)
- Modify: `Assets/Game/Editor/WorldBuilder.cs:50` (call `IndoorPeopleBuilder.BuildAll()` after `PartyGuestBuilder.BuildAll()`)
- Test: `Assets/Game/Tests/EditMode/IndoorPeopleAssetTests.cs`

**Interfaces:**
- Consumes: Task 3's clips and Task 4's `IndoorPerson`.
- Produces:
  - `IndoorPeopleBuilder.Folder`, `Avatars = 6`, `Variants = 3`, `Looks = 18`;
  - `PrefabPath(int look)`, `Load(int look) : GameObject`, `BuildAll()`;
  - `static Color Dye(Color c, Color tint, float clothLum)`.
  - Look index = `variant * 6 + avatar`, so consecutive indices are different people.
  - Controller states: `Idle, Idle2, Talk, Talk2, Listen, Listen2, Phone, Look, Drink, Walk`, plus `Bag` for women. Float parameter `WalkScale` (default 1) drives Walk's speed.

- [ ] **Step 1: Write the failing tests**

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using NycGame.Life;
using UnityEditor.Animations;
using UnityEngine;

namespace NycGame.Tests
{
    public class IndoorPeopleAssetTests
    {
        [Test]
        public void Dye_RecoloursClothes_ButNotSkinOrWhiteShirts()
        {
            var tint = new Color(0.4f, 0.1f, 0.14f);
            var skin = new Color(0.86f, 0.64f, 0.5f);
            var darkSkin = new Color(0.36f, 0.22f, 0.15f);
            var shirt = new Color(0.92f, 0.92f, 0.9f);
            Assert.AreEqual(skin, IndoorPeopleBuilder.Dye(skin, tint, 0.15f));
            Assert.AreEqual(darkSkin, IndoorPeopleBuilder.Dye(darkSkin, tint, 0.15f));
            Assert.AreEqual(shirt, IndoorPeopleBuilder.Dye(shirt, tint, 0.15f));
            var suit = IndoorPeopleBuilder.Dye(new Color(0.15f, 0.15f, 0.16f), tint, 0.15f);
            Assert.Greater(suit.r, suit.b, "the grey suit turns burgundy");
        }

        [Test]
        public void EighteenLooks_ReadyToStandIndoors()
        {
            int layer = LayerMask.NameToLayer("Ignore Raycast");
            for (int look = 0; look < IndoorPeopleBuilder.Looks; look++)
            {
                var prefab = IndoorPeopleBuilder.Load(look);
                Assert.NotNull(prefab, $"Person_{look}");
                var person = prefab.GetComponent<IndoorPerson>();
                Assert.NotNull(person.animator);
                Assert.AreEqual(AnimatorCullingMode.CullUpdateTransforms, person.animator.cullingMode);
                Assert.That(person.walkStride, Is.InRange(0.8f, 2f));
                var capsule = prefab.GetComponent<CapsuleCollider>();
                Assert.AreEqual(0.25f, capsule.radius, 1e-3f);
                Assert.AreEqual(1.75f, capsule.height, 1e-3f);
                Assert.AreEqual(layer, prefab.layer);
                var states = ((AnimatorController)person.animator.runtimeAnimatorController).layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
                foreach (var s in new[] { "Idle", "Idle2", "Talk", "Talk2", "Listen", "Listen2", "Phone", "Look", "Drink", "Walk" })
                    CollectionAssert.Contains(states, s, $"Person_{look}");
                foreach (var s in person.singleStates) CollectionAssert.Contains(states, s);
            }
        }

        [Test]
        public void TheSecondAndThirdLooks_WearOtherColours()
        {
            static Material Body(int look) => IndoorPeopleBuilder.Load(look).GetComponentsInChildren<SkinnedMeshRenderer>()
                .SelectMany(r => r.sharedMaterials).First(m => m.name.Contains("Body") || m.name.Contains("_1") || m.name.Contains("_2"));
            for (int a = 0; a < IndoorPeopleBuilder.Avatars; a++)
            {
                var t0 = Body(a).GetTexture("_BaseMap");
                Assert.AreNotEqual(t0, Body(a + 6).GetTexture("_BaseMap"));
                Assert.AreNotEqual(t0, Body(a + 12).GetTexture("_BaseMap"));
            }
        }
    }
}
```

- [ ] **Step 2: Run the tests.** Expected: compile error (`IndoorPeopleBuilder` missing).

- [ ] **Step 3: Implement `IndoorPeopleBuilder.cs`**

```csharp
using System.Collections.Generic;
using System.IO;
using NycGame.Life;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The people who stand about indoors: the six Rocketbox business avatars, each in its own clothes and in two dyed
    /// outfits (18 looks), with men's and women's controllers of idle, talk, listen, phone, look-around, drink and walk loops.
    /// </summary>
    public static class IndoorPeopleBuilder
    {
        public const string Folder = LifeAssetBuilder.Folder + "/Indoor";
        public const int Avatars = 6, Variants = 3, Looks = Avatars * Variants;
        const int OutfitTexture = 512;

        static readonly (string avatar, float height)[] People =
        {
            ("Business_Female_01", 1.70f), ("Business_Male_02", 1.84f), ("Business_Female_02", 1.67f),
            ("Business_Male_03", 1.80f), ("Business_Female_03", 1.68f), ("Business_Male_05", 1.79f),
        };

        static readonly Color[] Outfits =
        {
            new Color(0.12f, 0.16f, 0.3f), new Color(0.55f, 0.42f, 0.28f), new Color(0.4f, 0.1f, 0.14f), new Color(0.14f, 0.28f, 0.2f),
            new Color(0.32f, 0.36f, 0.42f), new Color(0.32f, 0.16f, 0.34f), new Color(0.6f, 0.56f, 0.5f), new Color(0.18f, 0.18f, 0.2f),
        };

        static readonly string[] MenSingles = { "Idle", "Idle2", "Phone", "Look", "Drink" };
        static readonly string[] WomenSingles = { "Idle", "Idle2", "Phone", "Look", "Drink", "Bag" };

        public static string PrefabPath(int look) => $"{Folder}/Person_{look}.prefab";
        public static GameObject Load(int look) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(look));

        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(Folder + "/Anim");
            AssetDatabase.DeleteAsset(Folder + "/Outfits");
            Directory.CreateDirectory(Folder + "/Outfits");
            AssetDatabase.Refresh();
            var men = BuildController(false);
            var women = BuildController(true);
            float menStride = 0f, womenStride = 0f;
            int layer = LayerMask.NameToLayer("Ignore Raycast");

            for (int look = 0; look < Looks; look++)
            {
                int a = look % Avatars, v = look / Avatars;
                var (avatar, height) = People[a];
                bool female = avatar.Contains("Female");
                var root = new GameObject($"Person_{look}");
                var animator = RocketboxRig.Spawn(avatar, height, female ? women.controller : men.controller, root.transform, 0f, 1024);
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                if (v > 0) Dress(animator.gameObject, avatar, v, Outfits[(a * 2 + v - 1) % Outfits.Length]);

                ref float stride = ref (female ? ref womenStride : ref menStride);
                if (stride <= 0f)
                {
                    stride = RocketboxRig.StrideSpeed(animator, female ? women.walk : men.walk);
                    if (stride < 0.8f || stride > 2f) { Debug.LogWarning($"[NYC] {avatar} walk stride measured {stride:F2} m/s, using 1.3"); stride = 1.3f; }
                }

                var person = root.AddComponent<IndoorPerson>();
                person.animator = animator;
                person.walkStride = stride;
                person.singleStates = female ? WomenSingles : MenSingles;
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 0.875f, 0f);
                capsule.height = 1.75f;
                capsule.radius = 0.25f;
                root.layer = layer;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(look));
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
        }

        static (AnimatorController controller, AnimationClip walk) BuildController(bool female)
        {
            string p = female ? "f" : "m", name = female ? "Women" : "Men", anim = Folder + "/Anim";
            Directory.CreateDirectory(anim);
            var states = new List<(string state, string clip)>
            {
                ("Idle", $"{p}_idle_neutral_01"), ("Idle2", $"{p}_idle_neutral_02"),
                ("Talk", $"{p}_gestic_talk_neutral_01"), ("Talk2", $"{p}_gestic_talk_neutral_02"),
                ("Listen", $"{p}_gestic_listen_neutral_01"), ("Listen2", $"{p}_gestic_listen_neutral_02"),
                ("Phone", $"{p}_cell_phone_textmessage"), ("Look", $"{p}_idle_look_around_01"), ("Drink", $"{p}_drink_idle"),
            };
            if (female) states.Add(("Bag", "f_hold_bag_idle_01"));

            var controller = AnimatorController.CreateAnimatorControllerAtPath($"{anim}/{name}.controller");
            controller.AddParameter(new AnimatorControllerParameter { name = "WalkScale", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var machine = controller.layers[0].stateMachine;
            int row = 0;
            foreach (var (state, clip) in states)
            {
                var copy = PlayerRigBuilder.CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx(clip)), $"{anim}/{name}_{state}.anim", true);
                var s = machine.AddState(state, new Vector3(250f, 60f * row++, 0f));
                s.motion = copy;
                if (state == "Idle") machine.defaultState = s;
            }
            var walk = PlayerRigBuilder.InPlace(PlayerRigBuilder.CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx($"{p}_walk_neutral_01")), $"{anim}/{name}_Walk.anim", true));
            var walkState = machine.AddState("Walk", new Vector3(500f, 0f, 0f));
            walkState.motion = walk;
            walkState.speedParameterActive = true;
            walkState.speedParameter = "WalkScale";
            AssetDatabase.SaveAssets();
            return (controller, walk);
        }

        /// <summary>Swaps the avatar's body material for one whose clothes are dyed <paramref name="tint"/>.</summary>
        static void Dress(GameObject avatarRoot, string avatar, int variant, Color tint)
        {
            string png = $"{Folder}/Outfits/{avatar}_{variant}.png", mat = $"{Folder}/Outfits/{avatar}_{variant}.mat";
            string source = Path.GetDirectoryName(CharacterImport.AvatarFbx(avatar)).Replace('\\', '/') + "/body_color.jpg";
            var original = new Texture2D(2, 2);
            original.LoadImage(File.ReadAllBytes(source));
            var px = new Color[OutfitTexture * OutfitTexture];
            for (int y = 0; y < OutfitTexture; y++)
            for (int x = 0; x < OutfitTexture; x++)
                px[y * OutfitTexture + x] = original.GetPixelBilinear((x + 0.5f) / OutfitTexture, (y + 0.5f) / OutfitTexture);
            float sum = 0f;
            int count = 0;
            foreach (var c in px) if (IsCloth(c)) { sum += Luminance(c); count++; }
            float clothLum = count > 0 ? sum / count : 0.15f;
            for (int i = 0; i < px.Length; i++) px[i] = Dye(px[i], tint, clothLum);
            var dyed = new Texture2D(OutfitTexture, OutfitTexture, TextureFormat.RGB24, false);
            dyed.SetPixels(px);
            File.WriteAllBytes(png, dyed.EncodeToPNG());
            Object.DestroyImmediate(original);
            Object.DestroyImmediate(dyed);
            AssetDatabase.ImportAsset(png);
            TextureTools.Configure(png, TextureTools.Kind.Color, OutfitTexture, OutfitTexture);

            foreach (var skin in avatarRoot.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var slots = skin.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null || slots[i].name != $"{avatar}_Body") continue;
                    var m = AssetDatabase.LoadAssetAtPath<Material>(mat);
                    if (m == null)
                    {
                        m = new Material(slots[i]);
                        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
                        AssetDatabase.CreateAsset(m, mat);
                    }
                    slots[i] = m;
                }
                skin.sharedMaterials = slots;
            }
        }

        static float Luminance(Color c) => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;

        static bool IsCloth(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            bool skin = (h < 0.12f || h > 0.95f) && s > 0.2f && s < 0.75f && v > 0.12f;
            bool white = s < 0.12f && v > 0.72f;
            return !skin && !white;
        }

        /// <summary>Recolours a clothing pixel to <paramref name="tint"/>, keeping its shading; skin and white shirts are left alone.</summary>
        public static Color Dye(Color c, Color tint, float clothLum)
        {
            if (!IsCloth(c)) return c;
            var dyed = tint * Mathf.Clamp(Luminance(c) / Mathf.Max(clothLum, 0.02f), 0f, 2.5f);
            dyed.a = c.a;
            return dyed;
        }
    }
}
```

In `PlayerRigBuilder.cs`, change `static AnimationClip InPlace(` to `internal static AnimationClip InPlace(`.

In `WorldBuilder.BuildAll`, after `PartyGuestBuilder.BuildAll();`, add `IndoorPeopleBuilder.BuildAll();`.

The material test uses `m.name.Contains("_1") || "_2"` because a dyed material is named `{avatar}_{variant}`.

- [ ] **Step 4: Build the prefabs.** Recompile. Write `Builds/agent/build_people.cs` (git-ignored) that calls `IndoorPeopleBuilder.BuildAll()`, run it, and confirm `Person_0`…`Person_17` exist. Then restore Editor side effects by name (`git status` first).

- [ ] **Step 5: Run the tests.** Expected: all pass. If `Dye_…` fails on dark skin, adjust the skin hue band rather than the test. Look at two dyed textures in the Inspector: only clothes should change colour.

- [ ] **Step 6: Commit** the builder, `PlayerRigBuilder.cs`, `WorldBuilder.cs`, the test, and the generated `Assets/Game/Generated/Life/Indoor/**` (prefabs, `Anim`, `Outfits`, with metas).

```bash
git commit -m "feat: eighteen indoor people from the Rocketbox avatars in three outfits each"
```

---

### Task 6: Crowd plans, the spawner and the shared crowd check

**Files:**
- Create: `Assets/Game/Editor/Life/CrowdPlan.cs`
- Create: `Assets/Game/Editor/Life/CrowdSpawner.cs`
- Create: `Assets/Game/Tests/EditMode/CrowdAsserts.cs`
- Test: `Assets/Game/Tests/EditMode/CrowdPlanTests.cs`

**Interfaces:**
- Consumes: Task 5's `IndoorPeopleBuilder.Load` and `Looks`; Task 4's `IndoorPerson`, `IndoorGroup` and `LoopWalk.YawTo`.
- Produces:
  - `CrowdPlan` (`Single(x, y, z, yaw)`, `Group(x, y, z, members, radius, startYaw = 0)`, `Walker(y, params Vector2[])`, `Singles`, `Groups`, `Walkers`, `Standing`, `Count`);
  - `CrowdPlan.Spot { position, yaw }`;
  - `CrowdSpawner.Spawn(CrowdPlan, Transform parent, string name, int seed) : Transform`, with the root placed at the crowd's centre;
  - test helper `CrowdAsserts.Clear(CrowdPlan, Rect room, IList<Bounds> solids, IList<Rect> keepClear, string where)`.

- [ ] **Step 1: Write the failing tests and the helper**

`CrowdAsserts.cs`:

```csharp
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    /// <summary>Every standing spot and every step of every walk is inside the room, out of the furniture and clear of the ways that must stay open.</summary>
    static class CrowdAsserts
    {
        static readonly Vector3[] Probe = { Vector3.zero, new Vector3(0.3f, 0f, 0f), new Vector3(-0.3f, 0f, 0f), new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, -0.3f) };

        public static void Clear(CrowdPlan plan, Rect room, IList<Bounds> solids, IList<Rect> keepClear, string where)
        {
            var standing = plan.Standing.ToList();
            foreach (var s in standing) Spot(s.position, room, solids, keepClear, where);
            for (int i = 0; i < standing.Count; i++)
                for (int j = i + 1; j < standing.Count; j++)
                    Assert.GreaterOrEqual(Flat(standing[i].position - standing[j].position).magnitude, 0.6f, $"{where}: {standing[i].position} and {standing[j].position} stand on each other");
            foreach (var loop in plan.Walkers)
                for (int i = 0; i < loop.Length; i++)
                {
                    Vector3 a = loop[i], b = loop[(i + 1) % loop.Length];
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.25f));
                    for (int k = 0; k <= n; k++) Spot(Vector3.Lerp(a, b, k / (float)n), room, solids, keepClear, where);
                    foreach (var s in standing)
                        Assert.GreaterOrEqual(SegmentDistance(Flat(s.position), Flat(a), Flat(b)), 0.8f, $"{where}: the walk {a}-{b} brushes {s.position}");
                }
        }

        static void Spot(Vector3 p, Rect room, IList<Bounds> solids, IList<Rect> keepClear, string where)
        {
            var q = Flat(p);
            Assert.IsTrue(EmpireTopLayout.Shrink(room, 0.35f).Contains(q), $"{where}: {p} is against the walls");
            foreach (var k in keepClear)
                Assert.IsFalse(EmpireTopLayout.Shrink(k, -0.3f).Contains(q), $"{where}: {p} stands in the way at {k}");
            foreach (var o in Probe)
            {
                var t = p + o + Vector3.up;
                foreach (var b in solids) Assert.IsFalse(b.Contains(t), $"{where}: {p} is inside {b}");
            }
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
```

`EmpireTopLayout.Shrink(rect, by)` exists (it shrinks on all sides), so a negative amount grows the rect. If it is not public, make it public.

`CrowdPlanTests.cs`:

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using NycGame.Life;
using UnityEngine;

namespace NycGame.Tests
{
    public class CrowdPlanTests
    {
        GameObject parent;

        [TearDown]
        public void TearDown() { if (parent != null) Object.DestroyImmediate(parent); }

        [Test]
        public void AGroup_StandsInACircle_FacingTheMiddle()
        {
            var plan = new CrowdPlan().Group(10f, 2f, 5f, 3, 0.65f);
            var g = plan.Groups[0];
            Assert.AreEqual(3, g.Length);
            foreach (var m in g)
            {
                Assert.AreEqual(0.65f, Vector2.Distance(new Vector2(m.position.x, m.position.z), new Vector2(10f, 5f)), 1e-4f);
                var toMiddle = new Vector3(10f, 2f, 5f) - m.position;
                Assert.AreEqual(LoopWalk.YawTo(new Vector2(toMiddle.x, toMiddle.z)), Mathf.DeltaAngle(0f, m.yaw), 0.1f);
            }
            Assert.AreEqual(3, plan.Count);
        }

        [Test]
        public void TheSpawner_PlacesEveryone_InTheirRoles()
        {
            parent = new GameObject("Crowd");
            var plan = new CrowdPlan()
                .Single(0f, 0f, 0f, 90f)
                .Group(5f, 0f, 0f, 3, 0.65f)
                .Walker(0f, new Vector2(-4f, 4f), new Vector2(4f, 4f));
            var root = CrowdSpawner.Spawn(plan, parent.transform, "People", 5);
            var people = root.GetComponentsInChildren<IndoorPerson>();
            Assert.AreEqual(5, people.Length);
            Assert.AreEqual(1, people.Count(p => p.role == IndoorRole.Single));
            Assert.AreEqual(1, people.Count(p => p.role == IndoorRole.Walker));
            var group = root.GetComponentInChildren<IndoorGroup>();
            Assert.AreEqual(3, group.members.Length);
            Assert.AreEqual(3, group.members.Select(m => m.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh).Distinct().Count(), "a group is three different people");
            var walker = people.First(p => p.role == IndoorRole.Walker);
            Assert.AreEqual(2, walker.loop.Length);
            Assert.IsTrue(walker.GetComponent<Rigidbody>().isKinematic);
            Assert.AreEqual(90f, people.First(p => p.role == IndoorRole.Single).transform.eulerAngles.y, 0.1f);
        }
    }
}
```

- [ ] **Step 2: Run the tests.** Expected: compile errors.

- [ ] **Step 3: Implement `CrowdPlan.cs`**

```csharp
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Where people stand in one interior (world space): singles, small groups facing each other, and walkers' loops.</summary>
    public sealed class CrowdPlan
    {
        public struct Spot
        {
            public Vector3 position;
            public float yaw;
        }

        public readonly List<Spot> Singles = new List<Spot>();
        public readonly List<Spot[]> Groups = new List<Spot[]>();
        public readonly List<Vector3[]> Walkers = new List<Vector3[]>();

        public int Count => Singles.Count + Groups.Sum(g => g.Length) + Walkers.Count;
        public IEnumerable<Spot> Standing => Singles.Concat(Groups.SelectMany(g => g));

        public CrowdPlan Single(float x, float y, float z, float yaw)
        {
            Singles.Add(new Spot { position = new Vector3(x, y, z), yaw = yaw });
            return this;
        }

        /// <summary><paramref name="members"/> people round (x, z) at <paramref name="radius"/>, the first at bearing <paramref name="startYaw"/>, all facing the middle.</summary>
        public CrowdPlan Group(float x, float y, float z, int members, float radius, float startYaw = 0f)
        {
            var g = new Spot[members];
            for (int i = 0; i < members; i++)
            {
                float bearing = startYaw + i * 360f / members, rad = bearing * Mathf.Deg2Rad;
                g[i] = new Spot { position = new Vector3(x + Mathf.Sin(rad) * radius, y, z + Mathf.Cos(rad) * radius), yaw = bearing + 180f };
            }
            Groups.Add(g);
            return this;
        }

        /// <summary>A closed loop of floor points (X, Z); two points walk there and back.</summary>
        public CrowdPlan Walker(float y, params Vector2[] points)
        {
            Walkers.Add(points.Select(p => new Vector3(p.x, y, p.y)).ToArray());
            return this;
        }
    }
}
```

- [ ] **Step 4: Implement `CrowdSpawner.cs`**

```csharp
using System.Linq;
using NycGame.Life;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Turns a <see cref="CrowdPlan"/> into indoor people, picking looks so neighbours are never the same person.</summary>
    public static class CrowdSpawner
    {
        public static Transform Spawn(CrowdPlan plan, Transform parent, string name, int seed)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var everyone = plan.Standing.Select(s => s.position).Concat(plan.Walkers.SelectMany(w => w)).ToList();
            if (everyone.Count > 0) root.position = everyone.Aggregate(Vector3.zero, (a, b) => a + b) / everyone.Count;

            var rng = new System.Random(seed);
            int look = rng.Next(IndoorPeopleBuilder.Looks);
            IndoorPerson Person(Transform at, Vector3 position, float yaw, IndoorRole role)
            {
                look = (look + 1 + rng.Next(2)) % IndoorPeopleBuilder.Looks;
                var prefab = IndoorPeopleBuilder.Load(look);
                if (prefab == null) { Debug.LogError($"[NYC] Person_{look} is missing; run IndoorPeopleBuilder.BuildAll"); return null; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, at);
                go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                var p = go.GetComponent<IndoorPerson>();
                p.role = role;
                p.seed = rng.Next();
                return p;
            }

            foreach (var s in plan.Singles) Record(Person(root, s.position, s.yaw, IndoorRole.Single));
            foreach (var g in plan.Groups)
            {
                var group = new GameObject("Group").AddComponent<IndoorGroup>();
                group.transform.SetParent(root, false);
                group.members = g.Select(m => Person(group.transform, m.position, m.yaw, IndoorRole.Group)).Where(m => m != null).ToArray();
                foreach (var m in group.members) Record(m);
                group.seed = rng.Next();
            }
            foreach (var w in plan.Walkers)
            {
                var p = Person(root, w[0], LoopWalk.YawTo(new Vector2(w[1].x - w[0].x, w[1].z - w[0].z)), IndoorRole.Walker);
                if (p == null) continue;
                p.loop = w;
                p.pauses = w.Select((_, i) => i % 2 == 0 ? 1.5f + (float)rng.NextDouble() * 2.5f : 0f).ToArray();
                p.walkSpeed = 1.15f + (float)rng.NextDouble() * 0.25f;
                p.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                Record(p);
            }
            return root;
        }

        static void Record(IndoorPerson p)
        {
            if (p != null) PrefabUtility.RecordPrefabInstancePropertyModifications(p);
        }
    }
}
```

- [ ] **Step 5: Recompile and run the tests.** Expected: all pass.

- [ ] **Step 6: Commit** the four files plus metas.

```bash
git commit -m "feat: crowd plans and a spawner for indoor people"
```

---

### Task 7: People in the Empire State — lobby, 80th, 86th and 102nd floors

**Files:**
- Modify: `EmpireLobbyPlan.cs`, `EmpireGalleryPlan.cs`, `EmpireDeckPlan.cs` and `EmpireTopFloorPlan.cs` (add `People`, `KeepClear`; the deck also gets `Doorways`)
- Modify: `EmpireLobbyBuilder.cs`, `EmpireGalleryBuilder.cs`, `EmpireDeckBuilder.cs` and `EmpireTopFloorBuilder.cs` (spawn at the end of `Build`)
- Test: `Assets/Game/Tests/EditMode/InteriorPeopleTests.cs`

All files are in `Assets/Game/Editor/Empire/`.

**Interfaces:**
- Consumes: Task 6's `CrowdPlan`, `CrowdSpawner` and `CrowdAsserts`; Task 1's `Landing` and `ViewerSpot`.
- Produces: `<Plan>.People(CityGrid) : CrowdPlan` and `<Plan>.KeepClear(CityGrid) : Rect[]` for the four Empire plans, plus `EmpireDeckPlan.Doorways(CityGrid) : Rect[]`.

- [ ] **Step 1: Write the failing tests**

```csharp
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.Tests
{
    public class InteriorPeopleTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        static Bounds Box(Rect r, float y0, float h) => L.Box(r.xMin, y0, r.yMin, r.xMax, y0 + h, r.yMax);

        [Test]
        public void EmpireLobby_TenPeople_ClearOfTheQueueGatesAndDoors()
        {
            var g = Grid();
            float y = HeroLayout.SidewalkTop;
            var plan = EmpireLobbyPlan.People(g);
            Assert.AreEqual(10, plan.Count);
            CrowdAsserts.Clear(plan, EmpireLobbyPlan.Hall(g), EmpireLobbyPlan.Solids(g).Select(r => Box(r, y, 1.1f)).ToList(), EmpireLobbyPlan.KeepClear(g), "Empire lobby");
        }

        [Test]
        public void Gallery_SevenPeople_ClearOfThePhotosCaseAndCars()
        {
            var g = Grid();
            var plan = EmpireGalleryPlan.People(g);
            Assert.AreEqual(7, plan.Count);
            CrowdAsserts.Clear(plan, L.Gallery(g), EmpireGalleryPlan.Colliders(g), EmpireGalleryPlan.KeepClear(g), "80th floor");
        }

        [Test]
        public void Deck_TenPeople_ClearOfTheBinocularsDoorsAndBenches()
        {
            var g = Grid();
            var plan = EmpireDeckPlan.People(g);
            Assert.AreEqual(10, plan.Count);
            var solids = new List<Bounds>(EmpireDeckPlan.Colliders(g));
            foreach (var (foot, yaw) in EmpireDeckPlan.Benches(g)) solids.Add(Box(L.Footprint(foot, yaw, 1.8f, 0.5f), foot.y, 0.5f));
            foreach (var (foot, yaw) in EmpireDeckPlan.Binoculars(g)) solids.Add(Box(L.Footprint(foot, yaw, 0.45f, 0.45f), foot.y, 1.9f));
            CrowdAsserts.Clear(plan, L.DeckInner(g), solids, EmpireDeckPlan.KeepClear(g), "86th floor");
        }

        [Test]
        public void TopFloor_SixPeople_ClearOfTheFurnitureTelescopesAndDoor()
        {
            var g = Grid();
            var plan = EmpireTopFloorPlan.People(g);
            Assert.AreEqual(6, plan.Count);
            float y = L.TopFloorY;
            var solids = new List<Bounds>(EmpireTopFloorPlan.Colliders(g));
            solids.AddRange(EmpireTopFloorPlan.Items(g).Where(i => i.Solid).Select(i => Box(i.Footprint, y, i.height)));
            solids.AddRange(EmpireTopFloorPlan.Exhibits(g).Select(e => Box(e.Footprint, y, e.height)));
            CrowdAsserts.Clear(plan, L.TopRoom(g), solids, EmpireTopFloorPlan.KeepClear(g), "102nd floor");
        }
    }
}
```

`EmpireTopLayout.Box` and `Footprint` are used by the plans already. If `Box` is not public, make it public.

- [ ] **Step 2: Run the tests.** Expected: compile errors.

- [ ] **Step 3: Add the lobby people** (`EmpireLobbyPlan`)

```csharp
        /// <summary>The guard at the desk, visitors in the queue, a group at the relief, a couple by the elevators and someone pacing.</summary>
        public static CrowdPlan People(CityGrid g)
        {
            var r = Hall(g);
            float y = HeroLayout.SidewalkTop, cz = r.center.y, tx = TurnstileX(g);
            return new CrowdPlan()
                .Single(Desk(g).center.x, y, r.yMin + 0.45f, 0f)
                .Group(tx + 4.5f, y, cz + 1.75f, 2, 0.45f, 90f)
                .Single(tx + 7f, y, cz - 1.75f, 270f)
                .Group(r.xMin + 3.2f, y, cz - 2.6f, 3, 0.65f)
                .Group(r.xMin + 9.5f, y, r.yMax - 1.1f, 2, 0.45f, 90f)
                .Walker(y, new Vector2(r.xMin + 5f, cz + 2.6f), new Vector2(r.xMin + 16f, cz + 2.6f));
        }

        /// <summary>The way from the doors through the gates to the express, the doors' own floor, and the floor before every elevator.</summary>
        public static Rect[] KeepClear(CityGrid g)
        {
            var r = Hall(g);
            float cz = r.center.y, ex = ExpressX(g);
            var list = new List<Rect>
            {
                Rect.MinMaxRect(ex - 1.2f, cz - 1.2f, r.xMax, cz + 1.2f),
                Rect.MinMaxRect(ex - 1.2f, r.yMin, ex + 1.2f, cz),
                Rect.MinMaxRect(r.xMax - 2f, r.yMin, r.xMax, r.yMax),
            };
            foreach (var (p, yaw) in ElevatorDoors(g))
                list.Add(yaw == 0f ? Rect.MinMaxRect(p.x - 1.1f, r.yMin, p.x + 1.1f, r.yMin + 1.8f) : Rect.MinMaxRect(p.x - 1.1f, r.yMax - 1.8f, p.x + 1.1f, r.yMax));
            return list.ToArray();
        }
```

- [ ] **Step 4: Add the 80th-floor people** (`EmpireGalleryPlan`)

```csharp
        /// <summary>Two reading the photographs, a group by the model, someone at the south windows and a stroll round the west photo wall.</summary>
        public static CrowdPlan People(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var r = L.Gallery(g);
            float y = L.GalleryY;
            return new CrowdPlan()
                .Single(c.x - 11f, y, c.y + 12.4f, 180f)
                .Single(c.x - 8.8f, y, c.y + 12.4f, 180f)
                .Group(c.x + 12f, y, c.y + 3.4f, 3, 0.65f)
                .Single(c.x + 7f, y, r.yMin + 1f, 180f)
                .Walker(y, new Vector2(c.x - 17.5f, c.y - 7.5f), new Vector2(c.x - 17.5f, c.y + 7.5f), new Vector2(c.x - 23f, c.y + 7.5f), new Vector2(c.x - 23f, c.y - 7.5f));
        }

        public static Rect[] KeepClear(CityGrid g) => new[] { L.Landing(L.Express(g)[1]), L.Landing(L.Shuttle(g)[0]) };
```

- [ ] **Step 5: Add the 86th-floor people** (`EmpireDeckPlan`)

```csharp
        /// <summary>A couple and a group out on the deck; a group, someone at the north windows and a stroller inside.</summary>
        public static CrowdPlan People(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var d = L.DeckInner(g);
            var pav = L.Pavilion(g);
            var room = L.PavilionRoom(g);
            float y = L.DeckTop, south = (d.yMin + pav.yMin) * 0.5f, west = (d.xMin + pav.xMin) * 0.5f;
            return new CrowdPlan()
                .Group(c.x - 4f, y, south, 2, 0.45f, 90f)
                .Group(west, y, c.y + 9f, 3, 0.65f)
                .Group(c.x + 10f, y, c.y - 8f, 3, 0.65f)
                .Single(c.x + 10f, y, room.yMax - 0.9f, 0f)
                .Walker(y, new Vector2(room.xMin + 4.5f, c.y - 8.5f), new Vector2(c.x - 5f, c.y - 8.5f), new Vector2(c.x - 5f, c.y + 8.5f), new Vector2(room.xMin + 4.5f, c.y + 8.5f));
        }

        /// <summary>Two metres either side of each of the pavilion's four doorways.</summary>
        public static Rect[] Doorways(CityGrid g)
        {
            var list = new List<Rect>();
            foreach (var side in EmpireWalls.Outward(L.Pavilion(g)))
                foreach (var o in L.PavilionOpenings(side.length))
                {
                    if (!o.door) continue;
                    Vector3 a = side.P(o.a - 0.3f, 0f) - side.normal * 2f, b = side.P(o.b + 0.3f, 0f) + side.normal * 2f;
                    list.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)));
                }
            return list.ToArray();
        }

        public static Rect[] KeepClear(CityGrid g)
        {
            var list = new List<Rect>(Doorways(g)) { L.Landing(L.Shuttle(g)[1]), L.Landing(L.Sky(g)[0]) };
            foreach (var (foot, yaw) in Binoculars(g)) list.Add(L.ViewerSpot(foot, yaw));
            return list.ToArray();
        }
```

- [ ] **Step 6: Add the 102nd-floor people** (`EmpireTopFloorPlan`)

```csharp
        /// <summary>A couple at the bar, someone at the north glass and a group by the plaques.</summary>
        public static CrowdPlan People(CityGrid g)
        {
            var c = EmpireLayout.Center(g);
            var room = L.TopRoom(g);
            float y = L.TopFloorY;
            return new CrowdPlan()
                .Group(c.x - 1.2f, y, c.y + 1.6f, 2, 0.5f, 90f)
                .Single(c.x + 3.6f, y, room.yMax - 1.6f, 0f)
                .Group(c.x + 4.5f, y, c.y - 6.3f, 3, 0.65f);
        }

        /// <summary>The sky car's landing, the floor behind each telescope and in front of each plaque.</summary>
        public static Rect[] KeepClear(CityGrid g)
        {
            var list = new List<Rect> { L.Landing(L.Sky(g)[1]) };
            foreach (var e in Exhibits(g))
            {
                if (e.kind == ExhibitKind.Telescope) list.Add(L.ViewerSpot(e.foot, e.yaw));
                if (e.kind == ExhibitKind.Plaque) list.Add(L.Footprint(e.foot + Quaternion.Euler(0f, e.yaw, 0f) * Vector3.forward * 0.6f, e.yaw, 0.6f, 0.5f));
            }
            return list.ToArray();
        }
```

- [ ] **Step 7: Run the tests.** Expected: they compile and the four new tests pass. If one fails, the message names the spot and what it hit. Move that spot (or narrow a group's radius) by the smallest amount that clears it, re-run, and keep the head count.

- [ ] **Step 8: Spawn them.** At the end of each builder's `Build`:

```csharp
            CrowdSpawner.Spawn(EmpireLobbyPlan.People(grid), root, "People", 1931);      // EmpireLobbyBuilder
            CrowdSpawner.Spawn(EmpireGalleryPlan.People(grid), root, "People", 80);      // EmpireGalleryBuilder
            CrowdSpawner.Spawn(EmpireDeckPlan.People(grid), root, "People", 86);         // EmpireDeckBuilder
            CrowdSpawner.Spawn(EmpireTopFloorPlan.People(grid), root, "People", 102);    // EmpireTopFloorBuilder
```

Match each builder's parameter names. Read `EmpireGalleryBuilder.Build` first, since it was not quoted here.

- [ ] **Step 9: Recompile, run the tests, and commit**

```bash
git add Assets/Game/Editor/Empire/EmpireLobbyPlan.cs Assets/Game/Editor/Empire/EmpireGalleryPlan.cs Assets/Game/Editor/Empire/EmpireDeckPlan.cs Assets/Game/Editor/Empire/EmpireTopFloorPlan.cs Assets/Game/Editor/Empire/EmpireLobbyBuilder.cs Assets/Game/Editor/Empire/EmpireGalleryBuilder.cs Assets/Game/Editor/Empire/EmpireDeckBuilder.cs Assets/Game/Editor/Empire/EmpireTopFloorBuilder.cs Assets/Game/Tests/EditMode/InteriorPeopleTests.cs
git commit -m "feat: visitors in the Empire State lobby and on the 80th, 86th and 102nd floors"
```

---

### Task 8: People in the Meridian lobby

**Files:**
- Create: `Assets/Game/Editor/Hero/MeridianLobbyPeople.cs`
- Modify: `Assets/Game/Editor/Hero/HeroTowerBuilder.cs:20` (`const float BackWallZ` becomes `public const float BackWallZ`)
- Modify: `Assets/Game/Editor/WorldBuilder.cs:97-116`
- Test: `Assets/Game/Tests/EditMode/InteriorPeopleTests.cs`

**Interfaces:**
- Produces: `MeridianLobbyPeople.Room`, `People()`, `Obstacles()` and `KeepClear()`. The streamer's interiors also include the spawned root.

- [ ] **Step 1: Write the failing test** (append to `InteriorPeopleTests`)

```csharp
        [Test]
        public void Meridian_EightPeople_OffTheAisleAndClearOfTheFurniture()
        {
            var plan = MeridianLobbyPeople.People();
            Assert.AreEqual(8, plan.Count);
            float y = HeroLayout.SidewalkTop;
            CrowdAsserts.Clear(plan, MeridianLobbyPeople.Room, MeridianLobbyPeople.Obstacles().Select(r => Box(r, y, 2f)).ToList(), MeridianLobbyPeople.KeepClear(), "Meridian lobby");
        }
```

- [ ] **Step 2: Run the test.** Expected: compile error.

- [ ] **Step 3: Implement**

```csharp
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The concierge and residents in the Meridian's lobby, kept off the aisle from the doors to the elevators. The
    /// furniture list mirrors what <see cref="HeroTowerBuilder"/> places in the lobby.
    /// </summary>
    public static class MeridianLobbyPeople
    {
        public static Rect Room => Rect.MinMaxRect(HeroLayout.LobbyRect.xMin, HeroLayout.LobbyRect.yMin, HeroLayout.LobbyRect.xMax, HeroTowerBuilder.BackWallZ);

        public static CrowdPlan People()
        {
            float y = HeroLayout.SidewalkTop;
            return new CrowdPlan()
                .Single(407f, y, 298.95f, 180f)
                .Group(426.5f, y, 303.3f, 3, 0.6f)
                .Group(407.5f, y, 304.8f, 2, 0.45f, 90f)
                .Single(401.2f, y, 294.5f, 90f)
                .Walker(y, new Vector2(421.2f, 292f), new Vector2(428f, 292f));
        }

        static Rect Around(float x, float z, float hx, float hz) => Rect.MinMaxRect(x - hx, z - hz, x + hx, z + hz);

        public static Rect[] Obstacles()
        {
            var list = new System.Collections.Generic.List<Rect>
            {
                Rect.MinMaxRect(403.9f, 296.9f, 410.1f, 298.3f),
                Around(HeroTowerBuilder.AisleMinX - 2f, 291f, 0.43f, 0.43f), Around(HeroTowerBuilder.AisleMaxX + 2f, 291f, 0.43f, 0.43f),
                Around(426.8f, 297.5f, 0.33f, 0.79f), Around(424.6f, 297.5f, 0.6f, 0.6f),
                Around(422.2f, 295.6f, 0.55f, 0.55f), Around(422.2f, 299.4f, 0.55f, 0.55f),
                Around(428.6f, 295.2f, 0.25f, 0.25f), Around(428.6f, 299.8f, 0.25f, 0.25f),
                Around(403.4f, 304.6f, 0.8f, 0.8f),
            };
            foreach (var (px, pz) in new[] { (406f, 293.5f), (424f, 293.5f), (406f, 301.5f), (424f, 301.5f) }) list.Add(Around(px, pz, 0.66f, 0.66f));
            foreach (var (px, pz) in new[] { (401.6f, 289.6f), (428.4f, 289.6f), (401.6f, 306.4f), (428.4f, 306.4f), (411.5f, 306.6f), (422.5f, 306.6f) }) list.Add(Around(px, pz, 0.3f, 0.3f));
            return list.ToArray();
        }

        /// <summary>The aisle, the floor inside the doors, and the landing before both elevator doors.</summary>
        public static Rect[] KeepClear()
        {
            var r = Room;
            float cx = HeroLayout.Center.x, half = HeroLayout.DoorWidth * 0.5f;
            return new[]
            {
                Rect.MinMaxRect(HeroTowerBuilder.AisleMinX, r.yMin, HeroTowerBuilder.AisleMaxX, r.yMax),
                Rect.MinMaxRect(410f, r.yMin, 420f, r.yMin + 2f),
                Rect.MinMaxRect(cx - half - 1f, r.yMax - 2.5f, cx + HeroLayout.DecorativeCarOffset + half + 1f, r.yMax),
            };
        }
    }
}
```

- [ ] **Step 4: Spawn them and stream them.** In `WorldBuilder.BuildCityScene`, after `HeroTowerBuilder.Build(world);`:

```csharp
            var meridianPeople = CrowdSpawner.Spawn(MeridianLobbyPeople.People(), world, "MeridianLobbyPeople", 1929);
```

Change the streamer line to:

```csharp
            streamer.interiors = shopInteriors.Append(meridianPeople.gameObject).ToArray();
```

- [ ] **Step 5: Recompile and run the tests.** Expected: all pass. Then commit:

```bash
git add Assets/Game/Editor/Hero/MeridianLobbyPeople.cs Assets/Game/Editor/Hero/HeroTowerBuilder.cs Assets/Game/Editor/WorldBuilder.cs Assets/Game/Tests/EditMode/InteriorPeopleTests.cs
git commit -m "feat: a concierge and residents in the Meridian lobby"
```

---

### Task 9: Customers in the walk-in shops

**Files:**
- Create: `Assets/Game/Editor/City/ShopCrowd.cs`
- Modify: `Assets/Game/Editor/City/ShopBuilder.cs` (Ctx `avoid` list and `Avoid()`; extra avoid calls in `Bistro`, `Rack`, `CocktailBar`, `Espresso`, `Pizzeria`, `Florist` and `Apothecary`; `AddCustomers`)
- Test: `Assets/Game/Tests/EditMode/ShopCustomersTests.cs`

**Interfaces:**
- Consumes: Task 6's `CrowdPlan` and `CrowdSpawner`.
- Produces:
  - `ShopCrowd.IsFree(Vector2 p, float hw, float depth, IList<Rect> avoid) : bool`;
  - `ShopCrowd.Spots(ShopType, hw, depth, avoid, seed) : List<Vector2>`;
  - `ShopCrowd.Pair(ShopType) : bool`;
  - `ShopCrowd.Facing(Vector2 spot, IList<Rect> avoid) : Vector2` (a local direction).
  - The shop gets `Interior/Customers`.

- [ ] **Step 1: Write the failing tests**

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using NycGame.Life;
using NycGame.World;
using UnityEngine;

namespace NycGame.Tests
{
    public class ShopCustomersTests
    {
        GameObject root;

        [TearDown]
        public void TearDown() { if (root != null) Object.DestroyImmediate(root); }

        [Test]
        public void TheWayToTheGiftCounter_StaysClear()
        {
            float hw = 4f, depth = 8f;
            var cs = ShopBuilder.CustomerSpot(hw, depth);
            Assert.IsFalse(ShopCrowd.IsFree(cs, hw, depth, new Rect[0]), "the pickup spot");
            Assert.IsFalse(ShopCrowd.IsFree(new Vector2(0f, 1.8f), hw, depth, new Rect[0]), "just inside the door");
            Assert.IsFalse(ShopCrowd.IsFree(new Vector2(ShopBuilder.CounterU(hw), 4f), hw, depth, new Rect[0]), "behind the counter");
            Assert.IsTrue(ShopCrowd.IsFree(new Vector2(2.5f, 5.5f), hw, depth, new Rect[0]));
            Assert.IsFalse(ShopCrowd.IsFree(new Vector2(2.5f, 5.5f), hw, depth, new[] { Rect.MinMaxRect(2.6f, 5f, 3.2f, 6f) }), "next to furniture");
        }

        [TestCase(ShopType.Coffee, 2), TestCase(ShopType.Bar, 2), TestCase(ShopType.Pizza, 2), TestCase(ShopType.Bakery, 2),
         TestCase(ShopType.Boutique, 2), TestCase(ShopType.Bodega, 1), TestCase(ShopType.Pharmacy, 1), TestCase(ShopType.Flowers, 1)]
        public void EveryShop_HasCustomers_ClearOfItsFurniture(ShopType type, int expected)
        {
            foreach (var (width, depth) in new[] { (8f, 7f), (10f, 9.5f) })
            {
                root = new GameObject("Shops");
                var site = new ShopSite { s0 = -width * 0.5f, s1 = width * 0.5f, depth = depth, door = Vector2.zero, outward = Vector2.down, type = type, buildingId = 7 };
                var shop = ShopBuilder.Build(site, 0f, 4.5f, null, root.transform, saveMesh: false);
                var people = shop.GetComponentsInChildren<IndoorPerson>();
                Assert.AreEqual(expected, people.Length, $"{type} {width}x{depth}");
                var boxes = shop.GetComponentsInChildren<BoxCollider>().Where(b => !b.isTrigger).ToArray();
                foreach (var p in people)
                {
                    var capsule = p.GetComponent<CapsuleCollider>().bounds;
                    foreach (var b in boxes) Assert.IsFalse(capsule.Intersects(b.bounds) && b.bounds.size.y > 0.2f && b.bounds.min.y < 1.5f, $"{type}: customer at {p.transform.position} is in {b.bounds}");
                }
                Object.DestroyImmediate(root);
            }
        }
    }
}
```

The floor and ceiling are not shell `BoxCollider`s, and the shop's solid boxes are raised furniture. If a floor or ceiling box does appear in `boxes`, the `min.y < 1.5f` and `size.y > 0.2f` filters exclude it. Check `ShopSite`'s field names in `ShopCollidersTests`.

- [ ] **Step 2: Run the tests.** Expected: compile errors.

- [ ] **Step 3: Implement `ShopCrowd.cs`**

```csharp
using System.Collections.Generic;
using System.Linq;
using NycGame.World;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where customers stand in a walk-in shop (local u along the face, w inward from the glass): clear of the furniture,
    /// the counter, the way from the door to the gift pickup, and each other. Cafés, the bar and the pizzeria get a
    /// chatting pair; the bakery and the boutique two browsers; the rest one.
    /// </summary>
    public static class ShopCrowd
    {
        public const float Clearance = 0.45f, Step = 0.25f;

        public static bool Pair(ShopType t) => t == ShopType.Coffee || t == ShopType.Bar || t == ShopType.Pizza;
        static int Singles(ShopType t) => t == ShopType.Bakery || t == ShopType.Boutique ? 2 : 1;

        public static bool IsFree(Vector2 p, float hw, float depth, IList<Rect> avoid)
        {
            var cs = ShopBuilder.CustomerSpot(hw, depth);
            if (p.x < cs.x - 0.2f || p.x > hw - Clearance || p.y < 1.4f || p.y > depth - Clearance) return false;
            if (p.x < 0.6f && p.y < cs.y + 0.6f) return false;
            if ((p - cs).sqrMagnitude < 1.1f * 1.1f) return false;
            foreach (var r in avoid)
                if (Rect.MinMaxRect(r.xMin - Clearance, r.yMin - Clearance, r.xMax + Clearance, r.yMax + Clearance).Contains(p)) return false;
            return true;
        }

        public static List<Vector2> Spots(ShopType type, float hw, float depth, IList<Rect> avoid, int seed)
        {
            var free = new List<Vector2>();
            for (float w = 1.4f; w <= depth - Clearance; w += Step)
                for (float u = -hw; u <= hw; u += Step)
                    if (IsFree(new Vector2(u, w), hw, depth, avoid)) free.Add(new Vector2(u, w));
            var rng = new System.Random(seed);
            free = free.OrderBy(_ => rng.Next()).ToList();

            var result = new List<Vector2>();
            if (Pair(type))
            {
                foreach (var a in free)
                {
                    foreach (var offset in new[] { new Vector2(0f, 0.9f), new Vector2(0.9f, 0f) })
                        if (IsFree(a + offset, hw, depth, avoid)) { result.Add(a); result.Add(a + offset); return result; }
                }
                return result;
            }
            foreach (var a in free)
            {
                if (result.Count == Singles(type)) break;
                if (result.All(r => (r - a).magnitude >= 1.2f)) result.Add(a);
            }
            return result;
        }

        /// <summary>A browsing customer faces the nearest furniture within 2.5 m, otherwise into the shop.</summary>
        public static Vector2 Facing(Vector2 spot, IList<Rect> avoid)
        {
            Vector2 best = Vector2.up;
            float bestDistance = 2.5f;
            foreach (var r in avoid)
            {
                var nearest = new Vector2(Mathf.Clamp(spot.x, r.xMin, r.xMax), Mathf.Clamp(spot.y, r.yMin, r.yMax));
                float d = Vector2.Distance(spot, nearest);
                if (d > 0.01f && d < bestDistance) { bestDistance = d; best = (nearest - spot).normalized; }
            }
            return best;
        }
    }
}
```

- [ ] **Step 4: Record the furniture in `ShopBuilder`'s `Ctx`**

Add the list and the method:

```csharp
            public readonly System.Collections.Generic.List<Rect> avoid = new System.Collections.Generic.List<Rect>();
            public void Avoid(float u0, float u1, float w0, float w1) => avoid.Add(Rect.MinMaxRect(Mathf.Min(u0, u1), Mathf.Min(w0, w1), Mathf.Max(u0, u1), Mathf.Max(w0, w1)));
```

In `Box`, before `if (!solid) return;`:

```csharp
                if (solid) Avoid(u0, u1, w0, w1);
```

Add these `Avoid` calls at the start of the named pieces:
- `Bistro`: `x.Avoid(u - 0.45f, u + 0.45f, w - 0.85f, w + 0.85f);`
- `Rack`: `x.Avoid(u - 0.3f, u + 0.3f, w0, w1);`
- `CocktailBar`, after the stools loop: `x.Avoid(cu + 0.55f, cu + 1.05f, w0, w1);`. Inside the booth loop: `x.Avoid(bu0, hw, b, b + 2f);`.
- `Espresso`, after the standing bar: `x.Avoid(hw - 0.5f, hw, 1.6f, depth - 1.4f);`
- `Pizzeria`, after the wood box: `x.Avoid(1.25f, 1.65f, depth - 1f, depth - 0.2f);`
- `Florist`, at the topiaries: `x.Avoid(-hw + 0.25f, -hw + 0.95f, depth - 0.95f, depth - 0.25f); x.Avoid(hw - 0.95f, hw - 0.25f, depth - 0.95f, depth - 0.25f);`
- `Apothecary`, after the ladder: `x.Avoid(hw - 1.25f, hw, wl - 0.3f, wl + 0.3f);`

- [ ] **Step 5: Add customers.** In `Build`, after `AddGiftCounter(...)`, call `AddCustomers(site, x, interior.transform, hw, depth, center);`, then add:

```csharp
        /// <summary>One or two customers standing clear of the furniture and the gift pickup.</summary>
        static void AddCustomers(ShopSite site, Ctx x, Transform interior, float hw, float depth, Vector3 center)
        {
            var spots = ShopCrowd.Spots(site.type, hw, depth, x.avoid, site.buildingId);
            if (spots.Count == 0) return;
            float y = x.origin.y;
            Vector3 World(Vector2 s) => center + x.L(s.x, 0f, s.y);
            var plan = new CrowdPlan();
            if (ShopCrowd.Pair(site.type) && spots.Count == 2)
            {
                Vector3 a = World(spots[0]), b = World(spots[1]), mid = (a + b) * 0.5f;
                plan.Group(mid.x, y, mid.z, 2, Vector3.Distance(a, b) * 0.5f, x.Yaw(a - mid));
            }
            else
                foreach (var s in spots)
                {
                    var p = World(s);
                    var d = ShopCrowd.Facing(s, x.avoid);
                    plan.Single(p.x, y, p.z, x.Yaw(x.r * d.x - x.n * d.y));
                }
            CrowdSpawner.Spawn(plan, interior, "Customers", site.buildingId);
        }
```

- [ ] **Step 6: Recompile and run the tests.** Expected: all pass. If a shop type finds no spot at the smaller size, loosen only that shop's `Avoid` padding, never `IsFree`'s door-path rule.

- [ ] **Step 7: Commit**

```bash
git add Assets/Game/Editor/City/ShopCrowd.cs Assets/Game/Editor/City/ShopBuilder.cs Assets/Game/Tests/EditMode/ShopCustomersTests.cs
git commit -m "feat: customers browsing and chatting in the walk-in shops"
```

---

### Task 10: The people atlas

**Files:**
- Create: `Assets/Game/Editor/Life/PeopleAtlasBuilder.cs`
- Modify: `Assets/Game/Editor/WorldBuilder.cs` (call `PeopleAtlasBuilder.Build()` right after `IndoorPeopleBuilder.BuildAll()`)
- Modify: `Assets/Game/Editor/Look/MaterialLibrary.cs` (the `Mat.InteriorWindow` case sets `_People`)
- Test: `Assets/Game/Tests/EditMode/WindowPeopleTests.cs`

**Interfaces:**
- Consumes: Task 5's prefabs.
- Produces: `PeopleAtlasBuilder.Path`, `Columns = 8`, `Rows = 2` (cells 256×512), `Build() : Texture2D`. The `InteriorWindow` material gets the `_People` texture.

- [ ] **Step 1: Write the failing test**

```csharp
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEditor;
using UnityEngine;

namespace NycGame.Tests
{
    public class WindowPeopleTests
    {
        [Test]
        public void TheAtlas_HasSixteenPeople_OnClearBackgrounds()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(PeopleAtlasBuilder.Path);
            Assert.NotNull(atlas);
            Assert.AreEqual(2048, atlas.width);
            Assert.AreEqual(1024, atlas.height);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PeopleAtlasBuilder.Path);
            Assert.IsTrue(importer.DoesSourceTextureHaveAlpha());
            Assert.AreEqual(atlas, MaterialLibrary.Get(Mat.InteriorWindow).GetTexture("_People"));
        }
    }
}
```

- [ ] **Step 2: Run the test.** Expected: compile error.

- [ ] **Step 3: Implement `PeopleAtlasBuilder.cs`**

```csharp
using System.IO;
using NycGame.Life;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Sixteen indoor people rendered front-on in different poses into a 2048 x 1024 atlas (8 x 2 cells, each 1 m wide and
    /// 2 m tall with the feet at the bottom), for the people painted into shop windows and entrance glass.
    /// </summary>
    public static class PeopleAtlasBuilder
    {
        public const string Path = IndoorPeopleBuilder.Folder + "/PeopleAtlas.png";
        public const int Columns = 8, Rows = 2, CellWidth = 256, CellHeight = 512;
        static readonly string[] Poses = { "Idle", "Talk", "Phone", "Look", "Listen", "Drink", "Idle2", "Talk2" };

        public static Texture2D Build()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var rt = new RenderTexture(CellWidth, CellHeight, 24, RenderTextureFormat.ARGB32);
            var atlas = new Texture2D(Columns * CellWidth, Rows * CellHeight, TextureFormat.RGBA32, false);
            try
            {
                var cam = new GameObject("AtlasCamera").AddComponent<Camera>();
                SceneManager.MoveGameObjectToScene(cam.gameObject, scene);
                cam.scene = scene;
                cam.orthographic = true;
                cam.orthographicSize = 1f;
                cam.aspect = 0.5f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 10f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.targetTexture = rt;
                cam.transform.SetPositionAndRotation(new Vector3(0f, 1f, 4f), Quaternion.Euler(0f, 180f, 0f));
                foreach (var (euler, intensity) in new[] { (new Vector3(25f, 160f, 0f), 1.1f), (new Vector3(10f, 220f, 0f), 0.5f) })
                {
                    var light = new GameObject("Light").AddComponent<Light>();
                    SceneManager.MoveGameObjectToScene(light.gameObject, scene);
                    light.type = LightType.Directional;
                    light.intensity = intensity;
                    light.transform.rotation = Quaternion.Euler(euler);
                }

                for (int cell = 0; cell < Columns * Rows; cell++)
                {
                    var person = (GameObject)PrefabUtility.InstantiatePrefab(IndoorPeopleBuilder.Load(cell), scene);
                    person.transform.rotation = Quaternion.Euler(0f, (cell * 37 % 50) - 25f, 0f);
                    var animator = person.GetComponent<IndoorPerson>().animator;
                    var graph = PlayableGraph.Create("Pose");
                    try
                    {
                        var clip = Clip(animator, Poses[cell % Poses.Length]);
                        var playable = AnimationClipPlayable.Create(graph, clip);
                        AnimationPlayableOutput.Create(graph, "Out", animator).SetSourcePlayable(playable);
                        graph.Evaluate();
                        playable.SetTime(clip.length * 0.3f);
                        graph.Evaluate();
                        var black = Render(cam, rt, Color.black);
                        var white = Render(cam, rt, Color.white);
                        var px = new Color[black.Length];
                        for (int i = 0; i < px.Length; i++)
                        {
                            float a = Mathf.Clamp01(1f - ((white[i].r - black[i].r) + (white[i].g - black[i].g) + (white[i].b - black[i].b)) / 3f);
                            px[i] = a > 0.01f ? new Color(black[i].r / a, black[i].g / a, black[i].b / a, a) : Color.clear;
                        }
                        atlas.SetPixels((cell % Columns) * CellWidth, (cell / Columns) * CellHeight, CellWidth, CellHeight, px);
                    }
                    finally { graph.Destroy(); Object.DestroyImmediate(person); }
                }
                atlas.Apply();
                File.WriteAllBytes(Path, atlas.EncodeToPNG());
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                rt.Release();
                Object.DestroyImmediate(atlas);
            }
            AssetDatabase.ImportAsset(Path);
            TextureTools.Configure(Path, TextureTools.Kind.Color, 2048, 2048);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            MaterialLibrary.Get(Mat.InteriorWindow).SetTexture("_People", tex);
            return tex;
        }

        static AnimationClip Clip(Animator animator, string state)
        {
            foreach (var s in ((AnimatorController)animator.runtimeAnimatorController).layers[0].stateMachine.states)
                if (s.state.name == state) return (AnimationClip)s.state.motion;
            return null;
        }

        static Color[] Render(Camera cam, RenderTexture rt, Color background)
        {
            cam.backgroundColor = background;
            cam.Render();
            var read = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = previous;
            var px = read.GetPixels();
            Object.DestroyImmediate(read);
            return px;
        }
    }
}
```

In `MaterialLibrary`, in the `case Mat.InteriorWindow:` block, after `_Palette` is set:

```csharp
                    var people = AssetDatabase.LoadAssetAtPath<Texture2D>(PeopleAtlasBuilder.Path);
                    if (people != null) m.SetTexture("_People", people);
```

In `WorldBuilder.BuildAll`, add `PeopleAtlasBuilder.Build();` after `IndoorPeopleBuilder.BuildAll();`.

- [ ] **Step 4: Build the atlas and look at it.** Recompile. Run an eval that calls `PeopleAtlasBuilder.Build()`. Open the PNG (Read tool):
- 16 people, standing, feet at the cell bottoms, transparent around them;
- lit, not black. If the preview scene renders black under URP, render instead in a temporary `NewScene(EmptyScene, Additive)` far below the world, then close it.

- [ ] **Step 5: Run the tests.** Expected: all pass. Then commit the builder, `MaterialLibrary.cs`, `WorldBuilder.cs`, the test and `PeopleAtlas.png` with its meta.

```bash
git commit -m "feat: a rendered atlas of indoor people for the street windows"
```

---

### Task 11: People in shop windows and building entrances

**Files:**
- Modify: `Assets/Game/Shaders/InteriorWindow.shader`
- Modify: `Assets/Game/Editor/City/FacadeBuilder.cs:160-163, 181-191`
- Modify: `Assets/Game/Editor/Empire/EmpireStreetBuilder.cs:74` (and the line that builds `shop`)
- Test: `Assets/Game/Tests/EditMode/WindowPeopleTests.cs`

**Interfaces:**
- Consumes: Task 10's `_People` texture.
- Produces:
  - `FacadeBuilder.ShopGlassData(int sign) : Vector4` and `FacadeBuilder.EntranceGlassData(int seed) : Vector4`, both internal; a negative `w` means people.
  - `FacadeBuilder.EntranceKick = 0.1f`, `LobbyDepth = 5f`.
  - UV2.w < 0 turns on the people layer, with depth `|w|`. Feet sit 0.5 m below the glass bottom for shop cells (room ≥ 12) and 0.1 m for lobby cells (8–11).

- [ ] **Step 1: Write the failing tests** (append to `WindowPeopleTests`)

```csharp
        [Test]
        public void ShopWindowsAndEntrances_AskForPeople()
        {
            for (int sign = 0; sign < 12; sign++)
            {
                var d = FacadeBuilder.ShopGlassData(sign);
                Assert.Less(d.w, 0f);
                Assert.That(d.x, Is.InRange(12f, 15f));
            }
            for (int seed = 0; seed < 8; seed++)
            {
                var e = FacadeBuilder.EntranceGlassData(seed);
                Assert.AreEqual(-FacadeBuilder.LobbyDepth, e.w);
                Assert.That(e.x, Is.InRange(8f, 11f), "a lobby cell");
                Assert.AreEqual(1f, e.y, "lit");
            }
        }

        [Test]
        public void TheShader_HasThePeopleLayer()
        {
            var shader = Shader.Find("NycGame/InteriorWindow");
            Assert.GreaterOrEqual(shader.FindPropertyIndex("_People"), 0);
        }
```

- [ ] **Step 2: Run the tests.** Expected: compile errors.

- [ ] **Step 3: Facade data and entrance glass.** In `FacadeBuilder`:

```csharp
        internal const float EntranceKick = 0.1f, LobbyDepth = 5f;

        /// <summary>Glass of a shop you can't walk into: one of the shop rooms, lit, with people inside.</summary>
        internal static Vector4 ShopGlassData(int sign) => new Vector4(12 + sign % 4, 1f, 0f, -ShopDepth);

        /// <summary>Entrance door glass: a lit lobby (office cells 8-11) with people inside.</summary>
        internal static Vector4 EntranceGlassData(int seed) => new Vector4(8 + Mathf.Abs(seed) % 4, 1f, 0f, -LobbyDepth);
```

In `Shopfront`, replace `Glass(detail, f, glass, ShopRecess, new Vector4(12 + shop.sign % 4, 1f, 0f, ShopDepth));` with `Glass(detail, f, glass, ShopRecess, ShopGlassData(shop.sign));`.

In `Entrance`, replace `Wall(detail, Mat.DarkTrim, f, l, r, y0, transom, EntranceRecess, 1f);` with:

```csharp
            Wall(detail, Mat.DarkTrim, f, l, r, y0, y0 + EntranceKick, EntranceRecess, 1f);
            Glass(detail, f, Rect.MinMaxRect(l, y0 + EntranceKick, r, transom), EntranceRecess, EntranceGlassData(Mathf.RoundToInt(e.center.x * 13f + y0)));
```

In `EmpireStreetBuilder`, find where `shop` is built as `new Vector4(12 + …, 1, blind, 6)` and make its `w` `-6f`.

- [ ] **Step 4: The shader's people layer.** In `InteriorWindow.shader`:

1. Add `_People ("People Atlas", 2D) = "black" {}` to Properties, and `TEXTURE2D(_People); SAMPLER(sampler_People);` under `TEXTURE2D(_Palette);`.

2. Change `WindowCenter` to also return the glass size in metres:

```hlsl
            float3 WindowCenter(float3 positionWS, float2 uv, out float2 sizeM)
            {
                float3 dpx = ddx(positionWS), dpy = ddy(positionWS);
                float2 dux = ddx(uv), duy = ddy(uv);
                float det = dux.x * duy.y - dux.y * duy.x;
                det = abs(det) < 1e-10 ? (det < 0 ? -1e-10 : 1e-10) : det;
                float3 pu = (dpx * duy.y - dpy * dux.y) / det;
                float3 pv = (dpy * dux.x - dpx * duy.x) / det;
                sizeM = float2(length(pu), length(pv));
                return positionWS - pu * (uv.x - 0.5) - pv * (uv.y - 0.5);
            }
```

3. Give `Interior` four more parameters, `bool people, float seed, float2 sizeM, float floorM`. Then, after the furniture block and before `return color;`, add:

```hlsl
                // People standing on two planes nearer than the furniture, picked by the window's hash; the far one first.
                if (people)
                {
                    float2 gx = ddx(input.uv) * sizeM * float2(0.125, 0.25), gy = ddy(input.uv) * sizeM * float2(0.125, 0.25);
                    [unroll] for (int k = 1; k >= 0; k--)
                    {
                        float h = frac(seed * (7.31 + k * 3.17) + k * 0.37);
                        if (h > 0.62) continue;
                        float plane = depth * (0.22 + 0.2 * k);
                        float tp = plane / -d.z;
                        if (tp >= t) continue;
                        float2 pp = (p + d * tp).xy;
                        float cx = 0.18 + 0.64 * frac(h * 13.7);
                        float2 local = float2((pp.x - cx) * sizeM.x + 0.5, (pp.y * sizeM.y + floorM) * 0.5);
                        if (pp.y < 0 || any(local < 0) || any(local > 1)) continue;
                        if (frac(h * 5.3) > 0.5) local.x = 1 - local.x;
                        int cell = (int)(frac(h * 31.7) * 16);
                        float2 uvP = (float2(cell % 8, cell / 8) + clamp(local, 0.002, 0.998)) * float2(0.125, 0.5);
                        half4 person = SAMPLE_TEXTURE2D_GRAD(_People, sampler_People, uvP, gx, gy);
                        color = lerp(color, person.rgb * lerp(1.0, 0.55, plane / depth), person.a);
                    }
                }
```

`gx` and `gy` come from `ddx(input.uv)` taken before any branch on the hash. They are uniform per window, so the gradients are valid.

4. In `frag`:
   - replace the `depthM` line with `float depthM = input.data.w != 0 ? abs(input.data.w) : 3.5;` and add `bool people = input.data.w < 0;`;
   - change the centre line to `float2 sizeM; float3 center = WindowCenter(input.positionWS, input.uv, sizeM);`;
   - change the `Interior(...)` call to `Interior(input, room, depthM, viewTS, hitDepth, people, NycHash(cell + 11.3), sizeM, room >= 12 ? 0.5 : 0.1)`.

   The `cell` and `NycHash` values are already computed above the call; keep the order so `cell` is declared before it is used.

- [ ] **Step 5: Recompile and run the tests.** Expected: all pass, including `EmpireStreetTests` and `EmpireFacadeTests`. Check the Console for shader compile errors (`Shader error in 'NycGame/InteriorWindow'`) and fix any before going on.

- [ ] **Step 6: Commit**

```bash
git add Assets/Game/Shaders/InteriorWindow.shader Assets/Game/Editor/City/FacadeBuilder.cs Assets/Game/Editor/Empire/EmpireStreetBuilder.cs Assets/Game/Tests/EditMode/WindowPeopleTests.cs
git commit -m "feat: people painted into shop windows and lit entrance lobbies"
```

---

### Task 12: Build World and play checks

**Files:** generated scenes and assets only; agent scripts stay git-ignored.

- [ ] **Step 1: Run Build World.** Check the Editor log for `[NYC] World built`, then look for errors. Expected: no `[NYC]` errors, no `Person_… is missing`, no shop over its triangle budget.

- [ ] **Step 2: Run the full test suite.** Expected: everything passes (about 405 tests).

- [ ] **Step 3: Play checks.** Enter play mode and boot (see Commands). Use the Stage 4 teleport scripts in `AgentScripts/` and `Builds/agent/` to visit each place. Take a snapshot at each and embed them for the user.

  | Place | What to check |
  |---|---|
  | Meridian lobby | Concierge behind the desk. Groups take turns talking. The walker paces and stops when the player steps in front. The aisle and elevators are clear. Heads turn as the player passes. |
  | Shop interiors | Customers stand clear of counters. The gift pickup still works (walk to the florist and take the flowers). |
  | A street of shopfronts | Painted people in some windows and lit lobby glass with people in entrances, day and night. On the Low tier (`_INTERIOR_OFF`) the windows still look as before. |
  | Empire State lobby | Queue, guard, relief group. The route through the gates to the express still works. |
  | 80th floor | Readers at the photographs, the group by the model. |
  | 86th floor | People on the deck. Binoculars are free to use. |
  | 102nd floor | Lounge, bar, museum and telescopes. "Look through the telescope" works and zooms. People at the bar and plaques. |

  Check also:
  - the frame rate in the 102nd floor and the Meridian lobby with the people present (target: no worse than 10% below the Stage 4 numbers in HANDOFF);
  - that the evening story still plays (clock, party).

- [ ] **Step 4: Fix what the checks find.** Make each fix a small commit with its test where one applies. Re-run Build World if a builder changed.

- [ ] **Step 5: Commit the generated outputs.** These are the scenes, the meshes under `Generated/Meshes`, the Empire probes, `PeopleAtlas.png`, and `Generated/Life/Indoor/**`. Restore every Editor side effect listed in the Global Constraints by name, then commit.

```bash
git commit -m "build: world rebuilt with the furnished 102nd floor and indoor people"
```

---

### Task 13: Handoff, web build, publish

**Files:**
- Modify: `HANDOFF.md`
- Copy: `docs/Build/*`

- [ ] **Step 1: Update `HANDOFF.md`.** Add:
  - the run fix (7e01114: `InPlace` takes the travel out of the run clip; the test `WalkAndRun_KeepTheBodyOverTheLineHeRuns`);
  - the 102nd floor's decor;
  - the indoor people system (prefabs, plans, spawner, streamer, logic) and how to add people to a new interior (write a `People()`/`KeepClear()` pair and test it with `CrowdAsserts.Clear`);
  - the window people layer (UV2.w < 0);
  - the new test count and the web data size.

- [ ] **Step 2: Web build.** Queue it with `unity command build run --project-path .`, then count the `Build Finished, Result` lines in the Editor log. Check the data file size: stop and shrink if it is over 85 MB; never publish over 90 MB.

- [ ] **Step 3: Smoke-test the build.** Run `python -m http.server 8765 --directory WebBuild` in the background, then `python Builds/agent/web_check.py http://localhost:8765/ Builds/agent/web_check.png`. Look at the screenshot.

- [ ] **Step 4: Publish.** Copy `WebBuild/Build/*` into `docs/Build/`, leaving `docs/index.html` and `docs/TemplateData` alone. Commit `HANDOFF.md` and `docs/Build/*`, then run `git push origin luxury-phase-3:main` with the approval card. Then run `Builds/agent/reimport_urp.cs`.

```bash
git commit -m "docs: handoff for lively interiors; publish the web build"
```

---

## Self-Review

**Spec coverage:**
- **102nd lounge and observatory:** Tasks 1–2 (sofa groups, bar, plants, lamps, telescopes, plaques, mast case, map table, walkway, sky door clear area, no new lights).
- **Six avatars × three looks, clips, prefab rules:** Tasks 3 and 5.
- **Groups, singles, walkers, head turn:** Task 4. **Placement and spawning:** Task 6.
- **People per interior:** Tasks 7 (Empire State), 8 (Meridian) and 9 (shops). **Streaming:** Task 8 (Meridian); the Empire State interiors stream as scenes and shop customers stream with their shop interiors.
- **Atlas and window people:** Tasks 10–11 (shop windows, entrances, Low-tier fallback through `_INTERIOR_OFF`).
- **Web size:** Task 13.
- **Run fix in the handoff and the web build:** Task 13.
- **Out of scope** (seated people, upper-floor windows): not planned.

**Placeholder scan:** every code step carries its code. The only "read first" items are `EmpireGalleryBuilder.Build`'s parameter names and `fetch_assets.py`'s arguments, and both name the exact file.

**Type consistency:**
- `CrowdPlan.Single/Group/Walker`, `CrowdSpawner.Spawn(plan, parent, name, seed)`, `IndoorPerson` public fields and `IndoorRole` match across Tasks 4–9.
- `ExhibitKind` and `Exhibit` are nested in `EmpireTopFloorPlan`. Code outside that class refers to them as `EmpireTopFloorPlan.ExhibitKind`; the tests need `using static NycGame.EditorTools.EmpireTopFloorPlan;` or the qualified name, so add that `using static` to `EmpireTopFloorTests` and `InteriorPeopleTests`.
- `L.Landing`, `L.ViewerSpot`, `L.Shrink`, `L.Box` and `L.Footprint` must be public in `EmpireTopLayout`.
