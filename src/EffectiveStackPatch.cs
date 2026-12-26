// ----------------------------------------------------------------------------------------------------
// Harmony patch on LookingGlass ItemStats.GetItemDescription.
// ----------------------------------------------------------------------------------------------------
// Makes base-item lines count all tiers (plus the "with another stack" preview copy) and tells the other
// code whose tooltip this is.
// IF LOOKINGGLASS UPDATES: check the method name and parameters; the log warns if it is not found.
// ----------------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LookingGlass.ItemStatsNameSpace;
using RoR2;
using ItemQualities;

namespace LookingGlassQualityCompat
{
    /// <summary>
    /// LookingGlass tooltips: group-total stacks for base formulas, and stash master
    /// so Quality secondaries work when LookingGlass uses calculateValuesNew (luck-only).
    /// </summary>
    internal static class EffectiveStackPatch
    {
        private static Harmony _harmony;

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static void Apply()
        {
            try
            {
                _harmony = new Harmony(Plugin.PluginGUID + ".effectiveStacks");

                Assembly lgAsm = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "LookingGlass")
                    ?? typeof(LookingGlass.ItemStatsNameSpace.ItemDefinitions).Assembly;

                Type itemStatsType = lgAsm.GetType("LookingGlass.ItemStatsNameSpace.ItemStats", throwOnError: false);
                if (itemStatsType == null)
                {
                    Plugin.Log.LogWarning("LookingGlass.ItemStats type not found - effective stack patch skipped.");
                    return;
                }

                MethodInfo target = null;
                foreach (MethodInfo m in itemStatsType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                {
                    if (m.Name != "GetItemDescription") continue;
                    ParameterInfo[] p = m.GetParameters();
                    if (p.Length >= 4
                        && p[0].ParameterType == typeof(ItemDef)
                        && p[1].ParameterType == typeof(int)
                        && p[2].ParameterType == typeof(CharacterMaster)
                        && p[3].ParameterType == typeof(bool))
                    {
                        target = m;
                        if (p.Length >= 5) break;
                    }
                }

                if (target == null)
                {
                    Plugin.Log.LogWarning("Could not find ItemStats.GetItemDescription - effective stack patch skipped.");
                    return;
                }

                _harmony.Patch(
                    target,
                    prefix: new HarmonyMethod(typeof(EffectiveStackPatch), nameof(GetItemDescription_Prefix)),
                    postfix: new HarmonyMethod(typeof(EffectiveStackPatch), nameof(GetItemDescription_Postfix)),
                    finalizer: new HarmonyMethod(typeof(EffectiveStackPatch), nameof(GetItemDescription_Finalizer)));

                Plugin.Log.LogInfo(
                    $"Patched LookingGlass GetItemDescription (group-total stacks + master context for secondaries; " +
                    $"UseEffectiveStacks={Plugin.UseEffectiveStacks.Value}).");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Failed to apply effective stack patch: {e}");
            }
        }

        private static ItemStatsDef CurrentDef(int key)
        {
            return ItemDefinitions.allItemDefinitions.TryGetValue(key, out ItemStatsDef def) ? def : null;
        }

        /// <summary>A LookingGlass entry swapped for the duration of one tooltip.</summary>
        internal struct SwapState
        {
            public bool Swapped;
            public int Key;
            public ItemStatsDef Original;
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void GetItemDescription_Prefix(
            ItemDef itemDef,
            ref int newItemCount,
            ref CharacterMaster master,
            bool withOneMore,
            out SwapState __state)
        {
            __state = default;
            TooltipContext.HasPreview = false;

            try
            {
                // The command and scrapper menus pass no master.
                if (master == null)
                    master = LocalUserManager.GetFirstLocalUser()?.cachedMaster;

                TooltipContext.CurrentMaster = master;

                if (itemDef == null)
                    return;

                if (withOneMore)
                {
                    TooltipContext.PreviewItem = itemDef.itemIndex;
                    TooltipContext.HasPreview = true;
                }

                if (master == null || master.inventory == null)
                    return;

                if (Plugin.UseEffectiveStacks.Value)
                {
                    int groupTotal = QualityStackHelper.GetGroupTotalStacks(master.inventory, itemDef.itemIndex);
                    // LookingGlass' "with one more" preview is not necessarily reflected in the
                    // inventory count. Keep the base-effect calculator in sync with the preview
                    // copy that TooltipContext adds to the secondary quality counts.
                    int previewBonus = withOneMore && QualityStackHelper.TryGetGroup(itemDef.itemIndex, out _)
                        ? 1 : 0;
                    if (groupTotal > 0 || previewBonus > 0)
                        newItemCount = groupTotal + previewBonus;
                }

                // White item: show quality lines only if the player has (or is previewing) a quality copy.
                // Swapped per call so the skill-icon proc list keeps seeing the original entry.
                int key = (int)itemDef.itemIndex;
                // If another mod has replaced the entry since registration, leave its version alone.
                if (QualityItemStatsRegistration.BaseItemDefs.TryGetValue(key, out var baseDefs)
                    && ReferenceEquals(CurrentDef(key), baseDefs.Source)
                    && QualityStackHelper.TryGetGroup(itemDef.itemIndex, out var group)
                    && TooltipContext.TryGetCounts(master, group, out var counts)
                    && counts.TotalQualityCount > 0)
                {
                    __state = new SwapState { Swapped = true, Key = key, Original = baseDefs.Source };
                    ItemDefinitions.allItemDefinitions[key] = baseDefs.Enhanced;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogDebug($"Tooltip prefix failed: {e}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void GetItemDescription_Postfix(ref string __result)
        {
            if (Plugin.HideZeroLines.Value)
                __result = TooltipCleanup.HideZeroLines(__result);
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void GetItemDescription_Finalizer(SwapState __state)
        {
            if (__state.Swapped)
            {
                if (__state.Original != null)
                    ItemDefinitions.allItemDefinitions[__state.Key] = __state.Original;
                else
                    ItemDefinitions.allItemDefinitions.Remove(__state.Key);
            }
            TooltipContext.CurrentMaster = null;
            TooltipContext.HasPreview = false;
        }
    }
}
