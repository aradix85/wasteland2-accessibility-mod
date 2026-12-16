using Wasteland2AccessibilityMod.Core;
using Xunit;

namespace Wasteland2AccessibilityMod.Tests
{
    public class TallyTests
    {
        [Fact]
        public void CountsInTheOrderFirstMet()
        {
            Assert.Equal(new[] { "2 Door", "Crate", "3 Corpse" },
                Tally.Of(new[] { "Door", "Crate", "Corpse", "Door", "Corpse", "Corpse" }));
        }
    }
}
