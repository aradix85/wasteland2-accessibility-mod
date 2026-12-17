namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said of rangers and followers: making one, the character sheet and levels.</summary>
    public static class CharacterTexts
    {
        public static string NameValueOfMaxValue(string name, int value, int maxValue) =>
            $"{name}, {value} of {maxValue}";

        public const string Attribute = "attribute";
        public static string LevelOf(string name, int value, int skillCap) => $"{name}, level {value} of {skillCap}";
        public static string NameLevelValue(string name, int value) => $"{name}, level {value}";
        public const string Unlearned = "unlearned";
        public const string Skill = "skill";
        public const string Debuffed = "debuffed";
        public const string Buffed = "buffed";
        public static string WordByList(string word, string list) => word + " by " + list;
        public const string Selected = "selected";
        public const string NotSelected = "not selected";
        public const string Quirk = "quirk";
        public const string Perk = "perk";
        public const string UnknownTrait = "Unknown trait";
        public const string Purchased = "purchased";
        public const string Available = "available";
        public const string InsufficientPerkPoints = "insufficient perk points";
        public const string RequirementsNotMet = "requirements not met";
        public static string Button(string text) => $"{text}, button";

        public static string DerivedStatLine(string derivedStatDisplayName, string derivedStatValueText, int index,
            int count) =>
            $"{derivedStatDisplayName}, {derivedStatValueText}, {index + 1} of {count}";

        public static string NameLevelRank(string name, int level, string rank) => $"{name}, level {level}, {rank}";
        public static string HealthOf(int curHP, int maxHP) => $"Health {curHP} of {maxHP}";
        public const string OverEncumbered = ", over encumbered";
        public const string NearCapacity = ", near capacity";
        public static string CapacityOfPounds(int cur, int max, string note) => $"Capacity {cur} of {max} pounds{note}";
        public static string MoneyDollars(int partyCurrency) => $"Money: {partyCurrency} dollars";
        public static string WaterOf(int water, int maxWater) => $"Water: {water} of {maxWater}";

        public static string AttributePointAvailable(int availableAttributePoints) =>
            $"{availableAttributePoints} attribute point{(availableAttributePoints == 1 ? "" : "s")} available";

        public static string SkillPointAvailable(int availableSkillPoints) =>
            $"{availableSkillPoints} skill point{(availableSkillPoints == 1 ? "" : "s")} available";

        public static string PerkPointAvailable(int availableTraitPoints) =>
            $"{availableTraitPoints} perk point{(availableTraitPoints == 1 ? "" : "s")} available";

        public static string Status(string line) => "Status: " + line;
        public static string Damage(string damageRangeTooltipString) => "Damage: " + damageRangeTooltipString;
        public static string Level(int level) => $"Level {level}";

        public static string HealthCurHPOfMaxHPHpPercent(int curHP, int maxHP, string hpPercent) =>
            "Health: " + curHP + " of " + maxHP + " (" + hpPercent + "%)";

        public static string ApOf(int combatActionPointsRemaining, int actionPoints) =>
            "AP: " + combatActionPointsRemaining + " of " + actionPoints;

        public static string Stance(string list) => "Stance: " + list;
        public static string WeaponJammed(string weapon, string jammed) => "Weapon: " + weapon + jammed;

        public static string OfAmmo(string name, int ammoCount, int clipSize) =>
            name + ", " + ammoCount + " of " + clipSize + " ammo";

        public static string LevelMaxLevelExperience(int level, int xp) => $"Level {level}, max level. Experience {xp}";

        public static string LevelExperienceOf(int level, int xpCur, int xpNext) =>
            $"Level {level}. Experience {xpCur} of {xpNext}";

        public const string LevelUpAvailable = ". Level up available";
        public static string AtLevel(int value) => $"At level {value}";
        public static string TextLevelValue(string text, int value) => $"{text}, level {value}";
        public const string NotEnoughPoints = ", not enough points";
        public static string NextLevel(int level, string notEnoughPoints) => $"Next level {level}" + notEnoughPoints;
        public const string Minimum = "Minimum";
        public const string Maximum = "Maximum";
        public const string ActionPointsName = "Action Points";
        public const string Constitution = "Constitution";
        public const string HitPoints = "Hit Points";
        public const string NotEnoughPointsPhrase = "Not enough points";
        public const string CannotSelect = "Cannot select";

        public static string Of4(string difficultyName, int difficultyLevel, string cleanedText) =>
            $"{difficultyName}, {difficultyLevel} of 4. {cleanedText}";

        public static string LevelSkillLevel(string skillLevel) => $", Level {skillLevel}";
        public static string AttributePointsAvailable(string points) => points + " attribute points available";
        public static string ActionPoints(string apText) => $"Action Points {apText}";
        public static string SkillPointsAvailable(string points) => points + " skill points available";

        public static string SkillNameLevelDisplayValue(string skillName, int displayValue) =>
            $"{skillName} level {displayValue}";

        public const string PleaseWait = "please wait";

        public const string CharacterInfoHelp =
            "Character info. Tab announces the panel and position, D reads the character summary, Page Up and " +
            "Page Down switch tabs, F1 to F7 switch ranger, Escape closes. E reads current XP, S opens the " +
            "stats browser. On Attributes and Skills: Up and Down move, plus and minus change the value, Enter " +
            "confirms the points, hold Shift for five points at a time or Control for ten, I describes, P " +
            "points remaining; on Skills, F cycles skill categories. On Traits: Enter or Space toggles if perk " +
            "points are available, I gives the perk description. On Dossier: I reads the quirk description or " +
            "the biography. On Logbook: Enter or Right opens an entry, F next sort category, X toggles " +
            "flagged, I reads the source.";

        public const string UpAndDownToNavigate = ". Up and Down to navigate, I for description, S for stats browser";

        public const string UpAndDownToNavigateF =
            ". Up and Down to navigate, F to switch section, Left and Right for category";

        public const string UpAndDownToNavigateI = ". Up and Down to navigate, I for description, P for perk points";
        public const string UpAndDownToBrowse = ". Up and Down to browse";

        public const string UpAndDownToNavigateEntries =
            ". Up and Down to navigate entries, Enter for details, Left and Right to switch category";

        public const string Attributes = "Attributes";
        public const string Skills = "Skills";
        public const string Perks = "Perks";
        public const string Dossier = "Dossier";
        public const string Logbook = "Logbook";
        public const string CharacterInfo = "Character Info";
        public const string LearnedSkills = "Learned Skills";
        public const string CombatSkills = "Combat Skills";
        public const string KnowledgeSkills = "Knowledge Skills";
        public const string GeneralSkills = "General Skills";
        public const string Name = "Name";
        public const string Age = "Age";
        public const string LevelPhrase = "Level";
        public const string Religion = "Religion";
        public const string Ethnicity = "Ethnicity";
        public const string Kills = "Kills";
        public const string DamageDealt = "Damage Dealt";
        public const string CigarettesSmoked = "Cigarettes Smoked";
        public const string RadiationProtection = "Radiation Protection";
        public const string ConstitutionPerLevel = "Constitution Per Level";
        public static string QuirkTraitName(string traitName) => $"Quirk: {traitName}";
        public static string Biography(string bio) => $"Biography: {bio}";
        public const string BuffedSuffix = ", buffed";
        public const string DebuffedSuffix = ", debuffed";
        public static string SkillPointsPerLevel(string text, string state) => $"Skill Points Per Level: {text}{state}";
        public static string ExperienceMaxLevel(int xp) => $"Experience: {xp}, max level";
        public static string ExperienceOf(int xpCur, int xpNext) => $"Experience: {xpCur} of {xpNext}";
        public const string LevelUpAvailableSuffix = ", level up available";

        public static string LineControlIndexOfCount(string line, int controlIndex, int count) =>
            $"{line}, {controlIndex + 1} of {count}";

        public static string PanelPosition(string panelName, string extra, int controlIndex, int total) =>
            $"{panelName}{extra}, {controlIndex + 1} of {total}";

        public const string NoRangerInThatSlot = "No ranger in that slot";
        public const string NothingToConfirmPlusAnd = "Nothing to confirm. Plus and minus change the value";

        public static string AttributePointRemaining(int points) =>
            $"{points} attribute point{(points == 1 ? "" : "s")} remaining";

        public const string NoPointsInformationAvailable = "No points information available";
        public const string PressFToSwitchTo = "Press F to switch to unlearned skills first";
        public static string SectionNameCountSkills(string sectionName, int count) => $"{sectionName}, {count} skills";

        public static string SkillPointRemaining(int points) =>
            $"{points} skill point{(points == 1 ? "" : "s")} remaining";

        public static string PerkPointRemaining(int points) =>
            $"{points} perk point{(points == 1 ? "" : "s")} remaining";

        public const string NoQuirkDescriptionAvailable = "No quirk description available";
        public const string NoBiographyAvailable = "No biography available";

        public static string DetailOf(int logbookDetailIndex, int count) =>
            $"Detail {logbookDetailIndex + 1} of {count}";

        public const string Complete = "Complete: ";
        public static string Note(string note) => $". Note: {note}";
        public const string NoDetailsAvailable = "No details available";

        public static string DetailUpAndDownTo(string entryName, int count) =>
            $"{entryName}, {count} detail{(count == 1 ? "" : "s")}. Up and Down to navigate, Escape to go back";

        public const string BackToEntries = "Back to entries";
        public const string New = ", new";
        public const string Flagged = ", flagged";
        public const string Resolved = ", resolved";
        public static string Location(string location) => $"Location: {location}";
        public static string From(string originator) => $"From: {originator}";
        public static string Objective(int numDetails) => $"{numDetails} objective{(numDetails == 1 ? "" : "s")}";
        public const string NoAdditionalInformation = "No additional information";

        public static string SortNameCountEntrCountY(string sortName, int count) =>
            $"{sortName}, {count} entr{(count == 1 ? "y" : "ies")}";

        public const string FlaggedPhrase = "Flagged";
        public const string Unflagged = "Unflagged";
        public const string Ongoing = "Ongoing";
        public const string ResolvedPhrase = "Resolved";
        public const string NoInformationAvailable = "No information available";

        public static string ItemsUpAndDownTo(string title, int count) =>
            $"{title}, {count} items. Up and Down to navigate, Left and Right for sections, I for description, " +
            "Escape to close";

        public static string NoInformation(string title) => $"{title}, no information";
        public static string TitleCountItems(string title, int count) => $"{title}, {count} items";
        public const string CharacterInfoPhrase = "Character info";
        public const string CombatStats = "Combat stats";
        public const string DerivedStats = "Derived stats";
        public const string Stats = "Stats";

        public static string TitleCountItemsUpAnd(string title, int count) =>
            $"{title}, {count} items. Up and Down to navigate, Escape to close";

        public const string Details = "Details";
        public const string PerkDetails = "Perk details";
        public const string Info = "Info";
        public static string Closed(string title) => title + " closed";

        public static string LineInfoIndexOfCount(string line, int infoIndex, int count) =>
            $"{line}, {infoIndex + 1} of {count}";

        public const string CharacterHelp =
            "Character creation. Tab announces the panel and position. N is Next or Done, Escape is Back. On " +
            "Attributes and Skills: Up and Down move, plus and minus change the value, hold Shift for five " +
            "points at a time or Control for ten, I describes, P points remaining, Page Up, Page Down or F " +
            "switches between Attributes and Skills, D opens the Derived Stats browser; on Skills, Left and " +
            "Right switch category. On Traits: Enter or Space toggles, I gives a browsable description. On " +
            "Dossier and Flavor: Left and Right cycle a dropdown value or toggle gender, Enter on a text field " +
            "starts editing. On party panels: D announces the character summary, Delete removes a ranger, S " +
            "starts the game, R reads the biography on Add Character.";

        public const string CancelledEditing = "Cancelled editing";
        public static string Confirmed(string value) => $"Confirmed, {value}";
        public static string CharacterScreen(string panelName) => $"Character screen, {panelName}";
        public const string UpAndDownToChoose = ". Up and Down to choose, Enter to select";

        public static string RangersUpAndDownTo(int partyCount) =>
            $". {partyCount} rangers. Up and Down to navigate, Enter to edit, Delete to remove, I for details";

        public const string FToSwitchToSkills =
            ". F to switch to skills, P for points remaining, I for description, D for derived stats";

        public const string FToSwitchToAttributes =
            ". F to switch to attributes, Left and Right for categories, P for points remaining, I for " +
            "description, D for derived stats";

        public const string EnterToToggleIFor = ". Enter to toggle, I for description";
        public const string UseDefaultParty = "Use default party";
        public const string AddCharacter = "Add character";
        public const string Traits = "Traits";
        public const string Customization = "Customization";
        public const string Knowledge = "Knowledge";
        public const string General = "General";
        public const string Previous = "Previous";
        public const string Next = "Next";
        public static string TextField(string label, string value) => $"{label}, {value}, text field";
        public static string LabelValueDropdown(string label, string value) => $"{label}, {value}, dropdown";
        public const string MaleSelectedButton = "Male, selected, button";
        public const string MaleButton = "Male, button";
        public const string FemaleSelectedButton = "Female, selected, button";
        public const string FemaleButton = "Female, button";
        public const string EmptySlotPressEnterTo = "Empty slot, press Enter to add a ranger";
        public static string SkillsSkillAnnouncement(string skillAnnouncement) => "Skills: " + skillAnnouncement;
        public const string EnterToEditDeleteTo = "Enter to edit, Delete to remove";
        public const string PartySlot = "Party slot";
        public const string CharacterEntry = "Character entry";
        public const string BiographyPhrase = "Biography";
        public const string Cigarettes = "Cigarettes";

        public static string PanelNameControlIndexOfCount(string panelName, int controlIndex, int count) =>
            $"{panelName}, {controlIndex + 1} of {count}";

        public const string NotEnoughRangersToStart = "Not enough rangers to start";
        public const string PlusAndMinusChangeThe = "Plus and minus change the value, N goes on to the next step";

        public static string SkillsCategoryLeftAndRight(string category) =>
            $"Skills, {category} category. Left and Right to switch";

        public static string EditingPressEnterToConfirm(string label) =>
            $"Editing {label}. Press Enter to confirm or Escape to cancel.";

        public static string CategorySkills(string category) => $"{category} skills";
        public const string AttributePointsRemaining = "Attribute points remaining";
        public const string SkillPointsRemaining = "Skill points remaining";

        public const string DerivedStatsUpAndDown =
            "Derived stats. Up and Down to navigate, I for description, Escape to close";

        public const string DerivedStatsClosed = "Derived stats closed";

        public const string CNPCInfoHelp =
            "Companion join screen. Up and Down move through the recruit and your current followers. Enter " +
            "accepts the recruit, or dismisses the selected follower after a confirmation. I reads the " +
            "selected character's biography and stats, Tab repeats the current line, C summarises party space, " +
            "Escape declines and closes.";

        public const string NoFollowersLeft = "No followers left";
        public const string NothingToSelect = "Nothing to select";
        public const string Someone = "Someone";
        public const string ThereIsRoomInYour = "There is room in your party";
        public const string YourPartyIsFullDismiss = "Your party is full, dismiss a follower to make room";

        public static string WouldLikeToJoinYour(string prospect, string space, int followers) =>
            prospect + " would like to join your party. " + space + ". " + followers +
            (followers == 1 ? " current follower" : " current followers") +
            ". Up and Down to browse, Enter to accept or dismiss, I for details, Escape to decline";

        public const string WantsToJoin = "wants to join";
        public const string EnterToAccept = "Enter to accept";
        public const string PartyFullDismissSomeoneFirst = "party full, dismiss someone first";
        public const string CurrentFollower = "current follower";
        public const string UnconsciousCantBeDismissed = "unconscious, can't be dismissed";
        public const string EnterToDismiss = "Enter to dismiss";
        public static string RogueChance(int rogueChance) => "rogue chance " + rogueChance + "%";

        public static string PartyHas(int size, int cnpcs, bool hasRoomInParty) =>
            "Party has " + size + (size == 1 ? " member" : " members") + ", " + cnpcs +
            (cnpcs == 1 ? " companion" : " companions") + ". " +
            (hasRoomInParty ? "There is room for one more" : "Party is full");

        public static string YourPartyIsFullDismissA(string name) =>
            "Your party is full. Dismiss a follower first, then accept " + name;

        public static string JoinsYourParty(string name) => name + " joins your party";
        public static string Dismissing(string name) => "Dismissing " + name;
        public static string Declining(string name) => "Declining " + name;
        public const string Closing = "Closing";

        public static string Companion(string name, bool isProspect) =>
            name + (isProspect ? ", prospective companion" : ", current follower");

        public const string AttributesPhrase = "Attributes: ";
        public const string SkillsPhrase = "Skills: ";
        public const string NoFurtherDetailsAvailable = "No further details available";

        public static string UpAndDownToRead(string infoLine, int count) =>
            infoLine + ". Up and Down to read, Escape to go back, " + count + " lines";

        public const string ClosedDetails = "Closed details";
        public const string Top = "Top";
        public const string End = "End";

        public static string InfoLineInfoIndexOfCount(string infoLine, int infoIndex, int count) =>
            infoLine + ", " + (infoIndex + 1) + " of " + count;
    }
}
