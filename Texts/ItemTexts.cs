namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said of items: the backpack, loot, giving things away and what stripping gave.</summary>
    public static class ItemTexts
    {
        public static string ItemNameQuantity(string itemName, int quantity) => $"{itemName}, quantity {quantity}";
        public const string Weapon = ", weapon";
        public const string Armor = ", armor";
        public const string Consumable = ", consumable";
        public const string Ammo = ", ammo";
        public const string CraftingComponent = ", crafting component";
        public static string Weight(float weight) => $", weight {weight:0.0}";
        public const string NoItemSelected = "No item selected";
        public static string SlotEmpty(string slotName) => $"{slotName} slot, empty";
        public static string SlotNameSlotItemInfo(string slotName, string itemInfo) => $"{slotName} slot, {itemInfo}";
        public static string Quantity(int quantity) => $"Quantity: {quantity}";
        public static string EquippedIn(string equippedSlotName) => $"Equipped in: {equippedSlotName}";
        public const string NewItem = "New item";
        public const string CurrentlyJammed = "Currently jammed";
        public static string ApCost(int apCost) => $"AP cost: {apCost}";

        public static string PointBlankUpToTo(string stat, string stat2) =>
            $"Point blank: up to {stat}, {stat2} to hit";

        public static string OptimalUpTo(string stat) => $"Optimal: up to {stat}";
        public static string MaximumUpToToHit(string stat, string stat2) => $"Maximum: up to {stat}, {stat2} to hit";
        public static string DisplayNameSlotEmpty(string displayName) => $"{displayName} slot: empty";
        public static string Value(string price) => "Value: " + price;
        public static string EachTotal(int tradeValue, string total) => $"${tradeValue} each, {total} total";
        public static string SameNumbersAsEquipped(string name) => $"Same numbers as equipped {name}";
        public static string ComparedToEquipped(string name) => $"Compared to equipped {name}:";
        public const string Equipped = "Equipped";
        public const string TookOff = "Took off";
        public const string Added = "Added";
        public const string Removed = "Removed";

        public static string GridPosition(int inventoryGridX, int inventoryGridY) =>
            $", position {inventoryGridX}, {inventoryGridY}";

        public static string InsufficientWeaponsmithingSkillRequiresLevel(int required, int bestSkill) =>
            $"Insufficient weaponsmithing skill. Requires level {required}, party best is {bestSkill}";

        public const string NoWeaponsInPartySupport = "No weapons in party support this mod type";

        public static string SelectAWeaponToAttach(string modName, int weaponCount) =>
            $"Select a weapon to attach {modName}. {weaponCount} compatible " +
            $"weapon{(weaponCount != 1 ? "s" : "")}. Use arrows to navigate, Enter to attach, Escape to cancel.";

        public const string Read = "Read";
        public const string NotJunk = "Not Junk";
        public const string FlagAsJunk = "Flag as Junk";
        public const string Drop = "Drop";
        public const string GiveTo = "Give to...";
        public static string RefusesToGiveThatItem(string displayName) => $"{displayName} refuses to give that item";
        public static string X(int transferQty) => $" x{transferQty}";

        public static string GaveTo(string itemName, string qtyText, string targetName) =>
            $"Gave {itemName}{qtyText} to {targetName}";

        public const string Encumbrance = "Encumbrance";

        public const string InventoryHelp =
            "Inventory. Up and Down move within a zone, Left and Right switch Equipment and Backpack, or " +
            "switch container when looting. Enter opens the item menu, E quick-equips or unequips. Tab says " +
            "where you are, I opens the item info, R reads the flavor description, F cycles the filter, Shift " +
            "plus D dismisses a companion. When looting: T takes all, G distributes across the party, F1 to F7 " +
            "choose the destination ranger. At a Ranger Locker, Left and Right also reach your own backpack at " +
            "the end of the cycle, where Enter stores the item into the locker. Page Up and Page Down switch " +
            "character-info tabs.";

        public const string RangerLockerLeftOrRight =
            "Ranger Locker. Left or Right switches between the locker and your backpack, Enter moves the item across";

        public const string ItemGone = "Item gone";
        public static string BackpackItems(int count) => $"Backpack, {count} items";
        public const string EquipmentSlots = "Equipment slots";
        public const string OnlyOneContainer = "Only one container";
        public static string Container(string containerName) => "Container: " + containerName;
        public static string SBackpack(string name) => name + "'s backpack";
        public const string YourBackpack = "Your backpack";

        public static string ZoneLabelCountItemItems(string zoneLabel, int count) =>
            zoneLabel + ", " + count + (count == 1 ? " item" : " items");

        public const string SlotIsEmpty = "Slot is empty";
        public const string Item = "Item";
        public const string ThisContainerDoesntAcceptItems = "This container doesn't accept items";

        public static string BelongsToSomeoneElseAnd(string itemName) =>
            itemName + " belongs to someone else and can't be stored";

        public static string Stored(string itemName) => $"Stored {itemName}";
        public static string Took(string itemName) => $"Took {itemName}";
        public const string TakingAllItems = "Taking all items";
        public const string DistributingAllItems = "Distributing all items";
        public const string NoPartyMembersAvailable = "No party members available";
        public static string Selected(string pcName) => $"Selected {pcName}";
        public static string PartyMember(int index) => $"Party member {index + 1}";

        public static string CantSwitchToRightNow(string requestedName, string actualName) =>
            $"Can't switch to {requestedName} right now, still {actualName}";

        public static string SelectedShowingTheirBackpack(string spoken) =>
            $"Selected {spoken}, showing their backpack";

        public static string SelectedSpoken(string spoken) => $"Selected {spoken}";
        public const string NoFilterAvailable = "No filter available";
        public const string Equipment = "Equipment";
        public const string Backpack = "Backpack";
        public static string Filter(string filterName) => $", filter: {filterName}";

        public static string EnterStoresInto(string playerBackpackLabel, string place, string containerName) =>
            $"{playerBackpackLabel}, {place}, " + $"Enter stores into {containerName}";

        public static string GoesTo(string containerName, string place, string pcName) =>
            $"{containerName}, {place}, goes to {pcName}";

        public static string LeftOrRightForTo(string playerBackpackLabel) =>
            ", Left or Right for " + playerBackpackLabel + " to store items";

        public static string Empty(string slotName) => $"{slotName}: empty";
        public const string EmptyItem = "Empty item";
        public const string ThisCharacter = "This character";

        public static string IsOneOfYourOwn(string name) =>
            name + " is one of your own rangers and can't be dismissed. Only companions can leave the party";

        public static string YouCantDismissOnThe(string name) =>
            "You can't dismiss " + name + " on the world map. Travel to a location first";

        public static string DismissingTheirInventoryTransfersTo(string name) =>
            "Dismissing " + name + ". Their inventory transfers to the party";

        public const string DismissFailed = "Dismiss failed";
        public const string ContainerPhrase = "Container";
        public const string NoEquipmentSlotsAvailable = "No equipment slots available";
        public const string ContainerIsEmpty = "Container is empty";
        public const string BackpackIsEmpty = "Backpack is empty";
        public const string Shoulders = "Shoulders";
        public const string PrimaryWeapon = "Primary weapon";
        public const string SecondaryWeapon = "Secondary weapon";
        public const string Trinket1 = "Trinket 1";
        public const string Trinket2 = "Trinket 2";
        public const string Trinket3 = "Trinket 3";
        public const string GasMask = "Gas mask";
        public const string RadiationSuit = "Radiation suit";
        public const string Canteen = "Canteen";
        public const string AllItems = "All items";
        public const string AllExceptJunk = "All except junk";
        public const string Trinkets = "Trinkets";
        public const string Crafting = "Crafting";

        public const string ItemDropoffHelp =
            "Give items. Left and Right switch between Your inventory and Items to give. Up and Down move " +
            "within a list, Tab says which, Enter moves the selected item across. G gives the staged items, I " +
            "opens item info, R reads the description, Escape cancels. If the NPC needs specific items they " +
            "are announced when the screen opens.";

        public const string GiveItems = "Give items.";
        public static string GiveItemsTo(string vendorName) => $"Give items to {vendorName}.";
        public static string YourInventoryItems(int count) => $" Your inventory, {count} items.";
        public const string YourInventory = "Your inventory, ";
        public const string ItemsToGive = "Items to give, ";

        public static string YourInventoryCountItemsItems(string yourInventory, int countItems) =>
            yourInventory + countItems + " items";

        public const string NoItemsStagedToGive = "No items staged to give";
        public const string CannotGiveThisItem = "Cannot give this item";
        public const string CannotSelectThisItem = "Cannot select this item";
        public static string SelectQuantity(string name) => $"{name}, select quantity";
        public static string RemovedFromGive(string name) => $"Removed {name} from give";
        public static string AddedToGive(string name) => $"Added {name} to give";
        public const string NothingToGiveMoveItems = "Nothing to give. Move items into the give list first.";
        public const string ItemsGiven = "Items given";
        public const string GiveTheseItemsPressEnter = "Give these items, press Enter to hand them over";
        public static string StagedToGive(string text) => text + ", staged to give";
        public static string Wants(string list) => "Wants: " + list;

        public const string ItemResultHelp =
            "Result popup. It lists what the character received. Press Enter or Escape to close.";

        public const string FieldStripResult = "Field Strip Result";
        public const string Nothing = "nothing";
        public static string Received(string itemsText) => $"received: {itemsText}";

        public static string PressEnterOrEscapeTo(string title, string body) =>
            $"{title}. {body}. Press Enter or Escape to close.";

        public static string ItemInfoLinesUseUp(string line, int count) =>
            "Item info: " + line + ", " + count + " lines, use up and down to browse, escape to close";

        public const string ClosedItemInfo = "Closed item info";
        public static string IndexOfCount(int index, int count) => index + " of " + count;
    }
}
