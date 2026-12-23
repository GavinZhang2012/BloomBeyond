using System;              // For "Action" (used by our event).
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;    // Lets us write PlantData instead of BloomBeyond.Data.PlantData.
using BloomBeyond.Interaction;
using BloomBeyond.Save;
using BloomBeyond.UI;

namespace BloomBeyond.Farming
{
    public enum PotState
    {
        Empty,
        Growing,
        ReadyToHarvest,
    }

    /// <summary>How happy the plant is right now. Drives growth speed and sparkles.</summary>
    public enum GrowthCondition
    {
        Paused,   // A need is way off. Growth stops, but the plant NEVER dies.
        Normal,   // Close enough (each need within 1 step). Grows at 1x.
        Ideal,    // Exact match. Grows at 2x, sparkles, may drop a bonus seed.
    }

    /// <summary>What you get back from harvesting.</summary>
    public struct HarvestResult
    {
        public PlantKey Plant;
        public bool GotBonusSeed;
    }

    // A MonoBehaviour is a component you attach to a GameObject. In Godot terms it's the
    // script attached to a Node, except a Unity GameObject can hold MANY components
    // (Transform, Collider, PlanterPot...). ", IInteractable" means "this also fulfils that contract".
    public class PlanterPot : MonoBehaviour, IInteractable
    {
        // ---------------- Inspector settings ----------------

        [Tooltip("Unique id for the save file (set by the scene builder).")]
        [SerializeField] private string potId = "pot";

        [Header("Environment")]
        [Tooltip("Light this pot receives. Change it with the lamp switch, or let Smart Lights do it.")]
        [SerializeField] private LightLevel lightLevel = LightLevel.Normal;

        [Header("Water")]
        [Tooltip("Current water, in droplets (0-3).")]
        [SerializeField, Range(0f, MaxWater)] private float waterAmount = 0f;
        [SerializeField] private float waterPerSplash = 1f;
        [Tooltip("Droplets lost per minute while a plant is in the pot.")]
        [SerializeField, Min(0f)] private float waterDrainPerMinute = 1f;

        [Header("Visuals")]
        [Tooltip("Where the plant model spawns. If empty, one is created automatically.")]
        [SerializeField] private Transform plantAnchor;
        [SerializeField] private ParticleSystem sparkleEffect;   // Optional.
        [SerializeField, Range(0.01f, 1f)] private float seedlingScale = 0.15f;

        [Header("Grow Lamp (optional)")]
        [Tooltip("A Light whose color/brightness shows this pot's light level.")]
        [SerializeField] private Light growLight;
        [Tooltip("A glowing lamp mesh that is tinted to match.")]
        [SerializeField] private Renderer lampPanel;
        [Tooltip("Lamp brightness per light level. HDRP uses real-world units: spot lights are in LUMENS " +
                 "(a household bulb is ~800 lm), so these numbers are big on purpose.")]
        [SerializeField, Min(0f)] private float dimLampIntensity = 400f;
        [SerializeField, Min(0f)] private float normalLampIntensity = 1800f;
        [SerializeField, Min(0f)] private float brightLampIntensity = 6000f;

        [Header("Rewards")]
        [SerializeField, Min(0)] private int plantingXP = 1;

        [Header("Debug (right-click the component header to use the test buttons)")]
        [SerializeField] private PlantData debugSeed;

        // ---------------- Constants & runtime state ----------------

        private const float MaxWater = 3f;
        private const float IdealSpeedMultiplier = 2f;

        // "{ get; private set; }" = anyone can READ it, only this script can WRITE it.
        public PotState State { get; private set; } = PotState.Empty;
        public PlantData CurrentPlant { get; private set; }
        public Mutation CurrentMutation { get; private set; }
        public PlantKey CurrentKey => new PlantKey(CurrentPlant, CurrentMutation);
        public float GrowthProgress { get; private set; }   // 0 = seed, 1 = fully grown.
        public GrowthCondition Condition { get; private set; } = GrowthCondition.Paused;

        public string PotId => potId;
        public LightLevel LightLevel => lightLevel;
        /// <summary>Droplets shown above the pot (0-3). 2.3 water shows as 3 droplets.</summary>
        public int WaterDroplets => Mathf.CeilToInt(waterAmount - 0.001f);
        public bool IsWaterFull => waterAmount >= MaxWater - 0.01f;

        private static bool HasAutoWaterers => Game.Instance != null && Game.Instance.Upgrades.HasAutoWaterers;
        private static bool HasSmartLights => Game.Instance != null && Game.Instance.Upgrades.HasSmartLights;
        private static bool HasGoldenCan => Game.Instance != null && Game.Instance.Upgrades.HasTool(ToolIds.GoldenCan);

        private GameObject spawnedModel;
        private float idealGrowthProgress;   // How much of the growth happened in Ideal conditions.
        private MaterialPropertyBlock lampBlock;

        // ---------------- Events (Godot signals) ----------------
        // Godot:  signal state_changed(pot)        emit_signal("state_changed", self)
        // Unity:  event Action<PlanterPot> ...      StateChanged?.Invoke(this);
        // "?." means "only call it if someone is listening" (otherwise it would crash).
        public event Action<PlanterPot> StateChanged;

        // ---------------- Unity lifecycle ----------------

        // Awake runs once when the object is created. Like _ready(), but use Awake for
        // setting up THIS object and Start for talking to OTHER objects.
        private void Awake()
        {
            if (plantAnchor == null)
            {
                // Make an empty child GameObject (like adding a Node3D child in Godot).
                plantAnchor = new GameObject("PlantAnchor").transform;
                plantAnchor.SetParent(transform, worldPositionStays: false);
                plantAnchor.localPosition = new Vector3(0f, 0.5f, 0f);
            }
            ApplyGrowLamp();
        }

        // OnValidate runs in the EDITOR whenever you change a value in the Inspector,
        // so changing Light Level instantly recolors the lamp, even outside Play Mode.
        private void OnValidate() => ApplyGrowLamp();

        // Update runs every frame = _process(delta). Time.deltaTime = delta.
        private void Update()
        {
            if (State != PotState.Growing) return;

            // Upgrades: Smart Lights match the lamp to the plant, Auto-Waterers top it up.
            if (HasSmartLights && lightLevel != CurrentPlant.IdealLight) SetLightLevel(CurrentPlant.IdealLight);
            if (HasAutoWaterers && WaterDroplets < (int)CurrentPlant.IdealWater) waterAmount = (int)CurrentPlant.IdealWater;

            // Water slowly evaporates while a plant is in the pot. When it runs out the
            // plant just PAUSES. Nothing is ever lost (non-punishing rule).
            waterAmount = Mathf.Max(0f, waterAmount - (waterDrainPerMinute / 60f) * Time.deltaTime);

            SetCondition(EvaluateCondition());
            if (Condition == GrowthCondition.Paused) return;

            float speed = (Condition == GrowthCondition.Ideal) ? IdealSpeedMultiplier : 1f;
            float step = (Time.deltaTime / CurrentPlant.GrowthTime) * speed;

            GrowthProgress = Mathf.Min(GrowthProgress + step, 1f);
            if (Condition == GrowthCondition.Ideal) idealGrowthProgress += step;

            UpdateVisualScale();

            if (GrowthProgress >= 1f) BecomeReady();
        }

        // ---------------- Core actions ----------------

        /// <summary>Plant a seed. Returns false if the pot is already in use.</summary>
        public bool TryPlant(PlantKey seed)
        {
            if (!seed.IsValid || seed.Plant.IsStarSeed || State != PotState.Empty) return false;

            CurrentPlant = seed.Plant;
            CurrentMutation = seed.Mutation;
            GrowthProgress = 0f;
            idealGrowthProgress = 0f;
            State = PotState.Growing;
            SpawnModel();

            if (HasSmartLights) SetLightLevel(CurrentPlant.IdealLight);
            UpdateVisualScale();
            SetCondition(EvaluateCondition());
            StateChanged?.Invoke(this);
            return true;
        }

        /// <summary>Add one splash of water (max 3 droplets).</summary>
        public void Water()
        {
            waterAmount = Mathf.Min(waterAmount + waterPerSplash, MaxWater);
            if (State == PotState.Growing) SetCondition(EvaluateCondition());
            StateChanged?.Invoke(this);
        }

        /// <summary>
        /// Harvest a fully grown plant. "out" is how C# hands back a second result:
        ///   if (pot.TryHarvest(out HarvestResult result)) { ... use result ... }
        /// </summary>
        public bool TryHarvest(out HarvestResult result)
        {
            result = default;
            if (State != PotState.ReadyToHarvest) return false;

            // Bonus seed only if at least half the growth happened in Ideal conditions.
            // "UnityEngine.Random" in full because System also has a Random class.
            bool earnedBonusRoll = idealGrowthProgress >= 0.5f;
            result.Plant = CurrentKey;
            result.GotBonusSeed = earnedBonusRoll && UnityEngine.Random.value < CurrentPlant.BonusSeedChance;

            ClearPot();
            return true;
        }

        /// <summary>Change the light this pot receives (lamp switch / Smart Lights).</summary>
        public void SetLightLevel(LightLevel newLevel)
        {
            lightLevel = newLevel;
            ApplyGrowLamp();
            if (State == PotState.Growing) SetCondition(EvaluateCondition());
            StateChanged?.Invoke(this);
        }

        public void CycleLightLevel() => SetLightLevel((LightLevel)(((int)lightLevel + 1) % 3));

        // ---------------- IInteractable (what happens when the player presses E) ----------------

        public string GetPrompt(PlayerInteractor player)
        {
            switch (State)
            {
                case PotState.Empty:
                    if (!player.Inventory.HasSelectedSeed) return "Empty pot. Buy or breed some seeds first";
                    PlantKey seed = player.Inventory.SelectedSeed;
                    if (seed.Plant.IsStarSeed) return "The Star-Seed belongs at the Hollow Core pedestal";
                    int count = player.Inventory.GetSeedCount(seed);
                    return $"[E] Plant {seed.DisplayName}   ({count} seed{(count == 1 ? "" : "s")})   Scroll: other seed";

                case PotState.Growing:
                    if (HasAutoWaterers) return $"{CurrentKey.DisplayName} {GrowthProgress:P0}   (Auto-Waterer on)";
                    if (HasGoldenCan && WaterDroplets != (int)CurrentPlant.IdealWater && WaterDroplets < (int)CurrentPlant.IdealWater)
                        return $"[E] Golden Can: water to {(int)CurrentPlant.IdealWater} droplets";
                    return IsWaterFull
                        ? $"Growing... {GrowthProgress:P0}   (water is full)"
                        : $"[E] Water   ({WaterDroplets}/3 droplets)";

                case PotState.ReadyToHarvest:
                    return $"[E] Harvest {CurrentKey.DisplayName}";
            }
            return null;
        }

        public void Interact(PlayerInteractor player)
        {
            var inventory = player.Inventory;

            switch (State)
            {
                case PotState.Empty:
                    if (!inventory.HasSelectedSeed) { Sfx.Play(SfxType.Error); break; }
                    PlantKey seed = inventory.SelectedSeed;
                    if (seed.Plant.IsStarSeed) { Hud.Toast("The Star-Seed must be planted at the Hollow Core.", Hud.Lavender); break; }
                    if (inventory.TryTakeSeed(seed) && TryPlant(seed))
                    {
                        player.Progress.AddXP(plantingXP);
                        Sfx.Play(SfxType.Plant);
                        Hud.Toast($"Planted {seed.DisplayName}. It likes {CurrentPlant.IdealLight} light and {(int)CurrentPlant.IdealWater} drops.");
                    }
                    break;

                case PotState.Growing:
                    if (HasAutoWaterers) break;
                    if (HasGoldenCan && WaterDroplets < (int)CurrentPlant.IdealWater)
                    {
                        waterAmount = (int)CurrentPlant.IdealWater;
                        SetCondition(EvaluateCondition());
                        Sfx.Play(SfxType.Water);
                    }
                    else if (!IsWaterFull)
                    {
                        Water();
                        Sfx.Play(SfxType.Water);
                    }
                    break;

                case PotState.ReadyToHarvest:
                    if (TryHarvest(out HarvestResult result))
                    {
                        PlantKey key = result.Plant;
                        bool isNew = inventory.AddHarvest(key);
                        int xp = key.Plant.HarvestXP * (key.Mutation == Mutation.None ? 1 : 2);
                        player.Progress.AddXP(xp);
                        Sfx.Play(SfxType.Harvest);
                        Hud.Toast($"Harvested {key.DisplayName}!  +{xp} XP", Hud.Mint);

                        if (isNew)
                        {
                            Sfx.Play(SfxType.Discovery);
                            Hud.Toast($"New Seed-Dex entry: {key.DisplayName}", Hud.Gold);
                        }
                        if (result.GotBonusSeed)
                        {
                            // Bonus seeds are always normal: mutations only come from breeding.
                            inventory.AddSeeds(new PlantKey(key.Plant), 1);
                            Hud.Toast($"Bonus {key.Plant.PlantName} seed dropped!", Hud.Gold);
                        }
                    }
                    break;
            }
        }

        // ---------------- Save / Load ----------------

        public PotSave Capture() => new PotSave
        {
            id = potId,
            plant = CurrentPlant != null ? CurrentPlant.Id : "",
            mutation = (int)CurrentMutation,
            progress = GrowthProgress,
            idealProgress = idealGrowthProgress,
            water = waterAmount,
            light = (int)lightLevel,
        };

        public void Restore(PotSave s)
        {
            ClearPot();
            waterAmount = Mathf.Clamp(s.water, 0f, MaxWater);
            SetLightLevel((LightLevel)Mathf.Clamp(s.light, 0, 2));

            PlantData plant = string.IsNullOrEmpty(s.plant) ? null : Game.Db.FindPlant(s.plant);
            if (plant == null) return;

            TryPlant(new PlantKey(plant, (Mutation)s.mutation));
            GrowthProgress = Mathf.Clamp01(s.progress);
            idealGrowthProgress = s.idealProgress;
            UpdateVisualScale();
            if (GrowthProgress >= 1f) BecomeReady();
        }

        // ---------------- Internal helpers ----------------

        private void BecomeReady()
        {
            State = PotState.ReadyToHarvest;
            SetSparkle(true);   // Ready plants sparkle to say "pick me!"
            StateChanged?.Invoke(this);
        }

        private void SpawnModel()
        {
            if (CurrentPlant.PlantModelPrefab == null) return;
            // Instantiate = Godot's packed_scene.instantiate() + add_child() in one call.
            spawnedModel = Instantiate(CurrentPlant.PlantModelPrefab, plantAnchor);
            spawnedModel.transform.localPosition = Vector3.zero;
            spawnedModel.transform.localRotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            PlantVisual.Apply(spawnedModel, CurrentMutation);
        }

        private GrowthCondition EvaluateCondition()
        {
            if (CurrentPlant == null || WaterDroplets == 0) return GrowthCondition.Paused;

            // Casting an enum to (int) gives its number, so we can measure "how many steps off".
            int lightDiff = Mathf.Abs((int)lightLevel - (int)CurrentPlant.IdealLight);
            int waterDiff = Mathf.Abs(WaterDroplets - (int)CurrentPlant.IdealWater);

            if (lightDiff >= 2 || waterDiff >= 2) return GrowthCondition.Paused;
            if (lightDiff == 0 && waterDiff == 0) return GrowthCondition.Ideal;
            return GrowthCondition.Normal;
        }

        private void SetCondition(GrowthCondition newCondition)
        {
            if (newCondition == Condition) return;   // Only react to actual changes.
            Condition = newCondition;
            SetSparkle(Condition == GrowthCondition.Ideal);
            StateChanged?.Invoke(this);
        }

        private void SetSparkle(bool on)
        {
            if (sparkleEffect == null) return;
            if (on && !sparkleEffect.isPlaying) sparkleEffect.Play();
            else if (!on && sparkleEffect.isPlaying) sparkleEffect.Stop();
        }

        private void UpdateVisualScale()
        {
            // Lerp = blend between two values: progress 0 -> seedlingScale, progress 1 -> full size.
            float s = Mathf.Lerp(seedlingScale, 1f, GrowthProgress);
            plantAnchor.localScale = Vector3.one * s;
        }

        private void ClearPot()
        {
            if (spawnedModel != null) Destroy(spawnedModel);   // Destroy = queue_free().
            spawnedModel = null;
            CurrentPlant = null;
            CurrentMutation = Mutation.None;
            GrowthProgress = 0f;
            idealGrowthProgress = 0f;
            State = PotState.Empty;
            if (plantAnchor != null) plantAnchor.localScale = Vector3.one;
            Condition = GrowthCondition.Paused;
            SetSparkle(false);
            StateChanged?.Invoke(this);
        }

        private void ApplyGrowLamp()
        {
            Color color;
            float intensity, glow;
            switch (lightLevel)
            {
                case LightLevel.Dim:    color = new Color(0.55f, 0.62f, 1f); intensity = dimLampIntensity;    glow = 1.5f; break;
                case LightLevel.Normal: color = new Color(1f, 0.86f, 0.66f); intensity = normalLampIntensity; glow = 3f;   break;
                default:                color = new Color(1f, 0.97f, 0.88f); intensity = brightLampIntensity; glow = 6f;   break;
            }

            if (growLight != null)
            {
                growLight.color = color;
                growLight.intensity = intensity;
            }

            if (lampPanel != null)
            {
                // A MaterialPropertyBlock tweaks ONE renderer's material values without
                // creating a new material copy (like a per-instance shader parameter in Godot).
                lampBlock ??= new MaterialPropertyBlock();
                lampPanel.GetPropertyBlock(lampBlock);
                lampBlock.SetColor("_EmissiveColor", color * glow);   // HDRP/Lit name
                lampBlock.SetColor("_EmissionColor", color * glow);   // URP / Standard name
                lampPanel.SetPropertyBlock(lampBlock);
            }
        }

        // ---------------- Debug buttons ----------------
        // [ContextMenu] adds these to the component's right-click / "⋮" menu in the Inspector.

        [ContextMenu("Debug: Plant Debug Seed")]
        private void DebugPlant() => Debug.Log(TryPlant(new PlantKey(debugSeed)) ? $"Planted {debugSeed.PlantName}" : "Can't plant here.");

        [ContextMenu("Debug: Water")]
        private void DebugWater() { Water(); Debug.Log($"Water: {WaterDroplets} droplets, condition: {Condition}"); }

        [ContextMenu("Debug: Instantly Grow")]
        public void DebugGrow()
        {
            if (State != PotState.Growing) return;
            GrowthProgress = 1f;
            idealGrowthProgress = 1f;
            UpdateVisualScale();
            BecomeReady();
        }

        [ContextMenu("Debug: Harvest")]
        private void DebugHarvest()
        {
            if (TryHarvest(out HarvestResult r))
                Debug.Log($"Harvested {r.Plant.DisplayName} (worth {r.Plant.Plant.BaseValue}c). Bonus seed: {r.GotBonusSeed}");
            else
                Debug.Log($"Not ready yet ({GrowthProgress:P0} grown, condition: {Condition}).");
        }
    }
}
