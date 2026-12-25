using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloomBeyond.Combat.Rigs
{
    /// <summary>
    /// SLIME (Moss Slime / Magma Slime): a wobbling gel blob with a glowing nucleus, two big eyes with angry brows,
    /// a crust of moss / slag on top and little droplets orbiting it. It squashes with the mob's own squash, and
    /// its nucleus flares while it winds up a hop.
    /// </summary>
    public class SlimeRig : MonoBehaviour
    {
        private Transform gel, nucleus, browL, browR;
        private readonly List<Transform> drops = new List<Transform>();
        private MeshRenderer core;
        private Color glow;
        private System.Func<bool> angry;
        private float seed;

        public static SlimeRig Build(Transform visual, System.Func<bool> angry)
        {
            if (visual == null || ImpactFx.GlowMaterial == null) return null;
            Transform oldGel = FolkRig.FindDeep(visual, "Gel");
            if (oldGel == null) return null;
            Color c = FolkRig.ColorOf(oldGel, new Color(1.2f, 2f, 0.8f));
            Color crustColor = FolkRig.ColorOf(FolkRig.FindDeep(visual, "Crust"), new Color(0.2f, 0.3f, 0.15f));
            RigKit.HideOld(visual);
            var go = new GameObject("Slime Rig");
            go.transform.SetParent(visual, false);
            var rig = go.AddComponent<SlimeRig>();
            rig.angry = angry;
            rig.glow = c;
            rig.seed = Random.value * 10f;
            rig.Assemble(c, crustColor);
            return rig;
        }

        private void Assemble(Color c, Color crustColor)
        {
            float m = Mathf.Max(c.r, Mathf.Max(c.g, Mathf.Max(c.b, 0.01f)));
            Color hue = new Color(c.r / m, c.g / m, c.b / m);
            Material body = RigKit.Lit(Color.Lerp(hue, Color.black, 0.35f), 0.1f, 0.92f);
            Material crust = RigKit.Lit(crustColor, 0.1f, 0.2f);
            Material eyeWhite = RigKit.Lit(new Color(0.95f, 0.97f, 1f), 0f, 0.9f);
            Material pupil = RigKit.Lit(new Color(0.02f, 0.02f, 0.03f), 0f, 0.95f);
            var S = PrimitiveType.Sphere; var B = PrimitiveType.Cube;

            gel = RigKit.Joint("Gel", transform, Vector3.zero);
            RigKit.Part("Body", gel, S, new Vector3(0f, 0.38f, 0f), new Vector3(1.2f, 0.78f, 1f), body, default, 0.012f, c * 0.5f);
            RigKit.Part("Base", gel, S, new Vector3(0f, 0.12f, 0f), new Vector3(1.35f, 0.26f, 1.1f), body);
            nucleus = RigKit.Joint("Nucleus", gel, new Vector3(0f, 0.36f, -0.05f));
            core = RigKit.GlowPart("Core", nucleus, S, Vector3.zero, Vector3.one * 0.34f, c);
            for (int i = 0; i < 5; i++)
                RigKit.Part("Crust", gel, S, new Vector3(-0.36f + i * 0.18f, 0.72f - Mathf.Abs(i - 2) * 0.04f, -0.08f + (i % 2) * 0.12f), new Vector3(0.3f, 0.13f, 0.28f), crust);
            for (int s = -1; s <= 1; s += 2)
            {
                RigKit.Part("Eye White", gel, S, new Vector3(0.19f * s, 0.5f, 0.41f), new Vector3(0.22f, 0.26f, 0.12f), eyeWhite);
                RigKit.Part("Pupil", gel, S, new Vector3(0.2f * s, 0.49f, 0.47f), new Vector3(0.11f, 0.15f, 0.06f), pupil);
                Transform brow = RigKit.Joint(s < 0 ? "Brow L" : "Brow R", gel, new Vector3(0.19f * s, 0.66f, 0.45f));
                RigKit.Part("Brow", brow, B, Vector3.zero, new Vector3(0.22f, 0.05f, 0.05f), pupil);
                if (s < 0) browL = brow; else browR = brow;
            }
            for (int i = 0; i < 3; i++)
                drops.Add(RigKit.GlowPart("Droplet", transform, S, Vector3.zero, Vector3.one * 0.1f, c * 0.8f).transform);
        }

        private void LateUpdate()
        {
            float t = Time.time + seed;
            bool mad = angry != null && angry();
            // Gel ripple on top of the mob's own squash.
            float r = Mathf.Sin(t * (mad ? 18f : 4f)) * (mad ? 0.05f : 0.025f);
            gel.localScale = new Vector3(1f + r, 1f - r, 1f + r);
            nucleus.localPosition = new Vector3(Mathf.Sin(t * 1.3f) * 0.08f, 0.36f + Mathf.Sin(t * 2.1f) * 0.05f, -0.05f);
            FxKit.Tint(core, glow * (mad ? 1.6f + Mathf.Sin(t * 30f) * 0.3f : 0.9f + Mathf.Sin(t * 2.4f) * 0.15f));
            float tilt = mad ? 22f : 5f;
            browL.localRotation = Quaternion.Euler(0f, 0f, -tilt);
            browR.localRotation = Quaternion.Euler(0f, 0f, tilt);
            for (int i = 0; i < drops.Count; i++)
            {
                float a = t * 1.6f + i * 2.094f;
                drops[i].localPosition = new Vector3(Mathf.Cos(a) * 0.75f, 0.4f + Mathf.Sin(a * 1.7f) * 0.25f, Mathf.Sin(a) * 0.6f);
            }
        }
    }

    /// <summary>
    /// THE SHIP (the "plane"): a sleek white-and-gunmetal starfighter in the hero's colors, with a glass canopy,
    /// swept wings with running lights, twin cyan engines and a landing skid. Engines flicker, the lights chase
    /// along the wings, and a parked ship hovers and bobs on its landing jets.
    /// Every old "Ship Model" (title, galaxy map, planets, cold open, ending) is swapped when its scene loads.
    /// </summary>
    public class ShipRig : MonoBehaviour
    {
        private readonly List<MeshRenderer> engines = new List<MeshRenderer>();
        private readonly List<MeshRenderer> lights = new List<MeshRenderer>();
        private MeshRenderer canopyGlow;
        private Transform body;
        private bool parked;
        private float seed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (ImpactFx.GlowMaterial == null) return;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Ship Model" && t.GetComponent<ShipRig>() == null) Upgrade(t);
        }

        public static void Upgrade(Transform model)
        {
            RigKit.HideOld(model, "Thruster Point");
            var rig = model.gameObject.AddComponent<ShipRig>();
            rig.parked = model.GetComponentInParent<Explore.ShipPad>() != null;
            rig.seed = Random.value * 10f;
            rig.Assemble(model);
        }

        private void Assemble(Transform model)
        {
            Material hull = RigKit.Lit(new Color(0.9f, 0.92f, 0.96f), 0.5f, 0.8f);
            Material gun = RigKit.Lit(new Color(0.17f, 0.19f, 0.25f), 0.7f, 0.7f);
            Material glass = RigKit.Lit(new Color(0.05f, 0.18f, 0.3f), 0.9f, 0.97f);
            Color cyan = RigKit.RimBright, deep = RigKit.RimDeep;
            var S = PrimitiveType.Sphere; var C = PrimitiveType.Capsule; var B = PrimitiveType.Cube; var Y = PrimitiveType.Cylinder;
            body = RigKit.Joint("Starfighter", model, Vector3.zero);
            Transform b = body;
            const float rim = 0.015f;

            RigKit.Part("Fuselage", b, C, new Vector3(0f, 0f, 0.1f), new Vector3(0.9f, 1.55f, 0.8f), hull, new Vector3(90f, 0f, 0f), rim, deep * 0.5f);
            RigKit.Part("Nose", b, C, new Vector3(0f, -0.05f, 1.35f), new Vector3(0.5f, 0.55f, 0.42f), hull, new Vector3(90f, 0f, 0f), rim, deep * 0.5f);
            RigKit.Part("Belly Plate", b, B, new Vector3(0f, -0.33f, 0.1f), new Vector3(0.7f, 0.12f, 2.2f), gun);
            RigKit.Part("Canopy", b, S, new Vector3(0f, 0.32f, 0.55f), new Vector3(0.56f, 0.4f, 1.1f), glass);
            canopyGlow = RigKit.GlowPart("Canopy Light", b, B, new Vector3(0f, 0.5f, 0.55f), new Vector3(0.04f, 0.02f, 0.8f), cyan * 0.6f);
            RigKit.Part("Spine", b, B, new Vector3(0f, 0.42f, -0.4f), new Vector3(0.18f, 0.16f, 1.2f), gun);
            RigKit.Part("Tail Fin", b, B, new Vector3(0f, 0.75f, -0.95f), new Vector3(0.07f, 0.6f, 0.62f), hull, new Vector3(-25f, 0f, 0f), rim, deep * 0.5f);
            lights.Add(RigKit.GlowPart("Fin Light", b, B, new Vector3(0f, 1.02f, -1.12f), new Vector3(0.08f, 0.05f, 0.2f), new Color(2.6f, 0.5f, 0.4f)));

            for (int s = -1; s <= 1; s += 2)
            {
                RigKit.Part("Wing", b, B, new Vector3(1.0f * s, -0.12f, -0.35f), new Vector3(1.5f, 0.07f, 0.9f), hull, new Vector3(0f, 22f * s, -6f * s), rim, deep * 0.5f);
                RigKit.Part("Wing Tip", b, B, new Vector3(1.72f * s, 0.05f, -0.72f), new Vector3(0.08f, 0.38f, 0.42f), gun, new Vector3(0f, 22f * s, 0f));
                for (int i = 0; i < 3; i++)
                    lights.Add(RigKit.GlowPart("Wing Light", b, B, new Vector3((0.55f + i * 0.4f) * s, -0.07f, -0.1f - i * 0.18f), new Vector3(0.2f, 0.02f, 0.05f), cyan, new Vector3(0f, 22f * s, 0f)));
                RigKit.Part("Engine", b, Y, new Vector3(0.48f * s, -0.05f, -0.95f), new Vector3(0.38f, 0.42f, 0.38f), gun, new Vector3(90f, 0f, 0f), rim, deep * 0.5f);
                engines.Add(RigKit.GlowPart("Engine Glow", b, Y, new Vector3(0.48f * s, -0.05f, -1.38f), new Vector3(0.3f, 0.02f, 0.3f), cyan * 1.5f, new Vector3(90f, 0f, 0f)));
                engines.Add(RigKit.GlowPart("Engine Flame", b, C, new Vector3(0.48f * s, -0.05f, -1.62f), new Vector3(0.22f, 0.3f, 0.22f), deep, new Vector3(90f, 0f, 0f)));
                RigKit.Part("Intake", b, B, new Vector3(0.42f * s, 0.05f, 0.25f), new Vector3(0.16f, 0.22f, 0.5f), gun);
                if (parked)
                    engines.Add(RigKit.GlowPart("Landing Jet", b, Y, new Vector3(0.6f * s, -0.42f, 0.2f), new Vector3(0.2f, 0.02f, 0.2f), deep * 0.8f));
            }
            RigKit.Part("Leaf Emblem", b, S, new Vector3(0f, 0.12f, 1.0f), new Vector3(0.05f, 0.14f, 0.24f), RigKit.Lit(new Color(0.35f, 0.85f, 0.45f), 0f, 0.5f), new Vector3(0f, 0f, 0f));
        }

        private void LateUpdate()
        {
            float t = Time.time + seed;
            for (int i = 0; i < engines.Count; i++)
            {
                float f = 0.85f + Mathf.PerlinNoise(t * 12f, i * 3.1f) * 0.5f;
                FxKit.Tint(engines[i], (i % 2 == 0 ? RigKit.RimBright * 1.5f : RigKit.RimDeep) * f);
                if (engines[i].name == "Engine Flame") engines[i].transform.localScale = new Vector3(0.22f, 0.26f + f * 0.12f, 0.22f);
            }
            for (int i = 0; i < lights.Count; i++)
            {
                float chase = Mathf.Max(0f, Mathf.Sin(t * 4f - i * 0.9f));
                Color c = lights[i].name == "Fin Light" ? new Color(2.6f, 0.5f, 0.4f) * (Mathf.Repeat(t, 1.2f) < 0.12f ? 1.5f : 0.3f) : RigKit.RimBright * (0.4f + chase * 0.9f);
                FxKit.Tint(lights[i], c);
            }
            FxKit.Tint(canopyGlow, RigKit.RimBright * (0.5f + 0.2f * Mathf.Sin(t * 2f)));
            if (parked) body.localPosition = new Vector3(0f, 0.08f + Mathf.Sin(t * 1.6f) * 0.06f, 0f);
            body.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * (parked ? 1.2f : 0.6f), 0f, Mathf.Sin(t * 0.8f) * (parked ? 1.5f : 0.8f));
        }
    }
}
