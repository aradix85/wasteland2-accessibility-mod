using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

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

        private static List<string> Log => Patches.HUD_Controller_QueueTextDescription_Patch.CombatLog;

        public bool IsOpen { get; private set; }

        public void Open()
        {
            if (Log.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt("Combat log is empty");
                return;
            }

            IsOpen = true;
            browser.Index = Log.Count - 1;
            ScreenReaderManager.SpeakInterrupt("Combat log, " + Log.Count + " entries. " + CurrentLine());
        }

        public void Reset()
        {
            IsOpen = false;
        }

        public void Close()
        {
            Reset();
            ScreenReaderManager.SpeakInterrupt("Log closed");
        }

        public bool HandleKeys()
        {
            return browser.HandleKeys();
        }

        // Counted from the newest, which is 1.
        private string CurrentLine()
        {
            return Log[browser.Index] + ", " + (Log.Count - browser.Index) + " of " + Log.Count;
        }
    }
}
