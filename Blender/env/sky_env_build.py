"""
Bloom Beyond: Storm-Crow arena environment (Arena 1-3, Whisper-Ring). Marble ruins on floating islands over a sea
of clouds, blossom trees, gold chimes, waterfalls pouring off into the sky.

Same camera rules as the marsh set (ortho; the arena view sees x -13.2..13.2, y -3.2..11.6). Unity fog: linear
35..140 m (light, sky-blue). The Unity scene keeps the sun (16, 13, 70), the Whisper-Ring of beads, sparkles,
the bird audience and the perch pillars at x +-13.8. The crow flies up to y 7.5 around x 4: islands stay off
the middle, or high and small.

Run inside Blender:  exec(open(r"<repo>/Blender/env/sky_env_build.py").read(), {"REPO": r"<repo>"})
"""
import bpy, math, random
from mathutils import Vector, Matrix

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
R = random.Random(3137)
exec(open(REPO + r"\Blender\env\env_lib.py", encoding="utf-8").read(), globals())
scn, COL = setup_scene("BB_SkyArena_Env", "Sky")

gold_glow = mat("SKY_GoldGlow", (1.0, 0.8, 0.35), 0.4, (1.0, 0.78, 0.35), 2.5)
M = {
    "Rock":       mat("SKY_IslandRock", (0.55, 0.50, 0.62), 0.9),
    "Moss":       mat("SKY_Grass", (0.45, 0.78, 0.50), 0.9),
    "Stone":      mat("SKY_Marble", (0.90, 0.88, 0.93), 0.5),
    "Rune":       gold_glow,
    "CapCyan":    gold_glow,
    "Gold":       mat("SKY_Gold", (1.0, 0.76, 0.30), 0.35),
    "Lamp":       mat("SKY_Lantern", (1.0, 0.9, 0.6), 0.4, (1.0, 0.88, 0.55), 3.0),
    "Silhouette": mat("SKY_FarIsland", (0.62, 0.66, 0.86), 0.9),
    "Foliage":    mat("SKY_Blossom", (0.98, 0.62, 0.78), 0.8),
    "Wood":       mat("SKY_Wood", (0.45, 0.30, 0.20), 0.9),
    "Cloud":      mat("SKY_Cloud", (0.97, 0.97, 1.0), 0.95),
    "CloudShade": mat("SKY_CloudShade", (0.80, 0.84, 0.97), 0.95),
    "CloudDeep":  mat("SKY_CloudDeep", (0.60, 0.68, 0.90), 0.95),     # the cloud sea behind the stage: bluer, so white fighters stand out
    "Water":      mat("SKY_Waterfall", (0.82, 0.93, 1.0), 0.2, (0.6, 0.8, 1.0), 0.6),
}


def blossom_tree(b, base, height, crown):
    """A twisty trunk with a few branches, each ending in a pink blossom puff."""
    base = Vector(base)
    top = base + Vector((R.uniform(-0.3, 0.3) * height, 0, height))
    mid = base.lerp(top, 0.5) + Vector((R.uniform(-0.25, 0.25) * height, 0, 0))
    ring_tube(b, [base, mid, top], [crown * 0.14, crown * 0.1, crown * 0.06], 6, "Wood")
    for k in range(4):
        a = R.uniform(0, 2 * math.pi)
        tip = top + Vector((math.cos(a) * crown * 0.7, math.sin(a) * crown * 0.4, R.uniform(-0.1, 0.35) * crown))
        ring_tube(b, [mid.lerp(top, 0.7), tip], [crown * 0.05, crown * 0.03], 5, "Wood")
        s = crown * R.uniform(0.4, 0.6)
        m = Matrix.Translation(tip - b.center) @ Matrix.Diagonal((s, s * 0.85, s * 0.75, 1.0))
        v = bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"]
        lumpy(v, 0.14, 0.6, R.random() * 40)
        b.tag(v, "Foliage")


def colonnade(b, start, count, spacing, h, r=0.22, roof=True):
    """A row of marble columns, some fallen short, with a broken entablature on the standing ones."""
    p = Vector(start)
    tops = []
    for k in range(count):
        q = p + Vector((k * spacing, 0, 0))
        hh = h if R.random() > 0.3 else h * R.uniform(0.3, 0.7)
        pillar(b, q, hh, r, 10, broken=hh < h, key="Stone")
        if hh >= h:
            tops.append(q)
            box(b, q + Vector((0, 0, h + 0.1)), (r * 2.8, r * 2.8, 0.2), key="Gold")
    if roof:
        for a, c in zip(tops, tops[1:]):
            if (c - a).length < spacing * 1.5:
                box(b, (a + c) / 2 + Vector((0, 0, h + 0.38)), ((c - a).length + r * 2.6, r * 2.4, 0.36), key="Stone", chip=0.03)


# ============================================================================ FOREGROUND
FG = COL["Foreground"]
b = Builder("FG_CloudBank", FG, (0, -2.7, -1.0), ["Cloud", "CloudShade", "Stone"])
x = -19.0
while x < 19.0:
    w = R.uniform(2.2, 3.4)
    top = -0.6 if abs(x) < 12 else R.uniform(0.0, 1.0)
    cloud(b, (x + w / 2, -2.6 - R.uniform(0, 0.6), top - 0.55), (w, 0.9, 0.9), puffs=4, key="Cloud", shade_key="CloudShade")
    x += w * 0.7
for px in (-9.0, -3.5, 5.0, 10.0):   # marble fragments resting in the cloud
    box(b, (px, -2.5, -0.45), (R.uniform(0.5, 0.9), 0.4, 0.3), R.uniform(-0.6, 0.6), (R.uniform(-0.3, 0.3), 0.1), key="Stone", chip=0.04)
b.done()

for i, s in enumerate((-1, 1)):
    b = Builder(f"FG_Balustrade_{'L' if s < 0 else 'R'}", FG, (s * 16, -2.9, 0), ["Stone", "Gold", "Cloud", "CloudShade", "Moss"])
    box(b, (s * 16.5, -2.9, -0.2), (5.5, 1.0, 0.5), key="Stone", chip=0.03)
    for k in range(9):
        if R.random() < 0.25:
            continue
        drum(b, (s * (14.1 + k * 0.55), -2.9, 0.4), 0.11, 0.7, 8, 0.0, "Stone")
    box(b, (s * 16.5, -2.9, 0.82), (5.2, 0.45, 0.16), 0, (0, s * 0.04), key="Stone", chip=0.02)
    pillar(b, (s * 18.6, -3.0, 0.0), 5.0, 0.35, 10, broken=True)
    box(b, (s * 18.6, -3.0, 5.0), (1.0, 1.0, 0.22), key="Gold")
    cloud(b, (s * 15.8, -3.4, -0.6), (4.5, 0.8, 1.0), puffs=5, key="Cloud", shade_key="CloudShade")
    tuft(b, (s * 14.4, -2.7, 0.05), 0.35, 5)
    tuft(b, (s * 17.2, -2.7, 0.05), 0.3, 5)
    b.done()

# ============================================================================ MIDGROUND
MG = COL["Midground"]
# The sea of clouds the islands float over.
b = Builder("MG_CloudSea", MG, (0, 18, -0.5), ["CloudShade", "CloudDeep"])
for _ in range(16):
    px = R.uniform(-22, 22)
    cloud(b, (px, R.uniform(7, 32), R.uniform(-2.1, -1.0)), (R.uniform(4, 7), 2.4, 1.1), puffs=5, key="CloudShade", shade_key="CloudDeep")
b.done()

islands = ((-11.5, 13, 4.8, 2.6, "temple"), (12.2, 17, 6.2, 3.0, "dome"), (-17.0, 22, 8.4, 2.2, "tree"),
           (17.5, 11, 2.6, 1.8, "tree"), (-6.5, 27, 9.6, 1.3, "chimes"), (7.0, 29, 10.4, 1.1, "chimes"))
for i, (cx, cy, cz, r, kind) in enumerate(islands):
    b = Builder(f"MG_Island_{i + 1:02d}", MG, (cx, cy, cz), ["Rock", "Moss", "Stone", "Gold", "Wood", "Foliage", "Water", "Rune"])
    island(b, (cx, cy, cz), r, r * 0.95)
    if kind == "temple":
        colonnade(b, (cx - r * 0.7, cy + 0.3, cz + 0.1), 4, r * 0.46, 2.2)
        blossom_tree(b, (cx + r * 0.55, cy - 0.4, cz + 0.05), 1.6, 1.0)
    elif kind == "dome":
        dome_temple(b, (cx, cy + 0.2, cz + 0.05), r * 0.42, 1.5)
        blossom_tree(b, (cx - r * 0.7, cy - 0.3, cz + 0.05), 1.3, 0.8)
    elif kind == "tree":
        blossom_tree(b, (cx, cy, cz + 0.05), r * 0.9, r * 0.6)
        pillar(b, (cx + r * 0.5, cy - 0.3, cz + 0.05), r * 0.5, 0.15, 8, broken=True)
    else:
        chimes(b, (cx, cy - 0.2, cz - r * 1.2), 3, 0.45)
    if kind in ("temple", "dome", "tree") and r > 2:   # a waterfall pouring off the edge into the clouds
        wx = cx + r * R.uniform(-0.5, 0.5)
        strip(b, (wx, cy - r * 0.95, cz), (wx, cy - r * 0.95, cz - 4.5), 0.35, "Water", wobble=0.05)
    for k in range(3):   # gold inlay band around the rock
        a = -math.pi / 2 + (k - 1) * 0.45
        box(b, (cx + math.cos(a) * r * 0.78, cy + math.sin(a) * r * 0.78, cz - 0.35), (r * 0.3, 0.04, 0.06), a + math.pi / 2, key="Rune")
    b.done()

# Floating stair fragments drifting between the islands.
b = Builder("MG_FloatingStairs", MG, (-7, 20, 3), ["Stone", "Gold"])
stairs(b, (-8.6, 20, 1.6), 6, 1.2, 0.15)
stairs(b, (6.8, 22, 2.8), 4, 1.0, math.pi - 0.2)
b.done()

# A colonnade half-sunk in the clouds, behind the stage.
for i, (sx, cy) in enumerate(((-12.0, 24), (5.5, 26))):
    b = Builder(f"MG_SunkColonnade_{i + 1:02d}", MG, (sx + 3, cy, -0.5), ["Stone", "Gold", "Rock", "Moss"])
    colonnade(b, (sx, cy, -0.8), 6, 1.25, 3.0 if i == 0 else 2.4, 0.26)
    b.done()

# ============================================================================ BACKGROUND
BG = COL["Background"]
b = Builder("BG_FarIslands", BG, (0, 50, 4), ["Silhouette", "Water", "CapCyan"])
M_far = M["Silhouette"]
for (cx, cy, cz, r) in ((-22, 46, 5.5, 4.2), (-8, 56, 9.5, 2.0), (24, 52, 4.5, 4.4), (2, 62, 2.0, 2.8), (-32, 60, 3, 3.2), (34, 48, 8, 2.4)):
    v = island(b, (cx, cy, cz), r, r * 0.85, top_key="Silhouette", key="Silhouette")
    if r > 3:
        tower(b, (cx + r * 0.3, cy, cz), r * 1.3, r * 0.16)
        dome_temple(b, (cx - r * 0.35, cy, cz), r * 0.25, r * 0.3, key="Silhouette", roof_key="Silhouette")
        strip(b, (cx - r * 0.6, cy - r, cz), (cx - r * 0.6, cy - r, cz - 6), 0.4, "Water", wobble=0.1)
b.done()

b = Builder("BG_CloudBanks", BG, (0, 45, -1), ["CloudShade", "CloudDeep"])
for k in range(12):
    cloud(b, (-50 + k * 9 + R.uniform(-2, 2), R.uniform(40, 58), R.uniform(-3.4, -2.2)), (R.uniform(10, 15), 4, R.uniform(2.2, 3.2)), puffs=6, key="CloudShade", shade_key="CloudDeep")
b.done()

# ============================================================================ LIGHTING_REF
LR = preview(scn, COL, "Sky", (0.5, 0.72, 0.95), 35, 140, (45, 20), (1.0, 0.96, 0.88), 3.0)
ref = Builder("REF_Stage", LR, (0, 0.5, -1.5), ["Cloud", "Lamp", "Stone"])
box(ref, (0, 0.5, -0.12), (30, 4.4, 0.24), key="Cloud")
bulb(ref, (16, 70, 13), 3.5, "Lamp")
for s in (-1, 1):
    drum(ref, (s * 13.8, 0.8, 2.5), 0.6, 8, 10, 0.0, "Stone")
ref.done()
report(COL, "sky env")
