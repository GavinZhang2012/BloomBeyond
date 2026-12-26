"""
Export the biome prop kits built by kit_build.py: Assets/_BloomBeyond/Art/Environment/Kits/Kit_<Biome>.fbx.
Every piece is exported at the origin (its pivot), so Unity can place each child anywhere.
    exec(open(r"<repo>/Blender/env/kit_export.py").read(), {"REPO": r"<repo>"})
"""
import bpy, os

REPO = globals().get("REPO", r"C:\Users\gavin\BloomBeyond")
OUT = os.path.join(REPO, "Assets", "_BloomBeyond", "Art", "Environment", "Kits")
os.makedirs(OUT, exist_ok=True)
scn = bpy.data.scenes["BB_Kits"]
win = bpy.context.window
prev_scene = win.scene
win.scene = scn
layer = scn.view_layers[0]
for biome in ("Marsh", "Cinder", "Sky", "Hollow"):
    objs = list(bpy.data.collections[f"Kit_{biome}"].objects)
    saved = {o: o.location.copy() for o in objs}
    for o in objs:
        o.location = (0, 0, 0)
    layer.update()
    with bpy.context.temp_override(window=win, scene=scn, view_layer=layer, selected_objects=objs, active_object=objs[0]):
        for o in scn.objects:
            o.select_set(o in objs)
        path = os.path.join(OUT, f"Kit_{biome}.fbx")
        bpy.ops.export_scene.fbx(
            filepath=path, use_selection=True, object_types={"MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z", axis_up="Y", bake_space_transform=True,
            use_mesh_modifiers=True, mesh_smooth_type="FACE", use_tspace=False,
            add_leaf_bones=False, bake_anim=False, path_mode="AUTO", embed_textures=False)
        print("exported", path, len(objs), "pieces", os.path.getsize(path) // 1024, "KB")
    for o, loc in saved.items():
        o.location = loc
for o in scn.objects:
    o.select_set(False)
win.scene = prev_scene
