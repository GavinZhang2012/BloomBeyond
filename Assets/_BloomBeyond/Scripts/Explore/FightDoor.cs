using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// A doorway on a planet stage into a 2D side fight (Cinder-4's Ember Pass). Press E to go in.
    /// Once the fight is won (its story flag is set), the door and its blockers are gone for good and
    /// whatever was waiting behind them (the path on) is there instead.
    /// The fight scene sends the player back through a Door2D whose spawn id matches an ExploreSpawn here.
    /// </summary>
    public class FightDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] private string fightScene = "Fight_1-2_EmberPass";
        [Tooltip("Where you arrive in the fight scene (a SpawnPoint2D id; empty = its default).")]
        [SerializeField] private string fightSpawn = "";
        [SerializeField] private string action = "Enter the Ember Pass";
        [Tooltip("Story flag the fight sets when it's won.")]
        [SerializeField] private string doneFlag = "1-2:emberpass";
        [Tooltip("Switched off once the fight is won (the slag wall, this door).")]
        [SerializeField] private GameObject[] hideWhenDone = new GameObject[0];
        [Tooltip("Switched on once the fight is won.")]
        [SerializeField] private GameObject[] showWhenDone = new GameObject[0];
        [Tooltip("A side-quest door: never goes away (the fight can be replayed).")]
        [SerializeField] private bool alwaysOpen;
        [Tooltip("Story flag needed before this door lets you in (empty = always). Story order on one planet.")]
        [SerializeField] private string requiresFlag = "";
        [Tooltip("Said when the door is still locked.")]
        [SerializeField] private string lockedMessage = "Not yet...";

        public string FightScene => fightScene;
        /// <summary>False while its required story flag isn't set yet.</summary>
        public bool Unlocked => string.IsNullOrEmpty(requiresFlag) || StoryFlags.Has(requiresFlag);
        /// <summary>Won (or the whole planet was already cleared on an older save).</summary>
        public bool Done => !alwaysOpen && (StoryFlags.Has(doneFlag) || (PlanetStage.Instance != null && PlanetStage.Instance.StartedCleared));

        private void Start()
        {
            bool done = Done;
            foreach (GameObject go in showWhenDone) if (go != null) go.SetActive(done);
            if (!done) return;
            foreach (GameObject go in hideWhenDone) if (go != null) go.SetActive(false);
            gameObject.SetActive(false);
        }

        public string GetPrompt(PlayerInteractor player)
        {
            if (!Unlocked) return $"[E] {action} (locked)";
            string best = BloomBeyond.Level.Gauntlet.BestRank(doneFlag);   // Side-quest doors stay open: show the rank to beat.
            return best != "" ? $"[E] {action}   (best rank: {best})" : $"[E] {action}";
        }

        public void Interact(PlayerInteractor player)
        {
            if (!Unlocked)
            {
                Sfx.Play(SfxType.Error, 0.5f);
                Hud.Toast(lockedMessage, Hud.Coral);
                return;
            }
            Enter();
        }

        public void Enter()
        {
            if (SceneLoader.Busy) return;
            Sfx.Play(SfxType.Gate, 0.5f, 0.9f);
            Hud.Toast(action + "...", Hud.Coral);
            Level.Door2D.PendingSpawn = fightSpawn;
            Level.Door2D.CameFrom = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;   // For "back where I came from" exits.
            SceneLoader.Load(fightScene);
        }
    }
}
