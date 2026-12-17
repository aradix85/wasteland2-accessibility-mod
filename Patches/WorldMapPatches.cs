using System;
using System.Collections.Generic;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// Suppresses WorldMapInput.Update() when our accessibility state is handling input.
    /// This prevents the game from processing arrow keys (camera scroll), Space (pause/resume),
    /// and mouse clicks while the review cursor is active.
    /// </summary>
    [HarmonyPatch(typeof(WorldMapInput), "Update")]
    public class WorldMapInput_Update_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            if (InputSuppressor.ShouldSuppressGameInput)
            {
                return false; // Skip WorldMapInput.Update()
            }

            return true;
        }
    }

    /// <summary>
    /// Suppresses WorldMapCameraController.Update() arrow key scrolling when our state is active.
    /// The camera controller reads arrow keys directly for scrolling, which conflicts with
    /// our review cursor movement.
    /// </summary>
    [HarmonyPatch(typeof(WorldMapCameraController), "Update")]
    public class WorldMapCameraController_Update_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            if (InputSuppressor.ShouldSuppressUINavigation)
            {
                return false; // Skip camera scroll processing
            }

            return true;
        }
    }

    /// <summary>
    /// Announces when a POI is discovered by the party's perception radius.
    /// </summary>
    [HarmonyPatch(typeof(WorldMapPOI), "Discover")]
    public class WorldMapPOI_Discover_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(WorldMapPOI __instance, bool forceDiscover)
        {
            // Only announce if the POI is now discovered
            if (__instance == null) return;

            // Check if the discovery actually went through by checking wsDiscovered
            // The Discover method sets wsDiscovered if successful
            try
            {
                string name = WorldMapNavigationManager.GetPOIName(__instance);
                string typeName = GetTypeName(__instance.type);

                // Get direction from party
                string directionInfo = "";
                if (WorldMapParty.Instance != null)
                {
                    Vector3 partyPos = WorldMapParty.Instance.transform.position;
                    Vector3 poiPos = __instance.transform.position;
                    float distance = WorldMapMath.Vector2Distance(partyPos, poiPos);
                    string direction = DirectionHelper.GetDirectionDescription(partyPos, poiPos);
                    directionInfo = WorldMapTexts.DistanceUnitsDirection(Mathf.RoundToInt(distance), direction);
                }

                string announcement = WorldMapTexts.Discovered(typeName, name, directionInfo);
                ScreenReaderManager.Speak(announcement);
                ModLog.Debug($"[WorldMapPatches] {announcement}");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[WorldMapPatches] Error in Discover postfix: {ex.Message}");
            }
        }

        private static string GetTypeName(POIType type)
        {
            switch (type)
            {
                case POIType.Location: return WorldMapTexts.Settlement;
                case POIType.Combat: return WorldMapTexts.CombatSite;
                case POIType.Info: return WorldMapTexts.Site;
                case POIType.Water: return WorldMapTexts.Oasis;
                case POIType.Cache: return WorldMapTexts.Cache;
                case POIType.Shrine: return WorldMapTexts.Shrine;
                default: return WorldMapTexts.Location;
            }
        }
    }

    /// <summary>
    /// Announces when arriving at a POI (Instigate is called).
    /// </summary>
    [HarmonyPatch(typeof(WorldMapPOI), "Instigate")]
    public class WorldMapPOI_Instigate_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(WorldMapPOI __instance)
        {
            if (__instance == null) return;

            try
            {
                string name = WorldMapNavigationManager.GetPOIName(__instance);

                // All POI types that trigger HUD_POIPanel are announced by DialogState
                // when the panel opens, so just log here to avoid duplicate/competing speech
                ModLog.Debug($"[WorldMapState] Instigating POI: {name}");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[WorldMapPatches] Error in Instigate postfix: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Announces radiation cloud discovery.
    /// </summary>
    [HarmonyPatch(typeof(WorldMapRadiationCloud), "CheckDiscovery")]
    public class WorldMapRadiationCloud_CheckDiscovery_Patch
    {
        // Track clouds we've already announced to prevent spam
        // (CheckDiscovery is called every frame while the party is within range)
        private static HashSet<int> announcedClouds = new HashSet<int>();

        /// <summary>
        /// Call this when leaving the world map to reset tracking.
        /// </summary>
        public static void Reset()
        {
            announcedClouds.Clear();
        }

        [HarmonyPostfix]
        public static void Postfix(WorldMapRadiationCloud __instance)
        {
            if (__instance == null) return;
            if (!__instance.radiationActive) return;

            int id = __instance.GetInstanceID();
            if (announcedClouds.Contains(id)) return;

            try
            {
                announcedClouds.Add(id);

                string directionInfo = "";
                if (WorldMapParty.Instance != null)
                {
                    Vector3 partyPos = WorldMapParty.Instance.transform.position;
                    Vector3 cloudPos = __instance.transform.position;
                    string direction = DirectionHelper.GetDirectionDescription(partyPos, cloudPos);
                    directionInfo = $", {direction}";
                }

                int level = __instance.radiationLevel;
                string severity = level >= 3 ? WorldMapTexts.Lethal :
                    level == 2 ? WorldMapTexts.High : WorldMapTexts.Low;
                ScreenReaderManager.Speak(WorldMapTexts.RadiationDetectedLevel(level, severity, directionInfo));
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[WorldMapPatches] Error in radiation discovery postfix: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Announces radiation level changes as detected by the HUD geiger counter.
    /// </summary>
    [HarmonyPatch(typeof(HUD_WorldMapController), "SetRadiationLevel")]
    public class HUD_WorldMapController_SetRadiationLevel_Patch
    {
        private static int lastAnnouncedLevel = -1;

        [HarmonyPostfix]
        public static void Postfix(int radiation)
        {
            try
            {
                if (radiation == lastAnnouncedLevel) return;
                lastAnnouncedLevel = radiation;

                if (radiation == 0)
                {
                    ScreenReaderManager.Speak(WorldMapTexts.RadiationClear);
                }
                else if (radiation <= 3)
                {
                    // Warning levels (approaching cloud): 1=far, 2=medium, 3=close
                    string proximity = radiation == 1 ? WorldMapTexts.Distant :
                        radiation == 2 ? WorldMapTexts.Nearby : WorldMapTexts.Imminent;
                    ScreenReaderManager.Speak(WorldMapTexts.RadiationWarning(proximity));
                }
                else
                {
                    // Inside cloud: levels 4-6 map to cloud levels 1-3
                    int cloudLevel = radiation - 3;
                    string severity = cloudLevel >= 3 ? WorldMapTexts.Lethal :
                        cloudLevel == 2 ? WorldMapTexts.High : WorldMapTexts.Low;
                    ScreenReaderManager.SpeakInterrupt(WorldMapTexts.InRadiationZoneLevel(cloudLevel, severity));
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[WorldMapPatches] Error in radiation level postfix: {ex.Message}");
            }
        }
    }
}
