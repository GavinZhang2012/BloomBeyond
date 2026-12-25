using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// A doorway to another 2D scene: stand in it and press E. You arrive at the SpawnPoint2D in the
    /// other scene whose id matches 'targetSpawn'. Leave 'targetScene' empty for "back where I came
    /// from" (a side-quest room reached from different places), with 'fallbackScene' if there's no history.
    /// </summary>
    public class Door2D : PlayerZone
    {
        [SerializeField] private string targetScene;
        [SerializeField] private string targetSpawn;
        [SerializeField] private string prompt = "[E] Enter";
        [SerializeField] private string fallbackScene = "TestRoom_Phase1";

        /// <summary>The scene the last door was taken from.</summary>
        public static string CameFrom { get; private set; }

        /// <summary>Which spawn point the next scene should put the player at (null = its default).</summary>
        public static string PendingSpawn { get; set; }

        protected override void OnPlayerStay()
        {
            if (!Dialogue.Active) Hud.SetPrompt(prompt);
        }

        private void Update()
        {
            if (!PlayerInside || SceneLoader.Busy || Dialogue.Active) return;
            if (GameFlow.Instance != null && GameFlow.Instance.InputLocked) return;
            if (!InputHelper.InteractPressed) return;
            Enter();
        }

        public void Enter()
        {
            string to = !string.IsNullOrEmpty(targetScene) ? targetScene : !string.IsNullOrEmpty(CameFrom) ? CameFrom : fallbackScene;
            CameFrom = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            PendingSpawn = targetSpawn;
            Sfx.Play(SfxType.Gate, 0.45f, 1.2f);
            SceneLoader.Load(to);
        }
    }
}
