using System;
using System.Collections.Generic;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>One thing the player can have a ranger do from a menu.</summary>
    public class MenuAction
    {
        public string Label;
        public string Status; // "3 AP", "level 4"; empty for none
        public bool IsEnabled;
        public Action Execute;
    }

    /// <summary>A list of actions: browse, and carry one out.</summary>
    public class ActionMenu
    {
        private readonly string closedText;
        private readonly bool repeatsChoice;
        private readonly ListBrowser browser;

        public List<MenuAction> Actions { get; private set; }
        public bool IsOpen { get; private set; }

        /// <param name="closedText">Said when the menu closes without a choice.</param>
        /// <param name="repeatsChoice">Says the chosen action before it is carried out.</param>
        /// <param name="sideways">Left and Right step through the list as well.</param>
        public ActionMenu(string closedText, bool repeatsChoice, bool sideways = true)
        {
            this.closedText = closedText;
            this.repeatsChoice = repeatsChoice;
            Actions = new List<MenuAction>();
            browser = new ListBrowser(() => Actions.Count,
                () => ScreenReaderManager.SpeakInterrupt(CurrentLine()), sideways);
        }

        /// <summary>Opens on the first of Actions, or the first that starts with a text. It must hold at least one.</summary>
        public void Open(string header, string startsWith = "")
        {
            IsOpen = true;
            browser.Index = Math.Max(0, Actions.FindIndex(action => action.Label.StartsWith(startsWith)));
            ScreenReaderManager.SpeakInterrupt(header + ". " + CurrentLine());
        }

        public bool HandleKeys()
        {
            return browser.HandleKeys();
        }

        /// <summary>Forgets the menu without a word, for when the screen it belongs to goes away.</summary>
        public void Reset()
        {
            IsOpen = false;
            Actions.Clear();
        }

        public void Close()
        {
            Reset();
            ScreenReaderManager.SpeakInterrupt(closedText);
        }

        public void ExecuteCurrent()
        {
            MenuAction action = Actions[browser.Index];
            if (!action.IsEnabled)
            {
                ScreenReaderManager.SpeakInterrupt(ExplorationTexts.Unavailable(action.Label));
                return;
            }

            if (repeatsChoice) ScreenReaderManager.SpeakInterrupt(action.Label);
            Reset();
            action.Execute();
        }

        private string CurrentLine()
        {
            MenuAction action = Actions[browser.Index];
            string line = action.Label;
            if (!string.IsNullOrEmpty(action.Status)) line += ", " + action.Status;
            if (!action.IsEnabled) line += ExplorationTexts.UnavailableSuffix;
            return CommonTexts.LineIndexOfCount(line, browser.Index + 1, Actions.Count);
        }
    }
}
