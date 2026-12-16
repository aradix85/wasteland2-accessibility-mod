namespace Wasteland2AccessibilityMod.Helpers
{
    public static class Rangers
    {
        /// <summary>The ranger who acts: the first one selected, or else the first in the party; null without a party.</summary>
        public static PC Selected()
        {
            if (MonoBehaviourSingleton<InputManager>.HasInstance())
            {
                PC selected = MonoBehaviourSingleton<InputManager>.GetInstance().GetFirstSelectedPlayer();
                if (selected != null) return selected;
            }

            if (!MonoBehaviourSingleton<Game>.HasInstance()) return null;
            var party = MonoBehaviourSingleton<Game>.GetInstance().party;
            return party != null && party.Count > 0 ? party[0] : null;
        }

        /// <summary>The name as the game stores it, with its marks.</summary>
        public static string RawName(PC pc)
        {
            if (pc.template != null && !string.IsNullOrEmpty(pc.template.displayName))
                return pc.template.displayName;
            if (pc.pcTemplate != null && !string.IsNullOrEmpty(pc.pcTemplate.displayName))
                return pc.pcTemplate.displayName;
            return pc.name ?? "Unknown";
        }
    }
}
