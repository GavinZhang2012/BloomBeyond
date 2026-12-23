using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Save;
using BloomBeyond.UI;

namespace BloomBeyond.World
{
    /// <summary>
    /// Flies the player between the ship and planets: fade out, teleport, change the sun and
    /// gravity, fade in. Also checks what's unlocked (thrusters, friendship for the Hollow Core).
    /// </summary>
    public class TravelSystem : MonoBehaviour
    {
        [SerializeField] private List<Location> locations = new List<Location>();
        [SerializeField] private Location home;
        [Tooltip("The one directional light. Re-aimed per location.")]
        [SerializeField] private Light sun;

        public Location Current { get; private set; }
        public Location Home => home;
        public IReadOnlyList<Location> Locations => locations;
        public bool IsTraveling { get; private set; }

        private Coroutine travelRoutine;

        public bool CanTravel(Location target, out string reason)
        {
            reason = null;
            if (target == null) { reason = "unknown destination"; return false; }
            PlanetData p = target.Planet;
            if (p == null) return true;   // The ship is always reachable.

            if (p.IsHollowCore && !Game.Instance.Reputation.AllPlanetsAtLeaf(4))
            {
                reason = "needs Leaf 4 (Honored Guest) with every planet";
                return false;
            }
            if (p.RequiredUpgrade != null && !Game.Instance.Upgrades.Owns(p.RequiredUpgrade))
            {
                reason = $"needs {p.RequiredUpgrade.DisplayName} (Upgrade Terminal)";
                return false;
            }
            return true;
        }

        public Location FindByPlanet(PlanetData p) => locations.Find(l => l != null && l.Planet == p);

        public void TravelTo(Location target)
        {
            if (IsTraveling || target == null) return;
            if (!CanTravel(target, out string reason))
            {
                Hud.Toast($"Can't fly to {target.DisplayName}: {reason}.", Hud.Coral);
                Sfx.Play(SfxType.Error);
                return;
            }
            travelRoutine = StartCoroutine(TravelRoutine(target));
        }

        // A coroutine is a function that can pause with "yield" and continue later
        // (Godot: an async function using "await get_tree().create_timer(0.5).timeout").
        private IEnumerator TravelRoutine(Location target)
        {
            IsTraveling = true;
            Game.Instance.InputLocked = true;
            Sfx.Play(SfxType.Travel);
            Hud.FadeTo(1f, 0.5f);
            yield return new WaitForSeconds(0.55f);

            Arrive(target, announce: true);
            yield return null;   // Wait one frame so the camera settles.
            Game.Instance.Saves.Save();

            yield return new WaitForSeconds(0.25f);
            Hud.FadeTo(0f, 0.7f);
            Game.Instance.InputLocked = false;
            IsTraveling = false;
            travelRoutine = null;
        }

        private void Arrive(Location target, bool announce)
        {
            Current = target;
            var controller = Game.Instance.Controller;
            controller.Teleport(target.SpawnPosition, target.SpawnYaw);
            controller.GravityScale = target.GravityScale;

            if (sun != null)
            {
                sun.transform.rotation = target.SunRotation;
                sun.color = target.SunColor;
                sun.intensity = target.SunLux;
            }

            if (!announce) return;
            Hud.Toast($"Arrived: {target.DisplayName}", Hud.Gold);
            if (!string.IsNullOrEmpty(target.ArrivalText)) Hud.Toast(target.ArrivalText, Hud.Lavender);
            if (target.Planet != null && Game.Instance.Clock.IsFestival(target.Planet))
                Hud.Toast($"It's {target.Planet.FestivalName}! {target.Planet.FestivalElement} plants pay extra and friendship counts double.", Hud.Gold);
        }

        private void Update()
        {
            // Fell off a sky island (or out of the world)? Pop back to the landing spot. No penalty.
            if (Current == null || IsTraveling) return;
            Transform player = Game.Instance.Controller.transform;
            if (player.position.y < Current.SpawnPosition.y - Current.RespawnDepth)
            {
                Game.Instance.Controller.Teleport(Current.SpawnPosition, Current.SpawnYaw);
                Hud.Toast("Whoops! A gentle breeze carries you back.", Hud.Lavender);
            }
        }

        public void StartAtHome() => Arrive(home != null ? home : locations[0], announce: false);

        public void Capture(SaveData d) => d.location = Current != null ? Current.LocationId : "";

        public void Restore(SaveData d)
        {
            Location saved = locations.Find(l => l != null && l.LocationId == d.location);
            Arrive(saved != null ? saved : home, announce: false);
        }
    }
}
