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
    public class RuneStone : MonoBehaviour, IHittable, IInteractable
    {
        [SerializeField] private string glyph = "Sun";
        [SerializeField] private Color color = new Color(3f, 2.2f, 0.6f);
        public RunePuzzle Puzzle { get; set; }
        private MeshRenderer rune;
        private bool lit;
        private float cooldown;

        public void Setup(string g, Color c) { glyph = g; color = c; }

        private void Start()
        {
            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.9f, 1.8f, 0.6f);
            col.center = Vector3.up * 0.9f;
            bool modeled = transform.Find("Model") != null;   // the carved monolith from Kit_Props
            if (!modeled)
            {
                Material stone = RigKit.Lit(new Color(0.32f, 0.3f, 0.34f), 0.1f, 0.35f);
                RigKit.Part("Stone", transform, ActKit.B, new Vector3(0f, 0.85f, 0f), new Vector3(0.8f, 1.7f, 0.5f), stone, new Vector3(0f, 0f, 3f));
                RigKit.Part("Cap", transform, ActKit.B, new Vector3(0f, 1.75f, 0f), new Vector3(0.95f, 0.15f, 0.6f), stone);
            }
            rune = RigKit.GlowPart("Rune: " + glyph, transform, glyph == "Moon" ? ActKit.Y : glyph == "Star" ? ActKit.B : ActKit.S, new Vector3(0f, 1.05f, modeled ? 0.28f : 0.26f), new Vector3(0.36f, glyph == "Moon" ? 0.04f : 0.36f, 0.04f), color * 0.2f, glyph == "Moon" ? new Vector3(90f, 0f, 0f) : glyph == "Star" ? new Vector3(0f, 0f, 45f) : default);
        }

        public string GetPrompt(PlayerInteractor player) => lit ? null : $"[E] Touch the {glyph} rune";
        public void Interact(PlayerInteractor player) => Hit(player.transform.position);

        public void Hit(Vector3 from)
        {
            if (lit || Time.time < cooldown || Puzzle == null) return;
            cooldown = Time.time + 0.3f;
            Puzzle.Pressed(this);
        }

        public void Light(bool on)
        {
            lit = on;
            if (rune != null) FxKit.Tint(rune, on ? color : color * 0.2f);
            if (on) Fx3D.Burst(transform.position + new Vector3(0f, 1.05f, 0.3f), color, 0.8f, 0.25f);
        }
    }
}
