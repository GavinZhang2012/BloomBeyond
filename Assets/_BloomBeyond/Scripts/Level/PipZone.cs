using UnityEngine;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// Walk in and PIP (the ship AI) says one line at the bottom-left. Drop one at each room's entrance,
    /// next to a secret, before a hazard... Other scripts can call PipZone.Say(...) directly too.
    /// </summary>
    public class PipZone : PlayerZone
    {
        [TextArea] [SerializeField] private string line = "Ooh, what's over there?";
        [SerializeField] private float seconds = 4f;
        [Tooltip("Only the first time (otherwise every time you walk back in, at most every 'cooldown' seconds).")]
        [SerializeField] private bool once = true;
        [SerializeField] private float cooldown = 8f;

        private bool said;
        private float nextAt;

        public string Line { get => line; set => line = value; }

        protected override void OnPlayerEnter()
        {
            if ((once && said) || Time.time < nextAt) return;
            said = true;
            nextAt = Time.time + cooldown;
            Say(line, seconds);
        }

        public static void Say(string text, float seconds = 4f) => Hud.Pip(text, seconds);
    }
}
