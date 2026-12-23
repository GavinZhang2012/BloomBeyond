using UnityEngine;

namespace BloomBeyond.UI
{
    /// <summary>
    /// A floating text label in the world ("FROG ELDER", "GLIMMERMARSH"...). The Hud draws it on screen
    /// above this object's position while the camera is nearby.
    ///
    /// Why not a 3D text mesh? The old TextMesh shader doesn't suit URP, and TextMeshPro needs
    /// extra setup. Drawing it through the HUD works in every render pipeline with zero setup.
    /// We'll swap to real diegetic signs (TextMeshPro / textures) during the art pass.
    /// </summary>
    public class WorldLabel : MonoBehaviour
    {
        [SerializeField] private string text = "Label";
        [SerializeField] private Color color = Color.white;
        [SerializeField, Min(1f)] private float maxDistance = 12f;

        public string Text { get => text; set => text = value; }
        public Color Color { get => color; set => color = value; }
        public float MaxDistance => maxDistance;
    }
}
