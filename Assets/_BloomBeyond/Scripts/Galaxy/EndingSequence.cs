using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Galaxy
{
    /// <summary>
    /// The ending: the sector blooms again, PIP and your alien friends say thanks, the credits roll,
    /// then you can go back to the title or keep exploring for star-shards.
    /// Flowers in 'blooms' grow in one by one as the scene plays.
    /// </summary>
    public class EndingSequence : MonoBehaviour
    {
        [SerializeField] private Transform[] blooms = new Transform[0];

        private Vector3[] bloomScales;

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
            StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            StartCoroutine(Grow());
            yield return new WaitForSeconds(1f);
            Sfx.Play(SfxType.Victory, 0.7f);
            Hud.Banner("THE SECTOR BLOOMS AGAIN", "The Hollow Core shines, and light returns to every world.", 5f, Hud.Gold);
            yield return new WaitForSeconds(5.5f);

            bool done = false;
            Dialogue.Play(GalaxyMap.Pip, Hud.Sky, new[]
            {
                "Botanist! Look at it! The whole sector is glowing!",
                "The frogs have their lanterns back, the nomads have their canyon, and the Storm-Crow... is apparently writing you a song.",
                "And the Hollow Warden? Turns out it was just a very lonely seed, waiting for enough light to sprout.",
                "Thank you. Now, about that garden you promised to plant on every planet...",
            }, () => done = true);
            while (!done) yield return null;
            GameFlow.Instance.InputLocked = true;

            GameFlow flow = GameFlow.Instance;
            string[,] credits =
            {
                { "BLOOM BEYOND", "Thanks for playing!" },
                { "YOUR ADVENTURE", $"Star-shards {flow.Data.starShards}/{Levels.TotalShards}   ·   Coins {flow.Data.coins}   ·   Hearts {flow.MaxHearts}" },
                { "MADE WITH UNITY", "Placeholder art and sounds, built in code. The Blender art pass comes next!" },
            };
            for (int i = 0; i < credits.GetLength(0); i++)
            {
                Hud.Banner(credits[i, 0], credits[i, 1], 3.6f, i == 0 ? Hud.Gold : Hud.Mint);
                yield return new WaitForSeconds(4.2f);
            }
            if (flow.Data.starShards >= Levels.TotalShards)
            {
                Hud.Banner("EVERY STAR-SHARD FOUND!", "A true master botanist. The stars themselves are blooming.", 4f, Hud.Lavender);
                yield return new WaitForSeconds(4.6f);
            }

            Hud.ShowMenu("THE END", "", new[] { "Keep exploring (galaxy map)", "Back to the title" }, i =>
                SceneLoader.Load(i == 0 ? Levels.GalaxyScene : Levels.TitleScene));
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
