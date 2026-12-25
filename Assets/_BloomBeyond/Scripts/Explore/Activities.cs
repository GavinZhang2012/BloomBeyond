using System;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    // =====================================================================================================
    // The planet ACTIVITIES. Each is self-contained: the editor builder places an empty object with the
    // component and its settings; the component builds its own look at runtime (so nothing needs prefabs).
    // =====================================================================================================

    internal static class ActKit
    {
        private static ExplorePlayer cached;

        public static ExplorePlayer Player
        {
            get
            {
                if (cached == null) cached = UnityEngine.Object.FindAnyObjectByType<ExplorePlayer>();
                return cached;
            }
        }

        public static void Pay(int coins, string why)
        {
            GameFlow flow = GameFlow.Instance;
            if (flow == null || coins <= 0) return;
            flow.Data.coins += coins;
            flow.Save();
            Hud.Toast($"{why}  +{coins} coins", Hud.Gold);
            Sfx.Play(SfxType.Coin, 0.6f);
        }

        /// <summary>Saved once-only flag (chests, first clears). True the first time.</summary>
        public static bool First(string id)
        {
            GameFlow flow = GameFlow.Instance;
            if (flow == null || string.IsNullOrEmpty(id)) return true;
            if (flow.IsCollected(id)) return false;
            flow.Data.collected.Add(id);
            flow.Save();
            return true;
        }

        public static bool Done(string id) => GameFlow.Instance != null && !string.IsNullOrEmpty(id) && GameFlow.Instance.IsCollected(id);

        public static readonly PrimitiveType S = PrimitiveType.Sphere, C = PrimitiveType.Capsule, B = PrimitiveType.Cube, Y = PrimitiveType.Cylinder;
    }
}
