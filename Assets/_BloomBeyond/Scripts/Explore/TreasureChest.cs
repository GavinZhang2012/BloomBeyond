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
    /// <summary>A treasure chest. [E] or a hit opens it (once per save) for coins. It can be LOCKED until a puzzle opens it.</summary>
    public class TreasureChest : MonoBehaviour, IInteractable, IHittable
    {
        [SerializeField] private string saveId = "chest";
        [SerializeField] private int coins = 10;
        [SerializeField] private bool locked;
        [SerializeField] private string lockedHint = "Locked tight. Something nearby must open it.";
        [SerializeField] private string label = "Treasure chest";

        private Transform lid;
        private MeshRenderer gem;
        private bool opened;
        private float openK;

        public bool Locked => locked && !opened;

        public void Setup(string id, int coinCount, bool startLocked, string hint, string name)
        {
            saveId = id; coins = coinCount; locked = startLocked; lockedHint = hint ?? lockedHint; label = name ?? label;
        }

        private void Start()
        {
            opened = ActKit.Done(saveId);
            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(1.2f, 0.9f, 0.85f);
            col.center = Vector3.up * 0.45f;
            // The modeled chest (Kit_Props, placed by the level builder); primitives only as a fallback.
            lid = transform.Find("Model/Lid");
            if (lid == null)
            {
                Material wood = RigKit.Lit(new Color(0.45f, 0.28f, 0.15f), 0.05f, 0.35f);
                Material gold = RigKit.Lit(new Color(1f, 0.78f, 0.3f), 0.9f, 0.85f);
                RigKit.Part("Box", transform, ActKit.B, new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 0.6f, 0.75f), wood, default, 0.012f, new Color(2f, 1.6f, 0.5f) * 0.5f);
                RigKit.Part("Band", transform, ActKit.B, new Vector3(0f, 0.3f, 0f), new Vector3(1.14f, 0.1f, 0.79f), gold);
                lid = RigKit.Joint("Lid", transform, new Vector3(0f, 0.6f, -0.37f));
                RigKit.Part("Lid Top", lid, ActKit.Y, new Vector3(0f, 0.02f, 0.37f), new Vector3(0.75f, 0.55f, 0.75f), wood, new Vector3(0f, 0f, 90f));
                RigKit.Part("Lock", transform, ActKit.B, new Vector3(0f, 0.55f, 0.39f), new Vector3(0.18f, 0.2f, 0.06f), gold);
            }
            gem = RigKit.GlowPart("Glow", transform, ActKit.S, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 0.2f, 0.4f), new Color(3f, 2.2f, 0.6f));
            gem.gameObject.SetActive(opened);
            openK = opened ? 1f : 0f;
        }

        public string GetPrompt(PlayerInteractor player) => opened ? null : Locked ? $"{label} (locked)" : $"[E] Open the {label.ToLowerInvariant()}";

        public void Interact(PlayerInteractor player) => TryOpen();

        public void Hit(Vector3 from) => TryOpen();

        public void Unlock(bool quiet = false)
        {
            if (!locked) return;
            locked = false;
            if (quiet) return;
            Sfx.Play(SfxType.Gate, 0.5f, 1.3f);
            Fx3D.Burst(transform.position + Vector3.up * 0.6f, new Color(3f, 2.2f, 0.6f), 1.4f, 0.4f);
        }

        private void TryOpen()
        {
            if (opened) return;
            if (Locked) { Hud.Toast(lockedHint, Hud.Coral); Sfx.Play(SfxType.Hurt, 0.2f, 1.6f); return; }
            opened = true;
            gem.gameObject.SetActive(true);
            Fx3D.Burst(transform.position + Vector3.up * 0.8f, new Color(3f, 2.4f, 0.8f), 1.8f, 0.5f);
            if (ActKit.First(saveId)) ActKit.Pay(coins, label + " opened!");
        }

        private void Update()
        {
            openK = Mathf.MoveTowards(openK, opened ? 1f : 0f, Time.deltaTime * 3f);
            if (lid != null) lid.localRotation = Quaternion.Euler(-110f * FxKit.EaseOut(openK), 0f, 0f);
            if (gem != null && gem.gameObject.activeSelf) FxKit.Tint(gem, new Color(3f, 2.2f, 0.6f) * (0.7f + 0.3f * Mathf.Sin(Time.time * 3f)));
        }
    }
}
