using UnityEngine;

namespace BloomBeyond.Explore
{
    /// <summary>Touching this (lava) sends you back to the last checkpoint. Needs a trigger collider.</summary>
    public class Hazard : MonoBehaviour
    {
        [SerializeField] private string message = "Ouch! Too hot!";
        public string Message => message;
    }
}
