using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Texts;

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

        /// <summary>Makes a ranger the one who acts, as the game does on its own key; with Shift or Control next to the others.</summary>
        public static void Select(int index, bool centerWhenSelected)
        {
            if (!MonoBehaviourSingleton<Game>.HasInstance() ||
                !MonoBehaviourSingleton<InputManager>.HasInstance())
                return;

            var party = MonoBehaviourSingleton<Game>.GetInstance().party;
            if (party == null || party.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(NameTexts.NoPartyMembers);
                return;
            }

            if (index >= party.Count)
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.NoPartyMemberAtPosition(index, party.Count));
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

            ScreenReaderManager.SpeakInterrupt(Condition(pc));
        }

        /// <summary>How someone is doing: "Pills, 41 of 56 health, bleeding, level up available".</summary>
        public static string Condition(PC pc)
        {
            var parts = new List<string>
            {
                ObjectNames.OfMob(pc),
                NameTexts.OfHealth(Mathf.RoundToInt(pc.curHP), Mathf.RoundToInt(pc.stats.GetMaxHP()))
            };
            if (pc.healthState != PC.HealthState.Healthy)
                parts.Add(PrefabNames.Describe(pc.healthState.ToString()).ToLowerInvariant());
            foreach (var effect in pc.pcTemplate.statusEffects)
            {
                if (effect != null && !string.IsNullOrEmpty(effect.displayName))
                    parts.Add(UITextExtractor.CleanText(Language.Localize(effect.displayName, false, false,
                        string.Empty)));
            }

            if (pc.CanLevelUp(ignoreHealthState: true)) parts.Add(NameTexts.LevelUpAvailable);
            return string.Join(", ", parts.ToArray());
        }
    }
}
