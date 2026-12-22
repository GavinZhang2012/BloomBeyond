using UnityEngine;

namespace BloomBeyond.Farming
{
    /// <summary>
    /// Gently bobs and spins an object, used for the Drift-Petal bloom that "floats while growing".
    /// Tiny reusable components like this are very "Unity": attach to anything for instant behavior.
    /// </summary>
    public class FloatBob : MonoBehaviour
    {
        [SerializeField] private float height = 0.04f;
        [SerializeField] private float speed = 1.3f;
        [SerializeField] private float spinDegreesPerSecond = 12f;

        private Vector3 startPosition;
        private float timeOffset;

        private void Start()
        {
            startPosition = transform.localPosition;
            timeOffset = Random.value * 10f;   // So several bobbing things don't move in sync.
        }

        private void Update()
        {
            float bob = Mathf.Sin((Time.time + timeOffset) * speed) * height;
            transform.localPosition = startPosition + Vector3.up * bob;
            transform.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.Self);
        }
    }
}
