"""
Bloom Beyond cutscene base (Blender 5.x).

    exec(open(r"<repo>/Blender/bb_cutscene_base.py").read())
    scn = make_base_scene("BB_MyClip", seconds=5)

Builds a fresh scene with the shared look:
  - 1280x720, 24 fps, EEVEE (fast), AgX, H.264 MP4 output
  - deep-space world: a procedural starfield and a faint teal nebula
  - icy cyan rim lights (#7CE8FF), a deep-teal fill and a cool dim key light
  - a compositor with bloom (Glare) and a soft vignette
  - shared materials: BB_Plasma (glowing core), BB_Hull (dark metal), BB_Glass (icy shell)
"""
import bpy, math

CYAN = (0.2, 0.807, 1.0)        # #7CE8FF in linear
TEAL_DEEP = (0.01, 0.09, 0.1)
NAVY = (0.002, 0.004, 0.012)


def _enum(owner, prop, wanted):
    items = [i.identifier for i in owner.bl_rna.properties[prop].enum_items]
    return wanted if wanted in items else items[0]


def _node(nodes, idname, loc):
    n = nodes.new(idname)
    n.location = loc
    return n


def material(name, base=(0.02, 0.03, 0.04), metallic=0.0, rough=0.5, emit=None, strength=0.0, alpha=1.0, transmission=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*base, 1)
    b.inputs["Metallic"].default_value = metallic
    b.inputs["Roughness"].default_value = rough
    if "Transmission Weight" in b.inputs: b.inputs["Transmission Weight"].default_value = transmission
    b.inputs["Alpha"].default_value = alpha
    if emit is not None:
        b.inputs["Emission Color"].default_value = (*emit, 1)
        b.inputs["Emission Strength"].default_value = strength
    if alpha < 1.0 and hasattr(m, "surface_render_method"):
        m.surface_render_method = "BLENDED"
    return m


def glow(name, color, strength):
    """Pure emission material (for plasma, trails, flashes). Animate nodes['Emission'].inputs[1]."""
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    e = _node(nt.nodes, "ShaderNodeEmission", (0, 0)); e.name = "Emission"
    o = _node(nt.nodes, "ShaderNodeOutputMaterial", (250, 0))
    e.inputs[0].default_value = (*color, 1)
    e.inputs[1].default_value = strength
    nt.links.new(e.outputs[0], o.inputs[0])
    return m


def _world(scn):
    w = bpy.data.worlds.new(scn.name + "_World")
    scn.world = w
    w.use_nodes = True
    nt = w.node_tree; N = nt.nodes; L = nt.links
    N.clear()
    out = _node(N, "ShaderNodeOutputWorld", (900, 0))
    tc = _node(N, "ShaderNodeTexCoord", (-900, 0))
    # Stars: tiny voronoi cells, brightness varied per cell.
    vor = _node(N, "ShaderNodeTexVoronoi", (-650, 150)); vor.inputs["Scale"].default_value = 260
    ramp = _node(N, "ShaderNodeValToRGB", (-400, 150))
    ramp.color_ramp.elements[0].position = 0.0; ramp.color_ramp.elements[0].color = (1, 1, 1, 1)
    ramp.color_ramp.elements[1].position = 0.045; ramp.color_ramp.elements[1].color = (0, 0, 0, 1)
    rnd = _node(N, "ShaderNodeTexWhiteNoise", (-650, -50))
    pw = _node(N, "ShaderNodeMath", (-400, -50)); pw.operation = "POWER"; pw.inputs[1].default_value = 6.0
    mul = _node(N, "ShaderNodeMixRGB", (-150, 100)); mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
    star_e = _node(N, "ShaderNodeEmission", (100, 150)); star_e.inputs[1].default_value = 6.0
    L.new(tc.outputs["Generated"], vor.inputs["Vector"])
    L.new(vor.outputs["Distance"], ramp.inputs["Fac"])
    L.new(vor.outputs["Color"], rnd.inputs["Vector"])
    L.new(rnd.outputs["Value"], pw.inputs[0])
    L.new(ramp.outputs["Color"], mul.inputs[1])
    L.new(pw.outputs[0], mul.inputs[2])
    L.new(mul.outputs[0], star_e.inputs[0])
    # Nebula: a faint teal haze over deep navy.
    noise = _node(N, "ShaderNodeTexNoise", (-650, -300)); noise.inputs["Scale"].default_value = 1.6; noise.inputs["Detail"].default_value = 6
    nramp = _node(N, "ShaderNodeValToRGB", (-400, -300))
    nramp.color_ramp.elements[0].position = 0.45; nramp.color_ramp.elements[0].color = (*NAVY, 1)
    nramp.color_ramp.elements[1].position = 0.8; nramp.color_ramp.elements[1].color = (0.01, 0.05, 0.07, 1)
    neb_e = _node(N, "ShaderNodeEmission", (100, -250)); neb_e.inputs[1].default_value = 1.0
    add = _node(N, "ShaderNodeAddShader", (500, 0))
    L.new(tc.outputs["Generated"], noise.inputs["Vector"])
    L.new(noise.outputs["Fac"], nramp.inputs["Fac"])
    L.new(nramp.outputs["Color"], neb_e.inputs[0])
    L.new(star_e.outputs[0], add.inputs[0])
    L.new(neb_e.outputs[0], add.inputs[1])
    L.new(add.outputs[0], out.inputs["Surface"])


def _lights(scn):
    def area(name, loc, rot, color, power, size):
        d = bpy.data.lights.new(name, "AREA"); d.color = color; d.energy = power; d.size = size
        o = bpy.data.objects.new(name, d); scn.collection.objects.link(o)
        o.location = loc; o.rotation_euler = [math.radians(a) for a in rot]
        return o
    area("BB_Rim_Left", (-6, 5, 3), (-60, -40, 0), CYAN, 900, 4)
    area("BB_Rim_Right", (6, 5, 2), (-65, 40, 0), CYAN, 700, 4)
    area("BB_Fill_Teal", (0, -6, -3), (115, 0, 0), (0.05, 0.6, 0.6), 120, 8)
    area("BB_Key_Cool", (3, -6, 5), (55, 0, 25), (0.7, 0.8, 1.0), 120, 3)


def _compositor(scn):
    tree = bpy.data.node_groups.new(scn.name + "_Comp", "CompositorNodeTree")
    scn.compositing_node_group = tree
    N = tree.nodes; L = tree.links
    rl = _node(N, "CompositorNodeRLayers", (-600, 0))
    rl.scene = scn   # Blender 5: compositor trees are standalone node groups, so bind the render layer explicitly.
    rl.layer = scn.view_layers[0].name
    out = _node(N, "NodeGroupOutput", (600, 0))
    if not tree.interface.items_tree:
        tree.interface.new_socket("Image", in_out="OUTPUT", socket_type="NodeSocketColor")
    glare = _node(N, "CompositorNodeGlare", (-300, 0))
    for sock, val in (("Type", "Bloom"), ("Quality", "High")):
        if sock in glare.inputs:
            try: glare.inputs[sock].default_value = val
            except Exception: pass
    if hasattr(glare, "glare_type"): glare.glare_type = "BLOOM"
    for sock, val in (("Threshold", 0.9), ("Strength", 0.9), ("Size", 0.75), ("Smoothness", 0.2)):
        if sock in glare.inputs:
            try: glare.inputs[sock].default_value = val
            except Exception: pass
    # Vignette: an ellipse mask, blurred, darkening the edges.
    mask = _node(N, "CompositorNodeEllipseMask", (-300, -300))
    for sock, val in (("Size", (0.95, 0.85)),):
        if sock in mask.inputs:
            try: mask.inputs[sock].default_value = val
            except Exception: pass
    blur = _node(N, "CompositorNodeBlur", (-80, -300))
    for sock, val in (("Size", (300, 300)),):
        if sock in blur.inputs:
            try: blur.inputs[sock].default_value = val
            except Exception: pass
    mix = _node(N, "ShaderNodeMix", (250, 0))
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    sock = lambda col, ident: next(s for s in col if s.identifier == ident)
    L.new(rl.outputs["Image"], glare.inputs["Image"])
    L.new(mask.outputs[0], blur.inputs[0])
    L.new(glare.outputs["Image"], sock(mix.inputs, "A_Color"))
    L.new(blur.outputs[0], sock(mix.inputs, "B_Color"))
    sock(mix.inputs, "Factor_Float").default_value = 0.85
    L.new(sock(mix.outputs, "Result_Color"), out.inputs[0])
    return tree


def make_base_scene(name, seconds=5.0):
    old = bpy.data.scenes.get(name)
    if old: bpy.data.scenes.remove(old)
    scn = bpy.data.scenes.new(name)
    r = scn.render
    scn.render.engine = "BLENDER_EEVEE"
    r.resolution_x, r.resolution_y, r.resolution_percentage = 1280, 720, 100
    r.fps, r.fps_base = 24, 1.0
    scn.frame_start, scn.frame_end = 1, int(round(seconds * 24))
    scn.eevee.taa_render_samples = 24
    if hasattr(scn.eevee, "use_raytracing"): scn.eevee.use_raytracing = False
    scn.view_settings.view_transform = "AgX"   # (A dynamic enum: bl_rna can't list its items.)
    try: scn.view_settings.look = "AgX - Medium High Contrast"
    except TypeError: pass
    r.image_settings.media_type = "VIDEO"
    r.image_settings.file_format = "FFMPEG"
    r.ffmpeg.format = "MPEG4"
    r.ffmpeg.codec = "H264"
    r.ffmpeg.constant_rate_factor = _enum(r.ffmpeg, "constant_rate_factor", "HIGH")
    r.ffmpeg.gopsize = 12
    r.ffmpeg.audio_codec = "NONE"
    r.use_motion_blur = True
    r.motion_blur_shutter = 0.5
    _world(scn)
    _lights(scn)
    cam_data = bpy.data.cameras.new(name + "_Cam"); cam_data.lens = 35; cam_data.clip_end = 2000
    cam = bpy.data.objects.new("BB_Camera", cam_data); scn.collection.objects.link(cam)
    cam.location = (0, -12, 1.5); cam.rotation_euler = (math.radians(85), 0, 0)
    scn.camera = cam
    _compositor(scn)
    material("BB_Hull", base=(0.015, 0.025, 0.03), metallic=0.9, rough=0.3)
    material("BB_Glass", base=(0.3, 0.6, 0.7), metallic=0.1, rough=0.05, emit=CYAN, strength=0.3)
    glow("BB_Plasma", CYAN, 30.0)
    return scn
