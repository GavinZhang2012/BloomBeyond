using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// A layered anime power-up aura, built from code (no textures):
    ///   outer flames  - sharp tapered tongues licking upward around the body, in the energy color, behind the hero
    ///   inner flames  - thinner white-hot tongues hugging the body (the bright inner edge)
    ///   sparks        - fast energy streaks rising past the hero, in front
    ///   wind ring     - flat pulsing rings + dust blown outward along the floor at the feet
    ///   light         - a flickering point light that tints the floor and the hero
    /// Put it on a child of the player at the feet. Turn it on/off with SetActive; drive its size with Power.
    /// Its color is the player's energy color (ImpactFx.SetEnergy, chosen on PlayerCombat in the Inspector).
    /// </summary>
    public class DbzAura : MonoBehaviour
    {
        [Tooltip("0.5 = calm, 1 = powering up, 2 = ultimate.")]
        [SerializeField, Range(0f, 2.5f)] private float power = 1f;
        [SerializeField] private float bodyHeight = 1.7f;
        [SerializeField] private float bodyWidth = 0.7f;

        public float Power { get => power; set => power = Mathf.Max(0f, value); }

        private class Flame { public LineRenderer Line; public Vector2 Base; public float Age, Life, Length, Width, Sway, Phase, Rise; }
        private class Streak { public LineRenderer Line; public Vector2 Pos; public float Age, Life, Speed, Length; }

        private Flame[] outer, inner;
        private Streak[] sparks, wind;
        private LineRenderer[] rings;
        private Light glow;
        private float shown;   // Smoothed power, so it swells in instead of popping.
        private bool built;

        private void Awake() => Build();

        private void Build()
        {
            if (built || ImpactFx.GlowMaterial == null) return;
            built = true;
            outer = MakeFlames("Outer Flame", 28, 0.7f);
            inner = MakeFlames("Inner Flame", 18, 0.35f);
            sparks = MakeStreaks("Spark", 12, -0.4f, ImpactFx.GlowMaterial);
            wind = MakeStreaks("Wind", 10, -0.2f, ImpactFx.GlowMaterial);
            rings = new LineRenderer[2];
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = FxKit.Line("Wind Ring", transform, 28);
                rings[i].loop = true;
                rings[i].transform.localPosition = new Vector3(0f, 0.04f, 0.05f);
            }
            var lightGo = new GameObject("Aura Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, bodyHeight * 0.55f, -1.2f);
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
        }

        private static Gradient flameFade;
        private static Gradient FlameFade
        {
            get
            {
                if (flameFade != null) return flameFade;
                flameFade = new Gradient();
                flameFade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                                  new[] { new GradientAlphaKey(0.45f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
                return flameFade;
            }
        }

        private Flame[] MakeFlames(string name, int count, float z)
        {
            var list = new Flame[count];
            for (int i = 0; i < count; i++)
            {
                LineRenderer l = FxKit.Line(name, transform, 5);
                l.transform.localPosition = new Vector3(0f, 0f, z);
                l.widthCurve = FxKit.Tongue;
                l.colorGradient = FlameFade;   // Soft at the root, solid in the body, fading out at the sharp tip.
                list[i] = new Flame { Line = l, Age = Random.value, Life = 0.01f };   // Expired: respawns staggered.
            }
            return list;
        }

        private Streak[] MakeStreaks(string name, int count, float z, Material mat)
        {
            var list = new Streak[count];
            for (int i = 0; i < count; i++)
            {
                LineRenderer l = FxKit.Line(name, transform, 2, mat);
                l.transform.localPosition = new Vector3(0f, 0f, z);
                l.widthCurve = FxKit.Tongue;
                list[i] = new Streak { Line = l, Age = 1f, Life = Random.Range(0.05f, 0.3f) };
            }
            return list;
        }

        private void OnEnable()
        {
            Build();
            shown = 0.2f;   // Flares up from small every time it's switched on.
        }

        private void Update()
        {
            if (!built) return;
            float dt = Time.deltaTime;
            shown = Mathf.MoveTowards(shown, power, 5f * Time.unscaledDeltaTime);
            Color deep = ImpactFx.Accent, hot = ImpactFx.HotAccent;
            float p = Mathf.Max(0.05f, shown);

            foreach (Flame f in outer) TickFlame(f, dt, p, bodyWidth, 1f, deep);
            foreach (Flame f in inner) TickFlame(f, dt, p, bodyWidth * 0.62f, 0.6f, Color.Lerp(hot, ImpactFx.WhiteHot, 0.55f));
            foreach (Streak s in sparks) TickSpark(s, dt, p, hot);
            foreach (Streak s in wind) TickWind(s, dt, p, deep);

            for (int i = 0; i < rings.Length; i++)
            {
                float k = Mathf.Repeat(Time.time * (1.8f + p * 0.6f) + i * 0.5f, 1f);
                float r = Mathf.Lerp(0.4f, 1.3f + p * 0.6f, FxKit.EaseOut(k));
                int n = rings[i].positionCount;
                for (int j = 0; j < n; j++)
                {
                    float a = j / (float)n * Mathf.PI * 2f;
                    rings[i].SetPosition(j, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.16f, 0f));   // Flat: lies on the floor.
                }
                rings[i].widthMultiplier = 0.09f * (1f - k) * Mathf.Min(1f, p);
                FxKit.Tint(rings[i], hot);
            }

            // Light: flickers like a flame, brighter with power.
            Color lc = hot / Mathf.Max(hot.r, Mathf.Max(hot.g, hot.b));
            glow.color = lc;
            glow.range = 3.5f + p * 1.5f;
            glow.intensity = (2f + p * 2.5f) * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 18f, 0.5f));
        }

        private void TickFlame(Flame f, float dt, float p, float width, float sizeScale, Color c)
        {
            f.Age += dt;
            if (f.Age >= f.Life) Respawn(f, p, width, sizeScale);
            float k = f.Age / f.Life;
            // Grow fast, then shrink to a point while rising: a licking flame.
            float len = f.Length * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * (0.6f + 0.4f * p);
            Vector2 b = f.Base + Vector2.up * (f.Rise * k);
            int n = f.Line.positionCount;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float sway = Mathf.Sin(f.Phase + Time.time * 14f + t * 3f) * f.Sway * t;
                // Tongues lean inward toward the head, so the whole aura reads as one flame shape.
                float lean = -Mathf.Sign(f.Base.x) * t * t * len * 0.15f;
                f.Line.SetPosition(i, new Vector3(b.x + sway + lean, b.y + t * len, 0f));
            }
            f.Line.widthMultiplier = f.Width * (1f - k * 0.5f) * Mathf.Min(1f, p * 1.4f);
            FxKit.Tint(f.Line, c);
        }

        private void Respawn(Flame f, float p, float width, float sizeScale)
        {
            f.Age = 0f;
            f.Life = Random.Range(0.18f, 0.34f);
            // Mostly on the silhouette's edges, from the feet up to the shoulders.
            float side = Random.value < 0.5f ? -1f : 1f;
            float y = Random.Range(0f, bodyHeight * 0.85f);
            float bulge = Mathf.Sin(Mathf.Clamp01(y / bodyHeight + 0.15f) * Mathf.PI);   // Widest at the chest.
            float x = side * width * (0.55f + 0.45f * bulge) * Random.Range(0.7f, 1.05f) * (0.9f + 0.15f * p);
            f.Base = new Vector2(x, y);
            float high = 0.6f + y / bodyHeight;   // Top flames are the tallest: the classic spiky crown.
            f.Length = Random.Range(0.55f, 0.95f) * high * sizeScale * (0.8f + 0.5f * p);
            f.Width = Random.Range(0.08f, 0.17f) * sizeScale * (0.8f + 0.3f * p);   // Thin, sharp wisps.
            f.Rise = Random.Range(0.3f, 0.7f) * (0.7f + 0.4f * p);
            f.Sway = Random.Range(0.04f, 0.12f);
            f.Phase = Random.Range(0f, 10f);
        }

        private void TickSpark(Streak s, float dt, float p, Color c)
        {
            s.Age += dt;
            if (s.Age >= s.Life)
            {
                s.Age = 0f;
                s.Life = Random.Range(0.2f, 0.4f);
                s.Pos = new Vector2(Random.Range(-bodyWidth, bodyWidth) * 1.2f, Random.Range(-0.1f, bodyHeight * 0.6f));
                s.Speed = Random.Range(5f, 9f) * (0.7f + 0.3f * p);
                s.Length = Random.Range(0.25f, 0.5f);
            }
            s.Pos += Vector2.up * (s.Speed * dt);
            float k = s.Age / s.Life;
            // Tip first (Tongue tapers to the end), so the bright head leads and the tail fades below it.
            s.Line.SetPosition(0, s.Pos);
            s.Line.SetPosition(1, s.Pos - Vector2.up * s.Length);
            s.Line.widthMultiplier = 0.05f * (1f - k) * Mathf.Min(1f, p);
            FxKit.Tint(s.Line, Color.Lerp(c, ImpactFx.WhiteHot, 0.4f));
        }

        private void TickWind(Streak s, float dt, float p, Color c)
        {
            s.Age += dt;
            if (s.Age >= s.Life)
            {
                s.Age = 0f;
                s.Life = Random.Range(0.18f, 0.32f);
                float side = Random.value < 0.5f ? -1f : 1f;
                s.Pos = new Vector2(side * Random.Range(0.2f, 0.6f), Random.Range(0.02f, 0.25f));
                s.Speed = side * Random.Range(6f, 11f) * (0.7f + 0.3f * p);   // Blown out sideways along the floor.
                s.Length = Random.Range(0.3f, 0.7f);
            }
            s.Pos += Vector2.right * (s.Speed * dt);
            float k = s.Age / s.Life;
            float dir = Mathf.Sign(s.Speed);
            s.Line.SetPosition(0, s.Pos);
            s.Line.SetPosition(1, s.Pos - Vector2.right * (dir * s.Length));
            s.Line.widthMultiplier = 0.04f * (1f - k) * Mathf.Min(1f, p);
            FxKit.Tint(s.Line, c * 0.8f);
        }
    }
}
