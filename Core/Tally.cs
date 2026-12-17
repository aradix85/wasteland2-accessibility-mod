using System.Collections.Generic;

namespace Wasteland2AccessibilityMod.Core
{
    public static class Tally
    {
        /// <summary>Says the same thing once, with how many: "Corpse, 2 Door, Crate" in the order first met.</summary>
        public static List<string> Of(IEnumerable<string> names)
        {
            var order = new List<string>();
            var counts = new Dictionary<string, int>();
            foreach (string name in names)
            {
                if (!counts.ContainsKey(name))
                {
                    counts[name] = 0;
                    order.Add(name);
                }

                counts[name]++;
            }

            return order.ConvertAll(name => counts[name] > 1 ? counts[name] + " " + name : name);
        }
    }
}
