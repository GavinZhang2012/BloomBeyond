"""
Bloom Beyond: Marsh-Toad arena environment (Arena 1-1, Glimmermarsh). Glowing mushroom forest + ancient ruins.

Built for the arena's side view: an ORTHOGRAPHIC camera at (0, 4.2, -30) in Unity looking +Z, ortho size 7.4
(it sees x -13.2..13.2, y -3.2..11.6), linear fog from 31 m to 105 m (so z ~1 .. ~75 fades into the sky).
Blender axes here: X = Unity X, Y = Unity Z (depth, away from the camera), Z = Unity Y (up).

  Foreground   z -3.6 .. -2.1   rock clusters, glowing flora, grass, an uneven lip in front of the bank.
                                Kept below the floor line (y < 0) in the middle so it never hides feet;
                                taller framing rocks only past the walls (|x| > 12).
  Midground    z  5 .. 28       glowing mushroom clusters, broken pillars, a stacked stone arch, mounds.
                                Nothing tall within |x| < 6 (the boss stays readable) or over the moon / frog huts.
  Background   z 38 .. 68       layered cliffs, distant ruined towers and a broken bridge, canopy bands.
  Lighting_Ref (not exported)   the arena camera, sun, mint/pink lights and a fog volume, to preview the look.

Every object: clean name (FG_/MG_/BG_), rotation 0 and scale 1 (geometry is built in place), and a few shared
material slots (ENV_*) to swap for the URP cel shader in Unity. Re-running rebuilds everything (seeded).

Run inside Blender:  exec(open(r"<repo>/Blender/env/marsh_env_build.py").read(), {"REPO": r"<repo>"})
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, noise

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
SCENE = "BB_MarshArena_Env"
R = random.Random(1129)

scn = bpy.data.scenes.get(SCENE) or bpy.data.scenes.new(SCENE)
COL = {}
for n in ("Foreground", "Midground", "Background", "Lighting_Ref"):
    c = bpy.data.collections.get(n) or bpy.data.collections.new(n)
    if c.name not in scn.collection.children:
        scn.collection.children.link(c)
    COL[n] = c

# ---------------------------------------------------------------- clean rebuild (only our own objects)
for c in COL.values():
    for o in list(c.objects):
        data = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        if data is not None and data.users == 0:
            if isinstance(data, bpy.types.Mesh): bpy.data.meshes.remove(data)
            elif isinstance(data, bpy.types.Camera): bpy.data.cameras.remove(data)
            elif isinstance(data, bpy.types.Light): bpy.data.lights.remove(data)

# ---------------------------------------------------------------- materials (simple slots for Unity)
def mat(name, color, rough=0.85, emit=None, strength=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    e = emit or (0, 0, 0)
    bsdf.inputs["Emission Color"].default_value = (*e, 1.0)
    bsdf.inputs["Emission Strength"].default_value = strength
    m.diffuse_color = (*color, 1.0)
    return m

M = {
    "Rock":       mat("ENV_Rock", (0.16, 0.21, 0.23)),
    "Moss":       mat("ENV_Moss", (0.20, 0.42, 0.30)),
    "Stone":      mat("ENV_Stone", (0.36, 0.40, 0.40)),       # ruins: paler, worked stone
    "Stalk":      mat("ENV_Stalk", (0.62, 0.68, 0.66)),
    "CapCyan":    mat("ENV_Cap_Cyan", (0.10, 0.55, 0.55), 0.5, (0.25, 1.0, 0.95), 3.0),
    "CapPink":    mat("ENV_Cap_Pink", (0.55, 0.16, 0.42), 0.5, (1.0, 0.35, 0.8), 2.6),
    "Gill":       mat("ENV_Gill", (0.10, 0.20, 0.22), 0.7, (0.2, 0.8, 0.75), 0.6),
    "Foliage":    mat("ENV_Foliage", (0.07, 0.17, 0.17)),
    "Silhouette": mat("ENV_Silhouette", (0.05, 0.11, 0.14)),   # far cliffs and towers
}

# ---------------------------------------------------------------- building blocks (all into one bmesh per object)
class Builder:
    """Collects geometry for one object, in that object's local space (origin at 'center')."""
    def __init__(self, name, coll, center, slots):
        self.name, self.coll, self.center = name, coll, Vector(center)
        self.slots = slots                      # material keys, in slot order
        self.bm = bmesh.new()

    def idx(self, key):
        return self.slots.index(key)

    def tag(self, verts, key):
        i = self.idx(key)
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = i

    def done(self, smooth=False):
        me = bpy.data.meshes.new(self.name)
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=0.0005)
        self.bm.normal_update()
        self.bm.to_mesh(me)
        self.bm.free()
        for k in self.slots:
            me.materials.append(M[k])
        for p in me.polygons:
            p.use_smooth = smooth
        o = bpy.data.objects.new(self.name, me)
        o.location = self.center
        self.coll.objects.link(o)
        return o


def lumpy(verts, amp, freq, seed, flatten=None):
    """Noise displacement along each vertex's direction from the blob centre (stylized faceted rock)."""
    off = Vector((seed * 13.1, seed * 7.7, seed * 3.3))
    c = sum((v.co for v in verts), Vector()) / max(1, len(verts))
    for v in verts:
        d = v.co - c
        n = noise.fractal(v.co * freq + off, 0.6, 2.0, 3)
        v.co = c + d * (1.0 + amp * n)
        if flatten is not None and v.co.z < flatten:
            v.co.z = flatten


def rock(b, pos, size, sub=2, amp=0.35, key="Rock", moss=True):
    """A faceted boulder; faces pointing up turn mossy."""
    m = Matrix.Translation(Vector(pos) - b.center) @ Matrix.Diagonal((*size, 1.0))
    verts = bmesh.ops.create_icosphere(b.bm, subdivisions=sub, radius=1.0, matrix=m)["verts"]
    lumpy(verts, amp, 0.9 / max(size), R.random() * 100, flatten=(Vector(pos) - b.center).z - size[2] * 0.55)
    b.tag(verts, key)
    if moss and "Moss" in b.slots:
        mi = b.idx("Moss")
        for f in {f for v in verts for f in v.link_faces}:
            f.normal_update()
            if f.normal.z > 0.72:
                f.material_index = mi
    return verts


def ring_tube(b, points, radii, segs, key):
    """A tube through a list of points (stalks, trunks)."""
    rings = []
    for i, (p, r) in enumerate(zip(points, radii)):
        p = Vector(p) - b.center
        t = (Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(i - 1, 0)])).normalized()
        a = t.orthogonal().normalized()
        c = t.cross(a).normalized()
        ring = [b.bm.verts.new(p + (a * math.cos(2 * math.pi * k / segs) + c * math.sin(2 * math.pi * k / segs)) * r) for k in range(segs)]
        rings.append(ring)
    i0 = b.idx(key)
    for r0, r1 in zip(rings, rings[1:]):
        for k in range(segs):
            f = b.bm.faces.new((r0[k], r0[(k + 1) % segs], r1[(k + 1) % segs], r1[k]))
            f.material_index = i0
    bottom = b.bm.faces.new(list(reversed(rings[0])))
    bottom.material_index = i0
    return rings


def mushroom(b, base, height, cap_r, lean=(0.0, 0.0), cap="CapCyan", spots=True, segs=20):
    """Bent tapered stalk + domed cap with a lip, a gill underside and pale spots."""
    base = Vector(base)
    n = 7
    pts, rad = [], []
    lx, ly = lean
    for i in range(n + 1):
        t = i / n
        bend = Vector((lx * t * t * height, ly * t * t * height, height * t))
        pts.append(base + bend)
        rad.append(cap_r * (0.16 - 0.05 * t + 0.1 * max(0.0, 1 - t * 4)))   # flared foot, thinner neck
    ring_tube(b, pts, rad, max(8, segs // 2), "Stalk")
    top = pts[-1]
    # Cap: spin a profile (r, z) from the crown down to the lip and back under to the stalk.
    prof = []
    for i in range(9):                                     # dome
        a = (i / 8) * (math.pi / 2) * 0.95
        prof.append((math.sin(a) * cap_r, math.cos(a) * cap_r * 0.55))
    prof.append((cap_r * 1.03, -cap_r * 0.04))              # lip
    prof.append((cap_r * 0.92, -cap_r * 0.1))
    gill_start = len(prof)
    prof.append((cap_r * 0.55, -cap_r * 0.08))              # underside (gills)
    prof.append((cap_r * 0.24, -cap_r * 0.02))
    tilt = Matrix.Rotation(lx * 0.6, 4, "Y") @ Matrix.Rotation(-ly * 0.6, 4, "X")
    rings = []
    for (r, z) in prof:
        ring = []
        for k in range(segs):
            a = 2 * math.pi * k / segs
            wob = 1.0 + 0.05 * math.sin(a * 3 + cap_r)       # slightly irregular, hand-made look
            p = Vector((math.cos(a) * r * wob, math.sin(a) * r * wob, z))
            ring.append(b.bm.verts.new((tilt @ p) + top - b.center))
        rings.append(ring)
    crown = b.bm.verts.new((tilt @ Vector((0, 0, cap_r * 0.56))) + top - b.center)
    ci, gi = b.idx(cap), b.idx("Gill")
    for k in range(segs):
        f = b.bm.faces.new((crown, rings[0][k], rings[0][(k + 1) % segs]))
        f.material_index = ci
    for j, (r0, r1) in enumerate(zip(rings, rings[1:])):
        for k in range(segs):
            f = b.bm.faces.new((r0[k], r1[k], r1[(k + 1) % segs], r0[(k + 1) % segs]))
            f.material_index = gi if j + 1 >= gill_start else ci
    if spots and cap_r > 0.5:
        for _ in range(R.randint(4, 8)):
            a = R.random() * 2 * math.pi
            el = R.uniform(0.25, 0.75) * (math.pi / 2)
            p = Vector((math.cos(a) * math.sin(el) * cap_r, math.sin(a) * math.sin(el) * cap_r, math.cos(el) * cap_r * 0.55 + 0.01))
            s = cap_r * R.uniform(0.07, 0.13)
            m = Matrix.Translation((tilt @ p) + top - b.center) @ Matrix.Diagonal((s, s, s * 0.35, 1.0))
            v = bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"]
            b.tag(v, "Stalk")


def tuft(b, pos, h, blades=5, key="Moss"):
    """Grass: a fan of thin curved blades."""
    p0 = Vector(pos) - b.center
    i0 = b.idx(key)
    for k in range(blades):
        a = 2 * math.pi * k / blades + R.random()
        out = Vector((math.cos(a), math.sin(a), 0)) * h * R.uniform(0.25, 0.45)
        w = Vector((-math.sin(a), math.cos(a), 0)) * h * 0.06
        hh = h * R.uniform(0.7, 1.1)
        v0 = b.bm.verts.new(p0 - w); v1 = b.bm.verts.new(p0 + w)
        v2 = b.bm.verts.new(p0 + out * 0.5 + Vector((0, 0, hh * 0.6)) + w * 0.5)
        v3 = b.bm.verts.new(p0 + out * 0.5 + Vector((0, 0, hh * 0.6)) - w * 0.5)
        v4 = b.bm.verts.new(p0 + out + Vector((0, 0, hh)))
        for f in (b.bm.faces.new((v0, v1, v2, v3)), b.bm.faces.new((v3, v2, v4))):
            f.material_index = i0


def bulb(b, pos, r, key):
    m = Matrix.Translation(Vector(pos) - b.center) @ Matrix.Diagonal((r, r, r, 1.0))
    b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], key)


def drum(b, center, r, h, sides, rot, key, chip=0.0):
    """One stone drum of a pillar (an n-sided prism), optionally chipped."""
    m = Matrix.Translation(Vector(center) - b.center) @ Matrix.Rotation(rot, 4, "Z")
    res = bmesh.ops.create_cone(b.bm, cap_ends=True, cap_tris=False, segments=sides, radius1=r, radius2=r * 0.97, depth=h, matrix=m)
    v = res["verts"]
    if chip:
        for vv in v:
            vv.co += Vector((R.uniform(-chip, chip), R.uniform(-chip, chip), R.uniform(-chip, chip) * 0.5))
    b.tag(v, key)
    return v


def box(b, center, size, rot_z=0.0, tilt=(0.0, 0.0), key="Stone", chip=0.0):
    m = (Matrix.Translation(Vector(center) - b.center) @ Matrix.Rotation(rot_z, 4, "Z") @ Matrix.Rotation(tilt[0], 4, "X")
         @ Matrix.Rotation(tilt[1], 4, "Y") @ Matrix.Diagonal((*size, 1.0)))
    v = bmesh.ops.create_cube(b.bm, size=1.0, matrix=m)["verts"]
    if chip:
        for vv in v:
            vv.co += Vector((R.uniform(-chip, chip), R.uniform(-chip, chip), R.uniform(-chip, chip)))
    b.tag(v, key)
    return v


def pillar(b, base, height, r, sides=8, broken=True, key="Stone"):
    """Stacked drums on a plinth, a little out of true, the top snapped off at an angle; moss on the ledges."""
    base = Vector(base)
    box(b, base + Vector((0, 0, 0.25)), (r * 2.6, r * 2.6, 0.5), R.uniform(0, 0.3), key=key, chip=0.03)
    z = 0.5
    k = 0
    while z < height - 0.2:
        h = min(R.uniform(0.7, 1.1), height - z)
        off = Vector((R.uniform(-0.04, 0.04), R.uniform(-0.04, 0.04), 0))
        v = drum(b, base + off + Vector((0, 0, z + h / 2)), r * (1 - 0.03 * k), h * 0.96, sides, R.uniform(0, 0.4), key, chip=0.02)
        z += h
        k += 1
    if broken:   # Snap the top drum off at a slant.
        top = max(v, key=lambda q: q.co.z).co.z
        cut = Vector((R.uniform(-1, 1), R.uniform(-1, 1), 0)).normalized() * 0.35
        for q in v:
            if q.co.z > top - 0.05:
                q.co.z -= max(0.0, (q.co.xy - (base - b.center).xy).dot(cut.xy) + 0.1) * 0.9
    if "Moss" in b.slots:
        for f in b.bm.faces:
            if f.material_index == b.idx(key):
                f.normal_update()
                if f.normal.z > 0.9 and R.random() < 0.5:
                    f.material_index = b.idx("Moss")


def arch(b, center, span, height, thick=0.8, missing=(3,), key="Stone"):
    """Two piers and a ring of voussoirs; some stones missing (one lies at the foot)."""
    c = Vector(center)
    for s in (-1, 1):
        pillar(b, c + Vector((s * span / 2, 0, 0)), height, thick * 0.55, 6, broken=False, key=key)
    n = 9
    rad = span / 2
    for i in range(n):
        if i in missing:
            continue
        a0 = math.pi * i / n
        a1 = math.pi * (i + 1) / n
        am = (a0 + a1) / 2
        p = c + Vector((math.cos(am) * rad, 0, height + math.sin(am) * rad))
        box(b, p, (thick * 1.1, thick, rad * math.pi / n * 0.92), tilt=(0, -(am - math.pi / 2)), key=key, chip=0.04)
    for i in missing:
        box(b, c + Vector((R.uniform(-0.6, 0.6), -0.9, 0.3)), (thick * 1.1, thick, rad * math.pi / n * 0.9), R.uniform(0, 1), (0.2, 0.9), key=key, chip=0.05)


def mound(b, pos, size):
    rock(b, pos, size, sub=3, amp=0.18, moss=True)


def cliff(b, base, width, depth, height, key="Silhouette"):
    """A layered cliff: a subdivided block, noise-pushed, with horizontal strata (stepped ledges)."""
    m = Matrix.Translation(Vector(base) - b.center + Vector((0, 0, height / 2))) @ Matrix.Diagonal((width, depth, height, 1.0))
    before = set(b.bm.verts)
    v = bmesh.ops.create_cube(b.bm, size=1.0, matrix=m)["verts"]
    edges = list({e for vv in v for e in vv.link_edges})
    bmesh.ops.subdivide_edges(b.bm, edges=edges, cuts=5, use_grid_fill=True)
    allv = [q for q in b.bm.verts if q not in before]
    seed = Vector((R.random() * 50, R.random() * 50, 0))
    z0 = (Vector(base) - b.center).z
    for q in allv:
        rel = (q.co.z - z0) / height
        strata = math.floor(rel * 7) / 7
        push = noise.fractal(q.co * 0.12 + seed, 0.5, 2.0, 3) * 0.22 + (strata - rel) * 0.35
        taper = 1.0 - 0.35 * rel                       # narrower towards the top
        cx = (Vector(base) - b.center)
        d = q.co - Vector((cx.x, cx.y, q.co.z))
        q.co = Vector((cx.x, cx.y, q.co.z)) + d * (taper + push)
        if q.co.z > z0 + height - 0.01:
            q.co.z += noise.noise(q.co * 0.3 + seed) * height * 0.12   # ragged skyline
    b.tag(allv, key)


def tower(b, base, height, r, key="Silhouette"):
    """A distant ruined tower: tapered, a broken crown, a window slot or two."""
    base = Vector(base)
    drum(b, base + Vector((0, 0, height * 0.45)), r, height * 0.9, 8, 0.2, key)
    v = drum(b, base + Vector((0, 0, height * 0.94)), r * 1.25, height * 0.12, 8, 0.0, key)
    for q in v:
        if q.co.z > (base - b.center).z + height * 0.95:
            q.co.z += R.uniform(-0.25, 0.1) * height * 0.2
    box(b, base + Vector((r * 0.2, -r * 0.98, height * 0.6)), (r * 0.35, 0.1, height * 0.12), key="CapCyan")   # a glowing window


def canopy_tree(b, base, height, crown, key="Foliage"):
    """A far tree: trunk + a cluster of soft blobs."""
    base = Vector(base)
    ring_tube(b, [base, base + Vector((0.3, 0, height * 0.6)), base + Vector((0, 0, height))],
              [crown * 0.12, crown * 0.09, crown * 0.06], 6, "Silhouette")
    for _ in range(5):
        p = base + Vector((R.uniform(-1, 1) * crown * 0.6, R.uniform(-0.3, 0.3) * crown, height + R.uniform(-0.2, 0.5) * crown))
        s = crown * R.uniform(0.45, 0.7)
        m = Matrix.Translation(p - b.center) @ Matrix.Diagonal((s, s * 0.8, s * 0.75, 1.0))
        vv = bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"]
        lumpy(vv, 0.15, 0.5, R.random() * 40)
        b.tag(vv, key)



# ============================================================================ more building blocks (detail pass)
M["Rune"] = mat("ENV_Rune", (0.05, 0.35, 0.40), 0.4, (0.25, 1.0, 1.0), 4.0)      # ancient glowing glyphs / lantern cores
M["Reed"] = mat("ENV_Reed", (0.30, 0.36, 0.22), 0.8)
M["Lamp"] = mat("ENV_LampGlow", (0.9, 0.7, 0.4), 0.4, (1.0, 0.75, 0.4), 3.0)       # warm stone-lantern flame


def reeds(b, pos, count, h, spread=0.6):
    """Cattails: thin bent stems, a fat seed head on most, a few leaf blades."""
    p0 = Vector(pos)
    for _ in range(count):
        base = p0 + Vector((R.uniform(-spread, spread), R.uniform(-spread * 0.5, spread * 0.5), 0))
        hh = h * R.uniform(0.6, 1.1)
        lean = Vector((R.uniform(-0.15, 0.15), R.uniform(-0.05, 0.05), 0)) * hh
        pts = [base, base + lean * 0.3 + Vector((0, 0, hh * 0.5)), base + lean + Vector((0, 0, hh))]
        ring_tube(b, pts, [0.025 * h, 0.02 * h, 0.012 * h], 4, "Reed")
        if R.random() < 0.7:
            top = pts[-1] - lean * 0.08 - Vector((0, 0, hh * 0.12))
            m = Matrix.Translation(top - b.center) @ Matrix.Diagonal((0.05 * h, 0.05 * h, 0.13 * h, 1.0))
            b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], "Rock")
    for _ in range(max(1, count // 2)):
        tuft(b, p0 + Vector((R.uniform(-spread, spread), 0, 0)), h * 0.6, 3, "Reed")


def stone_lantern(b, pos, h=1.0):
    """A squat shrine lantern (base, post, glowing firebox, flared roof, knob)."""
    p = Vector(pos)
    box(b, p + Vector((0, 0, 0.08 * h)), (0.55 * h, 0.55 * h, 0.16 * h), R.uniform(0, 0.4), key="Stone", chip=0.02)
    drum(b, p + Vector((0, 0, 0.38 * h)), 0.11 * h, 0.45 * h, 6, 0.0, "Stone", 0.01)
    box(b, p + Vector((0, 0, 0.7 * h)), (0.38 * h, 0.38 * h, 0.22 * h), key="Lamp")
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(b, p + Vector((sx * 0.17 * h, sy * 0.17 * h, 0.7 * h)), (0.07 * h, 0.07 * h, 0.26 * h), key="Stone")
    v = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=4, radius1=0.42 * h, radius2=0.05 * h, depth=0.22 * h,
                              matrix=Matrix.Translation(p + Vector((0, 0, 0.92 * h)) - b.center) @ Matrix.Rotation(math.pi / 4, 4, "Z"))["verts"]
    b.tag(v, "Stone")
    bulb(b, p + Vector((0, 0, 1.06 * h)), 0.06 * h, "Stone")


def fallen_pillar(b, pos, length, r, rot, key="Stone"):
    """Drums lying where a column fell, slightly scattered, with a cracked capital at the end."""
    p = Vector(pos)
    d = Vector((math.cos(rot), math.sin(rot), 0))
    n = max(2, int(length / 0.9))
    for k in range(n):
        c = p + d * (k * 0.95) + Vector((R.uniform(-0.08, 0.08), R.uniform(-0.08, 0.08), r * 0.85))
        m = (Matrix.Translation(c - b.center) @ Matrix.Rotation(rot + R.uniform(-0.12, 0.12), 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "Y"))
        res = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=8, radius1=r, radius2=r * 0.97, depth=0.85, matrix=m)
        for q in res["verts"]:
            q.co += Vector((R.uniform(-0.02, 0.02), R.uniform(-0.02, 0.02), R.uniform(-0.02, 0.02)))
        b.tag(res["verts"], key)
    box(b, p + d * (n * 0.95 + 0.1) + Vector((0, 0, r * 0.9)), (r * 2.4, r * 2.4, r * 1.2), rot, (0.15, 0.3), key=key, chip=0.05)


def stairs(b, pos, steps, w, rot, key="Stone"):
    """A broken stair climbing out of the water; a few treads missing or slumped."""
    p = Vector(pos)
    d = Vector((math.cos(rot), math.sin(rot), 0))
    for k in range(steps):
        if R.random() < 0.15:
            continue
        sag = R.uniform(-0.06, 0.02)
        box(b, p + d * (k * 0.45) + Vector((0, 0, k * 0.26 + 0.13 + sag)), (w * R.uniform(0.85, 1.0), 0.48, 0.26 + k * 0.0), rot,
            (R.uniform(-0.04, 0.04), R.uniform(-0.04, 0.04)), key=key, chip=0.04)


def runes(b, base, height, r, count=3):
    """A band of glowing glyph segments inlaid around a pillar (sits just proud of the stone so it reads)."""
    base = Vector(base)
    for _ in range(count):
        z = R.uniform(0.9, max(1.0, height - 0.5))
        a0 = R.uniform(-2.6, -2.0)
        for k in range(5):
            if R.random() < 0.25:
                continue
            a = a0 + k * 0.32
            c = base + Vector((math.cos(a) * (r + 0.012), math.sin(a) * (r + 0.012), z + (0.06 if k % 2 else 0.0)))
            box(b, c, (r * 0.26, 0.03, 0.05), a + math.pi / 2, key="Rune")


def hanging_moss(b, start, length, strands=5):
    """Strands dripping from a ledge or an arch."""
    s = Vector(start)
    for _ in range(strands):
        p = s + Vector((R.uniform(-0.4, 0.4), R.uniform(-0.15, 0.15), 0))
        L = length * R.uniform(0.4, 1.0)
        pts = [p, p + Vector((R.uniform(-0.05, 0.05), 0, -L * 0.5)), p + Vector((R.uniform(-0.1, 0.1), 0, -L))]
        ring_tube(b, pts, [0.05, 0.035, 0.012], 4, "Moss")


def shard(b, pos, size, glow=True):
    """A floating rock shard (BotW-style ancient debris): an inverted craggy cone with a glowing seam."""
    p = Vector(pos)
    v = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=7, radius1=size, radius2=size * 0.12, depth=size * 1.8,
                              matrix=Matrix.Translation(p - b.center) @ Matrix.Rotation(math.pi, 4, "X"))["verts"]
    lumpy(v, 0.25, 1.2 / size, R.random() * 30)
    b.tag(v, "Rock")
    for f in {f for q in v for f in q.link_faces}:
        f.normal_update()
        if f.normal.z > 0.7:
            f.material_index = b.idx("Moss")
    if glow:
        box(b, p + Vector((0, -size * 0.55, -size * 0.1)), (size * 0.9, 0.04, 0.06), R.uniform(-0.2, 0.2), key="Rune")


def gate(b, center, width, height, key="Stone"):
    """A great ruined gateway: two tall tapered piers, a cracked lintel (one end slipped), a glowing keystone."""
    c = Vector(center)
    for s in (-1, 1):
        base = c + Vector((s * width / 2, 0, 0))
        box(b, base + Vector((0, 0, 0.4)), (1.8, 1.8, 0.8), key=key, chip=0.06)
        z = 0.8
        while z < height:
            h = R.uniform(1.0, 1.5)
            box(b, base + Vector((R.uniform(-0.05, 0.05), 0, z + h / 2)), (1.25 - z * 0.03, 1.25 - z * 0.03, h * 0.97), R.uniform(-0.05, 0.05), key=key, chip=0.05)
            z += h
    box(b, c + Vector((-width * 0.15, 0, height + 0.5)), (width * 0.75, 1.5, 0.9), 0.0, (0.0, 0.04), key=key, chip=0.06)
    box(b, c + Vector((width * 0.42, 0, height + 0.25)), (width * 0.3, 1.4, 0.85), 0.0, (0.0, -0.35), key=key, chip=0.06)
    box(b, c + Vector((-width * 0.12, -0.78, height + 0.5)), (0.5, 0.06, 0.55), key="Rune")
    hanging_moss(b, c + Vector((-width * 0.3, -0.8, height + 0.05)), 1.6, 6)


# ============================================================================ FOREGROUND (y -3.8 .. -2.1)
FG = COL["Foreground"]

# The uneven lip: a row of low, flat-topped stones along the bank's front edge, tops below the floor line.
lip = Builder("FG_BankLip", FG, (0, -2.4, -0.9), ["Rock", "Moss"])
x = -19.0
while x < 19.0:
    w = R.uniform(1.0, 1.9)
    top = R.uniform(-0.55, -0.12)
    rock(lip, (x + w / 2, -2.25 - R.uniform(0, 0.4), top - 0.45), (w * 0.62, R.uniform(0.45, 0.7), 0.55), sub=2, amp=0.25)
    if R.random() < 0.35:   # a pebble resting in the gaps
        rock(lip, (x + w * R.uniform(0.2, 0.9), -2.6, top - 0.15), (0.22, 0.2, 0.15), sub=1, amp=0.2)
    x += w * R.uniform(0.75, 0.95)
lip.done()

# Rock clusters: low ones under the play strip, tall framing stacks past the walls (x beyond +-14.5).
for i, (cx, big) in enumerate([(-16.8, True), (-9.5, False), (-2.5, False), (4.0, False), (10.5, False), (16.6, True)]):
    b = Builder(f"FG_RockCluster_{i + 1:02d}", FG, (cx, -3.0, -1.0), ["Rock", "Moss"])
    s = 1 if cx < 0 else -1
    if big:
        rock(b, (cx, -3.1, 0.2), (2.0, 1.5, 2.3), sub=3)
        rock(b, (cx + 1.5 * s, -3.4, -0.7), (1.4, 1.1, 1.1), sub=2)
        rock(b, (cx - 1.0 * s, -2.9, 1.9), (1.0, 0.9, 0.9), sub=2)
        rock(b, (cx + 2.4 * s, -3.0, -0.95), (0.5, 0.45, 0.35), sub=1)
    else:
        for k in range(R.randint(2, 4)):
            sz = R.uniform(0.3, 0.65)
            rock(b, (cx + R.uniform(-1.2, 1.2), -3.0 - R.uniform(0, 0.5), -0.8 + sz * 0.15), (sz * 1.4, sz, sz * 0.8), sub=2)
    b.done()

# Glowing flora and grass along the front (tiny mushrooms, bulbs, tufts), kept under the feet line.
for i in range(10):
    cx = -17.0 + i * 3.8 + R.uniform(-0.8, 0.8)
    b = Builder(f"FG_GlowFlora_{i + 1:02d}", FG, (cx, -2.5, -0.4), ["Stalk", "CapCyan", "CapPink", "Gill", "Moss", "Rock"])
    for k in range(R.randint(3, 6)):
        p = (cx + R.uniform(-0.9, 0.9), -2.3 - R.uniform(0, 0.6), -0.32)
        mushroom(b, p, R.uniform(0.12, 0.28), R.uniform(0.08, 0.15), (R.uniform(-0.2, 0.2), 0), "CapCyan" if R.random() < 0.65 else "CapPink", False, 12)
    for k in range(R.randint(2, 5)):
        bulb(b, (cx + R.uniform(-1, 1), -2.4 - R.uniform(0, 0.6), -0.3 + R.uniform(0.02, 0.1)), R.uniform(0.035, 0.065), "CapPink")
    for k in range(R.randint(4, 7)):
        tuft(b, (cx + R.uniform(-1.3, 1.3), -2.3 - R.uniform(0, 0.8), -0.34), R.uniform(0.18, 0.3))
    b.done()

# Taller flora and cattails tucked against the framing rocks (past the walls, where height is allowed).
for i, cx in enumerate((-14.9, 14.9)):
    b = Builder(f"FG_EdgeFlora_{i + 1:02d}", FG, (cx, -3.2, 0.0), ["Stalk", "CapCyan", "CapPink", "Gill", "Moss", "Reed", "Rock"])
    for k in range(6):
        tuft(b, (cx + R.uniform(-1.2, 1.2), -3.3 + R.uniform(-0.3, 0.3), -0.3), R.uniform(0.5, 0.9), 7)
    for k in range(3):
        mushroom(b, (cx + R.uniform(-1.0, 1.0), -3.5, -0.3), R.uniform(0.5, 0.95), R.uniform(0.22, 0.38), (R.uniform(-0.15, 0.15), 0),
                 "CapPink" if k % 2 else "CapCyan", True, 16)
    reeds(b, (cx + (0.9 if cx < 0 else -0.9), -2.9, -0.3), 7, 1.5, 0.5)
    b.done()

# ============================================================================ MIDGROUND (y 4 .. 36, standing in the water)
MG = COL["Midground"]
WATER = -0.35

# Near: low mounds with little mushrooms, stone lanterns and tufts (they sit right behind the fight).
mounds = [(-11.0, 5.5, 2.4), (-4.0, 9.5, 1.8), (4.5, 8.5, 2.0), (11.2, 6.0, 2.6), (-17.5, 7.0, 3.0), (18.0, 7.5, 3.0), (0.5, 16.0, 2.8)]
for i, (mx, my, w) in enumerate(mounds):
    b = Builder(f"MG_Mound_{i + 1:02d}", MG, (mx, my, WATER), ["Rock", "Moss", "Stalk", "CapCyan", "CapPink", "Gill", "Stone", "Lamp"])
    mound(b, (mx, my, WATER - 0.25), (w, w * 0.55, 0.5))
    if abs(mx) > 3:
        rock(b, (mx + w * 0.45, my + 0.3, WATER), (w * 0.35, w * 0.3, 0.35), sub=2, amp=0.25)
    for k in range(R.randint(2, 4)):
        h = R.uniform(0.35, 0.9 if abs(mx) > 6 else 0.6)
        mushroom(b, (mx + R.uniform(-w * 0.4, w * 0.4), my + R.uniform(-0.3, 0.3), WATER + 0.12), h, h * 0.45,
                 (R.uniform(-0.2, 0.2), 0), "CapCyan" if R.random() < 0.5 else "CapPink", h > 0.6, 14)
    for k in range(R.randint(3, 5)):
        tuft(b, (mx + R.uniform(-w * 0.5, w * 0.5), my + R.uniform(-0.4, 0.2), WATER + 0.15), R.uniform(0.22, 0.38))
    if i in (0, 3):
        stone_lantern(b, (mx - 0.3 * (1 if mx > 0 else -1), my - 0.2, WATER + 0.18), 0.85)
    b.done()

# Cattail beds in the shallows.
for i, (rx, ry) in enumerate([(-14.0, 4.5), (-7.0, 6.5), (7.5, 5.0), (14.5, 4.2), (-2.0, 12.0), (9.0, 12.5)]):
    b = Builder(f"MG_Reeds_{i + 1:02d}", MG, (rx, ry, WATER), ["Reed", "Rock", "Moss"])
    reeds(b, (rx, ry, WATER), R.randint(8, 14), R.uniform(0.9, 1.5), 0.8)
    b.done()

# Glowing mushroom clusters, mid distance (varied heights), out of the middle.
clusters = [(-13.5, 10.5, 2.2), (-8.0, 13.5, 1.7), (8.8, 12.5, 1.9), (14.5, 10.0, 2.5), (-20.0, 13.0, 3.0), (20.5, 12.0, 2.8)]
for i, (cx, cy, hh) in enumerate(clusters):
    b = Builder(f"MG_MushroomCluster_{i + 1:02d}", MG, (cx, cy, WATER), ["Stalk", "CapCyan", "CapPink", "Gill", "Rock", "Moss"])
    hero_h = hh * R.uniform(0.9, 1.1)
    main_cap = "CapCyan" if i % 2 == 0 else "CapPink"
    side = -1 if cx < 0 else 1
    rock(b, (cx, cy, WATER - 0.15), (1.5, 1.2, 0.5), sub=2, amp=0.25)   # the root island it grows from
    mushroom(b, (cx, cy, WATER), hero_h, hero_h * 0.42, (R.uniform(0.04, 0.12) * -side, R.uniform(-0.05, 0.05)), main_cap, True, 24)
    for k in range(R.randint(3, 5)):
        h = hero_h * R.uniform(0.25, 0.6)
        p = (cx + R.uniform(0.6, 1.6) * R.choice((-1, 1)), cy + R.uniform(-0.8, 0.8), WATER + 0.1)
        mushroom(b, p, h, h * R.uniform(0.38, 0.5), (R.uniform(-0.2, 0.2), R.uniform(-0.1, 0.1)),
                 "CapPink" if main_cap == "CapCyan" and R.random() < 0.6 else "CapCyan", h > 0.5, 18)
    for k in range(3):
        tuft(b, (cx + R.uniform(-1.2, 1.2), cy - 0.6, WATER + 0.1), R.uniform(0.25, 0.4))
    b.done()

# Ruins: weathered pillars with glowing glyphs, a fallen column, a broken stair, two arches with hanging moss.
ruins = [(-13.8, 16.0, 3.0), (-5.2, 18.5, 1.6), (13.0, 17.0, 2.6), (19.5, 15.0, 3.6), (-21.0, 18.0, 3.4)]
for i, (px, py, ph) in enumerate(ruins):
    b = Builder(f"MG_RuinPillar_{i + 1:02d}", MG, (px, py, WATER), ["Stone", "Moss", "Rune"])
    r = R.uniform(0.36, 0.46)
    pillar(b, (px, py, WATER - 0.2), ph, r)
    runes(b, (px, py, WATER - 0.2), ph, r, R.randint(1, 3))
    if i == 1:
        drum(b, (px + 1.0, py - 0.5, WATER + 0.2), 0.4, 0.8, 8, 0.4, "Stone", 0.02)
    b.done()

b = Builder("MG_FallenColumn_01", MG, (-9.5, 8.0, WATER), ["Stone", "Moss"])
fallen_pillar(b, (-10.8, 8.4, WATER - 0.3), 3.2, 0.36, -0.25)
b.done()
b = Builder("MG_FallenColumn_02", MG, (16.0, 13.5, WATER), ["Stone", "Moss"])
fallen_pillar(b, (15.0, 13.0, WATER - 0.3), 2.6, 0.32, 0.35)
b.done()
b = Builder("MG_RuinStairs_01", MG, (10.0, 15.0, WATER), ["Stone", "Moss"])
stairs(b, (9.0, 14.5, WATER - 0.4), 6, 1.5, 0.6)
b.done()

for i, (ax, ay, span, ah, miss) in enumerate([(-16.5, 20.0, 3.2, 2.2, (3,)), (15.8, 20.5, 2.8, 2.0, (5, 6))]):
    b = Builder(f"MG_RuinArch_{i + 1:02d}", MG, (ax, ay, WATER), ["Stone", "Moss", "Rune"])
    arch(b, (ax, ay, WATER - 0.2), span, ah, 0.55, miss)
    hanging_moss(b, (ax - span * 0.2, ay - 0.3, WATER + ah + span * 0.45), 1.0, 5)
    hanging_moss(b, (ax + span * 0.25, ay - 0.3, WATER + ah + span * 0.4), 0.8, 4)
    box(b, (ax, ay - 0.32, WATER + ah + span / 2 + 0.05), (0.25, 0.04, 0.3), key="Rune")
    b.done()

# Floating ancient shards drifting above the far marsh (out of the boss's air space and away from the moon).
b = Builder("MG_FloatingShards", MG, (0, 26.0, 5.0), ["Rock", "Moss", "Rune"])
for (sx, sy, sz, ss) in [(-12.0, 24.0, 6.6, 0.6), (-10.2, 27.0, 8.4, 0.4), (-15.0, 28.0, 8.0, 0.5),
                         (10.0, 25.0, 7.2, 0.55), (12.4, 27.5, 5.8, 0.7), (16.5, 24.0, 7.8, 0.4)]:
    shard(b, (sx, sy, sz), ss)
b.done()

# Giant glowing mushrooms (replace the old cylinder+sphere ones), 28..36 deep.
giants = [(-22.0, 30.0, 7.5), (-16.5, 33.0, 6.3), (-10.5, 31.0, 5.2), (-3.5, 35.0, 1.9), (4.5, 34.0, 2.1), (10.5, 30.0, 5.8), (17.0, 33.0, 5.4), (22.5, 31.0, 7.2)]
for i, (gx, gy, gh) in enumerate(giants):
    b = Builder(f"MG_GiantMushroom_{i + 1:02d}", MG, (gx, gy, WATER), ["Stalk", "CapCyan", "CapPink", "Gill", "Rock", "Moss"])
    mushroom(b, (gx, gy, WATER), gh, gh * 0.4, (R.uniform(-0.06, 0.06), 0), "CapCyan" if i % 2 == 0 else "CapPink", True, 28)
    for k in range(R.randint(1, 3)):
        h = gh * R.uniform(0.2, 0.4)
        mushroom(b, (gx + R.uniform(0.8, 1.8) * R.choice((-1, 1)), gy + R.uniform(-1, 1), WATER), h, h * 0.45,
                 (R.uniform(-0.2, 0.2), 0), "CapPink" if i % 2 == 0 else "CapCyan", True, 16)
    rock(b, (gx, gy, WATER - 0.2), (gh * 0.3, gh * 0.25, 0.5), sub=2, amp=0.3)
    b.done()


# ============================================================================ detail pass: shelf fungi, lily pads, floating orbs
def shelf(b, pos, r, facing, key="CapCyan"):
    """A bracket fungus stuck to a trunk: a half-disc shelf facing 'facing' (radians), glowing rim, gill underside."""
    p = Vector(pos)
    n = 9
    top, rim = [], []
    for k in range(n + 1):
        a = facing - math.pi / 2 + math.pi * k / n
        d = Vector((math.cos(a), math.sin(a), 0))
        top.append(b.bm.verts.new(p + d * r * 0.25 + Vector((0, 0, r * 0.18)) - b.center))
        rim.append(b.bm.verts.new(p + d * r + Vector((0, 0, -r * 0.05)) - b.center))
    under = b.bm.verts.new(p - Vector((0, 0, r * 0.15)) - b.center)
    ci, gi = b.idx(key), b.idx("Gill")
    for k in range(n):
        f = b.bm.faces.new((top[k], rim[k], rim[k + 1], top[k + 1])); f.material_index = ci
        f = b.bm.faces.new((rim[k + 1], rim[k], under)); f.material_index = gi


def lily(b, pos, r, flower=False):
    """A floating lily pad (a disc with a notch) and sometimes a small glowing bloom."""
    p = Vector(pos) - b.center
    n = 14
    notch = R.uniform(0, 2 * math.pi)
    c = b.bm.verts.new(p + Vector((0, 0, 0.02)))
    ring = []
    for k in range(n):
        a = notch + 0.35 + (2 * math.pi - 0.7) * k / (n - 1)
        ring.append(b.bm.verts.new(p + Vector((math.cos(a) * r, math.sin(a) * r, R.uniform(-0.01, 0.01)))))
    for k in range(n - 1):
        f = b.bm.faces.new((c, ring[k], ring[k + 1])); f.material_index = b.idx("Moss")
    if flower:
        for k in range(5):
            a = 2 * math.pi * k / 5
            m = Matrix.Translation(p + Vector((math.cos(a) * r * 0.15, math.sin(a) * r * 0.15, 0.08))) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Diagonal((r * 0.18, r * 0.07, r * 0.09, 1.0))
            b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=1, radius=1.0, matrix=m)["verts"], "CapPink")


# Shelf fungi on the giant stalks and the near pillars (on the camera side, -Y).
for o in [o for o in MG.objects if o.name.startswith("MG_GiantMushroom") or o.name.startswith("MG_RuinPillar")]:
    giant = o.name.startswith("MG_Giant")
    gx, gy = o.location.x, o.location.y
    gh = next(g[2] for g in giants if abs(g[0] - gx) < 0.01) if giant else next(r[2] for r in ruins if abs(r[0] - gx) < 0.01)
    b = Builder(o.name.replace("MG_", "MG_Shelves_"), MG, (gx, gy, WATER), ["CapCyan", "CapPink", "Gill"])
    rad = (gh * 0.4) * 0.16 * 0.9 if giant else 0.42
    for k in range(R.randint(2, 4)):
        z = WATER + gh * R.uniform(0.15, 0.55)
        a = R.uniform(-2.4, -0.7)
        p = (gx + math.cos(a) * rad, gy + math.sin(a) * rad, z)
        shelf(b, p, R.uniform(0.18, 0.32) * (1.4 if giant else 1.0), a, "CapCyan" if R.random() < 0.6 else "CapPink")
    b.done()

# Lily pads drifting in the shallows behind the bank.
b = Builder("MG_LilyPads", MG, (0, 8.0, WATER), ["Moss", "CapPink"])
for _ in range(34):
    x = R.uniform(-20, 20)
    y = R.uniform(3.5, 15)
    lily(b, (x, y, WATER + 0.06), R.uniform(0.25, 0.6), R.random() < 0.2)
b.done()

# Pink floating orbs (separate objects so Unity can bob them), hovering over the water, out of the play space.
for i, (ox, oy, oz, r) in enumerate([(-12.5, 6.5, 3.2, 0.16), (-8.5, 11.0, 4.6, 0.12), (-15.5, 14.0, 5.2, 0.2), (-3.5, 14.0, 6.2, 0.1),
                                     (6.0, 12.0, 5.4, 0.12), (9.5, 7.0, 3.6, 0.16), (13.5, 15.0, 4.8, 0.2), (16.0, 9.0, 2.8, 0.14),
                                     (-19.0, 10.0, 3.9, 0.18), (19.5, 12.0, 4.2, 0.18)]):
    b = Builder(f"MG_FloatingOrb_{i + 1:02d}", MG, (ox, oy, oz), ["CapPink", "Rune"])
    bulb(b, (ox, oy, oz), r, "CapPink")
    bulb(b, (ox, oy, oz), r * 0.55, "Rune")   # brighter core (inside; shows when the outer is translucent)
    b.done(smooth=True)
# ============================================================================ BACKGROUND (y 40 .. 66)
BG = COL["Background"]
MOON = Vector((-5.5, 9.4))      # (x, height) of the moon and the ringed planet in the Unity backdrop: keep them clear
PLANET = Vector((14.0, 10.4))


def sky_cap(x, h):
    """Lower a silhouette's height near the moon and the planet so neither is ever covered."""
    for c, r in ((MOON, 4.0), (PLANET, 3.0)):
        if abs(x - c.x) < r:
            h = min(h, c.y - 2.6)
    return h


# Canopy bands: giant mushroom silhouettes (caps glow through the fog) and soft tree crowns, in three layers.
for band, yc in enumerate((40, 50, 61)):
    b = Builder(f"BG_Canopy_{band + 1}", BG, (0, yc, -0.4), ["Stalk", "CapCyan", "CapPink", "Gill", "Foliage", "Silhouette"])
    x = -26 + R.uniform(0, 2)
    while x < 26:
        top = sky_cap(x, R.uniform(2.6, 4.2) + band * 1.1)
        if R.random() < 0.3:
            h = top / 1.15
            mushroom(b, (x, yc + R.uniform(-2, 2), -0.4), h, h * R.uniform(0.24, 0.3), (R.uniform(-0.08, 0.08), 0),
                     "CapCyan" if R.random() < 0.6 else "CapPink", False, 16)
        else:
            crown = R.uniform(1.0, 1.6) + band * 0.25
            canopy_tree(b, (x, yc + R.uniform(-2, 2), -0.4), max(1.5, top - crown * 1.1), crown)
        x += R.uniform(2.8, 4.6)
    b.done()

# Layered cliffs (a nearer and a farther band), lower in the middle and under the moon and planet.
for band, (yc, hmin, hmax) in enumerate([(48, 4.5, 7.5), (60, 6.5, 10.5)]):
    xs = [-26, -18, -10, -2, 6, 14, 22] if band == 0 else [-28, -19, -9, 1, 11, 21, 29]
    for i, cx in enumerate(xs):
        h = sky_cap(cx, R.uniform(hmin, hmax) * (0.7 if abs(cx) < 6 else 1.0))
        b = Builder(f"BG_Cliff_{band + 1}_{i + 1:02d}", BG, (cx, yc, -0.5), ["Silhouette", "Moss"])
        cliff(b, (cx + R.uniform(-1, 1), yc + R.uniform(-2, 2), -0.5), R.uniform(7, 10), R.uniform(4, 6), h)
        b.done()

# Distant ancient structures: ruined towers with a lit window, a great gateway, a broken bridge, floating isles.
for i, (tx, ty, th) in enumerate([(-14.0, 55, 8.5), (2.5, 57, 6.0), (20.0, 53, 9.0)]):
    b = Builder(f"BG_RuinTower_{i + 1:02d}", BG, (tx, ty, -0.3), ["Silhouette", "CapCyan"])
    tower(b, (tx, ty, -0.3), sky_cap(tx, th), R.uniform(0.8, 1.1))
    b.done()
b = Builder("BG_GreatGate", BG, (8.5, 45.0, -0.3), ["Stone", "Moss", "Rune"])
gate(b, (8.5, 45.0, -0.3), 4.0, 4.6)
b.done()
b = Builder("BG_RuinBridge_01", BG, (-20.5, 50.0, 5.0), ["Silhouette"])
for k in range(7):
    if k == 4:
        continue   # The broken span.
    box(b, (-25.5 + k * 1.6, 50.0, 5.4 + math.sin(k / 6 * math.pi) * 0.6), (1.5, 1.4, 0.5), key="Silhouette", chip=0.06)
for px in (-25.5, -15.9):
    box(b, (px, 50.0, 2.5), (1.0, 1.0, 6.0), key="Silhouette", chip=0.06)
b.done()
b = Builder("BG_FloatingIsles", BG, (0, 58.0, 8.0), ["Rock", "Moss", "Rune", "Foliage"])
for (ix, iy, iz, s) in [(-19.0, 58.0, 8.6, 1.6), (-12.0, 62.0, 8.6, 1.0), (21.5, 57.0, 8.2, 1.4)]:
    shard(b, (ix, iy, iz), s)
    for k in range(2):   # a tuft of canopy on top
        m = Matrix.Translation(Vector((ix + R.uniform(-0.4, 0.4) * s, iy, iz + s * 0.95)) - b.center) @ Matrix.Diagonal((s * 0.5, s * 0.45, s * 0.4, 1.0))
        vv = bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"]
        lumpy(vv, 0.15, 0.8, R.random() * 20)
        b.tag(vv, "Foliage")
b.done()

# ============================================================================ LIGHTING_REF (preview only, not exported)
LR = COL["Lighting_Ref"]
cd = bpy.data.cameras.new("REF_ArenaCamera")
cd.type = "ORTHO"
cd.ortho_scale = 7.4 * 2 * (1280 / 720)      # Unity's ortho size is half the HEIGHT; Blender's scale is the wider side.
cd.clip_start, cd.clip_end = 0.3, 200
cam = bpy.data.objects.new("REF_ArenaCamera", cd)
cam.location = (0, -30, 4.2)
cam.rotation_euler = (math.radians(90), 0, 0)
LR.objects.link(cam)
scn.camera = cam
# The fight view: ArenaCamera zooms 1.6x on the player in play (ortho size 4.625, centre y about 1.4).
cd2 = bpy.data.cameras.new("REF_FightCamera")
cd2.type = "ORTHO"
cd2.ortho_scale = 4.625 * 2 * (1280 / 720)
cd2.clip_start, cd2.clip_end = 0.3, 200
cam2 = bpy.data.objects.new("REF_FightCamera", cd2)
cam2.location = (0, -30, 1.4)
cam2.rotation_euler = (math.radians(90), 0, 0)
LR.objects.link(cam2)
scn.render.resolution_x, scn.render.resolution_y = 1280, 720

# Unity sun: Euler (38, 28, 0) -> its forward vector, mapped into Blender axes (x, z, y).
yaw, pitch = math.radians(28), math.radians(38)
fwd_unity = Vector((math.sin(yaw) * math.cos(pitch), -math.sin(pitch), math.cos(yaw) * math.cos(pitch)))
fwd = Vector((fwd_unity.x, fwd_unity.z, fwd_unity.y))
sd = bpy.data.lights.new("REF_Sun", "SUN"); sd.energy = 2.2; sd.color = (0.8, 0.9, 1.0)
sun = bpy.data.objects.new("REF_Sun", sd)
sun.rotation_euler = fwd.to_track_quat("-Z", "Y").to_euler()
LR.objects.link(sun)
for name, loc, col, e in (("REF_MintGlow", (-8, -3, 4), (0.45, 1.0, 0.8), 600), ("REF_PinkGlow", (8, -3, 4), (1.0, 0.6, 0.85), 500)):
    ld = bpy.data.lights.new(name, "POINT"); ld.energy = e; ld.color = col; ld.shadow_soft_size = 0.5
    lo = bpy.data.objects.new(name, ld); lo.location = loc; LR.objects.link(lo)

# Stand-ins for what the Unity scene already has (to judge the composition): the bank, the water, the moon.
ref = Builder("REF_StageBank", LR, (0, 0.5, -1.5), ["Moss"])
box(ref, (0, 0.5, -1.5), (30, 5, 3), key="Moss")
ref.done()
ref = Builder("REF_Water", LR, (0, 40, -0.4), ["Foliage"])
box(ref, (0, 40, -0.4), (220, 76, 0.1), key="Foliage")
ref.done()
ref = Builder("REF_Moon", LR, (-5.5, 34, 9.4), ["Lamp"])
bulb(ref, (-5.5, 34, 9.4), 1.4, "Lamp")
bulb(ref, (14.0, 36, 10.4), 0.9, "Lamp")
for hx, hy in ((-17, 23), (-10, 24), (10, 25), (17, 23)):   # frog huts (0.75 scale, ~2.6 m tall)
    m = Matrix.Translation(Vector((hx, hy, 0.8)) - ref.center) @ Matrix.Diagonal((1.1, 1.1, 1.0, 1.0))
    ref.tag(bmesh.ops.create_icosphere(ref.bm, subdivisions=2, radius=1.0, matrix=m)["verts"], "Lamp")
ref.done()

# World: the arena's sky colour. Unity's linear fog (31..105 m from the camera) is previewed with a mist pass
# blended over the render in the compositor; it isn't part of anything exported.
w = bpy.data.worlds.get("BB_MarshArena_World") or bpy.data.worlds.new("BB_MarshArena_World")
w.use_nodes = True
nt = w.node_tree
bg = next(n for n in nt.nodes if n.type == "BACKGROUND")
bg.inputs["Color"].default_value = (0.07, 0.16, 0.2, 1)
bg.inputs["Strength"].default_value = 1.0
out = next(n for n in nt.nodes if n.type == "OUTPUT_WORLD")
for l in list(out.inputs["Volume"].links):
    nt.links.remove(l)
scn.world = w
w.mist_settings.start = 31.0
w.mist_settings.depth = 74.0
try:
    w.mist_settings.falloff = "LINEAR"
except TypeError:
    pass
scn.view_layers[0].use_pass_mist = True
FOG_RGB = (0.07, 0.16, 0.2, 1.0)
try:
    tree = bpy.data.node_groups.get("BB_FogPreview") or bpy.data.node_groups.new("BB_FogPreview", "CompositorNodeTree")
    tree.nodes.clear()
    if not any(s.name == "Image" for s in tree.interface.items_tree):
        tree.interface.new_socket("Image", in_out="OUTPUT", socket_type="NodeSocketColor")
    rl = tree.nodes.new("CompositorNodeRLayers"); rl.scene = scn
    mix = tree.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
    go = tree.nodes.new("NodeGroupOutput")
    tree.links.new(rl.outputs["Mist"], mix.inputs[0])
    tree.links.new(rl.outputs["Image"], mix.inputs[6])
    mix.inputs[7].default_value = FOG_RGB
    tree.links.new(mix.outputs[2], go.inputs[0])
    scn.compositing_node_group = tree
    scn.render.use_compositing = True
    print("fog preview: compositor ok")
except Exception as e:
    print("fog preview unavailable:", e)
scn.view_settings.view_transform = next((t for t in ("AgX", "Filmic", "Standard") if t in [i.identifier for i in scn.view_settings.bl_rna.properties["view_transform"].enum_items]), "Standard")
try:
    scn.eevee.use_bloom = True
except AttributeError:
    pass

tris = 0
for c in ("Foreground", "Midground", "Background"):
    for o in COL[c].objects:
        tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
print("marsh env built:", {c: len(COL[c].objects) for c in COL}, "triangles (exported layers):", tris)
