using System;
using System.Collections;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// Path-blocker / ambush: walk into the zone and barriers (brambles, energy walls) shoot up on the
    /// left and right, the camera locks, and the mobs pop in. Beat them all and the barriers sink.
    ///
    /// Setup: this object has the trigger box. 'mobs' and 'barriers' are switched off in the scene;
    /// the gate switches them on. Each barrier has a solid collider on the Ground layer.
    /// </summary>
    public class AmbushGate : PlayerZone
    {
        public enum GateState { Waiting, Fighting, Cleared }

        [SerializeField] protected Mob[] mobs;
        [SerializeField] protected GameObject[] barriers;
        [SerializeField] private bool lockCamera = true;
        [Tooltip("Where the camera centers while locked (world x).")]
        [SerializeField] private float cameraX;
        [SerializeField] private bool startArmed = true;
        [SerializeField] private string pipOnStart = "It's an ambush! Clear them out!";
        [SerializeField] private string pipOnClear = "Path's clear. Nice moves!";
        [SerializeField] private string objective = "Ambush! Beat them all";
        [SerializeField] private Material puffMaterial;

        public event Action Triggered;
        public event Action Cleared;
        public GateState State { get; private set; } = GateState.Waiting;
        public bool Armed { get; private set; }
        public int MobsLeft { get; private set; }

        private string previousObjective;
        private Vector3[] barrierBase;
        private bool[] beaten;                 // Mobs already beaten stay beaten through a retry.
        private Action[] mobHandlers;

        protected override void Awake()
        {
            base.Awake();
            Armed = startArmed;
            barrierBase = new Vector3[barriers.Length];
            for (int i = 0; i < barriers.Length; i++)
            {
                if (barriers[i] == null) continue;
                barrierBase[i] = barriers[i].transform.localPosition;
                barriers[i].SetActive(false);
            }
            foreach (Mob m in mobs) if (m != null) m.gameObject.SetActive(false);
            beaten = new bool[mobs.Length];
            mobHandlers = new Action[mobs.Length];
        }

        /// <summary>Lets the gate trigger (an exit challenger arms once the goal is done).</summary>
        public void Arm() => Armed = true;

        /// <summary>Stops the gate triggering again (a scripted ambush that's over).</summary>
        public void Disarm() => Armed = false;

        [Tooltip("PIP says this if you walk in before the gate is armed (empty = nothing).")]
        [SerializeField] private string pipWhenDisarmed = "";
        private float nextDisarmedPipAt;

        protected override void OnPlayerEnter()
        {
            if (Armed && State == GateState.Waiting) Trigger();
            else if (!Armed && !string.IsNullOrEmpty(pipWhenDisarmed) && Time.time >= nextDisarmedPipAt)
            {
                nextDisarmedPipAt = Time.time + 6f;
                Hud.Pip(pipWhenDisarmed, 3.5f);
            }
        }

        public void Trigger()
        {
            if (State != GateState.Waiting) return;
            State = GateState.Fighting;
            previousObjective = Hud.CurrentObjective;
            if (lockCamera) ArenaCamera.Lock(cameraX);
            OnTriggered();
            if (!string.IsNullOrEmpty(pipOnStart)) Hud.Pip(pipOnStart, 3.5f);
            Triggered?.Invoke();

            for (int i = 0; i < barriers.Length; i++)
                if (barriers[i] != null) StartCoroutine(MoveBarrier(i, true));
            Sfx.Play(SfxType.Gate, 0.55f);
            ArenaCamera.Shake(0.2f, 0.25f);

            MobsLeft = 0;
            for (int i = 0; i < mobs.Length; i++)
            {
                if (mobs[i] == null || beaten[i]) continue;
                // Killed while nobody was listening (e.g. after a retry, before re-entering the zone).
                if (mobs[i].GetComponent<Health>().IsDead) { beaten[i] = true; continue; }
                MobsLeft++;
                int k = i;
                mobHandlers[i] = () => { beaten[k] = true; OnMobDied(); };
                mobs[i].GetComponent<Health>().Died += mobHandlers[i];   // (Mob.Health isn't set until it wakes up.)
            }
            foreach (Health h in ExtraFoes())
            {
                MobsLeft++;
                h.Died += OnMobDied;
            }
            StartCoroutine(SpawnMobs());
            UpdateObjective();
        }

        protected virtual void OnTriggered() { }

        /// <summary>Other things that must be beaten to open the gate (a mini-boss). Counted with the mobs.</summary>
        protected virtual Health[] ExtraFoes() => new Health[0];

        /// <summary>
        /// The player lost inside: barriers drop away at once, the camera frees up, and the gate can be
        /// triggered again. (Mobs that were beaten stay beaten; a subclass resets its boss itself.)
        /// </summary>
        public virtual void ResetGate()
        {
            StopAllCoroutines();
            for (int i = 0; i < mobs.Length; i++)
            {
                if (mobs[i] == null || mobHandlers[i] == null) continue;
                mobs[i].GetComponent<Health>().Died -= mobHandlers[i];
                mobHandlers[i] = null;
            }
            foreach (Health h in ExtraFoes()) h.Died -= OnMobDied;
            for (int i = 0; i < barriers.Length; i++)
            {
                if (barriers[i] == null) continue;
                barriers[i].transform.localPosition = barrierBase[i];
                barriers[i].SetActive(false);
            }
            if (lockCamera) ArenaCamera.Unlock();
            if (State == GateState.Fighting) Hud.SetObjective(previousObjective);
            State = GateState.Waiting;
            MobsLeft = 0;
        }

        private IEnumerator SpawnMobs()
        {
            yield return new WaitForSeconds(0.25f);
            for (int i = 0; i < mobs.Length; i++)
            {
                Mob m = mobs[i];
                if (m == null || beaten[i] || m.gameObject.activeSelf) continue;
                m.gameObject.SetActive(true);
                Puff(m.transform.position + Vector3.up * 0.5f);
                Sfx.Play(SfxType.Pickup, 0.4f, 0.7f);
                yield return new WaitForSeconds(0.3f);
            }
        }

        private float nextRecountAt;

        /// <summary>Safety net: if a counted foe is gone (dead or destroyed) without its Died reaching us, open anyway.</summary>
        protected virtual void Update()
        {
            if (State != GateState.Fighting || Time.time < nextRecountAt) return;
            nextRecountAt = Time.time + 0.5f;
            int left = 0;
            for (int i = 0; i < mobs.Length; i++)
            {
                if (mobs[i] == null || beaten[i]) continue;
                Health h = mobs[i].GetComponent<Health>();
                if (h == null || h.IsDead) { beaten[i] = true; continue; }
                left++;
            }
            foreach (Health h in ExtraFoes()) if (h != null && !h.IsDead) left++;
            if (left < MobsLeft)
            {
                MobsLeft = left;
                UpdateObjective();
                if (MobsLeft == 0) StartCoroutine(Open());
            }
        }

        private void OnMobDied()
        {
            MobsLeft = Mathf.Max(0, MobsLeft - 1);
            UpdateObjective();
            if (MobsLeft == 0 && State == GateState.Fighting) StartCoroutine(Open());
        }

        private void UpdateObjective()
        {
            if (State == GateState.Fighting) Hud.SetObjective($"{objective} ({MobsLeft} left)");
        }

        private IEnumerator Open()
        {
            State = GateState.Cleared;
            yield return new WaitForSeconds(0.6f);
            for (int i = 0; i < barriers.Length; i++)
                if (barriers[i] != null) StartCoroutine(MoveBarrier(i, false));
            if (lockCamera) ArenaCamera.Unlock();
            Hud.SetObjective(previousObjective);
            if (!string.IsNullOrEmpty(pipOnClear)) Hud.Pip(pipOnClear, 3f);
            Hud.Toast("Path open!", Hud.Mint);
            Sfx.Play(SfxType.Gate, 0.5f, 1.3f);
            Cleared?.Invoke();
        }

        /// <summary>Barriers shoot up out of the ground, and sink back into it.</summary>
        private IEnumerator MoveBarrier(int i, bool up)
        {
            GameObject b = barriers[i];
            Vector3 down = barrierBase[i] + Vector3.down * 9f;
            b.SetActive(true);
            float time = up ? 0.2f : 0.5f;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                b.transform.localPosition = up ? Vector3.Lerp(down, barrierBase[i], 1f - (1f - k) * (1f - k))
                                               : Vector3.Lerp(barrierBase[i], down, k * k);
                yield return null;
            }
            b.transform.localPosition = up ? barrierBase[i] : down;
            if (!up) b.SetActive(false);
        }

        /// <summary>A little placeholder smoke puff where something appears.</summary>
        protected void Puff(Vector3 at)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(p.GetComponent<Collider>());
            if (puffMaterial != null) p.GetComponent<Renderer>().sharedMaterial = puffMaterial;
            p.transform.position = at + Vector3.back * 0.5f;
            StartCoroutine(PuffGrow(p.transform));
        }

        private static IEnumerator PuffGrow(Transform p)
        {
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = t / 0.35f;
                p.localScale = Vector3.one * (0.4f + k * 2.2f) * (1f - k * k);
                yield return null;
            }
            Destroy(p.gameObject);
        }
    }
}
