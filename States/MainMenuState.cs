using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// Handles keyboard navigation for the main menu.
    /// Above conversation/inventory but below dialogs.
    /// Implements direct keyboard navigation since the game's UIButtonKeys
    /// may not be configured for keyboard-only use.
    /// </summary>
    public class MainMenuState : AccessibilityStateBase
    {
        public override string Name => "MainMenu";
        public override int Priority => 61;

        public override string GetHelpText()
        {
            return "Main menu. Up and Down move between entries, Enter activates the focused entry.";
        }

        // The version is said once, where the player first arrives, so that anyone who reports
        // something can tell which build they have.
        private static bool announcedVersion;

        private class Entry
        {
            public GameObject Button;
            public string Name;
        }

        // What can be chosen now, from top to bottom.
        private readonly List<Entry> entries = new List<Entry>();
        private readonly ListBrowser browser;
        private GameObject selected;

        // The game looks for saved games first; until then Continue and Load cannot be chosen.
        private bool firstEntrySaid;

        public MainMenuState()
        {
            browser = new ListBrowser(() => entries.Count, () => Select(interrupt: true), sideways: false);
        }

        public override bool IsActive
        {
            get
            {
                if (!MonoBehaviourSingleton<GUIManager>.HasInstance()) return false;

                // Check if main menu exists and is the TOP menu (not covered by submenus)
                MainMenu menu = MonoBehaviourSingleton<GUIManager>.GetInstance().GetMainMenu();
                if (menu == null) return false;

                // Only active if the MainMenu is the top menu
                return menu.isTopMenu;
            }
        }

        public override void OnActivated()
        {
            base.OnActivated();
            selected = null;
            firstEntrySaid = false;

            string intro = "Main Menu. Use Up and Down arrows to navigate, Enter to select.";
            if (!announcedVersion)
            {
                announcedVersion = true;
                intro = $"Accessibility mod for the Fan-Made Patch, version {BuildInfo.Version}. " + intro;
            }
            ScreenReaderManager.SpeakInterrupt(intro);
        }

        public override bool HandleInput()
        {
            MainMenu menu = MonoBehaviourSingleton<GUIManager>.GetInstance().GetMainMenu();
            FindEntries(menu);

            if (browser.HandleKeys())
            {
                firstEntrySaid = true;
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if (browser.Index >= 0)
                    entries[browser.Index].Button.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
                return true;
            }

            if (!firstEntrySaid && !menu.continueSpinner.activeSelf && entries.Count > 0)
            {
                firstEntrySaid = true;
                Select(interrupt: false);
            }
            else if (firstEntrySaid && FollowGameSelection())
            {
                Select(interrupt: true);
            }
            return false;
        }

        private void FindEntries(MainMenu menu)
        {
            entries.Clear();
            Add(menu.continueButton, menu.continueLabel);
            Add(menu.loadButton, menu.loadLabel);
            Add(menu.newGameButton, menu.newGameLabel);
            Add(menu.optionsButton, menu.optionsLabel);
            Add(menu.creditsButton, menu.creditsLabel);
            Add(menu.dlcButton.transform, menu.dlcLabel);
            Add(menu.exitButton.transform, menu.exitGameLabel);

            if (!firstEntrySaid) FollowGameSelection();
            else browser.Index = entries.FindIndex(entry => entry.Button == selected);
            browser.KeepInside();
        }

        private void Add(Component part, UILabel label)
        {
            if (!part.gameObject.activeInHierarchy) return;
            var button = part.GetComponent<UIButton>();
            if (button != null && !button.isEnabled) return;

            entries.Add(new Entry { Button = part.gameObject, Name = UITextExtractor.CleanText(label.text) });
        }

        /// <summary>The game chooses for itself at the start, and with the mouse. True when that is another entry.</summary>
        private bool FollowGameSelection()
        {
            int place = entries.FindIndex(entry => entry.Button == UICamera.selectedObject);
            if (place < 0 || entries[place].Button == selected) return false;

            browser.Index = place;
            return true;
        }

        private void Select(bool interrupt)
        {
            Entry entry = entries[browser.Index];
            selected = entry.Button;
            UICamera.selectedObject = selected;
            selected.SendMessage("OnHover", true, SendMessageOptions.DontRequireReceiver);

            string text = entry.Name + ", " + (browser.Index + 1) + " of " + entries.Count;
            if (interrupt) ScreenReaderManager.SpeakInterrupt(text);
            else ScreenReaderManager.Speak(text);
        }
    }
}
