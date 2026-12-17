namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said in a shop.</summary>
    public static class ShopTexts
    {
        public const string TradeFailed = "Trade failed";

        public const string ShopHelp =
            "Shop. Left and Right cycle four zones: Player Inventory, Escrow, Vendor Inventory, Filters. Up " +
            "and Down move within a zone, Tab says where you are. Enter buys, sells, or moves depending on the " +
            "zone. I opens the item info browser, R reads the description, S announces your scrap, J puts all " +
            "junk up for sale, F cycles the filter. Quantity dialogs announce the total price as you adjust.";

        public static string ShopScrapItems(string vendorName, int scrap, int count) =>
            $"Shop, {vendorName}, {scrap} scrap, {count} items";

        public static string ZoneNameCountItems(string zoneName, int count) => $"{zoneName}, {count} items";

        public static string ItemsInEscrow(string zoneName, int itemCount) =>
            $"{zoneName}, {itemCount} items in escrow";

        public const string YourInventory = "Your inventory";
        public const string Escrow = "Escrow";
        public const string VendorInventory = "Vendor inventory";
        public const string Filters = "Filters";
        public const string VendorHasNoItems = "Vendor has no items";
        public const string EscrowIsEmpty = "Escrow is empty";
        public const string NoFiltersAvailable = "No filters available";
        public const string NothingSelected = "Nothing selected";
        public const string NoItem = "No item";
        public const string CannotTradeThisItem = "Cannot trade this item";
        public static string CannotBuy(string charismaText) => $"Cannot buy, {charismaText}";
        public static string SelectQuantity(string itemName) => $"{itemName}, select quantity";
        public static string AddedToBuy(string itemName) => $"Added {itemName} to buy";
        public static string AddedToSell(string itemName) => $"Added {itemName} to sell";
        public const string NothingToRemove = "Nothing to remove";
        public const string RemovedFromSell = "Removed from sell";
        public const string RemovedFromBuy = "Removed from buy";
        public const string FailedToRemoveItem = "Failed to remove item";
        public const string NothingToTrade = "Nothing to trade";

        public static string NotEnoughScrapNeedHave(int netCost, int partyCurrency) =>
            $"Not enough scrap. Need {netCost}, have {partyCurrency}";

        public static string TradeCompleteScrapRemaining(int scrap) => $"Trade complete, {scrap} scrap remaining";
        public const string NoJunkToSell = "No junk to sell";

        public static string AddedOfJunkToSell(int added) =>
            $"Added {added} {(added == 1 ? "piece" : "pieces")} of junk to sell";

        public static string IsTooFarAway(string pcName) => $"{pcName} is too far away";
        public const string BuyPrice = "Buy price";
        public const string SellPrice = "Sell price";
        public const string TradeValue = "Trade value";

        public static string NeedsAnAverageCharismaOf(object charismaRequired) =>
            $"needs an average charisma of {charismaRequired}";

        public const string FinalizeTradePressEnterTo = "Finalize trade, press Enter to confirm";
        public const string Selling = ", selling";
        public const string Buying = ", buying";
        public static string BarterBonusPercent(int barterPct) => $", barter bonus {barterPct} percent";

        public static string TransactionSummaryBuyingScrapSelling(int buyingCost, int sellingValue) =>
            $"Transaction summary: Buying {buyingCost} scrap, Selling {sellingValue} scrap";

        public static string NetCostScrap(int netCost) => $", Net cost {netCost} scrap";
        public static string NetGainScrap(int netCost) => $", Net gain {-netCost} scrap";
        public const string EvenTrade = ", Even trade";
        public static string YourScrap(int partyCurrency) => $", Your scrap {partyCurrency}";
        public const string WarningNotEnoughScrap = ", WARNING not enough scrap";
        public const string Filter = "Filter";
        public const string Vendor = "Vendor";
    }
}
