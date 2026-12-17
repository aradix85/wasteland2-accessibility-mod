using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;
using Object = UnityEngine.Object;

namespace Wasteland2AccessibilityMod
{
    public enum WorldMapCategory
    {
        All,
        Settlements,
        Sites,
        Caches,
        Water,
        Shrines,
        RadiationClouds
    }

    public static class WorldMapNavigationManager
    {
        private static List<object> filteredItems = new List<object>();
        private static int currentIndex = -1;
        private static string lastAnnouncement = "";
        private static object selectedItem;

        private static WorldMapCategory currentCategory = WorldMapCategory.All;

        private static readonly WorldMapCategory[] categoryOrder =
        {
            WorldMapCategory.All,
            WorldMapCategory.Settlements,
            WorldMapCategory.Sites,
            WorldMapCategory.Caches,
            WorldMapCategory.Water,
            WorldMapCategory.Shrines,
            WorldMapCategory.RadiationClouds
        };

        public static void NextCategory(Vector3 relativeTo)
        {
            int currentIdx = Array.IndexOf(categoryOrder, currentCategory);
            currentIdx = (currentIdx + 1) % categoryOrder.Length;
            currentCategory = categoryOrder[currentIdx];

            currentIndex = -1;
            selectedItem = null;

            UpdateFilteredList(relativeTo);
            string categoryName = GetCategoryDisplayName(currentCategory);
            int count = filteredItems.Count;
            ScreenReaderManager.SpeakInterrupt(WorldMapTexts.CategoryNameCountFound(categoryName, count));

            ModLog.Debug($"[WorldMapNav] Category changed to: {categoryName} ({count} items)");
        }

        public static void PreviousCategory(Vector3 relativeTo)
        {
            int currentIdx = Array.IndexOf(categoryOrder, currentCategory);
            currentIdx--;
            if (currentIdx < 0) currentIdx = categoryOrder.Length - 1;
            currentCategory = categoryOrder[currentIdx];

            currentIndex = -1;
            selectedItem = null;

            UpdateFilteredList(relativeTo);
            string categoryName = GetCategoryDisplayName(currentCategory);
            int count = filteredItems.Count;
            ScreenReaderManager.SpeakInterrupt(WorldMapTexts.CategoryNameCountFound(categoryName, count));

            ModLog.Debug($"[WorldMapNav] Category changed to: {categoryName} ({count} items)");
        }

        public static void CycleNext(Vector3 relativeTo)
        {
            UpdateFilteredList(relativeTo);

            ModLog.Debug(
                $"[WorldMapNav] CycleNext: category={currentCategory}, filteredItems={filteredItems.Count}, relativeTo={relativeTo}");

            if (filteredItems.Count == 0)
            {
                string categoryName = GetCategoryDisplayName(currentCategory);
                ScreenReaderManager.SpeakInterrupt(WorldMapTexts.NoFound(categoryName.ToLowerInvariant()));
                currentIndex = -1;
                return;
            }

            currentIndex = (currentIndex + 1) % filteredItems.Count;
            SelectAndAnnounce(currentIndex, relativeTo);
        }

        public static void CyclePrevious(Vector3 relativeTo)
        {
            UpdateFilteredList(relativeTo);

            if (filteredItems.Count == 0)
            {
                string categoryName = GetCategoryDisplayName(currentCategory);
                ScreenReaderManager.SpeakInterrupt(WorldMapTexts.NoFound(categoryName.ToLowerInvariant()));
                currentIndex = -1;
                return;
            }

            currentIndex--;
            if (currentIndex < 0) currentIndex = filteredItems.Count - 1;
            SelectAndAnnounce(currentIndex, relativeTo);
        }

        public static void RepeatLastAnnouncement()
        {
            if (string.IsNullOrEmpty(lastAnnouncement))
            {
                ScreenReaderManager.SpeakInterrupt(WorldMapTexts.NoLocationSelected);
                return;
            }

            ScreenReaderManager.SpeakInterrupt(lastAnnouncement);
        }

        /// <summary>
        /// Gets the selected POI, or null if the selection is a radiation cloud or nothing.
        /// </summary>
        public static WorldMapPOI GetSelectedPOI()
        {
            return selectedItem as WorldMapPOI;
        }

        /// <summary>
        /// Gets the world position of the currently selected item (POI or radiation cloud).
        /// Returns null if nothing is selected.
        /// </summary>
        public static Vector3? GetSelectedPosition()
        {
            if (selectedItem is WorldMapPOI poi)
                return poi.transform.position;
            if (selectedItem is WorldMapRadiationCloud cloud)
                return cloud.transform.position;
            return null;
        }

        public static void Reset()
        {
            filteredItems.Clear();
            currentIndex = -1;
            selectedItem = null;
            lastAnnouncement = "";
            currentCategory = WorldMapCategory.All;
        }

        private static void SelectAndAnnounce(int index, Vector3 relativeTo)
        {
            if (index < 0 || index >= filteredItems.Count) return;

            object item = filteredItems[index];
            selectedItem = item;

            if (item is WorldMapPOI poi)
                AnnouncePOI(poi, relativeTo);
            else if (item is WorldMapRadiationCloud cloud)
                AnnounceRadiationCloud(cloud, relativeTo);
        }

        private static void AnnouncePOI(WorldMapPOI poi, Vector3 relativeTo)
        {
            string name = GetPOIName(poi);
            string typeName = GetPOITypeName(poi.type);
            Vector3 poiPos = poi.transform.position;
            float distance = WorldMapMath.Vector2Distance(relativeTo, poiPos);
            string distanceStr = WorldMapTexts.Units(Mathf.RoundToInt(distance));
            string direction = DirectionHelper.GetDirectionDescription(relativeTo, poiPos);

            // Calculate water cost if party is available
            string waterInfo = "";
            if (WorldMapParty.Instance != null)
            {
                Vector3 partyPos = WorldMapParty.Instance.transform.position;
                float partyDistance = WorldMapMath.Vector2Distance(partyPos, poiPos);
                int waterCost = EstimateWaterCost(partyDistance);
                if (waterCost > 0)
                    waterInfo = WorldMapTexts.WaterFromParty(waterCost);
            }

            lastAnnouncement = $"{name}, {typeName}, {distanceStr}, {direction}{waterInfo}";
            ModLog.Debug($"[WorldMapNav] Announcing: {lastAnnouncement}");
            ScreenReaderManager.SpeakInterrupt(lastAnnouncement);
        }

        private static void AnnounceRadiationCloud(WorldMapRadiationCloud cloud, Vector3 relativeTo)
        {
            Vector3 cloudPos = cloud.transform.position;
            float distance = WorldMapMath.Vector2Distance(relativeTo, cloudPos);
            string distanceStr = WorldMapTexts.Units(Mathf.RoundToInt(distance));
            string direction = DirectionHelper.GetDirectionDescription(relativeTo, cloudPos);
            int level = cloud.radiationLevel;
            string severity = level >= 3 ? WorldMapTexts.Lethal : level == 2 ? WorldMapTexts.High : WorldMapTexts.Low;

            lastAnnouncement = WorldMapTexts.RadiationCloudLevel(level, severity, distanceStr, direction);
            ModLog.Debug($"[WorldMapNav] Announcing: {lastAnnouncement}");
            ScreenReaderManager.SpeakInterrupt(lastAnnouncement);
        }

        private static void UpdateFilteredList(Vector3 relativeTo)
        {
            filteredItems.Clear();

            if (currentCategory == WorldMapCategory.RadiationClouds ||
                currentCategory == WorldMapCategory.All)
            {
                AddRadiationClouds();
            }

            if (currentCategory != WorldMapCategory.RadiationClouds)
            {
                AddPOIs();
            }

            // Sort by distance
            filteredItems = filteredItems
                .OrderBy(item =>
                {
                    Vector3 pos = GetItemPosition(item);
                    return WorldMapMath.Vector2Distance(relativeTo, pos);
                })
                .ToList();
        }

        private static void AddPOIs()
        {
            WorldMapPOI[] pois = null;

            if (WorldMapInput.Instance != null)
            {
                pois = WorldMapInput.Instance.pois;
                ModLog.Debug(
                    $"[WorldMapNav] AddPOIs: WorldMapInput.Instance.pois has {(pois != null ? pois.Length : 0)} entries");
            }
            else
            {
                ModLog.Debug("[WorldMapNav] AddPOIs: WorldMapInput.Instance is null");
            }

            if (pois == null || pois.Length == 0)
            {
                pois = Object.FindObjectsOfType(typeof(WorldMapPOI)) as WorldMapPOI[];
                ModLog.Debug(
                    $"[WorldMapNav] AddPOIs: FindObjectsOfType found {(pois != null ? pois.Length : 0)} WorldMapPOI objects");
            }

            if (pois == null) return;

            int visibleCount = 0;
            int categoryMatchCount = 0;
            foreach (var poi in pois)
            {
                if (poi == null) continue;
                if (!poi.IsVisible()) continue;
                visibleCount++;
                if (!MatchesPOICategory(poi.type, currentCategory)) continue;
                categoryMatchCount++;

                filteredItems.Add(poi);
            }

            ModLog.Debug(
                $"[WorldMapNav] AddPOIs: {visibleCount} visible, {categoryMatchCount} matching category {currentCategory}");
        }

        private static void AddRadiationClouds()
        {
            if (WorldMapManager.instance == null) return;

            var clouds = WorldMapManager.instance.radiationClouds;
            if (clouds == null) return;

            foreach (var cloud in clouds)
            {
                if (cloud == null) continue;
                filteredItems.Add(cloud);
            }
        }

        private static bool MatchesPOICategory(POIType poiType, WorldMapCategory category)
        {
            switch (category)
            {
                case WorldMapCategory.All:
                    return true;
                case WorldMapCategory.Settlements:
                    return poiType == POIType.Location;
                case WorldMapCategory.Sites:
                    return poiType == POIType.Combat || poiType == POIType.Info;
                case WorldMapCategory.Caches:
                    return poiType == POIType.Cache;
                case WorldMapCategory.Water:
                    return poiType == POIType.Water;
                case WorldMapCategory.Shrines:
                    return poiType == POIType.Shrine;
                case WorldMapCategory.RadiationClouds:
                    return false; // Radiation clouds are not POIs
                default:
                    return true;
            }
        }

        private static Vector3 GetItemPosition(object item)
        {
            if (item is WorldMapPOI poi)
                return poi.transform.position;
            if (item is WorldMapRadiationCloud cloud)
                return cloud.transform.position;
            return Vector3.zero;
        }

        public static string GetPOIName(WorldMapPOI poi)
        {
            if (poi == null) return CommonTexts.Unknown;

            // Try localized label first
            if (!string.IsNullOrEmpty(poi.label))
            {
                string localized = Language.Localize(poi.label, false, false, string.Empty);
                if (!string.IsNullOrEmpty(localized))
                    return UITextExtractor.CleanText(localized);
            }

            // Fall back to cleaned GameObject name
            string name = poi.name;
            if (string.IsNullOrEmpty(name)) return WorldMapTexts.UnknownLocation;

            name = name.Replace("(Clone)", "");
            name = Regex.Replace(name, @"_\d+$", "");
            name = name.Replace("_", " ");
            return name.Trim();
        }

        private static string GetPOITypeName(POIType type)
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

        private static string GetCategoryDisplayName(WorldMapCategory category)
        {
            switch (category)
            {
                case WorldMapCategory.All: return CommonTexts.All;
                case WorldMapCategory.Settlements: return WorldMapTexts.Settlements;
                case WorldMapCategory.Sites: return WorldMapTexts.Sites;
                case WorldMapCategory.Caches: return WorldMapTexts.Caches;
                case WorldMapCategory.Water: return CommonTexts.Water;
                case WorldMapCategory.Shrines: return WorldMapTexts.Shrines;
                case WorldMapCategory.RadiationClouds: return WorldMapTexts.RadiationClouds;
                default: return CommonTexts.Unknown;
            }
        }

        /// <summary>
        /// Estimates water cost based on straight-line distance.
        /// Actual cost may be higher due to NavMesh path bending.
        /// </summary>
        private static int EstimateWaterCost(float distance)
        {
            if (WorldMapParty.Instance == null) return 0;

            // sampleDistance is a field on WorldMapParty
            float sampleDistance = WorldMapParty.Instance.sampleDistance;
            if (sampleDistance <= 0) return 0;

            // Water cost = ceil(distance / sampleDistance * waterCost)
            // waterCost is always 1.0 per the decompiled code
            return Mathf.CeilToInt(distance / sampleDistance);
        }
    }
}
