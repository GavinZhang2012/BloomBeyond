"""
Builds a cutscene (or the base template) in a clean background Blender and saves it as a normal .blend.

  blender -b --factory-startup --python Blender/make_blend.py -- template  Blender/BB_CutsceneTemplate.blend
  blender -b --factory-startup --python Blender/make_blend.py -- cutscenes/intro_build.py  Blender/cutscenes/intro.blend
"""
import bpy, sys, os
argv = sys.argv[sys.argv.index("--") + 1:]
what, out = argv[0], os.path.abspath(argv[1])
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
default = bpy.context.scene
if what == "template":
    g = {}
    exec(open(os.path.join(REPO, "Blender", "bb_cutscene_base.py")).read(), g)
    scn = g["make_base_scene"]("BB_CutsceneTemplate", 5)
else:
    g = {"REPO": REPO}
    exec(open(os.path.join(REPO, "Blender", what)).read(), g)
    scn = g["scn"]
bpy.context.window_manager.windows[0].scene = scn if bpy.context.window_manager.windows else None
for s in list(bpy.data.scenes):
    if s != scn: bpy.data.scenes.remove(s)
for o in list(bpy.data.objects):
    if o.users == 0: bpy.data.objects.remove(o)
os.makedirs(os.path.dirname(out), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=out, compress=True)
print("[make_blend] saved", out, "scene", scn.name, "objects", len(scn.objects))
