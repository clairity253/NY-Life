# Handoff: NY Life (Unity WebGL NYC game)

Everything needed to pick this project up on a fresh computer with only this GitHub repo.
Last updated: 6 December 2026.

> **Where things stand right now:** the Luxury City project is under way. Phases 0 (night-lighting
> fixes), 1 (Art Deco penthouse) and 2 (shops, plus the Empire State / pencil tower fixes) are done
> and on `main`. Phase 3 (streets) and the Meridian's grand lobby and forecourt are built and
> shipped to `main` with a fresh web build. See section 2, item 6. The Empire State visit is complete:
> stage 1 (the limo, item 9), stage 2 (the full-size tower and its lobby, item 10), stage 3 (the
> elevators, the 80th floor and the 86th-floor deck, item 11) and stage 4 (the 102nd floor and the view to
> the horizon, item 12) are shipped, along with fixes to the player's run and jump (item 13). The
> "lively interiors" project (item 14) furnished the 102nd floor and put people indoors and in the
> street windows.

- Repo: https://github.com/clairity253/NY-Life (branch `main`)
- Playable web build: GitHub Pages serves the `docs/` folder of `main`
  (https://clairity253.github.io/NY-Life/). Add `?fps` to the URL for a frame counter.
- Author identity for commits: **Anonymous <anonymous@example.com>**. Do not put a real name anywhere
  in the project (code, docs, commits, credits).

---

## 1. What the game is

A short evening in a stylised Manhattan at golden hour. You play a man in a black suit. Mara texts
that her rooftop party at the Meridian, a hero Art Deco skyscraper, starts at sunset, and the sun is
really going down. You can pick up flowers, pizza or wine at shops near the tower, then ride the
elevator to the penthouse. On the terrace the sun sets, the city switches on in a ripple and fireworks
start over the river. An end card sums up the evening, and you can keep walking the city at night.

Controls: WASD move, mouse look, Shift run, Space jump, E interact (shop counters, elevator call button
and panel), mouse wheel zoom, Esc pause (frees the cursor), left click to resume.

## 2. What has been built so far

Four design specs live in `docs/superpowers/specs/`, and the first three have implementation plans in
`docs/superpowers/plans/`. Read them for full detail.

1. **NYC Penthouse** (`2026-12-01-nyc-penthouse*.md`), done: city grid, streets, buildings, hero tower,
   lobby, working elevator, penthouse and terrace, player and camera, UI, settings, audio, quality
   tiers (Low/Medium/High), WebGL build.
2. **Living City** (`2026-12-01-living-city*.md`), done: traffic lights, a road network, car traffic,
   pedestrians, spawn ring, pigeons, street furniture, road markings, flags, ambient sound, footsteps,
   `?fps` overlay. Also fixed the "white flash" bug (NaN normals on manhole covers made bloom blow out).
3. **Better Buildings** (`2026-12-01-better-buildings*.md`), done (all 11 tasks):
   - Facade layout per building face, new styles (Art Deco, cast-iron lofts, glass towers, walk-ups).
   - Interior-mapped windows (one shader fakes a room behind every window; per-window data in UV2).
   - A detail kit: fire escapes, AC units, awnings, canopies, gates, water towers, vents, cornices.
   - Roofs with parapets, bulkheads, penthouse cores, water towers and Art Deco crowns.
   - Three LOD levels per building plus a separate Props renderer.
   - **8 enterable shops** near the Meridian (deli, pizza, pharmacy, coffee, florist, bakery, boutique,
     bar) with interiors, a clerk, their own ambient sound, and streaming on/off by distance.
   - Landmarks in the distant skyline: Empire State, Chrysler, three pencil towers, One World Trade.
   - Distant skyline drawn by one `FarFacade` shader (world-space window grid, lit windows per building)
     with five building types (brick slab, setback, glass slab, pyramid crown, spire) and blinking red
     aviation lights on towers over 150 m.
   - `LookSetup` (fog 0.0008; bloom threshold 1.1, intensity 0.6, scatter 0.65, clamp 40; three baked
     street reflection probes) and `QualityLook` on the camera. Low turns off interior windows, bloom,
     probes and shop lights; LOD bias is 0.45 / 1.0 / 1.7 for Low / Medium / High.
4. **Golden Hour** (`2026-12-03-golden-hour-design.md`), done on branch `golden-hour`. `NycGame.Story.Evening`
   owns the run (`Opening → Exploring → Ascending → Finale → Night`, outcome on time or late):
   - Attract-mode flyover under a letterboxed NEW YORK title; a click blends down to the player.
   - Mara's texts on a phone card, and a HUD clock from 7:42 PM to sunset at 7:51 PM (300 s of play).
   - The florist, pizza place and bar (sign WINE & LIQUOR) are always the nearest walk-in shops south,
     west and east of the Meridian. Each has a counter gift; the bouquet and pizza box are carried in a
     bent right arm, and each gift shows at the party.
   - The player is the Quaternius `Man_Suit` rig with idle/walk/run, jump and land; party guests clap.
   - The elevator ride stays inside the car, with a floor counter at the top left.
   - The terrace finale: a crane shot from beside him at the rail, a 14 s sunset driven by `DayCycle`
     (sky, sun, fog, window shaders, lamps, car lights), the ignition ripple out from the Meridian,
     music, cheering guests, and a fireworks show (`Fireworks`) launched 1.2 km west, past the edge of
     the city, so the shells rise from the horizon behind the skyline.
     The end card waits for the show to finish. Fireworks repeat every 90 s at night while up high.
   - Running late sets the sun wherever the player is; the fireworks still play on the terrace.
5. **All-night fireworks** (`2026-12-03/04` specs and plans), done and on `main`: the finale is now a
   4-minute show in a 360° ring around the Meridian, then a toast summary, then a 60 s sunrise while the
   city's windows switch off in a reverse ripple (`EmissionBands` / `DayCycle.Douse`). The player can keep
   playing afterwards, and the pause menu has **Play again**. Distant windows at night are sparse
   "specks" (`FarFacade.shader`) so the far skyline looks realistic.
6. **Luxury City** (`docs/superpowers/specs/2026-12-04-luxury-city-design.md`), in progress. Art Deco
   glamour throughout, hybrid sourcing (code-built plus CC0 models), web size limit set by GitHub Pages
   (no single published file over 100 MB, warning above 50 MB; site under 1 GB). Delivered in phases, each with its own plan in
   `docs/superpowers/plans/`:
   - **Phase 0, fixes** (`2026-12-04-luxury-city-phase-0.md`), branch `luxury-phase-0`:
     - Done and committed (158 tests pass): emission really switches on for glowing materials
       (`MaterialLibrary.Finish`); floodlit Empire State crown (`Mat.LimestoneFlood`); distant pyramid
       roofs are matte slate or copper instead of shiny steel (they glowed blue-white at night);
       facades and floodlights stay dark by day and only light with the ripple; the three pencil
       towers are one shaft each (A: cantilever and open crown, B: feathered south setbacks,
       C: plain flat top) instead of ten stacked boxes; world rebuilt and committed.
     - Web player rebuilt and published in `docs/Build` (`totalSizeBytes` 110,988,767; browser check
       clean). Merged to `main`.
   - **Phase 1, penthouse** in zones (`2026-12-05-luxury-city-phase-1.md`), branch `luxury-phase-1`:
     - Done (178 tests pass): Art Deco materials, CC0 models (see the "Done differently" note in the
       plan; the poster-only `hanging_picture_frame_01` was later dropped for a second painting),
       `DecoPieces`, `FireBowl`, `PenthousePlan`, the zoned `PenthouseBuilder`, natural marble veins,
       stronger night lights (URP point lights fall off with distance squared, so 14 / 8 intensity at
       4.6 m). World rebuilt; web build published in `docs/Build` (`totalSizeBytes` 115,384,629, browser
       check clean).
   - **Landmark fixes** (asked for after Phase 1; on the Phase 2 branch): Empire State lit like the real
     one (floodlit piers from the 72nd floor up, dim crown wash `LimestoneFlood` plus brighter
     `LimestoneWash` piers and mast, one slim observatory ring, red beacon; no glowing tier bands) and
     the pencil towers cut to 205 / 192 / 180 m with wider footprints so they stay below the penthouse
     floor (224 m), steel parapets and red beacons instead of glowing rims.
   - **Phase 2, shops** (`2026-12-05-luxury-city-phase-2.md`), branch `luxury-phase-2`: plan written;
     `ShopBuilder` rewrite (shared Deco shell, one method per shop) and `ShopBuilderTests` done; 229
     tests pass; world rebuilt and checked in play mode by day and night (commits `28ec2f7`, `25fa249`).
     Shops have no reflection probe, so mirrors use `Mat.MirrorSilver` (glossy, not metallic) and walls
     use `Mat.PaintCream` instead of the grimy plaster texture. The bar has a second `BoothLight`.
     Web build published in `docs/Build` (`totalSizeBytes` 115,929,829, browser check clean); merged to `main`.
   - **Phase 3, streets**: trees, sidewalk furniture, storefront dressing, an Art Deco plaza, holiday
     decor (`DecorPlanner` / `DecorBuilder`). Plan `2026-12-05-luxury-city-phase-3.md`. Built and
     checked in play mode (day and night) on `luxury-phase-3`; street trees carry night-only string
     lights (`Mat.FairyLight`, near and far LOD).
   - **Meridian grand arrival** (also on `luxury-phase-3`, `HeroTowerBuilder.Grandeur.cs`):
     - Forecourt between the podium and the sidewalk: limestone paving, a red carpet, two reflecting
       pools (`WestPool` / `EastPool`) with tiered fountains, arcing jets and lit rims, and trees in
       marble planters with benches. Bronze-trellised living walls cover the blank side walls of the
       hero side lots (x = 389 and 441). The two street lamps stand at the carpet's start. The old
       z = 272 planters are gone.
     - Lobby: coffered ceiling (`Mat.CofferCeiling`, glows softly), four crystal chandeliers down
       the nave, DecoFan reliefs (desk wall, lounge wall, over both elevators), marble pilasters
       with sconces, a brass compass medallion, floral urns, a lounge rug with floor lamps, desk
       lanterns and a Christmas tree.
     - The aisle x 412-418 from the door to the elevators stays clear (`MeridianForecourtTests`).
     - Lighting fixes: the lobby is its own mesh (`LobbyStatic`) so its 4 point lights (now
       15 intensity at y 5.95) aren't crowded out by the penthouse's lights. URP allows 4 extra
       lights per object. A solid bronze band box used to hide the whole lobby ceiling; it is now
       a perimeter ring.
     - Web build published (`totalSizeBytes` 115,322,486; largest file `WebBuild.data.unityweb`
       50.3 MB, under the 100 MB GitHub limit; browser check clean); merged to `main`.
7. **Festive finale, night sky, phones** (on `luxury-phase-3`, commits `98ae3f0`, `fc46faf`):
   - Grand opening (`Fireworks.PlayGrandOpening` / `GrandOpening()`), played by `Evening` in front of the
     crane's end pose: a 7-shell salvo across the frame, snowflake / tree / heart / star shapes, then
     MERRY CHRISTMAS over HAPPY NEW YEAR in dot letters (`Layer.Letter`, 5x7 `Glyphs`) that hold 3 s and
     sparkle down (`SparkleDown`). The cinematic holds 13.5 s. New burst styles: Heart, StarShape,
     Snowflake, XmasTree, Rainbow, Saturn. Ring shows launch two echoes of each shell (`RingEchoes`,
     `RingEcho`) 120 degrees apart in other styles and colours, so every direction stays busy.
   - Night sky, drawn in `SkyCycle.shader` behind everything (no fog, never over the skyline):
     procedural twinkling stars, Orion / Big Dipper / Cassiopeia / Pleiades with faint lines, and
     shooting stars. `DayCycle.StarLevel` fades them in (globals `_NycStarLevel`); `NightSky` (added by
     `DayCycle`) uploads the constellations and drives up to 4 meteors (`_NycMeteors`). The fireworks call
     `NightSky.ShootBehind` so a bright shooting star crosses behind MERRY CHRISTMAS as it pops. Fireworks are
    additive and can't hide the sky, so `ShootBehind` also uploads an angular mask of the message
    (`_NycMeteorMask*`, sized by `Fireworks.MessageHalfSize`) and the sky shader dims meteors inside it while
    the text holds. Constellations are kept small (each spans at most 14°, see `NightSkyTests`).
   - Phones: `GameInput.TouchActive` (`Application.isMobilePlatform`, or `ForceTouch` to test in the
     editor) switches to `TouchControls`: floating stick on the left, drag-to-look on the right, JUMP,
     RUN (toggle) and pause buttons, a tappable interact prompt, and a "turn your phone sideways" cover in
     portrait. No pointer lock on touch (losing it no longer pauses). Phones default to Low quality.
   - "Made with Unity" splash off (`ProjectSettings.asset`), loader logo hidden in `docs/index.html`.
   - Web build published (59.5 MB in total; largest file `WebBuild.data.unityweb` 50.3 MB; browser
     check clean).

8. **Realistic player and pet corgi** (on `luxury-phase-3`, spec and plan
   `2026-12-05-player-and-corgi*.md`):
   - Player: Microsoft Rocketbox `Business_Male_01` (MIT) at 1.82 m, black suit and black tie, with
     Rocketbox idle / walk / run / clap and UAL jump clips (`PlayerRigBuilder`, `RocketboxRig`). Party
     guests are six other Rocketbox business men and women (`PartyGuestBuilder`).
   - Import rules in `CharacterImport` (Humanoid, `CreateFromThisModel`, clips renamed to the file name,
     root height baked into the pose, Mikk tangents). Hair cards render two-sided (`_Cull 2`).
   - Corgi: "Welsh Corgi Pembroke" by ofekyovel (CC-BY-4.0, in `CREDITS.md`), decimated, rigged and
     animated in Blender by `Tools/Corgi/build_corgi.py` (idle, walk, trot, run, sit, tail wag).
     `CorgiBrain` (pure logic, tested) picks follow / sit / catch-up; `Corgi` moves it and keeps it on the
     ground; `CorgiCompanion` spawns it beside the player, rides elevators with him and reappears after
     teleports.
   - Known limits: the run slides slightly (time scale capped at 1.4), faint neck seam, player is dark on
     unlit streets at night.
   - Web build published (77 MB in `docs/`; largest file `WebBuild.data.unityweb` 67.1 MB; browser check
     clean). 280 edit-mode tests pass.

9. **Empire State visit, stage 1: streets and limo** (on `luxury-phase-3`, spec
   `2026-12-05-empire-state-visit-design.md`, plan `2026-12-05-empire-state-stage-1-limo.md`):
   - Three new block rows south of the old grid (`CityLayout.southRows = 3`, so z now runs from -360 to 620).
     `CityGrid.Blocks()` lists the original rows first and the south rows after them, so the old decor
     (trees, furniture) is unchanged. The far skyline ring was rebuilt around the larger grid. The Empire
     State Building now stands in playable block (2,-3); stage 1 only gives it colliders.
   - The road network, signals, walk graph and traffic cover the new rows. `RoutePlanner` finds the shortest
     lane path; `LimoRoute` turns two curb stops into a route.
   - The limo: a Sedan_A stretched to 7.6 m with a walnut-and-leather cabin and a Rocketbox chauffeur
     (`LifeAssetBuilder.Limo.cs`, placed by `LimoBuilder`). It waits at the Meridian curb (414, 259) and
     drives to the Empire State curb (481, -290) and back. Press E at the rear door to board.
   - `LimoDriver` states: Parked, Boarding (waits for a clear lane behind), PullingOut, Driving (a pinned,
     routed `TrafficSim` car that obeys lights and keeps its distance), PullingIn, Alighting. The player
     and corgi ride hidden on the seat. The ride takes about 3 minutes.
   - Ride controls: C or gamepad north toggles the chase view and the back-seat view; Enter or gamepad
     east skips to arrival. On touch screens these are the VIEW and SKIP buttons.
   - The camera cuts (no blend) when a ride starts or ends, and the player camera snaps after any teleport.
   - Web build published (77.6 MB; largest file `WebBuild.data.unityweb` 68.4 MB; browser check clean).
     302 edit-mode tests pass.

10. **Empire State visit, stage 2: full-size exterior and the lobby** (on `luxury-phase-3`, plan
    `2026-12-05-empire-state-stage-2-exterior-lobby.md`; code in `Assets/Game/Editor/Empire/`):
    - The tower is now full size: 121 m by 57 m, roof at 381 m, mast tip at 443 m, with the real setbacks at
      floors 6, 25, 30, 72, 81 and 86 (`EmpireLayout`). Close up, every tier has piers, spandrels, mullions
      and office windows (`EmpireFacade`). The tower has three levels of detail (`EmpireStateBuilder`;
      `LodDetail` 0.45, `LodMid` 0.1), and the detailed tiers show within about 750 m. The far skyline ring
      no longer draws its own copy.
    - Street level (`EmpireStreetBuilder`): a granite ground storey with lit shopfronts, a one-storey bronze
      Fifth Avenue portal with revolving-door drums and open swing doors, a marquee reading EMPIRE STATE
      BUILDING, the "350 FIFTH AVENUE" sign, flags, sconces, and plazas with trees and benches on the
      cross-street sides.
    - The lobby is its own scene, `Assets/Scenes/EmpireLobby.unity` (`EmpireLobbyBuilder`, `EmpireLobbyPlan`,
      `EmpireLobbyPieces`). It is a 32.5 m by 12 m hall, 12 m tall, behind the doors at (474, -290), with
      rose-marble walls (`Mat.MarbleRose`), a gold-rayed Art Deco ceiling (`Mat.DecoMural`) and three
      chandeliers. Inside are a security desk, rope lines, turnstiles with a 4 m centre gate, six brass
      elevator doors (decorative until stage 3), an OBSERVATORY · 86 · 102 sign and the skyline relief at the
      far end. It has 7 lights and its own reflection probe (`EmpireLobbyProbe`), and its area is
      `Area.EmpireLobby`.
    - `EmpireLobbyStreamer` (on the City scene's `EmpireState` object) loads the lobby additively within 60 m
      of the doors and unloads it beyond 80 m. While the lobby is unloaded, closed bronze-and-glass doors with
      a collider (`DoorBlocker`) fill the doorway.
    - Sound and camera: a hall murmur loop (`ProceduralAudio.LobbyMurmur`), the street turned down to 12%,
      three fading footstep echoes on the marble (`Footsteps.Echoes`; WebGL has no reverb), traffic at 15%,
      and a camera distance capped at 3.5 m.
    - Deviations from the plan: the lobby props are built in code, not imported; the revolving doors don't
      turn (the swing doors beside them stand open); the 17 m strips beside the tower became plazas; the
      portal is one storey tall.
    - Checked in play mode: the limo ride arrives, the player walks in through the doors and the lobby loads,
      and it unloads again back at the Meridian. Known limit: at night the hall is dimmer than by day,
      because it shares the city's night ambient light.
    - Web build published (77.2 MB; largest file `WebBuild.data.unityweb` 68.0 MB; browser check clean).
      325 edit-mode tests pass.

11. **Empire State visit, stage 3: elevators, the 80th floor and the 86th-floor deck** (on `luxury-phase-3`,
    plan `2026-12-05-empire-state-stage-3-elevators-80-86.md`; code in `Assets/Game/Editor/Empire/`):
    - `Elevator` is now a general two-stop car. Its stops are `stopPositions` (full positions, so a car can
      move sideways as well as up), with `floorNumbers` for the counter, `stopScenes` (the scene each stop
      needs: it loads before the doors open there, and the far stop's scene unloads on arrival back at the
      other end), `panelPrompts` and `rideArea`. The ride's easing and scene choices live in `ElevatorRoute`
      (tested). The Meridian's car was moved onto the new fields unchanged.
    - Two cars, built by `EmpireElevatorBuilder` into the City scene (so a car never unloads with the player
      in it): the **express** from the lobby's south-west elevator door to the 80th floor (16 s; scenes
      `EmpireLobby` and `Empire80`), and the **shuttle** from 80 to 86 (6 s; `Empire86`). The express drifts
      sideways during its ride because the lobby lies east of the narrow upper tower; it can't be seen,
      because only the car is drawn while riding. Both use `Area.EmpireElevator`, not `Area.Elevator`, so the
      evening story (which keys off the Meridian's elevator) is not triggered. `EmpireLobbyStreamer` keeps the
      lobby loaded while the player rides.
    - The 80th floor is its own scene, `Assets/Scenes/Empire80.unity` (`EmpireGalleryBuilder`,
      `EmpireGalleryPlan`): a gallery round the elevator core with framed sepia photographs on free-standing
      walls (generated, `ProceduralTextures.SepiaPhotos`, `Mat.SepiaPhoto`), a 1:220 scale model of the tower
      in a glass case, walnut-and-leather benches, real window openings through which the city shows, and its
      own probe (`EmpireGalleryProbe`). Area `EmpireFloor`.
    - The 86th floor is `Assets/Scenes/Empire86.unity` (`EmpireDeckBuilder`, `EmpireDeckPlan`): the indoor
      observatory pavilion (`EmpirePavilion`; the crown's pavilion is a little smaller than before so the
      walkway is 3.6–5 m wide) with doors on all four sides onto the open deck, the safety fence, benches and
      eight coin-operated binoculars (`Binoculars`, `BinocularMath`). Using binoculars hands the view to their
      own Cinemachine camera, which zooms from 40° to 12° over 1.2 s and pans a little with the mouse; it
      ends on interact again, on riding, or when the player is 1.4 m away. Areas: `EmpireFloor` inside,
      `EmpireDeck` outside. Probe `EmpireDeckProbe`.
    - Layout shared by both floors and the cars: `EmpireTopLayout` (rects, stops, window openings) and
      `EmpireWalls` (walls with holes); props in `EmpireTopPieces`.
    - Sound and camera: on the deck the wind loop at full volume, the street at 35% and traffic at 30%;
      indoors on 80 and 86 a quiet hum and 5% traffic; elevator motor in both cars (`AmbientAudio`'s
      `StreetShare`/`InteriorShare`/`WindShare`/`InCar`, `TrafficAudio.AreaVolume`, `CameraZoom.Limit`; all
      tested). The camera is capped at 3.5 m on 80, 3 m on the deck and 1.9 m in the cars.
    - Deviations from the plan: the props are built in code; the photographs are generated, not historical;
      the binoculars' eyepieces are at 1.62 m (not 1.45 m) so the zoomed view clears the fence's lowest rail.
    - Checked in play mode: lobby → 80 → 86 and back down, with the right scenes loading and unloading at
      each stop, the areas switching, the corgi arriving with the player each time, the binoculars zooming
      and ending on stepping away, the evening story unchanged, and no console errors. Known limits: the
      galleries are on the dim side; past the city's edge the long view shows bare ground (stage 4's horizon
      ring); the player's own look still turns the player while using binoculars, and touch look doesn't pan
      them.
    - Web build published (79.0 MB; largest file `WebBuild.data.unityweb` 69.7 MB; browser check clean).
      357 edit-mode tests pass.
12. **Empire State visit, stage 4: the 102nd floor and the view to the horizon** (on `luxury-phase-3`, plan
    `2026-12-05-empire-state-stage-4-102-and-view.md`):
    - A third car, the **sky car** (`SkyElevator`, 8 s), runs from the 86th-floor pavilion core's north face
      (a "102ND FLOOR" sign over its door) to the 102nd floor, scene `Assets/Scenes/Empire102.unity`
      (`EmpireTopFloorBuilder`, `EmpireTopFloorPlan`): a narrow white-marble room round the car's core,
      glazed floor to ceiling on every side between 12 cm steel frames every 1.6 m, with a brass rail, a cove
      of warm light, four lights and its own probe (`EmpireTopProbe`). Area `EmpireFloor`. Layout in
      `EmpireTopLayout` (`TopFloorY`, `TopRoom`, `TopCore`, `Sky`, `TopWindows`).
    - The crown's top tier has a close-up shell (`EmpireTopFloorExterior`: a smoked-glass band whose
      mullions line up with the room's frames) in the tower's detail level, and a plain block
      (`LandmarkBuilder.EmpireTopTierPlain`) in the distant levels.
    - **Altitude look:** `AltitudeView` (pure, tested) eases from street to top between 100 m and 380 m.
      `AltitudeLook` on the Main Camera raises the far clip from 3 km to 12 km just before rendering (after
      Cinemachine has set its lens); `DayCycle.Sample(day, base, height)` thins the fog to a third, so
      sunset and night still blend. Below 100 m nothing changes. The penthouse terrace (about 224 m) now sees
      a little further too.
    - **Horizon ring** (`HorizonPlan`, pure and tested; `HorizonBuilder`): flat ground out to 12 km as
      east-west strips cut at the shores (`Mat.FarLand`, `FarWater`, `FarPark`), and a few thousand low-detail
      `FarFacade` blocks out to 7 km in eight culling sectors. Manhattan sits between the Hudson (New Jersey
      beyond, with Jersey City's towers) and the East River (Brooklyn and Queens, with clusters at Long
      Island City and Downtown Brooklyn), narrows to its tip 2.1 km south of the skyline ring with the
      harbour beyond, and has Central Park (and its reservoir) north of the ring. The city's asphalt now
      covers exactly the skyline ring (`HorizonPlan.CityRect`), so no two ground surfaces overlap.
    - Deviations: the far clip and the ground reach 12 km, not the spec's 8 km (at 8 km, from 380 m up, the
      ground's edge still showed against the sky); the geography is squeezed like the rest of the map. The
      horizon is left out of the ignition ripple's radius, so the ripple keeps its pace through the city and
      the far blocks light as it finishes.
    - Checked in play mode: 86 → 102 and back with the corgi, `Empire102` loading and unloading, far clip
      12 km and fog at a third on 102, back to 3 km and full fog on the street; all four views by day and the
      lit city at night. Known limits: the far ground is flat colour; the reservoir and rivers are plain
      glossy planes; the glass reflects the room's lights at night.
    - Web build published (about 83.4 MB; the largest file, `WebBuild.data.unityweb`, is 73.7 MB). It loads
      to the title screen in the browser check with no errors. 381 edit-mode tests pass.
13. **Player run and jump fixes** (on `luxury-phase-3`):
    - Run (16ea8de): the run clip plays at its stride's speed (4.17 m/s), the hips are grounded from the toes
      and ankles keeping 35% of the flight, and `Footsteps.runStride` is 1.09, so he no longer runs sideways
      or floats.
    - Jump (6100478): the Quaternius jump clips' root faced about 165° away from the body, so they are now
      imported with the orientation baked from the body (`CharacterImport`, `keepOriginalOrientation` off for
      that library) and he faces the way he jumps. Landing blends from a held standing pose to the full
      crouch by impact speed (`PlayerAnimator.LandDepth`; the `Land` state is a blend tree on `LandDepth`), so
      a hop dips about 12 cm and a running jump lands straight into the run.
    - Straight-line run (7e01114): the loop fix-up was swaying him 40 cm side to side because the run clip
      still carried its ground travel. `InPlace` takes the travel out of the run (and walk) clip; the test
      `WalkAndRun_KeepTheBodyOverTheLineHeRuns` checks it. Hardening:
      - 7583853: the travel is taken out of the clip copy *before* it is saved, so every other Build World
        no longer restores the sway. `InPlace` is folded into `CopyClip(..., inPlace)`.
      - 7612930: the player and corgi prefabs are force-reimported after a rebuild, so a second Build World
        in one session keeps their controllers.
      - 54e8caf: regression test `TheRunSavedToDisk_StaysOnTheSpot_AfterTwoRebuildsInARow` copies the clip
        twice into a temp folder (it no longer rebuilds the real player).
14. **Lively interiors** (on `luxury-phase-3`, plan `docs/superpowers/plans/2026-12-05-lively-interiors.md`):
    - **102nd-floor decor** (`EmpireTopFloorPlan`: `Items`, `Exhibits`, `Plaques`, `MapArea`, `MapPin`,
      `People`, `KeepClear`; pieces in `EmpireTopPieces`): a lounge in the north-west and west, exhibits along
      the south strip (a model of the mast in a case, a city map table with a pin, plaques on lecterns), a bar
      on the core's west face, and three brass telescopes inside the walkway band at the north, east and
      south glass. The 1.5 m walkway along the glass (telescopes excepted), the 2×2 m clear area at the sky car
      door and the four lights are unchanged. Telescopes and binoculars share `EmpireDeckBuilder.Viewer`
      (now with a noun for the prompt, "Look through the telescope").
      - 3b3e2fb: the telescopes' camera near plane starts past their own tube (`EmpireTopPieces.TelescopeReach`,
        0.7 m), so the view shows the city instead of brass.
      - d1cb36b: binoculars and telescopes only offer a look within `BinocularMath.LeaveDistance` (1.4 m), so
        accepting never ends the look at once.
    - **Indoor people.** 18 looks from the Rocketbox avatars (MIT), each dyed into three outfits, built by
      `IndoorPeopleBuilder` into `Assets/Game/Generated/Life/Indoor/Person_<n>` (plus `Indoor/Anim` and
      `Outfits`). Each has a `CapsuleCollider` (radius 0.25, height 1.75) on Ignore Raycast and an Animator
      with `CullUpdateTransforms`; two controllers (standing and walking) use 21 new Rocketbox talk, listen,
      phone, browse and walk clips (`Tools/Characters/fetch_assets.py`, credited in `CREDITS.md`). Textures:
      the avatars' own at 1024, outfit variants at 512.
      - Runtime: `IndoorPerson` (roles Single, Group, Walker), `IndoorGroup` (takes turns talking), and the
        pure, tested `CrowdLogic` (`GroupTurns`, `LoopWalk`, `HeadTurn`: people glance at the player as he
        passes, turned from the animated pose so culled people don't twist).
      - Placing: a `CrowdPlan` (world-space singles, groups facing their middle, and walkers' loops) is
        spawned by `CrowdSpawner.Spawn(plan, parent, name, seed)`. Head counts: 102nd floor 6, 86th 10,
        80th 7, Empire State lobby 10, Meridian lobby 8 (`MeridianLobbyPeople`, a concierge and residents),
        walk-in shops 1–2 customers each (`ShopCrowd`).
      - Streaming: the Empire State interiors already stream as scenes; the Meridian lobby's people ride on
        the existing `ShopInteriorStreamer` (40/50 m), with no new streamer class.
      - People never block the story path: the Meridian aisle (x 412–418), the elevator landings, the Empire
        State queue, gates and express door, the gift pickup spots and the telescope and binocular spots.
      - **Adding people to a new interior:** write a `People()` / `KeepClear()` pair on the interior's plan
        (a `CrowdPlan` and the rects that must stay empty), test it with
        `CrowdAsserts.Clear(plan, room, solids, keepClear, where)` (it checks every spot and walk against the
        solids' footprints and the keep-clear rects), and call `CrowdSpawner.Spawn` from the builder.
      - c492e54: the indoor people prefabs are reimported after a rebuild so a second Build World in one
        session keeps their controllers. `IndoorPeopleBuilder` regenerates `Indoor/Anim` and `Outfits` with
        new GUIDs on every Build World; that churn is expected, so commit it as build output.
    - **People in the street windows.** `PeopleAtlasBuilder` renders 16 indoor people front-on into a
      2048×1024 atlas (`PeopleAtlas.png`, 8×2 cells) and sets it as `InteriorWindow`'s `_People` texture. A
      negative room depth in UV2.w adds painted people at that depth. Shop windows you can't enter and the
      new interior-mapped entrance glass (lit lobbies, office cells 8–11) use it.
      - 1314e80: glass with people carries its own 0–1 seed in the vertex data, in the blind slot (UV2.z;
        such glass has no blind), because the shader's per-pixel window centre wobbles and its hash shredded
        people on a grid edge. c9acdb7: entrances are seeded from their world position
        (`FacadeBuilder.EntranceSeed`), so same-width buildings no longer show identical lobbies.
      - On the Low tier (`_INTERIOR_OFF`) windows show no people, by design.
    - The Editor assembly has an `AssemblyInfo.cs` (`InternalsVisibleTo("NycGame.Tests.EditMode")`) so tests
      can reach internal builder helpers.
    - Frame rates in Editor play mode: the Meridian lobby runs at 141–147 fps with people against 151 without;
      the 102nd floor at 172–173 against 185. (No earlier stage 4 baseline was recorded.)
    - Web build published (about 91.0 MB; the largest file, `WebBuild.data.unityweb`, is 81.3 MB, up from
      73.7 MB; the build report puts animations at 8.9 MB uncompressed). It loads to the title screen in the
      browser check with no errors. 431 edit-mode tests pass.
    - Known minor follow-ups: lobby rooms 8 and 11 in the room atlas look alike; `MeridianLobbyPeople`
      duplicates `HeroTowerBuilder`'s obstacle coordinates; `PeopleAtlasBuilder`'s alpha recovery runs in
      gamma space; indoor walkers have one stride per gender.

The web build in `docs/` matches the code at item 14.

Deviations from the Better Buildings plan: tower windows are flat quads in front of the wall rather than
recessed; no separate cast-iron material; no colour bands on the Empire State crown; shop bays can be as
narrow as 2.4 m; low-rise side walls get ads or brick instead of windows; signs SHOES and BANK were renamed
BOUTIQUE and BAR; no reflection probes inside shops; shop interiors are fairly simple.

**Open question:** in the headless (software-rendered) browser test, surfaces near the start have a strong
red cast. It looks like that renderer mishandling reflection probes (the lobby looked pinkish there in older
builds too), but it has not been checked on a real GPU. If you see a red tint in a normal browser, the quick
fix is to disable the `City_*` probes on WebGL (or switch the game to Low quality).

### Planned next projects

- **Empire State Building visit** (spec approved: `docs/superpowers/specs/2026-12-05-empire-state-visit-design.md`).
  A chauffeured limo from the penthouse lobby drives through three new street blocks to a full-size,
  walkable Empire State Building: lobby, 80th-floor exhibits, 86th-floor open deck and the 102nd-floor
  observatory, with a long view out over the city. Delivered in four stages:
  - Stage 1, streets and limo: done (item 9).
  - Stage 2, the full-size exterior and the Art Deco lobby: done (item 10).
  - Stage 3, the elevators, the 80th floor and the 86th-floor deck: done (item 11).
  - Stage 4, the 102nd-floor observatory, an altitude-aware look and a horizon ring for the long view: done
    (item 12).
Each should get its own design spec and implementation plan in `docs/superpowers/` before coding.

## 3. Setup on a fresh computer

### Install

1. **Git** (https://git-scm.com). Git LFS is not used; everything is in normal git (about 450 MB).
2. **Unity Hub** (https://unity.com/download), then install the editor version
   **6000.6.11f1** (Unity 6.6) with the **WebGL Build Support** module.
   The exact version is in `ProjectSettings/ProjectVersion.txt`. Use the same version to avoid upgrades.
3. Optional: an editor such as Cursor, VS Code or Rider for the C# code.

### Clone

```powershell
git clone https://github.com/clairity253/NY-Life.git
cd NY-Life
git config user.name "Anonymous"
git config user.email "anonymous@example.com"
```

### Open in Unity

1. Unity Hub, then **Add**, then **Add project from disk**, then pick the cloned `NY-Life` folder.
2. Open it with 6000.6.11f1. The first import takes several minutes (Library is rebuilt and packages
   are downloaded: URP 17.6, Cinemachine 3, Input System, glTFast, Test Framework and others listed in
   `Packages/manifest.json`).
3. If asked about the new Input System or backends, choose **Yes** and let it restart.

### Play in the editor

1. Open `Assets/Scenes/Bootstrap.unity` (this scene loads `City` and `Penthouse`).
2. Press Play.

The generated scenes, meshes and materials are committed, so the game should run without rebuilding.

### Regenerate the world

All the city content is procedural and built by editor code. After changing generator code, run
the menu item **NYC > Build World** (`Assets/Game/Editor/WorldBuilder.cs`). It takes about a minute and
rewrites the scenes, meshes (`Assets/Game/Generated/`), materials, prefabs, lighting and build settings.
Commit the regenerated files together with the code (`git add -A`).

### Run the tests

**Window > General > Test Runner > EditMode**, then run everything under `NycGame.Tests`.
431 tests pass.

### Build for the web

1. **File > Build Profiles**, choose **Web** (WebGL) and switch platform if needed. The scenes are already
   set by Build World: Bootstrap, City, Penthouse.
2. Build into a folder named `WebBuild` at the project root (ignored by git). It takes about 20 minutes.
3. Copy only `WebBuild/Build`, `WebBuild/StreamingAssets` and `WebBuild/TemplateData` into `docs/`,
   replacing the old ones.
   **Do not overwrite `docs/index.html`**: it has a custom dark theme. Only touch it if the loader file
   names in `Build/` changed.
4. Commit and push. GitHub Pages republishes in a minute or two.

To test locally, serve the build folder over HTTP (opening the file directly does not work), for
example `npx http-server WebBuild` or `python -m http.server -d WebBuild`.

## 4. Project layout

| Path | What it holds |
|---|---|
| `Assets/Game/Runtime/` | Game code (player, elevator, city life, audio, UI, look, shops) |
| `Assets/Game/Editor/` | World generators: `WorldBuilder`, `City/` (planner, facades, roofs, shops, landmarks, skyline ring), `Look/` (materials, props, atlases), `Life/` (cars, people) |
| `Assets/Game/Shaders/` | Custom URP shaders (interior windows, far facade, flags and others) |
| `Assets/Game/Tests/EditMode/` | NUnit tests (`NycGame.Tests`) |
| `Assets/Game/Generated/` | Generator output (meshes, materials, prefabs). Committed. Do not hand-edit |
| `Assets/Game/Settings/` | Palette, city layout, URP quality assets (`NYC_Low/Medium/High`), post-processing |
| `Assets/Scenes/` | `Bootstrap`, `City`, `Penthouse` (generated) |
| `Assets/ThirdParty/PolyHaven/` | CC0 textures, models and HDRI (re-downloadable with `AgentScripts/download_assets.py`) |
| `AgentScripts/` | C# snippets run inside the editor for automation: build, captures, probes, play-mode checks |
| `docs/` | GitHub Pages site (web build plus `index.html`) and `superpowers/` specs and plans |

## 5. Technical notes and gotchas

- **Face convention** in `BuildingBuilder.GetFace`: face 0 = −Z, 1 = +X, 2 = +Z, 3 = −X. Seen from outside,
  the face's s axis runs to the viewer's left, so sign and mural textures need their u flipped.
- **Window data** in UV2 = (room 0–15, lit 0 off / 1 warm / 2 cool, blind 0–1, depth in m). Shops use rooms
  12–15. A negative depth paints people into the room, and then the blind slot holds their 0–1 seed. `PropLibrary.SaveMesh` must keep UV2 and vertex colours when it overwrites a mesh asset.
- **LOD** per building: `LOD(0.25, detail + props)`, `LOD(0.08, detail)`, `LOD(0, far)`.
- **Budget:** keep any single view under 1.5M triangles (`AgentScripts/scene_budget.cs`).
  The worst view was 1.08M.
- **Materials are cached as assets.** To regenerate one, delete its `.mat` under
  `Assets/Game/Generated/Materials` (or use `MaterialLibrary.RebuildAll`). The shop sign texture has
  `AgentScripts/regen_signs.cs`.
- **Do not force-reimport shaders** inside a capture script; textures render missing afterwards.
- A MonoBehaviour must live in a file with the same name as its class.
- Teleporting by disabling the CharacterController skips `OnTriggerExit`. `AreaTracker` therefore also
  checks `AreaZone.Contains` each frame.
- Bright single pixels at sunset are sun glints; Task 10's bloom clamp handles them.
- A particle system's Limit Velocity drag slows every particle by the same m/s, so fast stars fly on
  and slow ones stop dead, which turns bursts into straight lines. `Fireworks.LateUpdate` applies
  proportional (exponential) drag itself instead.
- In a batch-mode Editor the pointer cannot lock, so `GameUI` pauses the game (time scale 0) right after
  the click. A play-mode script has to set `GameUI`'s mode to playing and then disable `GameUI` before
  driving the evening.
- Teleporting the player into the elevator car never registers the car's zone, so the arrival fires at
  once. Teleport outside the doors and walk in with the CharacterController instead.
- The elevator shaft runs through the tower's solid collider blocks, so during the ride the camera's
  wall check starts inside them and throws the camera out of the car. While the player rides,
  `CameraZoom` checks only the `Elevator` layer and turns off follow damping, and `Elevator` makes the
  camera draw only the car and the player. The car's floor stops 1 cm above the sidewalk and the setback
  roof, because two floors in the same plane flicker.
- The fireworks are sized for a show 450 m away. `Fireworks.FitToDistance` scales the layout, star
  sizes and gravity by the real distance and brightens the stars against the fog, so
  `Evening.showCenter` can move without retuning.
- **Black screen in the web build** with "Cannot create required material because shader is null" in the
  browser console means URP's own blit and copy shaders were left out. The build takes them from the
  imported `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, and the Editor can re-save that
  file with an empty `m_RuntimeSettings` list. Keep the committed version (`git checkout` it), reimport
  it or restart the Editor, and build with Clean Build Cache. The build report should list
  `Shaders/Utils/CoreBlit.shader`. Always load the build in a browser before publishing it.
- **Emission needs a GI flag.** In Unity 6.6 URP, `SetMaterialKeywords` keeps `_EMISSION` on only when the
  material's `globalIlluminationFlags` is `RealtimeEmissive` or `BakedEmissive`, and reimport recomputes
  it. `MaterialLibrary.Finish` sets `RealtimeEmissive` on any material with an emission colour or map;
  `AgentScripts/refinish_materials.cs` reapplies it to every generated material.
- **Night glow groups** (`DayCycleBuilder`): facade emitters are dark until the ignition ripple passes;
  light emitters (shop lights, signs) glow all the time; lamp emitters (street lanterns plus the
  floodlights `CrownLight`, `SpireLight`, `LimestoneFlood`) follow the lamp level, which is 0 by day.
  A new glowing material must join one of these groups or it will glow in daylight.
- **Editor side effects never to commit:** URP global settings, anything in `ProjectSettings/`,
  `.vsconfig`, `NY-Life.slnx`, `Data/Plugins`, the Awning/Hair/Tie materials, `NYC_*.asset`, the TMP
  fallback font, and the re-baked `Assets/Game/Generated/Probes` after Build World. Restore them by
  name (`git restore <path>`), never `git checkout -- .`.
- **Unity empties `Temp/` every time it starts**, so keep scratch helper scripts in `Builds/agent/`
  (ignored by git, survives restarts).
- **Build World can crash the Editor** with a Direct3D 12 "device lost" error on the integrated GPU. The
  generated files are then half-written: reopen Unity and run Build World again (it succeeded on the
  second try, in about 25 s).
- When driving the Editor from the CLI while it is in the background, run
  `unity command editor set_auto_tick --project-path . -- --enabled true` first, or builds and scripts
  stall until the window gets focus.
- `unity command build run` without `--output-path WebBuild` builds into `Builds/WebGL/NYC Penthouse/`, and
  the files are then named `NYC Penthouse.*`, which `docs/index.html` doesn't load. Always pass the path.

## 6. Command-line automation (optional)

The original computer drove Unity from a terminal with the `unity` CLI and the `com.unity.pipeline`
package (already in the manifest). Run these from the project root with the editor open:

```powershell
unity recompile . --format json
unity status --until-ready
unity command test run --filter NycGame.Tests --project-path . --format json
unity command script eval --file AgentScripts/build_world.cs --timeout 1500 --project-path .
unity command script eval --file AgentScripts/capture_buildings.cs --timeout 300 --project-path .
unity command build run --target WebGL --output-path WebBuild --confirm true
```

Captures go to `Temp/Captures/`. Play-mode checks: run `open_bootstrap.cs`, then
`unity command editor.playmode start --project-path .`, wait about 25 s, then run `play_1_boot.cs`,
`play_shop_walk.cs`, `play_life_check.cs` and so on.

A headless browser check (`webcheck/check.js`, Node + Edge) lived outside the repo on the original
computer and is not needed. Opening the site in a normal browser is enough.

## 7. Resuming with an AI assistant

Point it at this file and the specs and plans in `docs/superpowers/`. The Empire State visit is complete
(items 9–12), so there is no planned project left. Good candidates for next work are the known limits
listed under items 11, 12 and 14 (dim galleries, binocular panning on touch, a richer far ground, the
indoor people follow-ups), checking
the open question about the red tint on a real GPU, or a new spec. Work on `luxury-phase-3`. Ask it to keep the
anonymous identity, keep `docs/index.html` and `docs/TemplateData`, never commit the Editor side
effects listed in section 5, and push to `main` when each phase ships.
