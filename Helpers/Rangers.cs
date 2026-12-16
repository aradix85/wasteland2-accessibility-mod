using UnityEngine;

namespace Wasteland2AccessibilityMod.Helpers
{
    public static class Rangers
    {
        /// <summary>The ranger who acts: the first one selected, or else the first in the party; null without a party.</summary>
        public static PC Selected()
        {
            if (MonoBehaviourSingleton<InputManager>.HasInstance())
            {
                PC selected = MonoBehaviourSingleton<InputManager>.GetInstance().GetFirstSelectedPlayer();
                if (selected != null) return selected;
            }

            if (!MonoBehaviourSingleton<Game>.HasInstance()) return null;
            var party = MonoBehaviourSingleton<Game>.GetInstance().party;
            return party != null && party.Count > 0 ? party[0] : null;
        }

        /// <summary>The name as the game stores it, with its marks.</summary>
        public static string RawName(PC pc)
        {
            if (pc.template != null && !string.IsNullOrEmpty(pc.template.displayName))
                return pc.template.displayName;
            if (pc.pcTemplate != null && !string.IsNullOrEmpty(pc.pcTemplate.displayName))
                return pc.pcTemplate.displayName;
            return pc.name ?? "Unknown";
        }

        /// <summary>Makes a ranger the one who acts, as the game does on its own key; with Shift or Control next to the others.</summary>
        public static void Select(int index, bool centerWhenSelected)
        {
            if (!MonoBehaviourSingleton<Game>.HasInstance() ||
                !MonoBehaviourSingleton<InputManager>.HasInstance())
                return;

            var party = MonoBehaviourSingleton<Game>.GetInstance().party;
            if (party == null || party.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt("No party members");
                return;
            }

            if (index >= party.Count)
            {
                ScreenReaderManager.SpeakInterrupt($"No party member at position {index + 1}, {party.Count} available");
                return;
            }

            PC pc = party[index];
            if (pc == null) return;

            var inputManager = MonoBehaviourSingleton<InputManager>.GetInstance();

            // Mirror the game's native Select Player handling from InputManager.OnButtonDown
            bool wasSelected = pc.isSelected;
            if (!Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift) &&
                !Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl))
            {
                inputManager.ClearSelection();
            }

            PC previousLeader = MonoBehaviourSingleton<Game>.GetInstance().pcLeader;
            pc.MakeLeader();
            inputManager.AddToSelection(pc);
            if (previousLeader != null)
                previousLeader.ShowSelectedFX(previousLeader.isSelected);

            // If already selected, center camera on them
            if (centerWhenSelected && wasSelected && MonoBehaviourSingleton<HUD_Controller>.HasInstance())
            {
                MonoBehaviourSingleton<HUD_Controller>.GetInstance().PartyMemberCenterCamera(pc, true);
            }

            string name = UITextExtractor.CleanText(
                Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty));
            ScreenReaderManager.SpeakInterrupt($"{name}, {index + 1} of {party.Count}");
        }
    }
}
