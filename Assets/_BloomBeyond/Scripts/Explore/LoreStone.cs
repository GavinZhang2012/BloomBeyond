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
    /// <summary>An old carved stone with a story ([E] to read). The lore of each world, a puzzle hint, a secret.</summary>
    public class LoreStone : MonoBehaviour, IInteractable
    {
        [SerializeField] private string title = "Old stone";
        [SerializeField] private string[] lines = new string[0];
        [SerializeField] private Color color = new Color(1f, 0.85f, 0.5f);
        private MeshRenderer glyph;

        public void Setup(string name, string[] text, Color c) { title = name; lines = text; color = c; }

        private void Start()
        {
            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(1.4f, 1.4f, 0.5f);
            col.center = Vector3.up * 0.7f;
            if (transform.Find("Model") != null) return;   // the modeled tablet (Kit_Props) carries its own glowing glyphs
            Material stone = RigKit.Lit(new Color(0.4f, 0.38f, 0.36f), 0.05f, 0.3f);
            RigKit.Part("Tablet", transform, ActKit.B, new Vector3(0f, 0.65f, 0f), new Vector3(1.3f, 1.3f, 0.3f), stone, new Vector3(-6f, 0f, 0f));
            glyph = RigKit.GlowPart("Writing", transform, ActKit.B, new Vector3(0f, 0.75f, 0.16f), new Vector3(0.9f, 0.6f, 0.02f), new Color(color.r, color.g, color.b) * 0.8f, new Vector3(-6f, 0f, 0f));
        }

        private void Update() { if (glyph != null) FxKit.Tint(glyph, new Color(color.r, color.g, color.b) * (0.5f + 0.3f * Mathf.Sin(Time.time * 2f))); }

        public string GetPrompt(PlayerInteractor player) => Dialogue.Active ? null : $"[E] Read: {title}";
        public void Interact(PlayerInteractor player) { if (!Dialogue.Active) Dialogue.Play(title, color, lines); }
    }
}
