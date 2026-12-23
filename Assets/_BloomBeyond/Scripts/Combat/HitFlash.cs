using System.Collections;
using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// Flashes all child renderers white for a moment whenever its Health takes damage
    /// (the classic "I got hit" blink). Uses a MaterialPropertyBlock, which overrides the color
    /// for these renderers only, without touching the shared material asset.
    /// </summary>
    public class HitFlash : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField] private float seconds = 0.09f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private Renderer[] renderers;
        private MaterialPropertyBlock block;

        private void Awake()
        {
            if (health == null) health = GetComponentInParent<Health>();
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            if (health != null) health.Damaged += _ => { StopAllCoroutines(); StartCoroutine(Flash()); };
        }

        private IEnumerator Flash()
        {
            block.SetColor(BaseColor, flashColor);
            block.SetColor(EmissionColor, flashColor * 0.6f);
            foreach (Renderer r in renderers) if (r != null) r.SetPropertyBlock(block);
            yield return new WaitForSecondsRealtime(seconds);   // Realtime: still ends during hit-stop.
            foreach (Renderer r in renderers) if (r != null) r.SetPropertyBlock(null);
        }
    }
}
