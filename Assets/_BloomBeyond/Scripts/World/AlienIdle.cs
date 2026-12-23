using UnityEngine;

namespace BloomBeyond.World
{
    /// <summary>A tiny "alive" animation for alien NPCs: a soft bob, sway and breathing squash.</summary>
    public class AlienIdle : MonoBehaviour
    {
        [SerializeField] private float bobHeight = 0.04f;
        [SerializeField] private float speed = 1.6f;
        [SerializeField] private float swayDegrees = 6f;

        private Vector3 basePos, baseScale;
        private Quaternion baseRot;
        private float phase;

        private void Awake()
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            baseScale = transform.localScale;
            phase = Random.value * 10f;   // So a crowd doesn't move in perfect sync.
        }

        private void Update()
        {
            float t = Time.time * speed + phase;
            transform.localPosition = basePos + Vector3.up * (Mathf.Sin(t) * bobHeight);
            transform.localRotation = baseRot * Quaternion.Euler(0f, Mathf.Sin(t * 0.5f) * swayDegrees, 0f);
            float breathe = 1f + Mathf.Sin(t * 2f) * 0.015f;
            transform.localScale = new Vector3(baseScale.x * breathe, baseScale.y / breathe, baseScale.z * breathe);
        }
    }
}
