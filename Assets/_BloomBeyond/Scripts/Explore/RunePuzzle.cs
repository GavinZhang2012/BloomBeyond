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
    /// <summary>
    /// A RUNE PUZZLE: rune stones you hit (J, K or E) in the order carved on a nearby tablet. Right order: the
    /// vault chest unlocks. Wrong stone: they all go dark and you start again.
    /// </summary>
    public class RunePuzzle : MonoBehaviour
    {
        [SerializeField] private RuneStone[] stones = new RuneStone[0];
        [SerializeField] private int[] order = new int[0];
        [SerializeField] private TreasureChest vault;
        [SerializeField] private string saveId = "runes";
        private int step;
        private bool solved;

        public void Setup(RuneStone[] s, int[] o, TreasureChest chest, string id)
        {
            stones = s; order = o; vault = chest; saveId = id;
            foreach (RuneStone r in stones) r.Puzzle = this;
        }

        private void Start()
        {
            solved = ActKit.Done(saveId);
            foreach (RuneStone r in stones) { r.Puzzle = this; if (solved) r.Light(true); }
            if (solved && vault != null) vault.Unlock();
        }

        public void Pressed(RuneStone stone)
        {
            if (solved) return;
            int index = Array.IndexOf(stones, stone);
            if (step < order.Length && order[step] == index)
            {
                stone.Light(true);
                step++;
                Sfx.Play(SfxType.Chime, 0.5f, 0.8f + step * 0.15f);
                if (step >= order.Length)
                {
                    solved = true;
                    ActKit.First(saveId);
                    Hud.Toast("The runes blaze! Something unlocked nearby...", Hud.Gold);
                    if (vault != null) vault.Unlock();
                }
                return;
            }
            // Wrong: reset.
            step = 0;
            foreach (RuneStone r in stones) r.Light(false);
            Sfx.Play(SfxType.Hurt, 0.3f, 0.7f);
            Hud.Toast("The runes go dark. Check the tablet for the order.", Hud.Coral);
        }
    }
}
