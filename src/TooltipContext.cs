// ----------------------------------------------------------------------------------------------------
// Remembers the current tooltip's owner and the "with another stack" preview.
// ----------------------------------------------------------------------------------------------------
// Nothing here depends on Quality's numbers.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Runtime.CompilerServices;
using RoR2;
using ItemQualities;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// LookingGlass's preferred calculator path (calculateValuesNew) only receives luck,
    /// not CharacterMaster. Stash the master from GetItemDescription so secondary formulas
    /// can still read quality tier counts from the inventory.
    /// </summary>
    internal static class TooltipContext
    {
        [ThreadStatic]
        private static CharacterMaster _master;

        public static CharacterMaster CurrentMaster
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _master;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => _master = value;
        }

        /// <summary>Set while LookingGlass builds a "with another stack" tooltip for this item.</summary>
        [ThreadStatic]
        public static ItemIndex PreviewItem;

        [ThreadStatic]
        public static bool HasPreview;

        /// <summary>Tier counts from the inventory, plus the previewed copy if there is one.</summary>
        public static bool TryGetCounts(CharacterMaster master, ItemQualityGroup group, out ItemQualityCounts counts)
        {
            counts = default;
            if (master == null || master.inventory == null || group == null)
                return false;

            if (!QualityStackHelper.TryGetCounts(master.inventory, group, out counts))
                return false;

            if (HasPreview && PreviewItem != ItemIndex.None)
            {
                if (PreviewItem == group.BaseItemIndex) counts.BaseItemCount++;
                else if (PreviewItem == group.UncommonItemIndex) counts.UncommonCount++;
                else if (PreviewItem == group.RareItemIndex) counts.RareCount++;
                else if (PreviewItem == group.EpicItemIndex) counts.EpicCount++;
                else if (PreviewItem == group.LegendaryItemIndex) counts.LegendaryCount++;
            }

            return true;
        }
    }
}
