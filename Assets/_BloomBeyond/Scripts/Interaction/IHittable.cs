using UnityEngine;

namespace BloomBeyond.Interaction
{
    /// <summary>Anything on a planet stage the leaf-blade can hit (cracked boulders, wind chimes).</summary>
    public interface IHittable
    {
        /// <param name="from">Where the hit came from (the player's position).</param>
        void Hit(Vector3 from);
    }
}
