using System;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>A platform that glides between two points and carries you (an old barge, a lava raft, a cloud).</summary>
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Vector3 offset = new Vector3(0f, 0f, 8f);
        [SerializeField] private float seconds = 4f;
        [SerializeField] private float pause = 0.8f;
        private Vector3 a;
        private float t;
        private Vector3 size;

        public void Setup(Vector3 travel, float travelSeconds) { offset = travel; seconds = travelSeconds; }

        private void Start()
        {
            a = transform.position;
            var col = GetComponent<Collider>();
            size = col != null ? col.bounds.size : new Vector3(3f, 0.5f, 3f);
        }

        private void FixedUpdate()
        {
            float cycle = 2f * (seconds + pause);
            t += Time.fixedDeltaTime;
            float k = Mathf.Repeat(t, cycle);
            float u = k < pause ? 0f : k < pause + seconds ? (k - pause) / seconds : k < 2f * pause + seconds ? 1f : 1f - (k - 2f * pause - seconds) / seconds;
            Vector3 target = a + offset * Mathf.SmoothStep(0f, 1f, u);
            Vector3 delta = target - transform.position;
            ExplorePlayer p = ActKit.Player;
            if (p != null && delta.sqrMagnitude > 0f)
            {
                Vector3 rel = p.transform.position - transform.position;
                bool onTop = Mathf.Abs(rel.x) < size.x * 0.5f + 0.2f && Mathf.Abs(rel.z) < size.z * 0.5f + 0.2f && rel.y > -0.2f && rel.y < size.y * 0.5f + 0.7f && p.Grounded;
                if (onTop)
                {
                    var cc = p.GetComponent<CharacterController>();
                    if (cc != null && cc.enabled) cc.Move(delta);
                }
            }
            transform.position = target;
        }
    }
}
