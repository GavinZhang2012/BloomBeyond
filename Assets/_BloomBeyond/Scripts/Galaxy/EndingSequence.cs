using System.Collections;
using UnityEngine;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Galaxy
{
    /// <summary>
    /// The ending: the sector blooms again, PIP and your alien friends say thanks, the credits roll,
    /// then you can go back to the title or keep exploring for star-shards.
    /// Flowers in 'blooms' grow in one by one as the scene plays. The camera starts wide and pushes in on the friends
    /// on their hilltop, then sways gently in front of them; they cheer, hop and dance on the big moments.
    /// </summary>
    public class EndingSequence : MonoBehaviour
    {
        [SerializeField] private Transform[] blooms = new Transform[0];
        [SerializeField] private Transform cameraRig;    // Pivot over the hilltop: its yaw sways side to side.
        [SerializeField] private Transform cameraShot;   // The camera (child of the rig): pushed in from a wide shot.
        [SerializeField] private float swayDegrees = 26f;
        [SerializeField] private float pushSeconds = 9f;
        [Tooltip("1 = the Bloom Sector's ending (the Hollow Core), 2 = the Verdant Reach's (the Evergreen Heart).")]
        [SerializeField] private int chapter = 1;

        private Vector3[] bloomScales;
        private Vector3 shotEnd, shotStart;
        private Quaternion rigBase;
        private float startTime;

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            flow.InputLocked = true;
            flow.Data.endingSeen = true;
            flow.Save();
            bloomScales = new Vector3[blooms.Length];
            for (int i = 0; i < blooms.Length; i++)
            {
                if (blooms[i] == null) continue;
                bloomScales[i] = blooms[i].localScale;
                blooms[i].localScale = Vector3.zero;
            }
            startTime = Time.unscaledTime;
            if (cameraRig != null) rigBase = cameraRig.localRotation;
            if (cameraShot != null)
            {
                shotEnd = cameraShot.localPosition;
                shotStart = shotEnd * 2.1f + Vector3.up * 3f;   // Same line of sight, twice as far and higher.
                cameraShot.localPosition = shotStart;
            }
            StartCoroutine(Play());
        }

        private void LateUpdate()
        {
            float t = Time.unscaledTime - startTime;   // Unscaled: dialogue and menus never freeze the camera.
            if (cameraShot != null)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / pushSeconds));
                cameraShot.localPosition = Vector3.Lerp(shotStart, shotEnd, k);
                cameraShot.LookAt(cameraRig != null ? cameraRig.position : cameraShot.parent.position);
            }
            // The sway eases in after the push, so the opening shot is steady.
            if (cameraRig != null)
                cameraRig.localRotation = rigBase * Quaternion.Euler(0f, Mathf.Sin(t * 0.14f) * swayDegrees * Mathf.Clamp01(t / pushSeconds), 0f);
        }

        // ---------------------------------------------------------------- The friends celebrating

        private static void Everyone(FolkAct act, float hold)
        {
            foreach (FolkRig rig in FindObjectsByType<FolkRig>()) rig.Play(act, hold);
        }

        private static EndingHero Hero => FindAnyObjectByType<EndingHero>();

        private IEnumerator Play()
        {
            StartCoroutine(Grow());
            yield return new WaitForSeconds(1f);
            Sfx.Play(SfxType.Victory, 0.7f);
            if (chapter == 2) Hud.Banner("THE REACH GROWS GREEN AGAIN", "The Evergreen Heart beats, and the world-tree blooms.", 5f, Hud.Mint);
            else Hud.Banner("THE SECTOR BLOOMS AGAIN", "The Hollow Core shines, and light returns to every world.", 5f, Hud.Gold);
            yield return new WaitForSeconds(0.4f);
            Everyone(FolkAct.Cheer, 1.8f);
            Hero?.Hop();
            yield return new WaitForSeconds(2.2f);
            Hero?.Cartwheel();
            yield return new WaitForSeconds(2.9f);

            bool done = false;
            Dialogue.Play(GalaxyMap.Pip, Hud.Sky, chapter == 2 ? new[]
            {
                "Botanist! The world-tree is BLOOMING! I can see leaves from orbit!",
                "The reef glows, the moths are singing on Frostveil, and Clockwood's clocks all tell the same time for once.",
                "And the Wilt King? Just a scared old gardener who thought the light would run out if he didn't hoard it all.",
                "He's planting saplings with Corvus now. Corvus says he's terrible at it. Corvus is smiling, though.",
                "Two sectors saved, Botanist. I'd say you've earned a nap. A short one.",
            } : new[]
            {
                "Botanist! Look at it! The whole sector is glowing!",
                "The frogs have their lanterns back, the nomads have their canyon, and the Storm-Crow... is apparently writing you a song.",
                "And the Hollow Warden? Turns out it was just a very lonely seed, waiting for enough light to sprout.",
                "...Wait. It's sprouting right now. And its first leaf is pointing at the warp gate.",
                "Thank you. Now, about that garden you promised to plant on every planet...",
            }, () => done = true);
            while (!done) yield return null;
            GameFlow.Instance.InputLocked = true;

            GameFlow flow = GameFlow.Instance;
            int shardsHere = Levels.ShardsIn(chapter);
            int shardsFound = 0;
            foreach (LevelInfo l in Levels.All) if (l.Chapter == chapter) shardsFound += flow.ShardsFound(l.Id);
            string[,] credits = chapter == 2 ? new[,]
            {
                { "BLOOM BEYOND  ·  CHAPTER 2", "Thanks for playing!" },
                { "YOUR ADVENTURE", $"Reach star-shards {shardsFound}/{shardsHere}   ·   Coins {flow.Data.coins}   ·   Hearts {flow.MaxHearts}" },
                { "STARRING", "The Botanist   ·   Pip   ·   Corvus   ·   Lumen the Moth   ·   Queen Nacre   ·   Master Cogsworth" },
                { "AND", "Captain Clawdette   ·   Rimefang   ·   the Tick-Tock Mantis   ·   the Wilt King" },
                { "MADE WITH", "Unity 6   ·   Blender   ·   Mixamo   ·   and a whole forest of seeds" },
            } : new[,]
            {
                { "BLOOM BEYOND", "Thanks for playing!" },
                { "YOUR ADVENTURE", $"Star-shards {shardsFound}/{shardsHere}   ·   Coins {flow.Data.coins}   ·   Hearts {flow.MaxHearts}" },
                { "SIDE QUESTS", SideQuestLine() },
                { "STARRING", "The Botanist   ·   Pip   ·   Corvus   ·   Sensei Obsidian   ·   Lumen the Moth" },
                { "AND", "King Grogg   ·   the Magma Beetle   ·   the Storm-Crow   ·   the Hollow Warden" },
                { "RIVALS", "Brakka the Forge Knight   ·   Zephyra the Gale Dancer   ·   K-7 \"Kestrel\"" },
                { "MADE WITH", "Unity 6   ·   Blender   ·   Mixamo   ·   and a whole lot of seeds" },
            };
            for (int i = 0; i < credits.GetLength(0); i++)
            {
                Hud.Banner(credits[i, 0], credits[i, 1], 3.6f, i == 0 ? Hud.Gold : Hud.Mint);
                Everyone(i == 0 ? FolkAct.Cheer : FolkAct.Dance, 3.4f);   // A little party while the credits roll.
                if (i == 0) Hero?.Hop(1.1f);
                yield return new WaitForSeconds(4.2f);
            }
            if (shardsFound >= shardsHere)
            {
                Hud.Banner("EVERY STAR-SHARD FOUND!", "A true master botanist. The stars themselves are blooming.", 4f, Hud.Lavender);
                yield return new WaitForSeconds(4.6f);
            }

            if (chapter == 1 && Levels.ChapterUnlocked(2))
            {
                // The Warden's seed sprouted: chapter 2 is open (the warp gate on the galaxy map).
                Hud.ShowMenu("TO BE CONTINUED...", "The sprout's first leaf points through the warp gate.",
                    new[] { "Begin Chapter 2: the Verdant Reach", "Keep exploring (galaxy map)", "Back to the title" }, i =>
                    {
                        if (i == 0) { GalaxyMap.ArrivingByWarp = true; SceneLoader.Load(Levels.GalaxyScene2); }
                        else SceneLoader.Load(i == 1 ? Levels.GalaxyScene : Levels.TitleScene);
                    });
                yield break;
            }
            Hud.ShowMenu("THE END", "", new[] { "Keep exploring (galaxy map)", "Back to the title" }, i =>
                SceneLoader.Load(i == 0 ? Levels.GalaxyForChapter(chapter) : Levels.TitleScene));
        }

        /// <summary>"2/3 complete: The Sunken Dojo, The Iron Duel", or a nudge if none were done.</summary>
        private static string SideQuestLine()
        {
            var done = new System.Collections.Generic.List<string>();
            foreach (SideQuestInfo q in SideQuests.All) if (SideQuests.Status(q.Id) == QuestStatus.Completed) done.Add(q.Name);
            if (done.Count == 0) return $"0/{SideQuests.All.Length} complete. The Sunken Dojo, the Iron Duel and the Sky Gauntlet are still out there!";
            if (done.Count == SideQuests.All.Length) return $"All {done.Count} complete! Every upgrade earned.";
            return $"{done.Count}/{SideQuests.All.Length} complete: {string.Join(", ", done)}";
        }

        private IEnumerator Grow()
        {
            for (int i = 0; i < blooms.Length; i++)
            {
                if (blooms[i] == null) continue;
                StartCoroutine(GrowOne(blooms[i], bloomScales[i]));
                yield return new WaitForSeconds(0.18f);
            }
        }

        private static IEnumerator GrowOne(Transform t, Vector3 scale)
        {
            for (float k = 0f; k < 1f; k += Time.deltaTime * 1.6f)
            {
                float e = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f * (1f - k);   // A little overshoot "pop".
                t.localScale = scale * (Mathf.SmoothStep(0f, 1f, k) * e);
                yield return null;
            }
            t.localScale = scale;
        }
    }
}
