// ----------------------------------------------------------------------------------------------------
// Quality bonuses added into a number LookingGlass already shows, not listed separately.
// ----------------------------------------------------------------------------------------------------
// IF QUALITY UPDATES: re-check the classes behind StickyBomb, PrimarySkillShuriken, ChainLightningVoid,
//   EquipmentMagazineVoid, Pearl, and ExplodeOnDeath (its hook list decides WidenedByWisp).
// ----------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using ItemQualities;
using RoR2;
using UnityEngine;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// Quality bonuses that change a number LookingGlass already shows. The bonus goes into that line,
    /// and the separate quality line that repeated it is dropped. Formulas read from Quality 0.8.8.
    /// (AtG's proc chance is handled by SecondaryLine.ProcBase, because it also needs luck.)
    /// </summary>
    internal static class BaseLineFolds
    {
        internal sealed class Fold
        {
            public string BaseLabel;   // LookingGlass's line
            public string DropLabel;   // our line that it replaces; null to keep every line
            public bool UsesWispCopies; // counts come from quality Will-o'-the-wisp, not the hovered item
            public bool LuckRolled;     // the folded value is a chance that luck rerolls
            public Func<ItemQualityCounts, float, float> Apply;
        }

        // === FOLDS ===
        // BaseLabel must match LookingGlass's line text and DropLabel ours (both case-insensitive substrings).
        // The numbers here are separate copies of the ones in the generated data: update both.
        private static readonly Dictionary<string, Fold> Folds =
            new Dictionary<string, Fold>(StringComparer.OrdinalIgnoreCase)
        {
            // Quality replaces Mortar Tube's base proc chance, so show it on the base "Chance" line.
            ["MORTARTUBE"] = new Fold
            {
                BaseLabel = "Chance", DropLabel = "Quality proc", LuckRolled = true,
                Apply = (c, chance) => (c.LegendaryCount > 0 ? .20f : c.EpicCount > 0 ? .16f : c.RareCount > 0 ? .14f : .12f)
                    * ClassicItemsStats.GlobalStrength(),
            },
            ["STICKYBOMB"] = new Fold
            {
                BaseLabel = "Explosion Radius", DropLabel = "Bomb size",
                // GetStickyBombScaleMultiplier also scales the blast radius.
                Apply = (c, radius) => radius * (1f + Sum(c, 0.2f, 0.5f, 1f, 2f)),
            },
            ["PRIMARYSKILLSHURIKEN"] = new Fold
            {
                BaseLabel = "Shuriken Cooldown", DropLabel = "Reload time reduction",
                Apply = (c, seconds) => seconds / (1f + Sum(c, 0.1f, 0.3f, 0.5f, 1f)),
            },
            ["CHAINLIGHTNINGVOID"] = new Fold
            {
                BaseLabel = "Proc Coefficient", DropLabel = "proc coefficient bonus",
                Apply = (c, coefficient) => Mathf.Min(1f, coefficient + Sum(c, 0.1f, 0.3f, 0.5f, 0.8f)),
            },
            ["EQUIPMENTMAGAZINEVOID"] = new Fold
            {
                BaseLabel = "Special Cooldown Reduction", DropLabel = "Extra Special cooldown reduction",
                // Multiplies the remaining cooldown; the highest tier picks the multiplier.
                Apply = (c, reduction) => 1f - (1f - reduction)
                    * (c.LegendaryCount > 0 ? 0.45f : c.EpicCount > 0 ? 0.6f : c.RareCount > 0 ? 0.8f : 0.9f),
            },
            ["PEARL"] = new Fold
            {
                BaseLabel = "Health Bonus", DropLabel = "Max health bonus",
                // Only Uncommon copies add health (healthMultAdd).
                Apply = (c, bonus) => bonus + 0.2f * c.UncommonCount,
            },
        };

        // ExplodeOnDeath.GetExplosionRadius. Our "All explosion radius bonus" line on Wisp itself stays.
        private static readonly Fold Wisp = new Fold
        {
            BaseLabel = "Radius", UsesWispCopies = true,
            Apply = (c, radius) => radius * (1f + Sum(c, 0.25f, 0.5f, 1f, 2f)),
        };

        // Items whose LookingGlass radius is an explosion that Quality hooks: delayed blasts, projectile
        // explosions, Behemoth's on-hit blast, the Gasoline burst and the Faraday Spur discharge.
        private static readonly HashSet<string> WidenedByWisp = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "EXPLODEONDEATH", "EXPLODEONDEATHVOID", "IGNITEONKILL", "BEHEMOTH", "STICKYBOMB",
            "BLEEDONHITANDEXPLODE", "JUMPDAMAGESTRIKE",
        };

        /// <summary>How much wider quality Will-o'-the-wisp makes this player's explosions (2 = +200%).</summary>
        public static float WispRadiusBonus(CharacterMaster master)
        {
            return QualityStackHelper.TryGetGroup(RoR2Content.Items.ExplodeOnDeath.itemIndex, out ItemQualityGroup wisp)
                && TooltipContext.TryGetCounts(master, wisp, out ItemQualityCounts counts)
                ? Wisp.Apply(counts, 1f) - 1f : 0f;
        }

        private static float Sum(ItemQualityCounts c, float u, float r, float e, float l)
        {
            return u * c.UncommonCount + r * c.RareCount + e * c.EpicCount + l * c.LegendaryCount;
        }

        /// <summary>Every fold for one item, in the order they apply. Empty when there is none.</summary>
        public static List<Fold> Find(string token)
        {
            var found = new List<Fold>();
            if (token == null)
                return found;
            if (Folds.TryGetValue(token, out Fold own))
                found.Add(own);
            if (WidenedByWisp.Contains(token))
                found.Add(Wisp);
            return found;
        }
    }
}
