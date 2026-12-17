using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// The last lines that were said, to read back: Shift with backslash, anywhere. Opens on the newest
    /// line; Up goes back in time. While it is open nothing is added, so the list stands still.
    /// </summary>
    public class HistoryState : AccessibilityStateBase
    {
        private const int MostLines = 50;

        private static readonly List<string> Lines = new List<string>();
        private static bool isOpen;

        private readonly ListBrowser browser;

        public HistoryState()
        {
            browser = new ListBrowser(() => Lines.Count,
                () => ScreenReaderManager.SpeakInterrupt(Lines[browser.Index]), sideways: false);
        }

        public override string Name => "History";
        public override int Priority => 95;
        public override bool IsActive => isOpen;
        public override bool IsOverlay => true;

        public override string GetHelpText()
        {
            return "The last " + MostLines + " lines that were said. Up goes back, Down goes forward, " +
                   "Home is the oldest and End the newest, Escape closes.";
        }

        public static void Remember(string line)
        {
            if (isOpen || (Lines.Count > 0 && Lines[Lines.Count - 1] == line)) return;
            Lines.Add(line);
            if (Lines.Count > MostLines) Lines.RemoveAt(0);
        }

        public static void Toggle()
        {
            isOpen = !isOpen && Lines.Count > 0;
        }

        public override void OnActivated()
        {
            browser.Index = Lines.Count - 1;
            ScreenReaderManager.SpeakInterrupt(Lines[browser.Index]);
            base.OnActivated();
        }

        public override bool HandleInput()
        {
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressUINavigation = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            if (!browser.HandleKeys() && Input.GetKeyDown(KeyCode.Escape)) isOpen = false;
            return true;
        }
    }
}
