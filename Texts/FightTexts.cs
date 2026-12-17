namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said in a fight and while aiming.</summary>
    public static class FightTexts
    {
        public const string YourOwnSide = "your own side";
        public static string BlastRadius(string rangeText) => "blast radius " + rangeText;

        public static string CountEnemyEnemiesList(int count, string list) =>
            count + (count == 1 ? " enemy: " : " enemies: ") + list;

        public static string FriendlyFireOn(string friendlyFire) => "friendly fire on " + friendlyFire;
        public static string CountObjectObjects(int count) => count + (count == 1 ? " object" : " objects");
        public const string NothingInRange = "nothing in range";
        public const string NoAreaWeaponEquipped = "No area weapon equipped";
        public static string NotEnoughApNeeds(int cost) => "Not enough AP, needs " + cost;
        public const string NotThisCharactersTurn = "Not this character's turn";

        public static string OutOfRangeDistanceWeapon(string distanceText, string rangeText) =>
            "Out of range. Distance " + distanceText + ", weapon range " + rangeText;

        public const string SelectThisCharacterBeforeThrowing = "Select this character before throwing";
        public static string HitCrit(int hit, int crit) => hit + "% hit" + (crit > 0 ? ", " + crit + "% crit" : "");
        public static string MinDamageToMaxDamage(int minDamage, int maxDamage) => minDamage + " to " + maxDamage;
        public static string Damage(string to) => to + " damage";

        public static string MovesFromTo(string name, string coords, string coords2) =>
            name + " moves from " + coords + " to " + coords2;

        public const string Enemy = "Enemy";
        public static string Floor(int y) => ", floor " + y;
        public const string CombatSummary = "Combat summary";
        public static string NameXp(string name, int xp) => name + ", " + xp + " XP";
        public static string TotalXp(int totalXP) => "Total: " + totalXP + " XP";
        public static string ApLeft(int combatActionPointsRemaining) => ", " + combatActionPointsRemaining + " AP left";

        public static string Stance(bool isCrouching, string pointsLeft) =>
            (isCrouching ? "Crouching" : "Standing") + pointsLeft;

        public const string InCoverNoOtherStance = "In cover, no other stance possible";
        public const string AlreadyCrouching = "Already crouching";
        public const string AlreadyStanding = "Already standing";
        public static string NotEnoughApChangingStance(int cost) => "Not enough AP, changing stance costs " + cost;
        public const string NoOtherFireMode = "No other fire mode";
        public static string WaitsInAmbush(string who) => who + " waits in ambush";
        public static string NotEnoughApAnAmbush(int cost) => "Not enough AP, an ambush costs " + cost;

        public const string CombatHelp =
            "Combat. The cursor goes to whoever has the turn. O tells the fight at a glance: whose turn, who " +
            "is left and how far, and who is hurt. Page Up and Page Down go through everyone in it and take " +
            "the cursor along, Ctrl with them chooses all, enemies, allies or cover. Enter on an enemy lists " +
            "the ways to attack, on a ranger how they are. F aims a precision shot at the enemy under the " +
            "cursor. Tab lists the other actions, T the order of turns. Arrows move the cursor one step, Ctrl " +
            "with an arrow until something is in the way, Shift with Left or Right changes the step. The right " +
            "bracket moves the ranger to the cursor, which costs AP. Backslash says all about the tile, with " +
            "its coordinates. Home goes back to the one found last, End says how far that is, Shift Home goes " +
            "to whoever has the turn. Semicolon crouches, apostrophe stands up, X swaps weapons, B changes the " +
            "fire mode, R reloads, V waits in ambush. 1 to 9 use the skill or item under that number, Shift " +
            "with a number chooses what goes there. I opens the inventory on your turn, L the logbook, Shift L " +
            "what was said in this fight. Space ends the turn, Escape opens the pause menu.";

        public const string NoActiveActor = "No active actor";
        public const string NoEnemyUnderTheCursor = "No enemy under the cursor to aim at";

        public static string ApRemainingSuffix(int combatActionPointsRemaining) =>
            ", " + combatActionPointsRemaining + " AP remaining";

        public static string CombatActionsActions(string apRemaining, int count) =>
            "Combat actions" + apRemaining + ", " + count + " actions";

        public static string STurn(string who) => who + "'s turn";
        public static string Dead(string name) => name + " dead";
        public const string EdgeOfCombatArea = "edge of combat area";
        public static string CoverObject(string objectName) => "Cover object, " + objectName;
        public const string CoverObjectPhrase = "Cover object";

        public static string TileDistTileTilesDirection(int tileDist, string direction) =>
            tileDist + (tileDist == 1 ? " tile " : " tiles ") + direction;

        public const string CurrentPosition = "Current position";
        public const string CannotMove = "Cannot move";
        public const string NoPath = "No path";
        public static string ApToMove(int totalCost) => totalCost + " AP to move";
        public const string CanStillAttack = ", can still attack";
        public const string CannotAttackAfter = ", cannot attack after";
        public const string NotEnoughAp = ", not enough AP";
        public static string Ap(int unjamAP) => unjamAP + " AP";

        public static string ReloadIsNullOrEmptyAmmoInfo(bool isNullOrEmpty, string ammoInfo) =>
            "Reload" + (isNullOrEmpty ? "" : ", " + ammoInfo);

        public static string ReloadAPAp(int reloadAP) => reloadAP + " AP";

        public static string SwapWeapons(bool isNullOrEmpty, string weaponInfo) =>
            "Swap weapons" + (isNullOrEmpty ? "" : ", " + weaponInfo);

        public const string Number0Ap = "0 AP";

        public static string StanceAPApIsInCoverInCover(int stanceAP, bool isInCover) =>
            stanceAP + " AP" + (isInCover ? ", in cover" : "");

        public const string Ambush = "Ambush";
        public static string AmbushAPAp(int ambushAP) => ambushAP + " AP";
        public const string FreeAim = "Free aim";
        public static string AttackAPAp(int attackAP) => attackAP + " AP";
        public static string AtTile(string verb) => verb + " at tile";

        public static string ApBlastRadius(int attackAP, string rangeText) =>
            attackAP + " AP, blast radius " + rangeText;

        public static string ItemAPAp(int itemAP) => itemAP + " AP";
        public const string EndTurn = "End turn";

        public static string ApRemaining(int combatActionPointsRemaining) =>
            combatActionPointsRemaining + " AP remaining";

        public static string CurrentOfClipSize(int current, int clipSize) => current + " of " + clipSize;
        public const string NoSecondaryWeapon = "no secondary weapon";
        public static string To(string name) => "to " + name;
        public const string Fire = "Fire";
        public const string FireInSentence = "fire";
        public const string Throw = "Throw";
        public const string ThrowInSentence = "throw";

        public static string OutOfRangeBlastRadius(string verb, string rangeText) =>
            "out of " + (verb == "fire" ? "firing" : "throwing") + " range, blast radius " + rangeText;

        public static string AimingAtEnterToArrows(string who, string opening, string verb) =>
            "Aiming at " + who + ", " + opening + ". Enter to " + verb +
            ", arrows to move the aim point, Escape to cancel";

        public static string AreaAttackBlastRadiusMove(string rangeText) =>
            "Area attack, blast radius " + rangeText +
            ". Move cursor to the tile to hit and press Enter, or Escape to cancel";

        public const string FreeAimMoveCursorTo =
            "Free aim. Move cursor to a target and press Enter to shoot, or Escape to cancel";

        public const string NotEnoughApPhrase = "Not enough AP";
        public static string IsOutOfRange(string tName) => tName + " is out of range";
        public static string NoLineOfSightTo(string tName) => "No line of sight to " + tName;

        public static string ThatCoverCantBeDestroyed(int attackAP) =>
            "That cover can't be destroyed. Shooting it will waste " + attackAP +
            " AP. Press Enter again to shoot anyway, or Escape to cancel";

        public static string ShootingAt(string targetName) => "Shooting at " + targetName;
        public const string ShootingAtGround = "Shooting at ground";
        public const string Object = "Object";
        public const string Enemies = "Enemies";
        public const string Allies = "Allies";

        public static string CategoryNameCountFound(string categoryName, int count) =>
            categoryName + ", " + count + " found";

        public static string NoFound(string categoryName) => "No " + categoryName + " found";
        public const string NoCoverSelected = "No cover selected";
        public const string NoCombatantSelected = "No combatant selected";
        public const string SelectedCombatantNoLongerValid = "Selected combatant no longer valid";

        public static string CoverAt(string tallCover, string tilesAndDirection, string place) =>
            tallCover + ", " + tilesAndDirection + ", " + place;

        public const string PointBlankRange = "Point blank range";
        public const string OptimalRange = "Optimal range";
        public const string LongRange = "Long range";
        public const string OutOfRange = "Out of range";
        public const string Hostile = "hostile";
        public const string Friendly = "friendly";
        public static string Hp(string curHP) => curHP + "% HP";
        public const string Unconscious = "unconscious";
        public static string CoverPrefixTallCover(string coverPrefix, string tallCover) => coverPrefix + tallCover;

        public static string TilesTileTilesDirectionDescription(int tiles, string directionDescription) =>
            tiles + (tiles == 1 ? " tile " : " tiles ") + directionDescription;

        public const string CombatLogIsEmpty = "Combat log is empty";

        public static string CombatLogEntries(int count, string currentLine) =>
            "Combat log, " + count + " entries. " + currentLine;

        public const string LogClosed = "Log closed";

        public static string LogLine(string log, int count, int count2) =>
            log + ", " + count + " of " + count2;

        public const string NotYourTurn = "Not your turn";
        public const string NoActiveCharacter = "No active character";
        public const string CharacterIsBusy = "Character is busy";
        public const string CannotDetermineCharacterPosition = "Cannot determine character position";
        public const string NoValidTileAtCursor = "No valid tile at cursor";
        public const string AlreadyHere = "Already here";
        public const string TileIsOccupied = "Tile is occupied";
        public const string NoPathAvailableNotEnough = "No path available, not enough AP or blocked";
        public const string CannotMoveThere = "Cannot move there";

        public static string MovingApRemaining(int pathCost, int apAfter) =>
            "Moving, " + pathCost + " AP, " + apAfter + " remaining";

        public const string NobodysTurn = "Nobody's turn";

        public static string STurnAp(string who, int combatActionPointsRemaining, int count) =>
            who + "'s turn, " + combatActionPointsRemaining + " AP. " + (count == 1 ? "1 enemy" : count + " enemies");

        public static string FriendlyList(string list) => ". Friendly: " + list;
        public static string Hurt(string list) => ". Hurt: " + list;
        public const string NoRangerHurt = ". No ranger hurt";
        public static string TextHurt(string text, string hurt) => text + hurt;
        public const string NoInitiativeDataAvailable = "No initiative data available";

        public static string InitiativeOrderCombatants(int count, string currentLine) =>
            "Initiative order, " + count + " combatants. " + currentLine;

        public const string InitiativeClosed = "Initiative closed";
        public static string BombExplosive(string place) => place + "Bomb, explosive";

        public static string PlaceWhoActingCurrentTurn(string place, string who, bool acting) =>
            place + who + (acting ? ", current turn" : "");

        public static string OfHp(string curHP, string maxHP, string curHP2) =>
            curHP + " of " + maxHP + " HP, " + curHP2 + "%";

        public const string In = "in ";

        public static string SelectATargetForMove(string itemName) =>
            "Select a target for " + itemName + ". Move to a character and press Enter, or Escape to cancel";

        public const string NoCharacterOnThisTile =
            "No character on this tile. Move to a character and press Enter, or Escape to cancel";

        public static string UsingOn(string itemName, string who) => "Using " + itemName + " on " + who;
        public const string PrecisionStrike = "Precision strike";

        public static string VerbWeaponNameAtWho(string verb, string weaponName, string who) =>
            verb + " " + weaponName + " at " + who;

        public static string ApCostApBlastRadiusRangeText(int apCost, string rangeText) =>
            apCost + " AP, blast radius " + rangeText;

        public static string ApCostApAttackInfo(int apCost, string attackInfo) => apCost + " AP, " + attackInfo;
        public static string AttackWith(string weaponName, string info) => "Attack with " + weaponName + ", " + info;
        public static string ApAmmo(int apCost, int ammoCost) => apCost + " AP, " + ammoCost + " ammo";

        public static string ModeWithWeapon(string friendlyMode, string weaponName, string info) =>
            friendlyMode + " with " + weaponName + ", " + info;

        public const string StunsOrConfuses = "stuns or confuses";
        public const string ReducesArmor = "reduces armor";
        public const string Arms = "Arms";
        public const string ReducesChanceToHit = "reduces chance to hit";
        public const string ReducesSpeed = "reduces speed";
        public static string XDamage(string damageMultiplier) => ", " + damageMultiplier + "x damage";
        public static string TotalAPAp(int totalAP) => totalAP + " AP";
        public const string WeaponIncompatible = ", weapon incompatible";
        public const string ZoneBlocked = ", zone blocked";
        public const string Fists = "fists";
        public const string NotYourAction = "not your action";
        public const string WeaponJammed = "weapon jammed";
        public const string OutOfAmmo = "out of ammo";
        public const string TargetMenuClosed = "Target menu closed";
        public static string NoActionsAvailableAgainst(string name) => "No actions available against " + name;

        public static string ActionsTabActionsLeftOr(string name, int count) =>
            name + ", Actions tab, " + count + " actions, left or right for Info";

        public static string ActionsItems(int count) => "Actions, " + count + " items";
        public static string InfoItems(int count, string first) => "Info, " + count + " items. " + first;

        public static string InfoIndexOfCount(string info, int index, int count) =>
            info + ", " + index + " of " + count;

        public static string Penetration(int armorPenetration) => armorPenetration + " penetration";

        public static string XWhenArmorIsPierced(string piercedArmorMultiplier) =>
            "x" + piercedArmorMultiplier + "% when armor is pierced";

        public static string ArmorReduction(int armorReduction) => armorReduction + " armor reduction";
        public const string Human = "human";
        public const string Animal = "animal";
        public const string Synth = "synth";
        public const string PartyFollower = ", party follower";

        public static string HealthOf(string curHP, string maxHP, string pct) =>
            "Health: " + curHP + " of " + maxHP + ", " + pct + "%";

        public static string Armor(int armor) => "Armor: " + armor;
        public static string Evasion(int evasion) => "Evasion: " + evasion + "%";
        public const string ConductiveTakesExtraElectricalDamage = "Conductive: takes extra electrical damage";

        public static string WeaponToDamageRange(string weapName, int minDamage, int maxDamage, string rangeCategory) =>
            "Weapon: " + weapName + ", " + minDamage + " to " + maxDamage + " damage, " + rangeCategory + " range";

        public static string ActionPoints(int ap) => "Action points: " + ap;

        public static string ApRemainingThisTurn(int combatActionPointsRemaining) =>
            "AP remaining this turn: " + combatActionPointsRemaining;

        public static string CombatInitiative(int initiative) => "Combat initiative: " + initiative;
        public const string Tall = "tall";
        public const string Short = "short";
        public static string InCover(string coverType) => "In " + coverType + " cover";
        public static string Distance(string distStr) => "Distance: " + distStr;
        public static string Effect(string line) => "Effect: " + line;
    }
}
