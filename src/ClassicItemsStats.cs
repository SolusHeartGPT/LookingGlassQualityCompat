// ----------------------------------------------------------------------------------------------------
// Quality lines for ClassicItemsQuality's items. Written from ClassicItemsQuality 1.0.30 (Hotfix83).
// ----------------------------------------------------------------------------------------------------
// Depends on ClassicItemsQuality, NOT on base Quality: tools/check_update.py does not watch it.
// T(c, u, r, e, l) = highest tier's value times that mod's strength setting. See the helpers below.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using ItemQualities;
using LookingGlass.ItemStatsNameSpace;
using RoR2;
using UnityEngine;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// Quality lines for ClassicItemsQuality's Classic Items Returns items. Formulas and constants are taken from
    /// ClassicItemsQuality 1.0.13 (Effects/EffectHooks.cs): the highest tier owned picks the value and the total
    /// number of quality copies scales it. Keep in step with that mod.
    /// </summary>
    internal static class ClassicItemsStats
    {
        private const string TokenPrefix = "CLASSICITEMSRETURNS_ITEM_";
        private const string TokenSuffix = "_NAME";

        private static Dictionary<string, QualitySecondaryStats.SecondaryLine[]> _table;
        private static Func<string, bool> _isEnabled;
        private static ConfigEntry<float> _strength;

        public static bool TryGet(string nameToken, out QualitySecondaryStats.SecondaryLine[] lines)
        {
            lines = null;
            if (!Plugin.HasClassicItemsQuality || nameToken == null
                || !nameToken.StartsWith(TokenPrefix, StringComparison.OrdinalIgnoreCase)
                || !nameToken.EndsWith(TokenSuffix, StringComparison.OrdinalIgnoreCase))
                return false;
            if (_table == null)
                _table = Build();
            string body = nameToken.Substring(TokenPrefix.Length, nameToken.Length - TokenPrefix.Length - TokenSuffix.Length);
            return _table.TryGetValue(body, out lines);
        }

        /// <summary>True when we supply this item's lines, replacing anything ClassicItemsQuality registered.</summary>
        public static bool Owns(ItemIndex baseIndex)
        {
            ItemDef def = ItemCatalog.GetItemDef(baseIndex);
            return def != null && TryGet(def.nameToken, out _);
        }

        // ---------- ClassicItemsQuality's config (optional, by reflection) ----------

        private static QualitySecondaryStats.SecondaryLine FromPlayer(
            QualitySecondaryStats.SecondaryLine line, System.Func<RoR2.CharacterMaster, float> read)
        {
            line.FromMaster = read;
            return line;
        }

        private static void ReadConfig()
        {
            Type config = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "ClassicItemsQuality")
                ?.GetType("ClassicItemsQuality.Config.ModConfig");
            MethodInfo enabled = config?.GetMethod("IsItemEnabled", BindingFlags.Public | BindingFlags.Static);
            if (enabled != null)
                _isEnabled = (Func<string, bool>)Delegate.CreateDelegate(typeof(Func<string, bool>), enabled);
            _strength = config?.GetField("GlobalEffectStrength", BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null) as ConfigEntry<float>;
            if (config == null || enabled == null || _strength == null)
                Plugin.Log.LogWarning("ClassicItemsQuality config not found; its toggles and strength are ignored.");
        }

        private static float Strength => _strength != null ? _strength.Value : 1f;

        // ---------- helpers ----------

        private static int Tier(ItemQualityCounts c)
        {
            if (c.LegendaryCount > 0) return 3;
            if (c.EpicCount > 0) return 2;
            if (c.RareCount > 0) return 1;
            return c.UncommonCount > 0 ? 0 : -1;
        }

        /// <summary>ModConfig.Tier: the highest tier's value times the global strength.</summary>
        private static float T(ItemQualityCounts c, float u, float r, float e, float l)
        {
            int tier = Tier(c);
            return tier < 0 ? 0f : (tier == 0 ? u : tier == 1 ? r : tier == 2 ? e : l) * Strength;
        }

        /// <summary>ModConfig.TierInt: as T, rounded.</summary>
        private static float TI(ItemQualityCounts c, int u, int r, int e, int l)
        {
            return Mathf.RoundToInt(T(c, u, r, e, l));
        }

        private static int Q(ItemQualityCounts c) => c.TotalQualityCount;

        /// <summary>A fixed value from ClassicItemsQuality's tuning fields (not scaled by strength); 0 without copies.</summary>
        private static float K(ItemQualityCounts c, float value) => Q(c) == 0 ? 0f : value;

        /// <summary>Global strength setting, for EquipmentStats.</summary>
        internal static float GlobalStrength()
        {
            if (_table == null) _table = Build();
            return Strength;
        }

        private static int Extra(ItemQualityCounts c) => Mathf.Max(0, c.TotalQualityCount - 1);

        private static CharacterBody Body()
        {
            CharacterMaster master = TooltipContext.CurrentMaster;
            return master != null ? master.GetBody() : null;
        }

        private static float EnergyCellAtFullEffect(ItemQualityCounts c)
        {
            return Q(c) == 0 ? 0f : Mathf.Clamp01(T(c, .08f, .12f, .16f, .24f) + T(c, .04f, .06f, .08f, .12f) * Extra(c));
        }

        // ---------- table ----------

        private static Dictionary<string, QualitySecondaryStats.SecondaryLine[]> Build()
        {
            ReadConfig();
            var table = new Dictionary<string, QualitySecondaryStats.SecondaryLine[]>(StringComparer.OrdinalIgnoreCase);
            const ItemStatsDef.ValueType Dmg = ItemStatsDef.ValueType.Damage;
            const ItemStatsDef.ValueType Heal = ItemStatsDef.ValueType.Healing;
            const ItemStatsDef.ValueType Util = ItemStatsDef.ValueType.Utility;
            const ItemStatsDef.MeasurementUnits Pct = ItemStatsDef.MeasurementUnits.Percentage;
            const ItemStatsDef.MeasurementUnits Num = ItemStatsDef.MeasurementUnits.Number;
            const ItemStatsDef.MeasurementUnits Sec = ItemStatsDef.MeasurementUnits.Seconds;
            const ItemStatsDef.MeasurementUnits Met = ItemStatsDef.MeasurementUnits.Meters;

            // key = token body; toggle = ClassicItemsQuality's name for the item
            void Item(string key, string toggle, params QualitySecondaryStats.SecondaryLine[] lines)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    Func<ItemQualityCounts, float> formula = lines[i].Custom;
                    lines[i].Custom = c => _isEnabled == null || _isEnabled(toggle) ? formula(c) : 0f;
                }
                table[key] = lines;
            }

            QualitySecondaryStats.SecondaryLine L(string label, ItemStatsDef.ValueType type,
                ItemStatsDef.MeasurementUnits units, Func<ItemQualityCounts, float> formula,
                RollKind roll = RollKind.None, SecondaryKind kind = SecondaryKind.Sum)
            {
                return new QualitySecondaryStats.SecondaryLine
                {
                    Description = "<sprite name=\"Quality\"> " + label + ": ",
                    ValueType = type, Units = units, Verified = true,
                    Custom = formula, Roll = roll, Kind = kind,
                };
            }

            Item("MYSTERIOUSVIAL", "MysteriousVial",
                L("Overhealing stored", Heal, Pct, c => T(c, .10f, .15f, .22f, .30f) * Q(c)),
                L("Healing reserve cap (max health)", Heal, Pct, c => T(c, .05f, .08f, .12f, .18f) * Q(c)));
            Item("FIRESHIELD", "FireShield",
                L("Burning ground strength (vs. Molotov)", Dmg, Pct, c => T(c, .25f, .50f, .75f, 1f) * Q(c)),
                L("Burning ground radius", Util, Met, c => T(c, 5f, 6f, 7f, 8f), kind: SecondaryKind.Highest),
                L("Burning ground duration", Util, Sec, c => T(c, 2f, 3f, 4f, 5f), kind: SecondaryKind.Highest),
                L("Extra fire pools", Dmg, Num, c => Q(c) == 0 ? 0f : Mathf.Min(6f, TI(c, 1, 1, 2, 3) + Extra(c)), kind: SecondaryKind.Custom));
            Item("BITTERROOT", "BitterRoot",
                L("Kill-regeneration bonus", Heal, Pct, c => T(c, .25f, .35f, .50f, .75f) * Q(c)),
                L("Overhealing turned into barrier", Heal, Pct, c => T(c, .08f, .15f, .22f, .30f), kind: SecondaryKind.Highest));
            Item("LIFESAVINGS", "LifeSavings",
                L("Gold every 3 seconds", Util, Num, c => TI(c, 4, 5, 6, 8) * Q(c)),
                L("Interest rate", Util, Pct, c => T(c, .01f, .02f, .03f, .05f) + T(c, .005f, .01f, .015f, .025f) * Extra(c), kind: SecondaryKind.Custom),
                L("Maximum interest payout", Util, Num, c => TI(c, 20, 40, 80, 150), kind: SecondaryKind.Highest),
                L("Interest interval", Util, Sec, c => T(c, 5f, 4f, 3f, 2f), kind: SecondaryKind.Highest));
            Item("WEAKENONCONTACT", "WeakenOnContact",
                L("Contagion cloud radius", Util, Met, c => T(c, 12f, 14f, 16f, 18f), kind: SecondaryKind.Highest),
                L("Contagion cloud duration", Util, Sec, c => T(c, 2f, 2.5f, 3f, 3.5f), kind: SecondaryKind.Highest),
                L("Contagion cloud cooldown", Util, Sec, c =>
                {
                    float cooldown = T(c, 3f, 2.5f, 2f, 1.5f);
                    return Q(c) == 0 ? 0f : Mathf.Max(cooldown * .5f, cooldown - .25f * Extra(c));
                }, kind: SecondaryKind.Custom));
            Item("SNAKEEYES", "SnakeEyes",
                L("Stack chance on critical kill", Util, Pct, c => T(c, .08f, .15f, .28f, .50f), RollKind.Single, kind: SecondaryKind.Highest),
                L("Crit damage per Snake Eyes stack", Dmg, Pct, c => T(c, .02f, .03f, .04f, .05f) * Q(c)));
            Item("PENNY", "RazorPenny",
                L("Bleed chance on critical hit", Dmg, Pct,
                    c => Q(c) == 0 ? 0f : Mathf.Min(1f, T(c, .10f, .20f, .30f, .40f) * (1f + .5f * Extra(c))), RollKind.Single, SecondaryKind.Custom),
                L("Bloodlust attack speed", Dmg, Pct, c => Q(c) == 0 ? 0f : T(c, .10f, .20f, .30f, .40f) * (1f + .5f * Extra(c)), kind: SecondaryKind.Custom));
            Item("ARCANEBLADES", "ArcaneBlades",
                L("Spectral blade damage", Dmg, Pct, c => T(c, .8f, 1.2f, 1.8f, 2.5f), kind: SecondaryKind.Highest),
                L("Spectral blades per volley", Dmg, Num, c => Q(c) == 0 ? 0f : Q(c), kind: SecondaryKind.Custom));
            Item("56LEAFCLOVER", "Clover",
                L("Pity gained per failed roll", Util, Pct, c => T(c, .02f, .03f, .04f, .06f) * Q(c)));
            Item("ARMSRACE", "ArmsRace",
                L("Marked-target damage bonus", Dmg, Pct, c => T(c, .05f, .08f, .12f, .18f) * Q(c)),
                L("Missile chain chance", Util, Pct, c => T(c, .05f, .10f, .20f, .35f), RollKind.Single, kind: SecondaryKind.Highest),
                L("Chain range bonus", Util, Pct, c => T(c, .10f, .20f, .40f, .70f), kind: SecondaryKind.Highest));
            Item("GOLDENGUN", "GoldenGun",
                L("Bonus gold chance", Util, Pct, c => T(c, .08f, .13f, .18f, .25f), RollKind.Single, kind: SecondaryKind.Highest),
                L("Gold per proc", Util, Num, c => Q(c) == 0 ? 0f
                    : (TI(c, 1, 2, 4, 10) + Mathf.Floor((Run.instance ? Run.instance.GetRunStopwatch() : 0f) / 300f)) * Q(c)));
            Item("PRISONSHACKLES", "PrisonShackles",
                L("Extra damage chance", Dmg, Pct, c => T(c, .10f, .15f, .25f, .40f), RollKind.Single, kind: SecondaryKind.Highest),
                L("Extra damage", Dmg, Pct, c => Q(c) == 0 ? 0f : T(c, .10f, .20f, .30f, .40f) + .10f * Strength * Extra(c), kind: SecondaryKind.Custom));
            Item("SMARTSHOPPER", "SmartShopper",
                L("Gold burst chance", Util, Pct, c => T(c, .08f, .14f, .24f, .40f), RollKind.Single, kind: SecondaryKind.Highest),
                L("Gold per burst", Util, Num, c => TI(c, 6, 10, 18, 30) * Q(c)),
                L("Purchase cashback", Util, Pct, c => T(c, .10f, .15f, .20f, .30f), kind: SecondaryKind.Highest),
                L("Cashback movement speed", Util, Pct, c => T(c, .075f, .15f, .28f, .40f) * Q(c)),
                L("Cashback buff duration", Util, Sec, c => K(c, 10f), kind: SecondaryKind.Highest));
            Item("TOUGHTIMES", "ToughTimes",
                L("Armor per temporary stack", Util, Num, c => T(c, 4f, 7f, 11f, 16f), kind: SecondaryKind.Highest),
                L("Maximum temporary stacks", Util, Num, c => Q(c) == 0 ? 0f : TI(c, 5, 6, 7, 8) + Extra(c), kind: SecondaryKind.Custom),
                L("Armor buff duration", Util, Sec, c => K(c, 4f), kind: SecondaryKind.Highest));
            Item("JEWEL", "LockedJewel",
                L("Extra Jewel Orb barrier", Heal, Pct, c => T(c, .05f, .10f, .15f, .20f) * Q(c)),
                L("Barrier decay pause after purchase", Heal, Sec, c => T(c, 3f, 5f, 7f, 10f), kind: SecondaryKind.Highest),
                L("Armor while barrier is up", Util, Num, c => T(c, 10f, 15f, 25f, 40f) * Q(c)));
            Item("ENERGYCELL", "EnergyCell",
                L("Attack speed and cooldown reduction now", Dmg, Pct, c =>
                {
                    CharacterBody body = Body();
                    float missing = body && body.healthComponent
                        ? 1f - Mathf.Clamp01(body.healthComponent.combinedHealthFraction) : 0f;
                    return EnergyCellAtFullEffect(c) * Mathf.Lerp(T(c, .25f, .35f, .50f, .65f), 1f, missing);
                }, kind: SecondaryKind.Custom),
                L("Maximum at zero health", Dmg, Pct, EnergyCellAtFullEffect, kind: SecondaryKind.Custom));
            Item("RUSTYJETPACK", "RustyJetpack",
                L("Jump height bonus", Util, Pct, c => Q(c) == 0 ? 0f
                    : T(c, .10f, .15f, .25f, .40f) + T(c, .05f, .10f, .15f, .20f) * Extra(c), kind: SecondaryKind.Custom),
                L("Air control bonus", Util, Pct, c => Q(c) == 0 ? 0f
                    : T(c, .10f, .15f, .25f, .40f) + T(c, .05f, .10f, .15f, .20f) * Extra(c), kind: SecondaryKind.Custom),
                L("Extra jump recharge", Util, Sec, c => T(c, 6f, 5f, 4f, 3f), kind: SecondaryKind.Highest));
            Item("ROYALMEDALLION", "RoyalMedallion",
                L("Royal Favor orb proc chance on Elite hit", Util, Pct,
                    c => T(c, .05f, .10f, .18f, .30f), RollKind.Single, kind: SecondaryKind.Highest),
                L("Royal Favor duration per pickup", Util, Sec,
                    c => T(c, 3f, 4f, 5f, 6f), kind: SecondaryKind.Highest),
                L("Maximum Royal Favor stacks (oldest refreshes at the cap)", Util, Num,
                    c => TI(c, 10, 12, 15, 20), kind: SecondaryKind.Highest),
                L("Royal Favor base potency per pickup", Util, Pct,
                    c => T(c, .50f, .50f, .50f, .50f), kind: SecondaryKind.Highest),
                L("Additional potency per extra quality copy", Util, Pct,
                    c => .25f * Math.Max(0, Q(c) - 1f), kind: SecondaryKind.Highest),
                L("Maximum potency per Royal Favor stack", Util, Pct,
                    c => T(c, 2f, 2f, 2f, 2f), kind: SecondaryKind.Highest),
                L("Damage bonus per 100% Royal Favor potency", Dmg, Pct,
                    c => T(c, .03f, .03f, .03f, .03f), kind: SecondaryKind.Highest),
                L("Attack speed bonus per 100% Royal Favor potency", Dmg, Pct,
                    c => T(c, .06f, .06f, .06f, .06f), kind: SecondaryKind.Highest),
                L("Movement speed bonus per 100% Royal Favor potency", Util, Pct,
                    c => T(c, .10f, .10f, .10f, .10f), kind: SecondaryKind.Highest),
                L("Level-scaled regeneration per 100% Royal Favor potency", Heal, Num,
                    c => T(c, 1f, 1f, 1f, 1f), kind: SecondaryKind.Highest));
            Item("GUARDIANSHEART", "GuardiansHeart",
                L("Shield capacity bonus", Heal, Pct, c => T(c, .03f, .06f, .12f, .20f) * Q(c)),
                L("Armor after shield break", Util, Num, c => T(c, 5f, 10f, 20f, 35f), kind: SecondaryKind.Highest),
                L("Speed after shield break", Util, Pct, c => T(c, .10f, .15f, .25f, .40f), kind: SecondaryKind.Highest),
                L("Shield-break bonus duration", Util, Sec, c => T(c, 2.5f, 3f, 4f, 5f), kind: SecondaryKind.Highest));
            Item("MORTARTUBE", "MortarTube",
                L("Quality proc", Dmg, Pct, c => T(c, .12f, .14f, .16f, .20f), RollKind.Single, kind: SecondaryKind.Highest),
                L("Large mortar chance", Dmg, Pct, c => Q(c) == 0 ? 0f : Mathf.Min(1f, T(c, .12f, .20f, .30f, .40f) * Q(c)), RollKind.Single, kind: SecondaryKind.Custom),
                L("Large mortar damage", Dmg, Pct, c => T(c, 3f, 4f, 5f, 6f) * Q(c)),
                L("Large mortar size", Util, Pct, c => T(c, 1.25f, 1.5f, 1.75f, 2f), kind: SecondaryKind.Highest),
                FromPlayer(L("Explosion radius bonus from Will-o'-the-wisp", Util, Pct, c => 0f, kind: SecondaryKind.Custom),
                    BaseLineFolds.WispRadiusBonus));
            Item("THALLIUM", "Thallium",
                L("Attack speed reduction when saturated", Util, Pct, c => Q(c) == 0 ? 0f
                    : Mathf.Clamp01(T(c, .20f, .25f, .30f, .35f) + T(c, .10f, .125f, .15f, .20f) * Extra(c)), kind: SecondaryKind.Custom),
                L("Armor reduction when saturated", Util, Num, c => Q(c) == 0 ? 0f
                    : T(c, 10f, 15f, 20f, 25f) + 10f * Strength * Extra(c), kind: SecondaryKind.Custom),
                L("Ticks to saturate", Util, Num, c => K(c, 4f), kind: SecondaryKind.Highest),
                L("Lethal Dose (of victim's damage)", Dmg, Pct, c => T(c, 1f, 1.5f, 2.25f, 3.5f) * (1f + .5f * Extra(c)), kind: SecondaryKind.Custom));
            Item("PERMAFROST", "Permafrost",
                L("Death-shatter damage", Dmg, Pct, c => Q(c) == 0 ? 0f
                    : T(c, 2.5f, 3f, 4f, 6f) + T(c, 2f, 2.5f, 3.8f, 5f) * Extra(c), kind: SecondaryKind.Custom),
                L("Death-shatter radius", Util, Met, c => Q(c) == 0 ? 0f : 12f + 6f * Extra(c), kind: SecondaryKind.Custom),
                L("Chill duration on shatter", Util, Sec, c => 4f, kind: SecondaryKind.Highest));
            Item("WICKEDRING", "WickedRing",
                L("Crit damage per 1% crit over 100%", Dmg, Pct, c => T(c, .005f, .0075f, .01f, .015f), kind: SecondaryKind.Highest),
                L("Crit damage cap", Dmg, Pct, c => Q(c) == 0 ? 0f : T(c, .5f, .75f, 1f, 1.5f) + .5f * Extra(c), kind: SecondaryKind.Custom));
            Item("HYPERTHREADER", "HyperThreader",
                L("Fracture chance", Util, Pct, c => T(c, .10f, .125f, .15f, .20f), RollKind.Single, kind: SecondaryKind.Highest),
                L("Fracture burn damage over 4s", Dmg, Pct, c => T(c, 2f, 3f, 4.5f, 7f) * Q(c)),
                L("Red barrage chance when a laser chain ends", Dmg, Pct, c => T(c, .08f, .10f, .12f, .15f), RollKind.Single, kind: SecondaryKind.Highest),
                L("Red barrage strikes", Dmg, Num, c => TI(c, 3, 3, 4, 5), kind: SecondaryKind.Highest),
                L("Damage per barrage strike", Dmg, Pct, c => K(c, .80f), kind: SecondaryKind.Highest),
                L("Barrage cooldown", Util, Sec, c => K(c, 1f), kind: SecondaryKind.Highest));
            // Hit List and Access Codes use the team's copies; these figures use yours (exact when solo).
            Item("HITLIST", "HitList",
                L("Extra marked targets", Dmg, Num, c => TI(c, 0, 1, 1, 2)),
                L("Damage after a marked kill", Dmg, Pct, c => T(c, .10f, .20f, .35f, .60f) * Q(c)),
                L("Damage bonus duration", Util, Sec, c => Q(c) == 0 ? 0f : T(c, 3f, 4f, 6f, 8f) + 2f * Extra(c), kind: SecondaryKind.Custom));
            Item("USB", "ClassifiedAccessCodes",
                L("Extra orbital barrages", Dmg, Num, c => Q(c) == 0 ? 0f : TI(c, 1, 2, 3, 4) + Q(c), kind: SecondaryKind.Custom),
                L("Barrage damage", Dmg, Pct, c => K(c, 20f), kind: SecondaryKind.Highest),
                L("Barrage radius", Util, Met, c => K(c, 10f), kind: SecondaryKind.Highest),
                L("Barrage duration", Util, Sec, c => K(c, 6f), kind: SecondaryKind.Highest),
                L("Barrage stun", Util, Sec, c => K(c, 3f), kind: SecondaryKind.Highest));
            Item("MUCONSTRUCT", "MuConstruct",
                L("Attack and move speed per Overcharge", Dmg, Pct, c => T(c, .04f, .04f, .05f, .05f)),
                L("Maximum Overcharge stacks", Util, Num, c => TI(c, 3, 5, 6, 8) * Q(c)),
                L("Overcharge duration", Util, Sec, c => K(c, 6f), kind: SecondaryKind.Highest),
                L("Overclock laser damage", Dmg, Pct, c => T(c, 3f, 4f, 5f, 6f), kind: SecondaryKind.Highest),
                L("Overclock targets", Dmg, Num, c => Q(c) == 0 ? 0f : TI(c, 1, 2, 3, 5) + Extra(c), kind: SecondaryKind.Custom));

            return table;
        }
    }
}
