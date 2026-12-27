using System.Collections.Generic;
using UnityEngine;
using static BloomBeyond.EditorTools.Kit;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Code-built models for Chapter 2 (the Verdant Reach): its four bosses, the Verdant Seed, and Corvus as a
    /// friendly NPC. Same style as Models.cs: soft primitives, a few glowing parts. Each boss returns the renderers
    /// that glow brighter when it's angry (VerdantBoss swaps their material), so its tells read from across the arena.
    /// Models face +Z (the arena's boss body turns them toward the player).
    /// </summary>
    internal static class Chapter2Models
    {
        public struct BossParts
        {
            public Renderer[] Mood;
            public Material Calm, Angry;
        }

        private static Renderer R(GameObject go) => go.GetComponent<Renderer>();

        // =====================================================================
        // 2-1  Captain Clawdette: a hermit crab in a spiral shell, with a tricorn hat and one huge claw
        // =====================================================================

        public static BossParts BuildClawdette(Transform p)
        {
            Material shell = Mat("Crab_Shell", new Color(0.95f, 0.62f, 0.5f), 0.55f);
            Material shellDark = Mat("Crab_ShellDark", new Color(0.62f, 0.32f, 0.3f), 0.5f);
            Material body = Mat("Crab_Body", new Color(0.92f, 0.32f, 0.25f), 0.45f);
            Material claw = Mat("Crab_Claw", new Color(0.98f, 0.42f, 0.3f), 0.55f);
            Material hat = Mat("Crab_Hat", new Color(0.12f, 0.1f, 0.14f), 0.3f);
            Material gold = Mat("Alien_Gold", new Color(1f, 0.8f, 0.35f), 0.8f, new Color(0.3f, 0.2f, 0.03f), 1f);
            Material eye = Mat("Alien_Eye", new Color(0.02f, 0.02f, 0.03f), 0.95f);
            Material calm = Glow("Crab_PearlCalm", new Color(0.8f, 1.8f, 2.4f));
            Material angry = Glow("Crab_PearlAngry", new Color(3f, 1f, 0.6f));

            // The sculpted crab (Blender: Kit_Reef "Boss" Clawdette); only the three mood pearls stay primitives,
            // set on the shell's back surface (ray-cast in Blender).
            GameObject sculpt = EnvironmentDresser.PlaceKitPiece("Reef", "Boss", 0, p, p.position, 0f, 1f);
            if (sculpt != null)
            {
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(sculpt, 0);   // It moves with the boss: never batched.
                sculpt.name = "Clawdette (sculpt)";
                sculpt.transform.localPosition = Vector3.zero;
                sculpt.transform.localRotation = Quaternion.identity;
                sculpt.transform.localScale = Vector3.one;
                var moodS = new List<Renderer>();
                Vector3[] pearls = { new Vector3(-0.45f, 1.0f, -1.47f), new Vector3(0f, 1.35f, -1.51f), new Vector3(0.45f, 1.0f, -1.39f) };
                foreach (Vector3 pp in pearls)
                    moodS.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Shell Pearl", p, pp, Vector3.one * 0.26f, calm))));
                return new BossParts { Mood = moodS.ToArray(), Calm = calm, Angry = angry };
            }

            // The spiral shell: shrinking spheres winding up behind her.
            for (int i = 0; i < 6; i++)
            {
                float a = i * 0.9f, s = 1.9f - i * 0.24f;
                Prim(PrimitiveType.Sphere, "Shell", p, new Vector3(Mathf.Sin(a) * 0.25f, 0.55f + i * 0.28f, -0.45f - Mathf.Cos(a) * 0.2f), new Vector3(s, s * 0.9f, s), i % 2 == 0 ? shell : shellDark);
            }
            var mood = new List<Renderer>();
            for (int i = 0; i < 3; i++)   // Pearls set into the shell: they glow her mood.
                mood.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Shell Pearl", p, new Vector3(-0.55f + i * 0.55f, 1.0f + i * 0.35f, -1.1f + i * 0.1f), Vector3.one * 0.28f, calm))));

            Prim(PrimitiveType.Sphere, "Body", p, new Vector3(0f, 0.55f, 0.35f), new Vector3(1.4f, 0.9f, 1.1f), body);
            for (int s = -1; s <= 1; s += 2)
            {
                // Eye stalks.
                Rot(Prim(PrimitiveType.Capsule, "Eye Stalk", p, new Vector3(s * 0.25f, 1.15f, 0.7f), new Vector3(0.1f, 0.25f, 0.1f), body), 0f, 0f, s * -12f);
                Prim(PrimitiveType.Sphere, "Eye", p, new Vector3(s * 0.3f, 1.45f, 0.75f), Vector3.one * 0.24f, Mat("Crab_EyeWhite", new Color(0.95f, 0.95f, 0.92f), 0.4f));
                Prim(PrimitiveType.Sphere, "Pupil", p, new Vector3(s * 0.3f, 1.45f, 0.86f), Vector3.one * 0.12f, eye);
                // Walking legs.
                for (int k = 0; k < 3; k++)
                    Rot(Prim(PrimitiveType.Capsule, "Leg", p, new Vector3(s * (0.65f + k * 0.12f), 0.25f, 0.55f - k * 0.3f), new Vector3(0.12f, 0.35f, 0.12f), claw), 0f, 0f, s * 50f);
            }
            // One huge claw (right) and a small one (left).
            var big = Empty("Big Claw", p, new Vector3(0.95f, 0.75f, 0.75f)).transform;
            Prim(PrimitiveType.Sphere, "Claw Palm", big, Vector3.zero, new Vector3(0.9f, 0.65f, 0.75f), claw);
            Rot(Prim(PrimitiveType.Sphere, "Claw Pincer Top", big, new Vector3(0.1f, 0.3f, 0.45f), new Vector3(0.45f, 0.25f, 0.7f), claw), -20f, 0f, 0f);
            Rot(Prim(PrimitiveType.Sphere, "Claw Pincer Bottom", big, new Vector3(0.1f, -0.15f, 0.45f), new Vector3(0.4f, 0.2f, 0.6f), claw), 15f, 0f, 0f);
            Prim(PrimitiveType.Sphere, "Small Claw", p, new Vector3(-0.8f, 0.7f, 0.75f), new Vector3(0.45f, 0.35f, 0.4f), claw);
            // The captain's tricorn hat with a gold trim and a skull-shell badge.
            Prim(PrimitiveType.Cylinder, "Hat Brim", p, new Vector3(0f, 1.75f, 0.35f), new Vector3(1.2f, 0.04f, 0.9f), hat);
            Prim(PrimitiveType.Sphere, "Hat Crown", p, new Vector3(0f, 1.9f, 0.35f), new Vector3(0.8f, 0.45f, 0.65f), hat);
            Prim(PrimitiveType.Cylinder, "Hat Trim", p, new Vector3(0f, 1.79f, 0.35f), new Vector3(1.22f, 0.02f, 0.92f), gold);
            NoShadow(Prim(PrimitiveType.Sphere, "Hat Badge", p, new Vector3(0f, 1.95f, 0.68f), new Vector3(0.18f, 0.18f, 0.05f), gold));
            return new BossParts { Mood = mood.ToArray(), Calm = calm, Angry = angry };
        }

        // =====================================================================
        // 2-2  Rimefang: a big frost wolf with an ice-crystal mane
        // =====================================================================

        public static BossParts BuildRimefang(Transform p)
        {
            Material fur = Mat("Wolf_Fur", new Color(0.82f, 0.88f, 0.95f), 0.25f);
            Material furDark = Mat("Wolf_FurDark", new Color(0.45f, 0.52f, 0.66f), 0.25f);
            Material nose = Mat("Wolf_Nose", new Color(0.1f, 0.1f, 0.14f), 0.6f);
            Material calm = Glow("Wolf_IceCalm", new Color(0.8f, 1.6f, 3f));
            Material angry = Glow("Wolf_IceAngry", new Color(2.2f, 2.8f, 3.4f));

            // The sculpted wolf (Blender: Kit_Frost "Boss" Rimefang); the glowing eyes and ice mane stay primitives
            // so his anger still flares them.
            GameObject sculpt = EnvironmentDresser.PlaceKitPiece("Frost", "Boss", 0, p, p.position, 0f, 1f);
            if (sculpt != null)
            {
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(sculpt, 0);   // It moves with the boss: never batched.
                sculpt.name = "Rimefang (sculpt)";
                sculpt.transform.localPosition = Vector3.zero;
                sculpt.transform.localRotation = Quaternion.identity;
                sculpt.transform.localScale = Vector3.one;
                var moodS = new List<Renderer>();
                for (int s = -1; s <= 1; s += 2)
                    moodS.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Eye", p, new Vector3(s * 0.2f, 1.85f, 1.5f), new Vector3(0.14f, 0.1f, 0.08f), calm))));
                for (int i = 0; i < 7; i++)
                    moodS.Add(R(NoShadow(Rot(Prim(PrimitiveType.Cube, "Ice Crystal", p, new Vector3(0f, 1.48f + Mathf.Sin(i * 0.7f) * 0.1f, 0.75f - i * 0.27f),
                        new Vector3(0.16f, 0.55f - i * 0.04f, 0.16f), calm), -30f, 45f, 0f))));
                return new BossParts { Mood = moodS.ToArray(), Calm = calm, Angry = angry };
            }

            Prim(PrimitiveType.Capsule, "Torso", p, new Vector3(0f, 0.95f, -0.1f), new Vector3(1.05f, 0.95f, 1.05f), fur);
            Rot(p.GetChild(p.childCount - 1).gameObject, 90f, 0f, 0f);
            Prim(PrimitiveType.Sphere, "Chest", p, new Vector3(0f, 1.05f, 0.75f), new Vector3(1.0f, 1.05f, 0.9f), fur);
            Prim(PrimitiveType.Sphere, "Head", p, new Vector3(0f, 1.75f, 1.15f), new Vector3(0.85f, 0.75f, 0.85f), fur);
            Prim(PrimitiveType.Sphere, "Snout", p, new Vector3(0f, 1.6f, 1.6f), new Vector3(0.45f, 0.38f, 0.6f), furDark);
            Prim(PrimitiveType.Sphere, "Nose", p, new Vector3(0f, 1.7f, 1.9f), Vector3.one * 0.15f, nose);
            var mood = new List<Renderer>();
            for (int s = -1; s <= 1; s += 2)
            {
                Rot(Prim(PrimitiveType.Cube, "Ear", p, new Vector3(s * 0.28f, 2.15f, 1.05f), new Vector3(0.22f, 0.32f, 0.12f), furDark), 0f, 0f, s * -15f + 45f);
                mood.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Eye", p, new Vector3(s * 0.2f, 1.85f, 1.5f), new Vector3(0.14f, 0.1f, 0.08f), calm))));
                for (int k = -1; k <= 1; k += 2)
                    Prim(PrimitiveType.Capsule, "Leg", p, new Vector3(s * 0.35f, 0.4f, k * 0.55f + 0.1f), new Vector3(0.28f, 0.42f, 0.28f), k > 0 ? fur : furDark);
            }
            // Ice-crystal mane along the back (it flares when angry).
            for (int i = 0; i < 6; i++)
                mood.Add(R(NoShadow(Rot(Prim(PrimitiveType.Cube, "Ice Crystal", p, new Vector3(0f, 1.55f + Mathf.Sin(i * 0.6f) * 0.12f, 0.7f - i * 0.32f),
                    new Vector3(0.16f, 0.5f - i * 0.04f, 0.16f), calm), -25f, 45f, 0f))));
            Rot(Prim(PrimitiveType.Capsule, "Tail", p, new Vector3(0f, 1.1f, -1.05f), new Vector3(0.3f, 0.5f, 0.3f), fur), -55f, 0f, 0f);
            return new BossParts { Mood = mood.ToArray(), Calm = calm, Angry = angry };
        }

        // =====================================================================
        // 2-3  Tick-Tock: a brass clockwork mantis with scythe arms and a clock-face back
        // =====================================================================

        public static BossParts BuildTickTock(Transform p)
        {
            Material brass = Mat("Mantis_Brass", new Color(0.85f, 0.62f, 0.25f), 0.85f, null, 0.9f);
            Material copper = Mat("Mantis_Copper", new Color(0.62f, 0.32f, 0.2f), 0.75f, null, 0.8f);
            Material steel = Mat("Mantis_Steel", new Color(0.72f, 0.74f, 0.8f), 0.85f, null, 1f);
            Material face = Mat("Mantis_ClockFace", new Color(0.96f, 0.93f, 0.82f), 0.4f);
            Material wing = Glow("Mantis_Wing", new Color(0.9f, 1.3f, 1.5f));
            Material calm = Glow("Mantis_EyeCalm", new Color(0.6f, 2.4f, 1.4f));
            Material angry = Glow("Mantis_EyeAngry", new Color(3.2f, 0.8f, 0.4f));

            // The sculpted mantis (Blender: Kit_Clock "Boss" TickTock); the glowing eyes and glassy wings stay primitives.
            GameObject sculpt = EnvironmentDresser.PlaceKitPiece("Clock", "Boss", 0, p, p.position, 0f, 1f);
            if (sculpt != null)
            {
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(sculpt, 0);   // It moves with the boss: never batched.
                sculpt.name = "Tick-Tock (sculpt)";
                sculpt.transform.localPosition = Vector3.zero;
                sculpt.transform.localRotation = Quaternion.identity;
                sculpt.transform.localScale = Vector3.one;
                var moodS = new List<Renderer>();
                for (int s = -1; s <= 1; s += 2)
                {
                    moodS.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Eye", p, new Vector3(s * 0.27f, 2.02f, 0.62f), new Vector3(0.24f, 0.28f, 0.22f), calm))));
                    NoShadow(Rot(Prim(PrimitiveType.Sphere, "Wing", p, new Vector3(s * 0.5f, 1.35f, -0.55f), new Vector3(0.5f, 0.05f, 1.4f), wing), 10f, s * 15f, s * 25f));
                }
                return new BossParts { Mood = moodS.ToArray(), Calm = calm, Angry = angry };
            }

            Rot(Prim(PrimitiveType.Capsule, "Abdomen", p, new Vector3(0f, 0.7f, -0.7f), new Vector3(0.7f, 0.85f, 0.7f), brass), 70f, 0f, 0f);
            Rot(Prim(PrimitiveType.Capsule, "Thorax", p, new Vector3(0f, 1.25f, 0.15f), new Vector3(0.45f, 0.6f, 0.45f), copper), -20f, 0f, 0f);
            Prim(PrimitiveType.Sphere, "Head", p, new Vector3(0f, 1.95f, 0.45f), new Vector3(0.6f, 0.45f, 0.5f), brass);
            var mood = new List<Renderer>();
            for (int s = -1; s <= 1; s += 2)
            {
                mood.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Eye", p, new Vector3(s * 0.28f, 2.0f, 0.55f), new Vector3(0.24f, 0.28f, 0.22f), calm))));
                Rot(Prim(PrimitiveType.Cylinder, "Antenna", p, new Vector3(s * 0.15f, 2.45f, 0.4f), new Vector3(0.03f, 0.3f, 0.03f), steel), -20f, 0f, s * 20f);
                // Scythe arms: upper arm, then the blade.
                var arm = Empty(s < 0 ? "Scythe Left" : "Scythe Right", p, new Vector3(s * 0.3f, 1.4f, 0.55f)).transform;
                Rot(Prim(PrimitiveType.Capsule, "Upper Arm", arm, new Vector3(0f, 0.15f, 0.25f), new Vector3(0.14f, 0.35f, 0.14f), copper), 60f, 0f, 0f);
                Rot(Prim(PrimitiveType.Cube, "Blade", arm, new Vector3(0f, -0.15f, 0.65f), new Vector3(0.06f, 0.9f, 0.22f), steel), -25f, 0f, 0f);
                // Legs and glassy wings.
                for (int k = 0; k < 2; k++)
                    Rot(Prim(PrimitiveType.Capsule, "Leg", p, new Vector3(s * 0.4f, 0.35f, -0.3f - k * 0.5f), new Vector3(0.08f, 0.4f, 0.08f), copper), 0f, 0f, s * 30f);
                NoShadow(Rot(Prim(PrimitiveType.Sphere, "Wing", p, new Vector3(s * 0.55f, 1.35f, -0.6f), new Vector3(0.5f, 0.05f, 1.4f), wing), 10f, s * 15f, s * 25f));
            }
            // The clock face on its back, with two hands.
            var clock = Empty("Clock", p, new Vector3(0f, 1.25f, -0.55f)).transform;
            Rot(Prim(PrimitiveType.Cylinder, "Clock Face", clock, Vector3.zero, new Vector3(0.75f, 0.04f, 0.75f), face), 90f, 0f, 0f);
            Rot(Prim(PrimitiveType.Cylinder, "Clock Rim", clock, new Vector3(0f, 0f, 0.01f), new Vector3(0.82f, 0.03f, 0.82f), brass), 90f, 0f, 0f);
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Hour Hand", clock, new Vector3(0f, 0.1f, -0.06f), new Vector3(0.04f, 0.22f, 0.02f), steel), 0f, 0f, 30f));
            NoShadow(Rot(Prim(PrimitiveType.Cube, "Minute Hand", clock, new Vector3(0.08f, 0f, -0.06f), new Vector3(0.03f, 0.32f, 0.02f), steel), 0f, 0f, -70f));
            for (int i = 0; i < 6; i++)   // Gear teeth around the clock.
            {
                float a = i / 6f * Mathf.PI * 2f;
                Prim(PrimitiveType.Cube, "Gear Tooth", clock, new Vector3(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.45f, 0.02f), new Vector3(0.1f, 0.1f, 0.05f), brass);
            }
            return new BossParts { Mood = mood.ToArray(), Calm = calm, Angry = angry };
        }

        // =====================================================================
        // Finale  The Wilt King: a robed figure of dry bark on a throne of thorns, with a crown of dead branches
        // =====================================================================

        public static BossParts BuildWiltKing(Transform p)
        {
            Material bark = Mat("Wilt_Bark", new Color(0.35f, 0.26f, 0.2f), 0.2f);
            Material robe = Mat("Wilt_Robe", new Color(0.32f, 0.22f, 0.35f), 0.35f);
            Material robeTrim = Mat("Wilt_RobeTrim", new Color(0.55f, 0.48f, 0.28f), 0.6f, null, 0.5f);
            Material thorn = Mat("Wilt_Thorn", new Color(0.2f, 0.16f, 0.12f), 0.3f);
            Material leaf = Mat("Wilt_DeadLeaf", new Color(0.62f, 0.45f, 0.2f), 0.2f);
            Material calm = Glow("Wilt_HeartCalm", new Color(1.2f, 2.6f, 0.8f));
            Material angry = Glow("Wilt_HeartAngry", new Color(3f, 1.2f, 0.4f));

            // The sculpted body (Blender: Kit_Crown "Boss" WiltKing): tattered robe, root ribcage, bark mask, thorn
            // pauldrons, root arms with claw twigs, antler crown. Only the glowing mood parts stay primitives, sitting in
            // the ribcage and the eye sockets the model leaves for them.
            GameObject sculpt = EnvironmentDresser.PlaceKitPiece("Crown", "Boss", 0, p, p.position, 0f, 1f);
            if (sculpt != null)
            {
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(sculpt, 0);   // It moves with the boss: never batched.
                sculpt.name = "Wilt King (sculpt)";
                sculpt.transform.localPosition = Vector3.zero;
                sculpt.transform.localRotation = Quaternion.identity;
                sculpt.transform.localScale = Vector3.one;
                var moodS = new List<Renderer>();
                moodS.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Stolen Heart-Light", p, new Vector3(0f, 1.95f, 0.45f), Vector3.one * 0.35f, calm))));
                for (int s = -1; s <= 1; s += 2)
                    moodS.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Eye", p, new Vector3(s * 0.15f, 2.68f, 0.42f), new Vector3(0.12f, 0.08f, 0.06f), calm))));
                return new BossParts { Mood = moodS.ToArray(), Calm = calm, Angry = angry };
            }

            // Fallback (no kit): the robe as stacked, widening cylinders (it floats, so no feet).
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Cylinder, "Robe", p, new Vector3(0f, 0.3f + i * 0.4f, 0f), new Vector3(1.6f - i * 0.25f, 0.22f, 1.4f - i * 0.22f), i % 2 == 0 ? robe : robeTrim);
            Prim(PrimitiveType.Sphere, "Chest", p, new Vector3(0f, 1.9f, 0.05f), new Vector3(1.0f, 0.9f, 0.8f), bark);
            Prim(PrimitiveType.Sphere, "Head", p, new Vector3(0f, 2.6f, 0.15f), new Vector3(0.65f, 0.75f, 0.6f), bark);
            var mood = new List<Renderer>();
            mood.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Stolen Heart-Light", p, new Vector3(0f, 1.95f, 0.45f), Vector3.one * 0.35f, calm))));
            for (int s = -1; s <= 1; s += 2)
            {
                mood.Add(R(NoShadow(Prim(PrimitiveType.Sphere, "Eye", p, new Vector3(s * 0.15f, 2.68f, 0.42f), new Vector3(0.12f, 0.08f, 0.06f), calm))));
                // Long branch arms.
                Rot(Prim(PrimitiveType.Capsule, "Arm", p, new Vector3(s * 0.7f, 1.75f, 0.15f), new Vector3(0.18f, 0.55f, 0.18f), bark), 0f, 0f, s * 55f);
                Rot(Prim(PrimitiveType.Capsule, "Finger Twig", p, new Vector3(s * 1.15f, 1.35f, 0.25f), new Vector3(0.06f, 0.25f, 0.06f), thorn), 0f, 0f, s * 20f);
            }
            // The crown of dead branches and a few clinging brown leaves.
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                Rot(Prim(PrimitiveType.Cube, "Crown Branch", p, new Vector3(Mathf.Cos(a) * 0.28f, 3.1f, 0.15f + Mathf.Sin(a) * 0.25f), new Vector3(0.06f, 0.4f + (i % 2) * 0.2f, 0.06f), thorn),
                    Mathf.Sin(a) * 20f, 0f, -Mathf.Cos(a) * 20f);
                if (i % 2 == 0) NoShadow(Rot(Prim(PrimitiveType.Sphere, "Dead Leaf", p, new Vector3(Mathf.Cos(a) * 0.35f, 3.3f, 0.15f + Mathf.Sin(a) * 0.3f), new Vector3(0.16f, 0.03f, 0.1f), leaf), 0f, a * Mathf.Rad2Deg, 30f));
            }
            // Thorns spiking out of the robe.
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Rot(Prim(PrimitiveType.Cube, "Thorn", p, new Vector3(Mathf.Cos(a) * 0.75f, 0.45f, Mathf.Sin(a) * 0.65f), new Vector3(0.06f, 0.35f, 0.06f), thorn), Mathf.Sin(a) * 50f, 0f, -Mathf.Cos(a) * 50f);
            }
            return new BossParts { Mood = mood.ToArray(), Calm = calm, Angry = angry };
        }

        // =====================================================================
        // Props and friends
        // =====================================================================

        /// <summary>A Verdant Seed: a glowing green seed wrapped in two leaves.</summary>
        public static GameObject BuildVerdantSeed(Transform parent, Vector3 localPos, float scale = 1f)
        {
            var root = Empty("Verdant Seed", parent, localPos);
            root.transform.localScale = Vector3.one * scale;
            Material seed = Glow("Verdant_Seed", new Color(1.2f, 2.8f, 0.9f));
            Material leaf = Mat("Verdant_Leaf", new Color(0.35f, 0.75f, 0.35f), 0.4f);
            NoShadow(Prim(PrimitiveType.Sphere, "Seed", root.transform, Vector3.zero, new Vector3(0.5f, 0.7f, 0.5f), seed));
            for (int s = -1; s <= 1; s += 2)
                Rot(Prim(PrimitiveType.Sphere, "Leaf", root.transform, new Vector3(s * 0.3f, 0.3f, 0f), new Vector3(0.5f, 0.08f, 0.25f), leaf), 0f, 0f, s * -35f);
            return root;
        }

        /// <summary>Corvus, cloak back on but hood down: a friend now. Tall, dark feathers, gold eyes.</summary>
        public static GameObject BuildCorvus(Transform parent, Vector3 localPos, float yaw, float scale = 1f)
        {
            var root = Empty("Corvus", parent, localPos, yaw);
            root.transform.localScale = Vector3.one * scale;
            Material cloak = Mat("Corvus_Cloak", new Color(0.12f, 0.12f, 0.2f), 0.3f);
            Material feather = Mat("Corvus_Feather", new Color(0.08f, 0.08f, 0.12f), 0.5f);
            Material beak = Mat("Corvus_Beak", new Color(0.85f, 0.65f, 0.25f), 0.6f);
            Material eye = Glow("Corvus_Eye", new Color(2.6f, 2f, 0.5f));
            Prim(PrimitiveType.Cylinder, "Cloak", root.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.8f, 0.6f, 0.7f), cloak);
            Prim(PrimitiveType.Sphere, "Shoulders", root.transform, new Vector3(0f, 1.2f, 0f), new Vector3(0.8f, 0.5f, 0.6f), cloak);
            Prim(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 1.6f, 0.05f), new Vector3(0.45f, 0.45f, 0.45f), feather);
            Rot(Prim(PrimitiveType.Cube, "Beak", root.transform, new Vector3(0f, 1.57f, 0.32f), new Vector3(0.12f, 0.1f, 0.3f), beak), 10f, 45f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                NoShadow(Prim(PrimitiveType.Sphere, "Eye", root.transform, new Vector3(s * 0.12f, 1.66f, 0.2f), Vector3.one * 0.07f, eye));
                Rot(Prim(PrimitiveType.Cube, "Crest Feather", root.transform, new Vector3(s * 0.06f, 1.9f, -0.05f), new Vector3(0.05f, 0.25f, 0.05f), feather), -20f, 0f, s * 15f);
            }
            return root;
        }
    }
}
