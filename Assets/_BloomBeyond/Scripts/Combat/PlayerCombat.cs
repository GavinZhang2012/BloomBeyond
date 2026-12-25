using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// The player's attacks in the side view: a fast arcade layout (WASD + Space + J / K / L / Shift / I).
    ///
    ///   J (or click)  Rush combo: tap for up to 4 quick hits, the 4th is a finisher. Every hit also
    ///                 knocks enemy shots back at whoever fired them. Down + J in the air = pogo.
    ///                 Hits in the air make you hang for a moment, so you can juggle (air combos).
    ///   K             Seed Shot: a quick energy shot. Keep holding K (or press Down + K) with 25+
    ///                 Bloom Energy for a Bloom Beam that goes through enemies and cancels their shots.
    ///   L             Vanish Strike: a heavy knockback blow (2 damage), breaks armor, stuns.
    ///                 Press Shift right after it lands to chase the enemy (PlayerController2D).
    ///   I / U         Hold to charge the Bloom Gauge with an aura (you can't move). Tap when full for
    ///                 Star-Bloom Burst: a ring of petals, damage + stun around you, +1 heart.
    ///   ;             Bloom Supernova (ULTIMATE): a short wind-up (untouchable), then a huge flower blast
    ///                 that hits every enemy around you, ignores armor and pops every enemy shot.
    ///   K, L and ; are SKILLS with cooldowns (K short, L short, ; long), shown on the HUD's skill bar.
    ///   Shift         Flash-Step lives in PlayerController2D.
    ///
    /// Which moves are unlocked comes from PlayerSkills. Melee hits fill the BloomGauge.
    /// Older arena scenes only have the side / down hitboxes; the L hitbox is made here in code.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    public class PlayerCombat : MonoBehaviour, ISkillCooldowns
    {
        [Header("J: Rush combo (uses the side swing; Down + J in the air = down-strike pogo)")]
        [SerializeField] private Hitbox sideHitbox;
        [SerializeField] private Hitbox downHitbox;
        [Tooltip("Glowing swoosh shown while the side swing is active (child of the side hitbox).")]
        [SerializeField] private GameObject sideSlash;
        [SerializeField] private GameObject downSlash;
        [SerializeField] private float activeTime = 0.1f;
        [SerializeField] private float sideReach = 0.95f;
        [SerializeField] private float pogoBounce = 13f;
        [SerializeField] private float hitRecoil = 4f;
        [SerializeField] private float rushActive = 0.07f;
        [SerializeField] private float rushCooldown = 0.12f;
        [SerializeField] private float finisherCooldown = 0.32f;
        [Tooltip("Seconds after a hit in which the next J continues the combo.")]
        [SerializeField] private float chainWindow = 0.35f;
        [SerializeField] private int rushHits = 4;
        [SerializeField] private float rushKnockback = 4f;
        [SerializeField] private float finisherKnockback = 12f;
        [SerializeField] private float airHang = 0.28f;

        [Header("K: Seed Shot / Bloom Beam")]
        [SerializeField] private float shotSpeed = 17f;
        [Tooltip("K is a skill: seconds before it can be used again (a beam restarts it too).")]
        [SerializeField] private float kiSkillCooldown = 1.2f;
        [SerializeField] private float beamSpeed = 24f;
        [SerializeField] private float beamHoldTime = 0.35f;
        [SerializeField] private float beamCost = 25f;
        [SerializeField] private int beamDamage = 3;

        [Header("L: Vanish Strike")]
        [SerializeField] private float heavyReach = 1.1f;
        [SerializeField] private Vector2 heavySize = new Vector2(1.9f, 1.6f);
        [SerializeField] private int heavyDamage = 2;
        [SerializeField] private float heavyWindup = 0.1f;
        [SerializeField] private float heavyActive = 0.12f;
        [Tooltip("L is a skill: seconds before it can be used again.")]
        [SerializeField] private float heavySkillCooldown = 2.5f;
        [SerializeField] private float heavyKnockback = 14f;
        [SerializeField] private float heavyStun = 0.9f;

        [Header("I: Charge Aura / Star-Bloom Burst")]
        [SerializeField] private float chargePerSecond = 40f;
        [SerializeField] private float burstRadius = 4f;
        [SerializeField] private int burstDamage = 3;
        [SerializeField] private float burstStun = 1.2f;

        [Header("; : Bloom Supernova (ultimate skill)")]
        [SerializeField] private float ultimateCooldown = 40f;
        [SerializeField] private float ultimateWindup = 0.5f;
        [SerializeField] private float ultimateRadius = 13f;
        [SerializeField] private int ultimateDamage = 4;
        [SerializeField] private float ultimateStun = 2f;

        [Header("Bloom Gauge gained per landed melee hit")]
        [SerializeField] private float gainRush = 7f;
        [SerializeField] private float gainHeavy = 15f;
        [SerializeField] private float gainReflect = 10f;

        private enum Move { None, Rush, Heavy, Ultimate }

        private PlayerController2D controller;
        private Health health;
        private BloomGauge gauge;
        private Hitbox heavyHitbox;
        private GameObject heavySlash;
        private Transform aura;
        private Material petalMaterial, flashMaterial, seedMaterial, beamMaterial, auraMaterial;

        private Move current;
        private Coroutine running;
        private float nextRush, nextShot, nextHeavy, nextUltimate;
        private bool ultWasInvincible;
        private int chainStep, airRushes;
        private float chainExpires;
        private bool swingingDown, finisherSwing;
        private float lockedToastAt = -10f;
        private bool kiHeld, beamCharged;
        private float kiPressedAt;
        private bool charging, toldFull;

        public BloomGauge Gauge => gauge;
        /// <summary>Where the J combo is (1-4), 0 when not in a combo.</summary>
        public int ComboStep => Time.time <= chainExpires ? chainStep : 0;
        public bool Charging => charging;
        public bool UsingUltimate => current == Move.Ultimate;

        // ---- Skill cooldowns (the HUD reads these through PlayerSkills.Cooldowns) ----
        public float CooldownLeft(Skill skill)
        {
            switch (skill)
            {
                case Skill.KiBlast: return Mathf.Max(0f, nextShot - Time.time);
                case Skill.Heavy: return Mathf.Max(0f, nextHeavy - Time.time);
                case Skill.Ultimate: return Mathf.Max(0f, nextUltimate - Time.time);
                default: return 0f;
            }
        }

        public float CooldownLength(Skill skill)
        {
            switch (skill)
            {
                case Skill.KiBlast: return kiSkillCooldown;
                case Skill.Heavy: return heavySkillCooldown;
                case Skill.Ultimate: return ultimateCooldown;
                default: return 0f;
            }
        }

        private void OnEnable() => PlayerSkills.Cooldowns = this;
        private void OnDisable() { if (ReferenceEquals(PlayerSkills.Cooldowns, this)) PlayerSkills.Cooldowns = null; }

        private void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            health = GetComponent<Health>();
            gauge = GetComponent<BloomGauge>();
            if (gauge == null) gauge = gameObject.AddComponent<BloomGauge>();

            sideHitbox.Team = Team.Player;
            downHitbox.Team = Team.Player;
            sideHitbox.HitHurtbox += _ => OnRushHit(false);
            downHitbox.HitHurtbox += _ => OnRushHit(true);
            sideHitbox.HitProjectile += p => OnRushProjectile(p, false);
            downHitbox.HitProjectile += p => OnRushProjectile(p, true);
            sideHitbox.HitBlocked += _ => OnBlocked(true, false);
            downHitbox.HitBlocked += _ => OnBlocked(true, true);
            if (sideSlash != null) sideSlash.SetActive(false);
            if (downSlash != null) downSlash.SetActive(false);

            MakeMaterials();

            // The L hitbox is made in code, so the existing arena scenes work without a rebuild.
            heavyHitbox = MakeHitbox("Heavy Hitbox (L)", heavySize, heavyDamage, heavyKnockback, true, new Vector3(2.1f, 1.1f, 0.1f), out heavySlash);
            heavyHitbox.HitHurtbox += OnHeavyHit;
            heavyHitbox.HitBlocked += _ => OnBlocked(false, false);
            heavyHitbox.HitProjectile += p => p.Pop();

            aura = MakeSphere("Charge Aura", transform, auraMaterial).transform;
            aura.localPosition = new Vector3(0f, 0.8f, 1.8f);   // Behind the player (the camera looks down +Z), so it frames them.
            aura.gameObject.SetActive(false);

            controller.GhostMaterial = beamMaterial;
            controller.Chased += () => { airRushes = 0; chainStep = 0; };   // A chase starts a fresh air combo.
            health.Damaged += _ => { Interrupt(); chainStep = 0; StopCharging(); kiHeld = false; };
        }

        private void Update()
        {
            if (controller.Grounded) airRushes = 0;
            if (aura.gameObject.activeSelf)
                aura.localScale = Vector3.one * (2.2f + Mathf.Sin(Time.time * 18f) * 0.12f + gauge.Fraction * 0.6f);

            bool locked = health.IsDead || (GameFlow.Instance != null && GameFlow.Instance.InputLocked);
            if (locked)
            {
                StopCharging();
                kiHeld = false;
                return;
            }

            UpdateCharging();
            UpdateBeamHold();
            if (controller.IsDashing || current == Move.Ultimate) return;   // Nothing cancels the ultimate.

            // L, K, I and ; can cancel a J rush (that's how combos flow); nothing cancels L or the ultimate.
            if (InputHelper.UltimatePressed) TryUltimate();
            else if (InputHelper.AuraPressed) TryAura();
            else if (InputHelper.HeavyPressed) { StopCharging(); TryHeavy(); }
            else if (InputHelper.KiPressed) { StopCharging(); TryKi(); }
            else if (InputHelper.AttackPressed) { StopCharging(); TryRush(); }
        }

        /// <summary>A fresh air combo (bouncy mushrooms, energy rings).</summary>
        public void ResetAirCombo()
        {
            airRushes = 0;
            chainStep = 0;
        }

        /// <summary>
        /// Acts as if the move's key was pressed (used by the automated test, -bbtest). By default it skips
        /// the skill's cooldown first, so tests of what a move DOES aren't slowed down by when it's ready.
        /// </summary>
        public void DevPerform(Skill skill, bool ignoreCooldown = true)
        {
            if (ignoreCooldown)
            {
                if (skill == Skill.KiBlast) nextShot = 0f;
                if (skill == Skill.Heavy) nextHeavy = 0f;
                if (skill == Skill.Ultimate) nextUltimate = 0f;
            }
            switch (skill)
            {
                case Skill.Rush: TryRush(); break;
                case Skill.KiBlast: TryKi(); kiHeld = false; break;
                case Skill.Heavy: TryHeavy(); break;
                case Skill.Burst: TryAura(); break;
                case Skill.Charge: TryAura(); break;
                case Skill.Ultimate: TryUltimate(); break;
            }
        }

        /// <summary>Fires a Bloom Beam right away if there's enough energy (automated test).</summary>
        public bool DevBeam() => TryBeam();

        private bool CanStart => current == Move.None || current == Move.Rush;

        private void StartMove(Move move, IEnumerator routine)
        {
            Interrupt();
            current = move;
            running = StartCoroutine(routine);
        }

        /// <summary>Stops whatever attack is running (a cancel, or getting hit).</summary>
        private void Interrupt()
        {
            if (current == Move.Ultimate) EndUltimate();
            if (running != null) StopCoroutine(running);
            running = null;
            current = Move.None;
            sideHitbox.Deactivate();
            downHitbox.Deactivate();
            heavyHitbox.Deactivate();
            if (sideSlash != null) sideSlash.SetActive(false);
            if (downSlash != null) downSlash.SetActive(false);
            if (heavySlash != null) heavySlash.SetActive(false);
        }

        private bool Unlocked(Skill skill)
        {
            if (PlayerSkills.Has(skill)) return true;
            Toast(PlayerSkills.NoMovesYet ? "You don't know how to fight yet!"
                                          : $"{PlayerSkills.Name(skill)} ({PlayerSkills.Key(skill)}) is still locked");
            return false;
        }

        private void Toast(string message)
        {
            if (Time.unscaledTime - lockedToastAt < 1.5f) return;
            lockedToastAt = Time.unscaledTime;
            Hud.Toast(message, new Color(1f, 1f, 1f, 0.75f));
        }

        // =====================================================================
        // J: Rush combo (+ Down + J pogo)
        // =====================================================================

        private void TryRush()
        {
            if (!CanStart || Time.time < nextRush || !Unlocked(Skill.Rush)) return;

            bool down = !controller.Grounded && InputHelper.Move.y < -0.5f;
            if (down)
            {
                chainStep = 0;
                nextRush = Time.time + rushCooldown * 2f;
                StartMove(Move.Rush, Swing(true, false));
                return;
            }
            if (!controller.Grounded)
            {
                if (airRushes >= rushHits) return;   // Land (or chase) to rush again.
                airRushes++;
            }

            chainStep = Time.time <= chainExpires && chainStep < rushHits ? chainStep + 1 : 1;
            bool finisher = chainStep == rushHits;
            nextRush = Time.time + (finisher ? finisherCooldown : rushCooldown);
            StartMove(Move.Rush, Swing(false, finisher));
        }

        private IEnumerator Swing(bool down, bool finisher)
        {
            Hitbox hitbox = down ? downHitbox : sideHitbox;
            GameObject slash = down ? downSlash : sideSlash;
            swingingDown = down;
            finisherSwing = finisher;

            if (!down)
            {
                hitbox.Knockback = finisher ? finisherKnockback : rushKnockback;
                hitbox.transform.localPosition = new Vector3(controller.Facing * sideReach, 0.85f, 0f);
                if (slash != null)
                {
                    // Alternate the swoosh angle so a rush reads as separate punches; the finisher is bigger.
                    float tilt = chainStep % 2 == 0 ? 14f : -12f;
                    slash.transform.localRotation = Quaternion.Euler(0f, 0f, tilt * controller.Facing);
                    slash.transform.localScale = finisher ? new Vector3(2.1f, 0.65f, 0.1f) : new Vector3(1.6f, 0.45f, 0.1f);
                }
                if (controller.Grounded) controller.Recoil(controller.Facing * (finisher ? 4f : 2.5f));   // A small step into each hit.
            }

            hitbox.Activate();
            if (slash != null) slash.SetActive(true);
            Sfx.Play(SfxType.Swing, finisher ? 0.35f : 0.22f);

            yield return new WaitForSeconds(down ? activeTime : rushActive);

            hitbox.Deactivate();
            if (slash != null) slash.SetActive(false);
            if (!down) chainExpires = Time.time + chainWindow;
            current = Move.None;
            running = null;
        }

        private void OnRushHit(bool down)
        {
            gauge.Add(finisherSwing ? gainRush * 1.5f : gainRush);
            Sfx.Play(SfxType.Hit, 0.45f);
            TimeControl.HitStop(finisherSwing ? TimeControl.StopMedium : TimeControl.StopLight);
            ArenaCamera.Shake(finisherSwing ? 0.18f : 0.08f, 0.1f);
            if (down) controller.Bounce(pogoBounce);
            else if (!controller.Grounded) controller.Hang(airHang);   // Air combo: stay up there.
            else controller.Recoil(-controller.Facing * (finisherSwing ? hitRecoil : hitRecoil * 0.4f));
        }

        private void OnRushProjectile(Projectile projectile, bool down)
        {
            if (projectile.TryReflect(Team.Player))
            {
                gauge.Add(gainReflect);
                TimeControl.HitStop(TimeControl.StopHeavy);
                ArenaCamera.Shake(0.2f, 0.12f);
            }
            else projectile.Pop();
            if (down && swingingDown) controller.Bounce(pogoBounce);
        }

        // =====================================================================
        // K: Seed Shot (tap) / Bloom Beam (hold, or Down + K)
        // =====================================================================

        private void TryKi()
        {
            if (!CanStart || !Unlocked(Skill.KiBlast)) return;
            if (Time.time < nextShot) return;   // K is a skill: wait for the cooldown (the HUD shows it).
            if (InputHelper.Move.y < -0.5f && gauge.Value >= beamCost)
            {
                Interrupt();
                TryBeam();
                return;
            }
            Interrupt();
            nextShot = Time.time + kiSkillCooldown;
            FireShot(false);
            kiHeld = true;   // Keep holding for a beam.
            beamCharged = false;
            kiPressedAt = Time.time;
        }

        private void UpdateBeamHold()
        {
            if (!kiHeld) return;
            if (!InputHelper.KiHeld)
            {
                kiHeld = false;
                if (beamCharged) TryBeam();
                aura.gameObject.SetActive(charging);
                return;
            }
            if (!beamCharged && Time.time - kiPressedAt >= beamHoldTime)
            {
                if (gauge.Value >= beamCost)
                {
                    beamCharged = true;   // Glows while ready; fires on release.
                    aura.gameObject.SetActive(true);
                    Sfx.Play(SfxType.Chime, 0.3f);
                }
                else
                {
                    kiHeld = false;
                    Toast(PlayerSkills.CanCharge
                        ? $"Not enough Bloom Energy for a beam ({beamCost:0} needed): hold I to charge, or land hits"
                        : $"Not enough Bloom Energy for a beam ({beamCost:0} needed): land hits with J to fill it");
                }
            }
        }

        private bool TryBeam()
        {
            if (gauge.Value < beamCost) return false;
            gauge.Add(-beamCost);
            nextShot = Time.time + kiSkillCooldown;   // A beam restarts K's cooldown.
            FireShot(true);
            if (!charging) aura.gameObject.SetActive(false);
            return true;
        }

        private void FireShot(bool beam)
        {
            var go = new GameObject(beam ? "Bloom Beam" : "Seed Shot");
            go.layer = gameObject.layer;
            go.transform.position = (Vector2)transform.position + new Vector2(controller.Facing * 0.8f, 0.85f);
            float radius = beam ? 0.55f : 0.2f;
            var circle = go.AddComponent<CircleCollider2D>();
            circle.radius = radius;
            circle.isTrigger = true;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;

            var hitbox = go.AddComponent<Hitbox>();
            hitbox.Team = Team.Player;
            hitbox.Damage = beam ? beamDamage : 1;
            hitbox.Knockback = beam ? 10f : 3f;
            var shot = go.AddComponent<Projectile>();
            shot.Configure(0f, false, radius, beam ? 0.9f : 1.2f, beam);

            var look = MakeSphere("Visual", go.transform, beam ? beamMaterial : seedMaterial);
            look.transform.localScale = beam ? new Vector3(2.6f, 1.1f, 0.8f) : new Vector3(0.5f, 0.36f, 0.36f);

            hitbox.HitHurtbox += _ =>
            {
                Sfx.Play(SfxType.Hit, beam ? 0.5f : 0.3f);
                TimeControl.HitStop(beam ? TimeControl.StopMedium : TimeControl.StopLight * 0.6f);
                if (beam) ArenaCamera.Shake(0.2f, 0.15f);
            };
            hitbox.HitProjectile += enemyShot =>
            {
                // Clash! The shots cancel out (a beam keeps going).
                enemyShot.Pop();
                if (beam) { TimeControl.HitStop(TimeControl.StopHeavy); ArenaCamera.Shake(0.25f, 0.15f); Sfx.Play(SfxType.Clank, 0.5f); }
                else shot.Pop();
            };

            shot.Launch(new Vector2(controller.Facing * (beam ? beamSpeed : shotSpeed), 0f), Team.Player, transform);
            Sfx.Play(beam ? SfxType.Wave : SfxType.Spit, beam ? 0.55f : 0.3f);
            if (beam)
            {
                controller.Recoil(-controller.Facing * 5f);   // Kickback.
                ArenaCamera.Shake(0.15f, 0.12f);
            }
        }

        // =====================================================================
        // L: Vanish Strike
        // =====================================================================

        private void TryHeavy()
        {
            if (!CanStart || Time.time < nextHeavy || !Unlocked(Skill.Heavy)) return;
            nextHeavy = Time.time + heavySkillCooldown;
            chainStep = 0;
            StartMove(Move.Heavy, Heavy());
        }

        private IEnumerator Heavy()
        {
            yield return new WaitForSeconds(heavyWindup);   // A short wind-up so it reads as heavy.

            heavyHitbox.transform.localPosition = new Vector3(controller.Facing * heavyReach, 0.75f, 0f);
            if (heavySlash != null)
            {
                heavySlash.transform.localRotation = Quaternion.Euler(0f, 0f, controller.Facing > 0 ? -30f : 30f);
                heavySlash.SetActive(true);
            }
            heavyHitbox.Activate();
            if (controller.Grounded) controller.Recoil(controller.Facing * 6f);   // Lunge into it.
            Sfx.Play(SfxType.Swing, 0.5f);

            yield return new WaitForSeconds(heavyActive);

            heavyHitbox.Deactivate();
            if (heavySlash != null) heavySlash.SetActive(false);
            current = Move.None;
            running = null;
        }

        private void OnHeavyHit(Hurtbox hurtbox)
        {
            gauge.Add(gainHeavy);
            Sfx.Play(SfxType.Break, 0.5f);
            TimeControl.HitStop(TimeControl.StopHeavy);
            ArenaCamera.Shake(0.3f, 0.18f);
            if (hurtbox.Health == null) return;
            hurtbox.Health.GetComponent<IStunnable>()?.Stun(heavyStun);
            if (controller.CanDash) controller.SetChaseTarget(hurtbox.Health.transform);   // Shift now = chase!
            if (!controller.Grounded) controller.Hang(airHang);
        }

        // =====================================================================
        // I: Charge Aura (hold) / Star-Bloom Burst (tap when full)
        // =====================================================================

        private void TryAura()
        {
            if (gauge.Full && PlayerSkills.Has(Skill.Burst))
            {
                if (CanStart) Burst();
                return;
            }
            if (!PlayerSkills.CanCharge) { Unlocked(Skill.Charge); return; }   // (Shows the "locked" toast.)
            if (gauge.Full) { Toast("Bloom Energy is full! Spend it on a Bloom Beam (hold K)"); return; }
            Interrupt();
            charging = true;
            toldFull = false;
            controller.Rooted = true;
            aura.gameObject.SetActive(true);
            Sfx.Play(SfxType.Rumble, 0.35f);
        }

        private void UpdateCharging()
        {
            if (!charging) return;
            if (!InputHelper.AuraHeld && !devCharging) { StopCharging(); return; }
            gauge.Add(ChargeRate * Time.deltaTime);
            if (gauge.Full)
            {
                if (!toldFull)
                {
                    toldFull = true;
                    Hud.Toast(PlayerSkills.Has(Skill.Burst) ? $"Bloom Gauge full! Tap {PlayerSkills.Key(Skill.Burst)} to burst!" : "Bloom Energy full!", Hud.Gold);
                    Sfx.Play(SfxType.Chime, 0.5f);
                }
                StopCharging();
            }
        }

        /// <summary>Bloom per second while holding I (40% more with the Twin-Petal Charge upgrade).</summary>
        public float ChargeRate => chargePerSecond * (PlayerUpgrades.HasTwinPetalCharge ? PlayerUpgrades.TwinPetalChargeBonus : 1f);

        private bool devCharging;

        /// <summary>Charges as if I were held for 'seconds' (automated test).</summary>
        public IEnumerator DevCharge(float seconds)
        {
            devCharging = true;
            TryAura();
            yield return new WaitForSeconds(seconds);
            devCharging = false;
            StopCharging();
        }

        private void StopCharging()
        {
            if (!charging) return;
            charging = false;
            controller.Rooted = false;
            if (!beamCharged) aura.gameObject.SetActive(false);
        }

        private readonly List<Collider2D> burstHits = new List<Collider2D>();
        private readonly HashSet<Health> burstDone = new HashSet<Health>();

        private void Burst()
        {
            Interrupt();
            chainStep = 0;
            gauge.SpendAll();
            Vector2 center = (Vector2)transform.position + Vector2.up * 0.8f;
            AreaHit(center, burstRadius, burstDamage, burstStun, false);

            if (health.Current < health.Max)
            {
                health.Heal(1);
                Hud.Toast("+1 heart!", Hud.Mint);
            }

            BloomBurstFx.Spawn(center, burstRadius, petalMaterial, flashMaterial);
            Sfx.Play(SfxType.Chime, 0.6f);
            Sfx.Play(SfxType.Wave, 0.4f);
            TimeControl.HitStop(TimeControl.StopHeavy);
            ArenaCamera.Shake(0.5f, 0.3f);
        }

        /// <summary>
        /// Hits every enemy hurtbox in a circle once (damage, knockback away from the center, stun) and pops enemy
        /// shots. Armor blocks it unless ignoreArmor (the ultimate), which also cracks breakable armor off.
        /// </summary>
        private void AreaHit(Vector2 center, float radius, int damage, float stun, bool ignoreArmor)
        {
            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = true;
            burstHits.Clear();
            burstDone.Clear();
            Physics2D.SyncTransforms();
            Physics2D.OverlapCircle(center, radius, filter, burstHits);

            foreach (Collider2D col in burstHits)
            {
                if (col == null) continue;
                var hurtbox = col.GetComponent<Hurtbox>();
                if (hurtbox != null && hurtbox.Health != null && hurtbox.Team != Team.Player)
                {
                    if (!burstDone.Add(hurtbox.Health)) continue;
                    if (hurtbox.Armored)
                    {
                        if (!ignoreArmor) { hurtbox.NotifyBlocked(); continue; }
                        if (hurtbox.BreakableByHeavy) hurtbox.BreakArmor();
                    }
                    Vector2 away = (Vector2)col.bounds.center - center;
                    hurtbox.Health.TakeDamage(new DamageInfo
                    {
                        Amount = damage,
                        Direction = new Vector2(Mathf.Sign(away.x == 0f ? 1f : away.x), 0.7f).normalized,
                        Knockback = 10f,
                        Source = Team.Player,
                        Instigator = gameObject,
                        Heavy = true,
                    });
                    hurtbox.Health.GetComponent<IStunnable>()?.Stun(stun);
                    continue;
                }
                var projectile = col.GetComponentInParent<Projectile>();
                if (projectile != null && projectile.Team != Team.Player) projectile.Pop();
            }
        }

        // =====================================================================
        // ; : Bloom Supernova (ultimate skill)
        // =====================================================================

        private void TryUltimate()
        {
            if (!Unlocked(Skill.Ultimate)) return;
            if (Time.time < nextUltimate)
            {
                Toast($"Bloom Supernova is recharging ({Mathf.CeilToInt(nextUltimate - Time.time)}s)");
                return;
            }
            if (!CanStart) return;
            StopCharging();
            kiHeld = false;
            chainStep = 0;
            nextUltimate = Time.time + ultimateCooldown;
            StartMove(Move.Ultimate, Ultimate());
        }

        private IEnumerator Ultimate()
        {
            // Wind-up: rooted and untouchable while the bloom gathers.
            ultWasInvincible = health.Invincible;
            health.Invincible = true;
            controller.Rooted = true;
            aura.gameObject.SetActive(true);
            Hud.Toast("BLOOM SUPERNOVA!", Hud.Gold);
            Sfx.Play(SfxType.Rumble, 0.6f);
            Sfx.Play(SfxType.Roar, 0.4f, 1.4f);
            for (float t = 0f; t < ultimateWindup; t += Time.deltaTime)
            {
                aura.localScale = Vector3.one * Mathf.Lerp(2.2f, 5f, t / ultimateWindup);
                ArenaCamera.Shake(0.06f + 0.2f * t / ultimateWindup, 0.05f);
                yield return null;
            }

            Vector2 center = (Vector2)transform.position + Vector2.up * 0.8f;
            AreaHit(center, ultimateRadius, ultimateDamage, ultimateStun, true);
            BloomBurstFx.Spawn(center, ultimateRadius * 0.6f, petalMaterial, flashMaterial);
            BloomBurstFx.Spawn(center, ultimateRadius, flashMaterial, petalMaterial);
            Sfx.Play(SfxType.Wave, 0.7f, 0.8f);
            Sfx.Play(SfxType.Chime, 0.6f, 0.7f);
            TimeControl.HitStop(TimeControl.StopHeavy * 1.6f);
            ArenaCamera.Shake(0.9f, 0.45f);

            yield return new WaitForSeconds(0.35f);   // A breath after the blast, still safe.
            EndUltimate();
            current = Move.None;
            running = null;
        }

        private void EndUltimate()
        {
            health.Invincible = ultWasInvincible;
            controller.Rooted = false;
            if (!charging && !beamCharged) aura.gameObject.SetActive(false);
        }

        // =====================================================================
        // Shared
        // =====================================================================

        /// <summary>The attack bounced off armor: a clank and a push back (a down-strike still bounces).</summary>
        private void OnBlocked(bool isRush, bool down)
        {
            Sfx.Play(SfxType.Clank, 0.5f);
            TimeControl.HitStop(TimeControl.StopLight);
            if (isRush && down) controller.Bounce(pogoBounce);
            else controller.Recoil(-controller.Facing * hitRecoil * 1.5f);
        }

        private Hitbox MakeHitbox(string name, Vector2 size, int damage, float knockback, bool heavy, Vector3 slashScale, out GameObject slash)
        {
            var go = new GameObject(name);
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.isTrigger = true;
            var hitbox = go.AddComponent<Hitbox>();
            hitbox.Team = Team.Player;
            hitbox.Damage = damage;
            hitbox.Knockback = knockback;
            hitbox.Heavy = heavy;

            slash = null;
            if (sideSlash != null)
            {
                slash = Instantiate(sideSlash, go.transform);
                slash.name = "Slash";
                slash.transform.localPosition = new Vector3(0f, 0f, -0.3f);
                slash.transform.localScale = slashScale;
                slash.SetActive(false);
                var r = slash.GetComponent<Renderer>();
                if (r != null && heavy) r.sharedMaterial = Tinted(r.sharedMaterial, new Color(2.4f, 1.4f, 0.4f));   // Amber for L.
            }
            return hitbox;
        }

        private void MakeMaterials()
        {
            Renderer r = sideSlash != null ? sideSlash.GetComponent<Renderer>() : null;
            Material baseMat = r != null ? r.sharedMaterial : null;
            petalMaterial = Tinted(baseMat, new Color(2.8f, 1.3f, 2.0f));   // Pink petals.
            flashMaterial = Tinted(baseMat, new Color(3f, 2.8f, 2.2f));     // Warm white.
            seedMaterial = Tinted(baseMat, new Color(1.2f, 3f, 1f));        // Bright green seed.
            beamMaterial = Tinted(baseMat, new Color(1.4f, 2.6f, 3f));      // Cyan-white beam / afterimages.
            auraMaterial = Tinted(baseMat, new Color(1.6f, 1.3f, 0.35f));   // Golden aura.
        }

        private static GameObject MakeSphere(string name, Transform parent, Material mat)
        {
            GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = name;
            Destroy(s.GetComponent<Collider>());
            s.transform.SetParent(parent, false);
            var r = s.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mat != null) r.sharedMaterial = mat;
            return s;
        }

        private static Material Tinted(Material source, Color hdr)
        {
            if (source == null) return null;
            var m = new Material(source);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", hdr);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", hdr);
            return m;
        }
    }
}
