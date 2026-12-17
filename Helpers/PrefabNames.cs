using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>
    /// Turns what a level designer called an object into what it is. Most objects in the game have no
    /// other name: a sighted player sees a crate, and the file says "Simple Crate Gun - Alarmed (2)".
    /// What only the designer should know, such as a trap or how hard it is to open, is left out.
    /// Pure, so it can be tested on every name in the game without the game.
    /// </summary>
    public static class PrefabNames
    {
        // Left out wherever they stand.
        private static readonly HashSet<string> Filler = new HashSet<string>
        {
            "simple", "prefab", "object", "examine", "interactable", "activate", "repairable", "fixable", "pickup",
            "item", "lore", "new", "art", "death", "medium", "hard", "deadman", "scripted", "cops", "lab", "trigger",
            "correct", "good", "real", "secret", "hidden", "treasure", "target"
        };

        // Whole phrases, after the filler is gone. Where a name is the wrong way round or not a word.
        private static readonly Dictionary<string, string> Phrases = new Dictionary<string, string>
        {
            { "diggable", "dirt mound" },
            { "diggable shit", "dirt mound" },
            { "crate med", "medical crate" },
            { "walk in locker", "walk-in locker" },
            { "porta john", "portable toilet" },
            { "shit cow", "cow dung" },
            { "shit pig", "pig dung" },
            { "shit goat", "goat dung" },
            { "shit bat", "bat dung" },
            { "bat shit", "bat dung" },
            { "matthias monitor", "monitor" },
            { "skill statue", "statue" },
            { "location sign", "sign" },
            { "ammo can", "ammo box" },
            { "trashbag", "trash bag" },
            { "land mine", "land mine" },
            { "deadbody", "dead body" },
            { "vine door blocker", "vines over a door" },
            { "bramble obstruction", "brambles" },
            { "bramble obstruction small", "brambles" },
            { "e checkpoint footprints", "footprints" },
            { "corpse m", "corpse" },
            { "corpse f", "corpse" },
            { "m corpse", "corpse" },
            { "f corpse", "corpse" },
            { "drug lab tank", "tank" },
            { "cover wall", "wall" },
            { "door enter mine", "mine entrance" },
            { "door exit mine", "mine exit" },
            { "h r log book", "H.R. log book" },
            { "game", "object" },
            { "", "object" },
        };

        // A name that starts with one of these and goes on, is that thing with the rest in front of it.
        private static readonly string[] Heads = { "double door", "crate", "safe", "corpse" };

        private static readonly Regex Zone = new Regex(@"^(?:TEST_\w+\s+)?(?:(?:AZ|CA|LA|E)\d+[_ ]|(?:AZ|CA|LA|P)_)?");
        private static readonly Regex Size = new Regex(@"\d+x\d+");
        private static readonly Regex Words = new Regex(@"[A-Z]+(?![a-z])(?:'s)?|[A-Z]?[a-z]+(?:'s)?");
        private static readonly Regex BoobyTrap = new Regex(@"booby ?trap(?:ped)? ?");

        public static string Describe(string raw)
        {
            string name = Zone.Replace((raw ?? string.Empty).Replace("(Clone)", string.Empty).Trim(), string.Empty);
            name = Size.Replace(name, string.Empty);

            // After a dash stands which one it is, for the designer. Only a name that says nothing by
            // itself needs it: "Examine Object - Security Desk".
            string[] parts = Regex.Split(name, @"\s*-\s+");
            string kind = Spoken(parts[0]);
            if (parts.Length > 1 && (kind == "object" || kind == "dirt mound"))
            {
                string which = Spoken(parts[parts.Length - 1]);
                if (which != "object") kind = which;
            }

            return char.ToUpperInvariant(kind[0]) + kind.Substring(1);
        }

        private static string Spoken(string name)
        {
            IEnumerable<string> words = Words.Matches(name).Cast<Match>()
                .Select(word =>
                    word.Value.ToUpperInvariant() == word.Value && word.Value.Length > 1
                        ? word.Value
                        : word.Value.ToLowerInvariant())
                .Where(word => !Filler.Contains(word.ToLowerInvariant()));
            string phrase = BoobyTrap.Replace(string.Join(" ", words.ToArray()), string.Empty).Trim();

            string better;
            if (Phrases.TryGetValue(phrase, out better)) return better;

            foreach (string head in Heads)
            {
                if (phrase.StartsWith(head + " ")) return phrase.Substring(head.Length + 1) + " " + head;
            }

            return phrase;
        }
    }
}
