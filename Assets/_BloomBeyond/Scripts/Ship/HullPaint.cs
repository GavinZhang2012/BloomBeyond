using UnityEngine;

namespace BloomBeyond.Ship
{
    /// <summary>Recolors the ship's walls when you buy a hull paint (per-renderer color override).</summary>
    public class HullPaint : MonoBehaviour
    {
        [SerializeField] private Renderer[] targets;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock block;

        public void Apply(Color? color)
        {
            block ??= new MaterialPropertyBlock();
            foreach (Renderer r in targets)
            {
                if (r == null) continue;
                if (!color.HasValue) { r.SetPropertyBlock(null); continue; }   // Back to the default metal.
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color.Value);
                r.SetPropertyBlock(block);
            }
        }
    }
}
