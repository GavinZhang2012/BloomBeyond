using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;

namespace BloomBeyond.Explore
{
    /// <summary>A wind chime (Whisper-Ring). Ring it (J or E) and it plays its melody and lights up.</summary>
    public class Chime : MonoBehaviour, IHittable, IInteractable
    {
        [Tooltip("Pitches of its little tune (1 = C6).")]
        [SerializeField] private float[] melody = { 1f, 1.26f, 1.5f };
        [SerializeField] private Renderer[] bells = new Renderer[0];
        [SerializeField] private Material litMaterial;
        [SerializeField] private Light glow;
        [SerializeField] private Transform swing;
        [SerializeField] private string message = "Wind chime rung!";
        [SerializeField] private string prompt = "[E] Ring the wind chime";

        private bool rung;
        private float sway;

        private void Start()
        {
            if (glow != null) glow.enabled = false;
            if (PlanetStage.Instance != null && PlanetStage.Instance.StartedCleared) LightUp(false);
        }

        public string GetPrompt(PlayerInteractor player) => rung ? null : prompt;

        public void Interact(PlayerInteractor player) => Hit(player.transform.position);

        public void Hit(Vector3 from)
        {
            sway = 1f;
            if (rung) { Sfx.Play(SfxType.Chime, 0.3f, melody[0]); return; }
            StartCoroutine(PlayTune());
            LightUp(true);
        }

        private void LightUp(bool countIt)
        {
            rung = true;
            foreach (Renderer r in bells) if (r != null && litMaterial != null) r.sharedMaterial = litMaterial;
            if (glow != null) glow.enabled = true;
            if (countIt && PlanetStage.Instance != null) PlanetStage.Instance.AddProgress(message);
        }

        private IEnumerator PlayTune()
        {
            foreach (float p in melody)
            {
                Sfx.Play(SfxType.Chime, 0.45f, p);
                yield return new WaitForSeconds(0.22f);
            }
        }

        private void Update()
        {
            sway = Mathf.MoveTowards(sway, 0f, Time.deltaTime * 0.6f);
            if (swing != null) swing.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 7f) * 18f * sway + Mathf.Sin(Time.time * 1.3f) * 3f, 0f, 0f);
        }
    }
}
