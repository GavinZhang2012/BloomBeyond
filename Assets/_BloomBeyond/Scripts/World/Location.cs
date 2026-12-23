using UnityEngine;
using BloomBeyond.Data;

namespace BloomBeyond.World
{
    /// <summary>
    /// A place you can be: the ship, or a planet's landing area. All locations live in the same
    /// scene, far apart, and "travel" teleports you between them behind a fade.
    /// (In Godot you might use separate scenes + change_scene; one scene keeps plants growing
    /// on the ship while you're away and needs no loading screens.)
    /// </summary>
    public class Location : MonoBehaviour
    {
        [SerializeField] private string locationId = "ship";
        [SerializeField] private string displayName = "Your Ship";
        [Tooltip("Empty for the ship.")]
        [SerializeField] private PlanetData planet;
        [SerializeField] private Transform spawnPoint;
        [TextArea(2, 3)] [SerializeField] private string arrivalText;

        [Header("Environment")]
        [Tooltip("1 = normal, 0.5 = floaty.")]
        [SerializeField, Range(0.2f, 1.5f)] private float gravityScale = 1f;
        [Tooltip("The one shared 'sun' directional light is re-aimed/re-colored per location.")]
        [SerializeField] private Color sunColor = Color.white;
        [Tooltip("HDRP directional light intensity in LUX.")]
        [SerializeField, Min(0f)] private float sunLux = 4f;
        [SerializeField] private Vector3 sunEuler = new Vector3(50f, -30f, 0f);
        [Tooltip("Fall this far below the spawn point and you're gently put back (sky islands!).")]
        [SerializeField, Min(2f)] private float respawnDepth = 30f;

        public string LocationId => locationId;
        public string DisplayName => displayName;
        public PlanetData Planet => planet;
        public string ArrivalText => arrivalText;
        public float GravityScale => gravityScale;
        public Color SunColor => sunColor;
        public float SunLux => sunLux;
        public Quaternion SunRotation => Quaternion.Euler(sunEuler);
        public float RespawnDepth => respawnDepth;
        public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position + Vector3.up * 0.1f;
        public float SpawnYaw => spawnPoint != null ? spawnPoint.eulerAngles.y : transform.eulerAngles.y;
    }
}
