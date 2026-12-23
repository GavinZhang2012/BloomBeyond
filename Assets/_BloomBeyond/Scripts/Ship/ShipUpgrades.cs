using System;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Player;
using BloomBeyond.Save;
using BloomBeyond.UI;

namespace BloomBeyond.Ship
{
    /// <summary>
    /// Everything your ship owns: bought upgrades, decorations (bought or gifted by aliens),
    /// barter-only tools, and the current hull paint. Ship objects (DecorSpot, HullPaint) read this.
    /// </summary>
    public class ShipUpgrades : MonoBehaviour
    {
        private readonly HashSet<string> owned = new HashSet<string>();
        private readonly HashSet<string> decor = new HashSet<string>();
        private readonly HashSet<string> tools = new HashSet<string>();
        private string hullPaintId;

        public event Action Changed;

        public IReadOnlyCollection<string> OwnedDecor => decor;
        public IReadOnlyCollection<string> OwnedTools => tools;

        private void Start() => Refresh();

        // ---------------- Queries ----------------

        public bool Owns(UpgradeData u) => u != null && owned.Contains(u.Id);
        public bool HasAutoWaterers => OwnsKind(UpgradeKind.AutoWaterer);
        public bool HasSmartLights => OwnsKind(UpgradeKind.SmartLights);
        public bool HasDecor(string id) => !string.IsNullOrEmpty(id) && decor.Contains(id);
        public bool HasTool(string id) => !string.IsNullOrEmpty(id) && tools.Contains(id);

        private bool OwnsKind(UpgradeKind kind)
        {
            if (Game.Db == null) return false;
            foreach (UpgradeData u in Game.Db.Upgrades)
                if (u != null && u.Kind == kind && owned.Contains(u.Id)) return true;
            return false;
        }

        public bool CanBuy(UpgradeData u, PlayerProgress progress, out string reason)
        {
            reason = null;
            if (Owns(u)) { reason = "already owned"; return false; }
            if (progress.GardenerLevel < u.RequiredLevel) { reason = $"needs Gardener Level {u.RequiredLevel}"; return false; }
            if (u.Prerequisite != null && !Owns(u.Prerequisite)) { reason = $"needs {u.Prerequisite.DisplayName} first"; return false; }
            if (progress.Credits < u.Cost) { reason = $"need {u.Cost - progress.Credits} more credits"; return false; }
            return true;
        }

        // ---------------- Changes ----------------

        public bool TryBuy(UpgradeData u, PlayerProgress progress)
        {
            if (!CanBuy(u, progress, out string reason))
            {
                Hud.Toast($"Can't buy {u.DisplayName}: {reason}.", Hud.Coral);
                Sfx.Play(SfxType.Error);
                return false;
            }
            progress.TrySpend(u.Cost);
            owned.Add(u.Id);
            if (!string.IsNullOrEmpty(u.UnlockId)) decor.Add(u.UnlockId);
            if (u.Kind == UpgradeKind.HullPaint) hullPaintId = u.Id;

            Hud.Toast($"Installed: {u.DisplayName}!", Hud.Gold);
            Sfx.Play(SfxType.LevelUp);
            Refresh();
            return true;
        }

        /// <summary>Adds a decoration (alien gift, barter, trophy). Returns false if already owned.</summary>
        public bool GrantDecor(string id, string displayName)
        {
            if (string.IsNullOrEmpty(id) || !decor.Add(id)) return false;
            Hud.Toast($"New ship decoration: {displayName}! (It's on your ship now.)", Hud.Gold);
            Refresh();
            return true;
        }

        public bool GrantTool(string id)
        {
            if (string.IsNullOrEmpty(id) || !tools.Add(id)) return false;
            Hud.Toast($"New tool: {ToolIds.NameOf(id)}!", Hud.Gold);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Turns ship decorations / wings / paint on to match what you own.</summary>
        public void Refresh()
        {
            // FindObjectsInactive.Include also finds switched-off objects.
            foreach (DecorSpot spot in FindObjectsByType<DecorSpot>(FindObjectsInactive.Include))
                spot.Apply(HasDecor(spot.DecorId));

            UpgradeData paint = Game.Db != null && !string.IsNullOrEmpty(hullPaintId) ? Game.Db.FindUpgrade(hullPaintId) : null;
            foreach (HullPaint hull in FindObjectsByType<HullPaint>(FindObjectsInactive.Include))
                hull.Apply(paint != null ? paint.PaintColor : (Color?)null);

            Changed?.Invoke();
        }

        // ---------------- Save / Load ----------------

        public void Capture(SaveData d)
        {
            d.upgrades = new List<string>(owned);
            d.decor = new List<string>(decor);
            d.tools = new List<string>(tools);
            d.hullPaint = hullPaintId;
        }

        public void Restore(SaveData d)
        {
            owned.Clear(); decor.Clear(); tools.Clear();
            if (d.upgrades != null) owned.UnionWith(d.upgrades);
            if (d.decor != null) decor.UnionWith(d.decor);
            if (d.tools != null) tools.UnionWith(d.tools);
            hullPaintId = d.hullPaint;
            Refresh();
        }
    }
}
