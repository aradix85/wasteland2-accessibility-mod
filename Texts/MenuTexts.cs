namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said in menus, questions, the options and the mod's own screens.</summary>
    public static class MenuTexts
    {
        public const string AccessibilityHelp =
            "Baseline keys: Up and Down move between items, Enter activates or confirms, Escape closes or goes " +
            "back, Home and End jump to first and last, backslash repeats the last announcement.";

        public const string PressTheHelpKeyIn =
            "Press the help key in any menu or cursor to hear its controls. No accessibility context is active " +
            "right now.";

        public const string ThatWentWrongInThe = "That went wrong in the accessibility mod. Its log says why.";
        public const string Characters = "Characters";
        public const string APersonFriendlyOrHostile = "A person, friendly or hostile, has come into view.";
        public const string Containers = "Containers";
        public const string ALootableContainerOrLocker = "A lootable container or locker is in range.";
        public const string DroppedItemsOrALoot = "Dropped items or a loot pile on the ground.";
        public const string Objects = "Objects";
        public const string AnInteractiveObjectSuchAs = "An interactive object such as a door, switch, or computer.";
        public const string Exits = "Exits";
        public const string AMapExitOrArea = "A map exit or area transition.";
        public const string SomethingYouCanExamineFor = "Something you can examine for a description or clue.";

        public const string SomethingThatFitsNoOther =
            "Something that fits no other category, such as a dig spot or teleporter.";

        public static string CameraMode(string modeName) => $"Camera mode: {modeName}";
        public const string RotateAndZoom = "Rotate and Zoom";
        public const string Pan = "Pan";
        public const string KeyNotChanged = "Key not changed";

        public static string SecondKey(string text, string text2, string text3) =>
            text + ", " + text2 + ", second key " + text3;

        public const string Tutorial = "Tutorial";
        public const string PressEnterOrAButton = ". Press Enter or A button for next page";
        public const string PressEnterOrAButtonTo = ". Press Enter or A button to close";
        public const string TutorialClosed = "Tutorial closed";
        public const string TutorialsDisabled = "Tutorials disabled";
        public const string TutorialsEnabled = "Tutorials enabled";

        public static string CurrentStepOfNumberOfSteps(int currentStep, int numberOfSteps) =>
            $"{currentStep} of {numberOfSteps}";

        public static string Percent(int percentage) => $"{percentage} percent";
        public const string On = "On";
        public const string Off = "Off";

        public const string DialogHelp =
            "Modal dialog. For Yes or No and OK or Cancel, Left or Up is previous, Right or Down is next, " +
            "Enter activates. Difficulty selection: Left and Right change difficulty, Up and Down switch Play " +
            "and Back. Quantity prompt: Left and Right change by one, Page Down and Page Up by ten, Home for " +
            "the minimum, End for the maximum, Up and Down switch OK and Cancel. Tutorial popups: Enter " +
            "continues. Tab reads the question or the text again.";

        public const string Unknown = "unknown";
        public const string Ok = "OK";
        public const string Cancel = "Cancel";
        public const string Continue = "Continue";
        public const string Attack = "Attack";
        public const string Run = "Run";
        public const string Confirm = "Confirm";

        public static string DifficultySelectionOf4(string diffName, int difficultyIndex) =>
            $"Difficulty Selection. {diffName}, {difficultyIndex + 1} of 4";

        public const string LeftAndRightToChange =
            ". Left and Right to change difficulty, Up and Down for Play or Back";

        public static string CurrentOfMax(int current, int max) => $"{current} of {max}";
        public static string EachTotal(int unitPrice, int totalPrice) => $", ${unitPrice} each, ${totalPrice} total";

        public const string LeftAndRightToAdjust =
            ". Left and Right to adjust, Page Up and Page Down by 10, Home for minimum, End for maximum. Up " +
            "and Down for OK or Cancel";

        public const string EscapeCancels = "Escape cancels";
        public static string Button(string label) => $"Button: {label}";
        public static string Number1OfCount(int count) => $", 1 of {count}";
        public const string TutorialPhrase = "Tutorial. ";

        public static string SelectedButtonIndexOfCount(int selectedButtonIndex, int count) =>
            $", {selectedButtonIndex + 1} of {count}";

        public static string Pressed(string label) => $"{label} pressed";

        public static string ValueOfMaxTotalPrice(int value, int max, int totalPrice) =>
            $"{value} of {max}, ${totalPrice}";

        public static string ValueOfMax(int value, int max) => $"{value} of {max}";
        public const string GameOverHelp = "Game over. Up and Down choose between the options, Enter selects.";
        public const string GameOver = "Game over";
        public static string GameOverDeath(string death) => "Game over. " + death;
        public static string Selected(string label) => label + " selected";

        public static string UpAndDownToChoose(string label, string countPart) =>
            $"{label}{countPart}. Up and Down to choose, Enter to select.";

        public static string IndexOfCount(int index, int count) => $", {index + 1} of {count}";

        public const string GenericMenuHelp =
            "Menu. Up and Down move, Enter activates, Escape closes. Left and Right adjust the focused " +
            "control, with Shift for a ten percent jump and Control for twenty five percent. Tab says which " +
            "menu this is and where you are, Page Up and Page Down switch Options tabs, I explains the focused " +
            "option, Delete removes the selected save. In the save-name field, type a name, Enter saves, " +
            "Escape cancels and restores the prior name.";

        public static string SavingAs(string value) => $"Saving as {value}";
        public const string LoadGame = "Load Game";
        public const string SaveGame = "Save Game";
        public const string DeleteKeyToDeleteA = ". Delete key to delete a save";
        public static string Options(string activeTabName) => "Options, " + activeTabName;
        public const string PageUpAndPageDown = ". Page Up and Page Down to switch tabs";
        public const string SelectAnItemToUse = "Select an Item To Use";
        public const string CharacterDeathPressEscapeOr = "Character death. Press Escape or Enter to close.";

        public static string CharacterDeathEpitaphPressEscape(string epitaph) =>
            $"Character death. {epitaph} Press Escape or Enter to close.";

        public const string Gameplay = "Gameplay";
        public const string Display = "Display";
        public const string Controls = "Controls";
        public const string Audio = "Audio";
        public const string Modding = "Modding";
        public static string OptionsName(string name) => $"Options, {name}";
        public const string NoExplanation = "No explanation";
        public static string PercentWithPercent(int percent) => $"{percent} percent";
        public const string Minimum = ", minimum";
        public const string Maximum = ", maximum";
        public const string Unavailable = "unavailable";
        public static string Success(string countText) => $", {countText} success";
        public const string Skill = ", skill";
        public static string Count(string countText) => $", count {countText}";
        public const string Item = ", item";

        public static string TextText2SecondKeyText3(string text, string text2, string text3) =>
            $"{text}, {text2}, second key {text3}";

        public static string TextField(string text, bool isNullOrEmpty, string value) =>
            $"{text}, {(isNullOrEmpty ? "empty" : value)}, text field";

        public const string Dropdown = "dropdown";
        public const string Checked = "checked";
        public const string Unchecked = "unchecked";
        public const string Checkbox = "checkbox";
        public const string Slider = "slider";
        public const string SliderPhrase = "Slider";
        public const string TextFieldPhrase = "Text Field";
        public const string DropdownPhrase = "Dropdown";
        public const string CheckedPhrase = "Checked";
        public const string UncheckedPhrase = "Unchecked";
        public const string SaveName = "Save name";
        public const string Edit = "edit";
        public const string ButtonInSentence = "button";
        public static string EquippedBy(string ownerName) => $"equipped by {ownerName}";
        public const string Equipped = "equipped";
        public static string InSBackpack(string ownerName) => $"in {ownerName}'s backpack";
        public const string InBackpack = "in backpack";
        public static string Using(string name) => $"Using {name}";

        public static string OrJustEnterFor(string editingOriginalValue) =>
            ", or just Enter for " + editingOriginalValue;

        public static string TypeANameAndPress(string orJustEnter) =>
            "Type a name and press Enter to save" + orJustEnter + ". Escape cancels.";

        public static string UseLeftAndRightTo(string valueText) => $"{valueText}, use left and right to adjust";
        public const string Closed = "Closed";
        public static string HelpLines(int count, string line) => "Help, " + count + " lines. " + line;

        public static string HistoryHelp(int mostLines) =>
            "The last " + mostLines +
            " lines that were said. Up goes back, Down goes forward, Home is the oldest and End the newest, " +
            "Escape closes.";

        public const string HotkeySetterHelp =
            "What to put under this number. Up and Down choose a skill or item, Enter takes it, Escape closes.";

        public static string NothingUnderShiftPutsSomething(int number) =>
            "Nothing under " + number + ", Shift " + number + " puts something there";

        public static string UnderKeyNumberCurrent(int keyNumber, string current) =>
            "Under " + keyNumber + ". " + current;

        public static string ThingUnderKeyNumber(string thing, int keyNumber) => thing + " under " + keyNumber;

        public static string ThingIndexOfCount(string thing, int index, int count) =>
            thing + ", " + index + " of " + count;

        public const string MainMenuHelp =
            "Main menu. Up and Down move between entries, Enter activates the focused entry.";

        public const string MainMenuUseUpAnd = "Main Menu. Use Up and Down arrows to navigate, Enter to select.";

        public static string AccessibilityModForTheFan(string version, string intro) =>
            $"Accessibility mod for the Fan-Made Patch, version {version}. " + intro;

        public static string NameIndexOfCount(string name, int index, int count) =>
            name + ", " + index + " of " + count;

        public const string SettingsMenuHelp =
            "Accessibility settings. Up and Down move between settings, Enter or Left and Right toggle the " +
            "focused setting, Home and End jump to first and last, backslash repeats the current setting, " +
            "Escape or Shift+S closes. The last two items are actions: a sound glossary, which you open with " +
            "Enter and browse with Up and Down to hear each scanner sound and what it means; and clear all " +
            "location labels, which asks you to confirm before deleting them.";

        public const string AccessibilitySettingsUpAndDown =
            "Accessibility settings. Up and Down to move, Enter to toggle, Escape to close.";

        public const string SettingsClosed = "Settings closed";
        public const string SoundGlossaryPressEnterTo = "Sound glossary, press Enter to open";
        public const string ClearAllLocationLabelsNone = "Clear all location labels, none saved";
        public const string ClearAllLocationLabels1 = "Clear all location labels, 1 saved, press Enter";

        public static string ClearAllLocationLabelsSaved(int count) =>
            $"Clear all location labels, {count} saved, press Enter";

        public const string NoLocationLabelsToClear = "No location labels to clear";
        public const string Number1LocationLabel = "1 location label";
        public static string AllLocationLabels(int count) => $"all {count} location labels";

        public static string DeleteInEveryAreaThis(string noun) =>
            $"Delete {noun}, in every area? This cannot be undone. " + "Press Y to delete, or Escape to cancel.";

        public const string Deleted1LocationLabel = "Deleted 1 location label";
        public static string DeletedLocationLabels(int removed) => $"Deleted {removed} location labels";
        public const string CancelledLabelsKept = "Cancelled, labels kept";

        public const string SoundGlossaryUpAndDown =
            "Sound glossary. Up and Down to hear each sound, Enter to replay, Escape to go back.";
    }
}
