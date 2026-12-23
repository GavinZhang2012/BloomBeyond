using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// The placeholder look of Star-Bloom Burst: a ring of glowing petals that flies outward to the
    /// burst's radius and shrinks away, plus a quick flash in the middle. Built from spheres in code.
    /// </summary>
    public class BloomBurstFx : MonoBehaviour
    {
        private const int Petals = 16;
        private const float Duration = 0.45f;

        private Transform[] petals;
        private Transform flash;
        private float radius, age;

        public static void Spawn(Vector3 center, float radius, Material petalMaterial, Material flashMaterial)
        {
            var go = new GameObject("Star-Bloom Burst FX");
            go.transform.position = center + Vector3.back * 0.5f;   // A bit in front of everyone.
            var fx = go.AddComponent<BloomBurstFx>();
            fx.radius = radius;
            fx.petals = new Transform[Petals];
            for (int i = 0; i < Petals; i++)
                fx.petals[i] = Sphere("Petal", go.transform, petalMaterial);
            fx.flash = Sphere("Flash", go.transform, flashMaterial != null ? flashMaterial : petalMaterial);
        }

        private static Transform Sphere(string name, Transform parent, Material mat)
        {
            GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = name;
            Destroy(s.GetComponent<Collider>());   // Only for looks.
            s.transform.SetParent(parent, false);
            var r = s.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mat != null) r.sharedMaterial = mat;
            return s.transform;
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;   // Unscaled: keeps blooming through the hit-stop.
            float k = Mathf.Clamp01(age / Duration);
            float ease = 1f - (1f - k) * (1f - k);   // Fast out, slow at the end.

            for (int i = 0; i < petals.Length; i++)
            {
                float a = (i / (float)petals.Length) * Mathf.PI * 2f + k * 1.2f;   // A little spin as it opens.
                float r = Mathf.Lerp(0.3f, radius, ease);
                petals[i].localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                petals[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                petals[i].localScale = new Vector3(0.7f, 0.32f, 0.2f) * (1f - k * 0.85f);
            }
            flash.localScale = Vector3.one * Mathf.Lerp(0.8f, radius * 0.6f, ease) * (1f - k);

            if (k >= 1f) Destroy(gameObject);
        }
    }
}
