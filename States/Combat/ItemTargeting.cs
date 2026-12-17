using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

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
            ScreenReaderManager.SpeakInterrupt(FightTexts.SelectATargetForMove(ItemName));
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
            ScreenReaderManager.SpeakInterrupt(CommonTexts.ItemUseCancelled);
        }

        /// <param name="target">Who stands on the tile, or null when nobody does.</param>
        public void UseOn(Mob target)
        {
            if (target == null)
            {
                ScreenReaderManager.SpeakInterrupt(
                    FightTexts.NoCharacterOnThisTile);
                return;
            }

            UseASIManager.SetActiveASIItem(item, user);
            InputManager.PrepareUseItemActions(target.transform, target.GetComponent<Drama>(), target, false);
            ScreenReaderManager.SpeakInterrupt(FightTexts.UsingOn(ItemName, ObjectNames.OfMob(target)));
            Reset();
        }
    }
}
