using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>The lines about one ranger, opened from the tile that ranger stands on.</summary>
    public class PartyInfoPanel
    {
        private readonly bool inCombat;
        private readonly ListBrowser browser;
        private List<string> lines = new List<string>();
        private PC pc;

        /// <param name="inCombat">Adds action points, stance and a jammed weapon, and leaves out experience.</param>
        public PartyInfoPanel(bool inCombat)
        {
            this.inCombat = inCombat;
            browser = new ListBrowser(() => lines.Count, () => ScreenReaderManager.SpeakInterrupt(CurrentLine()));
        }

        public bool IsOpen => pc != null;

        public void Open(PC ranger, string name)
        {
            lines = CharacterAnnouncementHelper.BuildPartyMemberInfoLines(ranger, inCombat);
            if (lines.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(ExplorationTexts.NoInfoAvailable(name));
                return;
            }

            pc = ranger;
            browser.Index = 0;
            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.InfoItems(name, lines.Count, CurrentLine()));
        }

        public void Close()
        {
            pc = null;
            lines.Clear();
        }

        public void HandleInput()
        {
            if (browser.HandleKeys()) return;
            if (!Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.Return) &&
                !Input.GetKeyDown(KeyCode.KeypadEnter)) return;

            Close();
            if (inCombat) EventManager.ignoreNextBack = true;
            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.InfoClosed);
        }

        // Read from the ranger again each time: health and statuses change while the panel is open.
        private string CurrentLine()
        {
            lines = CharacterAnnouncementHelper.BuildPartyMemberInfoLines(pc, inCombat);
            browser.Index = Mathf.Clamp(browser.Index, 0, lines.Count - 1);
            return CommonTexts.LineIndexOfCount(lines[browser.Index], browser.Index + 1, lines.Count);
        }
    }
}
