using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// The burst of light a flash-step leaves where it starts and ends (the same pop Corvus makes):
    /// a glowing ball that swells and collapses in under half a second.
    ///   FlashPuff.Spawn(position, size, material);
    /// </summary>
    public class FlashPuff : MonoBehaviour
    {
        private float size, age;
        private const float Life = 0.4f;

        public static void Spawn(Vector3 at, float size, Material material)
        {
            if (material == null) return;
            var go = new GameObject("Flash Puff");
            go.transform.position = at + Vector3.back * 0.6f;
            go.AddComponent<MeshFilter>().sharedMesh = ImpactFx.SphereMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var p = go.AddComponent<FlashPuff>();
            p.size = size;
            go.transform.localScale = Vector3.one * 0.4f;
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;   // Plays through hit-stop.
            float k = Mathf.Clamp01(age / Life);
            transform.localScale = Vector3.one * (0.4f + k * size) * (1f - k * k);
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
