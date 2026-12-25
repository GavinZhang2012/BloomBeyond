using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Mobs
{
    /// <summary>
    /// MOSS SLIME (Glimmermarsh). Slides back and forth along its lily pad / patch of ground.
    /// When the player comes close it stops, wobbles (the warning) and hops at them.
    /// Touching it hurts.
    /// </summary>
    public class MossSlime : Mob
    {
        [Header("Moss Slime")]
        [Tooltip("How far it slides left/right from where it starts.")]
        [SerializeField] private float patrolRange = 2.5f;
        [SerializeField] private float slideSpeed = 1.6f;
        [SerializeField] private float noticeRange = 4.5f;
        [SerializeField] private float hopSpeedX = 5f;
        [SerializeField] private float hopSpeedY = 8f;
        [SerializeField] private float hopCooldown = 1.3f;
        [SerializeField] private float wobbleTime = 0.35f;

        [Tooltip("Swap the placeholder blob for the code-built slime (glowing nucleus, eyes, orbiting droplets).")]
        [SerializeField] private bool slimeRig = true;

        private float homeX;
        private float nextHop, wobbleUntil;
        private bool aggro;

        protected override void Awake()
        {
            base.Awake();
            if (slimeRig && Rigs.SlimeRig.Build(visual, () => wobbleUntil > 0f || aggro) != null)
                GetComponent<HitFlash>()?.Refresh();
        }

        protected override void Start()
        {
            base.Start();
            homeX = transform.position.x;
            facing = Random.value < 0.5f ? -1 : 1;
        }

        protected override void Think()
        {
            if (!Grounded) return;

            float dx = player.position.x - transform.position.x;
            float dy = player.position.y - transform.position.y;
            bool close = Mathf.Abs(dx) <= noticeRange && Mathf.Abs(dy) < 3f;

            if (close && Time.time >= nextHop)
            {
                if (wobbleUntil <= 0f)
                {
                    FacePlayer();
                    wobbleUntil = Time.time + wobbleTime;   // Telegraph first.
                    aggro = true;
                }
                else if (Time.time >= wobbleUntil)
                {
                    wobbleUntil = 0f;
                    nextHop = Time.time + hopCooldown;
                    FacePlayer();
                    Jump(facing * hopSpeedX, hopSpeedY);
                    Sfx.Play(SfxType.Jump, 0.3f);
                }
                return;
            }
            aggro = close;
            if (!close) wobbleUntil = 0f;   // Player left before the hop: calm down.

            // Patrol: turn around at the ends of its range.
            if (transform.position.x > homeX + patrolRange) facing = -1;
            else if (transform.position.x < homeX - patrolRange) facing = 1;
        }

        protected override float DesiredGroundSpeed()
        {
            if (Health.IsDead || Stunned || wobbleUntil > 0f || aggro) return 0f;
            return facing * slideSpeed;
        }

        protected override void OnHitWall() => facing = -facing;

        protected override void OnStunned() => wobbleUntil = 0f;

        protected override Vector2 ExtraSquash()
        {
            float t = Time.time * (wobbleUntil > 0f ? 30f : 6f);
            float amp = wobbleUntil > 0f ? 0.12f : 0.05f;   // Gentle jiggle, fast shake before a hop.
            float k = Mathf.Sin(t) * amp;
            return new Vector2(1f + k, 1f - k);
        }
    }
}
