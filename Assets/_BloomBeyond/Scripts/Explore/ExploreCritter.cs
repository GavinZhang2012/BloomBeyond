using System;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// A PLANET CRITTER you fight in 3D with your fists and ki: it wanders, notices you, winds up (it puffs and
    /// glows) and lunges. A bump knocks you back (no hearts lost, the planets stay friendly). Takes a few hits,
    /// pops into coins. Kinds: GLOOP (marsh slime), IMP (ember imp), PUFF (storm puff), SHARDLING (crystal mite).
    /// </summary>
    public class ExploreCritter : MonoBehaviour, IHittable, IStrikeable
    {
        // Chapter 1: Gloop, Imp, Puff, Shardling. Chapter 2 (new values go at the END so saved scenes keep their kinds):
        // Snapper (Coralume reef crab), Frostbeetle (Frostveil), Cogbug (Clockwood wind-up beetle), Thornling (Withered Crown).
        public enum Kind { Gloop, Imp, Puff, Shardling, Snapper, Frostbeetle, Cogbug, Thornling }
        [SerializeField] private Kind kind = Kind.Gloop;
        [SerializeField] private int hp = 3;
        [SerializeField] private float wander = 3f;
        [SerializeField] private float aggroRange = 7f;
        [SerializeField] private int coins = 2;

        public static event Action<Kind> Defeated;
        public Kind Type => kind;

        private Vector3 home, target, velocity;
        private float nextThink, windupUntil, hurtUntil, nextLunge, flash;
        private bool lunging;
        private Transform body;
        private MeshRenderer glow;
        private Color glowColor;
        private float seed;

        public void Setup(Kind k, int health, int coinDrop) { kind = k; hp = health; coins = coinDrop; }

        /// <summary>How far it notices the player (fighting-pit critters see the whole ring).</summary>
        public void SetAggro(float range) => aggroRange = range;

        private void Start()
        {
            home = transform.position;
            target = home;
            seed = UnityEngine.Random.value * 10f;
            var col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.65f;
            col.center = Vector3.up * 0.55f;
            Build();
        }

        private void Build()
        {
            body = RigKit.Joint("Body", transform, Vector3.zero);
            Color main, dark;
            switch (kind)
            {
                case Kind.Imp: main = new Color(0.35f, 0.16f, 0.12f); dark = new Color(0.12f, 0.08f, 0.08f); glowColor = new Color(3f, 1.1f, 0.25f); break;
                case Kind.Puff: main = new Color(0.85f, 0.88f, 0.98f); dark = new Color(0.45f, 0.5f, 0.75f); glowColor = new Color(0.8f, 1.8f, 3f); break;
                case Kind.Shardling: main = new Color(0.35f, 0.28f, 0.6f); dark = new Color(0.15f, 0.1f, 0.25f); glowColor = new Color(1.5f, 0.8f, 3f); break;
                case Kind.Snapper: main = new Color(0.95f, 0.42f, 0.36f); dark = new Color(0.45f, 0.16f, 0.16f); glowColor = new Color(0.5f, 2.4f, 2.2f); break;
                case Kind.Frostbeetle: main = new Color(0.55f, 0.78f, 0.95f); dark = new Color(0.2f, 0.3f, 0.45f); glowColor = new Color(0.9f, 2.0f, 3f); break;
                case Kind.Cogbug: main = new Color(0.85f, 0.64f, 0.3f); dark = new Color(0.4f, 0.24f, 0.14f); glowColor = new Color(3f, 2.0f, 0.6f); break;
                case Kind.Thornling: main = new Color(0.28f, 0.22f, 0.16f); dark = new Color(0.14f, 0.1f, 0.08f); glowColor = new Color(2.4f, 0.8f, 2.2f); break;
                default: main = new Color(0.25f, 0.55f, 0.3f); dark = new Color(0.12f, 0.25f, 0.14f); glowColor = new Color(0.8f, 2.6f, 1.2f); break;
            }
            Material m = RigKit.Lit(main, kind == Kind.Shardling || kind == Kind.Cogbug ? 0.8f : 0.1f, kind == Kind.Gloop || kind == Kind.Frostbeetle ? 0.9f : 0.5f);
            Material d = RigKit.Lit(dark, 0.2f, 0.5f);
            Material eye = RigKit.Lit(new Color(0.02f, 0.02f, 0.03f), 0f, 0.9f);
            Material white = RigKit.Lit(Color.white, 0f, 0.8f);
            switch (kind)
            {
                case Kind.Imp:
                    RigKit.Part("Torso", body, ActKit.S, new Vector3(0f, 0.55f, 0f), new Vector3(0.7f, 0.75f, 0.6f), m, default, 0.015f, glowColor * 0.4f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        RigKit.Part("Horn", body, ActKit.C, new Vector3(0.2f * s, 1.0f, 0f), new Vector3(0.08f, 0.16f, 0.08f), d, new Vector3(0f, 0f, -25f * s));
                        RigKit.Part("Leg", body, ActKit.C, new Vector3(0.18f * s, 0.15f, 0f), new Vector3(0.12f, 0.15f, 0.12f), d);
                        RigKit.Part("Wing", body, ActKit.B, new Vector3(0.4f * s, 0.75f, -0.2f), new Vector3(0.45f, 0.3f, 0.03f), d, new Vector3(0f, 25f * s, 20f * s));
                        RigKit.GlowPart("Eye", body, ActKit.S, new Vector3(0.14f * s, 0.7f, 0.27f), Vector3.one * 0.12f, new Color(3f, 2.5f, 0.5f));
                    }
                    glow = RigKit.GlowPart("Belly Fire", body, ActKit.S, new Vector3(0f, 0.5f, 0.22f), new Vector3(0.35f, 0.4f, 0.2f), glowColor);
                    break;
                case Kind.Puff:
                    RigKit.Part("Cloud", body, ActKit.S, new Vector3(0f, 0.75f, 0f), new Vector3(0.9f, 0.7f, 0.8f), m, default, 0.015f, glowColor * 0.4f);
                    for (int i = 0; i < 4; i++)
                        RigKit.Part("Puff", body, ActKit.S, new Vector3(Mathf.Cos(i * 1.57f) * 0.38f, 0.75f + (i % 2) * 0.12f, Mathf.Sin(i * 1.57f) * 0.32f), Vector3.one * 0.45f, m);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        RigKit.Part("Eye White", body, ActKit.S, new Vector3(0.16f * s, 0.82f, 0.36f), Vector3.one * 0.18f, white);
                        RigKit.Part("Pupil", body, ActKit.S, new Vector3(0.16f * s, 0.82f, 0.43f), Vector3.one * 0.09f, eye);
                    }
                    glow = RigKit.GlowPart("Spark", body, ActKit.S, new Vector3(0f, 0.35f, 0f), Vector3.one * 0.25f, glowColor);
                    break;
                case Kind.Shardling:
                    RigKit.Part("Shell", body, ActKit.B, new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.5f, 0.7f), m, new Vector3(0f, 45f, 0f), 0.015f, glowColor * 0.4f);
                    for (int i = 0; i < 3; i++)
                        RigKit.Part("Crystal", body, ActKit.B, new Vector3(-0.15f + i * 0.15f, 0.85f + (i == 1 ? 0.1f : 0f), -0.05f), new Vector3(0.12f, 0.4f, 0.12f), m, new Vector3(10f, 45f, (i - 1) * 20f));
                    for (int s = -1; s <= 1; s += 2)
                        for (int l = 0; l < 2; l++)
                            RigKit.Part("Leg", body, ActKit.C, new Vector3(0.35f * s, 0.15f, 0.15f - l * 0.3f), new Vector3(0.07f, 0.18f, 0.07f), d, new Vector3(0f, 0f, 40f * s));
                    glow = RigKit.GlowPart("Eye", body, ActKit.S, new Vector3(0f, 0.5f, 0.38f), new Vector3(0.3f, 0.12f, 0.08f), glowColor);
                    break;
                case Kind.Snapper:   // A reef crab: wide shell, two big claws held up, stalk eyes, an anemone glowing on its back.
                    RigKit.Part("Shell", body, ActKit.S, new Vector3(0f, 0.4f, 0f), new Vector3(0.95f, 0.42f, 0.7f), m, default, 0.015f, glowColor * 0.3f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        RigKit.Part("Arm", body, ActKit.C, new Vector3(0.48f * s, 0.5f, 0.25f), new Vector3(0.1f, 0.22f, 0.1f), d, new Vector3(-40f, 0f, -40f * s));
                        RigKit.Part("Claw", body, ActKit.S, new Vector3(0.62f * s, 0.72f, 0.42f), new Vector3(0.34f, 0.26f, 0.22f), m);
                        RigKit.Part("Pincer", body, ActKit.S, new Vector3(0.66f * s, 0.86f, 0.5f), new Vector3(0.16f, 0.1f, 0.14f), d);
                        RigKit.Part("Eye Stalk", body, ActKit.C, new Vector3(0.14f * s, 0.7f, 0.25f), new Vector3(0.05f, 0.12f, 0.05f), d);
                        RigKit.Part("Eye", body, ActKit.S, new Vector3(0.14f * s, 0.84f, 0.27f), Vector3.one * 0.12f, eye);
                        for (int l = 0; l < 3; l++)
                            RigKit.Part("Leg", body, ActKit.C, new Vector3(0.45f * s, 0.18f, 0.18f - l * 0.2f), new Vector3(0.05f, 0.2f, 0.05f), d, new Vector3(0f, 0f, 55f * s));
                    }
                    glow = RigKit.GlowPart("Anemone", body, ActKit.S, new Vector3(0f, 0.66f, -0.12f), new Vector3(0.28f, 0.16f, 0.28f), glowColor);
                    break;
                case Kind.Frostbeetle:   // An ice beetle: a glassy domed back with frost spikes, a glowing cold core.
                    RigKit.Part("Carapace", body, ActKit.S, new Vector3(0f, 0.45f, 0f), new Vector3(0.75f, 0.5f, 0.9f), m, default, 0.015f, glowColor * 0.35f);
                    RigKit.Part("Head", body, ActKit.S, new Vector3(0f, 0.38f, 0.45f), new Vector3(0.42f, 0.32f, 0.3f), d);
                    for (int i = 0; i < 3; i++)
                        RigKit.Part("Frost Spike", body, ActKit.B, new Vector3(-0.2f + i * 0.2f, 0.78f, -0.1f + (i == 1 ? 0.1f : 0f)), new Vector3(0.1f, 0.32f, 0.1f), m, new Vector3(-15f, 45f, (i - 1) * 25f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        RigKit.Part("Eye", body, ActKit.S, new Vector3(0.12f * s, 0.44f, 0.6f), Vector3.one * 0.1f, eye);
                        RigKit.Part("Antenna", body, ActKit.C, new Vector3(0.1f * s, 0.6f, 0.62f), new Vector3(0.03f, 0.16f, 0.03f), d, new Vector3(40f, 0f, -20f * s));
                        for (int l = 0; l < 3; l++)
                            RigKit.Part("Leg", body, ActKit.C, new Vector3(0.36f * s, 0.15f, 0.3f - l * 0.3f), new Vector3(0.05f, 0.18f, 0.05f), d, new Vector3(0f, 0f, 45f * s));
                    }
                    glow = RigKit.GlowPart("Cold Core", body, ActKit.S, new Vector3(0f, 0.5f, -0.38f), Vector3.one * 0.24f, glowColor);
                    break;
                case Kind.Cogbug:   // A wind-up clockwork beetle: brass dome, a key turning on its back, a ticking amber eye.
                    RigKit.Part("Dome", body, ActKit.S, new Vector3(0f, 0.42f, 0f), new Vector3(0.8f, 0.5f, 0.85f), m, default, 0.015f, glowColor * 0.25f);
                    RigKit.Part("Rim", body, ActKit.C, new Vector3(0f, 0.32f, 0f), new Vector3(0.86f, 0.04f, 0.86f), d);
                    RigKit.Part("Key Shaft", body, ActKit.C, new Vector3(0f, 0.8f, -0.1f), new Vector3(0.05f, 0.14f, 0.05f), d);
                    RigKit.Part("Key Bow", body, ActKit.S, new Vector3(0f, 0.98f, -0.1f), new Vector3(0.36f, 0.2f, 0.05f), m);
                    for (int s = -1; s <= 1; s += 2)
                        for (int l = 0; l < 3; l++)
                            RigKit.Part("Leg", body, ActKit.C, new Vector3(0.38f * s, 0.15f, 0.25f - l * 0.25f), new Vector3(0.05f, 0.18f, 0.05f), d, new Vector3(0f, 0f, 50f * s));
                    glow = RigKit.GlowPart("Clock Eye", body, ActKit.C, new Vector3(0f, 0.45f, 0.4f), new Vector3(0.3f, 0.03f, 0.3f), glowColor);
                    glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;
                case Kind.Thornling:   // A walking briar sprout: a bark bulb, a crown of thorns, one pink blossom eye.
                    RigKit.Part("Bulb", body, ActKit.S, new Vector3(0f, 0.5f, 0f), new Vector3(0.7f, 0.8f, 0.7f), m, default, 0.015f, glowColor * 0.2f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i / 5f * Mathf.PI * 2f;
                        RigKit.Part("Thorn", body, ActKit.B, new Vector3(Mathf.Cos(a) * 0.25f, 0.95f, Mathf.Sin(a) * 0.25f), new Vector3(0.07f, 0.3f, 0.07f), d,
                                    new Vector3(Mathf.Sin(a) * 30f, 45f, -Mathf.Cos(a) * 30f));
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        RigKit.Part("Root Foot", body, ActKit.C, new Vector3(0.2f * s, 0.1f, 0.05f), new Vector3(0.1f, 0.14f, 0.1f), d, new Vector3(0f, 0f, 30f * s));
                        RigKit.Part("Leaf", body, ActKit.S, new Vector3(0.38f * s, 0.6f, 0f), new Vector3(0.3f, 0.05f, 0.16f), d, new Vector3(0f, 0f, -20f * s));
                    }
                    glow = RigKit.GlowPart("Blossom Eye", body, ActKit.S, new Vector3(0f, 0.62f, 0.33f), Vector3.one * 0.22f, glowColor);
                    break;
                default:
                    RigKit.Part("Gel", body, ActKit.S, new Vector3(0f, 0.4f, 0f), new Vector3(0.95f, 0.75f, 0.85f), m, default, 0.015f, glowColor * 0.4f);
                    RigKit.Part("Moss Cap", body, ActKit.S, new Vector3(0f, 0.72f, -0.05f), new Vector3(0.7f, 0.22f, 0.6f), d);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        RigKit.Part("Eye White", body, ActKit.S, new Vector3(0.18f * s, 0.52f, 0.35f), new Vector3(0.2f, 0.24f, 0.1f), white);
                        RigKit.Part("Pupil", body, ActKit.S, new Vector3(0.18f * s, 0.5f, 0.4f), new Vector3(0.1f, 0.14f, 0.05f), eye);
                    }
                    glow = RigKit.GlowPart("Core", body, ActKit.S, new Vector3(0f, 0.38f, -0.05f), Vector3.one * 0.3f, glowColor);
                    break;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || body == null) return;
            float time = Time.time + seed;
            ExplorePlayer p = ActKit.Player;
            Vector3 toP = p != null ? p.transform.position - transform.position : Vector3.one * 999f;
            toP.y = 0f;
            float dist = toP.magnitude;
            bool locked = GameFlow.Instance != null && GameFlow.Instance.InputLocked;

            if (Time.time < hurtUntil) { /* knocked back: just slide */ }
            else if (lunging)
            {
                bool above = p != null && p.transform.position.y > transform.position.y + 0.45f;   // Coming down on it = a stomp, not a bump.
                if (dist < 0.95f && p != null && !locked && !above) { p.Knock(transform.position, 9f); lunging = false; velocity *= -0.3f; nextLunge = Time.time + 1.6f; }
                if (velocity.sqrMagnitude < 1f) lunging = false;
            }
            else if (windupUntil > 0f)
            {
                velocity = Vector3.zero;
                if (Time.time >= windupUntil)
                {
                    windupUntil = 0f;
                    lunging = true;
                    velocity = toP.normalized * (kind == Kind.Imp ? 11f : 9f);
                    Sfx.Play(SfxType.Jump, 0.25f, 1.4f);
                }
            }
            else if (dist < aggroRange && !locked && Time.time >= nextLunge && (home - transform.position).magnitude < wander + 6f)
            {
                if (dist < 3.2f) { windupUntil = Time.time + 0.55f; nextLunge = Time.time + 2.2f; }
                else velocity = Vector3.MoveTowards(velocity, toP.normalized * 2.6f, 12f * dt);
            }
            else
            {
                if (Time.time >= nextThink)
                {
                    nextThink = Time.time + UnityEngine.Random.Range(1.5f, 3.5f);
                    Vector2 r = UnityEngine.Random.insideUnitCircle * wander;
                    target = home + new Vector3(r.x, 0f, r.y);
                }
                Vector3 d = target - transform.position; d.y = 0f;
                velocity = Vector3.MoveTowards(velocity, d.magnitude > 0.2f ? d.normalized * 1.3f : Vector3.zero, 6f * dt);
            }
            if (lunging || Time.time < hurtUntil) velocity = Vector3.MoveTowards(velocity, Vector3.zero, 14f * dt);

            // Move, staying on solid ground (never off a ledge or into lava).
            Vector3 next = transform.position + velocity * dt;
            if (Ground(next, out float y)) { next.y = y; transform.position = next; }
            else velocity = -velocity * 0.3f;

            Vector3 face = windupUntil > 0f || lunging ? toP : velocity;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), 540f * dt);

            // Animate: bob / hop, windup puff, hurt flash.
            float hop = kind == Kind.Puff ? 0.5f + Mathf.Sin(time * 3f) * 0.15f : Mathf.Abs(Mathf.Sin(time * (velocity.magnitude > 0.5f ? 9f : 3f))) * (velocity.magnitude > 0.5f ? 0.22f : 0.05f);
            body.localPosition = Vector3.up * hop;
            float puff = windupUntil > 0f ? 1f + Mathf.Sin(time * 40f) * 0.08f + 0.2f : 1f;
            body.localScale = new Vector3(puff, windupUntil > 0f ? 0.85f : 1f, puff);
            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            if (glow != null) FxKit.Tint(glow, glowColor * (windupUntil > 0f ? 2f : 1f) + new Color(3f, 3f, 3f) * flash);
        }

        private bool Ground(Vector3 p, out float y)
        {
            y = p.y;
            var hits = Physics.RaycastAll(p + Vector3.up * 1.2f, Vector3.down, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float best = float.NegativeInfinity;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.GetComponentInParent<Hazard>() != null) return false;
                if (h.collider.isTrigger || h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<ExplorePlayer>() != null) continue;
                if (h.point.y > best) best = h.point.y;
            }
            if (float.IsNegativeInfinity(best) || Mathf.Abs(best - p.y) > 0.6f) return false;
            y = best;
            return true;
        }

        public void Hit(Vector3 from) => Strike(from, 1);

        private float carry = 0.5f;   // The player deals 20% less damage (Health.PlayerDamageScale); fractions carry over.

        public void Strike(Vector3 from, int damage)
        {
            if (hp <= 0) return;
            float raw = Mathf.Max(1, damage) * BloomBeyond.Combat.Health.PlayerDamageScale + carry;
            int dealt = Mathf.FloorToInt(raw);
            carry = raw - dealt;
            hp -= dealt;
            flash = 1f;
            Vector3 away = transform.position - from; away.y = 0f;
            velocity = (away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward) * (6f + damage * 2f);
            hurtUntil = Time.time + 0.3f;
            windupUntil = 0f;
            lunging = false;
            Sfx.Play(SfxType.Hit, 0.4f, 1.2f);
            if (hp > 0) return;
            Fx3D.Burst(transform.position + Vector3.up * 0.5f, glowColor, 1.6f, 0.3f);
            Fx3D.Ring(transform.position + Vector3.up * 0.1f, glowColor, 1.5f, 0.3f);
            Sfx.Play(SfxType.Break, 0.4f, 1.3f);
            Defeated?.Invoke(kind);
            ActKit.Pay(coins, kind + " popped!");
            Destroy(gameObject);
        }
    }
}
