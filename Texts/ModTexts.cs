namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What the mod says of itself.</summary>
    public static class ModTexts
    {
        public static string TheAccessibilityModNeedsThe(string patchVersion) =>
            "The accessibility mod needs the Fan-Made Patch, which is not installed. Get version " + patchVersion +
            " or later from Nexus Mods, Wasteland 2, mod 93, and start the game again.";

        public static string PartsOfTheAccessibilityMod(int failed, string patchVersion) =>
            failed +
            " parts of the accessibility mod do not fit this version of the Fan-Made Patch. It was made for " +
            "version " + patchVersion + ".";
    }
}
