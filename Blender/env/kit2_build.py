"""
Bloom Beyond: CHAPTER 2 biome prop kits (the Verdant Reach). Same rules as kit_build.py (read its header), in
separate collections so the chapter 1 kits are never rebuilt or touched:

    Kit_Reef   Coralume       night reef: pink / teal / orange coral, anemones, giant clams, kelp, shells, pearls
    Kit_Frost  Frostveil      snowfields: frosted pines, ice spikes, snow drifts, moth lanterns, aurora stones
    Kit_Clock  Clockwood      autumn clock-forest: red / gold trees, brass gears, cuckoo houses, clock towers
    Kit_Crown  Withered Crown inside a dying world-tree: roots, bark, thorns, bracket fungus, dead leaves, sap

Every piece is one object KIT_<Biome>_<Role>_<Name>, pivot at its base centre (z 0 = ground; Hang hangs down).
Roles: Lip Frame Low MgL MgM MgS Float Bg Hang Wall (see kit_build.py).
Materials REEF_* / FRO_* / CLK_* / CRN_* map to project materials in Unity (EnvironmentKit.For).

Run inside Blender:  exec(open(r"<repo>/Blender/env/kit2_build.py").read(), {"REPO": r"<repo>"})
Then export:         exec(open(r"<repo>/Blender/env/kit2_export.py").read(), {"REPO": r"<repo>"})
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, noise

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
R = random.Random(7272)
exec(open(REPO + r"\Blender\env\env_lib.py", encoding="utf-8").read(), globals())

BIOMES = ("Reef", "Frost", "Clock", "Crown")
SCENE = "BB_Kits2"
scn = bpy.data.scenes.get(SCENE) or bpy.data.scenes.new(SCENE)
KCOL = {}
for biome in BIOMES:
    name = f"Kit_{biome}"
    c = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if c.name not in scn.collection.children:
        scn.collection.children.link(c)
    for o in list(c.objects):
        d = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        if d is not None and d.users == 0 and isinstance(d, bpy.types.Mesh):
            bpy.data.meshes.remove(d)
    KCOL[biome] = c

MATS = {
    "Reef": {
        "Rock": mat("REEF_Rock", (0.26, 0.22, 0.32)), "Moss": mat("REEF_Sand", (0.86, 0.78, 0.60), 0.95),
        "Stone": mat("REEF_Shell", (0.93, 0.86, 0.78), 0.5), "Stalk": mat("REEF_Stalk", (0.88, 0.76, 0.80), 0.6),
        "Gill": mat("REEF_Gill", (0.35, 0.18, 0.30), 0.7),
        "CoralPink": mat("REEF_CoralPink", (1.0, 0.42, 0.55), 0.6), "CoralTeal": mat("REEF_CoralTeal", (0.18, 0.72, 0.70), 0.6),
        "CoralOrange": mat("REEF_CoralOrange", (1.0, 0.58, 0.28), 0.6), "Reed": mat("REEF_Kelp", (0.16, 0.42, 0.28), 0.8),
        "Foliage": mat("REEF_Kelp", (0.16, 0.42, 0.28), 0.8), "Wood": mat("REEF_Driftwood", (0.58, 0.48, 0.38), 0.9),
        "CapCyan": mat("REEF_AnemoneGlow", (0.3, 1.0, 0.9), 0.4, (0.3, 1.0, 0.9), 3.0),
        "CapPink": mat("REEF_PinkGlow", (1.0, 0.45, 0.8), 0.4, (1.0, 0.45, 0.8), 2.6),
        "Rune": mat("REEF_PearlGlow", (0.85, 1.0, 1.0), 0.3, (0.85, 1.0, 1.0), 3.0),
        "Lamp": mat("REEF_LampGlow", (1.0, 0.8, 0.5), 0.4, (1.0, 0.8, 0.5), 3.0),
        "Silhouette": mat("REEF_FarReef", (0.10, 0.18, 0.26), 0.9),
        "Crab": mat("REEF_CrabRed", (0.92, 0.32, 0.25), 0.55), "Claw": mat("REEF_Claw", (0.98, 0.45, 0.32), 0.5),
        "Hat": mat("REEF_Hat", (0.12, 0.10, 0.14), 0.7), "Gold": mat("REEF_Gold", (1.0, 0.8, 0.35), 0.3),
        "EyeWhite": mat("REEF_EyeWhite", (0.95, 0.95, 0.92), 0.5), "Pupil": mat("REEF_Pupil", (0.02, 0.02, 0.03), 0.2),
    },
    "Frost": {
        "Rock": mat("FRO_Rock", (0.36, 0.40, 0.50)), "Moss": mat("FRO_Snow", (0.93, 0.95, 1.0), 0.9),
        "Stone": mat("FRO_IceStone", (0.70, 0.78, 0.88), 0.6), "Crystal": mat("FRO_Ice", (0.55, 0.80, 0.95), 0.1, (0.2, 0.4, 0.55), 0.5),
        "CrystalBright": mat("FRO_IceGlow", (0.6, 0.9, 1.0), 0.1, (0.6, 0.9, 1.0), 2.5),
        "Rune": mat("FRO_AuroraGlow", (0.4, 1.0, 0.7), 0.4, (0.4, 1.0, 0.7), 3.0),
        "CapCyan": mat("FRO_AuroraGlow", (0.4, 1.0, 0.7), 0.4, (0.4, 1.0, 0.7), 3.0),
        "Lamp": mat("FRO_Lantern", (1.0, 0.85, 0.6), 0.4, (1.0, 0.85, 0.6), 3.0),
        "Foliage": mat("FRO_Pine", (0.12, 0.30, 0.32), 0.9), "Wood": mat("FRO_Bark", (0.30, 0.24, 0.22), 0.9),
        "Silhouette": mat("FRO_FarPeak", (0.55, 0.62, 0.80), 0.9),
        "Cloth": mat("FRO_MothSilk", (0.66, 0.58, 0.86), 0.85), "Trim": mat("FRO_SilkTrim", (0.92, 0.84, 0.62), 0.7),
        "Fur": mat("FRO_WolfFur", (0.82, 0.88, 0.95), 0.8), "FurDark": mat("FRO_WolfFurDark", (0.42, 0.5, 0.66), 0.8),
        "Nose": mat("FRO_WolfNose", (0.08, 0.08, 0.12), 0.4),
    },
    "Clock": {
        "Rock": mat("CLK_Rock", (0.45, 0.38, 0.32)), "Moss": mat("CLK_LeafLitter", (0.82, 0.46, 0.18), 0.95),
        "Stone": mat("CLK_Stone", (0.62, 0.56, 0.48), 0.8), "Brass": mat("CLK_Brass", (0.85, 0.65, 0.30), 0.35),
        "Copper": mat("CLK_Copper", (0.70, 0.38, 0.22), 0.4), "Wood": mat("CLK_Wood", (0.42, 0.28, 0.18), 0.9),
        "Foliage": mat("CLK_AutumnRed", (0.85, 0.30, 0.14), 0.9), "Leaf2": mat("CLK_AutumnGold", (0.95, 0.70, 0.24), 0.9),
        "Roof": mat("CLK_Roof", (0.55, 0.20, 0.15), 0.8), "Plaster": mat("CLK_Plaster", (0.92, 0.86, 0.72), 0.9),
        "Rune": mat("CLK_TickGlow", (1.0, 0.75, 0.35), 0.4, (1.0, 0.72, 0.3), 3.5),
        "CapCyan": mat("CLK_TickGlow", (1.0, 0.75, 0.35), 0.4, (1.0, 0.72, 0.3), 3.5),
        "Lamp": mat("CLK_Lamp", (1.0, 0.85, 0.55), 0.4, (1.0, 0.82, 0.5), 3.0),
        "Silhouette": mat("CLK_FarHills", (0.36, 0.26, 0.22), 0.9),
        "Steel": mat("CLK_Steel", (0.72, 0.74, 0.80), 0.25), "Ink": mat("CLK_Ink", (0.12, 0.08, 0.06), 0.6),
    },
    "Crown": {
        "Rock": mat("CRN_Bark", (0.32, 0.24, 0.18)), "Moss": mat("CRN_Moss", (0.32, 0.48, 0.25), 0.9),
        "Stone": mat("CRN_Heartwood", (0.50, 0.36, 0.24), 0.8), "Thorn": mat("CRN_Thorn", (0.18, 0.12, 0.12), 0.7),
        "Leaf": mat("CRN_DeadLeaf", (0.62, 0.45, 0.20), 0.9), "Stalk": mat("CRN_FungusStalk", (0.80, 0.74, 0.64), 0.8),
        "Gill": mat("CRN_Gill", (0.30, 0.25, 0.20), 0.8),
        "Rune": mat("CRN_SapGlow", (0.6, 1.0, 0.3), 0.4, (0.6, 1.0, 0.3), 3.5),
        "CapCyan": mat("CRN_SapGlow", (0.6, 1.0, 0.3), 0.4, (0.6, 1.0, 0.3), 3.5),
        "CapPink": mat("CRN_BriarGlow", (1.0, 0.4, 0.9), 0.4, (1.0, 0.4, 0.9), 2.6),
        "Lamp": mat("CRN_Lamp", (0.9, 1.0, 0.6), 0.4, (0.9, 1.0, 0.6), 3.0),
        "Silhouette": mat("CRN_FarRoots", (0.12, 0.09, 0.07), 0.9),
        "Robe": mat("CRN_WiltRobe", (0.30, 0.20, 0.34), 0.8), "Trim": mat("CRN_WiltTrim", (0.62, 0.52, 0.28), 0.5),
        "Socket": mat("CRN_Socket", (0.03, 0.02, 0.02), 0.9),
    },
}
ALL_KEYS = sorted({k for m in MATS.values() for k in m})
placed = {}


class Piece:
    """with Piece("Reef", "MgL", "CoralTower") as b: ... builds one kit object at the origin."""
    def __init__(self, biome, role, name):
        global M
        self.biome, self.role, self.name = biome, role, name
        M = MATS[biome]
        self.b = Builder(f"KIT_{biome}_{role}_{name}", KCOL[biome], (0, 0, 0), [k for k in ALL_KEYS if k in M])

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
        me.update()
        row = BIOMES.index(self.biome)
        n = placed.get(self.biome, 0)
        placed[self.biome] = n + 1
        o.location = (n % 12 * 14.0, row * 40.0 + (n // 12) * 16.0, 0)
        return False


def blob(b, pos, size, key, sub=2, amp=0.15, flatten=True):
    m = Matrix.Translation(Vector(pos) - b.center) @ Matrix.Diagonal((*size, 1.0))
    v = bmesh.ops.create_icosphere(b.bm, subdivisions=sub, radius=1.0, matrix=m)["verts"]
    lumpy(v, amp, 1.0 / max(size), R.random() * 50, flatten=((Vector(pos) - b.center).z - size[2] * 0.6) if flatten else None)
    b.tag(v, key)
    return v


def cone(b, pos, r1, r2, h, key, segs=8, tilt=(0.0, 0.0), down=False):
    m = (Matrix.Translation(Vector(pos) - b.center) @ Matrix.Rotation(tilt[0], 4, "X") @ Matrix.Rotation(tilt[1], 4, "Y"))
    if down:
        m = m @ Matrix.Rotation(math.pi, 4, "X")
    v = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=segs, radius1=r1, radius2=r2, depth=h, matrix=m @ Matrix.Translation((0, 0, h / 2)))["verts"]
    b.tag(v, key)
    return v


# ============================================================================ REEF
def coral_branch(b, base, h, r, key, depth=2):
    """Branching staghorn coral: a tube that splits into two or three thinner arms, blunt glowing tips."""
    base = Vector(base)
    a = R.uniform(0, 2 * math.pi)
    lean = Vector((math.cos(a), math.sin(a), 0)) * h * R.uniform(0.1, 0.3)
    top = base + lean + Vector((0, 0, h))
    mid = base.lerp(top, 0.5) + Vector((R.uniform(-0.1, 0.1), R.uniform(-0.1, 0.1), 0)) * h
    ring_tube(b, [base, mid, top], [r, r * 0.8, r * 0.6], 6, key)
    bulb(b, top, r * 0.7, key)
    if depth > 0:
        for k in range(R.randint(2, 3)):
            t = R.uniform(0.45, 0.8)   # a point ON the bent tube (base -> mid -> top), so arms never float free
            at = base.lerp(mid, t * 2) if t < 0.5 else mid.lerp(top, (t - 0.5) * 2)
            coral_branch(b, at, h * R.uniform(0.45, 0.65), r * 0.65, key, depth - 1)


def brain_coral(b, pos, r, key):
    v = blob(b, pos, (r, r * 0.9, r * 0.7), key, sub=3, amp=0.12)
    for q in v:   # ridged grooves
        q.co += (q.co - (Vector(pos) - b.center)).normalized() * math.sin(q.co.x * 9 + q.co.y * 7) * r * 0.04


def fan_coral(b, pos, w, h, key, facing=0.0):
    """A sea fan: a flat, lumpy, lacy disc standing on a short stalk."""
    p = Vector(pos)
    ring_tube(b, [p, p + Vector((0, 0, h * 0.3))], [w * 0.05, w * 0.04], 5, key)
    m = (Matrix.Translation(p - b.center + Vector((0, 0, h * 0.62))) @ Matrix.Rotation(facing, 4, "Z") @ Matrix.Diagonal((w * 0.5, 0.04, h * 0.42, 1.0)))
    v = bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"]
    lumpy(v, 0.18, 2.0 / w, R.random() * 30)
    b.tag(v, key)


def anemone(b, pos, r, glow="CapCyan"):
    """A squat body with a crown of tentacles, each ending in a glowing tip."""
    p = Vector(pos)
    blob(b, p + Vector((0, 0, r * 0.35)), (r * 0.6, r * 0.6, r * 0.4), "Stalk", sub=2, amp=0.08)
    for k in range(9):
        a = 2 * math.pi * k / 9 + R.uniform(-0.15, 0.15)
        d = Vector((math.cos(a), math.sin(a), 0))
        root = p + Vector((0, 0, r * 0.65)) + d * r * 0.35
        tip = root + d * r * R.uniform(0.35, 0.6) + Vector((0, 0, r * R.uniform(0.4, 0.75)))
        ring_tube(b, [root, root.lerp(tip, 0.5) + Vector((0, 0, r * 0.12)), tip], [r * 0.08, r * 0.06, r * 0.035], 5, "Stalk")
        bulb(b, tip, r * 0.07, glow)


def clam(b, pos, r, pearl=True):
    """A giant clam, half open, with a glowing pearl."""
    p = Vector(pos)
    for side, open_ in ((-1, 0.0), (1, 0.55)):
        m = (Matrix.Translation(p - b.center + Vector((0, 0, r * 0.25))) @ Matrix.Rotation(open_ * side, 4, "X")
             @ Matrix.Diagonal((r, r * 0.55, r * 0.32, 1.0)))
        v = bmesh.ops.create_uvsphere(b.bm, u_segments=14, v_segments=6, radius=1.0, matrix=m)["verts"]
        for q in v:   # scalloped ribs
            ang = math.atan2(q.co.y - (p - b.center).y, q.co.x - (p - b.center).x)
            q.co.z += math.sin(ang * 7) * r * 0.03
        b.tag(v, "Stone")
    if pearl:
        bulb(b, p + Vector((0, -r * 0.15, r * 0.4)), r * 0.2, "Rune")


def kelp(b, pos, h, count=4):
    """Tall wavy kelp ribbons (two-sided strips) with little float bulbs."""
    p0 = Vector(pos)
    for _ in range(count):
        base = p0 + Vector((R.uniform(-0.4, 0.4), R.uniform(-0.3, 0.3), 0))
        hh = h * R.uniform(0.6, 1.1)
        prev = None
        segs = 8
        ph = R.uniform(0, 6)
        for k in range(segs + 1):
            t = k / segs
            c = base + Vector((math.sin(t * 5 + ph) * 0.25 * t, 0, hh * t)) - b.center
            w = 0.16 * (1 - 0.5 * t) + 0.04
            back = Vector((0, 0.012, 0))   # the back face gets its own verts so both sides render (and survive remove_doubles)
            pair = (b.bm.verts.new(c - Vector((w, 0, 0))), b.bm.verts.new(c + Vector((w, 0, 0))),
                    b.bm.verts.new(c - Vector((w, 0, 0)) + back), b.bm.verts.new(c + Vector((w, 0, 0)) + back))
            if prev:
                f = b.bm.faces.new((prev[0], prev[1], pair[1], pair[0])); f.material_index = b.idx("Reed")
                f = b.bm.faces.new((pair[2], pair[3], prev[3], prev[2])); f.material_index = b.idx("Reed")
            prev = pair
        bulb(b, base + Vector((0, 0, hh * 0.55)), 0.06, "Reed")


def starfish(b, pos, r, key="CoralOrange"):
    p = Vector(pos)
    for k in range(5):
        a = 2 * math.pi * k / 5
        d = Vector((math.cos(a), math.sin(a), 0))
        ring_tube(b, [p + Vector((0, 0, 0.03)), p + d * r + Vector((0, 0, 0.02))], [r * 0.22, r * 0.06], 5, key)
    bulb(b, p + Vector((0, 0, 0.04)), r * 0.25, key)


def reef_rock(b, pos, size):
    rock(b, pos, size, sub=2, amp=0.3)


CORALS = ("CoralPink", "CoralTeal", "CoralOrange")

for i in range(3):
    with Piece("Reef", "Lip", f"ReefEdge{i + 1}") as b:
        stones_x = -2.0
        while stones_x < 2.0:
            w = R.uniform(0.8, 1.4)
            top = R.uniform(-0.55, -0.15)
            rock(b, (stones_x + w / 2, R.uniform(-0.25, 0.2), top - 0.45), (w * 0.58, R.uniform(0.45, 0.7), 0.55), sub=2, amp=0.3)
            if R.random() < 0.6:
                coral_branch(b, (stones_x + w / 2, -0.35, top - 0.3), R.uniform(0.25, 0.45), 0.04, R.choice(CORALS), 1)
            stones_x += w * R.uniform(0.78, 0.92)
        starfish(b, (R.uniform(-1.4, 1.4), -0.45, -0.3), 0.18)
for i, h in enumerate((3.4, 4.6, 5.8)):
    with Piece("Reef", "Frame", f"CoralSpire{i + 1}") as b:
        rock(b, (0, 0, 0.5), (1.3, 1.1, 0.9), sub=2, amp=0.3)
        coral_branch(b, (0, 0, 0.6), h * 0.55, 0.16, CORALS[i % 3], 2)
        coral_branch(b, (0.6, -0.4, 0.4), h * 0.35, 0.1, CORALS[(i + 1) % 3], 1)
        fan_coral(b, (-0.7, -0.3, 0.5), 1.3, 1.8, "CoralPink", 0.3)
        kelp(b, (0.9, 0.4, 0), h * 0.8, 3)
for i in range(3):
    with Piece("Reef", "Low", f"ReefBits{i + 1}") as b:
        rock(b, (0, 0, 0.2), (0.5, 0.45, 0.3), sub=2, amp=0.3)
        if i == 0:
            anemone(b, (0.5, -0.1, 0), 0.4, "CapCyan")
        elif i == 1:
            brain_coral(b, (0.45, 0, 0.2), 0.35, "CoralTeal")
            starfish(b, (-0.5, -0.3, 0.0), 0.16)
        else:
            clam(b, (0.5, -0.1, 0), 0.35)
        coral_branch(b, (-0.4, 0.2, 0.1), 0.5, 0.035, R.choice(CORALS), 1)
with Piece("Reef", "MgL", "CoralTower") as b:
    rock(b, (0, 0, 0.8), (2.0, 1.6, 1.4), sub=2, amp=0.3)
    coral_branch(b, (0, 0, 1.2), 4.5, 0.32, "CoralPink", 2)
    coral_branch(b, (1.2, -0.5, 0.8), 2.8, 0.2, "CoralTeal", 2)
    fan_coral(b, (-1.3, 0.2, 0.8), 2.4, 3.2, "CoralOrange", 0.5)
    anemone(b, (0.9, -1.1, 0.2), 0.6, "CapPink")
    kelp(b, (-1.6, -0.8, 0), 4.0, 4)
with Piece("Reef", "MgL", "ShellArch") as b:
    # A natural arch of reef rock crusted with coral, a sunken ship's lantern hanging from it.
    for s in (-1, 1):
        for k in range(4):
            rock(b, (s * (2.2 - k * 0.25), 0, 0.6 + k * 1.0), (0.9 - k * 0.08, 0.8, 0.7), sub=2, amp=0.3)
    for k in range(5):
        t = k / 4
        rock(b, (-1.6 + t * 3.2, 0, 4.0 + math.sin(t * math.pi) * 0.6), (0.8, 0.75, 0.55), sub=2, amp=0.3)
    for k in range(5):
        coral_branch(b, (R.uniform(-2.2, 2.2), R.uniform(-0.3, 0.3), R.uniform(0.6, 4.4)), R.uniform(0.4, 0.8), 0.05, R.choice(CORALS), 1)
    ring_tube(b, [Vector((0.3, -0.2, 3.8)), Vector((0.3, -0.2, 3.1))], [0.015, 0.015], 3, "Wood")
    stone_lantern(b, (0.3, -0.2, 2.45), 0.6)
with Piece("Reef", "MgL", "GiantClamBed") as b:
    rock(b, (0, 0, 0.3), (2.2, 1.6, 0.5), sub=2, amp=0.25)
    clam(b, (0, 0, 0.4), 1.6)
    clam(b, (1.8, 0.8, 0.2), 0.7, False)
    kelp(b, (-1.6, 0.6, 0), 3.2, 4)
    anemone(b, (-1.2, -0.9, 0.1), 0.5)
for i in range(4):
    with Piece("Reef", "MgM", f"CoralGarden{i + 1}") as b:
        rock(b, (0, 0, 0.3), (1.0, 0.8, 0.5), sub=2, amp=0.3)
        for k in range(R.randint(3, 5)):
            a = R.uniform(0, 2 * math.pi)
            pp = (math.cos(a) * 0.7, math.sin(a) * 0.5, 0.2)
            kind = R.random()
            if kind < 0.4:
                coral_branch(b, pp, R.uniform(0.8, 1.6), 0.08, R.choice(CORALS), 2)
            elif kind < 0.6:
                brain_coral(b, (pp[0], pp[1], 0.45), R.uniform(0.3, 0.5), R.choice(CORALS))
            elif kind < 0.8:
                fan_coral(b, pp, R.uniform(0.9, 1.4), R.uniform(1.0, 1.6), R.choice(CORALS), a)
            else:
                anemone(b, pp, 0.4, R.choice(("CapCyan", "CapPink")))
        if i == 3:
            kelp(b, (0.6, 0.5, 0), 2.4, 4)
for i in range(3):
    with Piece("Reef", "MgS", f"Shells{i + 1}") as b:
        rock(b, (0, 0, 0.15), (0.4, 0.35, 0.25), sub=2, amp=0.3)
        starfish(b, (0.4, -0.2, 0.0), 0.15, R.choice(CORALS))
        clam(b, (-0.35, 0.05, 0.0), 0.22, i == 0)
        coral_branch(b, (0.1, 0.25, 0.1), 0.6, 0.04, R.choice(CORALS), 1)
def conch_house(b, h=4.4, r=1.55):
    """A spiral conch-shell cottage: whorls winding up to a tall spire (each whorl a fat ring, banded cream and coral),
    a spiral ridge tracing the seam, a flared lip round a dark round door, glowing porthole windows.
    The door faces -Y (Unity -Z): the builder turns it toward the village square."""
    turns, steps = 4.0, 64
    seam = []
    for k in range(steps):
        t = k / (steps - 1)
        a = t * turns * 2 * math.pi
        rad = r * (1 - t) ** 1.25 + 0.05
        z = 0.55 * r + h * (t ** 0.9) * 0.8
        off = Vector((math.cos(a), math.sin(a), 0)) * rad * 0.35
        c = Vector((0, 0, z)) + off
        m = Matrix.Translation(c) @ Matrix.Diagonal((rad, rad, rad * 0.62, 1.0))
        v = bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"]
        b.tag(v, "Stone" if (k // 4) % 2 == 0 else "CoralPink")
        seam.append(c + Vector((math.cos(a), math.sin(a), 0)) * rad * 0.98 + Vector((0, 0, rad * 0.2)))
    ring_tube(b, seam, [max(0.025, 0.08 * (1 - q / len(seam))) for q in range(len(seam))], 5, "CoralOrange")
    # The flared lip: a squashed torus of pearly shell round the door, half sunk in the sand.
    lip = [Vector((math.cos(q / 20 * math.pi * 2) * r * 0.62, -r * 0.95, r * 0.62 + math.sin(q / 20 * math.pi * 2) * r * 0.6)) for q in range(21)]
    ring_tube(b, lip, [0.13] * 21, 6, "CoralPink")
    cone(b, (0, -r * 0.98, r * 0.62), r * 0.58, r * 0.58, 0.1, "Gill", segs=20, tilt=(math.pi / 2, 0.0))
    box(b, (0, -r * 1.22, 0.06), (r * 0.8, 0.4, 0.12), key="Rock", chip=0.02)
    for sx in (-1, 1):   # glowing portholes with shell rims
        p = Vector((sx * r * 0.78, -r * 0.62, r * 1.25))
        cone(b, p, r * 0.15, r * 0.15, 0.12, "CapCyan", segs=12, tilt=(math.pi / 2, 0.0))
        ring_tube(b, [p + Vector((math.cos(q / 12 * math.pi * 2) * r * 0.19, -0.12, math.sin(q / 12 * math.pi * 2) * r * 0.19)) for q in range(13)],
                  [0.04] * 13, 4, "Stalk")
    starfish(b, (r * 0.55, -r * 0.4, h * 0.62), 0.2)
    for k in range(3):   # little anemones round the foot
        a = -1.1 + k * 1.2
        anemone_cluster = Vector((math.cos(a) * r * 1.05, math.sin(a) * r * 0.6 + 0.3, 0.05))
        blob(b, anemone_cluster, (0.22, 0.22, 0.16), "CapPink", sub=1, amp=0.2, flatten=False)

with Piece("Reef", "House", "ShellHouse") as b:
    conch_house(b)
with Piece("Reef", "Float", "JellyLantern") as b:
    v = blob(b, (0, 0, 0.3), (0.45, 0.45, 0.32), "CapPink", sub=2, amp=0.05, flatten=False)
    for q in v:
        q.co.z = max(q.co.z, 0.15)
    for k in range(6):
        a = 2 * math.pi * k / 6
        ring_tube(b, [Vector((math.cos(a) * 0.28, math.sin(a) * 0.28, 0.15)), Vector((math.cos(a) * 0.3, math.sin(a) * 0.3, -0.5)),
                      Vector((math.cos(a) * 0.22, math.sin(a) * 0.22, -1.0))], [0.03, 0.02, 0.008], 4, "CapPink")
with Piece("Reef", "Float", "PearlBubble") as b:
    bulb(b, (0, 0, 0), 0.25, "Rune")
    for k in range(4):
        bulb(b, (R.uniform(-0.5, 0.5), R.uniform(-0.3, 0.3), R.uniform(-0.6, 0.6)), R.uniform(0.05, 0.1), "Rune")
with Piece("Reef", "Bg", "ReefCliffs") as b:
    cliff(b, (0, 0, -0.5), 16, 5, 9)
    for k in range(5):
        coral_branch(b, (-6 + k * 3, -2.4, 7.5 + R.uniform(-1, 1)), R.uniform(2, 3), 0.25, R.choice(CORALS), 1)
with Piece("Reef", "Bg", "CoralCastle") as b:
    cliff(b, (0, 0, -0.5), 8, 5, 4)
    for px, hh in ((-2.5, 9), (0.5, 12), (3, 8)):
        tower(b, (px, 0, 3), hh, 1.0)
        coral_branch(b, (px, -0.9, 3 + hh * 0.7), 2.0, 0.18, R.choice(CORALS), 1)
with Piece("Reef", "Bg", "SeaStacks") as b:
    for px in (-5, -1.5, 2.5, 6):
        hh = R.uniform(6, 11)
        cliff(b, (px, R.uniform(-1, 1), -0.5), R.uniform(2.5, 3.5), 2.5, hh)
for i in range(3):
    with Piece("Reef", "Hang", f"DrippingCoral{i + 1}") as b:
        rock(b, (0, 0, 0.1), (0.9, 0.7, 0.35), sub=2, amp=0.3, moss=False)
        for k in range(R.randint(3, 5)):
            px, py = R.uniform(-0.6, 0.6), R.uniform(-0.4, 0.2)
            L = R.uniform(0.8, 2.4)
            ring_tube(b, [Vector((px, py, 0)), Vector((px + R.uniform(-0.1, 0.1), py, -L * 0.5)), Vector((px, py, -L))], [0.08, 0.06, 0.03], 5, R.choice(CORALS))
            bulb(b, (px, py, -L), 0.06, "CapCyan")
for i in range(2):
    with Piece("Reef", "Wall", f"GrottoWall{i + 1}") as b:
        cliff(b, (0, 0, -1), 8.4, 1.6, 17, key="Rock")
        for k in range(R.randint(6, 9)):
            coral_branch(b, (R.uniform(-3.6, 3.6), -0.9, R.uniform(0, 9)), R.uniform(0.5, 1.2), 0.07, R.choice(CORALS), 1)
        for k in range(3):
            anemone(b, (R.uniform(-3, 3), -0.9, R.uniform(0, 0.4)), 0.45, R.choice(("CapCyan", "CapPink")))
        kelp(b, (R.uniform(-2, 2), -1.0, -0.5), 5.0, 4)

# ============================================================================ FROST
def pine(b, pos, h, snow=True):
    """A frosted pine: a trunk and stacked drooping tiers, snow on each tier's top."""
    p = Vector(pos)
    ring_tube(b, [p, p + Vector((0, 0, h * 0.35))], [h * 0.05, h * 0.04], 6, "Wood")
    tiers = 4
    for k in range(tiers):
        z = h * (0.18 + 0.2 * k)
        r = h * (0.34 - 0.07 * k)
        v = cone(b, p + Vector((0, 0, z)), r, r * 0.12, h * 0.32, "Foliage", segs=9)
        for q in v:   # drooping, ragged hem
            if q.co.z < (p - b.center).z + z + 0.02:
                q.co.z -= R.uniform(0.0, 0.12) * h * 0.2
        if snow:
            for f in {f for q in v for f in q.link_faces}:
                f.normal_update()
                if f.normal.z > 0.55 and R.random() < 0.75:
                    f.material_index = b.idx("Moss")


def ice_spikes(b, pos, h, n=5, key="Crystal"):
    crystal_cluster(b, pos, h, h * 0.13, n, key=key)


def snow_drift(b, pos, size):
    blob(b, pos, size, "Moss", sub=2, amp=0.1)


def moth_lantern(b, pos, h=1.6):
    """A tall iron-wood post with a hooked arm and a glowing lantern (the Snow Moths' lights)."""
    p = Vector(pos)
    ring_tube(b, [p, p + Vector((0, 0, h))], [0.05, 0.04], 6, "Wood")
    ring_tube(b, [p + Vector((0, 0, h)), p + Vector((0.25, 0, h + 0.15)), p + Vector((0.45, 0, h))], [0.03, 0.03, 0.03], 5, "Wood")
    box(b, p + Vector((0.45, 0, h - 0.22)), (0.18, 0.18, 0.26), key="Lamp")
    cone(b, p + Vector((0.45, 0, h - 0.1)), 0.16, 0.02, 0.12, "Wood", segs=4)
    blob(b, p + Vector((0, 0, 0.08)), (0.3, 0.3, 0.12), "Moss", sub=1, amp=0.1)


for i in range(3):
    with Piece("Frost", "Lip", f"SnowEdge{i + 1}") as b:
        x = -2.0
        while x < 2.0:
            w = R.uniform(0.8, 1.4)
            top = R.uniform(-0.5, -0.15)
            rock(b, (x + w / 2, R.uniform(-0.25, 0.2), top - 0.45), (w * 0.58, R.uniform(0.45, 0.7), 0.55), sub=2, amp=0.3)
            if R.random() < 0.45:
                crystal(b, (x + w / 2, -0.35, top - 0.4), R.uniform(0.3, 0.5), 0.07, (R.uniform(-0.4, 0.4), R.uniform(-0.4, 0.4)))
            x += w * R.uniform(0.78, 0.92)
for i, h in enumerate((3.6, 4.8, 6.2)):
    with Piece("Frost", "Frame", f"PineCrag{i + 1}") as b:
        rock(b, (0, 0, 0.6), (1.3, 1.1, 1.0), sub=2, amp=0.3)
        pine(b, (0.2, 0.1, 0.9), h)
        pine(b, (-0.9, -0.4, 0.3), h * 0.55)
        ice_spikes(b, (0.9, -0.5, 0.2), 1.2, 4)
for i in range(3):
    with Piece("Frost", "Low", f"FrostBits{i + 1}") as b:
        snow_drift(b, (0, 0, 0.1), (0.7, 0.5, 0.28))
        if i == 0:
            ice_spikes(b, (0.4, -0.1, 0.05), 0.7, 4)
        elif i == 1:
            pine(b, (0.4, 0, 0.0), 0.9)
        else:
            rock(b, (0.4, 0.1, 0.2), (0.35, 0.3, 0.25), sub=2, amp=0.3)
            crystal(b, (-0.4, -0.1, 0.05), 0.5, 0.07, (0.3, 0.1), key="CrystalBright")
with Piece("Frost", "MgL", "PineGrove") as b:
    snow_drift(b, (0, 0, 0.1), (2.6, 2.0, 0.5))
    for k in range(5):
        a = 2 * math.pi * k / 5 + R.uniform(-0.3, 0.3)
        pine(b, (math.cos(a) * 1.5, math.sin(a) * 1.0, 0.1), R.uniform(3.5, 6.5))
    moth_lantern(b, (0.2, -1.6, 0.0), 1.8)
with Piece("Frost", "MgL", "IceCathedral") as b:
    rock(b, (0, 0, 0.4), (2.2, 1.6, 0.8), sub=2, amp=0.25)
    crystal_cluster(b, (0, 0, 0.4), 6.5, 0.6, 7, key="Crystal")
    crystal_cluster(b, (1.4, -0.6, 0.2), 2.6, 0.3, 4, key="CrystalBright")
    snow_drift(b, (-1.2, -0.6, 0.2), (1.0, 0.8, 0.4))
with Piece("Frost", "MgL", "FrozenArch") as b:
    arch(b, (0, 0, 0), 3.4, 2.6, 0.7, (5,))
    for k in range(6):
        crystal(b, (R.uniform(-2, 2), -0.4, R.uniform(3.6, 4.4)), R.uniform(0.5, 1.1), 0.07, (math.pi, 0), key="Crystal")   # icicles
    snow_drift(b, (0, 0, 4.2), (2.4, 0.5, 0.25))
for i in range(4):
    with Piece("Frost", "MgM", f"SnowGrove{i + 1}") as b:
        snow_drift(b, (0, 0, 0.1), (1.2, 0.9, 0.35))
        if i < 2:
            pine(b, (0.2, 0, 0.05), R.uniform(2.0, 3.2))
            pine(b, (-0.7, 0.3, 0.05), R.uniform(1.2, 1.8))
        elif i == 2:
            ice_spikes(b, (0, 0, 0.1), 2.2, 5)
        else:
            moth_lantern(b, (0, 0, 0.0), 1.7)
            rock(b, (0.6, 0.2, 0.2), (0.4, 0.35, 0.3), sub=2, amp=0.3)
for i in range(3):
    with Piece("Frost", "MgS", f"FrostStones{i + 1}") as b:
        rock(b, (0, 0, 0.2), (0.45, 0.4, 0.3), sub=2, amp=0.3)
        crystal(b, (0.35, -0.1, 0.05), R.uniform(0.4, 0.7), 0.06, (0.2, -0.3), key="CrystalBright" if i == 2 else "Crystal")
        snow_drift(b, (-0.3, 0.1, 0.05), (0.35, 0.3, 0.15))
# Prop: single pieces the level builders place by hand (EnvironmentDresser.PlaceKitPiece), never picked by the dresser.
for i in range(3):
    with Piece("Frost", "Prop", f"Pine{i + 1}") as b:
        pine(b, (0, 0, 0), 3.0)                     # 3 m tall; the builder scales it
        snow_drift(b, (0, 0, 0.02), (0.55, 0.5, 0.14))
def cocoon_hut(b, h=3.4, r=1.5):
    """A Snow Moth cocoon hut: a silk teardrop wrapped in bands, on curved wooden ribs, a snow cap, a glowing round
    door (facing -Y, Unity -Z) and a lantern hanging from a hooked pole."""
    rows, segs = 14, 18
    rings = []
    for k in range(rows + 1):
        t = k / rows
        z = 0.05 + t * h
        rad = r * math.sin(math.pi * min(1.0, t * 1.08) ** 0.8) * (1.0 - 0.35 * t) + 0.04
        ring = []
        for s in range(segs):
            a = 2 * math.pi * s / segs
            wob = 1.0 + 0.04 * math.sin(a * 3 + k)
            ring.append(b.bm.verts.new((math.cos(a) * rad * wob, math.sin(a) * rad * wob, z)))
        rings.append(ring)
    for k in range(rows):
        key = "Trim" if k % 4 == 2 else "Cloth"
        for s in range(segs):
            f = b.bm.faces.new((rings[k][s], rings[k][(s + 1) % segs], rings[k + 1][(s + 1) % segs], rings[k + 1][s]))
            f.material_index = b.idx(key)
    tip = b.bm.verts.new((0, 0, h + 0.25))
    for s in range(segs):
        b.bm.faces.new((rings[rows][s], rings[rows][(s + 1) % segs], tip)).material_index = b.idx("Cloth")
    # Wrapping bands (silk ropes spiralling round), wooden ribs, a snow cap.
    pts = []
    for q in range(40):
        t = q / 39
        z = 0.3 + t * h * 0.8
        rad = r * math.sin(math.pi * min(1.0, ((z - 0.05) / h) * 1.08) ** 0.8) * (1.0 - 0.35 * (z - 0.05) / h) + 0.08
        a = t * math.pi * 5
        pts.append(Vector((math.cos(a) * rad, math.sin(a) * rad, z)))
    ring_tube(b, pts, [0.04] * len(pts), 5, "Trim")
    for k in range(5):
        a = 2 * math.pi * k / 5 + 0.3
        rib = []
        for q in range(7):
            t = q / 6
            z = t * h * 0.95
            rad = r * math.sin(math.pi * min(1.0, (z / h) * 1.08) ** 0.8) * (1.0 - 0.35 * z / h) + 0.12
            rib.append(Vector((math.cos(a) * rad, math.sin(a) * rad, z)))
        ring_tube(b, rib, [0.07, 0.07, 0.06, 0.05, 0.05, 0.04, 0.03], 5, "Wood")
    blob(b, (0, 0, h * 0.86), (r * 0.62, r * 0.62, 0.32), "Moss", sub=2, amp=0.08, flatten=False)
    # The door: a glowing oval facing -Y, framed in silk trim, with a snowy step.
    m = Matrix.Translation((0, -r * 0.93, 0.85)) @ Matrix.Diagonal((0.48, 0.12, 0.7, 1.0))
    b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"], "Lamp")
    ring_tube(b, [Vector((math.cos(q / 14 * math.pi * 2) * 0.55, -r * 0.98, 0.85 + math.sin(q / 14 * math.pi * 2) * 0.78)) for q in range(15)],
              [0.06] * 15, 5, "Trim")
    blob(b, (0, -r * 1.15, 0.05), (0.6, 0.35, 0.12), "Moss", sub=1, amp=0.1, flatten=False)
    moth_lantern(b, (r * 1.05, -r * 0.55, 0), 1.9)
    snow_drift(b, (-r * 0.7, -r * 0.4, 0.02), (0.9, 0.6, 0.22))


with Piece("Frost", "House", "CocoonHut") as b:
    cocoon_hut(b)
with Piece("Frost", "Float", "AuroraStone") as b:
    crystal(b, (0, 0, -0.4), 0.9, 0.18, (0, 0), key="CrystalBright")
    for k in range(3):
        a = k * 2.1
        bulb(b, (math.cos(a) * 0.5, math.sin(a) * 0.3, 0.1), 0.05, "Rune")
with Piece("Frost", "Float", "MothLight") as b:
    bulb(b, (0, 0, 0), 0.12, "Lamp")
    for s in (-1, 1):
        m = Matrix.Translation(Vector((s * 0.2, 0, 0.02))) @ Matrix.Diagonal((0.2, 0.02, 0.14, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], "Moss")
with Piece("Frost", "Bg", "SnowPeaks") as b:
    for px, r, hh in ((-5, 4.5, 10), (0.5, 5.5, 13), (6, 4, 9)):
        v = cone(b, (px, R.uniform(-1, 1), -0.5), r, 0.2, hh, "Silhouette", segs=12)
        lumpy(v, 0.12, 0.2, R.random() * 30)
        for f in {f for q in v for f in q.link_faces}:
            if f.calc_center_median().z > hh * 0.55:
                f.material_index = b.idx("Moss")
with Piece("Frost", "Bg", "PineRidge") as b:
    cliff(b, (0, 0, -0.5), 16, 5, 5)
    for k in range(8):
        pine(b, (-7 + k * 2 + R.uniform(-0.4, 0.4), R.uniform(-1.5, 1.5), 4.3), R.uniform(3, 5), snow=True)
with Piece("Frost", "Bg", "GlacierWall") as b:
    cliff(b, (0, 0, -0.5), 14, 5, 11, key="Crystal")
    for k in range(4):
        crystal(b, (-5 + k * 3.2, -2.2, 0), R.uniform(4, 7), 0.6, (0.1, 0), key="CrystalBright")
for i in range(3):
    with Piece("Frost", "Hang", f"Icicles{i + 1}") as b:
        rock(b, (0, 0, 0.1), (0.9, 0.7, 0.3), sub=2, amp=0.3, moss=False)
        for k in range(R.randint(4, 7)):
            L = R.uniform(0.6, 2.2)
            cone(b, (R.uniform(-0.7, 0.7), R.uniform(-0.4, 0.2), 0), R.uniform(0.08, 0.16), 0.0, L, "Crystal", segs=6, down=True)
for i in range(2):
    with Piece("Frost", "Wall", f"IceCaveWall{i + 1}") as b:
        cliff(b, (0, 0, -1), 8.4, 1.6, 17, key="Rock")
        for k in range(R.randint(5, 8)):
            crystal_cluster(b, (R.uniform(-3.6, 3.6), -0.9, R.uniform(0, 10)), R.uniform(0.6, 1.4), 0.12, 3,
                            key=R.choice(("Crystal", "CrystalBright")))
        snow_drift(b, (0, -0.8, -0.6), (3.5, 0.8, 0.6))

# ============================================================================ CLOCK
def gear(b, pos, r, thick, teeth=12, key="Brass", facing=0.0, upright=True):
    """A toothed gear wheel with a hub and spokes (upright faces -Y by default)."""
    p = Vector(pos) - b.center
    rot = Matrix.Rotation(facing, 4, "Z") @ (Matrix.Rotation(math.pi / 2, 4, "X") if upright else Matrix.Identity(4))
    m = Matrix.Translation(p) @ rot
    rim = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=teeth * 2, radius1=r, radius2=r, depth=thick, matrix=m)["verts"]
    b.tag(rim, key)
    for k in range(teeth):
        a = 2 * math.pi * k / teeth
        c = m @ Vector((math.cos(a) * r * 1.08, math.sin(a) * r * 1.08, 0))
        tm = Matrix.Translation(c) @ rot @ Matrix.Rotation(a, 4, "Z") @ Matrix.Diagonal((r * 0.16, r * 0.14, thick, 1.0))
        b.tag(bmesh.ops.create_cube(b.bm, size=1.0, matrix=tm)["verts"], key)
    hub = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=10, radius1=r * 0.2, radius2=r * 0.2, depth=thick * 1.6, matrix=m)["verts"]
    b.tag(hub, "Copper")


def autumn_tree(b, pos, h, crown, key="Foliage"):
    p = Vector(pos)
    top = p + Vector((R.uniform(-0.2, 0.2) * h, 0, h))
    ring_tube(b, [p, p.lerp(top, 0.5) + Vector((R.uniform(-0.2, 0.2), 0, 0)), top], [crown * 0.14, crown * 0.1, crown * 0.06], 7, "Wood")
    for _ in range(6):
        c = top + Vector((R.uniform(-0.8, 0.8) * crown, R.uniform(-0.5, 0.5) * crown, R.uniform(-0.3, 0.45) * crown))
        s = crown * R.uniform(0.45, 0.7)
        blob(b, c, (s, s * 0.85, s * 0.75), key if R.random() < 0.6 else "Leaf2", sub=2, amp=0.15, flatten=False)


def cuckoo_house(b, pos, s=1.0):
    """A little timber cuckoo-clock house on a post: plaster walls, a steep red roof, a clock face, a tiny door."""
    p = Vector(pos)
    ring_tube(b, [p, p + Vector((0, 0, 1.2 * s))], [0.08 * s, 0.07 * s], 6, "Wood")
    box(b, p + Vector((0, 0, 1.6 * s)), (0.9 * s, 0.7 * s, 0.8 * s), key="Plaster")
    for sx in (-1, 1):   # timber frame
        box(b, p + Vector((sx * 0.45 * s, -0.36 * s, 1.6 * s)), (0.06 * s, 0.03 * s, 0.82 * s), key="Wood")
    box(b, p + Vector((0, -0.36 * s, 1.22 * s)), (0.92 * s, 0.03 * s, 0.06 * s), key="Wood")
    for sx in (-1, 1):   # roof slopes
        box(b, p + Vector((sx * 0.26 * s, 0, 2.18 * s)), (0.62 * s, 0.86 * s, 0.07 * s), tilt=(0, sx * 0.75), key="Roof")
    drum(b, p + Vector((0, -0.37 * s, 1.72 * s)), 0.2 * s, 0.03 * s, 14, 0.0, "Plaster")
    box(b, p + Vector((0, -0.39 * s, 1.72 * s)), (0.02 * s, 0.01 * s, 0.15 * s), key="Wood")
    box(b, p + Vector((0.05 * s, -0.39 * s, 1.75 * s)), (0.1 * s, 0.01 * s, 0.02 * s), key="Wood")
    box(b, p + Vector((0, -0.37 * s, 1.42 * s)), (0.18 * s, 0.02 * s, 0.24 * s), key="Rune")   # the little lit door
    for k in range(2):   # pine-cone weights on chains
        x = (k - 0.5) * 0.3 * s
        ring_tube(b, [p + Vector((x, -0.2 * s, 1.2 * s)), p + Vector((x, -0.2 * s, 0.75 * s))], [0.008, 0.008], 3, "Brass")
        cone(b, p + Vector((x, -0.2 * s, 0.6 * s)), 0.06 * s, 0.02 * s, 0.16 * s, "Brass", segs=6)


def clock_tower(b, pos, h, r):
    p = Vector(pos)
    box(b, p + Vector((0, 0, h * 0.45)), (r * 2, r * 2, h * 0.9), key="Stone", chip=0.03)
    box(b, p + Vector((0, 0, h * 0.92)), (r * 2.3, r * 2.3, h * 0.06), key="Wood")
    v = cone(b, p + Vector((0, 0, h * 0.95)), r * 1.6, 0.05, h * 0.35, "Roof", segs=4)
    drum(b, p + Vector((0, -r * 1.02, h * 0.72)), r * 0.7, 0.06, 16, 0.0, "Plaster")
    box(b, p + Vector((0, -r * 1.06, h * 0.72)), (0.05, 0.02, r * 0.55), key="Wood")
    box(b, p + Vector((r * 0.2, -r * 1.06, h * 0.74)), (r * 0.4, 0.02, 0.05), key="Wood")
    drum(b, p + Vector((0, -r * 1.04, h * 0.72)), r * 0.78, 0.03, 16, 0.0, "Brass")


for i in range(3):
    with Piece("Clock", "Lip", f"LeafEdge{i + 1}") as b:
        x = -2.0
        while x < 2.0:
            w = R.uniform(0.8, 1.4)
            top = R.uniform(-0.5, -0.15)
            rock(b, (x + w / 2, R.uniform(-0.25, 0.2), top - 0.45), (w * 0.58, R.uniform(0.45, 0.7), 0.55), sub=2, amp=0.3)
            x += w * R.uniform(0.78, 0.92)
        if i == 1:
            gear(b, (R.uniform(-1, 1), -0.5, -0.45), 0.35, 0.08, 10, "Brass", R.uniform(-0.3, 0.3), upright=False)
        tuft(b, (R.uniform(-1.5, 1.5), -0.3, -0.3), 0.3, 5)
for i, h in enumerate((3.6, 4.8, 6.0)):
    with Piece("Clock", "Frame", f"AutumnOak{i + 1}") as b:
        rock(b, (0, 0, 0.3), (1.0, 0.9, 0.5), sub=2, amp=0.3)
        autumn_tree(b, (0, 0, 0.2), h * 0.8, h * 0.45, "Foliage" if i % 2 else "Leaf2")
        if i == 2:
            cuckoo_house(b, (0.9, -0.6, 0.0), 0.8)
for i in range(3):
    with Piece("Clock", "Low", f"ClockBits{i + 1}") as b:
        blob(b, (0, 0, 0.08), (0.6, 0.45, 0.15), "Moss", sub=1, amp=0.2)
        if i == 0:
            gear(b, (0.3, 0, 0.25), 0.28, 0.07, 10, "Brass", 0.4)
            gear(b, (-0.2, 0.1, 0.16), 0.18, 0.06, 8, "Copper", -0.3)
        elif i == 1:
            rock(b, (0.3, 0, 0.2), (0.35, 0.3, 0.25), sub=2, amp=0.3)
            mushroom(b, (-0.3, -0.1, 0.0), 0.4, 0.16, (0, 0), "CapCyan", False, 10) if "Stalk" in M else None
        else:
            stone_lantern(b, (0.0, 0.0, 0.0), 0.7)
with Piece("Clock", "MgL", "ClockTower") as b:
    rock(b, (0, 0, 0.3), (1.8, 1.6, 0.5), sub=2, amp=0.2)
    clock_tower(b, (0, 0, 0.2), 7.0, 0.9)
    autumn_tree(b, (1.6, 0.6, 0.0), 3.0, 1.4)
with Piece("Clock", "MgL", "GearMill") as b:
    box(b, (0, 0, 1.4), (2.6, 1.8, 2.8), key="Plaster")
    for sx in (-1, 1):
        box(b, (sx * 1.3, -0.91, 1.4), (0.12, 0.05, 2.8), key="Wood")
    for sx in (-1, 1):
        box(b, (sx * 0.75, 0, 3.25), (1.7, 2.0, 0.1), tilt=(0, sx * 0.7), key="Roof")
    gear(b, (1.6, -0.2, 1.8), 1.3, 0.2, 16, "Brass", 0.0)
    gear(b, (2.5, -0.3, 0.8), 0.6, 0.15, 10, "Copper", 0.0)
    box(b, (0, -0.92, 0.6), (0.6, 0.05, 1.1), key="Wood")
    box(b, (-0.7, -0.92, 1.9), (0.4, 0.05, 0.4), key="Rune")
with Piece("Clock", "MgL", "GrandfatherOak") as b:
    autumn_tree(b, (0, 0, 0), 6.5, 2.6)
    cuckoo_house(b, (-1.2, -0.8, 0.0), 1.0)
    gear(b, (1.4, -0.5, 0.4), 0.5, 0.12, 10, "Brass", 0.3)
for i in range(4):
    with Piece("Clock", "MgM", f"Glade{i + 1}") as b:
        blob(b, (0, 0, 0.08), (1.0, 0.8, 0.18), "Moss", sub=1, amp=0.2)
        if i == 0:
            autumn_tree(b, (0, 0, 0), 2.6, 1.2)
        elif i == 1:
            cuckoo_house(b, (0, 0, 0), 0.9)
        elif i == 2:
            gear(b, (0, 0, 0.9), 0.9, 0.16, 14, "Brass", 0.2)
            gear(b, (0.95, 0.1, 0.5), 0.5, 0.12, 10, "Copper", 0.2)
        else:
            autumn_tree(b, (0.4, 0, 0), 2.0, 1.0, "Leaf2")
            stone_lantern(b, (-0.6, -0.3, 0), 0.9)
for i in range(3):
    with Piece("Clock", "MgS", f"Bits{i + 1}") as b:
        blob(b, (0, 0, 0.06), (0.45, 0.35, 0.12), "Moss", sub=1, amp=0.2)
        if i == 0:
            gear(b, (0.1, 0, 0.3), 0.3, 0.08, 10, "Brass", 0.6)
        elif i == 1:
            autumn_tree(b, (0, 0, 0), 1.0, 0.5, "Leaf2")
        else:
            rock(b, (0, 0, 0.18), (0.4, 0.35, 0.25), sub=2, amp=0.3)
with Piece("Clock", "Float", "DriftGear") as b:
    gear(b, (0, 0, 0), 0.45, 0.1, 12, "Brass", 0.0)
with Piece("Clock", "Float", "LeafSwirl") as b:
    for k in range(6):
        a = k * 1.05
        m = Matrix.Translation(Vector((math.cos(a) * 0.4, math.sin(a) * 0.4, k * 0.08))) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Diagonal((0.12, 0.07, 0.012, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], R.choice(("Foliage", "Leaf2")))
with Piece("Clock", "Bg", "AutumnHills") as b:
    cliff(b, (0, 0, -0.5), 16, 5, 5)
    for k in range(7):
        autumn_tree(b, (-7 + k * 2.3, R.uniform(-1.5, 1.5), 4.2), R.uniform(2.5, 4), R.uniform(1.4, 2.0), R.choice(("Foliage", "Leaf2")))
with Piece("Clock", "Bg", "TowerTown") as b:
    cliff(b, (0, 0, -0.5), 12, 5, 3)
    for px, hh in ((-4, 8), (-1, 11), (2.5, 7), (5, 9)):
        clock_tower(b, (px, 0, 2.5), hh, 0.8)
with Piece("Clock", "Bg", "GiantGearCliff") as b:
    cliff(b, (0, 0, -0.5), 14, 5, 10)
    gear(b, (-2, -2.6, 6), 3.2, 0.5, 20, "Brass", 0.0)
    gear(b, (3, -2.6, 3.5), 2.0, 0.4, 14, "Copper", 0.0)
for i in range(3):
    with Piece("Clock", "Hang", f"Pendulum{i + 1}") as b:
        box(b, (0, 0, 0.1), (0.8, 0.5, 0.2), key="Wood")
        L = R.uniform(1.4, 2.6)
        ring_tube(b, [Vector((0, 0, 0)), Vector((0, 0, -L))], [0.03, 0.03], 5, "Brass")
        drum(b, (0, 0, -L - 0.15), 0.25, 0.06, 16, 0.0, "Brass")
        if i == 2:
            gear(b, (0.4, 0, -0.5), 0.3, 0.06, 10, "Copper", 0.0)
for i in range(2):
    with Piece("Clock", "Wall", f"WorkshopWall{i + 1}") as b:
        cliff(b, (0, 0, -1), 8.4, 1.6, 17, key="Rock")
        for k in range(R.randint(4, 6)):
            gear(b, (R.uniform(-3.4, 3.4), -0.95, R.uniform(1, 11)), R.uniform(0.4, 1.3), 0.15, R.randint(10, 16), R.choice(("Brass", "Copper")), 0.0)
        for k in range(3):
            box(b, (R.uniform(-3.5, 3.5), -0.95, R.uniform(0.5, 9)), (R.uniform(1.5, 3), 0.05, 0.08), key="Rune")

# ============================================================================ CROWN
def root(b, start, end, r, key="Rock", arch_h=0.6):
    """A gnarled root arching from start to end, thinning toward the tip."""
    s, e = Vector(start), Vector(end)
    pts, rad = [], []
    for k in range(6):
        t = k / 5
        p = s.lerp(e, t) + Vector((0, 0, math.sin(t * math.pi) * arch_h)) + Vector((R.uniform(-0.08, 0.08), R.uniform(-0.08, 0.08), 0))
        pts.append(p)
        rad.append(r * (1 - 0.7 * t) + 0.02)
    ring_tube(b, pts, rad, 7, key)


def thorn_vine(b, start, end, r=0.06):
    s, e = Vector(start), Vector(end)
    pts = [s.lerp(e, k / 6) + Vector((math.sin(k * 1.7) * 0.15, math.cos(k * 1.3) * 0.15, 0)) for k in range(7)]
    ring_tube(b, pts, [r] * 7, 5, "Thorn")
    for k in range(1, 6):
        p = pts[k]
        d = Vector((R.uniform(-1, 1), R.uniform(-1, 1), R.uniform(-0.3, 0.5))).normalized()
        q = p + d * r * 4
        ring_tube(b, [p, q], [r * 0.7, 0.005], 4, "Thorn")


def leaf_pile(b, pos, r):
    p = Vector(pos)
    for _ in range(int(10 * r) + 4):
        a = R.uniform(0, 2 * math.pi)
        c = p + Vector((math.cos(a), math.sin(a), 0)) * R.uniform(0, r) + Vector((0, 0, R.uniform(0.01, 0.12) * r))
        m = Matrix.Translation(c - b.center) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(R.uniform(-0.3, 0.3), 4, "X") @ Matrix.Diagonal((0.16, 0.09, 0.012, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], "Leaf")


for i in range(3):
    with Piece("Crown", "Lip", f"RootEdge{i + 1}") as b:
        x = -2.0
        while x < 2.0:
            w = R.uniform(0.9, 1.5)
            root(b, (x, -0.3, -0.6), (x + w, R.uniform(-0.3, 0.1), -0.55), R.uniform(0.18, 0.28), arch_h=R.uniform(0.15, 0.35))
            x += w * 0.8
        leaf_pile(b, (R.uniform(-1.2, 1.2), -0.3, -0.3), 0.4)
for i, h in enumerate((3.6, 4.8, 6.0)):
    with Piece("Crown", "Frame", f"RootPillar{i + 1}") as b:
        for k in range(4):
            a = 2 * math.pi * k / 4 + R.uniform(-0.2, 0.2)
            ring_tube(b, [Vector((math.cos(a) * 0.9, math.sin(a) * 0.7, 0)), Vector((math.cos(a) * 0.4, math.sin(a) * 0.3, h * 0.5)),
                          Vector((math.cos(a + 0.6) * 0.2, math.sin(a + 0.6) * 0.15, h))], [0.3, 0.22, 0.12], 7, "Rock")
        shelf(b, (0.5, -0.5, h * 0.45), 0.45, -math.pi / 2, "CapCyan")
        thorn_vine(b, (-0.6, -0.5, 0.2), (-0.2, -0.4, h * 0.8))
        hanging_moss(b, (0.1, -0.4, h * 0.85), 1.2, 4)
for i in range(3):
    with Piece("Crown", "Low", f"ForestFloor{i + 1}") as b:
        leaf_pile(b, (0, 0, 0), 0.6)
        if i == 0:
            mushroom(b, (0.3, -0.1, 0.0), 0.5, 0.2, (0, 0), "CapCyan", False, 10)
            mushroom(b, (0.5, 0.1, 0.0), 0.32, 0.13, (0.2, 0), "CapPink", False, 10)
        elif i == 1:
            root(b, (-0.6, 0, 0.0), (0.6, 0.1, 0.0), 0.15, arch_h=0.25)
        else:
            thorn_vine(b, (-0.5, 0, 0.1), (0.5, 0.1, 0.25), 0.05)
with Piece("Crown", "MgL", "RootArch") as b:
    root(b, (-2.5, 0, 0), (2.5, 0, 0), 0.55, arch_h=4.2)
    root(b, (-1.8, 0.6, 0), (2.0, 0.5, 0), 0.35, arch_h=3.2)
    for k in range(3):
        shelf(b, (R.uniform(-1.8, 1.8), -0.5, R.uniform(1.5, 3.6)), R.uniform(0.3, 0.5), -math.pi / 2, R.choice(("CapCyan", "CapPink")))
    hanging_moss(b, (0, -0.3, 4.4), 1.8, 6)
    leaf_pile(b, (0, -0.4, 0), 1.0)
with Piece("Crown", "MgL", "GiantFungus") as b:
    mushroom(b, (0, 0, 0), 4.5, 1.9, (0.1, 0.05), "CapCyan", True, 20)
    mushroom(b, (1.3, -0.5, 0), 2.0, 0.8, (0.25, 0), "CapPink", True, 16)
    root(b, (-1.6, 0.4, 0), (0.0, 0.0, 0.1), 0.3, arch_h=0.6)
    leaf_pile(b, (0.6, -0.8, 0), 0.8)
with Piece("Crown", "MgL", "ThornThicket") as b:
    for k in range(9):
        a = R.uniform(0, 2 * math.pi)
        thorn_vine(b, (math.cos(a) * 1.2, math.sin(a) * 0.8, 0), (math.cos(a + 1) * 0.6, math.sin(a + 1) * 0.4, R.uniform(2.0, 4.0)), 0.08)
    bulb(b, (0, 0, 1.4), 0.25, "CapPink")
    leaf_pile(b, (0, 0, 0), 1.2)
for i in range(4):
    with Piece("Crown", "MgM", f"Roots{i + 1}") as b:
        for k in range(3):
            a = R.uniform(0, 2 * math.pi)
            root(b, (math.cos(a) * 1.2, math.sin(a) * 0.8, 0), (math.cos(a + 2.5) * 0.4, math.sin(a + 2.5) * 0.3, 0.2), R.uniform(0.2, 0.32), arch_h=R.uniform(0.5, 1.2))
        if i % 2:
            mushroom(b, (0.2, -0.2, 0.0), R.uniform(0.9, 1.6), R.uniform(0.35, 0.6), (0.1, 0), R.choice(("CapCyan", "CapPink")), True, 14)
        else:
            shelf(b, (0.0, -0.4, 0.6), 0.4, -math.pi / 2, "CapCyan")
        leaf_pile(b, (0, 0, 0), 0.7)
for i in range(3):
    with Piece("Crown", "MgS", f"Bits{i + 1}") as b:
        leaf_pile(b, (0, 0, 0), 0.4)
        mushroom(b, (0.15, 0, 0.0), R.uniform(0.35, 0.6), R.uniform(0.14, 0.22), (0, 0), "CapCyan" if i % 2 else "CapPink", False, 10)
        if i == 2:
            root(b, (-0.4, 0, 0), (0.4, 0.1, 0), 0.1, arch_h=0.2)
with Piece("Crown", "Float", "SapDrop") as b:
    blob(b, (0, 0, 0), (0.14, 0.14, 0.2), "Rune", sub=2, amp=0.02, flatten=False)
with Piece("Crown", "Float", "Seedpod") as b:
    blob(b, (0, 0, 0), (0.25, 0.25, 0.32), "Stone", sub=2, amp=0.08, flatten=False)
    for k in range(4):
        a = k * math.pi / 2
        ring_tube(b, [Vector((0, 0, 0.3)), Vector((math.cos(a) * 0.4, math.sin(a) * 0.4, 0.6))], [0.02, 0.005], 3, "Leaf")
    bulb(b, (0, -0.2, 0), 0.05, "Rune")
with Piece("Crown", "Bg", "TrunkWall") as b:
    cliff(b, (0, 0, -0.5), 16, 4, 14, key="Rock")
    for k in range(6):
        px = -7 + k * 2.8
        ring_tube(b, [Vector((px, -1.6, -0.5)), Vector((px + R.uniform(-0.6, 0.6), -1.8, 6)), Vector((px + R.uniform(-0.6, 0.6), -1.6, 13))],
                  [0.6, 0.5, 0.4], 7, "Rock")
with Piece("Crown", "Bg", "RootCurtain") as b:
    for k in range(10):
        px = -7 + k * 1.6
        ring_tube(b, [Vector((px, 0, 14)), Vector((px + R.uniform(-0.6, 0.6), R.uniform(-0.5, 0.5), 7)), Vector((px + R.uniform(-0.8, 0.8), 0, -0.5))],
                  [0.5, 0.35, 0.25], 6, "Silhouette")
with Piece("Crown", "Bg", "HeartwoodRidge") as b:
    cliff(b, (0, 0, -0.5), 14, 5, 7, key="Stone")
    for k in range(4):
        root(b, (-6 + k * 3.5, -2.2, 6.5), (-5 + k * 3.5, -2.6, -0.5), 0.5, arch_h=0.8)
for i in range(3):
    with Piece("Crown", "Hang", f"HangingRoots{i + 1}") as b:
        blob(b, (0, 0, 0.1), (0.8, 0.6, 0.25), "Rock", sub=2, amp=0.2, flatten=False)
        for k in range(R.randint(3, 6)):
            px, py = R.uniform(-0.6, 0.6), R.uniform(-0.4, 0.3)
            L = R.uniform(1.2, 3.2)
            ring_tube(b, [Vector((px, py, 0)), Vector((px + R.uniform(-0.15, 0.15), py, -L * 0.5)), Vector((px + R.uniform(-0.2, 0.2), py, -L))], [0.09, 0.06, 0.02], 5, "Rock")
            if R.random() < 0.5:
                bulb(b, (px, py, -L * R.uniform(0.6, 1.0)), 0.06, "Rune")
for i in range(2):
    with Piece("Crown", "Wall", f"BarkWall{i + 1}") as b:
        cliff(b, (0, 0, -1), 8.4, 1.6, 17, key="Rock")
        for k in range(5):
            px = -3.6 + k * 1.8 + R.uniform(-0.3, 0.3)
            ring_tube(b, [Vector((px, -0.9, -1)), Vector((px + R.uniform(-0.4, 0.4), -1.0, 7)), Vector((px + R.uniform(-0.4, 0.4), -0.9, 16))],
                      [0.45, 0.38, 0.3], 7, "Rock")
        for k in range(R.randint(3, 5)):
            shelf(b, (R.uniform(-3.5, 3.5), -1.1, R.uniform(1.5, 10)), R.uniform(0.35, 0.7), -math.pi / 2, R.choice(("CapCyan", "CapPink")))
        thorn_vine(b, (R.uniform(-3, 0), -1.2, 0.5), (R.uniform(0, 3), -1.2, 9), 0.08)


# ============================================================================ BOSS: THE WILT KING
# The finale boss body (Crown "Boss" role; Chapter2Models.BuildWiltKing places it under the boss visual). He faces +Y
# (Unity +Z). Origin at the hem's centre; ~3.6 m to the crown tips. Left open for the Unity-side glow parts:
#   the stolen heart-light at (0, 0.45, 1.95) [x, y(front), z(up)], the eyes at (+-0.15, 0.42, 2.68).
# Its own Random, so the kit pieces above never change.
_WK = random.Random(4242)
with Piece("Crown", "Boss", "WiltKing") as b:
    # The robe: a flared, tattered surface of revolution, ragged hem hanging in points.
    segs, prof = 26, [(0.05, 0.95), (0.35, 0.86), (0.82, 0.7), (0.92, 0.67), (1.25, 0.56), (1.6, 0.5)]
    rows = []
    for zi, (z, r) in enumerate(prof):
        row = []
        for s in range(segs):
            a = 2 * math.pi * s / segs
            rr = r * (1 + 0.05 * noise.noise(Vector((math.cos(a) * 2, math.sin(a) * 2, z * 3))))
            zz = z - (0.22 * (0.5 + 0.5 * math.sin(a * 7 + 1.3)) if zi == 0 else 0.0)   # the ragged hem
            row.append(b.bm.verts.new((math.cos(a) * rr, math.sin(a) * rr * 0.88, zz)))
        rows.append(row)
    for zi in range(len(rows) - 1):
        key = "Trim" if zi == 2 else "Robe"
        for s in range(segs):
            b.bm.faces.new((rows[zi][s], rows[zi][(s + 1) % segs], rows[zi + 1][(s + 1) % segs], rows[zi + 1][s])).material_index = b.idx(key)
    for s in range(0, segs, 2):                          # torn strips hanging below the hem
        a = 2 * math.pi * s / segs
        p = Vector((math.cos(a) * 0.9, math.sin(a) * 0.8, 0.12))
        L = _WK.uniform(0.25, 0.5)
        ring_tube(b, [p, p + Vector((math.cos(a) * 0.08, math.sin(a) * 0.08, -L))], [0.08, 0.02], 4, "Robe")
    # The torso: a gnarled bark trunk rising out of the robe, with a root RIBCAGE caging the heart cavity (front).
    ring_tube(b, [Vector((0, -0.05, 1.4)), Vector((0, -0.08, 1.9)), Vector((0, -0.02, 2.3))], [0.42, 0.4, 0.3], 10, "Rock")
    for k in range(5):
        zc = 1.65 + k * 0.13
        for sx in (-1, 1):
            ring_tube(b, [Vector((sx * 0.08, 0.5, zc)), Vector((sx * 0.32, 0.38, zc + 0.05)), Vector((sx * 0.44, 0.05, zc + 0.1))],
                      [0.035, 0.05, 0.06], 5, "Stone")
    # Shoulders: bark pauldrons bristling with thorns; a thorn collar.
    for sx in (-1, 1):
        blob(b, (sx * 0.52, 0.0, 2.25), (0.34, 0.3, 0.24), "Rock", sub=2, amp=0.2, flatten=False)
        for k in range(4):
            a = k * 0.6 - 0.9
            base = Vector((sx * (0.55 + math.cos(a) * 0.12), math.sin(a) * 0.2, 2.38))
            cone(b, base, 0.05, 0.0, 0.32 + k * 0.04, "Thorn", segs=5, tilt=(-0.3 + k * 0.2, sx * 0.7))
    for k in range(10):
        a = 2 * math.pi * k / 10
        cone(b, (math.cos(a) * 0.3, math.sin(a) * 0.26, 2.32), 0.04, 0.0, 0.2, "Thorn", segs=4, tilt=(math.sin(a) * 0.6, -math.cos(a) * 0.6))
    # The head: a long bark mask with deep sockets (the Unity eyes glow inside them), a jutting brow, a root beard.
    blob(b, (0, 0.15, 2.62), (0.3, 0.3, 0.4), "Rock", sub=3, amp=0.08, flatten=False)
    for sx in (-1, 1):
        m = Matrix.Translation(Vector((sx * 0.15, 0.36, 2.68))) @ Matrix.Diagonal((0.1, 0.06, 0.075, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], "Socket")
    box(b, (0, 0.38, 2.8), (0.48, 0.12, 0.08), key="Rock")                             # the brow ridge
    for k in range(7):                                   # root beard, drooping over the chest
        px = -0.18 + k * 0.06
        L = 0.35 + 0.2 * math.sin(k * 1.7) ** 2
        ring_tube(b, [Vector((px, 0.38, 2.45)), Vector((px * 1.2, 0.44, 2.45 - L * 0.5)), Vector((px * 0.8, 0.4, 2.45 - L))], [0.03, 0.022, 0.008], 4, "Moss" if k % 3 == 0 else "Rock")
    # The crown: a tarnished gold band and tall forked dead branches (antler-like), a few clinging leaves.
    ring_tube(b, [Vector((math.cos(q / 14 * math.pi * 2) * 0.27, 0.15 + math.sin(q / 14 * math.pi * 2) * 0.25, 2.95)) for q in range(15)], [0.04] * 15, 5, "Trim")
    for k in range(7):
        a = 2 * math.pi * k / 7 + 0.2
        base = Vector((math.cos(a) * 0.26, 0.15 + math.sin(a) * 0.24, 2.97))
        out = Vector((math.cos(a), math.sin(a), 0))
        h = 0.45 + (k % 2) * 0.25
        mid = base + out * 0.12 + Vector((0, 0, h * 0.55))
        tip = base + out * 0.25 + Vector((0, 0, h))
        ring_tube(b, [base, mid, tip], [0.04, 0.03, 0.01], 4, "Thorn")
        fork = mid + out * 0.18 + Vector((0, 0, 0.18))
        ring_tube(b, [mid, fork], [0.025, 0.008], 4, "Thorn")
        if k % 2 == 0:
            m = Matrix.Translation(fork) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Diagonal((0.09, 0.05, 0.015, 1.0))
            b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], "Leaf")
    # Long root arms reaching forward, each ending in five claw twigs.
    for sx in (-1, 1):
        sh = Vector((sx * 0.6, 0.05, 2.15))
        el = Vector((sx * 0.95, 0.35, 1.7))
        wr = Vector((sx * 1.05, 0.75, 1.45))
        ring_tube(b, [sh, el, wr], [0.13, 0.1, 0.07], 6, "Rock")
        for k in range(5):
            a = (k - 2) * 0.35
            tip = wr + Vector((sx * math.sin(a) * 0.25, 0.3 + math.cos(a) * 0.05, -0.12 - abs(k - 2) * 0.05))
            hook = tip + Vector((0, 0.05, -0.12))
            ring_tube(b, [wr, tip, hook], [0.035, 0.022, 0.005], 4, "Thorn")
        for k in range(3):                               # thorns along the forearm
            p = el.lerp(wr, 0.25 + k * 0.25)
            cone(b, p, 0.025, 0.0, 0.14, "Thorn", segs=4, tilt=(-0.4, sx * 0.9))
    # Thorns jutting out of the robe, and dead leaves caught in the folds.
    for k in range(9):
        a = 2 * math.pi * k / 9 + 0.3
        cone(b, (math.cos(a) * 0.72, math.sin(a) * 0.62, 0.55 + (k % 3) * 0.25), 0.05, 0.0, 0.3, "Thorn", segs=5, tilt=(math.sin(a) * 1.1, -math.cos(a) * 1.1))
    for k in range(8):
        a = _WK.uniform(0, 2 * math.pi); z = _WK.uniform(0.3, 1.4)
        r = 0.97 - z * 0.3
        m = Matrix.Translation(Vector((math.cos(a) * r, math.sin(a) * r * 0.88, z))) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Diagonal((0.1, 0.02, 0.06, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], "Leaf")

# ============================================================================ BOSS: RIMEFANG
# The 2-2 boss body (Frost "Boss"): a big shaggy frost wolf facing +Y (Unity +Z), ~2.2 m at the ears. The Unity side
# adds the glowing eyes (+-0.2, y 1.5, z 1.85) and the ice-crystal mane along the spine (y 0.7..-0.9, z ~1.55).
_RF = random.Random(5353)
with Piece("Frost", "Boss", "Rimefang") as b:
    blob(b, (0, -0.15, 0.98), (0.56, 1.0, 0.5), "Fur", sub=3, amp=0.07, flatten=False)            # body
    blob(b, (0, 0.68, 1.08), (0.6, 0.46, 0.62), "Fur", sub=3, amp=0.1, flatten=False)             # chest ruff
    blob(b, (0, -0.7, 1.0), (0.5, 0.45, 0.46), "Fur", sub=2, amp=0.08, flatten=False)            # haunches
    blob(b, (0, 1.15, 1.72), (0.4, 0.42, 0.36), "Fur", sub=3, amp=0.05, flatten=False)           # head
    blob(b, (0, 1.2, 1.55), (0.32, 0.3, 0.2), "FurDark", sub=2, amp=0.05, flatten=False)         # jaw
    ring_tube(b, [Vector((0, 1.35, 1.66)), Vector((0, 1.65, 1.62)), Vector((0, 1.92, 1.6))], [0.22, 0.17, 0.1], 10, "FurDark")   # snout
    blob(b, (0, 1.95, 1.66), (0.09, 0.07, 0.07), "Nose", sub=2, amp=0.0, flatten=False)
    for sx in (-1, 1):
        m = Matrix.Translation(Vector((sx * 0.2, 1.47, 1.85))) @ Matrix.Diagonal((0.1, 0.05, 0.07, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], "Nose")       # eye sockets
        cone(b, (sx * 0.24, 1.02, 1.98), 0.13, 0.0, 0.38, "FurDark", segs=5, tilt=(-0.25, sx * 0.3))      # ears
        cone(b, (sx * 0.08, 1.9, 1.52), 0.03, 0.0, 0.12, "Fur", segs=4, tilt=(math.pi, 0.0))   # fangs
        for fy, (top, paw) in ((0.55, (Vector((sx * 0.36, 0.55, 1.0)), Vector((sx * 0.38, 0.7, 0.07)))),
                               (-0.6, (Vector((sx * 0.36, -0.6, 0.95)), Vector((sx * 0.4, -0.5, 0.07))))):
            knee = top.lerp(paw, 0.5) + Vector((0, -0.12 if fy > 0 else 0.15, 0))
            ring_tube(b, [top, knee, paw], [0.27, 0.19, 0.15], 8, "Fur" if fy > 0 else "FurDark")
            blob(b, (paw.x, paw.y + 0.08, 0.08), (0.17, 0.22, 0.09), "FurDark", sub=2, amp=0.05, flatten=False)
            for t in range(3):
                cone(b, (paw.x + (t - 1) * 0.07, paw.y + 0.28, 0.05), 0.025, 0.0, 0.1, "Nose", segs=4, tilt=(-1.4, 0.0))   # claws
    # A bushy tail curling up behind.
    tail = [Vector((0, -1.05, 1.15)), Vector((0, -1.45, 1.3)), Vector((0, -1.7, 1.65)), Vector((0, -1.75, 1.95))]
    ring_tube(b, tail, [0.18, 0.24, 0.2, 0.08], 8, "Fur")
    # Shaggy fur: tufts along the flanks, the ruff and the tail, swept backward.
    for k in range(46):
        if k < 30:
            y = _RF.uniform(-0.9, 0.9); side = _RF.choice((-1, 1))
            p = Vector((side * 0.5, y, _RF.uniform(0.7, 1.3)))
            tilt = (2.0, side * 0.15)
        elif k < 40:
            a = _RF.uniform(-1.2, 1.2)
            p = Vector((math.sin(a) * 0.55, 0.85 + math.cos(a) * 0.15, _RF.uniform(0.75, 1.35)))
            tilt = (2.3, math.sin(a) * 0.25)
        else:
            p = tail[1].lerp(tail[2], _RF.random()) + Vector((_RF.uniform(-0.15, 0.15), 0, 0))
            tilt = (1.6, 0.0)
        cone(b, p, _RF.uniform(0.09, 0.13), 0.0, _RF.uniform(0.14, 0.22), "Fur" if k % 3 else "FurDark", segs=4, tilt=tilt)

# ============================================================================ BOSS: TICK-TOCK
# The 2-3 boss body (Clock "Boss"): a brass clockwork mantis facing +Y (Unity +Z). The Unity side adds the glowing
# eyes (+-0.28, y 0.55, z 2.0) and the glassy wings.
_TT = random.Random(6464)
with Piece("Clock", "Boss", "TickTock") as b:
    # Segmented abdomen: alternating brass / copper rings tapering back and down.
    for k in range(6):
        t = k / 5
        c = Vector((0, -0.25 - t * 1.0, 0.95 - t * 0.35))
        r = 0.42 - t * 0.2
        m = Matrix.Translation(c) @ Matrix.Rotation(-0.35, 4, "X") @ Matrix.Diagonal((r, 0.16, r * 0.9, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"], "Brass" if k % 2 == 0 else "Copper")
    cone(b, (0, -1.35, 0.6), 0.1, 0.0, 0.25, "Steel", segs=6, tilt=(1.9, 0.0))                        # stinger tip
    # Thorax: a riveted brass cylinder leaning forward, with a gear collar.
    ring_tube(b, [Vector((0, -0.1, 1.0)), Vector((0, 0.15, 1.35)), Vector((0, 0.3, 1.7))], [0.28, 0.24, 0.2], 10, "Copper")
    for k in range(10):
        a = 2 * math.pi * k / 10
        box(b, (math.cos(a) * 0.24, 0.3 + math.sin(a) * 0.05, 1.72 + math.sin(a) * 0.2), (0.07, 0.07, 0.05), a, key="Brass")
    # The clock on its back: face, chapter marks, hands, rim, and a wind-up key above it.
    back = Vector((0, -0.42, 1.25))
    tiltm = Matrix.Translation(back) @ Matrix.Rotation(math.radians(-110), 4, "X")
    b.tag(bmesh.ops.create_cone(b.bm, cap_ends=True, segments=24, radius1=0.4, radius2=0.4, depth=0.05, matrix=tiltm)["verts"], "Plaster")
    b.tag(bmesh.ops.create_cone(b.bm, cap_ends=True, segments=24, radius1=0.45, radius2=0.45, depth=0.04, matrix=tiltm @ Matrix.Translation((0, 0, -0.03)))["verts"], "Brass")
    for k in range(12):
        a = 2 * math.pi * k / 12
        mk = tiltm @ Matrix.Translation((math.cos(a) * 0.33, math.sin(a) * 0.33, 0.03)) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Diagonal((0.06 if k % 3 else 0.09, 0.02, 0.01, 1.0))
        b.tag(bmesh.ops.create_cube(b.bm, size=1.0, matrix=mk)["verts"], "Ink")
    for ang, L, w_ in ((0.5, 0.2, 0.03), (-1.9, 0.3, 0.02)):
        mk = tiltm @ Matrix.Rotation(ang, 4, "Z") @ Matrix.Translation((0, L / 2, 0.04)) @ Matrix.Diagonal((w_, L, 0.01, 1.0))
        b.tag(bmesh.ops.create_cube(b.bm, size=1.0, matrix=mk)["verts"], "Ink")
    ring_tube(b, [Vector((0, -0.08, 1.2)), Vector((0, -0.14, 1.52))], [0.035, 0.035], 5, "Brass")       # wind-up key stem
    for sx in (-1, 1):
        blob(b, (sx * 0.1, -0.15, 1.6), (0.1, 0.03, 0.08), "Brass", sub=1, amp=0.0, flatten=False)    # key bows
    # Head: a triangular brass head on a short neck, mandibles, antennae.
    ring_tube(b, [Vector((0, 0.3, 1.7)), Vector((0, 0.42, 1.88))], [0.1, 0.09], 6, "Steel")
    m = Matrix.Translation(Vector((0, 0.48, 2.0))) @ Matrix.Diagonal((0.38, 0.24, 0.26, 1.0))
    v = bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"]
    for q in v:   # taper toward the jaw: a mantis's triangle
        if q.co.z < 2.0:
            k = (2.0 - q.co.z) / 0.26
            q.co.x *= 1.0 - 0.55 * k
    b.tag(v, "Brass")
    for sx in (-1, 1):
        ring_tube(b, [Vector((sx * 0.06, 0.62, 1.82)), Vector((sx * 0.1, 0.72, 1.74)), Vector((sx * 0.03, 0.78, 1.7))], [0.03, 0.025, 0.01], 4, "Steel")  # mandibles
        ring_tube(b, [Vector((sx * 0.1, 0.5, 2.22)), Vector((sx * 0.25, 0.65, 2.6)), Vector((sx * 0.45, 0.6, 2.85))], [0.02, 0.015, 0.008], 4, "Steel")  # antennae
        blob(b, (sx * 0.45, 0.6, 2.86), (0.04, 0.04, 0.04), "Brass", sub=1, amp=0.0, flatten=False)
    # Scythe arms: copper upper arm, a gear at the joint, a long serrated steel blade folded down (mantis pose).
    for sx in (-1, 1):
        sh = Vector((sx * 0.25, 0.35, 1.55))
        el = Vector((sx * 0.35, 0.75, 1.7))
        ring_tube(b, [sh, el], [0.07, 0.06], 6, "Copper")
        b.tag(bmesh.ops.create_cone(b.bm, cap_ends=True, segments=10, radius1=0.1, radius2=0.1, depth=0.05,
                                    matrix=Matrix.Translation(el) @ Matrix.Rotation(math.pi / 2, 4, "Y"))["verts"], "Brass")
        tip = el + Vector((0, 0.55, -0.75))
        mid = el.lerp(tip, 0.5) + Vector((0, 0.12, 0.05))
        for seg in range(8):   # the blade: a thin curved strip of steel boxes, teeth on the inner edge
            p0 = el.lerp(mid, seg / 4) if seg < 4 else mid.lerp(tip, (seg - 4) / 4)
            p1 = el.lerp(mid, (seg + 1) / 4) if seg < 4 else mid.lerp(tip, (seg - 3) / 4)
            d = p1 - p0
            L = d.length
            rot = d.to_track_quat("Y", "Z").to_matrix().to_4x4()
            mk = Matrix.Translation((p0 + p1) / 2) @ rot @ Matrix.Diagonal((0.025, L, 0.14 - seg * 0.01, 1.0))
            b.tag(bmesh.ops.create_cube(b.bm, size=1.0, matrix=mk)["verts"], "Steel")
            tooth = (p0 + p1) / 2 + Vector((0, -0.02, -0.08))
            cone(b, tooth, 0.02, 0.0, 0.07, "Steel", segs=3, tilt=(math.pi * 0.8, 0.0))
    # Four jointed legs with brass knee gears.
    for sx in (-1, 1):
        for fy in (-0.05, -0.55):
            hip = Vector((sx * 0.2, fy, 0.95))
            knee = Vector((sx * 0.62, fy + 0.1, 1.05))
            foot = Vector((sx * 0.75, fy + 0.2, 0.02))
            ring_tube(b, [hip, knee, foot], [0.05, 0.045, 0.02], 5, "Copper")
            blob(b, knee, (0.07, 0.07, 0.07), "Brass", sub=1, amp=0.0, flatten=False)

# ============================================================================ BOSS: CAPTAIN CLAWDETTE
# The 2-1 boss body (Reef "Boss"): a pirate hermit crab in a spiral conch shell, facing +Y (Unity +Z). The Unity side
# adds the three glowing pearls set in the shell (they show her mood).
with Piece("Reef", "Boss", "Clawdette") as b:
    # The conch shell on her back: whorls winding up and back, banded, with a spiral ridge.
    seam = []
    for k in range(40):
        t = k / 39
        a = t * 3.2 * 2 * math.pi
        rad = 0.95 * (1 - t) ** 1.2 + 0.05
        c = Vector((math.cos(a) * rad * 0.3, -0.5 - t * 0.55 + math.sin(a) * rad * 0.3, 0.75 + t * 1.75))
        m = Matrix.Translation(c) @ Matrix.Diagonal((rad, rad, rad * 0.65, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"], "Stone" if (k // 4) % 2 == 0 else "CoralPink")
        seam.append(c + Vector((math.cos(a), math.sin(a), 0)) * rad * 0.97 + Vector((0, 0, rad * 0.2)))
    ring_tube(b, seam, [max(0.02, 0.06 * (1 - q / 40)) for q in range(40)], 5, "CoralOrange")
    # Body: a soft red crab body poking out of the shell mouth, plated on top.
    blob(b, (0, 0.3, 0.55), (0.72, 0.6, 0.45), "Crab", sub=3, amp=0.04, flatten=False)
    for k in range(3):
        m = Matrix.Translation(Vector((0, 0.15 + k * 0.22, 0.92 - k * 0.04))) @ Matrix.Rotation(0.3, 4, "X") @ Matrix.Diagonal((0.5 - k * 0.06, 0.14, 0.08, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], "Claw")
    # Eye stalks with big googly eyes.
    for sx in (-1, 1):
        ring_tube(b, [Vector((sx * 0.2, 0.65, 0.85)), Vector((sx * 0.27, 0.72, 1.15)), Vector((sx * 0.3, 0.74, 1.38))], [0.06, 0.05, 0.045], 6, "Crab")
        blob(b, (sx * 0.3, 0.76, 1.47), (0.13, 0.12, 0.13), "EyeWhite", sub=2, amp=0.0, flatten=False)
        blob(b, (sx * 0.3, 0.87, 1.48), (0.06, 0.04, 0.06), "Pupil", sub=1, amp=0.0, flatten=False)
        # Walking legs: three a side, jointed and pointed.
        for k in range(3):
            hip = Vector((sx * 0.55, 0.45 - k * 0.3, 0.45))
            knee = Vector((sx * 0.95, 0.5 - k * 0.32, 0.6))
            foot = Vector((sx * 1.1, 0.55 - k * 0.34, 0.02))
            ring_tube(b, [hip, knee, foot], [0.07, 0.06, 0.015], 5, "Claw")
    # The BIG claw (her right = Blender -X after the FBX flip? symmetric enough: put it on +X) and a little one.
    pal = Vector((0.95, 0.85, 0.75))
    ring_tube(b, [Vector((0.55, 0.5, 0.6)), Vector((0.8, 0.7, 0.7)), pal], [0.12, 0.13, 0.15], 7, "Claw")
    blob(b, pal, (0.42, 0.4, 0.34), "Claw", sub=3, amp=0.04, flatten=False)
    for top, key in ((True, "Claw"), (False, "Crab")):
        z = 0.95 if top else 0.6
        pts = [pal + Vector((0, 0.25, z - 0.75)), pal + Vector((0.05, 0.6, z - 0.72 + (0.05 if top else -0.05))), pal + Vector((0.02, 0.85, z - 0.75 + (-0.12 if top else 0.1)))]
        ring_tube(b, pts, [0.2, 0.15, 0.03], 7, key)
        for q in range(4):   # serrated teeth on the biting edge
            p = pts[0].lerp(pts[2], 0.2 + q * 0.2)
            cone(b, p + Vector((0, 0, -0.08 if top else 0.08)), 0.035, 0.0, 0.09, "EyeWhite", segs=4, tilt=((math.pi if top else 0.0), 0.0))
    sm = Vector((-0.75, 0.75, 0.68))
    ring_tube(b, [Vector((-0.5, 0.5, 0.6)), sm], [0.08, 0.09], 6, "Claw")
    blob(b, sm, (0.2, 0.2, 0.17), "Claw", sub=2, amp=0.04, flatten=False)
    ring_tube(b, [sm + Vector((0, 0.1, 0.06)), sm + Vector((0, 0.35, 0.08))], [0.08, 0.02], 5, "Claw")
    ring_tube(b, [sm + Vector((0, 0.1, -0.06)), sm + Vector((0, 0.3, -0.06))], [0.07, 0.02], 5, "Crab")
    # The captain's tricorn hat: three upturned brim lobes, a gold trim and a pearl-skull badge.
    hz = 1.72
    for k in range(3):
        a = 2 * math.pi * k / 3 + math.pi / 2
        m = Matrix.Translation(Vector((math.cos(a) * 0.32, 0.35 + math.sin(a) * 0.28, hz + 0.08))) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(-0.6, 4, "Y") @ Matrix.Diagonal((0.42, 0.3, 0.05, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"], "Hat")
    blob(b, (0, 0.35, hz + 0.18), (0.38, 0.32, 0.25), "Hat", sub=2, amp=0.03, flatten=False)
    ring_tube(b, [Vector((math.cos(q / 16 * math.pi * 2) * 0.4, 0.35 + math.sin(q / 16 * math.pi * 2) * 0.34, hz + 0.05)) for q in range(17)], [0.025] * 17, 4, "Gold")
    blob(b, (0, 0.68, hz + 0.2), (0.09, 0.03, 0.09), "EyeWhite", sub=1, amp=0.0, flatten=False)
    ring_tube(b, [Vector((0, 0.35, 0.95)), Vector((0, 0.35, hz))], [0.12, 0.1], 6, "Crab")   # the neck holding the hat up

for biome in BIOMES:
    objs = list(KCOL[biome].objects)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs)
    print(biome, "pieces:", len(objs), "tris:", tris, "roles:", sorted({o.name.split("_")[2] for o in objs}))
