using System.Collections;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// The player's sword (a glowing leaf-blade).
    ///   Attack (J / left click)            = swing in front of you
    ///   Attack while holding S in the air  = down-strike: bounce ("pogo") off whatever you hit
    /// Hitting an enemy shot sends it flying back at whoever fired it.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    public class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private Hitbox sideHitbox;
        [SerializeField] private Hitbox downHitbox;
        [Tooltip("Glowing swoosh shown while the side swing is active (child of the side hitbox).")]
        [SerializeField] private GameObject sideSlash;
        [SerializeField] private GameObject downSlash;

        [SerializeField] private float activeTime = 0.1f;
        [SerializeField] private float cooldown = 0.26f;
        [SerializeField] private float sideReach = 0.95f;
        [SerializeField] private float pogoBounce = 13f;
        [SerializeField] private float hitRecoil = 4f;

        private PlayerController2D controller;
        private float nextAttackTime;
        private bool swingingDown;

        private void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            sideHitbox.Team = Team.Player;
            downHitbox.Team = Team.Player;
            sideHitbox.HitHurtbox += _ => OnHit(false);
            downHitbox.HitHurtbox += _ => OnHit(true);
            sideHitbox.HitProjectile += p => OnHitProjectile(p, false);
            downHitbox.HitProjectile += p => OnHitProjectile(p, true);
            sideHitbox.HitBlocked += _ => OnBlocked(false);
            downHitbox.HitBlocked += _ => OnBlocked(true);
            if (sideSlash != null) sideSlash.SetActive(false);
            if (downSlash != null) downSlash.SetActive(false);
        }

        private void Update()
        {
            bool locked = controller.Health.IsDead || (GameFlow.Instance != null && GameFlow.Instance.InputLocked);
            if (locked || controller.IsDashing) return;

            if (InputHelper.AttackPressed && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + cooldown;
                bool down = !controller.Grounded && InputHelper.Move.y < -0.5f;
                StartCoroutine(Swing(down));
            }
        }

        private IEnumerator Swing(bool down)
        {
            Hitbox hitbox = down ? downHitbox : sideHitbox;
            GameObject slash = down ? downSlash : sideSlash;
            swingingDown = down;

            if (!down)
            {
                // Put the hitbox on whichever side we're facing.
                hitbox.transform.localPosition = new Vector3(controller.Facing * sideReach, 0.85f, 0f);
                if (slash != null) slash.transform.localRotation = Quaternion.Euler(0f, 0f, controller.Facing > 0 ? -12f : 12f);
            }

            hitbox.Activate();
            if (slash != null) slash.SetActive(true);
            Sfx.Play(SfxType.Swing, 0.3f);

            yield return new WaitForSeconds(activeTime);

            hitbox.Deactivate();
            if (slash != null) slash.SetActive(false);
        }

        private void OnHit(bool down)
        {
            Sfx.Play(SfxType.Hit, 0.5f);
            TimeControl.HitStop(0.06f);
            ArenaCamera.Shake(0.15f, 0.12f);
            if (down) controller.Bounce(pogoBounce);
            else controller.Recoil(-controller.Facing * hitRecoil);
        }

        /// <summary>The sword bounced off armor: a clank, a push back, and a pogo on down-strikes.</summary>
        private void OnBlocked(bool down)
        {
            Sfx.Play(SfxType.Clank, 0.5f);
            TimeControl.HitStop(0.04f);
            if (down) controller.Bounce(pogoBounce);
            else controller.Recoil(-controller.Facing * hitRecoil * 1.5f);
        }

        private void OnHitProjectile(Projectile projectile, bool down)
        {
            if (projectile.TryReflect(Team.Player))
            {
                TimeControl.HitStop(0.07f);
                ArenaCamera.Shake(0.2f, 0.12f);
            }
            else projectile.Pop();
            if (down && swingingDown) controller.Bounce(pogoBounce);
        }
    }
}
