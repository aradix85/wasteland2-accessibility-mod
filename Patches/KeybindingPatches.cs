using HarmonyLib;
using UnityEngine;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// While the game waits for a new key, it takes the first one that comes. The keys a screen reader is
    /// silenced or operated with are no choice, and Escape means never mind.
    /// </summary>
    [HarmonyPatch(typeof(RebindPopupMenu), "OnGUI")]
    public class RebindPopupMenu_OnGUI_Patch
    {
        [HarmonyPrefix]
        public static bool Prefix(RebindPopupMenu __instance)
        {
            if (Event.current.type != EventType.KeyDown) return true;
            switch (Event.current.keyCode)
            {
                case KeyCode.Escape:
                    __instance.Close();
                    ScreenReaderManager.SpeakInterrupt(MenuTexts.KeyNotChanged);
                    return false;
                case KeyCode.LeftControl:
                case KeyCode.RightControl:
                case KeyCode.CapsLock:
                case KeyCode.Insert:
                    return false;
                default:
                    return true;
            }
        }
    }

    /// <summary>Says which key a command has now, also for the command that lost it.</summary>
    [HarmonyPatch(typeof(KeybindingDisplay), "OnKeybindingChanged")]
    public class KeybindingDisplay_OnKeybindingChanged_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(KeybindingDisplay __instance, EventInfoBase eventInfo, string ___commandName)
        {
            var change = (EventInfo_KeybindingChanged)eventInfo;
            if (change.command != ___commandName) return;
            ScreenReaderManager.Speak(MenuTexts.SecondKey(UITextExtractor.CleanText(__instance.keyLabel.text),
                UITextExtractor.CleanText(__instance.bindingLabel.text),
                UITextExtractor.CleanText(__instance.secondaryBindingLabel.text)));
        }
    }
}
