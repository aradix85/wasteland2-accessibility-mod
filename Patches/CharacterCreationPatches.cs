using HarmonyLib;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// Starts the inventory load-grace window the moment the player confirms difficulty and
    /// commits to a new game. CharacterScreen.OnConfirmDifficulty immediately calls
    /// GiveDefaultEquipment for every party member (the "starting item spam") — and that runs
    /// before EventInfo_NewGameInit and before any map/FOW load, so otherwise the AddItem
    /// suppression window hasn't started yet. The later GotoGameplayMap → FOWSystem.LoadMap
    /// refreshes the window to also cover items added while the first level loads.
    /// </summary>
    [HarmonyPatch(typeof(CharacterScreen), "OnConfirmDifficulty")]
    public class CharacterScreen_OnConfirmDifficulty_Patch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            GameLoadState.NotifyMapLoaded();
        }
    }

    // CHA_UsePremadePartyPanel_OnEnable_Patch removed - CharacterState handles panel announcements

    /// <summary>
    /// Harmony patch to announce difficulty selection descriptions
    /// Patches: public void SelectDifficulty(GameDifficulty difficultyLevel)
    /// </summary>
    [HarmonyPatch(typeof(DifficultySelectionMenu), "SelectDifficulty")]
    public class DifficultySelectionMenu_SelectDifficulty_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(DifficultySelectionMenu __instance, GameDifficulty difficultyLevel)
        {
            if (__instance == null || __instance.descriptionLabel == null) return;

            // Get the description text that was just set
            string description = __instance.descriptionLabel.text;

            if (!string.IsNullOrEmpty(description))
            {
                string cleanedText = UITextExtractor.CleanText(description);
                if (!string.IsNullOrEmpty(cleanedText))
                {
                    // Announce the difficulty name and description
                    string difficultyName = difficultyLevel switch
                    {
                        GameDifficulty.Easy => CommonTexts.Rookie,
                        GameDifficulty.Normal => CommonTexts.Seasoned,
                        GameDifficulty.Hard => CommonTexts.Ranger,
                        GameDifficulty.VeryHard => CommonTexts.Legend,
                        _ => CommonTexts.Unknown
                    };

                    string announcement = CharacterTexts.Of4(difficultyName, (int)difficultyLevel + 1, cleanedText);
                    ScreenReaderManager.SpeakInterrupt(announcement);
                }
            }
        }
    }

    /// <summary>
    /// Harmony patch to announce skill levels when skills are selected in character creation
    /// Patches: public void OnSelect(bool isSelected)
    /// </summary>
    [HarmonyPatch(typeof(CHA_SkillEditor), "OnSelect")]
    public class CHA_SkillEditor_OnSelect_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(CHA_SkillEditor __instance, bool isSelected)
        {
            if (!isSelected || __instance == null) return;

            // CharacterState / CharacterInfoState announce a richer version when they drive
            // navigation. Suppress this legacy fallback to avoid the double announcement.
            if (InputRouter.IsAnyStateActive()) return;

            // Get skill name and level
            string skillName = "";
            string skillLevel = "";

            if (__instance.nameLabel != null)
            {
                skillName = UITextExtractor.CleanText(__instance.nameLabel.text);
            }

            if (__instance.valueLabel != null)
            {
                skillLevel = __instance.valueLabel.text;
            }

            if (!string.IsNullOrEmpty(skillName))
            {
                string announcement = skillName;
                if (!string.IsNullOrEmpty(skillLevel))
                {
                    announcement += CharacterTexts.LevelSkillLevel(skillLevel);
                }

                ScreenReaderManager.Speak(announcement);
            }
        }
    }

    /// <summary>
    /// Harmony patch to announce attribute values when attributes are selected
    /// Patches: private void OnSelect(bool isSelected)
    /// </summary>
    [HarmonyPatch(typeof(CHA_AttributeEditor), "OnSelect")]
    public class CHA_AttributeEditor_OnSelect_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(CHA_AttributeEditor __instance, bool isSelected)
        {
            if (!isSelected || __instance == null) return;

            // CharacterState / CharacterInfoState announce a richer version (with buff state,
            // cap, and "attribute" suffix) when they drive navigation. Suppress this legacy
            // fallback to avoid the double announcement.
            if (InputRouter.IsAnyStateActive()) return;

            // Get attribute name, value, and description (rating)
            string attributeName = "";
            string attributeValue = "";
            string attributeRating = "";

            if (__instance.nameLabel != null)
            {
                attributeName = UITextExtractor.CleanText(__instance.nameLabel.text);
            }

            if (__instance.valueLabel != null)
            {
                attributeValue = __instance.valueLabel.text;
            }

            if (__instance.descriptionLabel != null)
            {
                attributeRating = UITextExtractor.CleanText(__instance.descriptionLabel.text);
            }

            if (!string.IsNullOrEmpty(attributeName))
            {
                string announcement = attributeName;

                if (!string.IsNullOrEmpty(attributeValue))
                {
                    announcement += $", {attributeValue}";
                }

                if (!string.IsNullOrEmpty(attributeRating))
                {
                    announcement += $", {attributeRating}";
                }

                ScreenReaderManager.Speak(announcement);
            }
        }
    }
}
