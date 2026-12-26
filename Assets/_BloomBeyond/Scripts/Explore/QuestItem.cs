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
    /// <summary>A glowing thing a QuestGiver wants (a lost firefly jar, a cooled ember, a lost note). Saved when picked up.</summary>
    public class QuestItem : MonoBehaviour
    {
        [SerializeField] private string questId = "quest";
        [SerializeField] private int index;
        [SerializeField] private Color color = new Color(3f, 2.4f, 0.6f);
        [SerializeField] private string itemName = "glowing thing";
        private static readonly List<QuestItem> all = new List<QuestItem>();
        private Transform spin;
        private float seed;

        public void Setup(string id, int i, Color c, string name) { questId = id; index = i; color = c; itemName = name; }

        private string SaveId => $"{questId}:item:{index}";

        public static int CountFound(string questId)
        {
            int n = 0;
            if (GameFlow.Instance == null) return 0;
            foreach (string id in GameFlow.Instance.Data.collected) if (id.StartsWith(questId + ":item:")) n++;
            return n;
        }

        public static void RefreshAll() { foreach (QuestItem q in all) if (q != null) q.Refresh(); }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Start()
        {
            seed = UnityEngine.Random.value * 10f;
            spin = RigKit.Joint("Spin", transform, Vector3.up * 0.8f);
            RigKit.GlowPart("Glow", spin, ActKit.S, Vector3.zero, Vector3.one * 0.35f, color);
            RigKit.GlowPart("Halo", spin, ActKit.Y, Vector3.zero, new Vector3(0.7f, 0.01f, 0.7f), color * 0.5f, new Vector3(90f, 0f, 0f));
            TrellisArt.Dress(spin, TrellisArt.Key(itemName));   // "firefly jar" -> Resources/Trellis/firefly_jar, if it exists.
            Refresh();
        }

        private void Refresh()
        {
            if (this == null) return;
            bool found = ActKit.Done(SaveId);
            if (spin != null) spin.gameObject.SetActive(!found);
        }

        private void Update()
        {
            if (spin == null || !spin.gameObject.activeSelf) return;
            float t = Time.time + seed;
            spin.localPosition = Vector3.up * (0.8f + Mathf.Sin(t * 2f) * 0.15f);
            spin.Rotate(0f, 90f * Time.deltaTime, 0f);
            ExplorePlayer p = ActKit.Player;
            if (p == null) return;
            if ((p.transform.position + Vector3.up * 0.8f - spin.position).sqrMagnitude < 1.1f * 1.1f)
            {
                if (!ActKit.First(SaveId)) return;
                spin.gameObject.SetActive(false);
                Fx3D.Burst(transform.position + Vector3.up * 0.8f, color, 1.2f, 0.3f);
                Sfx.Play(SfxType.Coin, 0.5f, 1.4f);
                Hud.Toast($"Found a {itemName}! ({CountFound(questId)} found)", Hud.Gold);
            }
        }
    }
}
