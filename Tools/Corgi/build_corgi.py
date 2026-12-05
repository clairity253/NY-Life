"""""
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
    "Walk": (1.2, 0.35, 0.55, 0.035, (0.25, 0.75, 0.0, 0.5)),
    "Trot": (2.5, 0.27, 0.38, 0.05, (0.0, 0.5, 0.5, 0.0)),
    "Run": (5.2, 0.23, 0.22, 0.06, (0.45, 0.55, 0.0, 0.1)),
}


def activate(obj):
    bpy.context.view_layer.update()
    for o in bpy.data.objects:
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
    # The scan splits vertices along every UV seam; welded, the skin bends as one piece.
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.0005)
    bpy.ops.object.mode_set(mode="OBJECT")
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
    activate(mesh)
    bpy.ops.object.mode_set(mode="WEIGHT_PAINT")
    bpy.ops.object.vertex_group_smooth(group_select_mode="ALL", factor=0.5, repeat=8)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    bpy.ops.object.mode_set(mode="OBJECT")


def auto_skin(mesh, arm, body):
    """Blender's bone-heat weights; falls back to distance weights if heat fails on the scan."""
    activate(mesh)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    groups = {g.index for g in mesh.vertex_groups}
    unweighted = sum(1 for v in mesh.data.vertices if not any(g.group in groups and g.weight > 0 for g in v.groups))
    if unweighted <= 0.01 * len(mesh.data.vertices):
        return "heat"
    for mod in [m for m in mesh.modifiers if m.type == "ARMATURE"]:
        mesh.modifiers.remove(mod)
    mesh.vertex_groups.clear()
    mesh.parent = None
    skin(mesh, arm, body)
    return f"distance ({unweighted} unweighted by heat)"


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
    cam.location = (2.0, 0.0, 0.3)
    cam.rotation_euler = (math.radians(90), 0.0, math.radians(90))  # looks along -X at the dog's left side
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 1.0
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
    weights = auto_skin(mesh, arm, body)
    animate(arm, body)
    export(arm, mesh)
    previews(arm)
    print(f"CORGI tris={tris} weights={weights} shoulder={body.shoulder_z:.3f} hip={body.hip_z:.3f} paws={[tuple(round(c, 3) for c in body.paw[l]) for l in LEGS]}")


main()
