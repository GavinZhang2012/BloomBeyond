using UnityEditor;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Performance pass run on every generated scene just before it's saved (ArenaKit.Save): marks scenery for
    /// STATIC BATCHING so the hundreds of builder primitives (cubes, discs, spheres...) that share materials are
    /// drawn in a few big batches instead of one draw call each. This is the biggest frame-time win on an iGPU.
    ///
    /// Safe by construction: a renderer is only marked when neither it nor any parent has a script, rigidbody,
    /// animator or particle system, so nothing that moves, bobs, spins, swings or gets broken is ever batched.
    /// Things that are merely switched on/off (cages, vines, lit lamps, blockers) batch fine.
    /// Small decorations are also kept out of the shadow pass (they cast almost nothing visible).
    /// </summary>
    internal static class StaticBatcher
    {
        public static int Apply(out int shadowsOff)
        {
            int n = 0;
            shadowsOff = 0;
            foreach (MeshRenderer mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (!Eligible(mr.transform)) continue;
                GameObject go = mr.gameObject;
                // Tiny props (leaves, gems, coins of decor, pebbles): no shadow.
                if (mr.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && mr.bounds.size.magnitude < 0.6f)
                {
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    shadowsOff++;
                }
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
                if ((flags & StaticEditorFlags.BatchingStatic) != 0) continue;
                GameObjectUtility.SetStaticEditorFlags(go, flags | StaticEditorFlags.BatchingStatic);
                n++;
            }
            return n;
        }

        private static bool Eligible(Transform t)
        {
            for (Transform p = t; p != null; p = p.parent)
            {
                foreach (Component c in p.GetComponents<Component>())
                {
                    if (c == null) return false;   // A missing script: leave it alone.
                    if (c is MonoBehaviour || c is Rigidbody || c is Rigidbody2D || c is Animator || c is Animation ||
                        c is ParticleSystem || c is Cloth || c is SkinnedMeshRenderer) return false;
                }
            }
            return true;
        }
    }
}
