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
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(age / life);
            transform.localScale = startScale * (1f - k * 0.7f);   // Shrinks as it fades.
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
