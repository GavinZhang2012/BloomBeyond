using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Core
{
    /// <summary>
    /// AI-made (TRELLIS) models for pickups, swapped in at runtime when one exists.
    ///
    ///   1. Generate a model on the TRELLIS demo and download the .glb.
    ///   2. Name it after its key (coin.glb, star_shard.glb, lantern.glb, power_core.glb, firefly_jar.glb,
    ///      lost_music_note.glb, piece_of_star_coal.glb) and drop it in Assets/_BloomBeyond/Art/Trellis/Pickups.
    ///   3. The editor makes Resources/Trellis/&lt;key&gt;.prefab from it automatically (TrellisPickupBuilder):
    ///      sized, centred, shadows off.
    ///
    /// At runtime a pickup calls Dress(): if a prefab exists for its key, the old primitive shapes are hidden and
    /// the model sits in their place (under the same spinning / bobbing transform). No model = nothing changes,
    /// so scenes never need rebuilding and the old look is always the fallback.
    /// </summary>
    public static class TrellisArt
    {
        public const string ResourceFolder = "Trellis";
        private static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        /// <summary>"Piece of star-coal" -> "piece_of_star_coal".</summary>
        public static string Key(string name)
        {
            var sb = new System.Text.StringBuilder();
            bool sep = false;
            foreach (char c in name.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) { if (sep && sb.Length > 0) sb.Append('_'); sb.Append(c); sep = false; }
                else sep = true;
            }
            return sb.ToString();
        }

        public static GameObject Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!cache.TryGetValue(key, out GameObject prefab))
            {
                prefab = Resources.Load<GameObject>(ResourceFolder + "/" + key);
                cache[key] = prefab;   // Misses are cached too: one lookup per key per session.
            }
            return prefab;
        }

        public static bool Has(string key) => Get(key) != null;

        /// <summary>
        /// Puts the model for 'key' under 'host' (at its origin) and hides the renderers that were already there.
        /// Lights and scripts are left alone. Returns the model, or null if there's no model for this key.
        /// </summary>
        public static GameObject Dress(Transform host, string key)
        {
            if (host == null) return null;
            GameObject prefab = Get(key);
            if (prefab == null) return null;
            foreach (Renderer r in host.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            GameObject model = Object.Instantiate(prefab, host, false);
            model.name = "TRELLIS " + key;
            return model;
        }

        /// <summary>The pickup's "Spin" child if it has one (so the model keeps the bob and spin), else the object itself.</summary>
        public static Transform SpinOrSelf(Transform t)
        {
            Transform spin = t.Find("Spin");
            return spin != null ? spin : t;
        }
    }
}
