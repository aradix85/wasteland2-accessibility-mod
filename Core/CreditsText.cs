using System;
using System.Collections.Generic;

namespace Wasteland2AccessibilityMod.Core
{
    /// <summary>
    /// The credits as lines to read one by one: a heading, or a job with everyone who did it. The game
    /// marks a heading with &lt;s&gt; and a job with &lt;t&gt; behind it; other marks are only about layout. An actor and the part stand apart with a |.
    /// </summary>
    public static class CreditsText
    {
        private const int NamesPerLine = 12;

        /// <param name="clean">Makes one line of the file into what is said.</param>
        public static List<string> Lines(string text, Func<string, string> clean)
        {
            var lines = new List<string>();
            var names = new List<string>();
            string job = null;

            foreach (string raw in text.Split('\n'))
            {
                string entry = raw.Trim();
                if (entry.EndsWith("<s>") || entry.EndsWith("<t>"))
                {
                    Flush(lines, ref job, names);
                    string heading = clean(entry.Substring(0, entry.Length - 3));
                    if (entry.EndsWith("<t>")) job = heading;
                    else lines.Add(heading);
                }
                else if (entry.Length > 0 && !entry.EndsWith("<p>") && !entry.EndsWith("<a>") && !entry.EndsWith("<b>"))
                {
                    names.Add(clean(entry).Replace("|", " as "));
                    if (names.Count == NamesPerLine) Flush(lines, ref job, names);
                }
            }

            Flush(lines, ref job, names);
            return lines;
        }

        private static void Flush(List<string> lines, ref string job, List<string> names)
        {
            string all = string.Join(", ", names.ToArray());
            if (job != null) lines.Add(all.Length > 0 ? job + ": " + all : job);
            else if (all.Length > 0) lines.Add(all);
            job = null;
            names.Clear();
        }
    }
}
