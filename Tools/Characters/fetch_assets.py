"""
Downloads the third-party character files into Assets/ThirdParty and converts them for Unity.

    python Tools/Characters/fetch_assets.py

Rocketbox (MIT): seven Business avatars and twenty-four clips. Textures become JPEG (colour) and PNG (normal, opacity),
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
    "all_animations_max_motextr_static": [
        "m_idle_neutral_01", "m_claphands_01", "f_idle_neutral_01", "f_claphands_01",
        "m_idle_neutral_02", "m_gestic_talk_neutral_01", "m_gestic_talk_neutral_02", "m_gestic_listen_neutral_01",
        "m_gestic_listen_neutral_02", "m_cell_phone_textmessage", "m_idle_look_around_01", "m_drink_idle",
        "f_idle_neutral_02", "f_gestic_talk_neutral_01", "f_gestic_talk_neutral_02", "f_gestic_listen_neutral_01",
        "f_gestic_listen_neutral_02", "f_cell_phone_textmessage", "f_idle_look_around_01", "f_drink_idle", "f_hold_bag_idle_01",
    ],
    "all_animations_max_motextr_xy": ["m_walk_neutral_01", "m_run_neutral_01", "f_walk_neutral_01"],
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
    src = next((p for p in paths if p.startswith(f"Assets/Avatars/Professions/{avatar}/Textures/") and p.endswith(f"_{part}.tga")), None)
    if src is None:  # short-haired avatars have no opacity map
        print(f"  no {part}")
        return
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
