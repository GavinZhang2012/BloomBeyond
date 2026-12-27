using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BloomBeyond.Combat;
using BloomBeyond.Core;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// The parts every 2D boss arena shares: the player, the camera, floor and walls, one-way
    /// platforms, boss bodies, projectile / shockwave prefabs, the reward and the ArenaManager.
    /// Arenas are side views: the fight happens on the X/Y plane at Z = 0, the camera looks down +Z,
    /// the floor's top is y = 0 and the walls are at x = +/-12.5.
    /// </summary>
    internal static class ArenaKit
    {
        public const float WallX = 12.5f;

        public static UnityEngine.SceneManagement.Scene NewScene() =>
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        public static void Lighting(Color sky, Color ambientSky, Color ambientEquator, Color ambientGround, Color sun, float sunIntensity,
                                    Vector3 sunEuler, float fogStart = 31f, float fogEnd = 105f)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = sky;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            Light light = CreateLight("Sun", null, Vector3.zero, LightType.Directional, sun, sunIntensity, 0f, true);
            light.transform.rotation = Quaternion.Euler(sunEuler);
            light.shadowStrength = 0.6f;
        }

        // =====================================================================
        // Floor, walls, platforms
        // =====================================================================

        /// <summary>The solid floor (top at y = 0) and the two invisible walls.</summary>
        public static void FloorAndWalls(Transform t, float width = 30f)
        {
            int ground = Layer("Ground");
            var floor = Empty("Floor (collider)", t, Vector3.zero);
            floor.layer = ground;
            Box2D(floor, new Vector2(0f, -1.5f), new Vector2(width, 3f));
            for (int s = -1; s <= 1; s += 2)
            {
                var wall = Empty(s < 0 ? "Wall Left" : "Wall Right", t, new Vector3(s * (WallX + 0.5f), 5f, 0f));
                wall.layer = ground;
                Box2D(wall, Vector2.zero, new Vector2(1f, 20f));
            }
        }

        /// <summary>A one-way platform (jump up through it, land on top). Its top is at 'pos.y'.</summary>
        public static GameObject OneWay(Transform t, string name, Vector3 pos, float width)
        {
            var p = Empty(name, t, pos);
            p.layer = Layer("Platform");
            var col = Box2D(p, new Vector2(0f, -0.12f), new Vector2(width, 0.24f));
            col.usedByEffector = true;
            var effector = p.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 170f;
            return p;
        }

        // =====================================================================
        // Player
        // =====================================================================

        public static PlayerController2D Player(Vector3 position)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.transform.position = position;
            go.layer = Layer("Player");

            go.AddComponent<Rigidbody2D>();
            Box2D(go, new Vector2(0f, 0.7f), new Vector2(0.7f, 1.4f));
            Add<Health>(go, so =>
            {
                Prop(so, "team").enumValueIndex = (int)Team.Player;
                Prop(so, "maxHealth").intValue = 5;
                Prop(so, "invulnerableSeconds").floatValue = 1f;
            });
            go.AddComponent<Hurtbox>();

            var visual = Empty("Visual", go.transform, Vector3.zero, 120f);
            Models.BuildHero(visual.transform);

            Material slashMat = Glow("FX_Slash", new Color(0.8f, 2.6f, 1.8f));
            var side = Empty("Side Hitbox", go.transform, new Vector3(0.95f, 0.85f, 0f));
            Box2D(side, Vector2.zero, new Vector2(1.5f, 1.25f), true);
            var sideHit = Add<Hitbox>(side, so => { Prop(so, "team").enumValueIndex = (int)Team.Player; Prop(so, "damage").intValue = 1; });
            var sideSlash = NoShadow(Prim(PrimitiveType.Sphere, "Slash", side.transform, new Vector3(0f, 0f, -0.3f), new Vector3(1.6f, 0.45f, 0.1f), slashMat));

            var down = Empty("Down Hitbox", go.transform, new Vector3(0f, -0.2f, 0f));
            Box2D(down, Vector2.zero, new Vector2(1.1f, 0.9f), true);
            var downHit = Add<Hitbox>(down, so => { Prop(so, "team").enumValueIndex = (int)Team.Player; Prop(so, "damage").intValue = 1; });
            var downSlash = NoShadow(Prim(PrimitiveType.Sphere, "Slash", down.transform, new Vector3(0f, 0f, -0.3f), new Vector3(1.3f, 0.4f, 0.1f), slashMat));

            var controller = Add<PlayerController2D>(go, so => Ref(so, "visual", visual.transform));
            Add<PlayerCombat>(go, so =>
            {
                Ref(so, "sideHitbox", sideHit);
                Ref(so, "downHitbox", downHit);
                Ref(so, "sideSlash", sideSlash);
                Ref(so, "downSlash", downSlash);
            });

            SetLayerRecursive(go, Layer("Player"));
            return controller;
        }

        // =====================================================================
        // Bosses
        // =====================================================================

        public struct BossBody
        {
            public GameObject Root;
            public BoxCollider2D Hurt;
            public Hurtbox Hurtbox;
            public Transform Visual;
            public Hitbox Contact;
            public GameObject Stars;
        }

        /// <summary>
        /// The shared skeleton of a boss: kinematic body, Health, a hurtbox, a "Visual" child
        /// (at visualHeight), continuous contact damage and dizzy stars.
        /// </summary>
        public static BossBody Boss(string name, Vector3 position, int hp, float iFrames, Vector2 hurtOffset, Vector2 hurtSize,
                                    Vector2 contactOffset, Vector2 contactSize, float visualHeight, float starsHeight, float visualYaw = 240f)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;   // Moved by script, not by physics.

            Add<Health>(go, so =>
            {
                Prop(so, "team").enumValueIndex = (int)Team.Enemy;
                Prop(so, "maxHealth").intValue = hp;
                Prop(so, "invulnerableSeconds").floatValue = iFrames;
            });
            var hurt = Box2D(go, hurtOffset, hurtSize, true);
            var hurtbox = go.AddComponent<Hurtbox>();

            var visual = Empty("Visual", go.transform, Vector3.up * visualHeight, visualYaw);

            var contact = Empty("Contact Damage", go.transform, Vector3.zero);
            Box2D(contact, contactOffset, contactSize, true);
            var contactHit = Add<Hitbox>(contact, so =>
            {
                Prop(so, "team").enumValueIndex = (int)Team.Enemy;
                Prop(so, "damage").intValue = 1;
                Prop(so, "continuous").boolValue = true;
            });

            var stars = Empty("Dizzy Stars", go.transform, new Vector3(0f, starsHeight, 0f));
            Add<FloatBob>(stars, so => { Prop(so, "spinDegreesPerSecond").floatValue = 240f; Prop(so, "height").floatValue = 0.05f; Prop(so, "speed").floatValue = 6f; });
            Material star = Glow("FX_DizzyStar", new Color(2.6f, 2.1f, 0.6f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                NoShadow(Prim(PrimitiveType.Sphere, "Star", stars.transform, new Vector3(Mathf.Cos(a) * 0.7f, 0f, Mathf.Sin(a) * 0.7f), Vector3.one * 0.22f, star));
            }

            return new BossBody { Root = go, Hurt = hurt, Hurtbox = hurtbox, Visual = visual.transform, Contact = contactHit, Stars = stars };
        }

        /// <summary>Call after the boss's parts are built: layers + hit flash.</summary>
        public static void FinishBoss(GameObject boss)
        {
            boss.AddComponent<HitFlash>();
            SetLayerRecursive(boss, Layer("Enemy"));
        }

        // =====================================================================
        // Prefabs: shots, pops, shockwaves, warning marks
        // =====================================================================

        public static GameObject Pop(string name, Color hdr, int count = 18, float speed = 4f, float size = 0.25f)
        {
            var popGo = new GameObject(name);
            Particles("Burst", popGo.transform, Vector3.zero, ParticleGlow("FX_" + name, hdr), Vector3.zero, 0f, 0.5f, size, speed, false, count);
            return SavePrefab(popGo, name);
        }

        /// <summary>A projectile prefab. 'shape' is the visual (a sphere by default).</summary>
        public static Projectile Shot(string name, float radius, float gravity, bool reflectable, Material mat, Material reflectedMat,
                                      GameObject pop, float knockback = 7f, bool shine = true, PrimitiveType shape = PrimitiveType.Sphere, bool spin = true)
        {
            var go = new GameObject(name);
            go.layer = Layer("Enemy");
            var circle = go.AddComponent<CircleCollider2D>();
            circle.radius = radius;
            circle.isTrigger = true;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            Add<Hitbox>(go, so =>
            {
                Prop(so, "team").enumValueIndex = (int)Team.Enemy;
                Prop(so, "damage").intValue = 1;
                Prop(so, "knockback").floatValue = knockback;
            });
            var visual = NoShadow(Prim(shape, "Visual", go.transform, Vector3.zero, Vector3.one * radius * 2f, mat));
            if (shape == PrimitiveType.Cube) Rot(visual, 0f, 0f, 45f);
            if (shine) NoShadow(Prim(PrimitiveType.Sphere, "Shine", visual.transform, new Vector3(-0.18f, 0.2f, -0.3f), Vector3.one * 0.25f, Glow("FX_BubbleShine", new Color(3f, 3f, 3f))));
            Add<Projectile>(go, so =>
            {
                Ref(so, "visual", visual.GetComponent<Renderer>());
                if (reflectedMat != null) Ref(so, "reflectedMaterial", reflectedMat);
                Ref(so, "popEffect", pop);
                Prop(so, "radius").floatValue = radius;
                Prop(so, "gravity").floatValue = gravity;
                Prop(so, "reflectable").boolValue = reflectable;
                Prop(so, "spin").boolValue = spin;
            });
            SetLayerRecursive(go, Layer("Enemy"));
            return SavePrefab(go, name).GetComponent<Projectile>();
        }

        /// <summary>A tall wave that rolls along the floor. Its visual grows up out of the ground.</summary>
        public static Shockwave Wave(string name, float height, Material core, Material rim)
        {
            var go = new GameObject(name);
            go.layer = Layer("Enemy");
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            Box2D(go, new Vector2(0f, height / 2f), new Vector2(0.6f, height), true);
            Add<Hitbox>(go, so =>
            {
                Prop(so, "team").enumValueIndex = (int)Team.Enemy;
                Prop(so, "damage").intValue = 1;
                Prop(so, "knockback").floatValue = 9f;
            });
            var visual = Empty("Visual", go.transform, Vector3.zero);
            NoShadow(Prim(PrimitiveType.Sphere, "Wave", visual.transform, new Vector3(0f, height / 2f, 0f), new Vector3(0.7f, height, 1.6f), core));
            NoShadow(Prim(PrimitiveType.Sphere, "Rim", visual.transform, new Vector3(0f, height / 2f, 0.2f), new Vector3(1.1f, height * 1.08f, 1.2f), rim));
            for (int i = 0; i < 3; i++)
                NoShadow(Prim(PrimitiveType.Sphere, "Note", visual.transform, new Vector3(0f, height * (0.25f + i * 0.28f), -0.75f), new Vector3(0.28f, 0.22f, 0.1f), Glow("FX_WaveNote", new Color(3f, 2.8f, 1.6f))));
            Add<Shockwave>(go, so => Ref(so, "visual", visual.transform));
            SetLayerRecursive(go, Layer("Enemy"));
            return SavePrefab(go, name).GetComponent<Shockwave>();
        }

        /// <summary>
        /// Shows where something will land: a glowing bump on the floor and a thin beam of light
        /// above it (the side-view camera can't see flat marks on the floor).
        /// </summary>
        public static GameObject Warning(string name, Color hdr)
        {
            var go = new GameObject(name);
            NoShadow(Prim(PrimitiveType.Sphere, "Mark", go.transform, Vector3.zero, new Vector3(1.3f, 0.3f, 1.3f), Glow("FX_" + name, hdr * 1.4f)));
            NoShadow(Prim(PrimitiveType.Cube, "Beam", go.transform, new Vector3(0f, 6f, 0.3f), new Vector3(0.14f, 12f, 0.05f), Glow("FX_" + name + "Beam", hdr * 0.45f)));
            return SavePrefab(go, name);
        }

        // =====================================================================
        // Reward, camera, manager, post FX
        // =====================================================================

        public static Transform PowerCore(Vector3 position)
        {
            GameObject core = Models.BuildPowerCore(null, position);
            core.name = "Power Core (reward)";
            CreateLight("Core Light", core.transform, Vector3.back, LightType.Point, new Color(1f, 0.85f, 0.5f), 4f, 8f);
            return core.transform;
        }

        public static void Camera(Transform player, Color sky, float y = 4.2f, float size = 7.4f)
        {
            var go = new GameObject("Arena Camera");
            go.tag = "MainCamera";
            // Orthographic = no perspective (a flat, clean 2D view of the 3D models).
            go.transform.position = new Vector3(0f, y, -30f);
            go.transform.rotation = Quaternion.identity;
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = sky;
            go.AddComponent<AudioListener>();
            SkyBackdrop(go.transform, sky, size);
            StageShade(sky);

            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            Add<ArenaCamera>(go, so => Ref(so, "target", player));
        }

        /// <summary>
        /// A painted gradient sky behind every 2D stage, instead of the flat clear colour: a deeper zenith, a bright
        /// horizon band with faint haze, and a soft sun (or, on dark stages, a faint moon) glow. One unlit quad parented
        /// to the camera (so it rides along like an infinitely far sky), sized 1.6x the view so zoom-outs stay covered.
        /// </summary>
        private static void SkyBackdrop(Transform cam, Color sky, float size)
        {
            Shader sh = Shader.Find("BloomBeyond/SkyGradient");
            if (sh == null) return;
            float lum = sky.r * 0.3f + sky.g * 0.59f + sky.b * 0.11f;
            Color top = new Color(sky.r * 0.62f, sky.g * 0.7f, Mathf.Min(1f, sky.b * 0.9f + 0.04f));
            Color horizon = Color.Lerp(sky, new Color(1f, 0.97f, 0.92f), lum > 0.35f ? 0.42f : 0.16f);
            Color bottom = Color.Lerp(sky, horizon, 0.35f);
            Color glow = Color.Lerp(sky, new Color(1f, 0.93f, 0.8f), 0.6f) * (lum > 0.35f ? 0.75f : 0.22f);
            string key = $"Sky_{Mathf.RoundToInt(sky.r * 255):X2}{Mathf.RoundToInt(sky.g * 255):X2}{Mathf.RoundToInt(sky.b * 255):X2}";
            Material m = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Art/Materials/{key}.mat");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, $"{Root}/Art/Materials/{key}.mat"); }
            m.shader = sh;
            m.SetColor("_Top", top);
            m.SetColor("_Horizon", horizon);
            m.SetColor("_Bottom", bottom);
            m.SetFloat("_HorizonY", 0.43f);
            m.SetFloat("_HorizonWidth", 0.2f);
            m.SetColor("_Glow", glow);
            m.SetVector("_GlowPos", new Vector4(0.72f, 0.7f, 0f, 0f));
            m.SetFloat("_GlowSize", 0.3f);
            m.SetFloat("_Haze", lum > 0.35f ? 0.05f : 0.03f);
            EditorUtility.SetDirty(m);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Sky Backdrop";
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(cam, false);
            q.transform.localPosition = new Vector3(0f, 0f, 185f);   // Just inside the 200 m far plane.
            float h = size * 2f * 1.6f;
            q.transform.localScale = new Vector3(h * 1.78f, h, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>
        /// A soft shadow over the stage's front face: transparent at the floor line, fading to a dark tint of the sky
        /// over ~4 m and staying there. Grounds the stage so its front stops reading as a flat painted band.
        /// </summary>
        private static void StageShade(Color sky)
        {
            Shader sh = Shader.Find("BloomBeyond/VerticalShade");
            if (sh == null) return;
            // Bright open-sky stages (cloud floors) get a light, sky-tinted shade; dark stages a deep one.
            float lum = sky.r * 0.3f + sky.g * 0.59f + sky.b * 0.11f;
            bool bright = lum > 0.35f;
            string key = bright ? $"Stage_FrontShade_{Mathf.RoundToInt(sky.r * 255):X2}{Mathf.RoundToInt(sky.g * 255):X2}{Mathf.RoundToInt(sky.b * 255):X2}" : "Stage_FrontShade";
            Material m = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Art/Materials/{key}.mat");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, $"{Root}/Art/Materials/{key}.mat"); }
            m.shader = sh;
            m.SetColor("_Color", bright ? new Color(sky.r * 0.45f, sky.g * 0.5f, sky.b * 0.65f, 0.3f) : new Color(0.05f, 0.04f, 0.07f, 0.72f));
            m.SetFloat("_Power", 1.3f);
            m.SetFloat("_Ramp", 0.33f);
            EditorUtility.SetDirty(m);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Stage Front Shade";
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.position = new Vector3(0f, -0.4f - 5.8f, -4.5f);   // Top edge at y -0.4, 11.6 m tall.
            q.transform.localScale = new Vector3(400f, 11.6f, 1f);   // Long scrolling gauntlets never reach its ends.
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>
        /// A soft additive god ray: brightest at 'top', fading out along its length, with feathered sides. Tilt leans
        /// it (degrees, + leans the bottom to the right). Several overlapping ones read as light pouring through a gap.
        /// </summary>
        public static GameObject LightShaft(Transform parent, Vector3 top, float width, float length, float tilt, Color color, float strength = 0.22f)
        {
            Shader sh = Shader.Find("BloomBeyond/VerticalShade");
            if (sh == null) return null;
            string key = $"Shaft_{Mathf.RoundToInt(color.r * 255):X2}{Mathf.RoundToInt(color.g * 255):X2}{Mathf.RoundToInt(color.b * 255):X2}_{Mathf.RoundToInt(strength * 100)}";
            Material m = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Art/Materials/{key}.mat");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, $"{Root}/Art/Materials/{key}.mat"); }
            m.shader = sh;
            m.SetColor("_Color", new Color(color.r, color.g, color.b, strength));
            m.SetFloat("_Power", 1.6f);
            m.SetFloat("_Ramp", 1f);
            m.SetFloat("_SoftSides", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            EditorUtility.SetDirty(m);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Light Shaft";
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            // Flipped (Z 180) so the quad's bright end (uv.y = 0) sits at the top; pivot moved so 'top' is the top edge.
            Quaternion rot = Quaternion.Euler(0f, 0f, 180f + tilt);
            q.transform.position = top + rot * new Vector3(0f, length / 2f, 0f);
            q.transform.rotation = rot;
            q.transform.localScale = new Vector3(width, length, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q;
        }

        /// <summary>
        /// A spread of god rays across the stage (x -16..16 around xCenter), behind the fight plane at depth 'z'. 'lean' tilts them
        /// (+ = bottoms to the right). fromBelow flips them into heat / glow rising off lava or a lit floor.
        /// </summary>
        public static void Shafts(Transform parent, int seed, Color color, float lean, int count, float strength, float z = 9f, bool fromBelow = false, float xCenter = 0f)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float x = xCenter + Mathf.Lerp(-16f, 16f, (i + 0.5f) / count) + (float)(rng.NextDouble() - 0.5) * 3f;
                float w = 1.8f + (float)rng.NextDouble() * 2.6f;
                float len = 14f + (float)rng.NextDouble() * 6f;
                float s = strength * (0.6f + (float)rng.NextDouble() * 0.6f);
                float tilt = lean + (float)(rng.NextDouble() - 0.5) * 6f;
                if (fromBelow) LightShaft(parent, new Vector3(x, -1f, z), w, len * 0.6f, 180f + tilt, color, s);
                else LightShaft(parent, new Vector3(x, 13.5f, z), w, len, tilt, color, s);
            }
        }

        public static ArenaManager Manager(string levelId, PlayerController2D player, Combat.Boss boss, Transform core, Vector3 coreTarget, bool grantDash = false)
        {
            LevelInfo info = Levels.Get(levelId);
            var manager = new GameObject("Arena Manager");
            return Add<ArenaManager>(manager, so =>
            {
                Prop(so, "levelId").stringValue = levelId;
                Prop(so, "levelTitle").stringValue = $"{info.Label}  ·  {info.Title.ToUpperInvariant()}";
                Prop(so, "rewardTitle").stringValue = info.RewardText;
                Prop(so, "grantDash").boolValue = grantDash;
                Ref(so, "player", player);
                Ref(so, "boss", boss);
                Ref(so, "powerCore", core);
                Ref(so, "powerCoreTarget", Empty("Power Core Target", manager.transform, coreTarget).transform);
            });
        }

        public static void Save(UnityEngine.SceneManagement.Scene scene, string path)
        {
            // Round off every cylinder and give islands / pads / stones a hand-made outline (see OrganicGround),
            // then lay the biome's Blender kit around it (see EnvironmentDresser), which follows those outlines.
            int rounded = OrganicGround.Apply();
            int bevelled = BevelCubes.Apply();
            Debug.Log($"[Bloom Beyond] {System.IO.Path.GetFileNameWithoutExtension(path)}: rounded / reshaped {rounded} shapes, bevelled {bevelled} boxes");
            EnvironmentDresser.Dress(System.IO.Path.GetFileNameWithoutExtension(path));
            int batched = StaticBatcher.Apply(out int shadowless);
            Debug.Log($"[Bloom Beyond] {System.IO.Path.GetFileNameWithoutExtension(path)}: static-batched {batched} renderers, {shadowless} tiny props without shadows");
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
