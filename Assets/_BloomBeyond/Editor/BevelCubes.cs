using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Runs on every scene just before it is saved (ArenaKit.Save, right after OrganicGround): every Unity CUBE
    /// (crates, pedestals, walls, steps, cage bars, planks...) gets softly ROUNDED EDGES instead of razor-sharp
    /// 90° ones. A bevel catches a thin highlight along each edge, which is most of what makes stylised scenery
    /// read as crafted rather than as untextured placeholder boxes.
    ///
    /// The bevel is sized in WORLD units (about 18% of the thinnest side, 1.5-7 cm), so a long thin plank and a
    /// big block both look right however they're scaled. The mesh is built in the object's local space, so the
    /// transform never changes; BoxColliders are untouched (gameplay is identical).
    /// Meshes are cached under Art/Meshes/Bevel by (1 cm-quantised) size, so scenes share them.
    /// </summary>
    internal static class BevelCubes
    {
        private const string Folder = Kit.Root + "/Art/Meshes/Bevel";
        private const string Version = "B1";
        private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static int Apply()
        {
            Kit.EnsureFolder(Folder);
            int n = 0;
            foreach (MeshFilter mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Mesh src = mf.sharedMesh;
                if (src == null || src.name != "Cube") continue;
                if (mf.GetComponent<MeshRenderer>() == null) continue;
                Vector3 s = mf.transform.lossyScale;
                s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                float min = Mathf.Min(s.x, Mathf.Min(s.y, s.z));
                if (min < 0.03f || s.x > 400f || s.y > 400f || s.z > 400f) continue;   // decals / sky planes
                Mesh m = Get(s);
                if (m == null) continue;
                mf.sharedMesh = m;
                foreach (MeshCollider mc in mf.GetComponents<MeshCollider>()) if (mc.sharedMesh == src) mc.sharedMesh = m;
                n++;
            }
            if (n > 0) AssetDatabase.SaveAssets();
            return n;
        }

        private static int Q(float v) => Mathf.Max(1, Mathf.RoundToInt(v * 100f));   // 1 cm steps

        private static Mesh Get(Vector3 s)
        {
            int qx = Q(s.x), qy = Q(s.y), qz = Q(s.z);
            string key = $"Bevel{Version}_{qx}_{qy}_{qz}";
            if (cache.TryGetValue(key, out Mesh hit) && hit != null) return hit;
            string path = $"{Folder}/{key}.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m == null)
            {
                m = Build(new Vector3(qx, qy, qz) / 100f);
                m.name = key;
                AssetDatabase.CreateAsset(m, path);
            }
            cache[key] = m;
            return m;
        }

        /// <summary>A rounded box of world size 'size', expressed in a unit cube's local space (-0.5..0.5).</summary>
        private static Mesh Build(Vector3 size)
        {
            float min = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            float b = Mathf.Clamp(min * 0.18f, 0.015f, 0.07f);
            Vector3 H = size * 0.5f;
            Vector3 inner = H - Vector3.one * b;

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Six faces; each is a grid whose lines sit at the bevel boundary, with 2 rows inside the bevel for the curve.
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (Vector3 nrm in normals)
            {
                Vector3 u = Mathf.Abs(nrm.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(nrm, u);
                float[] cu = Coords(Dot(u, H), b), cv = Coords(Dot(v, H), b);
                float dn = Dot(nrm, H);
                int start = verts.Count;
                for (int j = 0; j < cv.Length; j++)
                    for (int i = 0; i < cu.Length; i++)
                    {
                        Vector3 p = nrm * dn + u * cu[i] + v * cv[j];
                        Vector3 c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 d = (p - c);
                        d = d.sqrMagnitude > 1e-10f ? d.normalized : nrm;
                        Vector3 w = c + d * b;                                   // world-space point on the rounded box
                        verts.Add(new Vector3(w.x / size.x, w.y / size.y, w.z / size.z));
                        norms.Add(new Vector3(d.x * size.x, d.y * size.y, d.z * size.z).normalized);   // inverse-transpose of the scale
                        uvs.Add(new Vector2(Vector3.Dot(w, u), Vector3.Dot(w, v)) * 0.5f);
                    }
                int cols = cu.Length;
                for (int j = 0; j < cv.Length - 1; j++)
                    for (int i = 0; i < cols - 1; i++)
                    {
                        int a = start + j * cols + i, b1 = a + 1, c1 = a + cols, d1 = c1 + 1;
                        // Wind so the face points along nrm (u x v = nrm... v = nrm x u, so u x v = nrm·(...) : check below).
                        tris.Add(a); tris.Add(c1); tris.Add(b1);
                        tris.Add(b1); tris.Add(c1); tris.Add(d1);
                    }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            FixWinding(mesh);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float Dot(Vector3 axis, Vector3 h) => Mathf.Abs(Vector3.Dot(axis, h));

        private static float[] Coords(float half, float b)
        {
            float k = 0.2929f * b;   // 1 - cos(45°): the middle bevel row sits halfway round the curve
            return new[] { -half, -half + k, -half + b, half - b, half - k, half };
        }

        /// <summary>Flip any triangle whose geometric normal points against its vertex normals.</summary>
        private static void FixWinding(Mesh m)
        {
            Vector3[] v = m.vertices, n = m.normals;
            int[] t = m.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 g = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (g.sqrMagnitude < 1e-14f) continue;
                if (Vector3.Dot(g, n[t[i]] + n[t[i + 1]] + n[t[i + 2]]) < 0f) { int tmp = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = tmp; }
            }
            m.triangles = t;
        }
    }
}
