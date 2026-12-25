using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using BloomBeyond.UI;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Changes scenes behind a fade to black (Godot: get_tree().change_scene_to_file()).
    /// Scenes must be listed in File > Build Profiles (the scene list) to be loadable by name;
    /// the editor builders add them automatically.
    /// </summary>
    public static class SceneLoader
    {
        private static bool busy;

        /// <summary>True while a scene change is in progress.</summary>
        public static bool Busy => busy;

        public static void Load(string sceneName)
        {
            if (busy || GameFlow.Instance == null) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[Bloom Beyond] Scene '{sceneName}' isn't in the build list. Run Bloom Beyond > Build Entire Game.");
                Hud.Toast($"Scene '{sceneName}' is missing (run Bloom Beyond > Build Entire Game)", Hud.Coral);
                Sfx.Play(SfxType.Error);
                return;
            }
            GameFlow.Instance.StartCoroutine(LoadRoutine(sceneName));
        }

        public static void Reload() => Load(SceneManager.GetActiveScene().name);

        private static IEnumerator LoadRoutine(string sceneName)
        {
            busy = true;
            GameFlow.Instance.InputLocked = true;
            Hud.FadeTo(1f, 0.35f);
            yield return new WaitForSecondsRealtime(0.4f);

            GameFlow.Instance.Paused = false;
            TimeControl.Reset();
            GameFlow.Instance.InputLocked = false;
            Dialogue.Stop();
            Hud.ClearScene();
            Combat.Mobs.Mob.HoldAll = false;
            GameFlow.Instance.Save();
            yield return SceneManager.LoadSceneAsync(sceneName);
            Hud.HideStickyBanner();   // Anything the OLD scene put up during the load (e.g. a late KNOCKED OUT) goes.

            Hud.FadeTo(0f, 0.45f);
            busy = false;
        }
    }
}
