using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.World
{
    /// <summary>
    /// The ending: "The Great Galactic Bloom". Plant the Star-Seed on this pedestal at the
    /// Hollow Core and the dead moon blooms back to life in a timelapse, then every befriended
    /// species arrives to celebrate. Afterwards the Hollow Core becomes a Community Hub.
    /// </summary>
    public class HollowCorePedestal : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform seedPoint;
        [Tooltip("Garden layers that grow in order: roots, mist rivers, glowing moss, floating petals, ember-trees...")]
        [SerializeField] private GameObject[] bloomStages;
        [SerializeField] private string[] stageCaptions;
        [Tooltip("One group of guests per planet (same order as guestPlanets).")]
        [SerializeField] private GameObject[] guestGroups;
        [SerializeField] private PlanetData[] guestPlanets;
        [SerializeField] private Volume grayVolume;
        [SerializeField] private Volume bloomVolume;
        [Tooltip("Turned on after the ending: the hub merchant, lanterns, etc.")]
        [SerializeField] private GameObject communityHub;
        [SerializeField] private string trophyDecorId = "decor_trophy_pot";
        [SerializeField] private float stageSeconds = 2.6f;

        private bool running;
        private GameObject starPlant;

        private void Start()
        {
            // A loaded save may have finished the game already (Game.Start runs before this).
            if (Game.Instance != null && Game.Instance.EndingComplete) { ShowCompleted(); return; }
            foreach (GameObject g in bloomStages) if (g != null) g.SetActive(false);
            foreach (GameObject g in guestGroups) if (g != null) g.SetActive(false);
            if (communityHub != null) communityHub.SetActive(false);
            SetBloomWeight(0f);
        }

        public string GetPrompt(PlayerInteractor player)
        {
            if (running) return null;
            if (Game.Instance.EndingComplete) return "The Star-Seed shines on the pedestal. The galaxy blooms again.";
            if (player.Inventory.GetSeedCount(new PlantKey(Game.Db.StarSeed)) > 0) return "[E] Plant the Star-Seed";
            return "A cold stone pedestal. Long ago, this was a shared garden... (it needs the Star-Seed)";
        }

        public void Interact(PlayerInteractor player)
        {
            if (running || Game.Instance.EndingComplete) return;
            var key = new PlantKey(Game.Db.StarSeed);
            if (!player.Inventory.TryTakeSeed(key)) return;
            StartCoroutine(EndingRoutine());
        }

        private IEnumerator EndingRoutine()
        {
            running = true;
            Game.Instance.InputLocked = true;
            Hud.ShowCinematicBars(true);
            Sfx.Play(SfxType.Plant);
            Hud.Toast("You press the Star-Seed into the cold stone...", Hud.Lavender);

            // The Star-Seed sprouts on the pedestal.
            if (Game.Db.StarSeed.PlantModelPrefab != null)
            {
                starPlant = Instantiate(Game.Db.StarSeed.PlantModelPrefab, seedPoint.position, Quaternion.identity, seedPoint);
                StartCoroutine(ScaleIn(starPlant.transform, Vector3.one * 2.2f, 4f));
            }
            yield return Look(2.5f);

            // Timelapse: each garden layer grows in turn while the sky warms up.
            for (int i = 0; i < bloomStages.Length; i++)
            {
                if (bloomStages[i] == null) continue;
                bloomStages[i].SetActive(true);
                StartCoroutine(ScaleIn(bloomStages[i].transform, bloomStages[i].transform.localScale, 2f));
                if (stageCaptions != null && i < stageCaptions.Length) Hud.Toast(stageCaptions[i], Hud.Mint);
                Sfx.Play(SfxType.Harvest, 0.4f);
                SetBloomWeight((i + 1f) / bloomStages.Length);
                yield return Look(stageSeconds);
            }

            // Every befriended species arrives.
            Hud.Toast("Ships appear on the horizon...", Hud.Lavender);
            yield return Look(2f);
            for (int i = 0; i < guestGroups.Length; i++)
            {
                if (guestGroups[i] == null) continue;
                guestGroups[i].SetActive(true);
                StartCoroutine(ScaleIn(guestGroups[i].transform, guestGroups[i].transform.localScale, 1.2f));
                Sfx.Play(SfxType.Leaf, 0.5f);

                PlanetData p = guestPlanets != null && i < guestPlanets.Length ? guestPlanets[i] : null;
                if (p != null)
                {
                    Hud.Toast($"{p.SpeciesName}: \"{p.ThankYouLine}\"", Hud.Gold);
                    if (Game.Instance.Reputation.GetLeaf(p) >= 5)
                        Hud.Toast($"Your Best Friends from {p.PlanetName} hug you tightly.", Hud.Mint);
                }
                yield return Look(stageSeconds + 0.6f);
            }

            // Finale.
            Sfx.Play(SfxType.Discovery);
            Hud.Toast("THE GREAT GALACTIC BLOOM", Hud.Gold);
            Hud.Toast("The Hollow Core lives again, and it's a Community Hub now. Thank you, botanist.", Hud.Lavender);
            Game.Instance.Upgrades.GrantDecor(trophyDecorId, "Golden Trophy Pot");
            Game.Instance.EndingComplete = true;
            if (communityHub != null) communityHub.SetActive(true);
            yield return Look(2f);

            Hud.ShowCinematicBars(false);
            Game.Instance.InputLocked = false;
            running = false;
            Game.Instance.Saves.Save();
        }

        /// <summary>Wait while smoothly turning the camera toward the pedestal.</summary>
        private IEnumerator Look(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Game.Instance.Controller.LookAt(seedPoint.position, Time.deltaTime * 2f);
                yield return null;
            }
        }

        private static IEnumerator ScaleIn(Transform target, Vector3 finalScale, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (target == null) yield break;
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                target.localScale = finalScale * Mathf.Max(0.01f, k);
                yield return null;
            }
            if (target != null) target.localScale = finalScale;
        }

        private void SetBloomWeight(float w)
        {
            if (grayVolume != null) grayVolume.weight = 1f - w;
            if (bloomVolume != null) bloomVolume.weight = w;
        }

        /// <summary>Loading a finished save: show the bloomed garden straight away.</summary>
        public void ShowCompleted()
        {
            foreach (GameObject g in bloomStages) if (g != null) g.SetActive(true);
            foreach (GameObject g in guestGroups) if (g != null) g.SetActive(true);
            if (communityHub != null) communityHub.SetActive(true);
            SetBloomWeight(1f);
            if (starPlant == null && Game.Db.StarSeed.PlantModelPrefab != null)
            {
                starPlant = Instantiate(Game.Db.StarSeed.PlantModelPrefab, seedPoint.position, Quaternion.identity, seedPoint);
                starPlant.transform.localScale = Vector3.one * 2.2f;
            }
        }
    }
}
