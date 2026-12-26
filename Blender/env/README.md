# Arena environment sets (Blender → Unity)

| Set | Arena | Build script | Look |
|---|---|---|---|
| MarshArena | 1-1 Marsh-Toad | `marsh_env_build.py` + `marsh_env_export.py` | glowing mushroom forest, ruins |
| CinderArena | 1-2 Magma Beetle | `cinder_env_build.py` | basalt canyon, lava, volcano, fossil ribs |
| SkyArena | 1-3 Storm-Crow | `sky_env_build.py` | marble ruins on floating islands, clouds |
| HollowArena | F Hollow Warden | `hollow_env_build.py` | obsidian ruins, violet crystal, star ring |

`env_lib.py` holds the shared building blocks (rocks, pillars, arches, crystals, clouds, islands...).
Each set fills `M` with its own materials for the shared keys, so one pillar block is mossy marble in the sky
and ash-dusted basalt in the volcano.

Rebuild + export one set (inside Blender, e.g. through the MCP or the Text editor):

    REPO = r"C:\Users\gavin\BloomBeyond"
    exec(open(REPO + r"\Blender\env\cinder_env_build.py").read(), {"REPO": REPO})
    exec(open(REPO + r"\Blender\env\env_export.py").read(), {"REPO": REPO, "SET": "CinderArena", "PREFIX": "Cinder"})

Then in Unity: **Bloom Beyond → Build** (or rebuild just that arena). `Editor/EnvironmentKit.cs` places the three
FBX layers, swaps each Blender slot for an `Art/Materials/Env_*` material (change THOSE to restyle), makes
floating things bob and marks the rest static for batching. If a set's FBX files are missing, the arena falls
back to the old primitive scenery.

Saved copies: `BB_MarshArena_Env.blend` (marsh) and `BB_ArenaSets_Env.blend` (all sets).
