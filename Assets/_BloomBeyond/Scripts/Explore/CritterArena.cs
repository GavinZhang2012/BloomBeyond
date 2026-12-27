using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// A FIGHTING PIT on an explore planet: step into the ring and walls of fire close the exits, then waves of
    /// critters pour in. Pop every wave (3D fists, ki, stomps) and the walls drop, the prize chest unlocks and the
    /// win is saved. Leave the ring (a fall, a checkpoint) and the round resets, so it can always be retried.
    /// </summary>
    public class CritterArena : MonoBehaviour
    {
        [SerializeField] private string saveId = "arena";
        [SerializeField] private string title = "The Pit";
        [SerializeField] private float radius = 12f;
        [SerializeField] private ExploreCritter.Kind kind = ExploreCritter.Kind.Imp;
        [SerializeField] private int[] waves = { 3, 4, 5 };
        [SerializeField] private Vector3[] spawns = new Vector3[0];   // local to the arena centre
        [SerializeField] private GameObject[] fireWalls = new GameObject[0];
        [SerializeField] private TreasureChest prize;
        [SerializeField] private Color color = new Color(3f, 1.2f, 0.3f);

        private readonly List<ExploreCritter> alive = new List<ExploreCritter>();
        private int wave = -1;
        private bool running, won;
        private float nextWaveAt;

        public bool Running => running;
        public bool Won => won;
        public int Wave => wave;
        public IReadOnlyList<ExploreCritter> Alive => alive;

        public void Setup(string id, string name, float r, ExploreCritter.Kind k, int[] waveSizes, Vector3[] spawnPoints, GameObject[] walls, TreasureChest chest, Color c)
        {
            saveId = id; title = name; radius = r; kind = k; waves = waveSizes; spawns = spawnPoints; fireWalls = walls; prize = chest; color = c;
        }

        private void Start()
        {
            won = ActKit.Done(saveId);
            SetWalls(false);
            if (won && prize != null) prize.Unlock(quiet: true);   // won on an earlier visit: the prize stays open
        }

        private void SetWalls(bool on)
        {
            foreach (GameObject w in fireWalls) if (w != null) w.SetActive(on);
        }

        private bool PlayerInside(float r)
        {
            ExplorePlayer p = ActKit.Player;
            if (p == null) return false;
            Vector3 d = p.transform.position - transform.position;
            return Mathf.Abs(d.y) < 4f && new Vector2(d.x, d.z).magnitude < r;
        }

        private void Update()
        {
            if (won) return;
            if (!running)
            {
                if (PlayerInside(radius * 0.6f)) Begin();
                return;
            }
            if (!PlayerInside(radius + 3f)) { Reset(); return; }
            alive.RemoveAll(c => c == null);
            if (alive.Count > 0 || Time.time < nextWaveAt) return;
            if (wave + 1 < waves.Length) Spawn(wave + 1);
            else Win();
        }

        /// <summary>Starts the round (also used by the auto-test).</summary>
        public void Begin()
        {
            if (running || won) return;
            running = true;
            SetWalls(true);
            Sfx.Play(SfxType.Gate, 0.6f, 0.8f);
            Hud.Banner(title.ToUpperInvariant(), "Walls of fire! Pop every wave to win.", 2.2f, color);
            nextWaveAt = Time.time + 1.6f;
            wave = -1;
        }

        private void Spawn(int w)
        {
            wave = w;
            int count = waves[w];
            for (int i = 0; i < count; i++)
            {
                Vector3 local = spawns.Length > 0 ? spawns[(i + w * 2) % spawns.Length] : Quaternion.Euler(0f, i * 360f / count, 0f) * Vector3.forward * (radius * 0.6f);
                var go = new GameObject($"Pit {kind} (wave {w + 1})");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = local;
                var c = go.AddComponent<ExploreCritter>();
                bool big = w == waves.Length - 1 && i == 0;
                c.Setup(kind, big ? 6 : 3 + w / 2, big ? 6 : 2);
                c.SetAggro(radius * 2f);
                alive.Add(c);
                Fx3D.Burst(go.transform.position + Vector3.up * 0.5f, color, 1.2f, 0.35f);
            }
            Sfx.Play(SfxType.Wave, 0.6f, 1f);
            Hud.Toast($"Wave {w + 1} of {waves.Length}!", Hud.Coral);
            nextWaveAt = Time.time + 1.2f;
        }

        private void Reset()
        {
            running = false;
            foreach (ExploreCritter c in alive) if (c != null) Destroy(c.gameObject);
            alive.Clear();
            wave = -1;
            SetWalls(false);
            Hud.Toast("You left the pit. Step back in to try again!", Hud.Coral);
        }

        private void Win()
        {
            running = false;
            won = true;
            SetWalls(false);
            Sfx.Play(SfxType.Victory, 0.6f, 1f);
            Fx3D.Burst(transform.position + Vector3.up * 1.5f, color, 3f, 0.6f);
            Hud.Banner("PIT CLEARED!", "The prize chest is open.", 2.4f, Hud.Gold);
            if (prize != null) prize.Unlock();
            ActKit.First(saveId);
        }
    }
}
