using System;
using UnityEngine;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Helpers
{
    // Value adjustment for attribute / skill / trait editors, through the game's own
    // editors, announcing boundary cases ("Maximum", "Minimum", "Locked", "Cannot select").
    public static partial class CharacterAnnouncementHelper
    {
        // ========== Value Adjustment ==========

        /// <summary>
        /// Moves the value by up to <paramref name="repeats"/> steps; the editor itself stops at the
        /// cap or when the points run out. SetCurrentValue is what a click on the level bar calls.
        /// OnPlusClicked and OnMinusClicked still exist in the patch but pass +1 and -1 where an
        /// absolute level is expected, so on attributes they do nothing.
        /// </summary>
        public static void AdjustAttribute(CHA_AttributeEditor editor, int direction, int repeats,
            Action announceCallback)
        {
            if (editor == null) return;
            int before = editor.GetAdjustedBaseValue();
            editor.SetCurrentValue(Mathf.Clamp(before + direction * repeats, Attribute.MinValue, Attribute.MaxValue));
            AnnounceAdjustment(before, editor.GetAdjustedBaseValue(), Attribute.MaxValue, direction, announceCallback);
        }

        /// <summary>The same for a skill.</summary>
        public static void AdjustSkill(CHA_SkillEditor editor, int direction, int repeats, Action announceCallback)
        {
            if (editor == null) return;
            int before = editor.GetAdjustedBaseValue();
            editor.SetCurrentValue(Mathf.Clamp(before + direction * repeats, Skill.MinValue, Skill.MaxValue));
            AnnounceAdjustment(before, editor.GetAdjustedBaseValue(), Skill.MaxValue, direction, announceCallback);
        }

        private static void AnnounceAdjustment(int before, int after, int highest, int direction,
            Action announceCallback)
        {
            if (after == before)
            {
                ScreenReaderManager.SpeakInterrupt(
                    direction < 0 ? CharacterTexts.Minimum :
                    after >= highest ? CharacterTexts.Maximum : CharacterTexts.NotEnoughPointsPhrase);
                return;
            }

            GlobalFxHandler sounds = MonoBehaviourSingleton<GlobalFxHandler>.GetInstance();
            if (direction > 0) sounds.CharacterCreation_Skill_Plus();
            else sounds.CharacterCreation_Skill_Minus();
            announceCallback?.Invoke();
        }

        /// <summary>
        /// Invokes the trait's pressed callback (sets currentEditor in CHA_TraitsPanel)
        /// then toggles the checkbox. Required to maintain proper game state.
        /// </summary>
        public static void ToggleTrait(CHA_TraitEditor editor)
        {
            if (editor == null) return;

            if (editor.checkboxButton != null && !editor.checkboxButton.isEnabled)
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.LockedPhrase);
                return;
            }

            // Must call pressedCallback BEFORE toggling checkbox
            var callback = PressedCallback.Get(editor);
            callback?.DynamicInvoke(editor);

            bool before = editor.checkbox.value;
            editor.checkbox.gameObject.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
            bool after = editor.checkbox.value;
            if (before != after)
            {
                string state = after ? CharacterTexts.Selected : CharacterTexts.NotSelected;
                ScreenReaderManager.SpeakInterrupt(state);
            }
            else
            {
                ScreenReaderManager.SpeakInterrupt(CharacterTexts.CannotSelect);
            }
        }
    }
}
