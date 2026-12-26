// ----------------------------------------------------------------------------------------------------
// Which chance lines are affected by luck (57 Leaf Clover, Purity).
// ----------------------------------------------------------------------------------------------------
// IF QUALITY UPDATES: check that changed classes still call RollUtil.CheckRoll (Single) or
// RollUtil.GetOverflowRoll (Overflow) with the owner's master or luck.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

namespace LookingGlassQualityCompat
{
    /// <summary>How a chance line is rolled in Quality, which decides how luck applies to it.</summary>
    internal enum RollKind : byte
    {
        /// <summary>Not a roll; show the value as is.</summary>
        None,
        /// <summary>One RollUtil.CheckRoll: capped at 100%.</summary>
        Single,
        /// <summary>RollUtil.GetOverflowRoll: each full 100% is guaranteed and the remainder is rolled.</summary>
        Overflow,
    }

    /// <summary>Chance lines confirmed in Quality 0.8.8's code to be rolled with the owner's luck.</summary>
    internal static class LuckRolls
    {
        // === CHANCE ITEMS ===
        // Marks every line of that item whose label contains "chance". If an item has chance lines that roll
        // differently, leave it out of this list and set roll: on each line in MixedTierData.cs. Right: the class.
        private static readonly Dictionary<string, RollKind> Items =
            new Dictionary<string, RollKind>(StringComparer.OrdinalIgnoreCase)
            {
                ["BLEEDONHITANDEXPLODE"] = RollKind.Single,     // Items.BleedOnHitAndExplode
                ["CRITATLOWERELEVATION"] = RollKind.Overflow,   // Items.CritAtLowerElevation
                ["CRITDAMAGE"] = RollKind.Overflow,             // Items.CritDamage
                ["DELAYEDDAMAGE"] = RollKind.Single,            // Items.DelayedDamage
                ["EQUIPMENTMAGAZINE"] = RollKind.Single,        // Items.EquipmentMagazineQualityItemBehavior
                ["ICICLE"] = RollKind.Single,                   // Items.Icicle
                ["LIGHTNINGSTRIKEONHIT"] = RollKind.Single,     // Items.LightningStrikeOnHit
                ["PERMANENTDEBUFFONHIT"] = RollKind.Single,     // Items.PermanentDebuffOnHit
                ["MISSILE"] = RollKind.Single,                  // Items.Missile
                ["PHASING"] = RollKind.Single,
                ["PERMAFROST"] = RollKind.Single,                 // Permafrost freeze proc uses a luck-aware single roll.                  // Items.Phasing
                ["SECONDARYSKILLMAGAZINE"] = RollKind.Single,   // Items.SecondarySkillMagazineQualityItemBehavior
                ["SHAREDSUFFERING"] = RollKind.Single,          // Items.SharedSuffering, Items.SharedSufferingOrbController
                ["SLOWONHIT"] = RollKind.Single,                // Items.SlowOnHit
                ["SPRINTWISP"] = RollKind.Single,               // Items.SprintWisp
                // Not listed: GHOSTONKILL (a bonus to the base chance, rolled as one total) and
                // HEALINGPOTION (the line is a per-item increase, not the rolled chance).
            };

        /// <summary>Returns a copy of the lines with the item's chance line marked.</summary>
        public static QualitySecondaryStats.SecondaryLine[] Mark(string token, QualitySecondaryStats.SecondaryLine[] lines)
        {
            if (lines == null || token == null || !Items.TryGetValue(token, out RollKind kind))
                return lines;

            var copy = (QualitySecondaryStats.SecondaryLine[])lines.Clone();
            for (int i = 0; i < copy.Length; i++)
            {
                if (copy[i].Description.IndexOf("chance", StringComparison.OrdinalIgnoreCase) >= 0)
                    copy[i].Roll = kind;
            }
            return copy;
        }

        /// <summary>Effective chance (as a fraction) for this luck, matching RoR2.Util.CheckRoll.</summary>
        public static float Apply(RollKind kind, float chance, float luck)
        {
            if (kind == RollKind.None)
                return chance;

            if (kind == RollKind.Single)
                chance = Mathf.Min(chance, 1f);

            float guaranteed = Mathf.Floor(chance);
            float rest = chance - guaranteed;
            int extraRolls = Mathf.CeilToInt(Mathf.Abs(luck));

            if (luck > 0f)
                rest = 1f - Mathf.Pow(1f - rest, extraRolls + 1);
            else if (luck < 0f)
                rest = Mathf.Pow(rest, extraRolls + 1);

            return guaranteed + rest;
        }
    }
}
