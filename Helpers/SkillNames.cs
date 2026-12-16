using System.Collections.Generic;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>How the game's interactions with an object are called when spoken.</summary>
    public static class SkillNames
    {
        private static readonly Dictionary<string, string> ByAsi = new Dictionary<string, string>
        {
            { "Poked", "Interact" },
            { "perception", "Perception" },
            { "bruteForce", "Brute Force" },
            { "pickLock", "Pick Lock" },
            { "alarmDisarm", "Alarm Disarm" },
            { "safecrack", "Safecrack" },
            { "animalWhisperer", "Animal Whisperer" },
            { "demolitions", "Demolitions" },
            { "fieldMedic", "Field Medic" },
            { "outdoorsman", "Outdoorsman" },
            { "mechanicalRepair", "Mechanical Repair" },
            { "doctor", "Doctor" },
            { "toasterRepair", "Toaster Repair" },
            { "computerTech", "Computer Tech" },
        };

        public static string Of(string asi)
        {
            string name;
            return ByAsi.TryGetValue(asi, out name) ? name : asi;
        }
    }
}
