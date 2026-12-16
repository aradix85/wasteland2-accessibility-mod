using HarmonyLib;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// The messages that slide down at the top of the screen: the logbook has a new entry, the party gets
    /// or loses something, saving is not possible now.
    /// </summary>
    [HarmonyPatch(typeof(HUD_PopdownMessage), "AddMessage")]
    public class HUD_PopdownMessage_AddMessage_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(string msg)
        {
            ScreenReaderManager.Speak(UITextExtractor.CleanText(msg));
        }
    }
}
