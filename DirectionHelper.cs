using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod
{
    /// <summary>Directions as the game's own compass gives them.</summary>
    public static class DirectionHelper
    {
        private static readonly string[] Winds =
        {
            "north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest"
        };

        /// <summary>The wind from one place to another, or the hour with north at twelve, as the player set it.</summary>
        public static string GetDirectionDescription(Vector3 from, Vector3 to)
        {
            float east = to.x - from.x, north = to.z - from.z;
            if (east * east + north * north < 0.01f) return "at your location";

            float angle = Mathf.Repeat(
                Mathf.Atan2(east, north) * Mathf.Rad2Deg - CardinalDirections.TrueNorth, 360f);
            if (!ModConfig.UseClockPositions) return Winds[Mathf.RoundToInt(angle / 45f) % 8];

            int hour = Mathf.RoundToInt(angle / 30f) % 12;
            return (hour == 0 ? 12 : hour) + " o'clock";
        }
    }
}
