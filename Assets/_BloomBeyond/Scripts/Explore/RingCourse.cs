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
    /// <summary>A TIME TRIAL through floating rings. [E] at the start post, fly through every ring before time runs out.</summary>
    public class RingCourse : MonoBehaviour, IInteractable
    {
        [SerializeField] private Vector3[] rings = new Vector3[0];   // World positions.
        [SerializeField] private float timeLimit = 30f;
        [SerializeField] private int reward = 15;
        [SerializeField] private string saveId = "rings";
        [SerializeField] private string title = "Ring Run";
        [SerializeField] private Color color = new Color(0.8f, 2.4f, 3f);

        private readonly List<Transform> ringObjs = new List<Transform>();
        private int next = -1;
        private float endsAt;

        public void Setup(Vector3[] r, float limit, int coins, string id, string name, Color c) { rings = r; timeLimit = limit; reward = coins; saveId = id; title = name; color = c; }

        private void Start()
        {
            var col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1f, 2f, 1f);
            col.center = Vector3.up;
            Material post = RigKit.Lit(new Color(0.85f, 0.85f, 0.9f), 0.6f, 0.7f);
            RigKit.Part("Post", transform, ActKit.Y, Vector3.up * 0.9f, new Vector3(0.2f, 0.9f, 0.2f), post);
            RigKit.GlowPart("Flag", transform, ActKit.B, new Vector3(0.3f, 1.6f, 0f), new Vector3(0.6f, 0.35f, 0.04f), color);
            foreach (Vector3 p in rings)
            {
                var ring = new GameObject("Course Ring").transform;
                ring.SetParent(transform, true);
                ring.position = p;
                for (int i = 0; i < 12; i++)
                {
                    float a = i / 12f * Mathf.PI * 2f;
                    RigKit.GlowPart("Bead", ring, ActKit.S, new Vector3(Mathf.Cos(a) * 1.3f, Mathf.Sin(a) * 1.3f, 0f), Vector3.one * 0.22f, color * 0.4f);
                }
                ringObjs.Add(ring);
            }
            // Each ring faces the next one.
            for (int i = 0; i < ringObjs.Count; i++)
            {
                Vector3 dir = (i + 1 < ringObjs.Count ? ringObjs[i + 1].position : ringObjs[i].position + (ringObjs[i].position - (i > 0 ? ringObjs[i - 1].position : transform.position))) - ringObjs[i].position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) ringObjs[i].rotation = Quaternion.LookRotation(dir);
            }
        }

        public string GetPrompt(PlayerInteractor player) => next >= 0 ? null : $"[E] Start the {title} ({timeLimit:0}s)";

        public void Interact(PlayerInteractor player)
        {
            if (next >= 0 || ringObjs.Count == 0) return;
            next = 0;
            endsAt = Time.time + timeLimit;
            Hud.Toast($"{title}: GO! Fly through every ring!", Hud.Sky);
            Sfx.Play(SfxType.Gate, 0.5f, 1.4f);
            Paint();
        }

        private void Paint()
        {
            for (int i = 0; i < ringObjs.Count; i++)
                foreach (Transform b in ringObjs[i])
                    FxKit.Tint(b.GetComponent<MeshRenderer>(), next < 0 ? color * 0.4f : i < next ? color * 0.12f : i == next ? new Color(3f, 2.6f, 0.8f) : color * 0.5f);
        }

        private void Update()
        {
            for (int i = 0; i < ringObjs.Count; i++) ringObjs[i].Rotate(0f, 0f, (i == next ? 120f : 30f) * Time.deltaTime, Space.Self);
            if (next < 0) return;
            ExplorePlayer p = ActKit.Player;
            if (p == null) return;
            float left = endsAt - Time.time;
            Hud.SetObjective($"{title}: ring {next + 1}/{ringObjs.Count}   {Mathf.Max(0f, left):0.0}s");
            if (left <= 0f)
            {
                next = -1; Paint();
                Hud.Toast("Out of time! Try the ring run again.", Hud.Coral);
                Hud.SetObjective("");
                return;
            }
            if ((p.transform.position + Vector3.up * 0.9f - ringObjs[next].position).sqrMagnitude < 1.6f * 1.6f)
            {
                Sfx.Play(SfxType.Chime, 0.45f, 1f + next * 0.06f);
                Fx3D.Ring(ringObjs[next].position, color, 1.4f, 0.25f);
                next++;
                if (next >= ringObjs.Count)
                {
                    next = -1; Paint();
                    Hud.SetObjective("");
                    float time = timeLimit - left;
                    if (ActKit.First(saveId)) ActKit.Pay(reward, $"{title} cleared in {time:0.0}s!");
                    else Hud.Toast($"{title} cleared in {time:0.0}s!", Hud.Gold);
                    return;
                }
                Paint();
            }
        }
    }
}
