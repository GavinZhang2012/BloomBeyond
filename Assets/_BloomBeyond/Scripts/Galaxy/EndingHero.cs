using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Rigs;

namespace BloomBeyond.Galaxy
{
    /// <summary>
    /// The hero in the Ending: the real animated hero body (HeroAvatar: the X Bot toon hero, or the TRELLIS one once
    /// it's rigged) standing on the hill, with a few celebrations EndingSequence cues: a cartwheel and a hop for joy.
    /// The old code-built model under this object stays as the fallback (HeroAvatar hides it when it builds).
    /// </summary>
    public class EndingHero : MonoBehaviour, IHeroBody
    {
        private HeroAvatar avatar;
        private Vector3 home;
        private float hopAt = -10f, hopHeight;
        private const float HopTime = 0.75f;

        private void Start()
        {
            home = transform.localPosition;
            avatar = HeroAvatar.Build(transform, this);
        }

        /// <summary>A cartwheel on the spot.</summary>
        public void Cartwheel() { if (avatar != null) avatar.Cartwheel(); }

        /// <summary>A jump for joy (the avatar plays its jump and landing from the motion).</summary>
        public void Hop(float height = 0.9f)
        {
            hopAt = Time.time;
            hopHeight = height;
        }

        private float HopT => (Time.time - hopAt) / HopTime;
        private bool Hopping => HopT >= 0f && HopT < 1f;

        private void Update()
        {
            float t = Hopping ? HopT : 1f;
            transform.localPosition = home + Vector3.up * (4f * hopHeight * t * (1f - t));
        }

        // ---------------------------------------------------------------- IHeroBody (standing still, apart from hops)

        public Transform BodyRoot => transform;
        public Vector2 BodyVelocity => Hopping ? new Vector2(0f, 4f * hopHeight * (1f - 2f * HopT) / HopTime) : Vector2.zero;
        public bool BodyGrounded => !Hopping;
        public bool BodyDashing => false;
        public bool BodyPowering => false;
        public Health BodyHealth => null;
        public Vector3 BodyBack => -transform.forward;
        public bool BodyPlanar => false;
    }
}
