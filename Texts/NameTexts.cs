namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>The words around the name of a thing or someone.</summary>
    public static class NameTexts
    {
        public static string HeadingCleanContainsNotMet(string heading, string clean, bool contains) =>
            $"{heading}: {clean}{(contains ? ", not met" : "")}";

        public const string UnknownCreature = "Unknown creature";
        public static string Dead(string who) => who + ", dead";
        public static string ExitTo(string destination) => "Exit to " + destination;
        public const string Destroyed = "destroyed";
        public const string Exploded = "exploded";
        public const string Broken = "broken";
        public const string Open = "open";
        public const string Closed = "closed";
        public const string Trapped = "trapped";
        public const string Alarmed = "alarmed";
        public const string NoPartyMembers = "No party members";
        public static string OfHealth(int curHP, int maxHP) => curHP + " of " + maxHP + " health";
        public const string LevelUpAvailable = "level up available";
        public const string Buff = "buff";
        public const string Debuff = "debuff";
        public const string Turn = "turn";
        public const string Turns = "turns";

        public static string TurnsRemainingTurnWordRemaining(int turnsRemaining, string turnWord) =>
            turnsRemaining + " " + turnWord + " remaining";

        public const string Second = "second";
        public const string Seconds = "seconds";

        public static string SecondsLeftSecWordRemaining(int secondsLeft, string secWord) =>
            secondsLeft + " " + secWord + " remaining";

        public const string RemovableBySurgeonOrItem = "removable by surgeon or item";
        public const string CannotBeRemoved = "cannot be removed";
    }
}
