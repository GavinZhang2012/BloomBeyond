"""
Bloom Beyond: Magma-Beetle arena environment (Arena 1-2, Cinder). Basalt canyon, lava river, a smoking volcano.

Same camera rules as the marsh set (ortho, Unity camera at (0, 4.2, -30), sees x -13.2..13.2, y -3.2..11.6; in play
it zooms 1.6x on the player). Unity fog: linear 30..100 m from the camera. The Unity scene keeps its lava river
plane (y -0.5, z 5..55), the two moons (-12, 11, 40) and (15, 12.5, 42), embers and smoke.

  Foreground   z -3.6 .. -2.1   ash-dusted basalt lip with glowing cracks, framing column clusters at |x| > 12.
  Midground    z  5 .. 30       organ-pipe basalt, rocks in the lava, nomad shrines with braziers, a fossil ribcage,
                                cooled flows with glowing seams, obsidian spikes. Low in |x| < 6 (the beetle reads).
  Background   z 38 .. 60       canyon walls with lava falls, basalt needles, a natural arch, the volcano.

Run inside Blender:  exec(open(r"<repo>/Blender/env/cinder_env_build.py").read(), {"REPO": r"<repo>"})
"""
import bpy, math, random
from mathutils import Vector

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
R = random.Random(2112)
exec(open(REPO + r"\Blender\env\env_lib.py", encoding="utf-8").read(), globals())
scn, COL = setup_scene("BB_CinderArena_Env", "Cinder")

lava_glow = mat("CIN_LavaGlow", (0.9, 0.3, 0.05), 0.5, (1.0, 0.38, 0.06), 6.0)
M = {
    "Rock":       mat("CIN_Basalt", (0.10, 0.08, 0.08), 0.8),
    "Moss":       mat("CIN_Ash", (0.38, 0.30, 0.27), 0.95),          # ash settles on every up-facing ledge
    "Stone":      mat("CIN_ForgeStone", (0.30, 0.21, 0.18), 0.85),   # worked stone of the nomad shrines
    "Rune":       lava_glow,                                         # cracks and seams
    "CapCyan":    lava_glow,                                         # (the tower helper's window)
    "Lamp":       mat("CIN_Brazier", (0.9, 0.6, 0.3), 0.4, (1.0, 0.62, 0.2), 4.0),
    "Silhouette": mat("CIN_Cliff", (0.20, 0.10, 0.10), 0.9),
    "Lava":       mat("CIN_Lava", (1.0, 0.45, 0.08), 0.3, (1.0, 0.5, 0.1), 8.0),
    "Obsidian":   mat("CIN_Obsidian", (0.05, 0.04, 0.07), 0.15),
    "Bone":       mat("CIN_Bone", (0.66, 0.58, 0.47), 0.8),
    "Cloth":      mat("CIN_Banner", (0.55, 0.16, 0.08), 0.9),
}

# ============================================================================ FOREGROUND
FG = COL["Foreground"]
lip = Builder("FG_BasaltLip", FG, (0, -2.5, -0.9), ["Rock", "Moss", "Rune"])
x = -19.0
while x < 19.0:
    w = R.uniform(1.0, 1.8)
    top = R.uniform(-0.55, -0.15)
    rock(lip, (x + w / 2, -2.3 - R.uniform(0, 0.4), top - 0.45), (w * 0.6, R.uniform(0.45, 0.7), 0.55), sub=2, amp=0.3)
    if R.random() < 0.55:   # a glowing crack in the gap between stones
        box(lip, (x + w, -2.95, top - 0.4 - R.uniform(0, 0.3)), (0.05, 0.04, R.uniform(0.3, 0.6)), 0, (0, R.uniform(-0.5, 0.5)), key="Rune")
    x += w * R.uniform(0.75, 0.95)
lip.done()

for i, (cx, h, n) in enumerate(((-16.8, 6.0, 9), (-13.6, 3.6, 6), (13.8, 4.2, 7), (16.9, 6.5, 10))):
    b = Builder(f"FG_ColumnCluster_{i + 1:02d}", FG, (cx, -2.9, -0.6), ["Rock", "Moss", "Rune", "Obsidian"])
    hex_columns(b, (cx, -2.9, -0.6), n, h, r=0.38, spread=1.4)
    rock(b, (cx + R.uniform(-1, 1), -3.1, -0.5), (1.1, 0.7, 0.6), sub=2, amp=0.3)
    crystal_cluster(b, (cx - math.copysign(1.2, cx), -3.2, -0.4), 1.3, 0.16, 4, key="Obsidian")
    box(b, (cx, -3.35, h * 0.35), (0.04, 0.03, h * 0.5), 0, (0, 0.05), key="Rune")
    b.done()

for i, cx in enumerate((-8.4, -2.6, 4.2, 9.6)):   # low stuff in the middle: tops stay under the floor line
    b = Builder(f"FG_LowBasalt_{i + 1:02d}", FG, (cx, -2.8, -1.3), ["Rock", "Moss", "Rune"])
    hex_columns(b, (cx, -2.8, -1.4), R.randint(3, 5), 1.15, r=0.3, spread=0.8)
    if i % 2 == 0:   # a little vent with lava at its mouth
        rock(b, (cx + 1.2, -3.0, -0.75), (0.45, 0.4, 0.35), sub=2, amp=0.3)
        bulb(b, (cx + 1.2, -3.05, -0.42), 0.13, "Rune")
    b.done()

# ============================================================================ MIDGROUND
MG = COL["Midground"]
# Organ-pipe basalt: big column stacks at the sides, a glowing crack running up each.
for i, (cx, cy, h, n) in enumerate(((-13.5, 14, 8.5, 19), (-9.2, 22, 6.0, 12), (10.0, 18, 7.0, 14), (14.6, 11, 9.0, 19), (-17.5, 26, 7.5, 12), (18.0, 24, 6.5, 12))):
    b = Builder(f"MG_OrganPipes_{i + 1:02d}", MG, (cx, cy, -0.5), ["Rock", "Moss", "Rune", "Lava"])
    hex_columns(b, (cx, cy, -0.6), n, h, r=0.55, spread=2.6)
    strip(b, (cx + R.uniform(-0.8, 0.8), cy - 2.1, h * 0.75), (cx + R.uniform(-0.6, 0.6), cy - 2.1, -0.5), 0.16, "Lava", wobble=0.08)
    rock(b, (cx + R.uniform(-2, 2), cy - 1.6, -0.4), (1.3, 1.0, 0.7), sub=2, amp=0.3)
    b.done()

# Rocks standing in the lava (low near the middle), each with a molten rim at the waterline.
b = Builder("MG_LavaRocks", MG, (0, 12, -0.5), ["Rock", "Moss", "Rune"])
for _ in range(26):
    px = R.uniform(-20, 20)
    py = R.uniform(5, 30)
    s = R.uniform(0.5, 1.6) if abs(px) < 7 else R.uniform(0.9, 2.6)
    rock(b, (px, py, -0.5 + s * 0.2), (s, s * 0.8, s * (0.45 if abs(px) < 7 else 0.75)), sub=2, amp=0.32)
    drum(b, (px, py, -0.47), s * 0.95, 0.06, 10, 0.0, "Rune")
b.done()

# Cooled lava flows: wide dark slabs with glowing seams.
for i, (cx, cy) in enumerate(((-6.0, 9), (5.5, 13), (-2.0, 19), (7.5, 25))):
    b = Builder(f"MG_CooledFlow_{i + 1:02d}", MG, (cx, cy, -0.5), ["Rock", "Moss", "Rune"])
    for k in range(5):
        rock(b, (cx + (k - 2) * 1.3 + R.uniform(-0.3, 0.3), cy + R.uniform(-0.6, 0.6), -0.48), (1.0, 0.9, 0.16), sub=2, amp=0.2, moss=False)
    for k in range(4):
        box(b, (cx + (k - 1.5) * 1.3, cy - 0.9, -0.38), (R.uniform(0.5, 0.9), 0.05, 0.035), R.uniform(-0.4, 0.4), key="Rune")
    b.done()

# Nomad shrines on ash mounds: a ring of standing stones, two braziers and a banner pole.
for i, (cx, cy) in enumerate(((-8.6, 8.0), (8.8, 7.5))):
    b = Builder(f"MG_NomadShrine_{i + 1:02d}", MG, (cx, cy, -0.5), ["Rock", "Moss", "Stone", "Lamp", "Cloth", "Rune"])
    rock(b, (cx, cy, -0.6), (2.4, 1.8, 0.55), sub=3, amp=0.15)
    for k in range(6):
        a = 2 * math.pi * k / 6 + 0.3
        hh = R.uniform(0.7, 1.3)
        box(b, (cx + math.cos(a) * 1.6, cy + math.sin(a) * 1.1, -0.1 + hh / 2), (0.32, 0.26, hh), a, (R.uniform(-0.08, 0.08), 0), key="Stone", chip=0.04)
    for s in (-1, 1):
        stone_lantern(b, (cx + s * 0.75, cy - 0.7, -0.1), 0.9)
    pole_top = Vector((cx - 0.2, cy + 0.4, 2.4))
    ring_tube(b, [Vector((cx - 0.2, cy + 0.4, -0.1)), pole_top], [0.05, 0.04], 6, "Stone")
    box(b, pole_top + Vector((0.42 * (1 if cx < 0 else -1), 0, -0.45)), (0.8, 0.03, 0.75), 0, (0, 0), key="Cloth")
    b.done()

# A fossil: the ribcage of something enormous half-sunk in the lava, spine running AWAY from the camera so the
# ribs read as a row of arches (left of centre, behind the fighters).
b = Builder("MG_FossilRibs", MG, (-7.5, 21, -0.5), ["Bone", "Rune"])
spine = [Vector((-7.5 + math.sin(k * 0.4) * 0.3, 16 + k * 1.2, -0.3 + math.sin(k / 8 * math.pi) * 0.5)) for k in range(9)]
ring_tube(b, spine, [0.22] * len(spine), 8, "Bone")
for k in range(1, 8):
    root = spine[k]
    hh = 2.8 * math.sin(k / 8 * math.pi) + 0.5
    wide = 1.2 + 1.1 * math.sin(k / 8 * math.pi)
    for side in (-1, 1):
        if k == 6 and side > 0:
            continue                      # one rib broken off...
        pts = [root + Vector((side * wide * math.sin(t * math.pi * 0.6), -0.15 * t, hh * math.sin(t * math.pi * 0.85))) for t in (0, 0.2, 0.4, 0.6, 0.8, 1.0)]
        ring_tube(b, pts, [0.15, 0.13, 0.11, 0.09, 0.07, 0.04], 6, "Bone")
ring_tube(b, [Vector((-5.6, 22.5, -0.45)), Vector((-4.4, 22.3, -0.35)), Vector((-3.6, 22.0, -0.42))], [0.1, 0.08, 0.05], 6, "Bone")   # ...lying here
skull = spine[0] + Vector((0.1, -1.1, 0.2))
rock(b, skull, (0.95, 1.1, 0.6), sub=2, amp=0.15, key="Bone", moss=False)
for s in (-1, 1):
    bulb(b, skull + Vector((s * 0.38, -0.85, 0.18)), 0.12, "Rune")    # embers glowing in the eye sockets
    ring_tube(b, [skull + Vector((s * 0.6, -0.2, 0.4)), skull + Vector((s * 1.3, -0.4, 1.3)), skull + Vector((s * 1.2, -0.9, 2.0))], [0.14, 0.09, 0.03], 6, "Bone")   # horns
b.done()

# Stepping stones: a causeway of hex column tops crossing the lava (the nomads' path).
b = Builder("MG_Causeway", MG, (0, 15, -0.5), ["Rock", "Moss", "Rune"])
x = -11.0
while x < 11.0:
    hex_columns(b, (x, 15 + math.sin(x * 0.4) * 1.2, -0.7), R.randint(1, 3), R.uniform(0.7, 1.1), r=0.42, spread=0.6)
    x += R.uniform(1.1, 1.6)
b.done()

# Mid-height basalt stacks either side of the centre (behind the fight, well under the moons).
for i, (cx, cy, h) in enumerate(((-4.2, 27, 3.2), (4.8, 26, 2.6), (-1.5, 31, 2.0))):
    b = Builder(f"MG_BasaltStack_{i + 1:02d}", MG, (cx, cy, -0.5), ["Rock", "Moss", "Rune"])
    hex_columns(b, (cx, cy, -0.6), 7, h, r=0.45, spread=1.4)
    box(b, (cx + 0.2, cy - 0.85, h * 0.45), (0.04, 0.03, h * 0.6), 0, (0, 0.08), key="Rune")
    b.done()

# Nomad lantern lines strung between the big organ pipes.
b = Builder("MG_LanternLines", MG, (0, 16, 4), ["Stone", "Lamp"])
for (x0, y0, z0), (x1, y1, z1) in (((-13.5, 12.6, 6.5), (-9.2, 20.4, 4.8)), ((10.0, 16.4, 5.6), (14.6, 9.5, 7.2))):
    p0, p1 = Vector((x0, y0, z0)), Vector((x1, y1, z1))
    pts = [p0.lerp(p1, t) - Vector((0, 0, 1.1 * math.sin(t * math.pi))) for t in (0, 0.2, 0.4, 0.6, 0.8, 1.0)]
    ring_tube(b, pts, [0.02] * 6, 3, "Stone")
    for t in (0.25, 0.5, 0.75):
        q = p0.lerp(p1, t) - Vector((0, 0, 1.1 * math.sin(t * math.pi) + 0.25))
        ring_tube(b, [q + Vector((0, 0, 0.25)), q + Vector((0, 0, 0.1))], [0.01, 0.01], 3, "Stone")
        box(b, q, (0.16, 0.16, 0.2), key="Lamp")
b.done()

# Obsidian spikes.
for i, (cx, cy, h) in enumerate(((-11.0, 9.5, 2.4), (12.0, 15.5, 2.8), (-4.5, 27, 2.0), (6.5, 29, 2.6))):
    b = Builder(f"MG_ObsidianSpikes_{i + 1:02d}", MG, (cx, cy, -0.5), ["Obsidian", "Rock", "Moss"])
    crystal_cluster(b, (cx, cy, -0.5), h, 0.3, 6, key="Obsidian")
    rock(b, (cx, cy, -0.5), (0.8, 0.7, 0.35), sub=2, amp=0.3)
    b.done()

# ============================================================================ BACKGROUND
BG = COL["Background"]
for side in (-1, 1):
    b = Builder(f"BG_Canyon_{'L' if side < 0 else 'R'}", BG, (side * 30, 46, -0.5), ["Silhouette", "Lava", "Rock"])
    x = 10.0
    while x < 58:
        w = R.uniform(6, 10)
        h = R.uniform(9, 17) * (0.75 if x < 16 else 1.0)
        y = R.uniform(40, 52)
        cliff(b, (side * (x + w / 2), y, -0.6), w, R.uniform(5, 8), h)
        if R.random() < 0.55:   # a lava fall down the face
            fx = side * (x + w * R.uniform(0.3, 0.7))
            strip(b, (fx, y - 4.2, h * 0.85), (fx, y - 4.2, -0.5), R.uniform(0.22, 0.4), "Lava", wobble=0.15)
        x += w * R.uniform(0.7, 0.9)
    b.done()

b = Builder("BG_Volcano", BG, (2, 58, -0.5), ["Silhouette", "Lava"])
cone_peak(b, (2, 58, -0.6), 12.5, 10.0, crater_key="Lava")
for k in range(4):   # molten rivulets running down from the crater
    a = -math.pi / 2 + (k - 1.5) * 0.4
    top = Vector((2 + math.cos(a) * 2.0, 58 + math.sin(a) * 2.0 - 0.3, 9.6))
    bot = Vector((2 + math.cos(a) * 9.5, 58 + math.sin(a) * 9.5 - 0.5, 1.5 + R.uniform(0, 2)))
    strip(b, top, bot, R.uniform(0.14, 0.24), "Lava", wobble=0.35, segs=10)
for px in (-21, 24):   # older, dead peaks behind the canyon
    cone_peak(b, (px, 64, -0.6), R.uniform(8, 10), R.uniform(6, 7.5), ridges=7)
b.done()

b = Builder("BG_Needles", BG, (0, 44, -0.5), ["Silhouette", "CapCyan"])
for px in (-34, -26, -21, 22, 27, 36):
    tower(b, (px, R.uniform(38, 46), -0.6), R.uniform(9, 15), R.uniform(0.9, 1.5))
b.done()

b = Builder("BG_RockArch", BG, (-19, 41, -0.5), ["Silhouette"])
for s in (-1, 1):
    cliff(b, (-19 + s * 4.5, 41, -0.6), 2.6, 3, 6.5)
pts = [Vector((-19 + 4.6 * math.cos(t * math.pi), 41, 6.0 + 2.0 * math.sin(t * math.pi))) for t in (1.0, 0.8, 0.6, 0.4, 0.2, 0.0)]
ring_tube(b, pts, [1.2, 1.0, 0.85, 0.85, 1.0, 1.2], 8, "Silhouette")
b.done()

# ============================================================================ LIGHTING_REF
LR = preview(scn, COL, "Cinder", (0.22, 0.09, 0.12), 30, 100, (35, -30), (1.0, 0.78, 0.6), 1.6,
             (((-8, -3, 2), (1.0, 0.5, 0.25), 600), ((8, -3, 2), (1.0, 0.45, 0.2), 600)))
ref = Builder("REF_Stage", LR, (0, 0.5, -1.5), ["Moss", "Lava", "Lamp"])
box(ref, (0, 0.5, -1.5), (30, 5, 3), key="Moss")
box(ref, (0, 30, -0.55), (220, 50, 0.1), key="Lava")
bulb(ref, (-12, 40, 11), 1.3, "Lamp"); bulb(ref, (15, 42, 12.5), 0.6, "Lamp")
ref.done()
report(COL, "cinder env")
