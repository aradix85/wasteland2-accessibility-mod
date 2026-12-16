using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Choosing with the cursor on whom to use an item.</summary>
    public class ItemTargeting
    {
        private ItemInstance_Usable item;
        private PC user;

        public bool IsActive => item != null;

        private string ItemName => UITextExtractor.CleanText(
            Language.Localize(item.template.displayName, false, false, string.Empty));

        public void Enter(ItemInstance_Usable chosen, PC ranger)
        {
            item = chosen;
            user = ranger;
            ScreenReaderManager.SpeakInterrupt("Select a target for " + ItemName
                + ". Move to a character and press Enter, or Escape to cancel");
        }

        public void Reset()
        {
            item = null;
            user = null;
        }

        public void Cancel()
        {
            Reset();
            UseASIManager.SetActiveASIName(null);
            UseASIManager.SetActiveASIItem(null, null);
            ScreenReaderManager.SpeakInterrupt("Item use cancelled");
        }

        /// <param name="target">Who stands on the tile, or null when nobody does.</param>
        public void UseOn(Mob target)
        {
            if (target == null)
            {
                ScreenReaderManager.SpeakInterrupt(
                    "No character on this tile. Move to a character and press Enter, or Escape to cancel");
                return;
            }

            UseASIManager.SetActiveASIItem(item, user);
            InputManager.PrepareUseItemActions(target.transform, target.GetComponent<Drama>(), target, false);
            ScreenReaderManager.SpeakInterrupt("Using " + ItemName + " on " + ObjectNames.OfMob(target));
            Reset();
        }
    }
}
