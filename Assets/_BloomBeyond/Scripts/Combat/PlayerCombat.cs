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
    public partial class PlayerCombat : MonoBehaviour, ISkillCooldowns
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
        [SerializeField] private float shotSpeed = 17f;   // (Old ball speed; the tap beam uses BeamShotSpeed.)
        private const float BeamShotSpeed = 42f;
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

        [Header("Look")]
        [Tooltip("The energy color of the aura, slashes, sparks and ki: Gold (Super Saiyan) or Cyan (electric).")]
        [SerializeField] private EnergyColor energyColor = EnergyColor.Gold;

        [Header("Input buffer")]
        [Tooltip("A press made while busy (mid-swing, hit-stop, dash, short cooldown) is kept this long and fires as soon as it can. " +
                 "Game time, so a hit-stop freeze doesn't eat into it.")]
        [SerializeField] private float bufferWindow = 0.16f;

        private enum Move { None, Rush, Heavy, Ultimate, Combo }

        // Buffered presses, in priority order (the earlier one wins when several are waiting).
        // The combo versions (PlayerCombat.Combos.cs) are recorded instead of the plain press when their keys are held.
        private enum Act { Ultimate, Aura, Meteor, Phantom, Barrage, Comet, Rising, Heavy, Ki, Rush, Count }
        private readonly float[] pressedAt = { -1f, -1f, -1f, -1f, -1f, -1f, -1f, -1f, -1f, -1f };

        private PlayerController2D controller;
        private Health health;
        private BloomGauge gauge;
        private Hitbox heavyHitbox;
        private GameObject heavySlash;
        private Transform aura;
        private DbzAura auraFx;
        private readonly HashSet<Health> defeated = new HashSet<Health>();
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
                default: return PlayerSkills.IsCombo(skill) ? ComboCooldownLeft(skill) : 0f;
            }
        }

        public float CooldownLength(Skill skill)
        {
            switch (skill)
            {
                case Skill.KiBlast: return KiCooldown;
                case Skill.Heavy: return HeavyCooldown;
                case Skill.Ultimate: return ultimateCooldown;
                default: return PlayerSkills.IsCombo(skill) ? ComboCooldownLength(skill) : 0f;
            }
        }

        private static float SproutScale => Shop.Has(Shop.QuickSprout) ? Shop.QuickSproutCooldown : 1f;
        private float KiCooldown => kiSkillCooldown * SproutScale;
        private float HeavyCooldown => heavySkillCooldown * SproutScale;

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
            sideHitbox.HitHurtbox += h => OnRushHit(h, false);
            downHitbox.HitHurtbox += h => OnRushHit(h, true);
            sideHitbox.HitProjectile += p => OnRushProjectile(p, false);
            downHitbox.HitProjectile += p => OnRushProjectile(p, true);
            sideHitbox.HitBlocked += h => OnBlocked(true, false, h, sideHitbox);
            downHitbox.HitBlocked += h => OnBlocked(true, true, h, downHitbox);
            if (sideSlash != null) sideSlash.SetActive(false);
            if (downSlash != null) downSlash.SetActive(false);

            MakeMaterials();
            _ = ImpactFx.GlowMaterial;   // Build the hit-spark materials now, not on the first hit.
            if (GetComponent<ShopPerks>() == null) gameObject.AddComponent<ShopPerks>();   // Bloom Station upgrades and supplies.

            // The L hitbox is made in code, so the existing arena scenes work without a rebuild.
            heavyHitbox = MakeHitbox("Heavy Hitbox (L)", heavySize, heavyDamage, heavyKnockback, true, new Vector3(2.1f, 1.1f, 0.1f), out heavySlash);
            heavyHitbox.HitHurtbox += OnHeavyHit;
            heavyHitbox.HitBlocked += h => OnBlocked(false, false, h, heavyHitbox);
            heavyHitbox.HitProjectile += p => p.Pop();
            heavyHitbox.BrokeArmor += OnHeavyBrokeArmor;   // Ember Knuckles: a shockwave when L cracks armor or a shield.

            // DBZ flame aura (replaces the old flat yellow disc). Lives at the feet; flames layer behind and in front.
            ImpactFx.SetEnergy(energyColor);
            var auraGo = new GameObject("DBZ Aura");
            auraGo.transform.SetParent(transform, false);
            auraGo.SetActive(false);   // Built inactive; switched on while charging / beam ready / ultimate.
            auraFx = auraGo.AddComponent<DbzAura>();
            aura = auraGo.transform;

            controller.GhostMaterial = beamMaterial;
            controller.Chased += () => { airRushes = 0; chainStep = 0; chasedAt = Time.time; };   // A chase starts a fresh air combo.
            controller.Jumped += () => jumpedAt = Time.time;
            health.Damaged += _ => { Interrupt(); chainStep = 0; StopCharging(); kiHeld = false; };
        }

        private void Update()
        {
            if (controller.Grounded) airRushes = 0;
            if (aura.gameObject.activeSelf && current != Move.Ultimate)
                auraFx.Power = charging ? 0.8f + gauge.Fraction * 0.7f : 0.7f;   // Swells as the gauge fills.

            bool locked = health.IsDead || (GameFlow.Instance != null && GameFlow.Instance.InputLocked);
            if (locked)
            {
                StopCharging();
                kiHeld = false;
                ClearBuffer();
                return;
            }

            RecordPresses();   // Always, even mid-dash or mid-move: that's what makes the buffer work.
            UpdateCharging();
            UpdateBeamHold();
            if (current == Move.Ultimate) return;   // Nothing cancels the ultimate (presses stay buffered).

            // L, K, I and ; can cancel a J rush (that's how combos flow); nothing cancels L or the ultimate.
            for (int i = 0; i < (int)Act.Count; i++)
            {
                if (pressedAt[i] < 0f) continue;
                if (Time.time - pressedAt[i] > bufferWindow) { pressedAt[i] = -1f; continue; }   // Too old: dropped.
                float at = pressedAt[i];
                if (controller.IsDashing && !IsComboAct((Act)i)) continue;   // Mid-dash only a combo can cut in (it cancels the dash).
                if (!Perform((Act)i)) continue;   // Not yet (busy / almost off cooldown): keep it buffered.
                pressedAt[i] = -1f;
                // Anything pressed BEFORE the move that just started is stale now; later presses chain after it.
                for (int j = 0; j < (int)Act.Count; j++) if (pressedAt[j] >= 0f && pressedAt[j] <= at) pressedAt[j] = -1f;
                break;
            }
        }

        private void RecordPresses()
        {
            float now = Time.time;
            if (InputHelper.UltimatePressed) pressedAt[(int)Act.Ultimate] = now;
            if (InputHelper.AuraPressed) pressedAt[(int)Act.Aura] = now;
            if (InputHelper.DashPressed) shiftAt = now;
            // Combo keys held: record the combo instead of the plain move (only once it's been learned).
            if (InputHelper.HeavyPressed) pressedAt[(int)ComboOr(Act.Heavy)] = now;
            if (InputHelper.KiPressed) pressedAt[(int)ComboOr(Act.Ki)] = now;
            if (InputHelper.AttackPressed) pressedAt[(int)ComboOr(Act.Rush)] = now;
        }

        private void ClearBuffer()
        {
            for (int i = 0; i < pressedAt.Length; i++) pressedAt[i] = -1f;
        }

        /// <summary>True when the press is used up (the move started, or it can't happen soon); false = try again next frame.</summary>
        private bool Perform(Act act)
        {
            switch (act)
            {
                case Act.Ultimate: return TryUltimate();
                case Act.Aura: return TryAura();
                case Act.Heavy:
                    if (!CanStart) return false;
                    StopCharging();
                    return TryHeavy();
                case Act.Ki:
                    if (!CanStart) return false;
                    StopCharging();
                    return TryKi();
                case Act.Meteor: case Act.Phantom: case Act.Barrage: case Act.Comet: case Act.Rising:
                    if (!CanStart) return false;
                    StopCharging();
                    return TryCombo(act);
                default:
                    if (!CanStart) return false;
                    StopCharging();
                    return TryRush();
            }
        }

        /// <summary>A skill on cooldown: keep the press only if it's ready within the buffer window.</summary>
        private bool CooldownTooLong(float readyAt) => readyAt - Time.time > bufferWindow;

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
            if (current == Move.Combo) EndCombo();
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

        private bool TryRush()
        {
            if (!CanStart || Time.time < nextRush) return false;   // Mid-swing: buffered, fires the moment it can.
            if (!Unlocked(Skill.Rush)) return true;

            bool down = !controller.Grounded && InputHelper.Move.y < -0.5f;
            if (down)
            {
                chainStep = 0;
                nextRush = Time.time + rushCooldown * 2f;
                StartMove(Move.Rush, Swing(true, false));
                return true;
            }
            if (!controller.Grounded)
            {
                if (airRushes >= rushHits) return true;   // Land (or chase) to rush again.
                airRushes++;
            }

            // A buffered press counts as on time for the chain (it was pressed inside the window).
            chainStep = Time.time <= chainExpires + bufferWindow && chainStep < rushHits ? chainStep + 1 : 1;
            bool finisher = chainStep == rushHits;
            nextRush = Time.time + (finisher ? finisherCooldown : rushCooldown);
            StartMove(Move.Rush, Swing(false, finisher));
            return true;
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
            // Anime slash crescents instead of the old glowing pill: alternate high-to-low and low-to-high so a
            // rush reads as separate strikes; the finisher is a big wide sweep.
            if (down)
            {
                SlashArc.Swing(transform, new Vector2(0f, 0.55f), 0.95f, Mirror(205f), Mirror(335f), 0.3f);
                controller.Pose(new Vector2(0.82f, 1.22f), 0f, 0f);   // Stretch down into the pogo.
                controller.Rig?.DownStrike();
            }
            else if (finisher)
            {
                SlashArc.Swing(transform, new Vector2(controller.Facing * 0.4f, 0.95f), 1.2f, Mirror(95f), Mirror(-85f), 0.42f);
                controller.Pose(new Vector2(1.38f, 0.78f), 0.45f, 20f);   // Big lunge, low and long.
                controller.Rig?.Kick();   // The finisher is a flying kick.
            }
            else
            {
                bool high = chainStep % 2 == 1;
                SlashArc.Swing(transform, new Vector2(controller.Facing * 0.45f, 0.9f), 0.85f,
                               Mirror(high ? 70f : -60f), Mirror(high ? -65f : 72f), 0.28f);
                controller.Pose(new Vector2(1.22f, 0.86f), 0.28f, high ? 12f : 8f);
                controller.Rig?.Punch(chainStep);   // Alternating jabs.
            }
            if (finisher) Sfx.Play(SfxType.Whoosh, 0.45f);   // The finisher kick: a heavier swish.
            else Sfx.Play(SfxType.Swing, 0.3f);

            yield return new WaitForSeconds(down ? activeTime : rushActive);

            hitbox.Deactivate();
            if (slash != null) slash.SetActive(false);
            if (!down) chainExpires = Time.time + chainWindow;
            current = Move.None;
            running = null;
        }

        private void OnRushHit(Hurtbox target, bool down)
        {
            gauge.Add(finisherSwing ? gainRush * 1.5f : gainRush);
            Sfx.Play(SfxType.Hit, finisherSwing ? 0.55f : 0.45f, finisherSwing ? 0.85f : Random.Range(0.95f, 1.1f));
            Vector2 dir = down ? Vector2.down : new Vector2(controller.Facing, finisherSwing ? 0.2f : 0f);
            Vector2 at = ContactPoint(target, down ? downHitbox : sideHitbox);
            HitFeedback.Play(at, dir, finisherSwing ? ImpactTier.Medium : ImpactTier.Light);
            // A sharp diagonal cut across the target, alternating / and \ through the rush.
            float cut = down ? 90f : (chainStep % 2 == 1 ? -38f : 38f) * controller.Facing;
            SlashArc.Cut(at, cut, finisherSwing ? 2.2f : 1.4f, finisherSwing ? 0.3f : 0.2f);
            CheckDefeat(target);
            if (down) controller.Bounce(pogoBounce);
            else if (!controller.Grounded) controller.Hang(airHang);   // Air combo: stay up there.
            else controller.Recoil(-controller.Facing * (finisherSwing ? hitRecoil : hitRecoil * 0.4f));
        }

        private void OnRushProjectile(Projectile projectile, bool down)
        {
            if (projectile.TryReflect(Team.Player))
            {
                gauge.Add(gainReflect);
                HitFeedback.Play(projectile.transform.position, new Vector2(controller.Facing, 0f), ImpactTier.Medium);
            }
            else
            {
                ImpactFx.Spawn(projectile.transform.position, new Vector2(controller.Facing, 0f), ImpactTier.Clank);
                projectile.Pop();
            }
            if (down && swingingDown) controller.Bounce(pogoBounce);
        }

        // =====================================================================
        // K: Seed Shot (tap) / Bloom Beam (hold, or Down + K)
        // =====================================================================

        private bool TryKi()
        {
            if (!CanStart) return false;
            if (!Unlocked(Skill.KiBlast)) return true;
            if (Time.time < nextShot) return CooldownTooLong(nextShot);   // K is a skill: wait for the cooldown (the HUD shows it).
            if (InputHelper.Move.y < -0.5f && gauge.Value >= beamCost)
            {
                Interrupt();
                TryBeam();
                return true;
            }
            Interrupt();
            nextShot = Time.time + KiCooldown;
            FireShot(false);
            kiHeld = true;   // Keep holding for a beam.
            beamCharged = false;
            kiPressedAt = Time.time;
            return true;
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
            nextShot = Time.time + KiCooldown;   // A beam restarts K's cooldown.
            FireShot(true);
            if (!charging) aura.gameObject.SetActive(false);
            return true;
        }

        private void FireShot(bool beam)
        {
            var go = new GameObject(beam ? "Bloom Beam" : "Seed Shot");
            go.layer = gameObject.layer;
            go.transform.position = (Vector2)transform.position + new Vector2(controller.Facing * 0.8f, 0.85f);
            float radius = beam ? 0.55f : 0.18f;
            if (beam)
            {
                var circle = go.AddComponent<CircleCollider2D>();
                circle.radius = radius;
                circle.isTrigger = true;
            }
            else
            {
                // The tap shot is a fast thin beam: a long hitbox trailing behind the tip, so it can't skip past anything.
                var capsule = go.AddComponent<CapsuleCollider2D>();
                capsule.direction = CapsuleDirection2D.Horizontal;
                capsule.size = new Vector2(1.5f, 0.36f);
                capsule.offset = new Vector2(-controller.Facing * 0.6f, 0f);
                capsule.isTrigger = true;
            }
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;

            var hitbox = go.AddComponent<Hitbox>();
            hitbox.Team = Team.Player;
            int thorn = Shop.Has(Shop.ThornSeeds) ? 1 : 0;
            hitbox.Damage = (beam ? beamDamage : 1) + thorn + (PlayerUpgrades.HasFrostbiteSeeds ? 1 : 0);
            hitbox.Knockback = beam ? 10f : 3f;
            var shot = go.AddComponent<Projectile>();
            shot.Configure(0f, false, radius, beam ? 0.9f : 0.6f, beam);

            Vector2 shotDir = new Vector2(controller.Facing, 0f);
            // Tap: a thin white-hot beam streaking out. Bloom Beam (hold): the big ki orb with its rim and trail.
            bool styled = beam ? KiOrbFx.Attach(go, shot, shotDir, true) != null : KiBeamFx.Attach(go, shot, shotDir, 2.4f) != null;
            if (!styled)
            {
                var look = MakeSphere("Visual", go.transform, beam ? beamMaterial : seedMaterial);   // Fallback look.
                look.transform.localScale = beam ? new Vector3(2.6f, 1.1f, 0.8f) : new Vector3(0.5f, 0.36f, 0.36f);
            }
            // Thrust the palm forward, then the recoil shoves the body back.
            if (beam) controller.Pose(new Vector2(0.8f, 1.18f), -0.42f, -15f);
            else controller.Pose(new Vector2(0.88f, 1.1f), -0.22f, -9f);
            controller.Rig?.Ki(beam);   // Both palms thrust out.

            hitbox.HitHurtbox += target =>
            {
                CheckDefeat(target);
                Sfx.Play(SfxType.Hit, beam ? 0.5f : 0.3f);
                if (beam) HitFeedback.Play(ContactPoint(target, hitbox), shotDir, ImpactTier.Medium);
                else
                {
                    // Seed shots are spammy: sparks and a tiny stop, no camera kick.
                    ImpactFx.Spawn(ContactPoint(target, hitbox), shotDir, ImpactTier.Light);
                    TimeControl.HitStop(TimeControl.StopLight * 0.6f);
                }
            };
            hitbox.HitProjectile += enemyShot =>
            {
                // Clash! The shots cancel out (a beam keeps going).
                Vector2 at = enemyShot.transform.position;
                enemyShot.Pop();
                if (beam) { HitFeedback.Play(at, shotDir, ImpactTier.Heavy); Sfx.Play(SfxType.Clank, 0.5f); }
                else { ImpactFx.Spawn(at, shotDir, ImpactTier.Clank); shot.Pop(); }
            };

            shot.Launch(new Vector2(controller.Facing * (beam ? beamSpeed : Mathf.Max(shotSpeed, BeamShotSpeed)), 0f), Team.Player, transform);
            Sfx.Play(beam ? SfxType.Beam : SfxType.KiBlast, beam ? 0.55f : 0.35f);
            if (beam)
            {
                controller.Recoil(-controller.Facing * 5f);   // Kickback.
                ArenaCamera.Shake(0.15f, 0.12f, Vector2.right);
                ArenaCamera.Kick(new Vector2(-controller.Facing, 0f), 0.12f);   // Recoil: the view jolts back, opposite the beam.
                ImpactFx.Spawn(go.transform.position, new Vector2(controller.Facing, 0f), ImpactTier.Light);   // Muzzle flash.
            }
        }

        // =====================================================================
        // L: Vanish Strike
        // =====================================================================

        private bool TryHeavy()
        {
            if (!CanStart) return false;
            if (!Unlocked(Skill.Heavy)) return true;
            if (Time.time < nextHeavy) return CooldownTooLong(nextHeavy);
            nextHeavy = Time.time + HeavyCooldown;
            heavyHitbox.Damage = heavyDamage + (PlayerUpgrades.HasEmberKnuckles ? EmberKnucklesBonus : 0);   // (Can be earned mid-scene.)
            chainStep = 0;
            StartMove(Move.Heavy, Heavy());
            return true;
        }

        private IEnumerator Heavy()
        {
            // Crouch: coil down and lean back for the wind-up...
            controller.Pose(new Vector2(1.3f, 0.68f), -0.15f, -8f);
            controller.Rig?.HeavyCrouch();   // DBZ crouch: fist cocked back.
            yield return new WaitForSeconds(heavyWindup);   // A short wind-up so it reads as heavy.

            heavyHitbox.transform.localPosition = new Vector3(controller.Facing * heavyReach, 0.75f, 0f);
            heavyHitbox.Activate();
            // ...then VANISH forward: a long thin stretch, a hard lean, ghosts left behind, a huge crescent.
            controller.Ghosts(3, 0.03f);
            controller.Pose(new Vector2(1.6f, 0.66f), 0.75f, 26f);
            controller.Rig?.HeavyStrike();
            SlashArc.Swing(transform, new Vector2(controller.Facing * 0.7f, 0.85f), 1.45f, Mirror(120f), Mirror(-70f), 0.55f);
            if (controller.Grounded) controller.Recoil(controller.Facing * 6f);   // Lunge into it.
            Sfx.Play(SfxType.Swing, 0.5f);

            yield return new WaitForSeconds(heavyActive);

            heavyHitbox.Deactivate();
            if (heavySlash != null) heavySlash.SetActive(false);
            current = Move.None;
            running = null;
        }

        /// <summary>Ember Knuckles: L deals this much more.</summary>
        public const int EmberKnucklesBonus = 1;
        /// <summary>Ember Knuckles: the shockwave when L cracks armor or a shield (radius, damage).</summary>
        public const float EmberShockRadius = 3.4f;
        public const int EmberShockDamage = 1;
        public int EmberShockwaves { get; private set; }

        private void OnHeavyBrokeArmor(Hurtbox broken)
        {
            if (!PlayerUpgrades.HasEmberKnuckles) return;
            EmberShockwaves++;
            Vector2 center = broken != null ? (Vector2)broken.transform.position + Vector2.up * 0.8f : (Vector2)transform.position;
            AreaHit(center, EmberShockRadius, EmberShockDamage, 0.5f, false);
            ImpactFx.Spawn(center, Vector2.zero, ImpactTier.Heavy);
            ImpactFx.Smash(center, center.y - 0.8f, 1.3f);
            Sfx.Play(SfxType.Wave, 0.45f, 0.8f);
            ArenaCamera.Shake(0.45f, 0.3f);
            Hud.Toast("EMBER SHOCKWAVE!", Hud.Gold);
        }

        private void OnHeavyHit(Hurtbox hurtbox)
        {
            gauge.Add(gainHeavy);
            Sfx.Play(SfxType.Break, 0.5f);
            Sfx.Play(SfxType.Hit, 0.4f, 0.7f);   // A low thump under the crack.
            Vector2 at = ContactPoint(hurtbox, heavyHitbox);
            HitFeedback.Play(at, new Vector2(controller.Facing, 0.25f), ImpactTier.Heavy);   // Starburst + hit-stop.
            ImpactFx.Smash(at, FeetY(hurtbox), 1f);                                          // Dust burst + 2-frame flash.
            SlashArc.Cut(at, -30f * controller.Facing, 2.6f, 0.34f);
            bool killed = CheckDefeat(hurtbox);
            if (hurtbox.Health == null || killed) return;
            hurtbox.Health.GetComponent<IStunnable>()?.Stun(heavyStun);
            if (controller.CanDash) controller.SetChaseTarget(hurtbox.Health.transform);   // Shift now = chase!
            if (!controller.Grounded) controller.Hang(airHang);
        }

        // =====================================================================
        // I: Charge Aura (hold) / Star-Bloom Burst (tap when full)
        // =====================================================================

        private bool TryAura()
        {
            if (gauge.Ready && PlayerSkills.Has(Skill.Burst))
            {
                if (!CanStart) return false;   // Mid-move: burst as soon as it ends.
                Burst();
                return true;
            }
            if (!PlayerSkills.CanCharge) { Unlocked(Skill.Charge); return true; }   // (Shows the "locked" toast.)
            if (gauge.Full) { Toast("Bloom Energy is full! Spend it on a Bloom Beam (hold K)"); return true; }
            if (!InputHelper.AuraHeld && !devCharging) return true;   // A buffered tap that was already let go: nothing to charge.
            Interrupt();
            charging = true;
            toldFull = false;
            controller.Rooted = true;
            aura.gameObject.SetActive(true);
            Sfx.Play(SfxType.Rumble, 0.25f);
            Sfx.Play(SfxType.PowerUp, 0.4f);   // Charging up.
            return true;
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
        public float ChargeRate => chargePerSecond * (PlayerUpgrades.HasTwinPetalCharge ? PlayerUpgrades.TwinPetalChargeBonus : 1f)
                                                   * (PlayerUpgrades.HasMainspringCoil ? PlayerUpgrades.MainspringCoilBonus : 1f);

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
            gauge.SpendBurst();   // One burst's worth (a Golden Seed Core reserve stays for a second one).
            Vector2 center = (Vector2)transform.position + Vector2.up * 0.8f;
            AreaHit(center, burstRadius, burstDamage, burstStun, false);

            if (health.Current < health.Max)
            {
                health.Heal(1);
                Hud.Toast("+1 heart!", Hud.Mint);
            }

            BloomBurstFx.Spawn(center, burstRadius, petalMaterial, flashMaterial);
            ImpactFx.Spawn(center, Vector2.zero, ImpactTier.Heavy);   // Cyan shock ring + arcs under the petals.
            Sfx.Play(SfxType.Chime, 0.6f);
            Sfx.Play(SfxType.Wave, 0.4f);
            TimeControl.HitStop(TimeControl.StopSmash);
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
                    Health victim = hurtbox.Health;
                    ImpactFx.Spawn(col.ClosestPoint(center), away, ignoreArmor ? ImpactTier.Medium : ImpactTier.Light);
                    hurtbox.Health.TakeDamage(new DamageInfo
                    {
                        Amount = damage,
                        Direction = new Vector2(Mathf.Sign(away.x == 0f ? 1f : away.x), 0.7f).normalized,
                        Knockback = 10f,
                        Source = Team.Player,
                        Instigator = gameObject,
                        Heavy = true,
                    });
                    victim.GetComponent<IStunnable>()?.Stun(stun);
                    CheckDefeat(hurtbox);
                    continue;
                }
                var projectile = col.GetComponentInParent<Projectile>();
                if (projectile != null && projectile.Team != Team.Player) projectile.Pop();
            }
        }

        // =====================================================================
        // ; : Bloom Supernova (ultimate skill)
        // =====================================================================

        private bool TryUltimate()
        {
            if (!Unlocked(Skill.Ultimate)) return true;
            if (Time.time < nextUltimate)
            {
                if (!CooldownTooLong(nextUltimate)) return false;
                Toast($"Bloom Supernova is recharging ({Mathf.CeilToInt(nextUltimate - Time.time)}s)");
                return true;
            }
            if (!CanStart) return false;
            StopCharging();
            kiHeld = false;
            chainStep = 0;
            nextUltimate = Time.time + ultimateCooldown;
            StartMove(Move.Ultimate, Ultimate());
            return true;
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
                auraFx.Power = Mathf.Lerp(1.2f, 2.3f, t / ultimateWindup);
                ArenaCamera.Shake(0.06f + 0.2f * t / ultimateWindup, 0.05f);
                yield return null;
            }

            Vector2 center = (Vector2)transform.position + Vector2.up * 0.8f;
            AreaHit(center, ultimateRadius, ultimateDamage, ultimateStun, true);
            BloomBurstFx.Spawn(center, ultimateRadius * 0.6f, petalMaterial, flashMaterial);
            BloomBurstFx.Spawn(center, ultimateRadius, flashMaterial, petalMaterial);
            Sfx.Play(SfxType.Wave, 0.7f, 0.8f);
            Sfx.Play(SfxType.Chime, 0.6f, 0.7f);
            HitFeedback.Play(center, Vector2.zero, ImpactTier.Ultimate);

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
        private void OnBlocked(bool isRush, bool down, Hurtbox target, Hitbox from)
        {
            Sfx.Play(SfxType.Clank, 0.5f);
            // White sparks only (no cyan): reads as "that bounced off", not "that landed".
            HitFeedback.Play(ContactPoint(target, from), down ? Vector2.up : new Vector2(-controller.Facing, 0.3f), ImpactTier.Clank);
            if (isRush && down) controller.Bounce(pogoBounce);
            else controller.Recoil(-controller.Facing * hitRecoil * 1.5f);
        }

        /// <summary>
        /// If that hit just took the enemy down: the big anime finish (starburst, dust burst, 2-frame flash,
        /// a longer freeze). Once per enemy. Returns true if it was a defeat.
        /// </summary>
        private bool CheckDefeat(Hurtbox target)
        {
            Health h = target != null ? target.Health : null;
            defeated.RemoveWhere(x => x == null || !x.IsDead);   // Respawned dummies can be defeated again.
            if (h == null || !h.IsDead || !defeated.Add(h)) return false;
            Collider2D col = target.GetComponent<Collider2D>();
            Vector2 center = col != null ? (Vector2)col.bounds.center : (Vector2)h.transform.position;
            HitFeedback.Play(center, new Vector2(controller.Facing, 0.3f), ImpactTier.Heavy);
            ImpactFx.Smash(center, FeetY(target), 1.3f);
            return true;
        }

        private static float FeetY(Hurtbox target)
        {
            Collider2D col = target != null ? target.GetComponent<Collider2D>() : null;
            return col != null ? col.bounds.min.y : target != null ? target.transform.position.y : 0f;
        }

        /// <summary>An angle for the right-facing pose, mirrored when facing left.</summary>
        private float Mirror(float degrees) => controller.Facing > 0 ? degrees : 180f - degrees;

        private void OnValidate()
        {
            if (Application.isPlaying) ImpactFx.SetEnergy(energyColor);   // Switch Gold / Cyan live in Play mode.
        }

        /// <summary>Where a blow from 'from' meets the target: its nearest edge, nudged a little inside.</summary>
        private static Vector2 ContactPoint(Hurtbox target, Hitbox from)
        {
            Vector2 origin = from != null ? (Vector2)from.transform.position : Vector2.zero;
            Collider2D col = target != null ? target.GetComponent<Collider2D>() : null;
            if (col == null || !col.enabled) return origin;
            return Vector2.Lerp(col.ClosestPoint(origin), col.bounds.center, 0.25f);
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
                if (r != null && heavy) r.sharedMaterial = Tinted(r.sharedMaterial, new Color(0.5f, 2.2f, 3.4f));   // Hot cyan for L (its white-hot core is copied from the side slash).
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

            // Sci-fi swings: an electric-cyan swoosh with a thin white-hot blade of light down the middle.
            slashMaterial = Tinted(baseMat, new Color(0.05f, 1.4f, 2.9f));   // Low red keeps it cyan after tonemapping.
            slashCoreMaterial = Tinted(baseMat, new Color(3.6f, 3.7f, 4f));
            StyleSlash(sideSlash);
            StyleSlash(downSlash);
        }

        private Material slashMaterial, slashCoreMaterial;

        private void StyleSlash(GameObject slash)
        {
            if (slash == null || slashMaterial == null) return;
            var r = slash.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = slashMaterial;   // A runtime copy: the FX_Slash asset is untouched.
            if (slash.transform.Find("Hot Core") != null) return;
            GameObject core = MakeSphere("Hot Core", slash.transform, slashCoreMaterial);
            core.transform.localPosition = new Vector3(0.04f, 0f, -0.4f);   // Just in front of the swoosh.
            core.transform.localScale = new Vector3(0.86f, 0.2f, 1f);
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
