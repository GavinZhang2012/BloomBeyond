"""
Bloom Beyond: HERO PROPS kit (Kit_Props), the things a player walks up to and looks at on the explore planets:
treasure chests (base + a separate lid that swings open), lore tablets, rune monoliths, the cracked boulders,
hero trees for each chapter 1 world, and hand-placed island rocks.

Every piece is one object KIT_Props_<Role>_<Name>, pivot at its base centre (z 0 = ground), front facing +Y
(Unity +Z). The chest lid's pivot is its hinge. Materials PROP_* map to project materials in Unity (EnvironmentKit.For).

Run inside Blender:  exec(open(r"<repo>/Blender/env/props_build.py").read(), {"REPO": r"<repo>"})
Export:              exec(open(r"<repo>/Blender/env/props_export.py").read(), {"REPO": r"<repo>"})
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, noise

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
R = random.Random(9191)
exec(open(REPO + r"\Blender\env\env_lib.py", encoding="utf-8").read(), globals())

SCENE = "BB_Props"
scn = bpy.data.scenes.get(SCENE) or bpy.data.scenes.new(SCENE)
COL = bpy.data.collections.get("Kit_Props") or bpy.data.collections.new("Kit_Props")
if COL.name not in scn.collection.children:
    scn.collection.children.link(COL)
for o in list(COL.objects):
    d = o.data
    bpy.data.objects.remove(o, do_unlink=True)
    if d is not None and d.users == 0 and isinstance(d, bpy.types.Mesh):
        bpy.data.meshes.remove(d)

M = {
    "Wood": mat("PROP_Wood", (0.50, 0.31, 0.17), 0.8), "WoodDark": mat("PROP_WoodDark", (0.30, 0.18, 0.10), 0.85),
    "Iron": mat("PROP_Iron", (0.20, 0.21, 0.24), 0.45), "Gold": mat("PROP_Gold", (1.0, 0.78, 0.32), 0.3),
    "Stone": mat("PROP_Stone", (0.52, 0.50, 0.47), 0.85), "StoneDark": mat("PROP_StoneDark", (0.33, 0.32, 0.31), 0.9),
    "Moss": mat("PROP_Moss", (0.30, 0.52, 0.28), 0.9), "Glyph": mat("PROP_Glyph", (1.0, 0.85, 0.5), 0.4, (1.0, 0.8, 0.45), 2.5),
    "Bark": mat("PROP_Bark", (0.33, 0.25, 0.20), 0.9), "Leaf": mat("PROP_MangroveLeaf", (0.14, 0.36, 0.30), 0.85),
    "LeafLight": mat("PROP_MangroveLeafLight", (0.24, 0.50, 0.36), 0.85),
    "MossGlow": mat("PROP_MossGlow", (0.4, 1.0, 0.8), 0.4, (0.4, 1.0, 0.8), 2.2),
    "Blossom": mat("PROP_Blossom", (0.98, 0.62, 0.78), 0.7), "BlossomLight": mat("PROP_BlossomLight", (1.0, 0.82, 0.90), 0.7),
    "BlossomBark": mat("PROP_BlossomBark", (0.45, 0.30, 0.22), 0.85),
    "Charred": mat("PROP_Charred", (0.10, 0.08, 0.08), 0.8), "Ember": mat("PROP_Ember", (1.0, 0.45, 0.1), 0.4, (1.0, 0.42, 0.08), 4.0),
    "Basalt": mat("PROP_Basalt", (0.22, 0.17, 0.16), 0.85), "Ash": mat("PROP_Ash", (0.55, 0.44, 0.38), 0.9),
    "Marble": mat("PROP_Marble", (0.86, 0.85, 0.92), 0.5), "Grass": mat("PROP_Grass", (0.45, 0.75, 0.45), 0.9),
    "Crystal": mat("PROP_Crystal", (0.55, 0.42, 0.9), 0.15, (0.35, 0.2, 0.7), 1.2),
}
KEYS = list(M.keys())
placed = [0]


class Piece:
    def __init__(self, role, name, center=(0, 0, 0)):
        self.b = Builder(f"KIT_Props_{role}_{name}", COL, center, KEYS)

    def __enter__(self):
        return self.b

    def __exit__(self, *exc):
        if exc[0] is not None:
            return False
        o = self.b.done()
        me = o.data
        used = sorted({p.material_index for p in me.polygons})
        remap = {old: new for new, old in enumerate(used)}
        mats = [me.materials[i] for i in used]
        idx = [remap[p.material_index] for p in me.polygons]
        me.materials.clear()
        for m_ in mats:
            me.materials.append(m_)
        me.polygons.foreach_set("material_index", idx)
        if not o.name.endswith("Lid"):   # sit exactly on the ground (pivot = base centre)
            zmin = min(v.co.z for v in me.vertices)
            for v in me.vertices:
                v.co.z -= zmin
        me.update()
        n = placed[0]
        placed[0] += 1
        o["origin"] = tuple(o.location)
        o.location = Vector(o.location) + Vector((n % 8 * 6.0, n // 8 * 8.0, 0))
        return False


def prism(b, profile, y0, y1, key, axis="Y"):
    """Extrude a 2D profile [(u, v)] between y0 and y1. axis Y: profile in XZ. axis X: profile in YZ."""
    def P(u, v, t):
        return (Vector((u, t, v)) if axis == "Y" else Vector((t, u, v))) - b.center
    a = [b.bm.verts.new(P(u, v, y0)) for u, v in profile]
    c = [b.bm.verts.new(P(u, v, y1)) for u, v in profile]
    n = len(profile)
    fs = []
    for i in range(n):
        j = (i + 1) % n
        fs.append(b.bm.faces.new((a[i], a[j], c[j], c[i])))
    fs.append(b.bm.faces.new(list(reversed(a))))
    fs.append(b.bm.faces.new(c))
    b.tag(a + c, key)
    return a + c


def fix_normals(b):
    bmesh.ops.recalc_face_normals(b.bm, faces=b.bm.faces)


def chip(verts, amt):
    for v in verts:
        v.co += Vector((R.uniform(-amt, amt), R.uniform(-amt, amt), R.uniform(-amt, amt)))


# ============================================================================ CHEST
W, D, H = 1.1, 0.75, 0.6          # the base (matches the 1.2 x 0.9 x 0.85 collider in TreasureChest)
with Piece("Hero", "ChestBase") as b:
    # Planks: 3 courses on each long side, 2 on the ends, a floor and a dark inside.
    box(b, (0, 0, 0.32), (W - 0.06, D - 0.06, 0.56), key="WoodDark")
    for k in range(3):
        z = 0.1 + k * 0.19
        for s in (-1, 1):
            box(b, (R.uniform(-0.01, 0.01), s * (D / 2 - 0.015), z + 0.07), (W - 0.08, 0.035, 0.175), key="Wood", chip=0.004)
            box(b, (s * (W / 2 - 0.015), 0, z + 0.07), (0.035, D - 0.1, 0.175), key="Wood", chip=0.004)
    # Iron corner posts, top and bottom rims, two straps.
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(b, (sx * (W / 2 - 0.02), sy * (D / 2 - 0.02), 0.31), (0.07, 0.07, 0.62), key="Iron")
            box(b, (sx * (W / 2 - 0.04), sy * (D / 2 - 0.04), 0.03), (0.12, 0.12, 0.06), key="Iron")   # feet
    for z in (0.05, 0.585):
        for s in (-1, 1):
            box(b, (0, s * (D / 2 + 0.003), z), (W, 0.03, 0.05), key="Iron")
            box(b, (s * (W / 2 + 0.003), 0, z), (0.03, D, 0.05), key="Iron")
    for x in (-0.3, 0.3):
        for s in (-1, 1):
            box(b, (x, s * (D / 2 + 0.008), 0.31), (0.07, 0.02, 0.58), key="Iron")
        for zz in (0.18, 0.44):   # rivets
            box(b, (x, D / 2 + 0.022, zz), (0.03, 0.02, 0.03), key="Gold")
    # Gold lock plate with a keyhole, and handles on the ends.
    box(b, (0, D / 2 + 0.02, 0.5), (0.2, 0.025, 0.2), key="Gold")
    box(b, (0, D / 2 + 0.035, 0.49), (0.035, 0.01, 0.07), key="Iron")
    for s in (-1, 1):
        ring_tube(b, [(s * (W / 2 + 0.03), -0.12, 0.36), (s * (W / 2 + 0.09), -0.08, 0.3), (s * (W / 2 + 0.09), 0.08, 0.3), (s * (W / 2 + 0.03), 0.12, 0.36)],
                  [0.018] * 4, 6, "Iron")
    fix_normals(b)

with Piece("Hero", "ChestLid", center=(0, -D / 2, H)) as b:
    # A rounded lid: an arc profile across the depth, extruded along the width. Hinge = object origin.
    segs = 10
    # Profile in (y, z), back (-D/2) over the top to the front (+D/2); extruded along X.
    prof = [(-math.cos(math.pi * i / segs) * D / 2, H + math.sin(math.pi * i / segs) * 0.26) for i in range(segs + 1)]
    prism(b, prof, -W / 2 + 0.01, W / 2 - 0.01, "Wood", axis="X")
    # Bottom lip (flat underside so it closes cleanly).
    box(b, (0, 0, H + 0.02), (W - 0.02, D - 0.02, 0.04), key="WoodDark")
    # Iron bands over the arc, a gold hasp at the front, end caps.
    for x in (-0.3, 0.3, -W / 2 + 0.03, W / 2 - 0.03):
        pts = [(x, math.cos(math.pi * i / 8) * (D / 2 + 0.01) * -1, H + math.sin(math.pi * i / 8) * 0.275) for i in range(9)]
        ring_tube(b, pts, [0.028] * 9, 4, "Iron")
    box(b, (0, D / 2 + 0.02, H + 0.02), (0.14, 0.025, 0.14), key="Gold")
    fix_normals(b)

# ============================================================================ STONES
with Piece("Hero", "LoreTablet") as b:
    # A stele: rough plinth, a slab with a round top, a raised border and glowing carved lines on the front.
    rock(b, (0, 0, 0.12), (0.85, 0.42, 0.22), sub=2, amp=0.18, key="StoneDark", moss=True)
    prof = [(-0.6, 0.15), (0.6, 0.15), (0.6, 1.0)] + [(math.cos(a) * 0.6, 1.0 + math.sin(a) * 0.42) for a in [math.pi * i / 10 for i in range(1, 10)]] + [(-0.6, 1.0)]
    v = prism(b, prof, -0.13, 0.13, "Stone")
    chip(v, 0.012)
    # Border frame on the front face (y +0.13).
    for (x, z, sx, sz) in ((0, 0.24, 1.08, 0.06), (-0.51, 0.66, 0.06, 0.88), (0.51, 0.66, 0.06, 0.88)):
        box(b, (x, 0.145, z), (sx, 0.04, sz), key="StoneDark", chip=0.004)
    # Carved glyph lines (glow) and a sun disc in the arch.
    for k in range(5):
        y = 0.38 + k * 0.12
        w = R.uniform(0.5, 0.8)
        box(b, (R.uniform(-0.04, 0.04), 0.135, y), (w, 0.012, 0.025), key="Glyph")
    v = drum(b, (0, 0.135, 1.13), 0.13, 0.012, 12, 0, "Glyph")
    for vv in v:
        vv.co = Vector((vv.co.x, 0.135 + (vv.co.z - 1.13), 1.13 + (vv.co.y - 0.135)))
    # Moss creeping over the top and one corner.
    for p in ((0.35, 0.0, 1.32), (-0.45, 0.05, 1.1), (0.55, 0.08, 0.3)):
        blob = bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=Matrix.Translation(Vector(p) - b.center) @ Matrix.Diagonal((0.16, 0.12, 0.08, 1)))["verts"]
        lumpy(blob, 0.3, 4.0, R.random() * 30)
        b.tag(blob, "Moss")
    fix_normals(b)

with Piece("Hero", "RuneMonolith") as b:
    # 0.8 x 1.7 x 0.5: a tapered standing stone with a cap and a socket on the front for the rune glow.
    rock(b, (0, 0, 0.1), (0.62, 0.45, 0.18), sub=2, amp=0.2, key="StoneDark", moss=True)
    prof = [(-0.4, 0.1), (0.4, 0.1), (0.34, 1.62), (0.1, 1.72), (-0.3, 1.66), (-0.36, 1.2)]
    v = prism(b, prof, -0.24, 0.24, "Stone")
    chip(v, 0.025)
    box(b, (0, 0, 1.74), (0.92, 0.6, 0.14), rot_z=0.05, key="StoneDark", chip=0.02)
    v = drum(b, (0, 0.245, 1.05), 0.26, 0.03, 10, 0, "StoneDark")
    for vv in v:
        vv.co = Vector((vv.co.x, 0.245 + (vv.co.z - 1.05), 1.05 + (vv.co.y - 0.245)))
    for z in (0.45, 1.5):
        box(b, (0, 0.24, z), (0.5, 0.02, 0.03), key="Glyph")
    blob = bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=Matrix.Translation(Vector((0.2, -0.1, 1.8)) - b.center) @ Matrix.Diagonal((0.3, 0.25, 0.08, 1)))["verts"]
    lumpy(blob, 0.3, 3.0, 4.0)
    b.tag(blob, "Moss")
    fix_normals(b)

with Piece("Hero", "CrackedBoulder") as b:
    # Diameter 1, height ~0.92 (scaled by the builder to the boulder's size). Glowing cracks run over it.
    rock(b, (0, 0, 0.46), (0.5, 0.48, 0.47), sub=3, amp=0.22, key="Basalt", moss=False)
    for f in b.bm.faces:
        f.normal_update()
        if f.normal.z > 0.75:
            f.material_index = b.idx("Ash")
    for i in range(6):
        a = i * math.tau / 6 + R.uniform(-0.2, 0.2)
        pts = []
        for k in range(6):
            t = k / 5
            ang = 0.25 + t * 1.15
            r = 0.5 * 1.02
            pts.append((math.cos(a + t * R.uniform(-0.3, 0.3)) * math.sin(ang) * r, math.sin(a) * math.sin(ang) * r, 0.46 + math.cos(ang) * r * 0.95))
        ring_tube(b, pts, [0.03, 0.035, 0.03, 0.025, 0.02, 0.012], 4, "Ember")
    fix_normals(b)

for i, (sz, key, top) in enumerate([((0.9, 0.75, 0.6), "StoneDark", "Moss"), ((0.6, 0.5, 0.75), "StoneDark", "Moss"), ((1.2, 0.9, 0.5), "StoneDark", "Moss")]):
    with Piece("Rock", f"Mossy{i}") as b:
        rock(b, (0, 0, sz[2] * 0.5), sz, sub=3, amp=0.3, key=key, moss=True)
        if i == 2:
            rock(b, (0.7, 0.3, 0.25), (0.4, 0.35, 0.3), sub=2, amp=0.3, key=key, moss=True)
        fix_normals(b)
for i, sz in enumerate([(0.8, 0.7, 0.9), (1.1, 0.8, 0.55)]):
    with Piece("Rock", f"Basalt{i}") as b:
        hex_columns(b, (0, 0, 0), 5 + i * 2, sz[2] * 1.6, r=0.22, spread=sz[0] * 0.9, key="Basalt", top_key="Ash") if i == 0 else rock(b, (0, 0, sz[2] * 0.5), sz, sub=3, amp=0.3, key="Basalt", moss=False)
        if i == 1:
            for f in b.bm.faces:
                f.normal_update()
                if f.normal.z > 0.7:
                    f.material_index = b.idx("Ash")
            rock(b, (0.75, -0.2, 0.2), (0.35, 0.3, 0.25), sub=2, amp=0.3, key="Basalt", moss=False)
        fix_normals(b)
for i, sz in enumerate([(0.8, 0.6, 0.6), (0.5, 0.45, 0.8)]):
    with Piece("Rock", f"Marble{i}") as b:
        rock(b, (0, 0, sz[2] * 0.5), sz, sub=3, amp=0.22, key="Marble", moss=False)
        for f in b.bm.faces:
            f.normal_update()
            if f.normal.z > 0.8:
                f.material_index = b.idx("Grass")
        fix_normals(b)


# ============================================================================ TREES
def branch(b, a, c, r0, r1, key, segs=7, bend=0.15):
    a, c = Vector(a), Vector(c)
    mid = (a + c) / 2 + Vector((R.uniform(-1, 1), R.uniform(-1, 1), 0.3)) * bend * (c - a).length
    pts = [a, a.lerp(mid, 0.5), mid, mid.lerp(c, 0.5), c]
    ring_tube(b, pts, [r0, r0 * 0.85 + r1 * 0.15, (r0 + r1) / 2, r0 * 0.15 + r1 * 0.85, r1], segs, key)
    return pts


def canopy_blob(b, p, s, key, sub=2, amp=0.22):
    m = Matrix.Translation(Vector(p) - b.center) @ Matrix.Diagonal((s[0], s[1], s[2], 1.0))
    v = bmesh.ops.create_icosphere(b.bm, subdivisions=sub, radius=1.0, matrix=m)["verts"]
    lumpy(v, amp, 1.2 / max(s), R.random() * 60)
    b.tag(v, key)
    return v


with Piece("Tree", "Mangrove") as b:
    # Marsh: a trunk standing on arching prop roots, three limbs, a layered canopy, glowing moss hanging down.
    top = Vector((0.1, 0.0, 2.2))
    for i in range(6):
        a = i * math.tau / 6 + R.uniform(-0.25, 0.25)
        foot = Vector((math.cos(a) * 1.25, math.sin(a) * 1.25, -0.1))
        knee = Vector((math.cos(a) * 0.9, math.sin(a) * 0.9, 0.9))
        ring_tube(b, [foot, foot.lerp(knee, 0.5) + Vector((0, 0, 0.15)), knee, Vector((math.cos(a) * 0.25, math.sin(a) * 0.25, 1.4))],
                  [0.07, 0.08, 0.09, 0.12], 6, "Bark")
    branch(b, (0, 0, 1.2), top, 0.3, 0.24, "Bark", segs=9, bend=0.08)
    tips = []
    for i, (dx, dy, dz) in enumerate(((1.4, 0.4, 1.4), (-1.3, 0.6, 1.6), (0.2, -1.4, 1.5), (0.1, 0.9, 2.0))):
        tip = top + Vector((dx, dy, dz))
        branch(b, top, tip, 0.17, 0.07, "Bark", bend=0.2)
        tips.append(tip)
    for t in tips:
        canopy_blob(b, t + Vector((0, 0, 0.25)), (1.3, 1.15, 0.7), "Leaf")
        canopy_blob(b, t + Vector((R.uniform(-0.4, 0.4), R.uniform(-0.4, 0.4), 0.65)), (0.85, 0.8, 0.5), "LeafLight")
    canopy_blob(b, top + Vector((0, 0.2, 2.5)), (1.4, 1.3, 0.8), "Leaf")
    # Hanging glow moss strands.
    for t in tips:
        for k in range(3):
            s = t + Vector((R.uniform(-0.7, 0.7), R.uniform(-0.7, 0.7), -0.2))
            ln = R.uniform(0.6, 1.3)
            ring_tube(b, [s, s + Vector((0.03, 0.02, -ln * 0.5)), s + Vector((0, 0.05, -ln))], [0.03, 0.025, 0.012], 4, "MossGlow")
    fix_normals(b)

with Piece("Tree", "Blossom") as b:
    # Sky: an S-curved trunk splitting into three limbs, a cloud of pink blossom clusters in two tones,
    # a few fallen petals around the root flare.
    base = Vector((0, 0, 0))
    for i in range(4):
        a = i * math.tau / 4 + 0.4
        ring_tube(b, [Vector((math.cos(a) * 0.55, math.sin(a) * 0.55, -0.05)), Vector((math.cos(a) * 0.25, math.sin(a) * 0.25, 0.25)), Vector((0, 0, 0.6))],
                  [0.07, 0.12, 0.18], 6, "BlossomBark")
    pts = branch(b, (0, 0, 0.0), (0.35, 0.1, 2.0), 0.24, 0.17, "BlossomBark", segs=9, bend=0.12)
    fork = Vector((0.35, 0.1, 2.0))
    limbs = [fork + Vector(v) for v in ((1.3, 0.3, 1.0), (-1.1, 0.5, 1.2), (0.1, -1.1, 1.1), (0.2, 0.6, 1.6))]
    for t in limbs:
        branch(b, fork, t, 0.14, 0.05, "BlossomBark", bend=0.25)
    for t in limbs:
        for k in range(3):
            p = t + Vector((R.uniform(-0.6, 0.6), R.uniform(-0.6, 0.6), R.uniform(0.0, 0.6)))
            s = R.uniform(0.55, 0.9)
            canopy_blob(b, p, (s, s * 0.95, s * 0.75), "Blossom" if k != 1 else "BlossomLight", amp=0.25)
    canopy_blob(b, fork + Vector((0.1, 0.1, 2.0)), (1.1, 1.0, 0.75), "BlossomLight")
    for k in range(14):   # fallen petals
        a = R.uniform(0, math.tau); r = R.uniform(0.6, 1.8)
        box(b, (math.cos(a) * r, math.sin(a) * r, 0.01), (0.09, 0.06, 0.01), rot_z=R.uniform(0, 3), key="Blossom")
    fix_normals(b)

with Piece("Tree", "Charred") as b:
    # Cinder: a dead, twisted black tree with ember cracks glowing in the bark.
    for i in range(3):
        a = i * math.tau / 3 + 0.3
        ring_tube(b, [Vector((math.cos(a) * 0.6, math.sin(a) * 0.6, -0.05)), Vector((math.cos(a) * 0.25, math.sin(a) * 0.25, 0.3)), Vector((0, 0, 0.7))],
                  [0.06, 0.12, 0.2], 6, "Charred")
    trunk = branch(b, (0, 0, 0), (-0.2, 0.15, 2.4), 0.26, 0.12, "Charred", segs=8, bend=0.15)
    fork = Vector((-0.2, 0.15, 2.4))
    for d in ((1.2, 0.2, 1.1), (-1.0, -0.3, 0.9), (0.1, 1.0, 1.3), (0.3, -0.8, 0.6)):
        tip = fork + Vector(d)
        branch(b, fork, tip, 0.1, 0.02, "Charred", segs=5, bend=0.3)
        twig = tip + Vector((d[0] * 0.3, d[1] * 0.3 + 0.2, 0.4))
        branch(b, tip, twig, 0.03, 0.008, "Charred", segs=4, bend=0.2)
    for k in range(5):
        z = 0.4 + k * 0.4
        p = trunk[0].lerp(trunk[-1], z / 2.4)
        a = R.uniform(0, math.tau)
        box(b, (p.x + math.cos(a) * 0.17, p.y + math.sin(a) * 0.17, z), (0.03, 0.03, 0.3), rot_z=a, key="Ember")
    rock(b, (0.5, -0.4, 0.12), (0.3, 0.25, 0.2), sub=2, amp=0.3, key="Basalt", moss=False)
    fix_normals(b)

print("Kit_Props pieces:", len(COL.objects))
for o in COL.objects:
    print(f"  {o.name}: {len(o.data.polygons)} faces, size {tuple(round(x, 2) for x in o.dimensions)}")
