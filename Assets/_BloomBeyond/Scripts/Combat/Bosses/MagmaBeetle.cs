using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// LEVEL 1-2 BOSS: the Magma Beetle (it's been sitting on the canyon's warm Power Core like an egg).
    ///
    /// Pattern:
    ///   1. REV UP: it digs its feet in and smokes (the telegraph), then curls up and ROLLS across
    ///      the arena. Jump over it!
    ///   2. It slams into the wall and gets DIZZY: its shell opens and its tail glows. Hit it now!
    ///      (Its shell is armored the rest of the time: your sword just clanks off. Down-strikes still bounce.)
    ///   3. STOMP: lava rocks rain down. Glowing marks on the floor show where they'll land.
    /// Below half health it overheats: faster rolls, it bounces back for a second roll, more rocks.
    /// </summary>
    public class MagmaBeetle : Boss
    {
        [Header("Arena")]
        [SerializeField] private Transform player;
        [SerializeField] private float wallLimit = 10.8f;
        [SerializeField] private float rockSpawnHeight = 14f;
        [SerializeField] private float arenaHalfWidth = 11.5f;

        [Header("Parts")]
        [SerializeField] private Transform visual;
        [SerializeField] private Transform shell;
        [SerializeField] private Renderer tailGlow;
        [SerializeField] private Material tailDim;
        [SerializeField] private Material tailBright;
        [SerializeField] private GameObject dizzyStars;
        [SerializeField] private Hitbox contactHitbox;
        [SerializeField] private Hurtbox bodyHurtbox;
        [SerializeField] private Collider2D hurtCollider;
        [SerializeField] private Projectile rockPrefab;
        [SerializeField] private GameObject warningPrefab;
        [SerializeField] private ParticleSystem smoke;

        [Header("Tuning")]
        [SerializeField] private float revTime = 0.85f;
        [SerializeField] private float revTimeAngry = 0.55f;
        [SerializeField] private float rollSpeed = 13f;
        [SerializeField] private float rollSpeedAngry = 16f;
        [SerializeField] private float dizzyTime = 3f;
        [SerializeField] private float dizzyTimeAngry = 2.4f;
        [SerializeField] private float restTime = 0.8f;
        [SerializeField] private float restTimeAngry = 0.45f;

        private int facing = -1;
        private float yaw = 240f, roll;
        private bool rolling, dizzy;
        private float spin;
        private Vector2 squash = Vector2.one;
        private Vector3 visualBaseScale = Vector3.one;
        private bool toldArmor, toldDizzy;
        private float shellOpen;

        protected override void Awake()
        {
            base.Awake();
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            if (visual != null) visualBaseScale = visual.localScale;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            if (bodyHurtbox != null)
            {
                bodyHurtbox.Armored = true;
                bodyHurtbox.Blocked += OnBlocked;
            }
            SetTail(false);
        }

        public override void BeginFight()
        {
            if (contactHitbox != null) contactHitbox.Activate();
            StartCoroutine(Brain());
        }

        // ================= The fight loop =================

        private IEnumerator Brain()
        {
            yield return new WaitForSeconds(0.5f);
            while (!Health.IsDead)
            {
                yield return Roll();
                if (Phase2)
                {
                    // Overheated: bounce off the wall and roll straight back.
                    yield return new WaitForSeconds(0.25f);
                    yield return Roll();
                }
                yield return Dizzy();
                yield return new WaitForSeconds(Phase2 ? restTimeAngry : restTime);
                yield return RockRain(Phase2 ? 5 : 3);
                yield return new WaitForSeconds(Phase2 ? restTimeAngry : restTime);
            }
        }

        private IEnumerator Roll()
        {
            if (player != null) FacePoint(player.position);
            // If it's already pressed against the wall it's facing, roll the other way.
            if (Mathf.Abs(transform.position.x - facing * wallLimit) < 1.5f) facing = -facing;

            // Telegraph: dig in, shake and smoke.
            float rev = Phase2 ? revTimeAngry : revTime;
            if (smoke != null) smoke.Play();
            Sfx.Play(SfxType.Rumble, 0.5f);
            Vector3 home = transform.position;
            for (float t = 0f; t < rev; t += Time.deltaTime)
            {
                squash = new Vector2(1.15f, 0.8f);
                transform.position = home + Vector3.right * (Mathf.Sin(t * 70f) * 0.06f);
                yield return null;
            }
            transform.position = home;
            if (smoke != null) smoke.Stop();

            // Roll!
            rolling = true;
            Sfx.Play(SfxType.Dash, 0.6f, 0.6f);
            float speed = Phase2 ? rollSpeedAngry : rollSpeed;
            float targetX = facing * wallLimit;
            while ((targetX - transform.position.x) * facing > 0f)
            {
                transform.position += Vector3.right * (facing * speed * Time.deltaTime);
                spin += speed * Time.deltaTime * 110f;
                yield return null;
            }
            transform.position = new Vector3(targetX, home.y, 0f);
            rolling = false;

            // CRASH into the wall, bounce back a little.
            ArenaCamera.Shake(0.45f, 0.35f);
            Sfx.Play(SfxType.Break, 0.7f);
            squash = new Vector2(0.7f, 1.3f);
            Vector3 from = transform.position, to = from - Vector3.right * (facing * 1.2f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = t / 0.35f;
                transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (4f * 0.9f * k * (1f - k));
                yield return null;
            }
            transform.position = to;
            facing = -facing;
        }

        private IEnumerator Dizzy()
        {
            dizzy = true;
            if (contactHitbox != null) contactHitbox.Deactivate();
            if (bodyHurtbox != null) bodyHurtbox.Armored = false;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            SetTail(true);
            Sfx.Play(SfxType.Stun, 0.6f);
            if (!toldDizzy) { Hud.Toast("It's dizzy! Hit its glowing tail!", Hud.Gold); toldDizzy = true; }

            yield return new WaitForSeconds(Phase2 ? dizzyTimeAngry : dizzyTime);

            SetTail(false);
            if (dizzyStars != null) dizzyStars.SetActive(false);
            if (bodyHurtbox != null) bodyHurtbox.Armored = true;
            squash = new Vector2(0.8f, 1.25f);
            dizzy = false;
            yield return new WaitForSeconds(0.3f);
            if (contactHitbox != null) contactHitbox.Activate();
        }

        private IEnumerator RockRain(int count)
        {
            // Stomp: a little hop, then a big landing that shakes rocks loose from the ceiling.
            squash = new Vector2(1.2f, 0.75f);
            yield return new WaitForSeconds(0.3f);
            Vector3 home = transform.position;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                float k = t / 0.4f;
                transform.position = home + Vector3.up * (4f * 1.6f * k * (1f - k));
                yield return null;
            }
            transform.position = home;
            squash = new Vector2(1.35f, 0.7f);
            ArenaCamera.Shake(0.4f, 0.4f);
            Sfx.Play(SfxType.Rumble, 0.8f);

            // Pick landing spots: one right on the player, the rest spread out.
            var spots = new float[count];
            spots[0] = player != null ? Mathf.Clamp(player.position.x, -arenaHalfWidth + 0.5f, arenaHalfWidth - 0.5f) : 0f;
            for (int i = 1; i < count; i++)
            {
                float x = 0f;
                for (int tries = 0; tries < 12; tries++)
                {
                    x = Random.Range(-arenaHalfWidth + 0.8f, arenaHalfWidth - 0.8f);
                    bool clear = true;
                    for (int j = 0; j < i; j++) if (Mathf.Abs(spots[j] - x) < 2.4f) clear = false;
                    if (clear) break;
                }
                spots[i] = x;
            }

            var marks = new GameObject[count];
            for (int i = 0; i < count; i++)
                if (warningPrefab != null)
                {
                    marks[i] = Instantiate(warningPrefab, new Vector3(spots[i], 0.03f, 0f), Quaternion.identity);
                    marks[i].SetActive(true);
                }

            yield return new WaitForSeconds(Phase2 ? 0.75f : 0.95f);

            for (int i = 0; i < count; i++)
            {
                if (rockPrefab == null) break;
                Projectile rock = Instantiate(rockPrefab, new Vector3(spots[i], rockSpawnHeight, 0f), Quaternion.identity);
                rock.gameObject.SetActive(true);
                rock.Launch(new Vector2(0f, -6f), Team.Enemy, transform);
                if (marks[i] != null) Destroy(marks[i], 1.1f);
                yield return new WaitForSeconds(0.12f);
            }
            yield return new WaitForSeconds(0.6f);
        }

        // ================= Getting hit =================

        private void OnBlocked()
        {
            squash = new Vector2(1.08f, 0.94f);
            if (!toldArmor && !Health.IsDead)
            {
                toldArmor = true;
                Hud.Toast("Its shell is too hard! Make it crash into a wall.", Hud.Coral);
            }
        }

        private void OnDamaged(DamageInfo info)
        {
            Sfx.Play(SfxType.BossHit, 0.6f);
            ArenaCamera.Shake(0.2f, 0.15f);
            squash = new Vector2(1.15f, 0.88f);
            if (!Phase2 && !Health.IsDead && Health.Fraction <= 0.5f)
            {
                Phase2 = true;
                Hud.Toast("The Magma Beetle is overheating!", Hud.Coral);
                if (smoke != null) { var main = smoke.main; main.startColor = new Color(1f, 0.5f, 0.3f, 0.8f); }
            }
        }

        private void OnDied()
        {
            StopAllCoroutines();
            rolling = false;
            if (contactHitbox != null) contactHitbox.Deactivate();
            if (hurtCollider != null) hurtCollider.enabled = false;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            if (smoke != null) smoke.Stop();
            SetTail(true);
            StartCoroutine(Collapse());
        }

        private IEnumerator Collapse()
        {
            yield return new WaitForSeconds(1.2f);
            Vector3 start = transform.position;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float k = t / 1.2f;
                transform.position = start + Vector3.down * (k * 1.2f);
                if (visual != null) visual.localScale = visualBaseScale * (1f - k);
                yield return null;
            }
            if (visual != null) visual.gameObject.SetActive(false);
            if (dizzyStars != null) dizzyStars.SetActive(false);
        }

        // ================= Visuals =================

        private void SetTail(bool bright)
        {
            if (tailGlow != null && tailDim != null && tailBright != null) tailGlow.sharedMaterial = bright ? tailBright : tailDim;
        }

        private void Update()
        {
            if (visual == null || !visual.gameObject.activeSelf) return;
            float dt = Time.deltaTime;

            float targetYaw = facing > 0 ? 120f : 240f;   // Models face +Z; this turns it sideways and a bit toward the camera.
            yaw = Mathf.MoveTowards(yaw, rolling ? (facing > 0 ? 90f : 270f) : targetYaw, 600f * dt);
            roll = Mathf.MoveTowards(roll, Health.IsDead ? 180f : 0f, 360f * dt);
            // While rolling, the whole body spins like a wheel (around the axis pointing at the camera).
            Quaternion wheel = rolling ? Quaternion.AngleAxis(-spin * facing, Vector3.forward) : Quaternion.identity;
            visual.localRotation = wheel * Quaternion.Euler(0f, 0f, roll) * Quaternion.Euler(0f, yaw, 0f);
            // The visual's pivot is the middle of the body (the model inside is offset down to the feet),
            // so spinning and flipping happen around its center.

            float wantOpen = dizzy || Health.IsDead ? 1f : 0f;
            shellOpen = Mathf.MoveTowards(shellOpen, wantOpen, 4f * dt);
            if (shell != null) shell.localRotation = Quaternion.Euler(-35f * shellOpen, 0f, 0f);

            if (!Health.IsDead)
            {
                squash = Vector2.Lerp(squash, Vector2.one, 10f * dt);
                Vector3 ball = rolling ? new Vector3(0.85f, 0.85f, 0.85f) : Vector3.one;   // Curls up into a ball.
                visual.localScale = Vector3.Scale(new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z * squash.x), ball);
            }
        }

        private void FacePoint(Vector3 point) => facing = point.x >= transform.position.x ? 1 : -1;
    }
}
