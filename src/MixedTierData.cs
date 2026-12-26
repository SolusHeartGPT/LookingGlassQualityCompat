// ----------------------------------------------------------------------------------------------------
// Hand-written quality values. MOST LIKELY FILE TO NEED EDITS after a Quality update.
// ----------------------------------------------------------------------------------------------------
// Holds what the generator cannot work out from tooltip text: flat bonuses, "highest tier" values,
// custom formulas and corrections. Nothing here updates itself.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using LookingGlass.ItemStatsNameSpace;
using ItemQualities;
using UnityEngine;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// Values the generator cannot derive from tooltip text, mostly because mixed tiers do not simply add up.
    /// Each formula was read from Quality 0.8.8's compiled code. Re-check all of them when Quality updates.
    /// </summary>
    internal static class MixedTierData
    {
        // === HELPERS: pick the one that matches how Quality combines copies ===
        // Arguments are always in the order Uncommon, Rare, Epic, Legendary. 25% is written 0.25f.
        /// <summary>Highest tier's first-copy value, plus each owned tier's per-stack value for its extra copies.</summary>
        private static float FirstPlusExtras(ItemQualityCounts c, float[] first, float[] extra)
        {
            float best = c.LegendaryCount > 0 ? first[3]
                       : c.EpicCount > 0 ? first[2]
                       : c.RareCount > 0 ? first[1]
                       : c.UncommonCount > 0 ? first[0]
                       : 0f;
            return best
                + extra[0] * Math.Max(0, c.UncommonCount - 1)
                + extra[1] * Math.Max(0, c.RareCount - 1)
                + extra[2] * Math.Max(0, c.EpicCount - 1)
                + extra[3] * Math.Max(0, c.LegendaryCount - 1);
        }

        private static float Sum(ItemQualityCounts c, float u, float r, float e, float l)
        {
            return u * c.UncommonCount + r * c.RareCount + e * c.EpicCount + l * c.LegendaryCount;
        }

        /// <summary>A flat amount that applies once, plus a per-copy amount; 0 without quality copies.</summary>
        private static float Base(ItemQualityCounts c, float flat, float u, float r, float e, float l)
        {
            return c.TotalQualityCount > 0 ? flat + Sum(c, u, r, e, l) : 0f;
        }

        /// <summary>The value of the highest tier owned; 0 without quality copies.</summary>
        private static float Top(ItemQualityCounts c, float u, float r, float e, float l)
        {
            if (c.LegendaryCount > 0) return l;
            if (c.EpicCount > 0) return e;
            if (c.RareCount > 0) return r;
            return c.UncommonCount > 0 ? u : 0f;
        }

        /// <summary>Product of each tier's multiplier once per copy.</summary>
        private static float Product(ItemQualityCounts c, float u, float r, float e, float l)
        {
            return Mathf.Pow(u, c.UncommonCount) * Mathf.Pow(r, c.RareCount)
                 * Mathf.Pow(e, c.EpicCount) * Mathf.Pow(l, c.LegendaryCount);
        }

        private static float BehemothProc(ItemQualityCounts c)
        {
            return Sum(c, 0.1f, 0.3f, 0.7f, 0.9f);
        }

        // === Line(label, colour, unit, formula) ===
        // top: true      only the highest tier counts (hidden when ShowHighestTierLines is off)
        // roll:          RollKind.Single or Overflow when Quality rolls the chance with luck
        // procBase:      above 0 folds the line into the base "Proc Chance" line
        private static QualitySecondaryStats.SecondaryLine Line(string label, ItemStatsDef.ValueType vt,
            ItemStatsDef.MeasurementUnits units, Func<ItemQualityCounts, float> formula,
            bool top = false, RollKind roll = RollKind.None, float procBase = 0f)
        {
            return new QualitySecondaryStats.SecondaryLine
            {
                Description = "<sprite name=\"Quality\"> " + label + ": ",
                ValueType = vt, Units = units, Verified = true, Custom = formula, Roll = roll, ProcBase = procBase,
                Kind = top ? SecondaryKind.Highest : SecondaryKind.Sum,
            };
        }

        // === HAND-WRITTEN LINES ===
        // Key = item token (ITEM_<KEY>_NAME). "Quality code" names the classes in ItemQualities.dll to re-read
        // when tools/check_update.py reports them as changed.
        private static readonly Dictionary<string, QualitySecondaryStats.SecondaryLine[]> Items =
            new Dictionary<string, QualitySecondaryStats.SecondaryLine[]>(StringComparer.OrdinalIgnoreCase)
        {
            // Quality code: Items.AttackSpeedPerNearbyAllyOrEnemy, Items.AttackSpeedPerNearbyColliderQualityController
            ["ATTACKSPEEDPERNEARBYALLYORENEMY"] = new[]
            {
                Line("Attack speed per buff", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => FirstPlusExtras(c, new[] { 0.05f, 0.1f, 0.2f, 0.35f }, new[] { 0.025f, 0.05f, 0.1f, 0.15f })),
                Line("Radius per buff", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters,
                    c => FirstPlusExtras(c, new[] { 2.5f, 5f, 10f, 20f }, new[] { 1f, 2.5f, 5f, 10f })),
            },
            // Assumes the vanilla explosion's own proc coefficient is 0, as Quality's tooltip does.
            // Quality code: Items.Behemoth
            ["BEHEMOTH"] = new[]
            {
                Line("Explosion proc coefficient", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.ProcCoeff,
                    c => Mathf.Min(1f, BehemothProc(c))),
                Line("Extra explosion TOTAL damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Mathf.Max(0f, BehemothProc(c) - 1f) * 0.5f),
            },
            // Quality code: Items.BossDamageBonus, Items.BossDamageBonusQualityItemBehavior
            ["BOSSDAMAGEBONUS"] = new[]
            {
                Line("Mark duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds,
                    c => Base(c, 10f, 5f, 10f, 15f, 20f)),
            },
            // Quality code: Items.DronesDropDynamite, Items.DronesDropDynamiteQualityItemBehavior
            ["DRONESDROPDYNAMITE"] = new[]
            {
                Line("Max absorbed (base damage)", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Base(c, 4f, 1f, 2f, 4f, 6f)),
                Line("Drone explosion radius", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters,
                    c => Base(c, 15f, 5f, 10f, 15f, 20f)),
            },
            // Quality code: Items.IncreasePrimaryDamage, Items.IncreasePrimaryDamageQualityDotZoneController
            ["INCREASEPRIMARYDAMAGE"] = new[]
            {
                Line("Lightning storm TOTAL damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Base(c, 4f, 8f, 12f, 14f, 16f)),
            },
            // Quality code: Items.ShockDamageAura, Items.TeleportOnLowHealth, Items.TeleportOnLowHealthQualityItemBehavior
            ["TELEPORTONLOWHEALTH"] = new[]
            {
                Line("Orb recharge time", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds,
                    c => c.TotalQualityCount > 0
                        ? 10f * Mathf.Pow(0.9f, c.UncommonCount) * Mathf.Pow(0.7f, c.RareCount)
                              * Mathf.Pow(0.5f, c.EpicCount) * Mathf.Pow(0.25f, c.LegendaryCount)
                        : 0f),
            },
            // Quality code: Items.AlienHead
            ["ALIENHEAD"] = new[]
            {
                Line("Cooldown cut chance on kill (100% = 1s)", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.15f,0.35f,0.75f,1f), roll: RollKind.Overflow),
            },
            // Quality code: Items.BeetleGland — on-hit-taken effects on the Guard repeat this many times
            ["BEETLEGLAND"] = new[]
            {
                Line("On-take-damage triggers on Guard", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number,
                    c => Sum(c, 1f, 3f, 6f, 10f)),
            },
            // Quality code: Items.ItemDropChanceOnKill (Sonorous Whispers)
            // Code multiplies green weight by (1+boost) and red weight by (1+boost)^2 where boost = 1/2/4/8 per U/R/E/L.
            ["ITEMDROPCHANCEONKILL"] = new[]
            {
                Line("Green drop weight mult", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number,
                    c => 1f + Sum(c, 1f, 2f, 4f, 8f)),
                Line("Red drop weight mult", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number,
                    c =>
                    {
                        float boost = Sum(c, 1f, 2f, 4f, 8f);
                        return (1f + boost) * (1f + boost);
                    }),
                Line("Rarity weight boost", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number,
                    c => Sum(c, 1f, 2f, 4f, 8f)),
            },
            // Quality code: Items.BearVoid
            ["BEARVOID"] = new[]
            {
                Line("Fog radius", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters,
                    c => Top(c, 15f,25f,40f,60f), top: true),
                Line("Void damage taken in fog", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.03f,0.05f,0.08f,0.1f) * c.TotalQualityCount, top: true),
            },
            // Quality code: Items.BleedOnHitVoid
            ["BLEEDONHITVOID"] = new[]
            {
                Line("Collapse damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.1f,0.2f,0.3f,0.5f)),
            },
            // Quality code: Items.ChainLightningVoid
            ["CHAINLIGHTNINGVOID"] = new[]
            {
                Line("Extra lightning TOTAL damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Mathf.Max(0f, 0.2f + Sum(c, 0.1f,0.3f,0.5f,0.8f) - 1f) * 0.5f),
            },
            // Quality code: Items.Dagger
            ["DAGGER"] = new[]
            {
                Line("Extra daggers", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Number,
                    c => Sum(c, 2f,5f,8f,10f)),
            },
            // Quality code: Items.DroneWeapons, Items.DroneWeaponsQualityItemBehavior
            ["DRONEWEAPONS"] = new[]
            {
                Line("Drone elite chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.1f,0.25f,0.5f,0.75f), roll: RollKind.Overflow),
                Line("Drone revive chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.1f,0.2f,0.3f,0.4f), top: true, roll: RollKind.Single),
            },
            // Quality code: Items.Duplicator, Items.DuplicatorQualityItemBehavior
            ["DUPLICATOR"] = new[]
            {
                Line("Summon share chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.15f,0.3f,0.5f,0.8f), roll: RollKind.Overflow),
                Line("Temporary copies per pickup", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number,
                    c => Top(c, 0f,2f,2f,3f), top: true),
            },
            // Quality code: Items.ElementalRingVoid, Items.ElementalRingVoidBlackHoleProjectileController
            ["ELEMENTALRINGVOID"] = new[]
            {
                Line("Black hole radius", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters,
                    c => Top(c, 20f,25f,35f,45f), top: true),
                Line("Black hole recharge", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds,
                    c => Top(c, 18f,15f,12f,10f), top: true),
            },
            // Quality code: Items.EnergizedOnEquipmentUse, Items.EnergizedOnEquipmentUseItemBehavior
            ["ENERGIZEDONEQUIPMENTUSE"] = new[]
            {
                Line("War Horn attack speed", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.1f,0.3f,0.6f,1f)),
                Line("War Horn cooldown reduction", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Mathf.Min(1f, Base(c, 0.1f, 0.1f,0.3f,0.5f,0.9f))),
            },
            // Quality code: Items.EquipmentMagazineVoid
            ["EQUIPMENTMAGAZINEVOID"] = new[]
            {
                Line("Extra Special cooldown reduction", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.1f,0.2f,0.4f,0.55f), top: true),
            },
            // Quality code: Items.ExtraStatsOnLevelUp
            ["EXTRASTATSONLEVELUP"] = new[]
            {
                Line("Levels gained on removal", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number,
                    c => Sum(c, 1f,2f,3f,5f)),
                Line("Monster levels removed", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number,
                    c => Sum(c, 2f,4f,6f,8f)),
            },
            // Quality code: Items.FallBoots
            ["FALLBOOTS"] = new[]
            {
                Line("Minimum stomp damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 1f,2f,3f,5f)),
                Line("Maximum stomp damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 10f,20f,30f,50f)),
                Line("Fall distance needed reduction", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => (1f - Product(c, 0.9f,0.8f,0.7f,0.6f))),
            },
            // Quality code: Items.FireballsOnHit
            ["FIREBALLSONHIT"] = new[]
            {
                Line("Extra magma balls", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Number,
                    c => Sum(c, 2f,4f,6f,8f)),
                Line("Extra explosion radius", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Meters,
                    c => Top(c, 3f,6f,9f,13f), top: true),
            },
            // Quality code: Items.Firework
            ["FIREWORK"] = new[]
            {
                Line("Large firework chance", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.15f,0.3f,0.6f,1f), top: true, roll: RollKind.Single),
                Line("Large firework size bonus", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 1f,2f,3f,5f)),
                Line("Large firework damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 1f,1.5f,2.5f,3f)),
            },
            // Quality code: Items.FreeChest
            ["FREECHEST"] = new[]
            {
                Line("Extra delivery chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.5f,0.75f,1f,1.5f), roll: RollKind.Overflow),
            },
            // Quality code: Items.IncreaseDamageOnMultiKill
            ["INCREASEDAMAGEONMULTIKILL"] = new[]
            {
                Line("Extra buff duration", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds,
                    c => Sum(c, 1f,3f,5f,7f)),
                Line("Stacks lost per expiry", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number,
                    c => Top(c, 10f,5f,3f,1f), top: true),
            },
            // Quality code: Items.JumpDamageStrike
            ["JUMPDAMAGESTRIKE"] = new[]
            {
                Line("Charge used per discharge", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.75f,0.5f,0.25f,0.1f), top: true),
            },
            // Quality code: Items.MinorConstructOnKill, Items.MinorConstructOnKillQualityItemBehavior
            ["MINORCONSTRUCTONKILL"] = new[]
            {
                Line("Construct chance on equipment use", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.2f,0.3f,0.65f,1f), top: true, roll: RollKind.Single),
                Line("Shield bubble recharge", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Seconds,
                    c => Top(c, 8f,4f,2f,1f), top: true),
            },
            // Quality code: Items.Missile
            ["MISSILE"] = new[]
            {
                Line("Base missile proc bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.02f,0.04f,0.06f,0.1f), top: true, procBase: 0.1f),
            },
            // Quality code: Items.MoreMissile, Items.MoreMissileQualityItemBehavior
            ["MOREMISSILE"] = new[]
            {
                Line("Extra missile chance", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.5f,1f,1.5f,2.5f), roll: RollKind.Overflow),
                Line("Skill missile damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.5f,1f,1.5f,2f), top: true),
            },
            // Quality code: Items.MushroomVoidQualityItemBehavior
            ["MUSHROOMVOID"] = new[]
            {
                Line("Healing orb per second (max health)", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.01f,0.03f,0.05f,0.1f)),
            },
            // Quality code: Items.NovaOnLowHealth, Items.NovaOnLowHealthQualityItemBehavior
            ["NOVAONLOWHEALTH"] = new[]
            {
                Line("Nova health threshold", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.35f,0.5f,0.75f,0.9f), top: true),
                Line("Lesser nova damage", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 7f,15f,30f,60f)),
                Line("Lesser nova chance from explosions", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.02f,0.04f,0.06f,0.08f), top: true, roll: RollKind.Single),
            },
            // Quality code: Items.PearlQualityItemBehavior
            ["PEARL"] = new[]
            {
                Line("Base health regen per second", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Number,
                    c => Sum(c, 3f,0f,0f,0f)),
                Line("Max health bonus", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.2f,0f,0f,0f)),
                Line("Flat shield", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Number,
                    c => c.RareCount > 0 ? 50f : 0f),
                Line("Max shield bonus", ItemStatsDef.ValueType.Healing, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0f,0.8f,0f,0f)),
                Line("Armor bonus", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0f,0f,0.5f,0f)),
                Line("Damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0f,0f,0f,0.4f)),
            },
            // Quality code: Items.Phasing
            ["PHASING"] = new[]
            {
                Line("Stealth health threshold", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => c.TotalQualityCount > 0 ? 1f - 0.75f * Product(c, 0.9f,0.75f,0.5f,0.25f) : 0f),
            },
            // Quality code: Items.PrimarySkillShuriken, Items.ShurikenProjectileController
            ["PRIMARYSKILLSHURIKEN"] = new[]
            {
                Line("Reload time reduction", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.1f,0.3f,0.5f,1f) / (1f + Sum(c, 0.1f,0.3f,0.5f,1f))),
                Line("Shuriken size", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.3f,0.6f,1f,1.5f)),
                Line("Reload-on-kill chance", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.2f,0.4f,0.7f,1f), top: true, roll: RollKind.Single),
            },
            // Quality code: Items.ShockNearby
            ["SHOCKNEARBY"] = new[]
            {
                Line("Zap and on/off interval reduction", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => (1f - Product(c, 0.9f,0.8f,0.7f,0.5f))),
            },
            // Quality code: Items.Squid
            ["SQUID"] = new[]
            {
                Line("Turret damage bonus", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.3f,0.4f,0.5f,0.6f)),
                Line("Turret upgrade chance on kill", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.2f,0.3f,0.4f,0.5f), top: true, roll: RollKind.Single),
            },
            // Quality code: Items.StunAndPierceProjectileController
            ["STUNANDPIERCE"] = new[]
            {
                Line("Bounce chance", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Sum(c, 0.75f,1.5f,3f,5f), roll: RollKind.Overflow),
            },
            // Quality code: Items.TitanGoldDuringTP
            ["TITANGOLDDURINGTP"] = new[]
            {
                Line("Aurelionite attack speed", ItemStatsDef.ValueType.Damage, ItemStatsDef.MeasurementUnits.Percentage,
                    c => Top(c, 0.2f,0.5f,1f,2.5f), top: true),
            },
            // Quality code: Items.WardOnLevel
            ["WARDONLEVEL"] = new[]
            {
                Line("Max warbanner attack speed stacks", ItemStatsDef.ValueType.Utility, ItemStatsDef.MeasurementUnits.Number,
                    c => Sum(c, 30f,40f,50f,60f)),
            },
        };

        // === CORRECTIONS to generated lines ===
        // Used where Quality's code disagrees with its own tooltip. If Quality fixes one, delete that block.
        // A new correction for an item with no hand-written entry also needs its token in the early return below.
        // Blocks that match on a label ("Beam width", "Max jump speed") break silently if labels.py renames it.
        /// <summary>Adds the lines above to the generated ones and applies the corrections.</summary>
        public static QualitySecondaryStats.SecondaryLine[] Apply(string token, QualitySecondaryStats.SecondaryLine[] generated)
        {
            if (token == null)
                return generated;

            bool hasExtra = Items.TryGetValue(token, out var extra);
            if (!hasExtra && !token.Equals("ELEMENTALRINGVOID", StringComparison.OrdinalIgnoreCase)
                && !token.Equals("ROBOBALLBUDDY", StringComparison.OrdinalIgnoreCase)
                && !token.Equals("JUMPBOOST", StringComparison.OrdinalIgnoreCase)
                && !token.Equals("ICERING", StringComparison.OrdinalIgnoreCase))
                return generated;

            var lines = new List<QualitySecondaryStats.SecondaryLine>();
            if (generated != null)
            {
                foreach (var line in generated)
                {
                    var copy = line;
                    // Quality's code swaps Rare and Epic here relative to its own tooltips.
                    if (token.Equals("BOSSDAMAGEBONUS", StringComparison.OrdinalIgnoreCase)
                        && copy.Units == ItemStatsDef.MeasurementUnits.Percentage)
                    {
                        copy.Rare = 0.015f;
                        copy.Epic = 0.0125f;
                        copy.Verified = true;
                    }
                    // Quality adds a flat 200% once on top of the per-copy values; the tooltip text hides it.
                    if (token.Equals("ELEMENTALRINGVOID", StringComparison.OrdinalIgnoreCase))
                        copy.Custom = c => Base(c, 2f, 3f, 4f, 5f, 6f);
                    // The code sets the beam's radius to 1/3/8/14 m; the tooltip says 2/4/8/14 m "wide".
                    if (token.Equals("ROBOBALLBUDDY", StringComparison.OrdinalIgnoreCase)
                        && copy.Description.Contains("Beam width"))
                    {
                        copy.Description = copy.Description.Replace("Beam width", "Beam radius");
                        copy.Uncommon = 1f;
                        copy.Rare = 3f;
                        copy.Verified = true;
                    }
                    // The cap is 5 jumps per quality copy, each jump worth the sum of all copies' bonuses,
                    // so it grows with the square of the stack; the tooltip shows it as linear.
                    if (token.Equals("JUMPBOOST", StringComparison.OrdinalIgnoreCase)
                        && copy.Description.Contains("Max jump speed"))
                    {
                        copy.Custom = c => 5f * c.TotalQualityCount * Sum(c, 0.2f,0.4f,0.7f,1f);
                        copy.Verified = true;
                    }
                    // Ice Ring: Quality stores the reduction coefficient (5/10/20/40% per U/R/E/L) and applies
                    // threshold = 1 - (1 - default)/(1 + reduction). Tooltip shows the coefficient as a Sum,
                    // not the intermediate hyperbolic of that coefficient alone.
                    if (token.Equals("ICERING", StringComparison.OrdinalIgnoreCase)
                        && copy.Units == ItemStatsDef.MeasurementUnits.Percentage)
                    {
                        copy.Kind = SecondaryKind.Sum;
                        copy.Custom = null;
                        copy.Verified = true;
                    }
                    lines.Add(copy);
                }
            }
            if (hasExtra)
                lines.AddRange(extra);
            return lines.Count > 0 ? lines.ToArray() : null;
        }
    }
}
