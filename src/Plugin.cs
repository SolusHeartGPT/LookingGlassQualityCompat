// ----------------------------------------------------------------------------------------------------
// Plugin entry point: versions, config options, which other mods are present.
// ----------------------------------------------------------------------------------------------------
// IF QUALITY UPDATES: update the Quality dependency in manifest.json. Start with docs/UPDATING.md.
// RELEASING: the version lives in manifest.json, PluginVersion below and the .csproj.
// ----------------------------------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace LookingGlassQualityCompat
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(LookingGlassGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(QualityGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(ClassicItemsQualityGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(ClassicItemsReturnsGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(MoreQualityGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(FaithfulGUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(RiskOfOptionsGUID, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.LookingGlassQualityCompat";
        public const string PluginName = "LookingGlass Quality Compat";
        public const string PluginVersion = "1.22.4";

        public const string LookingGlassGUID = "droppod.lookingglass";
        public const string QualityGUID = "com.Gorakh.ItemQualities";
        public const string ClassicItemsQualityGUID = "com.ClassicItemsQuality.ClassicItemsQuality";
        public const string ClassicItemsReturnsGUID = "com.RiskySleeps.ClassicItemsReturns";
        public const string MoreQualityGUID = "com.rewouh.MoreQuality";
        public const string FaithfulGUID = "SpilledSoup.Faithful";
        public const string RiskOfOptionsGUID = "com.rune580.riskofoptions";

        internal static ManualLogSource Log;
        internal static bool HasClassicItemsQuality;
        internal static bool HasMoreQuality;
        internal static bool HasFaithful;

        /// <summary>
        /// When true, LookingGlass base-item formulas use the quality group total
        /// (base + Uncommon + Rare + Epic + Legendary). When false, use the hovered
        /// icon's stack count only.
        /// </summary>
        internal static ConfigEntry<bool> UseEffectiveStacks;

        /// <summary>Show secondary lines whose values come from the tooltip text rather than being matched to Quality's code.</summary>
        internal static ConfigEntry<bool> ShowTextDerivedLines;

        /// <summary>Show lines for non-stacking values where only the highest quality tier applies (e.g. Medkit duration).</summary>
        internal static ConfigEntry<bool> ShowHighestTierLines;

        /// <summary>Placeholder (never verified) addon secondaries for Faithful etc. Off by default.</summary>
        internal static ConfigEntry<bool> EnableUnverifiedAddonLines;

        /// <summary>Repeat quality equipment numbers under its tooltip.</summary>
        internal static ConfigEntry<bool> ShowEquipmentValues;

        /// <summary>Leave out quality lines whose value is 0.</summary>
        internal static ConfigEntry<bool> HideZeroLines;

        private void Awake()
        {
            Log = Logger;

            // === CONFIG OPTIONS ===
            // Changing a default here does not change a config file that already exists on disk.
            UseEffectiveStacks = Config.Bind(
                "Tooltips",
                "UseEffectiveStacks",
                true,
                "If true, LookingGlass calculated stats for base item effects use total stacks across all quality tiers of that item (e.g. 2 base + 2 Uncommon Tri-Tip = 4 stacks) and Hoof/Syringe/Energy Drink quality bonuses are added into the base line. Secondary (blue-diamond) lines always use per-tier quality counts.");

            ShowTextDerivedLines = Config.Bind(
                "Secondaries",
                "ShowTextDerivedLines",
                true,
                "Quality secondary values come from Quality's own tooltips. Most are also matched against the constants in Quality's code ('verified'); the rest are taken from the tooltip text only. Turn this off to show verified lines only.");

            ShowHighestTierLines = Config.Bind(
                "Secondaries",
                "ShowHighestTierLines",
                true,
                "Show non-stacking quality values (only the highest tier you own applies), e.g. Medkit zone duration. Turn off to show only stacking totals.");

            EnableUnverifiedAddonLines = Config.Bind(
                "Secondaries",
                "EnableUnverifiedAddonLines",
                false,
                "Faithful and other addon items use placeholder tier values that were never checked against those mods. Leave off unless you replace the placeholders.");

            ShowEquipmentValues = Config.Bind(
                "Secondaries",
                "ShowEquipmentValues",
                false,
                "Repeat each quality equipment's numbers as separate lines. Its description already shows them.");

            HideZeroLines = Config.Bind(
                "Secondaries",
                "HideZeroLines",
                true,
                "Leave out quality lines that are 0 for your current copies.");

            bool hasLookingGlass = Chainloader.PluginInfos.ContainsKey(LookingGlassGUID);
            bool hasQuality = Chainloader.PluginInfos.ContainsKey(QualityGUID);
            HasClassicItemsQuality = Chainloader.PluginInfos.ContainsKey(ClassicItemsQualityGUID);
            HasMoreQuality = Chainloader.PluginInfos.ContainsKey(MoreQualityGUID);
            HasFaithful = Chainloader.PluginInfos.ContainsKey(FaithfulGUID);

            if (!hasLookingGlass)
            {
                Log.LogWarning("LookingGlass not found - compat inactive.");
                return;
            }

            if (!hasQuality)
            {
                Log.LogInfo("Quality (ItemQualities) not found - LookingGlass runs without quality ItemStats mirroring.");
                return;
            }

            if (HasClassicItemsQuality)
                Log.LogInfo("ClassicItemsQuality detected - its items get their quality lines from this mod.");
            if (HasMoreQuality)
                Log.LogInfo("MoreQuality detected - Starstorm 2 / Hallowed Concepts quality groups will be included.");
            if (HasFaithful)
                Log.LogInfo("Faithful detected - Faithful item quality groups will be included.");

            InitCompat();
            WatchSettings();
            if (Chainloader.PluginInfos.ContainsKey(RiskOfOptionsGUID))
                RiskOfOptionsCompat.Init();
            Log.LogInfo(
                $"{PluginName} v{PluginVersion} loaded " +
                $"(group-total stacks={(UseEffectiveStacks.Value ? "on" : "off")}, generated Quality secondaries, header, equipment).");
        }

        /// <summary>
        /// These settings are built into the tooltip entries, so a change rebuilds them.
        /// HideZeroLines is read on every tooltip and needs nothing.
        /// </summary>
        private static void WatchSettings()
        {
            ConfigEntry<bool>[] builtIn =
            {
                UseEffectiveStacks, ShowTextDerivedLines, ShowHighestTierLines,
                EnableUnverifiedAddonLines, ShowEquipmentValues,
            };
            foreach (ConfigEntry<bool> entry in builtIn)
                entry.SettingChanged += OnBuiltInSettingChanged;
        }

        private static void OnBuiltInSettingChanged(object sender, System.EventArgs args)
        {
            QualityItemStatsRegistration.Rebuild();
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void InitCompat()
        {
            EffectiveStackPatch.Apply();
            QualityItemStatsRegistration.Init();
        }
    }
}
