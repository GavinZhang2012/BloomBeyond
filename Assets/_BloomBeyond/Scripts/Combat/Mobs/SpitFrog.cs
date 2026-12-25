using System.Collections;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Mobs
{
    /// <summary>
    /// SPIT-FROG (Glimmermarsh). Sits in place, hops a little, and every few seconds puffs up its throat
    /// (the warning) and spits ONE slow glowing bubble in an arc at the player.
    /// It's there to teach Z Reflect: hit the bubble back and the frog gets dizzy.
    /// </summary>
    public class SpitFrog : Mob
    {
        [Header("Spit-Frog")]
        [SerializeField] private Projectile bubblePrefab;
        [SerializeField] private Transform mouth;
        [SerializeField] private float spitRange = 11f;
        [SerializeField] private float spitInterval = 2.6f;
        [SerializeField] private float warnTime = 0.6f;
        [SerializeField] private float bubbleFlightTime = 1.7f;
        [SerializeField] private float idleHopEvery = 1.4f;

        private float nextSpit, nextHop;
        private bool spitting;
        private float swell;
        [Tooltip("Swap the placeholder for the code-built creature (glowing throat sac that swells before a spit).")]
        [SerializeField] private bool creatureRig = true;
        private bool rigged;

        /// <summary>0..1 while puffing up before a shot (read by the rigs).</summary>
        public float Swell => swell;

        protected override void Awake()
        {
            base.Awake();
            if (!creatureRig) return;
            // A "slinger" (a person with a launcher on the Spit-Frog brain) gets a person rig, an actual frog the frog rig.
            if (Rigs.FolkAuto.ForSlinger(this, visual) != null) return;
            if (Rigs.FrogRig.Build(visual, () => swell) != null)
            {
                rigged = true;
                GetComponent<HitFlash>()?.Refresh();
            }
        }

        protected override void Start()
        {
            base.Start();
            nextSpit = Time.time + 1.2f + Random.value;
            nextHop = Time.time + Random.value * idleHopEvery;
        }

        protected override void Think()
        {
            if (spitting) return;
            FacePlayer();

            if (Time.time >= nextSpit && DistanceToPlayer <= spitRange && Grounded)
            {
                StartCoroutine(Spit());
                return;
            }
            if (Time.time >= nextHop && Grounded)
            {
                nextHop = Time.time + idleHopEvery + Random.value * 0.6f;
                Jump(0f, 5f);   // A little hop in place.
            }
        }

        private IEnumerator Spit()
        {
            spitting = true;
            for (float t = 0f; t < warnTime; t += Time.deltaTime)
            {
                if (Stunned || Health.IsDead) { swell = 0f; spitting = false; yield break; }
                swell = t / warnTime;   // Throat puffs up: the telegraph.
                yield return null;
            }
            swell = 0f;
            Fire();
            squash = new Vector2(0.85f, 1.2f);
            nextSpit = Time.time + spitInterval;
            yield return new WaitForSeconds(0.3f);
            spitting = false;
        }

        private void Fire()
        {
            if (bubblePrefab == null || player == null) return;
            Vector2 from = mouth != null ? (Vector2)mouth.position : (Vector2)transform.position + Vector2.up * 0.6f;
            Vector2 to = (Vector2)player.position + Vector2.up * 0.8f;
            float g = bubblePrefab.Gravity;
            float vx = (to.x - from.x) / bubbleFlightTime;
            float vy = (to.y - from.y + 0.5f * g * bubbleFlightTime * bubbleFlightTime) / bubbleFlightTime;

            Projectile bubble = Instantiate(bubblePrefab, from, Quaternion.identity);
            bubble.gameObject.SetActive(true);
            bubble.Launch(new Vector2(vx, vy), Team.Enemy, transform);
            Sfx.Play(SfxType.Spit, 0.45f);
        }

        protected override void OnStunned()
        {
            StopAllCoroutines();
            spitting = false;
            swell = 0f;
            nextSpit = Time.time + 2.5f;
        }

        // With the creature rig the throat sac carries the telegraph, so the whole body only puffs a little.
        protected override Vector2 ExtraSquash() => rigged ? new Vector2(1f + swell * 0.1f, 1f + swell * 0.05f)
                                                           : new Vector2(1f + swell * 0.35f, 1f + swell * 0.1f);
    }
}
