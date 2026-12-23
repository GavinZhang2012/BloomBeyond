using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>Who is on which side. Hitboxes never hurt their own team.</summary>
    public enum Team { Player, Enemy }

    /// <summary>Everything a hit carries: how much, which way to push, and from whom.</summary>
    public struct DamageInfo
    {
        public int Amount;
        public Vector2 Direction;     // Knockback direction (roughly normalized).
        public float Knockback;       // Knockback strength.
        public Team Source;
        public GameObject Instigator;
        public bool Reflected;        // True if it was a bubble/shot the player hit back.
        public bool Heavy;            // L Vanish Strike / Star-Bloom Burst: breaks armor, stuns.
    }

    /// <summary>Anything that can be dazed for a moment (mobs). The L heavy and Star-Bloom Burst call it.</summary>
    public interface IStunnable
    {
        void Stun(float seconds);
    }

    /// <summary>
    /// Physics layer names, set up by the editor builder (Edit > Project Settings > Tags and Layers).
    /// A LayerMask is a bit-set of layers (Godot: collision_mask).
    /// </summary>
    public static class Layers
    {
        public const string Ground = "Ground";       // Solid floor and walls.
        public const string Platform = "Platform";   // One-way platforms (lily pads): jump up through them.
        public const string Player = "Player";
        public const string Enemy = "Enemy";

        /// <summary>Everything you can stand on.</summary>
        public static int WalkableMask
        {
            get
            {
                int mask = LayerMask.GetMask(Ground, Platform);
                return mask != 0 ? mask : Physics2D.DefaultRaycastLayers;   // Fallback if layers aren't set up.
            }
        }

        /// <summary>Only solid ground (projectiles pop on it, but fly through lily pads).</summary>
        public static int SolidMask
        {
            get
            {
                int mask = LayerMask.GetMask(Ground);
                return mask != 0 ? mask : Physics2D.DefaultRaycastLayers;
            }
        }
    }
}
