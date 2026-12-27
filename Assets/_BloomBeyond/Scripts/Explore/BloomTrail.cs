using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// The Botanist's footsteps bloom: once a world is healed (its planet cleared), little flowers sprout where you
    /// walk, pop open, sway, then wilt away a few seconds later. A small reward for coming back to a world you saved.
    ///
    /// Cheap by design: one shared procedural flower mesh, four petal materials, a fixed pool of renderers
    /// (nothing is created or destroyed while playing), no shadows, no colliders.
    /// Added automatically to the explore player (ExplorePlayer.Start).
    /// </summary>
    public class BloomTrail : MonoBehaviour
    {
        private const int Pool = 48;
        private const float Spacing = 0.75f, Life = 9f, Grow = 0.35f, Wilt = 0.7f;

        private static Mesh flowerMesh;
        private static Material[] petals;
        private static Material centre;

        private ExplorePlayer player;
        private Transform[] items;
        private float[] born;
        private float[] size;
        private int next;
        private Vector3 lastDrop;
        private bool active;
        private float checkTimer;

        private void Start()
        {
            player = GetComponent<ExplorePlayer>();
            lastDrop = transform.position;
        }

        private void Update()
        {
            if ((checkTimer -= Time.deltaTime) <= 0f)
            {
                checkTimer = 1f;
                PlanetStage stage = PlanetStage.Instance;
                active = stage != null && GameFlow.Instance != null && GameFlow.Instance.IsCleared(stage.LevelId);
                if (active && items == null) Build();
            }
            if (items == null) return;

            if (active && player != null && player.Grounded)
            {
                Vector3 p = transform.position;
                Vector3 d = p - lastDrop;
                d.y = 0f;
                if (d.sqrMagnitude > Spacing * Spacing)
                {
                    lastDrop = p;
                    Drop(p);
                }
            }
            else if (!active) lastDrop = transform.position;

            float now = Time.time;
            for (int i = 0; i < Pool; i++)
            {
                Transform t = items[i];
                if (!t.gameObject.activeSelf) continue;
                float age = now - born[i];
                float s;
                if (age < Grow) { float k = age / Grow; s = Mathf.Sin(k * Mathf.PI * 0.5f) * (1f + 0.25f * Mathf.Sin(k * Mathf.PI)); }
                else if (age < Life - Wilt) s = 1f;
                else if (age < Life) s = 1f - (age - (Life - Wilt)) / Wilt;
                else { t.gameObject.SetActive(false); continue; }
                t.localScale = Vector3.one * (size[i] * Mathf.Max(0.001f, s));
            }
        }

        private void Drop(Vector3 at)
        {
            // Plant on whatever is underfoot (sideways a little, so the trail isn't a perfect line).
            Vector3 side = Vector3.Cross(Vector3.up, player.Facing).normalized * Random.Range(-0.35f, 0.35f);
            Vector3 from = at + side + Vector3.up * 0.6f;
            if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, 1.6f, ~0, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider.transform.IsChildOf(transform)) return;
            if (Vector3.Dot(hit.normal, Vector3.up) < 0.75f) return;   // not on walls or steep slopes

            int i = next;
            next = (next + 1) % Pool;
            Transform t = items[i];
            t.position = hit.point + hit.normal * 0.01f;
            t.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            t.GetComponent<MeshRenderer>().sharedMaterials = new[] { petals[Random.Range(0, petals.Length)], centre };
            size[i] = Random.Range(0.75f, 1.2f);
            born[i] = Time.time;
            t.localScale = Vector3.one * 0.001f;
            t.gameObject.SetActive(true);
        }

        private void Build()
        {
            EnsureAssets();
            var root = new GameObject("Bloom Trail").transform;   // Not parented to the player: flowers stay where they grew.
            items = new Transform[Pool];
            born = new float[Pool];
            size = new float[Pool];
            for (int i = 0; i < Pool; i++)
            {
                var go = new GameObject("Bloom");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = flowerMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { petals[i % petals.Length], centre };
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
                go.SetActive(false);
                items[i] = go.transform;
            }
        }

        private static void EnsureAssets()
        {
            if (flowerMesh != null) return;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Color[] colors =
            {
                new Color(1f, 0.62f, 0.78f), new Color(1f, 0.97f, 0.92f), new Color(1f, 0.85f, 0.35f), new Color(0.78f, 0.66f, 1f),
            };
            petals = new Material[colors.Length];
            for (int i = 0; i < colors.Length; i++) petals[i] = MakeMat(lit, colors[i], colors[i] * 0.25f);
            centre = MakeMat(lit, new Color(1f, 0.78f, 0.2f), new Color(0.5f, 0.35f, 0.05f));
            flowerMesh = MakeFlower();
        }

        private static Material MakeMat(Shader lit, Color c, Color glow)
        {
            var m = new Material(lit) { enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.2f);
            m.SetColor("_EmissionColor", glow);
            m.EnableKeyword("_EMISSION");
            m.SetFloat("_Cull", 0f);   // two-sided petals
            return m;
        }

        /// <summary>Five cupped petals (submesh 0) around a little dome centre (submesh 1). About 0.22 m across.</summary>
        private static Mesh MakeFlower()
        {
            var v = new System.Collections.Generic.List<Vector3>();
            var n = new System.Collections.Generic.List<Vector3>();
            var petalTris = new System.Collections.Generic.List<int>();
            var centreTris = new System.Collections.Generic.List<int>();
            const int petalsN = 5;
            for (int p = 0; p < petalsN; p++)
            {
                float a = p * Mathf.PI * 2f / petalsN;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                int s = v.Count;
                // A petal: base, two wide points, a lifted tip (cupped upward).
                v.Add(dir * 0.02f + Vector3.up * 0.05f);
                v.Add(dir * 0.07f + side * 0.045f + Vector3.up * 0.065f);
                v.Add(dir * 0.07f - side * 0.045f + Vector3.up * 0.065f);
                v.Add(dir * 0.12f + Vector3.up * 0.09f);
                for (int k = 0; k < 4; k++) n.Add((Vector3.up * 2f - dir * 0.6f).normalized);
                petalTris.AddRange(new[] { s, s + 1, s + 2, s + 2, s + 1, s + 3 });
            }
            // A short stem (thin triangle prism) so the flower stands rather than lying flat.
            int st = v.Count;
            v.Add(new Vector3(-0.008f, 0f, 0f)); v.Add(new Vector3(0.008f, 0f, 0f)); v.Add(new Vector3(0f, 0.05f, 0.004f));
            v.Add(new Vector3(0f, 0f, -0.008f)); v.Add(new Vector3(0f, 0f, 0.008f)); v.Add(new Vector3(0.004f, 0.05f, 0f));
            for (int k = 0; k < 6; k++) n.Add(Vector3.forward);
            petalTris.AddRange(new[] { st, st + 2, st + 1, st + 3, st + 5, st + 4 });
            // Centre dome.
            int c = v.Count;
            v.Add(Vector3.up * 0.085f); n.Add(Vector3.up);
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI * 2f / 6f;
                v.Add(new Vector3(Mathf.Cos(a) * 0.028f, 0.062f, Mathf.Sin(a) * 0.028f));
                n.Add(new Vector3(Mathf.Cos(a), 1.2f, Mathf.Sin(a)).normalized);
            }
            for (int k = 0; k < 6; k++) centreTris.AddRange(new[] { c, c + 1 + (k + 1) % 6, c + 1 + k });
            var m = new Mesh { name = "BloomTrailFlower", subMeshCount = 2 };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(petalTris, 0);
            m.SetTriangles(centreTris, 1);
            m.RecalculateBounds();
            return m;
        }
    }
}
