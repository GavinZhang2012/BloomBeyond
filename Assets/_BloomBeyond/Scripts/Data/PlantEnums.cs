// Enums are small named lists of options. Unlike MonoBehaviours or
// ScriptableObjects, enums don't need their own file, so related ones live together here.
//
// A "namespace" is like a folder for code names. It stops our "Shape" enum
// from clashing with some other package's "Shape". Godot has no real equivalent.
namespace BloomBeyond.Data
{
    // IMPORTANT: Unity saves enums as NUMBERS, not names. If you reorder these
    // later, every saved asset silently changes (Glow could become Ember).
    // Always ADD new values at the END. The explicit "= 0, = 1" makes this obvious.

    /// <summary>Breeding tag that comes from the plant's home biome.</summary>
    public enum Element
    {
        Glow  = 0,   // Swamp / Cave      (Glimmermarsh)
        Ember = 1,   // Volcanic / Desert (Cinder-4)
        Mist  = 2,   // Cloud / Ocean     (Whisper-Ring)
        Frost = 3,   // Ice Moon          (Frostveil)
    }

    /// <summary>Breeding tag that says what kind of plant it is.</summary>
    public enum Shape
    {
        Moss     = 0,  // Moss / Vine
        Fruit    = 1,  // Berry / Fruit
        Flower   = 2,  // Flower / Petal
        Mushroom = 3,  // Mushroom / Spore
    }

    /// <summary>Light need. Shown as Moon / Sun / Star icons.</summary>
    public enum LightLevel
    {
        Dim    = 0,  // Moon icon
        Normal = 1,  // Sun icon
        Bright = 2,  // Star icon
    }

    /// <summary>Water need. The number is the droplet count shown above the pot.</summary>
    public enum WaterLevel
    {
        Dry    = 1,  // 1 droplet
        Normal = 2,  // 2 droplets
        Soaked = 3,  // 3 droplets
    }

    /// <summary>Rare breed-only variants. Worth much more and look special.</summary>
    public enum Mutation
    {
        None      = 0,
        Golden    = 1,   // Shiny gold version (x3 value)
        Prismatic = 2,   // Rainbow shimmer version (x6 value), rarer
    }
}
