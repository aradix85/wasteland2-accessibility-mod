using UnityEngine;

namespace Wasteland2AccessibilityMod.Core
{
    /// <summary>F1 to F7, one for each place in the party.</summary>
    public static class RangerKeys
    {
        /// <summary>The place in the party whose key goes down this frame, from 0; -1 for none.</summary>
        public static int Pressed()
        {
            for (int i = 0; i < 7; i++)
            {
                if (Input.GetKeyDown(KeyCode.F1 + i)) return i;
            }

            return -1;
        }
    }
}
