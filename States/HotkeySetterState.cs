using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// The number keys 1 to 9 use a skill or an item, as in the game. Shift with a number opens the game's
    /// list of what can be put under it; in the game that takes a right click on the button.
    /// </summary>
    public class HotkeySetterState : AccessibilityStateBase
    {
        private static readonly PrivateField<HUD_HotkeySetter, HUD_ModeButtonASI> Button =
            new PrivateField<HUD_HotkeySetter, HUD_ModeButtonASI>("parentButton");

        private readonly List<HUD_HotkeyOptionButton> options = new List<HUD_HotkeyOptionButton>();
        private readonly ListBrowser browser;

        public HotkeySetterState()
        {
            browser = new ListBrowser(() => options.Count, Say);
        }

        public override string Name => "HotkeySetter";
        public override int Priority => 57;
        public override bool IsActive => SceneQueryCache.Find<HUD_HotkeySetter>() != null;

        public override string GetHelpText()
        {
            return MenuTexts.HotkeySetterHelp;
        }

        /// <summary>A number that has nothing under it says so, and Shift with a number opens the list.</summary>
        public static bool HandleNumbers(bool shift)
        {
            for (int number = 1; number <= 9; number++)
            {
                if (!Input.GetKeyDown(KeyCode.Alpha0 + number)) continue;
                foreach (HUD_ModeButtonASI button in Object.FindObjectsOfType<HUD_ModeButtonASI>())
                {
                    if (button.keyNumber != number) continue;
                    if (shift) button.OpenSetMenu();
                    else if (button.IsEmpty())
                        ScreenReaderManager.SpeakInterrupt(MenuTexts.NothingUnderShiftPutsSomething(number));
                    return shift || button.IsEmpty();
                }
            }

            return false;
        }

        public override void OnActivated()
        {
            base.OnActivated();
            options.Clear();
            browser.Index = 0;
        }

        public override bool HandleInput()
        {
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressUINavigation = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            var setter = SceneQueryCache.Find<HUD_HotkeySetter>();
            if (options.Count == 0)
            {
                // The game fills its list in its own first frame.
                options.AddRange(setter.buttonGrid.GetComponentsInChildren<HUD_HotkeyOptionButton>());
                if (options.Count > 0)
                    ScreenReaderManager.SpeakInterrupt(
                        MenuTexts.UnderKeyNumberCurrent(Button.Get(setter).keyNumber, Current));
                return true;
            }

            if (browser.HandleKeys()) return true;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                ScreenReaderManager.SpeakInterrupt(MenuTexts.ThingUnderKeyNumber(NameOf(options[browser.Index]),
                    Button.Get(setter).keyNumber));
                setter.SendMessage("OnHotkeyOptionButtonClicked", options[browser.Index].gameObject);
            }
            else if (Input.GetKeyDown(KeyCode.Escape)) setter.Close();
            else if (Input.GetKeyDown(KeyCode.Tab)) Say();

            return true;
        }

        private string Current =>
            MenuTexts.ThingIndexOfCount(NameOf(options[browser.Index]), browser.Index + 1, options.Count);

        private static string NameOf(HUD_HotkeyOptionButton option)
        {
            return UITextExtractor.CleanText(option.nameLabel.text);
        }

        private void Say()
        {
            ScreenReaderManager.SpeakInterrupt(Current);
        }
    }
}
