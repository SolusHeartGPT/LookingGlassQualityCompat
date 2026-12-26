// MoreQuality 0.4.2 Starstorm equipment quality lines
using System;
using System.Collections.Generic;
using LookingGlass.ItemStatsNameSpace;

namespace LookingGlassQualityCompat
{
    internal static class MoreQualityEquipment
    {
// Must match EquipmentStats.Line shape for Create to use - actually Create uses EquipmentStats.Line private struct
        // So we only expose parallel dictionary of same key format and Create copies via reflection? Better share structure.

        // EquipmentStats.Create looks up Line[] from Data - Line is private to EquipmentStats.
        // Patch: store as ValueTuple-compatible and convert in Create.
        // Simpler approach: public nested structure duplicated and EquipmentStats converts.

        internal struct EqLine
        {
            public string Label;
            public ItemStatsDef.ValueType ValueType;
            public ItemStatsDef.MeasurementUnits Units;
            public float Value;
        }

        internal static readonly Dictionary<string, EqLine[]> Data =
            new Dictionary<string, EqLine[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["BACKTHRUSTER|0"] = new[] { E("Duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 10f), E("Ram damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 3f), E("Stun", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 0.5f) },
                ["BACKTHRUSTER|1"] = new[] { E("Duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 12f), E("Ram damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 6f), E("Stun", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 1f) },
                ["BACKTHRUSTER|2"] = new[] { E("Duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 16f), E("Ram damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 15f), E("Stun", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 2f) },
                ["BACKTHRUSTER|3"] = new[] { E("Duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 24f), E("Ram damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 30f), E("Stun", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 4f) },
                ["CLOAKINGHEADBAND|0"] = new[] { E("Crit window", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 0.2f), E("Crit damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 0.5f) },
                ["CLOAKINGHEADBAND|1"] = new[] { E("Crit window", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 0.4f), E("Crit damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 1.0f) },
                ["CLOAKINGHEADBAND|2"] = new[] { E("Crit window", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 1f), E("Crit damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 2.5f) },
                ["CLOAKINGHEADBAND|3"] = new[] { E("Crit window", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 2f), E("Crit damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 5.0f) },
                ["GREATERWARBANNER|0"] = new[] { E("Radius increase", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 0.2f), E("Max banners", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, 1f), E("Slam damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 3f) },
                ["GREATERWARBANNER|1"] = new[] { E("Radius increase", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 0.4f), E("Max banners", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, 2f), E("Slam damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 6f) },
                ["GREATERWARBANNER|2"] = new[] { E("Radius increase", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 1.0f), E("Max banners", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, 3f), E("Slam damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 15f) },
                ["GREATERWARBANNER|3"] = new[] { E("Radius increase", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 2.0f), E("Max banners", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, 5f), E("Slam damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, 30f) },
                ["MAGNET|0"] = new[] { E("Quality grant chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 0.05f) },
                ["MAGNET|1"] = new[] { E("Quality grant chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 0.10f) },
                ["MAGNET|2"] = new[] { E("Quality grant chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 0.25f) },
                ["MAGNET|3"] = new[] { E("Quality grant chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 0.50f) },
                ["MIDAS|0"] = new[] { E("Kill gold window", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 4f), E("Gold of health spent", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 0.10f) },
                ["MIDAS|1"] = new[] { E("Kill gold window", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 6f), E("Gold of health spent", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 0.20f) },
                ["MIDAS|2"] = new[] { E("Kill gold window", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 10f), E("Gold of health spent", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 0.50f) },
                ["MIDAS|3"] = new[] { E("Kill gold window", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, 15f), E("Gold of health spent", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, 1.00f) },
                ["WHITEFLAG|0"] = new[] { E("Ally heal per second", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Percentage, 0.02f) },
                ["WHITEFLAG|1"] = new[] { E("Ally heal per second", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Percentage, 0.04f) },
                ["WHITEFLAG|2"] = new[] { E("Ally heal per second", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Percentage, 0.10f) },
                ["WHITEFLAG|3"] = new[] { E("Ally heal per second", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Percentage, 0.20f) },
            };

        private static EqLine E(string label, ItemStatsDef.ValueType vt, ItemStatsDef.MeasurementUnits units, float value)
        {
            return new EqLine { Label = label, ValueType = vt, Units = units, Value = value };
        }
    }
}
