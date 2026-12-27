using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// The 3D half of the dresser: the explorable planets. It reads the level from its colliders, so it keeps
    /// working when a planet's layout changes:
    ///
    ///   Rims         kit Lip pieces around every walkable platform's edge (islands, floors), below the walking surface
    ///   Wall skins   kit Wall pieces over the faces of big blocking walls that face a walkable area (colliders stay)
    ///   Cover        small kit pieces near platform edges, kept clear of every gameplay object (NPCs, doors, coins...)
    ///   Beyond       landmarks out in the water / floating in the sky, well away from anything walkable
    ///   Skyline      a far ring of Bg pieces around the whole level
    ///
    /// Scenery has no colliders, and nothing is placed on a path or near a gameplay object.
    /// </summary>
    internal static partial class EnvironmentDresser
    {
        internal class WorldRecipe
        {
            public string Biome;
            public string Platforms;            // regex on collider names: walkable surfaces that get rims + cover
            public string Walls = "";           // regex: big walls whose open faces get skinned
            public string Beyond = "None";      // "Water" (stand in the water at WaterY), "Void" (float near island heights), "None"
            public float WaterY;
            public float SkylineY;              // base height of the far ring
            public float SkylineScale = 1.3f;
            public int CoverEvery = 2;          // a cover piece every N rim slots (roughly)
            public float Scatter;               // small pieces per 100 m² across big platforms (0 = edges only)
            public string WallFrom, WallTo;     // swap one slot on the wall skins (e.g. dark basalt → the canyon's red cliff)
            public Skin[] Skins = new Skin[0];
        }

        /// <summary>
        /// Replace the look of a primitive with a Hero kit piece fitted to its bounds. The primitive's renderer is hidden;
        /// its collider (if any) stays, so climbing and walking are exactly as before.
        /// </summary>
        internal class Skin
        {
            public string Target;               // primitive name
            public string Piece;                // Hero piece name (KIT_<Biome>_Hero_<Piece>)
            public string Fit = "Base";         // Base: uniform scale from width, sits on the bottom. Top: pivot at the top
                                                // (walkable caps), xz from width. Stretch: xz from width, y from height.
            public float UnitWidth = 1f;        // the piece's width at scale 1, matched to the primitive's width
            public string[] HideNear = new string[0];   // decor primitives that belonged to it (roof, window, dome)
            public float HideRadius = 2f;
            public string FaceToward;           // turn the piece's front toward the nearest object of this name
            public string PinkWhen;             // if the primitive's material name contains this, glow pink not cyan
        }

        private static readonly Dictionary<string, WorldRecipe> WorldRecipes = new Dictionary<string, WorldRecipe>
        {
            ["Planet_1-1_Glimmermarsh"] = new WorldRecipe
            {
                Biome = "Marsh", Platforms = "Isle|Grove|Boardwalk|Perch", Walls = "Den Back",
                Beyond = "Water", WaterY = -0.55f, SkylineY = -1.2f, CoverEvery = 2,
                Skins = new[]
                {
                    new Skin { Target = "Frog Hut", Piece = "FrogHut", UnitWidth = 3f, HideNear = new[] { "Roof", "Window" }, HideRadius = 2.2f, FaceToward = "Window" },
                    new Skin { Target = "Glowshroom Stalk", Piece = "ShroomStalk", Fit = "Stretch", UnitWidth = 0.5f },
                    new Skin { Target = "Glowshroom Cap", Piece = "ShroomCap", Fit = "Top", UnitWidth = 2f, HideNear = new[] { "Cap Dome" }, HideRadius = 0.8f, PinkWhen = "Pink" },
                },
            },
            ["Planet_1-2_Cinder4"] = new WorldRecipe
            {
                Biome = "Cinder", Platforms = "Floor|Plateau|Obsidian Isle|Pit Arena", Walls = "Canyon Wall|Canyon Neck|Back Wall|End Wall|Crater (Back|Front|Rim|Passage)",
                Beyond = "None", SkylineY = -2f, SkylineScale = 1.6f, CoverEvery = 3, Scatter = 1.2f, WallFrom = "Env_Cin_Basalt", WallTo = "CIN_Cliff",
            },
            ["Planet_1-3_WhisperRing"] = new WorldRecipe
            {
                Biome = "Sky", Platforms = "Isle|Garden|Stage Floor", Beyond = "Void", SkylineY = -10f, SkylineScale = 1.5f, CoverEvery = 2,
            },
            ["Planet_F_HollowCore"] = new WorldRecipe
            {
                Biome = "Hollow", Platforms = "Chamber Floor|Obsidian Isle|Beyond the Door", Walls = "Crystal Wall|Back of the Passage",
                Beyond = "None", SkylineY = -3f, SkylineScale = 1.4f, CoverEvery = 2,
            },
            // ---- Chapter 2: the Verdant Reach, each planet with its own Blender kit (Blender/env/kit2_build.py) ----
            ["Planet_2-1_Coralume"] = new WorldRecipe
            {
                Biome = "Reef", Platforms = "Isle|Atoll|Reef Shelf", Beyond = "Water", WaterY = -0.55f, SkylineY = -1.2f, CoverEvery = 3,
            },
            ["Planet_2-2_Frostveil"] = new WorldRecipe
            {
                Biome = "Frost", Platforms = "Isle|Snowfield|Grove", Beyond = "Void", SkylineY = -10f, SkylineScale = 1.4f, CoverEvery = 3,
            },
            ["Planet_2-3_Clockwood"] = new WorldRecipe
            {
                Biome = "Clock", Platforms = "Floor|Plateau|Glade", Walls = "Forest Wall", Beyond = "None", SkylineY = -2f, SkylineScale = 1.5f, CoverEvery = 3, Scatter = 0.8f,
            },
            ["Planet_2F_WitheredCrown"] = new WorldRecipe
            {
                // Inside a dying world-tree: roots, thorns, bracket fungus and dead leaves (the Crown kit). The builder's
                // own bark walls stay as they are (kit wall skins filled the camera view here).
                Biome = "Crown", Platforms = "Heartwood Floor|Beyond the Door", Walls = "",
                Beyond = "None", SkylineY = -3f, SkylineScale = 1.4f, CoverEvery = 2,
            },
        };

        private struct Plat
        {
            public string Name; public bool Round; public Vector3 Center; public float Top; public float Radius;
            public Vector2 Half; public Quaternion Rot; public Collider Col;
            public Vector3[] Rim;   // world-space outer edge of an organic outline (null = a plain circle / box)

            /// <summary>Edge radius in the direction of p (the organic outline, or the circle).</summary>
            public float RadiusToward(Vector3 p)
            {
                if (Rim == null) return Radius;
                float a = Mathf.Atan2(p.z - Center.z, p.x - Center.x);
                if (a < 0f) a += Mathf.PI * 2f;
                float f = a / (Mathf.PI * 2f) * Rim.Length;
                int i0 = Mathf.FloorToInt(f) % Rim.Length, i1 = (i0 + 1) % Rim.Length;
                float r0 = new Vector2(Rim[i0].x - Center.x, Rim[i0].z - Center.z).magnitude;
                float r1 = new Vector2(Rim[i1].x - Center.x, Rim[i1].z - Center.z).magnitude;
                return Mathf.Lerp(r0, r1, f - Mathf.Floor(f));
            }

            public bool Contains(Vector3 p, float pad)
            {
                Vector3 d = p - Center;
                if (Round) return new Vector2(d.x, d.z).magnitude < RadiusToward(p) + pad;
                Vector3 l = Quaternion.Inverse(Rot) * d;
                return Mathf.Abs(l.x) < Half.x + pad && Mathf.Abs(l.z) < Half.y + pad;
            }
            public float EdgeDistance(Vector3 p)   // > 0 outside
            {
                Vector3 d = p - Center;
                if (Round) return new Vector2(d.x, d.z).magnitude - RadiusToward(p);
                Vector3 l = Quaternion.Inverse(Rot) * d;
                float dx = Mathf.Abs(l.x) - Half.x, dz = Mathf.Abs(l.z) - Half.y;
                return dx > 0 && dz > 0 ? new Vector2(dx, dz).magnitude : Mathf.Max(dx, dz);
            }
        }

        private static bool TryPlat(Collider c, out Plat p)
        {
            p = default;
            var t = c.transform;
            Vector3 s = t.lossyScale;
            var mf = c.GetComponent<MeshFilter>();
            bool round = c is MeshCollider && mf != null && mf.sharedMesh != null &&
                         (mf.sharedMesh.name.StartsWith("Cylinder") || mf.sharedMesh.name.StartsWith(OrganicGround.Prefix));
            if (!(c is BoxCollider) && !round) return false;
            p = new Plat
            {
                Name = c.name, Round = round, Center = t.position, Top = c.bounds.max.y, Radius = s.x / 2f,
                Half = new Vector2(s.x / 2f, s.z / 2f), Rot = Quaternion.Euler(0f, t.eulerAngles.y, 0f), Col = c,
            };
            // A hand-made outline (OrganicGround): follow its real edge, not the circle it started as.
            Vector3[] rim = round ? OrganicGround.Outline(mf.sharedMesh) : null;
            if (rim != null && rim.Length > 2)
            {
                p.Rim = new Vector3[rim.Length];
                for (int i = 0; i < rim.Length; i++) p.Rim[i] = t.TransformPoint(rim[i]);
            }
            return true;
        }

        /// <summary>Points along a platform's edge, each with its outward normal.</summary>
        private static IEnumerable<(Vector3 pos, Vector3 n)> Perimeter(Plat p, float step)
        {
            if (p.Round && p.Rim != null)
            {
                // Walk the organic outline at even spacing; the normal points away from the polyline (outward).
                int m = p.Rim.Length;
                var flat = new Vector3[m];
                for (int i = 0; i < m; i++) flat[i] = new Vector3(p.Rim[i].x, p.Center.y, p.Rim[i].z);
                float carry = step * 0.5f;
                for (int i = 0; i < m; i++)
                {
                    Vector3 a = flat[i], b = flat[(i + 1) % m];
                    float len = Vector3.Distance(a, b);
                    if (len < 1e-4f) continue;
                    Vector3 tangent = (b - a) / len;
                    Vector3 n = Vector3.Cross(Vector3.up, tangent);
                    Vector3 mid = (a + b) * 0.5f - p.Center; mid.y = 0f;
                    if (Vector3.Dot(n, mid) < 0f) n = -n;
                    while (carry <= len)
                    {
                        yield return (a + tangent * carry, n);
                        carry += step;
                    }
                    carry -= len;
                }
                yield break;
            }
            if (p.Round)
            {
                int k = Mathf.Max(6, Mathf.RoundToInt(2f * Mathf.PI * p.Radius / step));
                for (int i = 0; i < k; i++)
                {
                    float a = i * Mathf.PI * 2f / k;
                    var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    yield return (p.Center + n * p.Radius, n);
                }
                yield break;
            }
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float sign = side % 2 == 0 ? 1f : -1f;
                float len = alongX ? p.Half.x * 2f : p.Half.y * 2f;
                Vector3 nLocal = alongX ? new Vector3(0, 0, sign) : new Vector3(sign, 0, 0);
                int k = Mathf.Max(1, Mathf.RoundToInt(len / step));
                for (int i = 0; i < k; i++)
                {
                    float u = -len / 2f + (i + 0.5f) * len / k;
                    Vector3 local = alongX ? new Vector3(u, 0, sign * p.Half.y) : new Vector3(sign * p.Half.x, 0, u);
                    yield return (p.Center + p.Rot * local, p.Rot * nLocal);
                }
            }
        }

        private static int DressWorld(string sceneName)
        {
            WorldRecipe r = WorldRecipes[sceneName];
            var kit = LoadKit(r.Biome);
            if (kit == null) { Debug.LogWarning($"[Bloom Beyond] {sceneName}: the {r.Biome} kit isn't exported yet; left undressed."); return 0; }
            var rng = new System.Random(Hash(sceneName));
            var platRx = new Regex(r.Platforms);
            var wallRx = string.IsNullOrEmpty(r.Walls) ? null : new Regex(r.Walls);

            // ---- Read the level ----
            var colliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var plats = new List<Plat>();
            var walls = new List<Plat>();
            var keepOut = new List<Bounds>();   // gameplay objects: no cover or scenery near them
            foreach (Collider c in colliders)
            {
                Vector3 size = c.bounds.size;
                if (size.x > 60f || size.z > 60f) continue;              // water / hazard volumes
                if (platRx.IsMatch(c.name) && !c.isTrigger && TryPlat(c, out Plat p)) { plats.Add(p); continue; }
                if (wallRx != null && wallRx.IsMatch(c.name) && !c.isTrigger && TryPlat(c, out Plat wp)) { walls.Add(wp); continue; }
                keepOut.Add(c.bounds);
            }
            if (plats.Count == 0) { Debug.LogWarning($"[Bloom Beyond] {sceneName}: no platforms matched '{r.Platforms}'"); return 0; }
            bool NearGameplay(Vector3 pos, float clear)
            {
                foreach (Bounds b in keepOut)
                {
                    Bounds e = b; e.Expand(clear * 2f);
                    if (e.Contains(new Vector3(pos.x, Mathf.Clamp(pos.y, e.min.y, e.max.y), pos.z))) return true;
                }
                return false;
            }
            bool OnAnyPlatform(Vector3 pos, float pad, int except = -1)
            {
                for (int i = 0; i < plats.Count; i++)
                    if (i != except && Mathf.Abs(plats[i].Top - pos.y) < 2.5f && plats[i].Contains(pos, pad)) return true;
                return false;
            }
            float DistToWalkable(Vector3 pos)
            {
                float best = float.MaxValue;
                foreach (Plat p in plats) best = Mathf.Min(best, p.EdgeDistance(pos));
                return best;
            }

            var root = new GameObject($"Environment (Kit {r.Biome})").transform;
            Transform G(string name) { var g = new GameObject(name).transform; g.SetParent(root, false); return g; }
            int n = 0;

            // ---- Skins: detailed pieces over primitives ----
            if (r.Skins.Length > 0 && kit.TryGetValue("Hero", out var heroes))
            {
                var g = G("Skins");
                var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (Skin s in r.Skins)
                {
                    Piece piece = heroes.FirstOrDefault(h => h.Name.EndsWith("_" + s.Piece));
                    if (piece == null) { Debug.LogWarning($"[Bloom Beyond] {sceneName}: no Hero piece '{s.Piece}' in the {r.Biome} kit"); continue; }
                    int skinned = 0;
                    foreach (MeshRenderer target in all.Where(m => m != null && m.name == s.Target && m.enabled))
                    {
                        Bounds b = target.bounds;
                        float k = b.size.x / s.UnitWidth;
                        Vector3 pos; Vector3 scale;
                        switch (s.Fit)
                        {
                            case "Top": pos = new Vector3(b.center.x, b.max.y, b.center.z); scale = new Vector3(k, 1f, k); break;
                            case "Stretch": pos = new Vector3(b.center.x, b.min.y, b.center.z); scale = new Vector3(k, b.size.y, k); break;
                            default: pos = new Vector3(b.center.x, b.min.y, b.center.z); scale = Vector3.one * k; break;
                        }
                        Quaternion rot = Quaternion.Euler(0f, Rand(rng, 0f, 360f), 0f);
                        // Decor that belonged to this primitive: hide it, and maybe face the piece toward one of them.
                        foreach (MeshRenderer near in all)
                        {
                            if (near == null || near == target || System.Array.IndexOf(s.HideNear, near.name) < 0) continue;
                            Vector3 d = near.bounds.center - b.center;
                            if (new Vector2(d.x, d.z).magnitude > s.HideRadius + b.extents.x || Mathf.Abs(d.y) > b.size.y + 1.5f) continue;
                            if (s.FaceToward != null && near.name == s.FaceToward && new Vector2(d.x, d.z).sqrMagnitude > 0.01f)
                                rot = Quaternion.LookRotation(-new Vector3(d.x, 0f, d.z).normalized);
                            near.enabled = false;
                        }
                        var go = PutGo(g, piece, pos, 0f, 1f, true);
                        go.transform.rotation = rot;
                        go.transform.localScale = scale;
                        if (s.PinkWhen != null && target.sharedMaterial != null && target.sharedMaterial.name.Contains(s.PinkWhen))
                        {
                            var mr = go.GetComponent<MeshRenderer>();
                            var mats = mr.sharedMaterials;
                            for (int m = 0; m < mats.Length; m++) if (mats[m] != null && mats[m].name == "Env_CapCyan") mats[m] = EnvironmentKit.For("ENV_Cap_Pink", false);
                            mr.sharedMaterials = mats;
                        }
                        target.enabled = false;   // the collider (if any) stays
                        skinned++; n++;
                    }
                    Debug.Log($"[Bloom Beyond] {sceneName}: skinned {skinned} × {s.Target} with {piece.Name}");
                }
            }

            // ---- Rims and cover ----
            var rims = G("Rims");
            var cover = G("Cover");
            int slot = 0;
            for (int pi = 0; pi < plats.Count; pi++)
            {
                Plat p = plats[pi];
                float size = p.Round ? p.Radius : Mathf.Min(p.Half.x, p.Half.y);
                if (size < 1.6f) continue;                                // stepping stones, pads: leave clean
                foreach (var (edge, nrm) in Perimeter(p, 3.4f))
                {
                    Vector3 outside = edge + nrm * 0.9f; outside.y = p.Top;
                    // Skip edges that join another platform or run into a wall (bridges, canyon sides).
                    if (OnAnyPlatform(outside, 0.2f, pi)) continue;
                    bool againstWall = walls.Any(w => Mathf.Abs(w.Top - p.Top) < 30f && w.Contains(outside, 0.6f));
                    if (againstWall) continue;
                    if (kit.ContainsKey("Lip"))
                        n += PutAt(rims, Pick(kit, "Lip", rng), new Vector3(edge.x, p.Top, edge.z) + nrm * 0.15f, Quaternion.LookRotation(-nrm), 1f, true);
                    // Cover: a small piece just inside the edge, if nothing gameplay-related is near.
                    // Sparse on purpose: a piece every ~3 rim slots per CoverEvery step (a few deliberate tufts, not a carpet).
                    if (++slot % (r.CoverEvery * 3) == 0 && kit.ContainsKey("Low"))
                    {
                        Vector3 inside = new Vector3(edge.x, p.Top - 0.05f, edge.z) - nrm * Rand(rng, 0.7f, 1.3f);
                        if (p.Contains(inside, -0.3f) && !NearGameplay(inside, 2.2f))
                            n += PutAt(cover, Pick(kit, "Low", rng), inside, Quaternion.Euler(0f, Rand(rng, 0f, 360f), 0f), Rand(rng, 0.7f, 1f), true);
                    }
                }
            }

            // ---- Scatter: small pieces across big floors, clear of gameplay objects ----
            if (r.Scatter > 0f && kit.ContainsKey("Low"))
                foreach (Plat p in plats)
                {
                    float area = p.Round ? Mathf.PI * p.Radius * p.Radius : p.Half.x * p.Half.y * 4f;
                    if (area < 60f) continue;
                    int count = Mathf.RoundToInt(area / 100f * r.Scatter * 0.25f);   // a light touch: open floors read cleaner
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 local = p.Round ? Quaternion.Euler(0f, Rand(rng, 0f, 360f), 0f) * Vector3.forward * p.Radius * Mathf.Sqrt((float)rng.NextDouble()) * 0.85f
                                                : new Vector3(Rand(rng, -p.Half.x, p.Half.x) * 0.85f, 0f, Rand(rng, -p.Half.y, p.Half.y) * 0.9f);
                        Vector3 pos = p.Center + (p.Round ? local : p.Rot * local);
                        pos.y = p.Top - 0.05f;
                        if (NearGameplay(pos, 2.8f)) continue;
                        n += PutAt(cover, Pick(kit, rng.NextDouble() < 0.7 ? "Low" : "MgS", rng), pos, Quaternion.Euler(0f, Rand(rng, 0f, 360f), 0f), Rand(rng, 0.6f, 0.95f), true);
                    }
                }

            // ---- Wall skins (only faces that look onto a walkable area) ----
            if (walls.Count > 0 && kit.ContainsKey("Wall"))
            {
                var g = G("Wall Skins");
                foreach (Plat w in walls)
                {
                    if (w.Round) continue;
                    float bottom = w.Col.bounds.min.y, height = w.Col.bounds.size.y;
                    for (int side = 0; side < 4; side++)
                    {
                        bool alongX = side < 2;
                        float sign = side % 2 == 0 ? 1f : -1f;
                        float len = alongX ? w.Half.x * 2f : w.Half.y * 2f;
                        if (len < 2.5f) continue;
                        Vector3 nrm = w.Rot * (alongX ? new Vector3(0, 0, sign) : new Vector3(sign, 0, 0));
                        Vector3 face = w.Center + w.Rot * (alongX ? new Vector3(0, 0, sign * w.Half.y) : new Vector3(sign * w.Half.x, 0, 0));
                        // Visible only if there's walkable ground right in front of it.
                        bool seen = false;
                        for (float u = -0.4f; u <= 0.4f && !seen; u += 0.2f)
                        {
                            Vector3 along = w.Rot * (alongX ? Vector3.right : Vector3.forward) * (u * len);
                            Vector3 probe = face + along + nrm * 2.5f;
                            seen = plats.Any(p => p.Contains(probe, 0f) && p.Top > bottom - 1f && p.Top < bottom + height);
                        }
                        if (!seen) continue;
                        // Wall foot: rocks and clusters along the base, clear of gameplay objects (visual only).
                        if (kit.ContainsKey("MgS"))
                            for (float u = -len / 2f + 3f; u < len / 2f - 3f; u += Rand(rng, 9f, 14f))
                            {
                                Vector3 along = w.Rot * (alongX ? Vector3.right : Vector3.forward) * u;
                                Vector3 pos = face + along + nrm * Rand(rng, 0.5f, 1.0f);
                                Plat ground = plats.FirstOrDefault(p => p.Contains(pos, 0f) && p.Top > bottom - 1f && p.Top < bottom + height);
                                if (ground.Col == null || NearGameplay(pos, 2.5f)) continue;
                                pos.y = ground.Top - 0.05f;
                                string role = rng.NextDouble() < 0.35 && kit.ContainsKey("MgM") ? "MgM" : "MgS";
                                n += PutAt(g, Pick(kit, role, rng), pos, Quaternion.LookRotation(-nrm) * Quaternion.Euler(0f, Rand(rng, -30f, 30f), 0f), Rand(rng, 0.8f, 1.15f), true);
                            }
                        int k = Mathf.Max(1, Mathf.RoundToInt(len / 7.6f));
                        float sx = len / k / 8.4f * 1.06f;
                        for (int i = 0; i < k; i++)
                        {
                            float u = -len / 2f + (i + 0.5f) * len / k;
                            Vector3 along = w.Rot * (alongX ? Vector3.right : Vector3.forward) * u;
                            Vector3 pos = face + along - nrm * 0.5f;
                            pos.y = bottom - 0.5f;
                            var go = PutGo(g, Pick(kit, "Wall", rng), pos, 0f, 1f, false);
                            if (go == null) continue;
                            go.transform.rotation = Quaternion.LookRotation(-nrm);
                            go.transform.localScale = new Vector3(sx, (height + 0.5f) / 16.5f, 1f);
                            if (r.WallFrom != null)
                            {
                                var mr = go.GetComponent<MeshRenderer>();
                                var mats = mr.sharedMaterials;
                                for (int m = 0; m < mats.Length; m++) if (mats[m] != null && mats[m].name == r.WallFrom) mats[m] = EnvironmentKit.For(r.WallTo, false);
                                mr.sharedMaterials = mats;
                            }
                            n++;
                        }
                    }
                }
            }

            // ---- Beyond the walkable area ----
            Bounds world = new Bounds(plats[0].Center, Vector3.zero);
            foreach (Plat p in plats) world.Encapsulate(p.Col.bounds);
            foreach (Plat w in walls) world.Encapsulate(w.Col.bounds);
            if (r.Beyond != "None")
            {
                var g = G("Beyond");
                float pad = 26f;
                for (float x = world.min.x - pad; x <= world.max.x + pad; x += 10f)
                    for (float z = world.min.z - pad; z <= world.max.z + pad; z += 10f)
                    {
                        var pos = new Vector3(x + Rand(rng, -2.5f, 2.5f), 0f, z + Rand(rng, -2.5f, 2.5f));
                        float d = DistToWalkable(pos);
                        // Only real landmarks, well clear of the walkable ground: no small bits scattered in the water
                        // or hanging in the sky for no reason (they read as clutter, not scenery).
                        string role = d > 15f ? "MgL" : null;
                        if (r.Beyond == "Void" && d < 20f) continue;          // decor islands must never look reachable
                        if (role == null || !kit.ContainsKey(role) || rng.NextDouble() < (r.Beyond == "Void" ? 0.8 : 0.72)) continue;
                        if (NearGameplay(pos, role == "MgL" ? 9f : 5f)) continue;
                        if (r.Beyond == "Water") pos.y = r.WaterY - 0.25f;
                        else
                        {
                            // Float near the height of the closest island, a little below so paths between isles stay open.
                            Plat near = plats.OrderBy(p => p.EdgeDistance(pos)).First();
                            pos.y = near.Top + Rand(rng, -11f, -5f);
                            if (role == "MgS") continue;                  // small bits need ground; skip in the void
                        }
                        var go = PutGo(g, Pick(kit, role, rng), pos, Rand(rng, 0f, 360f), role == "MgL" ? Rand(rng, 1.1f, 1.6f) : Rand(rng, 1f, 1.3f), false);
                        if (go == null) continue;
                        n++;
                        if (r.Beyond == "Void") Bob(go, rng, 0.25f);
                    }
                // (No free-floating Float pieces over the planets: they read as random junk in the air.)
            }

            // ---- Far skyline: an ellipse around the level ----
            if (kit.ContainsKey("Bg"))
            {
                var g = G("Skyline");
                Vector3 c = world.center;
                float rx = world.extents.x + 40f, rz = world.extents.z + 40f;
                int count = Mathf.Clamp(Mathf.RoundToInt(2f * Mathf.PI * Mathf.Sqrt((rx * rx + rz * rz) / 2f) / 16f), 14, 40);
                for (int i = 0; i < count; i++)
                {
                    float a = (i + Rand(rng, -0.3f, 0.3f)) / count * Mathf.PI * 2f;
                    float k = Rand(rng, 1f, 1.5f);
                    var pos = new Vector3(c.x + Mathf.Cos(a) * rx * k, r.SkylineY + Rand(rng, -1f, 1f), c.z + Mathf.Sin(a) * rz * k);
                    // Face the level.
                    Vector3 toCenter = new Vector3(c.x - pos.x, 0f, c.z - pos.z).normalized;
                    var go = PutGo(g, Pick(kit, "Bg", rng), pos, 0f, r.SkylineScale * Rand(rng, 0.8f, 1.25f), false);
                    if (go == null) continue;
                    go.transform.rotation = Quaternion.LookRotation(-toCenter) * Quaternion.Euler(0f, Rand(rng, -20f, 20f), 0f);
                    n++;
                }
            }

            Debug.Log($"[Bloom Beyond] {sceneName}: dressed with the {r.Biome} kit, {n} pieces ({plats.Count} platforms, {walls.Count} walls)");
            return n;
        }

        private static int PutAt(Transform parent, Piece p, Vector3 pos, Quaternion rot, float scale, bool shadows)
        {
            var go = PutGo(parent, p, pos, 0f, scale, shadows);
            if (go == null) return 0;
            go.transform.rotation = rot;
            return 1;
        }

        private static void Bob(GameObject go, System.Random rng, float height)
        {
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            var bob = go.AddComponent<BloomBeyond.World.FloatBob>();
            var so = new SerializedObject(bob);
            so.FindProperty("height").floatValue = height;
            so.FindProperty("speed").floatValue = Rand(rng, 0.3f, 0.6f);
            so.FindProperty("spinDegreesPerSecond").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
