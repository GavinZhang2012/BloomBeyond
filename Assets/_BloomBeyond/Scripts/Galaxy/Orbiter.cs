using UnityEngine;

namespace BloomBeyond.Galaxy
{
    /// <summary>Spins this object around its own Y axis (planets turning, a camera pivot circling a scene).</summary>
    public class Orbiter : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 10f;
        [SerializeField] private Vector3 axis = Vector3.up;
        [SerializeField] private bool unscaled = true;

        private void Update()
        {
            float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            transform.Rotate(axis, degreesPerSecond * dt, Space.Self);
        }
    }
}
