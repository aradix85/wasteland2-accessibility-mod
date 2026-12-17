using HarmonyLib;
using Wasteland2AccessibilityMod.States;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// Patch VendorScreen.OnTradeButtonClicked to block auto-finalize when managed.
    /// The game calls this after every item move (via OnItemDoubleClicked and OnItemDropped).
    /// When ShopState is managing navigation, we want items to go to escrow only —
    /// the user finalizes explicitly from the Escrow zone.
    /// </summary>
    [HarmonyPatch(typeof(VendorScreen), "OnTradeButtonClicked")]
    public class VendorScreen_OnTradeButtonClicked_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            // Return false = skip the original method when managed
            return !ShopState.IsManagedNavigation;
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
