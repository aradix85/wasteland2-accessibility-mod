using UnityEngine;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// Asks for the same key twice on the same tile, before something that cannot be undone.
    /// Moving to another tile asks again.
    /// </summary>
    public class TileConfirmation
    {
        private Vector3? asked;

        public void Reset()
        {
            asked = null;
        }

        /// <summary>False the first time on a tile, with the question said; true the second time.</summary>
        public bool Confirm(Vector3 tile, string question)
        {
            bool again = asked.HasValue && (asked.Value - tile).sqrMagnitude
                <= GridCursorState.TileMatchRadius * GridCursorState.TileMatchRadius;
            asked = again ? (Vector3?)null : tile;
            if (!again) ScreenReaderManager.SpeakInterrupt(question);
            return again;
        }
    }
}
