"""
Bloom Beyond: the four worlds as small detailed planets, for the Title screen and the Galaxy Map.
Each is KIT_<Biome>_Planet, radius ~1 around its pivot (Unity scales it to the old sphere's size).
Materials reuse the biome sets' slot names, so EnvironmentKit maps them to the project's materials.

Run inside Blender after kit_build.py (it reuses MATS and Piece from it):
    exec(open(r"<repo>/Blender/env/planet_build.py").read(), {"REPO": r"<repo>"})
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, noise

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
g = {"REPO": REPO, "__name__": "__main__"}
src = open(REPO + r"\Blender\env\kit_build.py", encoding="utf-8").read()
head = src.split("# ============================================================================ MARSH")[0].replace("    for o in list(c.objects):", "    for o in []:")
exec(head, g)
extra = 'MATS["Marsh"].update({' + src.split('MATS["Marsh"].update({')[1].split("})")[0] + "})"
exec(extra, g)       # the extra Marsh materials (hut wall, thatch, wood)
Piece, MATS, R = g["Piece"], g["MATS"], random.Random(77)
MATS["Marsh"]["Sea"] = g["mat"]("ENV_Sea", (0.04, 0.16, 0.2), 0.3)
MATS["Sky"]["Sea"] = g["mat"]("SKY_Sea", (0.45, 0.62, 0.95), 0.3)
g["ALL_KEYS"] = sorted({k for m in MATS.values() for k in m})

for o in [o for o in bpy.data.objects if o.name.startswith("KIT_") and o.name.endswith("_Planet")]:
    bpy.data.objects.remove(o, do_unlink=True)


def planet(b, sea_key, land_key, high_key, sea_level, amp, freq, seed, peak_key=None, peak_level=9.0):
    """A displaced icosphere: faces below sea level are flattened into an ocean; land and peaks by height."""
    v = bmesh.ops.create_icosphere(b.bm, subdivisions=4, radius=1.0)["verts"]
    off = Vector((seed * 3.1, seed * 1.7, seed * 2.3))
    for q in v:
        n = q.co.normalized()
        h = noise.fractal(n * freq + off, 0.55, 2.0, 5)
        q.co = n * (1.0 + max(h, sea_level) * amp)
    b.bm.faces.ensure_lookup_table()
    for f in {f for q in v for f in q.link_faces}:
        hgt = (f.calc_center_median().length - 1.0) / amp
        key = sea_key if hgt <= sea_level + 0.02 else land_key if hgt < sea_level + 0.35 else high_key
        if peak_key and hgt > peak_level:
            key = peak_key
        f.material_index = b.idx(key)
    return v


def on_surface(seed_dir, radius=1.0):
    d = Vector(seed_dir).normalized()
    return d * radius, d


def align(d):
    """Rotation taking +Z to direction d."""
    return Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4()


def surface_points(count, rng):
    for _ in range(count):
        d = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)))
        if d.length > 0.01:
            yield d.normalized()


def land_dirs(b, count, rng, min_r):
    """Directions whose surface is land (radius above min_r)."""
    bvh_verts = [q for q in b.bm.verts]
    out = []
    for d in surface_points(count * 6, rng):
        best = max(bvh_verts, key=lambda q: q.co.normalized().dot(d))
        if best.co.length > min_r:
            out.append((d, best.co.length))
        if len(out) >= count:
            break
    return out


# ---------------------------------------------------------------- Glimmermarsh: dark seas, mossy isles, glowing mushroom groves
with Piece("Marsh", "Planet", "Planet") as b:
    planet(b, "Sea", "Moss", "Foliage", 0.02, 0.09, 1.6, 1.0)
    for d, r in land_dirs(b, 26, R, 1.004):
        m = Matrix.Translation(d * (r - 0.005)) @ align(d)
        for k in range(R.randint(1, 3)):
            off = Vector((R.uniform(-0.04, 0.04), R.uniform(-0.04, 0.04), 0))
            h = R.uniform(0.04, 0.09)
            st = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=5, radius1=0.008, radius2=0.006, depth=h, matrix=m @ Matrix.Translation(off + Vector((0, 0, h / 2))))["verts"]
            b.tag(st, "Stalk")
            cap = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=8, radius1=R.uniform(0.025, 0.045), radius2=0.005, depth=0.022, matrix=m @ Matrix.Translation(off + Vector((0, 0, h + 0.008))))["verts"]
            b.tag(cap, R.choice(["CapCyan", "CapPink"]))
    for d in surface_points(10, R):                       # tiny village lights
        g["bulb"](b, d * 1.035, 0.012, "Lamp")

# ---------------------------------------------------------------- Cinder-4: basalt crust, lava seas and rivers, volcanoes
with Piece("Cinder", "Planet", "Planet") as b:
    planet(b, "Lava", "Rock", "Moss", -0.28, 0.1, 1.9, 4.0)
    for d, r in land_dirs(b, 7, R, 1.01):
        m = Matrix.Translation(d * (r - 0.01)) @ align(d)
        hh = R.uniform(0.08, 0.15)
        v = bmesh.ops.create_cone(b.bm, cap_ends=False, segments=9, radius1=R.uniform(0.07, 0.11), radius2=0.025, depth=hh, matrix=m @ Matrix.Translation((0, 0, hh / 2)))["verts"]
        b.tag(v, "Rock")
        c = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=9, radius1=0.026, radius2=0.026, depth=0.006, matrix=m @ Matrix.Translation((0, 0, hh - 0.002)))["verts"]
        b.tag(c, "Lava")

# ---------------------------------------------------------------- Whisper-Ring: blue seas, green isles, a shell of cloud puffs, a ring of floating isles
with Piece("Sky", "Planet", "Planet") as b:
    planet(b, "Sea", "Moss", "Rock", 0.04, 0.08, 1.4, 7.0)
    for d in surface_points(34, R):
        s = R.uniform(0.05, 0.11)
        m = Matrix.Translation(d * 1.1) @ align(d) @ Matrix.Diagonal((s, s * 0.8, s * 0.45, 1))
        v = bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"]
        b.tag(v, "Cloud")
    for k in range(16):                                   # the ring of floating isles
        a = 2 * math.pi * k / 16 + R.uniform(-0.1, 0.1)
        c = Vector((math.cos(a) * 1.55, math.sin(a) * 1.55, R.uniform(-0.04, 0.04)))
        s = R.uniform(0.035, 0.06)
        top = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=7, radius1=s, radius2=s * 0.9, depth=s * 0.3, matrix=Matrix.Translation(c))["verts"]
        b.tag(top, "Moss")
        under = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=7, radius1=0.001, radius2=s * 0.9, depth=s * 1.3, matrix=Matrix.Translation(c - Vector((0, 0, s * 0.8))))["verts"]
        b.tag(under, "Rock")
        if k % 4 == 0:
            g["bulb"](b, c + Vector((0, 0, s * 0.5)), s * 0.35, "Rune")

# ---------------------------------------------------------------- Hollow Core: obsidian shell, glowing veins, violet crystal spikes
with Piece("Hollow", "Planet", "Planet") as b:
    planet(b, "Rune", "Rock", "Stone", -0.33, 0.08, 2.2, 9.0)
    for d, r in land_dirs(b, 18, R, 1.0):
        m = Matrix.Translation(d * (r - 0.01)) @ align(d)
        for k in range(R.randint(2, 4)):
            tilt = Matrix.Rotation(R.uniform(-0.4, 0.4), 4, "X") @ Matrix.Rotation(R.uniform(-0.4, 0.4), 4, "Y")
            hh = R.uniform(0.06, 0.16)
            v = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=5, radius1=R.uniform(0.012, 0.025), radius2=0.0, depth=hh, matrix=m @ tilt @ Matrix.Translation((0, 0, hh / 2)))["verts"]
            b.tag(v, "CrystalBright" if k == 0 else "Crystal")

for o in bpy.data.objects:
    if o.name.endswith("_Planet") and o.name.startswith("KIT_"):
        o.location = (300 + 4 * ["Marsh", "Cinder", "Sky", "Hollow"].index(o.name.split("_")[1]), 0, 0)
        print(o.name, len(o.data.polygons), "faces", [m.name for m in o.data.materials])
