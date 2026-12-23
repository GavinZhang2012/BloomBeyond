using UnityEngine;
using BloomBeyond.Data;

namespace BloomBeyond.Farming
{
    /// <summary>
    /// Makes a plant model look Golden or Prismatic. Added automatically to spawned plant models.
    /// Uses a MaterialPropertyBlock (per-object shader values) so the shared materials stay untouched.
    /// </summary>
    public class PlantVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");

        private Mutation mutation;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;

        public static void Apply(GameObject model, Mutation mutation)
        {
            if (model == null) return;
            var visual = model.GetComponent<PlantVisual>();
            if (visual == null) visual = model.AddComponent<PlantVisual>();
            visual.SetMutation(mutation);
        }

        public void SetMutation(Mutation m)
        {
            mutation = m;
            renderers ??= GetComponentsInChildren<Renderer>();
            block ??= new MaterialPropertyBlock();
            if (m == Mutation.None)
            {
                foreach (Renderer r in renderers) r.SetPropertyBlock(null);   // Back to normal materials.
                return;
            }
            Tint(m == Mutation.Golden ? new Color(1f, 0.78f, 0.25f) : Color.HSVToRGB(0f, 0.6f, 1f));
        }

        private void Update()
        {
            // Prismatic plants slowly shimmer through the rainbow.
            if (mutation == Mutation.Prismatic)
                Tint(Color.HSVToRGB(Mathf.Repeat(Time.time * 0.15f, 1f), 0.55f, 1f));
        }

        private void Tint(Color c)
        {
            float glow = mutation == Mutation.Prismatic ? 2.2f : 1.4f;
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                block.SetColor(EmissiveId, c * glow);
                r.SetPropertyBlock(block);
            }
        }
    }
}
