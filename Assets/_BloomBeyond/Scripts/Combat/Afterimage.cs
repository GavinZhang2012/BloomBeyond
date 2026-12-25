using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// A glowing copy of the player's model left behind by the Flash-Step, which shrinks and fades
    /// away. Placeholder look: a solid glowing silhouette (no transparency needed).
    /// </summary>
    public class Afterimage : MonoBehaviour
    {
        private float life, age;
        private Vector3 startScale;

        /// <summary>Copies 'model' (its shapes only) at its current pose and lets it fade.</summary>
        public static void Spawn(Transform model, Vector3 position, Material ghost, float seconds = 0.28f)
        {
            if (model == null) return;
            GameObject copy = Instantiate(model.gameObject, position + (model.position - model.root.position), model.rotation);
            copy.name = "Afterimage";
            copy.transform.localScale = model.lossyScale;
            List<Mesh> baked = Freeze(copy);

            // Keep only the looks: no scripts, no colliders.
            foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
            foreach (Collider c in copy.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (Collider2D c in copy.GetComponentsInChildren<Collider2D>(true)) Destroy(c);
            foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (ghost != null)
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = ghost;
                    r.sharedMaterials = mats;
                }
            }

            var a = copy.AddComponent<Afterimage>();
            a.life = seconds;
            a.startScale = copy.transform.localScale;
            a.meshes = baked;
        }

        // ---- Crisp glowing silhouette (the player's dash / vanish ghosts) ----
        private Renderer[] glowRenderers;
        private Color glowColor;

        /// <summary>
        /// A sharp additive silhouette in 'color' that holds its shape and fades out (no shrinking): the anime
        /// "after-image" left behind by a vanish. Real time, so ghosts keep fading through hit-stop.
        /// </summary>
        public static void SpawnGlow(Transform model, Vector3 position, Color color, float seconds = 0.24f)
        {
            Material glow = ImpactFx.GlowMaterial;
            if (model == null || glow == null) return;
            GameObject copy = Instantiate(model.gameObject, position + (model.position - model.root.position), model.rotation);
            copy.name = "Afterimage (glow)";
            copy.transform.localScale = model.lossyScale;
            List<Mesh> bakedGlow = Freeze(copy);
            foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
            foreach (Collider c in copy.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (Collider2D c in copy.GetComponentsInChildren<Collider2D>(true)) Destroy(c);
            // Skip glow FX that happen to be on the model (slash arcs, aura): only the body's shapes.
            foreach (LineRenderer l in copy.GetComponentsInChildren<LineRenderer>(true)) Destroy(l.gameObject);
            foreach (Light l in copy.GetComponentsInChildren<Light>(true)) Destroy(l.gameObject);
            // Rim outline shells would turn into a fat glowing blob; hidden placeholder parts aren't wanted either.
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
                if (t != copy.transform && (t.name == "Rim" || !t.gameObject.activeSelf)) Destroy(t.gameObject);
            var renderers = copy.GetComponentsInChildren<MeshRenderer>(false);
            foreach (MeshRenderer r in renderers)
            {
                r.enabled = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = glow;
                r.sharedMaterials = mats;
            }
            var a = copy.AddComponent<Afterimage>();
            a.life = seconds;
            a.startScale = copy.transform.localScale;
            a.glowRenderers = renderers;
            a.meshes = bakedGlow;
            a.glowColor = color;
            a.Update();
        }

        private List<Mesh> meshes;

        /// <summary>
        /// Animated (skinned) characters, like the Mixamo hero: stops the copy animating and swaps each skinned mesh for a
        /// plain mesh baked in the current pose, so the ghost holds the exact pose and the code below can tint it.
        /// </summary>
        private static List<Mesh> Freeze(GameObject copy)
        {
            var list = new List<Mesh>();
            foreach (Animator an in copy.GetComponentsInChildren<Animator>(true)) Destroy(an);
            foreach (SkinnedMeshRenderer s in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!s.gameObject.activeInHierarchy || !s.enabled) { Destroy(s); continue; }
                var mesh = new Mesh();
                s.BakeMesh(mesh, false);
                var go = new GameObject("Baked");
                go.transform.SetParent(s.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
                s.enabled = false;
                Destroy(s);
                list.Add(mesh);
            }
            return list;
        }

        private void OnDestroy()
        {
            if (meshes != null) foreach (Mesh m in meshes) if (m != null) Destroy(m);
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(age / life);
            if (glowRenderers != null)
            {
                // Holds its shape; drops off fast at first, then lingers faintly.
                float fade = (1f - k) * (1f - k);
                Color c = glowColor * fade;
                c.a = fade;
                foreach (Renderer r in glowRenderers) FxKit.Tint(r, c);
                transform.localScale = startScale * (1f + k * 0.04f);
            }
            else transform.localScale = startScale * (1f - k * 0.7f);   // Shrinks as it fades.
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
