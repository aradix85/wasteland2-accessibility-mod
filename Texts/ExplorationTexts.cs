namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said while exploring: the cursor, the scanner, places and directions.</summary>
    public static class ExplorationTexts
    {
        public const string North = "north";
        public const string Northeast = "northeast";
        public const string East = "east";
        public const string Southeast = "southeast";
        public const string South = "south";
        public const string Southwest = "southwest";
        public const string West = "west";
        public const string Northwest = "northwest";
        public const string AtYourLocation = "at your location";
        public static string Oclock(int hour) => (hour == 0 ? 12 : hour) + " o'clock";
        public const string RevealAll = "reveal all";
        public const string UnrevealedNames = "unrevealed names";
        public const string Off = "off";
        public static string MalformedLinesSkipped(int malformed) => $" ({malformed} malformed lines skipped)";
        public const string People = "People";
        public const string Things = "Things";
        public const string ExitsAndPlaces = "Exits and places";
        public const string CoverAndLabels = "Cover and labels";
        public const string NothingInSight = "Nothing in sight";
        public const string NobodyInSight = "Nobody in sight";
        public const string NoExitsOrPlacesKnown = "No exits or places known yet";
        public const string NoCoverInSightAnd = "No cover in sight and no labels here";
        public static string GroupNameCountFound(string groupName, int count) => groupName + ", " + count + " found";
        public const string StillLoadingTryAgain = "Still loading, try again";
        public static string Labelled(string label) => ", labelled " + label;

        public static string ThingAt(string thing, string labelled, string distanceText, string directionDescription) =>
            thing + labelled + ", " + distanceText + ", " + directionDescription;

        public const string LootPile = "Loot pile";
        public const string EmptyLootPile = "Empty loot pile";
        public static string More(int extraStacks) => $", +{extraStacks} more";
        public static string Loot(string body) => "Loot: " + body;
        public const string CameraLocked = "Camera locked";
        public const string CameraUnlocked = "Camera unlocked";
        public static string StepSize(int stepSize) => "Step size " + stepSize;

        public const string ExplorationHelp =
            "Exploration scanner. Page Up and Page Down cycle nearby interactables, Ctrl Page Up and Ctrl Page " +
            "Down choose the group, Enter interacts with the current item, Shift apostrophe announces party " +
            "scrap, Backspace stops party movement. Always on: F1 to F7 select party members, F10 toggles " +
            "camera lock, Space toggles tactical pause, I opens character and inventory, R reloads, period " +
            "answers the radio, G toggles group mode, Escape opens the pause menu.";

        public const string NoObjectSelected = "No object selected";
        public const string NoRangerSelected = "No ranger selected";
        public static string CannotInteractWith(string name) => "Cannot interact with " + name;
        public const string CannotInteractWithThisObject = "Cannot interact with this object";
        public static string UsingOn(string displayName, string name) => $"Using {displayName} on {name}";
        public static string Requires(string itemList) => $"Requires {itemList}";
        public const string Grouped = "grouped";
        public const string Ungrouped = "ungrouped";
        public static string Party(string mode) => $"Party {mode}";
        public static string Stopped(string name) => $"{name} stopped";
        public static string NearThingWhere(string thing, string where) => ", near " + thing + ", " + where;
        public const string TacticalPause = "Tactical pause";
        public const string Resumed = "Resumed";

        public static string DyUpDownMetersMeter(float dy, int meters) =>
            (dy > 0f ? "up " : "down ") + meters + (meters == 1 ? " meter" : " meters");

        public static string MetersMeterMetersDyAbove(int meters, float dy, string referenceLabel) =>
            meters + (meters == 1 ? " meter " : " meters ") + (dy > 0f ? "above " : "below ") + referenceLabel;

        public static string HighGroundPlusToHit(int bonus) => "high ground, plus " + bonus + "% to hit";
        public static string LowGroundMinusToHit(int bonus) => "low ground, minus " + (-bonus) + "% to hit";

        public static string ActualStepsTileTiles(int actualSteps) =>
            actualSteps + (actualSteps == 1 ? " tile" : " tiles");

        public const string MediumStep = "medium step";
        public const string LargeStep = "large step";
        public const string Number1Tile = "1 tile";
        public static string Tiles(int tiles) => $"{tiles} tiles";
        public static string Meters(int meters) => $"{meters} meters";
        public const string Success = "Success";
        public const string Failed = "Failed";

        public static string Notices(string who, string thing, string distanceText, string directionDescription) =>
            who + " notices " + thing + ", " + distanceText + ", " + directionDescription;

        public const string MapCursorHelp =
            "Exploration. Page Up and Page Down go through what is nearby, nearest first, and take the cursor " +
            "along. Ctrl with Page Up or Page Down chooses all, people, things, exits and places, or cover and " +
            "labels. Enter uses what is under the cursor, or lists what can be done with it. The right bracket " +
            "walks there, Backspace stops the party. X examines, Tab lists skills and items to use here. Z " +
            "searches the area on foot until there is something to decide, and any key stops it. M tells where " +
            "you are: the area, the nearest place and the exits. O lists everything around the cursor, Shift O " +
            "and Ctrl O widen and narrow that circle. Arrows move the cursor one step, Ctrl with an arrow " +
            "until something is in the way, Shift with Left or Right changes the step. Backslash says all " +
            "about the tile, with its coordinates. Home goes back to what was found last, End says how far it " +
            "is, Shift Home goes to the party, Shift End says how far they are. N gives the tile a name of " +
            "your own, or changes it. F1 to F7 choose a ranger and say how they are, G switches between the " +
            "whole party and one ranger. 1 to 9 use the skill or item under that number, Shift with a number " +
            "chooses what goes there. Semicolon crouches, apostrophe stands up, Shift X swaps weapons, B " +
            "changes the fire mode, R reloads. I opens the inventory, L the logbook, Shift apostrophe says " +
            "your scrap, period answers the radio. Space pauses, F9 saves, F11 loads the last quick save, F10 " +
            "locks or frees the camera, Escape opens the pause menu.";

        public const string PrecisionShotsAreForA = "Precision shots are for a fight";
        public static string Cancelled(string thing) => thing + " cancelled";
        public const string EdgeOfMap = "edge of map";
        public const string LabelThisLocation = "Label this location";
        public const string EditLocationLabel = "Edit location label";
        public static string LabelledStored(string stored) => "Labelled " + stored;
        public const string LabelRemoved = "Label removed";
        public static string LabelledTileLabel(string tileLabel) => "labelled " + tileLabel;
        public const string NoCoverInfo = "No cover info";
        public const string NoCover = "No cover";
        public const string AtTheParty = "at the party";

        public static string FromParty(int tileDist, string direction) =>
            tileDist + (tileDist == 1 ? " tile " : " tiles ") + direction + " from party";

        public const string NoPartyLeader = "No party leader";

        public static string MovingSubjectTileDistTileTiles(string subject, int tileDist) =>
            "Moving " + subject + ", " + tileDist + (tileDist == 1 ? " tile" : " tiles");

        public const string ReturnedToParty = "Returned to party";
        public const string NothingFoundYetPressPage = "Nothing found yet, press Page Down";

        public static string NameTileDistTileTilesDirection(string name, int tileDist, string direction) =>
            name + ", " + tileDist + (tileDist == 1 ? " tile " : " tiles ") + direction;

        public static string ScanRadiusTiles(int scanRadius) => $"Scan radius {scanRadius} tiles";
        public const string CursorNotReady = "Cursor not ready";

        public static string NothingWithinTilesOfCursor(int scanRadius) =>
            $"Nothing within {scanRadius} tiles of cursor";

        public static string AndMore(int extraGroups) => $", and {extraGroups} more";

        public static string WithinTilesOfCursor(string body, int scanRadius) =>
            $"{body}, within {scanRadius} tiles of cursor";

        public static string Cover(string objectName) => "Cover, " + objectName;
        public static string ActionsForItems(string who, int count) => "Actions for " + who + ", " + count + " items";
        public const string SearchingTakesTheWholeParty = "Searching takes the whole party, press G first";
        public const string Searching = "Searching";
        public const string SearchStopped = "Search stopped";

        public static string APassageThatLeadsElsewhere(string distanceText, string directionDescription) =>
            "a passage that leads elsewhere, " + distanceText + ", " + directionDescription;

        public static string Past(string aPassageThat) => "past " + aPassageThat;
        public static string Found(string found) => ". Found " + found;
        public static string NotSearched(string list) => ". Not searched: " + list;

        public static string SearchedEverythingWithinReach(string found, string notSearched) =>
            "Searched everything within reach" + found + notSearched;

        public static string SearchStoppedCondition(string condition) => "Search stopped. " + condition;
        public static string SearchStoppedHostile(string describe) => "Search stopped. Hostile: " + describe;
        public static string Level(int level) => "level " + level;
        public const string ActiveTargetAPartyMember = " active. Target a party member with Enter";
        public const string ActiveTargetAnObjectWith = " active. Target an object with Enter";

        public static string ReadyTargetAPartyMember(string itemName) =>
            itemName + " ready. Target a party member or object with Enter";

        public static string To(string displayName) => ", to " + displayName;
        public static string SwapWeapons(string swapInfo) => "Swap weapons" + swapInfo;
        public const string WeaponsSwapped = "Weapons swapped";
        public const string InCover = "in cover";
        public const string Standing = "Standing";
        public const string UnjammingWeapon = "Unjamming weapon";
        public static string CurrentAmmoOfClipSize(int currentAmmo, int clipSize) => currentAmmo + " of " + clipSize;
        public const string Reload = "Reload";
        public const string Reloading = "Reloading";

        public static string WeaponNameCurrentAmmoAmmo(string weaponName, int currentAmmo) =>
            weaponName + ", " + currentAmmo + " ammo";

        public static string FreeAim(string modeName) => "Free Aim, " + modeName;

        public static string FreeAimWithMoveTo(string modeName, string weaponName) =>
            "Free aim, " + modeName + " with " + weaponName + ". Move to target and press Enter to attack";

        public const string FireAtTile = "Fire at tile";
        public const string ThrowAtTile = "Throw at tile";

        public static string BlastRadius(string weaponName, string radiusText) =>
            weaponName + ", blast radius " + radiusText;

        public static string AreaAttackWithBlastRadius(string weaponName, string radiusText) =>
            "Area attack with " + weaponName + ", blast radius " + radiusText +
            ". Move to the tile to hit and press Enter, or Escape to cancel";

        public const string FreeAimPhrase = "Free Aim";

        public static string FreeAimWithWeaponNameMove(string weaponName) =>
            "Free aim with " + weaponName + ". Move to target and press Enter to attack";

        public static string ChooseTargetTargets(string current, int count) =>
            "Choose target. " + current + ". " + count + " targets";

        public const string NoWeaponEquipped = "No weapon equipped";
        public const string NoTargetOnThisTile = "No target on this tile";
        public const string WeaponIsJammed = "Weapon is jammed";
        public const string OutOfAmmo = "Out of ammo";

        public const string ThatCoverCantBeDestroyed =
            "That cover can't be destroyed. Shooting it will waste a shot. Press Enter again to shoot anyway, " +
            "or Escape to cancel";

        public static string ShootingAtGroundWith(string weapon) => "Shooting at ground with " + weapon;
        public const string NoTarget = "No target";
        public static string NoLineOfSightTo(string targetName) => "No line of sight to " + targetName;

        public static string IsOutOfRangeDistance(string targetName, string distStr, string rangeStr) =>
            targetName + " is out of range. Distance " + distStr + ", weapon range " + rangeStr;

        public const string MovingToAttack = "Moving to attack ";
        public const string Attacking = "Attacking ";

        public static string AttackLine(string verb, string targetName, string weapon, string modeInfo,
            string chanceInfo) =>
            verb + targetName + " with " + weapon + modeInfo + chanceInfo;

        public const string Target = "target";
        public const string NothingWalkableNearby = "nothing walkable nearby";
        public const string Reachable = "reachable";
        public const string SeparateAreaNoWayThere = "separate area, no way there on foot";
        public const string NoRoute = "no route";
        public static string Behind(string describe) => "behind " + describe;
        public static string Through(string describe) => "through " + describe;
        public const string Object = "object";
        public const string Explosive = ", explosive";
        public const string NothingToInteractWith = "Nothing to interact with";
        public static string PartyMember(string name) => name + " (party member)";

        public static string CountCount2ThingsOnTile(int count, int count2, string current) =>
            count + (count2 > 0 ? " things on tile. " : " objects. ") + current;

        public static string NameCurrentCountOptions(string name, string current, int count) =>
            name + ". " + current + ". " + count + " options";

        public const string Interact = "Interact";
        public static string Use(string displayName) => "Use " + displayName;
        public static string InteractingWith(string name) => "Interacting with " + name;
        public static string UsingThingOnName(string thing, string name) => "Using " + thing + " on " + name;
        public static string Examining(string who) => "Examining " + who;
        public const string NothingToExamine = "Nothing to examine";
        public static string ExaminingThing(string thing) => "Examining " + thing;
        public static string UseOn(string item) => "Use " + item + " on";
        public const string NoTargetHere = "No target here";
        public const string CannotUseItemHere = "Cannot use item here";
        public static string On(string skill) => skill + " on";

        public static string PartyMembers(string question, string current, int count) =>
            question + ". " + current + ". " + count + " party members";

        public static string UsingWhatOnTarget(string what, string target) => "Using " + what + " on " + target;
        public static string Unavailable(string label) => label + ", unavailable";
        public const string UnavailableSuffix = ", unavailable";
        public const string Clear = "clear";
        public static string CoordsFloorY(string coords, int y) => coords + ", floor " + y;
        public static string CoverList(string list) => "Cover: " + list;
        public static string NoInfoAvailable(string name) => name + ", no info available";

        public static string InfoItems(string name, int count, string currentLine) =>
            name + " info, " + count + " items. " + currentLine;

        public const string InfoClosed = "Info closed";
    }
}
