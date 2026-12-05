# Empire State Building visit — design

## Goal

The player can ride his own chauffeured limo from the Meridian to the Empire State Building, walk in, and follow the
real visitor route to the top: the Art Deco lobby, the 80th-floor exhibits, the 86th-floor open-air deck and the
102nd-floor glass observatory, then look out over the city through the windows. The exterior and interiors are
realistic and richly decorated.

## Decisions (from the user)

- The limo ride is a real drive through the streets and traffic, with a Skip option.
- The visit is free exploration at any time. The evening story, its clock and the party are unchanged.
- The full visitor route is walkable: lobby, 80th floor, 86th deck and 102nd floor.
- Build approach: the building and interiors are built from code like the rest of the city, with downloaded props
  where they look best up close (CC0, MIT or CC-BY with credit in `CREDITS.md`).
- The corgi comes along everywhere: into the limo, through the lobby and up to the decks.

## 1. Getting there

### Streets to the Empire State block

Today the Empire State Building is skyline scenery in ring block `(hero.x, -3)`, three blocks south of the playable
grid, at 80 % of its real footprint, with no streets, traffic or colliders.

- The playable grid grows south by three full block rows (`z = -3 .. -1`, all five columns). The road network and
  traffic only work on a rectangular grid, so the extension spans the whole width rather than only the hero column.
  The new blocks get streets, sidewalks, traffic lights, trees and ordinary buildings from the existing city,
  street-dressing and traffic code.
- The new rows are generated after the existing ones, so every existing block, shop, plaza and tree stays exactly as
  it is. The far skyline ring and the manhole covers are random filler and are reshuffled once.
- The landmark validation that keeps landmarks off the playable grid allows the Empire State Building as the one
  landmark standing in a playable block. Its block gets a sidewalk but no ordinary buildings.
- In stage 2 the Empire State Building grows to 121 × 57 m. The real building is 129 m long, but a block only has
  121 m inside its sidewalks. Its long side faces the cross streets and its short side faces Fifth Avenue, as in
  real life, with the main entrance on the Fifth Avenue (east) side. Roof 381 m and tip 443 m are unchanged. In
  stage 1 the existing skyline model stays, with colliders added so it can't be walked through.

### The limo

- A black stretch limousine waits at the curb in front of the Meridian's main entrance. It is the game's black
  Quaternius sedan (CC0) stretched by 3 m through the middle to 7.6 m, with a code-built cabin: leather benches,
  walnut panels, a brass-trimmed bar, a glass partition and a soft light strip along the ceiling. It has working
  headlights and tail lights (`CarLights`).
- A chauffeur (Rocketbox `Business_Male_03` in his dark suit; there is no cap asset) stands by the rear door. He
  gets in when the ride starts and stands by the door again on arrival.
- The interact prompt on the rear door says "Ride to the Empire State Building". On use, the player and corgi get in
  (fade through the door; the player rides like an elevator rider, `BeginRide` on the limo), and the limo drives.
- The route runs over the road network's lanes from the Meridian curb to the Empire State curb. The limo uses the
  traffic system's rules: it stops at red lights and keeps its distance from the car ahead. Other cars treat it
  as traffic.
- Camera: by default an exterior chase camera trails the limo. A key or the touch button switches to a back-seat
  view looking out of the side window. A "Skip" prompt teleports the limo to the end of the route.
- On arrival the limo pulls up at the entrance; the player and corgi step out onto the sidewalk (`EndRide` and
  `Teleport`). The limo waits there. Its prompt now says "Ride back to the Meridian", and that ride ends at the
  Meridian curb. Only one limo exists; it is always at one of the two curbs or driving between them.

## 2. The building and its interiors

### Exterior

- Close up, the building is real geometry: the limestone shaft with vertical metal strips between the windows, dark
  spandrels, setbacks at the 6th, 25th, 30th, 72nd and 81st floors, the 86th-floor deck railing, the mooring mast
  and spire, and the floodlit crown (the existing crown lighting is kept).
- Street level has shopfronts and the Fifth Avenue entrance: a polished marquee with a brass
  "EMPIRE STATE BUILDING" sign, revolving and swing doors, and flagpoles.
- Windows use the interior-window shader the other buildings use, so floors read as occupied offices at night.
- LOD: full detail near the building, a simplified version in the middle distance, and the existing skyline
  version from far away, so the skyline's cost does not change.

### Lobby

- A three-storey Art Deco hall: polished marble walls and floor, the gold-leaf ceiling mural of the machine-age
  sun and gears (a painted texture), the aluminium relief of the building with its sunbursts on the end wall,
  brass elevator doors, a security desk, turnstiles, and warm chandelier and cove lighting.
- Its own ambient sound (footsteps echo, low crowd murmur).

### 80th floor: exhibits

- A gallery about the building's construction: framed photo panels, a scale model of the building in a glass case,
  the famous photographs of the steelworkers on the walls, and benches.

### 86th floor: open-air deck

- A wraparound walkway with the curved safety railings, coin-operated binoculars, the mast rising overhead, and
  wind sound.
- Using a pair of binoculars zooms the view (the camera narrows its field of view) until the player steps away.

### 102nd floor: observatory

- A narrow room with floor-to-ceiling windows on every side and a slim metal frame, looking out in all directions.

### Elevators

- They follow the real route: the lobby to the 80th floor, then the 80th to the 86th, then a separate small
  elevator from the 86th to the 102nd. Each ride reuses the existing elevator system (`ElevatorStateMachine` and
  `Elevator`), including its in-car ride and floor counter.
- Each interior space is its own additively loaded scene (`EmpireLobby`, `Empire80`, `Empire86`, `Empire102`),
  loaded before the doors open and unloaded when the player leaves, like the penthouse today. The lobby loads when
  the player comes within about 60 m of the entrance, like the walk-in shops.

### Props

- Downloaded where they matter up close: binoculars, turnstiles, benches, stanchions with ropes, brass elevator
  doors, and the limo. All are checked for a redistributable licence and credited in `CREDITS.md`.

## 3. The view from the top

- **Altitude-aware look.** Above 100 m, the camera's far clip grows smoothly from 3 km to 8 km and the fog density
  falls to about a third. Both return to normal below 100 m. The height factor feeds into `DayCycle`'s fog, so
  sunset and night still blend correctly.
- **Horizon ring** out to about 8 km, cheap and low-detail, drawn by the existing `FarFacade` shader (lit windows at
  night) plus a water material:
  - west: the Hudson River with the New Jersey shore beyond;
  - east: the East River with Brooklyn and Queens;
  - north: Central Park as a green rectangle;
  - south: the One World Trade Center cluster and the harbour.
- **Below:** the real streets, moving traffic with headlights at night, the Meridian, and the penthouse terrace.

## 4. Performance and size

- The interiors and the close-up exterior load only near the building, so the existing city does not get slower.
- Estimated download growth: 15–30 MB. No published file may exceed 100 MB and the site must stay under 1 GB; if
  the largest file passes about 90 MB, the new content moves into separate scenes or data files.

## 5. Testing

- Edit-mode tests:
  - the extended grid has roads and lanes connecting the Meridian curb to the Empire State curb;
  - the limo route exists and the limo prefab is wired to it;
  - the building's footprint, roof, tip and setback heights;
  - the elevator stops (lobby, 80, 86, 102) and the scene names they load;
  - the lobby's loading trigger distance;
  - the camera's far clip and fog at 0 m, 100 m and 380 m.
- Play-mode checks with screenshots:
  - the limo ride (chase and back-seat views) and Skip;
  - the arrival and the return ride;
  - the lobby;
  - the 86th deck at golden hour and the binoculars;
  - the 102nd floor by day and by night;
  - the corgi following through all of it.
- A final web build, checked in the browser.

## 6. Delivery in four stages

Each stage ends playable, with its own plan, tests, screenshots and commit:

1. The street extension, the limo and the ride there and back.
2. The full-size exterior and the lobby.
3. The elevators, the 80th-floor exhibits and the 86th-floor deck.
4. The 102nd-floor observatory, the altitude-aware look and the horizon ring, then the web build.

## Out of scope

- Other enterable floors (offices), the 103rd-floor outdoor ledge, gift shops and ticket buying.
- Driving the limo yourself.
- Changes to the evening story.
