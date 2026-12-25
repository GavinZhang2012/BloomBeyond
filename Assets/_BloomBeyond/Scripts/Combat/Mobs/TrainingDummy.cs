using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Mobs
{
    /// <summary>
    /// A practice target for the test room. It never attacks and fills back up after being "beaten".
    /// With an armored shell it shows off the L heavy: other attacks clank, L cracks the shell off
    /// (the same rule the Cinder Crab will use), and the shell grows back when it resets.
    /// </summary>
    public class TrainingDummy : Mob
    {
        [Header("Dummy")]
        [Tooltip("Optional: the shell's model. Hidden when X cracks it.")]
        [SerializeField] private GameObject shell;
        [SerializeField] private Hurtbox hurtbox;
        [SerializeField] private float resetDelay = 1.2f;
        [Tooltip("Swap the post-and-sack placeholder for the code-built training drone.")]
        [SerializeField] private bool droneRig = true;

        private bool startArmored;

        protected override void Awake()
        {
            base.Awake();
            if (hurtbox == null) hurtbox = GetComponentInChildren<Hurtbox>();
            startArmored = hurtbox != null && hurtbox.Armored;
            if (droneRig)
            {
                Rigs.DummyRig rig = Rigs.DummyRig.Build(visual, Health, startArmored || shell != null);
                if (rig != null)
                {
                    shell = rig.Shell;   // The drone's armor plates are the shell L cracks off now.
                    GetComponent<HitFlash>()?.Refresh();
                }
            }
            if (hurtbox != null) hurtbox.ArmorBroken += OnShellBroken;
            Health.Died += () => StartCoroutine(Refill());
        }

        protected override void Think() { }

        protected override bool VanishOnDeath => false;

        private void OnShellBroken()
        {
            if (shell != null) shell.SetActive(false);
            Sfx.Play(SfxType.Break, 0.7f);
            Hud.Toast("Shell cracked!", Hud.Gold);
        }

        private IEnumerator Refill()
        {
            if (visual != null) visual.gameObject.SetActive(false);   // "Knocked down."
            yield return new WaitForSeconds(resetDelay);
            if (visual != null) visual.gameObject.SetActive(true);
            Health.ResetHealth();
            squash = new Vector2(0.7f, 1.3f);   // Pops back up.
            if (hurtCollider != null) hurtCollider.enabled = true;
            if (startArmored && hurtbox != null) hurtbox.Armored = true;
            if (shell != null) shell.SetActive(true);
        }
    }
}
