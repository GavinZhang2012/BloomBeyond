using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Combat.Bosses;

namespace BloomBeyond.Combat.Mobs
{
    /// <summary>
    /// A SPORE BOMB (chapter 2): a little bulb that scurries straight at you, then stops, swells and flashes
    /// (the warning) and BURSTS: a ring of thorny spores around it. It's gone after that.
    ///   - Get out of the ring before it pops (or flash-step through it).
    ///   - Pop it early with a shot (K) from far away: if it dies before it bursts, it just fizzles.
    /// </summary>
    public class Burster : Mob
    {
        [Header("Burster")]
        [SerializeField] private float runSpeed = 4.6f;
        [SerializeField] private float triggerRange = 2.2f;
        [SerializeField] private float fuseTime = 0.85f;
        [SerializeField] private float blastRadius = 2.6f;
        [SerializeField] private Color blastColor = new Color(2.2f, 2.6f, 0.6f);
        [Tooltip("Glows brighter and brighter while the fuse burns.")]
        [SerializeField] private Transform tell;

        private bool lit, burst;
        private float fuseStart;

        protected override void Awake()
        {
            base.Awake();
            SetTell(0f);
        }

        private void OnEnable()
        {
            lit = false;
            burst = false;
            SetTell(0f);
        }

        protected override void Think()
        {
            if (burst) return;
            FacePlayer();
            if (!lit && Grounded && Mathf.Abs(player.position.x - transform.position.x) <= triggerRange && Mathf.Abs(player.position.y - transform.position.y) < 2.2f)
            {
                lit = true;
                fuseStart = Time.time;
                Sfx.Play(SfxType.Rumble, 0.4f, 1.6f);
            }
            if (lit)
            {
                float k = (Time.time - fuseStart) / fuseTime;
                SetTell(k);
                if (k >= 1f) StartCoroutine(Burst());
            }
        }

        private IEnumerator Burst()
        {
            burst = true;
            SetTell(0f);
            Vector2 c = (Vector2)transform.position + Vector2.up * 0.6f;
            // The ring of spores: a short warning (it already flashed), then the hit.
            BossKit.Zone(c, new Vector2(blastRadius * 2f, blastRadius * 1.3f), 0.05f, 0.25f, blastColor, 1, 10f, null, ZoneLook.Burst);
            ArenaCamera.Shake(0.25f, 0.2f);
            Sfx.Play(SfxType.Break, 0.55f, 1.3f);
            yield return null;
            Health.ForceDamage(Health.Current, Team.Player);   // Gone (counts as beaten for the wave).
        }

        protected override float DesiredGroundSpeed()
        {
            if (Health.IsDead || Stunned || lit || player == null || HoldAll) return 0f;
            float dx = player.position.x - transform.position.x;
            return Mathf.Abs(dx) < 0.3f ? 0f : Mathf.Sign(dx) * runSpeed;
        }

        protected override void OnStunned()
        {
            // Stunning it snuffs the fuse; it starts again once it wakes.
            lit = false;
            SetTell(0f);
        }

        private void SetTell(float k)
        {
            if (tell == null) return;
            tell.gameObject.SetActive(k > 0.01f);
            float flash = k > 0.5f && Mathf.Sin(Time.time * 40f) > 0f ? 1.25f : 1f;
            tell.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.2f, Mathf.Clamp01(k)) * flash;
        }

        protected override Vector2 ExtraSquash()
        {
            if (!lit || burst) return new Vector2(1f + Mathf.Sin(Time.time * 18f) * 0.05f, 1f - Mathf.Sin(Time.time * 18f) * 0.05f);
            float k = Mathf.Clamp01((Time.time - fuseStart) / fuseTime);
            return new Vector2(1f + k * 0.4f, 1f + k * 0.25f);
        }
    }
}
