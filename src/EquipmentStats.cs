// ----------------------------------------------------------------------------------------------------
// Builds the extra lines for quality equipment (only with ShowEquipmentValues on).
// ----------------------------------------------------------------------------------------------------
// NUMBERS: src/Generated/QualityEquipmentData.g.cs, made by tools/gen_equipment.py.
// IF QUALITY UPDATES: regenerate. The generator reads tooltips only, so these are not checked against code.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using LookingGlass.ItemStatsNameSpace;
using RoR2;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// Builds the LookingGlass entry for one quality equipment: the base entry (if any) plus that tier's own values.
    /// LookingGlass's equipment tooltip only calls calculateValuesFlat or calculateValuesNew.
    /// </summary>
    internal static partial class EquipmentStats
    {
        private struct Line
        {
            public string Label;
            public ItemStatsDef.ValueType ValueType;
            public ItemStatsDef.MeasurementUnits Units;
            public float Value;
            public System.Func<float> Live; // read when the tooltip is drawn
        }

        private static Line L(string label, ItemStatsDef.ValueType vt, ItemStatsDef.MeasurementUnits units, float value)
        {
            return new Line { Label = label, ValueType = vt, Units = units, Value = value };
        }

        /// <summary>
        /// ClassicItemsQuality 1.0.30 equipment values (EffectHooks.Fields.cs). Keys are Classic Items Returns equipment
        /// token bodies. Percentage lines are fractions; ModConfig.Tier values follow the global strength setting.
        /// </summary>
        private static Line[] ClassicLines(string key, int t)
        {
            const ItemStatsDef.ValueType Dmg = ItemStatsDef.ValueType.Damage;
            const ItemStatsDef.ValueType Util = ItemStatsDef.ValueType.Utility;
            const ItemStatsDef.MeasurementUnits Pct = ItemStatsDef.MeasurementUnits.Percentage;
            const ItemStatsDef.MeasurementUnits Num = ItemStatsDef.MeasurementUnits.Number;
            const ItemStatsDef.MeasurementUnits Sec = ItemStatsDef.MeasurementUnits.Seconds;
            float s = ClassicItemsStats.GlobalStrength();

            switch (key.ToUpperInvariant())
            {
                case "CREATEGHOSTTARGETING": // Jar of Souls
                    return new[]
                    {
                        L("Ghost damage (of your base damage)", Dmg, Pct, new[] { 1.00f, 1.30f, 1.60f, 2.00f }[t] * s),
                        L("Ghost attack and move speed", Util, Pct, new[] { .25f, .40f, .60f, .80f }[t] * s),
                        L("Ghost lifetime bonus", Util, Sec, new[] { 3f, 6f, 9f, 12f }[t] * s),
                    };
                case "DRONEREPAIRKIT":
                    return new[]
                    {
                        L("Drone attack speed", Dmg, Pct, new[] { .25f, .45f, .65f, 1.00f }[t] * s),
                        L("Drone armor", Util, Num, new[] { 15f, 30f, 45f, 60f }[t] * s),
                        L("Buff duration bonus", Util, Sec, new[] { 2f, 4f, 6f, 8f }[t] * s),
                    };
                case "DRUGS": // Prescriptions
                {
                    float[] damagePerKill = { 1.25f, 2.5f, 3.75f, 6.25f };
                    float[] attackSpeedPerKill = { 2.5f, 5f, 7.5f, 12.5f };
                    return new[]
                    {
                        L("Damage per enemy kill during Drugs", Dmg, Pct, damagePerKill[t] / 100f),
                        L("Attack speed per enemy kill during Drugs", Dmg, Pct, attackSpeedPerKill[t] / 100f),
                        L("Maximum damage bonus at 8 stacks", Dmg, Pct, damagePerKill[t] * 8f / 100f),
                        L("Maximum attack speed bonus at 8 stacks", Dmg, Pct, attackSpeedPerKill[t] * 8f / 100f),
                        L("Maximum kill stacks", Util, Num, 8f),
                        L("Kill stacks gained on reactivation", Util, Num, new[] { 1f, 2f, 3f, 4f }[t]),
                        L("Frenzy duration bonus", Util, Sec, new[] { 1f, 2f, 4f, 7f }[t]),
                    };
                }
                case "RESETSKILLCOOLDOWN": // Gigantic Amethyst
                    return new[]
                    {
                        L("Next skill damage bonus", Dmg, Pct, new[] { .15f, .20f, .30f, .40f }[t] * s),
                    };
                case "THQWIBS":
                    return new[]
                    {
                        L("Armor reduction per explosion", Util, Num, new[] { 1f, 1.5f, 2f, 3f }[t]),
                        L("Maximum armor-break stacks", Util, Num, 15f),
                        L("Armor-break duration", Util, Sec, 5f),
                        new Line
                        {
                            Label = "Explosion radius bonus from Will-o'-the-wisp",
                            ValueType = Util, Units = Pct,
                            Live = () =>
                            {
                                var master = TooltipContext.CurrentMaster;
                                if (!master) master = RoR2.LocalUserManager.GetFirstLocalUser()?.cachedMaster;
                                return BaseLineFolds.WispRadiusBonus(master);
                            },
                        },
                    };
                default:
                    return null;
            }
        }

        /// <summary>Returns the base entry unchanged (possibly null) when there is nothing to add.</summary>
        public static ItemStatsDef Create(ItemStatsDef baseStats, EquipmentIndex baseIndex, int tier)
        {
            if (!Plugin.ShowEquipmentValues.Value || !Plugin.ShowTextDerivedLines.Value)
                return baseStats;

            EquipmentDef equipment = EquipmentCatalog.GetEquipmentDef(baseIndex);
            string token = equipment != null ? equipment.nameToken : null;
            if (token == null || !token.EndsWith("_NAME"))
                return baseStats;
            Line[] lines;
            const string ClassicPrefix = "CLASSICITEMSRETURNS_EQUIPMENT_";
            if (token.StartsWith(ClassicPrefix, StringComparison.OrdinalIgnoreCase))
            {
                // ClassicItemsQuality equipment: CIR tokens use this prefix (Prescriptions is DRUGS).
                if (!Plugin.HasClassicItemsQuality)
                    return baseStats;
                string key = token.Substring(ClassicPrefix.Length, token.Length - ClassicPrefix.Length - "_NAME".Length);
                lines = ClassicLines(key, Math.Max(0, Math.Min(tier, 3)));
                if (lines == null || lines.Length == 0)
                    return baseStats;
            }
            else if (!token.StartsWith("EQUIPMENT_"))
                return baseStats;
            else
            {
                token = token.Substring("EQUIPMENT_".Length, token.Length - "EQUIPMENT_".Length - "_NAME".Length);
                lines = null;
            }
            if (lines != null)
            {
                // handled above
            }
            else if (Data.TryGetValue(token + "|" + tier, out lines) && lines.Length > 0)
            {
                // vanilla Quality equipment table
            }
            else if (MoreQualityEquipment.Data.TryGetValue(token + "|" + tier, out var mqLines) && mqLines.Length > 0)
            {
                lines = new Line[mqLines.Length];
                for (int i = 0; i < mqLines.Length; i++)
                {
                    lines[i] = new Line
                    {
                        Label = mqLines[i].Label,
                        ValueType = mqLines[i].ValueType,
                        Units = mqLines[i].Units,
                        Value = mqLines[i].Value,
                    };
                }
            }
            else
                return baseStats;

            var def = new ItemStatsDef();
            if (baseStats != null)
            {
                def.descriptions.AddRange(baseStats.descriptions);
                def.valueTypes.AddRange(baseStats.valueTypes);
                def.measurementUnits.AddRange(baseStats.measurementUnits);
            }
            int baseCount = def.descriptions.Count;

            def.descriptions.Add(QualitySecondaryStats.SecondaryHeaderLabel);
            def.valueTypes.Add(ItemStatsDef.ValueType.None);
            def.measurementUnits.Add(ItemStatsDef.MeasurementUnits.PlainString);
            foreach (Line line in lines)
            {
                def.descriptions.Add("<sprite name=\"Quality\"> " + line.Label + ": ");
                def.valueTypes.Add(line.ValueType);
                def.measurementUnits.Add(line.Units);
            }

            List<float> Append(List<float> baseValues)
            {
                var values = baseValues != null ? new List<float>(baseValues) : new List<float>();
                while (values.Count < baseCount) values.Add(0f);
                if (values.Count > baseCount) values.RemoveRange(baseCount, values.Count - baseCount);
                values.Add(0f); // header
                foreach (Line line in lines) values.Add(line.Live != null ? line.Live() : line.Value);
                return values;
            }

            if (baseStats?.calculateValuesFlat != null)
            {
                var flat = baseStats.calculateValuesFlat;
                def.calculateValuesFlat = stacks => Append(flat(stacks));
            }
            else if (baseStats?.calculateValuesNew != null)
            {
                var calculate = baseStats.calculateValuesNew;
                def.calculateValuesNew = (luck, stacks, proc) => Append(calculate(luck, stacks, proc));
            }
            else
            {
                def.calculateValuesFlat = _ => Append(null);
            }

            return def;
        }
    }
}
