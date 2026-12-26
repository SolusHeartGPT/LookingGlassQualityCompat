// ----------------------------------------------------------------------------------------------------
// In-game settings menu (Risk of Options). Optional: without that mod only the .cfg file is used.
// ----------------------------------------------------------------------------------------------------
// NEW CONFIG OPTION: bind it in Plugin.cs, then add one AddCheckBox line here.
// Only call into this class after checking that Risk of Options is loaded.
// ----------------------------------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using RiskOfOptions;
using RiskOfOptions.OptionConfigs;
using RiskOfOptions.Options;

namespace LookingGlassQualityCompat
{
    internal static class RiskOfOptionsCompat
    {
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static void Init()
        {
            ModSettingsManager.SetModDescription("Quality bonuses in LookingGlass tooltips. Changes apply to the next tooltip you open.");

            AddCheckBox(Plugin.UseEffectiveStacks, "Count All Quality Tiers");
            AddCheckBox(Plugin.HideZeroLines, "Hide Zero Lines");
            AddCheckBox(Plugin.ShowTextDerivedLines, "Show Text-Derived Lines");
            AddCheckBox(Plugin.ShowHighestTierLines, "Show Highest-Tier Lines");
            // Equipment lines are all text-derived, so this does nothing while those are hidden.
            AddCheckBox(Plugin.ShowEquipmentValues, "Show Equipment Values",
                () => !Plugin.ShowTextDerivedLines.Value);
            AddCheckBox(Plugin.EnableUnverifiedAddonLines, "Unverified Addon Lines");
        }

        // AddOption identifies the mod by the calling assembly, so it has to be called from this one.
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void AddCheckBox(ConfigEntry<bool> entry, string name,
            BaseOptionConfig.IsDisabledDelegate isDisabled = null)
        {
            var config = new CheckBoxConfig { name = name };
            if (isDisabled != null)
                config.checkIfDisabled = isDisabled;
            ModSettingsManager.AddOption(new CheckBoxOption(entry, config));
        }
    }
}
