using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// COMBO MOVES (taught by Sensei Obsidian on Cinder-4, the second island). Each one is a held key plus an attack:
    ///
    ///   W + Shift + J   Meteor Smash    leap up, hang a beat, dive and SLAM: a shockwave hits both sides (breaks armor)
    ///   W + J           Rising Dragon   pressed as you jump: a rising uppercut that launches, then an air combo
    ///   Shift + J       Comet Rush      a dash punch straight through enemies, then a sonic-boom finisher
    ///   Shift + K       Spirit Barrage  hover and fire a 7-shot ki volley
    ///   Shift + L       Phantom Step    vanish behind the nearest enemy and smash them the other way (breaks armor)
    ///
    /// "Shift" counts if it's held OR was tapped just before (comboShiftWindow), so Shift-then-J works as well as
    /// both at once, and a combo cancels the Flash-Step that the Shift tap started. Until a combo is learned, the
    /// same keys do the plain move. Each combo has its own cooldown (Quick Sprout shortens them too).
    /// </summary>
    public partial class PlayerCombat
    {
        [Header("Combo moves (taught on Cinder-4)")]
        [Tooltip("A Shift tap this many seconds before J / K / L still counts as holding it.")]
        [SerializeField] private float comboShiftWindow = 0.2f;
        [SerializeField] private float meteorCooldown = 3.5f;
        [SerializeField] private float risingCooldown = 1.6f;
        [SerializeField] private float cometCooldown = 2f;
        [SerializeField] private float barrageCooldown = 3.5f;
        [SerializeField] private float phantomCooldown = 4f;

        [SerializeField] private int meteorDamage = 3;
        [Tooltip("Half-width of the Meteor Smash shockwave.")]
        [SerializeField] private float meteorRadius = 2.8f;
        [SerializeField] private float meteorLeapSpeed = 18f;
        [SerializeField] private float meteorDiveSpeed = 32f;
        [SerializeField] private int risingDamage = 2;
        [SerializeField] private float cometSpeed = 21f;
        [SerializeField] private float cometTime = 0.22f;
        [SerializeField] private int barrageShots = 7;
        [SerializeField] private float phantomRange = 8f;
        [SerializeField] private int phantomDamage = 3;

        private float shiftAt = -10f, jumpedAt = -10f, chasedAt = -10f;
        private readonly Dictionary<Skill, float> comboReady = new Dictionary<Skill, float>();
        private readonly HashSet<Health> struck = new HashSet<Health>();
        private readonly List<Collider2D> strikeHits = new List<Collider2D>();
        private bool comboInvincible, comboWasInvincible, comboAura;

        // =====================================================================
        // Input
        // =====================================================================

        private static bool Knows(Skill s) => PlayerSkills.Has(s);
        private static bool IsComboAct(Act a) => a >= Act.Meteor && a <= Act.Rising;

        private static Skill ActSkill(Act a)
        {
            switch (a)
            {
                case Act.Meteor: return Skill.MeteorSmash;
                case Act.Rising: return Skill.RisingDragon;
                case Act.Comet: return Skill.CometRush;
                case Act.Barrage: return Skill.SpiritBarrage;
                default: return Skill.PhantomStep;
            }
        }

        /// <summary>The combo this press becomes with the keys held right now (or the plain move).</summary>
        private Act ComboOr(Act plain)
        {
            float now = Time.time;
            bool shift = InputHelper.SprintHeld || now - shiftAt <= comboShiftWindow;
            bool up = InputHelper.AimUp;   // (Also the touch stick pushed up.)
            switch (plain)
            {
                case Act.Heavy: return shift && Knows(Skill.PhantomStep) ? Act.Phantom : plain;
                case Act.Ki: return shift && Knows(Skill.SpiritBarrage) ? Act.Barrage : plain;
                case Act.Rush:
                    if (shift && up && Knows(Skill.MeteorSmash)) return Act.Meteor;
                    // Not right after an L-chase: Shift there meant "chase", and J after it is the air combo.
                    if (shift && !up && Knows(Skill.CometRush) && now - chasedAt > 0.35f) return Act.Comet;
                    // W also jumps: only an uppercut when J comes WITH the jump, so W-jump air attacks still work.
                    if (up && !shift && Knows(Skill.RisingDragon) && (controller.Grounded || now - jumpedAt < 0.2f)) return Act.Rising;
                    return plain;
                default: return plain;
            }
        }

        private float ComboCooldownLength(Skill s)
        {
            float b;
            switch (s)
            {
                case Skill.MeteorSmash: b = meteorCooldown; break;
                case Skill.RisingDragon: b = risingCooldown; break;
                case Skill.CometRush: b = cometCooldown; break;
                case Skill.SpiritBarrage: b = barrageCooldown; break;
                case Skill.PhantomStep: b = phantomCooldown; break;
                default: return 0f;
            }
            return b * SproutScale;
        }

        private float ComboCooldownLeft(Skill s) => comboReady.TryGetValue(s, out float t) ? Mathf.Max(0f, t - Time.time) : 0f;

        private bool TryCombo(Act act)
        {
            Skill skill = ActSkill(act);
            if (!Knows(skill)) return true;
            float readyAt = comboReady.TryGetValue(skill, out float t) ? t : 0f;
            if (Time.time < readyAt)
            {
                if (!CooldownTooLong(readyAt)) return false;   // Almost ready: keep it buffered.
                Toast($"{PlayerSkills.Name(skill)} is recharging ({Mathf.CeilToInt(readyAt - Time.time)}s)");
                return true;
            }

            Hurtbox phantomTarget = null;
            if (act == Act.Phantom)
            {
                phantomTarget = FindPhantomTarget();
                if (phantomTarget == null) return TryHeavy();   // Nobody close: a plain Vanish Strike instead.
            }

            comboReady[skill] = Time.time + ComboCooldownLength(skill);
            chainStep = 0;
            kiHeld = false;
            IEnumerator routine;
            switch (act)
            {
                case Act.Meteor: routine = MeteorSmash(); break;
                case Act.Rising: routine = RisingDragon(); break;
                case Act.Comet: routine = CometRush(); break;
                case Act.Barrage: routine = SpiritBarrage(); break;
                default: routine = PhantomStep(phantomTarget); break;
            }
            StartMove(Move.Combo, routine);
            return true;
        }

        /// <summary>Uses a combo right away, skipping its cooldown (automated tests / probes).</summary>
        public void DevCombo(Skill skill)
        {
            comboReady.Remove(skill);
            Act act = skill == Skill.MeteorSmash ? Act.Meteor : skill == Skill.RisingDragon ? Act.Rising :
                      skill == Skill.CometRush ? Act.Comet : skill == Skill.SpiritBarrage ? Act.Barrage : Act.Phantom;
            TryCombo(act);
        }

        // =====================================================================
        // Shared
        // =====================================================================

        private void SetComboInvincible(bool on)
        {
            if (on && !comboInvincible) { comboWasInvincible = health.Invincible; health.Invincible = true; comboInvincible = true; }
            else if (!on && comboInvincible) { health.Invincible = comboWasInvincible; comboInvincible = false; }
        }

        private void ComboAura(bool on)
        {
            if (on) { comboAura = true; aura.gameObject.SetActive(true); return; }
            if (!comboAura) return;
            comboAura = false;
            if (!charging && !beamCharged) aura.gameObject.SetActive(false);
        }

        /// <summary>Cleans up after a combo (it ended, or got interrupted by a hit: then the knockback is kept).</summary>
        private void EndCombo()
        {
            SetComboInvincible(false);
            ComboAura(false);
            controller.StopDrive(controller.Velocity);
        }

        private void FinishCombo()
        {
            EndCombo();
            current = Move.None;
            running = null;
        }

        private Vector2 Feet => transform.position;

        /// <summary>
        /// Hits every enemy hurtbox in a box once per 'struck' set (clear it to allow another hit). dir.x == 0 means
        /// "away from the box's center" (a shockwave). Armor clanks unless the strike is heavy and the armor breakable.
        /// Enemy shots in the box pop. Returns how many enemies took damage.
        /// </summary>
        private int Strike(Vector2 center, Vector2 size, int damage, Vector2 dir, float knockback, bool heavy, float stun,
                           ImpactTier tier, float gain)
        {
            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = true;
            strikeHits.Clear();
            Physics2D.SyncTransforms();
            Physics2D.OverlapBox(center, size, 0f, filter, strikeHits);
            int landed = 0;
            foreach (Collider2D col in strikeHits)
            {
                if (col == null) continue;
                var hurtbox = col.GetComponent<Hurtbox>();
                if (hurtbox != null && hurtbox.Health != null && hurtbox.Team != Team.Player)
                {
                    Health victim = hurtbox.Health;
                    if (victim.IsDead || !struck.Add(victim)) continue;
                    float side = Mathf.Sign(col.bounds.center.x - center.x == 0f ? controller.Facing : col.bounds.center.x - center.x);
                    Vector2 d = new Vector2(dir.x == 0f ? side : dir.x, dir.y).normalized;
                    Vector2 at = Vector2.Lerp(col.ClosestPoint(center), col.bounds.center, 0.25f);

                    if (hurtbox.Armored && heavy && hurtbox.BreakableByHeavy) hurtbox.BreakArmor();
                    if (hurtbox.Armored || (hurtbox.OnlyHeavyOrShots && !heavy))
                    {
                        hurtbox.NotifyBlocked();
                        Sfx.Play(SfxType.Clank, 0.5f);
                        HitFeedback.Play(at, -d, ImpactTier.Clank);
                        continue;
                    }
                    bool hit = victim.TakeDamage(new DamageInfo
                    {
                        Amount = damage,
                        Direction = d,
                        Knockback = knockback,
                        Source = Team.Player,
                        Instigator = gameObject,
                        Heavy = heavy,
                    });
                    if (!hit) continue;
                    landed++;
                    gauge.Add(gain);
                    Sfx.Play(SfxType.Hit, 0.45f, Random.Range(0.85f, 1.05f));
                    HitFeedback.Play(at, d, tier);
                    if (stun > 0f && !victim.IsDead) victim.GetComponent<IStunnable>()?.Stun(stun);
                    CheckDefeat(hurtbox);
                    continue;
                }
                var projectile = col.GetComponentInParent<Projectile>();
                if (projectile != null && projectile.Team != Team.Player) projectile.Pop();
            }
            return landed;
        }

        // =====================================================================
        // W + Shift + J: Meteor Smash
        // =====================================================================

        private IEnumerator MeteorSmash()
        {
            struck.Clear();
            int face = controller.Facing;
            if (controller.Grounded)
            {
                // Coil...
                controller.Drive(Vector2.zero, 0.07f);
                controller.Pose(new Vector2(1.25f, 0.75f), 0f, 0f);
                controller.Rig?.HeavyCrouch();
                yield return new WaitForSeconds(0.07f);
                // ...and launch straight up, fists locked overhead.
                controller.Drive(new Vector2(face * 1.5f, meteorLeapSpeed), 0.24f);
                controller.Pose(new Vector2(0.75f, 1.32f), 0f, 0f);
                controller.Rig?.Overhead(0.5f);
                DustBurst.Spawn(Feet, 0.7f);
                Sfx.Play(SfxType.Jump, 0.45f, 0.8f);
                yield return new WaitForSeconds(0.24f);
            }
            else controller.Rig?.Overhead(0.3f);

            // Apex: hang for a beat while the energy gathers (untouchable from here to the landing).
            controller.Drive(Vector2.zero, 0.16f);
            SetComboInvincible(true);
            ComboAura(true);
            Sfx.Play(SfxType.Rumble, 0.4f);
            ImpactFx.Spawn(Feet + Vector2.up * 1.1f, Vector2.zero, ImpactTier.Light);
            yield return new WaitForSeconds(0.16f);

            // DIVE.
            controller.Rig?.Dive(1.2f);
            controller.Ghosts(5, 0.03f);
            controller.Pose(new Vector2(0.7f, 1.35f), 0f, 30f);
            Sfx.Play(SfxType.Dash, 0.5f, 0.75f);
            controller.Drive(new Vector2(face * 2.5f, -meteorDiveSpeed), 1.2f);
            yield return new WaitForFixedUpdate();
            for (float t = 0f; t < 1.2f && !controller.Grounded; t += Time.deltaTime)
            {
                // Anything under the dive gets clipped on the way down.
                Strike(Feet + new Vector2(face * 0.2f, 0.4f), new Vector2(1.3f, 1.2f), 1, new Vector2(face, 0.2f), 4f, false, 0.3f,
                       ImpactTier.Light, gainRush);
                yield return null;
            }

            // SLAM: a shockwave out to both sides.
            controller.StopDrive(Vector2.zero);
            Vector2 feet = Feet;
            struck.Clear();
            Strike(feet + Vector2.up * 0.8f, new Vector2(meteorRadius * 2f, 2.2f), meteorDamage, new Vector2(0f, 0.9f), 13f, true, 1f,
                   ImpactTier.Heavy, gainHeavy);
            ImpactFx.Smash(feet + Vector2.up * 0.3f, feet.y, 1.8f);
            ImpactFx.Spawn(feet + Vector2.up * 0.4f, Vector2.zero, ImpactTier.Heavy);
            SlashArc.Cut(feet + new Vector2(1.7f, 0.15f), 0f, 2.8f, 0.3f);   // Ground shockwave streaks, both ways.
            SlashArc.Cut(feet + new Vector2(-1.7f, 0.15f), 0f, 2.8f, 0.3f);
            ArenaCamera.Shake(0.55f, 0.35f, Vector2.down);
            ArenaCamera.Kick(Vector2.down, 0.3f);
            TimeControl.HitStop(TimeControl.StopSmash);
            Sfx.Play(SfxType.Break, 0.7f, 0.75f);
            Sfx.Play(SfxType.Wave, 0.5f, 0.7f);
            controller.Pose(new Vector2(1.45f, 0.62f), 0f, 0f);
            controller.Rig?.HeavyCrouch();
            SetComboInvincible(false);
            yield return new WaitForSeconds(0.18f);   // Recovery: a small window to punish a whiff.
            FinishCombo();
        }

        // =====================================================================
        // W + J: Rising Dragon
        // =====================================================================

        private IEnumerator RisingDragon()
        {
            struck.Clear();
            int face = controller.Facing;
            controller.Drive(Vector2.zero, 0.05f);
            controller.Pose(new Vector2(1.2f, 0.8f), 0.1f, 5f);
            controller.Rig?.HeavyCrouch();
            yield return new WaitForSeconds(0.05f);

            controller.Rig?.Uppercut(0.25f);
            controller.Pose(new Vector2(0.78f, 1.32f), 0.15f, -10f);
            controller.Drive(new Vector2(face * 2.5f, 15f), 0.26f);
            SlashArc.Swing(transform, new Vector2(face * 0.5f, 0.9f), 1.1f, Mirror(-50f), Mirror(100f), 0.36f);
            Sfx.Play(SfxType.Swing, 0.45f, 0.9f);
            for (float t = 0f; t < 0.26f; t += Time.deltaTime)
            {
                Strike(Feet + new Vector2(face * 0.75f, 1.3f), new Vector2(1.4f, 1.9f), risingDamage, new Vector2(face * 0.25f, 1f), 12f,
                       false, 0.6f, ImpactTier.Medium, gainRush * 1.5f);
                yield return null;
            }
            controller.StopDrive(new Vector2(face * 1f, 2f));
            controller.Hang(airHang * 1.4f);
            airRushes = 0;   // A fresh air combo after the launch.
            FinishCombo();
        }

        // =====================================================================
        // Shift + J: Comet Rush
        // =====================================================================

        private IEnumerator CometRush()
        {
            struck.Clear();
            int face = controller.Facing;
            controller.Drive(new Vector2(face * cometSpeed, 0f), cometTime);
            SetComboInvincible(true);
            controller.Rig?.Comet(cometTime + 0.05f);
            controller.Pose(new Vector2(1.5f, 0.7f), 0.3f, 28f);
            controller.Ghosts(5, 0.035f);
            Sfx.Play(SfxType.Dash, 0.5f, 1.15f);
            ImpactFx.Spawn(Feet + new Vector2(-face * 0.3f, 0.85f), new Vector2(face, 0f), ImpactTier.Light);
            SlashArc.Cut(Feet + new Vector2(face * cometSpeed * cometTime * 0.5f, 0.85f), 0f, cometSpeed * cometTime, 0.32f);   // The comet streak.
            for (float t = 0f; t < cometTime; t += Time.deltaTime)
            {
                Strike(Feet + new Vector2(face * 0.6f, 0.85f), new Vector2(1.4f, 1.4f), 1, new Vector2(face, 0.15f), 3f, false, 0.35f,
                       ImpactTier.Light, gainRush);
                yield return null;
            }
            controller.StopDrive(new Vector2(face * 4f, 0f));
            SetComboInvincible(false);

            // Sonic boom behind the comet: everything it passed through gets blasted away.
            struck.Clear();
            controller.Rig?.Punch(1);
            controller.Pose(new Vector2(1.3f, 0.8f), 0.35f, 18f);
            Strike(Feet + new Vector2(-face * 1.2f, 0.85f), new Vector2(4.2f, 1.7f), 2, new Vector2(0f, 0.4f), 13f, false, 0.8f,
                   ImpactTier.Medium, gainRush * 1.5f);
            ImpactFx.Spawn(Feet + new Vector2(-face * 1.5f, 0.85f), Vector2.zero, ImpactTier.Medium);
            ArenaCamera.Shake(0.25f, 0.18f, new Vector2(face, 0f));
            Sfx.Play(SfxType.Wave, 0.35f, 1.3f);
            yield return new WaitForSeconds(0.12f);
            FinishCombo();
        }

        // =====================================================================
        // Shift + K: Spirit Barrage
        // =====================================================================

        private IEnumerator SpiritBarrage()
        {
            int face = controller.Facing;
            const float interval = 0.065f;
            controller.Drive(Vector2.zero, barrageShots * interval + 0.12f);   // Hover in place (works in the air too).
            ComboAura(true);
            Sfx.Play(SfxType.Chime, 0.3f, 1.3f);
            for (int i = 0; i < barrageShots; i++)
            {
                float a = (i % 2 == 0 ? 1f : -1f) * Random.Range(2f, 13f) * Mathf.Deg2Rad;
                FireBarrageShot(new Vector2(Mathf.Cos(a) * face, Mathf.Sin(a)), i);
                controller.Rig?.Punch(i);
                controller.Pose(new Vector2(0.92f, 1.06f), -0.08f, -4f);
                yield return new WaitForSeconds(interval);
            }
            yield return new WaitForSeconds(0.1f);
            FinishCombo();
        }

        private void FireBarrageShot(Vector2 dir, int i)
        {
            var go = new GameObject("Spirit Barrage Shot");
            go.layer = gameObject.layer;
            go.transform.position = (Vector2)transform.position + new Vector2(controller.Facing * 0.75f, 0.8f + (i % 2 == 0 ? 0.1f : -0.1f));
            go.transform.localScale = Vector3.one * 0.7f;   // Smaller than a Seed Shot.
            var circle = go.AddComponent<CircleCollider2D>();
            circle.radius = 0.28f;
            circle.isTrigger = true;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var hitbox = go.AddComponent<Hitbox>();
            hitbox.Team = Team.Player;
            hitbox.Damage = 1 + (Shop.Has(Shop.ThornSeeds) ? 1 : 0);
            hitbox.Knockback = 2f;
            var shot = go.AddComponent<Projectile>();
            shot.Configure(0f, false, 0.2f, 0.9f, false);
            if (KiOrbFx.Attach(go, shot, dir, false) == null)
            {
                var look = MakeSphere("Visual", go.transform, seedMaterial);
                look.transform.localScale = new Vector3(0.5f, 0.36f, 0.36f);
            }
            hitbox.HitHurtbox += target =>
            {
                CheckDefeat(target);
                gauge.Add(2f);
                ImpactFx.Spawn(ContactPoint(target, hitbox), dir, ImpactTier.Light);
                Sfx.Play(SfxType.Hit, 0.22f, Random.Range(1f, 1.2f));
            };
            hitbox.HitProjectile += enemyShot =>
            {
                ImpactFx.Spawn(enemyShot.transform.position, dir, ImpactTier.Clank);
                enemyShot.Pop();
                shot.Pop();
            };
            shot.Launch(dir * 19f, Team.Player, transform);
            Sfx.Play(SfxType.Spit, 0.22f, 1.25f);
        }

        // =====================================================================
        // Shift + L: Phantom Step
        // =====================================================================

        /// <summary>The nearest living enemy hurtbox within phantomRange (or null).</summary>
        private Hurtbox FindPhantomTarget()
        {
            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = true;
            strikeHits.Clear();
            Physics2D.OverlapCircle(Feet + Vector2.up * 0.8f, phantomRange, filter, strikeHits);
            Hurtbox best = null;
            float bestD = float.MaxValue;
            foreach (Collider2D col in strikeHits)
            {
                var h = col != null ? col.GetComponent<Hurtbox>() : null;
                if (h == null || h.Health == null || h.Team == Team.Player || h.Health.IsDead || !col.enabled) continue;
                float d = Mathf.Abs(col.bounds.center.x - transform.position.x) + Mathf.Abs(col.bounds.center.y - transform.position.y) * 0.5f;
                if (d < bestD) { bestD = d; best = h; }
            }
            return best;
        }

        private IEnumerator PhantomStep(Hurtbox target)
        {
            Collider2D col = target != null ? target.GetComponent<Collider2D>() : null;
            if (col == null) { FinishCombo(); yield break; }
            Vector2 from = Feet;
            float side = Mathf.Sign(col.bounds.center.x - from.x);   // Come out on the FAR side of the enemy.
            if (side == 0f) side = controller.Facing;
            Vector2 dest = PhantomSpot(col, side);
            if (!SpotFree(dest)) { side = -side; dest = PhantomSpot(col, side); }   // A wall behind it: the near side.
            if (!SpotFree(dest)) dest = from;

            controller.Ghosts(1);
            ImpactFx.Spawn(from + Vector2.up * 0.85f, new Vector2(side, 0f), ImpactTier.Light);
            controller.Teleport(dest, side > 0f ? -1 : 1);   // Face back toward the enemy.
            controller.Drive(Vector2.zero, 0.12f);
            SetComboInvincible(true);
            Sfx.Play(SfxType.Dash, 0.55f, 0.7f);
            ImpactFx.Spawn(dest + Vector2.up * 0.85f, new Vector2(-side, 0f), ImpactTier.Light);
            ArenaCamera.Kick(dest - from, 0.12f);
            controller.Rig?.HeavyCrouch();
            controller.Pose(new Vector2(1.3f, 0.7f), -0.1f, -8f);
            yield return new WaitForSeconds(0.1f);

            int face = controller.Facing;
            struck.Clear();
            controller.Rig?.HeavyStrike();
            controller.Pose(new Vector2(1.55f, 0.68f), 0.6f, 24f);
            SlashArc.Swing(transform, new Vector2(face * 0.7f, 0.85f), 1.45f, Mirror(120f), Mirror(-70f), 0.55f);
            Sfx.Play(SfxType.Swing, 0.5f);
            int n = Strike(Feet + new Vector2(face * 1f, 0.8f), new Vector2(2f, 1.8f), phantomDamage, new Vector2(face, 0.35f), 15f, true, 1.2f,
                           ImpactTier.Heavy, gainHeavy);
            if (n > 0)
            {
                Vector2 at = (Vector2)col.bounds.center;
                ImpactFx.Smash(at, FeetY(target), 1.2f);
                SlashArc.Cut(at, -30f * face, 2.6f, 0.34f);
                Sfx.Play(SfxType.Break, 0.55f);
            }
            SetComboInvincible(false);
            controller.StopDrive(Vector2.zero);
            if (!controller.Grounded) controller.Hang(airHang);
            yield return new WaitForSeconds(0.15f);
            FinishCombo();
        }

        private static Vector2 PhantomSpot(Collider2D enemy, float side) =>
            new Vector2(enemy.bounds.center.x + side * (enemy.bounds.extents.x + 0.6f), enemy.bounds.min.y + 0.02f);

        /// <summary>Room for the player's body at these feet (no solid ground or walls in the way).</summary>
        private static bool SpotFree(Vector2 feet) =>
            Physics2D.OverlapBox(feet + new Vector2(0f, 0.75f), new Vector2(0.6f, 1.2f), 0f, Layers.SolidMask) == null;
    }
}
