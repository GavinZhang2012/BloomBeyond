"""
Export one arena environment set: <Set>_{Foreground,Midground,Background}.fbx into Assets/_BloomBeyond/Art/Environment/<Set>.
Lighting_Ref is never exported. Run after the set's *_env_build.py, inside Blender:
    exec(open(r"<repo>/Blender/env/env_export.py").read(), {"REPO": r"<repo>", "SET": "CinderArena", "PREFIX": "Cinder"})
(The marsh set has its own marsh_env_export.py: its collections predate the prefixes.)
"""
import bpy, os

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
SET, PREFIX = globals()["SET"], globals()["PREFIX"]
OUT = os.path.join(REPO, "Assets", "_BloomBeyond", "Art", "Environment", SET)
os.makedirs(OUT, exist_ok=True)
scn = bpy.data.scenes[f"BB_{SET}_Env"]
win = bpy.context.window
prev_scene = win.scene
win.scene = scn
layer = scn.view_layers[0]
for name in ("Foreground", "Midground", "Background"):
    objs = list(bpy.data.collections[f"{PREFIX}_{name}"].objects)
    with bpy.context.temp_override(window=win, scene=scn, view_layer=layer, selected_objects=objs, active_object=objs[0]):
        for o in scn.objects:
            o.select_set(o in objs)
        path = os.path.join(OUT, f"{SET}_{name}.fbx")
        bpy.ops.export_scene.fbx(
            filepath=path, use_selection=True, object_types={"MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z", axis_up="Y", bake_space_transform=True,
            use_mesh_modifiers=True, mesh_smooth_type="FACE", use_tspace=False,
            add_leaf_bones=False, bake_anim=False, path_mode="AUTO", embed_textures=False)
        print("exported", path, len(objs), "objects", os.path.getsize(path) // 1024, "KB")
for o in scn.objects:
    o.select_set(False)
win.scene = prev_scene
