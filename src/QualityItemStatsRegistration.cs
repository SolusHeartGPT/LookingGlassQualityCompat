// ----------------------------------------------------------------------------------------------------
// Registers an entry for every quality item and equipment after the game loads.
// ----------------------------------------------------------------------------------------------------
// IF QUALITY UPDATES: only needs edits if QualityCatalog or ItemQualityGroup change (build errors),
// or a fifth quality tier appears. A new item needs no change here.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LookingGlass.ItemStatsNameSpace;
using RoR2;
using UnityEngine;
using ItemQualities;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// Mirrors LookingGlass ItemStatsDef entries onto Quality variants for:
    ///   - vanilla / Quality base game items
    ///   - ClassicItemsQuality (Classic Items Returns)
    ///   - MoreQuality (Starstorm 2 + Hallowed Concepts)
    ///   - Faithful (SpilledSoup items with quality variants)
    ///
    /// Groups are read from QualityCatalog after content load. Items without a
    /// LookingGlass base definition get a fallback quality-stack breakdown.
    /// </summary>
    internal static class QualityItemStatsRegistration
    {
        private static bool _done;
        private static bool _registered;

        /// <summary>Every LookingGlass entry we wrote, with what was there before, so it can be undone.</summary>
        private static readonly List<(IDictionary<int, ItemStatsDef> Table, int Key, ItemStatsDef Previous, ItemStatsDef Written)> Changes =
            new List<(IDictionary<int, ItemStatsDef> Table, int Key, ItemStatsDef Previous, ItemStatsDef Written)>();

        /// <summary>Entries with quality lines for white items, swapped in by the tooltip patch.</summary>
        /// <remarks>Source is the entry Enhanced was built from (null if there was none), so a later replacement can be detected.</remarks>
        internal static readonly Dictionary<int, (ItemStatsDef Source, ItemStatsDef Enhanced)> BaseItemDefs =
            new Dictionary<int, (ItemStatsDef Source, ItemStatsDef Enhanced)>();

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static void Init()
        {
            RoR2Application.onLoad += OnLoad;
        }

        /// <summary>Re-creates all entries with the current settings. Does nothing before the first registration.</summary>
        public static void Rebuild()
        {
            if (!_registered) return;

            // Newest first. An entry another mod has replaced since is left alone.
            for (int i = Changes.Count - 1; i >= 0; i--)
            {
                var change = Changes[i];
                change.Table.TryGetValue(change.Key, out ItemStatsDef current);
                if (!ReferenceEquals(current, change.Written)) continue;

                if (change.Previous != null)
                    change.Table[change.Key] = change.Previous;
                else
                    change.Table.Remove(change.Key);
            }
            Changes.Clear();
            BaseItemDefs.Clear();

            _done = false;
            TryRegisterAll();
        }

        private static void Set(IDictionary<int, ItemStatsDef> table, int key, ItemStatsDef statsDef)
        {
            table.TryGetValue(key, out ItemStatsDef previous);
            Changes.Add((table, key, previous, statsDef));
            table[key] = statsDef;
        }

        private static void OnLoad()
        {
            RoR2Application.onLoad -= OnLoad;
            if (RoR2Application.instance != null)
                RoR2Application.instance.StartCoroutine(RegisterWhenReady());
            else
                TryRegisterAll();
        }

        /// <summary>
        /// Wait for Quality + addon content packs (ClassicItemsQuality, MoreQuality,
        /// Faithful, Starstorm 2) to finish registering item quality groups.
        /// </summary>
        private static IEnumerator RegisterWhenReady()
        {
            // MoreQuality / Faithful / ClassicItemsQuality register quality groups + LookingGlass
            // stats after content load - allow extra frames/time so we do not race them.
            bool lateAddons = Plugin.HasMoreQuality || Plugin.HasFaithful || Plugin.HasClassicItemsQuality;
            int frames = lateAddons ? 12 : 5;
            for (int i = 0; i < frames; i++)
                yield return null;

            float maxWait = lateAddons ? 4f : 1.5f;
            float elapsed = 0f;
            int lastCount = 0;

            while (elapsed < maxWait)
            {
                int count = QualityCatalog.ItemQualityGroupCount;
                if (count > 0 && count == lastCount)
                {
                    // Stable for a moment - register
                    TryRegisterAll();
                    if (_done)
                        yield break;
                }
                lastCount = count;
                yield return new WaitForSeconds(0.25f);
                elapsed += 0.25f;
                _done = false;
            }

            // Final attempt regardless
            _done = false;
            TryRegisterAll();
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void TryRegisterAll()
        {
            if (_done) return;

            int mirroredFromBase = 0;
            int fallbackRegistered = 0;
            int secondaryEnhanced = 0;
            int groupsSeen = 0;

            try
            {
                int groupCount = QualityCatalog.ItemQualityGroupCount;
                if (groupCount <= 0)
                {
                    Plugin.Log.LogDebug("QualityCatalog has no item quality groups yet.");
                    return;
                }

                _done = true;
                _registered = true;

                for (int i = 0; i < groupCount; i++)
                {
                    ItemQualityGroup group = GetGroupByIndex(i);
                    if (group == null) continue;
                    groupsSeen++;

                    ItemIndex baseIndex = group.BaseItemIndex;
                    if (baseIndex == ItemIndex.None) continue;

                    // We supply ClassicItemsQuality's lines, so replace anything an older build of it registered.
                    bool replace = ClassicItemsStats.Owns(baseIndex);

                    bool hasSecondary = QualitySecondaryStats.TryGetSecondaries(baseIndex, out var secondaryLines);

                    ItemStatsDef statsDef;
                    if (ItemDefinitions.allItemDefinitions.TryGetValue((int)baseIndex, out ItemStatsDef baseStats) && baseStats != null)
                    {
                        if (hasSecondary)
                        {
                            statsDef = QualitySecondaryStats.CreateEnhancedDef(baseStats, group, secondaryLines);
                            BaseItemDefs[(int)baseIndex] = (baseStats, statsDef);
                            secondaryEnhanced++;
                        }
                        else
                        {
                            statsDef = baseStats;
                        }
                        statsDef = WithoutChance(statsDef);
                        mirroredFromBase += TryAdd(group.UncommonItemIndex, statsDef, replace);
                        mirroredFromBase += TryAdd(group.RareItemIndex, statsDef, replace);
                        mirroredFromBase += TryAdd(group.EpicItemIndex, statsDef, replace);
                        mirroredFromBase += TryAdd(group.LegendaryItemIndex, statsDef, replace);
                    }
                    else
                    {
                        // ClassicItemsQuality may have registered its own LookingGlass entry for an item
                        // we don't supply ourselves. If it has any tier registered, leave the
                        // group alone.
                        if (!replace && Plugin.HasClassicItemsQuality && GroupAlreadyHasLookingGlassStats(group))
                            continue;

                        // Starstorm / Hallowed / Faithful / other items with no LookingGlass formula
                        if (hasSecondary)
                        {
                            statsDef = QualitySecondaryStats.CreateSecondaryOnlyDef(group, secondaryLines);
                            secondaryEnhanced++;
                        }
                        else
                        {
                            statsDef = CreateQualityStackFallback(group);
                        }
                        if (!ItemDefinitions.allItemDefinitions.ContainsKey((int)baseIndex))
                            BaseItemDefs[(int)baseIndex] = (null, statsDef);
                        fallbackRegistered += TryAdd(group.UncommonItemIndex, statsDef, replace);
                        fallbackRegistered += TryAdd(group.RareItemIndex, statsDef, replace);
                        fallbackRegistered += TryAdd(group.EpicItemIndex, statsDef, replace);
                        fallbackRegistered += TryAdd(group.LegendaryItemIndex, statsDef, replace);
                    }
                }

                string extras = "";
                if (Plugin.HasClassicItemsQuality) extras += " ClassicItemsQuality";
                if (Plugin.HasMoreQuality) extras += " MoreQuality";
                if (Plugin.HasFaithful) extras += " Faithful";
                if (extras.Length > 0) extras = " (" + extras.Trim() + ")";

                Plugin.Log.LogInfo(
                    $"Quality -> LookingGlass ItemStats: " +
                    $"mirrored {mirroredFromBase} variants from existing LookingGlass defs, " +
                    $"registered {fallbackRegistered} fallback entries, " +
                    $"enhanced {secondaryEnhanced} groups with Quality secondary formulas " +
                    $"across {groupsSeen} groups.{extras}");

                RegisterEquipmentGroups();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Failed to register quality ItemStatsDefs: {e}");
                _done = true;
            }
        }

        /// <summary>
        /// Quality already counts every tier in the white item's effective stack, so only the white entry may
        /// appear in LookingGlass's skill-icon proc list. Quality variants get a copy with hasChance off.
        /// </summary>
        private static ItemStatsDef WithoutChance(ItemStatsDef source)
        {
            if (!source.hasChance)
                return source;

            return new ItemStatsDef
            {
                isScrap = source.isScrap,
                hasChance = false,
                chanceScaling = source.chanceScaling,
                descriptions = source.descriptions,
                valueTypes = source.valueTypes,
                measurementUnits = source.measurementUnits,
                calculateValuesBody = source.calculateValuesBody,
                calculateValues = source.calculateValues,
                calculateValuesFlat = source.calculateValuesFlat,
                calculateValuesNew = source.calculateValuesNew
            };
        }

        /// <summary>
        /// Mirror LookingGlass equipment stats onto Quality equipment variants.
        /// </summary>
        private static void RegisterEquipmentGroups()
        {
            int mirrored = 0;
            int groups = 0;
            try
            {
                int count = QualityCatalog.EquipmentQualityGroupCount;
                for (int i = 0; i < count; i++)
                {
                    EquipmentQualityGroup group = GetEquipmentGroupByIndex(i);
                    if (group == null) continue;
                    groups++;

                    EquipmentIndex baseIndex = group.BaseEquipmentIndex;
                    if (baseIndex == EquipmentIndex.None) continue;

                    ItemStatsDef baseStats = null;
                    ItemDefinitions.allEquipmentDefinitions?.TryGetValue((int)baseIndex, out baseStats);

                    EquipmentIndex[] tiers =
                    {
                        group.UncommonEquipmentIndex, group.RareEquipmentIndex,
                        group.EpicEquipmentIndex, group.LegendaryEquipmentIndex,
                    };
                    // ClassicItemsQuality's equipment descriptions already show their numbers.
                    EquipmentDef baseDef = EquipmentCatalog.GetEquipmentDef(baseIndex);
                    bool classic = Plugin.HasClassicItemsQuality && baseDef != null && baseDef.nameToken != null
                        && baseDef.nameToken.StartsWith("CLASSICITEMSRETURNS_", StringComparison.OrdinalIgnoreCase);

                    for (int tier = 0; tier < tiers.Length; tier++)
                    {
                        if (classic && ItemDefinitions.allEquipmentDefinitions != null
                            && ItemDefinitions.allEquipmentDefinitions.TryGetValue((int)tiers[tier], out ItemStatsDef theirs))
                        {
                            Changes.Add((ItemDefinitions.allEquipmentDefinitions, (int)tiers[tier], theirs, null));
                            ItemDefinitions.allEquipmentDefinitions.Remove((int)tiers[tier]);
                        }

                        ItemStatsDef statsDef = EquipmentStats.Create(baseStats, baseIndex, tier);
                        mirrored += TryAddEquipment(tiers[tier], statsDef);
                    }
                }

                Plugin.Log.LogInfo(
                    $"Quality -> LookingGlass EquipmentStats: registered {mirrored} variants " +
                    $"across {groups} equipment quality groups.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Equipment quality registration skipped or partial: {e.Message}");
            }
        }

        private static EquipmentQualityGroup GetEquipmentGroupByIndex(int index)
        {
            EquipmentQualityGroupIndex groupIndex = default;
            unsafe
            {
                *(int*)&groupIndex = index;
            }
            return QualityCatalog.GetEquipmentQualityGroup(groupIndex);
        }

        private static int TryAddEquipment(EquipmentIndex index, ItemStatsDef statsDef)
        {
            if (index == EquipmentIndex.None || statsDef == null) return 0;
            if (ItemDefinitions.allEquipmentDefinitions == null) return 0;
            int key = (int)index;
            if (ItemDefinitions.allEquipmentDefinitions.ContainsKey(key))
                return 0;
            Set(ItemDefinitions.allEquipmentDefinitions, key, statsDef);
            return 1;
        }

        private static ItemStatsDef CreateQualityStackFallback(ItemQualityGroup group)
        {
            ItemQualityGroup captured = group;

            var def = new ItemStatsDef();
            def.descriptions.Add("<sprite name=\"QualityUncommon\"> Uncommon stacks: ");
            def.valueTypes.Add(ItemStatsDef.ValueType.Utility);
            def.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Number);

            def.descriptions.Add("<sprite name=\"QualityRare\"> Rare stacks: ");
            def.valueTypes.Add(ItemStatsDef.ValueType.Utility);
            def.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Number);

            def.descriptions.Add("<sprite name=\"QualityEpic\"> Epic stacks: ");
            def.valueTypes.Add(ItemStatsDef.ValueType.Utility);
            def.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Number);

            def.descriptions.Add("<sprite name=\"QualityLegendary\"> Legendary stacks: ");
            def.valueTypes.Add(ItemStatsDef.ValueType.Utility);
            def.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Number);

            def.descriptions.Add("Total effective stacks: ");
            def.valueTypes.Add(ItemStatsDef.ValueType.Stack);
            def.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Number);

            def.calculateValues = (CharacterMaster master, int stackCount) =>
            {
                List<float> values = new List<float>(5);
                int uncommon = 0, rare = 0, epic = 0, legendary = 0, total = stackCount;

                try
                {
                    if (TooltipContext.TryGetCounts(master, captured, out ItemQualityCounts counts))
                    {
                        uncommon = counts.UncommonCount;
                        rare = counts.RareCount;
                        epic = counts.EpicCount;
                        legendary = counts.LegendaryCount;
                        total = counts.BaseItemCount + uncommon + rare + epic + legendary;
                    }
                }
                catch
                {
                }

                values.Add(uncommon);
                values.Add(rare);
                values.Add(epic);
                values.Add(legendary);
                values.Add(total);
                return values;
            };

            return def;
        }

        private static ItemQualityGroup GetGroupByIndex(int index)
        {
            ItemQualityGroupIndex groupIndex = default;
            unsafe
            {
                *(int*)&groupIndex = index;
            }
            return QualityCatalog.GetItemQualityGroup(groupIndex);
        }

        private static int TryAdd(ItemIndex qualityIndex, ItemStatsDef statsDef, bool replace)
        {
            if (qualityIndex == ItemIndex.None) return 0;

            int key = (int)qualityIndex;
            if (!replace && ItemDefinitions.allItemDefinitions.ContainsKey(key))
                return 0;

            Set(ItemDefinitions.allItemDefinitions, key, statsDef);
            return 1;
        }

        /// <summary>
        /// True when LookingGlass already has stats for any index in the group
        /// (typically because ClassicItemsQuality registered them).
        /// </summary>
        private static bool GroupAlreadyHasLookingGlassStats(ItemQualityGroup group)
        {
            return HasDef(group.BaseItemIndex)
                || HasDef(group.UncommonItemIndex)
                || HasDef(group.RareItemIndex)
                || HasDef(group.EpicItemIndex)
                || HasDef(group.LegendaryItemIndex);
        }

        private static bool HasDef(ItemIndex index)
        {
            return index != ItemIndex.None
                && ItemDefinitions.allItemDefinitions.ContainsKey((int)index);
        }
    }
}
