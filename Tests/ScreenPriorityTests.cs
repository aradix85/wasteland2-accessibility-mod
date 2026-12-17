using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Wasteland2AccessibilityMod.Tests
{
    /// <summary>
    /// Reads the sources, because a screen cannot exist without the game. Two screens with the same
    /// priority would be sorted as it happens, and then chance decides which of them gets the keys.
    /// </summary>
    public class ScreenPriorityTests
    {
        private static readonly Regex Priority = new Regex(@"override int Priority => (\d+);");

        [Fact]
        public void EveryScreenHasItsOwnPriority()
        {
            Dictionary<string, int> screens = Sources.Files()
                .Select(file => (Name: Path.GetFileName(file), Found: Priority.Match(File.ReadAllText(file))))
                .Where(screen => screen.Found.Success)
                .ToDictionary(screen => screen.Name, screen => int.Parse(screen.Found.Groups[1].Value));

            Assert.True(screens.Count > 20, "found only " + screens.Count + " screens");
            Assert.Empty(screens.GroupBy(screen => screen.Value).Where(same => same.Count() > 1)
                .Select(same => string.Join(" and ", same.Select(screen => screen.Key)) + " share " + same.Key));
        }
    }
}
