using System.Collections;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Mobs;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// Glimmermarsh's cold open: the very first landing on World 1-1.
    ///   1. Explore: the botanist lands with NO attacks (only move and jump).
    ///   2. Ambush: Mudjaw, the Marsh-Toad Bandit's enforcer, attacks. He can't be beaten and the player can't
    ///      fight back. The loss is scripted: he gets angrier, then belly-flops onto them (within ~12 s).
    ///   3. Rescue: a cloaked stranger (Corvus) lands between them. Mudjaw charges him and gets knocked clean
    ///      out of the swamp with one blow. Corvus takes the botanist to a training clearing.
    ///   4. Training: Corvus points out the HUD (arrows at the hearts, the moves, the Bloom Energy bar) and
    ///      SHOWS each move before the player copies it: J on a dummy, J to reflect a Spit-Frog bubble,
    ///      Shift (Flash-Step) three times, hold I to charge Bloom Energy, K on three seed pods.
    ///   5. Real fights: a wave of swamp critters, then a rematch with Mudjaw (beatable now).
    ///   6. Corvus sends the botanist after the Marsh-Toad Bandit's Power Core, leaves a dark feather,
    ///      and the path into the frog village (the Glimmermarsh planet stage) opens.
    /// J and K are only saved as unlocked at the very end (StoryFlags.TrainingDone); until then
    /// PlayerSkills.Forced decides what works. Quitting midway resumes at the training clearing.
    /// </summary>
    public class ColdOpen : MonoBehaviour
    {
        public enum Phase { Explore, Ambush, Rescue, LessonRush, LessonReflect, LessonDash, LessonCharge, LessonShot, Waves, Rematch, Farewell, Done }

        [Header("Player")]
        [SerializeField] private PlayerController2D player;

        [Header("1-3: the ambush and the rescue")]
        [SerializeField] private AmbushGate ambushGate;
        [SerializeField] private BogBrute ambushBrute;
        [SerializeField] private Transform corvus;
        [SerializeField] private Transform corvusVisual;
        [SerializeField] private WorldLabel corvusLabel;

        [Header("4: the training clearing")]
        [SerializeField] private Transform clearingSpawn;
        [SerializeField] private Transform corvusTeachSpot;
        [SerializeField] private Health dummy;
        [SerializeField] private SpitFrog lessonFrog;
        [SerializeField] private Health[] seedPods;

        [Header("5: real fights")]
        [SerializeField] private AmbushGate waveGate;
        [SerializeField] private Transform waveRespawn;
        [SerializeField] private AmbushGate rematchGate;
        [SerializeField] private BogBrute rematchBrute;
        [SerializeField] private Transform rematchRespawn;

        [Header("6: farewell")]
        [SerializeField] private Transform corvusFarewellSpot;
        [SerializeField] private GameObject feather;
        [SerializeField] private GameObject exitDoor;
        [SerializeField] private Material puffMaterial;

        public const string Speaker = "Corvus";
        public const string Mudjaw = "Mudjaw";
        public const int DummyHitsNeeded = 6;
        public const int DashesNeeded = 3;

        public Phase Current { get; private set; } = Phase.Explore;
        public int DummyHits { get; private set; }
        public int PodsLeft { get; private set; }
        public int Dashes { get; private set; }
        /// <summary>True while Corvus is showing a move (the automated test waits for it).</summary>
        public bool Demoing { get; private set; }
        /// <summary>True once Mudjaw has been knocked flying by Corvus.</summary>
        public bool MudjawLaunched { get; private set; }
        public bool Reflected { get; private set; }
        /// <summary>Seconds since Mudjaw started attacking (0 before that, and after the ambush).</summary>
        public float AmbushSeconds => Current == Phase.Ambush && ambushStart > 0f && !Busy ? Time.time - ambushStart : 0f;
        public BogBrute AmbushBrute => ambushBrute;
        public BogBrute RematchBrute => rematchBrute;
        public Health Dummy => dummy;
        public SpitFrog LessonFrog => lessonFrog;
        public Health[] SeedPods => seedPods;
        public AmbushGate WaveGate => waveGate;
        public AmbushGate RematchGate => rematchGate;
        public GameObject Feather => feather;
        public Door2D ExitDoor => exitDoor != null ? exitDoor.GetComponent<Door2D>() : null;
        public bool Busy { get; private set; }

        private float ambushStart;
        private bool frogKilledInstead, retrying;
        private string corvusName = "???";

        // =====================================================================

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = false;
            PlayerSkills.Forced = new Skill[0];   // No attacks at all until Corvus teaches them.
            player.Health.SetMax(flow.MaxHearts);
            Hud.TrackPlayer(player.Health);
            Hud.TrackGauge(player.GetComponent<PlayerCombat>().Gauge);
            Hud.ShowSkills(true);
            Hud.ShowCounters(true);
            RefreshControls();

            corvus.gameObject.SetActive(false);
            if (feather != null) feather.SetActive(false);
            if (exitDoor != null) exitDoor.SetActive(false);
            ambushBrute.gameObject.SetActive(false);
            if (lessonFrog != null) lessonFrog.gameObject.SetActive(false);

            player.Health.Died += OnPlayerDied;
            ambushGate.Triggered += () => StartCoroutine(Ambush());
            waveGate.Cleared += () => StartCoroutine(AfterWaves());
            rematchGate.Triggered += () => StartCoroutine(RematchStart());
            rematchGate.Cleared += () => StartCoroutine(Farewell());

            // Quit during training last time? Pick up at the clearing (the ambush already happened).
            if (StoryFlags.Has(StoryFlags.ColdOpenDone)) StartCoroutine(Resume());
            else StartCoroutine(Landing());
        }

        private void OnDestroy()
        {
            PlayerSkills.Forced = null;   // Never leaks into another scene.
            Hud.ClearPointer();
        }

        private void RefreshControls() => Hud.ShowControls(ArenaManager.ControlsHint(), 14f);

        private void Update()
        {
            if (Current == Phase.Ambush && !Busy) UpdateAmbushPressure();
            // While teaching (not mid-demo), Corvus keeps turning to face the botanist.
            if (corvusVisual != null && corvus.gameObject.activeSelf && !Demoing && Current >= Phase.LessonRush && Current <= Phase.Farewell)
            {
                float dx = player.transform.position.x - corvus.position.x;
                if (Mathf.Abs(dx) > 0.3f)
                {
                    Quaternion want = Quaternion.Euler(0f, dx > 0f ? 120f : 240f, 0f);
                    corvusVisual.localRotation = Quaternion.RotateTowards(corvusVisual.localRotation, want, 720f * Time.deltaTime);
                }
            }
            if (feather != null && feather.activeSelf && Mathf.Abs(player.transform.position.x - feather.transform.position.x) < 1.2f)
            {
                feather.SetActive(false);
                StoryFlags.Set(StoryFlags.FeatherSeen);
                Sfx.Play(SfxType.Pickup, 0.4f, 0.8f);
                Hud.Pip("A feather... he must have dropped it. Dark as a storm cloud.", 4f);
            }
        }

        // =====================================================================
        // 1. Landing
        // =====================================================================

        private IEnumerator Landing()
        {
            Current = Phase.Explore;
            Hud.Banner("WORLD 1-1  ·  GLIMMERMARSH", "The glowing swamp", 2.4f, Hud.Mint);
            Hud.SetObjective("Explore the swamp →");
            yield return new WaitForSeconds(1.2f);
            yield return Say(Galaxy.GalaxyMap.Pip, Hud.Sky, new[]
            {
                "Touchdown! Glimmermarsh, the glowing swamp. My scanners say it's perfectly peaceful.",
                "Wait... you don't actually know any fighting moves, do you? Eh. It's a swamp. What's the worst that could happen?",
            });
        }

        // =====================================================================
        // 2. Ambush: a fight you can't win
        // =====================================================================

        private IEnumerator Ambush()
        {
            Current = Phase.Ambush;
            Busy = true;
            player.Health.Invincible = true;
            yield return null;   // (The gate writes its own objective this frame.)
            Hud.SetObjective("Survive! (You don't know any attacks yet)");

            ambushBrute.gameObject.SetActive(true);
            Puff(ambushBrute.transform.position + Vector3.up * 1f, 2f);
            ArenaCamera.Shake(0.35f, 0.3f);
            Sfx.Play(SfxType.Roar, 0.7f, 0.8f);
            yield return new WaitForSeconds(0.1f);
            ambushBrute.Freeze();
            yield return new WaitForSeconds(0.6f);
            Hud.Banner("MUDJAW", "The Marsh-Toad Bandit's enforcer", 2f, Hud.Coral);
            yield return Say(Mudjaw, Hud.Coral, new[]
            {
                "HRRRAAGH! Who's stomping around the boss's swamp?!",
                "A little weed in a tin can? The Marsh-Toad Bandit says NOBODY goes near his Power Core!",
                "Mudjaw's gonna flatten you!",
            });
            ambushBrute.Resume();
            player.Health.Invincible = false;
            Hud.Pip("You can't fight back! Jump over his charge!", 4f);
            ambushStart = Time.time;
            Busy = false;
        }

        /// <summary>He gets faster, then belly-flops: the loss always comes within ~12-20 seconds.</summary>
        private void UpdateAmbushPressure()
        {
            float t = Time.time - ambushStart;
            if (t > 6f && !ambushBrute.Enraged)
            {
                ambushBrute.Enraged = true;
                Hud.Pip("He's getting angrier! Keep moving!", 3f);
            }
            if (t > 12f && !ambushBrute.Pouncing && Mathf.Repeat(t - 12f, 4f) < Time.deltaTime * 1.5f) ambushBrute.Pounce();
            if (t > 20f && !player.Health.IsDead) player.Health.ForceDamage(player.Health.Current, Team.Enemy);   // Last resort.
        }

        private void OnPlayerDied()
        {
            if (Current == Phase.Ambush) StartCoroutine(Rescue());
            else if (!retrying) StartCoroutine(Retry());
        }

        // =====================================================================
        // 3. Rescue
        // =====================================================================

        private IEnumerator Rescue()
        {
            Current = Phase.Rescue;
            Busy = true;
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = true;
            ambushBrute.Freeze();
            Hud.SetObjective("");
            foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            yield return new WaitForSeconds(0.35f);   // The botanist hits the dirt...

            // ...and a cloaked figure flash-steps in between them right away, shoving Mudjaw back.
            float px = player.transform.position.x;
            int side = ambushBrute.transform.position.x >= px ? 1 : -1;
            if (px + side * 5f > 20f || px + side * 5f < 4f) side = -side;   // Keep everyone inside the brambles.
            Vector3 landAt = new Vector3(px + side * 2f, 0f, 0f);
            yield return ZipIn(landAt + Vector3.right * -side * 7f, landAt, side);
            Cinematics.Start(new CinematicRequest(CinematicKind.RescueArrival, corvus, ambushBrute.transform));
            ambushBrute.Warp(new Vector3(px + side * 5f, 0f, 0f), -side);
            Puff(new Vector3(px + side * 4f, 1f, 0f), 2.2f);
            ArenaCamera.Shake(0.35f, 0.25f);
            Sfx.Play(SfxType.Hit, 0.6f, 0.7f);
            TimeControl.HitStop(TimeControl.StopMedium);
            yield return new WaitForSeconds(0.5f);
            yield return Say(corvusName, Hud.Lavender, new[] { "...That's enough." });
            yield return Say(Mudjaw, Hud.Coral, new[] { "Wh-who are YOU supposed to be?!" });
            yield return Say(corvusName, Hud.Lavender, new[] { "Someone you don't want to meet twice. Run home to your toad." });
            yield return Say(Mudjaw, Hud.Coral, new[] { "Run? From a scrawny BIRD? Outta my WAY!" });
            yield return MudjawChargesCorvus(side);
            yield return new WaitForSeconds(0.4f);
            yield return Say(Mudjaw, Hud.Coral, new[] { "(far, far away) Th-this isn't ooover, weeeed...!" });
            yield return Say(corvusName, Hud.Lavender, new[] { "...He'll land in the mud. He's used to it." });

            player.Health.ResetHealth();   // Back on their feet.
            yield return new WaitForSeconds(0.4f);
            yield return Say(corvusName, Hud.Lavender, new[]
            {
                "You fight like a seedling in a storm, little botanist.",
                "If you mean to walk this swamp, you'll need to stand your ground. Come with me.",
            });
            StoryFlags.Set(StoryFlags.ColdOpenDone);
            StoryFlags.Set(StoryFlags.CorvusMet);

            Hud.FadeTo(1f, 0.5f);
            yield return new WaitForSeconds(0.6f);
            ambushGate.ResetGate();
            ambushGate.Disarm();
            yield return BloomBeyond.Story.StoryChapters.PlayAndWait("training");   // The illustrated chapter (once), over the black.
            yield return Training(true);
        }

        /// <summary>Mudjaw winds up and charges at the stranger, who answers with one blow that sends him flying off-screen.</summary>
        private IEnumerator MudjawChargesCorvus(int side)
        {
            BogBrute brute = ambushBrute;
            Cinematics.Start(new CinematicRequest(CinematicKind.RescueStandoff, corvus, brute.transform));
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { brute.Tell(t / 0.7f); yield return null; }   // The red warning.
            brute.Tell(0f);

            // From here the cutscene moves him by hand (no physics, so the brambles can't stop him).
            brute.enabled = false;
            var rb = brute.GetComponent<Rigidbody2D>();
            if (rb != null) rb.simulated = false;
            Sfx.Play(SfxType.Dash, 0.6f, 0.7f);
            Sfx.Play(SfxType.Roar, 0.5f, 0.9f);
            Transform b = brute.transform;
            float stopX = corvus.position.x + side * 1.5f;
            while (Mathf.Abs(b.position.x - stopX) > 0.01f)
            {
                b.position = new Vector3(Mathf.MoveTowards(b.position.x, stopX, 14f * Time.deltaTime), b.position.y, b.position.z);
                yield return null;
            }

            // One blow.
            Vector3 home = corvus.position;
            corvus.position = home + Vector3.right * side * 0.6f;
            Vector3 contact = new Vector3((corvus.position.x + b.position.x) / 2f, 1.2f, 0f);
            Cinematics.Start(new CinematicRequest(CinematicKind.RescueBlow, corvus, b));
            Puff(contact, 2.8f);
            Puff(contact + Vector3.up * 0.4f, 1.6f);
            Sfx.Play(SfxType.Hit, 0.9f, 0.7f);
            Sfx.Play(SfxType.Wave, 0.6f, 1.2f);
            TimeControl.HitStop(TimeControl.StopHeavy * 3f);
            ArenaCamera.Shake(0.8f, 0.45f);
            MudjawLaunched = true;

            // Flying, spinning, gone.
            Vector3 vel = new Vector3(side * 17f, 14f, 0f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                if (t > 0.12f) corvus.position = Vector3.MoveTowards(corvus.position, home, 4f * Time.deltaTime);
                vel.y -= 18f * Time.deltaTime;
                b.position += vel * Time.deltaTime;
                b.Rotate(0f, 0f, -side * 900f * Time.deltaTime, Space.World);
                yield return null;
            }
            corvus.position = home;
            Sfx.Play(SfxType.Chime, 0.35f, 1.6f);   // *ting* (a star on the horizon).
            brute.gameObject.SetActive(false);
        }

        private IEnumerator Resume()
        {
            Busy = true;
            GameFlow.Ensure().InputLocked = true;
            Hud.FadeTo(1f, 0.01f);
            yield return null;
            ambushGate.Disarm();
            yield return Training(false);
        }

        // =====================================================================
        // 4. Training
        // =====================================================================

        private IEnumerator Training(bool firstTime)
        {
            GameFlow flow = GameFlow.Ensure();
            BloomGauge gauge = player.GetComponent<PlayerCombat>().Gauge;
            corvusName = Speaker;
            if (corvusLabel != null) corvusLabel.Text = "Corvus";
            PlayerSkills.Forced = new Skill[0];
            RefreshControls();
            player.Teleport(clearingSpawn.position, 1);
            ShowCorvus(corvusTeachSpot.position, -1);
            Hud.SetObjective("Learn from Corvus");
            Hud.FadeTo(0f, 0.5f);
            Hud.Banner("THE TRAINING CLEARING", "Corvus will teach you to fight", 2.2f, Hud.Lavender);
            yield return new WaitForSeconds(0.8f);
            yield return Say(Speaker, Hud.Lavender, firstTime
                ? new[] { "They call me Corvus. A traveler... and, when I must be, a fighter." }
                : new[] { "Back on your feet? Good. Then we begin again." });

            // ---- The HUD: hearts and moves ----
            Hud.PointAt(Hud.Part.Hearts, "Your hearts");
            yield return Say(Speaker, Hud.Lavender, new[]
            {
                "Before anything else: see those hearts, top left? That's how much of a beating you can take.",
                "Every hit costs you one. Lose them all and you're down, like you were back there.",
            });
            Hud.PointAt(Hud.Part.Skills, "Your moves");
            yield return Say(Speaker, Hud.Lavender, new[]
            {
                "Under them are the moves you know. Right now? None. Every box is crossed out.",
                "Each one lights up as you learn it. I'll show you a move first. Then you copy me.",
            });
            Hud.ClearPointer();

            // ---- Lesson 1: J on the dummy ----
            Current = Phase.LessonRush;
            yield return Say(Speaker, Hud.Lavender, new[] { "First lesson: strike fast. Watch." });
            yield return Demo(DemoRush());
            Teach(new[] { Skill.Rush });
            Hud.PointAtSkill(Skill.Rush, "J: Rush Combo");
            yield return Say(Speaker, Hud.Lavender, new[] { "Your turn. Tap J (or click) to rush. Keep tapping to chain the hits. Hit that dummy six times." });
            Hud.ClearPointer();
            flow.InputLocked = false;
            Busy = false;
            DummyHits = 0;
            dummy.Damaged += CountDummyHit;
            while (DummyHits < DummyHitsNeeded)
            {
                Hud.SetObjective($"Hit the training dummy with J ({DummyHits}/{DummyHitsNeeded})");
                yield return null;
            }
            dummy.Damaged -= CountDummyHit;
            Hud.SetObjective($"Hit the training dummy with J ({DummyHitsNeeded}/{DummyHitsNeeded})");
            Sfx.Play(SfxType.Chime, 0.5f);

            // ---- Lesson 2: J sends a bubble back ----
            Busy = true;
            yield return Say(Speaker, Hud.Lavender, new[]
            {
                "Good. Second lesson: a strike can turn an attack around.",
                "That Spit-Frog spits glowing bubbles. Hit one with J as it reaches you, and it flies right back.",
            });
            Busy = false;
            Current = Phase.LessonReflect;
            Hud.SetObjective("Hit a Spit-Frog bubble back with J");
            lessonFrog.gameObject.SetActive(true);
            Puff(lessonFrog.transform.position + Vector3.up * 0.5f, 1.2f);
            Reflected = false;
            frogKilledInstead = false;
            lessonFrog.Health.Damaged += OnFrogHit;
            lessonFrog.Health.Died += OnFrogDied;
            while (!Reflected && !frogKilledInstead) yield return null;
            lessonFrog.Health.Damaged -= OnFrogHit;
            lessonFrog.Health.Died -= OnFrogDied;
            yield return new WaitForSeconds(0.8f);
            if (lessonFrog.gameObject.activeSelf && !lessonFrog.Health.IsDead)
            {
                Puff(lessonFrog.transform.position + Vector3.up * 0.5f, 1.2f);   // Corvus shoos it off.
                lessonFrog.gameObject.SetActive(false);
            }
            foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);

            // ---- Lesson 3: Shift, the Flash-Step ----
            Busy = true;
            yield return Say(Speaker, Hud.Lavender, Reflected
                ? new[] { "Ha! It never saw that coming.", "Next: the Flash-Step. Don't blink." }
                : new[] { "Hmph. Or just smack it. Remember: J sends bubbles back, too.", "Next: the Flash-Step. Don't blink." });
            yield return Demo(DemoDash());
            Current = Phase.LessonDash;
            Teach(new[] { Skill.Rush, Skill.Dash });
            Hud.PointAtSkill(Skill.Dash, "Shift: Flash-Step");
            yield return Say(Speaker, Hud.Lavender, new[]
            {
                "Press Shift to flash-step. For that instant, nothing can touch you: you can dash straight through an attack.",
                "Flash-step three times.",
            });
            Hud.ClearPointer();
            Busy = false;
            Dashes = 0;
            bool wasDashing = player.IsDashing;
            while (Dashes < DashesNeeded)
            {
                if (player.IsDashing && !wasDashing) Dashes++;
                wasDashing = player.IsDashing;
                Hud.SetObjective($"Flash-step with Shift ({Dashes}/{DashesNeeded})");
                yield return null;
            }
            Hud.SetObjective($"Flash-step with Shift ({DashesNeeded}/{DashesNeeded})");
            Sfx.Play(SfxType.Chime, 0.5f);
            yield return new WaitForSeconds(0.4f);

            // ---- Lesson 4: Bloom Energy (hold I) ----
            Busy = true;
            gauge.SpendAll();
            Hud.PointAt(Hud.Part.Gauge, "Bloom Energy");
            yield return Say(Speaker, Hud.Lavender, new[]
            {
                "Quick learner. Now look under your hearts. That bar is your Bloom Energy.",
                "Every hit you land fills it a little. Big moves, like a Bloom Beam, spend it.",
                "And when you have a moment's peace, you can gather it yourself. Like this.",
            });
            Hud.ClearPointer();
            yield return Demo(DemoCharge());
            Current = Phase.LessonCharge;
            Teach(new[] { Skill.Rush, Skill.Dash, Skill.Charge });
            Hud.PointAt(Hud.Part.Gauge, "Fill it past the white line");
            yield return Say(Speaker, Hud.Lavender, new[] { "Hold I to gather energy. You can't move while you do, so pick a safe moment. Fill it past the white line." });
            Busy = false;
            while (gauge.Value < BloomGauge.MinToFire)
            {
                Hud.SetObjective($"Hold I to charge Bloom Energy ({gauge.Value:0}/{BloomGauge.MinToFire:0})");
                yield return null;
            }
            Hud.ClearPointer();
            Hud.SetObjective($"Hold I to charge Bloom Energy ({BloomGauge.MinToFire:0}/{BloomGauge.MinToFire:0})");
            Sfx.Play(SfxType.Chime, 0.5f);
            yield return new WaitForSeconds(0.3f);

            // ---- Lesson 5: K on the seed pods ----
            Busy = true;
            yield return Say(Speaker, Hud.Lavender, new[] { "Last lesson. Not every foe will stand within reach. Watch closely." });
            yield return Demo(DemoShot());
            Current = Phase.LessonShot;
            Teach(new[] { Skill.Rush, Skill.Dash, Skill.Charge, Skill.KiBlast });
            Hud.PointAtSkill(Skill.KiBlast, "K: Seed Shot (a skill)");
            yield return Say(Speaker, Hud.Lavender, new[]
            {
                "Press K to fire a Seed Shot. K is a skill: after every shot it needs a moment to recover. Watch its box darken, then refill.",
                "And with enough energy, hold K for a Bloom Beam. Now burst those three glowing seed pods.",
            });
            Busy = false;
            StartCoroutine(ClearPointerLater(6f));
            PodsLeft = 0;
            foreach (Health pod in seedPods) if (pod != null && !pod.IsDead) { PodsLeft++; pod.Died += OnPodBurst; }
            while (PodsLeft > 0)
            {
                Hud.SetObjective($"Burst the seed pods with K ({seedPods.Length - PodsLeft}/{seedPods.Length})");
                yield return null;
            }
            Hud.ClearPointer();
            Hud.SetObjective($"Burst the seed pods with K ({seedPods.Length}/{seedPods.Length})");
            Sfx.Play(SfxType.Chime, 0.5f);

            // ---- Off to a real fight ----
            Busy = true;
            yield return Say(Speaker, Hud.Lavender, new[]
            {
                "You learn fast. Now let's see it in a real fight.",
                "The swamp critters to the east have grown bold. Clear them out. I'll be watching.",
            });
            HideCorvus();
            Busy = false;
            Current = Phase.Waves;
            waveGate.Arm();
            Hud.SetObjective("Head east and clear out the swamp critters →");
        }

        private static IEnumerator ClearPointerLater(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            Hud.ClearPointer();
        }

        private void Teach(Skill[] moves)
        {
            Skill newest = moves[moves.Length - 1];
            PlayerSkills.Forced = moves;
            Hud.Banner($"NEW MOVE: {PlayerSkills.Name(newest).ToUpperInvariant()}!", PlayerSkills.Hint(newest), 3.2f, Hud.Gold);
            Sfx.Play(SfxType.Victory, 0.45f, 1.2f);
            RefreshControls();
        }

        // ---------------- Corvus shows the move first ----------------

        /// <summary>Runs one demonstration with the player's input locked.</summary>
        private IEnumerator Demo(IEnumerator show)
        {
            GameFlow flow = GameFlow.Ensure();
            bool wasLocked = flow.InputLockFlag;   // The real lock, not "blocked this frame" (closing dialogue blocks one frame).
            flow.InputLocked = true;
            Demoing = true;
            yield return show;
            Demoing = false;
            flow.InputLocked = wasLocked;
        }

        /// <summary>A four-hit rush on the dummy.</summary>
        private IEnumerator DemoRush()
        {
            float dx = dummy.transform.position.x;
            ShowCorvus(new Vector3(dx - 1.5f, 0f, 0f), 1);
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < 4; i++)
            {
                bool finisher = i == 3;
                yield return Lunge(1, finisher ? 0.8f : 0.4f);
                Puff(new Vector3(dx - 0.3f, 1.1f + (i % 2) * 0.3f, 0f), finisher ? 1.4f : 0.8f);
                dummy.ForceDamage(1, Team.Player);
                Sfx.Play(SfxType.Hit, 0.45f);
                TimeControl.HitStop(finisher ? TimeControl.StopMedium : TimeControl.StopLight);
                ArenaCamera.Shake(finisher ? 0.18f : 0.08f, 0.1f);
                yield return new WaitForSeconds(finisher ? 0.5f : 0.2f);
            }
            dummy.ResetHealth();
            ShowCorvus(corvusTeachSpot.position, -1);
            yield return new WaitForSeconds(0.4f);
        }

        /// <summary>Flash-steps through the dummy and back, leaving afterimages.</summary>
        private IEnumerator DemoDash()
        {
            float from = corvusTeachSpot.position.x, to = dummy.transform.position.x + 2.5f;
            ShowCorvus(corvusTeachSpot.position, 1);
            yield return new WaitForSeconds(0.5f);
            yield return Zip(from, to, 1);
            yield return new WaitForSeconds(0.6f);
            yield return Zip(to, from, -1);
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>Corvus appears mid flash-step: afterimages streak in and he lands at 'to'.</summary>
        private IEnumerator ZipIn(Vector3 from, Vector3 to, int face)
        {
            corvus.position = from;
            if (corvusVisual != null) corvusVisual.localRotation = Quaternion.Euler(0f, face > 0 ? 120f : 240f, 0f);
            corvus.gameObject.SetActive(true);
            yield return Zip(from.x, to.x, face);
            Puff(to + Vector3.up * 1.2f, 1.8f);
        }

        private IEnumerator Zip(float from, float to, int face)
        {
            if (corvusVisual != null) corvusVisual.localRotation = Quaternion.Euler(0f, face > 0 ? 120f : 240f, 0f);
            Sfx.Play(SfxType.Dash, 0.6f);
            const float time = 0.12f;
            int ghosts = 0;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                corvus.position = new Vector3(Mathf.Lerp(from, to, t / time), 0f, 0f);
                if (corvusVisual != null && t / time >= ghosts / 3f && ghosts < 3)
                {
                    Afterimage.Spawn(corvusVisual, corvusVisual.position, puffMaterial, 0.35f);
                    ghosts++;
                }
                yield return null;
            }
            corvus.position = new Vector3(to, 0f, 0f);
        }

        /// <summary>A glowing aura gathers around Corvus.</summary>
        private IEnumerator DemoCharge()
        {
            ShowCorvus(corvusTeachSpot.position, -1);
            yield return new WaitForSeconds(0.4f);
            var aura = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(aura.GetComponent<Collider>());
            if (puffMaterial != null) aura.GetComponent<Renderer>().sharedMaterial = puffMaterial;
            Sfx.Play(SfxType.Rumble, 0.45f);
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                float k = t / 1.6f;
                aura.transform.position = corvus.position + new Vector3(0f, 1.2f, 0.4f);
                aura.transform.localScale = Vector3.one * (1.2f + 1.4f * k + 0.15f * Mathf.Sin(t * 30f));
                ArenaCamera.Shake(0.03f + 0.05f * k, 0.05f);
                yield return null;
            }
            Destroy(aura);
            Puff(corvus.position + Vector3.up * 1.2f, 2.6f);
            Sfx.Play(SfxType.Chime, 0.5f);
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>A seed shot at the dummy, then (after a moment) a Bloom Beam.</summary>
        private IEnumerator DemoShot()
        {
            ShowCorvus(corvusTeachSpot.position, 1);
            yield return new WaitForSeconds(0.5f);
            yield return CorvusShot(false);
            yield return new WaitForSeconds(0.9f);   // (The skill recovering.)
            yield return CorvusShot(true);
            yield return new WaitForSeconds(0.5f);
            dummy.ResetHealth();
            ShowCorvus(corvusTeachSpot.position, -1);
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator CorvusShot(bool beam)
        {
            var shot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(shot.GetComponent<Collider>());
            if (puffMaterial != null) shot.GetComponent<Renderer>().sharedMaterial = puffMaterial;
            shot.transform.localScale = beam ? new Vector3(2.4f, 1f, 0.8f) : new Vector3(2.2f, 0.14f, 0.14f);   // Tap K: a thin fast beam.
            Vector3 pos = corvus.position + new Vector3(0.8f, 0.9f, 0f);
            float stopX = dummy.transform.position.x - 0.3f, speed = beam ? 24f : 42f;
            Sfx.Play(beam ? SfxType.Wave : SfxType.Spit, beam ? 0.55f : 0.35f);
            if (beam) ArenaCamera.Shake(0.15f, 0.12f);
            while (pos.x < stopX)
            {
                pos.x += speed * Time.deltaTime;
                shot.transform.position = pos;
                yield return null;
            }
            Destroy(shot);
            Puff(new Vector3(stopX, 0.9f, 0f), beam ? 1.8f : 0.9f);
            dummy.ForceDamage(beam ? 3 : 1, Team.Player);
            Sfx.Play(SfxType.Hit, beam ? 0.5f : 0.3f);
            if (beam) ArenaCamera.Shake(0.2f, 0.15f);
        }

        /// <summary>Corvus steps into a strike and back.</summary>
        private IEnumerator Lunge(int face, float distance)
        {
            Vector3 home = corvus.position;
            for (float t = 0f; t < 0.06f; t += Time.deltaTime) { corvus.position = home + Vector3.right * face * distance * (t / 0.06f); yield return null; }
            corvus.position = home + Vector3.right * face * distance;
            yield return new WaitForSeconds(0.04f);
            corvus.position = home;
        }
        private void CountDummyHit(DamageInfo info) => DummyHits++;
        private void OnFrogHit(DamageInfo info) { if (info.Reflected) Reflected = true; }
        private void OnFrogDied() => frogKilledInstead = true;
        private void OnPodBurst() => PodsLeft = Mathf.Max(0, PodsLeft - 1);

        // =====================================================================
        // 5. Real fights
        // =====================================================================

        private IEnumerator AfterWaves()
        {
            yield return new WaitForSeconds(1.2f);
            Current = Phase.Rematch;
            rematchGate.Arm();
            Hud.SetObjective("Keep heading east →");
            Hud.Pip("You're a natural! Hey... do you hear stomping?", 3.5f);
        }

        private IEnumerator RematchStart()
        {
            Busy = true;
            yield return null;   // (The gate writes its own objective this frame.)
            Hud.SetObjective("Beat Mudjaw!");
            float wait = 0f;
            while (!rematchBrute.gameObject.activeInHierarchy && wait < 2f) { wait += Time.deltaTime; yield return null; }
            rematchBrute.Freeze();
            Hud.TrackBoss(rematchBrute.Health, "MUDJAW (THE TOAD'S ENFORCER)");
            yield return Say(Mudjaw, Hud.Coral, new[]
            {
                "YOU again?! Nobody makes a fool of Mudjaw!",
                "No bird to hide behind this time, weed!",
            });
            rematchBrute.Resume();
            Hud.Pip("This time you can fight back! Jump his charge, then hit him while he's panting!", 4.5f);
            Busy = false;
        }

        // =====================================================================
        // 6. Farewell
        // =====================================================================

        private IEnumerator Farewell()
        {
            Busy = true;
            Current = Phase.Farewell;
            Hud.TrackBoss(null, null);
            Hud.Toast("Mudjaw beaten!", Hud.Gold);
            yield return new WaitForSeconds(1.2f);
            ShowCorvus(corvusFarewellSpot.position, player.transform.position.x < corvusFarewellSpot.position.x ? -1 : 1);
            yield return new WaitForSeconds(0.5f);
            yield return Say(Speaker, Hud.Lavender, new[]
            {
                "Not bad, little sprout. Not bad at all.",
                "Mudjaw's boss, the Marsh-Toad Bandit, hides in his den past the frog village. He's hoarding a Power Core.",
                "When the Hollow Core shattered, its Power Cores scattered across the sector. Gather them, and keep them... safe.",
                "Our paths will cross again, botanist.",
            });
            Vector3 at = corvus.position;
            HideCorvus();
            if (feather != null)
            {
                feather.transform.position = new Vector3(at.x, 0.15f, 0f);
                feather.SetActive(true);
            }

            // Now they're really learned (saved).
            StoryFlags.Set(StoryFlags.TrainingDone);
            PlayerSkills.Forced = null;
            PlayerSkills.Unlock(Skill.Rush);
            PlayerSkills.Unlock(Skill.KiBlast);
            PlayerSkills.Unlock(Skill.Dash);
            PlayerSkills.Unlock(Skill.Charge);
            RefreshControls();

            if (exitDoor != null) exitDoor.SetActive(true);
            Current = Phase.Done;
            Busy = false;
            Hud.SetObjective("Head into the frog village →");
            Hud.Pip("Mysterious guy. Well! Let's go get that Power Core.", 4f);
        }

        // =====================================================================
        // Losing after the rescue: never a game over
        // =====================================================================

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
            Transform at = clearingSpawn;
            if (Current == Phase.Waves && waveGate.State == AmbushGate.GateState.Fighting)
            {
                waveGate.ResetGate();
                at = waveRespawn;
            }
            else if (Current == Phase.Rematch)
            {
                if (rematchGate.State == AmbushGate.GateState.Fighting) rematchGate.ResetGate();
                rematchBrute.ResetBrute();
                Hud.TrackBoss(null, null);
                at = rematchRespawn;
            }
            else if (Current == Phase.Waves || Current == Phase.Done) at = waveRespawn;
            player.Teleport(at.position, 1);
            player.Health.ResetHealth();

            Hud.FadeTo(0f, 0.35f);
            yield return new WaitForSecondsRealtime(0.3f);
            flow.InputLocked = Busy;
            retrying = false;
        }

        // =====================================================================
        // Helpers
        // =====================================================================

        private static IEnumerator Say(string speaker, Color color, string[] lines)
        {
            bool done = false;
            Dialogue.Play(speaker, color, lines, () => done = true);
            while (!done) yield return null;
        }

        private void ShowCorvus(Vector3 at, int face)
        {
            corvus.position = at;
            if (corvusVisual != null) corvusVisual.localRotation = Quaternion.Euler(0f, face > 0 ? 120f : 240f, 0f);
            corvus.gameObject.SetActive(true);
            Puff(at + Vector3.up * 1.2f, 1.8f);
            Sfx.Play(SfxType.Dash, 0.5f, 0.8f);
        }

        private void HideCorvus()
        {
            if (!corvus.gameObject.activeSelf) return;
            Puff(corvus.position + Vector3.up * 1.2f, 1.8f);
            Sfx.Play(SfxType.Dash, 0.5f, 0.7f);
            corvus.gameObject.SetActive(false);
        }

        private void Puff(Vector3 at, float size)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(p.GetComponent<Collider>());
            if (puffMaterial != null) p.GetComponent<Renderer>().sharedMaterial = puffMaterial;
            p.transform.position = at + Vector3.back * 0.6f;
            StartCoroutine(PuffGrow(p.transform, size));
        }

        private static IEnumerator PuffGrow(Transform p, float size)
        {
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                float k = t / 0.4f;
                p.localScale = Vector3.one * (0.4f + k * size) * (1f - k * k);
                yield return null;
            }
            Destroy(p.gameObject);
        }
    }
}
