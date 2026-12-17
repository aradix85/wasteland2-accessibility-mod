using UnityEngine;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>
    /// North, east, south and west on the tile grid, numbered 0 to 3 as the arrow keys Up, Right, Down
    /// and Left. Most areas have north along the z axis, but some are turned, and the game's compass,
    /// its map and what people say go by that. The grid cannot turn with it, so there north is the side
    /// of a tile nearest to it.
    /// </summary>
    public static class CardinalDirections
    {
        public static readonly string[] Names =
            { ExplorationTexts.North, ExplorationTexts.East, ExplorationTexts.South, ExplorationTexts.West };

        private static readonly Vector3[] Sides = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };

        /// <summary>Where north lies in this area, in degrees clockwise from the z axis.</summary>
        public static float TrueNorth => MonoBehaviourSingleton<Game>.HasInstance()
            ? MonoBehaviourSingleton<Game>.GetInstance().YRotTrueNorth
            : 0f;

        private static int QuarterTurns => Mathf.RoundToInt(Mathf.Repeat(TrueNorth, 360f) / 90f) % 4;

        /// <summary>One step in that direction.</summary>
        public static Vector3 Step(int direction)
        {
            return Sides[(direction + QuarterTurns) % 4];
        }

        /// <summary>What to call a side of a tile, numbered as the game stores cover: z, x, and back again.</summary>
        public static string NameOfSide(int side)
        {
            return Names[(side - QuarterTurns + 4) % 4];
        }
    }
}
