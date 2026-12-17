using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Wasteland2AccessibilityMod.Tests
{
    /// <summary>The source files of the mod, for rules the compiler does not know.</summary>
    internal static class Sources
    {
        internal static string Root([CallerFilePath] string here = "") =>
            Path.GetDirectoryName(Path.GetDirectoryName(here));

        internal static IEnumerable<string> Files() =>
            Directory.GetFiles(Root(), "*.cs").Concat(new[] { "Core", "Helpers", "Patches", "States" }
                .SelectMany(folder => Directory.GetFiles(Path.Combine(Root(), folder), "*.cs", SearchOption.AllDirectories)));
    }
}
