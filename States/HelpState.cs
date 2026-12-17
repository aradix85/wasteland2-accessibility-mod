using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>The keys of the screen that was open when Shift with slash was pressed, a sentence at a time.</summary>
    public class HelpState : AccessibilityStateBase
    {
        private static readonly List<string> Lines = new List<string>();

        private readonly ListBrowser browser;

        public HelpState()
        {
            browser = new ListBrowser(() => Lines.Count,
                () => ScreenReaderManager.SpeakInterrupt(Lines[browser.Index]), sideways: false);
        }

        public override string Name => "Help";
        public override int Priority => 96;
        public override bool IsActive => Lines.Count > 0;
        public override bool IsOverlay => true;

        public override string GetHelpText()
        {
            return string.Empty;
        }

        public static void Open(string help)
        {
            Lines.Clear();
            foreach (string line in Regex.Split(help, @"(?<=\.) "))
            {
                if (line.Length > 0) Lines.Add(line);
            }
        }

        public override void OnActivated()
        {
            base.OnActivated();
            browser.Index = 0;
            ScreenReaderManager.SpeakInterrupt(MenuTexts.HelpLines(Lines.Count, Lines[0]));
        }

        public override bool HandleInput()
        {
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressUINavigation = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            if (!browser.HandleKeys() && Input.GetKeyDown(KeyCode.Escape)) Lines.Clear();
            return true;
        }
    }
}
