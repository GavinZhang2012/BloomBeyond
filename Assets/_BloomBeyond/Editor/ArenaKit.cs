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

            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            Add<ArenaCamera>(go, so => Ref(so, "target", player));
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
            Debug.Log($"[Bloom Beyond] {System.IO.Path.GetFileNameWithoutExtension(path)}: rounded / reshaped {rounded} shapes");
            EnvironmentDresser.Dress(System.IO.Path.GetFileNameWithoutExtension(path));
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
