using HarmonyLib;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// The end of the story, page by page. Each page is read when it comes, with its title when that is
    /// another one, and it stays until Enter. Escape throws the rest away, so it wants to be sure.
    /// </summary>
    public class EpilogueState : AccessibilityStateBase
    {
        private static string title = string.Empty;
        private static string page = string.Empty;

        private bool askedToSkip;

        public override string Name => "Epilogue";
        public override int Priority => 62;
        public override bool IsActive => SceneQueryCache.Find<EpilogueMenu>() != null;

        public override string GetHelpText()
        {
            return "The end of the story. Enter goes on to the next page, Tab or backslash reads this one again, " +
                   "Shift with backslash reads back earlier ones. Escape twice skips the rest.";
        }

        internal static void ShowTitle(string text)
        {
            title = UITextExtractor.CleanText(text);
            ScreenReaderManager.Speak(title);
        }

        internal static void ShowPage(string text)
        {
            page = UITextExtractor.CleanText(text);
            ScreenReaderManager.Speak(page);
        }

        public override void OnActivated()
        {
            askedToSkip = false;
            base.OnActivated();
        }

        public override bool HandleInput()
        {
            // The game itself goes to the next page when it sees Enter come up again.
            if (EnterPressed)
            {
                askedToSkip = false;
                return false;
            }

            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressUINavigation = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Backslash))
            {
                ScreenReaderManager.SpeakInterrupt(title + ". " + page);
            }
            else if (Input.GetKeyDown(KeyCode.Escape) && !askedToSkip)
            {
                askedToSkip = true;
                ScreenReaderManager.SpeakInterrupt("Escape again skips the rest of the ending. Enter goes on");
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                Object.FindObjectOfType<EpilogueMenu>().OnCloseClicked();
            }
            return true;
        }

        private static bool EnterPressed => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    [HarmonyPatch(typeof(EpilogueMenu), "SetTitle")]
    public class EpilogueMenu_SetTitle_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(string text)
        {
            EpilogueState.ShowTitle(text);
        }
    }

    [HarmonyPatch(typeof(EpilogueMenu), "SetText")]
    public class EpilogueMenu_SetText_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(string text)
        {
            EpilogueState.ShowPage(text);
        }
    }
}
