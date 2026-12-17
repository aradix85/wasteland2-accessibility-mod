namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said around a conversation, the ending and the credits.</summary>
    public static class ConversationTexts
    {
        public const string Conversation = "Conversation";
        public static string ConversationWith(string name) => "Conversation with " + name;
        public const string ConversationEnded = "Conversation ended";

        public const string ConversationHelp =
            "Conversation. Up and Down move through the options, Tab repeats the current one, Enter selects. " +
            "While the speaker is still talking, Enter skips the voiceover instead of selecting. Skill-check " +
            "options announce the required level and whether you pass; goodbye options announce as ends " +
            "conversation.";

        public const string LoadingPleaseWait = "Loading, please wait";
        public const string PressEnterToSkip = "Press Enter to skip";
        public static string SkillNameLevelRequired(string skillName, int required) => $"{skillName} level {required}";

        public static string LevelRequiredUnavailable(string skillName, int required) =>
            $"{skillName} level {required} required, unavailable";

        public const string EnterAKeywordOrPassword = "Enter a keyword or password";
        public const string Skipped = "Skipped";
        public const string EndsConversation = ", ends conversation";
        public static string SelectedIndexOfCount(int selectedIndex, int count) => $", {selectedIndex + 1} of {count}";
        public const string EnterKeywordOrPassword = "Enter keyword or password";
        public const string ThisOptionIsUnavailable = "This option is unavailable";

        public const string CreditsHelp =
            "Credits. Up and Down read line by line, Home and End go to the first and the last, Escape closes.";

        public static string CreditsLines(int count, string line) => "Credits, " + count + " lines. " + line;

        public const string EpilogueHelp =
            "The end of the story. Enter goes on to the next page, Tab or backslash reads this one again, " +
            "Shift with backslash reads back earlier ones. Escape twice skips the rest.";

        public const string EscapeAgainSkipsTheRest = "Escape again skips the rest of the ending. Enter goes on";

        public const string KeywordEntryHelp =
            "Text entry. Type your text, Enter submits, " + "Backspace deletes the last character, Escape cancels.";

        public static string Submitting(string value) => $"Submitting {value}";

        public static string TypeYourTextBackspaceTo(string title) =>
            $"{title}. Type your text, Backspace to delete, Enter to submit, Escape to cancel.";
    }
}
