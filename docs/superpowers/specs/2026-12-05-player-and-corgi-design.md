# Player and Corgi: Design Spec

**Date:** 2026-12-05
**Status:** Approved, not yet built
**Builds on:** `2026-12-03-golden-hour-design.md` (player rig, `PlayerAnimator`), `2026-12-04-luxury-city-design.md`
**Goal:** the player stops looking low-poly. He becomes a realistic young man in his twenties in a
black suit and black tie, and a pet corgi follows him everywhere and sits when he stands still. The
party guests get the same realistic look.

## 1. Assets and licences

| Asset | Source | Licence | Use |
|---|---|---|---|
| Business_Male_01 | Microsoft Rocketbox (github.com/microsoft/Microsoft-Rocketbox) | MIT | Player |
| Other Business_Male / Business_Female avatars | Microsoft Rocketbox | MIT | Party guests |
| Rocketbox animations (idle, walk, run, jump, clap) | Microsoft Rocketbox | MIT | Player and guests |
| Universal Animation Library | Quaternius | CC0 | Fallback clips if a Rocketbox clip does not fit |
| "Welsh Corgi Pembroke" by ofekyovel | Sketchfab (559a1e8fe98f47dcaac30183d9b5a76f) | CC-BY-4.0 | Corgi mesh and texture |

- A new `CREDITS.md` at the repo root holds the MIT notice for Rocketbox and the exact CC-BY credit
  line for the corgi (from its `license.txt`). The MIT `LICENSE` text is also kept next to the
  Rocketbox files under `Assets/ThirdParty/Rocketbox/`.
- Only the files the game uses are committed (the chosen avatars and clips), not the whole Rocketbox
  repo. The raw corgi download stays in `Builds/agent/corgi/` (git-ignored); only the processed
  corgi is committed.
- Size: Rocketbox textures are 4K. Import caps: 2048 for the player, 1024 for guests and the corgi
  on WebGL. The web build must stay under 100 MB per file (currently 50.3 MB for the data file).

## 2. The player

- `PlayerRigBuilder` switches from Quaternius `Man_Suit.glb` to Rocketbox `Business_Male_01`
  (facial variant not needed), scaled to the current 1.82 m with soles at the origin.
- The model is imported as a Unity **Humanoid** rig, so Rocketbox and Quaternius clips can both
  drive it. Rocketbox's 3ds Max import quirks are handled by an import step based on its
  `FixRocketboxMaxImport.cs` (bone orientation and material setup).
- The red tie becomes black (tie material or a texture region recoloured); suit stays black, shirt
  white. Materials use URP Lit with the Rocketbox colour and normal maps.
- The Animator Controller keeps today's parameters and states (Speed blend of Idle/Walk/Run,
  Jump/Fall/Land, Clap) so `PlayerAnimator` and `PlayerController` are unchanged apart from bone
  lookups. Lean, head-look, Carry bend and the RightHand socket move to the Humanoid bones
  (`Animator.GetBoneTransform`).
- Walk and run clips are matched to the controller speeds (1.5 m/s and 5.2 m/s) so feet do not slide.

## 3. The party guests

- `PartyGuestBuilder` builds its six guests from Rocketbox Business men and women (three of each),
  with their own textures instead of the solid palette colours, on the same Humanoid idle and clap
  clips. `GuestReaction` is unchanged.
- The Quaternius people stay in use for the street pedestrians (`LifeAssetBuilder`); only the player
  and party guests change.

## 4. The corgi model (Blender)

A Blender 5.3 script (`Builds/agent/corgi/build_corgi.py`, run headless) turns the scan into a game
asset, saved as `Assets/ThirdParty/Corgi/Corgi.fbx` plus a 2048 texture:

- Decimate from 111k to about 15k triangles; keep the 8K texture's look by downsizing it to 2048.
- Scale to a real Pembroke: about 0.75 m nose to tail, about 0.3 m at the shoulder. Face +Z, feet
  on the ground at the origin.
- Armature: root, hips, spine, chest, neck, head, two ears, four legs (upper, lower, paw, each
  driven by an IK target so paws stay planted), and two tail bones (a corgi's tail is a stub).
  Distance-based weights, with the legs and ears kept to their own regions so they do not drag
  the body.
- Clips, keyframed by the script, all in place:

| Clip | Length | Loop | Notes |
|---|---|---|---|
| Idle | 3 s | yes | breathing, head turns, ear flicks |
| Walk | about 0.6 s | yes | four-beat gait, about 1.2 m/s |
| Trot | about 0.4 s | yes | diagonal pairs, about 2.5 m/s |
| Run | about 0.35 s | yes | gallop, about 5.2 m/s |
| SitDown | 0.6 s | no | hips lower, front legs straight |
| SitIdle | 3 s | yes | breathing, tail wag, head tilt |
| StandUp | 0.4 s | no | reverse of SitDown |

## 5. The corgi in the game

New `Corgi` component (`Assets/Game/Runtime/Player/Corgi.cs`) and an editor `CorgiBuilder` that
makes the prefab and a generic Animator Controller (Speed blend Idle/Walk/Trot/Run, a `Sit` bool
driving SitDown, SitIdle and StandUp).

- **Follow:** the corgi aims for a slot about 1.2 m behind and 0.6 m to the left of the player. It
  steers toward the slot with a turn-rate limit and speeds up the further it lags (capped at the
  player's run speed plus a little, so it can catch up). It stays on the ground with a downward
  raycast and pushes away from walls with a short forward probe; it never blocks the player (no
  collision with the player's capsule).
- **Sit:** once the player has been still for 1 s and the corgi is in its slot, it turns to face the
  player and sits. When the player moves it stands up and follows.
- **Catch up:** if the corgi is more than 12 m away, more than 2.5 m above or below the player
  (elevator, stairs), or a cinematic or teleport moves the player, it reappears in its slot.
  `PlayerController.Teleport` raises a `Teleported` event the corgi listens to. During an elevator
  ride (`PlayerController.IsRiding`) it rides along, sitting at the player's side.
- Spawned with the player in every scene and floor (streets, lobby, elevator, penthouse, party).
  It does not trigger interactions, pickups or guest reactions.

## 6. Tests and checks

- EditMode tests for the pure logic: follow slot position, catch-up speed curve, sit after 1 s of
  stillness and stand on movement, snap rules (distance, height, explicit snap).
- Builder checks: player and guest prefabs have Humanoid avatars and the expected clips; corgi prefab
  has all seven clips and stays under 20k triangles.
- Play-mode captures: the player close up at golden hour and at night, walking and running; the
  corgi following, sitting, and reappearing after an elevator ride; the party with the new guests.
- Web build under the size rule, browser check clean, then publish.

## 7. Out of scope

- Facial animation and lip sync.
- Dog sounds, petting, or commands.
- Changing the street pedestrians.
