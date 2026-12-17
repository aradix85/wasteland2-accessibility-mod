namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said in more than one kind of screen.</summary>
    public static class CommonTexts
    {
        public const string All = "All";
        public const string TallCover = "Tall cover";
        public const string ShortCover = "Short cover";
        public const string Unknown = "Unknown";
        public const string Water = "Water";
        public const string PressEnterToContinue = "Press Enter to continue";
        public const string PartyStopped = "Party stopped";
        public static string Scrap(int scrap) => $"{scrap} scrap";
        public const string Ranger = "Ranger";
        public const string Loot = "Loot";
        public const string Examine = "Examine";
        public const string Miscellaneous = "Miscellaneous";
        public const string Locked = "locked";
        public const string NoCharacterSelected = "No character selected";
        public const string Crouching = "crouching";
        public const string TallCoverInSentence = "tall cover";
        public const string ShortCoverInSentence = "short cover";
        public const string Hidden = "hidden";
        public const string Jammed = ", jammed";
        public const string LockedPhrase = "Locked";
        public const string Cover = "Cover";
        public const string Wall = "Wall";
        public const string Unrevealed = "Unrevealed";

        public static string NoPartyMemberAtPosition(int index, int count) =>
            $"No party member at position {index + 1}, {count} available";

        public const string Terrain = "Terrain";
        public const string Rookie = "Rookie";
        public const string Seasoned = "Seasoned";
        public const string Legend = "Legend";
        public const string Combat = "Combat";
        public const string EmptySlot = "Empty slot";
        public const string Inventory = "Inventory";
        public const string NoDescriptionAvailable = "No description available";
        public const string Confirmed = "Confirmed";
        public const string Party = "Party";
        public const string Empty = "empty";
        public static string IndexOfCount(int index, int count) => (index + 1) + " of " + count;
        public const string DismissUnavailable = "Dismiss unavailable";
        public const string YouCantDismissAParty = "You can't dismiss a party member during combat";

        public static string YouCantDismissWhileThey(string name) =>
            "You can't dismiss " + name + " while they are unconscious";

        public const string ActionsClosed = "Actions closed";
        public const string NoActionsAvailable = "No actions available";
        public const string Blocked = "Blocked";
        public static string WallObjectName(string objectName) => "Wall, " + objectName;
        public const string Impassable = "Impassable";
        public const string OutOfThrowingRange = "out of throwing range";
        public const string IndestructibleCover = "indestructible cover";
        public const string Door = "Door";
        public const string Ladder = "Ladder";
        public const string InSight = "in sight";
        public const string OutOfSight = "out of sight";
        public const string Cancelled = "Cancelled";
        public static string Filter(string filterName) => $"Filter: {filterName}";
        public const string Head = "Head";
        public const string Torso = "Torso";
        public const string Legs = "Legs";
        public const string Armor = "Armor";
        public const string Weapons = "Weapons";
        public const string Ammo = "Ammo";
        public const string Favorites = "Favorites";
        public const string Junk = "Junk";
        public const string Consumables = "Consumables";
        public const string YourInventoryIsEmpty = "Your inventory is empty";
        public const string CannotActOnThis = "Cannot act on this";
        public static string NoPartyMember(int index) => $"No party member {index + 1}";
        public static string Selected(string name) => $"Selected {name}";
        public const string Item = "item";
        public const string EmptyPhrase = "Empty";
        public const string ItemUseCancelled = "Item use cancelled";
        public const string PartyInSentence = "party";
        public const string UnjamWeapon = "Unjam weapon";
        public const string StandUp = "Stand up";
        public const string Crouch = "Crouch";
        public static string Use(string itemName) => "Use " + itemName;
        public static string Remaining(int count) => ", " + count + " remaining";
        public const string FreeAimCancelled = "Free aim cancelled";

        public static string WarningBlastWouldHitPress(string friendlyFire) =>
            "Warning, blast would hit " + friendlyFire + ". Press Enter again to throw anyway, or Escape to cancel";

        public const string AttackFailed = "Attack failed";
        public const string AreaWeapon = "area weapon";

        public static string ThrowingWeaponDescribe(string weapon, string describe) =>
            "Throwing " + weapon + ", " + describe;

        public const string NotEnoughAmmo = ", not enough ammo";
        public const string CrouchingPhrase = "Crouching";

        public static string LineIndexOfCount(string line, int index, int count) =>
            line + ", " + index + " of " + count;
    }
}
