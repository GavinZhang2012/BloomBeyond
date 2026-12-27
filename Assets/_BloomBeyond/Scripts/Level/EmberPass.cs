using System.Collections;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// Cinder-4's Ember Pass: a 2D side fight in the middle of the canyon, reached past the Scorch Pit.
    /// The Magma Beetle "hatched" a slag golem, CLINKER, out of cooled lava to guard the only tunnel through.
    ///   1. A wave of magma slimes.
    ///   2. A second, bigger wave (with a Big Magma Slime).
    ///   3. Clinker: a hulking golem in a SLAG SHELL. J and K clank off; L (Vanish Strike) cracks it, and
    ///      then he can be hurt (he charges after a red glow, then pants, like Mudjaw).
    ///   4. The pass is clear (story flag "1-2:emberpass"): the exit leads back to the canyon past the slag wall.
    /// Losing is never a game over: you respawn before the fight you lost (beaten foes stay beaten).
    /// </summary>
    public class EmberPass : MonoBehaviour
    {
        public const string DoneFlag = "1-2:emberpass";
        public const string Clinker = "Clinker";

        [SerializeField] private PlayerController2D player;
        [SerializeField] private AmbushGate[] waves = new AmbushGate[0];
        [SerializeField] private Transform[] waveRespawns = new Transform[0];
        [SerializeField] private AmbushGate bossGate;
        [SerializeField] private BogBrute clinker;
        [SerializeField] private Hurtbox clinkerShell;
        [Tooltip("The slag plates on Clinker's back: they fall off when L cracks the shell.")]
        [SerializeField] private GameObject shellVisual;
        [SerializeField] private Transform bossRespawn;
        [SerializeField] private GameObject exitDoor;

        public bool Busy { get; private set; }
        public bool Won { get; private set; }
        public bool ShellCracked { get; private set; }
        public int ShellClanks { get; private set; }
        public AmbushGate[] Waves => waves;
        public AmbushGate BossGate => bossGate;
        public BogBrute ClinkerBrute => clinker;
        public Hurtbox ClinkerShell => clinkerShell;
        public Door2D ExitDoor => exitDoor != null ? exitDoor.GetComponent<Door2D>() : null;

        private bool retrying;
        private float nextShellHintAt;

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = false;
            flow.Data.lastLevel = "1-2";
            player.Health.SetMax(flow.MaxHearts);
            Hud.TrackPlayer(player.Health);
            Hud.TrackGauge(player.GetComponent<PlayerCombat>().Gauge);
            Hud.ShowSkills(true);
            Hud.ShowCounters(true);
            Hud.ShowControls(ArenaManager.ControlsHint(), 14f);
            player.Health.Died += OnPlayerDied;

            if (StoryFlags.Has(DoneFlag))
            {
                // Already won (a revisit): everything's beaten, the way back is open.
                foreach (AmbushGate g in waves) g.Disarm();
                bossGate.Disarm();
                Won = true;
                if (exitDoor != null) exitDoor.SetActive(true);
                Hud.SetObjective("The Ember Pass is clear. Head back to the canyon →");
                return;
            }

            if (exitDoor != null) exitDoor.SetActive(false);
            bossGate.Triggered += () => StartCoroutine(BossIntro());
            bossGate.Cleared += () => StartCoroutine(Victory());
            if (clinkerShell != null)
            {
                clinkerShell.Blocked += OnShellBlocked;
                clinkerShell.ArmorBroken += OnShellCracked;
            }
            Hud.Banner("THE EMBER PASS", "Cinder-4  ·  the tunnel through the canyon", 2.4f, Hud.Coral);
            Hud.SetObjective("Fight your way through the Ember Pass →");
            StartCoroutine(Intro());
        }

        private IEnumerator Intro()
        {
            yield return new WaitForSeconds(1.4f);
            yield return Say(Galaxy.GalaxyMap.Pip, Hud.Sky, new[]
            {
                "We made it past the Scorch Pit! This tunnel cuts right through the middle of the canyon.",
                "Uh-oh. Something's bubbling in here. Lots of somethings. Get ready!",
            });
        }

        // ---------------- Clinker ----------------

        private IEnumerator BossIntro()
        {
            Busy = true;
            yield return null;   // (The gate writes its own objective this frame.)
            float wait = 0f;
            while (!clinker.gameObject.activeInHierarchy && wait < 2f) { wait += Time.deltaTime; yield return null; }
            clinker.Freeze();
            Hud.TrackBoss(clinker.Health, "CLINKER (THE SLAG GOLEM)");
            Hud.Banner("CLINKER", "The Magma Beetle's slag golem", 2f, Hud.Coral);
            ArenaCamera.Shake(0.3f, 0.3f);
            Sfx.Play(SfxType.Roar, 0.7f, 0.6f);
            yield return Say(Clinker, Hud.Coral, new[]
            {
                "GRRRNNND... Little... sprout.",
                "Beetle... made Clinker... from cooled lava. Beetle says... NOBODY... passes.",
                "Clinker... is ROCK. Rock... does not... break.",
            });
            yield return Say(Galaxy.GalaxyMap.Pip, Hud.Sky, new[]
            {
                "Rock, huh? Then use the move the rock nomads taught you!",
                "J and K will bounce off that slag shell. Crack it open with L, THEN let him have it!",
            });
            clinker.Resume();
            Hud.SetObjective("Crack Clinker's slag shell with L, then beat him");
            Busy = false;
        }

        private void OnShellBlocked()
        {
            ShellClanks++;
            if (Time.time < nextShellHintAt) return;
            nextShellHintAt = Time.time + 5f;
            Hud.Toast("CLANK! The slag shell is too tough. Use L (Vanish Strike)!", Hud.Gold);
        }

        private void OnShellCracked()
        {
            ShellCracked = true;
            if (shellVisual != null) shellVisual.SetActive(false);
            Hud.Toast("The slag shell cracked! Now hit him!", Hud.Gold);
            Hud.SetObjective("Beat Clinker!");
            Sfx.Play(SfxType.Break, 0.7f, 0.7f);
            ArenaCamera.Shake(0.4f, 0.3f);
            clinker.GetComponent<IStunnable>()?.Stun(1.6f);
            Hud.Pip("Yes! He's soft now. Go go go!", 3f);
        }

        private IEnumerator Victory()
        {
            Busy = true;
            Won = true;
            Hud.TrackBoss(null, null);
            StoryFlags.Set(DoneFlag);
            GameFlow.Instance.Save();
            Hud.Banner("THE EMBER PASS IS CLEAR!", "Clinker crumbles into gravel", 3f, Hud.Gold);
            Sfx.Play(SfxType.Victory, 0.6f);
            yield return new WaitForSeconds(1.6f);
            if (exitDoor != null) exitDoor.SetActive(true);
            yield return Say(Galaxy.GalaxyMap.Pip, Hud.Sky, new[]
            {
                "Ha! Rock does not break? Rock just did!",
                "The exit leads back into the canyon, past the slag wall. Two more boulders, then the Beetle itself.",
            });
            Hud.SetObjective("Head back to the canyon →");
            Busy = false;
        }

        // ---------------- Losing: never a game over ----------------

        private void OnPlayerDied()
        {
            if (!retrying && !Won) StartCoroutine(Retry());
        }

        private IEnumerator Retry()
        {
            retrying = true;
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = true;
            Hud.Banner("KNOCKED OUT", "Shake it off and try again!", 1.4f, Hud.Coral);
            yield return new WaitForSecondsRealtime(1.3f);
            Hud.FadeTo(1f, 0.35f);
            yield return new WaitForSecondsRealtime(0.45f);

            foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            Transform at = waveRespawns.Length > 0 ? waveRespawns[0] : null;
            for (int i = 0; i < waves.Length; i++)
            {
                if (waves[i].State == AmbushGate.GateState.Fighting) { waves[i].ResetGate(); at = waveRespawns[i]; }
                else if (waves[i].State == AmbushGate.GateState.Cleared && i + 1 < waveRespawns.Length) at = waveRespawns[i + 1];
            }
            if (bossGate.State != AmbushGate.GateState.Waiting || AllWavesCleared())
            {
                if (bossGate.State == AmbushGate.GateState.Fighting) bossGate.ResetGate();
                if (clinker.Health != null) clinker.ResetBrute();   // (Null if he never woke up.)
                if (clinkerShell != null) clinkerShell.Armored = true;   // The shell grows back.
                if (shellVisual != null) shellVisual.SetActive(true);
                ShellCracked = false;
                Hud.TrackBoss(null, null);
                Busy = false;
                at = bossRespawn;
            }
            if (at != null) player.Teleport(at.position, 1);
            player.Health.ResetHealth();

            Hud.FadeTo(0f, 0.35f);
            yield return new WaitForSecondsRealtime(0.3f);
            flow.InputLocked = false;
            retrying = false;
        }

        private bool AllWavesCleared()
        {
            foreach (AmbushGate g in waves) if (g.State != AmbushGate.GateState.Cleared) return false;
            return true;
        }

        private static IEnumerator Say(string speaker, Color color, string[] lines)
        {
            bool done = false;
            Dialogue.Play(speaker, color, lines, () => done = true);
            while (!done) yield return null;
        }
    }
}
