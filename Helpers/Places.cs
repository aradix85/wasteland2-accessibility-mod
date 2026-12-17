using System.Collections.Generic;
using UnityEngine;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>The names on the game's own map, and only those the map would show by now.</summary>
    public static class Places
    {
        public static List<MinimapPointOfInterest> Known()
        {
            LevelInfo level = MonoBehaviourSingleton<Game>.GetInstance().GetLevelInfo();
            if (level == null || level.bounds == null) return new List<MinimapPointOfInterest>();

            var all = level.pointsOfInterest == null || level.pointsOfInterest.Length == 0
                ? Object.FindObjectsOfType<MinimapPointOfInterest>()
                : level.pointsOfInterest;

            var known = new List<MinimapPointOfInterest>();
            foreach (MinimapPointOfInterest place in all)
            {
                if (place != null && place.gameObject.activeInHierarchy && place.CheckWSBool() &&
                    level.bounds.ContainsPoint(place.transform.position) &&
                    (FOWSystem.instance == null || FOWSystem.instance.IsExplored(place.transform.position)))
                    known.Add(place);
            }

            return known;
        }

        /// <summary>The ways out of this area that the map shows, nearest first.</summary>
        public static List<SceneLoad> Exits(Vector3 from)
        {
            LevelInfo level = MonoBehaviourSingleton<Game>.GetInstance().GetLevelInfo();
            var known = new List<SceneLoad>();
            if (level == null || level.bounds == null) return known;

            var all = level.sceneTransitions == null || level.sceneTransitions.Length == 0
                ? Object.FindObjectsOfType<SceneLoad>()
                : level.sceneTransitions;
            foreach (SceneLoad exit in all)
            {
                if (exit != null && exit.gameObject.activeInHierarchy && exit.enabled &&
                    level.bounds.ContainsPoint(exit.transform.position) &&
                    (FOWSystem.instance == null || FOWSystem.instance.IsExplored(exit.transform.position)))
                    known.Add(exit);
            }

            known.Sort((a, b) => Vector3.Distance(a.transform.position, from)
                .CompareTo(Vector3.Distance(b.transform.position, from)));
            return known;
        }

        public static string NameOf(MinimapPointOfInterest place)
        {
            return Spoken(place.displayName);
        }

        /// <summary>What this area is called: "Ranger Citadel".</summary>
        public static string NameOfArea()
        {
            LevelInfo level = MonoBehaviourSingleton<Game>.GetInstance().GetLevelInfo();
            return level == null ? string.Empty : Spoken(level.displayName);
        }

        /// <summary>The nearest known place; null when none is known yet.</summary>
        public static MinimapPointOfInterest Nearest(Vector3 from)
        {
            MinimapPointOfInterest nearest = null;
            foreach (MinimapPointOfInterest place in Known())
            {
                if (nearest == null || Distance(place, from) < Distance(nearest, from)) nearest = place;
            }

            return nearest;
        }

        public static float Distance(MinimapPointOfInterest place, Vector3 from)
        {
            return Vector3.Distance(place.transform.position, from);
        }

        private static string Spoken(string text)
        {
            return UITextExtractor.CleanText(Language.Localize(text, false, false, string.Empty));
        }
    }
}
