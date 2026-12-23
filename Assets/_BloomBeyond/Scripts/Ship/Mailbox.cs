using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.Save;
using BloomBeyond.UI;

namespace BloomBeyond.Ship
{
    /// <summary>
    /// The ship mailbox. Best Friend (Leaf 5) planets send daily care packages here.
    /// Press E to collect everything.
    /// </summary>
    public class Mailbox : MonoBehaviour, IInteractable
    {
        [Tooltip("Shown while there's mail waiting (a raised flag / glowing light).")]
        [SerializeField] private GameObject mailIndicator;

        private readonly Dictionary<PlantKey, int> seeds = new Dictionary<PlantKey, int>();
        private readonly List<string> notes = new List<string>();
        private int credits;

        public bool HasMail => seeds.Count > 0 || credits > 0 || notes.Count > 0;

        private void Start() => UpdateIndicator();

        public void Deliver(string note, PlantKey seed, int seedCount, int creditAmount)
        {
            if (seed.IsValid && seedCount > 0)
                seeds[seed] = (seeds.TryGetValue(seed, out int c) ? c : 0) + seedCount;
            credits += Mathf.Max(0, creditAmount);
            if (!string.IsNullOrEmpty(note)) notes.Add(note);
            UpdateIndicator();
        }

        public string GetPrompt(PlayerInteractor player) =>
            HasMail ? $"[E] Open your mail ({notes.Count} package{(notes.Count == 1 ? "" : "s")})" : "Mailbox: empty. Best Friends send care packages here";

        public void Interact(PlayerInteractor player)
        {
            if (!HasMail) return;
            foreach (string note in notes) Hud.Toast(note, Hud.Lavender);
            foreach (var pair in seeds)
            {
                player.Inventory.AddSeeds(pair.Key, pair.Value);
                Hud.Toast($"+{pair.Value} {pair.Key.DisplayName} seed{(pair.Value == 1 ? "" : "s")}", Hud.Mint);
            }
            if (credits > 0)
            {
                player.Progress.AddCredits(credits);
                Hud.Toast($"+{credits} credits", Hud.Gold);
            }
            seeds.Clear();
            notes.Clear();
            credits = 0;
            Sfx.Play(SfxType.Mail);
            UpdateIndicator();
        }

        private void UpdateIndicator()
        {
            if (mailIndicator != null) mailIndicator.SetActive(HasMail);
        }

        public void Capture(SaveData d)
        {
            d.mailSeeds.Clear();
            foreach (var pair in seeds)
                d.mailSeeds.Add(new StackSave { plant = pair.Key.Plant.Id, mutation = (int)pair.Key.Mutation, count = pair.Value });
            d.mailCredits = credits;
            d.mailNotes = new List<string>(notes);
        }

        public void Restore(SaveData d)
        {
            seeds.Clear();
            notes.Clear();
            foreach (StackSave s in d.mailSeeds)
            {
                PlantData p = Game.Db.FindPlant(s.plant);
                if (p != null && s.count > 0) seeds[new PlantKey(p, (Mutation)s.mutation)] = s.count;
            }
            credits = d.mailCredits;
            if (d.mailNotes != null) notes.AddRange(d.mailNotes);
            UpdateIndicator();
        }
    }
}
