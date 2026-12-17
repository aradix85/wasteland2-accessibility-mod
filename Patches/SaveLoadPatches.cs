using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// Forces the save/load screen to always sort by time descending (newest first).
    ///
    /// The game's UIGrid only applies its sort function when its "sorted" boolean is true.
    /// If that field is false in the scene prefab, items display in creation order (which
    /// ends up alphabetical from the dictionary). This patch ensures the grid is configured
    /// to sort by time descending before PopulateData calls Reposition().
    ///
    /// Also resets the static sortMode so InitializeSort always produces time-descending.
    /// </summary>
    [HarmonyPatch(typeof(SaveLoadScreen), "InitializeSort")]
    public class SaveLoadScreen_InitializeSort_Patch
    {
        private static readonly PrivateField<SaveLoadScreen, SortBarMode> SortMode =
            new PrivateField<SaveLoadScreen, SortBarMode>("sortMode");

        [HarmonyPrefix]
        public static void Prefix()
        {
            SortMode.Set(null, SortBarMode.TypeDescending);
        }
    }

    [HarmonyPatch(typeof(SaveLoadScreen), "PopulateData")]
    public class SaveLoadScreen_PopulateData_Patch
    {
        [HarmonyPrefix]
        public static void Prefix(SaveLoadScreen __instance)
        {
            try
            {
                var grid = __instance.saveGrid;
                if (grid == null) return;

                // Ensure the grid actually applies its sort function during Reposition()
                grid.sorted = true;

                // Set the sort function to time descending (newest first)
                // SetSortFunction also triggers repositionNow, but PopulateData
                // calls Reposition() explicitly at the end, so the sort will apply.
                grid.SetSortFunction(new Comparison<Transform>(SaveGameListEntry.SortByTimeDescending));
            }
            catch (Exception e)
            {
                MelonLogger.Warning("[SaveLoadPatches] Failed to configure grid sort: " + e.Message);
            }
        }
    }
}
