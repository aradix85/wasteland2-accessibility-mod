using System;
using HarmonyLib;
using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// Says when a ranger notices something. The game tries that for everything that comes within a
    /// ranger's perception range; a sighted player sees the thing light up.
    /// </summary>
    [HarmonyPatch(typeof(SkillObject_Examine), "ChallengeObject")]
    public class SkillObject_Examine_ChallengeObject_Patch
    {
        /// <summary>A ranger noticed this, and it was said.</summary>
        public static event Action<InteractableNexus> Noticed;

        [HarmonyPrefix]
        public static void Prefix(SkillObject_Examine __instance, out bool __state)
        {
            __state = __instance.perceived;
        }

        [HarmonyPostfix]
        public static void Postfix(SkillObject_Examine __instance, PC pc, bool __state)
        {
            if (__state || !__instance.perceived || __instance.difficulty == SkillLevelCategory.None) return;

            var nexus = __instance.GetComponent<InteractableNexus>();
            if (nexus == null || nexus.isMob) return;

            Vector3 from = pc.transform.position, to = NavigationManager.GetNexusPosition(nexus);
            ScreenReaderManager.Speak(ExplorationTexts.Notices(ObjectNames.OfMob(pc), ObjectNames.Of(nexus),
                TileCoordinateSystem.GetDistanceText(from, to), DirectionHelper.GetDirectionDescription(from, to)));
            if (Noticed != null) Noticed(nexus);
        }
    }
}
