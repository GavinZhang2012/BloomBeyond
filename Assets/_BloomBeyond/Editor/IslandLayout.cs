using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using BloomBeyond.Explore;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Spreads a planet's islands apart after it is built, without touching every coordinate in the builders:
    /// each island is a Region (its old centre and radius, and where it moves). Everything standing on or near an
    /// island (NPCs, doors, huts, coins, chests, quest items, ring-course gates...) moves with it; things between or
    /// far from islands stay. Links between islands (bridges, boardwalks, rafts) are named in 'skip' and rebuilt by
    /// the caller at the new spacing with PlanetKit.Bridge.
    /// </summary>
    internal static class IslandLayout
    {
        internal struct Region
        {
            public Vector3 From; public float Radius; public Vector3 To;
            public Region(Vector3 from, float radius, Vector3 to) { From = from; Radius = radius; To = to; }
            public Vector3 Delta => To - From;
        }

        /// <summary>The move for a world position: the region it belongs to (nearest rim, within 'reach'), else zero.</summary>
        internal static Vector3 DeltaAt(Region[] regions, Vector3 p, float reach = 7f)
        {
            float best = reach; Vector3 d = Vector3.zero;
            foreach (Region r in regions)
            {
                float e = new Vector2(p.x - r.From.x, p.z - r.From.z).magnitude - r.Radius;
                if (e < best) { best = e; d = r.Delta; }
            }
            return d;
        }

        public static void Spread(Transform world, Region[] regions, params string[] skip)
        {
            var moves = new List<(Transform t, Vector3 d)>();
            void Visit(Transform t)
            {
                foreach (string s in skip) if (t.name == s || t.name.StartsWith(s + " ")) return;
                if (IsContainer(t)) { foreach (Transform c in t) Visit(c); return; }
                var r = t.GetComponent<Renderer>();
                if (r != null && (r.bounds.size.x > 60f || r.bounds.size.z > 60f)) return;   // the sea, hazard volumes
                var col = t.GetComponent<Collider>();
                if (col != null && (col.bounds.size.x > 60f || col.bounds.size.z > 60f)) return;
                if (t.GetComponent<ParticleSystem>() != null) return;
                Vector3 d = DeltaAt(regions, t.position);
                if (d != Vector3.zero) moves.Add((t, d));
                // Ring courses keep their gates in world space: move each gate with the island under it.
                var rc = t.GetComponent<RingCourse>();
                if (rc != null)
                {
                    var so = new SerializedObject(rc);
                    var arr = so.FindProperty("rings");
                    for (int i = 0; i < arr.arraySize; i++)
                    {
                        Vector3 p = arr.GetArrayElementAtIndex(i).vector3Value;
                        arr.GetArrayElementAtIndex(i).vector3Value = p + DeltaAt(regions, p, 9f);
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            foreach (Transform c in world) Visit(c);
            foreach (var (t, d) in moves) t.position += d;
            Debug.Log($"[Bloom Beyond] island layout: moved {moves.Count} objects across {regions.Length} islands");
        }

        /// <summary>A grouping object (an expansion, a side quest, a lit-lantern set): at the origin, no components.</summary>
        private static bool IsContainer(Transform t) =>
            t.childCount > 0 && t.localPosition == Vector3.zero && t.GetComponents<Component>().Length == 1;

        /// <summary>The point on an island's rim facing 'toward', pulled 'inset' metres back onto the island.</summary>
        internal static Vector3 RimToward(Vector3 center, float radius, Vector3 toward, float inset = 1f)
        {
            Vector3 dir = toward - center; dir.y = 0f; dir.Normalize();
            return center + dir * (radius - inset);
        }
    }
}
