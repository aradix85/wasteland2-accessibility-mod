using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Core
{
    /// <summary>
    /// Says where the party is, as a room name in a text game: the area on arrival, and after that each
    /// place it comes to. A place is said once until the party comes to another.
    /// </summary>
    public static class PlaceMonitor
    {
        private const float SecondsBetweenLooks = 0.5f;

        // So near that you are there; nearly all places are the middle of a building or a yard.
        private const float ArrivalDistance = 8 * TileCoordinateSystem.SquareSize;

        private static float lastLook;
        private static string area;
        private static string place;

        public static void Tick()
        {
            if (Time.unscaledTime - lastLook < SecondsBetweenLooks) return;
            lastLook = Time.unscaledTime;
            if (!ScannerCueMonitor.InExplorationContext() || !FOWHelper.IsFOWReady()) return;

            PC leader = Rangers.Selected();
            if (leader == null) return;

            string level = MonoBehaviourSingleton<Game>.GetInstance().levelNameCurrent;
            Vector3 position = leader.transform.position;
            if (level != area)
            {
                area = level;
                place = null;
                ScreenReaderManager.Speak(Describe(position));
                MinimapPointOfInterest first = Places.Nearest(position);
                if (first != null && Places.Distance(first, position) <= ArrivalDistance) place = Places.NameOf(first);
                return;
            }

            MinimapPointOfInterest nearest = Places.Nearest(position);
            if (nearest == null || Places.Distance(nearest, position) > ArrivalDistance) return;

            string name = Places.NameOf(nearest);
            if (name == place) return;
            place = name;
            ScreenReaderManager.Speak(name);
        }

        /// <summary>"Ranger Citadel, near Graveyard, 8 tiles, northwest. Exit to Wasteland, 67 tiles, southwest".</summary>
        public static string Describe(Vector3 position)
        {
            string text = Places.NameOfArea();
            MinimapPointOfInterest nearest = Places.Nearest(position);
            if (nearest != null)
                text += ExplorationTexts.NearThingWhere(Places.NameOf(nearest),
                    Where(position, nearest.transform.position));

            foreach (SceneLoad exit in Places.Exits(position))
                text += ". " + ObjectNames.ToExit(exit.GetDisplayName()) + ", " +
                        Where(position, exit.transform.position);
            return text;
        }

        private static string Where(Vector3 from, Vector3 to)
        {
            return TileCoordinateSystem.GetDistanceText(from, to) + ", " +
                   DirectionHelper.GetDirectionDescription(from, to);
        }
    }
}
