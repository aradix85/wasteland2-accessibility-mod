using System.Reflection;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// Handles the safe / passcode keypad popup (KeypadMenu).
    /// Above GenericMenuState so the keypad gets specialized
    /// digit-entry handling, below DialogState so the "Incorrect Passcode"
    /// modal that appears after a wrong entry takes over cleanly.
    /// </summary>
    public class KeypadState : AccessibilityStateBase
    {
        public override string Name => "Keypad";
        public override int Priority => 59;

        public override string GetHelpText()
        {
            return "Keypad. Type digits zero to nine, top row or numpad, up to eight. " +
                   "Backspace deletes the last digit, C clears, Enter submits, Escape cancels.";
        }

        // Set while this state is active so the OnGUI suppressor patch can block
        // the keypad's native key handling and avoid double-entry.
        public static bool Active = false;

        private KeypadMenu cachedMenu;
        private static readonly PrivateField<KeypadMenu, string> CurrentValue =
            new PrivateField<KeypadMenu, string>("currentValue");
        private static readonly PrivateMethod<KeypadMenu> AddToValue =
            new PrivateMethod<KeypadMenu>("AddToValue", typeof(int));

        public override bool IsActive
        {
            get
            {
                var menu = Helpers.SceneQueryCache.Find<KeypadMenu>();
                return menu != null && menu.gameObject.activeInHierarchy;
            }
        }

        public override bool HandleInput()
        {
            if (cachedMenu == null || !cachedMenu.gameObject.activeInHierarchy)
            {
                cachedMenu = UnityEngine.Object.FindObjectOfType<KeypadMenu>();
                if (cachedMenu == null) return false;
            }

            // Suppress all other input paths while typing into the keypad
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressUINavigation = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            // Digits: top-row 0-9 and numpad 0-9
            for (int d = 0; d <= 9; d++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha0 + d) || Input.GetKeyDown(KeyCode.Keypad0 + d))
                {
                    EnterDigit(d);
                    return true;
                }
            }

            // Backspace deletes last digit
            if (Input.GetKeyDown(KeyCode.Backspace))
            {
                Backspace();
                return true;
            }

            // C clears the field (matches the on-screen Clear button)
            if (Input.GetKeyDown(KeyCode.C))
            {
                cachedMenu.OnClearClicked();
                ScreenReaderManager.SpeakInterrupt("Cleared");
                return true;
            }

            // Enter submits
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                int value = cachedMenu.GetValue();
                ScreenReaderManager.SpeakInterrupt($"Submitting {value}");
                cachedMenu.OnEnterClicked(null);
                return true;
            }

            // Escape cancels
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ScreenReaderManager.SpeakInterrupt("Cancelled");
                cachedMenu.OnCancelClicked();
                return true;
            }

            return false;
        }

        public override void OnActivated()
        {
            Active = true;
            cachedMenu = UnityEngine.Object.FindObjectOfType<KeypadMenu>();
            ScreenReaderManager.SpeakInterrupt(
                "Enter passcode. Type digits, Backspace to delete, C to clear, Enter to submit, Escape to cancel.");
            base.OnActivated();
        }

        public override void OnDeactivated()
        {
            Active = false;
            cachedMenu = null;
            base.OnDeactivated();
        }

        private void EnterDigit(int digit)
        {
            if (cachedMenu == null) return;

            // Respect the keypad's own 8-digit limit
            string current = CurrentValue.Get(cachedMenu);
            if (current.Length >= 8)
            {
                ScreenReaderManager.SpeakInterrupt("Maximum length reached");
                return;
            }

            AddToValue.Invoke(cachedMenu, digit);
            ScreenReaderManager.SpeakInterrupt(digit.ToString());
        }

        private void Backspace()
        {
            if (cachedMenu == null) return;

            string current = CurrentValue.Get(cachedMenu);
            if (current.Length == 0)
            {
                ScreenReaderManager.SpeakInterrupt("Empty");
                return;
            }

            string trimmed = current.Substring(0, current.Length - 1);
            CurrentValue.Set(cachedMenu, trimmed);
            if (cachedMenu.displayLabel != null)
            {
                cachedMenu.displayLabel.text = trimmed.Length > 0 ? trimmed : "0";
            }

            if (trimmed.Length == 0)
                ScreenReaderManager.SpeakInterrupt("Empty");
            else
                ScreenReaderManager.SpeakInterrupt(trimmed[trimmed.Length - 1].ToString());
        }
    }
}
