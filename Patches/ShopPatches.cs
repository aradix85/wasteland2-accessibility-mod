using HarmonyLib;
using Wasteland2AccessibilityMod.States;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// The game trades at once after every move. Here things only lie ready, and the player says when:
    /// <see cref="ShopState"/> does the trade itself.
    /// </summary>
    [HarmonyPatch(typeof(VendorScreen), "OnTradeButtonClicked")]
    public class VendorScreen_OnTradeButtonClicked_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            return false;
        }
    }

    /// <summary>
    /// Patch Escrow.NotifyTradeFailed to announce trade failures.
    /// </summary>
    [HarmonyPatch(typeof(Escrow), "NotifyTradeFailed")]
    public class Escrow_NotifyTradeFailed_Patch
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            ScreenReaderManager.SpeakInterrupt(ShopTexts.TradeFailed);
        }
    }
}
