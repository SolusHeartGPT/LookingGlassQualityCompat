// ----------------------------------------------------------------------------------------------------
// Faithful quality secondary defaults from Faithful 1.6.2 source CreateQualitySetting(...)
// Values are config defaults (before player changes Risk of Options). Scale applied as in FetchQualitySettings.
// ----------------------------------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using LookingGlass.ItemStatsNameSpace;
using RoR2;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// Verified Faithful quality tooltip lines using CreateQualitySetting defaults from Faithful 1.6.2.
    /// Enabled when Faithful is present (not gated by EnableUnverifiedAddonLines).
    /// </summary>
    internal static class FaithfulSecondaryStats
    {
        private static readonly Dictionary<string, QualitySecondaryStats.SecondaryLine[]> Table =
            new Dictionary<string, QualitySecondaryStats.SecondaryLine[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["CopperGear"] = new[]
            {
                Line("Attack speed", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.05f, 0.1f, 0.2f, 0.3f),
                Line("Buff duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, SecondaryKind.Sum, 2.5f, 5.0f, 10.0f, 15.0f),
            },
            ["BrassScrews"] = new[]
            {
                Line("Damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.05f, 0.1f, 0.2f, 0.3f),
                Line("Buff duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, SecondaryKind.Sum, 2.5f, 5.0f, 10.0f, 15.0f),
            },
            ["LongshotGeode"] = new[]
            {
                Line("Min distance for bonus", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters, SecondaryKind.Highest, 35.0f, 30.0f, 25.0f, 20.0f),
                Line("Distant damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.25f, 0.35f, 0.5f, 0.75f),
            },
            ["HermitsShawl"] = new[]
            {
                Line("Block cost (hits)", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, SecondaryKind.Highest, 4.0f, 3.0f, 2.0f, 1.0f),
                Line("Heal on block", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Number, SecondaryKind.Sum, 5.0f, 15.0f, 30.0f, 50.0f),
            },
            ["SpaciousUmbrella"] = new[]
            {
                Line("Radius increase", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters, SecondaryKind.Sum, 2.5f, 5.0f, 10.0f, 20.0f),
            },
            ["NoxiousSlime"] = new[]
            {
                Line("Blight chance", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.1f, 0.2f, 0.3f, 0.4f),
                Line("Blight damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 4.0f, 5.0f, 7.5f, 10.0f),
            },
            ["MatterAccelerator"] = new[]
            {
                Line("Health spent for speed", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Highest, 0.01f, 0.01f, 0.01f, 0.01f),
                Line("Movement speed", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, SecondaryKind.Sum, 1.0f, 2.0f, 3.0f, 5.0f),
            },
            ["RadiantTimepiece"] = new[]
            {
                Line("Temporary buff duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.25f, 0.5f, 0.75f, 1.0f),
            },
            ["PlasmaFieldGenerator"] = new[]
            {
                Line("Shield increase", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.1f, 0.25f, 0.5f, 1.0f),
            },
            ["CharmingFacade"] = new[]
            {
                Line("Charm chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.05f, 0.1f, 0.15f, 0.2f),
                Line("Charmed bonus damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Highest, 0.5f, 1.0f, 2.0f, 4.0f),
            },
            ["LuckyFigurine"] = new[]
            {
                Line("Bonus item chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.15f, 0.3f, 0.5f, 0.75f),
                Line("Bonus drop attempts", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, SecondaryKind.Sum, 4.0f, 6.0f, 8.0f, 10.0f),
            },
            ["TJetpack"] = new[]
            {
                Line("Ignite damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 2.0f, 3.0f, 4.0f, 5.0f),
                Line("Ignite frequency", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, SecondaryKind.Sum, 1.0f, 2.0f, 3.0f, 4.0f),
                Line("Ignite max frequency", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, SecondaryKind.Highest, 15.0f, 20.0f, 30.0f, 60.0f),
            },
            ["LeadersPennon"] = new[]
            {
                Line("Armor per ally", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, SecondaryKind.Sum, 5.0f, 10.0f, 15.0f, 20.0f),
                Line("Ally healing", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.05f, 0.1f, 0.25f, 0.5f),
            },
            ["SecondHand"] = new[]
            {
                Line("Boost attack speed", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.2f, 0.4f, 0.6f, 0.8f),
                Line("Grace duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds, SecondaryKind.Highest, 2.0f, 4.0f, 6.0f, 8.0f),
            },
            ["MeltingWarbler"] = new[]
            {
                Line("Speed", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.3f, 0.6f, 1.0f, 1.5f),
            },
            ["DrownedVisage"] = new[]
            {
                Line("Charge amount", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.05f, 0.1f, 0.15f, 0.2f),
            },
            ["TargetingMatrix"] = new[]
            {
                Line("Targets", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, SecondaryKind.Sum, 2.0f, 3.0f, 4.0f, 5.0f),
                Line("Splash radius", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters, SecondaryKind.Highest, 10.0f, 20.0f, 30.0f, 40.0f),
                Line("Splash damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.1f, 0.2f, 0.3f, 0.4f),
            },
            ["VengefulToaster"] = new[]
            {
                Line("Ally damage radius", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters, SecondaryKind.Highest, 20.0f, 30.0f, 40.0f, 50.0f),
                Line("Extra vengeance chance per 1% missing HP", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 0.005f, 0.01f, 0.025f, 0.05f),
            },
            ["AppraisersEye"] = new[]
            {
                Line("Explosion damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage, SecondaryKind.Sum, 1.0f, 2.0f, 3.0f, 4.0f),
            },
            ["CollectorsVision"] = new[]
            {
                Line("Inspiration gain", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number, SecondaryKind.Sum, 2.0f, 3.0f, 5.0f, 10.0f),
            },
        };

        private static QualitySecondaryStats.SecondaryLine Line(
            string label, ItemStatsDef.ValueType vt, ItemStatsDef.MeasurementUnits units,
            SecondaryKind kind, float u, float r, float e, float l)
        {
            return new QualitySecondaryStats.SecondaryLine
            {
                Description = "<sprite name=\"Quality\"> " + label + ": ",
                ValueType = vt, Units = units, Kind = kind, Verified = true,
                Uncommon = u, Rare = r, Epic = e, Legendary = l,
            };
        }

        // token (COPPER_GEAR) -> table key (CopperGear)
        private static readonly Dictionary<string, string> TokenToKey =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["COPPER_GEAR"] = "CopperGear",
                ["BRASS_SCREWS"] = "BrassScrews",
                ["LONGSHOT_GEODE"] = "LongshotGeode",
                ["HERMITS_SHAWL"] = "HermitsShawl",
                ["SPACIOUS_UMBRELLA"] = "SpaciousUmbrella",
                ["NOXIOUS_SLIME"] = "NoxiousSlime",
                ["MATTER_ACCELERATOR"] = "MatterAccelerator",
                ["RADIANT_TIMEPIECE"] = "RadiantTimepiece",
                ["PLASMA_FIELD_GENERATOR"] = "PlasmaFieldGenerator",
                ["CHARMING_FACADE"] = "CharmingFacade",
                ["LUCKY_FIGURINE"] = "LuckyFigurine",
                ["4T0N_JETPACK"] = "TJetpack",
                ["T_JETPACK"] = "TJetpack",
                ["LEADERS_PENNON"] = "LeadersPennon",
                ["SECOND_HAND"] = "SecondHand",
                ["MELTING_WARBLER"] = "MeltingWarbler",
                ["DROWNED_VISAGE"] = "DrownedVisage",
                ["TARGETING_MATRIX"] = "TargetingMatrix",
                ["VENGEFUL_TOASTER"] = "VengefulToaster",
                ["APPRAISERS_EYE"] = "AppraisersEye",
                ["COLLECTORS_VISION"] = "CollectorsVision",
            };

        private static bool TryResolve(string key, out QualitySecondaryStats.SecondaryLine[] lines)
        {
            lines = null;
            if (string.IsNullOrEmpty(key)) return false;
            if (Table.TryGetValue(key, out lines)) return true;
            if (TokenToKey.TryGetValue(key, out string mapped) && Table.TryGetValue(mapped, out lines))
                return true;
            // COPPERGEAR / coppergear
            string compact = key.Replace("_", "").Replace(" ", "");
            if (Table.TryGetValue(compact, out lines)) return true;
            foreach (var kv in Table)
            {
                if (string.Equals(kv.Key.Replace("_", ""), compact, StringComparison.OrdinalIgnoreCase))
                {
                    lines = kv.Value;
                    return true;
                }
            }
            return false;
        }

        public static bool TryGetSecondaries(ItemIndex baseIndex, out QualitySecondaryStats.SecondaryLine[] lines)
        {
            lines = null;
            if (!Plugin.HasFaithful) return false;
            ItemDef def = ItemCatalog.GetItemDef(baseIndex);
            if (def == null) return false;

            // 1) ItemDef.name e.g. COPPER_GEAR_FAITHFUL_COPPER_GEAR_ITEM
            if (!string.IsNullOrEmpty(def.name))
            {
                if (TryResolve(def.name, out lines)) return true;
                string n = def.name;
                int faith = n.IndexOf("FAITHFUL_", StringComparison.OrdinalIgnoreCase);
                if (faith >= 0)
                {
                    string after = n.Substring(faith + "FAITHFUL_".Length);
                    // COPPER_GEAR_ITEM
                    if (after.EndsWith("_ITEM", StringComparison.OrdinalIgnoreCase))
                        after = after.Substring(0, after.Length - 5);
                    if (TryResolve(after, out lines)) return true;
                }
                int us = n.LastIndexOf('_');
                if (us > 0 && TryResolve(n.Substring(0, us), out lines)) return true;
            }

            // 2) nameToken FAITHFUL_ITEM_COPPER_GEAR_NAME or FAITHFUL_COPPER_GEAR_NAME
            string token = def.nameToken ?? "";
            if (token.EndsWith("_NAME", StringComparison.OrdinalIgnoreCase))
                token = token.Substring(0, token.Length - 5);
            if (token.StartsWith("FAITHFUL_ITEM_", StringComparison.OrdinalIgnoreCase))
                token = token.Substring("FAITHFUL_ITEM_".Length);
            else if (token.StartsWith("FAITHFUL_", StringComparison.OrdinalIgnoreCase))
                token = token.Substring("FAITHFUL_".Length);
            else if (token.StartsWith("ITEM_", StringComparison.OrdinalIgnoreCase))
                token = token.Substring(5);
            if (TryResolve(token, out lines)) return true;

            return false;
        }
    }
}
