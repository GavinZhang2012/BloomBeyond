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
    /// <summary>A floating KI TARGET (face it and press E to flick a ki shot at it). Light them all for the prize.</summary>
    public class KiTarget : MonoBehaviour, IHittable
    {
        public TargetRange Range { get; set; }
        public bool Lit { get; private set; }
        private MeshRenderer bull;
        private Vector3 home;
        private float seed;
        private bool mounted;
        [SerializeField] private float sway = 1.5f;

        public void Setup(float swayAmount) => sway = swayAmount;

        /// <summary>Every target in the scene (the 3D hero aims its E ki flick at these).</summary>
        public static readonly List<KiTarget> All = new List<KiTarget>();
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Start()
        {
            home = transform.position;
            seed = UnityEngine.Random.value * 10f;
            var col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.7f;
            // Mounted, not floating: a wooden post down to the ground (or into the water / lava below), so the
            // target reads as training gear someone set up, not a disc hanging in the air for no reason.
            float drop = 0f;
            if (Physics.Raycast(transform.position + Vector3.down * 0.7f, Vector3.down, out RaycastHit hit, 14f, ~0, QueryTriggerInteraction.Ignore))
                drop = transform.position.y - hit.point.y;
            else if (transform.position.y < 12f) drop = transform.position.y + 0.8f;
            if (drop > 0.8f)
            {
                mounted = true;
                Material wood = RigKit.Lit(new Color(0.42f, 0.29f, 0.18f), 0f, 0.3f);
                Material band = RigKit.Lit(new Color(0.22f, 0.22f, 0.25f), 0.7f, 0.5f);
                RigKit.Part("Post", transform, ActKit.Y, new Vector3(0f, -drop / 2f - 0.3f, -0.12f), new Vector3(0.16f, drop / 2f, 0.16f), wood);
                RigKit.Part("Bracket", transform, ActKit.B, new Vector3(0f, -0.45f, -0.08f), new Vector3(0.5f, 0.1f, 0.1f), band);
                RigKit.Part("Post Cap", transform, ActKit.Y, new Vector3(0f, -drop - 0.3f + 0.1f, -0.12f), new Vector3(0.3f, 0.1f, 0.3f), band);
            }
            Material white = RigKit.Lit(new Color(0.95f, 0.95f, 0.98f), 0.3f, 0.7f);
            RigKit.Part("Disc", transform, ActKit.Y, Vector3.zero, new Vector3(1.2f, 0.05f, 1.2f), white, new Vector3(90f, 0f, 0f), 0.012f, RigKit.RimBright * 0.5f);
            bull = RigKit.GlowPart("Bullseye", transform, ActKit.Y, new Vector3(0f, 0f, 0.04f), new Vector3(0.5f, 0.03f, 0.5f), new Color(3f, 0.5f, 0.4f), new Vector3(90f, 0f, 0f));
        }

        private void Update()
        {
            float t = Time.time + seed;
            if (!mounted) transform.position = home + new Vector3(Mathf.Sin(t * 0.9f) * sway, Mathf.Sin(t * 1.7f) * 0.3f, 0f);
            ExplorePlayer p = ActKit.Player;
            if (p != null)
            {
                Vector3 d = p.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
            }
        }

        public void Hit(Vector3 from)
        {
            if (Lit) return;
            Lit = true;
            FxKit.Tint(bull, RigKit.RimBright * 1.5f);
            Fx3D.Burst(transform.position, RigKit.RimBright, 1.2f, 0.25f);
            Sfx.Play(SfxType.Chime, 0.5f, 1.5f);
            Range?.Hit();
        }
    }
}
