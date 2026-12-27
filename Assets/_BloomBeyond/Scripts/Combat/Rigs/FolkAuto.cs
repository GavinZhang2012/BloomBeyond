using UnityEngine;
using UnityEngine.SceneManagement;
using BloomBeyond.Combat.Mobs;

namespace BloomBeyond.Combat.Rigs
{
    /// <summary>
    /// Swaps every old placeholder character for a FolkRig, at runtime, so it works in every scene without a rebuild:
    ///   - story-fight people (Duelists, Slingers, Brutes) from their mob scripts' Awake,
    ///   - Mudjaw and Clinker (Bog Brute brains with their own bodies),
    ///   - planet villagers (from AlienIdle), and Corvus (found by name when a scene loads).
    /// Each driver below only READS the gameplay script's state; hitboxes, timings and colliders are untouched.
    /// </summary>
    public static class FolkAuto
    {
        // ---------------------------------------------------------------- Mobs

        public static FolkRig ForDuelist(Duelist d, Transform visual, Transform tell, GameObject shieldVisual)
        {
            Transform person = FolkRig.FindDeep(visual, "Person");
            if (person == null) return null;
            FolkStyle st = FolkRig.StyleFromPerson(person, d.name);
            st.Shield = shieldVisual != null;
            FolkRig rig = Swap(visual, st);
            if (rig == null) return null;
            rig.Speed = () => Mathf.Abs(d.Velocity.x);
            rig.Air = () => !d.Grounded;
            rig.State = () =>
            {
                if (d.Health.IsDead) return FolkAct.Hurt;
                if (d.Stunned) return FolkAct.Stunned;
                switch (d.StateName)
                {
                    case "Windup": return FolkAct.Windup;
                    case "Slash": return FolkAct.Slash;
                    case "Recover": return FolkAct.Recover;
                    default: return d.ShieldUp ? FolkAct.Brace : FolkAct.Idle;
                }
            };
            rig.TellSource = tell;
            rig.ShieldSource = shieldVisual;
            d.Health.Damaged += _ => rig.Play(FolkAct.Hurt, 0.08f);
            d.GetComponent<HitFlash>()?.Refresh();
            return rig;
        }

        /// <summary>A ranged person on the Spit-Frog brain (aims, swells, fires). Returns null if it's an actual frog.</summary>
        public static FolkRig ForSlinger(SpitFrog f, Transform visual)
        {
            Transform person = FolkRig.FindDeep(visual, "Person");
            if (person == null) return null;
            FolkStyle st = FolkRig.StyleFromPerson(person, f.name);
            if (st.Gear == FolkGear.None) st.Gear = FolkGear.Launcher;
            FolkRig rig = Swap(visual, st);
            if (rig == null) return null;
            bool wasAiming = false;
            rig.Speed = () => Mathf.Abs(f.Velocity.x);
            rig.Air = () => !f.Grounded;
            rig.Flare = () => f.Swell;
            rig.State = () =>
            {
                if (f.Health.IsDead) return FolkAct.Hurt;
                if (f.Stunned) return FolkAct.Stunned;
                bool aiming = f.Swell > 0.01f;
                if (wasAiming && !aiming) rig.Play(FolkAct.Throw, 0.1f);   // The shot just left.
                wasAiming = aiming;
                return aiming ? FolkAct.Aim : FolkAct.Idle;
            };
            f.Health.Damaged += _ => rig.Play(FolkAct.Hurt, 0.08f);
            f.GetComponent<HitFlash>()?.Refresh();
            return rig;
        }

        /// <summary>Bog Brute brains: Mudjaw (tusks), Clinker (magma cracks) or a story-fight brute (a "Person").</summary>
        public static FolkRig ForBrute(BogBrute b, Transform visual, Transform tell)
        {
            if (visual == null) return null;
            FolkStyle st;
            GameObject oldArmor = null;
            Transform person = FolkRig.FindDeep(visual, "Person");
            // Mudjaw: the cold open's body has tusks; elsewhere (the Hideout's "Mudjaw's Revenge") he's a generic
            // gang brute named Mudjaw, so the name decides too, or he'd show up as a plain toad bandit.
            if (FolkRig.FindDeep(visual, "Tusk") != null || b.name.StartsWith("Mudjaw"))
                st = new FolkStyle { Look = FolkLook.Mudjaw, Skin = new Color(0.36f, 0.27f, 0.18f), Cloth = new Color(0.55f, 0.44f, 0.3f), Trim = new Color(0.3f, 0.22f, 0.15f), Glow = new Color(3f, 0.9f, 0.3f), Size = 1.15f, Bulk = 1.8f, Rim = 0.012f };
            else if (FolkRig.FindDeep(visual, "Magma Crack") != null)
            {
                st = new FolkStyle { Look = FolkLook.Golem, Skin = new Color(0.3f, 0.2f, 0.17f), Cloth = new Color(0.2f, 0.14f, 0.12f), Trim = new Color(0.12f, 0.1f, 0.1f), Glow = new Color(3f, 1.1f, 0.2f), Size = 1.2f, Bulk = 1.8f, Rim = 0.012f };
                Transform shell = FolkRig.FindDeep(visual, "Slag Shell");
                if (shell != null) oldArmor = shell.gameObject;
            }
            else if (person != null)
            {
                st = FolkRig.StyleFromPerson(person, b.name);
                st.Bulk = Mathf.Max(1.5f, st.Bulk);
                st.Gear = FolkGear.None;
                Transform armor = FolkRig.FindDeep(visual, "Armor");
                if (armor != null) oldArmor = armor.gameObject;
                // Person scale was (size*1.45, size*1.15, size*1.3): use the height.
                st.Size = Mathf.Max(1f, person.localScale.y);
            }
            else return null;

            FolkRig rig = Swap(visual, st);
            if (rig == null) return null;
            if (oldArmor != null)
            {
                rig.AddArmorShell(st.Look == FolkLook.Golem ? new Color(0.12f, 0.1f, 0.1f) : st.Trim * 0.6f, st.Glow);
                rig.ArmorSource = oldArmor;
            }
            rig.Speed = () => Mathf.Abs(b.Velocity.x);
            rig.Air = () => !b.Grounded;
            rig.State = () =>
            {
                if (b.Health.IsDead) return FolkAct.Hurt;
                if (b.Stunned) return FolkAct.Stunned;
                switch (b.StateName)
                {
                    case "Windup": return FolkAct.Brace;
                    case "Charge": return FolkAct.Charge;
                    case "Recover": return FolkAct.Pant;
                    case "Pounce": return FolkAct.Slam;
                    default: return FolkAct.Idle;
                }
            };
            rig.Flare = () => b.Enraged ? 0.6f : 0f;
            rig.TellSource = tell;
            b.Health.Damaged += _ => rig.Play(FolkAct.Hurt, 0.08f);
            b.GetComponent<HitFlash>()?.Refresh();
            return rig;
        }

        private static FolkRig Swap(Transform visual, FolkStyle st)
        {
            if (ImpactFx.GlowMaterial == null) return null;
            FolkRig rig = FolkRig.Build(visual, st);
            if (rig == null) return null;
            foreach (Transform c in visual)
                if (c != rig.transform) c.gameObject.SetActive(false);
            return rig;
        }

        // ---------------------------------------------------------------- Villagers (AlienIdle) and Corvus

        /// <summary>Which villager an old BuildAlien "Body" was (by its parts).</summary>
        public static FolkStyle VillagerStyle(Transform body)
        {
            var st = new FolkStyle { Size = 1f, Bulk = 1f };
            if (FolkRig.FindDeep(body, "Belly") != null)
            {
                st.Look = FolkLook.Frog; st.Size = 0.72f;
                st.Skin = FolkRig.ColorOf(FolkRig.FindDeep(body, "Body"), new Color(0.35f, 0.72f, 0.42f));
                st.Cloth = new Color(0.9f, 0.6f, 0.3f); st.Trim = new Color(1f, 0.8f, 0.35f); st.Glow = new Color(1.6f, 1.1f, 0.3f);
            }
            else if (FolkRig.FindDeep(body, "Shell") != null)
            {
                st.Look = FolkLook.Nomad; st.Size = 0.95f;
                st.Skin = new Color(0.46f, 0.4f, 0.38f); st.Cloth = new Color(0.55f, 0.36f, 0.26f); st.Trim = new Color(0.4f, 0.34f, 0.32f); st.Glow = new Color(3f, 1.4f, 0.3f);
                st.Gear = FolkGear.Staff;
            }
            else if (FolkRig.FindDeep(body, "Beak") != null)
            {
                st.Look = FolkLook.Bird; st.Size = 0.85f;
                st.Skin = FolkRig.ColorOf(FolkRig.FindDeep(body, "Body"), new Color(1f, 0.75f, 0.85f));
                st.Cloth = new Color(0.55f, 0.3f, 0.75f); st.Trim = new Color(0.62f, 0.8f, 1f); st.Glow = new Color(2.6f, 1.2f, 2.2f);
                st.Gear = FolkGear.Brush;
            }
            else
            {
                st.Look = FolkLook.Moth; st.Size = 0.95f;
                st.Skin = new Color(0.95f, 0.95f, 0.98f); st.Cloth = new Color(0.8f, 0.75f, 1f); st.Trim = new Color(0.8f, 0.8f, 0.95f); st.Glow = new Color(0.8f, 1.8f, 3f);
            }
            // Per-planet looks: a builder can leave hidden "Tint Skin" / "Tint Cloth" / "Tint Trim" markers on the body
            // (PlanetKit.Tint) so e.g. Clockwood's cuckoo-folk don't wear the Whisper Ring artists' pink and purple.
            Transform ts = FolkRig.FindDeep(body, "Tint Skin"), tc = FolkRig.FindDeep(body, "Tint Cloth"), tt = FolkRig.FindDeep(body, "Tint Trim");
            if (ts != null) st.Skin = FolkRig.ColorOf(ts, st.Skin);
            if (tc != null) st.Cloth = FolkRig.ColorOf(tc, st.Cloth);
            if (tt != null) st.Trim = FolkRig.ColorOf(tt, st.Trim);
            return st;
        }

        /// <summary>Corvus's cloaked look (cold open), found by name.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!root.name.StartsWith("Corvus (")) continue;
                Transform visual = root.transform.Find("Visual");
                if (visual == null || visual.GetComponentInChildren<FolkRig>(true) != null) continue;
                var st = new FolkStyle
                {
                    Look = FolkLook.Corvus, Skin = new Color(0.2f, 0.2f, 0.36f), Cloth = new Color(0.16f, 0.14f, 0.22f), Trim = new Color(0.3f, 0.28f, 0.42f),
                    Glow = new Color(2.8f, 2.4f, 1.2f), Size = 1.3f, Gear = FolkGear.Staff, Cape = true, Rim = 0.012f,
                };
                FolkRig rig = Swap(visual, st);
                if (rig != null) rig.TrackMotion = root.transform;
            }
        }
    }

    /// <summary>
    /// Makes a planet villager feel alive: wanders slowly around its spot, stops and turns to face you when you walk
    /// up (and while you talk), gestures while talking, and waves now and then. Ground is found by raycasts, so it
    /// never walks off a ledge or into water: a step is only taken if the ground there is about level with home.
    /// </summary>
    public class NpcLife : MonoBehaviour
    {
        public float Radius = 2.2f;
        public float WalkSpeed = 0.9f;
        public FolkRig Rig;

        private Vector3 home, target;
        private float waitUntil, waveAt;
        private Transform player;
        private bool talking;

        private void Start()
        {
            home = transform.position;
            target = home;
            waitUntil = Time.time + Random.Range(0.5f, 3f);
            waveAt = Time.time + Random.Range(4f, 12f);
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            if (Rig != null)
            {
                Rig.TrackMotion = transform;
                Rig.State = () => talking ? FolkAct.Talk : FolkAct.Idle;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool near = player != null && (player.position - transform.position).sqrMagnitude < 3.2f * 3.2f;
            talking = near && UI.Dialogue.Active;

            if (near)
            {
                // Face the player and stand still.
                Vector3 to = player.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 300f * dt);
                target = transform.position;
                waitUntil = Time.time + 1.5f;
                if (!talking && Time.time >= waveAt && Rig != null) { Rig.Play(FolkAct.Cheer, 0.5f); waveAt = Time.time + Random.Range(6f, 12f); }
                return;
            }

            if (UI.Dialogue.Active || Time.timeScale < 0.01f) return;   // Everyone holds still while a scene plays.
            if (Time.time < waitUntil) return;
            Vector3 d = target - transform.position;
            d.y = 0f;
            if (d.magnitude < 0.08f)
            {
                PickTarget();
                waitUntil = Time.time + Random.Range(1.5f, 4.5f);
                if (Rig != null && Random.value < 0.25f) Rig.Play(Random.value < 0.5f ? FolkAct.Point : FolkAct.Bow, 0.6f);
                return;
            }
            Vector3 step = d.normalized * Mathf.Min(d.magnitude, WalkSpeed * dt);
            Vector3 next = transform.position + step;
            if (!GroundAt(next, out float y)) { target = transform.position; return; }
            next.y = y;
            transform.position = next;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 240f * dt);
        }

        private void PickTarget()
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 r = Random.insideUnitCircle * Radius;
                Vector3 p = home + new Vector3(r.x, 0f, r.y);
                if (GroundAt(p, out float y)) { target = new Vector3(p.x, y, p.z); return; }
            }
            target = home;
        }

        private bool GroundAt(Vector3 p, out float y)
        {
            y = home.y;
            // Ignore our own collider and triggers.
            var hits = Physics.RaycastAll(new Vector3(p.x, home.y + 1.5f, p.z), Vector3.down, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            bool found = false;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<Explore.Hazard>() != null) return false;
                if (h.point.y > best) { best = h.point.y; found = true; }
            }
            if (!found || Mathf.Abs(best - home.y) > 0.45f) return false;
            y = best;
            return true;
        }
    }
}
