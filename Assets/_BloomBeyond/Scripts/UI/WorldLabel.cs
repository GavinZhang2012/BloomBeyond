using UnityEngine;

namespace BloomBeyond.UI
{
    /// <summary>
    /// A floating text label in the world ("SEED SHOP", "DIM LAMP"...). The Hud draws it on screen
    /// above this object's position while the player is nearby.
    ///
    /// Why not a 3D text mesh? HDRP can't render Unity's old TextMesh shader, and TextMeshPro needs
    /// extra setup. Drawing it through the HUD works in every render pipeline with zero setup.
    /// We'll swap to real diegetic signs (TextMeshPro / textures) during the art pass.
    /// </summary>
    public class WorldLabel : MonoBehaviour
    {
        [SerializeField] private string text = "Label";
        [SerializeField] private Color color = Color.white;
        [SerializeField, Min(1f)] private float maxDistance = 12f;

        public string Text => text;
        public Color Color => color;
        public float MaxDistance => maxDistance;
    }
}
