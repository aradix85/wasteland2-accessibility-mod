using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Patches;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// Full keyboard navigation and screen reader support for the vendor/shop screen.
    /// Handles buying and selling with NPCs via the VendorScreen.
    /// Four navigation zones: PlayerInventory, Escrow, VendorInventory, Filters.
    /// </summary>
    public class ShopState : ItemListState
    {
        public override string Name => "Shop";
        public override int Priority => 49;

        public override string GetHelpText()
        {
            return "Shop. Left and Right cycle four zones: Player Inventory, Escrow, Vendor Inventory, Filters. " +
                   "Up and Down move within a zone, Tab says where you are. Enter buys, sells, or moves depending on the zone. " +
                   "I opens the item info browser, R reads the description, S announces your scrap, " +
                   "J sells all junk, F cycles the filter. Quantity dialogs announce the total price as you adjust.";
        }

        /// <summary>
        /// When true, managed navigation is active and patch-based announcements should be suppressed.
        /// </summary>
        public static bool IsManagedNavigation { get; private set; }

        // Navigation zones
        private enum ShopZone
        {
            PlayerInventory,
            Escrow,
            VendorInventory,
            Filters
        }

        // Zone order for Left/Right cycling
        private static readonly ShopZone[] ZoneOrder = new ShopZone[]
        {
            ShopZone.PlayerInventory,
            ShopZone.Escrow,
            ShopZone.VendorInventory,
            ShopZone.Filters
        };

        // Current state
        private ShopZone currentZone;

        // Suspended state for overlays (quantity dialogs, modals)
        private ShopZone suspendedZone;
        private int suspendedIndex = -1;
        private bool hasSuspendedState = false;

        // Sentinel values for escrow list
        private const string EscrowSummaryMarker = "__ESCROW_SUMMARY__";
        private const string EscrowFinalizeMarker = "__ESCROW_FINALIZE__";

        /// <summary>
        /// Wrapper for items in the escrow list, read directly from the Escrow data model.
        /// </summary>
        private class EscrowEntry
        {
            public ItemInstance Item;
            public bool IsSelling; // true = player item being sold, false = vendor item being bought
            public Escrow ParentEscrow;
        }

        /// <summary>
        /// Wrapper for player/vendor inventory items, read directly from the Inventory data model.
        /// Reading from the data model avoids stale positionCache and grid timing issues that
        /// caused the displayed list to lag behind reality after a sell/buy.
        /// </summary>
        private class ShopItemEntry
        {
            public ItemInstance Item;
            public Inventory OwnerInventory;
            public PC OwnerPC; // null for vendor items
            public bool IsVendor;
        }

        // Cached VendorScreen reference
        private VendorScreen cachedVendorScreen = null;

        private static readonly PrivateMethod<VendorScreen> TryGetDestInventory =
            new PrivateMethod<VendorScreen>("TryGetDestInventory", typeof(Inventory),
                typeof(Inventory).MakeByRefType(), typeof(VND_InventoryContainer).MakeByRefType());
        private static readonly PrivateMethod<InventoryContainer> SetFilter =
            new PrivateMethod<InventoryContainer>("SetFilter", typeof(InventoryFilter));

        public override bool IsActive
        {
            get
            {
                if (!MonoBehaviourSingleton<GUIManager>.HasInstance()) return false;

                var guiManager = MonoBehaviourSingleton<GUIManager>.GetInstance();
                if (!guiManager.IsAnyMenuActive()) return false;

                // Yield to GenericMenuState when an overlay screen is open
                if (guiManager.IsItemInfoScreenOpen()) return false;

                return guiManager.IsVendorScreenOpen();
            }
        }

        public override bool HandleInput()
        {
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressUINavigation = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            if (HandleItemInfo()) return true;
            if (InventoryChanged() || isDirty) Rebuild();
            if (HandleListKeys()) return true;

            // Left/Right - switch zones
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                ScreenReaderManager.SpeakInterrupt(GetZoneName(currentZone) + ", " + Place);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow))
            {
                SwitchZone(-1);
                return true;
            }
            if (Input.GetKeyDown(KeyCode.RightArrow))
            {
                SwitchZone(1);
                return true;
            }

            // Enter - context-dependent action
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                PerformAction();
                return true;
            }

            // S - read scrap balance
            if (Input.GetKeyDown(KeyCode.S))
            {
                AnnounceScrapBalance();
                return true;
            }

            // J - sell all junk
            if (Input.GetKeyDown(KeyCode.J))
            {
                SellAllJunk();
                return true;
            }

            // F - cycle filter (when in Filters zone or any item zone)
            if (Input.GetKeyDown(KeyCode.F))
            {
                CycleFilter();
                return true;
            }

            // Escape - close shop
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseShop();
                return true;
            }

            return false;
        }

        public override void OnActivated()
        {
            IsManagedNavigation = true;

            itemInfo.Reset();
            cachedVendorScreen = null;

            // Restore suspended state if returning from an overlay
            if (hasSuspendedState)
            {
                hasSuspendedState = false;
                currentZone = suspendedZone;
                browser.Index = suspendedIndex;
                Rebuild();
                AnnounceCurrent(interrupt: true);
                ModLog.Debug($"[ShopState] Restored from suspend, zone={currentZone}, index={browser.Index}");
                return;
            }

            // Start in vendor inventory (buy mode) by default
            var vendorScreen = GetVendorScreen();
            if (vendorScreen != null)
            {
                // Ensure we're in buy mode so vendor items are visible
                if (vendorScreen.isSelling)
                {
                    vendorScreen.SetSellMode(false);
                }

                string vendorName = GetVendorName(vendorScreen);
                int scrap = MonoBehaviourSingleton<Game>.GetInstance().partyCurrency;

                currentZone = ShopZone.VendorInventory;
                Rebuild();

                string announcement = $"Shop, {vendorName}, {scrap} scrap, {entries.Count} items";
                ScreenReaderManager.SpeakInterrupt(announcement);
            }
            else
            {
                currentZone = ShopZone.VendorInventory;
                entries.Clear();
                ScreenReaderManager.SpeakInterrupt("Shop");
            }

            ModLog.Debug($"[ShopState] Activated, zone={currentZone}, items={entries.Count}");
        }

        public override void OnDeactivated()
        {
            suspendedZone = currentZone;
            suspendedIndex = browser.Index;
            hasSuspendedState = true;

            IsManagedNavigation = false;
            entries.Clear();
            isDirty = false;
            itemInfo.Reset();
            cachedVendorScreen = null;
            ModLog.Debug($"[ShopState] Deactivated (suspended zone={suspendedZone}, index={suspendedIndex})");
        }

        #region Zone Switching

        private void SwitchZone(int direction)
        {
            int currentZoneIdx = Array.IndexOf(ZoneOrder, currentZone);
            int newZoneIdx = currentZoneIdx + direction;

            // Wrap around
            bool wrapped = false;
            if (newZoneIdx < 0) { newZoneIdx = ZoneOrder.Length - 1; wrapped = true; }
            else if (newZoneIdx >= ZoneOrder.Length) { newZoneIdx = 0; wrapped = true; }
            if (wrapped) MenuCue.PlayWrap();

            ShopZone newZone = ZoneOrder[newZoneIdx];
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            // Activate the correct grid based on zone
            if (newZone == ShopZone.PlayerInventory || newZone == ShopZone.Escrow)
            {
                // Need sell mode active to see player inventory
                if (!vendorScreen.isSelling)
                    vendorScreen.SetSellMode(true);
            }
            else if (newZone == ShopZone.VendorInventory)
            {
                // Need buy mode active to see vendor inventory
                if (vendorScreen.isSelling)
                    vendorScreen.SetSellMode(false);
            }

            currentZone = newZone;
            Rebuild();

            string zoneName = GetZoneName(currentZone);
            string zoneAnnouncement = $"{zoneName}, {entries.Count} items";

            if (currentZone == ShopZone.Escrow)
            {
                // Count actual items (not summary/finalize markers)
                int itemCount = 0;
                foreach (var entry in entries)
                {
                    if (entry is EscrowEntry)
                        itemCount++;
                }
                zoneAnnouncement = $"{zoneName}, {itemCount} items in escrow";
            }

            ScreenReaderManager.SpeakInterrupt(zoneAnnouncement);

            if (entries.Count > 0)
            {
                AnnounceCurrent(interrupt: false);
            }
        }

        private string GetZoneName(ShopZone zone)
        {
            switch (zone)
            {
                case ShopZone.PlayerInventory: return "Your inventory";
                case ShopZone.Escrow: return "Escrow";
                case ShopZone.VendorInventory: return "Vendor inventory";
                case ShopZone.Filters: return "Filters";
                default: return "Unknown";
            }
        }

        #endregion

        #region List Building

        private void BuildPlayerItemList()
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            var container = vendorScreen.playerInventoryContainer;
            if (container == null) return;

            InventoryFilter filter = container.GetFilter();

            if (container.inventory != null)
            {
                PC ownerPC = GetCurrentPC();
                AddInventoryItemsToList(container.inventory, filter, ownerPC, isVendor: false, excludeNoDrop: true);
            }
            else
            {
                // "All Squad Members" mode: container has no single inventory; iterate party
                var game = MonoBehaviourSingleton<Game>.GetInstance();
                if (game != null && game.party != null)
                {
                    for (int i = 0; i < game.party.Count; i++)
                    {
                        PC pc = game.party[i];
                        if (pc != null && vendorScreen.IsPCWithinRange(pc) && pc.inventory != null && pc.inventory.inventory != null)
                        {
                            AddInventoryItemsToList(pc.inventory.inventory, filter, pc, isVendor: false, excludeNoDrop: true);
                        }
                    }
                }
            }

            ModLog.Debug($"[ShopState] Built player item list: {entries.Count} items (filter={filter})");
        }

        private void BuildVendorItemList()
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            var container = vendorScreen.vendorInventoryContainer;
            if (container == null) return;

            InventoryFilter filter = container.GetFilter();

            if (container.inventory != null)
            {
                AddInventoryItemsToList(container.inventory, filter, null, isVendor: true, excludeNoDrop: false);
            }

            ModLog.Debug($"[ShopState] Built vendor item list: {entries.Count} items (filter={filter})");
        }

        private void AddInventoryItemsToList(Inventory inv, InventoryFilter filter, PC ownerPC, bool isVendor, bool excludeNoDrop)
        {
            if (inv == null) return;
            List<ItemInstance> items;
            try
            {
                items = inv.GetFilteredList(filter);
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ShopState] GetFilteredList failed: {e.Message}");
                return;
            }
            if (items == null) return;
            foreach (ItemInstance item in items)
            {
                if (item == null || item.template == null) continue;
                // Player inventory in vendor view excludes partyNoDrop items (matches game's ConsistencyCheck)
                if (excludeNoDrop && item.template.partyNoDrop) continue;

                entries.Add(new ShopItemEntry
                {
                    Item = item,
                    OwnerInventory = inv,
                    OwnerPC = ownerPC,
                    IsVendor = isVendor
                });
            }
        }

        private VND_DragDropItem FindGridDragDropItem(ItemInstance item, InventoryGrid grid)
        {
            if (item == null || grid == null) return null;
            for (int i = 0; i < grid.transform.childCount; i++)
            {
                Transform t = grid.transform.GetChild(i);
                if (t == null || !t.gameObject.activeSelf) continue;
                var dd = t.GetComponent<VND_DragDropItem>();
                if (dd != null && dd.GetItem() == item)
                    return dd;
            }
            return null;
        }

        private void BuildEscrowList()
        {
            // Read directly from the Escrow data model — the container UI may not be populated
            for (int e = 0; e < Escrow.escrowList.Count; e++)
            {
                Escrow escrow = Escrow.escrowList[e];

                // Player escrow items (items the player is selling)
                for (int i = 0; i < escrow.invEscrowPlayer.Count; i++)
                {
                    ItemInstance item = escrow.invEscrowPlayer[i];
                    if (item != null)
                    {
                        entries.Add(new EscrowEntry
                        {
                            Item = item,
                            IsSelling = true,
                            ParentEscrow = escrow
                        });
                    }
                }

                // Vendor escrow items (items the player is buying)
                for (int i = 0; i < escrow.invEscrowVendor.Count; i++)
                {
                    ItemInstance item = escrow.invEscrowVendor[i];
                    if (item != null)
                    {
                        entries.Add(new EscrowEntry
                        {
                            Item = item,
                            IsSelling = false,
                            ParentEscrow = escrow
                        });
                    }
                }
            }

            // Add summary and finalize markers at the end
            entries.Add(EscrowSummaryMarker);
            entries.Add(EscrowFinalizeMarker);

            int itemCount = entries.Count - 2; // exclude markers
            ModLog.Debug($"[ShopState] Built escrow list: {itemCount} items + 2 markers");
        }

        private void BuildFilterList()
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            // Get the active container's filter grid
            VND_InventoryContainer activeContainer = vendorScreen.isSelling
                ? vendorScreen.playerInventoryContainer
                : vendorScreen.vendorInventoryContainer;

            if (activeContainer == null || activeContainer.filterGrid == null) return;

            UIGrid filterGrid = activeContainer.filterGrid;
            foreach (Transform child in filterGrid.transform)
            {
                if (child != null && child.gameObject.activeSelf)
                {
                    entries.Add(child.gameObject);
                }
            }

            ModLog.Debug($"[ShopState] Built filter list: {entries.Count} filters");
        }

        protected override void FillEntries()
        {
            switch (currentZone)
            {
                case ShopZone.PlayerInventory:
                    BuildPlayerItemList();
                    break;
                case ShopZone.VendorInventory:
                    BuildVendorItemList();
                    break;
                case ShopZone.Escrow:
                    BuildEscrowList();
                    break;
                case ShopZone.Filters:
                    BuildFilterList();
                    break;
            }
        }

        #endregion

        #region Navigation

        protected override string EmptyMessage
        {
            get
            {
                switch (currentZone)
                {
                    case ShopZone.PlayerInventory: return "Your inventory is empty";
                    case ShopZone.VendorInventory: return "Vendor has no items";
                    case ShopZone.Escrow: return "Escrow is empty";
                    default: return "No filters available";
                }
            }
        }

        #endregion

        #region Actions

        private void PerformAction()
        {
            object current = Current;
            if (current == null)
            {
                ScreenReaderManager.SpeakInterrupt("Nothing selected");
                return;
            }

            // Escrow summary marker - just re-announce it
            if (current is string str && str == EscrowSummaryMarker)
            {
                AnnounceEscrowSummary();
                return;
            }

            // Escrow finalize marker - execute the trade
            if (current is string str2 && str2 == EscrowFinalizeMarker)
            {
                FinalizeTrade();
                return;
            }

            // Filter button - activate it
            if (current is GameObject filterObj)
            {
                ActivateFilter(filterObj);
                return;
            }

            // Escrow item - remove from escrow
            if (current is EscrowEntry escrowEntry)
            {
                RemoveFromEscrow(escrowEntry);
                return;
            }

            // Player/vendor inventory item: move to escrow
            if (current is ShopItemEntry shopEntry)
            {
                TradeItem(shopEntry);
                return;
            }

            ScreenReaderManager.SpeakInterrupt("Cannot act on this");
        }

        private void TradeItem(ShopItemEntry entry)
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            ItemInstance item = entry?.Item;
            if (item == null || item.template == null)
            {
                ScreenReaderManager.SpeakInterrupt("No item");
                return;
            }

            if (item.isOriginalProperty)
            {
                ScreenReaderManager.SpeakInterrupt("Cannot trade this item");
                return;
            }

            Inventory ownerInventory = entry.OwnerInventory;
            if (ownerInventory == null)
            {
                ScreenReaderManager.SpeakInterrupt("Cannot trade this item");
                return;
            }

            string itemName = UITextExtractor.CleanText(
                Language.Localize(item.template.displayName, false, false, string.Empty));

            try
            {
                object[] args = new object[] { ownerInventory, null, null };
                bool found = (bool)TryGetDestInventory.Invoke(vendorScreen, args);

                if (!found)
                {
                    ScreenReaderManager.SpeakInterrupt("Cannot trade this item");
                    return;
                }

                Inventory dstInv = (Inventory)args[1];
                VND_InventoryContainer dstContainer = (VND_InventoryContainer)args[2];

                // Validate the trade
                if (!dstInv.WillTakeItemFrom(item, ownerInventory) || !ownerInventory.WillGiveItemTo(item, dstInv))
                {
                    ScreenReaderManager.SpeakInterrupt(entry.IsVendor && IsCharismaTooLow(item)
                        ? $"Cannot buy, {CharismaText(item)}" : "Cannot trade this item");
                    return;
                }

                // For stackable items with quantity > 1, open the game's quantity dialog.
                // AskForQuantity needs an INV_DragDropItem reference, so look it up from the active grid.
                if (item.IsStackable && item.quantity > 1)
                {
                    InventoryGrid grid = entry.IsVendor
                        ? vendorScreen.vendorInventoryGrid
                        : vendorScreen.playerInventoryGrid;
                    VND_DragDropItem vndItem = FindGridDragDropItem(item, grid);
                    VND_DragDropContainer vndDDContainer = dstContainer.dragDropContainer != null
                        ? dstContainer.dragDropContainer
                        : dstContainer.GetComponentInChildren<VND_DragDropContainer>();
                    if (vndItem != null && vndDDContainer != null)
                    {
                        vndDDContainer.AskForQuantity(vndItem);
                        ScreenReaderManager.SpeakInterrupt($"{itemName}, select quantity");
                        return;
                    }
                    // If we couldn't find the grid item, fall through and transfer the whole stack.
                    ModLog.Debug($"[ShopState] No grid item for stackable {itemName}, transferring whole stack");
                }

                // Unequip if currently equipped on the owning PC
                if (entry.OwnerPC != null && entry.OwnerPC.inventory != null)
                {
                    var equipment = entry.OwnerPC.inventory.equipment;
                    if (equipment != null)
                    {
                        for (int slot = 0; slot < equipment.Length; slot++)
                        {
                            if (slot == (int)EquipmentSlot.None) continue;
                            if (equipment[slot] == item)
                            {
                                entry.OwnerPC.inventory.UnEquip((EquipmentSlot)slot);
                                break;
                            }
                        }
                    }
                }

                // Move via the data model. Refresh() on the containers cleans up the stale UI items.
                int qty = item.quantity;
                ownerInventory.RemoveItemInstance(item, qty, removeActualInstance: true);
                dstInv.AddItems(new[] { item });

                // Refresh containers (do NOT finalize — items stay in escrow until user confirms)
                vendorScreen.playerInventoryContainer.Refresh();
                vendorScreen.playerEscrowContainer.Refresh();
                vendorScreen.vendorInventoryContainer.Refresh();
                vendorScreen.vendorEscrowContainer.Refresh();

                isDirty = true;

                if (entry.IsVendor)
                    ScreenReaderManager.SpeakInterrupt($"Added {itemName} to buy");
                else
                    ScreenReaderManager.SpeakInterrupt($"Added {itemName} to sell");

                ModLog.Debug($"[ShopState] Moved item to escrow: {itemName}");
            }
            catch (Exception e)
            {
                MelonLogger.Error($"[ShopState] Failed to move item to escrow: {e.Message}");
                ScreenReaderManager.SpeakInterrupt("Trade failed");
            }
        }

        private void RemoveFromEscrow(EscrowEntry entry)
        {
            if (entry == null || entry.Item == null || entry.ParentEscrow == null)
            {
                ScreenReaderManager.SpeakInterrupt("Nothing to remove");
                return;
            }

            string itemName = UITextExtractor.CleanText(
                Language.Localize(entry.Item.template.displayName, false, false, string.Empty));

            try
            {
                Inventory escrowInv;
                Inventory sourceInv;

                if (entry.IsSelling)
                {
                    // Move from player escrow back to player inventory
                    escrowInv = entry.ParentEscrow.invEscrowPlayer;
                    sourceInv = entry.ParentEscrow.invPlayer;
                }
                else
                {
                    // Move from vendor escrow back to vendor inventory
                    escrowInv = entry.ParentEscrow.invEscrowVendor;
                    sourceInv = entry.ParentEscrow.invVendor;
                }

                // Move the item back. AddItems (not Add) so a stackable item merges into an
                // existing partial stack — Inventory.Add just appends, which leaves a permanent
                // duplicate entry that nothing ever consolidates (Inventory.cs:230 vs 369).
                // Both vanilla escrow-return paths merge: VendorScreen.OnItemDoubleClicked uses
                // AddItems (VendorScreen.cs:455), InventoryEscrow.Cancel uses AddRange.
                escrowInv.Remove(entry.Item);
                sourceInv.AddItems(new[] { entry.Item });

                // Refresh containers
                var vendorScreen = GetVendorScreen();
                if (vendorScreen != null)
                {
                    vendorScreen.playerInventoryContainer.Refresh();
                    vendorScreen.playerEscrowContainer.Refresh();
                    vendorScreen.vendorInventoryContainer.Refresh();
                    vendorScreen.vendorEscrowContainer.Refresh();
                }

                isDirty = true;

                string action = entry.IsSelling ? "Removed from sell" : "Removed from buy";
                ScreenReaderManager.SpeakInterrupt($"{action}: {itemName}");
                ModLog.Debug($"[ShopState] Removed from escrow: {itemName}");
            }
            catch (Exception e)
            {
                MelonLogger.Error($"[ShopState] Failed to remove from escrow: {e.Message}");
                ScreenReaderManager.SpeakInterrupt("Failed to remove item");
            }
        }

        private void FinalizeTrade()
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            try
            {
                // Check if there's anything to trade
                float vendorEscrowVal = Escrow.GetTotalVendorEscrowValue();
                float playerEscrowVal = Escrow.GetTotalPlayerEscrowValue();

                bool hasItems = false;
                for (int i = 0; i < Escrow.escrowList.Count; i++)
                {
                    if (Escrow.escrowList[i].invEscrowPlayer.Count > 0 ||
                        Escrow.escrowList[i].invEscrowVendor.Count > 0)
                    {
                        hasItems = true;
                        break;
                    }
                }

                if (!hasItems)
                {
                    ScreenReaderManager.SpeakInterrupt("Nothing to trade");
                    return;
                }

                // Check if player has enough scrap
                int netCost = Mathf.CeilToInt(vendorEscrowVal - playerEscrowVal);
                int partyCurrency = MonoBehaviourSingleton<Game>.GetInstance().partyCurrency;

                if (netCost > 0 && partyCurrency < netCost)
                {
                    ScreenReaderManager.SpeakInterrupt($"Not enough scrap. Need {netCost}, have {partyCurrency}");
                    // Cancel escrow — items go back to their owners
                    Escrow.CancelAll();
                    vendorScreen.playerInventoryContainer.Refresh();
                    vendorScreen.vendorInventoryContainer.Refresh();
                    isDirty = true;
                    return;
                }

                // Execute the trade directly (bypassing OnTradeButtonClicked which we've patched out)
                INV_DragDropItem.RevertCurrentMove();
                Escrow.ClearJunkFlags();
                Escrow.RequestTradeAll();

                // Refresh all containers
                vendorScreen.playerInventoryContainer.Refresh();
                vendorScreen.playerEscrowContainer.Refresh();
                vendorScreen.vendorInventoryContainer.Refresh();
                vendorScreen.vendorEscrowContainer.Refresh();

                isDirty = true;

                int scrap = MonoBehaviourSingleton<Game>.GetInstance().partyCurrency;
                ScreenReaderManager.SpeakInterrupt($"Trade complete, {scrap} scrap remaining");
                ModLog.Debug("[ShopState] Trade finalized");
            }
            catch (Exception e)
            {
                MelonLogger.Error($"[ShopState] Failed to finalize trade: {e.Message}");
                ScreenReaderManager.SpeakInterrupt("Trade failed");
            }
        }

        private void ActivateFilter(GameObject filterObj)
        {
            if (filterObj == null) return;

            // Click the filter button
            filterObj.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
            isDirty = true;

            string filterName = GetFilterButtonName(filterObj);
            ScreenReaderManager.SpeakInterrupt($"Filter: {filterName}");
            ModLog.Debug($"[ShopState] Activated filter: {filterName}");
        }

        private void SellAllJunk()
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            vendorScreen.OnSellJunkClicked(null);
            isDirty = true;
            ScreenReaderManager.SpeakInterrupt(
                $"Sold junk, {MonoBehaviourSingleton<Game>.GetInstance().partyCurrency} scrap");
        }

        private void CloseShop()
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            // Cancel all escrow and close — use OnButtonDown which handles audio too
            vendorScreen.OnButtonDown("Back");

            hasSuspendedState = false;
            ModLog.Debug("[ShopState] Closed shop");
        }

        private void CycleFilter()
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            // Determine which container is active
            VND_InventoryContainer activeContainer = vendorScreen.isSelling
                ? vendorScreen.playerInventoryContainer
                : vendorScreen.vendorInventoryContainer;

            if (activeContainer == null) return;

            InventoryFilter currentFilter = activeContainer.GetFilter();

            // Cycle through filters
            InventoryFilter[] filterOrder = new InventoryFilter[]
            {
                InventoryFilter.AllWithJunk,
                InventoryFilter.Weapon,
                InventoryFilter.Armor,
                InventoryFilter.Ammo,
                InventoryFilter.Consumables,
                InventoryFilter.Misc,
                InventoryFilter.Junk
            };

            int currentIdx = Array.IndexOf(filterOrder, currentFilter);
            int nextIdx = (currentIdx + 1) % filterOrder.Length;
            InventoryFilter newFilter = filterOrder[nextIdx];

            SetFilter.Invoke(activeContainer, newFilter);
            isDirty = true;
            ScreenReaderManager.SpeakInterrupt($"Filter: {GetFilterName(newFilter)}");
        }

        #endregion

        #region Party Switching

        protected override void SwitchToPartyMember(int index)
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return;

            var party = MonoBehaviourSingleton<Game>.GetInstance().party;
            if (party == null || index >= party.Count)
            {
                ScreenReaderManager.SpeakInterrupt($"No party member {index + 1}");
                return;
            }

            PC pc = party[index];
            if (pc == null) return;

            // Check if PC is within range
            if (!vendorScreen.IsPCWithinRange(pc))
            {
                string pcName = UITextExtractor.CleanText(
                    Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty));
                ScreenReaderManager.SpeakInterrupt($"{pcName} is too far away");
                return;
            }

            // Switch to this party member
            // Use CheckSelectCharacter which handles audio, selection, and range checks
            MonoBehaviourSingleton<InputManager>.GetInstance().ClearSelection();
            pc.MakeLeader();
            MonoBehaviourSingleton<InputManager>.GetInstance().AddToSelection(pc);
            vendorScreen.SelectPlayer(pc);

            isDirty = true;

            string name = UITextExtractor.CleanText(
                Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty));
            ScreenReaderManager.SpeakInterrupt($"Selected {name}");
            ModLog.Debug($"[ShopState] Switched to party member {index + 1}: {name}");
        }

        #endregion

        #region Info Browser

        protected override List<string> InfoLines(ItemInstance item)
        {
            PC pc = GetCurrentPC();
            // Shop-specific trade price lines, inserted where the default "Value" line
            // would otherwise appear in the shared block.
            List<string> priceLines = BuildPriceInfoLines(item);

            // Compare a vendor item the user might buy (or a player item) against what the
            // selected PC currently has equipped.
            ItemInstance comparisonEquipped = InventoryFormatting.ResolveEquippedComparisonItem(item, pc);

            return InventoryFormatting.BuildItemInfoLines(
                item, pc,
                equippedSlotName: null,
                comparisonEquipped: comparisonEquipped,
                valueLinesOverride: priceLines);
        }

        /// <summary>The price in this trade and, as the price tooltip shows, what it is made of.</summary>
        private List<string> BuildPriceInfoLines(ItemInstance item)
        {
            var priceLines = new List<string>();
            if (item.template.price <= 0) return priceLines;

            PC pc = GetCurrentPC();
            Inventory owner = GetCurrentOwnerInventory();
            string label = currentZone == ShopZone.VendorInventory ? "Buy price"
                : currentZone == ShopZone.PlayerInventory ? "Sell price" : "Trade value";
            priceLines.Add($"{label}: {InventoryFormatting.FormatPrice(item, owner, pc)}");
            priceLines.AddRange(UITextExtractor.CleanLines(item.GetTradeValueTooltipString(owner, pc)));
            if (IsCharismaTooLow(item))
                priceLines.Add(CharismaText(item));
            return priceLines;
        }

        /// <summary>The patch sells some items only to a squad with enough average charisma.</summary>
        private static bool IsCharismaTooLow(ItemInstance item)
        {
            return item.charismaRequired > Attribute.MinValue
                && MonoBehaviourSingleton<Game>.GetInstance().GetCharismaAverage() < item.charismaRequired;
        }

        private static string CharismaText(ItemInstance item)
        {
            return $"needs an average charisma of {item.charismaRequired}";
        }

        #endregion

        #region Announcements

        protected override string Describe(object current)
        {
            // Escrow summary
            if (current is string str && str == EscrowSummaryMarker)
            {
                return FormatEscrowSummary();
            }

            // Escrow finalize
            if (current is string str2 && str2 == EscrowFinalizeMarker)
            {
                return "Finalize trade, press Enter to confirm";
            }

            // Filter button
            if (current is GameObject filterObj)
            {
                return GetFilterButtonName(filterObj);
            }

            // Escrow entry (from data model)
            if (current is EscrowEntry escrowEntry)
            {
                ItemInstance item = escrowEntry.Item;
                if (item == null) return "Empty";

                string baseAnnouncement = InventoryFormatting.FormatItemAnnouncement(item, detailed: true);

                // Add price from escrow
                if (item.template.price > 0)
                {
                    Inventory escrowInv = escrowEntry.IsSelling
                        ? escrowEntry.ParentEscrow.invEscrowPlayer
                        : escrowEntry.ParentEscrow.invEscrowVendor;
                    baseAnnouncement += ", " + InventoryFormatting.FormatPrice(item, escrowInv, GetCurrentPC());
                }

                baseAnnouncement += escrowEntry.IsSelling ? ", selling" : ", buying";
                return baseAnnouncement;
            }

            // Player/vendor inventory item (from data model)
            if (current is ShopItemEntry shopEntry)
            {
                ItemInstance item = shopEntry.Item;
                if (item == null) return "Empty";

                string baseAnnouncement = InventoryFormatting.FormatItemAnnouncement(item, detailed: true);

                string priceStr = GetItemPriceString(item, shopEntry.OwnerInventory);
                if (!string.IsNullOrEmpty(priceStr))
                    baseAnnouncement += $", {priceStr}";

                return baseAnnouncement;
            }

            return null;
        }

        private string GetItemPriceString(ItemInstance item, Inventory ownerInventory)
        {
            if (item.template.price <= 0) return null;

            string price = InventoryFormatting.FormatPrice(item, ownerInventory, GetCurrentPC());
            return IsCharismaTooLow(item) ? price + ", " + CharismaText(item) : price;
        }

        private void AnnounceScrapBalance()
        {
            int scrap = MonoBehaviourSingleton<Game>.GetInstance().partyCurrency;
            float barterAdj = Escrow.GetPCBarterSkillAdjustment();
            int barterPct = Mathf.FloorToInt(barterAdj * 100f);

            string announcement = $"{scrap} scrap";
            if (barterPct > 0)
                announcement += $", barter bonus {barterPct} percent";

            ScreenReaderManager.SpeakInterrupt(announcement);
        }

        private void AnnounceEscrowSummary()
        {
            string summary = FormatEscrowSummary();
            ScreenReaderManager.SpeakInterrupt(summary);
        }

        private string FormatEscrowSummary()
        {
            float vendorEscrowValue = Escrow.GetTotalVendorEscrowValue();
            float playerEscrowValue = Escrow.GetTotalPlayerEscrowValue();
            int partyCurrency = MonoBehaviourSingleton<Game>.GetInstance().partyCurrency;

            int buyingCost = Mathf.CeilToInt(vendorEscrowValue);
            int sellingValue = Mathf.CeilToInt(playerEscrowValue);
            int netCost = buyingCost - sellingValue;

            string summary = $"Transaction summary: Buying {buyingCost} scrap, Selling {sellingValue} scrap";

            if (netCost > 0)
                summary += $", Net cost {netCost} scrap";
            else if (netCost < 0)
                summary += $", Net gain {-netCost} scrap";
            else
                summary += ", Even trade";

            summary += $", Your scrap {partyCurrency}";

            if (netCost > 0 && netCost > partyCurrency)
                summary += ", WARNING not enough scrap";

            return summary;
        }

        #endregion

        #region Helpers

        private string GetFilterButtonName(GameObject filterObj)
        {
            // First try TextTooltipCreator — filter buttons use tooltips, not labels
            var tooltip = filterObj.GetComponent<TextTooltipCreator>();
            if (tooltip != null && !string.IsNullOrEmpty(tooltip.text))
            {
                return UITextExtractor.CleanText(tooltip.text);
            }

            // Second, match against the known filter button fields on the container
            var vendorScreen = GetVendorScreen();
            if (vendorScreen != null)
            {
                VND_InventoryContainer activeContainer = vendorScreen.isSelling
                    ? vendorScreen.playerInventoryContainer
                    : vendorScreen.vendorInventoryContainer;

                if (activeContainer != null)
                {
                    if (activeContainer.filterAllButton != null && filterObj == activeContainer.filterAllButton.gameObject)
                        return "All";
                    if (activeContainer.filterWeaponButton != null && filterObj == activeContainer.filterWeaponButton.gameObject)
                        return "Weapons";
                    if (activeContainer.filterArmorButton != null && filterObj == activeContainer.filterArmorButton.gameObject)
                        return "Armor";
                    if (activeContainer.filterAmmoButton != null && filterObj == activeContainer.filterAmmoButton.gameObject)
                        return "Ammo";
                    if (activeContainer.filterConsumablesButton != null && filterObj == activeContainer.filterConsumablesButton.gameObject)
                        return "Consumables";
                    if (activeContainer.filterMiscButton != null && filterObj == activeContainer.filterMiscButton.gameObject)
                        return "Miscellaneous";
                    if (activeContainer.filterJunkButton != null && filterObj == activeContainer.filterJunkButton.gameObject)
                        return "Junk";
                }
            }

            // Last resort: try UILabel child
            UILabel label = filterObj.GetComponentInChildren<UILabel>();
            if (label != null && !string.IsNullOrEmpty(label.text))
                return UITextExtractor.CleanText(label.text);

            return "Filter";
        }

        private VendorScreen GetVendorScreen()
        {
            if (cachedVendorScreen != null && cachedVendorScreen.gameObject.activeInHierarchy)
                return cachedVendorScreen;

            cachedVendorScreen = UnityEngine.Object.FindObjectOfType<VendorScreen>();
            return cachedVendorScreen;
        }

        private string GetVendorName(VendorScreen vendorScreen)
        {
            if (vendorScreen.mobNameLabel != null && !string.IsNullOrEmpty(vendorScreen.mobNameLabel.text))
            {
                return UITextExtractor.CleanText(vendorScreen.mobNameLabel.text);
            }
            return "Vendor";
        }

        private PC GetCurrentPC()
        {
            var vendorScreen = GetVendorScreen();
            if (vendorScreen == null) return null;

            // pcSelected is private; try the game's selected PC
            return MonoBehaviourSingleton<Game>.GetInstance().GetFirstSelectedPC();
        }

        protected override ItemInstance ItemOf(object entry)
        {
            if (entry is EscrowEntry traded) return traded.Item;
            return entry is ShopItemEntry offered ? offered.Item : null;
        }

        private Inventory GetCurrentOwnerInventory()
        {
            object current = Current;
            if (current is ShopItemEntry shopEntry) return shopEntry.OwnerInventory;
            if (current is EscrowEntry escrowEntry)
                return escrowEntry.IsSelling ? (Inventory)escrowEntry.ParentEscrow.invEscrowPlayer : escrowEntry.ParentEscrow.invEscrowVendor;
            return null;
        }

        private string GetFilterName(InventoryFilter filter)
        {
            switch (filter)
            {
                case InventoryFilter.All: return "All";
                case InventoryFilter.AllWithJunk: return "All";
                case InventoryFilter.Weapon: return "Weapons";
                case InventoryFilter.Armor: return "Armor";
                case InventoryFilter.Ammo: return "Ammo";
                case InventoryFilter.Consumables: return "Consumables";
                case InventoryFilter.Misc: return "Miscellaneous";
                case InventoryFilter.Junk: return "Junk";
                case InventoryFilter.Favorites: return "Favorites";
                default: return filter.ToString();
            }
        }

        #endregion
    }
}
