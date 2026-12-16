using System;
using MelonLoader;
using UnityEngine;

namespace Wasteland2AccessibilityMod.Helpers
{
    // Value adjustment for attribute / skill / trait editors, through the game's own
    // editors, announcing boundary cases ("Maximum", "Minimum", "Locked", "Cannot select").
    public static partial class CharacterAnnouncementHelper
    {
        // ========== Value Adjustment ==========

        public static void AdjustAttribute(CHA_AttributeEditor editor, int direction, Action announceCallback)
        {
            AdjustAttribute(editor, direction, 1, announceCallback);
        }

        /// <summary>
        /// Moves the value by up to <paramref name="repeats"/> steps; the editor itself stops at the
        /// cap or when the points run out. SetCurrentValue is what a click on the level bar calls.
        /// OnPlusClicked and OnMinusClicked still exist in the patch but pass +1 and -1 where an
        /// absolute level is expected, so on attributes they do nothing.
        /// </summary>
        public static void AdjustAttribute(CHA_AttributeEditor editor, int direction, int repeats, Action announceCallback)
        {
            if (editor == null) return;
            int before = editor.GetAdjustedBaseValue();
            editor.SetCurrentValue(Mathf.Clamp(before + direction * repeats, Attribute.MinValue, Attribute.MaxValue));
            AnnounceAdjustment(editor.GetAdjustedBaseValue() != before, direction, announceCallback);
        }

        public static void AdjustSkill(CHA_SkillEditor editor, int direction, Action announceCallback)
        {
            AdjustSkill(editor, direction, 1, announceCallback);
        }

        /// <summary>The same for a skill.</summary>
        public static void AdjustSkill(CHA_SkillEditor editor, int direction, int repeats, Action announceCallback)
        {
            if (editor == null) return;
            int before = editor.GetAdjustedBaseValue();
            editor.SetCurrentValue(Mathf.Clamp(before + direction * repeats, Skill.MinValue, Skill.MaxValue));
            AnnounceAdjustment(editor.GetAdjustedBaseValue() != before, direction, announceCallback);
        }

        private static void AnnounceAdjustment(bool changed, int direction, Action announceCallback)
        {
            if (!changed)
            {
                ScreenReaderManager.SpeakInterrupt(direction > 0 ? "Maximum" : "Minimum");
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
            EnsureReflectionCached();
            if (editor == null) return;

            if (editor.checkboxButton != null && !editor.checkboxButton.isEnabled)
            {
                ScreenReaderManager.SpeakInterrupt("Locked");
                return;
            }

            // Must call pressedCallback BEFORE toggling checkbox
            if (pressedCallbackField != null)
            {
                var callback = pressedCallbackField.GetValue(editor) as Delegate;
                callback?.DynamicInvoke(editor);
            }

            bool before = editor.checkbox.value;
            editor.checkbox.gameObject.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
            bool after = editor.checkbox.value;
            if (before != after)
            {
                string state = after ? "selected" : "not selected";
                ScreenReaderManager.SpeakInterrupt(state);
            }
            else
            {
                ScreenReaderManager.SpeakInterrupt("Cannot select");
            }
        }
    }
}
