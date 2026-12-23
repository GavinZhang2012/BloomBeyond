namespace BloomBeyond.Data
{
    /// <summary>
    /// IDs of the gardening tools you can only get by bartering rare plants with aliens.
    /// "const" = a fixed value baked in at compile time (Godot: const).
    /// </summary>
    public static class ToolIds
    {
        /// <summary>Golden Watering Can: one press of E fills a pot to exactly the plant's ideal water.</summary>
        public const string GoldenCan = "tool_golden_can";
        /// <summary>Soil Scanner: the Cross-Breeder shows possible results even if undiscovered.</summary>
        public const string SoilScanner = "tool_soil_scanner";
        /// <summary>Starlight Pollen Brush: +5% mutation chance when splicing.</summary>
        public const string PollenBrush = "tool_pollen_brush";

        public static string NameOf(string id)
        {
            switch (id)
            {
                case GoldenCan: return "Golden Watering Can";
                case SoilScanner: return "Soil Scanner";
                case PollenBrush: return "Starlight Pollen Brush";
                default: return id;
            }
        }
    }
}
