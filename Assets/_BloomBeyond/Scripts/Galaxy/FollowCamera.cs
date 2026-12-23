using UnityEngine;

namespace BloomBeyond.Galaxy
{
    /// <summary>Smoothly follows a target from a fixed offset, looking at it (the galaxy map camera).</summary>
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 26f, -18f);
        [SerializeField] private float smoothing = 3.5f;

        public void Snap()
        {
            if (target == null) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(-offset);
        }

        private void Start() => Snap();

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.Lerp(transform.position, target.position + offset, 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
            transform.rotation = Quaternion.LookRotation(-offset);
        }
    }
}
