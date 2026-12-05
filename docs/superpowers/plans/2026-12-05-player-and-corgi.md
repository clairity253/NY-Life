# Player and Corgi Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** replace the low-poly player with the realistic Rocketbox Business_Male_01 in a black suit and black tie, give the party guests matching Rocketbox people, and add a pet corgi (rigged and animated in Blender) that follows the player everywhere and sits when he stands still.

**Architecture:** third-party files are fetched by committed scripts in `Tools/` into `Assets/ThirdParty/`. An `AssetPostprocessor` (`CharacterImport`) imports Rocketbox people and clips and the Quaternius Universal Animation Library as Humanoid and the corgi as Generic. Editor builders (`RocketboxRig`, `PlayerRigBuilder`, `PartyGuestBuilder`, `CorgiBuilder`) make URP materials, Animator Controllers and prefabs. At runtime a pure `CorgiBrain` (unit-tested) decides where the corgi goes and when it sits; `Corgi` moves and animates it, and `CorgiCompanion` on the player spawns it.

**Tech Stack:** Unity 6000.6.11f1, URP, C#, NUnit EditMode tests, Blender 5.3 (headless Python), Python 3 with Pillow.

## Global Constraints

- Assets must be redistributable in a public GitHub repo: Rocketbox (MIT, keep `LICENSE.md`), Quaternius UAL (CC0), corgi scan (CC-BY-4.0, credit line in `CREDITS.md`).
- No single published file over 100 MB (GitHub warns above 50 MB); site under 1 GB.
- Commit author is always `Anonymous <anonymous@example.com>` (`git -c user.name="Anonymous" -c user.email="anonymous@example.com" commit ...`). No real names anywhere.
- Never commit Editor side effects: URP global settings, `ProjectSettings/*`, `.vsconfig`, `NY-Life.slnx`, `Data/Plugins/*`, Awning1/2/4, Hair and Tie `.mat`, `NYC_*.asset`, the TMP fallback font, City/Lobby probes, `PostProcess.asset`, the belfast HDRI meta, `QualitySettings.asset`. Restore them by name, never `git checkout -- .`.
- Don't edit Unity assets or scripts while a web build is running.
- Player speeds stay walk 1.5 m/s, run 5.2 m/s; player height 1.82 m.
- Raw downloads go to `Builds/agent/` (git-ignored). Only processed files the game uses are committed.
- Recompile: `unity command script eval --project-path . --file Builds/agent/refresh.cs`, then wait about 40 s. Tests: `powershell -NoProfile -File Builds\agent\run_tests.ps1 2>&1 | Select-Object -Last 20`.
- Run compound shell commands as separate calls.

## File Structure

| File | Responsibility |
|---|---|
| `Tools/Characters/fetch_assets.py` (new) | Download Rocketbox avatars, clips and licence and the Quaternius UAL; convert textures; black tie |
| `Tools/Corgi/build_corgi.py` (new) | Blender: decimate, scale, rig, skin, animate and export the corgi |
| `CREDITS.md` (new) | Credits and licences for third-party art |
| `Assets/ThirdParty/Rocketbox/**` (new) | Seven avatars (FBX + textures), six clips, `LICENSE.md` |
| `Assets/ThirdParty/Quaternius/Animation/**` (new) | `UAL1_Standard.fbx`, `License.txt` |
| `Assets/ThirdParty/Corgi/**` (new) | `Corgi.fbx`, `Corgi_Color.jpg`, `license.txt` |
| `Assets/Game/Editor/Player/CharacterImport.cs` (new) | Import rules and clip lookup for the character files |
| `Assets/Game/Editor/Player/RocketboxRig.cs` (new) | Spawn a Rocketbox person with URP materials; measure clips |
| `Assets/Game/Editor/Player/PlayerRigBuilder.cs` (rewrite) | Player body, controller, hand socket, `PlayerAnimator` wiring |
| `Assets/Game/Editor/Life/PartyGuestBuilder.cs` (rewrite) | Six Rocketbox guests with Idle/Clap |
| `Assets/Game/Editor/Player/CorgiBuilder.cs` (new) | Corgi prefab, fur material, Animator Controller |
| `Assets/Game/Editor/Player/SuitedManBuilder.cs` (modify) | Add `CorgiCompanion` to the player prefab |
| `Assets/Game/Runtime/Player/CorgiBrain.cs` (new) | Pure follow / sit / snap rules |
| `Assets/Game/Runtime/Player/Corgi.cs` (new) | Moves, grounds and animates the corgi |
| `Assets/Game/Runtime/Player/CorgiCompanion.cs` (new) | Spawns the corgi next to the player |
| `Assets/Game/Runtime/Player/PlayerController.cs` (modify) | `Teleported` event |
| `Assets/Game/Tests/EditMode/CorgiBrainTests.cs` (new) | Brain rules |
| `Assets/Game/Tests/EditMode/CharacterAssetTests.cs` (new) | Imported files and built prefabs |

---

### Task 1: Fetch the character assets and credit them

**Files:**
- Create: `Tools/Characters/fetch_assets.py`, `CREDITS.md`
- Create (by the script): `Assets/ThirdParty/Rocketbox/**`, `Assets/ThirdParty/Quaternius/Animation/**`, `Assets/ThirdParty/Corgi/license.txt`

**Interfaces:**
- Produces: `Assets/ThirdParty/Rocketbox/Avatars/<Avatar>/<Avatar>.fbx` with `body_color.jpg`, `body_normal.png`, `head_color.jpg`, `head_normal.png`, `opacity_color.png` beside it; `Assets/ThirdParty/Rocketbox/Animations/<clip>.fbx` for `m_idle_neutral_01`, `m_walk_neutral_01`, `m_run_neutral_01`, `m_claphands_01`, `f_idle_neutral_01`, `f_claphands_01`; `Assets/ThirdParty/Quaternius/Animation/UAL1_Standard.fbx`.

- [ ] **Step 1: Write the fetch script**

```python
"""
Downloads the third-party character files into Assets/ThirdParty and converts them for Unity.

    python Tools/Characters/fetch_assets.py

Rocketbox (MIT): seven Business avatars and six clips. Textures become JPEG (colour) and PNG (normal, opacity),
2048 px for the player and 1024 px for the guests; the player's red tie is recoloured black. Specular maps are not
used. Quaternius Universal Animation Library (CC0): the Unity FBX. Raw downloads are cached in Builds/agent/assets.
"""
import colorsys
import io
import json
import os
import shutil
import sys
import urllib.request
import zipfile

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CACHE = os.path.join(ROOT, "Builds", "agent", "assets")
REPO = "microsoft/Microsoft-Rocketbox"
RAW = f"https://raw.githubusercontent.com/{REPO}/master/"
ROCKETBOX = os.path.join(ROOT, "Assets", "ThirdParty", "Rocketbox")
UAL = os.path.join(ROOT, "Assets", "ThirdParty", "Quaternius", "Animation")
CORGI = os.path.join(ROOT, "Assets", "ThirdParty", "Corgi")

PLAYER = "Business_Male_01"
GUESTS = ["Business_Male_02", "Business_Male_03", "Business_Male_05",
          "Business_Female_01", "Business_Female_02", "Business_Female_03"]
CLIPS = {
    "all_animations_max_motextr_static": ["m_idle_neutral_01", "m_claphands_01", "f_idle_neutral_01", "f_claphands_01"],
    "all_animations_max_motextr_xy": ["m_walk_neutral_01", "m_run_neutral_01"],
}
UAL_PAGE = "https://quaternius.itch.io/universal-animation-library"
UAL_UPLOAD = 17958403
FLIP_NORMAL_GREEN = True  # 3ds Max normal maps are DirectX style; Unity wants OpenGL style
HEADERS = {"User-Agent": "Mozilla/5.0"}


def fetch(url, cache_name, data=None):
    path = os.path.join(CACHE, cache_name)
    if data is None and os.path.exists(path):
        with open(path, "rb") as f:
            return f.read()
    req = urllib.request.Request(url, data=data, headers=HEADERS, method="POST" if data is not None else "GET")
    with urllib.request.urlopen(req, timeout=120) as r:
        body = r.read()
    if data is None:
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "wb") as f:
            f.write(body)
    return body


def tree():
    body = fetch(f"https://api.github.com/repos/{REPO}/git/trees/master?recursive=1", "rocketbox_tree.json")
    return [t["path"] for t in json.loads(body)["tree"] if t["type"] == "blob"]


def black_tie(img):
    """Red, saturated pixels (only the tie in the body atlas) become near-black silk."""
    px = img.load()
    changed = 0
    for y in range(img.height):
        for x in range(img.width):
            r, g, b = px[x, y][:3]
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if (h < 0.04 or h > 0.95) and s > 0.45 and v > 0.2:
                d = int(255 * (0.04 + 0.1 * v))
                px[x, y] = (d, d, d + 2)
                changed += 1
    return changed


def texture(paths, avatar, part, size, out_dir):
    src = next(p for p in paths if p.startswith(f"Assets/Avatars/Professions/{avatar}/Textures/") and p.endswith(f"_{part}.tga"))
    img = Image.open(io.BytesIO(fetch(RAW + src, f"rocketbox/{avatar}/{os.path.basename(src)}")))
    img = img.convert("RGBA" if part == "opacity_color" else "RGB")
    if img.width > size:
        img = img.resize((size, size), Image.LANCZOS)
    if part.endswith("normal") and FLIP_NORMAL_GREEN:
        r, g, b = img.split()
        img = Image.merge("RGB", (r, g.point(lambda v: 255 - v), b))
    if avatar == PLAYER and part == "body_color":
        print(f"  tie: {black_tie(img)} px recoloured")
    name = f"{part}.jpg" if part.endswith("_color") and part != "opacity_color" else f"{part}.png"
    target = os.path.join(out_dir, name)
    if name.endswith(".jpg"):
        img.save(target, quality=92)
    else:
        img.save(target, optimize=True)


def avatars(paths):
    for avatar in [PLAYER] + GUESTS:
        print(avatar)
        out_dir = os.path.join(ROCKETBOX, "Avatars", avatar)
        os.makedirs(out_dir, exist_ok=True)
        fbx = f"Assets/Avatars/Professions/{avatar}/Export/{avatar}.fbx"
        with open(os.path.join(out_dir, f"{avatar}.fbx"), "wb") as f:
            f.write(fetch(RAW + fbx, f"rocketbox/{avatar}/{avatar}.fbx"))
        size = 2048 if avatar == PLAYER else 1024
        for part in ("body_color", "body_normal", "head_color", "head_normal", "opacity_color"):
            texture(paths, avatar, part, size, out_dir)


def clips():
    out_dir = os.path.join(ROCKETBOX, "Animations")
    os.makedirs(out_dir, exist_ok=True)
    for folder, names in CLIPS.items():
        for name in names:
            body = fetch(RAW + f"Assets/Animations/{folder}/{name}.max.fbx", f"rocketbox/anim/{name}.max.fbx")
            with open(os.path.join(out_dir, f"{name}.fbx"), "wb") as f:
                f.write(body)
    with open(os.path.join(ROCKETBOX, "LICENSE.md"), "wb") as f:
        f.write(fetch(RAW + "LICENSE.md", "rocketbox/LICENSE.md"))


def ual():
    zip_path = os.path.join(CACHE, "ual1_standard.zip")
    if not os.path.exists(zip_path):
        signed = json.loads(fetch(f"{UAL_PAGE}/file/{UAL_UPLOAD}?source=game_download&as_props=1", "", data=b""))["url"]
        fetch(signed, "ual1_standard.zip")
    os.makedirs(UAL, exist_ok=True)
    with zipfile.ZipFile(zip_path) as z:
        for info in z.infolist():
            base = os.path.basename(info.filename)
            if base in ("UAL1_Standard.fbx", "License.txt") and ("Unity/" in info.filename or base == "License.txt"):
                with z.open(info) as src, open(os.path.join(UAL, base), "wb") as dst:
                    shutil.copyfileobj(src, dst)
    if not os.path.exists(os.path.join(UAL, "UAL1_Standard.fbx")):
        sys.exit("UAL1_Standard.fbx not found in the Quaternius zip")


def corgi_licence():
    src = os.path.join(ROOT, "Builds", "agent", "corgi", "license.txt")
    os.makedirs(CORGI, exist_ok=True)
    shutil.copyfile(src, os.path.join(CORGI, "license.txt"))


if __name__ == "__main__":
    os.makedirs(CACHE, exist_ok=True)
    paths = tree()
    avatars(paths)
    clips()
    ual()
    corgi_licence()
    print("done")
```

- [ ] **Step 2: Run it**

Run: `python Tools/Characters/fetch_assets.py`
Expected: one line per avatar, `tie: N px recoloured` with N in the thousands for Business_Male_01, then `done`.

- [ ] **Step 3: Check the black tie and the folder sizes**

Run: `python -c "from PIL import Image; Image.open('Assets/ThirdParty/Rocketbox/Avatars/Business_Male_01/body_color.jpg').resize((1024,1024)).save('Builds/agent/tie_check.png')"`, then read `Builds/agent/tie_check.png`.
Expected: the tie area of the atlas is black, nothing else that was red changed (skin and lips live in the head atlas). If skin on the hands turned grey, raise the saturation threshold in `black_tie` from 0.45 to 0.6 and rerun.

Run: `Get-ChildItem -Recurse Assets/ThirdParty/Rocketbox, Assets/ThirdParty/Quaternius/Animation | Measure-Object Length -Sum`
Expected: under 120 MB in total and no file over 50 MB.

- [ ] **Step 4: Write `CREDITS.md`**

```markdown
# Credits

Third-party art used by the game. Everything else in this repository is original.

## People

- **Microsoft Rocketbox** avatars and animations (Business_Male_01, 02, 03, 05; Business_Female_01, 02, 03;
  idle, walk, run and clap clips). MIT License, Copyright (c) 2020 Microsoft.
  https://github.com/microsoft/Microsoft-Rocketbox. Licence text: `Assets/ThirdParty/Rocketbox/LICENSE.md`.
  The player's tie was recoloured black.
- **Universal Animation Library** by Quaternius (jump clips). CC0 1.0. https://quaternius.com
- **Quaternius** people, vehicles, animals and props for the city crowd. CC0 1.0. https://quaternius.com

## Corgi

This work is based on "Welsh Corgi Pembroke" (https://sketchfab.com/3d-models/welsh-corgi-pembroke-559a1e8fe98f47dcaac30183d9b5a76f)
by ofekyovel (https://sketchfab.com/ofekyo) licensed under CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/).
Changes: simplified to about 15,000 triangles, texture reduced to 2048 px, rigged and animated
(`Tools/Corgi/build_corgi.py`).

## Environment

- **Poly Haven** HDRIs and textures. CC0 1.0. https://polyhaven.com
```

- [ ] **Step 5: Commit**

```powershell
git add Tools/Characters/fetch_assets.py CREDITS.md Assets/ThirdParty/Rocketbox Assets/ThirdParty/Quaternius/Animation Assets/ThirdParty/Corgi/license.txt
git -c user.name="Anonymous" -c user.email="anonymous@example.com" commit -m "Fetch Rocketbox people, Quaternius jump clips and credit the corgi"
```

Unity creates `.meta` files when it next refreshes; they are committed with Task 3.

---

### Task 2: Build the corgi in Blender

**Files:**
- Create: `Tools/Corgi/build_corgi.py`
- Create (by the script): `Assets/ThirdParty/Corgi/Corgi.fbx`, `Assets/ThirdParty/Corgi/Corgi_Color.jpg`

**Interfaces:**
- Produces: `Corgi.fbx` with one skinned mesh and takes `Idle`, `Walk`, `Trot`, `Run`, `SitDown`, `SitIdle`, `StandUp` (Unity may prefix them `Armature|`). In-place speeds Walk 1.2, Trot 2.5, Run 5.2 m/s. Bones include `head`. Paws at y = 0, about 0.75 m long.

- [ ] **Step 1: Write the Blender script**

```python
"""
Turns the scanned "Welsh Corgi Pembroke" (ofekyovel, CC-BY-4.0) into the game's rigged, animated corgi.

    blender -b --python Tools/Corgi/build_corgi.py -- <scene.gltf> <output folder> [<preview folder>]

Writes Corgi.fbx (mesh, skeleton and seven in-place clips at 30 fps) and Corgi_Color.jpg. Clip names and speeds
must match CorgiBuilder.cs. Axes while building: the dog faces -Y, its left is +X, Z is up.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

ARGS = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT = ARGS[0], ARGS[1]
PREVIEW = ARGS[2] if len(ARGS) > 2 else None

LENGTH = 0.75
TARGET_TRIS = 15000
TEXTURE = 2048
FPS = 30
LEGS = ("FL", "FR", "BL", "BR")
# speed m/s, cycle s, stance share, paw lift m, phase of FL, FR, BL, BR
GAITS = {
    "Walk": (1.2, 0.45, 0.55, 0.035, (0.25, 0.75, 0.0, 0.5)),
    "Trot": (2.5, 0.32, 0.38, 0.05, (0.0, 0.5, 0.5, 0.0)),
    "Run": (5.2, 0.27, 0.22, 0.06, (0.45, 0.55, 0.0, 0.1)),
}


def activate(obj):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def bounds(co):
    lo = Vector((min(c.x for c in co), min(c.y for c in co), min(c.z for c in co)))
    hi = Vector((max(c.x for c in co), max(c.y for c in co), max(c.z for c in co)))
    return lo, hi


def mean(points):
    return sum(points, Vector()) / max(1, len(points))


def smooth(k):
    k = min(1.0, max(0.0, k))
    return k * k * (3 - 2 * k)


def load_mesh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS
    bpy.ops.import_scene.gltf(filepath=SRC)
    mesh = next(o for o in bpy.data.objects if o.type == "MESH")
    world = mesh.matrix_world.copy()
    mesh.parent = None
    mesh.matrix_world = world
    for o in [o for o in bpy.data.objects if o is not mesh]:
        bpy.data.objects.remove(o)
    activate(mesh)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    mesh.name = mesh.data.name = "Corgi"
    return mesh


def normalise(mesh):
    """Nose toward -Y, LENGTH from nose to rump, centred on X and Y, paws on z = 0."""
    co = [v.co.copy() for v in mesh.data.vertices]
    lo, hi = bounds(co)
    size, centre = hi - lo, (hi + lo) / 2
    axis = Vector((1, 0, 0)) if size.x >= size.y else Vector((0, 1, 0))
    top = mean([c for c in co if c.z > hi.z - 0.15 * size.z])  # ears and head
    head = axis if (top - centre).dot(axis) > 0 else -axis
    angle = math.atan2(-1.0, 0.0) - math.atan2(head.y, head.x)
    mesh.data.transform(Matrix.Rotation(angle, 4, "Z") @ Matrix.Translation(-centre))
    lo, hi = bounds([v.co for v in mesh.data.vertices])
    mesh.data.transform(Matrix.Scale(LENGTH / (hi.y - lo.y), 4))
    lo, hi = bounds([v.co for v in mesh.data.vertices])
    mesh.data.transform(Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)))
    mesh.data.update()


def decimate(mesh):
    tris = sum(len(p.vertices) - 2 for p in mesh.data.polygons)
    if tris > TARGET_TRIS:
        mod = mesh.modifiers.new("Decimate", "DECIMATE")
        mod.ratio = TARGET_TRIS / tris
        mod.use_collapse_triangulate = True
        activate(mesh)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return sum(len(p.vertices) - 2 for p in mesh.data.polygons)


def save_texture(mesh):
    image = next(n.image for n in mesh.active_material.node_tree.nodes if n.type == "TEX_IMAGE" and n.image)
    image.scale(TEXTURE, TEXTURE)
    image.file_format = "JPEG"
    image.save(filepath=os.path.join(OUT, "Corgi_Color.jpg"), quality=90)


class Body:
    """Landmarks measured on the normalised mesh."""

    def __init__(self, mesh):
        co = [v.co.copy() for v in mesh.data.vertices]
        lo, hi = bounds(co)
        self.y0, self.y1, self.top = lo.y, hi.y, hi.z
        self.mid = (lo.y + hi.y) / 2
        midline = [c for c in co if abs(c.x) < 0.03]
        bins = 24
        self.belly_bins = []
        for i in range(bins):
            a = lo.y + (hi.y - lo.y) * i / bins
            b = lo.y + (hi.y - lo.y) * (i + 1) / bins
            zs = [c.z for c in midline if a <= c.y < b]
            self.belly_bins.append(min(zs) if zs else 0.0)

        def at(t):
            return lo.y + t * (hi.y - lo.y)

        def slice_(y):
            zs = [c.z for c in midline if abs(c.y - y) < 0.02]
            return max(zs), min(zs)

        self.shoulder_y, self.hip_y = at(0.33), at(0.82)
        top, belly = slice_(self.shoulder_y)
        self.shoulder_top, self.shoulder_z = top, belly + 0.6 * (top - belly)
        top, belly = slice_(self.hip_y)
        self.hip_top, self.hip_z = top, belly + 0.6 * (top - belly)

        low = [c for c in co if c.z < 0.06]
        self.paw = {}
        for leg in LEGS:
            side = 1 if leg[1] == "L" else -1
            p = mean([c for c in low if (c.y < self.mid) == (leg[0] == "F") and c.x * side > 0])
            self.paw[leg] = Vector((p.x, p.y, 0.0))

        self.head = mean([c for c in co if c.y < at(0.2) and c.z > self.shoulder_top])
        self.nose = min(co, key=lambda c: c.y).copy()
        ear_floor = self.head.z + 0.5 * (self.top - self.head.z)
        self.ear_base, self.ear_tip = {}, {}
        for s, side in (("L", 1), ("R", -1)):
            pts = [c for c in co if c.y < self.mid and c.x * side > 0.005 and c.z > ear_floor]
            tip = max(pts, key=lambda c: c.z).copy()
            self.ear_tip[s] = tip
            self.ear_base[s] = Vector((tip.x * 0.6, mean(pts).y, self.head.z + 0.3 * (self.top - self.head.z)))

    def belly(self, y):
        t = (y - self.y0) / (self.y1 - self.y0) * len(self.belly_bins)
        return self.belly_bins[min(len(self.belly_bins) - 1, max(0, int(t)))]


def build_armature(b):
    data = bpy.data.armatures.new("Corgi")
    arm = bpy.data.objects.new("Armature", data)
    bpy.context.collection.objects.link(arm)
    activate(arm)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = data.edit_bones

    def bone(name, head, tail, parent=None, deform=True, connect=False):
        e = eb.new(name)
        e.head, e.tail, e.roll = head, tail, 0.0
        if parent:
            e.parent = eb[parent]
            e.use_connect = connect
        e.use_deform = deform
        return e

    V = Vector
    hip = V((0, b.hip_y + 0.04, b.hip_z))
    sh = V((0, b.shoulder_y, b.shoulder_z))
    bone("root", V((0, 0, 0)), V((0, -0.1, 0)), deform=False)
    bone("hips", hip, hip.lerp(sh, 1 / 3), "root")
    bone("spine", hip.lerp(sh, 1 / 3), hip.lerp(sh, 2 / 3), "hips", connect=True)
    bone("chest", hip.lerp(sh, 2 / 3), sh, "spine", connect=True)
    neck_top = V((0, b.head.y + 0.03, b.head.z - 0.02))
    bone("neck", sh, neck_top, "chest", connect=True)
    bone("head", neck_top, V((0, b.nose.y, b.nose.z)), "neck", connect=True)
    for s in ("L", "R"):
        bone(f"ear.{s}", b.ear_base[s], b.ear_tip[s], "head")
    tail = V((0, b.y1 - 0.04, b.hip_top - 0.03))
    bone("tail", tail, tail + V((0, 0.05, 0.02)), "hips")
    bone("tail.tip", tail + V((0, 0.05, 0.02)), tail + V((0, 0.09, 0.03)), "tail", connect=True)
    for leg in LEGS:
        paw, front = b.paw[leg], leg[0] == "F"
        top_z = (b.shoulder_z if front else b.hip_z) - 0.01
        x = paw.x * 0.85
        top = V((x, paw.y + (0.0 if front else -0.01), top_z))
        knee = V((x, paw.y + (0.015 if front else -0.03), top_z * 0.5))  # elbow behind, stifle forward
        ankle = V((x, paw.y + (0.0 if front else 0.025), 0.035))
        bone(f"upper.{leg}", top, knee, "chest" if front else "hips")
        bone(f"lower.{leg}", knee, ankle, f"upper.{leg}", connect=True)
        bone(f"paw.{leg}", ankle, V((x, paw.y - 0.04, 0.015)), f"lower.{leg}", connect=True).use_inherit_rotation = False
        bone(f"ik.{leg}", ankle, ankle + V((0, -0.04, 0)), "root", deform=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    for leg in LEGS:
        c = arm.pose.bones[f"lower.{leg}"].constraints.new("IK")
        c.target, c.subtarget, c.chain_count = arm, f"ik.{leg}", 2
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
    return arm


def segment_distance(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(1e-9, ab.length_squared)))
    return (p - (a + ab * t)).length


def skin(mesh, arm, body):
    """Distance weights, three bones per vertex, with legs and ears kept to their own regions."""
    bones = [bn for bn in arm.data.bones if bn.use_deform]
    for bn in bones:
        mesh.vertex_groups.new(name=bn.name)
    for v in mesh.data.vertices:
        p = v.co
        on_leg = p.z < body.belly(p.y) - 0.005
        weights = []
        for bn in bones:
            kind, _, part = bn.name.partition(".")
            if kind in ("upper", "lower", "paw"):
                side = 1 if part[1] == "L" else -1
                if (part[0] == "F") != (p.y < body.mid) or p.x * side < -0.01:
                    continue
                if not on_leg and kind != "upper":
                    continue
            elif on_leg:
                continue
            if kind == "ear":
                side = 1 if part == "L" else -1
                if p.z < body.ear_base[part].z - 0.01 or p.x * side < 0:
                    continue
            d = segment_distance(p, bn.head_local, bn.tail_local)
            weights.append((1.0 / (d + 0.004) ** 4, bn.name))
        weights = sorted(weights, reverse=True)[:3] or [(1.0, "hips")]
        total = sum(w for w, _ in weights)
        for w, name in weights:
            mesh.vertex_groups[name].add([v.index], w / total, "REPLACE")
    mesh.parent = arm
    mesh.modifiers.new("Armature", "ARMATURE").object = arm


def R(x=0.0, y=0.0, z=0.0):
    """Degrees about armature X (positive = nose down), Y (roll) and Z (positive = turn left)."""
    return (Matrix.Rotation(math.radians(z), 3, "Z") @ Matrix.Rotation(math.radians(y), 3, "Y")
            @ Matrix.Rotation(math.radians(x), 3, "X"))


def pose(pb, rot=None, offset=None, pivot=None):
    """Rotates pb by rot (armature axes) about pivot (default: its head) and moves it by offset, relative to its parent."""
    rest = pb.bone.matrix_local
    at = pivot if pivot is not None else rest.to_translation()
    delta = (Matrix.Translation(at + (offset if offset is not None else Vector()))
             @ (rot if rot is not None else Matrix.Identity(3)).to_4x4() @ Matrix.Translation(-at))
    pb.matrix_basis = rest.inverted() @ delta @ rest


def clip(arm, name, seconds, fn, loop=True):
    frames = max(2, round(seconds * FPS))
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = action
    for f in range(frames + 1):
        for pb in arm.pose.bones:
            pb.matrix_basis = Matrix.Identity(4)
        fn(arm.pose.bones, f / frames, frames / FPS)
        for pb in arm.pose.bones:
            pb.keyframe_insert("location", frame=f)
            pb.keyframe_insert("rotation_quaternion", frame=f)
    action.use_frame_range = True
    action.frame_start, action.frame_end = 0, frames
    action.use_cyclic = loop
    return action


def gait(body, speed, lift, stance, offsets, kind):
    def fn(pb, u, seconds):
        stride = speed * seconds * stance
        for leg, off in zip(LEGS, offsets):
            ph = (u + off) % 1.0
            if ph < stance:
                k = ph / stance
                y, z = -stride / 2 + stride * k, 0.0
            else:
                k = (ph - stance) / (1 - stance)
                y, z = stride / 2 - stride * smooth(k), lift * math.sin(math.pi * k)
            pose(pb[f"ik.{leg}"], offset=Vector((0, y, z)))
        w = 2 * math.pi * u
        if kind == "Run":
            pose(pb["hips"], rot=R(x=10 * math.sin(w)), offset=Vector((0, 0, 0.015 * math.sin(w) ** 2)))
            pose(pb["chest"], rot=R(x=-14 * math.sin(w)))
            pose(pb["head"], rot=R(x=6 * math.sin(w)))
            for s in ("L", "R"):
                pose(pb[f"ear.{s}"], rot=R(x=-25))
        else:
            bob = (0.004 if kind == "Walk" else 0.008) * math.cos(2 * w)
            pose(pb["hips"], offset=Vector((0, 0, bob)))
            pose(pb["head"], rot=R(x=2 * math.sin(2 * w), z=3 * math.sin(w)))
        pose(pb["tail"], rot=R(z=12 * math.sin(2 * w)))
    return fn


def sit(pb, k, body):
    """k = 0 standing, 1 sitting: the rump drops by tilting the whole spine about the shoulders."""
    drop = 0.55 * body.hip_z
    span = body.hip_y - body.shoulder_y
    angle = math.degrees(math.asin(min(0.9, drop / span))) * k
    pivot = Vector((0, body.shoulder_y, body.shoulder_z))
    pose(pb["hips"], rot=R(x=-angle), pivot=pivot)
    pose(pb["neck"], rot=R(x=angle * 0.7))
    pose(pb["head"], rot=R(x=angle * 0.3))
    pose(pb["tail"], rot=R(x=angle * 0.5))
    for leg in ("BL", "BR"):
        pose(pb[f"ik.{leg}"], offset=Vector((0, -0.03 * k, 0)))


def animate(arm, body):
    def idle(pb, u, seconds):
        w = 2 * math.pi * u
        pose(pb["chest"], offset=Vector((0, 0, 0.003 * math.sin(2 * w))))
        pose(pb["head"], rot=R(x=3 * math.sin(2 * w), z=12 * math.sin(w)))
        twitch = math.exp(-((u - 0.7) / 0.03) ** 2)
        pose(pb["ear.L"], rot=R(x=-15 * twitch))
        pose(pb["tail"], rot=R(z=15 * math.sin(6 * w)))

    def sit_idle(pb, u, seconds):
        w = 2 * math.pi * u
        sit(pb, 1.0, body)
        pose(pb["chest"], offset=Vector((0, 0, 0.003 * math.sin(2 * w))))
        tilt = math.exp(-((u - 0.5) / 0.12) ** 2)
        pose(pb["head"], rot=R(x=sit_head(body), y=12 * tilt, z=6 * math.sin(w)))
        pose(pb["tail"], rot=R(z=20 * math.sin(5 * w)))

    def sit_head(b):
        drop = 0.55 * b.hip_z
        return math.degrees(math.asin(min(0.9, drop / (b.hip_y - b.shoulder_y)))) * 0.3

    clip(arm, "Idle", 3.0, idle)
    for name, (speed, period, stance, lift, offsets) in GAITS.items():
        clip(arm, name, period, gait(body, speed, lift, stance, offsets, name))
    clip(arm, "SitDown", 0.6, lambda pb, u, s: sit(pb, smooth(u), body), loop=False)
    clip(arm, "SitIdle", 3.0, sit_idle)
    clip(arm, "StandUp", 0.4, lambda pb, u, s: sit(pb, 1 - smooth(u), body), loop=False)


def export(arm, mesh):
    for o in bpy.context.view_layer.objects:
        o.select_set(o in (arm, mesh))
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, "Corgi.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, bake_anim_step=1.0,
        mesh_smooth_type="FACE", path_mode="STRIP")


def previews(arm):
    if not PREVIEW:
        return
    os.makedirs(PREVIEW, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.color_type = "TEXTURE"
    scene.render.resolution_x, scene.render.resolution_y = 640, 400
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    bpy.context.collection.objects.link(cam)
    cam.location = (1.6, 0.0, 0.3)
    cam.rotation_euler = (math.radians(85), 0.0, math.radians(90))  # looks along -X at the dog's left side
    scene.camera = cam
    for action in [a for a in bpy.data.actions if a.use_fake_user]:
        arm.animation_data.action = action
        end = int(action.frame_end)
        for f in (0, end // 2, end):
            scene.frame_set(f)
            scene.render.filepath = os.path.join(PREVIEW, f"{action.name}_{f:02d}.png")
            bpy.ops.render.render(write_still=True)


def main():
    os.makedirs(OUT, exist_ok=True)
    mesh = load_mesh()
    normalise(mesh)
    tris = decimate(mesh)
    save_texture(mesh)
    body = Body(mesh)
    arm = build_armature(body)
    skin(mesh, arm, body)
    animate(arm, body)
    export(arm, mesh)
    previews(arm)
    print(f"CORGI tris={tris} shoulder={body.shoulder_z:.3f} hip={body.hip_z:.3f} paws={[tuple(round(c, 3) for c in body.paw[l]) for l in LEGS]}")


main()
```

- [ ] **Step 2: Run it**

Run: `& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --python Tools/Corgi/build_corgi.py -- Builds/agent/corgi/scene.gltf Assets/ThirdParty/Corgi Builds/agent/corgi/preview 2>&1 | Select-String "CORGI|Error|Traceback"`
Expected: one `CORGI tris=` line with tris between 14000 and 15500, shoulder and hip heights between 0.15 and 0.35, two paws with positive x and two with negative x. No traceback.

- [ ] **Step 3: Look at the previews**

Read `Builds/agent/corgi/preview/Walk_06.png`, `Run_04.png`, `SitIdle_45.png`, `SitDown_18.png` and `Idle_45.png` (the middle frame numbers come from the clip lengths; list the folder to get them).
Expected: the walk and run show legs alternating with paws touching the ground line, ears and head intact; the sit shows the rump on the ground, front legs straight, head level. Typical fixes: if a leg drags body skin, lower the `on_leg` threshold (`- 0.005` to `- 0.015`); if the sit looks too deep, change `0.55 * body.hip_z` to `0.45`. Rerun Step 2 after each change.

- [ ] **Step 4: Commit**

```powershell
git add Tools/Corgi/build_corgi.py Assets/ThirdParty/Corgi/Corgi.fbx Assets/ThirdParty/Corgi/Corgi_Color.jpg
git -c user.name="Anonymous" -c user.email="anonymous@example.com" commit -m "Rig and animate the corgi in Blender"
```

---

### Task 3: Import rules for the character files

**Files:**
- Create: `Assets/Game/Editor/Player/CharacterImport.cs`
- Test: `Assets/Game/Tests/EditMode/CharacterAssetTests.cs`

**Interfaces:**
- Consumes: the files from Tasks 1 and 2.
- Produces: `CharacterImport.RocketboxRoot`, `CharacterImport.UalPath`, `CharacterImport.CorgiRoot`, `CharacterImport.AvatarFbx(string avatar)`, `CharacterImport.AnimationFbx(string clip)`, `CharacterImport.FindClip(string modelPath, string name = null) -> AnimationClip`.

- [ ] **Step 1: Write the failing tests**

```csharp
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEditor;
using UnityEngine;

namespace NycGame.Tests
{
    public class CharacterAssetTests
    {
        static readonly string[] Avatars =
        {
            "Business_Male_01", "Business_Male_02", "Business_Male_03", "Business_Male_05",
            "Business_Female_01", "Business_Female_02", "Business_Female_03",
        };
        static readonly string[] Loops = { "m_idle_neutral_01", "m_walk_neutral_01", "m_run_neutral_01", "m_claphands_01", "f_idle_neutral_01", "f_claphands_01" };

        [Test]
        public void RocketboxAvatars_AreHumanoidWithOnlyTheDetailedMesh()
        {
            foreach (var name in Avatars)
            {
                var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(CharacterImport.AvatarFbx(name));
                Assert.NotNull(avatar, name);
                Assert.IsTrue(avatar.isHuman && avatar.isValid, name);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterImport.AvatarFbx(name));
                var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.IsNotEmpty(skins, name);
                foreach (var s in skins)
                {
                    string n = s.name.ToLowerInvariant();
                    Assert.IsFalse(n.Contains("poly") && !n.Contains("hipoly"), $"{name}: {s.name}");
                }
            }
        }

        [Test]
        public void RocketboxClips_AreHumanoidLoops()
        {
            foreach (var name in Loops)
            {
                var clip = CharacterImport.FindClip(CharacterImport.AnimationFbx(name));
                Assert.IsTrue(clip.isHumanMotion, name);
                Assert.IsTrue(clip.isLooping, name);
            }
        }

        [Test]
        public void UalJump_HasStartLoopAndLand()
        {
            Assert.IsFalse(CharacterImport.FindClip(CharacterImport.UalPath, "Jump_Start").isLooping);
            Assert.IsTrue(CharacterImport.FindClip(CharacterImport.UalPath, "Jump_Loop").isLooping);
            Assert.IsFalse(CharacterImport.FindClip(CharacterImport.UalPath, "Jump_Land").isLooping);
            Assert.IsTrue(CharacterImport.FindClip(CharacterImport.UalPath, "Jump_Start").isHumanMotion);
        }

        [Test]
        public void Corgi_HasItsClipsAndStaysLight()
        {
            string model = CharacterImport.CorgiRoot + "/Corgi.fbx";
            foreach (var name in new[] { "Idle", "Walk", "Trot", "Run", "SitIdle" })
                Assert.IsTrue(CharacterImport.FindClip(model, name).isLooping, name);
            foreach (var name in new[] { "SitDown", "StandUp" })
                Assert.IsFalse(CharacterImport.FindClip(model, name).isLooping, name);
            var skin = AssetDatabase.LoadAssetAtPath<GameObject>(model).GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.Less(skin.sharedMesh.triangles.Length / 3, 20000);
            var size = skin.sharedMesh.bounds.size * skin.transform.lossyScale.x;
            Assert.AreEqual(0.75f, Mathf.Max(size.x, size.z), 0.06f, "nose to rump");
        }
    }
}
```

- [ ] **Step 2: Run the tests to see them fail**

Run: recompile, then the test runner.
Expected: compile error, `CharacterImport` does not exist.

- [ ] **Step 3: Write `CharacterImport`**

```csharp
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Import rules for the character files: Rocketbox people and clips and the Quaternius Universal Animation Library
    /// as Humanoid, the Blender-made corgi as Generic. Only the Rocketbox "hipoly" mesh is kept, clip loops follow their
    /// names, and the walk keeps its vertical bob while the jump drops its built-in rise (the CharacterController jumps).
    /// </summary>
    public class CharacterImport : AssetPostprocessor
    {
        public const string RocketboxRoot = "Assets/ThirdParty/Rocketbox";
        public const string UalPath = "Assets/ThirdParty/Quaternius/Animation/UAL1_Standard.fbx";
        public const string CorgiRoot = "Assets/ThirdParty/Corgi";
        public static readonly string[] UalClips = { "Jump_Start", "Jump_Loop", "Jump_Land" };
        static readonly string[] LoopWords = { "idle", "walk", "run", "trot", "clap", "loop" };

        public static string AvatarFbx(string avatar) => $"{RocketboxRoot}/Avatars/{avatar}/{avatar}.fbx";
        public static string AnimationFbx(string clip) => $"{RocketboxRoot}/Animations/{clip}.fbx";

        enum Kind { None, Person, PersonClip, Ual, Corgi }

        static Kind KindOf(string path)
        {
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) return Kind.None;
            if (path.StartsWith(RocketboxRoot + "/Avatars/")) return Kind.Person;
            if (path.StartsWith(RocketboxRoot + "/Animations/")) return Kind.PersonClip;
            if (path == UalPath) return Kind.Ual;
            if (path.StartsWith(CorgiRoot + "/")) return Kind.Corgi;
            return Kind.None;
        }

        void OnPreprocessModel()
        {
            var kind = KindOf(assetPath);
            if (kind == Kind.None) return;
            var m = (ModelImporter)assetImporter;
            m.importCameras = false;
            m.importLights = false;
            m.importVisibility = false;
            m.importBlendShapes = false;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; // slot names only; builders replace them
            m.animationType = kind == Kind.Corgi ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.Human;
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.importAnimation = kind != Kind.Person;
            if (kind == Kind.PersonClip)
            {
                // The clip files share the avatars' skeleton but do not start in a T-pose, so borrow the avatar.
                string owner = System.IO.Path.GetFileName(assetPath).StartsWith("f_") ? "Business_Female_01" : "Business_Male_01";
                var source = AssetDatabase.LoadAssetAtPath<Avatar>(AvatarFbx(owner));
                if (source != null)
                {
                    m.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    m.sourceAvatar = source;
                }
            }
        }

        void OnPreprocessAnimation()
        {
            var kind = KindOf(assetPath);
            if (kind == Kind.None || kind == Kind.Person) return;
            var m = (ModelImporter)assetImporter;
            var clips = m.defaultClipAnimations;
            if (kind == Kind.Ual) clips = clips.Where(c => UalClips.Contains(Short(c.name))).ToArray();
            foreach (var c in clips)
            {
                string n = Short(c.name).ToLowerInvariant();
                bool loop = LoopWords.Any(n.Contains);
                c.loopTime = loop;
                c.loopPose = loop && kind != Kind.Corgi; // the corgi's loops are keyed seamless
                c.lockRootRotation = true;
                c.lockRootPositionXZ = true;
                c.lockRootHeightY = kind != Kind.Ual;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionXZ = true;
                c.keepOriginalPositionY = true;
            }
            m.clipAnimations = clips;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (KindOf(assetPath) != Kind.Person) return;
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string n = skin.name.ToLowerInvariant();
                if (n.Contains("poly") && !n.Contains("hipoly")) Object.DestroyImmediate(skin.gameObject);
            }
        }

        static string Short(string clipName)
        {
            int bar = clipName.LastIndexOf('|');
            return bar >= 0 ? clipName.Substring(bar + 1) : clipName;
        }

        /// <summary>The clip named <paramref name="name"/> in a model (Blender and glTF prefix it with "Armature|"); the only clip if no name.</summary>
        public static AnimationClip FindClip(string modelPath, string name = null)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            if (name == null && clips.Length == 1) return clips[0];
            foreach (var c in clips)
                if (c.name == name || Short(c.name) == name) return c;
            throw new System.InvalidOperationException($"{modelPath} has no animation clip named {name ?? "(single)"}; found {string.Join(", ", clips.Select(c => c.name))}");
        }
    }
}
```

- [ ] **Step 4: Reimport the character files in the right order**

Create `Builds/agent/reimport_characters.cs`:

```csharp
using UnityEditor;
foreach (var a in new[] { "Business_Male_01", "Business_Female_01" })
    AssetDatabase.ImportAsset(NycGame.EditorTools.CharacterImport.AvatarFbx(a), ImportAssetOptions.ForceUpdate);
AssetDatabase.ImportAsset(NycGame.EditorTools.CharacterImport.RocketboxRoot, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
AssetDatabase.ImportAsset("Assets/ThirdParty/Quaternius/Animation", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
AssetDatabase.ImportAsset(NycGame.EditorTools.CharacterImport.CorgiRoot, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
return "reimported characters";
```

Run: recompile, then `unity command script eval --project-path . --file Builds/agent/reimport_characters.cs`.
Expected: `reimported characters`. Check the Editor log (`unity command editor.log --project-path . --tail 200` or `%LOCALAPPDATA%\Unity\Editor\Editor.log`) for avatar errors on the Rocketbox files.

If an avatar is invalid because 3ds Max Biped parents the thighs under `Bip01 Spine`, add this to `OnPostprocessModel` before the loop and rerun Step 4:

```csharp
            var pelvis = root.transform.Find("Bip01/Bip01 Pelvis");
            var spine = pelvis != null ? pelvis.Find("Bip01 Spine") : null;
            foreach (var side in new[] { "L", "R" })
            {
                var thigh = spine != null ? spine.Find($"Bip01 {side} Thigh") : null;
                if (thigh != null) thigh.SetParent(pelvis, true);
            }
```

- [ ] **Step 5: Run the tests to see them pass**

Run: the test runner.
Expected: the four `CharacterAssetTests` pass and the old tests still pass (271 in total).

- [ ] **Step 6: Commit**

```powershell
git add Assets/Game/Editor/Player/CharacterImport.cs Assets/Game/Editor/Player/CharacterImport.cs.meta Assets/Game/Tests/EditMode/CharacterAssetTests.cs Assets/Game/Tests/EditMode/CharacterAssetTests.cs.meta Assets/ThirdParty/Rocketbox Assets/ThirdParty/Quaternius/Animation Assets/ThirdParty/Quaternius/Animation.meta Assets/ThirdParty/Rocketbox.meta Assets/ThirdParty/Corgi Assets/ThirdParty/Corgi.meta
git -c user.name="Anonymous" -c user.email="anonymous@example.com" commit -m "Import Rocketbox, UAL and the corgi with Humanoid and Generic rules"
```

---

### Task 4: The Rocketbox player

**Files:**
- Create: `Assets/Game/Editor/Player/RocketboxRig.cs`
- Rewrite: `Assets/Game/Editor/Player/PlayerRigBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/CharacterAssetTests.cs` (add a test)

**Interfaces:**
- Consumes: `CharacterImport.AvatarFbx`, `CharacterImport.AnimationFbx`, `CharacterImport.FindClip`, `CharacterImport.UalPath`; `LifeAssetBuilder.BakedWorldBounds(SkinnedMeshRenderer)`; `MaterialLibrary.NewLit()`, `MaterialLibrary.Finish(Material)`; `TextureTools.Configure(path, kind, maxSize, webMaxSize)`.
- Produces: `RocketboxRig.Spawn(string avatar, float height, RuntimeAnimatorController controller, Transform parent, float groundY, int textureSize) -> Animator`; `RocketboxRig.StrideSpeed(Animator, AnimationClip) -> float`; `RocketboxRig.LiftOff(Animator, AnimationClip) -> float`; `PlayerRigBuilder.Build(GameObject root, float groundY) -> PlayerAnimator` (unchanged signature); `PlayerRigBuilder.CopyClip(AnimationClip, string path, bool loop)` and `PlayerRigBuilder.Fade(AnimatorStateTransition, float seconds, float offset = 0, float exitTime = -1)` made `internal`.

- [ ] **Step 1: Find the Rocketbox material slot names**

Create `Builds/agent/rocketbox_slots.cs`:

```csharp
var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(NycGame.EditorTools.CharacterImport.AvatarFbx("Business_Male_01"));
var sb = new System.Text.StringBuilder();
foreach (var s in go.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
{
    sb.Append(s.name).Append(" tris=").Append(s.sharedMesh.triangles.Length / 3).Append(": ");
    foreach (var m in s.sharedMaterials) sb.Append(m != null ? m.name : "null").Append(", ");
    sb.AppendLine();
}
return sb.ToString();
```

Run: `unity command script eval --project-path . --file Builds/agent/rocketbox_slots.cs`
Expected: one renderer (the hipoly mesh) listing its material names. Check that `PartOf` below sorts them: names containing "opacity", "hair" or "lash" use the opacity texture, names containing "head" the head textures, the rest the body textures. Adjust the words in `PartOf` if the names differ.

- [ ] **Step 2: Write the failing prefab test**

Add to `CharacterAssetTests`:

```csharp
        [Test]
        public void PlayerPrefab_IsTheHumanoidRocketboxMan()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SuitedManBuilder.PrefabPath);
            var rig = prefab.GetComponent<NycGame.Player.PlayerAnimator>();
            Assert.NotNull(rig);
            var so = new SerializedObject(rig);
            foreach (var field in new[] { "animator", "torso", "neck", "head", "rightHand", "rightForearm" })
                Assert.NotNull(so.FindProperty(field).objectReferenceValue, field);
            var animator = (Animator)so.FindProperty("animator").objectReferenceValue;
            Assert.IsTrue(animator.avatar != null && animator.avatar.isHuman);
            StringAssert.Contains("Business_Male_01", animator.gameObject.name);
            var bounds = new Bounds(prefab.transform.position, Vector3.zero);
            foreach (var r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>()) bounds.Encapsulate(r.bounds);
            Assert.AreEqual(1.82f, bounds.size.y, 0.15f);
        }
```

Run: the test runner. Expected: FAIL, the prefab still has the Quaternius man (`Man_Suit`).

- [ ] **Step 3: Write `RocketboxRig`**

```csharp
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Shared by the player and the party guests: spawns a Rocketbox person with URP Lit materials from its colour and
    /// normal maps (alpha-clipped hair and lashes), scaled to a height and standing on a given floor, and measures
    /// humanoid clips so blend trees can match their stride to the controller's speed.
    /// </summary>
    public static class RocketboxRig
    {
        public const string MaterialFolder = MaterialLibrary.GeneratedRoot + "/Characters/Materials";

        enum Part { Body, Head, Opacity }

        /// <summary>
        /// Instantiates <paramref name="avatar"/> under <paramref name="parent"/>, <paramref name="height"/> tall, posed
        /// in the first frame of <paramref name="controller"/> with its soles at local <paramref name="groundY"/>.
        /// </summary>
        public static Animator Spawn(string avatar, float height, RuntimeAnimatorController controller, Transform parent, float groundY, int textureSize)
        {
            var inst = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterImport.AvatarFbx(avatar)));
            inst.name = avatar;
            var skins = inst.GetComponentsInChildren<SkinnedMeshRenderer>();
            inst.transform.localScale = Vector3.one * (height / Bounds(skins).size.y); // the rest pose is a T-pose

            var animator = inst.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);

            float soles = Bounds(skins).min.y;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = new Vector3(0f, groundY - soles, 0f);

            foreach (var skin in skins)
            {
                var slots = skin.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = Material(avatar, PartOf(slots[i]), textureSize);
                skin.sharedMaterials = slots;
                skin.quality = SkinQuality.Bone4;
                skin.updateWhenOffscreen = true;
                skin.skinnedMotionVectors = false;
                skin.shadowCastingMode = ShadowCastingMode.On;
            }
            return animator;
        }

        static Bounds Bounds(SkinnedMeshRenderer[] skins)
        {
            var b = LifeAssetBuilder.BakedWorldBounds(skins[0]);
            for (int i = 1; i < skins.Length; i++) b.Encapsulate(LifeAssetBuilder.BakedWorldBounds(skins[i]));
            return b;
        }

        static Part PartOf(Material source)
        {
            string n = source != null ? source.name.ToLowerInvariant() : "";
            if (n.Contains("opacity") || n.Contains("hair") || n.Contains("lash")) return Part.Opacity;
            if (n.Contains("head")) return Part.Head;
            return Part.Body;
        }

        static Material Material(string avatar, Part part, int size)
        {
            string dir = Path.GetDirectoryName(CharacterImport.AvatarFbx(avatar)).Replace('\\', '/');
            string path = $"{MaterialFolder}/{avatar}_{part}.mat";
            Directory.CreateDirectory(MaterialFolder);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = MaterialLibrary.NewLit();

            string prefix = part == Part.Head ? "head" : "body";
            string color = part == Part.Opacity ? $"{dir}/opacity_color.png" : $"{dir}/{prefix}_color.jpg";
            TextureTools.Configure(color, TextureTools.Kind.Color, size, size);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(color));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Metallic", 0f);
            if (part == Part.Opacity)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.35f);
                m.SetFloat("_Cull", 0f);
                m.SetFloat("_Smoothness", 0.3f);
            }
            else
            {
                string normal = $"{dir}/{prefix}_normal.png";
                TextureTools.Configure(normal, TextureTools.Kind.Normal, size, size / 2);
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
                m.SetFloat("_BumpScale", 1f);
                m.SetFloat("_Smoothness", part == Part.Head ? 0.42f : 0.3f);
            }
            m.enableInstancing = true;
            MaterialLibrary.Finish(m);
            if (created) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------- clip measurements ----------------

        /// <summary>Speed in m/s at which a planted foot slides back in an in-place locomotion clip.</summary>
        public static float StrideSpeed(Animator animator, AnimationClip clip)
        {
            const int steps = 120;
            var feet = SampleFeet(animator, clip, steps, out float floor);
            float dt = clip.length / steps, sum = 0f;
            int count = 0;
            for (int i = 1; i <= steps; i++)
                for (int f = 0; f < 2; f++)
                    if (feet[i - 1, f].y < floor + 0.025f && feet[i, f].y < floor + 0.025f)
                    {
                        sum += -(feet[i, f].z - feet[i - 1, f].z) / dt;
                        count++;
                    }
            return count > 0 ? sum / count : 0f;
        }

        /// <summary>Normalized time at which both feet have left the floor in a take-off clip.</summary>
        public static float LiftOff(Animator animator, AnimationClip clip)
        {
            const int steps = 60;
            var feet = SampleFeet(animator, clip, steps, out float floor);
            for (int i = 0; i <= steps; i++)
                if (feet[i, 0].y > floor + 0.05f && feet[i, 1].y > floor + 0.05f) return (float)i / steps;
            return 0.3f;
        }

        /// <summary>Toe positions in metres in the character's own frame (+Z forward) at steps + 1 evenly spaced times.</summary>
        static Vector3[,] SampleFeet(Animator animator, AnimationClip clip, int steps, out float floor)
        {
            var graph = PlayableGraph.Create("Measure");
            try
            {
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(false);
                AnimationPlayableOutput.Create(graph, "Out", animator).SetSourcePlayable(playable);
                var feet = new[] { Toe(animator, true), Toe(animator, false) };
                var root = animator.transform;
                float scale = root.lossyScale.x;
                var result = new Vector3[steps + 1, 2];
                floor = float.MaxValue;
                for (int i = 0; i <= steps; i++)
                {
                    playable.SetTime(clip.length * i / steps);
                    graph.Evaluate();
                    for (int f = 0; f < 2; f++)
                    {
                        result[i, f] = root.InverseTransformPoint(feet[f].position) * scale;
                        floor = Mathf.Min(floor, result[i, f].y);
                    }
                }
                return result;
            }
            finally
            {
                graph.Destroy();
                animator.Rebind();
                animator.Update(0f);
            }
        }

        static Transform Toe(Animator a, bool left) =>
            a.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes)
            ?? a.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
    }
}
```

- [ ] **Step 4: Rewrite `PlayerRigBuilder`**

```csharp
using System.IO;
using NycGame.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the player's body from Microsoft Rocketbox Business_Male_01 (MIT): a man in his twenties in a black suit,
    /// white shirt and black tie, 1.82 m tall with his soles on the ground. Also builds his Humanoid Animator Controller
    /// (Rocketbox idle, walk, run and clap; Quaternius jump start, loop and land) with the walk and run time-scaled to the
    /// controller's speeds, a carry socket in the right hand, and a wired <see cref="PlayerAnimator"/> on the player root.
    /// </summary>
    public static class PlayerRigBuilder
    {
        public const string Folder = MaterialLibrary.GeneratedRoot + "/Player";
        public const string ControllerPath = Folder + "/PlayerAnimator.controller";
        public const string Avatar = "Business_Male_01";
        const float Height = 1.82f;

        // PlayerController's walk and run speeds.
        const float WalkSpeed = 1.5f, RunSpeed = 5.2f, SlowWalkSpeed = 0.6f;

        sealed class Rig
        {
            public AnimatorController controller;
            public BlendTree tree;
            public AnimatorStateTransition toJump;
            public AnimationClip walk, run, jumpStart;
        }

        /// <summary>
        /// Adds the dressed, animated man under <paramref name="root"/> with his soles at local height
        /// <paramref name="groundY"/>, and a wired <see cref="PlayerAnimator"/> on the root.
        /// </summary>
        public static PlayerAnimator Build(GameObject root, float groundY)
        {
            var rig = BuildController();
            var animator = RocketboxRig.Spawn(Avatar, Height, rig.controller, root.transform, groundY, 2048);
            Tune(rig, animator);

            // Grip point in the palm. In the idle pose its axes match the character's, and it cancels the armature's
            // scale so whatever is parented to it keeps its own size.
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var knuckle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var socket = new GameObject("RightHand").transform;
            socket.SetParent(hand, false);
            socket.SetPositionAndRotation(Vector3.Lerp(hand.position, knuckle.position, 0.75f), root.transform.rotation);
            socket.localScale = Vector3.one / hand.lossyScale.x;

            var player = root.AddComponent<PlayerAnimator>();
            SerializedTools.Set(player, "animator", animator);
            SerializedTools.Set(player, "torso", animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest));
            SerializedTools.Set(player, "neck", animator.GetBoneTransform(HumanBodyBones.Neck));
            SerializedTools.Set(player, "head", animator.GetBoneTransform(HumanBodyBones.Head));
            SerializedTools.Set(player, "rightHand", socket);
            SerializedTools.Set(player, "rightForearm", animator.GetBoneTransform(HumanBodyBones.RightLowerArm));
            return player;
        }

        static Rig BuildController()
        {
            string anim = Folder + "/Anim";
            AssetDatabase.DeleteAsset(anim);
            AnimationClip Rocketbox(string clip, string state, bool loop) =>
                CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx(clip)), $"{anim}/Player_{state}.anim", loop);
            AnimationClip Ual(string clip, string state, bool loop) =>
                CopyClip(CharacterImport.FindClip(CharacterImport.UalPath, clip), $"{anim}/Player_{state}.anim", loop);

            var rig = new Rig();
            var idle = Rocketbox("m_idle_neutral_01", "Idle", true);
            rig.walk = Rocketbox("m_walk_neutral_01", "Walk", true);
            rig.run = Rocketbox("m_run_neutral_01", "Run", true);
            var clap = Rocketbox("m_claphands_01", "Clap", true);
            rig.jumpStart = Ual("Jump_Start", "JumpStart", false);
            var jumpLoop = Ual("Jump_Loop", "JumpLoop", true);
            var jumpLand = Ual("Jump_Land", "JumpLand", false);

            Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = rig.controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Celebrate", AnimatorControllerParameterType.Bool);

            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            rig.tree = tree;
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(rig.walk, SlowWalkSpeed); // same stride at a slower cadence, for the ramp up and analog sticks
            tree.AddChild(rig.walk, WalkSpeed);
            tree.AddChild(rig.run, RunSpeed);

            var machine = controller.layers[0].stateMachine;
            machine.defaultState = locomotion;
            var jumpState = State(machine, "Jump", rig.jumpStart, 1f, new Vector3(500f, -60f, 0f));
            var fall = State(machine, "Fall", jumpLoop, 1f, new Vector3(750f, 40f, 0f));
            var land = State(machine, "Land", jumpLand, 1.2f, new Vector3(500f, 160f, 0f));
            var clapState = State(machine, "Clap", clap, 1f, new Vector3(250f, 260f, 0f));

            rig.toJump = Fade(machine.AddAnyStateTransition(jumpState), 0.08f);
            rig.toJump.canTransitionToSelf = false;
            rig.toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            Fade(jumpState.AddTransition(fall), 0.12f, 0f, 0.95f);
            Fade(locomotion.AddTransition(fall), 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

            foreach (var air in new[] { jumpState, fall })
            {
                var toLand = Fade(air.AddTransition(land), 0.08f);
                toLand.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
                toLand.AddCondition(AnimatorConditionMode.Less, 2f, "Speed");
                // Landing on the run goes straight back into the stride.
                var toRun = Fade(air.AddTransition(locomotion), 0.12f);
                toRun.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
                toRun.AddCondition(AnimatorConditionMode.Greater, 2f, "Speed");
            }
            Fade(land.AddTransition(locomotion), 0.15f, 0f, 0.8f);
            Fade(land.AddTransition(locomotion), 0.12f).AddCondition(AnimatorConditionMode.Greater, 2f, "Speed");

            var toClap = Fade(locomotion.AddTransition(clapState), 0.2f);
            toClap.AddCondition(AnimatorConditionMode.If, 0f, "Celebrate");
            toClap.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
            Fade(clapState.AddTransition(locomotion), 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Celebrate");
            Fade(clapState.AddTransition(locomotion), 0.2f).AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");

            AssetDatabase.SaveAssets();
            return rig;
        }

        /// <summary>Time-scales the walk and run so the planted foot matches the controller's speed, and starts the jump at take-off.</summary>
        static void Tune(Rig rig, Animator animator)
        {
            float walk = RocketboxRig.StrideSpeed(animator, rig.walk);
            float run = RocketboxRig.StrideSpeed(animator, rig.run);
            if (walk < 0.3f) { Debug.LogWarning($"[NYC] walk stride measured {walk:F2} m/s, using 1.4"); walk = 1.4f; }
            if (run < 1f) { Debug.LogWarning($"[NYC] run stride measured {run:F2} m/s, using 4"); run = 4f; }
            var children = rig.tree.children;
            children[1].timeScale = SlowWalkSpeed / walk;
            children[2].timeScale = WalkSpeed / walk;
            children[3].timeScale = RunSpeed / run;
            rig.tree.children = children;
            rig.toJump.offset = RocketboxRig.LiftOff(animator, rig.jumpStart);
            EditorUtility.SetDirty(rig.tree);
            EditorUtility.SetDirty(rig.controller);
            AssetDatabase.SaveAssets();
            animator.Rebind();
            animator.Update(0f);
            Debug.Log($"[NYC] Player clips: walk {walk:F2} m/s, run {run:F2} m/s, jump lift-off at {rig.toJump.offset:F2}");
        }

        static AnimatorState State(AnimatorStateMachine machine, string name, Motion motion, float speed, Vector3 position)
        {
            var state = machine.AddState(name, position);
            state.motion = motion;
            state.speed = speed;
            return state;
        }

        /// <summary>A fixed-length crossfade into the destination at normalized <paramref name="offset"/>; exits at <paramref name="exitTime"/> if given.</summary>
        internal static AnimatorStateTransition Fade(AnimatorStateTransition t, float seconds, float offset = 0f, float exitTime = -1f)
        {
            t.hasFixedDuration = true;
            t.duration = seconds;
            t.offset = offset;
            t.hasExitTime = exitTime >= 0f;
            if (t.hasExitTime) t.exitTime = exitTime;
            return t;
        }

        /// <summary>Saves a copy of <paramref name="source"/> at <paramref name="path"/> with looping set.</summary>
        internal static AnimationClip CopyClip(AnimationClip source, string path, bool loop)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.DeleteAsset(path);
            var copy = Object.Instantiate(source);
            copy.name = Path.GetFileNameWithoutExtension(path);
            var settings = AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(copy, settings);
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }
    }
}
```

`PartyGuestBuilder` still calls the removed `Spawn`, `FindClip`, `SlotOf`, `Slot` and `PeopleFolder`; Task 5 rewrites it. To keep this task compiling on its own, do Task 5's Step 2 (the rewrite) in the same recompile.

- [ ] **Step 5: Rebuild the player prefab and run the tests**

Create `Builds/agent/build_player.cs`:

```csharp
NycGame.EditorTools.SuitedManBuilder.BuildPrefab();
UnityEditor.AssetDatabase.SaveAssets();
return "player built";
```

Run: recompile, then `unity command script eval --project-path . --file Builds/agent/build_player.cs`, then the tests.
Expected: `player built`; the Editor log has `[NYC] Player clips: walk W m/s, run R m/s, jump lift-off at J` with W between 1 and 2, R between 3 and 6, J between 0.1 and 0.7; `PlayerPrefab_IsTheHumanoidRocketboxMan` passes.

- [ ] **Step 6: Commit** (together with Task 5, see there)

---

### Task 5: Rocketbox party guests

**Files:**
- Rewrite: `Assets/Game/Editor/Life/PartyGuestBuilder.cs`
- Test: `Assets/Game/Tests/EditMode/CharacterAssetTests.cs` (add a test)

**Interfaces:**
- Consumes: `RocketboxRig.Spawn`, `CharacterImport.FindClip`, `CharacterImport.AnimationFbx`, `PlayerRigBuilder.CopyClip`; `GuestReaction` (state names `Idle` and `Clap`, serialized field `animator`).
- Produces: `PartyGuestBuilder.BuildAll() -> GameObject[]` (unchanged), prefabs `Guest_0`..`Guest_5`.

- [ ] **Step 1: Write the failing test**

Add to `CharacterAssetTests`:

```csharp
        [Test]
        public void PartyGuests_AreRocketboxPeopleWithIdleAndClap()
        {
            for (int i = 0; i < 6; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PartyGuestBuilder.Folder}/Guest_{i}.prefab");
                Assert.NotNull(prefab, $"Guest_{i}");
                var animator = prefab.GetComponentInChildren<Animator>();
                Assert.IsTrue(animator.avatar != null && animator.avatar.isHuman, $"Guest_{i}");
                StringAssert.StartsWith("Business_", animator.gameObject.name);
                var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
                var states = System.Array.ConvertAll(controller.layers[0].stateMachine.states, s => s.state.name);
                CollectionAssert.IsSubsetOf(new[] { "Idle", "Clap" }, states);
            }
        }
```

- [ ] **Step 2: Rewrite `PartyGuestBuilder`**

```csharp
using System.IO;
using NycGame.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the six rooftop party guests from Microsoft Rocketbox business men and women in their own suits and
    /// dresses, each with an Idle/Clap Animator Controller and a <see cref="GuestReaction"/>. Self-contained, so it can
    /// run before the Penthouse scene is built.
    /// </summary>
    public static class PartyGuestBuilder
    {
        public const string Folder = LifeAssetBuilder.Folder + "/Guests";

        static readonly (string avatar, float height)[] Guests =
        {
            ("Business_Female_01", 1.70f),
            ("Business_Male_02", 1.84f),
            ("Business_Female_02", 1.67f),
            ("Business_Male_03", 1.80f),
            ("Business_Female_03", 1.68f),
            ("Business_Male_05", 1.79f),
        };

        /// <summary>Builds Guest_0..Guest_5 prefabs under <see cref="Folder"/>, standing with their soles at their origin.</summary>
        public static GameObject[] BuildAll()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(Folder + "/Materials"); // the old solid-colour fabrics
            AssetDatabase.DeleteAsset(Folder + "/Anim");
            var men = BuildController("Men", "m_idle_neutral_01", "m_claphands_01");
            var women = BuildController("Women", "f_idle_neutral_01", "f_claphands_01");

            var prefabs = new GameObject[Guests.Length];
            for (int i = 0; i < Guests.Length; i++)
            {
                var (avatar, height) = Guests[i];
                var root = new GameObject($"Guest_{i}");
                var animator = RocketboxRig.Spawn(avatar, height, avatar.Contains("Female") ? women : men, root.transform, 0f, 1024);
                var reaction = root.AddComponent<GuestReaction>();
                SerializedTools.Set(reaction, "animator", animator);
                prefabs[i] = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/Guest_{i}.prefab");
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            return prefabs;
        }

        static AnimatorController BuildController(string name, string idleClip, string clapClip)
        {
            string anim = Folder + "/Anim";
            var idle = PlayerRigBuilder.CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx(idleClip)), $"{anim}/{name}_Idle.anim", true);
            var clap = PlayerRigBuilder.CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx(clapClip)), $"{anim}/{name}_Clap.anim", true);

            string path = $"{anim}/{name}.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            var idleState = machine.AddState("Idle");
            idleState.motion = idle;
            machine.defaultState = idleState;
            machine.AddState("Clap", new Vector3(250f, 120f, 0f)).motion = clap;
            AssetDatabase.SaveAssets();
            return controller;
        }
    }
}
```

- [ ] **Step 3: Build the guests and run the tests**

Create `Builds/agent/build_guests.cs`:

```csharp
NycGame.EditorTools.PartyGuestBuilder.BuildAll();
return "guests built";
```

Run: recompile, `unity command script eval --project-path . --file Builds/agent/build_player.cs`, `unity command script eval --project-path . --file Builds/agent/build_guests.cs`, then the tests.
Expected: `guests built`; all tests pass (273 in total).

- [ ] **Step 4: Commit Tasks 4 and 5**

Check `git status --short` and leave out the side-effect files from the Global Constraints.

```powershell
git add Assets/Game/Editor/Player/RocketboxRig.cs Assets/Game/Editor/Player/RocketboxRig.cs.meta Assets/Game/Editor/Player/PlayerRigBuilder.cs Assets/Game/Editor/Life/PartyGuestBuilder.cs Assets/Game/Tests/EditMode/CharacterAssetTests.cs Assets/Game/Generated/Player Assets/Game/Generated/Player.prefab Assets/Game/Generated/Characters Assets/Game/Generated/Characters.meta Assets/Game/Generated/Life/Guests Assets/ThirdParty/Rocketbox
git -c user.name="Anonymous" -c user.email="anonymous@example.com" commit -m "Rocketbox player in a black suit and Rocketbox party guests"
```

`Assets/ThirdParty/Rocketbox` is included because the texture import settings change.

---

### Task 6: The corgi's rules (TDD)

**Files:**
- Create: `Assets/Game/Runtime/Player/CorgiBrain.cs`
- Test: `Assets/Game/Tests/EditMode/CorgiBrainTests.cs`

**Interfaces:**
- Produces: `CorgiBrain.SlotBack`, `SlotSide`, `SitAfter`, `SitReach`, `StandDistance`, `SnapDistance`, `SnapHeight`, `MaxSpeed`, `Acceleration` (floats); `CorgiBrain.Slot(Vector3 player, float yaw) -> Vector3`; `ChaseSpeed(float distance, float playerSpeed) -> float`; `ShouldSnap(Vector3 corgi, Vector3 player) -> bool`; `ShouldSit(float stillSeconds, float distanceToSlot) -> bool`; `ShouldStand(float playerSpeed, float playerMoved) -> bool`.

- [ ] **Step 1: Write the failing tests**

```csharp
using NUnit.Framework;
using NycGame.Player;
using UnityEngine;

namespace NycGame.Tests
{
    public class CorgiBrainTests
    {
        [Test]
        public void Slot_IsBehindAndToTheLeft()
        {
            var north = CorgiBrain.Slot(Vector3.zero, 0f);
            Assert.AreEqual(-CorgiBrain.SlotSide, north.x, 1e-5f);
            Assert.AreEqual(-CorgiBrain.SlotBack, north.z, 1e-5f);

            var east = CorgiBrain.Slot(new Vector3(10f, 2f, 0f), 90f); // facing +X: behind is -X, left is +Z
            Assert.AreEqual(10f - CorgiBrain.SlotBack, east.x, 1e-4f);
            Assert.AreEqual(CorgiBrain.SlotSide, east.z, 1e-4f);
            Assert.AreEqual(2f, east.y, 1e-5f);
        }

        [Test]
        public void ChaseSpeed_StopsInTheSlotAndRisesWithDistance()
        {
            Assert.AreEqual(0f, CorgiBrain.ChaseSpeed(0.05f, 0f));
            Assert.Greater(CorgiBrain.ChaseSpeed(0.5f, 0f), 0f);
            Assert.Less(CorgiBrain.ChaseSpeed(0.5f, 0f), CorgiBrain.ChaseSpeed(2f, 0f));
            Assert.AreEqual(CorgiBrain.MaxSpeed, CorgiBrain.ChaseSpeed(50f, 0f), 1e-5f);
        }

        [Test]
        public void ChaseSpeed_KeepsUpWithARunningPlayer()
        {
            Assert.GreaterOrEqual(CorgiBrain.ChaseSpeed(0.6f, 5.2f), 5.2f);
            Assert.Greater(CorgiBrain.MaxSpeed, 5.2f, "can close a gap on a running player");
        }

        [Test]
        public void ShouldSnap_WhenFarAwayOrOnAnotherFloor()
        {
            Assert.IsFalse(CorgiBrain.ShouldSnap(Vector3.zero, new Vector3(5f, 0.3f, 5f)));
            Assert.IsTrue(CorgiBrain.ShouldSnap(Vector3.zero, new Vector3(CorgiBrain.SnapDistance + 0.1f, 0f, 0f)));
            Assert.IsTrue(CorgiBrain.ShouldSnap(Vector3.zero, new Vector3(0f, CorgiBrain.SnapHeight + 0.1f, 0f)));
            Assert.IsTrue(CorgiBrain.ShouldSnap(new Vector3(0f, 40f, 0f), Vector3.zero));
        }

        [Test]
        public void ShouldSit_AfterTheyStandStillTogether()
        {
            Assert.IsFalse(CorgiBrain.ShouldSit(CorgiBrain.SitAfter - 0.01f, 0f));
            Assert.IsTrue(CorgiBrain.ShouldSit(CorgiBrain.SitAfter, 0.2f));
            Assert.IsFalse(CorgiBrain.ShouldSit(5f, CorgiBrain.SitReach + 0.1f), "still catching up");
        }

        [Test]
        public void ShouldStand_WhenThePlayerWalksOff()
        {
            Assert.IsFalse(CorgiBrain.ShouldStand(0f, 0.2f), "turning on the spot");
            Assert.IsTrue(CorgiBrain.ShouldStand(1.5f, 0f));
            Assert.IsTrue(CorgiBrain.ShouldStand(0f, CorgiBrain.StandDistance + 0.1f));
        }
    }
}
```

- [ ] **Step 2: Run the tests to see them fail**

Run: recompile, then the tests. Expected: compile error, `CorgiBrain` does not exist.

- [ ] **Step 3: Write `CorgiBrain`**

```csharp
using UnityEngine;

namespace NycGame.Player
{
    /// <summary>
    /// Where the corgi wants to be and what it does there: it trails a slot behind the player's left side, hurries
    /// harder the further it lags, sits once the player has stood still for a moment, and reappears in its slot when
    /// it is left far behind or on another floor.
    /// </summary>
    public static class CorgiBrain
    {
        public const float SlotBack = 1.1f, SlotSide = 0.55f;
        public const float SitAfter = 1f, SitReach = 0.5f, StandDistance = 0.6f;
        public const float SnapDistance = 12f, SnapHeight = 2.5f;
        public const float MaxSpeed = 6.2f, Acceleration = 12f;
        const float Gain = 2.5f;    // m/s per metre of lag
        const float Arrived = 0.1f;

        /// <summary>The follow slot for a player at <paramref name="player"/> facing <paramref name="yaw"/> degrees.</summary>
        public static Vector3 Slot(Vector3 player, float yaw) => player + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-SlotSide, 0f, -SlotBack);

        /// <summary>Speed toward the slot <paramref name="distance"/> metres away, never slower than the player once it lags.</summary>
        public static float ChaseSpeed(float distance, float playerSpeed)
        {
            if (distance < Arrived) return 0f;
            float speed = distance * Gain;
            if (distance > 0.3f) speed = Mathf.Max(speed, playerSpeed);
            return Mathf.Min(speed, MaxSpeed);
        }

        public static bool ShouldSnap(Vector3 corgi, Vector3 player)
        {
            var d = player - corgi;
            return Mathf.Abs(d.y) > SnapHeight || new Vector2(d.x, d.z).magnitude > SnapDistance;
        }

        public static bool ShouldSit(float stillSeconds, float distanceToSlot) => stillSeconds >= SitAfter && distanceToSlot <= SitReach;

        /// <summary>Stands up when the player is moving again or has drifted <see cref="StandDistance"/> from where it sat.</summary>
        public static bool ShouldStand(float playerSpeed, float playerMoved) => playerSpeed > 0.3f || playerMoved > StandDistance;
    }
}
```

- [ ] **Step 4: Run the tests to see them pass**

Run: recompile, then the tests. Expected: the six `CorgiBrainTests` pass.

- [ ] **Step 5: Commit**

```powershell
git add Assets/Game/Runtime/Player/CorgiBrain.cs Assets/Game/Runtime/Player/CorgiBrain.cs.meta Assets/Game/Tests/EditMode/CorgiBrainTests.cs Assets/Game/Tests/EditMode/CorgiBrainTests.cs.meta
git -c user.name="Anonymous" -c user.email="anonymous@example.com" commit -m "Corgi follow, sit and catch-up rules"
```

---

### Task 7: The corgi in the game

**Files:**
- Create: `Assets/Game/Runtime/Player/Corgi.cs`, `Assets/Game/Runtime/Player/CorgiCompanion.cs`, `Assets/Game/Editor/Player/CorgiBuilder.cs`
- Modify: `Assets/Game/Runtime/Player/PlayerController.cs` (Teleport), `Assets/Game/Editor/Player/SuitedManBuilder.cs:35-41`
- Test: `Assets/Game/Tests/EditMode/CharacterAssetTests.cs` (add a test)

**Interfaces:**
- Consumes: `CorgiBrain.*`; `PlayerController.IsRiding`, `IsGrounded`, `PlanarSpeed`; `CharacterImport.FindClip`, `CharacterImport.CorgiRoot`; `PlayerRigBuilder.Fade`; `TextureTools.Configure`.
- Produces: `PlayerController.Teleported` (`event System.Action`); `Corgi.Follow(PlayerController)`, `Corgi.Snap()`, `Corgi.Sitting`; `CorgiCompanion.Pet`; `CorgiBuilder.BuildPrefab() -> Corgi`, `CorgiBuilder.PrefabPath`.

- [ ] **Step 1: Write the failing prefab test**

Add to `CharacterAssetTests`:

```csharp
        [Test]
        public void Corgi_IsWiredToThePlayer()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(SuitedManBuilder.PrefabPath);
            var companion = player.GetComponent<NycGame.Player.CorgiCompanion>();
            Assert.NotNull(companion);
            var corgi = (NycGame.Player.Corgi)new SerializedObject(companion).FindProperty("corgiPrefab").objectReferenceValue;
            Assert.NotNull(corgi);
            var animator = (Animator)new SerializedObject(corgi).FindProperty("animator").objectReferenceValue;
            Assert.NotNull(animator);
            var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
            CollectionAssert.AreEquivalent(new[] { "Speed", "Sit" }, System.Array.ConvertAll(controller.parameters, p => p.name));
            Assert.AreEqual(LayerMask.NameToLayer("Player"), corgi.gameObject.layer);
            var head = animator.transform.GetComponentsInChildren<Transform>(true);
            var headBone = System.Array.Find(head, t => t.name == "head");
            Assert.NotNull(headBone);
            Assert.Greater(corgi.transform.InverseTransformPoint(headBone.position).z, 0.1f, "faces +Z");
        }
```

Run: the tests. Expected: compile error (`CorgiCompanion` missing).

- [ ] **Step 2: Add the teleport event to `PlayerController`**

```csharp
        /// <summary>Raised after <see cref="Teleport"/> moves the player.</summary>
        public event System.Action Teleported;

        public void Teleport(Vector3 position, float facingYaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, facingYaw, 0f));
            yaw = facingYaw;
            controller.enabled = true;
            Teleported?.Invoke();
        }
```

- [ ] **Step 3: Write `Corgi`**

```csharp
using UnityEngine;

namespace NycGame.Player
{
    /// <summary>
    /// The player's corgi. Trails its <see cref="CorgiBrain.Slot"/> on the ground, turning smoothly and sliding along
    /// walls; sits facing the player when he stands still; rides elevators sitting at his side; and reappears in its
    /// slot after a teleport or when it falls far behind. It has no collider, so it never blocks or triggers anything.
    /// </summary>
    [DefaultExecutionOrder(60)] // after PlayerController has moved this frame
    public class Corgi : MonoBehaviour
    {
        const float TurnRate = 540f;  // degrees per second
        const float StepHeight = 0.45f;
        const float Radius = 0.12f;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int SitId = Animator.StringToHash("Sit");

        [SerializeField] Animator animator;

        PlayerController player;
        Transform riding;
        Vector3 sitAnchor;
        float still, speed;
        bool sitting;
        int mask = Physics.DefaultRaycastLayers;

        public bool Sitting => sitting;

        public void Follow(PlayerController target)
        {
            if (player != null) player.Teleported -= Snap;
            player = target;
            if (player == null) return;
            player.Teleported += Snap;
            mask = Physics.DefaultRaycastLayers & ~(1 << player.gameObject.layer);
            Snap();
        }

        void OnDestroy()
        {
            if (player != null) player.Teleported -= Snap;
        }

        /// <summary>Puts the corgi in its slot on the ground, facing the way the player faces.</summary>
        public void Snap()
        {
            if (player == null) return;
            var p = player.transform;
            var slot = CorgiBrain.Slot(p.position, p.eulerAngles.y);
            transform.SetPositionAndRotation(Ground(slot, p.position.y), Quaternion.Euler(0f, p.eulerAngles.y, 0f));
            speed = 0f;
            still = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (player == null || dt <= 0f) return;
            var p = player.transform;

            if (player.IsRiding)
            {
                Ride(p);
                return;
            }
            if (riding != null)
            {
                transform.SetParent(null, true);
                riding = null;
                sitting = false;
                Snap();
            }
            if (CorgiBrain.ShouldSnap(transform.position, p.position)) Snap();

            still = player.PlanarSpeed < 0.1f && player.IsGrounded ? still + dt : 0f;
            var to = CorgiBrain.Slot(p.position, p.eulerAngles.y) - transform.position;
            to.y = 0f;
            float distance = to.magnitude;

            if (sitting)
            {
                var moved = p.position - sitAnchor;
                moved.y = 0f;
                if (CorgiBrain.ShouldStand(player.PlanarSpeed, moved.magnitude)) sitting = false;
                else Face(p.position - transform.position, dt);
            }
            else if (CorgiBrain.ShouldSit(still, distance))
            {
                sitting = true;
                sitAnchor = p.position;
            }

            if (!sitting)
            {
                speed = Mathf.MoveTowards(speed, CorgiBrain.ChaseSpeed(distance, player.PlanarSpeed), CorgiBrain.Acceleration * dt);
                if (distance > 1e-3f && speed > 0.01f) Move(to / distance, Mathf.Min(speed * dt, distance), dt);
            }
            else speed = 0f;
            Animate(dt);
        }

        void Ride(Transform p)
        {
            if (riding == null)
            {
                riding = p.parent;
                transform.SetParent(riding, true);
            }
            transform.position = p.position - p.right * 0.45f;
            Face(p.forward, Time.deltaTime);
            sitting = true;
            speed = 0f;
            Animate(Time.deltaTime);
        }

        void Move(Vector3 direction, float step, float dt)
        {
            Face(direction, dt);
            var origin = transform.position + Vector3.up * 0.25f;
            var move = direction * step;
            if (Physics.SphereCast(origin, Radius, direction, out var hit, step + 0.1f, mask, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(hit.normal.y) < 0.5f)
            {
                move = Vector3.ProjectOnPlane(move, hit.normal);
                move.y = 0f;
            }
            var next = transform.position + move;
            var ground = Ground(next, transform.position.y);
            if (Mathf.Abs(ground.y - transform.position.y) <= StepHeight) next.y = ground.y;
            else return; // a drop or a wall too high: wait, and snap if the player gets far away
            transform.position = next;
        }

        Vector3 Ground(Vector3 at, float fallbackY)
        {
            if (Physics.Raycast(at + Vector3.up * 1f, Vector3.down, out var hit, 3f, mask, QueryTriggerInteraction.Ignore)) return hit.point;
            at.y = fallbackY;
            return at;
        }

        void Face(Vector3 direction, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), TurnRate * dt);
        }

        void Animate(float dt)
        {
            if (animator == null) return;
            animator.SetFloat(SpeedId, speed, 0.1f, dt);
            animator.SetBool(SitId, sitting);
        }
    }
}
```

- [ ] **Step 4: Write `CorgiCompanion`**

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.Player
{
    /// <summary>Spawns the player's <see cref="Corgi"/> beside him in his scene and tells it to follow.</summary>
    [RequireComponent(typeof(PlayerController))]
    public class CorgiCompanion : MonoBehaviour
    {
        [SerializeField] Corgi corgiPrefab;

        public Corgi Pet { get; private set; }

        void Start()
        {
            if (corgiPrefab == null) return;
            Pet = Instantiate(corgiPrefab);
            Pet.name = "Corgi";
            SceneManager.MoveGameObjectToScene(Pet.gameObject, gameObject.scene);
            Pet.Follow(GetComponent<PlayerController>());
        }

        void OnDestroy()
        {
            if (Pet != null) Destroy(Pet.gameObject);
        }
    }
}
```

- [ ] **Step 5: Write `CorgiBuilder`**

```csharp
using System.IO;
using NycGame.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the corgi prefab from the Blender-made Corgi.fbx (see Tools/Corgi/build_corgi.py): fur material, a
    /// controller that blends Idle/Walk/Trot/Run on Speed and plays SitDown, SitIdle and StandUp on Sit, and the
    /// <see cref="Corgi"/> follower, all on the Player layer so the camera's obstacle avoidance ignores it.
    /// </summary>
    public static class CorgiBuilder
    {
        public const string Model = CharacterImport.CorgiRoot + "/Corgi.fbx";
        public const string Texture = CharacterImport.CorgiRoot + "/Corgi_Color.jpg";
        public const string Folder = MaterialLibrary.GeneratedRoot + "/Corgi";
        public const string PrefabPath = Folder + "/Corgi.prefab";
        public const string ControllerPath = Folder + "/Corgi.controller";
        // In-place speeds the clips were keyed for in build_corgi.py.
        public const float WalkSpeed = 1.2f, TrotSpeed = 2.5f, RunSpeed = 5.2f;

        public static Corgi BuildPrefab()
        {
            Directory.CreateDirectory(Folder);
            var controller = BuildController();
            var root = new GameObject("Corgi");
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model), root.transform);
            model.name = "Model";
            var head = System.Array.Find(model.GetComponentsInChildren<Transform>(true), t => t.name == "head");
            if (head != null && root.transform.InverseTransformPoint(head.position).z < 0f)
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // exported facing -Z

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterial = Fur();
            skin.quality = SkinQuality.Bone4;
            skin.skinnedMotionVectors = false;
            skin.shadowCastingMode = ShadowCastingMode.On;

            var corgi = root.AddComponent<Corgi>();
            SerializedTools.Set(corgi, "animator", animator);
            int layer = LayerMask.NameToLayer("Player");
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Corgi>();
        }

        static Material Fur()
        {
            string path = Folder + "/CorgiFur.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = MaterialLibrary.NewLit();
            TextureTools.Configure(Texture, TextureTools.Kind.Color, 2048, 1024);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Texture));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.22f);
            m.SetFloat("_Metallic", 0f);
            MaterialLibrary.Finish(m);
            if (created) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static AnimatorController BuildController()
        {
            AnimationClip Clip(string name) => CharacterImport.FindClip(Model, name);
            AssetDatabase.DeleteAsset(ControllerPath);
            var c = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter("Sit", AnimatorControllerParameterType.Bool);

            var locomotion = c.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walk"), WalkSpeed);
            tree.AddChild(Clip("Trot"), TrotSpeed);
            tree.AddChild(Clip("Run"), RunSpeed);
            tree.AddChild(Clip("Run"), CorgiBrain.MaxSpeed); // sprinting to catch up: same gallop, faster
            var children = tree.children;
            children[4].timeScale = CorgiBrain.MaxSpeed / RunSpeed;
            tree.children = children;

            var machine = c.layers[0].stateMachine;
            machine.defaultState = locomotion;
            var down = machine.AddState("SitDown", new Vector3(500f, -60f, 0f));
            down.motion = Clip("SitDown");
            var sit = machine.AddState("SitIdle", new Vector3(750f, 40f, 0f));
            sit.motion = Clip("SitIdle");
            var up = machine.AddState("StandUp", new Vector3(500f, 160f, 0f));
            up.motion = Clip("StandUp");

            PlayerRigBuilder.Fade(locomotion.AddTransition(down), 0.15f).AddCondition(AnimatorConditionMode.If, 0f, "Sit");
            PlayerRigBuilder.Fade(down.AddTransition(sit), 0.1f, 0f, 1f);
            PlayerRigBuilder.Fade(down.AddTransition(up), 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Sit");
            PlayerRigBuilder.Fade(sit.AddTransition(up), 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Sit");
            PlayerRigBuilder.Fade(up.AddTransition(locomotion), 0.15f, 0f, 0.85f);
            AssetDatabase.SaveAssets();
            return c;
        }
    }
}
```

- [ ] **Step 6: Wire it into the player prefab**

In `SuitedManBuilder.BuildPrefab`, after `root.AddComponent<Interactor>();`:

```csharp
            var companion = root.AddComponent<CorgiCompanion>();
            SerializedTools.Set(companion, "corgiPrefab", CorgiBuilder.BuildPrefab());
```

and update its summary to "...the rigged man in a black suit from <see cref="PlayerRigBuilder"/> with his <see cref="PlayerAnimator"/>, and his corgi (<see cref="CorgiCompanion"/>)."

- [ ] **Step 7: Rebuild and run the tests**

Run: recompile, `unity command script eval --project-path . --file Builds/agent/build_player.cs`, then the tests.
Expected: all tests pass (280 in total).

- [ ] **Step 8: Commit**

```powershell
git add Assets/Game/Runtime/Player/Corgi.cs Assets/Game/Runtime/Player/Corgi.cs.meta Assets/Game/Runtime/Player/CorgiCompanion.cs Assets/Game/Runtime/Player/CorgiCompanion.cs.meta Assets/Game/Runtime/Player/PlayerController.cs Assets/Game/Editor/Player/CorgiBuilder.cs Assets/Game/Editor/Player/CorgiBuilder.cs.meta Assets/Game/Editor/Player/SuitedManBuilder.cs Assets/Game/Tests/EditMode/CharacterAssetTests.cs Assets/Game/Generated/Corgi Assets/Game/Generated/Corgi.meta Assets/Game/Generated/Player.prefab Assets/ThirdParty/Corgi
git -c user.name="Anonymous" -c user.email="anonymous@example.com" commit -m "Corgi companion that follows the player and sits when he stops"
```

---

### Task 8: Rebuild the world and check it in play mode

**Files:**
- Regenerated by Build World: `Assets/Scenes/*.unity`, `Assets/Game/Generated/**`
- Create (git-ignored): `Builds/agent/corgi_report.cs`, `Builds/agent/char_cam.cs`, `Builds/agent/ride_test.cs`, `Builds/agent/carry_test.cs`

- [ ] **Step 1: Build World**

Create `Builds/agent/build_world.cs`:

```csharp
NycGame.EditorTools.WorldBuilder.BuildAll();
return "world built";
```

Run: `unity command script eval --project-path . --file Builds/agent/build_world.cs` (retry once if the Editor reports a Direct3D 12 device lost, see HANDOFF).
Expected: `world built`.

- [ ] **Step 2: Write the play-mode helpers**

`Builds/agent/corgi_report.cs`:

```csharp
var p = UnityEngine.Object.FindAnyObjectByType<NycGame.Player.PlayerController>();
var c = UnityEngine.Object.FindAnyObjectByType<NycGame.Player.Corgi>();
if (c == null) return "no corgi";
var slot = NycGame.Player.CorgiBrain.Slot(p.transform.position, p.transform.eulerAngles.y);
var d = c.transform.position - slot;
d.y = 0f;
return $"player {p.transform.position} corgi {c.transform.position} toSlot {d.magnitude:F2} sitting {c.Sitting} parent {(c.transform.parent != null ? c.transform.parent.name : "-")}";
```

`Builds/agent/char_cam.cs` (frames the player and corgi from the front-left, 3.2 m away):

```csharp
using UnityEngine;
var p = Object.FindAnyObjectByType<NycGame.Player.PlayerController>().transform;
var eye = p.position + Quaternion.Euler(0f, p.eulerAngles.y - 35f, 0f) * new Vector3(0f, 1.3f, 3.2f);
var look = Quaternion.LookRotation(p.position + Vector3.up * 0.8f - eye);
var e = look.eulerAngles;
float pitch = e.x > 180f ? 360f - e.x : -e.x;
System.IO.File.WriteAllText("Builds/agent/look_cam.txt", string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},40", eye.x, eye.y, eye.z, e.y, pitch));
return "framed";
```

`Builds/agent/ride_test.cs`:

```csharp
using UnityEngine;
var p = Object.FindAnyObjectByType<NycGame.Player.PlayerController>();
var car = GameObject.Find("TestCar");
if (car == null)
{
    car = new GameObject("TestCar");
    car.transform.position = p.transform.position;
    p.BeginRide(car.transform);
    return "riding";
}
car.transform.position += Vector3.up * 20f;
return "moved up 20 m";
```

`Builds/agent/ride_end.cs`:

```csharp
var p = UnityEngine.Object.FindAnyObjectByType<NycGame.Player.PlayerController>();
p.EndRide();
UnityEngine.Object.Destroy(UnityEngine.GameObject.Find("TestCar"));
return "ride ended";
```

`Builds/agent/carry_test.cs` (a 30 cm stick in the right hand, carried):

```csharp
using UnityEngine;
var rig = Object.FindAnyObjectByType<NycGame.Player.PlayerAnimator>();
var stick = GameObject.CreatePrimitive(PrimitiveType.Cube);
Object.Destroy(stick.GetComponent<Collider>());
stick.transform.SetParent(rig.RightHand, false);
stick.transform.localScale = new Vector3(0.03f, 0.3f, 0.03f);
stick.transform.localPosition = new Vector3(0f, 0.15f, 0f);
rig.Carry(true);
return "carrying";
```

- [ ] **Step 3: Close-up of the man and the corgi at golden hour**

Run, each as its own call: `unity command editor.playmode start --project-path .` (wait 15 s), `unity command script eval --project-path . --file Builds/agent/touch_on.cs`, wait 3 s, `unity command script eval --project-path . --file Builds/agent/corgi_report.cs`, `unity command script eval --project-path . --file Builds/agent/char_cam.cs`, `unity command script eval --project-path . --file Builds/agent/look_cam.cs`, `unity command capture game_view --project-path . --camera LookCam --output-path Builds/agent/char_day.png`.
Expected: the report shows `toSlot` under 0.5 and `sitting True`. The capture shows the Rocketbox man with a black tie, correctly lit skin (if the normal maps look inside out, flip `FLIP_NORMAL_GREEN` in the fetch script, rerun it, and rebuild), hair without grey sheets, and the corgi sitting at his left, facing him.

- [ ] **Step 4: Walking and running**

Run: `touch_move.cs`, wait 2 s, `corgi_report.cs`, `char_cam.cs`, `look_cam.cs`, capture `Builds/agent/char_walk.png`. Then `unity command script eval --project-path . --code "NycGame.Player.GameInput.TouchSprint = true; return 1;"`, wait 3 s, `corgi_report.cs`, capture `Builds/agent/char_run.png`. Then `touch_stop.cs` and `unity command script eval --project-path . --code "NycGame.Player.GameInput.TouchSprint = false; return 1;"`, wait 2 s, `corgi_report.cs`.
Expected: while moving, `sitting False` and `toSlot` under 3 at a run; feet not sliding visibly; the corgi trots or gallops behind his left side. After stopping, `sitting True` within about 2 s.

- [ ] **Step 5: Elevator and teleport**

Run: `ride_test.cs` (riding), `ride_test.cs` (moved up 20 m), wait 1 s, `corgi_report.cs`, then `ride_end.cs`, wait 1 s, `corgi_report.cs`. Then `unity command script eval --project-path . --code "var p = UnityEngine.Object.FindAnyObjectByType<NycGame.Player.PlayerController>(); p.Teleport(p.transform.position + new UnityEngine.Vector3(40f, 0f, 0f), 90f); return 1;"`, wait 1 s, `corgi_report.cs`.
Expected: while riding, `parent TestCar` and the corgi 20 m up with the player; after the ride, `parent -` and `toSlot` under 0.5; after the teleport, `toSlot` under 0.5.

- [ ] **Step 6: Carry pose**

Run: `carry_test.cs`, `char_cam.cs`, `look_cam.cs`, capture `Builds/agent/char_carry.png`.
Expected: the stick comes out of his right fist pointing up with the forearm bent forward. If it points sideways, the socket orientation needs the idle pose: check that `Spawn` ran `animator.Update(0f)` before the socket was placed.

- [ ] **Step 7: Night and the party**

Run: `unity command editor.playmode stop --project-path .` (wait 15 s), `unity command editor.playmode start --project-path .` (wait 15 s), `night_setup.cs` (wait 20 s), then frame and capture the player as in Step 3 to `Builds/agent/char_night.png`. Then `load_penthouse.cs`, wait 10 s, and capture the party with `--camera` omitted to `Builds/agent/char_party.png`. Stop play mode.
Expected: at night the man and corgi read clearly under the lights; at the party the six guests are Rocketbox men and women standing on the terrace floor, idling, and clapping at the finale.

- [ ] **Step 8: Run the tests and commit the rebuilt world**

Run: the tests. Expected: all pass.

Run `git status --short` and restore the side-effect files by name. Then:

```powershell
git add Assets/Scenes Assets/Game/Generated
git restore --staged Assets/Game/Generated/Probes
git -c user.name="Anonymous" -c user.email="anonymous@example.com" commit -m "Rebuild world with the Rocketbox player, guests and corgi"
```

Keep `PenthouseProbe.exr` if it changed (stage it explicitly).

---

### Task 9: Web build, publish and handoff

**Files:**
- Modify: `docs/Build/*`, `HANDOFF.md`

- [ ] **Step 1: Build for the web**

Run: `unity command build run --project-path . --format json -- --target WebGL --output-path WebBuild --options '[\"CleanBuildCache\",\"DetailedBuildReport\"]' --confirm true --timeout 1500`, and poll `unity command build status --project-path . --format json` every 20 s in a background loop until it is not running.
Expected: `"result":"Succeeded"`.

- [ ] **Step 2: Check sizes and the browser**

Run: `Get-ChildItem -Recurse WebBuild -File | Sort-Object Length -Descending | Select-Object -First 3 Name, Length`.
Expected: the largest file under 100 MB (it was 50.3 MB before this project).

Run: `python -m http.server 8765 -d WebBuild` in the background, then `python Builds/agent/web_check.py http://localhost:8765/ Builds/agent/web_check.png`, then stop the server.
Expected: `errors: 0` and the title screen in the screenshot.

- [ ] **Step 3: Publish and restore side effects**

Run: `Copy-Item -Recurse -Force WebBuild/Build/* docs/Build/`. Restore the side-effect files by name (Global Constraints), remove `.vsconfig` and `NY-Life.slnx`, run `Builds/agent/reimport_urp.cs`.

- [ ] **Step 4: Update `HANDOFF.md`**

Add item 8 under "What has been built so far":

```markdown
8. **Realistic player and a corgi** (spec `2026-12-05-player-and-corgi-design.md`):
   - The player is Microsoft Rocketbox Business_Male_01 (MIT) as a Humanoid, with a black tie (recoloured by
     `Tools/Characters/fetch_assets.py`). Clips: Rocketbox idle, walk, run and clap; Quaternius Universal Animation
     Library jump start, loop and land (CC0). `RocketboxRig` measures the walk and run strides so the blend tree
     matches 1.5 and 5.2 m/s, and finds the jump's take-off.
   - The party guests are Rocketbox Business_Male_02/03/05 and Business_Female_01/02/03.
   - The corgi is the "Welsh Corgi Pembroke" scan by ofekyovel (CC-BY-4.0, credited in `CREDITS.md`), simplified,
     rigged and animated by `Tools/Corgi/build_corgi.py` in Blender 5.3 (Idle, Walk, Trot, Run, SitDown, SitIdle,
     StandUp). `CorgiCompanion` on the player spawns it; `Corgi` follows `CorgiBrain` (slot 1.1 m behind and 0.55 m
     left, sits after 1 s still, snaps back beyond 12 m or 2.5 m of height, rides elevators sitting).
   - To refetch the third-party files: `python Tools/Characters/fetch_assets.py` (the corgi scan must be downloaded
     by hand from Sketchfab into `Builds/agent/corgi/`, then run the Blender script).
   - Web build published (largest file N MB).
```

Replace `N` with the measured size and remove the "A more realistic player character with a pet corgi" entry from "Planned next projects".

- [ ] **Step 5: Commit and push**

```powershell
git add HANDOFF.md docs/Build
git -c user.name="Anonymous" -c user.email="anonymous@example.com" commit -m "Publish web build: Rocketbox player, guests and corgi"
```

Push with the approval card: `git push origin luxury-phase-3:main` (`request_smart_mode_approval: true`).
