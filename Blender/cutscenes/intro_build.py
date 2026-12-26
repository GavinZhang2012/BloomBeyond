"""
Bloom Beyond cutscene #1: intro.mp4 (18 s, 432 frames @ 24 fps).
The Hollow Core pulses, implodes and shatters; three Star-Seeds spiral out of the flash and streak off
to Glimmermarsh (teal), Cinder-4 (amber) and Whisper-Ring (violet). Title, fade to black.

Run inside Blender:  exec(open(r"<repo>/Blender/cutscenes/intro_build.py").read(), {"REPO": r"<repo>"})
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Euler

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
base = {}
exec(open(REPO + r"\Blender\bb_cutscene_base.py").read(), base)
random.seed(7)

scn = base["make_base_scene"]("BB_Intro", seconds=18)
FLASH = 228          # The shatter frame.
LAUNCH = 290         # Seeds leave.
ARRIVE = 392         # Seeds reach the planets.


def link(o):
    scn.collection.objects.link(o)
    return o


def key(o, path, f, v):
    setattr(o, path, v)
    o.keyframe_insert(path, frame=f)


def key_emit(mat, f, v):
    s = mat.node_tree.nodes["Emission"].inputs[1]
    s.default_value = v
    s.keyframe_insert("default_value", frame=f)


def vis(o, f, show):
    """Keyframed render visibility (spent glow objects must vanish, not turn into black shapes)."""
    o.hide_render = not show; o.hide_viewport = False
    o.keyframe_insert("hide_render", frame=f)


def ease_all(obj_or_data, kind="BEZIER"):
    ad = obj_or_data.animation_data
    if not ad or not ad.action: return
    for fc in _fcurves(ad.action):
        for k in fc.keyframe_points: k.interpolation = kind


def _fcurves(action):
    if hasattr(action, "fcurves") and action.fcurves is not None:
        try: return list(action.fcurves)
        except Exception: pass
    out = []
    for layer in getattr(action, "layers", []):
        for strip in layer.strips:
            for bag in strip.channelbags: out.extend(bag.fcurves)
    return out


def sphere(name, r, mat, seg=48, rings=24, loc=(0, 0, 0)):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=r)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    me.materials.append(mat)
    o = link(bpy.data.objects.new(name, me)); o.location = loc
    return o


def torus(name, major, minor, mat):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    segs, sides = 96, 10
    verts = []
    for i in range(segs):
        a = 2 * math.pi * i / segs
        row = []
        for j in range(sides):
            b = 2 * math.pi * j / sides
            r = major + minor * math.cos(b)
            row.append(bm.verts.new((r * math.cos(a), r * math.sin(a), minor * math.sin(b))))
        verts.append(row)
    for i in range(segs):
        for j in range(sides):
            bm.faces.new((verts[i][j], verts[(i + 1) % segs][j], verts[(i + 1) % segs][(j + 1) % sides], verts[i][(j + 1) % sides]))
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    me.materials.append(mat)
    return link(bpy.data.objects.new(name, me))


def halo_mat(name, color, strength, power=2.5):
    """Transparent rim glow (atmosphere / halo): emission that only shows at grazing angles."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; N.clear()
    out = N.new("ShaderNodeOutputMaterial")
    lw = N.new("ShaderNodeLayerWeight"); lw.inputs["Blend"].default_value = 0.35
    pw = N.new("ShaderNodeMath"); pw.operation = "POWER"; pw.inputs[1].default_value = power
    tr = N.new("ShaderNodeBsdfTransparent")
    em = N.new("ShaderNodeEmission"); em.name = "Emission"
    em.inputs[0].default_value = (*color, 1); em.inputs[1].default_value = strength
    mix = N.new("ShaderNodeMixShader")
    nt.links.new(lw.outputs["Facing"], pw.inputs[0])              # Facing ~0 head-on, ~1 at the rim: glows at the edge only.
    nt.links.new(pw.outputs[0], mix.inputs[0])
    nt.links.new(tr.outputs[0], mix.inputs[1])
    nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs[0])
    if hasattr(m, "surface_render_method"): m.surface_render_method = "BLENDED"
    return m


def planet_mat(name, dark, light, glow_col, glow_strength, scale, kind):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links
    b = next(n for n in N if n.type == "BSDF_PRINCIPLED")
    b.inputs["Roughness"].default_value = 0.8
    tex = N.new("ShaderNodeTexNoise"); tex.inputs["Scale"].default_value = scale; tex.inputs["Detail"].default_value = 8
    ramp = N.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (*dark, 1); ramp.color_ramp.elements[1].color = (*light, 1)
    L.new(tex.outputs["Fac"], ramp.inputs["Fac"]); L.new(ramp.outputs["Color"], b.inputs["Base Color"])
    # Glowing detail: marsh lights / lava cracks / storm bands.
    if kind == "cracks":
        g = N.new("ShaderNodeTexVoronoi"); g.feature = "DISTANCE_TO_EDGE"; g.inputs["Scale"].default_value = scale * 1.6
        gr = N.new("ShaderNodeValToRGB"); gr.color_ramp.elements[0].position = 0.0; gr.color_ramp.elements[0].color = (1, 1, 1, 1)
        gr.color_ramp.elements[1].position = 0.05; gr.color_ramp.elements[1].color = (0, 0, 0, 1)
        L.new(g.outputs["Distance"], gr.inputs["Fac"]); src = gr.outputs["Color"]
    elif kind == "bands":
        g = N.new("ShaderNodeTexWave"); g.inputs["Scale"].default_value = scale * 0.6; g.inputs["Distortion"].default_value = 6
        gr = N.new("ShaderNodeValToRGB"); gr.color_ramp.elements[0].position = 0.7; gr.color_ramp.elements[1].position = 1.0
        L.new(g.outputs["Fac"], gr.inputs["Fac"]); src = gr.outputs["Color"]
    else:
        g = N.new("ShaderNodeTexNoise"); g.inputs["Scale"].default_value = scale * 3
        gr = N.new("ShaderNodeValToRGB"); gr.color_ramp.elements[0].position = 0.62; gr.color_ramp.elements[1].position = 0.75
        L.new(g.outputs["Fac"], gr.inputs["Fac"]); src = gr.outputs["Color"]
    b.inputs["Emission Color"].default_value = (*glow_col, 1)
    mulc = N.new("ShaderNodeMixRGB"); mulc.blend_type = "MULTIPLY"; mulc.inputs[0].default_value = 1
    mulc.inputs[2].default_value = (*glow_col, 1)
    L.new(src, mulc.inputs[1]); L.new(mulc.outputs[0], b.inputs["Emission Color"])
    b.inputs["Emission Strength"].default_value = glow_strength
    return m


# ------------------------------------------------------------------ The Hollow Core
CORE_R = 2.0
core_mat = bpy.data.materials.new("Intro_CorePlasma"); core_mat.use_nodes = True
nt = core_mat.node_tree; N = nt.nodes; N.clear()
out = N.new("ShaderNodeOutputMaterial")
em = N.new("ShaderNodeEmission"); em.name = "Emission"
noise = N.new("ShaderNodeTexNoise"); noise.noise_dimensions = "4D"; noise.inputs["Scale"].default_value = 2.2; noise.inputs["Detail"].default_value = 6
drv = noise.inputs["W"].driver_add("default_value").driver; drv.expression = "frame / 40"
ramp = N.new("ShaderNodeValToRGB")
ramp.color_ramp.elements[0].position = 0.35; ramp.color_ramp.elements[0].color = (0.0, 0.25, 0.35, 1)
ramp.color_ramp.elements[1].position = 0.75; ramp.color_ramp.elements[1].color = (0.75, 0.97, 1.0, 1)
mid = ramp.color_ramp.elements.new(0.55); mid.color = (*base["CYAN"], 1)
nt.links.new(noise.outputs["Fac"], ramp.inputs["Fac"]); nt.links.new(ramp.outputs["Color"], em.inputs[0])
nt.links.new(em.outputs[0], out.inputs[0])
core = sphere("Hollow Core Plasma", CORE_R * 0.8, core_mat)

core_light_d = bpy.data.lights.new("Core Light", "POINT"); core_light_d.color = base["CYAN"]; core_light_d.shadow_soft_size = 1.0
core_light = link(bpy.data.objects.new("Core Light", core_light_d))

# Faceted shell: every face of an icosphere is its own thick shard (gaps show the plasma).
hull = bpy.data.materials["BB_Hull"]
shard_edge = base["material"]("Intro_ShardEdge", base=(0.02, 0.05, 0.06), metallic=0.6, rough=0.25, emit=base["CYAN"], strength=0.6)
bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=CORE_R)
shards = []
for i, f in enumerate(bm.faces):
    c = f.calc_center_median(); n = f.normal.copy()
    outer = [c + (v.co - c) * 0.9 for v in f.verts]
    inner = [p - n * 0.22 - (p - c) * 0.12 for p in outer]
    me = bpy.data.meshes.new(f"Shard{i}"); sb = bmesh.new()
    vo = [sb.verts.new(p - c) for p in outer]; vi = [sb.verts.new(p - c) for p in inner]
    sb.faces.new(vo); sb.faces.new(list(reversed(vi)))
    k = len(vo)
    for j in range(k):
        sb.faces.new((vo[j], vi[j], vi[(j + 1) % k], vo[(j + 1) % k]))
    bmesh.ops.recalc_face_normals(sb, faces=sb.faces)
    sb.to_mesh(me); sb.free()
    me.materials.append(hull); me.materials.append(shard_edge)
    for p in me.polygons: p.material_index = 0 if p.index == 0 else 1
    o = link(bpy.data.objects.new(f"Core Shard {i:03d}", me)); o.location = c
    shards.append((o, c.copy(), n))
bm.free()

# Orbiting energy rings.
ring_mats = []
rings = []
for i, tilt in enumerate((18, -30)):
    m = base["glow"](f"Intro_Ring{i}", base["CYAN"], 12.0); ring_mats.append(m)
    r = torus(f"Energy Ring {i}", CORE_R * 1.45 + i * 0.35, 0.025, m)
    r.rotation_euler = (math.radians(70 + tilt), math.radians(tilt), 0)
    rings.append(r)

# ------------------------------------------------------------------ Pulses (speeding up), then the shatter
t, period = 1.0, 48.0
pulses = []
while t < FLASH - 14:
    pulses.append(t)
    t += period
    period = max(7.0, period * 0.8)
key_emit(core_mat, 1, 2.0); key(core_light_d, "energy", 1, 300)
for p in pulses:
    f = int(p)
    amp = 1.0 + 3.0 * (f / FLASH)
    key_emit(core_mat, f, 3.0); key_emit(core_mat, f + 3, 10.0 * amp); key_emit(core_mat, f + 9, 3.0 + f / FLASH * 3)
    key(core_light_d, "energy", f, 400); key(core_light_d, "energy", f + 3, 1500 * amp); key(core_light_d, "energy", f + 9, 500)
# Implode (anticipation), then the flash.
key(core, "scale", FLASH - 12, Vector((1, 1, 1))); key(core, "scale", FLASH - 1, Vector((0.55, 0.55, 0.55)))
key(core, "scale", FLASH + 1, Vector((1.6, 1.6, 1.6))); key(core, "scale", FLASH + 6, Vector((0.0, 0.0, 0.0)))
key_emit(core_mat, FLASH - 1, 25.0); key_emit(core_mat, FLASH + 1, 120.0); key_emit(core_mat, FLASH + 6, 0.0)
vis(core, 1, True); vis(core, FLASH + 6, False)
key(core_light_d, "energy", FLASH - 1, 3000); key(core_light_d, "energy", FLASH + 1, 60000); key(core_light_d, "energy", FLASH + 20, 0)

for i, r in enumerate(rings):
    # (Orientation is keyed after the camera, in ring_orbits(): it depends on where the camera is.)
    key(r, "scale", FLASH, Vector((1, 1, 1))); key(r, "scale", FLASH + 30, Vector((5, 5, 5)))
    key_emit(ring_mats[i], 1, 6.0); key_emit(ring_mats[i], FLASH - 2, 30.0); key_emit(ring_mats[i], FLASH + 30, 0.0)
    vis(r, 1, True); vis(r, FLASH + 30, False)


def ring_orbits():
    """
    The energy rings precess around the core like an atom's orbits, always tilted a fixed amount away from the
    camera. (They used to spin about the world's Z while the camera circled the core, so they kept turning edge-on:
    a ring collapsed to a bright line and snapped open on the other side, which read as the rings teleporting.)
    Each ring's normal stays THETA from the line to the camera and swings round it; it never goes edge-on.
    """
    THETA = (52.0, 64.0)          # Tilt from facing the camera (90 would be edge-on).
    PHASE = (0.0, 150.0)          # Where each ring starts swinging, degrees.
    SPIN = (1.0, -1.0)            # They precess in opposite directions, so they cross.
    last = [None, None]
    for r in rings: r.rotation_mode = "QUATERNION"
    # Read the camera path straight from its curves (frame_set doesn't evaluate a non-active scene in background).
    cam_loc = {fc.array_index: fc for fc in _fcurves(cam.animation_data.action) if fc.data_path == "location"}
    for f in range(1, FLASH + 31):
        cam_at = Vector([cam_loc[a].evaluate(f) for a in range(3)])
        to_cam = (cam_at - rings[0].location).normalized()
        u = to_cam.cross(Vector((0, 0, 1))).normalized()
        v = u.cross(to_cam).normalized()
        # Slow and calm at first, quickening towards the shatter, whirling during the blast.
        if f <= FLASH: swing = 0.35 * f + 0.55 * f * f / FLASH
        else: swing = 0.35 * FLASH + 0.55 * FLASH + 3.0 * (f - FLASH)
        for i, r in enumerate(rings):
            phi = math.radians(PHASE[i] + SPIN[i] * swing)
            th = math.radians(THETA[i])
            n = to_cam * math.cos(th) + (u * math.cos(phi) + v * math.sin(phi)) * math.sin(th)
            q = Vector((0, 0, 1)).rotation_difference(n)
            if last[i] is not None and last[i].dot(q) < 0: q.negate()   # Stay on the same side (no flip on blend).
            last[i] = q.copy()
            r.rotation_quaternion = q
            r.keyframe_insert("rotation_quaternion", frame=f)
    for r in rings:
        for fc in _fcurves(r.animation_data.action):
            if fc.data_path == "rotation_quaternion":
                for k in fc.keyframe_points: k.interpolation = "LINEAR"

for o, c, n in shards:
    speed = random.uniform(0.7, 1.4)
    axis = Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-1, 1))).normalized()
    spin = random.uniform(2.0, 7.0)
    key(o, "location", 1, c)
    key(o, "location", FLASH - 40, c)
    key(o, "location", FLASH - 12, c + n * 0.12)                 # Straining outward...
    key(o, "location", FLASH - 1, c - n * 0.25)                  # ...sucked in...
    key(o, "location", FLASH + 8, c + n * 4.0 * speed)           # ...BLOWN apart.
    key(o, "location", FLASH + 110, c + n * 30.0 * speed)
    key(o, "rotation_euler", FLASH - 1, Euler((0, 0, 0)))
    rot = Matrix.Rotation(spin, 3, axis).to_euler()
    key(o, "rotation_euler", FLASH + 110, rot)

# Flash sphere and shockwave rings.
flash_mat = base["glow"]("Intro_Flash", (0.85, 0.97, 1.0), 0.0)
flash = sphere("Shatter Flash", 1.0, flash_mat)
key(flash, "scale", FLASH - 1, Vector((0.2, 0.2, 0.2))); key(flash, "scale", FLASH + 2, Vector((5, 5, 5))); key(flash, "scale", FLASH + 14, Vector((9, 9, 9)))
key_emit(flash_mat, FLASH - 1, 0.0); key_emit(flash_mat, FLASH + 1, 80.0); key_emit(flash_mat, FLASH + 10, 0.0)
vis(flash, 1, False); vis(flash, FLASH - 1, True); vis(flash, FLASH + 10, False)
for i, rot in enumerate(((90, 0, 0), (60, 25, 0))):
    m = base["glow"](f"Intro_Shock{i}", base["CYAN"], 0.0)
    s = torus(f"Shockwave {i}", 1.0, 0.04, m); s.rotation_euler = [math.radians(a) for a in rot]
    key(s, "scale", FLASH, Vector((0.5, 0.5, 0.5))); key(s, "scale", FLASH + 36, Vector((28, 28, 6)))
    key_emit(m, FLASH, 0.0); key_emit(m, FLASH + 2, 40.0); key_emit(m, FLASH + 36, 0.0)
    vis(s, 1, False); vis(s, FLASH, True); vis(s, FLASH + 35, False)

# ------------------------------------------------------------------ Planets (far, in the background)
planets = [
    ("Glimmermarsh", Vector((-33, 69, -22.8)), 3.0, (0.01, 0.06, 0.05), (0.05, 0.3, 0.25), (0.2, 1.0, 0.8), 2.0, 3.0, "lights", (0.25, 1.0, 0.85)),
    ("Cinder-4", Vector((7.5, 108, 13.5)), 3.8, (0.02, 0.01, 0.008), (0.12, 0.05, 0.03), (1.0, 0.35, 0.05), 6.0, 2.0, "cracks", (1.0, 0.55, 0.15)),
    ("Whisper-Ring", Vector((40.5, 78, -25.6)), 3.4, (0.08, 0.06, 0.2), (0.4, 0.45, 0.9), (0.6, 0.45, 1.0), 1.5, 1.2, "bands", (0.65, 0.5, 1.0)),
]
planet_atmos = []
for name, pos, rad, dark, light, gcol, gstr, sc, kind, atmo_col in planets:
    pm = planet_mat(f"Planet_{name}", dark, light, gcol, gstr, sc, kind)
    p = sphere(f"Planet {name}", rad, pm, 64, 32, pos)
    p.rotation_euler = (math.radians(20), math.radians(-15), 0)
    key(p, "rotation_euler", 1, Euler((math.radians(20), math.radians(-15), 0)))
    key(p, "rotation_euler", 432, Euler((math.radians(20), math.radians(-15), math.radians(25))))
    am = halo_mat(f"Atmos_{name}", atmo_col, 2.5, 3.0)
    a = sphere(f"Atmosphere {name}", rad * 1.12, am, 48, 24, pos)
    planet_atmos.append(am)
    if name == "Whisper-Ring":
        rm = base["material"]("Planet_Ring", base=(0.5, 0.5, 0.8), rough=0.6, emit=(0.5, 0.45, 1.0), strength=0.35, alpha=0.5)
        ring = torus("Whisper Ring Band", rad * 1.9, 0.7, rm)
        ring.location = pos; ring.scale = (1, 1, 0.04)
        ring.rotation_euler = (math.radians(72), math.radians(18), 0)



def hide_during_closeup(o):
    """The core is see-through: while the camera is close, a planet behind it looked stuck inside it. Shrink away, return for the launch."""
    s = o.scale.copy()
    key(o, "scale", 100, s); key(o, "scale", 116, s * 0.001)
    key(o, "scale", FLASH + 34, s * 0.001); key(o, "scale", LAUNCH - 4, s)


for o in list(scn.objects):
    if o.name.startswith(("Planet ", "Atmosphere ", "Whisper Ring Band")):
        hide_during_closeup(o)

# ------------------------------------------------------------------ Star-Seeds
seed_cols = [(0.2, 1.0, 0.8), (1.0, 0.55, 0.12), (0.62, 0.42, 1.0)]
for i, ((pname, ppos, prad, *_), col) in enumerate(zip(planets, seed_cols)):
    target = bpy.data.objects.new(f"Seed Target {i}", None); link(target); target.location = ppos
    core_m = base["glow"](f"Seed{i}_Core", tuple(0.6 + 0.4 * c for c in col), 0.0)
    seed = sphere(f"Star-Seed {pname}", 0.28, core_m, 32, 16)
    halo = sphere(f"Star-Seed Halo {i}", 0.75, halo_mat(f"Seed{i}_Halo", col, 8.0, 1.5), 32, 16)
    halo.parent = seed
    ld = bpy.data.lights.new(f"Seed Light {i}", "POINT"); ld.color = col; ld.energy = 0
    lo = link(bpy.data.objects.new(f"Seed Light {i}", ld)); lo.parent = seed
    # Trail: a glowing cone stretching behind the seed (its -Y points away from the planet).
    trail_m = base["glow"](f"Seed{i}_Trail", col, 6.0)
    me = bpy.data.meshes.new(f"Trail{i}"); tb = bmesh.new()
    bmesh.ops.create_cone(tb, cap_ends=False, segments=16, radius1=0.22, radius2=0.0, depth=1.0)
    bmesh.ops.rotate(tb, verts=tb.verts, matrix=Matrix.Rotation(math.radians(90), 3, "X"))
    bmesh.ops.translate(tb, verts=tb.verts, vec=Vector((0, -0.5, 0)))
    tb.to_mesh(me); tb.free(); me.materials.append(trail_m)
    trail = link(bpy.data.objects.new(f"Seed Trail {i}", me)); trail.parent = seed
    tc = seed.constraints.new("TRACK_TO"); tc.target = target; tc.track_axis = "TRACK_Y"; tc.up_axis = "UP_Z"

    # Born in the flash, spirals up, then launches.
    key(seed, "scale", FLASH, Vector((0, 0, 0))); key(seed, "scale", FLASH + 8, Vector((1.3, 1.3, 1.3))); key(seed, "scale", FLASH + 16, Vector((1, 1, 1)))
    key_emit(core_m, FLASH, 0.0); key_emit(core_m, FLASH + 6, 60.0); key_emit(core_m, LAUNCH, 40.0)
    key(ld, "energy", FLASH, 0); key(ld, "energy", FLASH + 8, 800); key(ld, "energy", ARRIVE, 600); key(ld, "energy", ARRIVE + 2, 0)
    a0 = 2 * math.pi * i / 3
    for f in range(FLASH, LAUNCH + 1, 3):
        k = (f - FLASH) / (LAUNCH - FLASH)
        ang = a0 + k * 2.6 * math.pi
        rad = 2.4 * math.sin(min(1.0, k * 1.6) * math.pi / 2)
        key(seed, "location", f, Vector((math.cos(ang) * rad, math.sin(ang) * rad * 0.6, 0.3 + k * 1.6)))
    start = seed.location.copy()
    d = (ppos - start).normalized()
    key(seed, "location", LAUNCH + 6, start - d * 0.6)          # Wind-up...
    end = ppos - d * prad * 1.05
    key(seed, "location", ARRIVE, end)                           # ...and away.
    key(seed, "scale", ARRIVE - 2, Vector((1, 1, 1))); key(seed, "scale", ARRIVE + 1, Vector((0, 0, 0)))
    vis(seed, 1, False); vis(seed, FLASH, True); vis(seed, ARRIVE + 1, False)
    vis(halo, 1, False); vis(halo, FLASH, True); vis(halo, ARRIVE + 1, False)
    vis(trail, 1, False); vis(trail, LAUNCH + 4, True); vis(trail, ARRIVE + 1, False)
    key(trail, "scale", LAUNCH + 4, Vector((1, 0.0, 1))); key(trail, "scale", LAUNCH + 16, Vector((1.4, 14.0, 1.4)))
    key(trail, "scale", ARRIVE - 2, Vector((1.2, 9.0, 1.2))); key(trail, "scale", ARRIVE + 1, Vector((0, 0, 0)))
    # Ease into the launch: slow off the line, fast in the middle.
    for fc in _fcurves(seed.animation_data.action):
        if fc.data_path == "location":
            for kp in fc.keyframe_points:
                if kp.co.x >= LAUNCH + 6:
                    kp.interpolation = "QUAD"; kp.easing = "EASE_IN"
    # The planet's atmosphere flares when its seed lands.
    am = planet_atmos[i]
    key_emit(am, ARRIVE, 2.5); key_emit(am, ARRIVE + 3, 18.0); key_emit(am, ARRIVE + 30, 5.0)

# ------------------------------------------------------------------ Title
font = bpy.data.curves.new("Intro Title", "FONT")
font.body = "BLOOM BEYOND"; font.align_x = "CENTER"; font.align_y = "CENTER"
font.size = 1.15; font.extrude = 0.03; font.space_character = 1.15
title_m = base["glow"]("Intro_Title", (0.55, 0.92, 1.0), 0.0)
font.materials.append(title_m)
title = link(bpy.data.objects.new("Title", font))
title.location = (0, -13.5, 5.35); title.rotation_euler = (math.radians(85), 0, 0)
vis(title, 1, False); vis(title, 372, True)
key_emit(title_m, 372, 0.0); key_emit(title_m, 392, 9.0); key_emit(title_m, 420, 7.0)
key(title, "scale", 372, Vector((0.92, 0.92, 0.92))); key(title, "scale", 432, Vector((1.0, 1.0, 1.0)))

# ------------------------------------------------------------------ Camera
cam = scn.camera
aim = bpy.data.objects.new("Camera Aim", None); link(aim)
shake = bpy.data.objects.new("Camera Shake", None); link(shake); shake.parent = aim
tc = cam.constraints.new("TRACK_TO"); tc.target = shake; tc.track_axis = "TRACK_NEGATIVE_Z"; tc.up_axis = "UP_Y"
path = [(1, (0, -30, 3.5), (0, 0, 0)), (96, (1.5, -12.5, 1.8), (0, 0, 0)), (FLASH - 10, (-7.5, -8.5, 2.6), (0, 0, 0.2)),
        (FLASH + 20, (-7.0, -11.0, 3.0), (0, 0, 0.4)), (LAUNCH, (-4.0, -16.0, 4.0), (0, 5, 1.0)),
        (ARRIVE, (-0.5, -25.0, 6.5), (0, 30, 2.0)), (432, (0, -27, 7.0), (0, 30, 2.0))]
for f, cl, al in path:
    key(cam, "location", f, Vector(cl)); key(aim, "location", f, Vector(al))
cam.data.lens = 35
key(cam.data, "lens", 1, 35); key(cam.data, "lens", FLASH - 10, 30); key(cam.data, "lens", ARRIVE, 28)
# Camera shake: builds with the pulses, peaks at the flash, settles.
for f in range(120, FLASH + 40):
    amp = 0.0
    if f < FLASH: amp = 0.12 * ((f - 120) / (FLASH - 120)) ** 2
    else: amp = 0.6 * math.exp(-(f - FLASH) / 8.0)
    key(shake, "location", f, Vector((random.uniform(-amp, amp), random.uniform(-amp, amp), random.uniform(-amp, amp))))
key(shake, "location", FLASH + 41, Vector((0, 0, 0)))
ring_orbits()   # Now that the camera moves, keep the rings open towards it.

# Fade in from black, fade out at the end (exposure).
vs = scn.view_settings
key(vs, "exposure", 1, -6.0); key(vs, "exposure", 30, 0.0)
key(vs, "exposure", FLASH + 1, 1.2); key(vs, "exposure", FLASH + 12, 0.0)
key(vs, "exposure", 412, 0.0); key(vs, "exposure", 432, -9.0)

scn.frame_current = 1
print("intro built:", len(scn.objects), "objects")
