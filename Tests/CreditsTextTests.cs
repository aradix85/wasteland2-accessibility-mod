using Wasteland2AccessibilityMod.Core;
using Xunit;

namespace Wasteland2AccessibilityMod.Tests
{
    public class CreditsTextTests
    {
        [Fact]
        public void AJobIsOneLineWithEveryoneWhoDidIt()
        {
            Assert.Equal(new[] { "Studio", "Writers: Ann, Bob", "Cat as Dog" },
                CreditsText.Lines("Studio<s>\r\n<p>\r\nWriters<t>\r\nAnn\r\nBob\r\n\r\nThanks<s>\r\n<a>\r\nCat|Dog", s => s)
                    .FindAll(line => line != "Thanks"));
        }

        [Fact]
        public void ALongListComesInPieces()
        {
            string names = string.Join("\n", new string[30]).Replace("\n", "\nName");
            Assert.Equal(3, CreditsText.Lines("Backers<s>" + names, s => s).Count - 1);
        }
    }
}
