using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Level
{
    /// <summary>
    /// A coin (or star-shard) in a 2D room: spins, bobs, and is collected by touching it.
    /// Give it an id (like "1-1:shard:0") to make it one-time-only across saves; leave it empty
    /// for loose coins that come back when the room reloads.
    /// </summary>
    public class Coin2D : PlayerZone
    {
        [SerializeField] private string id;
        [SerializeField] private bool isShard;
        [SerializeField] private Transform visual;

        private Vector3 basePos;
        private float phase;

        protected override void Awake()
        {
            base.Awake();
            basePos = transform.position;
            phase = basePos.x * 1.7f;
        }

        protected override void Start()
        {
            base.Start();
            if (!string.IsNullOrEmpty(id) && GameFlow.Instance != null && GameFlow.Instance.IsCollected(id))
                gameObject.SetActive(false);
        }

        private void Update()
        {
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 3f + phase) * 0.12f);
            if (visual != null) visual.Rotate(0f, 180f * Time.deltaTime, 0f, Space.World);
        }

        protected override void OnPlayerEnter()
        {
            GameFlow flow = GameFlow.Instance;
            if (flow != null) flow.Collect(id, isShard);
            if (isShard)
            {
                Sfx.Play(SfxType.Shard, 0.6f);
                Hud.Toast("Star-shard found!", Hud.Gold);
            }
            else Sfx.Play(SfxType.Coin, 0.4f, 1f + Random.Range(-0.05f, 0.1f));
            gameObject.SetActive(false);
        }
    }
}
