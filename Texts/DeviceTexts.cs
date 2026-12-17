namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said at a keypad and at the computer.</summary>
    public static class DeviceTexts
    {
        public const string ComputerGameHelp =
            "Snake game. Steer with W A S D. A beep beacon points to the food: panned left or right for " +
            "direction, higher pitch when the food is above you, faster and louder as you get closer. A low " +
            "buzz warns when the cell ahead is deadly. Escape closes the computer.";

        public static string YouWinScorePressR(int score) =>
            $"You win. Score {score}. Press R to restart or Escape to close.";

        public static string GameOverScorePressR(int score) =>
            $"Game over. Score {score}. Press R to restart or Escape to close.";

        public const string RestartingPressAnyLetterTo = "Restarting. Press any letter to begin.";
        public const string NewGame = "New game.";

        public const string SnakeGameSteerWithW =
            "Snake game. Steer with W A S D. A beep beacon points to the food. " + "Escape closes the computer.";

        public const string Up = "up";
        public const string Right = "right";
        public const string Down = "down";
        public const string Left = "left";

        public const string KeypadHelp =
            "Keypad. Type digits zero to nine, top row or numpad, up to eight. Backspace deletes the last " +
            "digit, C clears, Enter submits, Escape cancels.";

        public const string Cleared = "Cleared";
        public static string Submitting(int value) => $"Submitting {value}";

        public const string EnterPasscodeTypeDigitsBackspace =
            "Enter passcode. Type digits, Backspace to delete, C to clear, Enter to submit, Escape to cancel.";

        public const string MaximumLengthReached = "Maximum length reached";
    }
}
