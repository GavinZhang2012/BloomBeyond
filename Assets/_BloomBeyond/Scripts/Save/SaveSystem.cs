using System;
using System.IO;
using UnityEngine;
using BloomBeyond.Breeding;
using BloomBeyond.Core;
using BloomBeyond.Farming;
using BloomBeyond.UI;
using BloomBeyond.World;

namespace BloomBeyond.Save
{
    /// <summary>
    /// Saves the whole game to a JSON file and loads it back.
    /// Where? Application.persistentDataPath (Godot: "user://"). On Windows that's
    /// %USERPROFILE%\AppData\LocalLow\&lt;company&gt;\&lt;product&gt;\bloombeyond_save.json
    ///
    /// Autosaves every minute, after every trip, and when you quit.
    /// F5 = save now, F9 = load, F10 (dev) = delete the save and restart.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        [SerializeField, Min(10f)] private float autosaveSeconds = 60f;
        private const string FileName = "bloombeyond_save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        public static bool HasSave => File.Exists(SavePath);

        private float timer;
        private bool loaded;

        private void Update()
        {
            timer += Time.deltaTime;
            if (timer >= autosaveSeconds && loaded && !Game.Instance.InputLocked)
            {
                timer = 0f;
                Save();
            }
        }

        private void OnApplicationQuit()
        {
            if (loaded) Save();
        }

        /// <summary>Loads the save if there is one. Returns false for a brand new game.</summary>
        public bool LoadOrNewGame()
        {
            loaded = true;
            return HasSave && Load();
        }

        public void Save()
        {
            try
            {
                Game g = Game.Instance;
                var d = new SaveData { savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
                g.Progress.Capture(d);
                g.Inventory.Capture(d);
                g.Upgrades.Capture(d);
                g.Reputation.Capture(d);
                g.Clock.Capture(d);
                g.Travel.Capture(d);
                if (g.Mailbox != null) g.Mailbox.Capture(d);

                foreach (PlanterPot pot in FindObjectsByType<PlanterPot>(FindObjectsInactive.Include))
                    d.pots.Add(pot.Capture());

                CrossBreeder breeder = FindAnyObjectByType<CrossBreeder>(FindObjectsInactive.Include);
                if (breeder != null) breeder.Capture(d);
                d.endingComplete = g.EndingComplete;

                File.WriteAllText(SavePath, JsonUtility.ToJson(d, true));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Bloom Beyond] Save failed: {e}");
            }
        }

        public bool Load()
        {
            if (!HasSave) return false;
            SaveData d;
            try
            {
                d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Bloom Beyond] Could not read the save file, starting fresh. {e.Message}");
                return false;
            }
            if (d == null) return false;

            Game g = Game.Instance;
            // Upgrades first, so Biodome Wings (and their pots) are switched on before pots load.
            g.Upgrades.Restore(d);
            g.Progress.Restore(d);
            g.Inventory.Restore(d);
            g.Clock.Restore(d);
            g.Reputation.Restore(d);
            if (g.Mailbox != null) g.Mailbox.Restore(d);

            foreach (PlanterPot pot in FindObjectsByType<PlanterPot>(FindObjectsInactive.Include))
            {
                PotSave s = d.pots.Find(p => p.id == pot.PotId);
                if (s != null) pot.Restore(s);
            }

            CrossBreeder breeder = FindAnyObjectByType<CrossBreeder>(FindObjectsInactive.Include);
            if (breeder != null) breeder.Restore(d);

            g.EndingComplete = d.endingComplete;
            if (d.endingComplete)
            {
                HollowCorePedestal pedestal = FindAnyObjectByType<HollowCorePedestal>(FindObjectsInactive.Include);
                if (pedestal != null) pedestal.ShowCompleted();
            }

            g.Travel.Restore(d);
            return true;
        }

        public void DeleteSave()
        {
            if (HasSave) File.Delete(SavePath);
            loaded = false;   // Don't autosave over the deletion before the scene reloads.
            Hud.Toast("Save deleted.", Hud.Coral);
        }
    }
}
