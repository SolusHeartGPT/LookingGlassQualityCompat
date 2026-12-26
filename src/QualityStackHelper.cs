// ----------------------------------------------------------------------------------------------------
// Reads how many copies of each tier a player has.
// ----------------------------------------------------------------------------------------------------
// IF QUALITY UPDATES: build errors here mean ItemQualityCounts or QualityCatalog changed.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Runtime.CompilerServices;
using RoR2;
using ItemQualities;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// Shared Quality stack resolution for LookingGlass tooltips.
    /// Base-item formulas need the full group total (base + all quality tiers).
    /// Secondary formulas need per-tier quality counts (or highest-tier-only).
    /// </summary>
    internal static class QualityStackHelper
    {
        /// <summary>
        /// Total stacks that count toward the shared base effect of an item:
        /// base copies + Uncommon + Rare + Epic + Legendary of that quality group.
        /// Returns the plain item count when the index is not in a quality group.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static int GetGroupTotalStacks(Inventory inventory, ItemIndex itemIndex)
        {
            if (inventory == null || itemIndex == ItemIndex.None)
                return 0;

            if (!TryGetGroup(itemIndex, out ItemQualityGroup group) || group == null)
            {
#pragma warning disable CS0618
                return inventory.GetItemCount(itemIndex);
#pragma warning restore CS0618
            }

            if (TryGetCounts(inventory, group, out ItemQualityCounts counts))
            {
                // BaseItemCount from GetItemCountsEffective is usually the normal
                // (non-quality) copies only; quality tiers are separate fields.
                int total = counts.BaseItemCount
                    + counts.UncommonCount
                    + counts.RareCount
                    + counts.EpicCount
                    + counts.LegendaryCount;
                if (total > 0)
                    return total;
            }

            // Explicit sum fallback (raw inventory counts per index)
#pragma warning disable CS0618
            int sum = Count(inventory, group.BaseItemIndex)
                + Count(inventory, group.UncommonItemIndex)
                + Count(inventory, group.RareItemIndex)
                + Count(inventory, group.EpicItemIndex)
                + Count(inventory, group.LegendaryItemIndex);
#pragma warning restore CS0618
            return sum;
        }

        /// <summary>
        /// Copies of the hovered quality tier only (0 if hovering the base item
        /// or the index is not a quality variant).
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static int GetTierOnlyStacks(Inventory inventory, ItemIndex itemIndex)
        {
            if (inventory == null || itemIndex == ItemIndex.None)
                return 0;

            if (!TryGetGroup(itemIndex, out ItemQualityGroup group) || group == null)
            {
#pragma warning disable CS0618
                return inventory.GetItemCount(itemIndex);
#pragma warning restore CS0618
            }

            if (itemIndex == group.BaseItemIndex)
                return 0;

#pragma warning disable CS0618
            return Count(inventory, itemIndex);
#pragma warning restore CS0618
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static bool TryGetGroup(ItemIndex itemIndex, out ItemQualityGroup group)
        {
            group = null;
            try
            {
                ItemQualityGroupIndex groupIdx = QualityCatalog.FindItemQualityGroupIndex(itemIndex);
                group = QualityCatalog.GetItemQualityGroup(groupIdx);
                return group != null;
            }
            catch
            {
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static bool TryGetCounts(Inventory inventory, ItemQualityGroup group, out ItemQualityCounts counts)
        {
            counts = default;
            if (inventory == null || group == null)
                return false;

            try
            {
#pragma warning disable CS0618
                counts = group.GetItemCountsEffective(inventory);
#pragma warning restore CS0618
                return true;
            }
            catch
            {
                try
                {
                    // Manual field fill if extension fails (struct layout may vary)
#pragma warning disable CS0618
                    counts = default;
                    counts.BaseItemCount = Count(inventory, group.BaseItemIndex);
                    counts.UncommonCount = Count(inventory, group.UncommonItemIndex);
                    counts.RareCount = Count(inventory, group.RareItemIndex);
                    counts.EpicCount = Count(inventory, group.EpicItemIndex);
                    counts.LegendaryCount = Count(inventory, group.LegendaryItemIndex);
#pragma warning restore CS0618
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// Highest quality tier present in the inventory for this group.
        /// None if no quality copies.
        /// </summary>
        public static QualityTier GetHighestTierPresent(ItemQualityCounts counts)
        {
            if (counts.LegendaryCount > 0) return QualityTier.Legendary;
            if (counts.EpicCount > 0) return QualityTier.Epic;
            if (counts.RareCount > 0) return QualityTier.Rare;
            if (counts.UncommonCount > 0) return QualityTier.Uncommon;
            return QualityTier.None;
        }

        private static int Count(Inventory inventory, ItemIndex index)
        {
            if (index == ItemIndex.None) return 0;
#pragma warning disable CS0618
            return inventory.GetItemCount(index);
#pragma warning restore CS0618
        }
    }
}
