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
        private string objectiveBefore = "";

        public void Setup(Vector3[] r, float limit, int coins, string id, string name, Color c) { rings = r; timeLimit = limit; reward = coins; saveId = id; title = name; color = c; }

        private System.Collections.IEnumerator Start()
        {
            var col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1f, 2f, 1f);
            col.center = Vector3.up;
            Material post = RigKit.Lit(new Color(0.85f, 0.85f, 0.9f), 0.6f, 0.7f);
            RigKit.Part("Post", transform, ActKit.Y, Vector3.up * 0.9f, new Vector3(0.2f, 0.9f, 0.2f), post);
            RigKit.GlowPart("Flag", transform, ActKit.B, new Vector3(0.3f, 1.6f, 0f), new Vector3(0.6f, 0.35f, 0.04f), color);
            yield return null;   // NPCs and villagers add their colliders in Start: wait for them before checking room.
            Physics.SyncTransforms();
            foreach (Vector3 placed in rings)
            {
                Vector3 p = Reachable(placed);
#if UNITY_EDITOR
                if ((p - placed).sqrMagnitude > 0.01f) Debug.Log($"[{title}] ring at {placed} couldn't be reached on foot: moved to {p}.");
#endif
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
            Paint();
        }

        // ---------------------------------------------------------------- Keeping every ring reachable

        /// <summary>
        /// 'p', or the nearest spot to it the hero can run through: solid ground under it with no hazard (pond water,
        /// lava), and nothing standing in it (a tree, a mushroom stalk, an NPC). Searches outward up to 8 m.
        /// </summary>
        private static Vector3 Reachable(Vector3 p)
        {
            bool floored = Floor(p + Vector3.up * 0.5f, 12f, out RaycastHit under);
            float lift = floored ? Mathf.Clamp(p.y - under.point.y, 1.2f, 2.2f) : 1.6f;   // Keep the designer's height over the ground.
            float level = floored ? under.point.y : p.y - lift;   // ...and the floor level it was meant for (not up on a roof).
            if (Fits(p, lift, level, out Vector3 ring)) return ring;
            for (float r = 0.75f; r <= 8f; r += 0.75f)
                for (int k = 0; k < 16; k++)
                {
                    float a = (k / 16f + r * 0.1f) * Mathf.PI * 2f;
                    if (Fits(p + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), lift, level, out ring)) return ring;
                }
            return p;
        }

        private static readonly Collider[] hits = new Collider[16];

        /// <summary>
        /// The first real floor below 'from': flat, at least 1.8 m across and not moving. Skips the tops of NPCs,
        /// signs, stalks and posts (too small to run on) and drifting rafts (the ring would be left over water).
        /// </summary>
        private static bool Floor(Vector3 from, float distance, out RaycastHit floor)
        {
            RaycastHit[] all = Physics.RaycastAll(from, Vector3.down, distance, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(all, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit h in all)
            {
                Bounds b = h.collider.bounds;
                if (h.normal.y < 0.7f || b.size.x < 1.8f || b.size.z < 1.8f) continue;
                if (h.collider.GetComponentInParent<ExplorePlayer>() != null || h.collider.GetComponentInParent<MovingPlatform>() != null) continue;
                floor = h;
                return true;
            }
            floor = default;
            return false;
        }

        private static bool Fits(Vector3 p, float lift, float level, out Vector3 ring)
        {
            ring = p;
            Vector3 from = p + Vector3.up * 3f;
            if (!Floor(from, 15f, out RaycastHit ground)) return false;
            float groundY = ground.point.y;
            if (Mathf.Abs(groundY - level) > 0.75f) return false;
            // Hazards: any hazard trigger between here and the ground, or around where the hero would stand.
            foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, from.y - groundY + 0.2f, ~0, QueryTriggerInteraction.Collide))
                if (h.collider.GetComponent<Hazard>() != null) return false;
            Vector3 feet = new Vector3(p.x, groundY, p.z);
            int n = Physics.OverlapSphereNonAlloc(feet + Vector3.up * 0.3f, 0.7f, hits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++) if (hits[i].GetComponent<Hazard>() != null) return false;
            // Room for the hero's body.
            n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * 0.6f, feet + Vector3.up * 1.7f, 0.5f, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (hits[i] != ground.collider && hits[i].GetComponentInParent<ExplorePlayer>() == null) return false;
            // And for the hoop itself (1.3 m beads), so it doesn't cut through a tree, a sign or a villager.
            ring = feet + Vector3.up * lift;
            n = Physics.OverlapSphereNonAlloc(ring, 1.45f, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (hits[i] != ground.collider && hits[i].GetComponentInParent<ExplorePlayer>() == null) return false;
            return true;
        }

        public string GetPrompt(PlayerInteractor player) => next >= 0 ? null : $"[E] Start the {title} ({timeLimit:0}s)";

        public void Interact(PlayerInteractor player)
        {
            if (next >= 0 || ringObjs.Count == 0) return;
            next = 0;
            endsAt = Time.time + timeLimit;
            objectiveBefore = Hud.CurrentObjective;   // Put the planet's objective back afterwards.
            Hud.Toast($"{title}: GO! Fly through every ring!", Hud.Sky);
            Sfx.Play(SfxType.Gate, 0.5f, 1.4f);
            Paint();
        }

        private void Paint()
        {
            // Idle, the course is just its start post and flag: hoops hanging in the air all the time read as clutter.
            // During a run only the next two rings show (the target, and a faint one to aim for after it).
            for (int i = 0; i < ringObjs.Count; i++)
                ringObjs[i].gameObject.SetActive(next >= 0 && i >= next && i <= next + 1);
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
                Hud.SetObjective(objectiveBefore);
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
                    Hud.SetObjective(objectiveBefore);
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
