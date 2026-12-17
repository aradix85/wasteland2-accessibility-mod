using System.Collections.Generic;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Patches;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>What was said during the fight, under Shift with L, from the newest line back.</summary>
    public class CombatLogViewer
    {
        private readonly ListBrowser browser;

        public CombatLogViewer()
        {
            browser = new ListBrowser(() => Log.Count,
                () => ScreenReaderManager.SpeakInterrupt(CurrentLine()), sideways: false);
        }

        private static List<string> Log => HUD_Controller_QueueTextDescription_Patch.CombatLog;

        public bool IsOpen { get; private set; }

        public void Open()
        {
            if (Log.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(FightTexts.CombatLogIsEmpty);
                return;
            }

            IsOpen = true;
            browser.Index = Log.Count - 1;
            ScreenReaderManager.SpeakInterrupt(FightTexts.CombatLogEntries(Log.Count, CurrentLine()));
        }

        public void Reset()
        {
            IsOpen = false;
        }

        public void Close()
        {
            Reset();
            ScreenReaderManager.SpeakInterrupt(FightTexts.LogClosed);
        }

        public bool HandleKeys()
        {
            return browser.HandleKeys();
        }

        // Counted from the newest, which is 1.
        private string CurrentLine()
        {
            return FightTexts.LogLine(Log[browser.Index], Log.Count - browser.Index, Log.Count);
        }
    }
}
