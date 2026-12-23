using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Core;

namespace BloomBeyond.Level
{
    /// <summary>
    /// Land on (or walk into) the cap and get launched high into the air. Also refreshes your
    /// air dash and air combo, so you can bounce straight into an aerial rush.
    /// Works for geysers too: same component, different look.
    /// </summary>
    public class BouncyMushroom : PlayerZone
    {
        [Tooltip("Upward speed it launches the player with (a normal jump is about 13).")]
        [SerializeField] private float launchSpeed = 22f;
        [SerializeField] private Transform cap;
        [SerializeField] private float cooldown = 0.25f;

        private float nextAt;
        private Vector3 capBase = Vector3.one;
        private Vector2 squash = Vector2.one;

        public int Bounces { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (cap != null) capBase = cap.localScale;
        }

        protected override void OnPlayerStay()
        {
            if (Time.time < nextAt || Player.IsDashing) return;
            var rb = Player.GetComponent<Rigidbody2D>();
            if (rb != null && rb.linearVelocity.y > launchSpeed * 0.5f) return;   // Already flying up.
            nextAt = Time.time + cooldown;
            Bounces++;
            Player.Bounce(launchSpeed);
            var combat = Player.GetComponent<PlayerCombat>();
            if (combat != null) combat.ResetAirCombo();
            squash = new Vector2(1.4f, 0.55f);
            Sfx.Play(SfxType.Jump, 0.5f, 0.7f);
        }

        private void Update()
        {
            if (cap == null) return;
            squash = Vector2.Lerp(squash, Vector2.one, 9f * Time.deltaTime);
            float wobble = 1f + Mathf.Sin(Time.time * 3f) * 0.03f;
            cap.localScale = new Vector3(capBase.x * squash.x * wobble, capBase.y * squash.y / wobble, capBase.z * squash.x * wobble);
        }
    }
}
