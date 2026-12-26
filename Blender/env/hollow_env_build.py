"""
Bloom Beyond: Hollow-Warden arena environment (Arena F, Hollow Core). A crystal cavern-void: obsidian ruins
veined with violet light, crystal forests, floating rock with chains, a broken ring of stones framing the
dim Star-Heart.

Same camera rules as the marsh set (ortho; the arena view sees x -13.2..13.2, y -3.2..11.6). Unity fog: linear
30..110 m. The Unity scene keeps the Star-Heart sphere (0, 8, 70) r 17, the three Power-Core pedestals at
z 9 (x -8, 0, 8), motes, the moth and the stage's wall crystals. The Warden floats around (3, 5.8).

Run inside Blender:  exec(open(r"<repo>/Blender/env/hollow_env_build.py").read(), {"REPO": r"<repo>"})
"""
import bpy, math, random
from mathutils import Vector, Matrix

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
R = random.Random(4141)
exec(open(REPO + r"\Blender\env\env_lib.py", encoding="utf-8").read(), globals())
scn, COL = setup_scene("BB_HollowArena_Env", "Hollow")

M = {
    "Rock":          mat("HOL_Obsidian", (0.08, 0.06, 0.12), 0.3),
    "Moss":          mat("HOL_CrystalDust", (0.35, 0.25, 0.60), 0.6),
    "Stone":         mat("HOL_RuinStone", (0.22, 0.20, 0.30), 0.8),
    "Rune":          mat("HOL_Vein", (0.6, 0.35, 1.0), 0.4, (0.65, 0.35, 1.0), 4.0),
    "CapCyan":       mat("HOL_CyanGlow", (0.35, 0.85, 1.0), 0.4, (0.35, 0.85, 1.0), 4.0),
    "Crystal":       mat("HOL_Crystal", (0.50, 0.38, 0.85), 0.15, (0.25, 0.12, 0.45), 0.8),
    "CrystalBright": mat("HOL_CrystalGlow", (0.85, 0.6, 1.0), 0.15, (0.85, 0.55, 1.0), 3.0),
    "Silhouette":    mat("HOL_Spire", (0.10, 0.07, 0.18), 0.6),
    "Lamp":          mat("HOL_Lamp", (0.7, 0.9, 1.0), 0.4, (0.6, 0.9, 1.0), 3.0),
    "Metal":         mat("HOL_Chain", (0.20, 0.20, 0.25), 0.4),
}


def chain(b, top, length, links=None):
    """A hanging chain of alternating flat links."""
    t = Vector(top)
    n = links or max(3, int(length / 0.28))
    for k in range(n):
        c = t - Vector((0, 0, k * 0.28 + 0.14))
        rot = (k % 2) * math.pi / 2
        m = Matrix.Translation(c - b.center) @ Matrix.Rotation(rot, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X")
        v = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=6, radius1=0.1, radius2=0.1, depth=0.04, matrix=m @ Matrix.Diagonal((0.7, 1.4, 1, 1)))["verts"]
        b.tag(v, "Metal")


# ============================================================================ FOREGROUND
FG = COL["Foreground"]
lip = Builder("FG_ObsidianLip", FG, (0, -2.5, -0.9), ["Rock", "Moss", "Rune", "Crystal"])
x = -19.0
while x < 19.0:
    w = R.uniform(1.0, 1.8)
    top = R.uniform(-0.55, -0.15)
    rock(lip, (x + w / 2, -2.3 - R.uniform(0, 0.4), top - 0.45), (w * 0.6, R.uniform(0.45, 0.7), 0.55), sub=2, amp=0.35)
    if R.random() < 0.5:
        box(lip, (x + w, -2.95, top - 0.45), (R.uniform(0.3, 0.7), 0.04, 0.04), R.uniform(-0.3, 0.3), (0, R.uniform(-0.6, 0.6)), key="Rune")
    if R.random() < 0.3 and abs(x) < 12:
        crystal_cluster(lip, (x + w * 0.5, -2.8, top - 0.6), 0.5, 0.08, 3)
    x += w * R.uniform(0.75, 0.95)
lip.done()

for i, (cx, h) in enumerate(((-16.6, 5.5), (-13.4, 3.4), (13.6, 3.8), (16.8, 6.2))):
    b = Builder(f"FG_CrystalCluster_{i + 1:02d}", FG, (cx, -2.9, -0.5), ["Crystal", "CrystalBright", "Rock", "Moss"])
    rock(b, (cx, -2.9, -0.5), (1.4, 0.9, 0.7), sub=2, amp=0.3)
    crystal_cluster(b, (cx, -2.9, -0.2), h, 0.42, 7, key="Crystal" if i % 2 else "CrystalBright")
    crystal_cluster(b, (cx + R.uniform(-1.2, 1.2), -3.2, -0.3), h * 0.4, 0.2, 4)
    b.done()

# ============================================================================ MIDGROUND
MG = COL["Midground"]
# Ragged obsidian plateaus for everything to stand on (the stage floats over the void otherwise).
b = Builder("MG_Plateaus", MG, (0, 18, -1.0), ["Rock", "Moss", "Rune"])
for _ in range(18):
    px, py = R.uniform(-22, 22), R.uniform(5, 32)
    s = R.uniform(1.8, 3.6)
    rock(b, (px, py, -1.3), (s, s * 0.8, 0.7), sub=2, amp=0.25)
    if R.random() < 0.6:
        box(b, (px, py - s * 0.75, -0.95), (s * 0.7, 0.04, 0.04), R.uniform(-0.3, 0.3), key="Rune")
b.done()

# Crystal forests either side.
for i, (cx, cy, h, n) in enumerate(((-10.5, 14, 4.5, 3), (11.0, 16, 5.0, 3), (-16.5, 24, 6.5, 4), (17.5, 22, 6.0, 4), (-5.0, 28, 3.2, 2), (5.5, 30, 3.6, 2))):
    b = Builder(f"MG_CrystalGrove_{i + 1:02d}", MG, (cx, cy, -0.6), ["Crystal", "CrystalBright", "Rock", "Moss"])
    for k in range(n):
        crystal_cluster(b, (cx + R.uniform(-1.8, 1.8), cy + R.uniform(-1.2, 1.2), -0.7), h * R.uniform(0.6, 1.0), 0.3 * h / 4, 6,
                        key="CrystalBright" if k == 0 else "Crystal")
    rock(b, (cx, cy, -0.8), (2.0, 1.6, 0.5), sub=2, amp=0.3)
    b.done()

# Broken obsidian pillars banded with glowing glyphs (the old wardens' hall).
for i, (cx, cy, h) in enumerate(((-7.2, 16, 4.2), (-13.0, 19, 5.5), (7.8, 18, 3.6), (13.5, 13, 5.0), (-2.5, 22, 2.4), (2.8, 24, 2.8))):
    b = Builder(f"MG_WardenPillar_{i + 1:02d}", MG, (cx, cy, -0.6), ["Stone", "Rune", "Moss", "Crystal"])
    pillar(b, (cx, cy, -0.6), h, 0.38, 8, broken=True)
    runes(b, (cx, cy, -0.6), h, 0.38, 3)
    if i % 2 == 0:
        crystal_cluster(b, (cx + 0.5, cy - 0.3, -0.6), 1.1, 0.12, 4)
    b.done()

# Floating rock chunks, crystals growing from them, chains hanging off (things the Warden tore loose).
for i, (cx, cy, cz, r) in enumerate(((-11.5, 18, 7.8, 1.4), (12.5, 20, 8.6, 1.6), (-16.0, 13, 5.2, 0.9), (16.5, 15, 4.6, 1.0), (-6.5, 26, 9.6, 0.8), (8.0, 27, 10.2, 0.7))):
    b = Builder(f"MG_FloatingRock_{i + 1:02d}", MG, (cx, cy, cz), ["Rock", "Moss", "Rune", "Crystal", "CrystalBright", "Metal"])
    shard(b, (cx, cy, cz), r)
    crystal_cluster(b, (cx, cy, cz + r * 0.05), r * 2.3, r * 0.3, 6, key="CrystalBright" if i < 2 else "Crystal", spread=1.3)
    for s in (-1, 1):   # little satellite shards drifting alongside
        shard(b, (cx + s * r * R.uniform(1.4, 2.0), cy + R.uniform(-0.5, 0.5), cz + R.uniform(-0.8, 0.6)), r * R.uniform(0.25, 0.4), glow=False)
    chain(b, (cx + r * 0.4, cy - r * 0.3, cz - r * 0.9), r * 2.2)
    b.done()

# Glowing pools in the plateaus.
b = Builder("MG_GlowPools", MG, (0, 20, -0.55), ["CapCyan", "Rock"])
for (px, py, r) in ((-9.0, 10.5, 1.0), (9.5, 12, 0.8), (-3.5, 18, 0.7), (4.0, 20, 0.9), (-14, 27, 1.2), (14, 26, 1.1)):
    drum(b, (px, py, -0.58), r, 0.05, 14, 0.0, "CapCyan")
    for k in range(6):
        a = 2 * math.pi * k / 6
        rock(b, (px + math.cos(a) * r * 1.05, py + math.sin(a) * r * 0.9, -0.55), (0.25, 0.22, 0.15), sub=1, amp=0.3, moss=False)
b.done()

# ============================================================================ BACKGROUND
BG = COL["Background"]
b = Builder("BG_CrystalSpires", BG, (0, 48, 0), ["Silhouette", "Crystal", "Rune"])
for px in (-38, -31, -25, -19, -15, 15, 20, 26, 32, 39):
    h = R.uniform(9, 19) * (0.7 if abs(px) < 20 else 1.0)
    crystal(b, (px + R.uniform(-1.5, 1.5), R.uniform(40, 54), -1.5), h, R.uniform(1.2, 2.2), (R.uniform(-0.12, 0.12), R.uniform(-0.15, 0.15)), key="Silhouette")
    if R.random() < 0.6:
        crystal(b, (px + R.uniform(-3, 3), R.uniform(40, 54), -1.5), h * 0.5, 0.9, (R.uniform(-0.3, 0.3), R.uniform(-0.3, 0.3)), key="Crystal")
b.done()

# A broken ring of floating stones framing the Star-Heart (r 17 at z 70, centre y 8): ring radius 19.5, gaps.
b = Builder("BG_StarRing", BG, (0, 58, 8), ["Stone", "Rune"])
n = 28
for k in range(n):
    if k in (3, 4, 11, 17, 18, 19, 24):
        continue
    a = 2 * math.pi * k / n
    c = Vector((math.cos(a) * 19.5, 58, 8 + math.sin(a) * 19.5))
    box(b, c, (2.6, 1.6, 1.4), 0.0, (0.0, -a + R.uniform(-0.15, 0.15)), key="Stone", chip=0.1)
    if k % 3 == 0:
        box(b, c + Vector((0, -0.85, 0)), (1.4, 0.05, 0.12), 0.0, (0.0, -a), key="Rune")
b.done()

b = Builder("BG_FloatingIsles", BG, (0, 50, 6), ["Silhouette", "Crystal"])
for (cx, cy, cz, r) in ((-24, 44, 9, 3.0), (27, 46, 7, 3.4), (-30, 56, 4, 2.4), (33, 58, 10, 2.0)):
    island(b, (cx, cy, cz), r, r * 1.1, top_key="Silhouette", key="Silhouette")
    crystal_cluster(b, (cx, cy, cz), r * 1.2, r * 0.15, 5)
b.done()

# ============================================================================ LIGHTING_REF
LR = preview(scn, COL, "Hollow", (0.05, 0.03, 0.09), 30, 110, (40, 15), (0.8, 0.75, 1.0), 1.4,
             (((-8, -3, 4), (0.7, 0.5, 1.0), 600), ((8, -3, 4), (0.6, 0.6, 1.0), 600)))
ref = Builder("REF_Stage", LR, (0, 0.5, -1.5), ["Stone", "Rune", "CapCyan"])
box(ref, (0, 0.5, -1.5), (30, 5, 3), key="Stone")
bulb(ref, (0, 70, 8), 17, "Rune")
for px in (-8, 0, 8):
    drum(ref, (px, 9, 0.8), 0.6, 1.6, 10, 0.0, "Stone"); bulb(ref, (px, 9, 2.4), 0.5, "CapCyan")
ref.done()
report(COL, "hollow env")
