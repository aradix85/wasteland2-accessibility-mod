using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Everything about one item, line by line: in the backpack, the shop and the hand-in screen.</summary>
    public class ItemInfoPanel
    {
        private readonly ListBrowser browser;
        private List<string> lines = new List<string>();

        public ItemInfoPanel()
        {
            browser = new ListBrowser(() => lines.Count, () => ScreenReaderManager.SpeakInterrupt(
                CommonTexts.LineIndexOfCount(lines[browser.Index], browser.Index + 1, lines.Count)), sideways: false);
        }

        public bool IsOpen { get; private set; }

        public void Open(List<string> itemLines)
        {
            lines = itemLines;
            IsOpen = true;
            browser.Index = 0;
            ScreenReaderManager.SpeakInterrupt(ItemTexts.ItemInfoLinesUseUp(lines[0], lines.Count));
        }

        public void Reset()
        {
            IsOpen = false;
        }

        public void HandleInput()
        {
            if (browser.HandleKeys()) return;
            if (!Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.I)) return;

            Reset();
            ScreenReaderManager.SpeakInterrupt(ItemTexts.ClosedItemInfo);
        }

        /// <summary>What the game writes about the item, apart from its numbers.</summary>
        public static void SayDescription(ItemInstance item, string withoutItem)
        {
            if (item == null || item.template == null)
            {
                ScreenReaderManager.SpeakInterrupt(withoutItem);
                return;
            }

            string description = UITextExtractor.CleanText(
                Language.Localize(item.template.description, false, false, string.Empty));
            ScreenReaderManager.SpeakInterrupt(
                string.IsNullOrEmpty(description) ? CommonTexts.NoDescriptionAvailable : description);
        }
    }
}
