using System;
using System.Collections;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// A cracked wall, boulder or glowing crystal. It blocks the way (a solid collider on the Ground
    /// layer) until it's broken by K shots / beams or the L heavy. J rush hits clank off it.
    /// When it breaks: chunks fly, the solid part switches off and any 'reveal' objects appear
    /// (coins, a star-shard, a shortcut). Needs Health (Enemy team) + a Hurtbox with OnlyHeavyOrShots.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Smashable : MonoBehaviour
    {
        [SerializeField] private Collider2D solid;
        [SerializeField] private Transform visual;
        [Tooltip("Switched on when it breaks (a coin stash, a secret, a shortcut).")]
        [SerializeField] private GameObject[] reveal;
        [SerializeField] private Material chunkMaterial;
        [Tooltip("PIP says this when it breaks (empty = nothing).")]
        [SerializeField] private string pipOnBreak;
        [Tooltip("If set, stays broken for good once broken (saved), e.g. a wall hiding a side-quest door.")]
        [SerializeField] private string saveId;

        public event Action Broken;
        public bool IsBroken { get; private set; }

        private Health health;
        private Vector3 visualBase = Vector3.one;
        private float shakeUntil;
        private static float nextHintAt;

        private void Awake()
        {
            health = GetComponent<Health>();
            if (visual != null) visualBase = visual.localPosition;
            foreach (GameObject r in reveal) if (r != null) r.SetActive(false);
            health.Damaged += _ => { shakeUntil = Time.time + 0.2f; Sfx.Play(SfxType.Clank, 0.35f, 0.8f); };
            health.Died += Break;
            foreach (Hurtbox h in GetComponentsInChildren<Hurtbox>())
                h.Blocked += () =>
                {
                    shakeUntil = Time.time + 0.1f;
                    if (Time.time < nextHintAt) return;
                    nextHintAt = Time.time + 6f;
                    Hud.Toast("Too tough for J! Use K (shot) or L (heavy)", Hud.Gold);
                };
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(saveId) || !StoryFlags.Has("broken:" + saveId)) return;
            IsBroken = true;   // Already broken on an earlier visit: just gone.
            foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            if (visual != null) visual.gameObject.SetActive(false);
            foreach (GameObject r in reveal) if (r != null) r.SetActive(true);
        }

        private void Update()
        {
            if (visual == null || IsBroken) return;
            visual.localPosition = Time.time < shakeUntil
                ? visualBase + new Vector3(UnityEngine.Random.Range(-0.08f, 0.08f), 0f, 0f)
                : visualBase;
        }

        private void Break()
        {
            if (IsBroken) return;
            IsBroken = true;
            if (solid != null) solid.enabled = false;
            foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            Sfx.Play(SfxType.Break, 0.6f);
            ArenaCamera.Shake(0.25f, 0.2f);
            foreach (GameObject r in reveal) if (r != null) r.SetActive(true);
            if (!string.IsNullOrEmpty(pipOnBreak)) Hud.Pip(pipOnBreak);
            if (!string.IsNullOrEmpty(saveId)) StoryFlags.Set("broken:" + saveId);
            Broken?.Invoke();
            StartCoroutine(Crumble());
        }

        private IEnumerator Crumble()
        {
            Vector3 center = visual != null ? visual.position : transform.position;
            Vector3 size = visual != null ? visual.lossyScale : Vector3.one;
            if (visual != null) visual.gameObject.SetActive(false);

            // Placeholder chunks: a few cubes that fly out and shrink away.
            int n = 8;
            var chunks = new Transform[n];
            var vel = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                if (chunkMaterial != null) c.GetComponent<Renderer>().sharedMaterial = chunkMaterial;
                c.transform.position = center + new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f) * size.x, UnityEngine.Random.Range(-0.4f, 0.4f) * size.y, 0f);
                c.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.25f, 0.5f);
                c.transform.rotation = UnityEngine.Random.rotation;
                chunks[i] = c.transform;
                vel[i] = new Vector3(UnityEngine.Random.Range(-5f, 5f), UnityEngine.Random.Range(3f, 9f), UnityEngine.Random.Range(-2f, 0f));
            }
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                for (int i = 0; i < n; i++)
                {
                    vel[i].y -= 25f * Time.deltaTime;
                    chunks[i].position += vel[i] * Time.deltaTime;
                    chunks[i].Rotate(300f * Time.deltaTime, 200f * Time.deltaTime, 0f);
                    chunks[i].localScale *= 1f - 1.5f * Time.deltaTime;
                }
                yield return null;
            }
            foreach (Transform c in chunks) Destroy(c.gameObject);
        }
    }
}
