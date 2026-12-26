using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Runs on every scene just before it is saved (ArenaKit.Save), so no level code has to change:
    ///
    ///   Rounded edges   every Unity cylinder (posts, stumps, pillars, pads, discs) gets a soft rounded top rim
    ///                   and a smaller rounded bottom rim instead of a hard 90° edge.
    ///   Organic shape   walkable ground and plant discs (islands, lily pads, stepping stones, cloud puffs, floors)
    ///                   also get a wobbly, hand-made outline instead of a perfect circle. Lily pads get their notch.
    ///                   The outline only grows OUTWARD (never more than a sliver inward), so nothing placed near an
    ///                   edge ends up over the void. The collider uses the same mesh, so you walk on what you see.
    ///   Rock undersides an island's round "Underside" sphere becomes a lumpy, faceted rock that follows the
    ///                   island's own outline and tapers to a point.
    ///
    /// Meshes are saved under Art/Meshes/Organic, keyed by size and variant, so scenes share them.
    /// The object's transform (position, rotation, scale) never changes: the mesh is built in the object's
    /// local space, so everything that reads transforms (the dresser, gameplay) keeps working.
    /// The first N vertices of an organic mesh are its outer rim, in order (see <see cref="Outline"/>).
    /// </summary>
    internal static class OrganicGround
    {
        private const string Folder = Kit.Root + "/Art/Meshes/Organic";
        public const string Prefix = "Organic";
        private const string Version = "G2";   // bump when the shapes change, so cached meshes are rebuilt

        /// <summary>Names that get a wobbly outline (ground and plant discs). Everything else only gets rounded edges.</summary>
        private static readonly Regex Wobbly = new Regex(@"Isle|Island|Grove|Lily|\bPad\b|Pad Spot|Stepping Stone|Cloud Puff|Floor|Garden|Plateau|Scorch Mark|Stump|Fire Ring", RegexOptions.IgnoreCase);
        private static readonly Regex Notched = new Regex(@"Lily|\bPad\b|Pad Spot", RegexOptions.IgnoreCase);

        private class Disc { public Transform T; public Vector3[] RimWorld; public string Key; public float Top; public float Radius; public float Thick; }

        public static int Apply()
        {
            Kit.EnsureFolder(Folder);
            var discs = new List<Disc>();
            int n = 0;
            var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            // ---- Cylinders ----
            foreach (MeshFilter mf in filters)
            {
                Mesh src = mf.sharedMesh;
                if (src == null || src.name != "Cylinder") continue;
                Transform t = mf.transform;
                Vector3 s = Abs(t.lossyScale);
                float rx = s.x * 0.5f, rz = s.z * 0.5f, h = s.y * 2f;
                float rMin = Mathf.Min(rx, rz);
                if (rMin < 0.3f || h < 0.03f) continue;      // coins, bars, limbs, thin decals: leave as they are

                bool wobble = Wobbly.IsMatch(mf.name) && rMin >= 0.6f && h < rMin * 3f;
                bool notch = wobble && Notched.IsMatch(mf.name);
                int variant = Variant(t.position);
                Mesh mesh = DiscMesh(rx, rz, h, wobble, notch, variant, out string key);
                if (mesh == null) continue;
                Swap(mf, src, mesh);
                n++;
                if (wobble)
                {
                    Vector3[] local = Outline(mesh);
                    var rim = new Vector3[local.Length];
                    for (int i = 0; i < rim.Length; i++) rim[i] = t.TransformPoint(local[i]);
                    discs.Add(new Disc { T = t, RimWorld = rim, Key = key, Top = t.TransformPoint(Vector3.up).y, Radius = rMin, Thick = h });
                }
            }

            // ---- Island undersides (built by PlanetKit.Island right under its disc) ----
            foreach (MeshFilter mf in filters)
            {
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "Sphere" || mf.name != "Underside") continue;
                Transform u = mf.transform;
                Vector3 s = Abs(u.lossyScale);
                float topY = u.position.y + s.y * 0.5f;
                Disc best = null;
                float bestD = float.MaxValue;
                foreach (Disc d in discs)
                {
                    Vector3 c = d.T.position;
                    float dxz = new Vector2(c.x - u.position.x, c.z - u.position.z).magnitude;
                    if (dxz > 0.3f || Mathf.Abs(d.Top - topY) > 0.3f) continue;
                    if (dxz < bestD) { bestD = dxz; best = d; }
                }
                if (best == null) continue;
                Mesh rock = RockMesh(u, best, s);
                if (rock == null) continue;
                Swap(mf, mf.sharedMesh, rock);
                n++;
            }

            if (n > 0) AssetDatabase.SaveAssets();
            return n;
        }

        /// <summary>The outer rim of an organic mesh in local space (in order around), or null for any other mesh.</summary>
        public static Vector3[] Outline(Mesh m)
        {
            if (m == null || !m.name.StartsWith(Prefix)) return null;
            Match mt = Regex.Match(m.name, @"_n(\d+)_");
            if (!mt.Success) return null;
            int count = int.Parse(mt.Groups[1].Value);
            Vector3[] v = m.vertices;
            var r = new Vector3[count];
            System.Array.Copy(v, r, count);
            return r;
        }

        // =====================================================================
        // Disc / rounded cylinder
        // =====================================================================

        private static Mesh DiscMesh(float rx, float rz, float h, bool wobble, bool notch, int variant, out string key)
        {
            float rMin = Mathf.Min(rx, rz);
            float b = Mathf.Min(0.3f * h, 0.18f * rMin, 0.5f);    // top rounding radius (m)
            float b2 = b * 0.5f;                                  // bottom rounding
            int segs = wobble ? Mathf.Clamp(Mathf.RoundToInt(2f * Mathf.PI * rMin / 0.6f), 28, 80)
                              : Mathf.Clamp(Mathf.RoundToInt(2f * Mathf.PI * rMin / 0.25f), 16, 40);
            key = $"{Prefix}_{(wobble ? (notch ? "Pad" : "Wob") : "Rnd")}{Version}_n{segs}_{Q(rx)}x{Q(rz)}x{Q(h)}_v{(wobble ? variant : 0)}";            if (b < 0.01f) return null;

            string path = $"{Folder}/{key}.asset";
            var cached = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (cached != null) return cached;

            // Outline multiplier per segment (1 = the original circle).
            var rng = new System.Random(variant * 7919 + segs);
            // Big shapes get big lobes (bays and headlands); pads stay gentle so the notch reads.
            float amp = !wobble ? 0f : notch ? 0.07f : Mathf.Clamp(3.2f / rMin, 0.12f, 0.32f);
            var outl = new float[segs];
            const int H = 10;
            var phase = new float[H];
            var weight = new float[H];
            for (int k = 1; k < H; k++)
            {
                phase[k] = (float)rng.NextDouble() * 6.283f;
                float w = k == 1 ? 0.55f : k <= 3 ? 1f : k <= 5 ? 0.55f : 0.16f;     // egg + lobes + small bumps
                weight[k] = w * (0.6f + 0.8f * (float)rng.NextDouble());
            }
            float notchAt = (float)rng.NextDouble() * 6.283f;
            var raw = new float[segs];
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < segs; i++)
            {
                float a = i * 2f * Mathf.PI / segs;
                float nz = 0f;
                for (int k = 1; k < H; k++) nz += weight[k] * Mathf.Sin(k * a + phase[k]);
                raw[i] = nz;
                lo = Mathf.Min(lo, nz); hi = Mathf.Max(hi, nz);
            }
            for (int i = 0; i < segs; i++)
            {
                float a = i * 2f * Mathf.PI / segs;
                float u = hi > lo ? (raw[i] - lo) / (hi - lo) : 0f;   // 0..1: the narrowest point sits exactly on the old circle
                float m = 1f + amp * u;                                // so it only ever grows outward
                if (notch)
                {
                    float d = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, notchAt * Mathf.Rad2Deg));
                    if (d < 16f) m *= Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0f, 1f, d / 16f));
                }
                outl[i] = m;
            }

            // Profile rings from the top centre outward and down: (inset from the outline, y).
            float top = h * 0.5f, bot = -h * 0.5f;
            var rings = new List<(float inset, float y, bool topFace)>();
            const int K = 4;
            for (int k = 0; k <= K; k++)
            {
                float phi = k / (float)K * Mathf.PI * 0.5f;
                rings.Add((b * (1f - Mathf.Sin(phi)), top - b * (1f - Mathf.Cos(phi)), k < 2));
            }
            for (int k = 0; k <= K; k++)
            {
                float phi = k / (float)K * Mathf.PI * 0.5f;
                rings.Add((b2 * (1f - Mathf.Cos(phi)), bot + b2 * (1f - Mathf.Sin(phi)), false));
            }
            int outer = K;            // index of the outermost top ring (inset 0) = the walkable edge
            // Store the outer ring first (vertices 0..segs-1 = the outline, read back by Outline()).
            var order = new List<int> { outer };
            for (int r = 0; r < rings.Count; r++) if (r != outer) order.Add(r);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var ringStart = new int[rings.Count];
            int stride = segs + 1;
            foreach (int r in order)
            {
                ringStart[r] = verts.Count;
                for (int i = 0; i <= segs; i++)
                {
                    int si = i % segs;
                    float a = si * 2f * Mathf.PI / segs;
                    Vector3 p = RingPoint(a, outl[si], rings[r].inset, rings[r].y, rx, rz);
                    verts.Add(new Vector3(p.x / (rx * 2f), p.y / (h * 0.5f), p.z / (rz * 2f)));   // into the cylinder's local space
                    uvs.Add(rings[r].topFace ? new Vector2(p.x, p.z) * 0.25f
                                             : new Vector2(i / (float)segs * 2f * Mathf.PI * rMin, p.y) * 0.25f);
                }
            }
            var tris = new List<int>();
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < segs; i++)
                {
                    int a0 = ringStart[r] + i, a1 = a0 + 1, b0 = ringStart[r + 1] + i, b1 = b0 + 1;
                    tris.Add(a0); tris.Add(a1); tris.Add(b0);
                    tris.Add(a1); tris.Add(b1); tris.Add(b0);
                }
            // Top: an inner ring halfway in, then a fan to the centre.
            int firstTop = ringStart[0];
            int midStart = verts.Count;
            for (int i = 0; i <= segs; i++)
            {
                Vector3 p = verts[firstTop + i];
                verts.Add(new Vector3(p.x * 0.5f, p.y, p.z * 0.5f));
                Vector2 uv = uvs[firstTop + i];
                uvs.Add(uv * 0.5f);
            }
            for (int i = 0; i < segs; i++)
            {
                int a0 = midStart + i, a1 = a0 + 1, b0 = firstTop + i, b1 = b0 + 1;
                tris.Add(a0); tris.Add(a1); tris.Add(b0);
                tris.Add(a1); tris.Add(b1); tris.Add(b0);
            }
            int topC = verts.Count;
            verts.Add(new Vector3(0f, 1f, 0f)); uvs.Add(Vector2.zero);
            for (int i = 0; i < segs; i++) { tris.Add(topC); tris.Add(midStart + i + 1); tris.Add(midStart + i); }
            // Bottom: its own (hard-edged) ring, then a fan.
            int lastRing = ringStart[rings.Count - 1];
            int botStart = verts.Count;
            for (int i = 0; i <= segs; i++) { verts.Add(verts[lastRing + i]); uvs.Add(new Vector2(verts[lastRing + i].x * rx * 2f, verts[lastRing + i].z * rz * 2f) * 0.25f); }
            int botC = verts.Count;
            verts.Add(new Vector3(0f, -1f, 0f)); uvs.Add(Vector2.zero);
            for (int i = 0; i < segs; i++) { tris.Add(botC); tris.Add(botStart + i); tris.Add(botStart + i + 1); }

            var mesh = new Mesh { name = key };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            FixWinding(mesh);
            SmoothSeams(mesh, ringStart, segs, midStart);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Vector3 RingPoint(float a, float mul, float inset, float y, float rx, float rz)
        {
            float x = Mathf.Cos(a) * rx * mul, z = Mathf.Sin(a) * rz * mul;
            float len = Mathf.Sqrt(x * x + z * z);
            float k = len > 1e-4f ? Mathf.Max(0f, len - inset) / len : 0f;
            return new Vector3(x * k, y, z * k);
        }

        /// <summary>Make sure the top faces up (flip every triangle if the fan came out facing down).</summary>
        private static void FixWinding(Mesh m)
        {
            Vector3[] n = m.normals;
            Vector3[] v = m.vertices;
            int topIdx = 0;
            for (int i = 1; i < v.Length; i++) if (v[i].y > v[topIdx].y || (Mathf.Approximately(v[i].y, v[topIdx].y) && v[i].sqrMagnitude < v[topIdx].sqrMagnitude)) topIdx = i;
            if (n[topIdx].y >= 0f) return;
            int[] t = m.triangles;
            for (int i = 0; i < t.Length; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
            m.triangles = t;
            m.RecalculateNormals();
        }

        private static void SmoothSeams(Mesh m, int[] ringStart, int segs, int midStart)
        {
            Vector3[] n = m.normals;
            void Join(int a, int b) { Vector3 v = (n[a] + n[b]).normalized; n[a] = v; n[b] = v; }
            foreach (int s in ringStart) Join(s, s + segs);
            Join(midStart, midStart + segs);
            m.normals = n;
        }

        // =====================================================================
        // Lumpy rock under an island
        // =====================================================================

        private static Mesh RockMesh(Transform u, Disc d, Vector3 s)
        {
            int segs = d.RimWorld.Length;
            string key = $"{d.Key}_Rock_{Q(s.x)}x{Q(s.y)}";
            string path = $"{Folder}/{key}.asset";
            var cached = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (cached != null) return cached;

            var rng = new System.Random(key.GetHashCode());
            Vector3 c = u.position;
            float top = d.Top;
            float depth = s.y * Rand(rng, 0.95f, 1.2f);
            float yStart = top - d.Thick * 0.5f;      // starts inside the disc (hidden), so the seam never shows
            const int M = 7;
            // Rim offsets relative to the rock's centre (world xz, metres).
            var rim = new Vector2[segs];
            for (int i = 0; i < segs; i++) rim[i] = new Vector2(d.RimWorld[i].x - c.x, d.RimWorld[i].z - c.z);
            // A wandering tip, a few strata bulges.
            Vector2 tip = new Vector2(Rand(rng, -0.12f, 0.12f), Rand(rng, -0.12f, 0.12f)) * d.Radius;
            var grid = new Vector3[M + 1, segs];
            for (int j = 0; j <= M; j++)
            {
                float t = j / (float)M;
                float profile = j == 0 ? 0.97f : Mathf.Lerp(0.93f, 0.06f, Mathf.Pow(t, 1.35f));
                float y = yStart - t * depth;
                for (int i = 0; i < segs; i++)
                {
                    float jitter = j == 0 ? 1f : 1f + Rand(rng, -0.09f, 0.09f);
                    Vector2 p = rim[i] * profile * jitter + tip * t * (1f - profile);
                    float yy = y + (j == 0 ? 0f : Rand(rng, -0.06f, 0.06f) * depth / M * 3f);
                    grid[j, i] = new Vector3(p.x, yy - c.y, p.y);
                }
            }
            Vector3 tipPt = new Vector3(tip.x, yStart - depth * 1.08f - c.y, tip.y);

            // Faceted (flat-shaded) triangles: every triangle has its own vertices.
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            void Tri(Vector3 a, Vector3 b, Vector3 e)
            {
                foreach (Vector3 p in new[] { a, b, e })
                {
                    verts.Add(new Vector3(p.x / s.x, p.y / s.y, p.z / s.z));
                    uvs.Add(new Vector2(Mathf.Atan2(p.z, p.x) * d.Radius, p.y) * 0.25f);
                }
            }
            for (int j = 0; j < M; j++)
                for (int i = 0; i < segs; i++)
                {
                    int i1 = (i + 1) % segs;
                    Vector3 a0 = grid[j, i], a1 = grid[j, i1], b0 = grid[j + 1, i], b1 = grid[j + 1, i1];
                    Tri(a0, b0, a1);
                    Tri(a1, b0, b1);
                }
            for (int i = 0; i < segs; i++) Tri(grid[M, i], tipPt, grid[M, (i + 1) % segs]);

            var mesh = new Mesh { name = key };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            var idx = new int[verts.Count];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals();
            // Outward-facing check: the side normals should point away from the centre.
            Vector3[] nn = mesh.normals;
            Vector3[] vv = mesh.vertices;
            float dot = 0f;
            for (int i = 0; i < vv.Length; i++) dot += Vector3.Dot(nn[i], new Vector3(vv[i].x, 0f, vv[i].z));
            if (dot < 0f)
            {
                for (int i = 0; i < idx.Length; i += 3) { int x = idx[i + 1]; idx[i + 1] = idx[i + 2]; idx[i + 2] = x; }
                mesh.SetTriangles(idx, 0);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // =====================================================================

        private static void Swap(MeshFilter mf, Mesh old, Mesh mesh)
        {
            mf.sharedMesh = mesh;
            foreach (MeshCollider mc in mf.GetComponents<MeshCollider>())
                if (mc.sharedMesh == old || mc.sharedMesh == null) mc.sharedMesh = mesh;
        }

        private static int Variant(Vector3 p) =>
            (int)((uint)(Mathf.RoundToInt(p.x * 10f) * 73856093 ^ Mathf.RoundToInt(p.y * 10f) * 19349663 ^ Mathf.RoundToInt(p.z * 10f) * 83492791) % 8u);

        private static string Q(float v) => Mathf.RoundToInt(v * 20f).ToString();   // 5 cm steps

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private static float Rand(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    }
}
