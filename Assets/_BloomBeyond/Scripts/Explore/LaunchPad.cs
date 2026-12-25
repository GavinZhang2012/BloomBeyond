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
    /// <summary>A bounce pad: step on it and you're launched high (to a floating island, a hidden ledge).</summary>
    public class LaunchPad : MonoBehaviour
    {
        [SerializeField] private float upSpeed = 18f;
        [SerializeField] private Vector3 push;
        [SerializeField] private Color color = new Color(0.8f, 2.6f, 1.6f);
        private MeshRenderer ring;
        private float cooldown, bounce;

        public void Setup(float up, Vector3 sideways, Color c) { upSpeed = up; push = sideways; color = c; }

        private void Start()
        {
            Material metal = RigKit.Lit(new Color(0.3f, 0.32f, 0.38f), 0.8f, 0.7f);
            RigKit.Part("Base", transform, ActKit.Y, new Vector3(0f, 0.08f, 0f), new Vector3(1.6f, 0.08f, 1.6f), metal);
            ring = RigKit.GlowPart("Pad", transform, ActKit.Y, new Vector3(0f, 0.17f, 0f), new Vector3(1.2f, 0.02f, 1.2f), color);
            RigKit.GlowPart("Arrow", transform, ActKit.C, new Vector3(0f, 0.5f, 0f), new Vector3(0.15f, 0.25f, 0.15f), color * 0.6f);
        }

        private void Update()
        {
            bounce = Mathf.MoveTowards(bounce, 0f, Time.deltaTime * 3f);
            if (ring != null) FxKit.Tint(ring, color * (0.7f + 0.3f * Mathf.Sin(Time.time * 4f) + bounce * 2f));
            ExplorePlayer p = ActKit.Player;
            if (p == null || Time.time < cooldown) return;
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 0.6f && new Vector2(d.x, d.z).sqrMagnitude < 0.8f * 0.8f && p.Velocity.y <= 0.5f)
            {
                cooldown = Time.time + 0.5f;
                bounce = 1f;
                p.Launch(upSpeed, push == Vector3.zero ? default : push);
                Sfx.Play(SfxType.Jump, 0.6f, 0.7f);
                Fx3D.Ring(transform.position + Vector3.up * 0.2f, color, 1.2f, 0.3f);
            }
        }
    }
}
