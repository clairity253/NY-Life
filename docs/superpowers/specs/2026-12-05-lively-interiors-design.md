# Lively interiors: the 102nd-floor lounge, people indoors and people behind shop windows — design

## Goal

The city's interiors feel inhabited. The bare 102nd-floor observatory becomes a furnished sky lounge with
observatory exhibits; realistic people stand, chat and stroll in the Meridian lobby, the Empire State lobby, the
walk-in shops and the Empire State's 80th, 86th and 102nd floors; and every street-level shop window and glass
entrance in the city shows a room with a few people in it.

## Decisions (from the user)

- The 102nd floor is both a sky lounge and an observatory museum.
- Indoor people are mostly standing and chatting in small groups or browsing, with a few walking short loops.
- Indoor people are the realistic Rocketbox people (the player's and party guests' style), with outfit colour
  variants so repeats are less obvious.
- People go in the Meridian lobby, the Empire State lobby, the 8 walk-in shops, the Empire State 80th, 86th and
  102nd floors, and (faked) behind other buildings' street-level windows and entrances.
- Street windows use fake depth (interior mapping), not real 3D people.
- The straight-running fix (commit `7e01114`) ships with this work's web build.

## 1. The 102nd floor: sky lounge and observatory

Today `EmpireTopFloorBuilder` builds white marble, floor-to-ceiling panes, a brass rail, a cove light and the
sky car's core in the middle. The room is otherwise empty.

- A walkway at least 1.5 m wide stays clear along all four walls of glass, and a 2 m by 2 m area in front of the
  sky car's doorway stays clear. Furniture stands between the walkway and the core.
- **Lounge half** (the half of the room on the core's west side):
  - Two seating groups facing the glass, each on a `DecoPieces.Rug`: a velvet sofa (`Prop.SofaVelvet` or
    `Prop.SofaWine`), two armchairs (`Prop.ArmChairVelvet` / `Prop.ArmChairLeather`) and a low marble table
    (`DecoPieces.CoffeeTable`) with a `DecoPieces.FloorLamp` beside each group.
  - A champagne bar against the core's west face: a walnut-and-brass counter (`DecoPieces.BackBar` behind it on the
    core wall, a counter front built from boxes), three `Prop.BarStool`s, bottles and glasses on the counter.
  - Potted palms (`Prop.PottedPlant`) in the corners.
- **Observatory half** (the core's east side):
  - Three brass telescopes on tripods at the glass, each a `Binoculars` (same interaction, camera and zoom as the
    86th floor's coin-operated binoculars; the prompt says "Look through the telescope"). One looks north
    (Central Park), one east (the East River), one south (downtown).
  - Three history plaques on brass lecterns (generated text textures in the style of `EmpireGalleryBuilder`'s
    captions): the building's opening in 1931, the mast built to moor airships, and the 102nd-floor observatory.
  - A glass case with a model of the mast and an airship tethered to it, on a walnut plinth.
  - A map table: a walnut table with a glass top over a top-down map of the game's Manhattan, generated from
    `CityGrid` and `HorizonPlan` (streets, blocks, the park, the rivers), with a brass star at the Empire State.
- Lighting: the four existing ceiling point lights stay; the floor lamps and the case and bar get small emissive
  glows (no extra point lights, so the room keeps within URP's per-object light limit).
- All placements live in `EmpireTopFloorPlan` (pure, tested): items with footprints; tests check that the walkway
  and the doorway area stay clear, that nothing overlaps the core or another item, and that every telescope stands
  at the glass. The builder adds box colliders for the furniture from the same footprints.

## 2. People indoors

### Characters

- **Avatars:** the six Rocketbox avatars already in the project (`Business_Female_01..03`, `Business_Male_02, 03,
  05`). The player's `Business_Male_01` is not used, so nobody looks like the player.
- **Outfit variants:** each avatar gets three colour variants of its clothing material (for example navy, charcoal,
  camel, burgundy, forest green), made by tinting the albedo in a material copy. Skin, hair and face materials are
  shared. That gives 18 looks from six meshes and no new textures.
- **Clips:** about 12 more Rocketbox clips (MIT), fetched by `Tools/Characters/fetch_assets.py` into
  `Assets/ThirdParty/Rocketbox/Animations/` and imported by the existing `CharacterImport` rules:
  - talking and listening: `m_gestic_talk_neutral_01`, `m_gestic_listen_neutral_01`,
    `f_gestic_talk_neutral_01`, `f_gestic_listen_neutral_01` (or the nearest names in the library);
  - single people: `m_cell_phone_textmessage` / `f_cell_phone_textmessage`, `f_idle_look_around_01`,
    `m_idle_look_around_01`, `f_drink_idle`, `f_hold_bag_idle_01`;
  - walking: `f_walk_neutral_01` (men use the existing `m_walk_neutral_01`).
  The exact names are checked against the repository's file list when fetching; any missing clip is replaced by the
  nearest available one.
- **Prefabs:** `IndoorPeopleBuilder` builds one prefab per look (`Assets/Game/Generated/Life/Indoor/Person_<n>`),
  with an Animator Controller per sex holding all its clips (states picked by name, no transitions to author
  beyond cross-fades from code), a `CapsuleCollider` (radius 0.25 m, height 1.75 m) so the player bumps into
  people rather than walking through them, `Animator.cullingMode = CullUpdateTransforms`, and texture size 1024
  (as the party guests).

### Behaviour

`IndoorPerson` (runtime) has three roles, set by the builder:

- **Group member:** stands at a spot facing the group's centre. Members take turns: one plays a talk clip for
  4-8 s while the others play listen clips, then another member talks. Turns are driven by an `IndoorGroup`
  component on the group's root (seeded random, so it doesn't repeat in lockstep across groups).
- **Single:** stands at a spot facing a given direction (a shelf, a display, the view) and cycles between idle,
  phone, look-around, drink or hold-bag clips every 8-20 s.
- **Walker:** walks a closed loop of waypoints at 1.2-1.4 m/s with the walk clip time-scaled to its stride (as
  `PlayerRigBuilder.Tune` does), turning smoothly at corners and pausing 2-5 s at some waypoints (looking around).
  If the player stands within 0.9 m ahead on its path, it stops and plays idle until the way is clear.
- Everyone turns their head toward the player when the player comes within 2.5 m and faces them (as `ShopClerk`
  does, limited to the head and neck so groups keep their shape).
- The pure parts are tested: turn order in a group (`GroupTurns`), the walker's next waypoint, heading and stop
  decision (`LoopWalk`), and the head-turn angle limits.

### Where they go

Each interior gets a placement plan (pure, tested) with spots, groups and walker loops. Tests check that every
spot and loop stays clear of doorways, elevator doors, story walk paths and furniture footprints, and that loops
don't cross each other.

| Interior | People | Plan lives in |
|---|---|---|
| Meridian lobby | 8: two chatting groups by the lounge and the Christmas tree, a single by the desk, one walker between the door and the lounge | `MeridianLobbyPeoplePlan` (keeps the aisle x 412-418 clear, `MeridianForecourtTests`' rule) |
| Empire State lobby | 10: three groups (by the mural, the information desk and the elevator bank), two singles, two walkers | `EmpireLobbyPlan` |
| Each walk-in shop | 1-2 customers browsing (singles facing shelves) besides the clerk; the bar gets a pair at the counter | `ShopBuilder.Furnish` returns customer spots next to `clerkSpot` |
| Empire 80th floor | 6: singles at the photographs and the scale model, one group, one walker round the gallery | `EmpireGalleryPlan` |
| Empire 86th floor | 8: singles at the binoculars and the fence, two groups on the deck, one walker round the pavilion | `EmpireDeckPlan` |
| Empire 102nd floor | 5: a pair at the bar, a single at a telescope, a group in the lounge | `EmpireTopFloorPlan` |

People never stand on the spots the evening story uses (gift spots, guest spots, the path to the elevator), and
never in the elevator doorways, so nothing in the story or the elevators changes.

### Performance

- The Meridian lobby's people sit under a root that `IndoorCrowdStreamer` enables only while the player is within
  60 m of the lobby (as `ShopInteriorStreamer` does for shop interiors). Shop customers live under each shop's
  interior root, so the existing streamer already switches them.
- The Empire State lobby and floors are their own scenes, loaded only around the player, so their people come and go
  with the scenes.
- At most about 20 Rocketbox people are animated at once (the Empire State lobby plus a few shop customers); the
  rest are disabled or in unloaded scenes.

## 3. People behind street-level windows (fake depth)

Today every street-level shop bay that you can't walk into uses `Mat.Storefront`: a flat 256 px painted texture.
Building entrances are doors with flat glass.

- **Shop windows:** the `Storefront` material switches to a new `NycGame/ShopWindow` shader, an interior-mapping
  shader like `InteriorWindow` but tuned for shops: a deeper room (4-6 m), shelves, racks and counters drawn into a
  shop-room atlas (8 rooms; generated by `ProceduralTextures.ShopRooms`), a warm ceiling, and a **people layer**:
  0-3 people per window on planes at 35 % and 60 % of the room's depth, picked by a hash of the window's centre.
  The painted frame, transom and sign band of the old texture are kept as an overlay.
- **People atlas:** `PeopleAtlasBuilder` renders the 18 indoor looks in a few poses (standing, walking, phone,
  talking) from the front, three-quarter and side, lit softly, into one 2048 × 1024 RGBA atlas
  (`Assets/Game/Generated/Textures/people_atlas.png`, cut-outs with alpha). The shader picks a figure, a facing and
  a mirror flip per slot, and scales it to 1.6-1.85 m.
- **Entrances:** building entrance doors get the same shader with a "lobby" room (marble floor, desk, plant) and
  0-2 people, one of them sometimes a doorman behind the desk.
- **Day and night:** the room light follows the same night globals as `InteriorWindow` (`NycNight.hlsl`), so shop
  windows light up with the ignition ripple and stay lit at night; the people are lit by the room light.
- **Low quality:** the `_INTERIOR_OFF` keyword (Low tier) falls back to the old flat look, as `InteriorWindow` does.
- The 8 walk-in shops keep their real interiors and glass; only non-enterable bays change.
- No new objects per window: one material, one shader, two textures (shop rooms and people), so the cost is the same
  across the whole city.

## Web size

Expected additions: about 12 clips (1-3 MB), the people atlas (about 1.5 MB compressed), the shop-room atlas (under
1 MB) and the 102nd-floor meshes and map texture (under 1 MB). The web build stays around 88-90 MB in total, and the
data file stays under the 90 MB stop limit (it is 73.7 MB today). If the data file goes over 85 MB, the people atlas
drops to 1024 × 512 and clip import compression goes up first.

## Testing and checks

- Edit-mode tests for every plan (clearances, overlaps, story spots), the group turns, the loop walker and the
  head-turn limits.
- A people-prefab test: every look has an Animator with all its states, a collider, and no shared clothing material
  between variants of the same avatar.
- Play-mode checks with screenshots: the 102nd floor by day and night (both halves and a telescope view), each
  interior with its people (groups taking turns, a walker stopping for the player), shop windows by day and night
  from the sidewalk, and the frame rate in the Empire State lobby.
- Build World, the web build and the browser check, as before.

## Out of scope

- Seated people (the Rocketbox seated clips need chair-height fitting per prop).
- People in upper-floor office windows.
- Conversations the player can join, or sound for the crowds beyond the existing ambience.
