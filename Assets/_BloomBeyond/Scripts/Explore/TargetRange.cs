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
    public class TargetRange : MonoBehaviour
    {
        [SerializeField] private KiTarget[] targets = new KiTarget[0];
        [SerializeField] private int reward = 12;
        [SerializeField] private string saveId = "targets";
        [SerializeField] private string title = "Ki target range";

        public void Setup(KiTarget[] t, int coins, string id, string name)
        {
            targets = t; reward = coins; saveId = id; title = name;
            foreach (KiTarget k in targets) k.Range = this;
        }

        private void Start() { foreach (KiTarget k in targets) if (k != null) k.Range = this; }

        public void Hit()
        {
            int lit = 0;
            foreach (KiTarget k in targets) if (k != null && k.Lit) lit++;
            Hud.Toast($"{title}: {lit}/{targets.Length}", Hud.Sky);
            if (lit >= targets.Length && ActKit.First(saveId)) ActKit.Pay(reward, title + " cleared!");
        }
    }
}
