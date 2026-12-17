namespace Wasteland2AccessibilityMod.Core
{
    /// <summary>
    /// Interface for all accessibility states that can receive keyboard input.
    /// States are checked in priority order by the InputRouter.
    /// Only the highest-priority active state receives input each frame.
    /// </summary>
    public interface IAccessibilityState
    {
        /// <summary>
        /// Display name for logging and debugging.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Priority for input routing. Higher values are checked first.
        /// Each state has its own: a test compares them.
        /// </summary>
        int Priority { get; }

        /// <summary>
        /// Whether this state should currently receive input.
        /// Checked every frame by InputRouter before calling HandleInput.
        /// </summary>
        bool IsActive { get; }

        /// <summary>
        /// Lies over whatever is there, such as the help, and leaves open whose screen that is.
        /// </summary>
        bool IsOverlay { get; }

        /// <summary>
        /// Process keyboard input for this frame.
        /// Return true if input was consumed (prevents lower-priority states from processing).
        /// </summary>
        bool HandleInput();

        /// <summary>
        /// Called when this state transitions from inactive to active.
        /// Use for initial announcements or state setup.
        /// </summary>
        void OnActivated();

        /// <summary>
        /// Called when this state transitions from active to inactive.
        /// Use for cleanup.
        /// </summary>
        void OnDeactivated();

        /// <summary>
        /// Spoken control help for this context. Read aloud when the player
        /// presses the global help key (Shift+/) while this is the topmost
        /// active state. Should summarise the keys that matter here.
        /// </summary>
        string GetHelpText();
    }
}
