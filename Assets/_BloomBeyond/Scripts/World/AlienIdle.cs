using UnityEngine;
using BloomBeyond.Combat.Rigs;

namespace BloomBeyond.World
{
    /// <summary>
    /// Brings an alien villager to life. The old placeholder body (BuildAlien) is swapped for a FolkRig of the
    /// same species (frog, rock nomad, bird artist, snow moth) with a walk cycle, breathing, blinking and gestures.
    ///   - A villager you can talk to (TalkNpc) also WANDERS around its spot and turns to face you (NpcLife).
    ///   - A spectator in an arena (no TalkNpc) cheers and dances along with the fight instead.
    ///   - A body used inside an enemy (a mob's model) is left alone: the enemy's own rig handles it.
    /// If the rig can't be built, the old body just bobs and sways like before.
    /// </summary>
    public class AlienIdle : MonoBehaviour
    {
        [SerializeField] private float bobHeight = 0.04f;
        [SerializeField] private float speed = 1.6f;
        [SerializeField] private float swayDegrees = 6f;
        [Tooltip("Swap the placeholder for the animated villager rig.")]
        [SerializeField] private bool villagerRig = true;

        private Vector3 basePos, baseScale;
        private Quaternion baseRot;
        private float phase;
        private bool rigged;
        private FolkRig rig;
        private float nextCheer;

        private void Awake()
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            baseScale = transform.localScale;
            phase = Random.value * 10f;   // So a crowd doesn't move in perfect sync.
        }

        private void Start()
        {
            if (!villagerRig || GetComponentInParent<Combat.Health>() != null) return;   // Part of an enemy.
            FolkStyle style = FolkAuto.VillagerStyle(transform);
            rig = FolkRig.Build(transform, style, "Villager Rig");
            if (rig == null) return;
            foreach (Transform c in transform)
                if (c != rig.transform) c.gameObject.SetActive(false);
            rigged = true;

            Transform root = transform.parent;
            if (root != null && root.GetComponent<Explore.TalkNpc>() != null)
            {
                var life = root.gameObject.AddComponent<NpcLife>();
                life.Rig = rig;
                life.Radius = style.Look == FolkLook.Nomad ? 1.4f : 2.2f;   // Old nomads don't stray far.
                life.WalkSpeed = style.Look == FolkLook.Nomad ? 0.55f : style.Look == FolkLook.Frog ? 1.1f : 0.9f;
            }
            else
            {
                // A spectator: cheer, dance and point at the fight.
                rig.State = () => Mathf.Repeat(Time.time * 0.13f + phase, 1f) < 0.35f ? FolkAct.Dance : FolkAct.Idle;
                nextCheer = Time.time + Random.Range(1f, 5f);
            }
        }

        private void Update()
        {
            if (rigged)
            {
                if (rig != null && rig.State != null && Time.time >= nextCheer && transform.parent != null && transform.parent.GetComponent<Explore.TalkNpc>() == null)
                {
                    rig.Play(Random.value < 0.6f ? FolkAct.Cheer : FolkAct.Point, 0.7f);
                    nextCheer = Time.time + Random.Range(3f, 7f);
                }
                return;
            }
            float t = Time.time * speed + phase;
            transform.localPosition = basePos + Vector3.up * (Mathf.Sin(t) * bobHeight);
            transform.localRotation = baseRot * Quaternion.Euler(0f, Mathf.Sin(t * 0.5f) * swayDegrees, 0f);
            float breathe = 1f + Mathf.Sin(t * 2f) * 0.015f;
            transform.localScale = new Vector3(baseScale.x * breathe, baseScale.y / breathe, baseScale.z * breathe);
        }
    }
}
