using UnityEngine;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Recolors the hero's leaf-blade to the color bought at the Bloom Station (Shop "blade-..." items).
    /// The 2D fighter and the 3D explorer call Apply on themselves when they wake up.
    /// </summary>
    public static class BladeSkin
    {
        public const string BladeName = "Leaf Blade";

        public static void Apply(Transform hero)
        {
            if (hero == null) return;
            Shop.Item item = Shop.Get(Shop.EquippedBlade);
            if (item == null || item.Id == Shop.BladeClassic) return;
            foreach (Renderer r in hero.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name != BladeName || r.sharedMaterial == null) continue;
                var m = new Material(r.sharedMaterial) { name = "Blade (" + item.Name + ")" };
                Color c = item.BladeColor;
                if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c); }
                Color baseColor = new Color(Mathf.Clamp01(c.r / 3f), Mathf.Clamp01(c.g / 3f), Mathf.Clamp01(c.b / 3f), 1f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.HasProperty("_EmissionColor") ? baseColor : c);
                if (m.HasProperty("_Color")) m.SetColor("_Color", baseColor);
                r.material = m;
            }
        }
    }
}
