"""
Export the Marsh arena environment: one FBX per layer into Assets/_BloomBeyond/Art/Environment/MarshArena.
Lighting_Ref is never exported. Run after marsh_env_build.py, inside Blender:
    exec(open(r"<repo>/Blender/env/marsh_env_export.py").read(), {"REPO": r"<repo>"})
"""
import bpy, os

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
OUT = os.path.join(REPO, "Assets", "_BloomBeyond", "Art", "Environment", "MarshArena")
os.makedirs(OUT, exist_ok=True)
scn = bpy.data.scenes["BB_MarshArena_Env"]
win = bpy.context.window
prev_scene = win.scene
win.scene = scn
layer = scn.view_layers[0]

for name in ("Foreground", "Midground", "Background"):
    objs = list(bpy.data.collections[name].objects)
    with bpy.context.temp_override(window=win, scene=scn, view_layer=layer, selected_objects=objs, active_object=objs[0]):
        for o in scn.objects:
            o.select_set(o in objs)
        path = os.path.join(OUT, f"MarshArena_{name}.fbx")
        bpy.ops.export_scene.fbx(
            filepath=path, use_selection=True, object_types={"MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z", axis_up="Y", bake_space_transform=True,   # Unity gets rotation 0, scale 1
            use_mesh_modifiers=True, mesh_smooth_type="FACE", use_tspace=False,
            add_leaf_bones=False, bake_anim=False, path_mode="AUTO", embed_textures=False)
        print("exported", path, len(objs), "objects", os.path.getsize(path) // 1024, "KB")
for o in scn.objects:
    o.select_set(False)

# A standalone copy of the environment file (everything in the session; the user's own file is left as it was).
copy = os.path.join(REPO, "Blender", "env", "BB_MarshArena_Env.blend")
bpy.ops.wm.save_as_mainfile(filepath=copy, copy=True)
print("saved copy", copy)
win.scene = prev_scene
