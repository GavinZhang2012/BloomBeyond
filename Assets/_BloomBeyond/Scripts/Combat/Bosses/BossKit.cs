using System.Collections;
using UnityEngine;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// Shared building blocks for boss attacks, made at runtime (no prefabs, so every boss can use them):
    ///   Zone: a TELEGRAPHED strike area. A pulsing outline shows exactly where it will hit, then it
    ///         bursts (lightning column, magma geyser, tongue lash, crystal cage...) and hurts for a moment.
    ///   Wave: a glowing ground wave that rolls to the arena edge (jump it if low, dash through if tall).
    ///   Lob:  the launch velocity that lands a shot on a target after t seconds.
    /// Every danger gets a warning first, so the new moves stay readable and fair.
    /// </summary>
    public static class BossKit
    {
        public static int EnemyLayer
        {
            get
            {
                int l = LayerMask.NameToLayer("Enemy");
                return l < 0 ? 0 : l;
            }
        }

        /// <summary>A strike area: warns for 'warn' seconds, then hurts for 'active' seconds.</summary>
        /// <param name="follow">Optional: the zone sticks to this transform (a tongue that comes out of a mouth).</param>
        public static BossZone Zone(Vector2 center, Vector2 size, float warn, float active, Color hdr, int damage = 1,
                                    float knockback = 9f, Transform follow = null, ZoneLook look = ZoneLook.Column)
        {
            if (ImpactFx.CoreMaterial == null) return null;
            var go = new GameObject("Boss Zone (" + look + ")");
            go.layer = EnemyLayer;
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            box.enabled = false;
            var hit = go.AddComponent<Hitbox>();
            hit.Team = Team.Enemy;
            hit.Damage = damage;
            hit.Knockback = knockback;
            var z = go.AddComponent<BossZone>();
            z.Setup(size, warn, active, hdr, follow, look);
            return z;
        }

        /// <summary>A ground wave that rolls along the floor (y = floor height) until |x| > limit.</summary>
        public static BossWave Wave(float x, float floorY, float dir, float speed, float limit, float height, Color hdr)
        {
            if (ImpactFx.CoreMaterial == null) return null;
            var go = new GameObject("Boss Wave");
            go.layer = EnemyLayer;
            go.transform.position = new Vector3(x, floorY, 0f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.7f, height);
            box.offset = new Vector2(0f, height * 0.5f);
            var hit = go.AddComponent<Hitbox>();
            hit.Team = Team.Enemy;
            hit.Knockback = 9f;
            var w = go.AddComponent<BossWave>();
            w.Setup(dir, speed, limit, height, hdr);
            hit.Activate();
            return w;
        }

        /// <summary>Velocity that carries a shot from 'from' to 'to' in 't' seconds under gravity g.</summary>
        public static Vector2 Lob(Vector2 from, Vector2 to, float g, float t)
        {
            t = Mathf.Max(0.1f, t);
            return new Vector2((to.x - from.x) / t, (to.y - from.y + 0.5f * g * t * t) / t);
        }

        public static Projectile Shot(Projectile prefab, Vector2 from, Vector2 velocity, Transform owner)
        {
            if (prefab == null) return null;
            Projectile p = Object.Instantiate(prefab, from, Quaternion.identity);
            p.gameObject.SetActive(true);
            p.Launch(velocity, Team.Enemy, owner);
            return p;
        }

        /// <summary>Waits while a boss is frozen by hit-stop (so a move doesn't skip ahead).</summary>
        public static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }
    }

    public enum ZoneLook { Column, Beam, Burst }

    /// <summary>The telegraph + strike made by BossKit.Zone.</summary>
    public class BossZone : MonoBehaviour
    {
        private Vector2 size;
        private float warn, active, age;
        private Color color;
        private Transform follow;
        private Vector3 followOffset;
        private ZoneLook look;
        private BoxCollider2D box;
        private Hitbox hit;
        private MeshRenderer outline, fill, core;
        private bool striking;

        public bool Striking => striking;

        public void Setup(Vector2 s, float warnSeconds, float activeSeconds, Color hdr, Transform followThis, ZoneLook l)
        {
            size = s; warn = warnSeconds; active = activeSeconds; color = hdr; follow = followThis; look = l;
            box = GetComponent<BoxCollider2D>();
            hit = GetComponent<Hitbox>();
            if (follow != null) followOffset = transform.position - follow.position;
            Vector3 z = new Vector3(size.x, size.y, 0.4f);
            // Outline: four thin bars around the area.
            outline = RigKit.GlowPart("Warn Fill", transform, PrimitiveType.Cube, Vector3.zero, new Vector3(size.x, size.y, 0.05f), hdr * 0.12f);
            for (int i = 0; i < 4; i++)
            {
                bool h = i < 2;
                Vector3 p = h ? new Vector3(0f, (i == 0 ? 0.5f : -0.5f) * size.y, 0f) : new Vector3((i == 2 ? 0.5f : -0.5f) * size.x, 0f, 0f);
                Vector3 sc = h ? new Vector3(size.x, 0.06f, 0.06f) : new Vector3(0.06f, size.y, 0.06f);
                RigKit.GlowPart("Warn Edge", outline.transform.parent, PrimitiveType.Cube, p, sc, hdr * 0.8f);
            }
            fill = RigKit.GlowPart("Strike", transform, look == ZoneLook.Burst ? PrimitiveType.Sphere : PrimitiveType.Cube, Vector3.zero, z, hdr);
            core = RigKit.GlowPart("Strike Core", transform, look == ZoneLook.Burst ? PrimitiveType.Sphere : PrimitiveType.Cube, Vector3.zero,
                                   look == ZoneLook.Beam ? new Vector3(size.x, size.y * 0.35f, 0.3f) : look == ZoneLook.Column ? new Vector3(size.x * 0.35f, size.y, 0.3f) : z * 0.5f,
                                   new Color(3f, 3f, 3f));
            fill.gameObject.SetActive(false);
            core.gameObject.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (follow != null) transform.position = follow.position + followOffset;
            if (!striking)
            {
                // Pulse faster as the strike gets closer.
                float k = Mathf.Clamp01(age / Mathf.Max(0.01f, warn));
                float pulse = 0.5f + 0.5f * Mathf.Sin(age * Mathf.Lerp(10f, 40f, k));
                foreach (Transform c in transform)
                {
                    var r = c.GetComponent<MeshRenderer>();
                    if (r == null || c.name.StartsWith("Strike")) continue;
                    FxKit.Tint(r, color * (c.name == "Warn Fill" ? 0.08f + 0.14f * k : 0.4f + 0.8f * pulse * k));
                }
                if (age >= warn) Strike();
                return;
            }
            float a = (age - warn) / Mathf.Max(0.01f, active);
            if (a >= 1f) { Destroy(gameObject); return; }
            // A sharp flash that thins out and decays fast (squared), instead of a solid HDR slab that blooms to a white
            // rectangle for the whole active window and hides the boss and the player behind it.
            float fade = 1f - a;
            float flash = fade * fade;
            float wob = 1f + Mathf.Sin(age * 50f) * 0.06f;
            float thin = Mathf.Lerp(0.7f, 1f, flash);   // (Stays close to the real hit area, so a hit never looks unfair.)
            fill.transform.localScale = look == ZoneLook.Column ? new Vector3(size.x * wob * thin, size.y, 0.2f)
                                      : look == ZoneLook.Beam ? new Vector3(size.x, size.y * wob * thin, 0.2f)
                                      : new Vector3(size.x, size.y, 0.4f) * Mathf.Lerp(0.6f, 1.1f, FxKit.EaseOut(Mathf.Min(1f, a * 3f)));
            FxKit.Tint(fill, color * (0.15f + 0.75f * flash));
            FxKit.Tint(core, new Color(1.8f, 1.8f, 1.8f) * flash);
        }

        private void Strike()
        {
            striking = true;
            foreach (Transform c in transform) if (!c.name.StartsWith("Strike")) c.gameObject.SetActive(false);
            fill.gameObject.SetActive(true);
            core.gameObject.SetActive(true);
            if (hit.Damage <= 0) { Destroy(gameObject); return; }   // A path marker only (a dash's line): it never hurts.
            box.enabled = true;
            hit.Activate();
            ArenaCamera.Shake(0.18f, 0.15f);
            Sfx.Play(look == ZoneLook.Beam ? SfxType.Dash : SfxType.Break, 0.4f, look == ZoneLook.Column ? 1.3f : 0.9f);
        }
    }

    /// <summary>The rolling ground wave made by BossKit.Wave.</summary>
    public class BossWave : MonoBehaviour
    {
        private float dir, speed, limit, height, born;
        private Color color;
        private MeshRenderer body, crest;

        public void Setup(float d, float s, float lim, float h, Color hdr)
        {
            dir = Mathf.Sign(d); speed = s; limit = lim; height = h; color = hdr; born = Time.time;
            body = RigKit.GlowPart("Wave", transform, PrimitiveType.Capsule, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.6f, h * 0.5f, 0.6f), hdr);
            crest = RigKit.GlowPart("Crest", transform, PrimitiveType.Sphere, new Vector3(0f, h, 0f), Vector3.one * 0.5f, new Color(3f, 3f, 3f));
        }

        private void Update()
        {
            transform.position += Vector3.right * (dir * speed * Time.deltaTime);
            float grow = Mathf.Clamp01((Time.time - born) / 0.15f);
            float p = 1f + Mathf.Sin(Time.time * 18f) * 0.1f;
            body.transform.localScale = new Vector3(0.6f * p, height * 0.5f * grow, 0.6f * p);
            body.transform.localPosition = new Vector3(0f, height * 0.5f * grow, 0f);
            crest.transform.localPosition = new Vector3(0f, height * grow, 0f);
            FxKit.Tint(body, color * (0.9f + 0.2f * Mathf.Sin(Time.time * 25f)));
            if (Mathf.Abs(transform.position.x) > limit) Destroy(gameObject);
        }
    }
}
