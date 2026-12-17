using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>
    /// The text of the game's own tooltips. The Fan-Made Patch writes complete tooltips per kind of
    /// item; this has the game build one, reads its labels in screen order and throws it away, so
    /// what is spoken is what is shown, without a copy of the calculations here.
    /// </summary>
    public static class GameTooltip
    {
        /// <summary>
        /// The tooltip of an item as cleaned lines, without its name, requirements and price: those
        /// depend on colour or on who is asking, and the caller adds them.
        /// </summary>
        public static List<string> ForItem(ItemInstance item, PC pc)
        {
            ItemInfoTooltip tooltip = MonoBehaviourSingleton<TooltipManager>.GetInstance().CreateItemTooltip(
                UIDragDropRoot.root.gameObject, item, pc, null, false, -1, false);

            var labels = new List<UILabel>(tooltip.GetComponentsInChildren<UILabel>());
            labels.Remove(tooltip.nameLabel);
            labels.Remove(tooltip.requirementLabel);
            labels.Remove(tooltip.valueLabel);
            // Says which mouse button uses the item, and the AP cost only during combat.
            var usable = tooltip as SkillItemInfoTooltip;
            if (usable != null) labels.Remove(usable.apCostLabel);
            // Its layout is fixed before CreateItemTooltip returns, so height gives the reading order.
            labels.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));

            var lines = new List<string>();
            foreach (UILabel label in labels)
                if (label.enabled)
                    lines.AddRange(UITextExtractor.CleanLines(label.text));

            tooltip.gameObject.SetActive(false);
            Object.Destroy(tooltip.gameObject);
            return lines;
        }

        /// <summary>
        /// A requirement text is a heading with one requirement per line, and marks what is missing
        /// only by a red colour. Here every line says both: "Requires: 4 Strength, not met".
        /// </summary>
        public static List<string> RequirementLines(string tooltip)
        {
            var lines = new List<string>();
            string heading = null;
            foreach (string line in (tooltip ?? "").Split('\n'))
            {
                string clean = UITextExtractor.CleanText(line);
                if (string.IsNullOrEmpty(clean)) continue;
                if (heading == null) heading = clean;
                else
                    lines.Add(NameTexts.HeadingCleanContainsNotMet(heading, clean,
                        line.Contains(GUIManager.redTextColorCode)));
            }

            return lines;
        }
    }
}
