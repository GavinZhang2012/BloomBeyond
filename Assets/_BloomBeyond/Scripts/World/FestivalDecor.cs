using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;

namespace BloomBeyond.World
{
    /// <summary>Shows festival decorations (lanterns, banners...) only on the planet's festival day.</summary>
    public class FestivalDecor : MonoBehaviour
    {
        [SerializeField] private PlanetData planet;
        [SerializeField] private GameObject decorations;

        private float timer;

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || Game.Instance == null || decorations == null) return;
            timer = 1f;
            bool on = Game.Instance.Clock.IsFestival(planet);
            if (decorations.activeSelf != on) decorations.SetActive(on);
        }
    }
}
