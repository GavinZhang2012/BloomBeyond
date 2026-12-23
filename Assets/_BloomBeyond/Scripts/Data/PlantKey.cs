using System;

namespace BloomBeyond.Data
{
    /// <summary>
    /// "Which plant, and which mutation?" A Golden Glow-Moss and a normal Glow-Moss are
    /// different items in your bag, so the inventory counts PlantKeys, not just PlantData.
    ///
    /// It's a "struct" (a value type, like a Godot Vector3): copying it copies the values.
    /// IEquatable + GetHashCode let it be used as a Dictionary key (like a Godot Dictionary key).
    /// </summary>
    public readonly struct PlantKey : IEquatable<PlantKey>
    {
        public readonly PlantData Plant;
        public readonly Mutation Mutation;

        public PlantKey(PlantData plant, Mutation mutation = Mutation.None)
        {
            Plant = plant;
            Mutation = mutation;
        }

        public bool IsValid => Plant != null;

        /// <summary>"Glow-Moss", "Golden Glow-Moss" or "Prismatic Glow-Moss".</summary>
        public string DisplayName => Plant == null ? "(nothing)"
            : Mutation == Mutation.None ? Plant.PlantName
            : $"{Mutation} {Plant.PlantName}";

        public bool Equals(PlantKey other) => Plant == other.Plant && Mutation == other.Mutation;
        public override bool Equals(object obj) => obj is PlantKey other && Equals(other);
        public override int GetHashCode() => ((Plant != null ? Plant.GetHashCode() : 0) * 397) ^ (int)Mutation;
        public override string ToString() => DisplayName;
    }
}
