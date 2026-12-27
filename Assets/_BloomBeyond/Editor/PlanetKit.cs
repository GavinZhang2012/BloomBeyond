using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BloomBeyond.Core;
using BloomBeyond.Explore;
using BloomBeyond.Interaction;
using BloomBeyond.UI;
using BloomBeyond.World;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Building blocks for the third-person planet stages: solid ground (with 3D colliders,
    /// unlike Kit.Prim), coins and star-shards (each with a unique saved ID), NPCs, the player rig
    /// and camera, the landed ship, boss gates, checkpoints, hazards and objective props.
    /// Units: meters. The player jumps about 2.3 m high and about 4.5 m far.
    /// </summary>
    internal static class PlanetKit
    {
        private static string levelId;
        private static int coinCount, shardCount;
        private static GameObject coinPop, shardPop, rockBreak;

        public static int Coins => coinCount;
        public static int Shards => shardCount;

        public static void Begin(string id)
        {
            levelId = id;
            coinCount = 0;
            shardCount = 0;
            coinPop = ArenaKit.Pop("CoinPop", new Color(2.4f, 1.8f, 0.5f), 10, 2.5f, 0.18f);
            shardPop = ArenaKit.Pop("ShardPop", new Color(1.8f, 1.4f, 2.8f), 24, 3.5f, 0.25f);
            rockBreak = ArenaKit.Pop("RockBreak", new Color(1.6f, 0.9f, 0.5f), 30, 6f, 0.4f);
        }

        // =====================================================================
        // Solid geometry
        // =====================================================================

        /// <summary>A primitive you can stand on / bump into (keeps a 3D collider).</summary>
        public static GameObject Solid(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            GameObject go = Prim(type, name, parent, pos, scale, mat);
            go.transform.localRotation = Quaternion.Euler(euler);
            if (type == PrimitiveType.Cube) go.AddComponent<BoxCollider>();
            else go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            return go;
        }

        /// <summary>A round flat platform whose TOP is at 'top'.</summary>
        public static GameObject Disc(string name, Transform parent, Vector3 top, float radius, float thickness, Material mat)
        {
            return Solid(PrimitiveType.Cylinder, name, parent, top - Vector3.up * (thickness / 2f), new Vector3(radius * 2f, thickness / 2f, radius * 2f), mat);
        }

        /// <summary>A box platform whose TOP is at 'top'.</summary>
        public static GameObject Block(string name, Transform parent, Vector3 top, Vector3 size, Material mat, float yaw = 0f)
        {
            return Solid(PrimitiveType.Cube, name, parent, top - Vector3.up * (size.y / 2f), size, mat, new Vector3(0f, yaw, 0f));
        }

        /// <summary>An island: a walkable disc on top of a rounded rock (the rock is decor).</summary>
        public static GameObject Island(string name, Transform parent, Vector3 top, float radius, Material topMat, Material rockMat, float depth = 0.6f)
        {
            GameObject disc = Disc(name, parent, top, radius, depth, topMat);
            if (rockMat != null)
                NoShadow(Prim(PrimitiveType.Sphere, "Underside", parent, top + Vector3.down * (radius * 0.45f), new Vector3(radius * 1.95f, radius * 0.9f, radius * 1.95f), rockMat));
            return disc;
        }

        /// <summary>
        /// A plank bridge between two points on its deck (deck top = their height + 0.14, clear of the island tops so
        /// the surfaces never fight). One box collider for walking; planks, side beams, posts and sagging ropes are visual.
        /// </summary>
        public static GameObject Bridge(string name, Transform parent, Vector3 from, Vector3 to, float width, Material plank, Material rope)
        {
            from.y = to.y = Mathf.Max(from.y, to.y) + 0.14f;
            Vector3 d = to - from; d.y = 0f;
            float len = d.magnitude;
            var root = Empty(name, parent, (from + to) / 2f);
            root.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, -0.12f, 0f);
            bc.size = new Vector3(width, 0.24f, len);
            Transform t = root.transform;
            int planks = Mathf.Max(2, Mathf.RoundToInt(len / 0.5f));
            for (int i = 0; i < planks; i++)
            {
                float z = -len / 2f + (i + 0.5f) * len / planks;
                var p = Prim(PrimitiveType.Cube, "Plank", t, new Vector3(((i * 37) % 5 - 2) * 0.03f, -0.07f, z), new Vector3(width * (0.94f + (i % 3) * 0.03f), 0.12f, len / planks * 0.86f), plank);
                p.transform.localRotation = Quaternion.Euler(0f, ((i * 53) % 7 - 3) * 0.8f, 0f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Cube, "Beam", t, new Vector3(s * (width / 2f - 0.08f), -0.2f, 0f), new Vector3(0.16f, 0.16f, len + 0.4f), plank);
                int posts = Mathf.Max(2, Mathf.RoundToInt(len / 3.2f) + 1);
                Vector3 prevTop = Vector3.zero;
                for (int k = 0; k < posts; k++)
                {
                    float z = -len / 2f + k * len / (posts - 1);
                    Vector3 basePos = new Vector3(s * (width / 2f + 0.05f), -0.55f, z);
                    Prim(PrimitiveType.Cylinder, "Post", t, basePos + Vector3.up * 0.75f, new Vector3(0.14f, 0.75f, 0.14f), plank);
                    Vector3 top = basePos + Vector3.up * 1.45f;
                    if (k > 0 && rope != null)
                    {
                        // Two rope segments per span, sagging 12 cm in the middle.
                        Vector3 mid = (prevTop + top) / 2f + Vector3.down * 0.12f;
                        foreach (var (a, b) in new[] { (prevTop, mid), (mid, top) })
                        {
                            var r = Prim(PrimitiveType.Cylinder, "Rope", t, (a + b) / 2f, new Vector3(0.05f, Vector3.Distance(a, b) / 2f, 0.05f), rope);
                            r.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
                            NoShadow(r);
                        }
                    }
                    prevTop = top;
                }
            }
            return root;
        }

        /// <summary>A bridge from island A's rim to island B's rim (centres + radii), overlapping each by 'inset'.</summary>
        public static GameObject BridgeBetween(string name, Transform parent, Vector3 a, float ra, Vector3 b, float rb, float width, Material plank, Material rope, float inset = 1f) =>
            Bridge(name, parent, IslandLayout.RimToward(a, ra, b, inset), IslandLayout.RimToward(b, rb, a, inset), width, plank, rope);

        /// <summary>A hand-placed hero tree from Kit_Props ("Mangrove", "Blossom", "Charred") with a trunk collider.</summary>
        public static GameObject Tree(string kind, Transform parent, Vector3 pos, float yaw, float scale = 1f)
        {
            var go = EnvironmentDresser.PlaceProp(kind, parent, pos, yaw, scale);
            if (go == null) return null;
            go.name = kind + " Tree";
            var c = go.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0f, 1.2f, 0f); c.radius = kind == "Mangrove" ? 0.45f : 0.3f; c.height = 2.4f;
            return go;
        }

        /// <summary>A hand-placed hero rock from Kit_Props ("Mossy0", "Basalt1", "Marble0"...), solid.</summary>
        public static GameObject Rock(string kind, Transform parent, Vector3 pos, float yaw, float scale = 1f)
        {
            var go = EnvironmentDresser.PlaceProp(kind, parent, pos, yaw, scale);
            if (go == null) return null;
            go.name = "Hero Rock";
            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            return go;
        }

        /// <summary>A ramp from 'from' to 'to' (both points on its top surface).</summary>
        public static GameObject Ramp(string name, Transform parent, Vector3 from, Vector3 to, float width, Material mat, float thickness = 0.4f)
        {
            Vector3 d = to - from;
            Vector3 mid = (from + to) / 2f;
            Quaternion rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            GameObject go = Prim(PrimitiveType.Cube, name, parent, mid - rot * Vector3.up * (thickness / 2f), new Vector3(width, thickness, d.magnitude), mat);
            go.transform.localRotation = rot;
            go.AddComponent<BoxCollider>();
            return go;
        }

        // =====================================================================
        // Collectibles
        // =====================================================================

        public static void Coin(Transform parent, Vector3 pos)
        {
            var root = Empty("Coin", parent, pos);
            Add<Collectible>(root, so =>
            {
                Prop(so, "starShard").boolValue = false;
                Prop(so, "id").stringValue = $"{levelId}:coin:{coinCount++}";
                Ref(so, "pickupEffect", coinPop);
            });
            var spin = Empty("Spin", root.transform, Vector3.zero);
            Add<FloatBob>(spin, so => { Prop(so, "spinDegreesPerSecond").floatValue = 160f; Prop(so, "height").floatValue = 0.1f; Prop(so, "speed").floatValue = 2.5f; });
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Disc", spin.transform, Vector3.zero, new Vector3(0.55f, 0.05f, 0.55f), Mat("Coin_Gold", new Color(1f, 0.78f, 0.25f), 0.8f, new Color(0.55f, 0.38f, 0.05f), 0.7f)), 90f, 0f, 0f));
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Leaf Stamp", spin.transform, new Vector3(0f, 0f, -0.03f), new Vector3(0.25f, 0.02f, 0.25f), Glow("Coin_Stamp", new Color(0.7f, 1.3f, 0.4f))), 90f, 0f, 0f));
            NoShadow(Rot(Prim(PrimitiveType.Cylinder, "Leaf Stamp", spin.transform, new Vector3(0f, 0f, 0.03f), new Vector3(0.25f, 0.02f, 0.25f), Glow("Coin_Stamp", new Color(0.7f, 1.3f, 0.4f))), 90f, 0f, 0f));
        }

        public static void CoinLine(Transform parent, Vector3 a, Vector3 b, int count)
        {
            for (int i = 0; i < count; i++) Coin(parent, Vector3.Lerp(a, b, count == 1 ? 0.5f : i / (float)(count - 1)));
        }

        public static void CoinRing(Transform parent, Vector3 center, float radius, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f;
                Coin(parent, center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
            }
        }

        public static void Shard(Transform parent, Vector3 pos)
        {
            var root = Empty("Star-Shard", parent, pos);
            Add<Collectible>(root, so =>
            {
                Prop(so, "starShard").boolValue = true;
                Prop(so, "id").stringValue = $"{levelId}:shard:{shardCount++}";
                Prop(so, "radius").floatValue = 1.1f;
                Ref(so, "pickupEffect", shardPop);
            });
            var spin = Empty("Spin", root.transform, Vector3.zero);
            Add<FloatBob>(spin, so => { Prop(so, "spinDegreesPerSecond").floatValue = 90f; Prop(so, "height").floatValue = 0.2f; Prop(so, "speed").floatValue = 1.8f; });
            Material m = Glow("Shard_Glow", new Color(2.2f, 1.6f, 3.2f));
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Point", spin.transform, Vector3.zero, new Vector3(0.45f, 0.45f, 0.45f), m), 45f, 0f, 45f));
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Point", spin.transform, Vector3.zero, new Vector3(0.12f, 1.0f, 0.12f), m), 0f, 0f, 0f));
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Point", spin.transform, Vector3.zero, new Vector3(1.0f, 0.12f, 0.12f), m), 0f, 0f, 0f));
            CreateLight("Shard Light", root.transform, Vector3.zero, LightType.Point, new Color(0.8f, 0.6f, 1f), 2.5f, 5f);
        }

        // =====================================================================
        // Characters
        // =====================================================================

        public static ExplorePlayer Player(Vector3 position, float yaw, float killY, Color sky)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.78f, 0f);
            cc.height = 1.5f;
            cc.radius = 0.35f;
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.05f;
            Add<PlayerInteractor>(go);

            var visual = Empty("Visual", go.transform, Vector3.zero);
            Models.BuildHero(visual.transform);
            var slash = NoShadow(Prim(PrimitiveType.Sphere, "Slash", visual.transform, new Vector3(0f, 0.85f, 0.85f), new Vector3(1.8f, 0.3f, 0.7f), Glow("FX_Slash", new Color(0.8f, 2.6f, 1.8f))));

            // The camera.
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = position + Quaternion.Euler(18f, yaw, 0f) * new Vector3(0f, 0f, -7.5f) + Vector3.up * 1.5f;
            camGo.transform.rotation = Quaternion.Euler(18f, yaw, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = sky;
            camGo.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            int playerLayer = Layer("Player");
            Add<OrbitCamera>(camGo, so =>
            {
                Ref(so, "target", go.transform);
                Prop(so, "obstacles").intValue = ~(1 << playerLayer);
            });

            var player = Add<ExplorePlayer>(go, so =>
            {
                Ref(so, "visual", visual.transform);
                Ref(so, "cameraTransform", camGo.transform);
                Ref(so, "slash", slash);
                Prop(so, "killY").floatValue = killY;
            });
            SetLayerRecursive(go, playerLayer);
            return player;
        }

        public static TalkNpc Npc(Models.Species species, Transform parent, Vector3 pos, float yaw, string speaker, Color color,
                                  string[] lines, string[] whenOpen = null, string[] whenCleared = null, bool chimes = false, float scale = 1f)
        {
            GameObject root = Models.BuildAlien(species, parent, pos, yaw, scale, speaker);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.radius = 0.45f;
            col.height = 1.3f;
            Label(root.transform, new Vector3(0f, 1.9f, 0f), speaker, color, 14f);
            return Add<TalkNpc>(root, so =>
            {
                Prop(so, "speaker").stringValue = speaker;
                Prop(so, "color").colorValue = color;
                SetStrings(so, "lines", lines);
                SetStrings(so, "linesWhenOpen", whenOpen ?? new string[0]);
                SetStrings(so, "linesWhenCleared", whenCleared ?? new string[0]);
                Prop(so, "chimes").boolValue = chimes;
            });
        }

        /// <summary>Lines an NPC says once a later level is cleared (e.g. "F": the Chapter 1 finale), and optionally after an even later one.</summary>
        public static TalkNpc Later(TalkNpc npc, string level, string[] lines, string latest = "", string[] latestLines = null)
        {
            var so = new UnityEditor.SerializedObject(npc);
            Prop(so, "laterLevel").stringValue = level;
            SetStrings(so, "linesLater", lines);
            Prop(so, "latestLevel").stringValue = latest;
            SetStrings(so, "linesLatest", latestLines ?? new string[0]);
            so.ApplyModifiedPropertiesWithoutUndo();
            return npc;
        }

        /// <summary>
        /// Gives a villager a planet-specific palette: hidden marker renderers under its body that the runtime
        /// villager rig reads (FolkAuto.VillagerStyle), so the same species can look local on every world.
        /// </summary>
        public static TalkNpc Tint(TalkNpc npc, string look, Color skin, Color cloth, Color trim)
        {
            Transform body = npc.transform.Find("Body");
            if (body == null) return npc;
            void Marker(string name, string mat, Color c)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = name;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(body, false);
                go.transform.localScale = Vector3.one * 0.01f;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = Mat("Folk_" + look + "_" + mat, c, 0.3f);
                mr.enabled = false;
            }
            Marker("Tint Skin", "Skin", skin);
            Marker("Tint Cloth", "Cloth", cloth);
            Marker("Tint Trim", "Trim", trim);
            // The placeholder body (seen only for a frame, or if the rig can't be built) takes the skin colour too.
            foreach (MeshRenderer r in body.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "Body") r.sharedMaterial = Mat("Folk_" + look + "_Skin", skin, 0.3f);
            return npc;
        }

        public static void SetStrings(UnityEditor.SerializedObject so, string prop, string[] values)
        {
            var list = Prop(so, prop);
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        public static WorldLabel Label(Transform parent, Vector3 localPos, string text, Color color, float distance)
        {
            var go = Empty("Label", parent, localPos);
            return Add<WorldLabel>(go, so =>
            {
                Prop(so, "text").stringValue = text;
                Prop(so, "color").colorValue = color;
                Prop(so, "maxDistance").floatValue = distance;
            });
        }

        // =====================================================================
        // Ship, gates, checkpoints, hazards
        // =====================================================================

        public static void Ship(Transform parent, Vector3 pos, float yaw)
        {
            var root = Empty("Your Ship", parent, pos, yaw);
            var model = Models.BuildShip(root.transform);
            model.Root.transform.localPosition = Vector3.up * 1.25f;
            model.Root.transform.localScale = Vector3.one * 1.1f;
            Material leg = Mat("Ship_Leg", new Color(0.4f, 0.42f, 0.5f), 0.5f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 60f) * Mathf.Deg2Rad;
                Rot(Prim(PrimitiveType.Cylinder, "Landing Leg", root.transform, new Vector3(Mathf.Sin(a) * 0.8f, 0.4f, Mathf.Cos(a) * 0.8f), new Vector3(0.1f, 0.45f, 0.1f), leg), 0f, 0f, 0f);
            }
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.25f, 0f);
            box.size = new Vector3(2.4f, 1.8f, 3.8f);
            root.AddComponent<ShipPad>();
            Label(root.transform, new Vector3(0f, 2.8f, 0f), "YOUR SHIP", Hud.Sky, 16f);
        }

        public static BossGate Gate(Transform parent, Vector3 pos, float yaw, string arena, string action, string sealedHint, string label, Color color)
        {
            var root = Empty("Boss Gate", parent, pos, yaw);
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.5f, 0f);
            box.size = new Vector3(3.5f, 3f, 1.5f);
            Label(root.transform, new Vector3(0f, 4.2f, 0f), label, color, 30f);
            return Add<BossGate>(root, so =>
            {
                Prop(so, "arenaScene").stringValue = arena;
                Prop(so, "action").stringValue = action;
                Prop(so, "sealedHint").stringValue = sealedHint;
            });
        }

        /// <summary>
        /// A glowing doorway into a 2D story fight (a Gauntlet scene), with a stone arch and a label.
        /// 'hideWhenDone' (a cage, a wall) disappears once that fight is won.
        /// </summary>
        public static Explore.FightDoor FightDoor(Transform parent, Vector3 pos, float yaw, string fightScene, string action, string doneFlag,
                                                  string label, Material frame, Material glow, params GameObject[] hideWhenDone)
        {
            var root = Empty("Fight Door: " + label, parent, pos, yaw);
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.5f, 0f);
            box.size = new Vector3(3f, 3f, 1.8f);
            // A crafted archway: stepped plinths, shafts with a capital, a lintel with a cornice and a keystone,
            // and a stone threshold, around a slowly swirling portal (BloomBeyond/Portal) instead of a flat lit panel.
            for (int s = -1; s <= 1; s += 2)
            {
                Block("Door Plinth", root.transform, new Vector3(s * 1.5f, 0.35f, 0f), new Vector3(0.9f, 0.35f, 0.9f), frame);
                Block("Door Post", root.transform, new Vector3(s * 1.5f, 3.2f, 0f), new Vector3(0.6f, 2.85f, 0.6f), frame);
                Block("Door Capital", root.transform, new Vector3(s * 1.5f, 3.45f, 0f), new Vector3(0.82f, 0.25f, 0.82f), frame);
            }
            Block("Door Lintel", root.transform, new Vector3(0f, 3.95f, 0f), new Vector3(3.9f, 0.5f, 0.78f), frame);
            Block("Door Cornice", root.transform, new Vector3(0f, 4.12f, 0f), new Vector3(4.2f, 0.17f, 0.92f), frame);
            Block("Door Keystone", root.transform, new Vector3(0f, 4.3f, -0.05f), new Vector3(0.6f, 0.75f, 0.9f), frame);
            Solid(PrimitiveType.Cube, "Door Threshold", root.transform, new Vector3(0f, 0.04f, 0f), new Vector3(2.6f, 0.08f, 1.3f), frame, Vector3.zero);
            Material portal = Portal(glow);
            NoShadow(Prim(PrimitiveType.Quad, "Door Glow", root.transform, new Vector3(0f, 1.75f, -0.02f), new Vector3(2.4f, 3.3f, 1f), portal));
            NoShadow(Rot(Prim(PrimitiveType.Quad, "Door Glow Back", root.transform, new Vector3(0f, 1.75f, 0.02f), new Vector3(2.4f, 3.3f, 1f), portal), 0f, 180f, 0f));
            CreateLight("Door Light", root.transform, new Vector3(0f, 2f, -1f), LightType.Point, new Color(1f, 0.8f, 0.7f), 2f, 6f);
            Label(root.transform, new Vector3(0f, 4.8f, 0f), label, Hud.Coral, 30f);
            return Add<Explore.FightDoor>(root, so =>
            {
                Prop(so, "fightScene").stringValue = fightScene;
                Prop(so, "action").stringValue = action;
                Prop(so, "doneFlag").stringValue = doneFlag;
                Refs(so, "hideWhenDone", hideWhenDone);
            });
        }

        /// <summary>A side-quest door: like a fight door, but it never goes away (rematches), and it says where it leads.</summary>
        public static Explore.FightDoor SideQuestDoor(Transform parent, Vector3 pos, float yaw, string scene, string action, string label,
                                                      Material frame, Material glow, string fightSpawn = "")
        {
            Explore.FightDoor door = FightDoor(parent, pos, yaw, scene, action, "", label, frame, glow);
            TestRoomBuilder.Set(door, so =>
            {
                Prop(so, "alwaysOpen").boolValue = true;
                Prop(so, "fightSpawn").stringValue = fightSpawn;
            });
            return door;
        }

        private static Material CageIron => Mat("Cage_Iron", new Color(0.17f, 0.18f, 0.22f), 0.55f, null, 0.6f);

        /// <summary>A see-through cage of glowing bars around something (a chime, a pedestal, a lantern) until a fight is won.</summary>
        public static GameObject Cage(Transform parent, string name, Vector3 floorCenter, float halfSize, float height, Material bars, string label = null)
        {
            var root = Empty(name, parent, floorCenter);
            for (int side = 0; side < 4; side++)
            {
                float yaw = side * 90f;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var wall = Empty("Cage Wall", root.transform, dir * halfSize, yaw);   // (Local to the cage.)
                var col = wall.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, height / 2f, 0f);
                col.size = new Vector3(halfSize * 2f + 0.3f, height, 0.3f);
                // Wrought-iron bars with finials; the planet's glow colour only on the two rails (the "sealed" magic),
                // so a cage reads as a crafted object instead of a box of neon tubes.
                int n = Mathf.Max(3, Mathf.RoundToInt(halfSize * 2f / 0.6f));
                for (int i = 0; i < n; i++)   // (The corner bar belongs to the next wall.)
                {
                    float x = -halfSize + i * (halfSize * 2f / n);
                    Prim(PrimitiveType.Cylinder, "Bar", wall.transform, new Vector3(x, height / 2f, 0f), new Vector3(0.08f, height / 2f, 0.08f), CageIron);
                    NoShadow(Prim(PrimitiveType.Sphere, "Finial", wall.transform, new Vector3(x, height + 0.16f, 0f), new Vector3(0.15f, 0.22f, 0.15f), CageIron));
                }
                NoShadow(Prim(PrimitiveType.Cube, "Rail", wall.transform, new Vector3(0f, height - 0.05f, 0f), new Vector3(halfSize * 2f + 0.16f, 0.1f, 0.1f), bars));
                NoShadow(Prim(PrimitiveType.Cube, "Rail Low", wall.transform, new Vector3(0f, 0.18f, 0f), new Vector3(halfSize * 2f + 0.16f, 0.08f, 0.08f), bars));
                Prim(PrimitiveType.Cube, "Rail Iron", wall.transform, new Vector3(0f, height * 0.55f, 0f), new Vector3(halfSize * 2f + 0.1f, 0.07f, 0.12f), CageIron);
            }
            if (label != null) Label(root.transform, Vector3.up * (height + 0.9f), label, Hud.Coral, 18f);
            return root;
        }

        /// <summary>Where you come back onto the planet after a story fight (the fight's exit door names this id).</summary>
        public static void ReturnSpawn(Transform parent, string id, Vector3 pos, float yaw) =>
            Add<Explore.ExploreSpawn>(Empty("Spawn: " + id, parent, pos, yaw), so => Prop(so, "id").stringValue = id);

        public static void Checkpoint(Transform parent, Vector3 pos, float yaw)
        {
            var root = Empty("Checkpoint", parent, pos, yaw);
            Material stem = Mat("Flower_Stem", new Color(0.3f, 0.6f, 0.32f), 0.2f);
            Material budDim = Mat("Checkpoint_Bud", new Color(0.55f, 0.6f, 0.5f), 0.3f);
            Material budLit = Glow("Checkpoint_Lit", new Color(0.6f, 2.6f, 1.6f));
            Prim(PrimitiveType.Cylinder, "Stem", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.1f, 0.5f, 0.1f), stem);
            Rot(Prim(PrimitiveType.Sphere, "Leaf", root.transform, new Vector3(0.18f, 0.35f, 0f), new Vector3(0.35f, 0.06f, 0.16f), stem), 0f, 0f, 30f);
            Rot(Prim(PrimitiveType.Sphere, "Leaf", root.transform, new Vector3(-0.18f, 0.55f, 0f), new Vector3(0.35f, 0.06f, 0.16f), stem), 0f, 0f, -30f);
            var bud = NoShadow(Prim(PrimitiveType.Sphere, "Bud", root.transform, new Vector3(0f, 1.1f, 0f), new Vector3(0.35f, 0.45f, 0.35f), budDim));
            Light glow = CreateLight("Glow", root.transform, new Vector3(0f, 1.2f, 0f), LightType.Point, new Color(0.5f, 1f, 0.75f), 2f, 5f);
            Add<Explore.Checkpoint>(root, so =>
            {
                Ref(so, "bud", bud.GetComponent<Renderer>());
                Ref(so, "litMaterial", budLit);
                Ref(so, "glow", glow);
            });
        }

        /// <summary>An invisible trigger box: touching it sends you back to the last checkpoint.</summary>
        public static void Hazard(Transform parent, Vector3 center, Vector3 size, string message)
        {
            var go = Empty("Hazard", parent, center);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            Add<Explore.Hazard>(go, so => Prop(so, "message").stringValue = message);
        }

        public static PlanetStage Stage(string id, string objective, int required, string openMessage, ExplorePlayer player,
                                        GameObject[] hideWhenOpen, GameObject[] showWhenOpen, string[] arrival)
        {
            var go = new GameObject("Planet Stage");
            return Add<PlanetStage>(go, so =>
            {
                Prop(so, "levelId").stringValue = id;
                Prop(so, "objectiveText").stringValue = objective;
                Prop(so, "required").intValue = required;
                Prop(so, "openMessage").stringValue = openMessage;
                Ref(so, "player", player);
                Refs(so, "hideWhenOpen", hideWhenOpen);
                Refs(so, "showWhenOpen", showWhenOpen);
                Prop(so, "arrivalSpeaker").stringValue = "PIP (ship AI)";
                SetStrings(so, "arrivalLines", arrival ?? new string[0]);
            });
        }

        // =====================================================================
        // Objective props
        // =====================================================================

        public static GameObject Lantern(Transform parent, Vector3 pos)
        {
            var root = Empty("Stolen Lantern", parent, pos);
            Add<QuestPickup>(root, so => Prop(so, "message").stringValue = "Lantern found!");
            var spin = Empty("Spin", root.transform, Vector3.zero);
            Add<FloatBob>(spin, so => { Prop(so, "spinDegreesPerSecond").floatValue = 40f; Prop(so, "height").floatValue = 0.15f; });
            Material frame = Mat("Marsh_Post", new Color(0.3f, 0.24f, 0.2f), 0.2f);
            Material glow = Glow("Toad_StolenLantern", new Color(2.6f, 1.5f, 0.5f));
            NoShadow(Prim(PrimitiveType.Sphere, "Light", spin.transform, Vector3.zero, new Vector3(0.45f, 0.55f, 0.45f), glow));
            Prim(PrimitiveType.Cylinder, "Cap", spin.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.38f, 0.05f, 0.38f), frame);
            Prim(PrimitiveType.Cylinder, "Base", spin.transform, new Vector3(0f, -0.32f, 0f), new Vector3(0.38f, 0.05f, 0.38f), frame);
            Prim(PrimitiveType.Cylinder, "Handle", spin.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.05f, 0.1f, 0.05f), frame);
            CreateLight("Lantern Light", root.transform, Vector3.zero, LightType.Point, new Color(1f, 0.7f, 0.35f), 3f, 6f);
            Label(root.transform, new Vector3(0f, 1f, 0f), "Stolen lantern", Hud.Gold, 14f);
            return root;
        }

        public static GameObject Boulder(Transform parent, Vector3 pos, float size, string label = "Cracked boulder", string saveId = null)
        {
            var root = Empty("Cracked Boulder", parent, pos);
            var col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, size * 0.45f, 0f);
            col.radius = size * 0.5f;
            var visual = Empty("Visual", root.transform, Vector3.zero);
            // The sculpted cracked boulder (Kit_Props); the sphere-and-strips look only as a fallback.
            GameObject model = EnvironmentDresser.PlaceProp("CrackedBoulder", visual.transform, Vector3.zero, pos.x * 31f + pos.z * 7f, 1f, isStatic: false);
            if (model != null)
            {
                model.name = "Rock";
                model.transform.localScale = new Vector3(size, size * 1.2f, size);
            }
            else
            {
                Material rock = Mat("Cinder_Boulder", new Color(0.4f, 0.28f, 0.24f), 0.2f);
                Material crack = Glow("Cinder_Crack", new Color(3f, 1f, 0.2f));
                Prim(PrimitiveType.Sphere, "Rock", visual.transform, new Vector3(0f, size * 0.45f, 0f), new Vector3(size, size * 0.92f, size), rock);
                for (int i = 0; i < 5; i++)
                    NoShadow(Rot(Prim(PrimitiveType.Cube, "Crack", visual.transform, Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, size * 0.5f, -size * 0.47f),
                        new Vector3(0.1f, size * 0.55f, 0.06f), crack), 0f, i * 72f, 15f - i * 9f));
            }
            Add<Breakable>(root, so =>
            {
                Prop(so, "hits").intValue = 3;
                Ref(so, "visual", visual.transform);
                Ref(so, "breakEffect", rockBreak);
                if (saveId != null) Prop(so, "saveId").stringValue = saveId;
            });
            Label(root.transform, new Vector3(0f, size + 0.6f, 0f), label + "  (E to smash)", Hud.Coral, 14f);
            return root;
        }

        public static GameObject WindChime(Transform parent, Vector3 pos, float yaw, float[] melody)
        {
            var root = Empty("Wind Chime", parent, pos, yaw);
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.6f, 0f);
            col.size = new Vector3(2.2f, 3f, 1.2f);
            Material wood = Mat("Ring_Stone", new Color(0.78f, 0.76f, 0.85f), 0.3f);
            Material bell = Mat("Chime_Bell", new Color(0.75f, 0.78f, 0.85f), 0.8f, null, 1f);
            Material lit = Glow("Chime_Lit", new Color(2.6f, 2.2f, 0.8f));
            for (int s = -1; s <= 1; s += 2)
                Prim(PrimitiveType.Cylinder, "Post", root.transform, new Vector3(s * 0.95f, 1.5f, 0f), new Vector3(0.18f, 1.5f, 0.18f), wood);
            Prim(PrimitiveType.Cube, "Beam", root.transform, new Vector3(0f, 3.05f, 0f), new Vector3(2.4f, 0.2f, 0.35f), wood);
            var swing = Empty("Swing", root.transform, new Vector3(0f, 2.95f, 0f));
            var bells = new Renderer[3];
            for (int i = 0; i < 3; i++)
            {
                float len = 0.35f + i * 0.12f;
                var b = Prim(PrimitiveType.Cylinder, "Bell", swing.transform, new Vector3(-0.45f + i * 0.45f, -0.3f - len, 0f), new Vector3(0.18f, len, 0.18f), bell);
                bells[i] = b.GetComponent<Renderer>();
            }
            Light glow = CreateLight("Chime Glow", root.transform, new Vector3(0f, 2f, -0.6f), LightType.Point, new Color(1f, 0.9f, 0.5f), 3f, 7f);
            Add<Chime>(root, so =>
            {
                var m = Prop(so, "melody");
                m.arraySize = melody.Length;
                for (int i = 0; i < melody.Length; i++) m.GetArrayElementAtIndex(i).floatValue = melody[i];
                Refs(so, "bells", bells);
                Ref(so, "litMaterial", lit);
                Ref(so, "glow", glow);
                Ref(so, "swing", swing.transform);
            });
            Label(root.transform, new Vector3(0f, 3.8f, 0f), "Wind chime  (E to ring)", Hud.Gold, 16f);
            return root;
        }

        public static GameObject Pedestal(Transform parent, Vector3 pos)
        {
            var root = Empty("Core Pedestal", parent, pos);
            Material crystal = Mat("Hollow_Crystal", new Color(0.45f, 0.35f, 0.75f), 0.9f, new Color(0.2f, 0.1f, 0.4f));
            Material dark = Mat("Hollow_Floor", new Color(0.14f, 0.1f, 0.2f), 0.6f);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.radius = 0.7f;
            col.height = 1.6f;
            Prim(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0f, 0.2f, 0f), new Vector3(1.6f, 0.2f, 1.6f), dark);
            Prim(PrimitiveType.Cylinder, "Column", root.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.7f, 0.8f), crystal);
            Prim(PrimitiveType.Cylinder, "Top", root.transform, new Vector3(0f, 1.65f, 0f), new Vector3(1.2f, 0.08f, 1.2f), dark);
            GameObject core = Models.BuildPowerCore(root.transform, new Vector3(0f, 2.5f, 0f), 0.7f);
            Light glow = CreateLight("Core Glow", root.transform, new Vector3(0f, 2.5f, 0f), LightType.Point, new Color(1f, 0.85f, 0.5f), 4f, 8f);
            Add<CorePedestal>(root, so =>
            {
                Ref(so, "coreVisual", core);
                Ref(so, "glow", glow);
            });
            Label(root.transform, new Vector3(0f, 3.5f, 0f), "Core pedestal", Hud.Gold, 14f);
            return root;
        }

        public static void Volume(string name, Look look) => GlobalVolume(name, look);
    }
}
