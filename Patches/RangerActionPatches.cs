using HarmonyLib;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// What the game's own keys for a ranger's stance, weapon, fire mode and ambush did, or why nothing
    /// happened. A sighted player sees the ranger move and a button change. Said where it happens, so
    /// the mod's menus say the same. Outside a fight the whole group does it and one of them says it.
    /// </summary>
    internal static class RangerAction
    {
        internal static bool IsTheirs(PC pc)
        {
            return pc != null && pc == Actor();
        }

        internal static PC Actor()
        {
            var fight = MonoBehaviourSingleton<CombatManager>.GetInstance();
            if (!fight.inCombat) return Rangers.Selected();
            return fight.isPlayersTurn ? fight.GetCurrentMob() as PC : null;
        }

        internal static bool InCombat => MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat;

        internal static string PointsLeft(PC pc)
        {
            return InCombat ? FightTexts.ApLeft(pc.combatActionPointsRemaining) : string.Empty;
        }
    }

    [HarmonyPatch(typeof(AIAction_ChangeStance), "Activate")]
    public class AIAction_ChangeStance_Activate_Patch
    {
        private static readonly PrivateField<AIAction, Mob> Who = new PrivateField<AIAction, Mob>("mob");

        [HarmonyPrefix]
        public static void Prefix(AIAction_ChangeStance __instance, out bool __state)
        {
            __state = Who.Get(__instance).isCrouching;
        }

        [HarmonyPostfix]
        public static void Postfix(AIAction_ChangeStance __instance, bool __state)
        {
            var pc = Who.Get(__instance) as PC;
            if (!RangerAction.IsTheirs(pc) || pc.isCrouching == __state) return;
            ScreenReaderManager.Speak(FightTexts.Stance(pc.isCrouching, RangerAction.PointsLeft(pc)));
        }
    }

    /// <summary>The stance keys do nothing at all when it cannot be done; this gives the reason.</summary>
    [HarmonyPatch(typeof(InputManager), "OnButtonDown")]
    public class InputManager_OnButtonDown_Stance_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(string buttonName, bool __result)
        {
            if (!__result || (buttonName != "Crouch" && buttonName != "Stand")) return;

            PC pc = RangerAction.Actor();
            if (pc == null) return;

            int cost = pc.stats.GetActionPointsToChangeStance();
            if (pc.inCover)
                ScreenReaderManager.SpeakInterrupt(FightTexts.InCoverNoOtherStance);
            else if (pc.isCrouching == (buttonName == "Crouch"))
                ScreenReaderManager.SpeakInterrupt(pc.isCrouching
                    ? FightTexts.AlreadyCrouching
                    : FightTexts.AlreadyStanding);
            else if (RangerAction.InCombat && pc.combatActionPointsRemaining < cost)
                ScreenReaderManager.SpeakInterrupt(FightTexts.NotEnoughApChangingStance(cost));
        }
    }

    [HarmonyPatch(typeof(PC), "SwapWeapons")]
    public class PC_SwapWeapons_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(PC __instance)
        {
            if (RangerAction.IsTheirs(__instance))
                ScreenReaderManager.Speak(CharacterAnnouncementHelper.DescribeWeapon(__instance));
        }
    }

    /// <summary>Only the key and the button on screen go to the next mode; a menu names the mode it sets.</summary>
    [HarmonyPatch(typeof(PC), "ChangeWeaponFiringMode")]
    public class PC_ChangeWeaponFiringMode_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(PC __instance, int firingModeIndex, bool __result)
        {
            if (firingModeIndex != -1 || !RangerAction.IsTheirs(__instance)) return;

            var ranged = __instance.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
            ScreenReaderManager.SpeakInterrupt(__result
                ? UITextExtractor.CleanText(Language.Localize(ranged.GetFiringModeInfo().DisplayName))
                : FightTexts.NoOtherFireMode);
        }
    }

    [HarmonyPatch(typeof(AIBehaviour_PCCombat), "OnAmbush")]
    public class AIBehaviour_PCCombat_OnAmbush_Patch
    {
        [HarmonyPrefix]
        public static void Prefix(EventInfoBase eventInfo, Mob ___mob, out int __state)
        {
            __state = ___mob == ((EventInfo_CommandAmbush)eventInfo).mob ? ___mob.combatActionPointsRemaining : 0;
        }

        [HarmonyPostfix]
        public static void Postfix(Mob ___mob, int __state)
        {
            if (__state > 0 && ___mob.combatActionPointsRemaining == 0)
                ScreenReaderManager.Speak(FightTexts.WaitsInAmbush(ObjectNames.OfMob(___mob)));
        }
    }

    [HarmonyPatch(typeof(HUD_UpdateCharacterCombatInfo), "OnAmbushClicked")]
    public class HUD_UpdateCharacterCombatInfo_OnAmbushClicked_Patch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            PC pc = RangerAction.Actor();
            if (pc == null || !RangerAction.InCombat) return;

            int cost = pc.pcStats.GetActionPointsToAmbush();
            if (pc.combatActionPointsRemaining < cost)
                ScreenReaderManager.SpeakInterrupt(FightTexts.NotEnoughApAnAmbush(cost));
        }
    }
}
