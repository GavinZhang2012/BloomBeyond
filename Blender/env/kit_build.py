"""
Bloom Beyond: biome prop kits. Detailed, reusable pieces that Unity's EnvironmentDresser lays out in any scene
(side-view levels of any length, indoor or outdoor; later the 3D planets).

One collection per biome: Kit_Marsh, Kit_Cinder, Kit_Sky, Kit_Hollow. Every piece is one object named
    KIT_<Biome>_<Role>_<Name>
with its pivot at its base centre (z = 0 is where it meets the ground; Hang pieces hang DOWN from z = 0).
Roles (what the dresser uses them for):
    Lip    4 m strip for the front edge of a side-view stage; everything stays below z -0.1 (never hides feet)
    Frame  tall framing piece for the screen edges / walls (3-6 m)
    Low    small foreground piece, under 1 m (placed sunk so its top stays under the floor line)
    MgL    large midground landmark (4-8 m)      MgM  medium midground piece (1.5-4 m)    MgS  small (< 1.5 m)
    Float  something drifting in the air (the dresser makes it bob)
    Bg     big far skyline piece (cliffs, towers, peaks; 8-20 m)
    Hang   hangs from a cave ceiling (indoor levels)
    Wall   a cave / hall back-wall segment, 8 m wide (indoor levels)
Materials are the biome sets' own (ENV_*, CIN_*, SKY_*, HOL_*), already mapped to project materials in Unity.

Run inside Blender:  exec(open(r"<repo>/Blender/env/kit_build.py").read(), {"REPO": r"<repo>"})
"""
import bpy, math, random
from mathutils import Vector, Matrix

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
R = random.Random(5151)
exec(open(REPO + r"\Blender\env\env_lib.py", encoding="utf-8").read(), globals())

SCENE = "BB_Kits"
scn = bpy.data.scenes.get(SCENE) or bpy.data.scenes.new(SCENE)
KCOL = {}
for biome in ("Marsh", "Cinder", "Sky", "Hollow"):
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

# ---------------------------------------------------------------- materials per biome (same names as the arena sets)
MATS = {
    "Marsh": {
        "Rock": mat("ENV_Rock", (0.16, 0.21, 0.23)), "Moss": mat("ENV_Moss", (0.20, 0.42, 0.30)),
        "Stone": mat("ENV_Stone", (0.36, 0.40, 0.40)), "Stalk": mat("ENV_Stalk", (0.62, 0.68, 0.66)),
        "CapCyan": mat("ENV_Cap_Cyan", (0.10, 0.55, 0.55), 0.5, (0.25, 1.0, 0.95), 3.0),
        "CapPink": mat("ENV_Cap_Pink", (0.55, 0.16, 0.42), 0.5, (1.0, 0.35, 0.8), 2.6),
        "Gill": mat("ENV_Gill", (0.10, 0.20, 0.22), 0.7, (0.2, 0.8, 0.75), 0.6),
        "Foliage": mat("ENV_Foliage", (0.07, 0.17, 0.17)), "Silhouette": mat("ENV_Silhouette", (0.05, 0.11, 0.14)),
        "Rune": mat("ENV_Rune", (0.05, 0.35, 0.40), 0.4, (0.25, 1.0, 1.0), 4.0), "Reed": mat("ENV_Reed", (0.30, 0.36, 0.22), 0.8),
        "Lamp": mat("ENV_LampGlow", (0.9, 0.7, 0.4), 0.4, (1.0, 0.75, 0.4), 3.0),
    },
    "Cinder": {
        "Rock": mat("CIN_Basalt", (0.10, 0.08, 0.08), 0.8), "Moss": mat("CIN_Ash", (0.38, 0.30, 0.27), 0.95),
        "Stone": mat("CIN_ForgeStone", (0.30, 0.21, 0.18), 0.85),
        "Rune": mat("CIN_LavaGlow", (0.9, 0.3, 0.05), 0.5, (1.0, 0.38, 0.06), 6.0),
        "CapCyan": mat("CIN_LavaGlow", (0.9, 0.3, 0.05), 0.5, (1.0, 0.38, 0.06), 6.0),
        "Lamp": mat("CIN_Brazier", (0.9, 0.6, 0.3), 0.4, (1.0, 0.62, 0.2), 4.0), "Silhouette": mat("CIN_Cliff", (0.20, 0.10, 0.10), 0.9),
        "Lava": mat("CIN_Lava", (1.0, 0.45, 0.08), 0.3, (1.0, 0.5, 0.1), 8.0), "Obsidian": mat("CIN_Obsidian", (0.05, 0.04, 0.07), 0.15),
        "Bone": mat("CIN_Bone", (0.66, 0.58, 0.47), 0.8), "Cloth": mat("CIN_Banner", (0.55, 0.16, 0.08), 0.9),
        "Hide": mat("CIN_Hide", (0.60, 0.42, 0.28), 0.9),
    },
    "Sky": {
        "Rock": mat("SKY_IslandRock", (0.55, 0.50, 0.62), 0.9), "Moss": mat("SKY_Grass", (0.45, 0.78, 0.50), 0.9),
        "Stone": mat("SKY_Marble", (0.90, 0.88, 0.93), 0.5),
        "Rune": mat("SKY_GoldGlow", (1.0, 0.8, 0.35), 0.4, (1.0, 0.78, 0.35), 2.5),
        "CapCyan": mat("SKY_GoldGlow", (1.0, 0.8, 0.35), 0.4, (1.0, 0.78, 0.35), 2.5),
        "Gold": mat("SKY_Gold", (1.0, 0.76, 0.30), 0.35), "Lamp": mat("SKY_Lantern", (1.0, 0.9, 0.6), 0.4, (1.0, 0.88, 0.55), 3.0),
        "Silhouette": mat("SKY_FarIsland", (0.62, 0.66, 0.86), 0.9), "Foliage": mat("SKY_Blossom", (0.98, 0.62, 0.78), 0.8),
        "Wood": mat("SKY_Wood", (0.45, 0.30, 0.20), 0.9), "Cloud": mat("SKY_Cloud", (0.97, 0.97, 1.0), 0.95),
        "BlossomDeep": mat("SKY_BlossomDeep", (0.88, 0.42, 0.62), 0.8), "BlossomLight": mat("SKY_BlossomLight", (1.0, 0.84, 0.90), 0.8),
        "CloudShade": mat("SKY_CloudShade", (0.80, 0.84, 0.97), 0.95), "CloudDeep": mat("SKY_CloudDeep", (0.60, 0.68, 0.90), 0.95),
        "Water": mat("SKY_Waterfall", (0.82, 0.93, 1.0), 0.2, (0.6, 0.8, 1.0), 0.6),
    },
    "Hollow": {
        "Rock": mat("HOL_Obsidian", (0.08, 0.06, 0.12), 0.3), "Moss": mat("HOL_CrystalDust", (0.35, 0.25, 0.60), 0.6),
        "Stone": mat("HOL_RuinStone", (0.22, 0.20, 0.30), 0.8),
        "Rune": mat("HOL_Vein", (0.6, 0.35, 1.0), 0.4, (0.65, 0.35, 1.0), 4.0),
        "CapCyan": mat("HOL_CyanGlow", (0.35, 0.85, 1.0), 0.4, (0.35, 0.85, 1.0), 4.0),
        "Crystal": mat("HOL_Crystal", (0.50, 0.38, 0.85), 0.15, (0.25, 0.12, 0.45), 0.8),
        "CrystalBright": mat("HOL_CrystalGlow", (0.85, 0.6, 1.0), 0.15, (0.85, 0.55, 1.0), 3.0),
        "Silhouette": mat("HOL_Spire", (0.10, 0.07, 0.18), 0.6), "Lamp": mat("HOL_Lamp", (0.7, 0.9, 1.0), 0.4, (0.6, 0.9, 1.0), 3.0),
        "Metal": mat("HOL_Chain", (0.20, 0.20, 0.25), 0.4),
    },
}

ALL_KEYS = sorted({k for m in MATS.values() for k in m})
placed = {}


class Piece:
    """with Piece("Marsh", "MgL", "GiantMushroom") as b: ... builds one kit object at the origin."""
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
        used = sorted({p.material_index for p in me.polygons})          # drop material slots nothing uses
        remap = {old: new for new, old in enumerate(used)}
        mats = [me.materials[i] for i in used]
        idx = [remap[p.material_index] for p in me.polygons]
        me.materials.clear()                       # (clearing resets the face indices, so set them after)
        for m_ in mats:
            me.materials.append(m_)
        me.polygons.foreach_set("material_index", idx)
        me.update()
        row = ("Marsh", "Cinder", "Sky", "Hollow").index(self.biome)
        n = placed.get(self.biome, 0)
        placed[self.biome] = n + 1
        o.location = (n % 12 * 14.0, row * 40.0 + (n // 12) * 16.0, 0)    # a tidy grid to look at (Unity resets it)
        return False


def stones_lip(b, length=4.0, moss=True, crack_key=None, crystal_key=None):
    """A 4 m strip of low stones along the stage front; tops between -0.55 and -0.12."""
    x = -length / 2
    while x < length / 2:
        w = R.uniform(0.8, 1.5)
        top = R.uniform(-0.55, -0.14)
        rock(b, (x + w / 2, R.uniform(-0.25, 0.2), top - 0.45), (w * 0.58, R.uniform(0.45, 0.7), 0.55), sub=2, amp=0.3, moss=moss)
        if crack_key and R.random() < 0.55:
            box(b, (x + w, -0.55, top - 0.42), (0.05, 0.04, R.uniform(0.3, 0.55)), 0, (0, R.uniform(-0.5, 0.5)), key=crack_key)
        if crystal_key and R.random() < 0.35:
            crystal_cluster(b, (x + w * 0.5, -0.35, top - 0.5), 0.45, 0.07, 3, key=crystal_key)
        x += w * R.uniform(0.78, 0.92)


# ============================================================================ MARSH (Glimmermarsh: glow mushrooms, mossy ruins)
for i in range(3):
    with Piece("Marsh", "Lip", f"MossStones{i + 1}") as b:
        stones_lip(b)
        for _ in range(R.randint(1, 2)):
            px = R.uniform(-1.6, 1.6)
            mushroom(b, (px, -0.4, -0.55), R.uniform(0.25, 0.4), R.uniform(0.14, 0.22), (R.uniform(-0.2, 0.2), 0), R.choice(["CapCyan", "CapPink"]), False, 12)
        tuft(b, (R.uniform(-1.5, 1.5), -0.3, -0.35), 0.3, 5)
for i, h in enumerate((3.4, 4.6, 6.0)):
    with Piece("Marsh", "Frame", f"RockStack{i + 1}") as b:
        z = 0.0
        while z < h - 0.6:
            s = R.uniform(0.9, 1.4) * (1 - z / h * 0.4)
            rock(b, (R.uniform(-0.3, 0.3), R.uniform(-0.2, 0.2), z + s * 0.45), (s, s * 0.85, s * 0.6), sub=2, amp=0.3)
            z += s * 0.8
        mushroom(b, (0.7, -0.6, 0.0), 1.2, 0.5, (0.2, 0), "CapCyan", True, 16)
        shelf(b, (-0.6, -0.7, h * 0.55), 0.45, -math.pi / 2) if "shelf" in globals() else None
        hanging_moss(b, (0.0, -0.8, h * 0.7), 1.4, 5)
        tuft(b, (-0.8, -0.5, 0.05), 0.4, 6)
        bulb(b, (0.3, -0.85, h * 0.4), 0.08, "Rune")
for i in range(3):
    with Piece("Marsh", "Low", f"GlowPatch{i + 1}") as b:
        rock(b, (0, 0, 0.25), (0.6, 0.5, 0.35), sub=2, amp=0.3)
        for k in range(R.randint(3, 5)):
            mushroom(b, (R.uniform(-0.7, 0.7), R.uniform(-0.4, 0.2), 0.0), R.uniform(0.3, 0.75), R.uniform(0.15, 0.3),
                     (R.uniform(-0.25, 0.25), 0), R.choice(["CapCyan", "CapPink"]), False, 12)
        tuft(b, (0.5, -0.3, 0.0), 0.35, 5)
with Piece("Marsh", "MgL", "GiantMushroom") as b:
    mushroom(b, (0, 0, 0), 6.0, 2.6, (0.12, 0.05), "CapCyan", True, 24)
    mushroom(b, (1.6, -0.6, 0), 2.2, 0.9, (0.25, 0), "CapPink", True, 18)
    rock(b, (-0.9, -0.4, 0.3), (0.9, 0.8, 0.5), sub=2, amp=0.3)
    hanging_moss(b, (0.0, -1.8, 5.6), 1.6, 6)
with Piece("Marsh", "MgL", "RuinArch") as b:
    arch(b, (0, 0, 0), 3.6, 2.8, 0.7, (2,))
    hanging_moss(b, (0, -0.4, 4.4), 1.4, 6)
    runes(b, (-1.8, 0, 0), 2.6, 0.38, 2)
    mushroom(b, (2.4, -0.5, 0), 1.0, 0.4, (0.2, 0), "CapCyan", False, 14)
with Piece("Marsh", "MgL", "RunePillarPair") as b:
    for sx, hh in ((-1.0, 4.6), (1.2, 3.1)):
        pillar(b, (sx, 0, 0), hh, 0.42, 8, broken=True)
        runes(b, (sx, 0, 0), hh, 0.42, 3)
    hanging_moss(b, (-1.0, -0.4, 4.4), 1.2, 4)
    mushroom(b, (0.1, -0.6, 0), 0.9, 0.35, (0, 0), "CapPink", False, 12)
for i in range(2):
    with Piece("Marsh", "MgM", f"MushroomCluster{i + 1}") as b:
        rock(b, (0, 0, 0.2), (0.9, 0.7, 0.4), sub=2, amp=0.3)
        for k in range(R.randint(4, 6)):
            a = R.uniform(0, 2 * math.pi)
            mushroom(b, (math.cos(a) * 0.8, math.sin(a) * 0.5, 0.05), R.uniform(0.9, 2.6), R.uniform(0.35, 0.8),
                     (math.cos(a) * 0.25, math.sin(a) * 0.1), R.choice(["CapCyan", "CapPink"]), True, 16)
        tuft(b, (0.9, -0.4, 0.05), 0.4, 6)
with Piece("Marsh", "MgM", "FallenColumn") as b:
    fallen_pillar(b, (-1.4, 0, -0.05), 3.0, 0.38, 0.12)
    tuft(b, (0.5, -0.5, 0.0), 0.35, 5)
    mushroom(b, (1.6, -0.4, 0.4), 0.6, 0.25, (0, 0), "CapCyan", False, 12)
with Piece("Marsh", "MgM", "ShrineLantern") as b:
    stone_lantern(b, (0, 0, 0), 1.3)
    stairs(b, (-0.8, 0.7, -0.2), 3, 1.4, -math.pi / 2)
    tuft(b, (0.7, -0.3, 0.0), 0.3, 5)
with Piece("Marsh", "MgM", "ReedBed") as b:
    reeds(b, (0, 0, -0.1), 14, 1.4, 1.2)
    rock(b, (0.6, 0.2, 0.15), (0.5, 0.4, 0.3), sub=2, amp=0.3)
for i in range(3):
    with Piece("Marsh", "MgS", f"Bits{i + 1}") as b:
        rock(b, (0, 0, 0.18), (0.45, 0.4, 0.3), sub=2, amp=0.3)
        tuft(b, (0.4, -0.2, 0.0), 0.35, 5)
        mushroom(b, (-0.4, -0.2, 0.0), R.uniform(0.4, 0.8), 0.22, (0, 0), "CapCyan" if i % 2 else "CapPink", False, 12)
        if i == 2:
            stone_lantern(b, (0.9, 0.1, 0), 0.7)
with Piece("Marsh", "Float", "Orb") as b:
    bulb(b, (0, 0, 0), 0.22, "Rune")
    for k in range(3):
        a = k * 2.1
        bulb(b, (math.cos(a) * 0.45, math.sin(a) * 0.2, math.sin(a * 2) * 0.15), 0.06, "Lamp")
with Piece("Marsh", "Float", "Shard") as b:
    shard(b, (0, 0, 0), 0.7)
with Piece("Marsh", "Bg", "CliffForest") as b:
    cliff(b, (0, 0, 0), 18, 6, 9)
    for k in range(6):
        canopy_tree(b, (-7 + k * 2.8 + R.uniform(-0.5, 0.5), R.uniform(-1.5, 1.5), 8.6), R.uniform(2.5, 4), R.uniform(1.6, 2.4))
with Piece("Marsh", "Bg", "RuinTower") as b:
    tower(b, (0, 0, 0), 13, 1.5)
    cliff(b, (0, 0, -0.5), 5, 4, 2.5)
with Piece("Marsh", "Bg", "FarGiants") as b:
    for k, (px, hh, r) in enumerate(((-4, 9, 3.4), (1.5, 12, 4.2), (6, 8, 3.0))):
        ring_tube(b, [Vector((px, 0, 0)), Vector((px + 0.4, 0, hh * 0.6)), Vector((px, 0, hh))], [r * 0.18, r * 0.14, r * 0.1], 8, "Silhouette")
        m = Matrix.Translation(Vector((px, 0, hh))) @ Matrix.Diagonal((r, r, r * 0.42, 1.0))
        v = bmesh.ops.create_uvsphere(b.bm, u_segments=14, v_segments=7, radius=1.0, matrix=m)["verts"]
        for q in v:
            q.co.z = max(q.co.z, hh - 0.3)
        b.tag(v, "CapCyan" if k != 1 else "CapPink")
for i in range(3):
    with Piece("Marsh", "Hang", f"Roots{i + 1}") as b:
        rock(b, (0, 0, 0.1), (0.9, 0.7, 0.35), sub=2, amp=0.3, moss=False)
        hanging_moss(b, (0, -0.3, -0.1), R.uniform(2.0, 3.6), 7)
        for k in range(R.randint(2, 4)):
            bulb(b, (R.uniform(-0.5, 0.5), -0.45, -R.uniform(0.8, 2.6)), R.uniform(0.07, 0.12), R.choice(["Rune", "Lamp"]))
for i in range(2):
    with Piece("Marsh", "Wall", f"CaveWall{i + 1}") as b:
        cliff(b, (0, 0, -1), 8.4, 1.6, 17, key="Rock")
        for k in range(R.randint(4, 6)):
            shelf(b, (R.uniform(-3.5, 3.5), -0.9, R.uniform(1.5, 10)), R.uniform(0.35, 0.7), -math.pi / 2, R.choice(["CapCyan", "CapPink"])) if "shelf" in globals() else None
            mushroom(b, (R.uniform(-3.5, 3.5), -0.9, R.uniform(0.0, 0.3)), R.uniform(0.6, 1.6), R.uniform(0.25, 0.55), (0, -0.2), R.choice(["CapCyan", "CapPink"]), False, 12)
        hanging_moss(b, (R.uniform(-2, 2), -0.95, 12), 3.0, 6)

# ============================================================================ CINDER (Cinder-4: basalt, ash, lava, nomads)
for i in range(3):
    with Piece("Cinder", "Lip", f"Basalt{i + 1}") as b:
        stones_lip(b, crack_key="Rune")
for i, (h, n) in enumerate(((3.6, 6), (5.0, 9), (6.4, 11))):
    with Piece("Cinder", "Frame", f"Columns{i + 1}") as b:
        hex_columns(b, (0, 0, -0.4), n, h, r=0.38, spread=1.4)
        crystal_cluster(b, (-1.1, -0.5, -0.3), 1.2, 0.15, 4, key="Obsidian")
        box(b, (0.2, -0.75, h * 0.35), (0.04, 0.03, h * 0.5), 0, (0, 0.05), key="Rune")
        rock(b, (0.9, -0.5, 0.0), (0.8, 0.6, 0.45), sub=2, amp=0.3)
for i in range(3):
    with Piece("Cinder", "Low", f"Vent{i + 1}") as b:
        hex_columns(b, (0, 0, -0.1), R.randint(3, 5), 0.85, r=0.28, spread=0.8)
        rock(b, (0.8, -0.2, 0.25), (0.42, 0.38, 0.32), sub=2, amp=0.3)
        bulb(b, (0.8, -0.25, 0.55), 0.11, "Rune")
with Piece("Cinder", "MgL", "OrganPipes") as b:
    hex_columns(b, (0, 0, -0.2), 16, 7.5, r=0.5, spread=2.4)
    strip(b, (0.3, -1.95, 5.8), (0.1, -1.95, -0.2), 0.16, "Lava", wobble=0.08)
    rock(b, (1.6, -1.4, 0.2), (1.1, 0.9, 0.6), sub=2, amp=0.3)
with Piece("Cinder", "MgL", "FossilArch") as b:
    for side in (-1, 1):
        pts = [Vector((side * 1.8 * math.cos(t * math.pi * 0.5), 0, 3.4 * math.sin(t * math.pi * 0.5) * 1.0)) for t in (0, 0.2, 0.4, 0.6, 0.8, 1.0)]
        pts = [Vector((side * (1.9 - 1.9 * (1 - math.cos(t * math.pi / 2))), 0, 3.6 * math.sin(t * math.pi / 2))) for t in (0, 0.2, 0.4, 0.6, 0.8, 1.0)]
        ring_tube(b, pts, [0.22, 0.19, 0.16, 0.13, 0.1, 0.07], 8, "Bone")
    for k in range(4):
        ring_tube(b, [Vector((-2.6 + k * 0.5, 0.8, 0)), Vector((-2.4 + k * 0.5, 0.6, 1.5 + k * 0.2)), Vector((-2.0 + k * 0.5, 0.3, 2.2 + k * 0.2))], [0.12, 0.09, 0.04], 6, "Bone")
    rock(b, (2.3, 0.2, 0.3), (0.8, 0.9, 0.5), sub=2, amp=0.15, key="Bone", moss=False)
    bulb(b, (2.55, -0.55, 0.45), 0.1, "Rune")
with Piece("Cinder", "MgL", "ObsidianSpire") as b:
    crystal_cluster(b, (0, 0, -0.2), 5.0, 0.6, 7, key="Obsidian")
    rock(b, (0, 0, 0), (1.4, 1.2, 0.6), sub=2, amp=0.3)
with Piece("Cinder", "MgM", "NomadShrine") as b:
    rock(b, (0, 0, -0.15), (1.8, 1.3, 0.45), sub=3, amp=0.15)
    for k in range(5):
        a = 2 * math.pi * k / 5 + 0.3
        hh = R.uniform(0.6, 1.2)
        box(b, (math.cos(a) * 1.2, math.sin(a) * 0.8, 0.25 + hh / 2), (0.28, 0.24, hh), a, (R.uniform(-0.08, 0.08), 0), key="Stone", chip=0.04)
    stone_lantern(b, (0, -0.2, 0.25), 0.9)
with Piece("Cinder", "MgM", "BannerCamp") as b:
    ring_tube(b, [Vector((0, 0, 0)), Vector((0, 0, 2.6))], [0.05, 0.04], 6, "Stone")
    box(b, (0.42, 0, 2.15), (0.8, 0.03, 0.8), key="Cloth")
    stone_lantern(b, (-0.9, -0.2, 0), 0.8)
    for k in range(3):
        rock(b, (0.6 + k * 0.5, -0.4, 0.15), (0.3, 0.25, 0.2), sub=1, amp=0.3)
with Piece("Cinder", "MgM", "LavaRock") as b:
    rock(b, (0, 0, 0.6), (1.4, 1.1, 0.9), sub=2, amp=0.35)
    drum(b, (0, 0, 0.03), 1.35, 0.06, 12, 0.0, "Rune")
    box(b, (0.3, -1.0, 0.6), (0.6, 0.04, 0.04), 0.3, key="Rune")
with Piece("Cinder", "MgM", "Stack") as b:
    hex_columns(b, (0, 0, -0.2), 7, 3.0, r=0.42, spread=1.3)
    box(b, (0.2, -0.85, 1.4), (0.04, 0.03, 1.8), 0, (0, 0.08), key="Rune")
for i in range(3):
    with Piece("Cinder", "MgS", f"Bits{i + 1}") as b:
        rock(b, (0, 0, 0.2), (0.5, 0.42, 0.32), sub=2, amp=0.3)
        if i == 0:
            stone_lantern(b, (0.7, 0, 0), 0.7)
        elif i == 1:
            for k in range(4):
                ring_tube(b, [Vector((0.5 + k * 0.15, 0, 0)), Vector((0.6 + k * 0.15, -0.2, 0.35))], [0.04, 0.02], 5, "Bone")
        else:
            crystal_cluster(b, (0.6, 0, 0), 0.9, 0.12, 4, key="Obsidian")
with Piece("Cinder", "Float", "EmberRock") as b:
    shard(b, (0, 0, 0), 0.6)
with Piece("Cinder", "Bg", "CanyonLavafall") as b:
    cliff(b, (0, 0, -0.5), 16, 6, 14)
    strip(b, (2.0, -3.3, 11.5), (2.0, -3.3, -0.5), 0.35, "Lava", wobble=0.15)
    strip(b, (-4.5, -3.3, 8.0), (-4.5, -3.3, -0.5), 0.25, "Lava", wobble=0.1)
with Piece("Cinder", "Bg", "Needles") as b:
    for px in (-3, 0.5, 3.5):
        tower(b, (px, R.uniform(-1, 1), -0.5), R.uniform(9, 14), R.uniform(0.9, 1.3))
with Piece("Cinder", "Bg", "Peak") as b:
    cone_peak(b, (0, 0, -0.5), 9, 7, crater_key="Lava")
for i in range(3):
    with Piece("Cinder", "Hang", f"Stalactite{i + 1}") as b:
        for k in range(R.randint(2, 4)):
            px = R.uniform(-0.7, 0.7)
            L = R.uniform(1.0, 2.8)
            v = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=6, radius1=R.uniform(0.18, 0.32), radius2=0.02, depth=L,
                                      matrix=Matrix.Translation((px, R.uniform(-0.2, 0.2), -L / 2)) @ Matrix.Rotation(math.pi, 4, "X"))["verts"]
            b.tag(v, "Rock")
            bulb(b, (px, 0, -L + 0.05), 0.05, "Rune")
        rock(b, (0, 0, 0.1), (1.0, 0.7, 0.3), sub=2, amp=0.3, moss=False)
for i in range(2):
    with Piece("Cinder", "Wall", f"BasaltWall{i + 1}") as b:
        cliff(b, (0, 0, -1), 8.4, 1.6, 17, key="Rock")
        for k in range(R.randint(3, 5)):
            px = R.uniform(-3.6, 3.6)
            strip(b, (px, -1.0, R.uniform(6, 14)), (px + R.uniform(-0.4, 0.4), -1.0, R.uniform(0, 3)), 0.06, "Rune", wobble=0.25, segs=8)
        hex_columns(b, (R.uniform(-2, 2), -0.6, -1), 5, 2.5, r=0.4, spread=1.0)

# ============================================================================ SKY (Whisper-Ring: marble, gold, blossom, clouds)
for i in range(3):
    with Piece("Sky", "Lip", f"Cloudbank{i + 1}") as b:
        x = -2.0
        while x < 2.0:
            w = R.uniform(1.6, 2.4)
            cloud(b, (x + w / 2, R.uniform(-0.3, 0.2), -0.95), (w, 0.9, 0.7), puffs=4, key="Cloud", shade_key="CloudShade")
            x += w * 0.7
        if R.random() < 0.7:
            box(b, (R.uniform(-1.2, 1.2), -0.2, -0.5), (R.uniform(0.4, 0.8), 0.35, 0.25), R.uniform(-0.6, 0.6), (R.uniform(-0.3, 0.3), 0.1), key="Stone", chip=0.04)
for i in range(3):
    with Piece("Sky", "Frame", f"Balustrade{i + 1}") as b:
        box(b, (0, 0, 0.2), (3.0, 0.9, 0.45), key="Stone", chip=0.03)
        for k in range(6):
            if R.random() < 0.25:
                continue
            drum(b, (-1.3 + k * 0.52, 0, 0.75), 0.1, 0.65, 8, 0.0, "Stone")
        box(b, (0, 0, 1.15), (2.9, 0.42, 0.15), 0, (0, 0.03), key="Stone", chip=0.02)
        hh = 3.6 + i * 1.0
        pillar(b, (1.2, 0.3, 0.0), hh, 0.33, 10, broken=True)
        box(b, (1.2, 0.3, hh), (0.95, 0.95, 0.2), key="Gold")
        cloud(b, (-0.4, -0.5, -0.3), (3.0, 0.8, 0.8), puffs=4, key="Cloud", shade_key="CloudShade")
        tuft(b, (-1.0, 0.1, 0.42), 0.3, 5)
for i in range(3):
    with Piece("Sky", "Low", f"Puff{i + 1}") as b:
        cloud(b, (0, 0, 0.3), (1.6, 0.8, 0.6), puffs=3, key="Cloud", shade_key="CloudShade")
        if i != 1:
            box(b, (0.3, -0.2, 0.45), (0.5, 0.3, 0.22), R.uniform(-0.5, 0.5), (0.2, 0.1), key="Stone", chip=0.03)


def blossom(b, base, height, crown):
    base = Vector(base)
    top = base + Vector((R.uniform(-0.3, 0.3) * height, 0, height))
    mid = base.lerp(top, 0.5) + Vector((R.uniform(-0.25, 0.25) * height, 0, 0))
    ring_tube(b, [base, mid, top], [crown * 0.14, crown * 0.1, crown * 0.06], 6, "Wood")
    for k in range(4):
        a = R.uniform(0, 2 * math.pi)
        tip = top + Vector((math.cos(a) * crown * 0.7, math.sin(a) * crown * 0.4, R.uniform(-0.1, 0.35) * crown))
        ring_tube(b, [mid.lerp(top, 0.7), tip], [crown * 0.05, crown * 0.03], 5, "Wood")
        s = crown * R.uniform(0.4, 0.6)
        mm = Matrix.Translation(tip - b.center) @ Matrix.Diagonal((s, s * 0.85, s * 0.75, 1.0))
        v = bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=mm)["verts"]
        lumpy(v, 0.14, 0.6, R.random() * 40)
        b.tag(v, "Foliage")


def colonnade_seg(b, count, spacing, h, r=0.24):
    tops = []
    for k in range(count):
        q = Vector((-(count - 1) * spacing / 2 + k * spacing, 0, 0))
        hh = h if R.random() > 0.3 else h * R.uniform(0.3, 0.7)
        pillar(b, q, hh, r, 10, broken=hh < h, key="Stone")
        if hh >= h:
            tops.append(q)
            box(b, q + Vector((0, 0, h + 0.1)), (r * 2.8, r * 2.8, 0.2), key="Gold")
    for a, c in zip(tops, tops[1:]):
        if (c - a).length < spacing * 1.5:
            box(b, (a + c) / 2 + Vector((0, 0, h + 0.38)), ((c - a).length + r * 2.6, r * 2.4, 0.36), key="Stone", chip=0.03)


with Piece("Sky", "MgL", "TempleIsland") as b:
    island(b, (0, 0, 0), 2.6, 2.5)
    colonnade_seg(b, 4, 1.2, 2.2)
    blossom(b, (1.6, -0.5, 0.05), 1.6, 1.0)
    strip(b, (-1.0, -2.4, 0), (-1.0, -2.4, -4.5), 0.32, "Water", wobble=0.05)
with Piece("Sky", "MgL", "DomeIsland") as b:
    island(b, (0, 0, 0), 2.8, 2.6)
    dome_temple(b, (0, 0.2, 0.05), 1.2, 1.5)
    blossom(b, (-1.9, -0.4, 0.05), 1.3, 0.8)
with Piece("Sky", "MgL", "GrandArch") as b:
    arch(b, (0, 0, 0), 3.8, 3.2, 0.7, (4,))
    for s in (-1, 1):
        box(b, (s * 1.9, 0, 3.25), (1.0, 1.0, 0.2), key="Gold")
    cloud(b, (0, -0.4, -0.2), (5.0, 1.2, 0.9), puffs=5, key="CloudShade", shade_key="CloudDeep")
with Piece("Sky", "MgM", "Colonnade") as b:
    colonnade_seg(b, 5, 1.2, 2.6)
    cloud(b, (0, -0.3, -0.3), (6.0, 1.2, 0.8), puffs=5, key="CloudShade", shade_key="CloudDeep")
with Piece("Sky", "MgM", "BlossomCloud") as b:
    cloud(b, (0, 0, 0.0), (2.6, 1.0, 0.8), puffs=4, key="CloudShade", shade_key="CloudDeep")
    blossom(b, (0, 0, 0.35), 2.0, 1.2)
with Piece("Sky", "MgM", "ChimeShrine") as b:
    for s in (-1, 1):
        drum(b, (s * 0.7, 0, 1.0), 0.12, 2.0, 8, 0.0, "Stone")
    box(b, (0, 0, 2.1), (1.9, 0.4, 0.2), key="Gold")
    chimes(b, (0, -0.05, 2.0), 4, 0.6)
    cloud(b, (0, -0.2, -0.1), (2.6, 0.9, 0.6), puffs=4, key="Cloud", shade_key="CloudShade")
with Piece("Sky", "MgM", "Stairs") as b:
    stairs(b, (-0.8, 0, 0), 6, 1.2, 0.0)
    cloud(b, (0.3, -0.3, -0.2), (2.4, 0.9, 0.6), puffs=3, key="Cloud", shade_key="CloudShade")
for i in range(3):
    with Piece("Sky", "MgS", f"Bits{i + 1}") as b:
        if i == 0:
            pillar(b, (0, 0, 0), 1.3, 0.24, 10, broken=True)
        elif i == 1:
            drum(b, (0, 0, 0.6), 0.06, 1.2, 6, 0.0, "Gold")
            bulb(b, (0, 0, 1.25), 0.14, "Lamp")
        else:
            box(b, (0, 0, 0.15), (0.7, 0.45, 0.3), 0.3, (0.2, 0), key="Stone", chip=0.04)
        cloud(b, (0.2, -0.2, -0.1), (1.4, 0.7, 0.5), puffs=3, key="Cloud", shade_key="CloudShade")
with Piece("Sky", "Float", "Islet") as b:
    island(b, (0, 0, 0), 1.0, 0.95)
    blossom(b, (0.1, 0, 0.05), 0.9, 0.55)
with Piece("Sky", "Float", "Chimes") as b:
    island(b, (0, 0, 0), 0.7, 0.7)
    chimes(b, (0, -0.2, -0.85), 3, 0.45)
with Piece("Sky", "Bg", "FarIsland") as b:
    island(b, (0, 0, 0), 4.2, 3.6, top_key="Silhouette", key="Silhouette")
    tower(b, (1.2, 0, 0), 5.5, 0.7)
    dome_temple(b, (-1.4, 0, 0), 1.0, 1.2, key="Silhouette", roof_key="Silhouette")
    strip(b, (-2.5, -4.0, 0), (-2.5, -4.0, -6), 0.4, "Water", wobble=0.1)
with Piece("Sky", "Bg", "CloudBank") as b:
    cloud(b, (0, 0, 0.5), (14, 4, 2.6), puffs=6, key="CloudShade", shade_key="CloudDeep")
with Piece("Sky", "Bg", "Spires") as b:
    for px in (-2.5, 0.5, 3.0):
        tower(b, (px, R.uniform(-1, 1), 0), R.uniform(7, 11), R.uniform(0.6, 0.9))
    cloud(b, (0, -0.5, 0), (9, 2.5, 1.5), puffs=5, key="CloudShade", shade_key="CloudDeep")
for i in range(2):
    with Piece("Sky", "Hang", f"Vines{i + 1}") as b:
        box(b, (0, 0, 0.1), (1.4, 0.6, 0.2), key="Stone")
        for k in range(5):
            px = -0.6 + k * 0.3
            L = R.uniform(1.0, 2.4)
            ring_tube(b, [Vector((px, -0.2, 0)), Vector((px + 0.05, -0.25, -L * 0.5)), Vector((px, -0.3, -L))], [0.03, 0.025, 0.015], 4, "Moss")
            if R.random() < 0.6:
                bulb(b, (px, -0.3, -L), 0.09, "Foliage")
        chimes(b, (0.0, -0.3, 0.0), 2, 0.6)
for i in range(2):
    with Piece("Sky", "Wall", f"MarbleWall{i + 1}") as b:
        box(b, (0, 0, 7.5), (8.4, 1.2, 17), key="Stone")
        for k in range(3):
            x0 = -2.8 + k * 2.8
            box(b, (x0, -0.62, 3.0), (1.4, 0.1, 3.4), key="Rock")                  # a recessed niche
            box(b, (x0, -0.68, 4.8), (1.6, 0.14, 0.2), key="Gold")
            drum(b, (x0 - 1.0, -0.7, 3.0), 0.16, 6.0, 10, 0.0, "Stone")
        box(b, (0, -0.7, 9.5), (8.4, 0.3, 0.35), key="Gold")

# ============================================================================ HOLLOW (Hollow Core: obsidian, violet crystal, old wardens' halls)
for i in range(3):
    with Piece("Hollow", "Lip", f"Obsidian{i + 1}") as b:
        stones_lip(b, crack_key="Rune", crystal_key="Crystal")
for i, h in enumerate((3.4, 4.8, 6.2)):
    with Piece("Hollow", "Frame", f"CrystalCluster{i + 1}") as b:
        rock(b, (0, 0, 0), (1.3, 0.9, 0.65), sub=2, amp=0.3)
        crystal_cluster(b, (0, 0, 0.2), h, 0.4, 7, key="Crystal" if i % 2 else "CrystalBright")
        crystal_cluster(b, (R.uniform(-1.1, 1.1), -0.3, 0.1), h * 0.4, 0.18, 4)
for i in range(3):
    with Piece("Hollow", "Low", f"Sprigs{i + 1}") as b:
        rock(b, (0, 0, 0.2), (0.55, 0.45, 0.3), sub=2, amp=0.3)
        crystal_cluster(b, (0.2, -0.1, 0.25), R.uniform(0.5, 0.8), 0.08, 4, key="CrystalBright" if i == 0 else "Crystal")
with Piece("Hollow", "MgL", "CrystalGrove") as b:
    for k in range(3):
        crystal_cluster(b, (R.uniform(-1.6, 1.6), R.uniform(-0.8, 0.8), -0.1), R.uniform(3.2, 5.2), 0.4, 6, key="CrystalBright" if k == 0 else "Crystal")
    rock(b, (0, 0, -0.1), (2.0, 1.4, 0.5), sub=2, amp=0.3)
with Piece("Hollow", "MgL", "WardenPillars") as b:
    for sx, hh in ((-1.0, 5.2), (1.1, 3.6)):
        pillar(b, (sx, 0, 0), hh, 0.4, 8, broken=True)
        runes(b, (sx, 0, 0), hh, 0.4, 3)
    crystal_cluster(b, (0.1, -0.4, 0), 1.2, 0.13, 4)
with Piece("Hollow", "MgL", "RuinGate") as b:
    gate(b, (0, 0, 0), 4.0, 4.0)
with Piece("Hollow", "MgM", "RunePillar") as b:
    pillar(b, (0, 0, 0), 3.0, 0.38, 8, broken=True)
    runes(b, (0, 0, 0), 3.0, 0.38, 3)
    crystal_cluster(b, (0.6, -0.3, 0), 0.9, 0.1, 4)
with Piece("Hollow", "MgM", "Cluster") as b:
    crystal_cluster(b, (0, 0, 0), 2.6, 0.32, 6)
    rock(b, (0, 0, 0), (0.9, 0.8, 0.35), sub=2, amp=0.3)
with Piece("Hollow", "MgM", "GlowPool") as b:
    drum(b, (0, 0, 0.02), 1.0, 0.05, 14, 0.0, "CapCyan")
    for k in range(7):
        a = 2 * math.pi * k / 7
        rock(b, (math.cos(a) * 1.05, math.sin(a) * 0.9, 0.05), (0.26, 0.22, 0.16), sub=1, amp=0.3, moss=False)
    crystal_cluster(b, (1.2, 0.3, 0), 1.0, 0.12, 4, key="CrystalBright")
with Piece("Hollow", "MgM", "Rubble") as b:
    fallen_pillar(b, (-1.2, 0, -0.05), 2.6, 0.36, 0.1)
    crystal_cluster(b, (1.4, -0.3, 0), 0.8, 0.1, 3)
for i in range(3):
    with Piece("Hollow", "MgS", f"Bits{i + 1}") as b:
        rock(b, (0, 0, 0.18), (0.45, 0.4, 0.3), sub=2, amp=0.3)
        crystal_cluster(b, (0.4, -0.1, 0.0), R.uniform(0.5, 0.9), 0.08, 3, key="CrystalBright" if i == 1 else "Crystal")


def chain(b, top, length):
    t = Vector(top)
    for k in range(max(3, int(length / 0.28))):
        c = t - Vector((0, 0, k * 0.28 + 0.14))
        mm = Matrix.Translation(c - b.center) @ Matrix.Rotation((k % 2) * math.pi / 2, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X")
        v = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=6, radius1=0.1, radius2=0.1, depth=0.04, matrix=mm @ Matrix.Diagonal((0.7, 1.4, 1, 1)))["verts"]
        b.tag(v, "Metal")


with Piece("Hollow", "Float", "ChainedRock") as b:
    shard(b, (0, 0, 0), 1.0)
    crystal_cluster(b, (0, 0, 0.05), 1.8, 0.25, 5, key="CrystalBright", spread=1.3)
    chain(b, (0.4, -0.3, -0.9), 2.0)
with Piece("Hollow", "Float", "Shards") as b:
    shard(b, (0, 0, 0), 0.5)
    shard(b, (0.9, 0.2, 0.3), 0.25, glow=False)
    shard(b, (-0.8, -0.1, -0.2), 0.3, glow=False)
with Piece("Hollow", "Bg", "Spires") as b:
    for px in (-3.5, 0, 3.0):
        crystal(b, (px, R.uniform(-1, 1), -1.0), R.uniform(9, 15), R.uniform(1.2, 1.9), (R.uniform(-0.1, 0.1), R.uniform(-0.12, 0.12)), key="Silhouette")
    crystal(b, (1.5, -1, -1.0), 6, 0.9, (0.2, 0.1), key="Crystal")
with Piece("Hollow", "Bg", "FloatingIsle") as b:
    island(b, (0, 0, 0), 3.2, 3.4, top_key="Silhouette", key="Silhouette")
    crystal_cluster(b, (0, 0, 0), 3.6, 0.45, 5)
with Piece("Hollow", "Bg", "RingArc") as b:
    for k in range(7):
        a = math.pi * 0.25 + k * math.pi * 0.5 / 6
        c = Vector((math.cos(a) * 9, 0, math.sin(a) * 9 - 4))
        box(b, c, (2.2, 1.4, 1.2), 0.0, (0.0, -a + R.uniform(-0.15, 0.15)), key="Stone", chip=0.1)
        if k % 2 == 0:
            box(b, c + Vector((0, -0.75, 0)), (1.2, 0.05, 0.1), 0.0, (0.0, -a), key="Rune")
for i in range(3):
    with Piece("Hollow", "Hang", f"CrystalDrip{i + 1}") as b:
        rock(b, (0, 0, 0.1), (1.0, 0.7, 0.3), sub=2, amp=0.3, moss=False)
        for k in range(R.randint(3, 5)):
            px = R.uniform(-0.7, 0.7)
            L = R.uniform(0.8, 2.4)
            crystal(b, (px, R.uniform(-0.2, 0.2), 0.0), L, R.uniform(0.1, 0.2), (math.pi + R.uniform(-0.15, 0.15), R.uniform(-0.15, 0.15)),
                    key="CrystalBright" if k == 0 else "Crystal")
for i in range(2):
    with Piece("Hollow", "Wall", f"ObsidianWall{i + 1}") as b:
        cliff(b, (0, 0, -1), 8.4, 1.6, 17, key="Rock")
        for k in range(R.randint(3, 5)):
            px = R.uniform(-3.6, 3.6)
            strip(b, (px, -1.0, R.uniform(7, 14)), (px + R.uniform(-0.5, 0.5), -1.0, R.uniform(0, 3)), 0.06, "Rune", wobble=0.3, segs=8)
        for k in range(3):
            crystal_cluster(b, (R.uniform(-3.4, 3.4), -0.9, R.uniform(0.0, 6.0)), R.uniform(1.0, 2.2), 0.15, 4)


# ============================================================================ HERO PIECES (fitted over the planets' primitives)
# Role "Hero": the dresser fits each one to a primitive's bounds and hides that primitive's renderer (its collider stays).
MATS["Marsh"].update({
    "HutWall": mat("ENV_HutWall", (0.36, 0.5, 0.38), 0.9), "Thatch": mat("ENV_Thatch", (0.5, 0.36, 0.3), 0.95),
    "Wood": mat("ENV_Wood", (0.32, 0.24, 0.18), 0.9),
})
ALL_KEYS = sorted({k for m in MATS.values() for k in m})


def cone_rings(b, base_z, rings, segs, key, wobble=0.04, seed=0.0):
    """A closed surface of revolution through (z, r) rings, with a little noise so it reads hand-made."""
    import bmesh as _bm
    rows = []
    for i, (z, r) in enumerate(rings):
        row = []
        for s in range(segs):
            a = 2 * math.pi * s / segs
            rr = r * (1 + wobble * noise.noise(Vector((math.cos(a) * 2 + seed, math.sin(a) * 2, z * 1.7))))
            row.append(b.bm.verts.new((math.cos(a) * rr, math.sin(a) * rr, base_z + z)))
        rows.append(row)
    faces = []
    for r0, r1 in zip(rows, rows[1:]):
        for s in range(segs):
            faces.append(b.bm.faces.new((r0[s], r0[(s + 1) % segs], r1[(s + 1) % segs], r1[s])))
    faces.append(b.bm.faces.new(list(reversed(rows[0]))))
    if rings[-1][1] > 0.001:
        faces.append(b.bm.faces.new(rows[-1]))
    i = b.idx(key)
    for f in faces:
        f.material_index = i
    return [v for row in rows for v in row]


from mathutils import noise

# Frog hut: fits a 3 x 2.9 x 3 box with its base at 0 (the old sphere hut + roof). Front (door) faces -Y.
with Piece("Marsh", "Hero", "FrogHut") as b:
    cone_rings(b, 0.0, [(0.0, 1.35), (0.5, 1.5), (1.1, 1.48), (1.6, 1.3), (1.75, 1.2)], 18, "HutWall", 0.05, 1.0)
    for k in range(3):                                   # three overlapping thatch skirts and a peak
        z0 = 1.55 + k * 0.42
        cone_rings(b, z0, [(0.0, 1.78 - k * 0.42), (0.12, 1.7 - k * 0.42), (0.45, 1.1 - k * 0.4)], 20, "Thatch", 0.07, 3.0 + k)
    cone_rings(b, 2.75, [(0.0, 0.42), (0.35, 0.0)], 10, "Thatch", 0.05, 7.0)
    for k in range(5):                                   # moss patches on the thatch
        a = R.uniform(0, 2 * math.pi)
        rock(b, (math.cos(a) * 1.25, math.sin(a) * 1.25, 1.95 + R.uniform(-0.1, 0.25)), (0.35, 0.3, 0.12), sub=1, amp=0.2, key="Moss", moss=False)
    # Round door with a wooden frame, and two glowing round windows.
    drum(b, (0, -1.5, 0.62), 0.5, 0.06, 14, 0.0, "Wood")
    b.bm.verts.ensure_lookup_table()
    door = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=14, radius1=0.55, radius2=0.55, depth=0.08,
                                 matrix=Matrix.Translation((0, -1.47, 0.62)) @ Matrix.Rotation(math.pi / 2, 4, "X"))["verts"]
    b.tag(door, "Wood")
    inner = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=14, radius1=0.44, radius2=0.44, depth=0.1,
                                  matrix=Matrix.Translation((0, -1.5, 0.62)) @ Matrix.Rotation(math.pi / 2, 4, "X"))["verts"]
    b.tag(inner, "Rock")
    for sx in (-0.85, 0.85):
        w = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=10, radius1=0.24, radius2=0.24, depth=0.12,
                                  matrix=Matrix.Translation((sx, -1.28, 1.05)) @ Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Rotation(sx * 0.5, 4, "Y"))["verts"]
        b.tag(w, "Lamp")
        fr = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=10, radius1=0.3, radius2=0.3, depth=0.06,
                                   matrix=Matrix.Translation((sx * 1.01, -1.25, 1.05)) @ Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Rotation(sx * 0.5, 4, "Y"))["verts"]
        b.tag(fr, "Wood")
    # Back window, chimney, a mushroom on the roof, a step stone and a hanging lantern.
    w = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=10, radius1=0.22, radius2=0.22, depth=0.12,
                              matrix=Matrix.Translation((0.3, 1.45, 1.0)) @ Matrix.Rotation(math.pi / 2, 4, "X"))["verts"]
    b.tag(w, "Lamp")
    drum(b, (0.75, 0.55, 2.55), 0.16, 0.9, 7, 0.2, "Stone", chip=0.03)
    mushroom(b, (-0.8, -0.6, 2.1), 0.55, 0.28, (-0.2, -0.1), "CapCyan", True, 12)
    box(b, (0, -1.9, 0.06), (0.9, 0.5, 0.14), 0.05, key="Stone", chip=0.03)
    ring_tube(b, [Vector((0.75, -1.45, 1.55)), Vector((0.75, -1.75, 1.55)), Vector((0.75, -1.75, 1.35))], [0.025, 0.025, 0.02], 4, "Wood")
    bulb(b, (0.75, -1.75, 1.22), 0.1, "Lamp")
    tuft(b, (-1.2, -1.0, 0.0), 0.4, 6)
    tuft(b, (1.3, 0.6, 0.0), 0.35, 5)

# Glowshroom stalk: unit height (base 0, top 1), radius ~0.25 at 1 m; scaled to each stalk. Rings only, so it stretches cleanly.
with Piece("Marsh", "Hero", "ShroomStalk") as b:
    pts, rad = [], []
    for k in range(9):
        t = k / 8
        pts.append(Vector((0.05 * math.sin(t * 5.0), 0.04 * math.cos(t * 4.0), t)))
        rad.append(0.25 * (1.25 - 0.35 * t) * (1.3 if k == 0 else 1.0))
    ring_tube(b, pts, rad, 12, "Stalk")
    for k in range(4):                                   # ribs up the stalk
        a = k * math.pi / 2 + 0.4
        ring_tube(b, [Vector((math.cos(a) * 0.27, math.sin(a) * 0.27, 0.0)), Vector((math.cos(a) * 0.22, math.sin(a) * 0.22, 0.6)),
                      Vector((math.cos(a) * 0.17, math.sin(a) * 0.17, 0.98))], [0.05, 0.035, 0.02], 5, "Gill")

# Glowshroom cap: radius 1, its walkable top flat at z 0 (matches the old disc's top); the dome hangs below.
with Piece("Marsh", "Hero", "ShroomCap") as b:
    cone_rings(b, -0.55, [(0.0, 0.18), (0.12, 0.7), (0.32, 0.98), (0.45, 1.04), (0.55, 1.0), (0.56, 0.0)], 22, "CapCyan", 0.025, 2.0)
    cone_rings(b, -0.56, [(0.0, 0.95), (0.02, 0.2), (0.04, 0.0)], 22, "Gill", 0.0, 2.5)          # gill underside
    for k in range(18):                                  # gill ridges
        a = 2 * math.pi * k / 18
        box(b, (math.cos(a) * 0.55, math.sin(a) * 0.55, -0.6), (0.8, 0.025, 0.05), a, key="Gill")
    for k in range(7):                                   # pale spots on the rim (kept off the flat walking top)
        a = 2 * math.pi * k / 7 + 0.3
        bulb(b, (math.cos(a) * 0.99, math.sin(a) * 0.99, -0.15), 0.09, "Stalk")

# Rock Nomad yurt (Cinder House): hide walls on a bone lattice, a striped banner-cloth roof band, bone poles through the
# smoke hole, boulders pinning the hem, a dark door flap facing -Y (Unity -Z). Built LAST so the random draws of every
# earlier piece stay exactly as they were.
with Piece("Cinder", "House", "NomadYurt") as b:
    cone_rings(b, 0.0, [(0.0, 1.55), (0.15, 1.62), (1.15, 1.6), (1.25, 1.66)], 20, "Hide", 0.03, 3.0)          # walls
    cone_rings(b, 1.2, [(0.0, 1.75), (0.12, 1.7), (0.7, 1.05), (1.05, 0.38), (1.12, 0.0)], 20, "Hide", 0.03, 4.0)  # roof
    cone_rings(b, 1.22, [(0.0, 1.78), (0.22, 1.66), (0.24, 0.0)], 20, "Cloth", 0.0, 5.0)                          # roof band
    for k in range(12):                                   # bone lattice ribs over the walls
        a = 2 * math.pi * k / 12
        ring_tube(b, [Vector((math.cos(a) * 1.64, math.sin(a) * 1.64, 0.05)), Vector((math.cos(a) * 1.67, math.sin(a) * 1.67, 1.22)),
                      Vector((math.cos(a) * 1.0, math.sin(a) * 1.0, 1.95)), Vector((math.cos(a) * 0.32, math.sin(a) * 0.32, 2.3))],
                     [0.045, 0.045, 0.035, 0.03], 4, "Bone")
    for k in range(5):                                    # poles poking out of the smoke hole
        a = 2 * math.pi * k / 5 + 0.2
        ring_tube(b, [Vector((math.cos(a) * 0.15, math.sin(a) * 0.15, 2.1)), Vector((math.cos(a) * 0.45, math.sin(a) * 0.45, 2.85))], [0.05, 0.035], 5, "Bone")
    box(b, (0, -1.6, 0.62), (0.85, 0.16, 1.2), key="Obsidian")                     # dark doorway
    for sx in (-1, 1):                                    # the rolled-up door flap and its posts
        ring_tube(b, [Vector((sx * 0.5, -1.72, 0.0)), Vector((sx * 0.5, -1.72, 1.3))], [0.06, 0.05], 5, "Bone")
    ring_tube(b, [Vector((-0.55, -1.75, 1.3)), Vector((0.55, -1.75, 1.3))], [0.11, 0.11], 7, "Cloth")
    for k in range(9):                                    # boulders pinning the hem (gaps for the door)
        a = 2 * math.pi * k / 9 + 0.35
        if abs(math.atan2(math.sin(a), math.cos(a)) + math.pi / 2) < 0.45:
            continue
        rock(b, (math.cos(a) * 1.78, math.sin(a) * 1.78, 0.12), (0.32, 0.28, 0.22), sub=1, amp=0.3, moss=False)
    box(b, (0, -2.05, 0.04), (1.3, 0.8, 0.08), key="Cloth")                          # a woven rug at the door
    bulb(b, (0.75, -1.9, 1.05), 0.12, "Lamp")                                        # a little brazier-lamp on the post

# Whisper Ring blossom tree (Sky Prop): a gnarled trunk with a root flare, four limbs, each crowned by clustered puffs
# in three pinks (deep underneath, light on top), hanging petal sprigs and a ring of fallen petals. ~4.3 m tall.
# Its own Random so nothing above changes.
_TR = random.Random(9090)
with Piece("Sky", "Prop", "BlossomTree") as b:
    for k in range(5):                                    # root flare
        a = 2 * math.pi * k / 5 + 0.4
        ring_tube(b, [Vector((math.cos(a) * 0.75, math.sin(a) * 0.75, -0.05)), Vector((math.cos(a) * 0.3, math.sin(a) * 0.3, 0.35)), Vector((0, 0, 0.9))],
                  [0.1, 0.12, 0.08], 5, "Wood")
    trunk = [Vector((0, 0, 0)), Vector((0.15, 0.05, 0.9)), Vector((-0.1, 0.0, 1.8)), Vector((0.05, 0.05, 2.4))]
    ring_tube(b, trunk, [0.3, 0.24, 0.2, 0.16], 8, "Wood")
    tips = []
    for k in range(4):
        a = 2 * math.pi * k / 4 + _TR.uniform(-0.3, 0.3)
        tip = Vector((math.cos(a) * 1.25, math.sin(a) * 1.0, 3.05 + _TR.uniform(-0.2, 0.4)))
        ring_tube(b, [trunk[-1], trunk[-1].lerp(tip, 0.5) + Vector((0, 0, 0.25)), tip], [0.13, 0.09, 0.05], 5, "Wood")
        tips.append(tip)
    tips.append(Vector((0, 0, 3.6)))
    for t in tips:                                        # puff clusters: deep underneath, mid, light on top
        for j, (dz, key, s) in enumerate(((-0.25, "BlossomDeep", 0.85), (0.05, "Foliage", 0.8), (0.4, "BlossomLight", 0.55))):
            for q in range(2 if j < 2 else 1):
                off = Vector((_TR.uniform(-0.35, 0.35), _TR.uniform(-0.35, 0.35), dz))
                ss = s * _TR.uniform(0.85, 1.1)
                mm = Matrix.Translation(t + off) @ Matrix.Diagonal((ss, ss * 0.9, ss * 0.7, 1.0))
                v = bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=mm)["verts"]
                lumpy(v, 0.18, 0.9, _TR.random() * 40)
                b.tag(v, key)
        for q in range(3):                                # hanging petal sprigs
            p = t + Vector((_TR.uniform(-0.7, 0.7), _TR.uniform(-0.7, 0.7), -0.55))
            v = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=5, radius1=0.09, radius2=0.0, depth=0.45,
                                      matrix=Matrix.Translation(p) @ Matrix.Rotation(math.pi, 4, "X") @ Matrix.Translation((0, 0, 0.22)))["verts"]
            b.tag(v, "BlossomDeep")
    for q in range(14):                                   # fallen petals on the ground
        a = _TR.uniform(0, 2 * math.pi); r = _TR.uniform(0.6, 1.9)
        box(b, (math.cos(a) * r, math.sin(a) * r, 0.02), (0.14, 0.09, 0.02), a, key="Foliage" if q % 2 else "BlossomLight")

counts = {bi: {} for bi in KCOL}
tris = {}
for bi, c in KCOL.items():
    for o in c.objects:
        role = o.name.split("_")[2]
        counts[bi][role] = counts[bi].get(role, 0) + 1
    tris[bi] = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in c.objects)
print("kits:", counts)
print("triangles per kit:", tris)
