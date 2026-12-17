using UnityEngine;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Core
{
    /// <summary>
    /// The arrow keys of a cursor that walks a map, repeating while held, and the step size that
    /// Shift with Left or Right changes. Runs on unscaled time, so it works during a tactical pause.
    /// </summary>
    public class CursorKeys
    {
        private const float MoveRepeatDelay = 0.25f;
        private const float StepChangeRepeatDelay = 0.1f;
        private const int MinStepSize = 1;

        private readonly int maxStepSize;
        private float lastMoveTime;
        private float lastStepChangeTime;

        public int StepSize { get; private set; }

        public CursorKeys(int stepSize, int maxStepSize)
        {
            StepSize = stepSize;
            this.maxStepSize = maxStepSize;
        }

        public static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        public static bool CtrlHeld => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

        public static bool ArrowHeld => Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) ||
                                        Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow);

        /// <summary>Shift with Left or Right. True while held, also between two repeats.</summary>
        public bool HandleStepSize()
        {
            bool right = Input.GetKey(KeyCode.RightArrow);
            if (!ShiftHeld || CtrlHeld || (!right && !Input.GetKey(KeyCode.LeftArrow))) return false;
            if (Time.unscaledTime - lastStepChangeTime < StepChangeRepeatDelay) return true;

            int size = Mathf.Clamp(StepSize + (right ? 1 : -1), MinStepSize, maxStepSize);
            if (size == StepSize) return true;

            StepSize = size;
            lastStepChangeTime = Time.unscaledTime;
            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.StepSize(StepSize));
            return true;
        }

        /// <summary>Where to move now: 0 north, 1 east, 2 south, 3 west. False when there is nothing to do.</summary>
        public bool TakeMove(out int direction)
        {
            direction = Input.GetKey(KeyCode.UpArrow) ? 0
                : Input.GetKey(KeyCode.RightArrow) ? 1
                : Input.GetKey(KeyCode.DownArrow) ? 2
                : 3;
            if (ShiftHeld || !ArrowHeld || Time.unscaledTime - lastMoveTime < MoveRepeatDelay) return false;

            lastMoveTime = Time.unscaledTime;
            return true;
        }
    }
}
