using System;
using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>A short list to pick one from, such as what to do with the object on a tile.</summary>
    public class ChoiceMenu
    {
        private readonly List<KeyValuePair<string, Action>> choices = new List<KeyValuePair<string, Action>>();
        private readonly ListBrowser browser;

        public ChoiceMenu()
        {
            browser = new ListBrowser(() => choices.Count, () => ScreenReaderManager.SpeakInterrupt(Current));
        }

        public bool IsOpen { get; private set; }

        public int Count => choices.Count;

        /// <summary>The words of the choice the list stands on; the first when it has just opened.</summary>
        public string Current => choices[browser.Index].Key;

        public void Clear()
        {
            IsOpen = false;
            browser.Index = 0;
            choices.Clear();
        }

        public void Add(string text, Action chosen)
        {
            choices.Add(new KeyValuePair<string, Action>(text, chosen));
        }

        /// <summary>Shows the choices; the announcement names the first, see Current.</summary>
        public void Open(string announcement)
        {
            IsOpen = true;
            ScreenReaderManager.SpeakInterrupt(announcement);
        }

        /// <summary>Closes the list first, so that the choice itself may open the next one.</summary>
        public void ChooseCurrent()
        {
            Action chosen = choices[browser.Index].Value;
            Clear();
            chosen();
        }

        public void HandleInput()
        {
            if (browser.HandleKeys()) return;

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                ChooseCurrent();
            }
            else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
            {
                Clear();
                ScreenReaderManager.SpeakInterrupt(CommonTexts.Cancelled);
            }
        }
    }
}
