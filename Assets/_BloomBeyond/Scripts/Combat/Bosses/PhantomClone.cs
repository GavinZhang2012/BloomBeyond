using System.Collections;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// A shadow copy of the Mire Phantom (phase 2). Translucent, no ground shadow, 1 HP: any hit pops it
    /// in a puff of smoke with a little hitstop. The real MirePhantom moves it around and tells it what to do.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PhantomBody))]
    public class PhantomClone : MonoBehaviour
    {
        [SerializeField] private GameObject popEffect;

        // Looked up on first use: the clones start switched off, so Awake may not have run yet.
        public PhantomBody Body => body != null ? body : body = GetComponent<PhantomBody>();
        public Health Health => health != null ? health : health = GetComponent<Health>();
        public bool Alive => gameObject.activeSelf && !Health.IsDead && !Body.Dead;

        private PhantomBody body;
        private Health health;

        private void Awake() => Health.Died += Pop;

        /// <summary>Splits off the real phantom and appears at 'position'.</summary>
        public void Appear(Vector3 position)
        {
            transform.position = position;
            gameObject.SetActive(true);
            Health.ResetHealth();
            Body.Dead = false;
            Body.SetShown(true);
            Body.SetHurtable(true);
            Body.SetContact(true);
            Body.FacePlayer();
            Puff();
        }

        /// <summary>Fades away quietly (the cycle ended).</summary>
        public void Fade()
        {
            if (!gameObject.activeSelf) return;
            Body.Dead = true;
            Body.Interrupt();
            Body.SetContact(false);
            Puff();
            gameObject.SetActive(false);
        }

        private void Pop()
        {
            Body.Dead = true;
            Body.Interrupt();
            Body.SetContact(false);
            Body.SetHurtable(false);
            TimeControl.HitStop(TimeControl.StopMedium);
            Sfx.Play(SfxType.Break, 0.5f, 1.3f);
            ArenaCamera.Shake(0.15f, 0.12f);
            Puff();
            StartCoroutine(HideSoon());
        }

        private IEnumerator HideSoon()
        {
            Body.SetShown(false);
            yield return new WaitForSeconds(0.05f);
            gameObject.SetActive(false);
        }

        private void Puff()
        {
            if (popEffect == null) return;
            var fx = Instantiate(popEffect, transform.position + Vector3.up * 1f, Quaternion.identity);
            fx.SetActive(true);
            Destroy(fx, 2f);
        }
    }
}
