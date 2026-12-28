// ----------------------------------------------------------------------------------------------------
// Turns the line data into LookingGlass entries. No Quality numbers to tweak here.
// ----------------------------------------------------------------------------------------------------
// Order of data: ClassicItemsStats, else Generated + MixedTierData + LuckRolls.
// IF LOOKINGGLASS UPDATES: check CreateEnhancedDef and the calculateValues* delegates.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using LookingGlass.ItemStatsNameSpace;
using RoR2;
using ItemQualities;
using UnityEngine;

namespace LookingGlassQualityCompat
{
    /// <summary>How Quality combines several copies / tiers of the same item for one secondary value.</summary>
    internal enum SecondaryKind : byte
    {
        /// <summary>Linear: sum over tiers of (per-copy value * copies).</summary>
        Sum,
        /// <summary>Multiplicative: 1 - product over tiers of (1 - value)^copies (cooldown reductions, hyperbolic chances).</summary>
        Product,
        /// <summary>x / (1 + x) where x is the linear sum (Util.ConvertAmplificationPercentageIntoReduction*).</summary>
        Hyperbolic,
        /// <summary>Non-stacking: only the highest tier present applies.</summary>
        Highest,
        /// <summary>Custom formula with mixed or otherwise non-linear copy scaling.</summary>
        Custom,
    }

    /// <summary>
    /// Quality secondary effects (the blue-diamond values) as calculated LookingGlass lines.
    ///
    /// Most numbers are generated: src/Generated/QualitySecondaryData.g.cs is produced by
    /// tools/gen_secondaries.py from Quality's own language file and compiled code, which also determines
    /// how copies combine (<see cref="SecondaryKind"/>). Re-run the generator when Quality updates.
    /// </summary>
    internal static class QualitySecondaryStats
    {
        /// <summary>
        /// One calculated secondary line. All values are in LookingGlass's native units: Percentage values are
        /// fractions (0.25 = 25%), because LookingGlass multiplies Percentage lines by 100 when it formats them.
        /// </summary>
        public struct SecondaryLine
        {
            public string Description;
            public ItemStatsDef.ValueType ValueType;
            public ItemStatsDef.MeasurementUnits Units;
            public SecondaryKind Kind;
            /// <summary>True when the per-tier values were matched against constants in Quality's compiled code.</summary>
            public bool Verified;
            public float Uncommon;
            public float Rare;
            public float Epic;
            public float Legendary;
            /// <summary>Formula for values the four per-tier numbers cannot express; overrides <see cref="Kind"/>.</summary>
            public Func<ItemQualityCounts, float> Custom;
            /// <summary>Set for chance lines that luck affects.</summary>
            public RollKind Roll;
            /// <summary>
            /// Above 0 for a bonus Quality adds to the base item's proc chance: the base chance it adds to.
            /// Such a line is folded into LookingGlass's "Proc Chance" line when there is one.
            /// </summary>
            public float ProcBase;
            /// <summary>Read straight from the player, such as health gained so far; overrides the tier values.</summary>
            public Func<CharacterMaster, float> FromMaster;
            /// <summary>Show the whole radius: add the item's own base, then the quality Wisp bonus.</summary>
            public bool WispWidened;
            public float BaseRadius;
            public bool PercentIncrease; // tier value is a +X% increase on BaseRadius

            public float Evaluate(ItemQualityCounts counts)
            {
                if (Custom != null)
                    return Custom(counts);

                switch (Kind)
                {
                    case SecondaryKind.Product:
                        return 1f - (Mathf.Pow(1f - Uncommon, counts.UncommonCount)
                                   * Mathf.Pow(1f - Rare, counts.RareCount)
                                   * Mathf.Pow(1f - Epic, counts.EpicCount)
                                   * Mathf.Pow(1f - Legendary, counts.LegendaryCount));

                    case SecondaryKind.Hyperbolic:
                    {
                        float x = LinearSum(counts);
                        return x / (1f + x);
                    }

                    case SecondaryKind.Highest:
                        if (counts.LegendaryCount > 0) return Legendary;
                        if (counts.EpicCount > 0) return Epic;
                        if (counts.RareCount > 0) return Rare;
                        if (counts.UncommonCount > 0) return Uncommon;
                        return 0f;

                    default:
                        return LinearSum(counts);
                }
            }

            private float LinearSum(ItemQualityCounts counts)
            {
                return (Uncommon * counts.UncommonCount)
                     + (Rare * counts.RareCount)
                     + (Epic * counts.EpicCount)
                     + (Legendary * counts.LegendaryCount);
            }
        }

        public const string SecondaryHeaderLabel = "<sprite name=\"Quality\"> Quality bonuses:";

        /// <summary>
        /// Looks the base item up by the token body of its name token (ITEM_HOOF_NAME -> HOOF), which is what
        /// Quality's own tier tokens (ITEM_HOOF_UNCOMMON_DESC ...) are keyed by, then by ItemDef.name.
        /// </summary>
        public static bool TryGetSecondaries(ItemIndex baseIndex, out SecondaryLine[] lines)
        {
            lines = null;
            ItemDef def = ItemCatalog.GetItemDef(baseIndex);
            if (def == null)
                return false;

            if (ClassicItemsStats.TryGet(def.nameToken, out SecondaryLine[] classic))
            {
                lines = Filter(classic);
                return lines.Length > 0;
            }

            if (MoreQualitySecondaryStats.TryGetSecondaries(baseIndex, out SecondaryLine[] moreQ))
            {
                lines = Filter(moreQ);
                return lines.Length > 0;
            }

            if (FaithfulSecondaryStats.TryGetSecondaries(baseIndex, out SecondaryLine[] faithful))
            {
                lines = Filter(faithful);
                return lines.Length > 0;
            }

            SecondaryLine[] found = null;
            string token = TokenBody(def.nameToken);
            bool hit = (token != null && QualitySecondaryData.Items.TryGetValue(token, out found))
                    || (!string.IsNullOrEmpty(def.name) && QualitySecondaryData.Items.TryGetValue(def.name, out found));

            found = LuckRolls.Mark(token, MixedTierData.Apply(token, found));
            found = WithHealthGained(token, found);
            found = WithWispRadius(token, def.name, found);
            hit = found != null;

            if (!hit && Plugin.EnableUnverifiedAddonLines.Value)
                hit = AddonSecondaryStats.TryGetSecondaries(baseIndex, out found);

            if (!hit || found == null)
                return false;

            lines = Filter(found);
            return lines.Length > 0;
        }

        // Quality keeps a synced running total of the permanent health these two have granted.
        private static SecondaryLine[] WithHealthGained(string token, SecondaryLine[] lines)
        {
            Func<CharacterMaster, float> total;
            if (string.Equals(token, "INFUSION", StringComparison.OrdinalIgnoreCase))
                total = master =>
                {
                    var tracker = master.GetComponent<CharacterMasterExtraStatsTracker>();
                    return tracker ? tracker.QualityInfusionBonus : 0f;
                };
            else if (string.Equals(token, "FLATHEALTH", StringComparison.OrdinalIgnoreCase))
                total = master =>
                {
                    var tracker = master.GetComponent<CharacterMasterExtraStatsTracker>();
                    return tracker ? tracker.SteakBonus : 0f;
                };
            else
                return lines;

            var result = new List<SecondaryLine>(lines ?? new SecondaryLine[0]);
            result.Add(new SecondaryLine
            {
                Description = "<sprite name=\"Quality\"> Total max health gained: ",
                ValueType = ItemStatsDef.ValueType.Healing,
                Units = ItemStatsDef.MeasurementUnits.Number,
                Verified = true,
                FromMaster = total,
            });
            return result.ToArray();
        }

        // Items whose explosions Quality widens but which have no radius line to fold the bonus into.
        private static readonly HashSet<string> WispBonusLineItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "NovaOnLowHealth", "BearVoid", "Missile",
            "CritGlassesVoid", "LaserTurbine", "MeteorAttackOnHighDamage", "FallBoots", "ShieldBooster",
            "LightningStrikeOnHit", "FireballsOnHit",
        };

        private static SecondaryLine[] WithWispRadius(string token, string itemName, SecondaryLine[] lines)
        {
            if (!(token != null && WispBonusLineItems.Contains(token))
                && !(itemName != null && WispBonusLineItems.Contains(itemName)))
                return lines;

            var result = new List<SecondaryLine>(lines ?? new SecondaryLine[0]);

            // Where a line already shows the radius, widen that line instead of adding a bonus line.
            string find = null;
            float baseRadius = 0f;
            if ("CritGlassesVoid".Equals(itemName, StringComparison.OrdinalIgnoreCase)) find = "Instakill radius";
            else if ("FireballsOnHit".Equals(itemName, StringComparison.OrdinalIgnoreCase))
            {
                find = "Extra explosion radius";
                baseRadius = 7f; // Quality's tooltip total is 7m plus the tier's extra radius
            }
            else if ("LightningStrikeOnHit".Equals(itemName, StringComparison.OrdinalIgnoreCase)) find = "Strike radius";
            else if ("LaserTurbine".Equals(itemName, StringComparison.OrdinalIgnoreCase))
            {
                find = "Explosion radius";
                baseRadius = 14f; // Quality's tooltip total is 14m plus the extra radius
            }
            else if ("ShieldBooster".Equals(itemName, StringComparison.OrdinalIgnoreCase))
            {
                find = "Pulse radius";
                baseRadius = 12.5f; // base pulse; quality adds up to the tier's radius on top
            }
            else if ("MeteorAttackOnHighDamage".Equals(itemName, StringComparison.OrdinalIgnoreCase))
            {
                find = "Meteor radius";
                baseRadius = 10f;
            }
            if (find != null)
            {
                int at = result.FindIndex(l => l.Description.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0);
                if (at >= 0)
                {
                    SecondaryLine line = result[at];
                    line.WispWidened = true;
                    line.BaseRadius = baseRadius;
                    line.Description = line.Description.Replace("Extra explosion radius", "Explosion radius")
                        .Replace("Pulse radius", "Max pulse radius");
                    line.PercentIncrease = find == "Meteor radius";
                    if (line.PercentIncrease) line.Units = ItemStatsDef.MeasurementUnits.Meters;
                    result[at] = line;
                    return result.ToArray();
                }
            }

            result.Add(new SecondaryLine
            {
                Description = "<sprite name=\"Quality\"> Explosion radius bonus from Will-o'-the-wisp: ",
                ValueType = ItemStatsDef.ValueType.Utility,
                Units = ItemStatsDef.MeasurementUnits.Percentage,
                Verified = true,
                FromMaster = BaseLineFolds.WispRadiusBonus,
            });
            return result.ToArray();
        }

        private static string TokenBody(string nameToken)
        {
            if (string.IsNullOrEmpty(nameToken)) return null;
            const string prefix = "ITEM_";
            const string suffix = "_NAME";
            if (!nameToken.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
            string body = nameToken.Substring(prefix.Length);
            if (body.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                body = body.Substring(0, body.Length - suffix.Length);
            return body;
        }

        private static SecondaryLine[] Filter(SecondaryLine[] all)
        {
            bool showText = Plugin.ShowTextDerivedLines.Value;
            bool showHighest = Plugin.ShowHighestTierLines.Value;
            var kept = new List<SecondaryLine>(all.Length);
            foreach (SecondaryLine line in all)
            {
                if (!showText && !line.Verified) continue;
                if (!showHighest && line.Kind == SecondaryKind.Highest && line.ProcBase <= 0f) continue;
                kept.Add(line);
            }
            return kept.ToArray();
        }

        /// <summary>
        /// A quality value that Quality adds to the same stat as the base item, so it is folded into the base
        /// line instead of being listed separately. Checked against Quality 0.8.8's RecalculateStats hooks.
        /// </summary>
        private sealed class MergeRule
        {
            /// <summary>Line count of the LookingGlass entry this rule was written for.</summary>
            public int BaseLines;
            /// <summary>Index of a line holding the value divided by the sprint multiplier, or -1.</summary>
            public int SprintDividedLine = -1;
        }

        // === MERGED BASE LINES (Hoof, Syringe, Energy Drink) ===
        // BaseLines is how many lines LookingGlass has for the item; if that changes the merge switches itself off.
        private static readonly Dictionary<string, MergeRule> MergeRules =
            new Dictionary<string, MergeRule>(StringComparer.OrdinalIgnoreCase)
            {
                ["HOOF"] = new MergeRule { BaseLines = 1 },
                ["SYRINGE"] = new MergeRule { BaseLines = 1 },
                ["SPRINTBONUS"] = new MergeRule { BaseLines = 2, SprintDividedLine = 1 },
            };

        private static MergeRule FindMergeRule(ItemStatsDef baseStats, ItemQualityGroup group, SecondaryLine[] lines)
        {
            // Without group totals the base line counts one tier only, so adding every tier would be wrong.
            if (!Plugin.UseEffectiveStacks.Value || group == null || lines.Length != 1 || !lines[0].Verified)
                return null;

            string token = TokenBody(ItemCatalog.GetItemDef(group.BaseItemIndex)?.nameToken);
            if (token == null || !MergeRules.TryGetValue(token, out MergeRule rule))
                return null;

            // Another mod may have replaced the entry; leave it alone if its shape differs.
            return baseStats.descriptions.Count == rule.BaseLines ? rule : null;
        }

        /// <summary>
        /// Build an ItemStatsDef that keeps base LookingGlass formulas and appends
        /// Quality secondary calculated lines. Shared across all quality tiers of the group.
        /// </summary>
        public static ItemStatsDef CreateEnhancedDef(ItemStatsDef baseStats, ItemQualityGroup group, SecondaryLine[] lines)
        {
            if (baseStats == null)
                return CreateSecondaryOnlyDef(group, lines);

            ItemQualityGroup captured = group;
            SecondaryLine[] capturedLines = lines;

            var enhanced = new ItemStatsDef
            {
                isScrap = baseStats.isScrap,
                hasChance = baseStats.hasChance,
                chanceScaling = baseStats.chanceScaling
            };

            // Copy base description lines
            if (baseStats.descriptions != null)
                enhanced.descriptions.AddRange(baseStats.descriptions);
            if (baseStats.valueTypes != null)
                enhanced.valueTypes.AddRange(baseStats.valueTypes);
            if (baseStats.measurementUnits != null)
                enhanced.measurementUnits.AddRange(baseStats.measurementUnits);

            int baseLineCount = enhanced.descriptions.Count;

            SecondaryLine procBonus = default;
            if (baseStats.calculateValuesNew != null && baseLineCount > 0
                && enhanced.descriptions[0].IndexOf("Proc Chance", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                int at = Array.FindIndex(lines, l => l.ProcBase > 0f);
                if (at >= 0)
                {
                    procBonus = lines[at];
                    var rest = new List<SecondaryLine>(lines);
                    rest.RemoveAt(at);
                    lines = rest.ToArray();
                    capturedLines = lines;
                }
            }

            var folds = new List<KeyValuePair<int, BaseLineFolds.Fold>>(); // base line index -> fold
            // Every calculator type: LookingGlass uses calculateValuesFlat for Behemoth, Wisp and others.
            {
                string nameToken = ItemCatalog.GetItemDef(group.BaseItemIndex)?.nameToken;
                // Classic Items names are CLASSICITEMSRETURNS_ITEM_X_NAME, so drop the mod prefix first.
                const string classicPrefix = "CLASSICITEMSRETURNS_";
                if (nameToken != null && nameToken.StartsWith(classicPrefix, StringComparison.OrdinalIgnoreCase))
                    nameToken = nameToken.Substring(classicPrefix.Length);
                string token = TokenBody(nameToken);
                foreach (BaseLineFolds.Fold fold in BaseLineFolds.Find(token))
                {
                    int at = enhanced.descriptions.FindIndex(0, baseLineCount,
                        d => d.IndexOf(fold.BaseLabel, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (at < 0)
                        continue;
                    folds.Add(new KeyValuePair<int, BaseLineFolds.Fold>(at, fold));
                    if (fold.DropLabel != null)
                    {
                        lines = Array.FindAll(lines,
                            l => l.Description.IndexOf(fold.DropLabel, StringComparison.OrdinalIgnoreCase) < 0);
                        capturedLines = lines;
                    }
                }
            }
            string procText = procBonus.ProcBase > 0f ? enhanced.descriptions[0] : null;
            var foldTexts = new Dictionary<int, string>();
            foreach (KeyValuePair<int, BaseLineFolds.Fold> entry in folds)
                foldTexts[entry.Key] = enhanced.descriptions[entry.Key];

            // Runs before LookingGlass formats the lines, so a line is marked only while its value is changed.
            List<float> FoldBaseLines(List<float> values, CharacterMaster master, float luck, float proc)
            {
                if (procText != null)
                {
                    float before = values.Count > 0 ? values[0] : 0f;
                    FoldProc(values, master, captured, procBonus, luck, proc);
                    Mark(enhanced, 0, procText, values.Count > 0 && values[0] != before);
                }
                CharacterMaster owner = master != null ? master : TooltipContext.CurrentMaster;
                var unchanged = new Dictionary<int, float>(); // values before any fold
                foreach (KeyValuePair<int, BaseLineFolds.Fold> entry in folds)
                {
                    int at = entry.Key;
                    if (at >= values.Count)
                        continue;
                    if (!unchanged.ContainsKey(at))
                        unchanged[at] = values[at];
                    ItemQualityGroup source = captured;
                    if (entry.Value.UsesWispCopies
                        && !QualityStackHelper.TryGetGroup(RoR2Content.Items.ExplodeOnDeath.itemIndex, out source))
                        continue;
                    if (source != null && TooltipContext.TryGetCounts(owner, source, out ItemQualityCounts counts)
                        && counts.TotalQualityCount > 0)
                    {
                        values[at] = entry.Value.Apply(counts, values[at]);
                        if (entry.Value.LuckRolled && owner != null)
                            values[at] = LuckRolls.Apply(RollKind.Single, values[at], owner.luck);
                    }
                }
                foreach (KeyValuePair<int, float> before in unchanged)
                    Mark(enhanced, before.Key, foldTexts[before.Key], values[before.Key] != before.Value);
                return values;
            }

            MergeRule merge = FindMergeRule(baseStats, group, lines);
            SecondaryLine merged = default;
            if (merge != null)
            {
                merged = lines[0];
                lines = new SecondaryLine[0];
                capturedLines = lines;
                for (int i = 0; i < baseLineCount; i++)
                    enhanced.descriptions[i] = "<sprite name=\"Quality\"> " + enhanced.descriptions[i];
            }

            // Header: ValueType.None opens no style; PlainString adds no value (avoids leaked <style=... tags)
            if (merge == null)
            {
                enhanced.descriptions.Add(SecondaryHeaderLabel);
                enhanced.valueTypes.Add(ItemStatsDef.ValueType.None);
                enhanced.measurementUnits.Add(ItemStatsDef.MeasurementUnits.PlainString);
            }

            // Append secondary lines
            foreach (var line in lines)
            {
                enhanced.descriptions.Add(line.Description);
                enhanced.valueTypes.Add(line.ValueType);
                enhanced.measurementUnits.Add(line.Units);
            }

            // LookingGlass picks ONE calculator: New > Values > Body > Flat (see GetItemDescription).
            // Provide the richest path the base def had, always with master available for secondaries
            // when possible. Also fill calculateValues as a fallback so inventory-based secondaries work.
            int blc = baseLineCount;

            if (baseStats.calculateValuesNew != null)
            {
                var origNew = baseStats.calculateValuesNew;
                enhanced.calculateValuesNew = (luck, stackCount, proc) =>
                    FoldBaseLines(AppendSecondaries(origNew(luck, stackCount, proc), null, captured, capturedLines, blc, merge, merged),
                        null, luck, proc);
                // Prefer master path when LookingGlass falls through / other callers use calculateValues
                enhanced.calculateValues = (master, stackCount) =>
                {
                    float luck = master != null ? master.luck : 0f;
                    return FoldBaseLines(AppendSecondaries(origNew(luck, stackCount, 1f), master, captured, capturedLines, blc, merge, merged),
                        master, luck, 1f);
                };
            }
            else if (baseStats.calculateValues != null)
            {
                var orig = baseStats.calculateValues;
                enhanced.calculateValues = (master, stackCount) =>
                    FoldBaseLines(AppendSecondaries(orig(master, stackCount), master, captured, capturedLines, blc, merge, merged),
                        master, 0f, 1f);
            }
            else if (baseStats.calculateValuesBody != null)
            {
                var origBody = baseStats.calculateValuesBody;
                enhanced.calculateValuesBody = (body, stackCount) =>
                {
                    CharacterMaster master = body != null ? body.master : null;
                    return FoldBaseLines(AppendSecondaries(origBody(body, stackCount), master, captured, capturedLines, blc, merge, merged),
                        master, 0f, 1f);
                };
                enhanced.calculateValues = (master, stackCount) =>
                {
                    CharacterBody body = master != null ? master.GetBody() : null;
                    if (body != null)
                        return FoldBaseLines(AppendSecondaries(origBody(body, stackCount), master, captured, capturedLines, blc, merge, merged),
                            master, 0f, 1f);
                    return AppendSecondaries(new List<float>(), master, captured, capturedLines, blc, merge, merged);
                };
            }
            else if (baseStats.calculateValuesFlat != null)
            {
                var origFlat = baseStats.calculateValuesFlat;
                enhanced.calculateValues = (master, stackCount) =>
                    FoldBaseLines(AppendSecondaries(origFlat(stackCount), master, captured, capturedLines, blc, merge, merged),
                        master, 0f, 1f);
            }
            else
            {
                enhanced.calculateValues = (master, stackCount) =>
                    AppendSecondaries(new List<float>(), master, captured, capturedLines, blc, merge, merged);
            }

            return enhanced;
        }

        public static ItemStatsDef CreateSecondaryOnlyDef(ItemQualityGroup group, SecondaryLine[] lines)
        {
            ItemQualityGroup captured = group;
            SecondaryLine[] capturedLines = lines;

            var def = new ItemStatsDef();
            def.descriptions.Add(SecondaryHeaderLabel);
            def.valueTypes.Add(ItemStatsDef.ValueType.None);
            def.measurementUnits.Add(ItemStatsDef.MeasurementUnits.PlainString);
            foreach (var line in lines)
            {
                def.descriptions.Add(line.Description);
                def.valueTypes.Add(line.ValueType);
                def.measurementUnits.Add(line.Units);
            }

            def.calculateValues = (master, stackCount) =>
                AppendSecondaries(new List<float>(), master, captured, capturedLines, 0, null, default);
            def.calculateValuesBody = (body, stackCount) =>
            {
                CharacterMaster master = body != null ? body.master : null;
                return AppendSecondaries(new List<float>(), master, captured, capturedLines, 0, null, default);
            };

            return def;
        }

        private static void Mark(ItemStatsDef def, int index, string text, bool changed)
        {
            def.descriptions[index] = changed ? "<sprite name=\"Quality\"> " + text : text;
        }

        /// <summary>Recomputes the base proc chance with Quality's bonus added before proc coefficient and luck.</summary>
        private static List<float> FoldProc(List<float> values, CharacterMaster master, ItemQualityGroup group,
            SecondaryLine bonus, float luck, float procCoefficient)
        {
            if (bonus.ProcBase <= 0f || values.Count == 0)
                return values;
            if (master == null)
                master = TooltipContext.CurrentMaster;
            if (TooltipContext.TryGetCounts(master, group, out ItemQualityCounts counts))
            {
                float extra = bonus.Evaluate(counts);
                if (extra > 0f)
                    values[0] = LuckRolls.Apply(RollKind.Single, (bonus.ProcBase + extra) * procCoefficient, luck);
            }
            return values;
        }

        private static List<float> AppendSecondaries(
            List<float> baseValues,
            CharacterMaster master,
            ItemQualityGroup group,
            SecondaryLine[] lines,
            int baseLineCount,
            MergeRule merge,
            SecondaryLine merged)
        {
            List<float> values = baseValues != null ? new List<float>(baseValues) : new List<float>();

            bool baseComputed = values.Count >= baseLineCount;

            // Ensure we have exactly baseLineCount values from the base formula
            while (values.Count < baseLineCount)
                values.Add(0f);
            if (values.Count > baseLineCount)
                values.RemoveRange(baseLineCount, values.Count - baseLineCount);

            // calculateValuesNew only gets luck - fall back to stashed master from GetItemDescription
            if (master == null)
                master = TooltipContext.CurrentMaster;

            bool haveCounts = TooltipContext.TryGetCounts(master, group, out ItemQualityCounts counts);

            if (merge != null)
            {
                if (haveCounts && baseComputed)
                {
                    float bonus = merged.Evaluate(counts);
                    values[0] += bonus;

                    CharacterBody body = master.GetBody();
                    if (merge.SprintDividedLine >= 0 && body != null)
                        values[merge.SprintDividedLine] += bonus / body.sprintingSpeedMultiplier;
                }
                return values;
            }

            // Header line uses PlainString - LookingGlass still consumes one float
            values.Add(0f);

            for (int i = 0; i < lines.Length; i++)
            {
                float value = haveCounts ? lines[i].Evaluate(counts) : 0f;
                if (lines[i].WispWidened && haveCounts && value > 0f)
                    value = lines[i].PercentIncrease
                        ? lines[i].BaseRadius * (1f + value) * (1f + BaseLineFolds.WispRadiusBonus(master))
                        : (lines[i].BaseRadius + value) * (1f + BaseLineFolds.WispRadiusBonus(master));
                if (lines[i].FromMaster != null)
                    value = master != null ? lines[i].FromMaster(master) : 0f;
                // A line with no copies behind it stays 0 whatever the luck.
                if (value > 0f)
                    value = LuckRolls.Apply(lines[i].Roll, value, master.luck);
                values.Add(value);
            }

            return values;
        }
    }
}
