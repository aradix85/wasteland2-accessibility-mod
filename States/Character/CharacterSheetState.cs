using System;
using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// A screen that lists a ranger's attributes, skills and perks and lets you spend points on them.
    /// The game has two: one for making a ranger and one for the rangers you play with.
    /// </summary>
    public abstract class CharacterSheetState : AccessibilityStateBase
    {
        protected readonly List<GameObject> controlList = new List<GameObject>();
        protected int controlIndex = -1;

        // Enter on a value: from then on Left and Right change it, until Enter or Escape.
        protected bool isEditingValue;

        protected string lastAnnouncedText;
        protected int lastAnnouncedIndex = -1;

        protected abstract void OpenStatDescription(GameObject stat);

        protected abstract void OpenTraitDescription(Trait trait);

        /// <summary>That part of the current control, or null when it has none.</summary>
        protected T Current<T>() where T : Component
        {
            return controlIndex >= 0 && controlIndex < controlList.Count
                ? controlList[controlIndex].GetComponent<T>()
                : null;
        }

        protected static bool EnterPressed =>
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

        private static bool MinusPressed => Input.GetKeyDown(KeyCode.KeypadMinus) || Input.GetKeyDown(KeyCode.Minus);

        private static bool PlusPressed => Input.GetKeyDown(KeyCode.KeypadPlus) || Input.GetKeyDown(KeyCode.Equals);

        protected static void SelectControl(GameObject control)
        {
            UICamera.selectedObject = control;
        }

        protected virtual void NavigateList(int direction)
        {
            if (controlList.Count == 0) return;

            int next = controlIndex + direction;
            bool wrapped = next < 0 || next >= controlList.Count;
            if (next < 0) next = controlList.Count - 1;
            else if (next >= controlList.Count) next = 0;
            if (next == controlIndex) return;

            controlIndex = next;
            if (wrapped) MenuCue.PlayWrap();
            SelectControl(controlList[controlIndex]);
            AnnounceCurrentControl();
        }

        protected virtual string DescribeControl(GameObject control)
        {
            return CharacterAnnouncementHelper.GetControlAnnouncement(control);
        }

        protected virtual void AnnounceCurrentControl(bool interrupt = true)
        {
            if (controlIndex < 0 || controlIndex >= controlList.Count || controlList[controlIndex] == null) return;
            AnnounceOnce(DescribeControl(controlList[controlIndex]), interrupt);
        }

        /// <summary>Says a line, unless it is the one just said at the same place.</summary>
        protected void AnnounceOnce(string text, bool interrupt)
        {
            if (string.IsNullOrEmpty(text) || (text == lastAnnouncedText && controlIndex == lastAnnouncedIndex)) return;

            lastAnnouncedText = text;
            lastAnnouncedIndex = controlIndex;
            if (interrupt) ScreenReaderManager.SpeakInterrupt(text);
            else ScreenReaderManager.Speak(text);
        }

        /// <summary>Changes the attribute or skill the list stands on; Shift and Control take bigger steps.</summary>
        private void AdjustCurrent(int direction)
        {
            int repeats = StepInput.Repeats(StepInput.Current());
            Action announce = () => AnnounceCurrentControl();

            var attribute = Current<CHA_AttributeEditor>();
            if (attribute != null) CharacterAnnouncementHelper.AdjustAttribute(attribute, direction, repeats, announce);

            var skill = Current<CHA_SkillEditor>();
            if (skill != null) CharacterAnnouncementHelper.AdjustSkill(skill, direction, repeats, announce);
        }

        /// <summary>The keys while a value is being edited. Up and Down do nothing then.</summary>
        protected bool HandleEditingKeys()
        {
            if (EnterPressed || Input.GetKeyDown(KeyCode.Escape))
            {
                isEditingValue = false;
                ScreenReaderManager.SpeakInterrupt("Done editing");
                AnnounceCurrentControl(interrupt: false);
            }
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || MinusPressed) AdjustCurrent(-1);
            else if (Input.GetKeyDown(KeyCode.RightArrow) || PlusPressed) AdjustCurrent(1);
            else if (Input.GetKeyDown(KeyCode.I)) DescribeCurrentStat();
            else return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow);
            return true;
        }

        /// <summary>The keys a list of attributes or skills has anywhere.</summary>
        protected bool HandleValueKeys()
        {
            if (HandleUpAndDown()) return true;
            if (PlusPressed) AdjustCurrent(1);
            else if (MinusPressed) AdjustCurrent(-1);
            else if (EnterPressed) StartEditing();
            else if (Input.GetKeyDown(KeyCode.I)) DescribeCurrentStat();
            else return false;
            return true;
        }

        protected bool HandleUpAndDown()
        {
            bool up = Input.GetKeyDown(KeyCode.UpArrow);
            if (!up && !Input.GetKeyDown(KeyCode.DownArrow)) return false;
            NavigateList(up ? -1 : 1);
            return true;
        }

        /// <summary>The keys of the list of perks.</summary>
        protected bool HandleTraitKeys()
        {
            if (HandleUpAndDown()) return true;

            var editor = Current<CHA_TraitEditor>();
            if (EnterPressed || Input.GetKeyDown(KeyCode.Space))
            {
                if (editor != null && editor.checkbox != null) CharacterAnnouncementHelper.ToggleTrait(editor);
                return true;
            }

            if (!Input.GetKeyDown(KeyCode.I)) return false;
            if (editor == null) return true;

            Trait trait = CharacterAnnouncementHelper.GetTraitFromEditor(editor);
            if (trait != null) OpenTraitDescription(trait);
            else ScreenReaderManager.SpeakInterrupt("No description available");
            return true;
        }

        private void StartEditing()
        {
            string name = null;
            var attribute = Current<CHA_AttributeEditor>();
            var skill = Current<CHA_SkillEditor>();
            if (attribute != null) name = attribute.nameLabel != null ? attribute.nameLabel.text : attribute.attributeName;
            else if (skill != null) name = skill.nameLabel != null ? skill.nameLabel.text : skill.skillName;
            if (name == null) return;

            isEditingValue = true;
            ScreenReaderManager.SpeakInterrupt(
                "Editing " + UITextExtractor.CleanText(name) + ". Left and Right to adjust, Enter to confirm");
        }

        private void DescribeCurrentStat()
        {
            if (controlIndex >= 0 && controlIndex < controlList.Count) OpenStatDescription(controlList[controlIndex]);
        }
    }
}
