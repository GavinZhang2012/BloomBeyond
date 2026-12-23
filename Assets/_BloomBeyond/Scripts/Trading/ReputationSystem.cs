using System;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Save;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    public enum SaleKind { Native, OffWorld, Craved, CommunityHub, ShipQuickSell }

    /// <summary>A price quote for selling one plant somewhere.</summary>
    public struct SaleQuote
    {
        public int PricePerItem;
        public float Multiplier;
        public SaleKind Kind;
        public bool FestivalBonus;
        public int FriendshipPerItem;

        public string Label
        {
            get
            {
                string kind = Kind switch
                {
                    SaleKind.Native => "Native x0.5",
                    SaleKind.Craved => "Craved x2",
                    SaleKind.CommunityHub => "Hub x1.5",
                    SaleKind.ShipQuickSell => "Quick-sell",
                    _ => "Off-world x1",
                };
                return FestivalBonus ? kind + " + Festival" : kind;
            }
        }
    }

    /// <summary>Today's request from one planet (pays 3x).</summary>
    public class PlanetRequest
    {
        public PlanetData Planet;
        public PlantData Plant;
        public int Quantity;
        public int Day;
        public bool Weekly;
        public bool Completed;
    }

    /// <summary>
    /// Alien relationships: 5-Leaf friendship per planet, daily/weekly requests, pricing rules,
    /// festival bonuses, Best Friend care packages and one-time barter deals.
    /// </summary>
    public class ReputationSystem : MonoBehaviour
    {
        private static readonly string[] LeafTitles = { "Stranger", "Regular", "Trusted Botanist", "Honored Guest", "Best Friend" };

        private readonly Dictionary<PlanetData, int> points = new Dictionary<PlanetData, int>();
        private readonly Dictionary<PlanetData, PlanetRequest> requests = new Dictionary<PlanetData, PlanetRequest>();
        private readonly HashSet<string> completedBarters = new HashSet<string>();
        private readonly Dictionary<PlanetData, int> lastTalkDay = new Dictionary<PlanetData, int>();

        public event Action Changed;

        private static GameDatabase Db => Game.Db;
        private static GameClock Clock => Game.Instance.Clock;

        private void Start() => Game.Instance.Clock.NewDay += OnNewDay;

        private void OnDestroy()
        {
            if (Game.Instance != null && Game.Instance.Clock != null) Game.Instance.Clock.NewDay -= OnNewDay;
        }

        public static string LeafTitle(int leaf) => LeafTitles[Mathf.Clamp(leaf - 1, 0, 4)];

        // ---------------- Friendship ----------------

        public int GetPoints(PlanetData p) => p != null && points.TryGetValue(p, out int v) ? v : 0;
        public int GetLeaf(PlanetData p) => Db.LeafForPoints(GetPoints(p));

        /// <summary>Adds friendship. Festival days count double. Handles Leaf-up rewards.</summary>
        public void AddFriendship(PlanetData p, int amount)
        {
            if (p == null || amount <= 0 || p.IsHollowCore) return;
            if (Clock.IsFestival(p)) amount *= 2;

            int oldLeaf = GetLeaf(p);
            points[p] = GetPoints(p) + amount;
            int newLeaf = GetLeaf(p);
            for (int leaf = oldLeaf + 1; leaf <= newLeaf; leaf++) OnLeafUp(p, leaf);
            Changed?.Invoke();
        }

        private void OnLeafUp(PlanetData p, int leaf)
        {
            Sfx.Play(SfxType.Leaf);
            Hud.Toast($"{p.SpeciesName} friendship: Leaf {leaf}, {LeafTitle(leaf)}!", Hud.Mint);
            switch (leaf)
            {
                case 2:
                    Hud.Toast($"{p.PlanetName} seeds are now {Mathf.RoundToInt(Db.RegularSeedDiscount * 100)}% cheaper for you.", Hud.Lavender);
                    break;
                case 3:
                    Hud.Toast($"The {p.SpeciesName} elder will now share cross-breeding secrets.", Hud.Lavender);
                    break;
                case 4:
                    Game.Instance.Upgrades.GrantDecor(p.ExclusiveDecorId, p.ExclusiveDecorName);
                    if (p.RareSeed != null) Hud.Toast($"Rare seed unlocked at the {p.PlanetName} stall: {p.RareSeed.PlantName}!", Hud.Gold);
                    if (AllPlanetsAtLeaf(4))
                        Hud.Toast("Every culture trusts you now. The Hollow Core is reachable, and the Cross-Breeder's celestial slots have opened!", Hud.Gold);
                    break;
                case 5:
                    Game.Instance.Upgrades.GrantDecor(p.PlushieDecorId, p.PlushieName);
                    Hud.Toast($"The {p.SpeciesName} will send care packages to your ship mailbox.", Hud.Lavender);
                    break;
            }
        }

        public bool AllPlanetsAtLeaf(int leaf)
        {
            foreach (PlanetData p in Db.Planets)
                if (p != null && !p.IsHollowCore && GetLeaf(p) < leaf) return false;
            return true;
        }

        /// <summary>A friendly chat gives +1 friendship once per day.</summary>
        public bool TryDailyChat(PlanetData p)
        {
            if (lastTalkDay.TryGetValue(p, out int day) && day == Clock.Day) return false;
            lastTalkDay[p] = Clock.Day;
            AddFriendship(p, 1);
            return true;
        }

        // ---------------- Pricing ----------------

        public SaleQuote Quote(PlanetData planet, PlantKey key, bool communityHub)
        {
            var q = new SaleQuote();
            PlantData plant = key.Plant;

            if (communityHub) { q.Kind = SaleKind.CommunityHub; q.Multiplier = Db.CommunityHubMultiplier; }
            else if (planet.IsNative(plant)) { q.Kind = SaleKind.Native; q.Multiplier = Db.NativeMultiplier; }
            else if (planet.Craves(plant)) { q.Kind = SaleKind.Craved; q.Multiplier = Db.CravedMultiplier; q.FriendshipPerItem = 2; }
            else { q.Kind = SaleKind.OffWorld; q.Multiplier = Db.OffWorldMultiplier; q.FriendshipPerItem = 1; }

            float price = plant.BaseValue * q.Multiplier * Db.MutationValue(key.Mutation);
            if (!communityHub && Clock.IsFestival(planet) && plant.Element == planet.FestivalElement)
            {
                q.FestivalBonus = true;
                price *= Db.FestivalBonus;
            }
            if (key.Mutation != Mutation.None) q.FriendshipPerItem += 1;
            q.PricePerItem = Mathf.Max(1, Mathf.RoundToInt(price));
            return q;
        }

        // ---------------- Requests ----------------

        public PlanetRequest GetRequest(PlanetData p)
        {
            if (p == null || p.IsHollowCore) return null;
            if (!requests.TryGetValue(p, out PlanetRequest r) || r.Day != Clock.Day)
            {
                r = GenerateRequest(p, Clock.Day);
                requests[p] = r;
            }
            return r;
        }

        public int RequestRewardPerItem(PlanetRequest r, Mutation m)
        {
            float price = r.Plant.BaseValue * Db.RequestMultiplier * Db.MutationValue(m) * (r.Weekly ? 1.5f : 1f);
            if (Clock.IsFestival(r.Planet) && r.Plant.Element == r.Planet.FestivalElement) price *= Db.FestivalBonus;
            return Mathf.Max(1, Mathf.RoundToInt(price));
        }

        private PlanetRequest GenerateRequest(PlanetData p, int day)
        {
            // Ask for plants the player can actually get: base plants, or hybrids they've discovered.
            var candidates = new List<PlantData>();
            foreach (PlantData plant in Db.Plants)
            {
                if (plant == null || plant.IsStarSeed || p.IsNative(plant)) continue;
                if (!plant.IsHybrid || Game.Instance.Inventory.HasDiscovered(plant)) candidates.Add(plant);
            }
            if (candidates.Count == 0) return new PlanetRequest { Planet = p, Plant = Db.StarterSeed, Quantity = 1, Day = day, Completed = true };

            bool weekly = day % 7 == 0;
            PlantData pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            int qty = weekly ? UnityEngine.Random.Range(3, 6) : UnityEngine.Random.Range(1, pick.IsHybrid ? 3 : 4);
            return new PlanetRequest { Planet = p, Plant = pick, Quantity = qty, Day = day, Weekly = weekly };
        }

        // ---------------- New day ----------------

        private void OnNewDay(int day)
        {
            Hud.Toast($"Day {day} begins. New alien requests are posted{(day % 7 == 0 ? " (WEEKLY requests pay extra!)" : "")}.", Hud.Lavender);

            foreach (PlanetData p in Db.Planets)
            {
                if (p == null || p.IsHollowCore) continue;
                requests[p] = GenerateRequest(p, day);

                if (Clock.IsFestival(p))
                    Hud.Toast($"Today is {p.FestivalName} on {p.PlanetName}! {p.FestivalElement} plants pay extra, friendship x2.", Hud.Gold);

                if (GetLeaf(p) >= 5) SendCarePackage(p);
            }
            Changed?.Invoke();
        }

        private void SendCarePackage(PlanetData p)
        {
            var mailbox = Game.Instance.Mailbox;
            if (mailbox == null) return;

            PlantData seed = p.NativeSeeds.Count > 0 ? p.NativeSeeds[UnityEngine.Random.Range(0, p.NativeSeeds.Count)] : null;
            int credits = UnityEngine.Random.Range(15, 40);
            mailbox.Deliver($"A care package from your {p.SpeciesName} friends on {p.PlanetName}!", new PlantKey(seed), 2, credits);

            // Sometimes they tuck in a rare surprise.
            if (p.RareSeed != null && UnityEngine.Random.value < 0.35f)
                mailbox.Deliver(null, new PlantKey(p.RareSeed), 1, 0);
        }

        // ---------------- Barter ----------------

        public bool IsBarterDone(string id) => completedBarters.Contains(id);
        public void MarkBarterDone(string id) { completedBarters.Add(id); Changed?.Invoke(); }

        // ---------------- Save / Load ----------------

        public void Capture(SaveData d)
        {
            d.friendship.Clear();
            foreach (var pair in points) d.friendship.Add(new FriendSave { planet = pair.Key.Id, points = pair.Value });

            d.requests.Clear();
            foreach (PlanetRequest r in requests.Values)
                if (r.Plant != null)
                    d.requests.Add(new RequestSave { planet = r.Planet.Id, plant = r.Plant.Id, qty = r.Quantity, day = r.Day, weekly = r.Weekly, completed = r.Completed });

            d.completedBarters = new List<string>(completedBarters);
        }

        public void Restore(SaveData d)
        {
            points.Clear();
            requests.Clear();
            completedBarters.Clear();

            foreach (FriendSave f in d.friendship)
            {
                PlanetData p = Db.FindPlanet(f.planet);
                if (p != null) points[p] = f.points;
            }
            foreach (RequestSave s in d.requests)
            {
                PlanetData p = Db.FindPlanet(s.planet);
                PlantData plant = Db.FindPlant(s.plant);
                if (p != null && plant != null)
                    requests[p] = new PlanetRequest { Planet = p, Plant = plant, Quantity = s.qty, Day = s.day, Weekly = s.weekly, Completed = s.completed };
            }
            if (d.completedBarters != null) completedBarters.UnionWith(d.completedBarters);
            Changed?.Invoke();
        }

        /// <summary>Dev cheat: jump every planet to its next leaf.</summary>
        public void DevAddLeafEverywhere()
        {
            foreach (PlanetData p in Db.Planets)
            {
                if (p == null || p.IsHollowCore) continue;
                int leaf = GetLeaf(p);
                if (leaf >= 5) continue;
                int need = Db.PointsForLeaf(leaf + 1) - GetPoints(p);
                int oldLeaf = leaf;
                points[p] = GetPoints(p) + need;
                for (int l = oldLeaf + 1; l <= GetLeaf(p); l++) OnLeafUp(p, l);
            }
            Changed?.Invoke();
        }
    }
}
