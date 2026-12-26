"""
Shared building blocks for Bloom Beyond arena environment sets (exec'd by each *_env_build.py).

The blocks are the marsh set's (marsh_env_build.py), unchanged, plus new ones for the other sets. They paint
with material KEYS ("Rock", "Moss", "Stone", "Rune", ...): each set fills the global M with its own materials
for those keys, so the same pillar is mossy marble on the sky island and ash-dusted basalt in the volcano.

Needs in the caller's globals before exec: R (random.Random), and then M (dict key -> material) before building.
Axes: Blender X = Unity X, Blender Y = Unity Z (depth), Blender Z = Unity Y (up).
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, noise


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




# ============================================================================ scene plumbing
def setup_scene(scene_name, prefix):
    """The set's own scene with <prefix>_Foreground/_Midground/_Background/_Lighting_Ref, emptied for a clean rebuild."""
    scn = bpy.data.scenes.get(scene_name) or bpy.data.scenes.new(scene_name)
    col = {}
    for n in ("Foreground", "Midground", "Background", "Lighting_Ref"):
        name = f"{prefix}_{n}"
        c = bpy.data.collections.get(name) or bpy.data.collections.new(name)
        if c.name not in scn.collection.children:
            scn.collection.children.link(c)
        col[n] = c
    for c in col.values():
        for o in list(c.objects):
            data = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            if data is not None and data.users == 0:
                if isinstance(data, bpy.types.Mesh): bpy.data.meshes.remove(data)
                elif isinstance(data, bpy.types.Camera): bpy.data.cameras.remove(data)
                elif isinstance(data, bpy.types.Light): bpy.data.lights.remove(data)
    return scn, col


def preview(scn, col, prefix, sky, fog_start, fog_end, sun_euler_unity=(38, 28), sun_rgb=(1, 1, 1), sun_energy=2.2, glows=()):
    """Lighting_Ref: the arena + fight cameras, a sun matching Unity's, coloured point lights, world = sky, mist = fog."""
    LR = col["Lighting_Ref"]
    for nm, size, y in (("REF_ArenaCamera", 7.4, 4.2), ("REF_FightCamera", 4.625, 1.4)):
        cd = bpy.data.cameras.new(nm); cd.type = "ORTHO"; cd.ortho_scale = size * 2 * (1280 / 720); cd.clip_start, cd.clip_end = 0.3, 220
        cam = bpy.data.objects.new(nm, cd); cam.location = (0, -30, y); cam.rotation_euler = (math.radians(90), 0, 0); LR.objects.link(cam)
        if nm == "REF_ArenaCamera": scn.camera = cam
    scn.render.resolution_x, scn.render.resolution_y = 1280, 720
    pitch, yaw = math.radians(sun_euler_unity[0]), math.radians(sun_euler_unity[1])
    fu = Vector((math.sin(yaw) * math.cos(pitch), -math.sin(pitch), math.cos(yaw) * math.cos(pitch)))
    sd = bpy.data.lights.new(f"REF_{prefix}_Sun", "SUN"); sd.energy = sun_energy; sd.color = sun_rgb
    sun = bpy.data.objects.new(f"REF_{prefix}_Sun", sd); sun.rotation_euler = Vector((fu.x, fu.z, fu.y)).to_track_quat("-Z", "Y").to_euler(); LR.objects.link(sun)
    for i, (loc, rgb, e) in enumerate(glows):
        ld = bpy.data.lights.new(f"REF_{prefix}_Glow{i}", "POINT"); ld.energy = e; ld.color = rgb; ld.shadow_soft_size = 0.5
        lo = bpy.data.objects.new(f"REF_{prefix}_Glow{i}", ld); lo.location = loc; LR.objects.link(lo)
    w = bpy.data.worlds.get(f"BB_{prefix}_World") or bpy.data.worlds.new(f"BB_{prefix}_World")
    w.use_nodes = True
    nt = w.node_tree
    bg = next(n for n in nt.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (*sky, 1); bg.inputs["Strength"].default_value = 1.0
    scn.world = w
    w.mist_settings.start = fog_start; w.mist_settings.depth = fog_end - fog_start
    try: w.mist_settings.falloff = "LINEAR"
    except TypeError: pass
    scn.view_layers[0].use_pass_mist = True
    try:
        tree = bpy.data.node_groups.get(f"BB_{prefix}_Fog") or bpy.data.node_groups.new(f"BB_{prefix}_Fog", "CompositorNodeTree")
        tree.nodes.clear()
        if not any(s.name == "Image" for s in tree.interface.items_tree):
            tree.interface.new_socket("Image", in_out="OUTPUT", socket_type="NodeSocketColor")
        rl = tree.nodes.new("CompositorNodeRLayers"); rl.scene = scn
        mix = tree.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
        go = tree.nodes.new("NodeGroupOutput")
        tree.links.new(rl.outputs["Mist"], mix.inputs[0]); tree.links.new(rl.outputs["Image"], mix.inputs[6])
        mix.inputs[7].default_value = (*sky, 1.0)
        tree.links.new(mix.outputs[2], go.inputs[0])
        scn.compositing_node_group = tree; scn.render.use_compositing = True
    except Exception as e:
        print("fog preview unavailable:", e)
    vt = [i.identifier for i in scn.view_settings.bl_rna.properties["view_transform"].enum_items]
    scn.view_settings.view_transform = next((t for t in ("AgX", "Filmic", "Standard") if t in vt), "Standard")
    return LR


def report(col, label):
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for c in ("Foreground", "Midground", "Background") for o in col[c].objects)
    print(label, "built:", {c: len(col[c].objects) for c in col}, "triangles (exported layers):", tris)


# ============================================================================ new blocks (volcano, sky, crystal sets)
def hex_columns(b, pos, count, h, r=0.32, spread=0.9, key="Rock", top_key="Moss"):
    """Basalt organ pipes: a tight cluster of hexagonal columns of stepped heights, tops tagged top_key."""
    p0 = Vector(pos)
    cells = []
    ring = 0
    while len(cells) < count:
        n = 1 if ring == 0 else ring * 6
        for k in range(n):
            a = 2 * math.pi * k / n + ring * 0.3
            cells.append(p0 + Vector((math.cos(a), math.sin(a) * 0.7, 0)) * ring * r * 1.75)
        ring += 1
    for i, c in enumerate(cells[:count]):
        d = (c - p0).length / max(0.01, spread)
        hh = max(0.3, h * (1.0 - 0.35 * d) * R.uniform(0.75, 1.05))
        v = drum(b, c + Vector((0, 0, hh / 2)), r, hh, 6, 0.0, key)
        top = max(q.co.z for q in v)
        tilt = Vector((R.uniform(-1, 1), R.uniform(-1, 1), 0)) * 0.12
        for q in v:
            if q.co.z > top - 0.01:
                q.co.z += (q.co.xy - (c - b.center).xy).dot(tilt.xy)
        for f in {f for q in v for f in q.link_faces}:
            f.normal_update()
            if f.normal.z > 0.8:
                f.material_index = b.idx(top_key)


def crystal(b, pos, h, r, tilt=(0.0, 0.0), sides=6, key="Crystal"):
    """One pointed crystal: a prism with a faceted tip, leaning by tilt (radians about X and Y)."""
    p = Vector(pos)
    m = (Matrix.Translation(p - b.center) @ Matrix.Rotation(tilt[0], 4, "X") @ Matrix.Rotation(tilt[1], 4, "Y")
         @ Matrix.Rotation(R.uniform(0, 1), 4, "Z"))
    body = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=sides, radius1=r, radius2=r * 0.9, depth=h * 0.78,
                                 matrix=m @ Matrix.Translation((0, 0, h * 0.39)))["verts"]
    tip = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=sides, radius1=r * 0.9, radius2=0.0, depth=h * 0.24,
                                matrix=m @ Matrix.Translation((0, 0, h * 0.78 + h * 0.12)))["verts"]
    b.tag(body + tip, key)
    return body + tip


def crystal_cluster(b, pos, h, r, count=5, key="Crystal", spread=1.0):
    """A burst of crystals fanning out from one root, the tallest in the middle."""
    p = Vector(pos)
    crystal(b, p, h, r, (R.uniform(-0.1, 0.1), R.uniform(-0.1, 0.1)), key=key)
    for i in range(count - 1):
        a = 2 * math.pi * i / max(1, count - 1) + R.uniform(-0.3, 0.3)
        off = Vector((math.cos(a), math.sin(a) * 0.6, 0)) * r * spread * R.uniform(0.8, 1.6)
        lean = 0.35 + R.uniform(0, 0.35)
        crystal(b, p + off, h * R.uniform(0.35, 0.7), r * R.uniform(0.45, 0.75), (-math.sin(a) * lean, math.cos(a) * lean), key=key)


def cloud(b, pos, size, puffs=7, key="Cloud", shade_key=None):
    """A soft cloud bank: overlapping squashed blobs, flatter underneath; lower puffs take the shade material."""
    p = Vector(pos)
    for i in range(puffs):
        t = (i / max(1, puffs - 1)) - 0.5
        c = p + Vector((t * size[0] * 0.85, R.uniform(-0.3, 0.3) * size[1], R.uniform(-0.15, 0.3) * size[2]))
        s = R.uniform(0.35, 0.6) * min(size[0], size[2] * 2.2)
        sz = Vector((s, s * size[1] / size[0] * 1.6, s * 0.62))
        m = Matrix.Translation(c - b.center) @ Matrix.Diagonal((*sz, 1.0))
        v = bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"]
        lumpy(v, 0.08, 0.6, R.random() * 40, flatten=(c - b.center).z - sz.z * 0.45)
        b.tag(v, key)
        if shade_key:
            for f in {f for q in v for f in q.link_faces}:
                f.normal_update()
                if f.normal.z < -0.3:
                    f.material_index = b.idx(shade_key)


def strip(b, top, bottom, width, key, wobble=0.0, segs=6):
    """A thin flat ribbon from top to bottom facing the camera (lava falls, waterfalls, light shafts)."""
    t, bo = Vector(top), Vector(bottom)
    prev = None
    for k in range(segs + 1):
        f = k / segs
        c = t.lerp(bo, f) + Vector((math.sin(f * 7 + t.x) * wobble, 0, 0))
        w = width * (1.0 + 0.25 * f)
        pair = (b.bm.verts.new(c - b.center - Vector((w / 2, 0, 0))), b.bm.verts.new(c - b.center + Vector((w / 2, 0, 0))))
        if prev:
            face = b.bm.faces.new((prev[0], prev[1], pair[1], pair[0]))
            face.material_index = b.idx(key)
        prev = pair


def island(b, pos, r, depth, top_key="Moss", key="Rock"):
    """A floating island: a flat grassy top over a craggy inverted cone of rock."""
    p = Vector(pos)
    m = Matrix.Translation(p - b.center - Vector((0, 0, depth / 2))) @ Matrix.Rotation(math.pi, 4, "X")
    v = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=10, radius1=r, radius2=r * 0.12, depth=depth, matrix=m)["verts"]
    lumpy(v, 0.22, 1.0 / r, R.random() * 30)
    b.tag(v, key)
    lid = bmesh.ops.create_cone(b.bm, cap_ends=True, segments=10, radius1=r * 1.04, radius2=r * 0.98, depth=0.22,
                                matrix=Matrix.Translation(p - b.center + Vector((0, 0, 0.04))))["verts"]
    lumpy(lid, 0.06, 1.0 / r, R.random() * 30)
    b.tag(lid, top_key)
    for _ in range(int(r * 1.5)):
        q = p + Vector((R.uniform(-0.7, 0.7) * r, R.uniform(-0.5, 0.5) * r, -depth * R.uniform(0.25, 0.6)))
        rock(b, q, (r * 0.18, r * 0.18, r * 0.15), sub=1, amp=0.3, key=key, moss=False)


def cone_peak(b, base, r, h, key="Silhouette", crater_key=None, ridges=9):
    """A volcano / mountain: a ridged cone with a ragged (optionally glowing) crater rim."""
    p = Vector(base)
    n = 9
    pts = [p + Vector((0, 0, h * i / n)) for i in range(n + 1)]
    rad = [r * (1 - 0.84 * (i / n) ** 0.8) for i in range(n + 1)]
    rings = ring_tube(b, pts, rad, ridges * 4, key)
    seed = Vector((R.random() * 40, R.random() * 40, 0))
    c = p - b.center
    for i, ring in enumerate(rings):
        rel = i / n
        for q in ring:
            ang = math.atan2(q.co.y - c.y, q.co.x - c.x)
            ridge = 0.1 * math.cos(ang * ridges) * (1 - rel)
            d = Vector((q.co.x - c.x, q.co.y - c.y, 0))
            q.co.xy = (c + d * (1 + ridge + noise.fractal(q.co * 0.08 + seed, 0.5, 2.0, 3) * 0.12)).xy
            if i == n:
                q.co.z += noise.noise(q.co * 0.4 + seed) * 0.8   # ragged crater rim
    if crater_key:
        m = Matrix.Translation(c + Vector((0, 0, h - 0.1))) @ Matrix.Diagonal((r * 0.15, r * 0.15, 0.3, 1.0))
        b.tag(bmesh.ops.create_icosphere(b.bm, subdivisions=2, radius=1.0, matrix=m)["verts"], crater_key)


def dome_temple(b, base, r, h, key="Stone", roof_key="Gold"):
    """A round temple: stepped plinth, a ring of columns, an entablature drum and a dome with a finial."""
    p = Vector(base)
    for k in range(3):
        drum(b, p + Vector((0, 0, 0.15 + k * 0.3)), r * (1.25 - k * 0.08), 0.3, 16, 0.0, key)
    n = 10
    for i in range(n):
        a = 2 * math.pi * i / n
        drum(b, p + Vector((math.cos(a) * r, math.sin(a) * r, 0.9 + h / 2)), r * 0.1, h, 8, 0.0, key)
    drum(b, p + Vector((0, 0, 0.9 + h + 0.25)), r * 1.08, 0.5, 16, 0.0, key)
    m = Matrix.Translation(p - b.center + Vector((0, 0, 0.9 + h + 0.5))) @ Matrix.Diagonal((r, r, r * 0.8, 1.0))
    v = bmesh.ops.create_uvsphere(b.bm, u_segments=16, v_segments=8, radius=1.0, matrix=m)["verts"]
    for q in v:
        q.co.z = max(q.co.z, (p - b.center).z + 0.9 + h + 0.5)
    b.tag(v, roof_key)
    bulb(b, p + Vector((0, 0, 0.9 + h + 0.5 + r * 0.82)), r * 0.08, roof_key)


def chimes(b, top, count=3, length=0.5, key="Gold"):
    """Little hanging bells on threads."""
    t = Vector(top)
    for k in range(count):
        x = (k - (count - 1) / 2) * 0.14
        L = length * (0.7 + 0.15 * k)
        ring_tube(b, [t + Vector((x, 0, 0)), t + Vector((x, 0, -L))], [0.008, 0.008], 3, key)
        drum(b, t + Vector((x, 0, -L - 0.06)), 0.045, 0.12, 6, 0.0, key)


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


