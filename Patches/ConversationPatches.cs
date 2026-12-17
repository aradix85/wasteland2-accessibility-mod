using System;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// The one place where the game puts a bubble into its logs: each into the text log, and a line of
    /// a conversation also into the conversation window.
    /// </summary>
    [HarmonyPatch(typeof(BubbleTextManager.BubbleTextInfo), "EmitToTextWindow")]
    public class BubbleTextInfo_EmitToTextWindow_Patch
    {
        /// <summary>
        /// The bubble being put there right now, or null. Both logs are filled inside that call, so
        /// this tells them which bubble a text came from.
        /// </summary>
        public static BubbleTextManager.BubbleTextInfo CurrentEmit { get; private set; }

        /// <summary>Someone calls out to the party or to others, outside a conversation.</summary>
        public static event Action<GameObject> Called;

        [HarmonyPrefix]
        public static void Prefix(BubbleTextManager.BubbleTextInfo __instance)
        {
            CurrentEmit = __instance;
            if (__instance.isBarkText && Called != null) Called(__instance.goOwner);
        }

        // Not a postfix: this also runs when the game's own method fails.
        [HarmonyFinalizer]
        public static void Finalizer()
        {
            CurrentEmit = null;
        }
    }

    /// <summary>A line in the conversation window.</summary>
    [HarmonyPatch(typeof(ConversationHUD), "AddText", new Type[]
    {
        typeof(string), typeof(float), typeof(ConversationHUD.NotifyDone),
        typeof(bool), typeof(bool)
    })]
    public class ConversationHUD_AddText_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(string p_value, bool isAppend, bool rangerSay)
        {
            // What the ranger says was read when it was chosen.
            if (isAppend || rangerSay) return;

            try
            {
                var bubble = BubbleTextInfo_EmitToTextWindow_Patch.CurrentEmit;

                // The name stands on a line of its own above what is said.
                int nameEnds = p_value.IndexOf('\n');
                if (nameEnds > 0 && bubble != null && !string.IsNullOrEmpty(bubble.textSpeakerName))
                    p_value = p_value.Substring(0, nameEnds) + ": " + p_value.Substring(nameEnds + 1);

                string text = UITextExtractor.CleanText(p_value);
                if (!string.IsNullOrEmpty(text)) ConversationReader.Add(text, bubble);
            }
            catch (Exception ex)
            {
                MelonLogger.Error("A line of a conversation could not be read: " + ex);
            }
        }
    }

    [HarmonyPatch(typeof(ConversationHUD), "OnConversationStart")]
    public class ConversationHUD_OnConversationStart_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(ConversationHUD __instance)
        {
            try
            {
                string name = __instance.npcNameLabel == null
                    ? null
                    : UITextExtractor.CleanText(__instance.npcNameLabel.text);
                // At once: behind the first line it says nothing new.
                ScreenReaderManager.SpeakDirect(
                    string.IsNullOrEmpty(name)
                        ? ConversationTexts.Conversation
                        : ConversationTexts.ConversationWith(name), false);
            }
            catch (Exception ex)
            {
                MelonLogger.Error("The start of a conversation could not be announced: " + ex);
            }
        }
    }

    [HarmonyPatch(typeof(ConversationHUD), "OnConversationEnd")]
    public class ConversationHUD_OnConversationEnd_Patch
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            ScreenReaderManager.Speak(ConversationTexts.ConversationEnded);
        }
    }
}
