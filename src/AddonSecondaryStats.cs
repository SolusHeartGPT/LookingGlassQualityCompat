// ----------------------------------------------------------------------------------------------------
// PLACEHOLDER numbers for addon items (Faithful etc). Off by default; not real values.
// ----------------------------------------------------------------------------------------------------
// Replace them with values from the addon's code before enabling EnableUnverifiedAddonLines.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using LookingGlass.ItemStatsNameSpace;
using RoR2;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// Placeholder Quality secondaries for addon items (Faithful, light MoreQuality hooks).
    ///
    /// WARNING: these values were never taken from the addons' data - they are approximate placeholders (most
    /// entries share the same 10/20/35/50 or 5/10/15/25 curve). They are therefore DISABLED by default
    /// (config: Secondaries / EnableUnverifiedAddonLines). Replace them with real values before enabling.
    /// </summary>
    internal static class AddonSecondaryStats
    {
        private static readonly Dictionary<string, QualitySecondaryStats.SecondaryLine[]> Table =
            new Dictionary<string, QualitySecondaryStats.SecondaryLine[]>(StringComparer.OrdinalIgnoreCase)
            {
                // Faithful (ItemDef.name patterns - may be Faithful_CopperGear etc.)
                ["CopperGear"] = new[]
                {
                    Line("Teleporter kill attack speed: ", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                        10f, 20f, 35f, 50f, 1f),
                    Line("Attack speed buff duration: ", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds,
                        2f, 3f, 4f, 6f, 1f),
                },
                ["BrassScrews"] = new[]
                {
                    Line("Teleporter kill damage: ", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                        10f, 20f, 35f, 50f, 1f),
                    Line("Damage buff duration: ", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds,
                        2f, 3f, 4f, 6f, 1f),
                },
                ["LongshotGeode"] = new[]
                {
                    Line("Distant damage bonus: ", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                        10f, 20f, 35f, 50f, 1f),
                },
                ["SpaciousUmbrella"] = new[]
                {
                    Line("Teleporter zone size pulse: ", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters,
                        1f, 2f, 3f, 5f, 1f),
                },
                ["HermitsShawl"] = new[]
                {
                    Line("Out-of-combat block chance: ", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                        5f, 10f, 15f, 25f, 1f, true),
                },
                ["NoxiousSlime"] = new[]
                {
                    Line("Blight chance: ", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                        5f, 10f, 15f, 25f, 1f),
                },
                ["MatterAccelerator"] = new[]
                {
                    Line("Shield while barrier/shield MS: ", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                        5f, 10f, 15f, 25f, 1f),
                },
                ["RadiantTimepiece"] = new[]
                {
                    Line("Temporary buff duration: ", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds,
                        0.5f, 1f, 1.5f, 2.5f, 1f),
                },
            };

        private static QualitySecondaryStats.SecondaryLine Line(
            string desc,
            ItemStatsDef.ValueType vt,
            ItemStatsDef.MeasurementUnits units,
            float u, float r, float e, float l,
            float scale,
            bool highestTierOnly = false)
        {
            // The table below was written in percent points for Percentage lines; LookingGlass wants fractions.
            float k = (units == ItemStatsDef.MeasurementUnits.Percentage ? 0.01f : 1f) * scale;
            return new QualitySecondaryStats.SecondaryLine
            {
                Description = "<sprite name=\"Quality\"> " + desc,
                ValueType = vt,
                Units = units,
                Kind = highestTierOnly ? SecondaryKind.Highest : SecondaryKind.Sum,
                Verified = false,
                Uncommon = u * k,
                Rare = r * k,
                Epic = e * k,
                Legendary = l * k,
            };
        }

        public static bool TryGetSecondaries(ItemIndex baseIndex, out QualitySecondaryStats.SecondaryLine[] lines)
        {
            lines = null;
            ItemDef def = ItemCatalog.GetItemDef(baseIndex);
            if (def == null || string.IsNullOrEmpty(def.name))
                return false;

            string name = def.name;
            if (Table.TryGetValue(name, out lines))
                return true;

            // Faithful_CopperGear / ItemCopperGear / CopperGear
            int us = name.LastIndexOf('_');
            if (us >= 0 && us < name.Length - 1)
            {
                string tail = name.Substring(us + 1);
                if (Table.TryGetValue(tail, out lines))
                    return true;
            }

            if (name.StartsWith("Faithful", StringComparison.OrdinalIgnoreCase))
            {
                string rest = name.Substring("Faithful".Length).TrimStart('_');
                if (Table.TryGetValue(rest, out lines))
                    return true;
            }

            return false;
        }
    }
}
