using Wasteland2AccessibilityMod.Helpers;
using Xunit;

namespace Wasteland2AccessibilityMod.Tests
{
    public class PrefabNamesTests
    {
        [Theory]
        [InlineData("Simple Crate Gun (2)", "Gun crate")]
        [InlineData("Simple Crate Medical", "Medical crate")]
        [InlineData("Simple Safe Electronic", "Electronic safe")]
        [InlineData("Simple Double Door Chainlink - Pitbull", "Chainlink double door")]
        [InlineData("Simple Diggable Object Hard", "Dirt mound")]
        [InlineData("Simple Diggable Object - Ace's Grave", "Ace's grave")]
        [InlineData("ExamineObjectTombstone05", "Tombstone")]
        [InlineData("ExamineObject - 1b - Dead Raider", "Dead raider")]
        [InlineData("AZ1_VineDoorBlocker", "Vines over a door")]
        [InlineData("RepairableToaster - JB", "Toaster")]
        [InlineData("H.R. Log Book", "H.R. log book")]
        [InlineData("JailDoor(Clone)", "Jail door")]
        [InlineData("P_CoverWall_3x2", "Wall")]
        [InlineData("P_Rock_Desert_04", "Rock desert")]
        public void SaysWhatItIs(string raw, string spoken)
        {
            Assert.Equal(spoken, PrefabNames.Describe(raw));
        }

        [Theory]
        [InlineData("Simple Booby Trap Safe", "Safe")]
        [InlineData("Simple Large Crate BoobyTrap", "Large crate")]
        [InlineData("Simple Safe - Hidden", "Safe")]
        [InlineData("Simple Crate - Alarmed JB", "Crate")]
        [InlineData("Simple Shit Cow - Trapped", "Cow dung")]
        [InlineData("Floor Panel Correct", "Floor panel")]
        public void KeepsWhatThePlayerHasToFindOut(string raw, string spoken)
        {
            Assert.Equal(spoken, PrefabNames.Describe(raw));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("GameObject")]
        [InlineData("(Clone)")]
        public void IsNeverEmpty(string raw)
        {
            Assert.False(string.IsNullOrEmpty(PrefabNames.Describe(raw)));
        }
    }
}
