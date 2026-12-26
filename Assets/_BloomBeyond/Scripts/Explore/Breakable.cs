using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// A cracked boulder (Cinder-4). Press E next to it a few times to smash it (the planet hero has no J attack).
    /// It's solid until then, so boulders can block a path.
    /// With a saveId it stays smashed (saved), so leaving the planet for a side fight doesn't undo your work.
    /// </summary>
    public class Breakable : MonoBehaviour, IHittable, IInteractable
    {
        [SerializeField, Min(1)] private int hits = 3;
        [SerializeField] private bool countsForObjective = true;
        [SerializeField] private string message = "Boulder smashed!";
        [SerializeField] private Transform visual;
        [SerializeField] private GameObject breakEffect;
        [Tooltip("If set, stays smashed for good once smashed (saved as story flag 'broken:<id>').")]
        [SerializeField] private string saveId;
        [SerializeField] private string prompt = "[E] Smash the cracked boulder";

        private int left;
        private float shake;
        private Vector3 basePos;
        private bool broken;

        private void Start()
        {
            left = hits;
            if (visual != null) basePos = visual.localPosition;
            if (countsForObjective && PlanetStage.Instance != null && PlanetStage.Instance.StartedCleared) { gameObject.SetActive(false); return; }
            if (!string.IsNullOrEmpty(saveId) && StoryFlags.Has("broken:" + saveId))
            {
                broken = true;   // Smashed on an earlier visit: gone, and it still counts.
                if (countsForObjective && PlanetStage.Instance != null) PlanetStage.Instance.RestoreProgress();
                gameObject.SetActive(false);
            }
        }

        public string GetPrompt(PlayerInteractor player) => broken ? null : prompt;

        public void Interact(PlayerInteractor player) => Hit(player.transform.position);

        public void Hit(Vector3 from)
        {
            if (broken) return;
            left--;
            shake = 0.25f;
            Sfx.Play(SfxType.Clank, 0.5f, 0.6f);
            TimeControl.HitStop(0.05f);
            if (left > 0) return;

            broken = true;
            Sfx.Play(SfxType.Break, 0.8f);
            if (breakEffect != null)
            {
                GameObject fx = Instantiate(breakEffect, transform.position + Vector3.up, Quaternion.identity);
                fx.SetActive(true);
                Destroy(fx, 2f);
            }
            if (!string.IsNullOrEmpty(saveId)) StoryFlags.Set("broken:" + saveId);
            if (countsForObjective && PlanetStage.Instance != null) PlanetStage.Instance.AddProgress(message);
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (visual == null || shake <= 0f) return;
            shake -= Time.deltaTime;
            visual.localPosition = basePos + Random.insideUnitSphere * (0.12f * shake / 0.25f);
            if (shake <= 0f) visual.localPosition = basePos;
        }
    }
}
