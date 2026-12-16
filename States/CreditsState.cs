using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>The credits, to read at one's own pace while they roll by. Closing them is the game's own way out.</summary>
    public class CreditsState : AccessibilityStateBase
    {
        private readonly List<string> lines = new List<string>();
        private readonly ListBrowser browser;

        public CreditsState()
        {
            browser = new ListBrowser(() => lines.Count, Say, sideways: false);
        }

        public override string Name => "Credits";
        public override int Priority => 61;

        public override bool IsActive
        {
            get
            {
                var credits = SceneQueryCache.Find<CreditsScreen>();
                return credits != null && credits.gameObject.activeInHierarchy;
            }
        }

        public override string GetHelpText()
        {
            return "Credits. Up and Down read line by line, Home and End go to the first and the last, Escape closes.";
        }

        public override void OnActivated()
        {
            base.OnActivated();
            var credits = SceneQueryCache.Find<CreditsScreen>();
            lines.Clear();
            lines.AddRange(CreditsText.Lines(credits.creditsTextAsset.text + "\n" + credits.backerTextAsset.text,
                entry => UITextExtractor.CleanText(Language.Localize(entry, false, false, string.Empty))));
            browser.Index = 0;
            ScreenReaderManager.SpeakInterrupt("Credits, " + lines.Count + " lines. " + lines[0]);
        }

        private void Say()
        {
            ScreenReaderManager.SpeakInterrupt(lines[browser.Index]);
        }

        public override bool HandleInput()
        {
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressUINavigation = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            if (browser.HandleKeys()) return true;
            if (Input.GetKeyDown(KeyCode.Escape)) SceneQueryCache.Find<CreditsScreen>().OnCloseClicked();
            else if (Input.GetKeyDown(KeyCode.Tab)) Say();
            return true;
        }
    }
}
